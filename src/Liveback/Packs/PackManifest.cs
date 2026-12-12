using System.Text.Json;
using System.Text.Json.Serialization;

namespace Liveback.Packs;

public sealed class PackManifest
{
    [JsonPropertyName("format")] public int Format { get; set; } = 1;
    [JsonPropertyName("name")] public string Name { get; set; } = "Untitled";
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("author")] public string Author { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("fps")] public double Fps { get; set; } = 12;
    [JsonPropertyName("background")] public string Background { get; set; } = "#07070d";
    [JsonPropertyName("font")] public string Font { get; set; } = "Consolas";
    [JsonPropertyName("cell")] public CellSize? Cell { get; set; }
    [JsonPropertyName("layers")] public List<LayerSpec> Layers { get; set; } = new();
    [JsonPropertyName("particles")] public List<ParticleSpec> Particles { get; set; } = new();
}

public sealed class CellSize
{
    [JsonPropertyName("width")] public int Width { get; set; } = 8;
    [JsonPropertyName("height")] public int Height { get; set; } = 16;
}

public sealed class LayerSpec
{
    [JsonPropertyName("source")] public string Source { get; set; } = "";
    [JsonPropertyName("frames")] public int Frames { get; set; } = 1;
    [JsonPropertyName("frameRate")] public double FrameRate { get; set; } = 0;
    [JsonPropertyName("gravity")] public string Gravity { get; set; } = "center";
    [JsonPropertyName("offsetX")] public int OffsetX { get; set; } = 0;
    [JsonPropertyName("offsetY")] public int OffsetY { get; set; } = 0;
    [JsonPropertyName("color")] public string Color { get; set; } = "#c8d0e8";
    [JsonPropertyName("map")] public Dictionary<string, string>? Map { get; set; }
    [JsonPropertyName("effects")] public List<EffectSpec> Effects { get; set; } = new();
}

public sealed class EffectSpec
{
    [JsonPropertyName("type")] public string Type { get; set; } = "";
    [JsonPropertyName("amp")] public double Amp { get; set; } = 2.0;
    [JsonPropertyName("speed")] public double Speed { get; set; } = 1.0;
    [JsonPropertyName("wavelength")] public double Wavelength { get; set; } = 24.0;
    [JsonPropertyName("axis")] public string Axis { get; set; } = "y";
    [JsonPropertyName("strength")] public double Strength { get; set; } = 0.4;
    [JsonPropertyName("chance")] public double Chance { get; set; } = 0.02;
    [JsonPropertyName("colors")] public List<string> Colors { get; set; } = new();
    [JsonPropertyName("seed")] public int Seed { get; set; } = 0;
}

public sealed class ParticleSpec
{
    [JsonPropertyName("type")] public string Type { get; set; } = "rain";
    [JsonPropertyName("count")] public int Count { get; set; } = 100;
    [JsonPropertyName("chars")] public List<string> Chars { get; set; } = new() { "|" };
    [JsonPropertyName("colors")] public List<string> Colors { get; set; } = new() { "#7fd8ff" };
    [JsonPropertyName("speedMin")] public double SpeedMin { get; set; } = 6;
    [JsonPropertyName("speedMax")] public double SpeedMax { get; set; } = 16;
    [JsonPropertyName("wind")] public double Wind { get; set; } = 2;
    [JsonPropertyName("sway")] public double Sway { get; set; } = 2;
    [JsonPropertyName("twinkle")] public bool Twinkle { get; set; } = true;
    [JsonPropertyName("seed")] public int Seed { get; set; } = 1;
}

public static class PackManifestLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static PackManifest Parse(string json)
    {
        var manifest = JsonSerializer.Deserialize<PackManifest>(json, Options)
            ?? throw new InvalidDataException("manifest.json boş veya geçersiz.");
        if (manifest.Format > 1)
            throw new InvalidDataException($"Desteklenmeyen paket biçimi: format {manifest.Format}");
        if (string.IsNullOrWhiteSpace(manifest.Id))
            manifest.Id = Slug(manifest.Name);
        return manifest;
    }

    public static string Slug(string name)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var ch in name.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            else if (ch is ' ' or '-' or '_' or '.') sb.Append('-');
        }
        var s = sb.ToString().Trim('-');
        while (s.Contains("--")) s = s.Replace("--", "-");
        return string.IsNullOrEmpty(s) ? "pack" : s;
    }
}
