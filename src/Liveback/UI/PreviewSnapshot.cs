using Liveback.Engine;
using Liveback.Packs;

namespace Liveback.UI;

/// <summary>Paketin tek karesini küçük bir bitmap olarak üretir (kart görselleri için).</summary>
public static class PreviewSnapshot
{
    public static Bitmap Render(InstalledPack pack, int pxW, int pxH, int cellW = 5, int cellH = 9)
    {
        using var scene = Scene.Load(pack, pxW, pxH, cellW, cellH);
        using var renderer = new GlyphRenderer(scene);
        scene.Step(0.05);
        var bmp = new Bitmap(pxW, pxH, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            renderer.DrawFull(g, scene.Current);
        }
        return bmp;
    }
}
