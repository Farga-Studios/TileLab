using System.IO.Compression;
using System.Text.Json;
using TileLab.App;
using TileLab.Core;
using TileLab.Infrastructure;
using Xunit;
namespace TileLab.Tests;

public sealed class NativeTests : IDisposable
{
    readonly DirectoryInfo dir = Directory.CreateTempSubdirectory("TileLab-native-");
    string Home => Path.Combine(dir.FullName, "local");
    string FileName => Path.Combine(dir.FullName, "Zona á.tlproj");
    [Fact]
    public async Task CrashDraftIsDiscoverableOnlyWhenOwnerIsGone()
    {
        using (var s = new NativeProject(Home))
        {
            await s.Checkpoint(Project.Empty);
            Assert.Empty(NativeProject.InterruptedDrafts(Home));
        }
        var draft = Assert.Single(NativeProject.InterruptedDrafts(Home));
        using var recovered = await NativeProject.Open(draft, storage: Home);
        Assert.Empty(recovered.Data.Assets);
    }
    public void Dispose() => dir.Delete(true);
    [Theory]
    [InlineData("Zona á")]
    [InlineData("Zona á.tlproj")]
    [InlineData("Zona á.tlproj.tlproj")]
    public void ExtensionAndStartup(string name)
    {
        Assert.Equal(FileName, NativeProject.NameAt(dir.FullName, name)); Assert.Equal(FileName, StartupFiles.Parse(["--new-instance", FileName]));
    }
    [Theory]
    [InlineData("NUL")]
    [InlineData("x.json")]
    [InlineData("a/b")]
    [InlineData("..")]
    [InlineData("a?")]
    public void InvalidName(string name) => Assert.Throws<InvalidDataException>(() => NativeProject.NameAt(dir.FullName, name));
    async Task<Project> Sample(NativeProject s)
    {
        string src = Path.Combine(dir.FullName, "a.png"); File.Copy(Path.Combine(AppContext.BaseDirectory, "fixture.png"), src, true);
        var p = await new Catalog(s.CatalogFile).Import(Project.Empty, src, "sprite", "common", default);
        var a = p.Assets.Single(); return p with
        {
            Assets = [a, a with { Id = "region", Pivot = [-1, 4], SourceRect = [0, 0, 8, 8], Channels = new() { { "normal", a.Path } } }],
            Animations = [new("idle", [new("region", 100), new("region", 75)])]
        };
    }
    [Fact]
    public async Task PortableMoveDedupAndSaveAs()
    {
        using (var s = new NativeProject(Home)) { await s.Save(FileName, await Sample(s), null); }
        File.Delete(Path.Combine(dir.FullName, "a.png")); string moved = Path.Combine(dir.FullName, "Personajes.tlproj"); File.Move(FileName, moved);
        using (var zip = ZipFile.OpenRead(moved)) Assert.Equal(3, zip.Entries.Count);
        using var opened = await NativeProject.Open(moved, storage: Home);
        Assert.Empty(await new Catalog(opened.CatalogFile).Diagnose(opened.Data, default));
        Assert.Equal(new double[] { -1, 4 }, opened.Data.Assets[1].Pivot); Assert.Equal(2, opened.Data.Animations![0].Frames.Length);
        await opened.Save(FileName, opened.Data, null); using var copy = await NativeProject.Open(FileName, storage: Home);
        Assert.Equal(opened.Id, copy.Id); Assert.Equal(ProjectJson.Write(opened.Data), ProjectJson.Write(copy.Data));
    }
    [Fact]
    public async Task DraftBackupAndConflicts()
    {
        using var s = new NativeProject(Home); await s.Save(FileName, Project.Empty, null); using var stale = await NativeProject.Open(FileName, storage: Home);
        var p = await Sample(s); await s.Checkpoint(p); var draft = Assert.Single(NativeProject.Recovery(s.Id, Home));
        using (var r = await NativeProject.Open(draft, storage: Home)) Assert.Equal(2, r.Data.Assets.Length);
        await s.Save(FileName, p, s.Revision); var backup = Assert.Single(NativeProject.Recovery(s.Id, Home));
        using (var old = await NativeProject.Open(backup, storage: Home)) Assert.Empty(old.Data.Assets);
        await Assert.ThrowsAsync<IOException>(() => stale.Save(FileName, Project.Empty, stale.Revision));
        var before = await NativeProject.Digest(FileName);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => s.Save(FileName, p, s.Revision, new(true)));
        File.Delete(Path.Combine(s.Workspace, p.Assets[0].Path));
        await Assert.ThrowsAsync<FileNotFoundException>(() => s.Save(FileName, p, s.Revision));
        Assert.Equal(before, await NativeProject.Digest(FileName));
    }
    [Fact]
    public async Task MissingLegacyCanBeRelinked()
    {
        var legacy = Path.Combine(dir.FullName, "old.tilelab.json");
        await ProjectStore.Save(legacy, Project.Empty with { Assets = [new("stable", "absent.png", "g", "tile", Pivot: [3, 4])] }, null);
        var before = File.ReadAllBytes(legacy);
        await Assert.ThrowsAsync<FileNotFoundException>(() => NativeProject.FromLegacy(legacy, storage: Home));
        using var s = await NativeProject.FromLegacy(legacy, _ => Task.FromResult<string?>(Path.Combine(AppContext.BaseDirectory, "fixture.png")), storage: Home);
        await s.Save(FileName, s.Data, null); Assert.Equal(before, File.ReadAllBytes(legacy));
        Assert.Equal("stable", s.Data.Assets[0].Id); Assert.Equal(new double[] { 3, 4 }, s.Data.Assets[0].Pivot);
    }
    [Theory]
    [InlineData("../escape")]
    [InlineData("/absolute")]
    [InlineData("manifest.json")]
    [InlineData("C:/bad")]
    public async Task RejectsUnexpectedEntries(string entry)
    {
        using var s = new NativeProject(Home); await s.Save(FileName, Project.Empty, null);
        using (var z = ZipFile.Open(FileName, ZipArchiveMode.Update)) z.CreateEntry(entry);
        await Assert.ThrowsAsync<InvalidDataException>(() => NativeProject.Open(FileName, storage: Home));
    }
    [Theory]
    [InlineData("version")]
    [InlineData("hash")]
    [InlineData("missing")]
    [InlineData("large")]
    [InlineData("broken")]
    public async Task RejectsBrokenArchive(string kind)
    {
        using var s = new NativeProject(Home); await s.Save(FileName, await Sample(s), null);
        if (kind == "broken") File.WriteAllText(FileName, "incompleto");
        else using (var z = ZipFile.Open(FileName, ZipArchiveMode.Update))
        {
            if (kind == "version")
            {
                var e = z.GetEntry("manifest.json")!; e.Delete(); using var writer = new StreamWriter(z.CreateEntry("manifest.json").Open());
                writer.Write(JsonSerializer.Serialize(new ContainerManifest("tilelab.project.zip", 2, 1, s.Id, "a", "1"), ProjectJson.Options));
            }
            else
            {
                var e = z.Entries.First(x => x.FullName.StartsWith("assets/")); var name = e.FullName; e.Delete();
                if (kind != "missing") { using var stream = z.CreateEntry(name).Open(); stream.Write(new byte[kind == "large" ? 64 * 1024 * 1024 + 1 : 32]); }
            }
        }
        await Assert.ThrowsAsync<InvalidDataException>(() => NativeProject.Open(FileName, storage: Home));
    }
}
