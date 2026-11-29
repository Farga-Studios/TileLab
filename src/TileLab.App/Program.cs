using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace TileLab.App;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        bool independent = args.Contains("--new-instance");
        using var primary = new Mutex(false, StartupFiles.Scope);
        bool owner = false;
        if (!independent)
        {
            try { owner = primary.WaitOne(0); } catch (AbandonedMutexException) { owner = true; }
            if (!owner && StartupFiles.Forward(StartupFiles.Parse(args) ?? "")) return;
        }
        try
        {
            DesktopApp.ListenForFiles = owner;
            AppBuilder.Configure<DesktopApp>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
        }
        finally { if (owner) primary.ReleaseMutex(); }
    }
}
public sealed class DesktopApp : Application
{
    internal static bool ListenForFiles { get; set; }
    public override void Initialize() => Styles.Add(new FluentTheme());
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow();
            var stop = new CancellationTokenSource();
            desktop.MainWindow = window;
            window.Closed += (_, _) => stop.Cancel();
            async Task Activate(string file)
            {
                try
                {
                    while (window.IsBusy || !window.IsEffectivelyEnabled) await Task.Delay(150, stop.Token);
                    window.Activate();
                    if (file.Length > 0) await window.OpenPath(file);
                }
                catch (OperationCanceledException) { }
                catch (Exception ex) { window.StatusError(ex.Message); }
            }
            window.Opened += async (_, _) =>
            {
                var listener = ListenForFiles ? StartupFiles.Listen(Activate, stop.Token) : Task.CompletedTask;
                if (StartupFiles.Parse(desktop.Args ?? []) is string file) await Activate(file);
                else await window.OfferRecovery();
                await listener;
            };
        }
        base.OnFrameworkInitializationCompleted();
    }
}
