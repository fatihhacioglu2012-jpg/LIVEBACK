using Liveback.Engine;
using Liveback.Packs;

namespace Liveback.UI;

public sealed class HomePage : UserControl
{
    private readonly WallpaperController _controller;
    private readonly AppConfig _config;
    private readonly FlowLayoutPanel _cards;
    private readonly Panel _detail;
    private readonly PictureBox _previewBox;
    private readonly Label _detailName;
    private readonly Label _detailMeta;
    private readonly Label _detailDesc;
    private readonly Button _applyButton;
    private readonly Button _deleteButton;
    private readonly System.Windows.Forms.Timer _previewTimer;

    private List<InstalledPack> _packs = new();
    private InstalledPack? _selected;
    private Scene? _previewScene;
    private GlyphRenderer? _previewRenderer;

    public HomePage(WallpaperController controller, AppConfig config)
    {
        _controller = controller;
        _config = config;
        DoubleBuffered = true;
        BackColor = Theme.WindowBack;

        var header = new Label
        {
            Text = "Arka Planlar",
            Font = new Font("Segoe UI Semibold", 14f, FontStyle.Bold),
            ForeColor = Theme.Text,
            Location = new Point(4, 6),
            AutoSize = true,
        };
        Controls.Add(header);

        _cards = new FlowLayoutPanel
        {
            Location = new Point(4, 44),
            Size = new Size(600, Height - 60),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left,
            AutoScroll = true,
            BackColor = Theme.WindowBack,
            Padding = new Padding(0, 0, 8, 0),
        };
        Controls.Add(_cards);

        _detail = new Panel
        {
            Size = new Size(300, Height - 60),
            Location = new Point(620, 44),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right,
            BackColor = Theme.CardBack,
        };
        Controls.Add(_detail);

        _previewBox = new PictureBox
        {
            Location = new Point(16, 16),
            Size = new Size(268, 150),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.FromArgb(8, 9, 13),
        };
        _detail.Controls.Add(_previewBox);

        _detailName = new Label
        {
            Location = new Point(18, 178),
            Size = new Size(264, 24),
            Font = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold),
            ForeColor = Theme.Text,
        };
        _detail.Controls.Add(_detailName);

        _detailMeta = new Label
        {
            Location = new Point(18, 202),
            Size = new Size(264, 18),
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Theme.TextDim,
        };
        _detail.Controls.Add(_detailMeta);

        _detailDesc = new Label
        {
            Location = new Point(18, 226),
            Size = new Size(264, 110),
            Font = new Font("Segoe UI", 8.75f),
            ForeColor = Theme.TextDim,
        };
        _detail.Controls.Add(_detailDesc);

        _applyButton = MakeAccentButton("Duvar Kağıdı Yap", new Point(18, 356));
        _applyButton.Click += (_, _) => ApplySelected();
        _detail.Controls.Add(_applyButton);

        _deleteButton = new Button
        {
            Text = "Kaldır",
            Location = new Point(190, 356),
            Size = new Size(94, 34),
            FlatStyle = FlatStyle.Flat,
            ForeColor = Theme.Danger,
            BackColor = Theme.CardBack,
            Cursor = Cursors.Hand,
        };
        _deleteButton.FlatAppearance.BorderColor = Color.FromArgb(90, 60, 40, 44);
        _deleteButton.Click += (_, _) => DeleteSelected();
        _detail.Controls.Add(_deleteButton);

        _previewTimer = new System.Windows.Forms.Timer { Interval = 90 };
        _previewTimer.Tick += (_, _) => StepPreview();

