using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Input;
using penartis.Ink;
using penartis.Input;
using penartis.Services;
using penartis.Rendering;
using penartis.ViewModels;
using static penartis.Views.Design;
using static penartis.Overlay.Native;

namespace penartis.Views;

internal sealed partial class Settings
{
    void Tablet()
    {
        var host = new CanvasHost { ClipToBounds = true };
        var preview = new Border { Background = B("Base"), Height = 110, Child = host, CornerRadius = new(9), ClipToBounds = true, ForceCursor = true };
        string[] modes = ["Arrow", "Cross", "Custom"];
        var cursorStatus = Txt("", 12, "Muted");
        bool available = cursors.Refresh(p);
        void UpdatePreview()
        {
            preview.Cursor = cursors.Resolve(p);
            if (preview.IsMouseOver) Mouse.UpdateCursor();
            cursorStatus.Text = available ? T("Custom cursor saved") :
                p.PenCursorMode == "Custom" || p.PenCursorFile != null
                    ? T("Cursor unavailable. Custom uses Crosshair.") : T("No custom cursor selected");
        }
        UpdatePreview();
        var selector = new Border();
        void SelectMode() => selector.Child = Pick(["Default", "Crosshair", "Custom"],
            Array.IndexOf(modes, p.PenCursorMode), i => { p.PenCursorMode = modes[i]; UpdatePreview(); });
        SelectMode();
        Group("Pen cursor", selector,
            Btn(T("Choose cursor (.ani / .cur)"), () =>
            {
                var dialog = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = T("Cursor files") + " (*.ani;*.cur)|*.ani;*.cur",
                    CheckFileExists = true
                };
                if (dialog.ShowDialog(this) != true) return;
                try
                {
                    cursors.Import(p, dialog.FileName);
                    available = true;
                    SelectMode();
                    UpdatePreview();
                }
                catch (Exception ex)
                {
                    Local.Log(ex.Message);
                    cursorStatus.Text = T("Cannot load cursor. Previous selection kept.");
                }
            }, null, true), cursorStatus);

        var pen = new Tools(p); pen.Select(Tool.Pen);
        var style = pen.Active;
        var graph = new Canvas { Width = 218, Height = 116, Background = Brushes.Transparent, Cursor = Cursors.Hand };
        var curve = new Polyline { Stroke = B("Focus"), StrokeThickness = 2.6, StrokeLineJoin = PenLineJoin.Round };
        var dot = new Ellipse { Width = 13, Height = 13, Stroke = B("Focus"), Fill = B("Panel"), StrokeThickness = 3 };
        for (int i = 0; i <= 4; i++)
        {
            graph.Children.Add(new Line { X1 = i * 54.5, X2 = i * 54.5, Y1 = 0, Y2 = 116, Stroke = B("Line") });
            graph.Children.Add(new Line { X1 = 0, X2 = 218, Y1 = i * 29, Y2 = i * 29, Stroke = B("Line") });
        }
        graph.Children.Add(new Line { X1 = 0, X2 = 218, Y1 = 116, Y2 = 0, Stroke = B("Muted"), StrokeDashArray = new DoubleCollection { 3, 4 } });
        graph.Children.Add(curve); graph.Children.Add(dot);
        var exponent = Txt("", 12, "Focus", true);
        var presets = Row();
        void Draw(double value)
        {
            style.Response = Math.Clamp(value, .1, 5);
            var power = style.Response.Value;
            curve.Points = new PointCollection(Enumerable.Range(0, 110).Select(i => new Point(2 * i, 116 * (1 - Ink.Style.Response(i / 109d, power)))));
            Canvas.SetLeft(dot, 102.5); Canvas.SetTop(dot, 116 * (1 - Ink.Style.Response(.5, power)) - 6.5);
            exponent.Text = $"γ  {power:0.00}";
            foreach (Button b in presets.Children) Selected(b, Math.Abs((double)b.Tag - power) < .001);
        }
        foreach (var (title, n) in new[] { ("Soft", .55), ("Normal", 1d), ("Hard", 2d) })
        {
            var button = Btn(T(title), () => Draw(n));
            button.Tag = n; presets.Children.Add(button);
        }
        Draw(style.Response ?? p.Curve);
        void Custom(Point point)
        {
            double x = Math.Clamp(point.X / 218, .04, .96), y = Math.Clamp(1 - point.Y / 116, .01, .99);
            Draw(Math.Log(y) / Math.Log(x));
        }
        graph.MouseLeftButtonDown += (_, e) => { graph.CaptureMouse(); Custom(e.GetPosition(graph)); };
        graph.MouseMove += (_, e) => { if (graph.IsMouseCaptured) Custom(e.GetPosition(graph)); };
        graph.MouseLeftButtonUp += (_, _) => graph.ReleaseMouseCapture();

