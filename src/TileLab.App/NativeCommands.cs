using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using TileLab.Core;
using TileLab.Infrastructure;

namespace TileLab.App;

public sealed partial class MainWindow
{
    internal bool IsBusy => operation != null;
    internal async Task OfferRecovery()
    {
        try
        {
            if (NativeProject.InterruptedDrafts().Any() &&
                await Ask(T("Sesión interrumpida", "Interrupted session"),
                    new TextBlock { Text = T("Hay cambios recuperables. ¿Quieres revisar las copias?", "Recoverable changes are available. Review copies?") },
                    T("Revisar", "Review"), T("Más tarde", "Later")) == 0) await ChooseSaved(true);
        }
        catch (Exception ex) { StatusError(ex.Message); }
    }
    internal void StatusError(string message) => status.Text = message;
    private NativeProject? session;
    private int retention = 3;
    private string WorkspaceFile => session?.CatalogFile ?? throw new InvalidOperationException(T("Abre un proyecto.", "Open a project."));
    private static string RecentFile => Path.Combine(NativeProject.Home, "recent.txt");
    private async Task<(string Path, string? Revision)?> Destination(string defaultName)
    {
        var name = new TextBox { Text = defaultName };
        var folder = new TextBox { Text = path == null ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) : Path.GetDirectoryName(path) };
        var previewPath = new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        var browse = new Button { Content = T("Elegir carpeta…", "Choose folder…") };
        browse.Click += async (_, _) =>
        {
            var selected = await StorageProvider.OpenFolderPickerAsync(new());
            if (selected.FirstOrDefault()?.TryGetLocalPath() is string value) folder.Text = value;
        };
        void Update() { try { previewPath.Text = NativeProject.NameAt(folder.Text ?? "", name.Text ?? ""); } catch (Exception ex) { previewPath.Text = ex.Message; } }
        name.TextChanged += (_, _) => Update(); folder.TextChanged += (_, _) => Update(); Update();
        var panel = new StackPanel
        {
            Spacing = 8,
            Children ={new TextBlock{Text=T("Nombre del proyecto","Project name")},name,
            new TextBlock{Text=T("Ubicación","Location")},folder,browse,previewPath}
        };
        if (await Ask(T("Proyecto TileLab", "TileLab project"), panel, T("Guardar", "Save"), T("Cancelar", "Cancel")) != 0) return null;
        var target = NativeProject.NameAt(folder.Text ?? "", name.Text ?? "");
        var rev = File.Exists(target) ? await NativeProject.Digest(target) : null;
        if (rev != null && await Ask(T("Reemplazar proyecto", "Replace project"), new TextBlock { Text = target }, T("Cancelar", "Cancel"), T("Reemplazar", "Replace")) != 1) return null;
        return (target, rev);
    }
    private void Adopt(NativeProject next)
    {
        session?.ClearDraft(); session?.Dispose(); session = next; path = next.FileName; project = next.Data; dirty = false; Refresh();
        Remember();
    }
    private void Remember()
    {
        if (path != null)
        {
            Directory.CreateDirectory(NativeProject.Home);
            var recent = new[] { path }.Concat(File.Exists(RecentFile) ? File.ReadAllLines(RecentFile) : []).Distinct(StringComparer.OrdinalIgnoreCase).Take(12);
            File.WriteAllLines(RecentFile, recent.ToArray());
        }
    }
    private async Task New()
    {
        if (!await CanLeave() || await Destination(T("Proyecto", "Project")) is not { } dest) return;
        var next = new NativeProject();
        try { await Run(t => next.Save(dest.Path, Project.Empty, dest.Revision, t, retention)); } catch { next.Dispose(); throw; }
        Adopt(next);
    }
    private async Task Save()
    {
        if (session == null || path == null) return;
        await Run(t => session.Save(path, project, session.Revision, t, retention)); dirty = false; Refresh();
    }
    private async Task SaveAs()
    {
        if (session == null || await Destination(Path.GetFileNameWithoutExtension(path) ?? "Proyecto") is not { } dest) return;
        await Run(t => session.Save(dest.Path, project, StringComparer.OrdinalIgnoreCase.Equals(path, dest.Path) ? session.Revision : dest.Revision, t, retention));
        path = dest.Path; dirty = false; Refresh(); Remember();
    }
    private async Task Open()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new() { FileTypeFilter = [new("TileLab") { Patterns = ["*.tlproj", "*.tilelab.json"] }] });
        if (files.FirstOrDefault()?.TryGetLocalPath() is string target) await OpenPath(target);
    }
    internal async Task OpenPath(string target)
    {
        if (operation != null || !await CanLeave()) return;
        if (target.EndsWith(".tilelab.json", StringComparison.OrdinalIgnoreCase))
        {
            if (await Destination(Path.GetFileName(target)[..^13]) is not { } dest) return;
            async Task<string?> Locate(string missing)
            {
                var files = await StorageProvider.OpenFilePickerAsync(new() { Title = T("Localizar: ", "Locate: ") + missing });
                return files.FirstOrDefault()?.TryGetLocalPath();
            }
            await Run(async t =>
            {
                using var imported = await NativeProject.FromLegacy(target, Locate, t);
                await imported.Save(dest.Path, imported.Data, dest.Revision, t, retention);
                Adopt(await NativeProject.Open(dest.Path, t));
            });
            status.Text = T("Migración verificada · ", "Migration verified · ") + path; return;
        }
        await Run(async t => Adopt(await NativeProject.Open(target, t)));
    }
    private async Task CloseProject()
    {
        if (!await CanLeave()) return;
        session?.ClearDraft(); session?.Dispose(); session = null; path = null; project = Project.Empty; dirty = false; Refresh();
    }
    private async Task ChooseSaved(bool recovery)
    {
        string[] files = recovery ? NativeProject.Recovery().ToArray() : File.Exists(RecentFile) ? File.ReadAllLines(RecentFile) : [];
        if (files.Length == 0) { status.Text = T("Sin proyectos disponibles.", "No projects available."); return; }
        var choices = new ListBox { ItemsSource = files, SelectedIndex = 0, MaxHeight = 260 };
        if (await Ask(recovery ? T("Recuperar una copia", "Recover a copy") : T("Recientes", "Recent projects"), choices, T("Abrir", "Open"), T("Cancelar", "Cancel")) != 0 || choices.SelectedItem is not string selected) return;
        if (!recovery) { await OpenPath(selected); return; }
        if (!await CanLeave() || await Destination("Recuperado") is not { } dest) return;
        await Run(async t =>
        {
            using var source = await NativeProject.Open(selected, t); await source.Save(dest.Path, source.Data, dest.Revision, t, retention);
            Adopt(await NativeProject.Open(dest.Path, t));
        });
    }
    private async Task Modified(Project next, CancellationToken token)
    {
        next.Validate(); project = next; dirty = true; Refresh();
        if (session != null) await Task.Run(() => session.Checkpoint(project, token), token);
    }
}
