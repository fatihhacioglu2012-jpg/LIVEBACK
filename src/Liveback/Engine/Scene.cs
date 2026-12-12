using Liveback.Packs;

namespace Liveback.Engine;

/// <summary>
/// Bir sahne: paket manifestinden yüklenir, her Step çağrısında hücre tamponunu günceller.
/// Renkler "ink" kodlanır: ink = colorIdx * 17 + parlaklıkSeviyesi (0..16). Kare içinde tahsis yoktur.
/// </summary>
public sealed class Scene : IDisposable
{
    public readonly PackManifest Manifest;
    public readonly Palette Palette = new();
    public readonly int CellW;
    public readonly int CellH;
    public readonly int GridWidth;
    public readonly int GridHeight;

    private readonly List<Layer> _layers = new();
    private readonly List<ParticleSystem> _particles = new();
    private readonly int _bgIndex;
    private double _time;

    private Scene(PackManifest manifest, int screenW, int screenH, int? cellWOverride, int? cellHOverride)
    {
        Manifest = manifest;
        CellW = Math.Max(3, cellWOverride ?? (manifest.Cell?.Width ?? 8));
        CellH = Math.Max(5, cellHOverride ?? (manifest.Cell?.Height ?? 16));
        GridWidth = Math.Max(40, screenW / CellW);
        GridHeight = Math.Max(20, screenH / CellH);
        _bgIndex = Palette.Resolve(manifest.Background);
    }

    public Color Background => Palette.GetBase(_bgIndex);

    public static Scene Load(Packs.InstalledPack pack, int screenW, int screenH,
        int? cellWOverride = null, int? cellHOverride = null)
    {
        var scene = new Scene(pack.Manifest, screenW, screenH, cellWOverride, cellHOverride);
        foreach (var spec in pack.Manifest.Layers)
        {
            try { scene._layers.Add(Layer.Load(spec, pack.Folder, scene.Palette)); }
            catch { /* bozuk katman atlanır, sahne çalışmaya devam eder */ }
        }
        foreach (var spec in pack.Manifest.Particles)
        {
            try { scene._particles.Add(ParticleSystem.Load(spec, scene.Palette, scene.GridWidth, scene.GridHeight)); }
            catch { /* bozuk parçacık sistemi atlanır */ }
        }
        scene.AllocateBuffers();
        return scene;
    }

    public CellBuffer Current { get; private set; } = null!;
    public CellBuffer Previous { get; private set; } = null!;

    private void AllocateBuffers()
    {
        Current = new CellBuffer(GridWidth, GridHeight);
        Previous = new CellBuffer(GridWidth, GridHeight);
        Current.Clear();
        Previous.Clear();
    }

    /// <summary>Sahneyi ilerletip yeni kareyi döndürür. Sunumdan sonra Swap() çağrılmalıdır.</summary>
    public CellBuffer Step(double dt)
    {
        _time += dt;
        var buf = Current;
        buf.Clear();
        foreach (var layer in _layers)
            layer.Draw(buf, Palette, _time);
        foreach (var ps in _particles)
            ps.Draw(buf, Palette, _time, dt);
        return buf;
    }

    /// <summary>Sunulan kareyi "önceki" tampon konumuna taşır; DirtyBounds karşılaştırması bundan sonra doğrudur.</summary>
    public void Swap()
    {
        (Current, Previous) = (Previous, Current);
    }

    public void Dispose()
    {
        foreach (var l in _layers) l.Dispose();
        _layers.Clear();
    }

    public const int InkLevels = 17;

    /// <summary>Tam parlaklıkta baseline ink.</summary>
    public static int BaseInk(int colorIdx) => colorIdx * InkLevels + (InkLevels - 1);

    public static int Ink(int colorIdx, double brightness)
    {
        int level = (int)Math.Round(Math.Clamp(brightness, 0.0, 1.0) * (InkLevels - 1));
        return colorIdx * InkLevels + level;
    }

    private sealed class Layer : IDisposable
    {
        private readonly LayerSpec _spec;
        private readonly char[][][] _frames;
        private readonly int _frameW;
        private readonly int _frameH;
        private readonly int _baseInk;
        private readonly int[]? _charInk;
        private readonly int _mapLo;
        private readonly Dictionary<char, int> _map;
        private readonly List<EffectSpec> _effects;
        private readonly bool _wrap;
        private readonly int _anchorX;
        private readonly int _anchorY;

