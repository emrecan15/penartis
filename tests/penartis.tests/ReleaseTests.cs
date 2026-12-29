using System.Windows;
using System.Windows.Media;
using penartis.Ink;
using penartis.Input;
using penartis.Services;
using penartis.ViewModels;
using Xunit;
using static penartis.Overlay.Native;

namespace penartis.tests;

public class ReleaseTests
{
    static readonly Ink.Style pen = new(Tool.Pen, Colors.Black, 12, 1, Smoothing: 0);
    static Sample At(double x, double y, double pressure = 1) => new(new(x, y), 0, 9, Device.Pen, pressure);

    [Fact]
    public void PressureCanIncreaseAtRestWithoutExtraGeometry()
    {
        var stroke = new Stroke(pen);
        stroke.Append(At(9, 9, 0)); stroke.Append(At(9, 9, .8)); stroke.Append(At(9, 9, .1));
        Assert.Equal(3, stroke.Samples.Count);
        Assert.Equal(pen.Diameter(.8) / 2, Assert.Single(stroke.Nodes).Radius);
    }

    [Fact]
    public void HistoryIsChronologicalAndSkipsHoverAndOtherDevices()
    {
        var w = new Workspace();
        var tools = new Tools(new()); tools.Select(Tool.Pen);
        var input = new PointerInput(w, tools);
        PenInfo Packet(int x, uint flags = 4, uint id = 9) => new() { Pixel = new() { X = x, Y = 5 }, Flags = flags, Id = id, Pressure = 512, Mask = 1, Time = (uint)x };
        w.Current.Begin(At(0, 5), pen);
        input.History([Packet(4), Packet(3, 0), Packet(2, 4, 10), Packet(1)], 9);
        input.Stop();
        var samples = Assert.Single(w.Current.Strokes).Samples;
        Assert.Equal(new double[] { 0, 1, 4 }, samples.Select(s => s.Position.X));
        Assert.Equal(.5, samples[1].Pressure);
        Assert.Null(PointerInput.Read(new PenInfo { Pressure = 512 }).Pressure);
        Assert.True(PointerInput.Promoted(unchecked((nint)0xff515783u)));
        Assert.False(PointerInput.Promoted(0));
    }

    [Fact]
    public void CancelledContactDoesNotConnectToTheNext()
    {
        var w = new Workspace();
        var tools = new Tools(new()); tools.Select(Tool.Line);
        var input = new PointerInput(w, tools);
        var d = w.Current;
        d.Begin(At(0, 0), pen with { Tool = Tool.Line });
        d.Move(At(100, 40));
        input.History([new() { Id = 9, Flags = 0x8000 }], 9);
        Assert.Empty(d.Strokes); Assert.Null(d.Active);
        d.Begin(At(900, 700), pen); input.Stop();
        Assert.Single(Assert.Single(d.Strokes).Nodes);
    }
    [Theory]
    [InlineData(.42)]
    [InlineData(1.2)]
    [InlineData(-.91)]
    public void NoisyRotatedEllipse(double tilt)
    {
        var major = new Vector(Math.Cos(tilt), Math.Sin(tilt));
        var minor = new Vector(-major.Y, major.X);
        var ink = new Stroke(pen);
        for (int i = 0; i <= 160; i++)
        {
            double angle = Math.Tau * Math.Pow(i / 160d, 1.4);
            var q = new Point(-90, 60) + (100 + Math.Sin(i)) * Math.Cos(angle) * major + 45 * Math.Sin(angle) * minor;
            ink.Append(At(q.X, q.Y));
        }
        var clean = Shapes.Recognize(ink);
        Assert.NotNull(clean);
        Assert.Equal(Tool.Ellipse, clean.Style.Tool);
        Assert.InRange(Math.Abs((clean.Nodes[0].Center - new Point(-90, 60)) * major), 96, 104);
    }
    [Fact]
    public void ThinEndOfPressureRampRejectsDistantEraser()
    {
        var stroke = new Stroke(pen with { Width = 32 });
        stroke.Append(At(0, 0, 0)); stroke.Append(At(100, 0));
        Assert.False(stroke.Hit(new(0, 10), new(3, 10), 1));
        Assert.True(stroke.Hit(new(95, 10), new(99, 10), 1));
        var pieces = stroke.Cut(new(50, -500), new(50, 500), 3);
        Assert.Equal(2, pieces.Count);
        Assert.All(pieces, item => Assert.False(item.Hit(new(50, -500), new(50, 500), 2)));
    }
    [Fact]
    public void LassoFollowsInkAroundConcaveCorner()
    {
        var d = new Document();
        d.Begin(At(0, 0), pen); d.Move(At(0, 100)); d.Move(At(100, 100)); d.Finish();
        d.Begin(At(-10, -10), pen with { Tool = Tool.Lasso });
        foreach (var p in new[] { At(10, -10), At(10, 90), At(110, 90), At(110, 110), At(-10, 110) }) d.Move(p);
        d.Finish(); Assert.Single(d.Selected);
    }
    [Fact]
    public void InvalidStoredEmergencyKeyRevertsToSafeDefault()
    {
        var prefs = new Preferences(); prefs.Keys['M'] = new(0, 'Q');
        var shortcuts = new Shortcuts(prefs, 0);
        Assert.Equal(Shortcuts.Default('M'), shortcuts.Get('M'));
        Assert.False(shortcuts.Allowed('M', new(2, 'Z')));
    }
    [Fact]
    public void BackupSurvivesRecoverySave()
    {
        var dir = System.IO.Directory.CreateTempSubdirectory();
        try
        {
            var path = System.IO.Path.Combine(dir.FullName, "settings.json");
            Local.Save(new Preferences { Language = "tr" }, path);
            Local.Save(new(), path);
            System.IO.File.WriteAllText(path, "{");
            var recovered = Local.Load(path); Local.Save(recovered, path);
            Assert.Equal("tr", Local.Load(path).Language);
            Assert.Equal("tr", Local.Load(path + ".bak").Language);
        }
        finally { dir.Delete(true); }
    }
    [Fact]
    public void ReleaseVersionAndIcon()
    {
        var assembly = typeof(Document).Assembly;
        var info = System.Diagnostics.FileVersionInfo.GetVersionInfo(assembly.Location);
        Assert.Equal("Penartis", info.ProductName);
        Assert.Equal("Penartis", info.FileDescription);
        Assert.Equal("Emre Can", info.CompanyName);
        Assert.Equal(assembly.GetName().Version!.ToString(3), info.ProductVersion);
        Assert.Equal(assembly.GetName().Version!.ToString(), info.FileVersion);
        using var resources = new System.Resources.ResourceReader(assembly.GetManifestResourceStream("penartis.g.resources")!);
        Assert.Contains(resources.Cast<System.Collections.DictionaryEntry>(), entry => (string)entry.Key == "resources/penartis.ico");
    }
}
