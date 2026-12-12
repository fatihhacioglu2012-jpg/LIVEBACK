using System.IO.Compression;
using System.Text.Json;

namespace Liveback.Packs;

public sealed class InstalledPack
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Author { get; init; }
    public required string Description { get; init; }
    public required string Folder { get; init; }
    public required PackManifest Manifest { get; init; }
}

public static class PackManager
{
    public static string Root => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Liveback", "packs");

    public static string ConfigPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Liveback", "config.json");

    public static void EnsureRoot() => Directory.CreateDirectory(Root);

    public static void InstallBuiltIns()
    {
        EnsureRoot();
        var builtIn = Path.Combine(AppContext.BaseDirectory, "packs");
        if (!Directory.Exists(builtIn)) return;
        foreach (var file in Directory.GetFiles(builtIn, "*.livepack"))
        {
            try { Install(file, silentIfExists: true); }
            catch { /* built-in paket bozuksa atla */ }
        }
    }

    public static InstalledPack Install(string livepackPath, bool silentIfExists = false)
    {
        using var zip = ZipFile.OpenRead(livepackPath);
        var manifestEntry = zip.GetEntry("manifest.json")
            ?? throw new InvalidDataException("Paket içinde manifest.json yok.");
        string manifestJson;
        using (var sr = new StreamReader(manifestEntry.Open()))
            manifestJson = sr.ReadToEnd();

        var manifest = PackManifestLoader.Parse(manifestJson);
        var target = Path.Combine(Root, manifest.Id);

        if (Directory.Exists(target))
        {
            if (silentIfExists)
                return LoadFromFolder(target)
                    ?? throw new InvalidDataException($"Kurulu paket bozuk: {target}");
            Directory.Delete(target, recursive: true);
        }
        Directory.CreateDirectory(target);

        File.WriteAllText(Path.Combine(target, "manifest.json"), manifestJson);

        foreach (var entry in zip.Entries)
        {
            if (entry.FullName == "manifest.json" || entry.FullName.EndsWith('/')) continue;
            var relName = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
            if (relName.Contains("..") || Path.IsPathRooted(relName)) continue;
            var dest = Path.Combine(target, relName);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            using var src = entry.Open();
            using var dst = File.Create(dest);
            src.CopyTo(dst);
        }

        return LoadFromFolder(target)
            ?? throw new InvalidDataException("Paket kuruldu ama yüklenemedi.");
    }

    public static List<InstalledPack> ListAll()
    {
        EnsureRoot();
        var result = new List<InstalledPack>();
        foreach (var dir in Directory.GetDirectories(Root))
        {
            var p = LoadFromFolder(dir);
            if (p != null) result.Add(p);
        }
        return result.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public static InstalledPack? LoadFromFolder(string folder)
    {
        var manifestFile = Path.Combine(folder, "manifest.json");
        if (!File.Exists(manifestFile)) return null;
        try
        {
            var manifest = PackManifestLoader.Parse(File.ReadAllText(manifestFile));
            return new InstalledPack
            {
                Id = manifest.Id,
                Name = manifest.Name,
                Author = manifest.Author,
                Description = manifest.Description,
                Folder = folder,
                Manifest = manifest,
            };
        }
        catch { return null; }
    }

    public static void Delete(string id)
    {
        var dir = Path.Combine(Root, id);
        if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
    }

    public static AppConfig LoadConfig()
    {
        try
        {
            if (File.Exists(ConfigPath))
                return JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(ConfigPath)) ?? new AppConfig();
        }
        catch { }
        return new AppConfig();
    }

    public static void SaveConfig(AppConfig config)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
        File.WriteAllText(ConfigPath, JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true }));
    }
}

public sealed class AppConfig
{
    public string Active { get; set; } = "";
    public double Fps { get; set; } = 12;
    public bool Paused { get; set; } = false;
    public bool LaunchOnStartup { get; set; } = false;
}
