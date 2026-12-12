using System.Drawing.Drawing2D;

namespace Liveback.Engine;

/// <summary>Sahne genelinde paylaşılan renk tablosu. Her renk için 17 parlaklık seviyesi önceden hesaplanır.</summary>
public sealed class Palette
{
    public const int BrightnessLevels = 17;

    private readonly List<Color> _base = new();
    private readonly List<int[]> _shades = new();
    private readonly Dictionary<string, int> _lookup = new(StringComparer.OrdinalIgnoreCase);

    public int Count => _base.Count;

    public int Resolve(string hex)
    {
        if (_lookup.TryGetValue(hex, out var idx)) return idx;
        var c = ParseHex(hex);
        idx = _base.Count;
        _base.Add(c);
        _shades.Add(BuildShades(c));
        _lookup[hex] = idx;
        return idx;
    }

    public Color GetBase(int idx) => _base[idx];

    public Color GetShade(int idx, double brightness)
    {
        int level = (int)Math.Round(brightness * (BrightnessLevels - 1));
        if (level < 0) level = 0;
        if (level > BrightnessLevels - 1) level = BrightnessLevels - 1;
        return Color.FromArgb(_shades[idx][level]);
    }

    public int Argb(int idx, double brightness)
    {
        int level = (int)Math.Round(brightness * (BrightnessLevels - 1));
        if (level < 0) level = 0;
        if (level > BrightnessLevels - 1) level = BrightnessLevels - 1;
        return _shades[idx][level];
    }

    private static int[] BuildShades(Color c)
    {
        var arr = new int[BrightnessLevels];
        for (int i = 0; i < BrightnessLevels; i++)
        {
            double f = i / (double)(BrightnessLevels - 1);
            arr[i] = Color.FromArgb(
                (int)Math.Clamp(c.R * f + 0.5, 0, 255),
                (int)Math.Clamp(c.G * f + 0.5, 0, 255),
                (int)Math.Clamp(c.B * f + 0.5, 0, 255)).ToArgb();
        }
        return arr;
    }

    public static Color ParseHex(string hex)
    {
        hex = hex.Trim().TrimStart('#');
        if (hex.Length == 3)
        {
            hex = new string(new[] { hex[0], hex[0], hex[1], hex[1], hex[2], hex[2] });
        }
        if (hex.Length == 8) hex = hex.Substring(2);
        if (hex.Length != 6 || !IsHex(hex)) return Color.FromArgb(200, 208, 232);
        return Color.FromArgb(
            Convert.ToInt32(hex.Substring(0, 2), 16),
            Convert.ToInt32(hex.Substring(2, 2), 16),
            Convert.ToInt32(hex.Substring(4, 2), 16));
    }

    private static bool IsHex(string s)
    {
        foreach (var ch in s)
            if (!Uri.IsHexDigit(ch)) return false;
        return true;
    }
}

/// <summary>Karakter + renk indeksi tutan hücre ızgarası. Tahsisler kare başına değil, bir kez yapılır.</summary>
public sealed class CellBuffer
{
    public readonly int Width;
    public readonly int Height;
    public char[] Chars;
    public short[] Colors;

    public CellBuffer(int width, int height)
    {
        Width = width;
        Height = height;
        Chars = new char[width * height];
        Colors = new short[width * height];
    }

    public void Clear()
    {
        Array.Fill(Chars, ' ');
        Array.Fill(Colors, (short)0);
    }

    public void Set(int x, int y, char c, int colorIdx)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) return;
        int i = y * Width + x;
        Chars[i] = c;
        Colors[i] = (short)colorIdx;
    }

    /// <summary>Bu tampon ile diğerini karşılaştırıp değişen hücrelerin sınırlayıcı dikdörtgenini döndürür.
    /// Değişiklik yoksa null döner.</summary>
    public Rectangle DirtyBounds(CellBuffer other)
    {
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        int n = Width * Height;
        for (int i = 0; i < n; i++)
        {
            if (Chars[i] == other.Chars[i] && Colors[i] == other.Colors[i]) continue;
            int x = i % Width;
            int y = i / Width;
            if (x < minX) minX = x;
            if (x > maxX) maxX = x;
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }
        if (minX > maxX) return Rectangle.Empty;
        return new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    public void SwapWith(CellBuffer other)
    {
        (other.Chars, Chars) = (Chars, other.Chars);
        (other.Colors, Colors) = (Colors, other.Colors);
    }
}
