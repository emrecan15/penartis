using PenFlow.Ink;
using PenFlow.ViewModels;
using static PenFlow.Overlay.Native;

namespace PenFlow.Input;

internal sealed class PointerInput(Document doc, Tools tools)
{
    PenInfo[] buffer = new PenInfo[32];
    nint owner;
    uint? pen;
    public void Stop()
    {
        var old = owner;
        owner = 0;
        pen = null;
        if (old != 0 && GetCapture() == old) ReleaseCapture();
        doc.Finish();
    }

    long ticks;
    public long Messages { get; private set; }
    public double MeanMs => 1000d * ticks / System.Diagnostics.Stopwatch.Frequency / Math.Max(1, Messages);
    public bool Handle(nint hwnd, int msg, nint wp, nint lp)
    {
        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        bool handled = Process(hwnd, msg, wp, lp);
        ticks += System.Diagnostics.Stopwatch.GetTimestamp() - start;
        Messages++;
        return handled;
    }

    bool Process(nint hwnd, int msg, nint wp, nint lp)
    {
        if (!tools.Drawing) return false;
        uint id = (uint)(wp & 0xffff);
        switch (msg)
        {
            case 0x215 when owner == hwnd && pen == null: // WM_CAPTURECHANGED
            case 0x24c when owner == hwnd && pen == id: // WM_POINTERCAPTURECHANGED
            case 0x1f when owner == hwnd:
                Stop();
                return false;
            case 0x245:
            case 0x246:
            case 0x247:
                if (!GetPointerPenInfo(id, out var info))
                {
                    if (pen == id) Stop();
                    return true;
                }
                if ((info.Flags & 0x8000) != 0 || (msg == 0x245 && (info.Flags & 4) == 0))
                {
                    if (pen == id) Stop();
                    return true;
                }
                // Windows implicitly captures a pen contact until up or capture change.
                if (msg == 0x246)
                {
                    Stop();
                    owner = hwnd;
                    pen = id;
                    doc.Begin(Read(info), tools.Snapshot());
                }
                else if (pen == id)
                {
                    uint count = info.History;
                    if (count > buffer.Length) Array.Resize(ref buffer, checked((int)count));
                    if (count > 1 && GetPointerPenInfoHistory(id, ref count, buffer))
                    {
                        for (int i = (int)count - 1; i >= 0; i--)
                            if ((buffer[i].Flags & 4) != 0) doc.Move(Read(buffer[i]));
                    }
                    else if (msg != 0x247) doc.Move(Read(info));
                    if (msg == 0x247) Stop();
                }
                return true;
            case 0x200:
            case 0x201:
            case 0x202:
            case 0x203:
                if (((uint)GetMessageExtraInfo() & 0xffffff00) == 0xff515700 || pen != null) return true;
                var xy = new XY { X = (short)lp, Y = (short)(lp >> 16) };
                ClientToScreen(hwnd, ref xy);
                var s = new Sample(new(xy.X, xy.Y), GetMessageTime(), 0, Device.Mouse, null);
                if (msg is 0x201 or 0x203)
                {
                    Stop();
                    SetCapture(hwnd);
                    owner = hwnd;
                    doc.Begin(s, tools.Snapshot());
                }
                else if (owner != 0)
                {
                    if (msg == 0x202 || (wp & 1) == 0 || GetCapture() != owner) Stop();
                    else doc.Move(s);
                }
                return true;
        }
        return false;
    }

    static Sample Read(PenInfo p) => new(new(p.Pixel.X, p.Pixel.Y), p.Time, p.Id, Device.Pen,
        PenFlow.Ink.Style.Normalize((p.Mask & 1) != 0 ? p.Pressure : null));
}
