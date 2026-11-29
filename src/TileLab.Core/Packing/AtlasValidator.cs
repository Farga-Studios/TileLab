namespace TileLab.Core.Packing;

public static class AtlasValidator
{
    public static void Check(AtlasPlan plan, CancellationToken token = default)
    {
        plan.Options.Check();
        if (!plan.Valid || plan.Pages.Length > plan.Options.MaxPages || plan.Processed != plan.Packed) throw new InvalidDataException("Plan incompleto.");
        var ids = new HashSet<string>(StringComparer.Ordinal); var bundles = new Dictionary<string, int>();
        for (int i = 0; i < plan.Pages.Length; i++)
        {
            var p = plan.Pages[i]; var bounds = new Box(0, 0, p.Width, p.Height);
            if (p.Index != i || p.Width != plan.Options.Width || p.Height != plan.Options.Height || p.Regions.Length == 0) throw new InvalidDataException("Página inválida.");
            var active = new List<Box>();
            var first = p.Regions[0].Source;
            foreach (var r in p.Regions.OrderBy(r => r.Reserved.X))
            {
                token.ThrowIfCancellationRequested(); var b = r.Reserved; int pad = plan.Options.Padding;
                var c = r.Content; var a = r.Source; var w = a.SourceRect?[2] ?? a.Width; var h = a.SourceRect?[3] ?? a.Height;
                if (!ids.Add(r.Id) || r.PageId != p.Id || !bounds.Contains(b) || c.Width <= 0 || c.Height <= 0 ||
                    (r.OriginalWidth, r.OriginalHeight) != (w, h) || (c.Width, c.Height) != (r.Rotated ? (h, w) : (w, h)) ||
                    r.Rotated && !plan.Options.Rotate || c.X != b.X + pad || c.Y != b.Y + pad || b.Width != c.Width + 2L * pad || b.Height != c.Height + 2L * pad ||
                    plan.Options.ByGroup && a.Group != first.Group || plan.Options.ByCategory && a.Category != first.Category)
                    throw new InvalidDataException("Región inválida: " + r.Id);
                var key = plan.Options.Together?.GetValueOrDefault(r.Id);
                if (!string.IsNullOrEmpty(key)) { if (bundles.TryGetValue(key, out int other) && other != i) throw new InvalidDataException("Conjunto dividido."); bundles[key] = i; }
                active.RemoveAll(x => x.Right <= b.X); if (active.Any(x => x.Intersects(b))) throw new InvalidDataException("Regiones solapadas."); active.Add(b);
            }
        }
        if (plan.Animations.SelectMany(a => a.Frames).Any(f => !ids.Contains(f.Region))) throw new InvalidDataException("Referencia de animación inválida.");
    }
}
