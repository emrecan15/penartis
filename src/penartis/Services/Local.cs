using System.IO;
using System.Text.Json;
using penartis.ViewModels;
using Microsoft.Win32;

namespace penartis.Services;

internal static class Local
{
    internal static readonly string Folder = Distribution.DataFolder(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Distribution.Family);
    static readonly string FileName = Path.Combine(Folder, "settings.json");
    public static void Log(object value)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var path = Path.Combine(Folder, "penartis.log");
            if (File.Exists(path) && new FileInfo(path).Length >= 1024 * 1024) File.Move(path, path + ".1", true);
            File.AppendAllText(path, $"{DateTimeOffset.Now:O} {value}\n");
        }
        catch (Exception) { }
    }
    public static Preferences Load(string? path = null)
    {
        path ??= FileName;
        foreach (var file in new[] { path, path + ".bak" })
        {
            try
            {
                if (!File.Exists(file)) continue;
                var options = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(file));
                if (options == null) continue;
                options.Normalize();
                return options;
            }
            catch (Exception e) { if (path == FileName) Log(e.Message); }
        }
        return new();
    }
    internal static string? LoadBackupCursor(string path)
    {
        if (!File.Exists(path)) return null;
        return JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path))?.PenCursorFile;
    }
    public static void Save(Preferences options, string? path = null)
    {
        path ??= FileName;
        string temp = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temp, JsonSerializer.Serialize(options, new JsonSerializerOptions { WriteIndented = true }));
            if (File.Exists(path))
            {
                // Keep the recovered backup through the first save after corruption.
                bool valid = false;
                try { valid = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path)) != null; }
                catch (JsonException) { }
                File.Replace(temp, path, valid ? path + ".bak" : null);
            }
            else File.Move(temp, path);
            PenCursor.Prune(path, options.PenCursorFile);
        }
        catch (Exception e) { Log(e); }
    }
    public static bool Startup(bool enable)
    {
        if (Distribution.Family != null) return false;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            if (enable) key.SetValue("penartis", $"\"{Environment.ProcessPath}\"");
            else key.DeleteValue("penartis", false);
            return true;
        }
        catch (Exception e) { Log(e); return false; }
    }
}
