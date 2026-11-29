namespace TileLab.Infrastructure;

public static class PreviewSource
{
    public static MemoryStream Open(string file, CancellationToken token)
    {
        var bytes = ProjectStore.ReadLimited(file, 64 * 1024 * 1024, token).GetAwaiter().GetResult();
        PngReader.Inspect(bytes, token);
        return new MemoryStream(bytes, false);
    }
}