        Reload();
        Resize += (_, _) =>
        {
            _cards.Size = new Size(Math.Max(320, Width - 360), Height - 60);
            _detail.Location = new Point(Width - 324, 44);
            _detail.Size = new Size(300, Height - 60);
        };
    }

    private static Button MakeAccentButton(string text, Point location)
    {
        var b = new Button
        {
            Text = text,
            Location = location,
            Size = new Size(160, 34),
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Theme.Accent,
            Cursor = Cursors.Hand,
            Font = new Font("Segoe UI Semibold", 9.5f),
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Color.FromArgb(140, 126, 255);
        return b;
    }

    public void Reload()
    {
        _packs = PackManager.ListAll();
        _cards.Controls.Clear();
        foreach (var pack in _packs)
        {
            var card = new PackCard(pack);
            card.OnSelected += c => SelectPack(c.Pack);
            card.OnApply += _ => ApplySelected();
            _cards.Controls.Add(card);
            if (pack.Id == _config.Active) card.SetActive(true);
        }
        var active = _packs.FirstOrDefault(p => p.Id == _config.Active) ?? _packs.FirstOrDefault();
        if (active != null) SelectPack(active);
        else ShowEmptyDetail();
    }

    private PackCard? FindCard(InstalledPack pack) =>
        _cards.Controls.OfType<PackCard>().FirstOrDefault(c => c.Pack.Id == pack.Id);

    private void ShowEmptyDetail()
    {
        _detailName.Text = "Paket yok";
        _detailMeta.Text = "";
        _detailDesc.Text = "\"Paket Ekle\" bölümünden bir .livepack dosyası yükleyin.";
        _applyButton.Enabled = false;
        _deleteButton.Enabled = false;
        _previewBox.Image = null;
        StopPreview();
    }

        private void SelectPack(InstalledPack? pack)
    {
        if (pack == null) return;
        _selected = pack;
        _detailName.Text = pack.Name;
        _detailMeta.Text = string.IsNullOrEmpty(pack.Author) ? "yerel paket" : "yazan: " + pack.Author;
        _detailDesc.Text = string.IsNullOrWhiteSpace(pack.Description)
            ? "Bu paket açıklama içermiyor."
            : pack.Description;
        _applyButton.Enabled = true;
        _deleteButton.Enabled = true;
        StartPreview(pack);
    }

    private void StartPreview(InstalledPack pack)
    {
        StopPreview();
        try
        {
            _previewScene = Scene.Load(pack, _previewBox.Width, _previewBox.Height, 4, 7);
            _previewRenderer = new GlyphRenderer(_previewScene);
            _previewBox.BackColor = _previewScene.Background;
            _previewTimer.Start();
        }
        catch
        {
            _previewBox.Image = null;
        }
    }

    public void PausePreview() => StopPreview();

    private void StopPreview()
    {
        _previewTimer.Stop();
        _previewScene?.Dispose();
        _previewScene = null;
        _previewRenderer?.Dispose();
        _previewRenderer = null;
    }

    private void StepPreview()
    {
        if (_previewScene == null || _previewRenderer == null) return;
        var current = _previewScene.Step(0.09);
        _previewScene.Swap();
        var bmp = new Bitmap(_previewBox.Width, _previewBox.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bmp))
            _previewRenderer.DrawFull(g, current);
        var old = _previewBox.Image;
        _previewBox.Image = bmp;
        old?.Dispose();
    }

    private void ApplySelected()
    {
        if (_selected == null) return;
        _config.Active = _selected.Id;
        if (_selected.Manifest.Fps >= 1)
            _config.Fps = Math.Clamp(_selected.Manifest.Fps, 1, 30);
        PackManager.SaveConfig(_config);
        _controller.ApplyPack(_selected.Id);
        foreach (var c in _cards.Controls.OfType<PackCard>())
            c.SetActive(c.Pack.Id == _selected.Id);
    }

    private void DeleteSelected()
    {
        if (_selected == null) return;
        var id = _selected.Id;
        var confirm = MessageBox.Show(
            $"'{_selected.Name}' paketi kaldırılsın mı?", "Paketi Kaldır",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;
        try { PackManager.Delete(id); } catch { }
        if (_config.Active == id)
        {
            _config.Active = "";
            PackManager.SaveConfig(_config);
            _controller.ApplyPack("");
        }
        SelectPack((InstalledPack?)null);
        ShowEmptyDetail();
        Reload();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _previewTimer.Dispose();
            StopPreview();
        }
        base.Dispose(disposing);
    }
}
