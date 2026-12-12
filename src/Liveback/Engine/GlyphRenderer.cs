using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Liveback.Engine;

/// <summary>
/// (karakter, ink) çifti başına bir kez üretilen glyph bitmaplerini önbellekler ve
/// yalnızca değişen hücreleri ekrana basar. Kare başına sıfır tahsis hedefiyle çalışır.
/// </summary>
public sealed class GlyphRenderer : IDisposable
{
    private readonly Scene _scene;
    private readonly Font _font;
    private readonly Dictionary<long, Bitmap> _glyphs = new();
    private readonly Dictionary<int, Brush> _brushes = new();
    private readonly Brush _bgBrush;

    public GlyphRenderer(Scene scene)
    {
        _scene = scene;
        _bgBrush = new SolidBrush(scene.Background);

        int pixelH = Math.Max(6, scene.CellH - 3);
        FontFamily family;
        try { family = new FontFamily(scene.Manifest.Font); }
        catch { family = FontFamily.GenericMonospace; }
        using var familyTester = family;
        _font = new Font(familyTester, pixelH, FontStyle.Regular, GraphicsUnit.Pixel);

        using var img = new Bitmap(scene.CellW, scene.CellH);
        using var g = Graphics.FromImage(img);
        var size = g.MeasureString("W", _font);
        if (size.Width > scene.CellW)
        {
            _font.Dispose();
            float shrunk = pixelH * scene.CellW / size.Width;
            _font = new Font(familyTester, Math.Max(5, shrunk), FontStyle.Regular, GraphicsUnit.Pixel);
        }
    }

    public int CellW => _scene.CellW;
    public int CellH => _scene.CellH;

    private Brush BrushFor(int ink)
    {
        if (_brushes.TryGetValue(ink, out var b)) return b;
        int colorIdx = ink / Scene.InkLevels;
        int level = ink % Scene.InkLevels;
        var color = Color.FromArgb(_scene.Palette.Argb(colorIdx, level / (double)(Scene.InkLevels - 1)));
        b = new SolidBrush(color);
        _brushes[ink] = b;
        return b;
    }

    private Bitmap GlyphFor(char ch, int ink)
    {
        long key = ((long)ch << 24) | (uint)(ushort)ink;
        if (_glyphs.TryGetValue(key, out var bmp)) return bmp;

        bmp = new Bitmap(CellW, CellH, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.SmoothingMode = SmoothingMode.None;
            var brush = BrushFor(ink);
            using var sf = new StringFormat(StringFormat.GenericTypographic);
            var layout = new RectangleF(0, -CellH * 0.18f, CellW + 2, CellH * 1.25f);
            g.DrawString(ch.ToString(), _font, brush, layout, sf);
        }
        _glyphs[key] = bmp;
        return bmp;
    }

    /// <summary>current'ta değişen hücreleri dirty bölgesinde çizer. dirtyRegion boşsa hiçbir şey yapmaz.</summary>
    public void Draw(Graphics g, CellBuffer current, CellBuffer previous, Rectangle dirtyRegion)
    {
        if (dirtyRegion.IsEmpty) return;
        g.CompositingMode = CompositingMode.SourceCopy;
        g.FillRectangle(_bgBrush, new Rectangle(
            dirtyRegion.X * CellW, dirtyRegion.Y * CellH,
            dirtyRegion.Width * CellW, dirtyRegion.Height * CellH));
        g.CompositingMode = CompositingMode.SourceOver;

        int x0 = dirtyRegion.Left, x1 = dirtyRegion.Right;
        int y0 = dirtyRegion.Top, y1 = dirtyRegion.Bottom;
        int w = current.Width;

        for (int y = y0; y < y1; y++)
        {
            int row = y * w;
            for (int x = x0; x < x1; x++)
            {
                int i = row + x;
                if (current.Chars[i] == previous.Chars[i] && current.Colors[i] == previous.Colors[i]) continue;
                char ch = current.Chars[i];
                if (ch == ' ') continue;
                var glyph = GlyphFor(ch, current.Colors[i]);
                g.DrawImage(glyph, x * CellW, y * CellH);
            }
        }
    }

    /// <summary>Tamponun tamamını basar (ilk kare / önizleme).</summary>
    public void DrawFull(Graphics g, CellBuffer buffer)
    {
        g.CompositingMode = CompositingMode.SourceCopy;
        g.FillRectangle(_bgBrush, 0, 0, buffer.Width * CellW, buffer.Height * CellH);
        g.CompositingMode = CompositingMode.SourceOver;
        for (int y = 0; y < buffer.Height; y++)
        {
            int row = y * buffer.Width;
            for (int x = 0; x < buffer.Width; x++)
            {
                char ch = buffer.Chars[row + x];
                if (ch == ' ') continue;
                var glyph = GlyphFor(ch, buffer.Colors[row + x]);
                g.DrawImage(glyph, x * CellW, y * CellH);
            }
        }
    }

    public void Dispose()
    {
        foreach (var b in _glyphs.Values) b.Dispose();
        _glyphs.Clear();
        foreach (var b in _brushes.Values) b.Dispose();
        _brushes.Clear();
        _bgBrush.Dispose();
        _font.Dispose();
    }
}
