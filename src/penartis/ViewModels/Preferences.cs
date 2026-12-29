using System.Windows;
using System.Windows.Media;
using System.Globalization;
using penartis.Ink;
using penartis.Services;

namespace penartis.ViewModels;

public record NamedPreset(string Name, Tool Tool, Preset Settings);
public sealed partial class Preferences
{
    public string PenCursorMode { get; set; } = "Cross";
    public string? PenCursorFile { get; set; }
    public string Theme { get; set; } = "System";
    public const string DefaultAccent = "#F2B66D";
    public string Accent { get; set; } = DefaultAccent;
    public string Language { get; set; } = "en";
    public bool Horizontal { get; set; }
    public bool Compact { get; set; }
    public bool Collapsed { get; set; }
    public double Scale { get; set; } = 1;
    public bool LeftHand { get; set; }
    public bool Motion { get; set; } = true;
    public bool Restore { get; set; } = true;
    public bool Snap { get; set; } = true;
    public int? X { get; set; }
    public int? Y { get; set; }
    public bool StartDrawing { get; set; }
    public bool RunAtLogin { get; set; }
    public bool MinimizeToTray { get; set; } = true;
    public Tool DefaultTool { get; set; } = Tool.Pen;
    public Tool Eraser { get; set; } = Tool.Eraser;
    public double Jitter { get; set; } = .3;
    public List<string> Favorites { get; set; } = ["#FF5363", "#FFD341", "#30DEA7", "#43A3FF"];
    public List<string> Recent { get; set; } = [];
    public List<string> Custom { get; set; } = [];
    public Dictionary<int, Chord> Keys { get; set; } = [];
    public List<NamedPreset> Library { get; set; } = Defaults();
    public static List<NamedPreset> Defaults() => [
        new("Handwriting",Tool.Pen,new(){Width=4,Hex="#5374F6",Smooth=.4}),
        new("Annotation",Tool.Marker,new(){Width=10,Hex="#FF5363",Pressure=false,Recognize=false}),
        new("Highlight",Tool.Highlighter,new(){Width=28,Hex="#FFD341",Opacity=.34}),
        new("Presentation",Tool.Laser,new(){Width=8,Hex="#FF5363",Lifetime=650})
    ];
    public void Store(string name, Tool tool, Preset settings, int index = -1)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        var copy = settings with { };
        if (tool is Tool.Pen or Tool.Marker)
        {
            copy.Smooth ??= Smoothing;
            copy.Response ??= Curve;
            copy.Floor ??= Minimum;
        }
        var entry = new NamedPreset(name.Trim(), tool, copy);
        if (index >= 0 && index < Library.Count) Library[index] = entry;
        else Library.Add(entry);
    }
    public void Normalize()
    {
        if (!PenCursor.ValidName(PenCursorFile)) PenCursorFile = null;
        if (PenCursorMode is not ("Cross" or "Arrow" or "Custom") ||
            PenCursorMode == "Custom" && PenCursorFile == null) PenCursorMode = "Cross";
        if (Theme is not ("System" or "Dark" or "Light")) Theme = "System";
        if (Language != "tr") Language = "en";
        if (!Swatches.Valid(Accent)) Accent = DefaultAccent;
        if (DefaultTool <= Tool.Mouse || DefaultTool >= Tool.Region) DefaultTool = Tool.Pen;
        if (Eraser != Tool.PointEraser) Eraser = Tool.Eraser;
        Scale = Math.Clamp(Scale, .75, 1.45);
        Jitter = Math.Clamp(Jitter, 0, 3);
        Curve = Math.Clamp(Curve, .1, 5);
        Minimum = Math.Clamp(Minimum, .1, 64);
        Smoothing = Math.Clamp(Smoothing, 0, 1);
        HoldMs = Math.Clamp(HoldMs, 200, 3000);
        Favorites = Clean(Favorites); Recent = Clean(Recent); Custom = Clean(Custom);
        Library ??= Defaults();
        Library.RemoveAll(x => x?.Settings == null || string.IsNullOrWhiteSpace(x.Name) || x.Tool <= Tool.Mouse || x.Tool >= Tool.Region);
        Presets ??= [];
        Keys ??= [];
        static List<string> Clean(List<string>? items) => items?.Where(Swatches.Valid).Distinct(StringComparer.OrdinalIgnoreCase).ToList() ?? [];
    }

    public static Point Place(Rect work, Size size, Point target, bool snap)
    {
        double Fit(double x, double low, double high)
        {
            if (high <= low) return low;
            if (snap && x - low < 18) return low;
            if (snap && high - x < 18) return high;
            return Math.Clamp(x, low, high);
        }
        return new(Fit(target.X, work.Left, work.Right - size.Width), Fit(target.Y, work.Top, work.Bottom - size.Height));
    }
}

public static class Swatches
{
    public static string? FromRgb(string text)
    {
        var parts = text.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length != 3) return null;
        Span<byte> channels = stackalloc byte[3];
        for (int i = 0; i < 3; i++)
            if (!byte.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out channels[i])) return null;
        return "#" + Convert.ToHexString(channels);
    }
    public static bool Valid(string? hex) => hex is { Length: 7 } && hex[0] == '#' && hex.AsSpan(1).IndexOfAnyExcept("0123456789abcdefABCDEF") < 0;
    public static Color Parse(string hex)
    {
        uint rgb = uint.Parse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    }
    public static string Hsv(double hue, double saturation, double value)
    {
        var h = Math.Clamp(hue, 0, 359.999) / 60;
        double v = Math.Clamp(value, 0, 1), c = v * Math.Clamp(saturation, 0, 1), x = c * (1 - Math.Abs(h % 2 - 1)), m = v - c;
        (double r, double g, double b) = (int)h switch
        {
            0 => (c, x, 0d),
            1 => (x, c, 0d),
            2 => (0d, c, x),
            3 => (0d, x, c),
            4 => (x, 0d, c),
            _ => (c, 0d, x)
        };
        int Channel(double a) => (int)Math.Round(255 * (m + a));
        return $"#{Channel(r):X2}{Channel(g):X2}{Channel(b):X2}";
    }
    public static void Remember(List<string> list, string hex)
    {
        list.RemoveAll(c => string.Equals(c, hex, StringComparison.OrdinalIgnoreCase));
        list.Insert(0, hex);
        if (list.Count > 12) list.RemoveRange(12, list.Count - 12);
    }
}
