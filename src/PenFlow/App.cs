using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using PenFlow.Ink;
using PenFlow.Input;
using PenFlow.Overlay;
using PenFlow.Services;
using PenFlow.ViewModels;
using PenFlow.Views;
using static PenFlow.Overlay.Native;

namespace PenFlow;

internal sealed class App : Application
{
    readonly Document doc = new();
    readonly Preferences preferences = Local.Load();
    readonly List<Surface> surfaces = [];
    readonly HashSet<char> registered = [];
    readonly Tools tools;
    readonly PointerInput input;
    readonly Toolbar bar;
    bool queued, placing, closing;
    long prepTicks, batches;

    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, @"Local\PenFlow.Desktop", out bool first);
        if (!first) return;
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Local.Log(e.ExceptionObject);
        AppContext.SetSwitch("Switch.System.Windows.Input.Stylus.DisableStylusAndTouchSupport", true);
        try { new App().Run(); }
        catch (Exception ex) { Local.Log(ex); Environment.ExitCode = 1; }
    }

    App()
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        tools = new(preferences);
        input = new(doc, tools);
        bar = new(tools, Command);
        MainWindow = bar;
        bar.Closed += (_, _) => Shutdown();
        doc.Changed += Schedule;
        Startup += (_, _) =>
        {
            bar.Show();
            Displays();
            SystemEvents.DisplaySettingsChanged += DisplayChanged;
            Local.Log($"WPF tier {RenderCapability.Tier >> 16}, layered windows, render mode {RenderOptions.ProcessRenderMode}");
        };
    }

    void DisplayChanged(object? sender, EventArgs args) => Dispatcher.InvokeAsync(Displays);
    void Displays()
    {
        if (closing) return;
        input.Stop();
        tools.Select(Tool.Mouse);
        foreach (var s in surfaces) s.Close();
        surfaces.Clear();
        EnumDisplayMonitors(0, 0, (nint monitor, nint dc, ref Bounds bounds, nint data) =>
        {
            surfaces.Add(new(bounds, input, Reposition));
            return true;
        }, 0);
        Sync();
        bar.Home();
        RaiseBar();
        Schedule();
    }

    void Reposition()
    {
        if (placing) return;
        placing = true;
        Dispatcher.InvokeAsync(() =>
        {
            if (closing) return;
            foreach (var s in surfaces) s.Place();
            RaiseBar();
            placing = false;
        });
    }

    void RaiseBar() => SetWindowPos(bar.Handle, -1, 0, 0, 0, 0, 0x13);

    void Schedule()
    {
        if (queued) return;
        queued = true;
        Dispatcher.InvokeAsync(() =>
        {
            queued = false;
            var start = Stopwatch.GetTimestamp();
            foreach (var s in surfaces) s.Host.Update(doc);
            prepTicks += Stopwatch.GetTimestamp() - start;
            batches++;
        }, System.Windows.Threading.DispatcherPriority.Render);
    }

    void Command(char key)
    {
        input.Stop();
        switch (key)
        {
            case 'D': tools.Toggle(); break;
            case '!': case 'M': tools.Select(Tool.Mouse); break;
            case 'P': tools.Select(Tool.Pen); break;
            case 'H': tools.Select(Tool.Highlighter); break;
            case 'E': tools.Select(Tool.Eraser); break;
            case 'V': tools.Visibility(); break;
            case 'C': doc.Clear(); break;
            case 'Z': doc.Undo(); break;
            case 'Y': doc.Redo(); break;
            case 'X': Shutdown(); return;
        }
        Sync();
    }

    void Sync()
    {
        foreach (var s in surfaces) s.Mode(tools.Drawing, tools.Hidden);
        List<string> failed = [];
        foreach (char c in "DMPHECVZY")
        {
            bool ctrl = c is 'Z' or 'Y';
            if (ctrl && !tools.Drawing)
            {
                if (registered.Remove(c)) UnregisterHotKey(bar.Handle, c);
            }
            else if (!registered.Contains(c))
            {
                if (RegisterHotKey(bar.Handle, c, ctrl ? 0x4002u : 0x4005u, c)) registered.Add(c);
                else failed.Add((ctrl ? "Ctrl+" : "Alt+Shift+") + c);
            }
        }
        // If M is taken, try Escape only during drawing.
        if (tools.Drawing && !registered.Contains('M'))
        {
            if (!registered.Contains('!') && RegisterHotKey(bar.Handle, '!', 0x4000, 27)) registered.Add('!');
            failed.Add(registered.Contains('!') ? "(use Escape)" : "Escape");
        }
        else if (registered.Remove('!')) UnregisterHotKey(bar.Handle, '!');
        bar.Warn(string.Join(", ", failed));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        closing = true;
        SystemEvents.DisplaySettingsChanged -= DisplayChanged;
        input.Stop();
        foreach (var key in registered) UnregisterHotKey(bar.Handle, key);
        Local.Save(preferences);
        using var process = Process.GetCurrentProcess();
        Local.Log($"Strokes={doc.Strokes.Count}, private MiB={process.PrivateMemorySize64 / 1048576d:F1}, " +
            $"mean prep ms={1000d * prepTicks / Stopwatch.Frequency / Math.Max(1, batches):F4} ({batches} batches), " +
            $"mean input ms={input.MeanMs:F4} ({input.Messages} messages)");
        base.OnExit(e);
    }
}
