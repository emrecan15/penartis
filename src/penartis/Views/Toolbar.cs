using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Media;
using penartis.Ink;
using penartis.ViewModels;
using penartis.Services;
using static penartis.Overlay.Native;
using static penartis.Views.Design;
using static penartis.Services.Shortcuts;

namespace penartis.Views;

internal sealed partial class Toolbar : Window
{
    readonly Tools tools;
    readonly Action<char> command;
    readonly Preferences p;
    readonly StackPanel strip = new();
    readonly Popup popup = new() { AllowsTransparency = true, StaysOpen = false };
    readonly Dictionary<Button, Func<bool>> flags = [];
    readonly Dictionary<Button, Func<string>> hints = [];
    readonly TextBlock warning = Txt("!", 14, "Focus", true);
    Border? swatch;
    bool moving;
    double workHeight = SystemParameters.WorkArea.Height;
    string? painted;
    Tool? shown;
    bool hidden, ghost;
    Board previousBoard;
    public Board Board { get; set; }
    public bool CopyOnly { get; private set; }
    public nint Handle { get; }
    public Shortcuts Keys { get; }
    public event Action? PopupClosed;
    public Func<Cursor?>? OutsideCursor { get; set; }
    UIElement? popupRoot;
    void QueryOutside(object sender, QueryCursorEventArgs e)
    {
        // StaysOpen=false gives the popup mouse capture even outside its bounds.
        if (OutsideCursor?.Invoke() is { } cursor) { e.Cursor = cursor; e.Handled = true; }
    }
    public bool IsOpen => popup.IsOpen;
    public long Dismissed { get; private set; }
    public Toolbar(Tools state, Action<char> action)
    {
        tools = state; p = tools.Options; command = action;
        WindowStyleFor(this);
        Title = Distribution.ToolbarTitle; WindowStyle = WindowStyle.None; AllowsTransparency = true;
        Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
        ShowActivated = false; SizeToContent = SizeToContent.WidthAndHeight;
        Width = 55; Height = 55; SizeToContent = SizeToContent.Manual;
        Handle = new WindowInteropHelper(this).EnsureHandle();
        Keys = new(p, Handle);
        SetWindowLongW(Handle, -20, GetWindowLongW(Handle, -20) | 0x08000080);
        HwndSource.FromHwnd(Handle).AddHook((nint h, int m, nint w, nint l, ref bool handled) =>
        {
            if (m == 0x312) { handled = true; command((char)w); }
            if (m == 0x8051) { handled = true; command('U'); }
            if (m == 0x21) { handled = true; return 3; }
            return 0;
        });
        tools.PropertyChanged += (_, _) => Refresh();
        popup.Opened += (_, _) =>
        {
            popupRoot = PresentationSource.FromVisual(popup.Child)?.RootVisual as UIElement;
            popupRoot?.AddHandler(Mouse.QueryCursorEvent, new QueryCursorEventHandler(QueryOutside), true);
        };
        popup.Closed += (_, _) =>
        {
            popupRoot?.RemoveHandler(Mouse.QueryCursorEvent, new QueryCursorEventHandler(QueryOutside));
            popupRoot = null;
            Dismissed = Environment.TickCount64;
            popup.Child = null;
            popup.PlacementTarget = null;
            PopupClosed?.Invoke();
        };
        DpiChanged += (_, _) => Dispatcher.InvokeAsync(() => { if (!moving && IsVisible) Fit(false); });
        Rebuild();
    }
    string Hint(string title, char id)
    {
        var chord = Keys.Get(id);
        return T(title) + (chord.Key == 0 ? "" : "   " + chord);
    }
    void Drag()
    {
        Dismiss();
        moving = true;
        try { DragMove(); } finally { moving = false; Fit(true); }
    }
    public void Rebuild()
    {
        shown = null; painted = null; Dismiss(); if (strip.Parent is Border previous) previous.Child = null; strip.Children.Clear(); flags.Clear(); hints.Clear(); swatch = null;
        strip.Orientation = p.Horizontal ? Orientation.Horizontal : Orientation.Vertical;
        int size = p.Compact ? 34 : 39;
        var shell = Card(strip, 5, 15);
        var shadow = new Border { CornerRadius = new(16), Background = new SolidColorBrush(Color.FromArgb(42, 0, 0, 0)), Padding = new(1, 1, 1, 3), Child = shell };
        Content = shadow;
        var grip = new Border
        {
            Background = Brushes.Transparent,
            Cursor = Cursors.SizeAll,
            ToolTip = T("Drag toolbar"),
            Child = Icon("Grip", 19, "Muted"),
            Height = p.Horizontal ? size : 22,
            Width = p.Horizontal ? 22 : size
        };
        if (!p.Horizontal) grip.Child.RenderTransform = new RotateTransform(90, 9.5, 9.5);
        grip.MouseLeftButtonDown += (_, e) => { e.Handled = true; Drag(); };
        strip.Children.Add(grip);
        Button Add(string icon, string label, Action<Button> run, Func<bool>? selected = null, char id = '\0')
        {
            Button? b = null;
            b = IconButton(icon, () => run(b!), T(label), size);
            b.Focusable = false;
            hints[b] = () => Hint(label, id);
            if (selected != null) flags[b] = selected;
            strip.Children.Add(b); return b;
        }
        void Divide() => strip.Children.Add(new Border { Background = B("Line"), Width = p.Horizontal ? 1 : size - 12, Height = p.Horizontal ? size - 12 : 1, Margin = new(p.Horizontal ? 4 : 0, p.Horizontal ? 0 : 4, p.Horizontal ? 4 : 0, p.Horizontal ? 0 : 4) });
        void ToolButton(Tool tool, char id, string title)
        {
            var b = Add(tool.ToString(), title, anchor =>
            {
                if (tools.Current == tool) Quick(anchor);
                else command(id);
            }, () => tools.Current == tool, id);
            b.MouseRightButtonUp += (_, e) => { e.Handled = true; command(id); Quick(b); };
        }
        void Collapse() { p.Collapsed = !p.Collapsed; Rebuild(); Fit(false); }
        if (p.Collapsed)
        {
            var open = Add("Pen", "Expand toolbar", _ => Collapse(), () => true);
            open.MouseRightButtonUp += (_, _) => command('M');
        }
        else
        {
            Add("Collapse", "Collapse", _ => Collapse());
            strip.Children.Add(warning);
            Add("Mouse", "Mouse mode", _ => command('M'), () => !tools.Drawing, 'M');
            Divide();
            ToolButton(Tool.Pen, 'P', "Pen");
            if (!p.Compact) ToolButton(Tool.Marker, Code(Tool.Marker), "Marker");
            ToolButton(Tool.Highlighter, 'H', "Highlighter");
            var erasers = Add("Eraser", "Erasers", b =>
            {
                if (tools.Current is Tool.Eraser or Tool.PointEraser) Quick(b);
                else command(p.Eraser == Tool.Eraser ? 'E' : Code(Tool.PointEraser));
            }, () => tools.Current is Tool.Eraser or Tool.PointEraser, 'E');
            erasers.MouseRightButtonUp += (_, e) => { e.Handled = true; command(p.Eraser == Tool.Eraser ? 'E' : Code(Tool.PointEraser)); Quick(erasers); };
            Add("Lasso", "Lasso", b => { if (tools.Current == Tool.Lasso) SelectionMenu(b); else command(Code(Tool.Lasso)); }, () => tools.Current == Tool.Lasso, Code(Tool.Lasso));
            Add("Shape", "Shapes", ShapeMenu, () => tools.Current.IsShape());
            if (!p.Compact) ToolButton(Tool.Text, Code(Tool.Text), "Text");
            var color = Add("Pen", "Tool settings", Quick);
            swatch = Dot(tools.Hex, 23);
            color.Content = new Border { Child = swatch, Padding = new(2), BorderBrush = B("Line"), BorderThickness = new(1), CornerRadius = new(18) };
            Divide();
            Add("Undo", "Undo", _ => command('Z'), null, 'Z');
            Add("Redo", "Redo", _ => command('Y'), null, 'Y');
            if (!p.Compact) Add("Clear", "Clear", _ => command('C'), null, 'C');
            Divide();
            Add("Laser", "Presentation", Presentation, () => tools.Current is Tool.Laser or Tool.Fade or Tool.Spotlight || tools.Ghosted);
            Add("Board", "Boards", Boards, () => Board != Board.Desktop);
            Add("Capture", "Capture", Screens);
            Add("More", "More", More, () => p.Compact && tools.Current is Tool.Marker or Tool.Text);
            Add("Settings", "Settings", _ => command('S'), null, 'S');
        }
        if (p.LeftHand && p.Horizontal)
        {
            var reversed = strip.Children.Cast<UIElement>().Reverse().ToList();
            strip.Children.Clear(); foreach (var item in reversed) strip.Children.Add(item);
        }
        Refresh();
        if (IsVisible) Fit(false);
    }
    public void RefreshHints() { shown = null; Refresh(); }
    public void Refresh()
    {
        string hex = tools.Hex;
        if (swatch != null && painted != hex) { swatch.Background = BrushOf(hex); painted = hex; }
        if (shown == tools.Current && hidden == tools.Hidden && previousBoard == Board && ghost == tools.Ghosted) return;
        shown = tools.Current; hidden = tools.Hidden; previousBoard = Board; ghost = tools.Ghosted;
        foreach (var (b, active) in flags) Selected(b, active());
        foreach (var (b, hint) in hints) b.ToolTip = hint();

    }
    public void Warn(string keys)
    {
        var old = warning.Visibility;
        warning.Visibility = keys.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        warning.HorizontalAlignment = HorizontalAlignment.Center;
        warning.ToolTip = T("Unavailable shortcuts") + " · " + keys + (Keys.Emergency ? " · " + T("Escape returns to Mouse mode") : "");
        if (old != warning.Visibility && IsVisible) Fit(false);
    }
    public void Recover()
    {
        p.Collapsed = false; Rebuild(); Show(); Fit(false);
        SetWindowPos(Handle, -1, 0, 0, 0, 0, 0x13);
    }
    public void Home()
    {
        if (p.Restore && p.X.HasValue && p.Y.HasValue)
            SetWindowPos(Handle, -1, p.X.Value, p.Y.Value, 0, 0, 0x11);
        else
        {
            Left = SystemParameters.WorkArea.Left + 30; Top = SystemParameters.WorkArea.Top + 30;
        }
        Fit(false, !p.Restore || !p.X.HasValue);
    }
    void Fit(bool save, bool home = false)
    {
        if (moving || !IsVisible) return;
        GetWindowRect(Handle, out var rect);
        var info = new MonitorInfo { Size = System.Runtime.InteropServices.Marshal.SizeOf<MonitorInfo>() };
        var monitor = MonitorFromPoint(new XY { X = (rect.Left + rect.Right) / 2, Y = (rect.Top + rect.Bottom) / 2 }, 2);
        if (!GetMonitorInfoW(monitor, ref info)) return;
        var r = info.Work;
        var work = new Rect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
        double dpi = GetDpiForWindow(Handle) / 96d;
        workHeight = work.Height / dpi;
        var root = (FrameworkElement)Content;
        root.LayoutTransform = Transform.Identity;
        root.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double scale = Math.Min(p.Scale, Math.Min((work.Height - 10) / root.DesiredSize.Height, (work.Width - 10) / root.DesiredSize.Width) / dpi);
        var natural = root.DesiredSize;
        Width = Math.Ceiling(natural.Width * scale);
        Height = Math.Ceiling(natural.Height * scale);
        root.LayoutTransform = new ScaleTransform(scale, scale);
        UpdateLayout();
        var size = new Size(ActualWidth * dpi, ActualHeight * dpi);
        var target = new Point(rect.Left, rect.Top);
        if (home) target = p.Horizontal ? new(work.Left + (work.Width - size.Width) / 2, work.Top + 22) :
            new(p.LeftHand ? work.Left + 18 : work.Right - size.Width - 18, work.Top + (work.Height - size.Height) / 2);
        var pos = Preferences.Place(work, size, target, p.Snap && save);
        SetWindowPos(Handle, -1, (int)pos.X, (int)pos.Y, 0, 0, 0x11);
        if (save || home) { p.X = (int)pos.X; p.Y = (int)pos.Y; }
    }
    public void Dismiss() { popup.IsOpen = false; }
    void ShowPanel(Button anchor, string name, StackPanel content, int width = 234)
    {
        var close = IconButton("Close", Dismiss, T("Close"), 30);
        var title = Pair(Txt(T(name), 16, "Ink", true), close);
        var scroll = new ScrollViewer
        {
            Content = content,
            MaxHeight = Math.Max(100, workHeight - 114),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        var panel = Card(Col(title, Space(h: 9), scroll), 14, 15);
        panel.Width = width + 30;
        popup.PlacementTarget = anchor;
        // Open towards the larger free side so the popup cannot cover the strip
        // when WPF flips it at an edge.
        GetWindowRect(Handle, out var box);
        var monitor = MonitorFromPoint(new XY { X = (box.Left + box.Right) / 2, Y = (box.Top + box.Bottom) / 2 }, 2);
        var info = new MonitorInfo { Size = System.Runtime.InteropServices.Marshal.SizeOf<MonitorInfo>() };
        bool right = p.LeftHand, below = true;
        if (GetMonitorInfoW(monitor, ref info))
        {
            right = info.Work.Right - box.Right > box.Left - info.Work.Left;
            below = info.Work.Bottom - box.Bottom > box.Top - info.Work.Top;
        }
        popup.Placement = p.Horizontal ? (below ? PlacementMode.Bottom : PlacementMode.Top) : (right ? PlacementMode.Right : PlacementMode.Left);
        popup.HorizontalOffset = p.Horizontal ? 0 : right ? 16 : -16;
        popup.VerticalOffset = p.Horizontal ? below ? 17 : -17 : 0;
        popup.Child = panel;
        popup.IsOpen = true; Appear(panel);
    }
    Button Entry(string name, char id, Action? action = null, bool selected = false, string? icon = null)
    {
        var chord = Keys.Get(id);
        var button = Btn(Pair(Row(Icon(icon ?? name, 17), Space(10), Txt(T(name))), Txt(chord.Key == 0 ? "" : chord.ToString(), 11, "Muted")),
            () => { Dismiss(); if (action != null) action(); else command(id); });
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch; button.MinHeight = 38; button.Padding = new(9, 5, 9, 5);
        Selected(button, selected); return button;
    }
    void ShapeMenu(Button b)
    {
        var list = Col();
        foreach (var t in Enum.GetValues<Tool>().Where(Shapes.IsShape)) list.Children.Add(Entry(t.ToString(), Code(t), null, tools.Current == t));
        ShowPanel(b, "Shapes", list);
    }
    void Boards(Button b) => ShowPanel(b, "Boards", Col(Entry("Desktop", '0', null, Board == Board.Desktop), Entry("Whiteboard", '1', null, Board == Board.White),
        Entry("Blackboard", '2', null, Board == Board.Black), Entry("Show or hide ink", 'V', null, tools.Hidden)));
    void Presentation(Button b) => ShowPanel(b, "Presentation", Col(Entry("Laser", Code(Tool.Laser), null, tools.Current == Tool.Laser),
        Entry("Fading ink", Code(Tool.Fade), null, tools.Current == Tool.Fade, "Fade"), Entry("Spotlight", Code(Tool.Spotlight), null, tools.Current == Tool.Spotlight),
        Entry("Ghost mode", 'G', null, tools.Ghosted)));
    void SelectionMenu(Button b) => ShowPanel(b, "Lasso", Col(Entry("Duplicate", '+'), Entry("Delete", '-')));
    void Screens(Button b) => ShowPanel(b, "Capture", Col(Entry("All screens", 'F'), Entry("Current monitor", 'I', icon: "Board"),
        Entry("Region", 'R'), Entry("Transparent PNG", 'A'), Toggle("Copy instead of saving", CopyOnly, v => CopyOnly = v)));
    void More(Button b)
    {
        var items = Col();
        if (p.Compact) { items.Children.Add(Entry("Marker", Code(Tool.Marker))); items.Children.Add(Entry("Text", Code(Tool.Text))); items.Children.Add(Entry("Clear", 'C')); }
        items.Children.Add(Entry("Presets", 'Q'));
        items.Children.Add(Entry("Rotate", '\0', () => { p.Horizontal = !p.Horizontal; Rebuild(); }));
        items.Children.Add(Entry("Show or hide toolbar", 'B', icon: "Show or hide ink"));
        if (p.MinimizeToTray) items.Children.Add(Entry("Minimize", '\0', Close, icon: "Collapse"));
        items.Children.Add(Entry("Exit", 'X'));
        ShowPanel(b, "More", items);
    }
}
