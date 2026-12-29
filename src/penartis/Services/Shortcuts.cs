using System.Windows.Input;
using penartis.Ink;
using penartis.ViewModels;
using static penartis.Overlay.Native;

namespace penartis.Services;

public readonly record struct Chord(uint Mods, uint Key)
{
    public bool Valid => Mods <= 15 && Key is > 0 and <= 254 &&
        Key is not (16 or 17 or 18 or 91 or 92 or >= 160 and <= 165) &&
        (Mods != 0 && (Mods != 4 || Key is < 48 or > 90) || Key is >= 112 and <= 135);
    public override string ToString() => Key == 0 ? "—" :
        ((Mods & 2) > 0 ? "Ctrl + " : "") + ((Mods & 1) > 0 ? "Alt + " : "") + ((Mods & 4) > 0 ? "Shift + " : "") + ((Mods & 8) > 0 ? "Win + " : "") +
        (Key is >= 48 and <= 90 ? ((char)Key).ToString() : KeyInterop.KeyFromVirtualKey((int)Key).ToString());
}
internal sealed class Shortcuts(Preferences p, nint window)
{
    public static char Code(Tool t) => (char)(256 + (int)t);
    public static readonly Dictionary<char, string> Actions = new()
    {
        ['D'] = "Drawing mode",
        ['M'] = "Mouse mode",
        ['P'] = "Pen",
        [Code(Tool.Marker)] = "Marker",
        ['H'] = "Highlighter",
        ['E'] = "Stroke eraser",
        [Code(Tool.PointEraser)] = "Point eraser",
        [Code(Tool.Lasso)] = "Lasso",
        [Code(Tool.Line)] = "Line",
        [Code(Tool.Arrow)] = "Arrow",
        [Code(Tool.Rectangle)] = "Rectangle",
        [Code(Tool.Circle)] = "Circle",
        [Code(Tool.Ellipse)] = "Ellipse",
        [Code(Tool.Triangle)] = "Triangle",
        [Code(Tool.Text)] = "Text",
        ['Z'] = "Undo",
        ['Y'] = "Redo",
        ['+'] = "Duplicate",
        ['-'] = "Delete",
        ['C'] = "Clear",
        ['V'] = "Show or hide ink",
        ['B'] = "Show or hide toolbar",
        ['0'] = "Desktop",
        ['1'] = "Whiteboard",
        ['2'] = "Blackboard",
        ['G'] = "Ghost mode",
        [Code(Tool.Spotlight)] = "Spotlight",
        [Code(Tool.Laser)] = "Laser",
        [Code(Tool.Fade)] = "Fading ink",
        ['F'] = "All screens",
        ['I'] = "Current monitor",
        ['R'] = "Region",
        ['A'] = "Transparent PNG",
        ['>'] = "Increase width",
        ['<'] = "Decrease width",
        ['K'] = "Cycle favorites",
        ['N'] = "Cycle presets",
        ['S'] = "Settings"
    };
    public static Chord Default(char id) => id switch
    {
        'Z' or 'Y' => new(2, id),
        '+' => new(2, 'D'),
        '-' => new(0, 46),
        '!' => new(0, 27),
        _ when "DMPHECVGB".Contains(id) => new(5, id),
        _ => default
    };
    public Chord Get(char id)
    {
        var value = p.Keys.GetValueOrDefault(id, Default(id));
        if (id == '!' || value.Key == 0 && id == 'M') return Default(id);
        return value.Valid || value.Key == 0 ? value : Default(id);
    }
    public bool Conflict(char id, Chord chord) => chord.Key != 0 &&
        (chord == Default('!') || Actions.Keys.Any(i => i != id && Get(i) == chord));
    public bool Allowed(char id, Chord chord) => !Conflict(id, chord) && (chord.Valid || chord == Default(id) || chord == default && id != 'M');
    public bool Replace(char id, Chord chord)
    {
        if (!Allowed(id, chord)) return false;
        if (chord.Key != 0 && !Probe(chord)) return false;
        p.Keys[id] = chord;
        return true;
    }
    // Recording runs with the application's shortcuts suspended. Probe Windows
    // before replacing any stored binding, including context-only actions.
    bool Probe(Chord value)
    {
        if (!RegisterHotKey(window, 31000, value.Mods | 0x4000, value.Key)) return false;
        UnregisterHotKey(window, 31000);
        return true;
    }
    public bool Reset()
    {
        if (Actions.Keys.Select(Default).Any(c => c.Key != 0 && !Probe(c))) return false;
        p.Keys.Clear(); return true;
    }
    readonly HashSet<char> live = [];
    public bool Emergency => !live.Contains('M');
    public void Suspend()
    {
        foreach (var c in live) UnregisterHotKey(window, c);
        live.Clear();
    }
    public string Sync(Tool tool)
    {
        List<string> missing = [];
        foreach (char id in Actions.Keys.Append('!'))
        {
            var value = Get(id);
            bool active = id switch
            {
                '!' or 'Z' or 'Y' or '>' or '<' or 'K' => tool != Tool.Mouse,
                '+' or '-' => tool == Tool.Lasso,
                _ => true
            };
            if (!active || value.Key == 0) { if (live.Remove(id)) UnregisterHotKey(window, id); continue; }
            if (live.Contains(id)) continue;
            if ((id == '!' || Allowed(id, value)) && RegisterHotKey(window, id, value.Mods | 0x4000, value.Key)) live.Add(id);
            else missing.Add(value.ToString());
        }
        return string.Join(", ", missing);
    }
}
