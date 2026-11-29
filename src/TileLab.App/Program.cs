using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace TileLab.App;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args) { if (!args.Contains("--new-instance") && StartupFiles.Parse(args) is string f && StartupFiles.Forward(f)) return; AppBuilder.Configure<DesktopApp>().UsePlatformDetect().StartWithClassicDesktopLifetime(args); }
}
public sealed class DesktopApp : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) { var w = new MainWindow(); desktop.MainWindow = w; var stop = new CancellationTokenSource(); w.Closed += (_, _) => stop.Cancel(); async Task Open(string f) { try { w.Activate(); await w.OpenPath(f); } catch (Exception ex) { w.StatusError(ex.Message); } } w.Opened += async (_, _) => { if (StartupFiles.Parse(desktop.Args ?? []) is string f) await Open(f); if (!(desktop.Args ?? []).Contains("--new-instance")) await StartupFiles.Listen(Open, stop.Token); }; }
        base.OnFrameworkInitializationCompleted();
    }
}
