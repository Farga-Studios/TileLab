using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using TileLab.Core;
using Xunit;

namespace TileLab.Tests;

public class ContractTests
{
    private static string Example(int index)
    {
        var doc = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "FORMATOS.md"));
        return Regex.Matches(doc, @"```json\s*(.*?)\s*```", RegexOptions.Singleline)[index].Groups[1].Value;
    }
    [Fact]
    public void DocumentedProjectRoundTripsWithOptionalFields()
    {
        var doc = JsonNode.Parse(Example(0))!;
        doc["extensions"] = JsonNode.Parse("""{"org.example":{"weight":0.25}}""");
        var bytes = Encoding.UTF8.GetBytes(doc.ToJsonString());
        var p = ProjectJson.Read(bytes);
        var again = ProjectJson.Read(ProjectJson.Write(p));
        Assert.Equal("hero/idle", Assert.Single(again.Assets).Id);
        Assert.Equal(120, Assert.Single(Assert.Single(again.Animations!).Frames).DurationMs);
        Assert.Equal(1024, again.Profiles!["android"].MaxSize[0]);
        Assert.Equal(0.25, again.Extensions!["org.example"].GetProperty("weight").GetDouble());
        Assert.Equal(ProjectJson.Write(again), ProjectJson.Write(p));
    }
    public sealed record Page(string Id, int[] Size, Dictionary<string, string> Channels);
    public sealed record Region(string Id, string Group, string Page, int[] Rect, int[] SourceSize, int[] TrimOffset, double[] Pivot, int Rotation);
    public sealed record Atlas(string Format, int SchemaVersion, string Profile, string AlphaMode, Page[] Pages, Region[] Regions, Animation[] Animations);
    [Fact]
    public void DocumentedAtlasRoundTripsAndReferencesResolve()
    {
        var json = Example(1); var a = JsonSerializer.Deserialize<Atlas>(json, ProjectJson.Options)!;
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(json), JsonSerializer.SerializeToNode(a, ProjectJson.Options)));
        Assert.Equal(("tilelab.atlas", 1, "straight"), (a.Format, a.SchemaVersion, a.AlphaMode));
        var r = Assert.Single(a.Regions); var page = Assert.Single(a.Pages);
        Assert.Equal(page.Id, r.Page); Assert.True(r.Rect[0] + r.Rect[2] <= page.Size[0]);
        Assert.Equal(r.Id, Assert.Single(Assert.Single(a.Animations).Frames).Region);
        Assert.Equal(new double[] { 5, 13 }, r.Pivot.Zip(r.TrimOffset, (p, o) => p - o).ToArray());
    }
    [Theory]
    [InlineData("../a.png")]
    [InlineData("/x")]
    [InlineData("C:/x")]
    [InlineData("a\\x")]
    public void UnsafePathsAreRejected(string value) => Assert.Throws<InvalidDataException>(() =>
        ProjectJson.Write(Project.Empty with { Assets = [new("x", value)] }));
    [Fact]
    public void RejectsDuplicateIdsAndUnknownVersion()
    {
        Assert.Throws<InvalidDataException>(() => ProjectJson.Write(Project.Empty with { Assets = [new("A", "a.png"), new("a", "b.png")] }));
        Assert.Throws<InvalidDataException>(() => ProjectJson.Read("""{"format":"tilelab.project","schemaVersion":2,"assets":[]}"""u8));
    }
}
