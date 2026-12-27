using System.Net.Http.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Pickers;
namespace WallShot;

public record Item(string Name, string Url);
public class Tile
{
    public required string Name { get; init; }
    public required Uri Address { get; init; }
    // Decode small thumbnails only: the main RAM saving.
    public BitmapImage Thumb => new() { DecodePixelWidth = 256, UriSource = Address };
}

public sealed partial class MainWindow : Window
{
    static readonly HttpClient Http = new();
    readonly bool ready;

    public MainWindow()
    {
        InitializeComponent();
        var s = Wallpaper.Load();
        ServerBox.Text = s.Server;
        CalendarSwitch.IsOn = s.Calendar;
        CornerBox.SelectedIndex = s.Corner;
        ready = true;
    }

    Uri Server => new(ServerBox.Text.Trim().TrimEnd('/') + "/");
    void SaveSettings() => Wallpaper.Save(new(ServerBox.Text, CalendarSwitch.IsOn, CornerBox.SelectedIndex));

    async Task Run(string done, Func<Task> work)
    {
        try { Status.Text = "Working…"; await work(); Status.Text = done; }
        catch (Exception e) { Status.Text = "Failed: " + e.Message; }
    }

    async Task LoadList()
    {
        var items = await Http.GetFromJsonAsync<List<Item>>(new Uri(Server, "api/wallpapers")) ?? [];
        Gallery.ItemsSource = items.Select(i => new Tile { Name = i.Name, Address = new Uri(Server, i.Url) }).ToList();
        SaveSettings();
    }

    Tile Selected => Gallery.SelectedItem as Tile ?? throw new InvalidOperationException("Select a wallpaper first.");

    async void Load_Click(object s, RoutedEventArgs e) => await Run("Wallpapers loaded", LoadList);

    async void Apply_Click(object s, RoutedEventArgs e) => await Run("Wallpaper applied", async () =>
    {
        var data = await Http.GetByteArrayAsync(Selected.Address);
        SaveSettings();
        await Task.Run(() => { Wallpaper.Apply(data); Wallpaper.Schedule(CalendarSwitch_State); });
    });

    bool CalendarSwitch_State => Wallpaper.Load().Calendar;

    async void Download_Click(object s, RoutedEventArgs e) => await Run("Saved to Pictures\\WallShot", async () =>
    {
        var tile = Selected;
        var folder = Directory.CreateDirectory(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "WallShot")).FullName;
        await File.WriteAllBytesAsync(Path.Combine(folder, Path.GetFileName(tile.Name)),
            await Http.GetByteArrayAsync(tile.Address));
    });

    async void Upload_Click(object s, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
        foreach (var ext in new[] { ".jpg", ".jpeg", ".png" }) picker.FileTypeFilter.Add(ext);
        var file = await picker.PickSingleFileAsync();
        if (file is null) return;
        await Run("Uploaded", async () =>
        {
            using var form = new MultipartFormDataContent();
            form.Add(new StreamContent(File.OpenRead(file.Path)), "file", file.Name);
            using var response = await Http.PostAsync(new Uri(Server, "api/wallpapers"), form);
            response.EnsureSuccessStatusCode();
            await LoadList();
        });
    }

    async void Calendar_Changed(object s, object e)
    {
        if (!ready) return;
        SaveSettings();
        bool on = CalendarSwitch.IsOn;
        await Run("Calendar updated", () => Task.Run(() => { Wallpaper.Render(); Wallpaper.Schedule(on); }));
    }
}
