using System.Runtime.InteropServices;

namespace Liveback.Engine;

/// <summary>
/// Duvar kağıdı simgelerinin ARKASINA yerleşen çerçevesiz render penceresi.
/// Progman'a 0x052C mesajı atılıp ikinci WorkerW bulunur ve pencere ona parent edilir.
/// </summary>
public sealed class WallpaperForm : Form
{
    private Scene? _scene;
    private GlyphRenderer? _renderer;
    private Brush? _bgBrush;
    private bool _applied;

    public event Action? ScreenChanged;

    public WallpaperForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        Enabled = false;
        var screen = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
        Bounds = screen;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque | ControlStyles.UserPaint, true);
    }

    public int ScreenWidth => Bounds.Width;
    public int ScreenHeight => Bounds.Height;

    public void SetScene(Scene scene)
    {
        _renderer?.Dispose();
        _renderer = null;
        _scene = scene;
        _bgBrush?.Dispose();
        _bgBrush = new SolidBrush(scene.Background);
        BackColor = scene.Background;
        _renderer = new GlyphRenderer(scene);
        Invalidate();
    }

    public void Present(CellBuffer current, CellBuffer previous)
    {
        if (_scene == null || _renderer == null) return;
        var dirty = current.DirtyBounds(previous);
        if (dirty.IsEmpty) return;
        Invalidate(new Rectangle(
            dirty.X * _renderer.CellW, dirty.Y * _renderer.CellH,
            dirty.Width * _renderer.CellW, dirty.Height * _renderer.CellH));
        Update();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ApplyBehindDesktopIcons();
    }

    private void ApplyBehindDesktopIcons()
    {
        if (_applied) return;
        _applied = true;
        try
        {
            IntPtr progman = FindWindow("Progman", null);
            SendMessageTimeout(progman, 0x052C, IntPtr.Zero, IntPtr.Zero,
                SendMessageTimeoutFlags.SMTO_NORMAL, 1000, out _);

            IntPtr workerw = FindWorkerBehindShell();
            if (workerw != IntPtr.Zero)
                SetParent(Handle, workerw);
            SetWindowPos(Handle, HWND_BOTTOM, Bounds.Left, Bounds.Top, Bounds.Width, Bounds.Height,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }
        catch
        {
            // WorkerW bulunamazsa pencere normal masaüstü arkasında kalır; uygulama çalışmaya devam eder.
        }
    }

    private static IntPtr FindWorkerBehindShell()
    {
        IntPtr result = IntPtr.Zero;
        EnumWindows((top, _lParam) =>
        {
            IntPtr shell = FindWindowEx(top, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (shell != IntPtr.Zero)
            {
                result = FindWindowEx(IntPtr.Zero, top, "WorkerW", null);
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return result;
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_DISPLAYCHANGE = 0x007E;
        if (m.Msg == WM_DISPLAYCHANGE)
        {
            var screen = Screen.PrimaryScreen?.Bounds ?? Bounds;
            Bounds = screen;
            ScreenChanged?.Invoke();
        }
        base.WndProc(ref m);
    }

    protected override void OnPaintBackground(PaintEventArgs e) { /* opak stilde biz boyarız */ }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_scene == null || _renderer == null || _bgBrush == null) return;
        e.Graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
        e.Graphics.FillRectangle(_bgBrush, e.ClipRectangle);
        e.Graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;
        var cell = new Rectangle(
            e.ClipRectangle.X / _renderer.CellW, e.ClipRectangle.Y / _renderer.CellH,
            (e.ClipRectangle.Width + _renderer.CellW - 1) / _renderer.CellW + 1,
            (e.ClipRectangle.Height + _renderer.CellH - 1) / _renderer.CellH + 1);
        cell.Intersect(new Rectangle(0, 0, _scene.GridWidth, _scene.GridHeight));
        if (!cell.IsEmpty)
            _renderer.Draw(e.Graphics, _scene.Current, _scene.Previous, cell);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE: odağı asla çalmasın
            return cp;
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string lpClassName, string? lpWindowName);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string? windowName);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool SetParent(IntPtr child, IntPtr parent);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int w, int h, uint flags);
    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, SendMessageTimeoutFlags flags, int timeout, out IntPtr result);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    private enum SendMessageTimeoutFlags : uint { SMTO_NORMAL = 0x0 }

    private static readonly IntPtr HWND_BOTTOM = new(1);
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOACTIVATE = 0x0010;
}
