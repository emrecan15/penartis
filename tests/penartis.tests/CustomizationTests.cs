using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Text.Json;
using penartis.Ink;
using penartis.Services;
using penartis.ViewModels;
using penartis.Views;
using Xunit;
using Style = penartis.Ink.Style;

namespace penartis.tests;

public sealed class CustomizationTests
{
    [Fact]
    public void PackageStorageIsSeparateFromDesktopAndOtherFamilies()
    {
        var root = Path.GetTempPath();
        Assert.Equal(Path.Combine(root, "penartis"), Distribution.DataFolder(root, null));
        Assert.Equal(Path.Combine(root, "Packages", "family", "LocalState", "penartis"),
            Distribution.DataFolder(root, "family"));
        Assert.NotEqual(Distribution.DataFolder(root, "family"), Distribution.DataFolder(root, "other"));
    }

    [Fact]
    public void StartupChangesRequireExplicitActionAndEditableState()
    {
        Assert.False(new SignIn(false, true).ShouldChange(null));
        Assert.False(new SignIn(false, false).ShouldChange(true));
        Assert.False(new SignIn(true, false).ShouldChange(false));
        Assert.True(new SignIn(false, true).ShouldChange(true));
        Assert.True(new SignIn(true, true).ShouldChange(false));
    }

    static void WithSettings(Action<string> run)
    {
        var folder = Directory.CreateTempSubdirectory("penartis-");
        try { run(Path.Combine(folder.FullName, "settings.json")); }
        finally { folder.Delete(true); }
    }

    [Fact]
    public void SavedPresetsKeepTheirWidthsAndMissingToolsUseDefaults()
    {
        WithSettings(path =>
        {
            File.WriteAllText(path, """{"Curve":2,"Presets":{"Pen":{"Width":19,"Color":2,"Opacity":0.8}}}""");
            var p = Local.Load(path);
            var t = new Tools(p); t.Select(Tool.Pen);
            Assert.Equal(19, t.Width); Assert.Equal(2, t.ColorIndex); Assert.Equal(.8, t.Opacity);
            Assert.True(t.Snapshot().Pressure); Assert.Equal(2, t.Snapshot().Curve);
            t.Select(Tool.Highlighter); Assert.Equal(.32, t.Opacity);
            Assert.NotEmpty(p.Library);
        });
    }

    [Fact]
    public void AccentDefaultsAndSavedColorsAreIndependentOfInk()
    {
        WithSettings(path =>
        {
            Assert.Equal("#F2B66D", Local.Load(path).Accent);
            File.WriteAllText(path, """{"Accent":"#6259E8"}""");
            var prefs = Local.Load(path);
            Assert.Equal("#6259E8", prefs.Accent);
            var tools = new Tools(prefs);
            var ink = tools.Hex;
            prefs.Accent = Swatches.FromRgb("12, 96, 255")!;
            Assert.Equal(ink, tools.Hex);
            Local.Save(prefs, path);
            Assert.Equal("#0C60FF", Local.Load(path).Accent);
            Assert.Null(Swatches.FromRgb("12, 34, 256"));
            Assert.Null(Swatches.FromRgb("-1, 0, 0"));
            Assert.Null(Swatches.FromRgb("12, 34"));
        });
    }

    [Fact]
    public void SettingsAndShortcutRoundTrip()
    {
        WithSettings(path =>
        {
            var p = new Preferences { Theme = "Light", Language = "tr", Horizontal = true, Collapsed = true, X = -1600, Y = 42, Scale = 1.2 };
            p.Keys['P'] = new(3, 112);
            p.Custom.Add("#1234AB");
            var t = new Tools(p); t.Select(Tool.Pen); t.Paint("#1234AB"); t.Active.Response = 2.6;
            Local.Save(p, path);
            var copy = Local.Load(path);
            Assert.Equal(new Chord(3, 112), new Shortcuts(copy, 0).Get('P'));
            Assert.Equal("tr", copy.Language); Assert.Equal("Light", copy.Theme);
            Assert.True(copy.Horizontal && copy.Collapsed);
            Assert.Equal(-1600, copy.X); Assert.Equal(42, copy.Y); Assert.Equal(1.2, copy.Scale);
            Assert.Equal("#1234AB", Assert.Single(copy.Custom));
            Assert.Equal(2.6, copy.Presets[Tool.Pen].Response);
            Assert.Equal("#1234AB", copy.Recent[0]); Assert.False(File.Exists(path + ".tmp"));
        });
    }

