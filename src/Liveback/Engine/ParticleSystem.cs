using Liveback.Packs;

namespace Liveback.Engine;

public struct Particle
{
    public double X;
    public double Y;
    public double Speed;
    public int CharIdx;
    public int Ink;
    public double Phase;
    public double Brightness;

    public Particle(double x, double y, double speed, int charIdx, int ink, double phase, double brightness)
    {
        X = x; Y = y; Speed = speed; CharIdx = charIdx; Ink = ink; Phase = phase; Brightness = brightness;
    }
}

public sealed class ParticleSystem
{
    private readonly string _type;
    private readonly string[] _chars;
    private readonly int[] _inks;
    private readonly Particle[] _items;
    private readonly double _speedMin;
    private readonly double _speedMax;
    private readonly double _wind;
    private readonly double _sway;
    private readonly bool _twinkle;
    private readonly int _gridW;
    private readonly int _gridH;
    private double _time;

    private ParticleSystem(string type, string[] chars, int[] inks, Particle[] items,
        double speedMin, double speedMax, double wind, double sway, bool twinkle, int gridW, int gridH)
    {
        _type = type; _chars = chars; _inks = inks; _items = items;
        _speedMin = speedMin; _speedMax = speedMax; _wind = wind; _sway = sway;
        _twinkle = twinkle; _gridW = gridW; _gridH = gridH;
    }

    public static ParticleSystem Load(ParticleSpec spec, Palette palette, int gridW, int gridH)
    {
        var rnd = new Random(spec.Seed);
        int count = Math.Clamp(spec.Count, 1, 2000);
        var chars = (spec.Chars.Count > 0 ? spec.Chars : new List<string> { "|" }).ToArray();
        var inks = (spec.Colors.Count > 0 ? spec.Colors : new List<string> { "#7fd8ff" })
            .Select(c => palette.Resolve(c) * Scene.InkLevels).ToArray();

        var items = new Particle[count];
        for (int i = 0; i < count; i++)
        {
            double speed = spec.SpeedMin + rnd.NextDouble() * Math.Max(0, spec.SpeedMax - spec.SpeedMin);
            items[i] = new Particle(
                x: rnd.NextDouble() * gridW,
                y: rnd.NextDouble() * gridH,
                speed: speed,
                charIdx: rnd.Next(chars.Length),
                ink: inks[rnd.Next(inks.Length)],
                phase: rnd.NextDouble() * Math.PI * 2,
                brightness: 0.55 + rnd.NextDouble() * 0.45);
        }

        return new ParticleSystem(spec.Type, chars, inks, items,
            spec.SpeedMin, spec.SpeedMax, spec.Wind, spec.Sway, spec.Twinkle, gridW, gridH);
    }

    public void Draw(CellBuffer buf, Palette palette, double time, double dt)
    {
        _time += dt;
        switch (_type)
        {
            case "stars": DrawStars(buf, palette); break;
            default: DrawMoving(buf, palette, dt); break;
        }
    }

    private void DrawMoving(CellBuffer buf, Palette palette, double dt)
    {
        bool upward = _type == "float" || _type == "bubble" || _type == "updraft";
        bool drift = _type == "snow" || _type == "float" || _type == "bubble";

        for (int i = 0; i < _items.Length; i++)
        {
            var p = _items[i];
            double dir = upward ? -1 : 1;
            p.Y += p.Speed * dir * dt;
            p.X += _wind * dt * (drift ? 0.5 : 1.0);
            if (drift) p.X += _sway * Math.Sin(_time * 1.5 + p.Phase) * dt;

            bool wrapped = false;
            if (p.Y >= _gridH) { p.Y -= _gridH; wrapped = true; }
            if (p.Y < 0) { p.Y += _gridH; wrapped = true; }
            if (p.X >= _gridW) { p.X -= _gridW; wrapped = true; }
            if (p.X < 0) { p.X += _gridW; wrapped = true; }
            if (wrapped && (drift)) { /* yeniden doğarken parlaklık korunur */ }

            double brightness = p.Brightness;
            if (_twinkle)
            {
                double tw = 0.75 + 0.25 * Math.Sin(_time * 3 + p.Phase * 5);
                brightness *= tw;
            }

            buf.Set((int)p.X, (int)p.Y, _chars[p.CharIdx][0], Scene.Ink(p.Ink / Scene.InkLevels, brightness));
            _items[i] = p;
        }
    }

    private void DrawStars(CellBuffer buf, Palette palette)
    {
        for (int i = 0; i < _items.Length; i++)
        {
            var p = _items[i];
            double brightness = _twinkle
                ? p.Brightness * (0.6 + 0.4 * Math.Sin(_time * (1.0 + p.Speed * 0.1) + p.Phase * 7))
                : p.Brightness;
            buf.Set((int)p.X, (int)p.Y, _chars[p.CharIdx][0], Scene.Ink(p.Ink / Scene.InkLevels, brightness));
        }
    }
}
