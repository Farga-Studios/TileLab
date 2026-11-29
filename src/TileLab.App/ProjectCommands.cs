using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using TileLab.Core;
using TileLab.Infrastructure;

namespace TileLab.App;

public sealed partial class MainWindow
{
    private async Task<bool> CanLeave()
    {
        if (!dirty) return true;
        var choice = await Ask(T("Cambios pendientes", "Unsaved changes"), new TextBlock { Text = T("¿Guardar el proyecto?", "Save the project?") },
            T("Guardar", "Save"), T("Descartar", "Discard"), T("Cancelar", "Cancel"));
        if (choice == 0) { try { await Save(); } catch (Exception e) { status.Text = e.Message; return false; } }
        return choice == 0 || choice == 1;
    }
    private async Task New()
    {
        if (!await CanLeave()) return;
        var file = await StorageProvider.SaveFilePickerAsync(new() { Title = T("Nuevo proyecto", "New project"), SuggestedFileName = "project.tilelab.json", DefaultExtension = "tilelab.json" });
        if (file?.TryGetLocalPath() is not string target) return;
        var rev = await ProjectStore.Save(target, Project.Empty, null);
        path = target; project = Project.Empty; revision = rev; dirty = false; Refresh();
    }
    private async Task Open()
    {
        if (!await CanLeave()) return;
        var files = await StorageProvider.OpenFilePickerAsync(new() { FileTypeFilter = [new("TileLab") { Patterns = ["*.tilelab.json"] }] });
        if (files.FirstOrDefault()?.TryGetLocalPath() is not string target) return;
        var snap = await ProjectStore.Open(target);
        path = target; project = snap.Project; revision = snap.Revision; dirty = false; Refresh(); await Check();
    }
    private async Task Save()
    {
        if (path == null) return;
        revision = await ProjectStore.Save(path, project, revision); dirty = false; Refresh();
    }
    private async Task Run(Func<CancellationToken, Task> work)
    {
        using var cts = new CancellationTokenSource(); operation = cts;
        status.Text = T("Procesando…", "Processing…");
        try { await work(cts.Token); } finally { operation = null; }
    }
    private async Task Import(bool folder)
    {
        if (path == null) throw new InvalidOperationException(T("Abre un proyecto.", "Open a project."));
        var paths = folder ? (await StorageProvider.OpenFolderPickerAsync(new())).Select(f => f.TryGetLocalPath()).ToArray() :
            (await StorageProvider.OpenFilePickerAsync(new() { AllowMultiple = true, FileTypeFilter = [new("PNG") { Patterns = ["*.png"] }] })).Select(f => f.TryGetLocalPath()).ToArray();
        if (paths.Length == 0) return;
        await Run(async token =>
        {
            var next = project;
            foreach (var source in paths.OfType<string>()) next = await Task.Run(() => new Catalog(path).Import(next, source, "sprite", "default", token), token);
            project = next; dirty = true; Refresh();
        });
    }
    private async Task ImportSprite()
    {
        if (path == null) throw new InvalidOperationException(T("Abre un proyecto.", "Open a project."));
        var files = await StorageProvider.OpenFilePickerAsync(new() { FileTypeFilter = [new("SpriteLab") { Patterns = ["sprites.json", "project.spritelab.json"] }] });
        if (files.FirstOrDefault()?.TryGetLocalPath() is not string source) return;
        await Run(async token => { project = await Task.Run(() => SpriteImport.Read(project, path, source, token), token); dirty = true; Refresh(); });
    }
    private async Task Check()
    {
        if (path == null) return;
        await Run(async token =>
        {
            var issues = await Task.Run(() => new Catalog(path).Diagnose(project, token), token);
            status.Text = issues.Length == 0 ? T("Fuentes verificadas.", "Sources verified.") : string.Join("\n", issues.Take(3));
        });
    }
    private async Task Properties()
    {
        if (path == null) return;
        var asset = project.Assets.FirstOrDefault(a => a.Id == list.SelectedItem as string);
        var panel = new StackPanel { Spacing = 6 };
        TextBox Field(string name, string value) { panel.Children.Add(new TextBlock { Text = name }); var box = new TextBox { Text = value }; panel.Children.Add(box); return box; }
        var filters = project.Filters ?? Filters.All;
        var include = Field(T("Incluir (un patrón por línea)", "Include (one pattern per line)"), string.Join("\n", filters.Include)); include.AcceptsReturn = true;
        var exclude = Field(T("Excluir", "Exclude"), string.Join("\n", filters.Exclude)); exclude.AcceptsReturn = true;
        var group = Field(T("Grupo", "Group"), asset?.Group ?? ""); var category = Field(T("Categoría", "Category"), asset?.Category ?? "");
        group.IsEnabled = category.IsEnabled = asset != null;
        if (await Ask(T("Propiedades", "Properties"), panel, T("Guardar", "Save"), T("Cancelar", "Cancel")) != 0) return;
        static string[] Patterns(TextBox box) => (box.Text ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var next = project with { Filters = new(Patterns(include), Patterns(exclude)), Assets = project.Assets.Select(a => a == asset ? a with { Group = group.Text ?? "", Category = category.Text ?? "" } : a).ToArray() };
        next.Validate(); project = next; dirty = true; Refresh();
    }
    private async Task Preferences()
    {
        var language = new ComboBox { ItemsSource = new[] { "Español", "English" }, SelectedIndex = english ? 1 : 0 };
        var theme = new ComboBox { ItemsSource = new[] { T("Claro", "Light"), T("Oscuro", "Dark") }, SelectedIndex = dark ? 1 : 0 };
        var panel = new StackPanel
        {
            Spacing = 8,
            Children ={new TextBlock{Text=T("General · Idioma","General · Language")},language,
            new TextBlock{Text=T("Apariencia · Tema","Appearance · Theme")},theme}
        };
        if (await Ask(T("Preferencias", "Preferences"), panel, T("Cancelar", "Cancel"), T("Guardar", "Save")) != 1) return;
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllLines(SettingsPath, [language.SelectedIndex == 1 ? "en" : "es", theme.SelectedIndex == 1 ? "dark" : "light"]);
        english = language.SelectedIndex == 1; dark = theme.SelectedIndex == 1; Rebuild();
    }
    private async Task About()
    {
        using var productIcon = LoadIcon("TileLab-128.png");
        using var logo = new Bitmap(Avalonia.Platform.AssetLoader.Open(new Uri("avares://TileLab.App/Assets/Farga-" + (dark ? "blanco" : "negro") + ".png")));
        var panel = new StackPanel
        {
            Spacing = 8,
            Children ={new Image{Source=productIcon,Height=64},new Image{Source=logo,Height=42},new TextBlock{Text="TileLab "+typeof(MainWindow).Assembly.GetName().Version?.ToString(3)+"\nFarga Studios · MIT\n"+
            T("Catálogo de recursos gráficos 2D","2D graphics asset catalog")+"\ngithub.com/Farga-Studios/TileLab"}}
        };
        await Ask(T("Acerca de", "About"), panel, T("Cerrar", "Close"));
    }
    private async Task<int> Ask(string title, Control content, params string[] options)
    {
        var window = new Window
        {
            Title = title,
            Width = 420,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            RequestedThemeVariant = RequestedThemeVariant,
            CanResize = false
        };
        var buttons = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 8, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right };
        int result = -1;
        foreach (var (label, index) in options.Select((v, i) => (v, i))) { var b = new Button { Content = label }; b.Click += (_, _) => { result = index; window.Close(); }; buttons.Children.Add(b); }
        window.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Escape) window.Close(); };
        window.Content = new StackPanel { Margin = new Thickness(16), Spacing = 14, Children = { content, buttons } };
        await window.ShowDialog(this); return result;
    }
}
