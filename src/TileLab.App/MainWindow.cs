using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using TileLab.Core;
using TileLab.Infrastructure;

namespace TileLab.App;

public sealed partial class MainWindow : Window
{
    private Project project = Project.Empty;
    private string? path;
    private bool dirty, allowClose;
    private CancellationTokenSource? operation;
    private readonly ListBox list = new();
    private readonly TextBlock details = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Image preview = new() { MaxHeight = 190, Stretch = Stretch.Uniform };
    private Bitmap? thumbnail;
    private CancellationTokenSource? previewLoad;
    private readonly TextBlock status = new() { Margin = new Thickness(12, 4) };
    private bool english, dark;
    private static string SettingsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Farga Studios", "TileLab", "preferences.txt");
    private string T(string es, string en) => english ? en : es;
    private readonly Bitmap titleIcon = LoadIcon("TileLab-48.png");

    private static Bitmap LoadIcon(string name)
    {
        using var stream = AssetLoader.Open(new Uri("avares://TileLab.App/Assets/" + name));
        return new Bitmap(stream);
    }

    public MainWindow()
    {
        Title = "TileLab"; Width = 980; Height = 640; MinWidth = 680; MinHeight = 400;
        using (var stream = AssetLoader.Open(new Uri("avares://TileLab.App/Assets/TileLab.ico")))
            Icon = new WindowIcon(stream);
        Closed += (_, _) => { titleIcon.Dispose(); session?.ClearDraft(); session?.Dispose(); };
        ExtendClientAreaToDecorationsHint = true;
        ExtendClientAreaTitleBarHeightHint = 36;
        ExtendClientAreaChromeHints = ExtendClientAreaChromeHints.NoChrome;
        DragDrop.SetAllowDrop(list, true);
        list.AddHandler(DragDrop.DropEvent, DropFiles);
        try { if (File.Exists(SettingsPath)) { var values = File.ReadAllLines(SettingsPath); english = values.Contains("en"); dark = values.Contains("dark"); if (values.Length > 2 && int.TryParse(values[2], out var keep)) retention = Math.Clamp(keep, 1, 50); } }
        catch (IOException) { }
        list.SelectionChanged += (_, _) => ShowDetails();
        Closing += async (_, e) =>
        {
            if (allowClose) return;
            if (operation != null) { operation.Cancel(); e.Cancel = true; return; }
            if (!dirty) return;
            e.Cancel = true;
            if (await CanLeave()) { allowClose = true; Close(); }
        };
        Rebuild();
    }
    private void Rebuild()
    {
        RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        Background = Brush.Parse(dark ? "#171B22" : "#F4F6F8");
        Foreground = Brush.Parse(dark ? "#E9EDF3" : "#202630");
        list.Background = Brush.Parse(dark ? "#11151C" : "#FFFFFF");
        list.BorderBrush = Brush.Parse(dark ? "#353E4C" : "#CED5DE");
        list.BorderThickness = new Thickness(1);
        status.Foreground = Brush.Parse(dark ? "#AAB5C5" : "#536174");
        if (list.Parent is Panel old) old.Children.Remove(list);
        if (preview.Parent is Panel images) images.Children.Remove(preview);
        if (details.Parent is Panel text) text.Children.Remove(details);
        if (status.Parent is Panel footer) footer.Children.Remove(status);
        var layout = new Grid { RowDefinitions = new("36,*,Auto") };
        var bar = new Grid { ColumnDefinitions = new("Auto,Auto,*,Auto"), Background = dark ? Brush.Parse("#202630") : Brush.Parse("#E9EDF2") };
        var title = new TextBlock
        {
            Text = "TileLab",
            Margin = new Thickness(12, 0),
            FontWeight = FontWeight.Bold,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = Brush.Parse(dark ? "#76D897" : "#196338")
        };
        var product = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 0) };
        product.Children.Add(new Image { Source = titleIcon, Width = 24, Height = 24 });
        product.Children.Add(title);
        bar.Children.Add(product);
        var menu = new Menu
        {
            VerticalAlignment = VerticalAlignment.Center,
            ItemsSource = new[]{
            Menu(T("_Archivo","_File"),Item(T("Nuevo…","New…"),New,"Ctrl+N"),Item(T("Abrir…","Open…"),Open,"Ctrl+O"),
                Item(T("Guardar","Save"),Save,"Ctrl+S"),Item(T("Guardar como…","Save as…"),SaveAs),Item(T("Recientes…","Recent…"),()=>ChooseSaved(false)),Item(T("Recuperar…","Recover…"),()=>ChooseSaved(true)),Item(T("Cerrar proyecto","Close project"),CloseProject),Item(T("Preferencias…","Preferences…"),Preferences)),
            Menu(T("_Recursos","_Assets"),Item(T("Importar PNG…","Import PNG…"),()=>Import(false)),
                Item(T("Importar carpeta…","Import folder…"),()=>Import(true)),Item(T("Importar SpriteLab…","Import SpriteLab…"),ImportSprite),
                Item(T("Propiedades y filtros…","Properties and filters…"),Properties),Item(T("Verificar fuentes","Check sources"),Check),
                Item(T("Cancelar operación","Cancel operation"),()=>{operation?.Cancel();return Task.CompletedTask;})),
            Menu(T("_Ayuda","_Help"),Item(T("Acerca de…","About…"),About))}
        };
        Grid.SetColumn(menu, 1); bar.Children.Add(menu);
        var drag = new Border { Background = Brushes.Transparent };
        drag.PointerPressed += (_, e) => { if (e.ClickCount == 2) WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; else BeginMoveDrag(e); };
        Grid.SetColumn(drag, 2); bar.Children.Add(drag);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        void Caption(string glyph, string label, Action run)
        {
            var button = new Button
            {
                Content = glyph,
                Width = 46,
                Height = 36,
                Padding = new Thickness(0),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Background = Brushes.Transparent
            };
            ToolTip.SetTip(button, label); Avalonia.Automation.AutomationProperties.SetName(button, label);
            button.Click += (_, _) => run(); buttons.Children.Add(button);
        }
        Caption("─", T("Minimizar", "Minimize"), () => WindowState = WindowState.Minimized);
        Caption("□", T("Maximizar o restaurar", "Maximize or restore"), () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized);
        Caption("×", T("Cerrar", "Close"), Close);
        Grid.SetColumn(buttons, 3); bar.Children.Add(buttons);
        layout.Children.Add(bar);
        var body = new Grid { Margin = new Thickness(16), ColumnDefinitions = new("3*,2*"), ColumnSpacing = 16 };
        body.Children.Add(list);
        var panel = new StackPanel { Spacing = 12 }; panel.Children.Add(preview); panel.Children.Add(details);
        var scroll = new ScrollViewer { Content = panel }; Grid.SetColumn(scroll, 1); body.Children.Add(scroll);
        Grid.SetRow(body, 1); layout.Children.Add(body); Grid.SetRow(status, 2); layout.Children.Add(status);
        Content = layout; Refresh();
    }
    private static MenuItem Menu(string label, params MenuItem[] items) => new() { Header = label, ItemsSource = items };
    private MenuItem Item(string label, Func<Task> action, string? key = null)
    {
        var item = new MenuItem { Header = label };
        if (key != null) item.HotKey = KeyGesture.Parse(key);
        item.Click += async (_, _) =>
        {
            if (operation != null && !label.StartsWith("Cancel", StringComparison.Ordinal)) return;
            try { await action(); }
            catch (OperationCanceledException) { status.Text = T("Operación cancelada.", "Operation cancelled."); }
            catch (Exception ex) { status.Text = ex.Message; }
        };
        return item;
    }
    private void Refresh()
    {
        var selected = list.SelectedItem as string;
        list.ItemsSource = project.Assets.Select(a => a.Id).ToArray();
        list.SelectedItem = selected;
        status.Text = (path == null ? T("Crea o abre un proyecto", "Create or open a project") : Path.GetFileName(path)) +
            (dirty ? " *" : "") + "   ·   " + project.Assets.Length + " " + T("recursos", "assets");
        ShowDetails();
    }
    private async void ShowDetails()
    {
        previewLoad?.Cancel();
        preview.Source = null; thumbnail?.Dispose(); thumbnail = null;
        var a = project.Assets.FirstOrDefault(a => a.Id == (list.SelectedItem as string));
        details.Text = a == null ? T("Selecciona un recurso.", "Select an asset.") : $"{a.Id}\n{a.Path}\n{a.Width} × {a.Height} px\n{a.Category} · {a.Group}\nSHA-256\n{a.Sha256}";
        if (a == null || path == null) return;
        using var loading = new CancellationTokenSource(); previewLoad = loading;
        try
        {
            var file = Path.Combine(session!.Workspace, a.Path);
            // Se verifica la fuente antes de que el decodificador visual reserve memoria.
            using var stream = await Task.Run(() => PreviewSource.Open(file, loading.Token), loading.Token);
            loading.Token.ThrowIfCancellationRequested();
            thumbnail = Bitmap.DecodeToWidth(stream, 240); preview.Source = thumbnail;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (!loading.IsCancellationRequested) details.Text += "\n" + ex.Message; }
        finally { if (previewLoad == loading) previewLoad = null; }
    }
}
