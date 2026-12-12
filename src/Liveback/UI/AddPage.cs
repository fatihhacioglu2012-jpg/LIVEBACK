using Liveback.Engine;
using Liveback.Packs;

namespace Liveback.UI;

public sealed class AddPage : UserControl
{
    private readonly WallpaperController _controller;
    private readonly AppConfig _config;
    private readonly Panel _dropZone;
    private readonly Label _dropLabel;
    private readonly ListView _installed;

    public AddPage(WallpaperController controller, AppConfig config)
    {
        _controller = controller;
        _config = config;
        DoubleBuffered = true;
        BackColor = Theme.WindowBack;

        var header = new Label
        {
            Text = "Paket Ekle",
            Font = new Font("Segoe UI Semibold", 14f, FontStyle.Bold),
            ForeColor = Theme.Text,
            Location = new Point(4, 6),
            AutoSize = true,
        };
        Controls.Add(header);

        _dropZone = new Panel
        {
            Location = new Point(4, 48),
            Size = new Size(Width - 8, 170),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BackColor = Theme.CardBack,
            AllowDrop = true,
            Cursor = Cursors.Hand,
        };
        _dropZone.Paint += DropZone_Paint;
        _dropZone.Click += (_, _) => PickFile();
        _dropZone.DragEnter += (_, e) =>
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true) e.Effect = DragDropEffects.Copy;
        };
        _dropZone.DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
                InstallFile(files[0]);
        };
        Controls.Add(_dropZone);

        _dropLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Theme.TextDim,
            Font = new Font("Segoe UI", 10.5f),
            Text = "⊕   .livepack dosyasını buraya sürükle\nveya seçmek için tıkla",
        };
        _dropLabel.Click += (_, _) => PickFile();
        _dropZone.Controls.Add(_dropLabel);

        var formatInfo = new Label
        {
            Location = new Point(8, 236),
            Size = new Size(Width - 16, 96),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            ForeColor = Theme.TextDim,
            Font = new Font("Consolas", 8.75f),
            Text = ".livepack = zip paketi\n" +
                   "  manifest.json   → ad, fps, arka plan, katman ve efekt tanımları\n" +
                   "  frames/*.txt    → karakter kareleri ({i} ile numaralanır)\n" +
                   "  paket kurulduğunda %APPDATA%\\Liveback\\packs altına açılır",
        };
        Controls.Add(formatInfo);

        var installedHeader = new Label
        {
            Location = new Point(8, 344),
            Text = "Kurulu paketler",
            Font = new Font("Segoe UI Semibold", 10f),
            ForeColor = Theme.Text,
            AutoSize = true,
        };
        Controls.Add(installedHeader);

        _installed = new ListView
        {
            Location = new Point(8, 370),
            Size = new Size(Width - 16, Height - 386),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            View = View.Details,
            FullRowSelect = true,
            HeaderStyle = ColumnHeaderStyle.Nonclickable,
            BackColor = Theme.CardBack,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.None,
        };
        _installed.Columns.Add("Ad", 240);
        _installed.Columns.Add("Kimlik", 180);
        _installed.Columns.Add("Yazan", 160);
        _installed.Columns.Add("Kare Hızı", 90);
        Controls.Add(_installed);

        Resize += (_, _) =>
        {
            _dropZone.Size = new Size(Width - 8, 170);
            formatInfo.Size = new Size(Width - 16, 96);
            _installed.Size = new Size(Width - 16, Height - 386);
        };
    }

    private void DropZone_Paint(object? sender, PaintEventArgs e)
    {
        using var pen = new Pen(Theme.Accent, 1.6f);
        pen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
        using var path = Theme.Round(new Rectangle(6, 6, _dropZone.Width - 13, _dropZone.Height - 13), 10);
        e.Graphics.DrawPath(pen, path);
    }

    private void PickFile()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Liveback paketi seç",
            Filter = "Liveback Paketi (*.livepack)|*.livepack|Zip Arşivi (*.zip)|*.zip",
        };
        if (dialog.ShowDialog() == DialogResult.OK)
            InstallFile(dialog.FileName);
    }

    private void InstallFile(string path)
    {
        try
        {
            var pack = PackManager.Install(path);
            Reload();
            MessageBox.Show($"'{pack.Name}' kuruldu.", "Paket Eklendi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Paket kurulamadı:\n" + ex.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void Reload()
    {
        _installed.Items.Clear();
        foreach (var pack in PackManager.ListAll())
        {
            var item = new ListViewItem(new[]
            {
                pack.Name, pack.Id, pack.Author,
                pack.Manifest.Fps.ToString("0.#") + " fps",
            });
            _installed.Items.Add(item);
        }
    }
}
