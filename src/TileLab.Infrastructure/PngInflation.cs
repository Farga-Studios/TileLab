using System.IO.Compression;

namespace TileLab.Infrastructure;

// Comprobar el tamaño expandido antes de entregar el flujo al códec evita
// que una imagen pequeña pueda reclamar un búfer desproporcionado.
internal static class PngInflation
{
    public static void Verify(byte[] png, List<ArraySegment<byte>> blocks, int width, int height, CancellationToken token)
    {
        int channels = png[25] switch { 0 or 3 => 1, 2 => 3, 4 => 2, 6 => 4, _ => 0 };
        int depth = png[24];
        bool validDepth = png[25] switch
        {
            0 => depth is 1 or 2 or 4 or 8 or 16,
            3 => depth is 1 or 2 or 4 or 8,
            2 or 4 or 6 => depth is 8 or 16,
            _ => false
        };
        if (!validDepth || png[26] != 0 || png[27] != 0 || png[28] > 1)
            throw new InvalidDataException("Codificación PNG inválida.");
        long expected = 0;
        void Pass(int x, int y, int dx, int dy)
        {
            if (width <= x || height <= y) return;
            long cols = (width - x + dx - 1) / dx, rows = (height - y + dy - 1) / dy;
            expected += rows * (1 + (cols * depth * channels + 7) / 8);
        }
        if (png[28] == 0) Pass(0, 0, 1, 1);
        else
        {
            Pass(0, 0, 8, 8); Pass(4, 0, 8, 8); Pass(0, 4, 4, 8); Pass(2, 0, 4, 4);
            Pass(0, 2, 2, 4); Pass(1, 0, 2, 2); Pass(0, 1, 1, 2);
        }
        using var compressed = new MemoryStream(blocks.Sum(b => b.Count));
        foreach (var block in blocks) compressed.Write(block);
        compressed.Position = 0;
        using var stream = new ZLibStream(compressed, CompressionMode.Decompress);
        var buffer = new byte[64 * 1024];
        long total = 0;
        int count;
        while ((count = stream.Read(buffer)) != 0)
        {
            token.ThrowIfCancellationRequested();
            total += count;
            if (total > expected) throw new InvalidDataException("El PNG supera el tamaño expandido declarado.");
        }
        if (total != expected) throw new InvalidDataException("Datos de imagen incompletos.");
    }
}