        private Layer(LayerSpec spec, char[][][] frames, int frameW, int frameH,
            int baseInk, int[]? charInk, int mapLo, Dictionary<char, int> map,
            List<EffectSpec> effects, bool wrap, int anchorX, int anchorY)
        {
            _spec = spec;
            _frames = frames;
            _frameW = frameW;
            _frameH = frameH;
            _baseInk = baseInk;
            _charInk = charInk;
            _mapLo = mapLo;
            _map = map;
            _effects = effects;
            _wrap = wrap;
            _anchorX = anchorX;
            _anchorY = anchorY;
        }

        public static Layer Load(LayerSpec spec, string folder, Palette palette)
        {
            int count = Math.Max(1, spec.Frames);
            var frames = new char[count][][];
            int w = 0, h = 0;
            int digits = Math.Max(2, count.ToString().Length);
            for (int i = 0; i < count; i++)
            {
                var path = Path.Combine(folder, spec.Source.Replace("{i}", i.ToString(new string('0', digits))));
                var lines = File.ReadAllLines(path);
                h = Math.Max(h, lines.Length);
                foreach (var line in lines) w = Math.Max(w, line.Length);
                frames[i] = lines.Select(l => l.ToCharArray()).ToArray();
            }

            int baseColor = palette.Resolve(spec.Color);
            var effects = spec.Effects ?? new List<EffectSpec>();

            int baseInk = BaseInk(baseColor);
            var cycle = effects.FirstOrDefault(e => e.Type == "colorCycle" && e.Colors.Count > 0);
            if (cycle != null)
                baseInk = BaseInk(palette.Resolve(cycle.Colors[0]));

            int[]? charInk = null;
            var map = new Dictionary<char, int>();
            int mapLo = 0;
            if (spec.Map != null)
            {
                foreach (var kv in spec.Map)
                    if (kv.Key.Length == 1 && !string.IsNullOrWhiteSpace(kv.Value))
                        map[kv.Key[0]] = palette.Resolve(kv.Value);
                if (map.Count > 0)
                {
                    mapLo = map.Keys.Min();
                    int hi = map.Keys.Max();
                    if (hi - mapLo < 512)
                    {
                        charInk = new int[hi - mapLo + 1];
                        for (int i = 0; i < charInk.Length; i++)
                        {
                            var c = (char)(mapLo + i);
                            charInk[i] = BaseInk(map.TryGetValue(c, out var idx) ? idx : baseColor);
                        }
                    }
                }
            }

            bool wrap = effects.Any(e => e.Type == "scroll");

            var gravity = spec.Gravity ?? "center";
            int ax, ay;
            if (gravity.Contains("left")) ax = 0;
            else if (gravity.Contains("right")) ax = w;
            else ax = w / 2;
            if (gravity.Contains("top")) ay = 0;
            else if (gravity.Contains("bottom")) ay = h;
            else ay = h / 2;

            return new Layer(spec, frames, w, h, baseInk, charInk, mapLo, map, effects, wrap, ax, ay);
        }

