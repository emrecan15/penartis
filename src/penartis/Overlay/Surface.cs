using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using penartis.Input;
using penartis.Rendering;
using static penartis.Overlay.Native;

namespace penartis.Overlay;

internal sealed class Surface : Window
{
    static readonly Brush CaptureBrush = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
    readonly nint handle;
    readonly Bounds rect;
    nint activeCursor;
    public Rect Area => new(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
    public CanvasHost Host { get; } = new();

    public Surface(Bounds bounds, PointerInput input, Action reposition)
    {
        rect = bounds;
        Title = "Penartis Surface";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        ShowInTaskbar = ShowActivated = Focusable = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        Background = Brushes.Transparent;
        ForceCursor = true;
        Content = Host;
        Host.Viewport = Area;
        Closed += (_, _) => { activeCursor = 0; CompositionTarget.Rendering -= AfterComposition; Host.Detach(); };
        Width = Height = 1;
        handle = new WindowInteropHelper(this).EnsureHandle();
        HwndSource.FromHwnd(handle).AddHook(
            (nint h, int msg, nint w, nint l, ref bool handled) =>
            {
                // PointerInput consumes mouse moves before WPF can update Mouse.DirectlyOver.
                // Answer client WM_SETCURSOR and pen entry directly, even without activation.
                if (activeCursor != 0)
                {
                    if (msg == 0x20 && w == h && (short)l == 1)
                    {
                        SetCursor(activeCursor);
                        handled = true;
                        return 1;
                    }
                    if (msg is 0x249 or 0x246) SetCursor(activeCursor);
                }
                if (msg == 0x21) { handled = true; return 3; }
                if (msg == 0x2e0) reposition();
                if (msg is >= 0x200 and <= 0x203 or >= 0x245 and <= 0x247 or 0x215 or 0x24c or 0x1f)
                    handled = input.Handle(h, msg, w, l);
                return 0;
            });
        Mode(false, false);
        Show();
        Place();
    }

    public void SetDrawingCursor(Cursor? cursor, nint native)
    {
        if (activeCursor == native && Cursor == cursor) return;
        bool entering = activeCursor == 0;
        activeCursor = native;
        Cursor = cursor;
        if (native == 0) ReevaluateHitTest();
        else if (!entering) RefreshCursor();
        else if (GetCursorPos(out var point) && Contains(point))
        {
            if (UnderPointer()) ReevaluateHitTest();
            else Dispatcher.InvokeAsync(AfterLayout, System.Windows.Threading.DispatcherPriority.Input);
        }
    }

    void AfterLayout()
    {
        if (activeCursor == 0) return;
        if (UnderPointer()) ReevaluateHitTest();
        else
        {
            CompositionTarget.Rendering -= AfterComposition;
            CompositionTarget.Rendering += AfterComposition;
        }
    }

    async void AfterComposition(object? sender, EventArgs e)
    {
        CompositionTarget.Rendering -= AfterComposition;
        await Task.Run(Services.Capture.DwmFlush);
        if (activeCursor != 0) ReevaluateHitTest();
    }

    // SetCursor alone only changes our input queue. Ask Windows to reassess
    // cursor ownership without moving, raising or activating the overlay.
    void ReevaluateHitTest() => SetWindowPos(handle, 0, 0, 0, 0, 0, 0x37);

    bool Contains(XY point) => point.X >= rect.Left && point.X < rect.Right &&
        point.Y >= rect.Top && point.Y < rect.Bottom;

    public bool UnderPointer() => GetCursorPos(out var point) && Contains(point) && WindowFromPoint(point) == handle;

    public void RefreshCursor()
    {
        if (activeCursor != 0 && GetCapture() == 0 && UnderPointer()) SetCursor(activeCursor);
    }

    public void Place()
    {
        SetWindowPos(handle, -1, rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top, 0x10);
        Host.SetViewport(rect.Left, rect.Top, GetDpiForWindow(handle) / 96d);
    }

    public void Mode(bool drawing, bool hidden, Ink.Board board = Ink.Board.Desktop)
    {
        int flags = GetWindowLongW(handle, -20) | 0x08000080; // NOACTIVATE | TOOLWINDOW
        SetWindowLongW(handle, -20, drawing ? flags & ~0x20 : flags | 0x20);
        Background = !hidden && board != Ink.Board.Desktop ? board == Ink.Board.White ? Brushes.White : Brushes.Black : drawing ? CaptureBrush : Brushes.Transparent;
        Host.Visibility = hidden ? Visibility.Hidden : Visibility.Visible;
    }
}
