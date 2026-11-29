using System.Security.Cryptography;
using System.Text;
using TileLab.Core;
namespace TileLab.Infrastructure;

public sealed class NativeProject : IDisposable
{
    public static string Home => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Farga Studios", "TileLab");
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Workspace { get; }
    public string CatalogFile => Path.Combine(Workspace, "session.tilelab.json");
    public string? FileName { get; private set; }
    public string? Revision { get; private set; }
    public Project Data { get; private set; } = Project.Empty;
    private readonly string home;
    private readonly FileStream lease;
    private string RecoveryDir => Path.Combine(home, "recovery", Id.ToString("N"));
    private string Draft => Path.Combine(RecoveryDir, "draft-" + Path.GetFileName(Workspace) + ".tlproj");
    public NativeProject(string? storage = null)
    {
        home = storage ?? Home; SessionCleanup.Sweep(Path.Combine(home, "sessions")); Workspace = Path.Combine(home, "sessions", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Workspace);
        lease = new FileStream(Path.Combine(Workspace, "active"), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
    }
    public static string NameAt(string folder, string name)
    {
        name = name.Trim(); while (name.EndsWith(".tlproj", StringComparison.OrdinalIgnoreCase)) name = name[..^7];
        if (!Directory.Exists(folder) || name.Length is 0 or > 180 || name.EndsWith(' ') || name.EndsWith('.') || name.IndexOfAny("<>:\"/\\|?*".ToCharArray()) >= 0 ||
            name.Any(char.IsControl) || System.Text.RegularExpressions.Regex.IsMatch(name, @"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])(?:\.|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase) ||
            name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Nombre o ubicación de proyecto inválidos.");
        return Path.GetFullPath(Path.Combine(folder, name + ".tlproj"));
    }
    public static async Task<string> Digest(string path, CancellationToken token = default)
    { using var s = File.OpenRead(path); return Convert.ToHexString(await SHA256.HashDataAsync(s, token)); }
    public static async Task<NativeProject> Open(string file, CancellationToken token = default, string? storage = null)
    {
        var session = new NativeProject(storage);
        try
        {
            using var input = File.OpenRead(file);
            var (manifest, project) = await NativeArchive.Read(input, session.Workspace, token);
            session.Data = project; session.Id = manifest.ProjectId; session.FileName = Path.GetFullPath(file); input.Position = 0;
            session.Revision = Convert.ToHexString(await SHA256.HashDataAsync(input, token)); return session;
        }
        catch { session.Dispose(); throw; }
    }
    public static async Task<NativeProject> FromLegacy(string file, Func<string, Task<string?>>? locate = null, CancellationToken token = default, string? storage = null)
    {
        var snapshot = await ProjectStore.Open(file, token); var session = new NativeProject(storage);
        try
        {
            var root = Path.GetDirectoryName(Path.GetFullPath(file))!; var map = new Dictionary<string, Asset>();
            async Task<Asset> Resolve(string key)
            {
                if (map.TryGetValue(key, out var cached)) return cached;
                var src = Path.Combine(root, key);
                if (!File.Exists(src)) src = (locate == null ? null : await locate(key)) ?? throw new FileNotFoundException("Falta el recurso: " + key);
                var a = await new Catalog(session.CatalogFile).ReadAsset(src, key, "sprite", "default", token);
                map.Add(key, a); return a;
            }
            var assets = new List<Asset>();
            foreach (var a in snapshot.Project.Assets)
            {
                var current = await Resolve(a.Path);
                if (a.Sha256 != null && !StringComparer.OrdinalIgnoreCase.Equals(a.Sha256, current.Sha256) ||
                    a.Width > 0 && (a.Width != current.Width || a.Height != current.Height)) throw new InvalidDataException("Fuente heredada modificada: " + a.Id);
                Dictionary<string, string>? channels = null;
                if (a.Channels != null) { channels = []; foreach (var c in a.Channels) channels.Add(c.Key, (await Resolve(c.Value)).Path); }
                assets.Add(a with { Path = current.Path, Channels = channels, Width = current.Width, Height = current.Height, Sha256 = current.Sha256, ImportKey = a.ImportKey ?? a.Path });
            }
            session.Data = snapshot.Project with { Assets = assets.ToArray() }; return session;
        }
        catch { session.Dispose(); throw; }
    }
    public async Task Save(string destination, Project data, string? expected, CancellationToken token = default, int retention = 3)
    {
        destination = Path.GetFullPath(destination);
        if (!destination.EndsWith(".tlproj", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Se requiere .tlproj.");
        Directory.CreateDirectory(Path.Combine(home, "locks"));
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(destination.ToUpperInvariant())));
        using var gate = new FileStream(Path.Combine(home, "locks", key), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
        async Task Compare()
        {
            var actual = File.Exists(destination) ? await Digest(destination, token) : null;
            if (actual != expected) throw new IOException("El destino ha cambiado. Vuelve a abrirlo o guarda una copia.");
        }
        await Compare(); var temp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await Build(temp, data, Path.GetFileNameWithoutExtension(destination), token);
            var digest = await Digest(temp, token);
            if (expected != null && retention > 0)
            {
                Directory.CreateDirectory(RecoveryDir);
                var backup = Path.Combine(RecoveryDir, "backup-" + DateTime.UtcNow.Ticks + "-" + Guid.NewGuid().ToString("N") + ".tlproj");
                using (var input = File.OpenRead(destination))
                {
                    try { using (var output = File.Create(backup + ".tmp")) { await input.CopyToAsync(output, token); output.Flush(true); } File.Move(backup + ".tmp", backup); }
                    finally { File.Delete(backup + ".tmp"); }
                }
                foreach (var old in Directory.GetFiles(RecoveryDir, "backup-*.tlproj").OrderDescending().Skip(Math.Clamp(retention, 1, 50))) File.Delete(old);
            }
            await Compare(); token.ThrowIfCancellationRequested();
            if (expected == null) File.Move(temp, destination); else File.Replace(temp, destination, null);
            FileName = destination; Revision = digest; Data = data; ClearDraft();
        }
        finally { File.Delete(temp); }
    }
    private async Task Build(string temp, Project data, string name, CancellationToken token)
    {
        using (var s = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            var m = new ContainerManifest("tilelab.project.zip", 1, 1, Id, name, typeof(NativeProject).Assembly.GetName().Version!.ToString(3));
            await NativeArchive.Write(s, m, data, Workspace, token); s.Flush(true);
        }
        using var check = File.OpenRead(temp); await NativeArchive.Read(check, null, token);
    }
    public async Task Checkpoint(Project data, CancellationToken token = default)
    {
        Directory.CreateDirectory(RecoveryDir); var temp = Draft + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { await Build(temp, data, Path.GetFileNameWithoutExtension(FileName) ?? "Recuperación", token); File.Move(temp, Draft, true); }
        finally { File.Delete(temp); }
    }
    public void ClearDraft() { if (File.Exists(Draft)) File.Delete(Draft); }
    public static IEnumerable<string> Recovery(Guid? id = null, string? storage = null)
    {
        var dir = Path.Combine(storage ?? Home, "recovery", id?.ToString("N") ?? "");
        return Directory.Exists(dir) ? Directory.GetFiles(dir, "*.tlproj", SearchOption.AllDirectories).OrderByDescending(File.GetLastWriteTimeUtc) : [];
    }
    public static IEnumerable<string> InterruptedDrafts(string? storage = null)
    {
        var root = storage ?? Home;
        foreach (var item in Recovery(storage: root))
        {
            var stem = Path.GetFileNameWithoutExtension(item);
            if (!stem.StartsWith("draft-", StringComparison.Ordinal) || !Guid.TryParseExact(stem[6..], "N", out _)) continue;
            var leasePath = Path.Combine(root, "sessions", stem[6..], "active");
            if (File.Exists(leasePath))
            {
                try { using var inactive = File.Open(leasePath, FileMode.Open, FileAccess.Read, FileShare.None); }
                catch (IOException) { continue; }
            }
            yield return item;
        }
    }
    public void Dispose() { lease.Dispose(); if (Directory.Exists(Workspace)) Directory.Delete(Workspace, true); }
}
