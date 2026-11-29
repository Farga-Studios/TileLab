using TileLab.Core;
using TileLab.Core.Packing;
using Xunit;
namespace TileLab.Tests;

public class MaxRectsTests
{
    [Fact]
    public void NamedPlatformProfileAppliesRectangularLimits()
    {
        var project = Project.Empty with { Profiles = new() { { "android", new([64, 32], true, 2, 1, false, false) } } };
        var options = PackOptions.FromProfile(project, "android");
        Assert.Equal((64, 32, "android"), (options.Width, options.Height, options.Platform));
        Assert.Throws<InvalidDataException>(() => PackOptions.FromProfile(project, "absent"));
    }
    static Asset A(string id, int w, int h) => new(id, id + ".png", Width: w, Height: h, Pivot: [-1, 3], Offset: [2, 1]);
    static AtlasPlan Pack(Asset[] assets, PackOptions? config = null) => new MaxRects().Pack(Project.Empty with { Assets = assets }, config ?? new(64, 64));
    [Fact]
    public void MarginAndExtrusion()
    {
        var r = Pack([A("a", 60, 60)]); var page = Assert.Single(r.Pages); var region = Assert.Single(page.Regions);
        Assert.Equal(new Box(0, 0, 64, 64), region.Reserved); Assert.Equal(new Box(2, 2, 60, 60), region.Content); Assert.Equal(0, page.Free);
        Assert.Equal(16384, r.RgbaBytes); Assert.Equal(1, r.Occupancy); Assert.Equal(new double[] { -1, 3 }, region.Source.Pivot);
    }
    [Fact]
    public void MultipageAndLimit()
    {
        var a = new[] { A("a", 60, 60), A("b", 40, 40) }; Assert.Equal(2, Pack(a).Pages.Length);
        var invalid = Pack(a, new(64, 64, MaxPages: 1)); Assert.False(invalid.Valid); Assert.Empty(invalid.Pages); Assert.Single(invalid.Issues);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(int.MaxValue)]
    [InlineData(61)]
    public void Unpackable(int width) => Assert.False(Pack([A("x", width, 1)]).Valid);
    [Fact]
    public void InvalidConfig()
    {
        Assert.Throws<ArgumentException>(() => Pack([], new(25, 17))); Assert.Throws<ArgumentException>(() => Pack([], new(Extrude: 3)));
        Assert.Throws<ArgumentException>(() => Pack([], new(MaxPages: 0)));
    }
    [Fact]
    public void RectangleCanRotate()
    {
        var a = new[] { A("x", 26, 50) }; Assert.False(Pack(a, new(64, 32)).Valid);
        var r = Assert.Single(Assert.Single(Pack(a, new(64, 32, Rotate: true)).Pages).Regions);
        Assert.True(r.Rotated); Assert.Equal((50, 26), (r.Content.Width, r.Content.Height)); Assert.Equal(26, r.OriginalWidth);
    }
    [Theory]
    [InlineData(FitHeuristic.ShortSide)]
    [InlineData(FitHeuristic.LongSide)]
    [InlineData(FitHeuristic.Area)]
    public void PermutationDoesNotChangeLayout(FitHeuristic heuristic)
    {
        var rng = new Random(912); var a = Enumerable.Range(0, 300).Select(i => A("tile" + i, rng.Next(1, 58), rng.Next(1, 58))).ToArray();
        var o = new PackOptions(128, 64, Heuristic: heuristic, Rotate: true); var one = Pack(a, o); var two = Pack(a.Reverse().ToArray(), o);
        Assert.True(one.Valid); AtlasValidator.Check(one);
        Assert.Equal(one.Pages.SelectMany(p => p.Regions), two.Pages.SelectMany(p => p.Regions));
    }
    [Fact]
    public void SheetPolicyAndClip()
    {
        var sheet = A("sheet", 32, 32); var cell = sheet with { Id = "cell", SourceRect = [0, 0, 8, 8] };
        var p = Project.Empty with { Assets = [sheet, cell], Animations = [new("clip", [new("cell", 40), new("cell", 80)])] };
        var packer = new MaxRects(); var plan = packer.Pack(p, new()); Assert.Equal(1, plan.Packed);
        Assert.Equal(2, plan.Animations[0].Frames.Length); Assert.Equal("cell", plan.Pages[0].Regions[0].Id);
        Assert.Equal(2, packer.Pack(p, new(Sheets: SheetSelection.Both)).Packed);
        Assert.Equal("sheet", packer.Pack(p, new(Sheets: SheetSelection.WholeImages)).Pages[0].Regions[0].Id);
    }
    [Fact]
    public void GroupsAndBundles()
    {
        var a = A("a", 8, 8); var b = A("b", 8, 8) with { Group = "other" };
        Assert.Equal(2, Pack([a, b], new(ByGroup: true)).Pages.Length);
        Dictionary<string, string> rules = new() { { "a", "t" }, { "b", "t" } };
        Assert.False(Pack([a, b], new(ByGroup: true, Together: rules)).Valid);
        Assert.Single(Pack([a, b], new(Together: rules)).Pages);
    }
    [Fact]
    public void ValidatorDetectsAlteredPlacement()
    {
        var p = Pack([A("first", 8, 8), A("second", 8, 8)]); var page = p.Pages[0]; var one = page.Regions[0]; var two = page.Regions[1];
        var broken = p with { Pages = [page with { Regions = [one, two with { Content = one.Content, Reserved = one.Reserved }] }] };
        Assert.Throws<InvalidDataException>(() => AtlasValidator.Check(broken));
    }
    [Fact] public void Cancellation() => Assert.Throws<OperationCanceledException>(() => new MaxRects().Pack(Project.Empty, new(), new(true)));
}
