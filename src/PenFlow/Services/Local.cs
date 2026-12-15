using System.IO;
using System.Text.Json;
using PenFlow.ViewModels;

namespace PenFlow.Services;

internal static class Local
{
    static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PenFlow");
    static readonly string FileName = Path.Combine(Folder, "settings.json");
    public static void Log(object value)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.AppendAllText(Path.Combine(Folder, "PenFlow.log"), $"{DateTimeOffset.Now:O} {value}\n");
        }
        catch (Exception) { /* Logging must never prevent shutdown. */ }
    }
    public static Preferences Load()
    {
        try { if (File.Exists(FileName)) return JsonSerializer.Deserialize<Preferences>(File.ReadAllText(FileName)) ?? new(); }
        catch (Exception e) { Log(e); }
        return new();
    }
    public static void Save(Preferences preferences)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FileName + ".tmp", JsonSerializer.Serialize(preferences, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(FileName + ".tmp", FileName, true);
        }
        catch (Exception e) { Log(e); }
    }
}
