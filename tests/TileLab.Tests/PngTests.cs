using System.Buffers.Binary;
using System.IO.Compression;
using TileLab.Infrastructure;
using Xunit;

namespace TileLab.Tests;

public class PngTests
{
    [Theory]
    [InlineData(0, 1, false)]
    [InlineData(0, 16, false)]
    [InlineData(3, 1, false)]
    [InlineData(6, 8, true)]
    [InlineData(6, 16, false)]
    public void ReadsHeterogeneousFormats(int type, int depth, bool interlaced)
    {
        var png = Make(type, depth, interlaced);
        Assert.Equal((1, 1), PngReader.Inspect(png, default));
    }
    [Fact]
    public void RejectsExcessInflatedDataBeforeDecode()
    {
        Assert.Throws<InvalidDataException>(() => PngReader.Inspect(Make(6, 8, false, 128), default));
    }
    private static byte[] Make(int type, int depth, bool interlaced, int extra = 0)
    {
        using var stream = new MemoryStream();
        stream.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Block(string name, byte[] data)
        {
            Span<byte> number = stackalloc byte[4];
            BinaryPrimitives.WriteInt32BigEndian(number, data.Length); stream.Write(number);
            var body = System.Text.Encoding.ASCII.GetBytes(name).Concat(data).ToArray();
            stream.Write(body);
            uint crc = uint.MaxValue;
            foreach (var value in body)
            {
                crc ^= value;
                for (int b = 0; b < 8; b++) crc = (crc & 1) == 0 ? crc >> 1 : (crc >> 1) ^ 0xedb88320;
            }
            BinaryPrimitives.WriteUInt32BigEndian(number, ~crc); stream.Write(number);
        }
        Block("IHDR", [0, 0, 0, 1, 0, 0, 0, 1, (byte)depth, (byte)type, 0, 0, (byte)(interlaced ? 1 : 0)]);
        if (type == 3) Block("PLTE", [100, 200, 250]);
        using var encoded = new MemoryStream();
        using (var z = new ZLibStream(encoded, CompressionLevel.Fastest, true))
            z.Write(new byte[1 + ((type == 6 ? 4 : 1) * depth + 7) / 8 + extra]);
        Block("IDAT", encoded.ToArray()); Block("IEND", []);
        return stream.ToArray();
    }
}
