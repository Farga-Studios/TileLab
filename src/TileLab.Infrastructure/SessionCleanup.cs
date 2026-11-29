namespace TileLab.Infrastructure;

internal static class SessionCleanup
{
    internal static void Sweep(string sessions)
    {
        if (!Directory.Exists(sessions)) return;
        foreach (var path in Directory.EnumerateDirectories(sessions))
        {
            if (!Guid.TryParseExact(Path.GetFileName(path), "N", out _) || Directory.GetCreationTimeUtc(path) > DateTime.UtcNow.AddHours(-1)) continue;
            try
            {
                ProjectStore.SafePath(path);
                using (var lease = new FileStream(Path.Combine(path, "active"), FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                Directory.Delete(path, true);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
