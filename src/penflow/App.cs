using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using penflow.Ink;
using penflow.Input;
using penflow.Overlay;
using penflow.Services;
using penflow.ViewModels;
using penflow.Views;
using static penflow.Overlay.Native;

namespace penflow;

internal sealed class App : Application
{
    readonly Workspace workspace = new();
    Document doc => workspace.Current;
    readonly System.Windows.Threading.DispatcherTimer animation = new() { Interval = TimeSpan.FromMilliseconds(16) };
    Tool beforeRegion;
    bool modal;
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
        using var mutex = new Mutex(true, @"Local\penflow.Desktop", out bool first);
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
        input = new(workspace, tools);
        input.Hover += Schedule;
        bar = new(tools, Command);
        MainWindow = bar;
        bar.Closed += (_, _) => Shutdown();
        Attach();
        tools.PropertyChanged += (_, _) => Schedule();
        animation.Tick += (_, _) =>
        {
            doc.Temporary.RemoveAll(t => t.Alpha(Environment.TickCount64) <= 0);
            if (doc.Temporary.Count == 0) animation.Stop();
            Schedule();
        };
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
        input.Stop(true);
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
            if (doc.Temporary.Count > 0 && !animation.IsEnabled) animation.Start();
            var cursor = tools.Current is Tool.Spotlight or Tool.Eraser or Tool.PointEraser ? tools.Snapshot() : null;
            foreach (var s in surfaces)
            {
                s.Host.Pointer = input.Position;
                s.Host.CursorStyle = cursor;
                s.Host.Update(doc);
            }
            prepTicks += Stopwatch.GetTimestamp() - start;
            batches++;
        }, System.Windows.Threading.DispatcherPriority.Render);
    }

    void Attach()
    {
        doc.Changed += Schedule;
        doc.EditText += EditText;
        doc.Capture += Region;
    }
    void Switch(Board board)
    {
        doc.Changed -= Schedule;
        doc.EditText -= EditText;
        doc.Capture -= Region;
        workspace.Switch(board);
        bar.Board = board;
        Attach();
        if (tools.Hidden) tools.Select(Tool.Mouse);
    }
    void EditText(Point point)
    {
        Dispatcher.InvokeAsync(() =>
        {
            if (modal || closing) return;
            input.Stop();
            modal = true; Sync();
            try
            {
                var existing = doc.TextAt(point);
                var font = existing?.Style ?? tools.Snapshot();
                var editor = new TextEditor(font, existing?.Label);
                if (editor.ShowDialog() == true) doc.SetText(existing, existing?.Bounds.TopLeft ?? point, editor.StyleFor(font), editor.Value);
            }
            finally { modal = false; Sync(); RaiseBar(); }
        });
    }
    void Region(Rect rect)
    {
        tools.Select(beforeRegion); Sync();
        if (rect.Width >= 2 && rect.Height >= 2) TakeShot('R', rect);
    }
    async void TakeShot(char mode, Rect area)
    {
        modal = true;
        Sync();
        var full = Rect.Empty;
        foreach (var s in surfaces) full.Union(s.Area);
        if (mode == 'I')
        {
            GetWindowRect(bar.Handle, out var bounds);
            var center = new Point((bounds.Left + bounds.Right) / 2, (bounds.Top + bounds.Bottom) / 2);
            area = (surfaces.FirstOrDefault(s => s.Area.Contains(center)) ?? surfaces[0]).Area;
        }
        else if (mode != 'R') area = full;
        area.Intersect(full);
        try
        {
            bar.Opacity = 0;
            foreach (var s in surfaces) { s.Host.Clean = true; s.Host.Update(doc); }
            // Let the context menu, selection and toolbar leave the composed desktop.
            await Task.Delay(220);
            if (closing || area.IsEmpty) return;
            Capture.DwmFlush();
            var image = mode == 'A' ? Capture.Transparent(doc, area) : Capture.Desktop(area);
            if (bar.CopyOnly)
            {
                Clipboard.SetImage(image);
            }
            else
            {
                var save = new SaveFileDialog { Filter = "PNG image|*.png", DefaultExt = ".png", FileName = $"penflow-{DateTime.Now:yyyyMMdd-HHmmss}.png" };
                if (save.ShowDialog(bar) == true)
                {
                    var path = save.FileName;
                    await Task.Run(() => Capture.Save(image, path));
                }
            }
        }
        catch (Exception ex)
        {
            Local.Log(ex);
            MessageBox.Show(bar, ex.Message, "penflow · Capture failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            if (!closing)
            {
                bar.Opacity = 1;
                foreach (var s in surfaces) s.Host.Clean = false;
                modal = false; Sync(); RaiseBar();
            }
        }
    }

    void Command(char key)
    {
        if (modal) return;
        var wasRegion = tools.Current == Tool.Region;
        input.Stop(key == '!' || wasRegion);
        if (wasRegion) tools.Select(beforeRegion);
        if (key >= 256 && key < 256 + (int)Tool.Region) tools.Select((Tool)(key - 256));
        else switch (key)
            {
                case 'D': tools.Toggle(); break;
                case '!':
                    doc.Deselect();
                    if (!registered.Contains('M')) tools.Select(Tool.Mouse);
                    break;
                case 'M': tools.Select(Tool.Mouse); break;
                case 'P': tools.Select(Tool.Pen); break;
                case 'H': tools.Select(Tool.Highlighter); break;
                case 'E': tools.Select(Tool.Eraser); break;
                case 'V': tools.Visibility(); break;
                case 'G': tools.Ghost(); break;
                case 'C': doc.Clear(); break;
                case 'Z': doc.Undo(); break;
                case 'Y': doc.Redo(); break;
                case '+': doc.Duplicate(); break;
                case '-': doc.Delete(); break;
                case '0': case '1': case '2': Switch((Board)(key - '0')); break;
                case 'F': case 'I': case 'A': TakeShot(key, Rect.Empty); return;
                case 'R': beforeRegion = tools.Current; tools.Select(Tool.Region); break;
                case 'X': Shutdown(); return;
            }
        if (tools.Current != Tool.Lasso && !tools.Ghosted) doc.Deselect();
        Sync();
    }

    void Sync()
    {
        foreach (var s in surfaces) s.Mode(tools.Drawing && !modal, tools.Hidden, workspace.Board);
        List<string> failed = [];
        void Bind(char id, uint modifiers, uint vk, string name, bool enabled = true)
        {
            if (!enabled || modal)
            {
                if (registered.Remove(id)) UnregisterHotKey(bar.Handle, id);
            }
            else if (!registered.Contains(id))
            {
                if (RegisterHotKey(bar.Handle, id, modifiers | 0x4000, vk)) registered.Add(id);
                else failed.Add(name);
            }
        }
        foreach (var c in "DMPHECVG") Bind(c, 5, c, "Alt+Shift+" + c);
        foreach (var c in "ZY") Bind(c, 2, c, "Ctrl+" + c, tools.Drawing);
        Bind('!', 0, 27, "Escape", tools.Drawing);
        Bind('+', 2, 'D', "Ctrl+D", tools.Current == Tool.Lasso);
        Bind('-', 0, 46, "Delete", tools.Current == Tool.Lasso);
        if (!modal && tools.Drawing && !registered.Contains('M') && registered.Contains('!')) failed.Add("(use Escape)");
        bar.Warn(string.Join(", ", failed));
        Schedule();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        closing = true;
        animation.Stop();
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
