using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Microsoft.Win32;
using penartis.ViewModels;

namespace penartis.Views;

internal static class Design
{
    static readonly Dictionary<string, string> words = JsonSerializer.Deserialize<Dictionary<string, string>>(
        typeof(Design).Assembly.GetManifestResourceStream("penartis.Resources.words.json")!)!;
    public static Preferences Options { get; private set; } = new();
    public static string Translate(string key, string language) => language == "tr" ? words.GetValueOrDefault(key, key) : key;
    public static string T(string key) => Translate(key, Options.Language);
    public static SolidColorBrush BrushOf(string hex)
    {
        var brush = new SolidColorBrush(Swatches.Parse(hex)); brush.Freeze(); return brush;
    }
    public static Brush B(string key) => (Brush)Application.Current.Resources[key];
    public static bool Dark { get; private set; }
    public static void Theme(Preferences p)
    {
        Options = p;
        Dark = p.Theme == "Dark" || p.Theme == "System" && Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0;
        var r = Application.Current.Resources;
        if (r.MergedDictionaries.Count == 0) r.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/penartis;component/Resources/Controls.xaml", UriKind.Relative) });
        foreach (var (key, dark, light) in new[]{
            ("Base","#18191F","#F5F6FA"),("Panel","#23252D","#FFFFFF"),("Side","#1E2027","#FCFCFE"),
            ("Ink","#F3F4F9","#202231"),("Muted","#AEB3C3","#60667B"),("Line","#383B48","#DFE2EB"),
            ("Hover","#353846","#EBEDF6"),("Rail","#60657A","#9197AC"),("Accent",p.Accent,p.Accent)})
            r[key] = BrushOf(Dark ? dark : light);
        var color = Swatches.Parse(p.Accent);
        var tint = new SolidColorBrush(color) { Opacity = Dark ? .24 : .115 }; tint.Freeze(); r["Tint"] = tint;
        r["OnAccent"] = Luminance(color) > .179 ? Brushes.Black : Brushes.White;
        // Check foregrounds against the tinted selection as well as the surrounding surface.
        var surface = Swatches.Parse(Dark ? "#23252D" : "#F5F6FA");
        var selected = Blend(surface, color, tint.Opacity);
        r["Focus"] = ContrastBrush(color, selected, 4.5);
        r["AccentStroke"] = ContrastBrush(color, Swatches.Parse(Dark ? "#383B48" : "#DFE2EB"), 3);
    }
    static double Luminance(Color c) => .2126 * c.ScR + .7152 * c.ScG + .0722 * c.ScB;
    static Color Blend(Color a, Color b, double amount)
    {
        byte Mix(byte x, byte y) => (byte)Math.Round(x + (y - x) * amount);
        return Color.FromRgb(Mix(a.R, b.R), Mix(a.G, b.G), Mix(a.B, b.B));
    }
    static SolidColorBrush ContrastBrush(Color color, Color background, double minimum)
    {
        double surface = Luminance(background) + .05;
        for (int step = 0; step <= 20; step++)
        {
            var candidate = Blend(color, Dark ? Colors.White : Colors.Black, step / 20d);
            double ink = Luminance(candidate) + .05;
            if ((Dark ? ink / surface : surface / ink) < minimum) continue;
            var brush = new SolidColorBrush(candidate);
            brush.Freeze();
            return brush;
        }
        return Dark ? Brushes.White : Brushes.Black;
    }
    public static void WindowStyleFor(Window w)
    {
        w.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        w.FontSize = 13;
        w.SetResourceReference(Control.ForegroundProperty, "Ink");
        w.UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(w, TextFormattingMode.Display);
        w.ShowInTaskbar = false;
        w.Topmost = true;
    }
    public static void Appear(UIElement ui)
    {
        if (Options.Motion && SystemParameters.ClientAreaAnimation)
            ui.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(.5, 1, TimeSpan.FromMilliseconds(120)) { FillBehavior = FillBehavior.Stop });
    }
    public static TextBlock Txt(string text, double size = 13, string color = "Ink", bool bold = false)
    {
        var t = new TextBlock { Text = text, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        t.SetResourceReference(TextBlock.ForegroundProperty, color); return t;
    }
    public static StackPanel Row(params UIElement[] children)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var child in children) row.Children.Add(child); return row;
    }
    public static StackPanel Col(params UIElement[] children)
    {
        var col = new StackPanel(); foreach (var child in children) col.Children.Add(child); return col;
    }
    public static DockPanel Pair(UIElement title, UIElement end)
    {
        var row = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(end, Dock.Right); row.Children.Add(end); row.Children.Add(title); return row;
    }
    public static Border Card(UIElement content, int pad = 16, int radius = 12, string fill = "Panel")
    {
        var b = new Border { Child = content, Padding = new(pad), CornerRadius = new(radius), BorderThickness = new(1) };
        b.SetResourceReference(Border.BackgroundProperty, fill); b.SetResourceReference(Border.BorderBrushProperty, "Line"); return b;
    }
    public static Button Btn(object label, Action run, string? tip = null, bool raised = false)
    {
        var b = new Button { Content = label, VerticalContentAlignment = VerticalAlignment.Center, HorizontalContentAlignment = HorizontalAlignment.Center };
        if (raised) { b.SetResourceReference(Control.BackgroundProperty, "Base"); b.SetResourceReference(Control.BorderBrushProperty, "Line"); }
        if (tip != null) { b.ToolTip = tip; System.Windows.Automation.AutomationProperties.SetName(b, tip); ToolTipService.SetInitialShowDelay(b, 380); }
        b.Click += (_, _) => run(); return b;
    }
    public static CheckBox Toggle(string name, bool value, Action<bool> change)
    {
        var c = new CheckBox { Content = T(name), IsChecked = value };
        c.Click += (_, _) => change(c.IsChecked == true); return c;
    }
    public static Slider Slide(double low, double high, double value, Action<double> change, double tick = 1)
    {
        var bar = new Slider { Minimum = low, Maximum = high, Value = value, TickFrequency = tick, IsSnapToTickEnabled = true, SmallChange = tick };
        bar.ValueChanged += (_, _) => change(Math.Round(bar.Value, 3)); return bar;
    }
    public static StackPanel Range(string name, double low, double high, double value, Action<double> change, string unit = "", double tick = 1)
    {
        string Format(double v) => $"{v:0.##}{unit}";
        var readout = Txt(Format(value), 12, "Focus", true);
        var bar = Slide(low, high, value, v => { readout.Text = Format(v); change(v); }, tick);
        return Col(Pair(Txt(T(name)), readout), bar);
    }
    public static void Selected(Button b, bool active)
    {
        b.SetResourceReference(Control.ForegroundProperty, active ? "Focus" : "Ink");
        if (active) b.SetResourceReference(Control.BackgroundProperty, "Tint"); else b.Background = Brushes.Transparent;
    }
    public static FrameworkElement Icon(string name, int size = 20, string? color = null)
    {
        var path = new Path
        {
            Data = Icons.Get(name),
            StrokeThickness = 1.75,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Width = 24,
            Height = 24
        };
        if (color != null) path.SetResourceReference(Shape.StrokeProperty, color);
        else path.SetBinding(Shape.StrokeProperty, new System.Windows.Data.Binding("Foreground") { RelativeSource = new(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Control), 1) });
        return new Viewbox { Width = size, Height = size, Child = path, VerticalAlignment = VerticalAlignment.Center };
    }
    public static Button IconButton(string name, Action action, string hint, int size = 36)
    {
        var b = Btn(Icon(name), action, hint); b.Width = b.Height = size; b.Padding = new(0); return b;
    }
    public static Border Dot(string hex, int size = 22) => new() { Width = size, Height = size, Background = BrushOf(hex), CornerRadius = new(size), BorderBrush = B("Line"), BorderThickness = new(1) };
    public static UIElement Space(double w = 0, double h = 0) => new Border { Width = w, Height = h };
}

