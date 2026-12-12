namespace Liveback.Engine;

/// <summary>Hafif tanılama günlüğü: %APPDATA%\Liveback\log.txt</summary>
public static class Diag
{
    public static string LogPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Liveback", "log.txt");

    public static void Log(string msg)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss}] {msg}\r\n");
        }
        catch { /* günlük yazılamazsa uygulamayı etkilemesin */ }
    }
}
