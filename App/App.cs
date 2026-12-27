using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using System.Net.Http.Json;
using System.Text.Json;
namespace WallShot;

public class App : Application
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Contains("--unschedule")) { Wallpaper.Schedule(false); return; }
        if (args.Contains("--refresh")) { Wallpaper.Render(); return; }
        AppBuilder.Configure<App>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
    }

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = ThemeVariant.Dark;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();
        base.OnFrameworkInitializationCompleted();
    }
}

record Photo(string Pack, string Name, string? Url = null)
{
    public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "WallShot");
    public string FileName => Path.Combine(Root, Pack, Name);
    public bool Saved => File.Exists(FileName);
    public override string ToString() => Path.GetFileNameWithoutExtension(Name);
    public async Task<byte[]> Read() => Saved ? await File.ReadAllBytesAsync(FileName)
        : await Catalog.Http.GetByteArrayAsync(Url ?? throw new IOException("Refresh the library to reload this file."));
    public async Task Save()
    {
        if (Saved) return;
        var bytes = await Read();
        using var stream = new MemoryStream(bytes);
        using var check = System.Drawing.Image.FromStream(stream, false, true);
        Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);
        var temp = FileName + "." + Guid.NewGuid() + ".tmp";
        try { await File.WriteAllBytesAsync(temp, bytes); File.Move(temp, FileName); }
        finally { File.Delete(temp); }
    }
}

static class Catalog
{
    public const string Repo = "lakshitha1992/WallShot";
    public const string Api = "https://api.github.com/repos/" + Repo;
    public static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(45), MaxResponseContentBufferSize = 100_000_000 };
    static Catalog() => Http.DefaultRequestHeaders.UserAgent.ParseAdd("WallShot/1.0");
    public static bool Supported(string name) => Path.GetExtension(name).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg";
    public static bool Safe(string name) => name.Length > 0 && name.TrimEnd(' ', '.') == name
        && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;

    public static async Task<List<Photo>> Online()
    {
        var tree = await Http.GetFromJsonAsync<JsonElement>(Api + "/git/trees/main?recursive=1");
        if (tree.GetProperty("truncated").GetBoolean()) throw new IOException("GitHub returned an incomplete gallery.");
        const string revision = "main";
        List<Photo> result = [];
        foreach (var item in tree.GetProperty("tree").EnumerateArray())
        {
            var parts = item.GetProperty("path").GetString()!.Split('/');
            if (parts is ["galary", var pack, var file] && Safe(pack) && Safe(file) && Supported(file)
                && item.GetProperty("type").GetString() == "blob")
                result.Add(new(pack, file, $"https://raw.githubusercontent.com/{Repo}/{revision}/galary/{Uri.EscapeDataString(pack)}/{Uri.EscapeDataString(file)}"));
        }
        return result;
    }

    public static List<Photo> Local() => Directory.CreateDirectory(Photo.Root).GetDirectories()
        .SelectMany(d => d.GetFiles().Where(f => Supported(f.Name)).Select(f => new Photo(d.Name, f.Name))).ToList();
}


