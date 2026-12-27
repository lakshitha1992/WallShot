using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;
namespace WallShot;

public record Settings(string Server = "http://localhost:5080", bool Calendar = true, int Corner = 1);

public static class Wallpaper
{
    static readonly string Dir = Directory.CreateDirectory(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WallShot")).FullName;
    static string Source => Path.Combine(Dir, "current.img");
    static string Config => Path.Combine(Dir, "settings.json");

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool SystemParametersInfo(int action, int param, string value, int flags);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    public static Settings Load()
    {
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(Config)) ?? new(); }
        catch { return new(); }
    }
    public static void Save(Settings s) => File.WriteAllText(Config, JsonSerializer.Serialize(s));

    public static void Apply(byte[] image)
    {
        File.WriteAllBytes(Source, image);
        Render();
    }

    public static void Render()
    {
        if (!File.Exists(Source)) return;
        SetProcessDPIAware();
        var s = Load();
        int w = GetSystemMetrics(0), h = GetSystemMetrics(1);
        using var src = Image.FromFile(Source);
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            float scale = Math.Max((float)w / src.Width, (float)h / src.Height);
            float sw = src.Width * scale, sh = src.Height * scale;
            g.DrawImage(src, (w - sw) / 2, (h - sh) / 2, sw, sh);
            if (s.Calendar) DrawMonth(g, w, h, s.Corner);
        }
        var output = Path.Combine(Dir, "wallpaper.jpg");
        bmp.Save(output, ImageFormat.Jpeg);
        using (var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
        {
            key?.SetValue("WallpaperStyle", "10");
            key?.SetValue("TileWallpaper", "0");
        }
        if (!SystemParametersInfo(20, 0, output, 3))
            throw new InvalidOperationException("Windows did not accept the wallpaper.");
    }

    static void DrawMonth(Graphics g, int w, int h, int corner)
    {
        float cell = w * 0.028f, pw = cell * 8, ph = cell * 8.8f, m = cell;
        float x = corner % 2 == 0 ? m : w - pw - m;       // 0 TL, 1 TR, 2 BL, 3 BR
        float y = corner < 2 ? m : h - ph - m * 3;        // leave room for taskbar
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var back = new SolidBrush(Color.FromArgb(165, 12, 22, 38));
        using var accent = new SolidBrush(Color.FromArgb(255, 255, 196, 87));
        using var title = new Font("Segoe UI Semibold", cell * .55f, GraphicsUnit.Pixel);
        using var font = new Font("Segoe UI", cell * .42f, GraphicsUnit.Pixel);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.FillRectangle(back, x, y, pw, ph);
        var today = DateTime.Today;
        g.DrawString(today.ToString("MMMM yyyy"), title, Brushes.White, new RectangleF(x, y, pw, cell * 1.6f), center);
        float left = x + cell / 2, top = y + cell * 1.6f;
        string[] names = { "Mo", "Tu", "We", "Th", "Fr", "Sa", "Su" };
        for (int i = 0; i < 7; i++)
            g.DrawString(names[i], font, accent, new RectangleF(left + i * cell, top, cell, cell), center);
        var first = new DateTime(today.Year, today.Month, 1);
        int offset = ((int)first.DayOfWeek + 6) % 7;
        for (int d = 1; d <= DateTime.DaysInMonth(today.Year, today.Month); d++)
        {
            int n = offset + d - 1;
            var r = new RectangleF(left + n % 7 * cell, top + (n / 7 + 1) * cell, cell, cell);
            if (d == today.Day) g.FillEllipse(accent, r);
            g.DrawString(d.ToString(), font, d == today.Day ? Brushes.Black : Brushes.White, r, center);
        }
    }

    // Redraw at sign-in and just after midnight. No admin rights needed.
    public static void Schedule(bool on)
    {
        var command = $"\"{Environment.ProcessPath}\" --refresh";
        using var run = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        if (on) run.SetValue("WallShot", command); else run.DeleteValue("WallShot", false);
        var psi = new ProcessStartInfo("schtasks") { CreateNoWindow = true };
        string[] args = on
            ? ["/Create", "/F", "/SC", "DAILY", "/ST", "00:01", "/TN", "WallShotCalendar", "/TR", command]
            : ["/Delete", "/F", "/TN", "WallShotCalendar"];
        foreach (var a in args) psi.ArgumentList.Add(a);
        Process.Start(psi);
    }
}
