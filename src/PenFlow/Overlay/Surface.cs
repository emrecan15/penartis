using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using PenFlow.Input;
using PenFlow.Rendering;
using static PenFlow.Overlay.Native;

namespace PenFlow.Overlay;

internal sealed class Surface : Window
{
    static readonly Brush CaptureBrush = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
    readonly nint handle;
    readonly Bounds rect;
    public CanvasHost Host { get; } = new();

    public Surface(Bounds bounds, PointerInput input, Action reposition)
    {
        rect = bounds;
        Title = "PenFlow Surface";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        ShowInTaskbar = ShowActivated = Focusable = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        Background = Brushes.Transparent;
        Cursor = Cursors.Cross;
        Content = Host;
        Width = Height = 1;
        handle = new WindowInteropHelper(this).EnsureHandle();
        HwndSource.FromHwnd(handle).AddHook(
            (nint h, int msg, nint w, nint l, ref bool handled) =>
            {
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

    public void Place()
    {
        SetWindowPos(handle, -1, rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top, 0x10);
        Host.SetViewport(rect.Left, rect.Top, GetDpiForWindow(handle) / 96d);
    }

    public void Mode(bool drawing, bool hidden)
    {
        int flags = GetWindowLongW(handle, -20) | 0x08000080; // NOACTIVATE | TOOLWINDOW
        SetWindowLongW(handle, -20, drawing ? flags & ~0x20 : flags | 0x20);
        Background = drawing ? CaptureBrush : Brushes.Transparent;
        Host.Visibility = hidden ? Visibility.Hidden : Visibility.Visible;
    }
}
