using System.Drawing.Drawing2D;

namespace Liveback.UI;

public static class Theme
{
    public static readonly Color WindowBack = Color.FromArgb(13, 15, 20);
    public static readonly Color SidebarBack = Color.FromArgb(9, 10, 15);
    public static readonly Color CardBack = Color.FromArgb(22, 25, 34);
    public static readonly Color CardBackHover = Color.FromArgb(28, 32, 44);
    public static readonly Color CardBorder = Color.FromArgb(42, 47, 62);
    public static readonly Color Accent = Color.FromArgb(124, 108, 255);
    public static readonly Color AccentSoft = Color.FromArgb(124, 108, 255, 40);
    public static readonly Color Text = Color.FromArgb(232, 236, 244);
    public static readonly Color TextDim = Color.FromArgb(138, 147, 166);
    public static readonly Color Danger = Color.FromArgb(255, 92, 92);
    public static readonly Color Success = Color.FromArgb(80, 220, 160);

    public const string Title = "LIVEBACK";

    public static GraphicsPath Round(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        int d = radius * 2;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
