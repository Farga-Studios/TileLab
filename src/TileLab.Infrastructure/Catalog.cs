using System.Text.RegularExpressions;
using TileLab.Core;

namespace TileLab.Infrastructure;

public sealed class Catalog(string projectFile)
{
    private readonly string root = Path.GetDirectoryName(Path.GetFullPath(projectFile))!;
    public async Task<Project> Import(Project project, string source, string category, string group, CancellationToken token)
    {
        source = Path.GetFullPath(source);
        ProjectStore.SafePath(source);
        var result = project.Assets.ToDictionary(a => a.Id, StringComparer.OrdinalIgnoreCase);
        var existing = project.Assets.Where(a => a.SourceRect is null).GroupBy(a => a.ImportKey ?? a.Path, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var filters = project.Filters ?? Filters.All;
        var includes = filters.Include.Select(Pattern).ToArray();
        var excludes = filters.Exclude.Select(Pattern).ToArray();
        bool folder = Directory.Exists(source);
        foreach (var file in folder ? Walk(source, token) : new[] { source })
        {
            token.ThrowIfCancellationRequested();
            if (!file.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
            string local = folder ? Relative(source, file) : Path.GetFileName(file);
            if (!includes.Any(p => p.IsMatch(local)) || excludes.Any(p => p.IsMatch(local))) continue;
            string relative = Relative(root, file);
            string logical = Project.Relative(relative) ? relative : (folder ? Path.GetFileName(source) + "/" : "") + local;
            string id = logical[..^4].Normalize();
            var asset = (await ReadAsset(file, id, category, group, token)) with { ImportKey = logical };
            var prior = existing.GetValueOrDefault(logical);
            if (prior != null) asset = asset with { Id = prior.Id, Category = prior.Category, Group = prior.Group, Pivot = prior.Pivot, Channels = prior.Channels };
            if (result.TryGetValue(asset.Id, out var old) && (old.Id != asset.Id || old.ImportKey != logical && old.Path != asset.Path))
                throw new InvalidDataException($"Identificador duplicado: {asset.Id}");
            result[asset.Id] = asset;
            if (result.Count > 65536) throw new InvalidDataException("Más de 65536 recursos.");
        }
        var updated = project with { Assets = result.Values.OrderBy(a => a.Id, StringComparer.Ordinal).ToArray() };
        updated.Validate();
        return updated;
    }
    private static Regex Pattern(string pattern)
    {
        var expr = Regex.Escape(pattern).Replace(@"\*\*/", "(?:.*/)?").Replace(@"\*\*", ".*").Replace(@"\*", "[^/]*").Replace(@"\?", "[^/]");
        return new("^" + expr + "$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(250));
    }
    private IEnumerable<string> Walk(string start, CancellationToken token)
    {
        var pending = new Stack<string>();
        pending.Push(start);
        while (pending.TryPop(out var dir))
        {
            foreach (var entry in Directory.EnumerateFileSystemEntries(dir))
            {
                token.ThrowIfCancellationRequested();
                if (string.Equals(entry, Path.Combine(root, ".tilelab-assets"), StringComparison.OrdinalIgnoreCase)) continue;
                var attributes = File.GetAttributes(entry);
                if (attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                if (attributes.HasFlag(FileAttributes.Directory)) pending.Push(entry);
                else yield return entry;
            }
        }
    }
    private static string Relative(string dir, string path) => Path.GetRelativePath(dir, path).Replace('\\', '/');
    internal async Task<Asset> ReadAsset(string path, string id, string category, string group, CancellationToken token)
    {
        var bytes = await ProjectStore.ReadLimited(path, 64 * 1024 * 1024, token);
        var size = PngReader.Inspect(bytes, token);
        string hash = ProjectStore.Hash(bytes);
        string relative = Relative(root, path);
        if (!Project.Relative(relative))
        {
            relative = ".tilelab-assets/" + hash + ".png";
            var dest = Path.Combine(root, relative);
            ProjectStore.SafePath(dest);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            if (!File.Exists(dest))
            {
                var temp = dest + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    await File.WriteAllBytesAsync(temp, bytes, token);
                    try { File.Move(temp, dest); } catch (IOException) when (File.Exists(dest)) { }
                }
                finally { File.Delete(temp); }
            }
            if (hash != ProjectStore.Hash(await ProjectStore.ReadLimited(dest, 64 * 1024 * 1024, token)))
                throw new InvalidDataException("Copia de recurso dañada.");
        }
        return new(id, relative, group, category, size.Width, size.Height, hash);
    }
    public async Task<string[]> Diagnose(Project project, CancellationToken token)
    {
        project.Validate();
        var issues = new List<string>();
        foreach (var asset in project.Assets)
        {
            foreach (var path in new[] { asset.Path }.Concat(asset.Channels?.Values.AsEnumerable() ?? []))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var bytes = await ProjectStore.ReadLimited(Path.Combine(root, path), 64 * 1024 * 1024, token);
                    var size = PngReader.Inspect(bytes, token);
                    if (asset.Width > 0 && (size.Width != asset.Width || size.Height != asset.Height))
                        issues.Add($"{asset.Id}: dimensiones distintas ({path})");
                    if (path == asset.Path && asset.Sha256 != null && ProjectStore.Hash(bytes) != asset.Sha256)
                        issues.Add($"{asset.Id}: SHA-256 ({path})");
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
                { issues.Add($"{asset.Id}: {path} — {e.Message}"); }
            }
        }
        return issues.ToArray();
    }
}
