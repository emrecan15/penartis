using System.ComponentModel;
using System.Windows.Media;
using PenFlow.Ink;

namespace PenFlow.ViewModels;

public sealed class Preferences
{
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
    public bool Drawing => Current != Tool.Mouse;
    public void Select(Tool tool)
    {
        Current = tool;
        if (Drawing) { Last = tool; Hidden = false; }
        Refresh();
    }
    public void Toggle() => Select(Drawing ? Tool.Mouse : Last);
    public void Visibility()
    {
        Hidden = !Hidden;
        Select(Tool.Mouse);
    }
    public double Width
    {
        get => Math.Clamp(Last switch { Tool.Highlighter => p.MarkerWidth, Tool.Eraser => p.EraserWidth, _ => p.PenWidth }, 1, 64);
        set
        {
            if (Last == Tool.Highlighter) p.MarkerWidth = value;
            else if (Last == Tool.Eraser) p.EraserWidth = value;
            else p.PenWidth = value;
            Refresh();
        }
    }
    public double Opacity
    {
        get => Math.Clamp(Last == Tool.Highlighter ? p.MarkerOpacity : p.PenOpacity, .05, 1);
        set { if (Last == Tool.Highlighter) p.MarkerOpacity = value; else p.PenOpacity = value; Refresh(); }
    }
    public int ColorIndex
    {
        get => Math.Clamp(Last == Tool.Highlighter ? p.MarkerColor : p.PenColor, 0, Palette.Length - 1);
        set { if (Last == Tool.Highlighter) p.MarkerColor = value; else p.PenColor = value; Refresh(); }
    }
    public PenFlow.Ink.Style Snapshot() => new(Current, Palette[ColorIndex], Width, Opacity,
        Math.Clamp(p.Minimum, .1, Width), Math.Clamp(p.Curve, .1, 5), Math.Clamp(p.Smoothing, 0, 1));
    void Refresh() => PropertyChanged?.Invoke(this, new(null));
}