        public void Draw(CellBuffer buf, Palette palette, double time)
        {
            double frameRate = _spec.FrameRate > 0 ? _spec.FrameRate : 8;
            int frameIdx = _frames.Length == 1 ? 0
                : ((int)(time * frameRate) % _frames.Length + _frames.Length) % _frames.Length;
            var frame = _frames[frameIdx];

            bool hasWave = false, hasGlitch = false, hasShimmer = false, hasPulse = false, hasFlicker = false;
            double waveAmp = 0, waveSpeed = 0, waveLen = 1, glitchChance = 0, glitchStrength = 0;
            double shimmerSpeed = 0, shimmerStrength = 0, pulseSpeed = 0, pulseStrength = 0;
            double flickerChance = 0, flickerStrength = 0;
            bool waveAxisY = true;

            foreach (var e in _effects)
            {
                switch (e.Type)
                {
                    case "wave":
                        hasWave = true;
                        waveAmp = e.Amp; waveSpeed = e.Speed;
                        waveLen = Math.Max(1, e.Wavelength); waveAxisY = e.Axis != "x";
                        break;
                    case "glitch":
                        hasGlitch = true; glitchChance = e.Chance; glitchStrength = e.Strength; break;
                    case "shimmer":
                        hasShimmer = true; shimmerSpeed = e.Speed; shimmerStrength = e.Strength; break;
                    case "flicker":
                        hasFlicker = true; flickerChance = e.Chance; flickerStrength = e.Strength; break;
                    case "pulse":
                        hasPulse = true; pulseSpeed = e.Speed; pulseStrength = e.Strength; break;
                }
            }

            int baseX = buf.Width / 2 - _anchorX + _spec.OffsetX;
            int baseY = buf.Height / 2 - _anchorY + _spec.OffsetY;
            int colorBaseInk = _baseInk;

            var cycleSpec = _effects.FirstOrDefault(e => e.Type == "colorCycle" && e.Colors.Count > 0);
            if (cycleSpec != null)
            {
                int n = cycleSpec.Colors.Count;
                int idx = (int)Math.Floor(time * cycleSpec.Speed * n) % n;
                colorBaseInk = BaseInk(palette.Resolve(cycleSpec.Colors[idx]));
            }

            double globalBrightness = hasPulse
                ? 1.0 - pulseStrength * 0.5 + pulseStrength * 0.5 * Math.Sin(time * pulseSpeed * 2 * Math.PI)
                : 1.0;

            int glitchTick = hasGlitch ? (int)(time * 8) : 0;
            int bufW = buf.Width, bufH = buf.Height;

            for (int y = 0; y < bufH; y++)
            {
                int rowShift = 0;
                double rowBrightness = 1.0;
                if (hasGlitch || hasFlicker)
                {
                    int rowSeed = (int)(y * 2654435761L) ^ (glitchTick * 40503);
                    if (hasGlitch && Hash01(rowSeed) < glitchChance)
                        rowShift = (int)((Hash01(rowSeed * 31 + 7) - 0.5) * 2 * glitchStrength * 20);
                    if (hasFlicker && Hash01(rowSeed ^ 0x5bf03635) < flickerChance)
                        rowBrightness = 1.0 - flickerStrength * (0.5 + 0.5 * Hash01(rowSeed * 17 + 3));
                }

                int rowBase = y * bufW;
                for (int x = 0; x < bufW; x++)
                {
                    int sx = x - baseX + rowShift;
                    int sy = y - baseY;

                    if (hasWave)
                    {
                        double phase = time * waveSpeed * 2 * Math.PI;
                        if (waveAxisY)
                            sy += (int)Math.Round(waveAmp * Math.Sin((x / waveLen) * 2 * Math.PI + phase));
                        else
                            sx += (int)Math.Round(waveAmp * Math.Sin((y / waveLen) * 2 * Math.PI + phase));
                    }

                    int cx, cy;
                    if (_wrap)
                    {
                        cx = Mod(sx, _frameW);
                        cy = Mod(sy, _frameH);
                    }
                    else
                    {
                        cx = sx;
                        cy = sy;
                        if ((uint)cx >= (uint)_frameW || (uint)cy >= (uint)_frameH) continue;
                    }

                    var row = frame[cy];
                    if ((uint)cx >= (uint)row.Length) continue;
                    char ch = row[cx];
                    if (ch == ' ') continue;

                    int ink;
                    if (_charInk != null)
                    {
                        int ci = ch - _mapLo;
                        ink = (uint)ci < (uint)_charInk.Length ? _charInk[ci] : colorBaseInk;
                    }
                    else if (_map.Count > 0)
                    {
                        ink = (_map.TryGetValue(ch, out var mi) ? BaseInk(mi) : colorBaseInk);
                    }
                    else
                    {
                        ink = colorBaseInk;
                    }

                    double brightness = globalBrightness * rowBrightness;
                    if (hasShimmer)
                    {
                        double s = Math.Sin(x * 0.35 + y * 0.2 + time * shimmerSpeed * 2 * Math.PI);
                        brightness *= 1.0 - shimmerStrength * 0.5 + shimmerStrength * 0.5 * s;
                    }

                    if (brightness > 0.999)
                        buf.Set(x, y, ch, ink);
                    else
                        buf.Set(x, y, ch, Ink(ink / InkLevels, brightness));
                }
            }
        }

        private static double Hash01(int seed)
        {
            uint x = (uint)seed;
            x ^= x >> 16; x *= 2654435761u;
            x ^= x >> 13; x *= 3266489917u;
            x ^= x >> 16;
            return x / (double)uint.MaxValue;
        }

        private static int Mod(int a, int m) => ((a % m) + m) % m;

        public void Dispose() { }
    }
}
