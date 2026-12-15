using System.ComponentModel;
using System.Windows.Media;
using penflow.Ink;

namespace penflow.ViewModels;

public sealed record Preset
{
    public double Width { get; set; } = 4;
    public double Opacity { get; set; } = 1;
    public int Color { get; set; }
    public string? Hex { get; set; }
    public bool Pressure { get; set; } = true;
    public bool Recognize { get; set; } = true;
    public double? Smooth { get; set; }
    public double? Response { get; set; }
    public double? Floor { get; set; }
    public int Lifetime { get; set; } = 3000;
}

public sealed partial class Preferences
{
    public int HoldMs { get; set; } = 500;
    public Dictionary<Tool, Preset> Presets { get; set; } = [];
    public double Minimum { get; set; } = 1;
    public double Curve { get; set; } = 1;
    public double Smoothing { get; set; } = .35;
    public double PenWidth { get; set; } = 5;
    public double MarkerWidth { get; set; } = 26;
    public double EraserWidth { get; set; } = 22;
    public double PenOpacity { get; set; } = 1;
    public double MarkerOpacity { get; set; } = .32;
    public int PenColor { get; set; }
    public int MarkerColor { get; set; } = 1;
}

public sealed class Tools(Preferences p) : INotifyPropertyChanged
{
    public static readonly Color[] Palette = [Color.FromRgb(255,83,99), Color.FromRgb(255,211,65),
        Color.FromRgb(48,222,167), Color.FromRgb(67,163,255), Colors.White, Colors.Black];
    public event PropertyChangedEventHandler? PropertyChanged;
    public Tool Current { get; private set; }
    public Tool Last { get; private set; } = Tool.Pen;
    public bool Hidden { get; private set; }
    Tool? ghost;
    public bool Ghosted => ghost != null;
    public void Ghost()
    {
        if (ghost is Tool previous) { ghost = null; Select(previous); Hidden = false; Refresh(); }
        else { ghost = Current; Current = Tool.Mouse; Hidden = true; Refresh(); }
    }
    public bool Drawing => Current != Tool.Mouse;
    public void Select(Tool tool)
    {
        if (Ghosted) { ghost = null; Hidden = false; }
        Current = tool;
        if (Drawing) { if (tool != Tool.Region) Last = tool; Hidden = false; }
        Refresh();
    }
    public void Toggle() => Select(Drawing ? Tool.Mouse : Last);
    public void Visibility()
    {
        Hidden = !Hidden;
        Select(Tool.Mouse);
    }
    public int HoldMs => Math.Clamp(p.HoldMs, 200, 3000);
    public Preferences Options => p;
    public Preset Active
    {
        get
        {
            p.Presets ??= [];
            if (!p.Presets.TryGetValue(Last, out var value) || value == null)
                p.Presets[Last] = value = Last switch
                {
                    Tool.Pen => new() { Width = p.PenWidth, Opacity = p.PenOpacity, Color = p.PenColor },
                    Tool.Highlighter => new() { Width = p.MarkerWidth, Opacity = p.MarkerOpacity, Color = p.MarkerColor },
                    Tool.Eraser or Tool.PointEraser => new() { Width = p.EraserWidth },
                    Tool.Marker => new() { Width = 13, Color = 3, Pressure = false, Recognize = false },
                    Tool.Text => new() { Width = 32 },
                    Tool.Laser => new() { Width = 8, Lifetime = 550 },
                    Tool.Spotlight => new() { Width = 320, Opacity = .65 },
                    _ => new()
                };
            return value;
        }
    }
    public double Maximum => Last switch { Tool.Spotlight => 1400, Tool.Text or Tool.Eraser or Tool.PointEraser => 160, _ => 64 };
    public double Minimum => Last switch { Tool.Spotlight => 60, Tool.Text => 8, _ => 1 };
    public double Width { get => Math.Clamp(Active.Width, Minimum, Maximum); set { Active.Width = value; Refresh(); } }
    public double Opacity { get => Math.Clamp(Active.Opacity, .05, 1); set { Active.Opacity = value; Refresh(); } }
    public int ColorIndex { get => Math.Clamp(Active.Color, 0, Palette.Length - 1); set { Active.Color = value; Active.Hex = null; Refresh(); } }
    public int Lifetime { get => Math.Clamp(Active.Lifetime, 150, 60000); set { Active.Lifetime = value; Refresh(); } }
    public string Hex => Swatches.Valid(Active.Hex) ? Active.Hex! : Palette[ColorIndex].ToString()[3..].Insert(0, "#");
    public void Paint(string hex)
    {
        if (!Swatches.Valid(hex)) return;
        Active.Hex = hex.ToUpperInvariant();
        Swatches.Remember(p.Recent, Active.Hex);
        Refresh();
    }
    public void Apply(NamedPreset entry)
    {
        p.Presets[entry.Tool] = entry.Settings with { };
        Select(entry.Tool);
    }
    public Ink.Style Snapshot() => new(Current, Swatches.Parse(Hex), Width, Opacity,
        Math.Clamp(Active.Floor ?? p.Minimum, .1, Width), Math.Clamp(Active.Response ?? p.Curve, .1, 5),
        Math.Clamp(Active.Smooth ?? p.Smoothing, 0, 1), Lifetime, Active.Pressure, p.Jitter);
    public void Refresh() => PropertyChanged?.Invoke(this, new(null));
}
