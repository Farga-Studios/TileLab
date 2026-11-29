using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Themes.Fluent;
using Avalonia.VisualTree;
using TileLab.App;
using Xunit;

namespace TileLab.Tests;

public sealed class TestUi : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());
}
public class DesktopTests
{
    [Fact]
    public async Task CatalogWindowOpensWithMenusAndDetails()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(DesktopTests));
        await session.Dispatch(() =>
        {
            var window = new MainWindow();
            window.Show();
            try
            {
                Assert.Equal("TileLab", window.Title);
                Assert.NotNull(window.Icon);
                Assert.Single(window.GetVisualDescendants().OfType<ListBox>());
                Assert.Single(window.GetVisualDescendants().OfType<Menu>());
                Assert.True(window.IsVisible);
            }
            finally { window.Close(); }
        }, default);
    }
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<TestUi>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
