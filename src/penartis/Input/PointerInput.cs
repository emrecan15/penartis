using penartis.Services;
using System.Windows;
using System.Windows.Threading;
using penartis.Ink;
using penartis.ViewModels;
using static penartis.Overlay.Native;

namespace penartis.Input;

internal sealed class PointerInput
{
    readonly Workspace workspace;
    readonly Tools tools;
    Document doc => workspace.Current;
    readonly Hold hold = new();
    readonly DispatcherTimer timer = new();
    public Point? Position { get; private set; }
    public event Action? Hover;
    public Func<bool>? DismissPanel { get; set; }
    public PointerInput(Workspace workspace, Tools tools)
    {
        this.workspace = workspace;
        this.tools = tools;
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            var remaining = hold.Remaining(Environment.TickCount64, tools.HoldMs);
            if (remaining > 0) { timer.Interval = TimeSpan.FromMilliseconds(remaining); timer.Start(); }
            else doc.Recognize();
        };
    }
    public event Action<double?>? Pressure;
    void Begin(Sample s)
    {
        Position = s.Position;
        doc.Begin(s, tools.Snapshot());
        Pressure?.Invoke(s.Pressure);
        if (tools.Current is Tool.Pen or Tool.Marker && tools.Active.Recognize)
        {
            hold.Reset(s.Position, Environment.TickCount64);
            timer.Interval = TimeSpan.FromMilliseconds(tools.HoldMs);
            timer.Start();
        }
    }
    void Move(Sample s)
    {
        Position = s.Position;
        Pressure?.Invoke(s.Pressure);
        if (timer.IsEnabled) hold.Observe(s.Position, Environment.TickCount64);
        doc.Move(s, tools.Current.IsShape() && (GetKeyState(16) & 0x8000) != 0);
        if (tools.Current == Tool.Spotlight) Hover?.Invoke();
    }
    void PointAt(Point p)
    {
        Position = p;
        if (tools.Current is Tool.Eraser or Tool.PointEraser or Tool.Spotlight) Hover?.Invoke();
    }
    PenInfo[] buffer = new PenInfo[32];
    nint owner;
    uint? pen;
    public void Stop(bool cancel = false)
    {
        timer.Stop();
        var old = owner;
        owner = 0;
        pen = null;
        if (old != 0 && GetCapture() == old) ReleaseCapture();
        doc.Finish(cancel);
    }

    public Timing Durations { get; } = new();
    long ticks;
    public long Messages { get; private set; }
    public double MeanMs => 1000d * ticks / System.Diagnostics.Stopwatch.Frequency / Math.Max(1, Messages);
    public bool Handle(nint hwnd, int msg, nint wp, nint lp)
    {
        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        bool handled = Process(hwnd, msg, wp, lp);
        var elapsed = System.Diagnostics.Stopwatch.GetTimestamp() - start;
        Durations.Record(elapsed);
        ticks += elapsed;
        Messages++;
        return handled;
    }

    void Interrupted() => Stop(tools.Current is Tool.Region or Tool.Lasso || tools.Current.IsShape());
    internal static bool Promoted(nint info) => ((uint)info & 0xffffff00) == 0xff515700;
    internal void History(ReadOnlySpan<PenInfo> samples, uint id)
    {
        // Win32 includes the latest packet first. Never append the same update twice.
        for (int i = samples.Length - 1; i >= 0; i--)
        {
            ref readonly var item = ref samples[i];
            if (item.Id != id) continue;
            if ((item.Flags & 0x8000) != 0) { Interrupted(); return; }
            if ((item.Flags & 4) != 0) Move(Read(item));
        }
    }

    bool Process(nint hwnd, int msg, nint wp, nint lp)
    {
        if (!tools.Drawing) return false;
        if (msg is 0x201 or 0x203 or 0x246 && DismissPanel?.Invoke() == true) return true;
        uint id = (uint)(wp & 0xffff);
        switch (msg)
        {
            case 0x215 when owner == hwnd && pen == null: // WM_CAPTURECHANGED
            case 0x24c when owner == hwnd && pen == id: // WM_POINTERCAPTURECHANGED
            case 0x1f when owner == hwnd:
                Interrupted();
                return false;
            case 0x245:
            case 0x246:
            case 0x247:
                if (!GetPointerPenInfo(id, out var info))
                {
                    if (pen == id) Interrupted();
                    return true;
                }
                PointAt(new(info.Pixel.X, info.Pixel.Y));
                if ((info.Flags & 0x8000) != 0 || (msg == 0x245 && (info.Flags & 4) == 0))
                {
                    if (pen == id) Interrupted();
                    return true;
                }
                // Windows implicitly captures a pen contact until up or capture change.
                if (msg == 0x246)
                {
                    Stop();
                    owner = hwnd;
                    pen = id;
                    Begin(Read(info));
                }
                else if (pen == id)
                {
                    uint count = info.History;
                    if (count > buffer.Length) Array.Resize(ref buffer, checked((int)count));
                    if (count > 1 && GetPointerPenInfoHistory(id, ref count, buffer))
                    {
                        History(buffer.AsSpan(0, Math.Min(buffer.Length, (int)count)), id);
                    }
                    else if (msg != 0x247) Move(Read(info));
                    if (msg == 0x247) Stop();
                }
                return true;
            case 0x200:
            case 0x201:
            case 0x202:
            case 0x203:
                if (Promoted(GetMessageExtraInfo()) || pen != null) return true;
                var xy = new XY { X = (short)lp, Y = (short)(lp >> 16) };
                ClientToScreen(hwnd, ref xy);
                var s = new Sample(new(xy.X, xy.Y), GetMessageTime(), 0, Device.Mouse, null);
                PointAt(s.Position);
                if (msg is 0x201 or 0x203)
                {
                    Stop();
                    SetCapture(hwnd);
                    owner = hwnd;
                    Begin(s);
                }
                else if (owner != 0)
                {
                    if (GetCapture() != owner || msg != 0x202 && (wp & 1) == 0) Interrupted();
                    else
                    {
                        Move(s);
                        if (msg == 0x202) Stop();
                    }
                }
                return true;
        }
        return false;
    }

    internal static Sample Read(in PenInfo p) => new(new(p.Pixel.X, p.Pixel.Y), p.Time, p.Id, Device.Pen,
        penartis.Ink.Style.Normalize((p.Mask & 1) != 0 ? p.Pressure : null));
}
