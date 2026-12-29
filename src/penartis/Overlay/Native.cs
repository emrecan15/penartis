using System.Runtime.InteropServices;

namespace penartis.Overlay;

internal static class Native
{
    [DllImport(User)] internal static extern short GetKeyState(int key);
    [DllImport(User)] internal static extern bool GetWindowRect(nint handle, out Bounds bounds);
    [DllImport(User)] internal static extern bool GetCursorPos(out XY point);
    [StructLayout(LayoutKind.Sequential)]
    internal struct MonitorInfo { public int Size; public Bounds Monitor, Work; public uint Flags; }
    [DllImport(User)] internal static extern nint MonitorFromPoint(XY point, uint flags);
    [DllImport(User)] internal static extern bool GetMonitorInfoW(nint monitor, ref MonitorInfo info);
    [DllImport(User)] internal static extern nint FindWindowW(nint cls, [MarshalAs(UnmanagedType.LPWStr)] string title);
    [DllImport(User)] internal static extern bool PostMessageW(nint window, int message, nint w, nint l);
    [DllImport(User)] internal static extern nint SetCursor(nint cursor);
    [DllImport(User)] internal static extern nint WindowFromPoint(XY point);
    const string User = "user32.dll";
    [StructLayout(LayoutKind.Sequential)]
    internal struct XY { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Bounds { public int Left, Top, Right, Bottom; }
    internal delegate bool MonitorCallback(nint monitor, nint dc, ref Bounds rect, nint data);
    [DllImport(User)] internal static extern bool EnumDisplayMonitors(nint dc, nint clip, MonitorCallback callback, nint data);
    [DllImport(User)] internal static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int w, int h, uint flags);
    [DllImport(User)] internal static extern int GetWindowLongW(nint hwnd, int index);
    [DllImport(User, SetLastError = true)] internal static extern int SetWindowLongW(nint hwnd, int index, int value);
    [DllImport(User)] internal static extern uint GetDpiForWindow(nint hwnd);
    [DllImport(User)] internal static extern bool RegisterHotKey(nint hwnd, int id, uint mods, uint key);
    [DllImport(User)] internal static extern bool UnregisterHotKey(nint hwnd, int id);
    [DllImport(User)] internal static extern nint SetCapture(nint hwnd);
    [DllImport(User)] internal static extern nint GetCapture();
    [DllImport(User)] internal static extern bool ReleaseCapture();
    [DllImport(User)] internal static extern nint GetMessageExtraInfo();
    [DllImport(User)] internal static extern uint GetMessageTime();
    [DllImport(User)] internal static extern bool ClientToScreen(nint hwnd, ref XY point);
    [StructLayout(LayoutKind.Sequential)]
    internal struct PenInfo
    {
        public uint Type, Id, Frame, Flags;
        public nint Source, Target;
        public XY Pixel, Himetric, Raw, RawHimetric;
        public uint Time, History;
        public int Data;
        public uint Keys;
        public ulong Counter;
        public uint Change, PenFlags, Mask, Pressure, Rotation;
        public int TiltX, TiltY;
    }
    [DllImport(User)] internal static extern bool GetPointerPenInfo(uint id, out PenInfo info);
    [DllImport(User)] internal static extern bool GetPointerPenInfoHistory(uint id, ref uint count, [Out] PenInfo[] info);
}
