using Liveback.Engine;
using Liveback.Packs;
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

        PackManager.InstallBuiltIns();
        var config = PackManager.LoadConfig();
        var controller = new WallpaperController(config);
        _controller = controller;

        if (args.Contains("--hidden"))
        {
            RunHidden(controller, config);
            return;
        }

        RunWithShell(controller, config);
    }

    private static void RunHidden(WallpaperController controller, AppConfig config)
    {
        using var tray = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = Theme.Title + " — karakter duvar kağıdı",
            Visible = true,
        };
        var menu = new ContextMenuStrip();
        var openItem = new ToolStripMenuItem("Paneli Aç");
        var exitItem = new ToolStripMenuItem("Çıkış");
        menu.Items.Add(openItem);
        menu.Items.Add("Duvar Kağıdını Yeniden Yerleştir", null, (_, _) => controller.RepositionWallpaper());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);
        tray.ContextMenuStrip = menu;

        ShellThread? shellThread = new ShellThread(controller, config);
        openItem.Click += (_, _) => shellThread?.Start();
        exitItem.Click += (_, _) => Environment.Exit(0);

        controller.Start();
        Application.Run();

        tray.Visible = false;
    }

    private sealed class ShellThread
    {
        private readonly WallpaperController _controller;
        private readonly AppConfig _config;
        private Thread? _thread;

        public ShellThread(WallpaperController controller, AppConfig config)
        {
            _controller = controller;
            _config = config;
        }

        public bool IsAlive => _thread?.IsAlive == true;

        public void Start()
        {
            if (IsAlive) return;
            var controller = _controller;
            var config = _config;
            _thread = new Thread(() =>
            {
                Application.EnableVisualStyles();
                Application.Run(new ShellForm(controller, config));
            });
            _thread.SetApartmentState(ApartmentState.STA);
            _thread.Start();
        }
    }

    private static void RunWithShell(WallpaperController controller, AppConfig config)
    {
        var shellThread = new ShellThread(controller, config);
        shellThread.Start();

        controller.Start();
        Application.Run();
    }
}
