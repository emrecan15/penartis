using System.IO;
using System.Text.Json;
using penflow.ViewModels;
using Microsoft.Win32;

namespace penflow.Services;

internal static class Local
{
    internal static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "penflow");
    static readonly string FileName = Path.Combine(Folder, "settings.json");
    public static void Log(object value)
    {
        try { Directory.CreateDirectory(Folder); File.AppendAllText(Path.Combine(Folder, "penflow.log"), $"{DateTimeOffset.Now:O} {value}\n"); }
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
    public static void Save(Preferences options, string? path = null)
    {
        path ??= FileName;
        string temp = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temp, JsonSerializer.Serialize(options, new JsonSerializerOptions { WriteIndented = true }));
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        }
        catch (Exception e) { Log(e); }
    }
    public static bool Startup(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            if (enable) key.SetValue("penflow", $"\"{Environment.ProcessPath}\"");
            else key.DeleteValue("penflow", false);
            return true;
        }
        catch (Exception e) { Log(e); return false; }
    }
}
