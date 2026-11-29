using Avalonia.Input;
using Avalonia.Platform.Storage;
using TileLab.Infrastructure;

namespace TileLab.App;

public sealed partial class MainWindow
{
    private async void DropFiles(object? sender, DragEventArgs e)
    {
        if (operation != null) return;
        var files = e.DataTransfer.TryGetFiles()?.Select(f => f.TryGetLocalPath()).OfType<string>().ToArray();
        if (files is not { Length: > 0 }) return;
        e.Handled = true;
        try
        {
            if (StartupFiles.Parse(files) is string projectPath) { await OpenPath(projectPath); return; }
            if (path == null) return;
            await Run(async token =>
            {
                var next = project;
                foreach (var file in files)
                    next = await Task.Run(() => new Catalog(WorkspaceFile).Import(next, file, "sprite", "default", token), token);
                await Modified(next, token);
            });
        }
        catch (OperationCanceledException) { status.Text = T("Operación cancelada.", "Operation cancelled."); }
        catch (Exception ex) { status.Text = ex.Message; }
    }
}
