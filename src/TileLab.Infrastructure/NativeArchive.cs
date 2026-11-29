using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Buffers.Binary;
using TileLab.Core;

namespace TileLab.Infrastructure;

public sealed record ContainerManifest(string Format, int ContainerVersion, int ProjectSchemaVersion, Guid ProjectId, string Name, string WriterVersion);
internal static class NativeArchive
{
    internal const long MaxTotal = 4L * 1024 * 1024 * 1024;
    private const int MaxJson = 16 * 1024 * 1024, MaxPng = 64 * 1024 * 1024;
    private static bool IsAsset(string s) => s.Length == 75 && s.StartsWith("assets/", StringComparison.Ordinal) && s.EndsWith(".png", StringComparison.Ordinal) &&
        s.AsSpan(7, 64).IndexOfAnyExcept("0123456789ABCDEF") < 0;
    public static async Task<(ContainerManifest, Project)> Read(Stream input, string? workspace, CancellationToken token)
    {
        if (input.Length > MaxTotal + 32L * 1024 * 1024) throw new InvalidDataException("Contenedor demasiado grande.");
        ZipDirectoryLimit.Check(input);
        using var zip = new ZipArchive(input, ZipArchiveMode.Read, true);
        if (zip.Entries.Count is < 2 or > 60002) throw new InvalidDataException("Número de entradas inválido.");
        var entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
        long total = 0;
        foreach (var e in zip.Entries)
        {
            token.ThrowIfCancellationRequested();
            bool json = e.FullName is "manifest.json" or "project.json";
            if (!json && !IsAsset(e.FullName) || !entries.TryAdd(e.FullName, e) || e.Length > (json ? MaxJson : MaxPng) || (total = checked(total + e.Length)) > MaxTotal)
                throw new InvalidDataException("Entrada ZIP inválida, duplicada o demasiado grande.");
        }
        async Task<byte[]> Json(string name)
        {
            if (!entries.TryGetValue(name, out var e)) throw new InvalidDataException("Falta " + name);
            var bytes = new byte[(int)e.Length]; using var s = e.Open(); await s.ReadExactlyAsync(bytes, token);
            if (s.ReadByte() != -1) throw new InvalidDataException("Expansión de JSON inválida."); return bytes;
        }
        var m = JsonSerializer.Deserialize<ContainerManifest>(await Json("manifest.json"), ProjectJson.Options);
        if (m is not { Format: "tilelab.project.zip", ContainerVersion: 1, ProjectSchemaVersion: 1 } || m.ProjectId == Guid.Empty ||
            string.IsNullOrWhiteSpace(m.Name) || string.IsNullOrWhiteSpace(m.WriterVersion)) throw new InvalidDataException("Manifiesto incompatible.");
        var project = ProjectJson.Read(await Json("project.json"));
        var names = project.Assets.SelectMany(a => new[] { a.Path }.Concat(a.Channels?.Values.AsEnumerable() ?? [])).ToHashSet(StringComparer.Ordinal);
        if (names.Count + 2 != entries.Count || names.Any(n => !IsAsset(n) || !entries.ContainsKey(n))) throw new InvalidDataException("Recursos ausentes o ajenos al catálogo.");
        var sizes = new Dictionary<string, (int, int)>();
        var buffer = new byte[81920];
        foreach (var n in names)
        {
            var digest = n[7..^4];
            using var src = entries[n].Open();
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            string? dst = null;
            if (workspace != null) { var dir = Directory.CreateDirectory(Path.Combine(workspace, "assets")); dst = Path.Combine(dir.FullName, digest + ".png"); }
            using var sink = dst == null ? null : new FileStream(dst, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            var header = new byte[24]; long copied = 0; int count;
            while ((count = await src.ReadAsync(buffer, token)) > 0)
            {
                if (copied + count > entries[n].Length) throw new InvalidDataException("Expansión excesiva.");
                if (copied < 24) Array.Copy(buffer, 0, header, (int)copied, Math.Min(count, 24 - (int)copied));
                copied += count; hash.AppendData(buffer, 0, count);
                if (sink != null) await sink.WriteAsync(buffer.AsMemory(0, count), token);
            }
            if (copied != entries[n].Length || Convert.ToHexString(hash.GetHashAndReset()) != digest ||
                !header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) || !header.AsSpan(12, 4).SequenceEqual("IHDR"u8))
                throw new InvalidDataException("Integridad PNG inválida.");
            int w = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(16)), h = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(20));
            if (w is < 1 or > 8192 || h is < 1 or > 8192 || (long)w * h > 16777216) throw new InvalidDataException("Dimensiones inválidas.");
            sizes[n] = (w, h);
        }
        foreach (var a in project.Assets)
            if (a.Sha256 != a.Path[7..^4] || sizes[a.Path] != (a.Width, a.Height) || a.Channels?.Values.Any(c => sizes[c] != sizes[a.Path]) == true)
                throw new InvalidDataException("Referencia incorrecta: " + a.Id);
        return (m, project);
    }
    public static async Task Write(Stream output, ContainerManifest manifest, Project project, string root, CancellationToken token)
    {
        project.Validate(); using var zip = new ZipArchive(output, ZipArchiveMode.Create, true);
        var aliases = new Dictionary<string, string>(); var seen = new HashSet<string>(); long total = 0;
        async Task<string> Add(string relative, string? expected)
        {
            if (!Project.Relative(relative)) throw new InvalidDataException("Ruta inválida.");
            if (!aliases.TryGetValue(relative, out var name))
            {
                var path = Path.Combine(root, relative); ProjectStore.SafePath(path); using var file = File.OpenRead(path);
                if (file.Length > MaxPng) throw new InvalidDataException("PNG demasiado grande.");
                var hash = Convert.ToHexString(await SHA256.HashDataAsync(file, token)); name = "assets/" + hash + ".png";
                if (seen.Add(name))
                {
                    total += file.Length; if (total > MaxTotal) throw new InvalidDataException("Proyecto demasiado grande.");
                    file.Position = 0; using var dst = zip.CreateEntry(name, CompressionLevel.NoCompression).Open(); await file.CopyToAsync(dst, token);
                }
                aliases.Add(relative, name);
            }
            if (expected != null && !StringComparer.OrdinalIgnoreCase.Equals(expected, name[7..^4])) throw new InvalidDataException("Contenido modificado: " + relative);
            return name;
        }
        var assets = new List<Asset>();
        foreach (var a in project.Assets)
        {
            token.ThrowIfCancellationRequested(); var p = await Add(a.Path, a.Sha256); Dictionary<string, string>? channels = null;
            if (a.Channels != null) { channels = []; foreach (var c in a.Channels) channels.Add(c.Key, await Add(c.Value, null)); }
            assets.Add(a with { Path = p, Sha256 = p[7..^4], Channels = channels });
        }
        await Json("project.json", ProjectJson.Write(project with { Assets = assets.ToArray() }));
        await Json("manifest.json", JsonSerializer.SerializeToUtf8Bytes(manifest, ProjectJson.Options));
        async Task Json(string name, byte[] bytes)
        {
            if (bytes.Length > MaxJson) throw new InvalidDataException("Metadatos demasiado grandes.");
            using var dst = zip.CreateEntry(name, CompressionLevel.Fastest).Open(); await dst.WriteAsync(bytes, token);
        }
    }
}
