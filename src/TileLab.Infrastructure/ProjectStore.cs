using System.Security.Cryptography;
using TileLab.Core;

namespace TileLab.Infrastructure;

public sealed record Snapshot(Project Project, string Revision);
public static class ProjectStore
{
    public static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    public static async Task<Snapshot> Open(string path, CancellationToken token = default)
    {
        var bytes = await ReadLimited(path, 16 * 1024 * 1024, token);
        return new(ProjectJson.Read(bytes), Hash(bytes));
    }
    public static async Task<byte[]> ReadLimited(string path, int limit, CancellationToken token)
    {
        SafePath(path);
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        if (input.Length > limit) throw new InvalidDataException($"Archivo demasiado grande: {path}");
        var bytes = new byte[checked((int)input.Length)];
        await input.ReadExactlyAsync(bytes, token).ConfigureAwait(false);
        return bytes;
    }
    internal static void SafePath(string path)
    {
        for (string? p = Path.GetFullPath(path); p != null; p = Path.GetDirectoryName(p))
        {
            try { if (File.GetAttributes(p).HasFlag(FileAttributes.ReparsePoint)) throw new IOException($"Enlace no admitido: {p}"); }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
    }
    public static async Task<string> Save(string path, Project project, string? expectedRevision, CancellationToken token = default)
    {
        if (!path.EndsWith(".tilelab.json", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("El proyecto debe terminar en .tilelab.json.");
        var bytes = ProjectJson.Write(project);
        if (bytes.Length > 16 * 1024 * 1024) throw new InvalidDataException("El proyecto excede 16 MiB.");
        SafePath(path);
        SafePath(path + ".bak");
        SafePath(path + ".lock");
        using var gate = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
        var revision = File.Exists(path) ? Hash(await ReadLimited(path, 16 * 1024 * 1024, token)) : null;
        if (revision != expectedRevision) throw new IOException("El proyecto ha cambiado en disco. Vuelve a abrirlo.");
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await stream.WriteAsync(bytes, token);
                stream.Flush(true);
            }
            token.ThrowIfCancellationRequested();
            if (revision is null) File.Move(temp, path);
            else File.Replace(temp, path, path + ".bak");
        }
        finally { File.Delete(temp); }
        return Hash(bytes);
    }
}
