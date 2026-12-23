using System.IO;
using System.Windows.Input;
using penflow.Overlay;
using penflow.ViewModels;

namespace penflow.Services;

internal static class PenCursor
{
    static string? loadedFile;
    static Cursor? customCursor;

    static string Folder =>
        Path.Combine(Local.Folder, "Cursors");

    public static string Import(string source)
    {
        var ext = Path.GetExtension(source).ToLowerInvariant();

        if (ext is not (".ani" or ".cur"))
            throw new ArgumentException("Invalid cursor format.");

        Directory.CreateDirectory(Folder);

        var name = Guid.NewGuid().ToString("N") + ext;
        var destination = Path.Combine(Folder, name);

        try
        {
            File.Copy(source, destination);
            using var validation = new Cursor(destination);
            return name;
        }
        catch
        {
            File.Delete(destination);
            throw;
        }
    }

    public static void Apply(
        IEnumerable<Surface> surfaces,
        Preferences preferences,
        bool penSelected)
    {
        Cursor cursor = Cursors.Cross;
        Cursor? previous = null;

        if (penSelected)
        {
            if (preferences.PenCursorMode == "Arrow")
            {
                cursor = Cursors.Arrow;
            }
            else if (preferences.PenCursorMode == "Custom")
            {
                var file = preferences.PenCursorFile;

                if (file != loadedFile)
                {
                    previous = customCursor;
                    customCursor = null;
                    loadedFile = file;

                    try
                    {
                        if (!string.IsNullOrEmpty(file) &&
                            Path.GetFileName(file) == file)
                        {
                            customCursor = new Cursor(
                                Path.Combine(Folder, file));
                        }
                    }
                    catch (Exception ex)
                    {
                        Local.Log(ex);
                    }
                }

                cursor = customCursor ?? Cursors.Cross;
            }
        }

        foreach (var surface in surfaces)
            surface.Cursor = cursor;

        previous?.Dispose();
    }
}