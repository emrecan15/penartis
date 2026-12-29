using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using penartis.Ink;
using penartis.Rendering;

namespace penartis.Services;

public static class Capture
{
    [DllImport("user32")] static extern nint GetDC(nint hwnd);
    [DllImport("user32")] static extern int ReleaseDC(nint hwnd, nint dc);
    [DllImport("gdi32")] static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32")] static extern nint CreateCompatibleBitmap(nint dc, int w, int h);
    [DllImport("gdi32")] static extern nint SelectObject(nint dc, nint obj);
    [DllImport("gdi32")] static extern bool DeleteObject(nint obj);
    [DllImport("gdi32")] static extern bool DeleteDC(nint dc);
    [DllImport("gdi32", SetLastError = true)] static extern bool BitBlt(nint dst, int x, int y, int w, int h, nint src, int left, int top, uint flags);
    [DllImport("dwmapi")] public static extern int DwmFlush();

    public static BitmapSource Desktop(Rect area)
    {
        int w = (int)area.Width, h = (int)area.Height;
        var screen = GetDC(0);
        var dc = CreateCompatibleDC(screen);
        var bitmap = CreateCompatibleBitmap(screen, w, h);
        var old = SelectObject(dc, bitmap);
        try
        {
            if (screen == 0 || dc == 0 || bitmap == 0 || old == 0 || !BitBlt(dc, 0, 0, w, h, screen, (int)area.Left, (int)area.Top, 0x40CC0020))
                throw new IOException("Windows could not capture this screen.");
            var source = Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            var result = new FormatConvertedBitmap(source, PixelFormats.Bgr32, null, 0);
            result.Freeze();
            return result;
        }
        finally
        {
            if (old != 0) SelectObject(dc, old);
            if (bitmap != 0) DeleteObject(bitmap);
            if (dc != 0) DeleteDC(dc);
            if (screen != 0) ReleaseDC(0, screen);
        }
    }

    public static BitmapSource Transparent(Document doc, Rect area)
    {
        var host = new CanvasHost { Clean = true };
        try
        {
            host.SetViewport(area.Left, area.Top, 1);
            host.Measure(area.Size);
            host.Arrange(new Rect(area.Size));
            host.Update(doc);
            var target = new RenderTargetBitmap((int)area.Width, (int)area.Height, 96, 96, PixelFormats.Pbgra32);
            target.Render(host);
            target.Freeze();
            return target;
        }
        finally { host.Detach(); }
    }

    public static void Save(BitmapSource source, string path)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }
}
