using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Win32.SafeHandles;
using penartis.ViewModels;

namespace penartis.Services;

// One cursor per session, shared by all overlay HWNDs and the WPF test pad.
internal sealed class PenCursor : IDisposable
{
    sealed class OwnedCursor : SafeHandleZeroOrMinusOneIsInvalid
    {
        public OwnedCursor() : base(true) { }
        protected override bool ReleaseHandle() => DestroyCursor(handle);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern OwnedCursor LoadCursorFromFileW(string file);
    [DllImport("user32.dll")]
    static extern bool DestroyCursor(nint cursor);
    [DllImport("user32.dll")]
    static extern nint LoadCursorW(nint instance, int id);

    static readonly nint Arrow = LoadCursorW(0, 32512), Cross = LoadCursorW(0, 32515);
    readonly string folder;
    OwnedCursor? owned;
    Cursor? custom;
    string? loaded;
    DateTime modified;
    public PenCursor(string? directory = null) => folder = directory ?? Path.Combine(Local.Folder, "Cursors");

    public static bool ValidName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name.Length <= 255 &&
        name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
        Path.GetExtension(name).ToLowerInvariant() is ".ani" or ".cur";

    public Cursor Resolve(Preferences p) => p.PenCursorMode switch
    {
        "Arrow" => Cursors.Arrow,
        "Custom" when loaded == p.PenCursorFile && custom != null => custom,
        _ => Cursors.Cross
    };

    public nint Handle(Cursor cursor) => cursor == Cursors.Arrow ? Arrow :
        cursor == custom && owned != null ? owned.DangerousGetHandle() : Cross;

    // Called at preference boundaries only. Never touch the file system during input.
    public bool Refresh(Preferences p)
    {
        if (!ValidName(p.PenCursorFile)) return false;
        try
        {
            string path = Path.Combine(folder, p.PenCursorFile!);
            var stamp = File.GetLastWriteTimeUtc(path);
            if (loaded != p.PenCursorFile || modified != stamp)
                Load(p.PenCursorFile!, path, stamp);
            return true;
        }
        catch (Exception ex) { Local.Log(ex.Message); Dispose(); return false; }
    }

    void Load(string name, string path, DateTime stamp)
    {
        // Reject renamed icons and bitmaps even when Windows could coerce them.
        Span<byte> header = stackalloc byte[12];
        using (var stream = File.OpenRead(path)) stream.ReadExactly(header);
        bool ani = name.EndsWith(".ani", StringComparison.OrdinalIgnoreCase);
        if (ani ? !header[..4].SequenceEqual("RIFF"u8) || !header[8..].SequenceEqual("ACON"u8)
                : !header[..4].SequenceEqual(new byte[] { 0, 0, 2, 0 }))
            throw new InvalidDataException();

        var next = LoadCursorFromFileW(path);
        Cursor wrapper;
        try
        {
            if (next.IsInvalid) throw new InvalidDataException();
            wrapper = CursorInteropHelper.Create(next);
        }
        catch { next.Dispose(); throw; }
        Dispose();
        owned = next;
        custom = wrapper;
        loaded = name;
        modified = stamp;
    }

    public void Import(Preferences p, string source)
    {
        if (!ValidName(Path.GetFileName(source))) throw new InvalidDataException();
        Directory.CreateDirectory(folder);
        string name = Guid.NewGuid().ToString("N") + Path.GetExtension(source).ToLowerInvariant();
        string destination = Path.Combine(folder, name);
        File.Copy(source, destination);
        try { Load(name, destination, File.GetLastWriteTimeUtc(destination)); }
        catch { File.Delete(destination); throw; }
        p.PenCursorFile = name;
        p.PenCursorMode = "Custom";
    }

    public static void Prune(string settings, string? current)
    {
        var directory = Path.Combine(Path.GetDirectoryName(settings)!, "Cursors");
        if (!Directory.Exists(directory)) return;
        var backup = Local.LoadBackupCursor(settings + ".bak");
        foreach (var file in Directory.EnumerateFiles(directory))
        {
            var name = Path.GetFileName(file);
            if (!ValidName(name) || !Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out _) ||
                name.Equals(current, StringComparison.OrdinalIgnoreCase) ||
                name.Equals(backup, StringComparison.OrdinalIgnoreCase)) continue;
            File.Delete(file);
        }
    }

    public void Dispose()
    {
        custom?.Dispose();
        owned?.Dispose();
        custom = null;
        owned = null;
        loaded = null;
    }
}
