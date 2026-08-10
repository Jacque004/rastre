using System.Text.Json;

namespace Rastre.Client.Ui;

internal static class AppSettings
{
    private static readonly string Path = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Rastre",
        "settings.json");

    public static string? LastLogin { get; set; }

    public static void Load()
    {
        try
        {
            if (!File.Exists(Path))
            {
                return;
            }
            var json = File.ReadAllText(Path);
            var data = JsonSerializer.Deserialize<Store>(json);
            LastLogin = data?.LastLogin;
        }
        catch
        {
            // ignore
        }
    }

    public static void Save()
    {
        try
        {
            var dir = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            var json = JsonSerializer.Serialize(new Store { LastLogin = LastLogin });
            File.WriteAllText(Path, json);
        }
        catch
        {
            // ignore
        }
    }

    private sealed class Store
    {
        public string? LastLogin { get; set; }
    }
}
