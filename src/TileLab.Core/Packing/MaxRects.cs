using System.Diagnostics;
namespace TileLab.Core.Packing;

public sealed class MaxRects : IAtlasPacker
{
    private sealed record Candidate(Asset Asset, int Width, int Height);
    private sealed record PoolKey(string Group, string Category, string Bundle);
    public AtlasPlan Pack(Project project, PackOptions options, CancellationToken token = default)
    {
        var watch = Stopwatch.StartNew(); token.ThrowIfCancellationRequested(); options.Check(); project.Validate();
        var hasRegions = project.Assets.Where(a => a.SourceRect != null).Select(a => a.Path).ToHashSet(StringComparer.Ordinal);
        var selected = project.Assets.Where(a => options.Sheets switch
        {
            SheetSelection.PreferRegions => a.SourceRect != null || !hasRegions.Contains(a.Path),
            SheetSelection.WholeImages => a.SourceRect == null,
            _ => true
        }).Select(a => new Candidate(a, a.SourceRect?[2] ?? a.Width, a.SourceRect?[3] ?? a.Height)).ToArray();
        var issues = new List<PackingIssue>(); var pages = new List<PageBuilder>();
        var groups = selected.GroupBy(c => new PoolKey(options.ByGroup ? c.Asset.Group : "", options.ByCategory ? c.Asset.Category : "",
            options.Together?.GetValueOrDefault(c.Asset.Id) ?? "")).OrderBy(g => g.Key.Group, StringComparer.Ordinal)
            .ThenBy(g => g.Key.Category, StringComparer.Ordinal).ThenBy(g => g.Key.Bundle, StringComparer.Ordinal).ToArray();
        var bundleKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var group in groups)
        {
            token.ThrowIfCancellationRequested();
            var first = pages.Count; var starts = new Dictionary<(int, int), int>();
            if (group.Key.Bundle.Length > 0 && !bundleKeys.Add(group.Key.Bundle))
            {
                issues.Add(new(group.First().Asset.Id, "Agrupación incompatible con las reglas de separación.")); continue;
            }
            var sorted = group.OrderByDescending(c => options.Order switch
            {
                AtlasOrder.Area => (long)c.Width * c.Height,
                AtlasOrder.LongestSide => Math.Max(c.Width, c.Height),
                _ => 0
            }).ThenByDescending(c => options.Order == AtlasOrder.Identifier ? 0 : Math.Max(c.Width, c.Height))
                .ThenBy(c => c.Asset.Id, StringComparer.Ordinal);
            foreach (var c in sorted)
            {
                token.ThrowIfCancellationRequested();
                long width = (long)c.Width + 2 * options.Padding, height = (long)c.Height + 2 * options.Padding;
                if (c.Width <= 0 || c.Height <= 0 || !(width <= options.Width && height <= options.Height || options.Rotate && height <= options.Width && width <= options.Height))
                {
                    issues.Add(new(c.Asset.Id, "Dimensiones incompatibles con la página y el margen.")); continue;
                }
                int w = (int)width, h = (int)height;
                // Una página que dejó de admitir este tamaño tampoco podrá admitirlo más adelante.
                int index = starts.GetValueOrDefault((w, h), first);
                while (index < pages.Count && !pages[index].Place(c.Asset, w, h, options, token)) index++;
                if (index == pages.Count)
                {
                    if (index >= options.MaxPages || group.Key.Bundle.Length > 0 && index > first) { issues.Add(new(c.Asset.Id, "Límite de páginas o conjunto inseparable.")); continue; }
                    var next = new PageBuilder(index, options); pages.Add(next);
                    if (!next.Place(c.Asset, w, h, options, token)) throw new InvalidOperationException("Página vacía incompatible.");
                }
                starts[(w, h)] = index;
            }
        }
        var chosen = selected.Select(c => c.Asset.Id).ToHashSet(StringComparer.Ordinal);
        var animations = (project.Animations ?? []).Where(a => a.Frames.All(f => chosen.Contains(f.Region))).ToArray();
        var plan = new AtlasPlan(options, issues.Count == 0 ? pages.Select(p => p.Finish(options)).ToArray() : [],
            issues.Count == 0 ? animations : [], selected.Length, issues.ToArray(), watch.Elapsed);
        if (plan.Valid) AtlasValidator.Check(plan, token);
        return plan with { Elapsed = watch.Elapsed };
    }
    private sealed class PageBuilder(int index, PackOptions options)
    {
        private List<Box> free = [new(0, 0, options.Width, options.Height)];
        private readonly List<PackedRegion> placed = [];
        internal bool Place(Asset asset, int w, int h, PackOptions o, CancellationToken token)
        {
            (long, long, int, int, bool)? best = null; Box used = default;
            void Score(Box f, int width, int height, bool rotated)
            {
                int dx = f.Width - width, dy = f.Height - height; if (dx < 0 || dy < 0) return;
                int small = Math.Min(dx, dy), large = Math.Max(dx, dy);
                long a = o.Heuristic switch { FitHeuristic.ShortSide => small, FitHeuristic.LongSide => large, _ => f.Area - (long)width * height };
                long b = o.Heuristic == FitHeuristic.ShortSide ? large : small;
                var score = (a, b, f.Y, f.X, rotated);
                if (best == null || score.CompareTo(best.Value) < 0) { best = score; used = new(f.X, f.Y, width, height); }
            }
            foreach (var f in free) { Score(f, w, h, false); if (o.Rotate && w != h) Score(f, h, w, true); }
            if (best == null) return false;
            var next = new List<Box>(); var pieces = new List<Box>();
            foreach (var f in free)
            {
                if (!f.Intersects(used)) { next.Add(f); continue; }
                if (used.X > f.X) pieces.Add(f with { Width = used.X - f.X });
                if (used.Y > f.Y) pieces.Add(f with { Height = used.Y - f.Y });
                if (used.Right < f.Right) pieces.Add(new((int)used.Right, f.Y, (int)(f.Right - used.Right), f.Height));
                if (used.Bottom < f.Bottom) pieces.Add(new(f.X, (int)used.Bottom, f.Width, (int)(f.Bottom - used.Bottom)));
            }
            foreach (var piece in pieces)
            {
                token.ThrowIfCancellationRequested();
                if (next.Any(f => f.Contains(piece))) continue;
                next.RemoveAll(piece.Contains); next.Add(piece);
            }
            free = next; int pad = o.Padding;
            var content = new Box(used.X + pad, used.Y + pad, used.Width - 2 * pad, used.Height - 2 * pad);
            placed.Add(new(asset, "page-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture), content, used, w - 2 * pad, h - 2 * pad, best.Value.Item5)); return true;
        }
        internal AtlasPage Finish(PackOptions o) => new(index, o.Width, o.Height, placed.ToArray());
    }
}
