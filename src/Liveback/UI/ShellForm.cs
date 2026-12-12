using Liveback.Engine;
using Liveback.Packs;

namespace Liveback.UI;

/// <summary>Kenarlıklı, sürüklenebilir başlık çubuğu olan modern koyu kabuk penceresi.</summary>
public sealed class ShellForm : Form
{
    private readonly WallpaperController _controller;
    private readonly AppConfig _config;
    private readonly Panel _sidebar;
    private readonly Panel _content;
    private readonly List<NavButton> _navButtons = new();
    private HomePage? _home;
    private AddPage? _add;
    private SettingsPage? _settings;
    private readonly NotifyIcon _tray;

    public ShellForm(WallpaperController controller, AppConfig config)
    {
        _controller = controller;
        _config = config;

        Text = Theme.Title;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1020, 660);
        MinimumSize = new Size(880, 560);
        BackColor = Theme.WindowBack;
        ForeColor = Theme.Text;
        DoubleBuffered = true;
        Font = new Font("Segoe UI", 9.75f);

        _sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 218,
            BackColor = Theme.SidebarBack,
        };
        _sidebar.Paint += Sidebar_Paint;
        _sidebar.MouseDown += Sidebar_Drag;
        Controls.Add(_sidebar);

        _content = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.WindowBack,
            Padding = new Padding(24, 12, 24, 20),
        };
        Controls.Add(_content);
        _content.BringToFront();

        BuildSidebar();

        _tray = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = Theme.Title + " — karakter duvar kağıdı",
            Visible = true,
        };
        var trayMenu = new ContextMenuStrip();
        trayMenu.Items.Add("Paneli Göster", null, (_, _) => { Show(); WindowState = FormWindowState.Normal; Activate(); });
        trayMenu.Items.Add("Duvar Kağıdını Duraklat / Devam", null, (_, _) => TogglePause());
        trayMenu.Items.Add("Duvar Kağıdını Yeniden Yerleştir", null, (_, _) => _controller.RepositionWallpaper());
        trayMenu.Items.Add("Tanılama Günlüğü", null, (_, _) => OpenDiagnostics());
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("Çıkış", null, (_, _) => ExitApp());
        _tray.ContextMenuStrip = trayMenu;
        _tray.DoubleClick += (_, _) => { Show(); WindowState = FormWindowState.Normal; Activate(); };

        var closeBtn = MakeTitleButton("✕", (_, _) => { Hide(); });
        var minBtn = MakeTitleButton("—", (_, _) => WindowState = FormWindowState.Minimized);
        Controls.Add(closeBtn);
        Controls.Add(minBtn);
        closeBtn.BringToFront();
        minBtn.BringToFront();
        PositionTitleButtons(closeBtn, minBtn);
        Resize += (_, _) => PositionTitleButtons(closeBtn, minBtn);

        Shown += (_, _) => Navigate(0);
        FormClosing += (_, e) =>
        {
            if (!_exiting)
            {
                e.Cancel = true;
                Hide();
            }
        };
    }

    private void PositionTitleButtons(Control close, Control min)
    {
        close.Location = new Point(Width - close.Width - 10, 10);
        min.Location = new Point(Width - close.Width - min.Width - 18, 10);
    }

    private Button MakeTitleButton(string text, EventHandler onClick)
    {
        var b = new Button
        {
            Size = new Size(34, 26),
            FlatStyle = FlatStyle.Flat,
            Text = text,
            ForeColor = Theme.TextDim,
            BackColor = Theme.SidebarBack,
            Font = new Font("Segoe UI", 10f),
            TabStop = false,
            Cursor = Cursors.Hand,
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Theme.CardBackHover;
        b.Click += onClick;
        return b;
    }

    private void BuildSidebar()
    {
        var logo = new Label
        {
            Text = Theme.Title,
            Font = new Font("Segoe UI Semibold", 17f, FontStyle.Bold),
            ForeColor = Theme.Text,
            Location = new Point(22, 22),
            AutoSize = true,
        };
        _sidebar.Controls.Add(logo);

        var sub = new Label
        {
            Text = "karakter duvar kağıdı",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Theme.TextDim,
            Location = new Point(24, 52),
            AutoSize = true,
        };
        _sidebar.Controls.Add(sub);

        string[] labels = { "Arka Planlar", "Paket Ekle", "Ayarlar" };
        string[] icons = { "▣", "⊕", "⚙" };
        for (int i = 0; i < labels.Length; i++)
        {
            var nav = new NavButton(icons[i], labels[i], i);
            nav.Location = new Point(14, 92 + i * 46);
            nav.OnSelected += Navigate;
            _sidebar.Controls.Add(nav);
            _navButtons.Add(nav);
        }

        var footer = new Label
        {
            Text = "RAM dostu · karakter motoru v1",
            Font = new Font("Segoe UI", 8f),
            ForeColor = Color.FromArgb(90, 97, 115),
            Location = new Point(22, Height - 60),
            AutoSize = true,
        };
        _sidebar.Controls.Add(footer);
        footer.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
    }

    private void Navigate(int index)
    {
        foreach (var n in _navButtons) n.SetSelected(n.Index == index);
        if (index != 0) _home?.PausePreview();
        Control? page = index switch
        {
            0 => _home ??= new HomePage(_controller, _config),
            1 => _add ??= new AddPage(_controller, _config),
            _ => _settings ??= new SettingsPage(_controller, _config),
        };
        if (index == 0) _home?.Reload();
        if (index == 1) _add?.Reload();
        ShowPage(page);
    }

    private void ShowPage(Control? page)
    {
        _content.Controls.Clear();
        if (page == null) return;
        page.Dock = DockStyle.Fill;
        _content.Controls.Add(page);
    }

    private void TogglePause()
    {
        _config.Paused = !_config.Paused;
        _controller.SetPaused(_config.Paused);
        Packs.PackManager.SaveConfig(_config);
    }

    private void OpenDiagnostics()
    {
        try
        {
            if (!File.Exists(Diag.LogPath))
                Diag.Log("Günlük boştu; kayıt oluşturuldu.");
            System.Diagnostics.Process.Start("notepad.exe", $"\"{Diag.LogPath}\"");
        }
        catch (Exception ex)
        {
            MessageBox.Show("Günlük açılamadı: " + ex.Message + "\n" + Diag.LogPath,
                "Tanılama", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private bool _exiting;

    private void ExitApp()
    {
        _exiting = true;
        _tray.Visible = false;
        Packs.PackManager.SaveConfig(_config);
        Close();
        Application.Exit();
        Environment.Exit(0);
    }

    private void Sidebar_Drag(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 0x2, 0);
        }
    }

    private void Sidebar_Paint(object? sender, PaintEventArgs e)
    {
        using var p = new Pen(Theme.CardBorder, 1);
        e.Graphics.DrawLine(p, _sidebar.Width - 1, 0, _sidebar.Width - 1, _sidebar.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var p = new Pen(Theme.CardBorder, 1);
        e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape) { Hide(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
}
