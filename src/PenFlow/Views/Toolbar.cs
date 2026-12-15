using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using PenFlow.Ink;
using PenFlow.ViewModels;
using static PenFlow.Overlay.Native;
using Path = System.Windows.Shapes.Path;

namespace PenFlow.Views;

internal sealed class Toolbar : Window
{
    readonly StackPanel stack = new();
    readonly Dictionary<Tool, Border> buttons = [];
    readonly List<Border> colors = [];
    readonly Tools tools;
    readonly Border eye;
    readonly Slider opacity;
    readonly TextBlock warning = new() { Text = "!", Foreground = Brushes.Gold, HorizontalAlignment = HorizontalAlignment.Center };
    static readonly Brush Accent = new SolidColorBrush(Color.FromRgb(57, 99, 205));
    public nint Handle { get; }
    public Toolbar(Tools state, Action<char> command)
    {
        tools = state;
        Title = "PenFlow";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        ShowActivated = ShowInTaskbar = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        DataContext = tools;
        Content = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(30, 33, 42)),
            BorderBrush = Brushes.DimGray,
            BorderThickness = new(1),
            CornerRadius = new(15),
            Padding = new(7),
            Child = stack
        };
        var grip = MakeIcon("M5 8H19 M5 13H19", "Drag toolbar", () => DragMove());
        grip.Cursor = Cursors.SizeAll;
        grip.Height = 21;
        stack.Children.Add(grip);
        stack.Children.Add(warning);
        buttons[Tool.Mouse] = Add("M5 3L19 13 12 14 9 21Z", "Mouse · Alt+Shift+M", 'M');
        buttons[Tool.Pen] = Add("M3 21L5 15 17 3 21 7 9 19Z M14 6L18 10", "Pen · Alt+Shift+P", 'P');
        buttons[Tool.Highlighter] = Add("M5 13L15 3 21 9 11 19Z M7 15L3 19 5 21 9 17 M12 21H21", "Highlighter · Alt+Shift+H", 'H');
        buttons[Tool.Eraser] = Add("M3 14L14 3 21 10 10 21H9Z M8 9L15 16 M9 21H21", "Eraser · Alt+Shift+E", 'E');
        var grid = new UniformGrid { Columns = 2, Margin = new(0, 6, 0, 6) };
        stack.Children.Add(grid);
        foreach (var c in Tools.Palette)
        {
            int index = colors.Count;
            var dot = new Border
            {
                Width = 21,
                Height = 21,
                Margin = new(1),
                CornerRadius = new(11),
                BorderThickness = new(2),
                Background = new SolidColorBrush(c),
                Cursor = Cursors.Hand,
                ToolTip = c.ToString()
            };
            dot.MouseLeftButtonDown += (_, _) => tools.ColorIndex = index;
            colors.Add(dot);
            grid.Children.Add(dot);
        }
        Range("Width", 1, 64);
        opacity = Range("Opacity", .05, 1);
        Add("M9 5L3 11 9 17 M4 11H14Q21 11 21 19", "Undo · Ctrl+Z", 'Z');
        Add("M15 5L21 11 15 17 M20 11H10Q3 11 3 19", "Redo · Ctrl+Y", 'Y');
        Add("M4 6H20 M9 3H15 M6 6L8 21H16L18 6 M12 10V17", "Clear · Alt+Shift+C", 'C');
        eye = Add("M2 12Q12 -2 22 12Q12 26 2 12Z M9 12A3 3 0 1 0 15 12A3 3 0 1 0 9 12", "Hide/show · Alt+Shift+V", 'V');
        Add("M6 6L18 18 M18 6L6 18", "Exit PenFlow", 'X');
        tools.PropertyChanged += (_, _) => Refresh();
        Refresh();
        Handle = new WindowInteropHelper(this).EnsureHandle();
        SetWindowLongW(Handle, -20, GetWindowLongW(Handle, -20) | 0x08000080);
        HwndSource.FromHwnd(Handle).AddHook((nint h, int m, nint w, nint l, ref bool handled) =>
        {
            if (m == 0x312) { handled = true; command((char)w); }
            if (m == 0x21) { handled = true; return 3; }
            return 0;
        });

        Border Add(string path, string tip, char key)
        {
            var b = MakeIcon(path, tip, () => command(key));
            stack.Children.Add(b);
            return b;
        }
    }

    public void Warn(string keys)
    {
        warning.Visibility = keys.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        warning.ToolTip = "Unavailable shortcuts: " + keys;
    }
    public void Home()
    {
        stack.LayoutTransform = new ScaleTransform(1, 1);
        UpdateLayout();
        var area = SystemParameters.WorkArea;
        double scale = Math.Min(1, (area.Height - 40) / Math.Max(1, stack.DesiredSize.Height));
        stack.LayoutTransform = new ScaleTransform(scale, scale);
        UpdateLayout();
        Left = area.Right - ActualWidth - 16;
        Top = area.Top + Math.Max(0, (area.Height - ActualHeight) / 2);
    }

    void Refresh()
    {
        foreach (var (tool, button) in buttons)
            button.Background = tools.Current == tool ? Accent : Brushes.Transparent;
        for (int i = 0; i < colors.Count; i++)
        {
            colors[i].BorderBrush = tools.ColorIndex == i ? Brushes.LightSkyBlue : Brushes.Transparent;
            colors[i].IsEnabled = tools.Last != Tool.Eraser;
        }
        eye.Background = tools.Hidden ? Accent : Brushes.Transparent;
        opacity.IsEnabled = tools.Last != Tool.Eraser;
    }

    Slider Range(string name, double min, double max)
    {
        stack.Children.Add(new TextBlock { Text = name, FontSize = 10, Foreground = Brushes.LightGray, Margin = new(3, 2, 0, 0) });
        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            Width = 54,
            ToolTip = name,
            IsMoveToPointEnabled = true,
            AutoToolTipPlacement = AutoToolTipPlacement.TopLeft,
            AutoToolTipPrecision = max == 1 ? 2 : 0
        };
        slider.SetBinding(RangeBase.ValueProperty, name);
        stack.Children.Add(slider);
        return slider;
    }

    static Border MakeIcon(string path, string tip, Action action)
    {
        var icon = new Path
        {
            Data = Geometry.Parse(path),
            Stroke = Brushes.White,
            StrokeThickness = 1.8,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Width = 24,
            Height = 24,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var b = new Border
        {
            Child = icon,
            Height = 37,
            CornerRadius = new(8),
            Cursor = Cursors.Hand,
            ToolTip = tip,
            Background = Brushes.Transparent
        };
        b.MouseLeftButtonDown += (_, e) => { e.Handled = true; action(); };
        b.MouseEnter += (_, _) => icon.Stroke = Brushes.LightSkyBlue;
        b.MouseLeave += (_, _) => icon.Stroke = Brushes.White;
        return b;
    }
}
