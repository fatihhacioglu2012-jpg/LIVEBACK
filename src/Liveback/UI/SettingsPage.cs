using Liveback.Engine;
using Liveback.Packs;
using Microsoft.Win32;

namespace Liveback.UI;

public sealed class SettingsPage : UserControl
{
    private readonly WallpaperController _controller;
    private readonly AppConfig _config;
    private readonly NumericUpDown _fps;
    private readonly CheckBox _pause;
    private readonly CheckBox _startup;

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "Liveback";

    public SettingsPage(WallpaperController controller, AppConfig config)
    {
        _controller = controller;
        _config = config;
        DoubleBuffered = true;
        BackColor = Theme.WindowBack;

        var header = new Label
        {
            Text = "Ayarlar",
            Font = new Font("Segoe UI Semibold", 14f, FontStyle.Bold),
            ForeColor = Theme.Text,
            Location = new Point(4, 6),
            AutoSize = true,
        };
        Controls.Add(header);

        var card = new Panel
        {
            Location = new Point(4, 48),
            Size = new Size(460, 300),
            BackColor = Theme.CardBack,
        };
        Controls.Add(card);

        var fpsLabel = new Label
        {
            Text = "Kare hızı (fps) — düşük = daha az CPU",
            Location = new Point(20, 20),
            AutoSize = true,
            ForeColor = Theme.Text,
        };
        card.Controls.Add(fpsLabel);

        _fps = new NumericUpDown
        {
            Location = new Point(20, 44),
            Size = new Size(80, 26),
            Minimum = 1,
            Maximum = 30,
            Value = (decimal)Math.Clamp(config.Fps, 1, 30),
            BackColor = Theme.WindowBack,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
        };
        _fps.ValueChanged += (_, _) =>
        {
            _config.Fps = (double)_fps.Value;
            _controller.SetFps(_config.Fps);
            PackManager.SaveConfig(_config);
        };
        card.Controls.Add(_fps);

        _pause = new CheckBox
        {
            Text = "Duvar kağıdını duraklat",
            Location = new Point(20, 86),
            AutoSize = true,
            ForeColor = Theme.Text,
            Checked = config.Paused,
        };
        _pause.CheckedChanged += (_, _) =>
        {
            _config.Paused = _pause.Checked;
            _controller.SetPaused(_pause.Checked);
            PackManager.SaveConfig(_config);
        };
        card.Controls.Add(_pause);

        _startup = new CheckBox
        {
            Text = "Windows başlangıcında arka planda çalıştır",
            Location = new Point(20, 116),
            AutoSize = true,
            ForeColor = Theme.Text,
            Checked = config.LaunchOnStartup,
        };
        _startup.CheckedChanged += (_, _) =>
        {
            _config.LaunchOnStartup = _startup.Checked;
            PackManager.SaveConfig(_config);
            SetStartup(_startup.Checked);
        };
        card.Controls.Add(_startup);

        var diagButton = new Button
        {
            Text = "Tanılama Günlüğünü Aç",
            Location = new Point(20, 196),
            Size = new Size(180, 30),
            FlatStyle = FlatStyle.Flat,
            ForeColor = Theme.Text,
            BackColor = Theme.WindowBack,
            Cursor = Cursors.Hand,
        };
        diagButton.FlatAppearance.BorderColor = Theme.CardBorder;
        diagButton.Click += (_, _) =>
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
        };
        card.Controls.Add(diagButton);

        var info = new Label
        {
            Location = new Point(20, 240),
            AutoSize = true,
            ForeColor = Theme.TextDim,
            Font = new Font("Segoe UI", 8.5f),
            Text = "Panel kapatıldığında uygulama tepside çalışmaya devam eder.\nTamamen çıkmak için tepsi simgesi → Çıkış.",
        };
        card.Controls.Add(info);
    }

    public static void SetStartup(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key == null) return;
            if (enable)
                key.SetValue(RunValue, $"\"{Application.ExecutablePath}\" --hidden");
            else if (key.GetValue(RunValue) != null)
                key.DeleteValue(RunValue);
        }
        catch { }
    }

    public void Reload() { }
}
