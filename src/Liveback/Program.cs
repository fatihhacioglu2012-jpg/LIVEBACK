using Liveback.Engine;
using Liveback.UI;

namespace Liveback;

internal static class Program
{
    private static WallpaperController? _controller;

    public static WallpaperController? Controller => _controller;

    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        Packs.PackManager.InstallBuiltIns();
        var config = Packs.PackManager.LoadConfig();

        if (args.Contains("--hidden"))
        {
            // shell olmadan yalnız duvar kağıdı
            _controller = new WallpaperController(config);
            _controller.Start();
            Application.Run();
            return;
        }

        _controller = new WallpaperController(config);

        var shellThread = new Thread(() =>
        {
            Application.EnableVisualStyles();
            Application.Run(new ShellForm(_controller, config));
        });
        shellThread.SetApartmentState(ApartmentState.STA);
        shellThread.Start();

        _controller.Start();
        Application.Run();
    }
}
