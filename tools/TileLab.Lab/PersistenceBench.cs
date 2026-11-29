using System.Diagnostics;
using System.IO.Compression;
using StbImageWriteSharp;
using TileLab.Core;
using TileLab.Infrastructure;
namespace TileLab.Lab;

internal static class PersistenceBench
{
    public static async Task Run()
    {
        var dir = Directory.CreateTempSubdirectory("TileLab-medicion-");
        try
        {
            Console.WriteLine("caso,png,bytes,crear_ms,abrir_ms,metadatos_ms,pico_proceso_MiB,deflate_bytes,deflate_ms,cancelar_ms");
            foreach (var (name, size, count) in new[] { ("pequeño", 128, 2), ("mediano", 1024, 8), ("grande", 2048, 16) })
            {
                string src = Path.Combine(dir.FullName, name); Directory.CreateDirectory(src);
                var random = new Random(1101);
                for (int i = 0; i < count; i++)
                {
                    var rgba = new byte[size * size * 4]; random.NextBytes(rgba);
                    using var f = File.Create(Path.Combine(src, i + ".png")); new ImageWriter().WritePng(rgba, size, size, ColorComponents.RedGreenBlueAlpha, f);
                }
                string target = src + ".tlproj"; using var s = new NativeProject(dir.FullName);
                var p = await new Catalog(s.CatalogFile).Import(Project.Empty, src, "sprite", "g", default);
                var timer = Stopwatch.StartNew(); await s.Save(target, p, null); double first = timer.Elapsed.TotalMilliseconds;
                timer.Restart(); using var opened = await NativeProject.Open(target, storage: dir.FullName); double open = timer.Elapsed.TotalMilliseconds;
                timer.Restart(); await opened.Save(target, opened.Data with { Assets = opened.Data.Assets.Select(a => a with { Category = "tile" }).ToArray() }, opened.Revision);
                double meta = timer.Elapsed.TotalMilliseconds;
                var alternative = target + ".zip"; timer.Restart();
                using (var from = ZipFile.OpenRead(target)) using (var to = ZipFile.Open(alternative, ZipArchiveMode.Create))
                    foreach (var e in from.Entries) { using var input = e.Open(); using var output = to.CreateEntry(e.FullName, CompressionLevel.Fastest).Open(); await input.CopyToAsync(output); }
                double deflate = timer.Elapsed.TotalMilliseconds; timer.Restart();
                using var cancel = new CancellationTokenSource(); cancel.CancelAfter(1); string original = opened.Revision!;
                try { await opened.Save(target, opened.Data, original, cancel.Token); throw new Exception("Se esperaba cancelación."); } catch (OperationCanceledException) { }
                double elapsed = timer.Elapsed.TotalMilliseconds; if (await NativeProject.Digest(target) != original) throw new Exception("Guardado parcial");
                Console.WriteLine($"{name},{count},{new FileInfo(target).Length},{first:F1},{open:F1},{meta:F1},{Process.GetCurrentProcess().PeakWorkingSet64 / 1048576},{new FileInfo(alternative).Length},{deflate:F1},{elapsed:F1}");
            }
        }
        finally { dir.Delete(true); }
    }
}
