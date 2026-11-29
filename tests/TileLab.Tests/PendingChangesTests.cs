using TileLab.App;
using Xunit;
namespace TileLab.Tests;

public sealed class PendingChangesTests
{
    [Theory]
    [InlineData(0, true, 1)]
    [InlineData(1, true, 0)]
    [InlineData(2, false, 0)]
    [InlineData(-1, false, 0)]
    public async Task SwitchingDocumentsHonorsDecision(int answer, bool proceed, int saves)
    {
        int count = 0;
        Assert.Equal(proceed, await PendingChanges.Resolve(true, () => Task.FromResult(answer), () => { count++; return Task.CompletedTask; }));
        Assert.Equal(saves, count);
    }
    [Fact]
    public async Task FailedSavePreventsSwitch() => await Assert.ThrowsAsync<IOException>(() =>
        PendingChanges.Resolve(true, () => Task.FromResult(0), () => throw new IOException()));
}
