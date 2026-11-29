using System.Text.Json;
using TileLab.Core;
using TileLab.Infrastructure;
using Xunit;

namespace TileLab.Tests;

public sealed class CatalogTests : IDisposable
{
    private readonly DirectoryInfo temp = Directory.CreateTempSubdirectory("TileLab-test-");
    private string FileAt(string name) => Path.Combine(temp.FullName, name);
    private string ProjectPath => FileAt("catalog.tilelab.json");
    private static byte[] Sample => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "fixture.png"));
    public void Dispose() => temp.Delete(true);
    private string Put(string name, byte[] data)
    {
        var path = FileAt(name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, data);
        return path;
    }
    [Fact]
    public async Task RecursiveImportIsRepeatableAndPreservesSources()
    {
        var sample = Sample;
        Put("art/z.png", sample); Put("art/nested/a.PNG", sample); Put("art/private/x.png", sample);
        var catalog = new Catalog(ProjectPath);
        var input = Project.Empty with { Filters = new(["**/*.png"], ["private/**"]) };
        var result = await catalog.Import(input, FileAt("art"), "sheet", "zone-a", default);
        Assert.Equal(new[] { "art/nested/a", "art/z" }, result.Assets.Select(a => a.Id));
        Assert.All(result.Assets, a => { Assert.Equal(32, a.Width); Assert.Equal("zone-a", a.Group); Assert.Equal(ProjectStore.Hash(sample), a.Sha256); });
        Assert.Equal(ProjectJson.Write(result), ProjectJson.Write(await catalog.Import(result, FileAt("art"), "sheet", "zone-a", default)));
        Assert.Equal(sample, File.ReadAllBytes(FileAt("art/z.png")));
        Assert.Empty(await catalog.Diagnose(result, default));
        File.Delete(FileAt("art/z.png"));
        Assert.Single(await catalog.Diagnose(result, default));
    }
    [Fact]
    public async Task ExternalIdenticalSourcesKeepSeparateLogicalIds()
    {
        Directory.CreateDirectory(FileAt("project"));
        Put("external/a.png", Sample); Put("external/b.png", Sample);
        var catalog = new Catalog(FileAt("project/p.tilelab.json"));
        var p = await catalog.Import(Project.Empty, FileAt("external"), "sprite", "common", default);
        Assert.Equal(2, p.Assets.Length);
        Assert.Equal(p.Assets[0].Path, p.Assets[1].Path);
        Assert.Empty(await catalog.Diagnose(p, default));
        Assert.Equal(ProjectJson.Write(p), ProjectJson.Write(await catalog.Import(p, FileAt("external"), "sprite", "common", default)));
    }
    [Fact]
    public async Task ExplicitIdSurvivesRefresh()
    {
        var catalog = new Catalog(ProjectPath);
        var png = Put("apple.png", Sample);
        var p = Project.Empty with { Assets = [new("fixed", "apple.png", "area")] };
        var a = Assert.Single((await catalog.Import(p, png, "sprite", "default", default)).Assets);
        Assert.Equal("fixed", a.Id); Assert.Equal("area", a.Group);
    }
    [Fact]
    public async Task SaveDetectsStaleRevisionAndPreservesBackup()
    {
        var first = await ProjectStore.Save(ProjectPath, Project.Empty, null);
        var second = Project.Empty with { Assets = [new("a", "a.png")] };
        await ProjectStore.Save(ProjectPath, second, first);
        Assert.Equal(first, (await ProjectStore.Open(ProjectPath + ".bak")).Revision);
        await Assert.ThrowsAsync<IOException>(() => ProjectStore.Save(ProjectPath, Project.Empty, first));
        Assert.Equal("a", Assert.Single((await ProjectStore.Open(ProjectPath)).Project.Assets).Id);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ProjectStore.Save(ProjectPath, second, first, new(true)));
    }
    [Fact]
    public async Task InvalidAndCancelledImportPreserveCatalog()
    {
        var bytes = Sample; bytes[^8] ^= 1;
        var path = Put("broken.png", bytes); var c = new Catalog(ProjectPath);
        await Assert.ThrowsAsync<InvalidDataException>(() => c.Import(Project.Empty, path, "sprite", "g", default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => c.Import(Project.Empty, path, "sprite", "g", new(true)));
        Assert.Equal(bytes, File.ReadAllBytes(path));
    }
    [Fact]
    public async Task SpriteExportPreservesRepeatedFramesAndBakedAnchors()
    {
        Put("sheet.png", Sample);
        var id = Guid.NewGuid();
        var doc = new
        {
            schema_version = 1,
            sheet_id = id,
            frames = new[] { new { cell = 0, file = "sheet.png", x = 0, y = 0, width = 16, height = 16, anchor_x = -3, anchor_y = 5, offset_x = 4, offset_baked = true } },
            animations = new[] { new { id = Guid.NewGuid(), tracks = new[] { new { direction = "N", frames = new[] { new { cell = 0, duration_ms = 83.333 }, new { cell = 0, duration_ms = 125.0 } } } } } }
        };
        var p = await SpriteImport.Read(Project.Empty, ProjectPath, Put("sprites.json", JsonSerializer.SerializeToUtf8Bytes(doc)), default);
        Assert.Equal(new double[] { -3, 5 }, Assert.Single(p.Assets).Pivot);
        Assert.Equal(new[] { 83, 125 }, Assert.Single(p.Animations!).Frames.Select(f => f.DurationMs));
    }
    [Fact]
    public async Task SpriteProjectSevenImportsGridAndTracks()
    {
        var id = Guid.NewGuid(); var frame = Guid.NewGuid(); var png = Sample;
        Put("sources/" + id.ToString("N") + ".png", png);
        var doc = new
        {
            schema_version = 7,
            assets = new[] { new { id, sha256 = ProjectStore.Hash(png), width = 32, height = 32, cell_width = 16, cell_height = 16 } },
            animation_data = new { frames = new[] { new { id = frame, sheet_id = id, cell = 2 } }, clips = new[] { new { id = Guid.NewGuid(), tracks = new[] { new { direction = "N", frame_ids = new[] { frame }, fps = 8 } } } } }
        };
        var p = await SpriteImport.Read(Project.Empty, ProjectPath, Put("project.spritelab.json", JsonSerializer.SerializeToUtf8Bytes(doc)), default);
        Assert.Equal(5, p.Assets.Length);
        Assert.Equal(id.ToString("N") + "/2", Assert.Single(Assert.Single(p.Animations!).Frames).Region);
    }
}
