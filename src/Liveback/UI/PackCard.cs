using Liveback.Packs;

namespace Liveback.UI;

public sealed class PackCard : Control
{
    public readonly InstalledPack Pack;
    private readonly Bitmap? _snapshot;
    private bool _hover;
    private bool _active;

    public event Action<PackCard>? OnSelected;
    public event Action<PackCard>? OnApply;

    public PackCard(InstalledPack pack)
    {
        Pack = pack;
        Size = new Size(248, 190);
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

        try { _snapshot = PreviewSnapshot.Render(pack, Width - 16, 118); }
        catch { _snapshot = null; }
    }

    public void SetActive(bool active)
    {
        _active = active;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _snapshot?.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left) OnSelected?.Invoke(this);
        if (e.Button == MouseButtons.Left && e.Clicks >= 2) OnApply?.Invoke(this);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        var back = _hover ? Theme.CardBackHover : Theme.CardBack;
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = Theme.Round(bounds, 10))
        {
            using (var b = new SolidBrush(back)) g.FillPath(b, path);
            using (var p = new Pen(_active ? Theme.Accent : Theme.CardBorder, _active ? 1.6f : 1f))
                g.DrawPath(p, path);
        }

        var imgRect = new Rectangle(8, 8, Width - 16, 118);
        using (var clip = Theme.Round(imgRect, 7))
        {
            g.SetClip(clip);
            if (_snapshot != null)
                g.DrawImage(_snapshot, imgRect);
            else
                using (var b = new SolidBrush(Color.FromArgb(10, 12, 16)))
                    g.FillRectangle(b, imgRect);
            g.ResetClip();
        }

        TextRenderer.DrawText(g, Pack.Name, new Font("Segoe UI Semibold", 9.75f),
            new Rectangle(12, 132, Width - 24, 20), Theme.Text,
            TextFormatFlags.EndEllipsis | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

        TextRenderer.DrawText(g, string.IsNullOrEmpty(Pack.Author) ? "yerel paket" : Pack.Author,
            new Font("Segoe UI", 8.25f),
            new Rectangle(12, 152, Width - 24, 16), Theme.TextDim,
            TextFormatFlags.EndEllipsis | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

        if (_active)
        {
            var badge = new Rectangle(Width - 62, 12, 46, 18);
            using (var path = Theme.Round(badge, 9))
                using (var b = new SolidBrush(Color.FromArgb(200, 80, 220, 160)))
                    g.FillPath(b, path);
            TextRenderer.DrawText(g, "AKTİF", new Font("Segoe UI", 7.5f, FontStyle.Bold), badge,
                Color.FromArgb(10, 14, 12), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
