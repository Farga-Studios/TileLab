using System.Diagnostics;




using System.Security.Cryptography;
using SkiaSharp;
using StbImageSharp;
using StbImageWriteSharp;

// Un proceso por códec para aislar el pico residente de cada códec.
if (args.Length < 2) throw new ArgumentException("Uso: CodecBench preparar|skia|managed directorio");
var root = Path.GetFullPath(args[1]);
if (args[0] == "preparar")
{
    Directory.CreateDirectory(root);
    foreach (int size in new[] { 32, 2048, 4096 })
    {
        var pixels = new byte[size * size * 4];
        for (int i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = (byte)(i / 4);
            pixels[i + 1] = (byte)(i / 4 / size);
            pixels[i + 2] = 173;
            pixels[i + 3] = (byte)(i / 4 % 4 * 85);
        }

        var path = Path.Combine(root, size + ".png");
        using (var stream = File.Create(path)) new ImageWriter().WritePng(pixels, size, size, StbImageWriteSharp.ColorComponents.RedGreenBlueAlpha, stream);
        File.WriteAllText(path + ".sha256", Convert.ToHexString(SHA256.HashData(pixels)));
    }
    return;
}
foreach (var path in Directory.GetFiles(root, "*.png").Order(StringComparer.Ordinal))
{
    var input = File.ReadAllBytes(path);
    var expected = File.ReadAllText(path + ".sha256");
    for (int pass = 0; pass < 4; pass++)
    {
        long before = GC.GetTotalAllocatedBytes(true);
        var timer = Stopwatch.StartNew();
        byte[] pixels;
        byte[] encoded;
        if (args[0] == "managed")
        {
            var image = ImageResult.FromMemory(input, StbImageSharp.ColorComponents.RedGreenBlueAlpha);
            pixels = image.Data;

            var decode = timer.Elapsed.TotalMilliseconds;
            using var output = new MemoryStream();
            new ImageWriter().WritePng(pixels, image.Width, image.Height, StbImageWriteSharp.ColorComponents.RedGreenBlueAlpha, output);
            encoded = output.ToArray();
            Report(decode);
        }
        else
        {
            using var data = SKData.CreateCopy(input);
            using var codec = SKCodec.Create(data);
            var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
            using var bitmap = new SKBitmap(info);
            if (codec.GetPixels(info, bitmap.GetPixels()) != SKCodecResult.Success) throw new InvalidDataException();
            pixels = bitmap.Bytes;
            var decode = timer.Elapsed.TotalMilliseconds;
            using var image = SKImage.FromBitmap(bitmap);
            using var output = image.Encode(SKEncodedImageFormat.Png, 100);
            encoded = output.ToArray();
            Report(decode);
        }
        void Report(double decode)
        {
            timer.Stop();
            var allocated = GC.GetTotalAllocatedBytes(false) - before;
            var roundtrip = ImageResult.FromMemory(encoded, StbImageSharp.ColorComponents.RedGreenBlueAlpha);
            var restored = roundtrip.Data;

            var exact = expected == Convert.ToHexString(SHA256.HashData(pixels)) && pixels.SequenceEqual(restored);
            if (pass > 0) Console.WriteLine(FormattableString.Invariant($"{args[0]},{Path.GetFileName(path)},{pass},{decode:F2},{timer.Elapsed.TotalMilliseconds - decode:F2},{allocated},{Process.GetCurrentProcess().PeakWorkingSet64},{exact}"));
        }
    }
}
