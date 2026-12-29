using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using penartis.Ink;
using penartis.ViewModels;
using penartis.Services;
using static penartis.Views.Design;
using static penartis.Services.Shortcuts;

namespace penartis.Views;

internal sealed partial class Settings : Window
{
    readonly PenCursor cursors;
    readonly Tools tools;
    readonly Preferences p;
    readonly Shortcuts keys;
    readonly Func<(int Count, double Input, double Prep)> metrics;
    readonly StackPanel page = new();
    readonly ScrollViewer scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    static readonly string[] sections = ["General", "Appearance", "Pen & tablet", "Drawing tools", "Keyboard shortcuts", "Performance", "About"];
    readonly Dictionary<int, Button> nav = [];
    int section;
    char? recording;
    Action? release;
    readonly TextBlock status = Txt("", 12, "Focus", true);
    public Settings(Tools state, Shortcuts bindings, PenCursor cursorManager, Func<(int, double, double)> stats, int start = 0)
    {
        cursors = cursorManager;
        tools = state; p = tools.Options; keys = bindings; metrics = stats;
        WindowStyleFor(this);
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Width = Math.Min(884, SystemParameters.WorkArea.Width - 16);
        Height = Math.Min(798, SystemParameters.WorkArea.Height - 20);
        Title = "Penartis · " + T("Settings");
        section = start;
        Loaded += (_, _) => { Activate(); Appear(this); };
        Closed += (_, _) => release?.Invoke();
        PreviewKeyDown += Record;
        Build();
    }
    void Build()
    {
        release?.Invoke(); release = null;
        scroll.Content = null;
        if (scroll.Parent is DockPanel old) old.Children.Remove(scroll);
        if (status.Parent is Panel parent) parent.Children.Remove(status);
        nav.Clear();
        var main = new DockPanel();
        var side = new DockPanel { Width = 216, Background = B("Side"), Margin = new(0) };
        DockPanel.SetDock(side, Dock.Left);
        var logo = new Image
        {
            Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/penartis;component/Resources/penartis.ico")),
            Width = 38, Height = 38, Stretch = Stretch.Uniform
        };
        var brand = Row(logo, Space(11), Txt("Penartis", 21, "Ink", true));
        brand.Margin = new(20, 22, 0, 26);
        var links = Col(brand);
        for (int i = 0; i < sections.Length; i++)
        {
            int id = i; var name = sections[i];
            var label = new TextBlock { Text = T(name), FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center };
            var btn = Btn(Row(Icon(name, 18), Space(12), label), () => Navigate(id));
            btn.HorizontalContentAlignment = HorizontalAlignment.Left;
            btn.Margin = new(12, 2, 12, 2); btn.Height = 42; btn.Padding = new(12, 0, 4, 0);
            links.Children.Add(btn); nav[id] = btn;
        }
        var version = Txt("Penartis   /   " + Version(), 12, "Muted");
        version.Margin = new(24, 10, 0, 23); DockPanel.SetDock(version, Dock.Bottom);
        side.Children.Add(version);
        side.Children.Add(new ScrollViewer { Content = links, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        main.Children.Add(side);
        var panel = new DockPanel { Margin = new(28, 0, 22, 0) };
        var title = Pair(Txt(T("Settings"), 13, "Muted", true), IconButton("Close", Close, T("Close"), 32));
        title.Height = 55; title.Background = Brushes.Transparent;
        title.MouseLeftButtonDown += (_, _) => DragMove(); DockPanel.SetDock(title, Dock.Top);
        panel.Children.Add(title);
        status.Margin = new(2, 5, 0, 10);
        DockPanel.SetDock(status, Dock.Bottom); panel.Children.Add(status);
        scroll.Content = page;
        panel.Children.Add(scroll); main.Children.Add(panel);
        var frame = Card(main, 0, 16, "Base");
        frame.Padding = new(5); frame.BorderThickness = new(1);
        Content = frame;
        Navigate(section);
    }
    static string Version() => typeof(Settings).Assembly.GetName().Version?.ToString(3) ?? "1.0";
    public void Navigate(int id)
    {
        release?.Invoke(); release = null;
        section = id; recording = null;
        foreach (var (i, button) in nav) Selected(button, i == (id >= 7 ? 3 : id));
        status.Text = "";
        page.Children.Clear(); scroll.ScrollToTop();
        var heading = Txt(T(id == 7 ? "Custom color" : id == 8 ? "Presets" : sections[id]), 26, "Ink", true);
        heading.Margin = new(0, 0, 0, 16);
        page.Children.Add(heading);
        switch (id)
        {
            case 0: General(); break;
            case 1: Appearance(); break;
            case 2: Tablet(); break;
            case 3: Drawing(); break;
            case 4: ShortcutsPage(); break;
            case 5: Performance(); break;
            case 6: About(); break;
            case 7: ColorsPage(); break;
            case 8: Library(); break;
        }
        Appear(page);
    }
    void Group(string title, params UIElement[] items)
    {
        var list = Col();
        if (title != "")
        {
            list.Children.Add(Txt(T(title), 15, "Ink", true));
            list.Children.Add(Space(h: 10));
        }
        foreach (var child in items)
        {
            if (child is FrameworkElement element) element.Margin = new(0, 3, 0, 3);
            list.Children.Add(child);
        }
        var box = Card(list, 16);
        box.Margin = new(0, 0, 6, 12);
        page.Children.Add(box);
    }
    static FrameworkElement Pick(string[] values, int current, Action<int> changed)
    {
        var choices = Row();
        for (int i = 0; i < values.Length; i++)
        {
            int id = i; var b = Btn(T(values[i]), () =>
            {
                foreach (Button c in choices.Children) Selected(c, choices.Children.IndexOf(c) == id);
                changed(id);
            });
            Selected(b, current == i); choices.Children.Add(b);
        }
        return Card(choices, 2, 10, "Base");
    }
    CheckBox StartupToggle()
    {
        if (Distribution.Family == null)
            return Toggle("Launch at Windows startup", p.RunAtLogin, v =>
            {
                if (Local.Startup(v)) p.RunAtLogin = v;
                else { Navigate(0); status.Text = T("Could not update Windows startup."); }
            });

        var box = new CheckBox { Content = T("Launch at Windows startup"), IsEnabled = false, IsChecked = null };
        bool busy = false;
        async Task Refresh(bool? request = null)
        {
            if (busy) return;
            busy = true;
            box.IsEnabled = false;
            try
            {
                var state = await SignIn.Packaged(request);
                box.IsChecked = state.Enabled;
                box.IsEnabled = state.Editable;
                box.Content = T("Launch at Windows startup") + (state.Editable ? "" : " · " + T("Managed by Windows"));
            }
            catch (Exception ex)
            {
                Local.Log(ex);
                box.IsChecked = null;
                box.Content = T("Could not update Windows startup.");
            }
            finally { busy = false; }
        }
        void ActivatedAgain(object? sender, EventArgs e) => _ = Refresh();
        Activated += ActivatedAgain;
        release = () => Activated -= ActivatedAgain;
        box.Click += async (_, _) => await Refresh(box.IsChecked);
        _ = Refresh();
        return box;
    }
    void General()
    {
        Group("Startup", Pair(Txt(T("Start in")), Pick(["Mouse mode", "Drawing mode"], p.StartDrawing ? 1 : 0, i => p.StartDrawing = i == 1)),
            StartupToggle(),
            Toggle("Minimize to tray on close", p.MinimizeToTray, v => p.MinimizeToTray = v),
            Toggle("Restore toolbar position", p.Restore, v => p.Restore = v));
        Group("Language", Pair(Txt(T("Interface language")), Pick(["English", "Türkçe"], p.Language == "tr" ? 1 : 0, i =>
        {
            p.Language = i == 1 ? "tr" : "en"; Title = "Penartis · " + T("Settings"); Build();
        })));
        Group("Quick access", Txt(T("Click the tray icon to restore the toolbar. Select a drawing tool twice to open its controls."), 13, "Muted"),
            Pair(Txt(T("Show or hide toolbar")), Txt(keys.Get('B').ToString(), 13, "Focus", true)),
            Pair(Txt(T("Mouse mode")), Txt(keys.Get('M').ToString(), 13, "Focus", true)));
    }
    void ApplyAccent(string value)
    {
        p.Accent = value;
        Theme(p);
        Build();
    }
    void Appearance()
    {
        var themes = new[] { "Dark", "Light", "System" };
        var accents = Row();
        var editor = Col();
        (string Hex, string? Name)[] presets = [
            ("#6259E8", null), ("#3456C7", null), ("#087D78", null), ("#A63572", null), ("#B84B26", null),
            (Preferences.DefaultAccent, "Soft Amber"), ("#EAA74E", "Amber"), ("#F7CD96", "Pale Amber")];
        bool custom = true;
        foreach (var (color, name) in presets)
        {
            var b = Btn(Dot(color), () => ApplyAccent(color), name == null ? color : $"{T(name)} · {color}");
            b.Padding = new(6);
            if (p.Accent.Equals(color, StringComparison.OrdinalIgnoreCase)) { b.BorderBrush = B("Focus"); custom = false; }
            accents.Children.Add(b);
        }
        var pick = Btn(custom ? Row(Dot(p.Accent), Space(4), Icon("Pen", 14)) : Icon("Add", 18), () =>
        {
            if (editor.Children.Count == 0) AccentEditor(editor);
            else editor.Children.Clear();
        }, T("Custom color"), true);
        if (custom) pick.BorderBrush = B("Focus");
        accents.Children.Add(pick);
        Group("Theme", Pair(Txt(T("Color mode")), Pick(themes, Array.IndexOf(themes, p.Theme), i => { p.Theme = themes[i]; Theme(p); Build(); })), Pair(Txt(T("Accent color")), accents), editor);
        Group("Toolbar",
            Pair(Txt(T("Orientation")), Pick(["Vertical", "Horizontal"], p.Horizontal ? 1 : 0, i => p.Horizontal = i == 1)),
            Range("Toolbar size", 75, 145, p.Scale * 100, v => p.Scale = v / 100, "%", 5),
            Toggle("Compact layout", p.Compact, v => p.Compact = v),
            Toggle("Snap to screen edges", p.Snap, v => p.Snap = v),
            Toggle("Left-handed layout", p.LeftHand, v => p.LeftHand = v),
            Toggle("Interface animations", p.Motion, v => p.Motion = v));
    }
    void Drawing()
    {
        var choices = new WrapPanel();
        foreach (var tool in new[] { Tool.Pen, Tool.Marker, Tool.Highlighter, Tool.Line, Tool.Text, Tool.Laser })
        {
            var b = Btn(T(tool.ToString()), () => { p.DefaultTool = tool; Navigate(3); });
            Selected(b, p.DefaultTool == tool); choices.Children.Add(b);
        }
        var config = new Tools(p);
        Preset Get(Tool t) { config.Select(t); return config.Active; }
        var pen = Get(Tool.Pen); var fade = Get(Tool.Fade); var laser = Get(Tool.Laser); var spot = Get(Tool.Spotlight);
        Group("Default tool", choices, Pair(Txt(T("Preferred eraser")), Pick(["Stroke", "Point"], p.Eraser == Tool.Eraser ? 0 : 1, i => p.Eraser = i == 0 ? Tool.Eraser : Tool.PointEraser)),
            Row(Btn(T("Manage presets"), () => Navigate(8), null, true), Space(8), Btn(T("Custom color"), () => Navigate(7), null, true)));
        Group("Shape recognition", Toggle("Hold to shape", pen.Recognize, v => pen.Recognize = v), Range("Hold duration", 200, 3000, p.HoldMs, v => p.HoldMs = (int)v, " ms", 50));
        Group("Presentation", Range("Fading ink", 150, 60000, fade.Lifetime, v => fade.Lifetime = (int)v, " ms", 50),
            Range("Laser", 150, 10000, laser.Lifetime, v => laser.Lifetime = (int)v, " ms", 50),
            Range("Spotlight diameter", 60, 1400, spot.Width, v => spot.Width = v, " px", 10),
            Range("Darkness", 5, 100, spot.Opacity * 100, v => spot.Opacity = v / 100, "%"));
    }
    void Performance()
    {
        using var process = Process.GetCurrentProcess();
        var values = metrics();
        UIElement Stat(string title, string display) => Pair(Txt(T(title)), Txt(display, 16, "Focus", true));
        Group("Current session", Stat("Stroke count", values.Count.ToString()), Stat("Private memory", $"{process.PrivateMemorySize64 / 1048576d:N1} MiB"),
            Stat("Mean input processing", $"{values.Input:F4} ms"), Stat("Mean render preparation", $"{values.Prep:F4} ms"),
            Txt(T("Processing times exclude display presentation and are not end-to-end pen latency."), 12, "Muted"),
            Btn(T("Refresh"), () => Navigate(5), null, true));
    }
    void About()
    {
        void Open(string path)
        {
            status.Text = "";
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose(); }
            catch (Exception e) { Local.Log(e); status.Text = T("Could not open this location."); }
        }
        Group("Penartis", Txt(T("Version") + " " + Version() + "   ·   Emre Can", 14, "Muted"),
            Btn("github.com/emrecan15/penartis", () => Open("https://github.com/emrecan15/penartis"), null, true),
            Btn(T("Open log folder"), () => Open(Local.Folder), null, true));
        if (!Distribution.ShowSupport) return;
        Group("Support Development",
            Txt(T("Enjoying Penartis? Your support helps me continue improving the app and developing new features. Every coffee makes a difference!"), 13, "Muted"),
            SupportButton(Open));
    }
    internal static Button SupportButton(Action<string> open)
    {
        const string url = "https://buymeacoffee.com/emrecan15";
        var label = T("Buy me a coffee");
        var button = Btn(Row(Icon("Coffee", 18), Space(8), Txt(label, bold: true)), () => open(url), label, true);
        button.HorizontalAlignment = HorizontalAlignment.Left;
        button.Padding = new(14, 8, 14, 8);
        button.SetResourceReference(Control.BackgroundProperty, "Tint");
        var help = T("Opens in your default browser") + " · " + url;
        button.ToolTip = help;
        AutomationProperties.SetHelpText(button, help);
        return button;
    }
    void ShortcutsPage()
    {
        page.Children.Add(Pair(Txt(T("Select a shortcut and press a key combination. Esc cancels."), 12, "Muted"),
            Btn(T("Reset all"), () => { if (keys.Reset()) Navigate(4); else status.Text = T("Shortcut unavailable. Previous bindings kept."); }, null, true)));
        page.Children.Add(Space(h: 10));
        foreach (var (id, name) in Actions)
        {
            var button = Btn(keys.Get(id).ToString(), () => { }, null, true);
            button.Width = 165;
            button.Click += (_, _) =>
            {
                if (recording.HasValue) RefreshShortcuts();
                recording = id; button.Content = T("Press keys…"); Selected(button, true);
                status.Text = T("Backspace clears the shortcut. Esc cancels.");
            };
            var reset = IconButton("Reset", () => Bind(id, Default(id)), T("Reset"), 32);
            var row = Pair(Txt(T(name)), Row(button, Space(8), reset));
            row.Tag = id;
            var card = Card(row, 8, 9); card.Margin = new(0, 0, 6, 4); page.Children.Add(card);
        }
    }
    void RefreshShortcuts()
    {
        foreach (var child in page.Children.OfType<Border>())
        {
            if (child.Child is not DockPanel { Tag: char id } dock) continue;
            var button = (Button)((StackPanel)dock.Children[0]).Children[0];
            button.Content = keys.Get(id).ToString();
            Selected(button, false);
        }
        recording = null;
    }
    void Bind(char id, Chord value)
    {
        status.Text = keys.Replace(id, value) ? T("Shortcut saved.") : T("Shortcut unavailable. Previous bindings kept.");
        RefreshShortcuts();
    }
    void Record(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (recording is not char id)
        {
            if (key == Key.Escape) { e.Handled = true; Close(); }
            return;
        }
        e.Handled = true;
        if (key == Key.Escape) { RefreshShortcuts(); status.Text = ""; return; }
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
        Bind(id, key == Key.Back ? default : new Chord((uint)Keyboard.Modifiers, (uint)KeyInterop.VirtualKeyFromKey(key)));
    }
}
