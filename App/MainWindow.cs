using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
namespace WallShot;

public class MainWindow : Window
{
    static SolidColorBrush Ink(string color) => new(Color.Parse(color));
    static readonly IBrush Mint = Ink("#74EBC2"), Muted = Ink("#A4B2C7"), Night = Ink("#10141F");
    static TextBlock Label(string value, double size = 14, IBrush? color = null) => new()
    { Text = value, FontSize = size, Foreground = color ?? Brushes.White, VerticalAlignment = VerticalAlignment.Center };
    static Button ActionButton(string title, Action click, bool primary = false)
    {
        var b = new Button { Content = title, Background = primary ? Mint : Ink("#293144"),
            Foreground = primary ? Night : Brushes.White, CornerRadius = new(9), Padding = new(15,10),
            HorizontalContentAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        b.Click += (_,_) => click();
        return b;
    }
    static T Place<T>(T item, int row, int column = 0) where T : Control
    { Grid.SetRow(item,row); Grid.SetColumn(item,column); return item; }
    static StackPanel Row(params Control[] items)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9 };
        foreach (var item in items) panel.Children.Add(item);
        return panel;
    }
    static Border Card(Control content) => new() { Background = Ink("#1A2030"), CornerRadius = new(16), Padding = new(18), Child = content };
    readonly TextBlock status = Label("Looking for packs…",13,Muted), caption = Label("Choose a wallpaper",19),
        count = Label("",12,Mint), empty = Label("Select a pack or import a picture",16,Muted);
    readonly ComboBox packs = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    readonly ListBox files = new() { Background = Brushes.Transparent };
    readonly Image preview = new() { Stretch = Stretch.UniformToFill };
    readonly CheckBox calendar = new() { Content = "Calendar" };
    readonly ComboBox corner = new() { ItemsSource = new[] {"Top left","Top right","Bottom left","Bottom right"} };
    readonly Grid body;
    List<Photo> photos = [];
    bool local;
    int request;
    static readonly string VersionText = typeof(App).Assembly.GetName().Version!.ToString(3);
    Photo Selected => files.SelectedItem as Photo ?? throw new InvalidOperationException("Choose a wallpaper first.");

    public MainWindow()
    {
        Title = "WallShot";
        Width = 1100; Height = 740; MinWidth = 940; MinHeight = 640;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        SystemDecorations = SystemDecorations.None;
        ExtendClientAreaToDecorationsHint = true;
        ExtendClientAreaTitleBarHeightHint = -1;
        Background = Night;
        using var logo = typeof(App).Assembly.GetManifestResourceStream("logo.png")!;
        var mark = Bitmap.DecodeToWidth(logo,80);
        Icon = new WindowIcon(mark);
        var title = new Border { Background = Brushes.Transparent, Child = Row(
            new Image { Source = mark, Width = 34 }, Label("WallShot",18), Label("v" + VersionText,12,Muted)) };
        void Maximize() => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        title.PointerPressed += (_,e) => {
            if (!e.GetCurrentPoint(title).Properties.IsLeftButtonPressed) return;
            if (e.ClickCount == 2) Maximize(); else BeginMoveDrag(e);
        };
        var bar = new Grid { ColumnDefinitions = new("*,Auto"), Children = { title,
            Place(Row(ActionButton("—",()=> WindowState = WindowState.Minimized),
                ActionButton("□",Maximize), ActionButton("×",Close)),0,1) }};
        var s = Wallpaper.Load();
        calendar.IsChecked = s.Calendar; corner.SelectedIndex = s.Corner;
        calendar.IsCheckedChanged += (_,_) => SettingsChanged();
        corner.SelectionChanged += (_,_) => SettingsChanged();
        packs.SelectionChanged += (_,_) => ShowPack();
        files.SelectionChanged += (_,_) => _ = ShowPreview();
        var sidebar = Card(new Grid { RowDefinitions = new("32,52,*,50"), Children = {
            count, Place(packs,1), Place(files,2), Place(ActionButton("↓   Download pack",()=> Run(async () => {
                var list = CurrentPack();
                if (list.Length == 0) throw new IOException("Select a pack first.");
                int n = 0;
                foreach (var photo in list) { status.Text = $"Saving {++n} of {list.Length}"; await photo.Save(); }
                status.Text = "Pack saved to Pictures / WallShot";
            }),true),3) }});
        empty.HorizontalAlignment = HorizontalAlignment.Center;
        var stage = new Border { ClipToBounds = true, CornerRadius = new(16), Background = Ink("#202B40"),
            Child = new Grid { Children = { preview, empty } } };
        caption.TextTrimming = TextTrimming.CharacterEllipsis;
        var actions = Row(ActionButton("Save image",()=> Run(async () => {
            await Selected.Save(); status.Text = "Saved to Pictures / WallShot";
        })),ActionButton("Set wallpaper",()=> Run(async () => {
            var bytes = await Selected.Read();
            var settings = SaveSettings();
            await Task.Run(()=> { Wallpaper.Apply(bytes); Wallpaper.Schedule(settings.Calendar); });
            status.Text = "Desktop wallpaper updated";
        }),true));
        var detail = new Grid { RowDefinitions = new("*,72,58"), Children = { stage,
            Place(new Grid { ColumnDefinitions = new("*,Auto"), Children = { caption, Place(actions,0,1) } },1),
            Place(Row(calendar,corner,ActionButton("Open pictures",()=> Run(()=> {
                Open(Directory.CreateDirectory(Photo.Root).FullName); return Task.CompletedTask;
            }))),2) }};
        var nav = Row(ActionButton("Discover",()=> LoadGallery(false)), ActionButton("My library",()=> LoadGallery(true)),
            ActionButton("Import",()=> Run(Import)),ActionButton("Updates",()=> Run(()=> CheckUpdate(true))));
        body = new Grid { RowDefinitions = new("84,*,38"), Children = {
            new Grid { ColumnDefinitions = new("*,Auto"), Children = { Label("Wallpaper studio",30), Place(nav,0,1) }},
            Place(new Grid { ColumnDefinitions = new("258,20,*"), Children = { sidebar, Place(detail,0,2) } },1),Place(status,2) }};
        status.TextTrimming = TextTrimming.CharacterEllipsis;
        Content = new Grid { Margin = new(24,10,24,6), RowDefinitions = new("48,*"), Children = { bar, Place(body,1) }};
        Opened += async (_,_) => { LoadGallery(false); try { await CheckUpdate(false); } catch (HttpRequestException) {} catch (TaskCanceledException) {} };
    }

    Settings SaveSettings()
    {
        var settings = Wallpaper.Load() with { Calendar = calendar.IsChecked == true, Corner = corner.SelectedIndex };
        Wallpaper.Save(settings);
        return settings;
    }
    void SettingsChanged() => Run(async () => {
        var s = SaveSettings();
        await Task.Run(()=> { Wallpaper.Render(); Wallpaper.Schedule(s.Calendar); });
        status.Text = "Calendar settings updated";
    });
    async void Run(Func<Task> work)
    {
        body.IsEnabled = false;
        try { status.Text = "Working…"; await work(); }
        catch (Exception e) { status.Text = e.Message; }
        finally { body.IsEnabled = true; }
    }
    void LoadGallery(bool library) => Run(async () => {
        local = library;
        string? message = null;
        try { photos = library ? Catalog.Local() : await Catalog.Online(); }
        catch (Exception e) when (!library) {
            local = true; photos = Catalog.Local(); message = "Showing local files • " + e.Message;
        }
        Populate();
        status.Text = message ?? (photos.Count == 0 ? "No packs yet. Import a picture to get started." : $"{photos.Count} wallpapers available");
    });
    void Populate(string? select = null)
    {
        var names = photos.Select(p=>p.Pack).Distinct().Order().ToArray();
        count.Text = (local ? "MY LIBRARY" : "DISCOVER") + $"   /   {names.Length} PACKS";
        packs.ItemsSource = names;
        packs.SelectedItem = select ?? names.FirstOrDefault();
        ShowPack();
    }
    Photo[] CurrentPack() => photos.Where(p=>p.Pack == packs.SelectedItem as string).ToArray();
    void ShowPack()
    {
        files.ItemsSource = CurrentPack();
        files.SelectedIndex = -1;
        _ = ShowPreview();
    }
    async Task ShowPreview()
    {
        var id = ++request;
        (preview.Source as Bitmap)?.Dispose(); preview.Source = null; empty.IsVisible = true;
        caption.Text = packs.SelectedItem as string ?? "Choose a wallpaper";
        empty.Text = "Choose a picture to preview";
        if (files.SelectedItem is not Photo photo) return;
        caption.Text = photo.ToString(); empty.Text = "Loading preview…";
        try {
            var data = await photo.Read();
            if (id != request) return;
            var bitmap = await Task.Run(()=>Bitmap.DecodeToWidth(new MemoryStream(data),1400));
            if (id != request) { bitmap.Dispose(); return; }
            preview.Source = bitmap; empty.IsVisible = false;
        } catch (Exception e) { if (id == request) { empty.Text = "Preview unavailable"; status.Text = e.Message; } }
    }
    async Task Import()
    {
        var picked = await StorageProvider.OpenFilePickerAsync(new() { Title = "Import a JPG or PNG" });
        if (picked.Count == 0) return;
        var file = picked[0];
        if (!Catalog.Supported(file.Name) || !Catalog.Safe(file.Name)) throw new IOException("Choose a JPG or PNG.");
        var photo = new Photo("Imports",file.Name);
        Directory.CreateDirectory(Path.GetDirectoryName(photo.FileName)!);
        File.Copy(file.Path.LocalPath,photo.FileName);
        local = true; photos = Catalog.Local(); Populate(photo.Pack); files.SelectedItem = photo;
        status.Text = "Imported to My library";
    }
    static void Open(string address) => Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });
    async Task CheckUpdate(bool manual)
    {
        using var response = await Catalog.Http.GetAsync(Catalog.Api + "/releases/latest");
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) {
            if (manual) status.Text = "No public release found."; return;
        }
        response.EnsureSuccessStatusCode();
        var release = await response.Content.ReadFromJsonAsync<JsonElement>();
        var tag = release.GetProperty("tag_name").GetString()!;
        if (!Version.TryParse(tag.TrimStart('v'),out var latest) || latest <= Version.Parse(VersionText)) {
            if (manual) status.Text = "WallShot is up to date."; return;
        }
        var dialog = new Window { Title = "Update available", SystemDecorations = SystemDecorations.None,
            Width = 410, Height = 215, CanResize = false, Background = Night, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        dialog.Content = new StackPanel { Margin = new(28), Spacing = 18, Children = {
            Label("WALLSHOT   /   UPDATE",12,Mint), Label($"Version {latest} is available",22),
            Label($"You have {VersionText}. Download the new installer on GitHub.",13,Muted),
            Row(ActionButton("Later",dialog.Close), ActionButton("View release",()=> {
                Open($"https://github.com/{Catalog.Repo}/releases/tag/{Uri.EscapeDataString(tag)}"); dialog.Close();
            },true)) }};
        await dialog.ShowDialog(this);
        if (manual) status.Text = $"Version {latest} available";
    }
}
