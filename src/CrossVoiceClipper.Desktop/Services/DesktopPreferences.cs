using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CrossVoiceClipper.Desktop.Services;

/// <summary>Small preferences of this Desktop's windows, such as where the Library's divider is (D113), kept in
/// «desktop.json» in the data folder. A missing or unreadable file gives the defaults; a failed write is ignored.</summary>
public static class DesktopPreferences
{
    static readonly object Sync = new();

    static string FilePath => Path.Combine(App.DataDirectory, "desktop.json");

    public static double? ReadNumber(string key)
    {
        lock (Sync)
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                return JsonNode.Parse(File.ReadAllText(FilePath))?[key]?.GetValue<double>();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or FormatException)
            {
                return null;
            }
        }
    }

    public static void WriteNumber(string key, double value)
    {
        lock (Sync)
        {
            try
            {
                JsonObject root;
                try { root = File.Exists(FilePath) ? JsonNode.Parse(File.ReadAllText(FilePath)) as JsonObject ?? [] : []; }
                catch (JsonException) { root = []; }
                root[key] = value;
                Directory.CreateDirectory(App.DataDirectory);
                var temp = FilePath + ".tmp";
                File.WriteAllText(temp, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                File.Move(temp, FilePath, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }
}
