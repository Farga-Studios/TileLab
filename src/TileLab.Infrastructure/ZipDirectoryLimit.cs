using System.Buffers.Binary;
namespace TileLab.Infrastructure;

// Limita el directorio central antes de que ZipArchive materialice su colección de entradas.
internal static class ZipDirectoryLimit
{
    public static void Check(Stream input)
    {
        var length = input.Length;
        if (length < 22) throw new InvalidDataException("ZIP truncado.");
        var tail = new byte[(int)Math.Min(length, 65557)]; input.Position = length - tail.Length; input.ReadExactly(tail); input.Position = 0;
        for (int i = tail.Length - 22; i >= 0; i--)
        {
            var e = tail.AsSpan(i);
            if (BinaryPrimitives.ReadUInt32LittleEndian(e) != 0x06054b50 || BinaryPrimitives.ReadUInt16LittleEndian(e[20..]) + 22 != e.Length) continue;
            var count = BinaryPrimitives.ReadUInt16LittleEndian(e[10..]);
            var size = BinaryPrimitives.ReadUInt32LittleEndian(e[12..]); var start = BinaryPrimitives.ReadUInt32LittleEndian(e[16..]);
            if (BinaryPrimitives.ReadUInt32LittleEndian(e[4..]) != 0 || count is < 2 or > 60002 || size > 12 * 1024 * 1024 ||
                (long)start + size != length - e.Length) break;
            return;
        }
        throw new InvalidDataException("Directorio ZIP inválido o fuera del límite de TL1.1.");
    }
}
