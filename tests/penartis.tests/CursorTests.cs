using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Input;
using penartis.Services;
using penartis.ViewModels;
using Xunit;

namespace penartis.tests;

public sealed class CursorTests : IDisposable
{
    readonly DirectoryInfo root = Directory.CreateTempSubdirectory("Penartis-");
    string Folder => Path.Combine(root.FullName, "Cursors");
    string Settings => Path.Combine(root.FullName, "settings.json");
    readonly Preferences p = new();
    public void Dispose() => root.Delete(true);

    static string Fixture(string ext) =>
        Directory.GetFiles(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Cursors"), "*" + ext)
            .First(path => Path.GetExtension(path).Equals(ext, StringComparison.OrdinalIgnoreCase));

    [Theory]
    [InlineData(null, null)]
    [InlineData("Unknown", null)]
    [InlineData("Custom", "../invalid.cur")]
    [InlineData("Custom", "file.cur:bad.ani")]
    [InlineData("Custom", @"C:\test.cur")]
    [InlineData("Custom", "wrong.ico")]
    public void NormalizeRejectsUnsafeOrUnknownPreferences(string? mode, string? name)
    {
        p.PenCursorMode = mode!;
        p.PenCursorFile = name;
        p.Normalize();
        Assert.Equal("Cross", p.PenCursorMode);
        Assert.Null(p.PenCursorFile);
    }

    [Theory]
    [InlineData(".cur")]
    [InlineData(".ani")]
    public void ImportRestartAndModeTransitionsReuseCustomCursor(string extension)
    {
        using (var first = new PenCursor(Folder))
        {
            first.Import(p, Fixture(extension));
            Local.Save(p, Settings);
        }
        using var manager = new PenCursor(Folder);
        var restored = Local.Load(Settings);
        Assert.Equal(p.PenCursorFile, restored.PenCursorFile);
        Assert.Equal("Custom", restored.PenCursorMode);
        Assert.True(manager.Refresh(restored));
        var custom = manager.Resolve(restored);
        Assert.NotSame(Cursors.Cross, custom);
        Assert.NotEqual(0, manager.Handle(custom));
        restored.PenCursorMode = "Arrow";
        Assert.Same(Cursors.Arrow, manager.Resolve(restored));
        restored.PenCursorMode = "Cross";
        Assert.Same(Cursors.Cross, manager.Resolve(restored));
        restored.PenCursorMode = "Custom";
        Assert.True(manager.Refresh(restored));
        Assert.Same(custom, manager.Resolve(restored));
    }

    [Theory]
    [InlineData("invalid.ani")]
    [InlineData("invalid.cur")]
    [InlineData("invalid.ico")]
    public void FailedImportLeavesWorkingSelectionAndNoPartialCopy(string name)
    {
        using var manager = new PenCursor(Folder);
        manager.Import(p, Fixture(".cur"));
        var cursor = manager.Resolve(p);
        var file = p.PenCursorFile;
        string invalid = Path.Combine(root.FullName, name);
        File.WriteAllText(invalid, "not a cursor file");
        Assert.Throws<InvalidDataException>(() => manager.Import(p, invalid));
        Assert.Equal(file, p.PenCursorFile);
        Assert.Same(cursor, manager.Resolve(p));
        Assert.Single(Directory.GetFiles(Folder));
    }

    [Fact]
    public void MissingAndDamagedFilesFallBackAndCanRecover()
    {
        using var manager = new PenCursor(Folder);
        manager.Import(p, Fixture(".cur"));
        var path = Path.Combine(Folder, p.PenCursorFile!);
        File.Delete(path);
        Assert.False(manager.Refresh(p));
        Assert.Same(Cursors.Cross, manager.Resolve(p));
        File.WriteAllBytes(path, [0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0]);
        Assert.False(manager.Refresh(p));
        Assert.Same(Cursors.Cross, manager.Resolve(p));
        File.Copy(Fixture(".cur"), path, true);
        Assert.True(manager.Refresh(p));
        Assert.NotSame(Cursors.Cross, manager.Resolve(p));
    }

    [DllImport("user32.dll")]
    static extern bool GetIconInfo(nint icon, out IconInfo info);
    [StructLayout(LayoutKind.Sequential)]
    struct IconInfo { public int Icon, X, Y; public nint Mask, Color; }
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(nint bitmap);
    static bool Alive(nint handle)
    {
        if (!GetIconInfo(handle, out var info)) return false;
        DeleteObject(info.Mask);
        if (info.Color != 0) DeleteObject(info.Color);
        return true;
    }

    [Fact]
    public void ReplacementsReleaseHandlesAndProtectCurrentAndBackupFiles()
    {
        using var manager = new PenCursor(Folder);
        var path = Fixture(".cur");
        nint previous = 0;
        string? backup = null;
        for (int i = 0; i < 16; i++)
        {
            backup = p.PenCursorFile;
            manager.Import(p, path);
            if (previous != 0) Assert.False(Alive(previous));
            previous = manager.Handle(manager.Resolve(p));
            Assert.True(Alive(previous));
            Local.Save(p, Settings);
        }
        manager.Dispose();
        Assert.False(Alive(previous));
        Assert.Equal(2, Directory.GetFiles(Folder).Length);
        Assert.True(File.Exists(Path.Combine(Folder, p.PenCursorFile!)));
        Assert.True(File.Exists(Path.Combine(Folder, backup!)));
        File.WriteAllText(Settings, "{");
        Assert.Equal(backup, Local.Load(Settings).PenCursorFile);
    }
}