    [Fact]
    public void InvalidJsonFallsBackToPreviousAtomicWrite()
    {
        WithSettings(path =>
        {
            Assert.Equal("System", Local.Load(path).Theme);
            Local.Save(new Preferences { Language = "tr" }, path);
            Local.Save(new Preferences { Language = "en" }, path);
            File.WriteAllText(path, "{");
            Assert.Equal("tr", Local.Load(path).Language);
            File.WriteAllText(path + ".bak", "null");
            Assert.Equal("en", Local.Load(path).Language);
        });
    }
    [Fact]
    public void InvalidConfigurationIsBounded()
    {
        var p = JsonSerializer.Deserialize<Preferences>("""{"Scale":999,"Language":"xx","DefaultTool":999,"Presets":null,"Library":null,"Custom":[null,"red","#000000"],"Accent":"bad","Curve":-5,"Keys":null}""")!;
        p.Normalize();
        Assert.Equal(1.45, p.Scale); Assert.Equal("en", p.Language); Assert.Equal(Tool.Pen, p.DefaultTool);
        Assert.Equal("#000000", Assert.Single(p.Custom)); Assert.Equal(.1, p.Curve);
        Assert.Equal(Preferences.DefaultAccent, p.Accent); Assert.Empty(p.Keys);
        Assert.Equal(5, new Tools(p).Width);
    }

    [Fact]
    public void NamedPresetsCopyAllPropertiesAndRemainIndependent()
    {
        var p = new Preferences();
        var t = new Tools(p); t.Select(Tool.Marker); t.Paint("#aabbcc"); t.Width = 12; t.Opacity = .65;
        t.Active.Smooth = .72; t.Active.Pressure = true; t.Active.Response = 1.4;
        p.Store("Custom", t.Current, t.Active);
        var first = p.Library[^1];
        p.Store("Duplicate", first.Tool, first.Settings);
        t.Width = 2;
        Assert.NotSame(first.Settings, p.Library[^1].Settings);
        t.Apply(p.Library[^1]);
        Assert.Equal(Tool.Marker, t.Current); Assert.Equal("#AABBCC", t.Hex); Assert.Equal(12, t.Width);
        Assert.Equal(.65, t.Opacity); Assert.True(t.Snapshot().Pressure);
        Assert.Equal(.72, t.Snapshot().Smoothing); Assert.Equal(1.4, t.Snapshot().Curve);
        p.Store("Edited", Tool.Pen, t.Active, 0); Assert.Equal("Edited", p.Library[0].Name);
        p.Library.RemoveAt(0); Assert.DoesNotContain(p.Library, x => x.Name == "Edited");
    }
    [Theory]
    [InlineData(-100)]
    [InlineData(.55)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(99)]
    [InlineData(double.NaN)]
    public void ResponseIsContinuousBoundedAndMonotone(double curve)
    {
        double previous = Style.Response(-1, curve); Assert.Equal(0, previous);
        for (int i = 1; i <= 1024; i++)
        {
            var n = Style.Response(i / 1024d, curve);
            Assert.InRange(n, previous, 1);
            previous = n;
        }
        Assert.Equal(1, previous);
        Assert.Equal(1, Style.Response(5, curve));
    }
    [Fact]
    public void PressureAndJitterRespectDeviceAndStrokeSnapshot()
    {
        var t = new Tools(new()); t.Select(Tool.Pen);
        var original = t.Snapshot();
        t.Active.Pressure = false;
        Assert.True(original.Diameter(.2) < original.Width);
        Assert.Equal(t.Width, t.Snapshot().Diameter(.2));
        Assert.Equal(t.Width, original.Diameter(null));
        var stroke = new Stroke(original with { Jitter = 1 });
        stroke.Append(new(new(0, 0), 1, 1, Device.Pen, .4));
        Assert.False(stroke.Append(new(new(.5, .1), 2, 1, Device.Pen, .5)));
        Assert.True(stroke.Append(new(new(2, 0), 3, 1, Device.Pen, .6)));
        Assert.Equal(3, stroke.Samples.Count);
    }

