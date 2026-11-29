namespace TileLab.Core.Packing;

public enum FitHeuristic { ShortSide, LongSide, Area }
public enum AtlasOrder { Area, LongestSide, Identifier }
public enum SheetSelection { PreferRegions, WholeImages, Both }
public sealed record PackOptions(int Width = 1024, int Height = 1024, int Padding = 2, int Extrude = 1, int MaxPages = 65536,
    bool PowerOfTwo = true, bool Rotate = false, FitHeuristic Heuristic = FitHeuristic.Area, AtlasOrder Order = AtlasOrder.Area,
    SheetSelection Sheets = SheetSelection.PreferRegions, bool ByGroup = false, bool ByCategory = false,
    IReadOnlyDictionary<string, string>? Together = null, string Platform = "generic")
{
    public static PackOptions FromProfile(Project project, string platform)
    {
        if (project.Profiles?.TryGetValue(platform, out var p) != true || p is null || p.MaxSize.Length != 2)
            throw new InvalidDataException("Perfil de plataforma ausente o inválido: " + platform);
        var options = new PackOptions(p.MaxSize[0], p.MaxSize[1], p.Padding, p.Extrude, PowerOfTwo: p.PowerOfTwo, Rotate: p.Rotate, Platform: platform);
        options.Check();
        return options;
    }
    internal void Check()
    {
        static bool Power(int value) => (value & (value - 1)) == 0;
        if (Width is < 1 or > 16384 || Height is < 1 or > 16384 || MaxPages is < 1 or > 65536 || Padding is < 0 or > 8192 || Extrude < 0 || Extrude > Padding ||
            PowerOfTwo && (!Power(Width) || !Power(Height)) || !Enum.IsDefined(Heuristic) || !Enum.IsDefined(Order) || !Enum.IsDefined(Sheets))
            throw new ArgumentException("Configuración de atlas inválida.");
    }
}
public readonly record struct Box(int X, int Y, int Width, int Height)
{
    public long Area => (long)Width * Height;
    public long Right => (long)X + Width;
    public long Bottom => (long)Y + Height;
    public bool Contains(Box b) => X <= b.X && Y <= b.Y && Right >= b.Right && Bottom >= b.Bottom;
    public bool Intersects(Box b) => X < b.Right && Right > b.X && Y < b.Bottom && Bottom > b.Y;
}
public sealed record PackedRegion(Asset Source, string PageId, Box Content, Box Reserved, int OriginalWidth, int OriginalHeight, bool Rotated)
{
    public string Id => Source.Id;
}
public sealed record AtlasPage(int Index, int Width, int Height, PackedRegion[] Regions)
{
    public string Id => "page-" + Index.ToString(System.Globalization.CultureInfo.InvariantCulture);
    public long Area => (long)Width * Height;
    public long Used => Regions.Sum(r => r.Reserved.Area);
    public long ContentArea => Regions.Sum(r => r.Content.Area);
    public long Free => Area - Used;
    public double Occupancy => (double)Used / Area;
    public long RgbaBytes => Area * 4;
}
public sealed record PackingIssue(string Id, string Message);
public sealed record AtlasPlan(PackOptions Options, AtlasPage[] Pages, Animation[] Animations, int Processed, PackingIssue[] Issues, TimeSpan Elapsed)
{
    public bool Valid => Issues.Length == 0;
    public int Packed => Pages.Sum(p => p.Regions.Length);
    public int Rejected => Issues.Select(i => i.Id).Distinct().Count();
    public long Free => Pages.Sum(p => p.Free);
    public long RgbaBytes => Pages.Sum(p => p.RgbaBytes);
    public double Occupancy => RgbaBytes == 0 ? 0 : (double)Pages.Sum(p => p.Used) / (RgbaBytes / 4);
    public double ContentOccupancy => RgbaBytes == 0 ? 0 : (double)Pages.Sum(p => p.ContentArea) / (RgbaBytes / 4);
}
public interface IAtlasPacker { AtlasPlan Pack(Project project, PackOptions options, CancellationToken token = default); }
