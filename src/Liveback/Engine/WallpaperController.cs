using System.Collections.Concurrent;
using Liveback.Packs;

namespace Liveback.Engine;

/// <summary>
/// Duvar kağıdı penceresi + sahne + zamanlayıcıyı yönetir.
/// Shell thread'inden gelen komutlar kuyruğa alınır ve UI thread'inde uygulanır.
/// </summary>
public sealed class WallpaperController : IDisposable
{
    private readonly WallpaperForm _form;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly ConcurrentQueue<Action> _commands = new();
    private Scene? _scene;
    private double _lastTick;
    private double _fps;
    private bool _paused;
    private string _activeId = "";

    public WallpaperController(AppConfig config)
    {
        _fps = Math.Clamp(config.Fps, 1, 60);
        _paused = config.Paused;
        _activeId = config.Active;

        _form = new WallpaperForm();
        _form.ScreenChanged += () => LoadActive();
        _timer = new System.Windows.Forms.Timer { Interval = TimerInterval() };
        _timer.Tick += OnTick;
    }

    public string ActiveId => _activeId;
    public bool Paused => _paused;
    public double Fps => _fps;

    public void Start()
    {
        _form.Show();
        LoadActive();
        _timer.Start();
    }

    private int TimerInterval() => Math.Max(16, (int)(1000.0 / _fps));

    public void Post(Action action) => _commands.Enqueue(action);

    public void ApplyPack(string packId)
    {
        Post(() =>
        {
            _activeId = packId;
            LoadActive();
        });
    }

    public void SetFps(double fps)
    {
        Post(() =>
        {
            _fps = Math.Clamp(fps, 1, 60);
            _timer.Interval = TimerInterval();
        });
    }

    public void SetPaused(bool paused) => Post(() => _paused = paused);

    /// <summary>Duvar kağıdı penceresini masaüstü katmanına yeniden yerleştirir.</summary>
    public void RepositionWallpaper() => Post(() => _form.Reapply());

    private void LoadActive()
    {
        try
        {
            var packs = Packs.PackManager.ListAll();
            var pack = packs.FirstOrDefault(p => p.Id == _activeId)
                ?? packs.FirstOrDefault(p => p.Id == "let-it-happen")
                ?? packs.FirstOrDefault();
            if (pack == null) return;
            _activeId = pack.Id;
            var bounds = _form.Bounds;
            _scene?.Dispose();
            _scene = Scene.Load(pack, bounds.Width, bounds.Height);
            _form.SetScene(_scene);
            _lastTick = Environment.TickCount64 / 1000.0;
            if (pack.Manifest.Fps >= 1)
            {
                _fps = Math.Clamp(pack.Manifest.Fps, 1, 60);
                _timer.Interval = TimerInterval();
            }
        }
        catch
        {
            // paket yüklenemezse eski sahne ekranda kalır
        }
    }

    private DateTime _lastParentCheck = DateTime.MinValue;

    private void OnTick(object? sender, EventArgs e)
    {
        while (_commands.TryDequeue(out var cmd))
        {
            try { cmd(); } catch { }
        }

        // explorer.exe yeniden başlatıldıysa ya da ilk yerleşim başarısızsa kurtar
        if ((DateTime.Now - _lastParentCheck).TotalSeconds > 30)
        {
            _lastParentCheck = DateTime.Now;
            try
            {
                if (_form.IsBehindDesktopIcons == false)
                {
                    Diag.Log("Otomatik kurtarma: pencere WorkerW'de değil, yeniden yerleştiriliyor.");
                    _form.Reapply();
                }
            }
            catch { }
        }

        if (_scene == null || _paused) return;

        try
        {
            double now = Environment.TickCount64 / 1000.0;
            double dt = Math.Clamp(now - _lastTick, 0.001, 0.5);
            _lastTick = now;

            var current = _scene.Step(dt);
            _form.Present(current, _scene.Previous);
            _scene.Swap();
        }
        catch
        {
            // tek karelik hata döngüyü öldürmesin; bir sonraki tikte yeniden denenir
        }
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Dispose();
        _scene?.Dispose();
        _form.Dispose();
    }
}
