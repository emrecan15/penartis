using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using penflow.Ink;
using penflow.ViewModels;
using static penflow.Overlay.Native;
using Path = System.Windows.Shapes.Path;

namespace penflow.Views;

internal sealed class Toolbar : Window
{
    readonly StackPanel stack = new();
    readonly Dictionary<Tool, Border> buttons = [];
    readonly List<Border> colors = [];
    readonly Tools tools;
    readonly Border eye;
    readonly Slider opacity, width;
    bool updating;
    readonly TextBlock active = new() { FontSize = 10, Foreground = Brushes.LightSkyBlue, HorizontalAlignment = HorizontalAlignment.Center };
    public Board Board { get; set; }
    public bool CopyOnly { get; private set; }
    public static char Code(Tool t) => (char)(256 + (int)t);
    readonly TextBlock warning = new() { Text = "!", Foreground = Brushes.Gold, HorizontalAlignment = HorizontalAlignment.Center };
    static readonly Brush Accent = new SolidColorBrush(Color.FromRgb(57, 99, 205));
    public nint Handle { get; }
    public Toolbar(Tools state, Action<char> command)
    {
        tools = state;
        Title = "penflow";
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
        stack.Children.Add(active);
        void Group(string icon, string tip, Action<ContextMenu> fill)
        {
            Border? button = null;
            button = MakeIcon(icon, tip, () =>
            {
                var menu = new ContextMenu { PlacementTarget = button, Placement = PlacementMode.Left, MinWidth = 196 };
                fill(menu);
                menu.IsOpen = true;
            });
            stack.Children.Add(button);
        }
        void Item(ContextMenu menu, string title, char id, bool check = false)
        {
            var item = new MenuItem { Header = title, IsChecked = check };
            item.Click += (_, _) => command(id);
            menu.Items.Add(item);
        }
        void Choice(ContextMenu menu, Tool tool, string? name = null) => Item(menu, name ?? tool.ToString(), Code(tool), tool == tools.Current);
        Group("M4 4H20V19H4Z M4 12H20 M12 4V19", "Drawing tools and selection", menu =>
        {
            Choice(menu, Tool.Marker);
            Choice(menu, Tool.PointEraser, "Point eraser");
            Choice(menu, Tool.Eraser, "Stroke eraser   Alt+Shift+E");
            Choice(menu, Tool.Text, "Text · insert or edit");
            menu.Items.Add(new Separator());
            Choice(menu, Tool.Lasso, "Lasso · move or resize");
            Item(menu, "Duplicate selection   Ctrl+D", '+');
            Item(menu, "Delete selection   Del", '-');
        });
        Group("M2 20L12 3 22 20Z M8 15H16", "Shapes · Shift to constrain", menu =>
        {
            foreach (var t in new[] { Tool.Line, Tool.Arrow, Tool.Rectangle, Tool.Ellipse, Tool.Circle, Tool.Triangle }) Choice(menu, t);
        });
        Group("M3 4H21V16H3Z M12 16V21 M8 21H16", "Boards and presentation", menu =>
        {
            Item(menu, "Desktop", '0', Board == Board.Desktop);
            Item(menu, "Whiteboard", '1', Board == Board.White);
            Item(menu, "Blackboard", '2', Board == Board.Black);
            menu.Items.Add(new Separator());
            Item(menu, "Ghost mode   Alt+Shift+G", 'G', tools.Ghosted);
            Choice(menu, Tool.Spotlight, "Spotlight · size and darkness");
            Choice(menu, Tool.Laser, "Laser pointer");
            Choice(menu, Tool.Fade, "Fading ink");
            if (tools.Last is Tool.Fade or Tool.Laser)
            {
                var duration = new MenuItem { Header = "Lifetime" };
                foreach (int ms in new[] { 250, 550, 1000, 3000, 5000, 10000, 30000 })
                {
                    var option = new MenuItem { Header = $"{ms / 1000d:g} s", IsChecked = tools.Lifetime == ms };
                    option.Click += (_, _) => tools.Lifetime = ms;
                    duration.Items.Add(option);
                }
                menu.Items.Add(duration);
            }
        });
        Group("M3 7H8L10 4H14L16 7H21V20H3Z M8 13A4 4 0 1 0 16 13A4 4 0 1 0 8 13", "Capture or export", menu =>
        {
            var copy = new MenuItem { Header = "Copy instead of saving", IsCheckable = true, IsChecked = CopyOnly, StaysOpenOnClick = true };
            copy.Click += (_, _) => CopyOnly = copy.IsChecked;
            menu.Items.Add(copy);
            menu.Items.Add(new Separator());
            Item(menu, "All screens", 'F');
            Item(menu, "Toolbar monitor", 'I');
            Item(menu, "Drag a region", 'R');
            Item(menu, "Ink only · transparent PNG", 'A');
        });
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
        width = Range("Width", 1, 64);
        opacity = Range("Opacity", .05, 1);
        Add("M9 5L3 11 9 17 M4 11H14Q21 11 21 19", "Undo · Ctrl+Z", 'Z');
        Add("M15 5L21 11 15 17 M20 11H10Q3 11 3 19", "Redo · Ctrl+Y", 'Y');
        Add("M4 6H20 M9 3H15 M6 6L8 21H16L18 6 M12 10V17", "Clear · Alt+Shift+C", 'C');
        eye = Add("M2 12Q12 -2 22 12Q12 26 2 12Z M9 12A3 3 0 1 0 15 12A3 3 0 1 0 9 12", "Hide/show · Alt+Shift+V", 'V');
        Add("M6 6L18 18 M18 6L6 18", "Exit penflow", 'X');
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
        updating = true;
        active.Text = tools.Ghosted ? "Ghost" : tools.Current switch { Tool.PointEraser => "Point", Tool.Highlighter => "Highlight", Tool.Rectangle => "Rect", _ => tools.Current.ToString() };
        width.Minimum = tools.Minimum;
        width.Maximum = tools.Maximum;
        width.Value = tools.Width;
        opacity.Value = tools.Opacity;
        bool erase = tools.Last is Tool.PointEraser or Tool.Eraser;
        foreach (var (tool, button) in buttons)
            button.Background = tools.Current == tool ? Accent : Brushes.Transparent;
        for (int i = 0; i < colors.Count; i++)
        {
            colors[i].BorderBrush = tools.ColorIndex == i ? Brushes.LightSkyBlue : Brushes.Transparent;
            colors[i].IsEnabled = !erase;
        }
        eye.Background = tools.Hidden ? Accent : Brushes.Transparent;
        opacity.IsEnabled = !erase;
        updating = false;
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
        slider.ValueChanged += (_, _) =>
        {
            if (updating) return;
            if (name == "Width") tools.Width = slider.Value; else tools.Opacity = slider.Value;
        };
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
            Height = 33,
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