internal static class Icons
{
    static readonly Dictionary<string, Geometry> cache = [];
    public static Geometry Get(string name)
    {
        if (cache.TryGetValue(name, out var found)) return found;
        var geometry = Geometry.Parse(name switch
        {
            "Mouse" or "Mouse mode" => "M5 3L20 13 13 14 10 21Z M13 14L18 21",
            "Pen" => "M3 21L5 15 17 3 21 7 9 19Z M14 6L18 10 M5 15L9 19",
            "Marker" => "M4 16L15 5 20 10 9 21H4Z M12 8L17 13 M16 4L18 2 22 6 20 8",
            "Highlighter" => "M5 12L15 2 22 9 12 19Z M7 14L3 18 6 21 10 17 M13 21H21",
            "Eraser" or "Stroke eraser" => "M3 14L14 3 21 10 10 21H9Z M8 9L15 16 M9 21H21",
            "PointEraser" or "Point eraser" => "M3 11A9 9 0 1 1 12 21 M3 15L4 16 M7 19L8 20 M8 12H16",
            "Lasso" => "M7 17C-1 14 2 4 12 4S25 14 15 17C7 20 3 15 8 14S9 22 16 21",
            "Shape" => "M9 3H21V15H17 M9 7V3 M8 9A6 6 0 1 0 8 21A6 6 0 1 0 8 9",
            "Line" => "M4 20L20 4",
            "Arrow" => "M4 20L20 4M8 4H20V16",
            "Rectangle" => "M3 5H21V19H3Z",
            "Triangle" => "M12 3L22 20H2Z",
            "Ellipse" => "M2 12A10 7 0 1 0 22 12A10 7 0 1 0 2 12",
            "Circle" => "M3 12A9 9 0 1 0 21 12A9 9 0 1 0 3 12",
            "Text" => "M4 8V4H20V8 M12 4V20 M8 20H16",
            "Laser" => "M3 21L14 10 M17 3V6 M21 7H19 M18 11L21 14 M13 6L10 3",
            "Fade" => "M4 12A8 8 0 1 0 12 4 M8 5L7 6 M4 8V9 M12 8V13L16 15",
            "Board" or "Whiteboard" or "Blackboard" or "Desktop" => "M3 4H21V17H3Z M12 17V21 M8 21H16",
            "Spotlight" => "M3 12A9 9 0 1 0 21 12A9 9 0 1 0 3 12 M9 12A3 3 0 1 0 15 12A3 3 0 1 0 9 12",
            "Ghost mode" => "M5 21V10A7 7 0 0 1 19 10V21L15 18 12 21 9 18Z M10 10V12 M14 10V12",
            "Undo" => "M9 5L3 11 9 17 M4 11H14Q21 11 21 19",
            "Redo" => "M15 5L21 11 15 17 M20 11H10Q3 11 3 19",
            "Clear" or "Delete" => "M4 6H20 M9 3H15 M6 6L8 21H16L18 6 M10 10V17 M14 10V17",
            "Show or hide ink" => "M2 12Q12 -2 22 12Q12 26 2 12Z M9 12A3 3 0 1 0 15 12A3 3 0 1 0 9 12",
            "Capture" or "All screens" => "M3 7H8L10 4H14L16 7H21V20H3Z M8 13A4 4 0 1 0 16 13A4 4 0 1 0 8 13",
            "Settings" or "General" => "M10 3H14L15 6 18 5 21 9 19 12 21 15 18 19 15 18 14 21H10L9 18 6 19 3 15 5 12 3 9 6 5 9 6Z M9 12A3 3 0 1 0 15 12A3 3 0 1 0 9 12",
            "Appearance" => "M12 3A9 9 0 1 0 12 21A9 9 0 1 0 12 3 M12 3V21 M16 6V18 M19 9V15",
            "Pen & tablet" => "M4 20L6 14 17 3 21 7 10 18Z M14 6L18 10 M14 20H21",
            "Drawing tools" => "M4 4H10V10H4Z M14 4H20V10H14Z M4 14H10V20H4Z M14 14H20V20H14Z",
            "Keyboard shortcuts" => "M2 5H22V19H2Z M6 9H7 M11 9H12 M16 9H17 M6 12H7 M11 12H12 M16 12H17 M8 15H16",
            "Performance" => "M2 13H7L10 5 14 20 17 10 19 13H22",
            "About" => "M3 12A9 9 0 1 0 21 12A9 9 0 1 0 3 12 M12 11V16 M12 7V8",
            "Coffee" => "M4 9H18V15A5 5 0 0 1 13 20H9A5 5 0 0 1 4 15Z M18 10H19A3 3 0 0 1 19 16H18 M7 3V6 M11 3V6 M15 3V6",
            "Collapse" => "M5 12H19",
            "Close" or "Exit" => "M6 6L18 18 M6 18L18 6",
            "More" => "M5 12H6 M11.5 12H12.5 M18 12H19",
            "Rotate" => "M5 10A7 7 0 0 1 18 7L20 10 M15 10H20V5 M19 14A7 7 0 0 1 6 17L4 14 M9 14H4V19",
            "Grip" => "M9 5V6 M15 5V6 M9 11V12 M15 11V12 M9 17V18 M15 17V18",
            "Back" => "M14 5L7 12 14 19",
            "Add" => "M5 12H19 M12 5V19",
            "Check" => "M4 12L10 18 20 6",
            "Duplicate" => "M9 9H21V21H9Z M5 15H3V3H15V5",
            "Reset" => "M4 10A8 8 0 1 1 5 17 M4 4V10H10",
            "Presets" => "M6 3H18V21L12 16 6 21Z",
            "Region" => "M4 9V4H9 M15 4H20V9 M20 15V20H15 M9 20H4V15",
            "Transparent PNG" => "M12 3V15 M7 10L12 15 17 10 M4 16V21H20V16",
            _ => "M4 7H10 M14 7H20 M4 17H7 M11 17H20 M10 5V9H14V5Z M7 15V19H11V15Z"
        });
        geometry.Freeze(); cache[name] = geometry; return geometry;
    }
}
