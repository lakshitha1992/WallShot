using Microsoft.UI.Xaml;
namespace WallShot;
public partial class App : Application
{
    Window? window;
    public App() => InitializeComponent();
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        // Silent mode: redraw the calendar and quit, so nothing stays in RAM.
        if (Environment.GetCommandLineArgs().Contains("--refresh"))
        {
            try { Wallpaper.Render(); } finally { Environment.Exit(0); }
        }
        window = new MainWindow();
        window.Activate();
    }
}