        var board = new Workspace();
        var input = new PointerInput(board, pen);
        var pressure = Txt(T("No pen data"), 12, "Muted");
        var meter = new Border { Height = 4, CornerRadius = new(2), Background = B("Accent"), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
        input.Pressure += v =>
        {
            pressure.Text = v.HasValue ? $"{v:P0}" : T("No pen data");
            meter.Width = (v ?? 0) * preview.ActualWidth;
        };
        bool queued = false;
        void Render()
        {
            if (queued) return;
            queued = true;
            Dispatcher.InvokeAsync(() =>
            {
                queued = false;
                if (!host.IsLoaded) return;
                var origin = host.PointToScreen(new());
                host.SetViewport(origin.X, origin.Y, VisualTreeHelper.GetDpi(host).DpiScaleX);
                host.Update(board.Current);
            }, System.Windows.Threading.DispatcherPriority.Render);
        }
        board.Current.Changed += Render;
        bool down = false;
        HwndSource? source = null;
        nint Hook(nint h, int msg, nint w, nint l, ref bool handled)
        {
            if (msg is not (>= 0x200 and <= 0x203 or >= 0x245 and <= 0x247 or 0x215 or 0x24c or 0x1f)) return 0;
            if (!down)
            {
                if (msg is not (0x201 or 0x203 or 0x246) || !host.IsLoaded) return 0;
                var xy = new XY { X = (short)l, Y = (short)(l >> 16) };
                if (msg != 0x246) ClientToScreen(h, ref xy);
                var local = host.PointFromScreen(new(xy.X, xy.Y));
                if (!new Rect(host.RenderSize).Contains(local) || !preview.IsVisible ||
                    !new Rect(scroll.RenderSize).Contains(scroll.PointFromScreen(new(xy.X, xy.Y)))) return 0;
                down = true;
            }
            handled = input.Handle(h, msg, w, l);
            if (msg is 0x202 or 0x247 or 0x215 or 0x24c or 0x1f) down = false;
            return 0;
        }
        host.Loaded += (_, _) =>
        {
            source = PresentationSource.FromVisual(host) as HwndSource;
            source?.AddHook(Hook);
        };
        release = () =>
        {
            if (source != null && !source.IsDisposed) source.RemoveHook(Hook);
            input.Stop(true); host.Detach();
        };
        var clear = Btn(T("Clear"), () => { board.Current.Clear(); }, null, true);
        var left = Col(Pair(Txt(T("Pressure response"), 14, "Ink", true), exponent), Space(h: 17), graph, Space(h: 12), presets,
            Txt(T("Drag the curve to adjust."), 12, "Muted"));
        left.Width = 224; left.HorizontalAlignment = HorizontalAlignment.Left;
        var right = Col(Pair(Txt(T("Test pad"), 14, "Ink", true), clear), Space(h: 6), preview, Space(h: 8),
            new Border { Background = B("Line"), Child = meter }, Space(h: 9), Pair(Txt(T("Live pressure"), 12, "Muted"), pressure));
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(258) });
        grid.ColumnDefinitions.Add(new());
        Grid.SetColumn(right, 1); grid.Children.Add(left); grid.Children.Add(right);
        Group("", grid);
        var widths = Col();
        void Widths()
        {
            widths.Children.Clear();
            var max = Range("Maximum width", 1, 64, pen.Width, v => { pen.Width = v; style.Floor = Math.Min(style.Floor ?? p.Minimum, v); }, " px", .5);
            var min = Range("Minimum width", .1, pen.Width, Math.Min(pen.Width, style.Floor ?? p.Minimum), v => style.Floor = v, " px", .1);
            ((Slider)max.Children[1]).ValueChanged += (_, _) => ((Slider)min.Children[1]).Maximum = pen.Width;
            widths.Children.Add(min); widths.Children.Add(max);
        }
        Widths();
        Group("", Toggle("Pen pressure", style.Pressure, v => style.Pressure = v), widths,
            Range("Smoothing", 0, 100, (style.Smooth ?? p.Smoothing) * 100, v => style.Smooth = v / 100, "%"),
            Range("Jitter filter", 0, 3, p.Jitter, v => p.Jitter = v, " px", .1),
            Toggle("Hold to shape", style.Recognize, v => style.Recognize = v),
            Range("Hold duration", 200, 3000, p.HoldMs, v => p.HoldMs = (int)v, " ms", 50));
    }
}