    [Fact]
    public void KeyConflictsDoNotReplacePreviousShortcut()
    {
        var p = new Preferences();
        var keys = new Shortcuts(p, 0);
        Assert.True(keys.Conflict('P', keys.Get('M')));
        Assert.False(keys.Replace('P', keys.Get('M')));
        Assert.Equal(Shortcuts.Default('P'), keys.Get('P'));
        Assert.False(keys.Allowed('P', new(0, 'A')));
        Assert.False(keys.Allowed('P', new(4, 'A')));
        Assert.False(keys.Allowed('M', default));
        Assert.True(keys.Allowed('P', new(0, 116)));
        Assert.True(keys.Allowed('P', new(3, 'B')));
        Assert.False(keys.Allowed('P', new(0, 27)));
    }

    [Theory]
    [InlineData(-2500, 30, -1920, 30)]
    [InlineData(600, 500, -60, 500)]
    [InlineData(-1915, -45, -1920, -50)]
    [InlineData(-1110, 1500, -1110, 650)]
    public void RestoreClampsAndSnapsInPhysicalPixels(int x, int y, int cx, int cy)
    {
        Assert.Equal(new Point(cx, cy), Preferences.Place(new(-1920, -50, 1920, 1000), new(60, 300), new(x, y), true));
    }

    [Fact]
    public void ColorValidationAndRecency()
    {
        Assert.True(Swatches.Valid("#aB88e2")); Assert.False(Swatches.Valid("#zxy123")); Assert.False(Swatches.Valid("000000"));
        Assert.Equal("#00FF00", Swatches.Hsv(120, 1, 1));
        Assert.Equal("#FFFFFF", Swatches.Hsv(70, 0, 1));
        var p = new Preferences(); var t = new Tools(p);
        for (int i = 0; i < 20; i++) t.Paint($"#{i:X6}");
        t.Paint("#000011"); t.Paint("bad");
        Assert.Equal(12, p.Recent.Count); Assert.Equal("#000011", p.Recent[0]);
        Assert.Equal(12, p.Recent.Distinct().Count());
    }
    [Fact]
    public async Task SupportRequiresActivationAndUsesTheDeveloperPage()
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var opened = new List<string>();
                var button = Settings.SupportButton(opened.Add);
                Assert.Empty(opened);
                Assert.True(button.Focusable && button.IsTabStop);
                Assert.Equal("Buy me a coffee", AutomationProperties.GetName(button));
                Assert.Contains("default browser", AutomationProperties.GetHelpText(button));
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Equal("https://buymeacoffee.com/emrecan15", Assert.Single(opened));
                done.SetResult();
            }
            catch (Exception error) { done.SetException(error); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await done.Task.WaitAsync(TimeSpan.FromSeconds(15));
    }

    [Fact]
    public void EnglishAndTurkishActionsAndThemeResourcesExist()
    {
        foreach (var word in Shortcuts.Actions.Values.Concat(new[] {
            "General", "Appearance", "Keyboard shortcuts", "Drawing tools", "Performance", "About", "Dark", "Light", "System",
            "Support Development", "Enjoying Penartis? Your support helps me continue improving the app and developing new features. Every coffee makes a difference!",
            "Buy me a coffee", "Opens in your default browser", "Could not open this location." }))
        {
            Assert.Equal(word, Design.Translate(word, "en"));
            Assert.NotEqual(word, Design.Translate(word, "tr"));
        }
        Assert.Equal("penartis", Design.Translate("penartis", "tr"));
        Assert.True(Design.BrushOf("#6259E8").IsFrozen);
    }
}
