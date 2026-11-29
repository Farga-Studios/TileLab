using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using TileLab.Core;
using TileLab.Core.Packing;
using TileLab.Infrastructure;
namespace TileLab.Lab;

internal static class PackingBench
{
    internal static async Task Inspect(string file, string profileOrSize, FitHeuristic heuristic)
    {
        using var session = await Load(file);
        var options = int.TryParse(profileOrSize, out int size)
    ? new PackOptions(Width: size, Height: size, Heuristic: heuristic)
    : PackOptions.FromProfile(session.Data, profileOrSize) with { Heuristic = heuristic };
        var plan = new MaxRects().Pack(session.Data, options);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            plan.Valid,
            plan.Options,
            plan.Processed,
            plan.Packed,
            plan.Rejected,
            plan.Issues,
            plan.Elapsed,
            plan.Occupancy,
            plan.ContentOccupancy,
            plan.RgbaBytes,
            plan.Free,
            plan.Pages,
            plan.Animations
        }, new JsonSerializerOptions { WriteIndented = true }));
        if (!plan.Valid) Environment.ExitCode = 2;
    }
    private static Task<NativeProject> Load(string path) => path.EndsWith(".tlproj", StringComparison.OrdinalIgnoreCase) ? NativeProject.Open(path) : NativeProject.FromLegacy(path);
    internal static void Synthetic()
    {
        Console.WriteLine("caso,n,heuristica,paginas,contenido_pct,reserva_pct,ms,libre_px,rgba_bytes,rechazados,pico_MiB,reserva_pct_por_pagina");
        foreach (int n in new[] { 100, 1000, 5000, 10000 })
            foreach (string kind in new[] { "uniforme", "mixto", "diminuto", "grande", "adverso", "aleatorio" })
            {
                var rng = new Random(2202); var values = new Asset[n];
                for (int i = 0; i < n; i++)
                {
                    var (w, h) = kind switch
                    {
                        "uniforme" => (32, 32),
                        "mixto" => ((i % 9 + 1) * 13, (i % 5 + 1) * 19),
                        "diminuto" => (1 + i % 3, 1 + i % 4),
                        "grande" => (960 + i % 40, 960 + i % 32),
                        "adverso" => i % 2 == 0 ? (510, 18) : (18, 510),
                        _ => (rng.Next(1, 192), rng.Next(1, 192))
                    };
                    values[i] = new("r" + i.ToString("D5"), "source.png", Width: w, Height: h);
                }
                var p = Project.Empty with { Assets = values }; foreach (var h in Enum.GetValues<FitHeuristic>()) Measure(kind, p, new(Heuristic: h));
            }
    }
    internal static async Task Real(string[] files)
    {
        Console.WriteLine("caso,n,heuristica,paginas,contenido_pct,reserva_pct,ms,libre_px,rgba_bytes,rechazados,pico_MiB,reserva_pct_por_pagina");
        foreach (string file in files)
        {
            using var s = await Load(file);
            foreach (int size in new[] { 512, 1024, 2048, 4096 }) Measure(Path.GetFileNameWithoutExtension(file) + "-" + size, s.Data, new(Width: size, Height: size));
        }
    }
    private static void Measure(string kind, Project project, PackOptions o)
    {
        var p = new MaxRects().Pack(project, o);
        var pages = string.Join(";", p.Pages.Select(page => (page.Occupancy * 100).ToString("F3", CultureInfo.InvariantCulture)));
        Console.WriteLine($"{kind},{p.Processed},{o.Heuristic},{p.Pages.Length},{p.ContentOccupancy * 100:F3},{p.Occupancy * 100:F3},{p.Elapsed.TotalMilliseconds:F2},{p.Free},{p.RgbaBytes},{p.Rejected},{Process.GetCurrentProcess().PeakWorkingSet64 / 1048576},{pages}");
    }
}
