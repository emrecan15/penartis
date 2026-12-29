using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using penartis.Ink;
using penartis.Input;
using penartis.Overlay;
using penartis.Services;
using penartis.ViewModels;
using penartis.Views;
using static penartis.Overlay.Native;
using static penartis.Views.Design;

namespace penartis;

internal sealed class App : Application
{
    readonly Workspace workspace = new();
    Document doc => workspace.Current;
    readonly System.Windows.Threading.DispatcherTimer animation = new() { Interval = TimeSpan.FromMilliseconds(16) };
    Tool beforeRegion;
    bool modal;
    readonly Preferences preferences = Timing.Enabled ? new() : Local.Load();
    readonly Timing preparation = new();
    int peak;
    readonly List<Surface> surfaces = [];
    readonly Tray tray;
    readonly PenCursor cursors = new();
    int presetIndex;
    readonly Tools tools;
    readonly PointerInput input;
    readonly Toolbar bar;
    bool queued, placing, closing;
    long prepTicks, batches;

    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, @"Local\penartis.Desktop", out bool first);
        // Share one desktop gate for overlays and hotkeys. Only recover our own edition.
        var edition = @"Local\penartis.Active." + (Distribution.Family ?? "desktop");
        if (!first)
        {
            if (!Mutex.TryOpenExisting(edition, out var active)) return;
            active.Dispose();
            var existing = FindWindowW(0, Distribution.ToolbarTitle);
            if (existing != 0) PostMessageW(existing, 0x8051, 0, 0);
            return;
        }
        using var owner = new Mutex(false, edition);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Local.Log(e.ExceptionObject);
        AppContext.SetSwitch("Switch.System.Windows.Input.Stylus.DisableStylusAndTouchSupport", true);
        try { new App().Run(); }
        catch (Exception ex) { Local.Log(ex); Environment.ExitCode = 1; }
    }

    App()
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Theme(preferences);
        tools = new(preferences);
        input = new(workspace, tools);
        input.Hover += Schedule;
        cursors.Refresh(preferences);
        bar = new(tools, Command);
        bar.PopupClosed += RefreshCursorAfterLayout;
        bar.OutsideCursor = () =>
        {
            if (tools.Drawing && !modal)
                foreach (var surface in surfaces)
                    if (surface.UnderPointer()) return surface.Cursor;
            return null;
        };
        input.DismissPanel = () =>
        {
            if (bar.IsOpen) { bar.Dismiss(); return true; }
            return bar.Dismissed > 0 && Environment.TickCount64 - bar.Dismissed < 100;
        };
        tray = new(Command);
        MainWindow = bar;
        bar.Closing += (_, e) => { if (!closing && preferences.MinimizeToTray) { e.Cancel = true; Dispatcher.InvokeAsync(() => { if (!closing) bar.Hide(); }); } };
        SystemEvents.UserPreferenceChanged += OnTheme;
        bar.Closed += (_, _) => Shutdown();
        Attach();
        tools.PropertyChanged += (_, _) => { if (tools.Current is Tool.Eraser or Tool.PointEraser or Tool.Spotlight) Schedule(); };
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
            tools.Select(preferences.DefaultTool);
            if (!preferences.StartDrawing) tools.Select(Tool.Mouse);
            Sync();
            SystemEvents.DisplaySettingsChanged += DisplayChanged;
            SystemEvents.PowerModeChanged += PowerChanged;
            Local.Log($"WPF tier {RenderCapability.Tier >> 16}, layered windows, render mode {RenderOptions.ProcessRenderMode}");
        };
    }

    void OnTheme(object sender, UserPreferenceChangedEventArgs args)
    {
        if (preferences.Theme == "System") Dispatcher.InvokeAsync(() => { if (!closing) { Theme(preferences); bar.Rebuild(); } });
    }
    void PowerChanged(object sender, PowerModeChangedEventArgs args)
    {
        if (args.Mode == PowerModes.Resume) Dispatcher.InvokeAsync(Displays);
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
            var elapsed = Stopwatch.GetTimestamp() - start;
            preparation.Record(elapsed);
            if (Timing.Enabled) peak = Math.Max(peak, doc.Strokes.Count);
            prepTicks += elapsed;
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
            if (modal || closing || tools.Current != Tool.Text) return;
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
                var save = new SaveFileDialog { Filter = T("PNG image") + "|*.png", DefaultExt = ".png", FileName = $"penartis-{DateTime.Now:yyyyMMdd-HHmmss}.png" };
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
            MessageBox.Show(bar, T("Could not capture or save the image."), "Penartis · " + T("Capture failed"), MessageBoxButton.OK, MessageBoxImage.Warning);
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

    void SettingsWindow(int section)
    {
        modal = true;
        Sync();
        bool wasVisible = bar.IsVisible;
        bar.Hide();
        bool oldHand = preferences.LeftHand;
        var before = ToolbarOptions();
        object ToolbarOptions() => (preferences.Horizontal, preferences.LeftHand, preferences.Theme, preferences.Accent,
            preferences.Language, preferences.Scale, preferences.Compact, preferences.Restore);
        try
        {
            var settings = new Settings(tools, bar.Keys, cursors, () => (
                doc.Strokes.Count, input.MeanMs, 1000d * prepTicks / Stopwatch.Frequency / Math.Max(1, batches)), section);
            settings.ShowDialog();
        }
        finally
        {
            modal = false;
            if (tools.Current != Tool.Lasso) doc.Deselect();
            if (oldHand != preferences.LeftHand) preferences.X = preferences.Y = null;
            bool rebuild = !before.Equals(ToolbarOptions());
            if (rebuild) bar.Rebuild();
            else bar.RefreshHints();
            if (wasVisible) { bar.Show(); if (rebuild) bar.Home(); RaiseBar(); }
            cursors.Refresh(preferences);
            Sync(); if (!Timing.Enabled) Local.Save(preferences);
        }
    }

    void Command(char key)
    {
        if (modal || closing) return;
        if (bar.IsOpen) { bar.Dismiss(); if (key == '!') return; }
        var wasRegion = tools.Current == Tool.Region;
        input.Stop(key == '!' || wasRegion);
        if (wasRegion) tools.Select(beforeRegion);
        if (key >= 256 && key < 256 + (int)Tool.Region) tools.Select((Tool)(key - 256));
        else switch (key)
            {
                case 'D': tools.Toggle(); break;
                case '!':
                    doc.Deselect();
                    if (bar.Keys.Emergency) tools.Select(Tool.Mouse);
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
                case 'B': if (bar.IsVisible) bar.Hide(); else bar.Recover(); break;
                case 'U': bar.Recover(); break;
                case 'S': SettingsWindow(0); return;
                case 'J': SettingsWindow(7); return;
                case 'Q': SettingsWindow(8); return;
                case '>': tools.Width = Math.Min(tools.Maximum, tools.Width + 1); break;
                case '<': tools.Width = Math.Max(tools.Minimum, tools.Width - 1); break;
                case 'K':
                    var list = preferences.Favorites;
                    if (list.Count > 0) tools.Paint(list[(list.IndexOf(tools.Hex) + 1) % list.Count]);
                    break;
                case 'N':
                    if (preferences.Library.Count > 0) tools.Apply(preferences.Library[presetIndex++ % preferences.Library.Count]); break;
                case 'X': closing = true; Shutdown(); return;
            }
        if (tools.Current != Tool.Lasso && !tools.Ghosted) doc.Deselect();
        Sync();
    }

    // A layered surface may only become hit-testable after the next layout pass.
    void RefreshCursorAfterLayout() => Dispatcher.InvokeAsync(() =>
    {
        if (!closing) foreach (var surface in surfaces) surface.RefreshCursor();
    }, System.Windows.Threading.DispatcherPriority.Input);

    void Sync()
    {
        bool drawing = tools.Drawing && !modal;
        var cursor = tools.Current == Tool.Pen ? cursors.Resolve(preferences) : System.Windows.Input.Cursors.Cross;
        foreach (var s in surfaces)
        {
            s.Mode(drawing, tools.Hidden, workspace.Board);
            s.SetDrawingCursor(drawing ? cursor : null, drawing ? cursors.Handle(cursor) : 0);
        }
        if (modal) bar.Keys.Suspend();
        else
        {
            bar.Warn(bar.Keys.Sync(tools.Current));
            bar.Refresh();
            tray.Update(tools.Drawing);
        }
        Schedule();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        closing = true;
        animation.Stop();
        SystemEvents.DisplaySettingsChanged -= DisplayChanged;
        SystemEvents.PowerModeChanged -= PowerChanged;
        input.Stop();
        SystemEvents.UserPreferenceChanged -= OnTheme;
        bar.Keys.Suspend();
        tray.Dispose();
        cursors.Dispose();
        if (!Timing.Enabled) Local.Save(preferences);
        using var process = Process.GetCurrentProcess();
        Local.Log($"Strokes={doc.Strokes.Count}, private MiB={process.PrivateMemorySize64 / 1048576d:F1}, " +
            $"mean prep ms={1000d * prepTicks / Stopwatch.Frequency / Math.Max(1, batches):F4} ({batches} batches), " +
            $"mean input ms={input.MeanMs:F4} ({input.Messages} messages)");
        if (Timing.Enabled) Local.Log($"profile peak strokes={peak}, input p95={input.Durations.P95():F4} ms, prep p95={preparation.P95():F4} ms, allocated={GC.GetTotalAllocatedBytes() / 1048576d:F2} MiB");
        base.OnExit(e);
    }
}
