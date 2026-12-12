namespace Liveback.UI;

/// <summary>Kenar geçişli, seçili durumu olan özel yan menü düğmesi.</summary>
public sealed class NavButton : Control
{
    public readonly int Index;
    private readonly string _icon;
    private bool _selected;
    private bool _hover;

    public event Action<int>? OnSelected;

    public NavButton(string icon, string label, int index)
    {
        _icon = icon;
        Index = index;
        Text = label;
        Size = new Size(190, 38);
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
    }

    public void SetSelected(bool selected)
    {
        _selected = selected;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left) OnSelected?.Invoke(Index);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var back = _selected ? Theme.AccentSoft : _hover ? Theme.CardBack : Color.Transparent;
        if (back != Color.Transparent)
            using (var path = Theme.Round(new Rectangle(0, 0, Width - 1, Height - 1), 9))
                g.FillPath(new SolidBrush(back), path);

        if (_selected)
            g.FillRectangle(new SolidBrush(Theme.Accent), 0, 8, 3, Height - 16);

        TextRenderer.DrawText(g, _icon, new Font("Segoe UI", 11f),
            new Rectangle(16, 0, 26, Height), _selected ? Theme.Accent : Theme.TextDim,
            TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);

        TextRenderer.DrawText(g, Text, new Font("Segoe UI", 10f, _selected ? FontStyle.Bold : FontStyle.Regular),
            new Rectangle(48, 0, Width - 54, Height), _selected ? Theme.Text : Theme.TextDim,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }
}
