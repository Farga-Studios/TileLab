using System.Buffers.Binary;
using StbImageSharp;

namespace TileLab.Infrastructure;

public static class PngReader
{
    private static readonly uint[] Table = Enumerable.Range(0, 256).Select(i =>
    {
        uint value = (uint)i;
        for (int b = 0; b < 8; b++) value = (value & 1) == 0 ? value >> 1 : (value >> 1) ^ 0xedb88320u;
        return value;
    }).ToArray();
    public static (int Width, int Height) Inspect(byte[] bytes, CancellationToken token)
    {
        if (bytes.Length < 33 || !bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ||
            !bytes.AsSpan(12, 4).SequenceEqual("IHDR"u8) || Number(bytes, 8) != 13)
            throw new InvalidDataException("Cabecera PNG inválida.");
        var width = Number(bytes, 16);
        var height = Number(bytes, 20);
        if (width is < 1 or > 8192 || height is < 1 or > 8192 || (long)width * height > 16777216)
            throw new InvalidDataException("PNG fuera del presupuesto de 16 Mpx.");
        var blocks = new List<ArraySegment<byte>>();
        int pos = 8;
        bool ended = false;
        while (pos <= bytes.Length - 12)
        {
            token.ThrowIfCancellationRequested();
            int len = Number(bytes, pos);
            if (len < 0 || len > bytes.Length - pos - 12) throw new InvalidDataException("Bloque PNG truncado.");
            uint crc = uint.MaxValue;
            for (int i = pos + 4; i < pos + 8 + len; i++)
            {
                if ((i & 65535) == 0) token.ThrowIfCancellationRequested();
                crc = Table[(crc ^ bytes[i]) & 255] ^ (crc >> 8);
            }
            if (~crc != (uint)Number(bytes, pos + 8 + len)) throw new InvalidDataException("CRC de PNG incorrecto.");
            if (bytes.AsSpan(pos + 4, 4).SequenceEqual("IDAT"u8))
            {
                if (blocks.Count >= 65536) throw new InvalidDataException("Demasiados bloques IDAT.");
                blocks.Add(new(bytes, pos + 8, len));
            }
            ended = bytes.AsSpan(pos + 4, 4).SequenceEqual("IEND"u8);
            if (ended && len != 0) throw new InvalidDataException("IEND inválido.");
            pos += 12 + len;
            if (ended) break;
        }
        if (!ended || pos != bytes.Length) throw new InvalidDataException("Final de PNG inválido.");
        PngInflation.Verify(bytes, blocks, width, height, token);
        try
        {
            var image = ImageResult.FromMemory(bytes, ColorComponents.RedGreenBlueAlpha);
            if (image.Width != width || image.Height != height) throw new InvalidDataException("Dimensiones incoherentes.");
        }
        catch (Exception e) when (e is not OutOfMemoryException and not OperationCanceledException)
        { throw new InvalidDataException("Datos de imagen PNG inválidos.", e); }
        token.ThrowIfCancellationRequested();
        return (width, height);
    }
    private static int Number(byte[] bytes, int offset) => BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(offset));
}
