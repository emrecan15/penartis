using System.Windows;
using System.Windows.Media;
using Style = penartis.Ink.Style;

namespace penartis.Ink;

public enum Board { Desktop, White, Black }
public sealed class Workspace
{
    readonly Document[] pages = [new(), new(), new()];
    public Board Board { get; private set; }
    public Document Current => pages[(int)Board];
    public void Switch(Board board)
    {
        Current.Finish();
        Current.Deselect();
        Current.Temporary.Clear();
        Board = board;
    }
}

public sealed class Document
{
    readonly List<Stroke> strokes = [];
    readonly SpatialIndex index = new();
    record Change(int At, Stroke[] Before, Stroke[] After);
    readonly Stack<List<Change>> undo = new(), redo = new();
    List<Change> pending = [];
    readonly HashSet<Stroke> selected = [];
    readonly List<Point> path = [];
    Sample? last;
    Point origin, pivot;
    Style? style;
    bool transforming, resizing;
    Stroke? recognized;
    public Stroke? Active { get; private set; }
    public IReadOnlyList<Stroke> Strokes => strokes;
    public IReadOnlyCollection<Stroke> Selected => selected;
    public IReadOnlyList<Point> Path => path;
    public Matrix Preview { get; private set; } = Matrix.Identity;
    public Rect Selection { get; private set; } = Rect.Empty;
    public Rect Region { get; private set; } = Rect.Empty;
    public List<Transient> Temporary { get; } = [];
    public event Action? Changed;
    public event Action<int, int, Stroke[]>? Spliced;
    public event Action<Point>? EditText;
    public event Action<Rect>? Capture;
    public bool Owns(Sample sample) => last is Sample s && s.Id == sample.Id && s.Device == sample.Device;

    void Apply(int at, int count, Stroke[] after)
    {
        for (int i = 0; i < count; i++) index.Remove(strokes[at + i]);
        if (count == 1 && after.Length == 1) strokes[at] = after[0];
        else
        {
            strokes.RemoveRange(at, count);
            strokes.InsertRange(at, after);
        }
        foreach (var stroke in after) index.Add(stroke);
        Spliced?.Invoke(at, count, after);
    }
    void Replace(int at, int count, params Stroke[] after)
    {
        // A continuous trim often replaces the same fragment repeatedly. Coalesce
        // those adjacent edits so history retains just the original and final pieces.
        if (count == 1 && pending.Count > 0 && pending[^1] is var previous &&
            at >= previous.At && at < previous.At + previous.After.Length &&
            previous.After[at - previous.At] == strokes[at])
        {
            int i = at - previous.At;
            pending[^1] = previous with { After = [.. previous.After[..i], .. after, .. previous.After[(i + 1)..]] };
        }
        else pending.Add(new(at, count switch { 0 => [], 1 => [strokes[at]], _ => strokes.GetRange(at, count).ToArray() }, after));
        Apply(at, count, after);
    }
    void Commit()
    {
        if (pending.Count == 0) return;
        undo.Push(pending);
        pending = [];
        redo.Clear();
    }

    public void Begin(Sample sample, Style tool)
    {
        Finish();
        if (tool.Tool == Tool.Mouse) return;
        if (tool.Tool != Tool.Lasso) Deselect();
        style = tool;
        origin = sample.Position;
        last = sample;
        switch (tool.Tool)
        {
            case Tool.Text: last = null; EditText?.Invoke(origin); return;
            case Tool.Lasso:
                if (!Selection.IsEmpty)
                {
                    foreach (var (handle, opposite) in new[]{(Selection.TopLeft,Selection.BottomRight),(Selection.TopRight,Selection.BottomLeft),
                    (Selection.BottomRight,Selection.TopLeft),(Selection.BottomLeft,Selection.TopRight)})
                        if ((handle - origin).Length <= 12) { pivot = opposite; resizing = transforming = true; break; }
                    if (Selection.Contains(origin)) transforming = true;
                }
                if (!transforming) Deselect();
                break;
            case Tool.Pen:
            case Tool.Marker:
            case Tool.Highlighter:
            case Tool.Fade:
                Active = new Stroke(tool); break;
        }
        Move(sample);
    }

    public void Move(Sample sample, bool shift = false)
    {
        if (!Owns(sample)) return;
        var p = sample.Position;
        var previous = last!.Value.Position;
        last = sample;
        var t = style!;
        if (t.Tool.IsShape()) Active = Shapes.Make(t, origin, p, shift);
        else if (recognized != null)
        {
            if (recognized.Style.Tool == Tool.Line) Active = Shapes.Make(recognized.Style, origin, p, shift);
            else
            {
                if ((p - origin).Length < 6) { Active = recognized; Changed?.Invoke(); return; }
                var scale = Math.Clamp((p - pivot).Length / Math.Max(1, (origin - pivot).Length), .1, 10);
                var m = Matrix.Identity; m.ScaleAt(scale, scale, pivot.X, pivot.Y);
                Active = Stroke.Path(recognized.Style, recognized.Nodes.Select(n => m.Transform(n.Center)));
            }
        }
        else switch (t.Tool)
            {
                case Tool.Eraser:
                case Tool.PointEraser:
                    Erase(previous, p, t); break;
                case Tool.Lasso:
                    if (transforming)
                    {
                        var m = Matrix.Identity;
                        if (resizing)
                        {
                            var s = Math.Clamp(Vector.Multiply(p - pivot, origin - pivot) / Math.Max(1, (origin - pivot).LengthSquared), .08, 12);
                            s = Math.Min(s, Math.Max(1, 32000 / Math.Max(Selection.Width, Selection.Height)));
                            m.ScaleAt(s, s, pivot.X, pivot.Y);
                        }
                        else m.Translate(p.X - origin.X, p.Y - origin.Y);
                        Preview = m;
                    }
                    else if (path.Count == 0 || (path[^1] - p).LengthSquared >= 4) path.Add(p);
                    break;
                case Tool.Region: Region = new Rect(origin, p); break;
                case Tool.Laser:
                    if (p == previous && Temporary.Count > 0 && Temporary[^1].Ink.Nodes[^1].Center == p) return;
                    Temporary.Add(new(Stroke.Path(t, [previous, p]), Environment.TickCount64, t.Lifetime)); break;
                case Tool.Spotlight: return;
                default: if (Active?.Append(sample) != true) return; break;
            }
        Changed?.Invoke();
    }

    void Erase(Point a, Point b, Style t)
    {
        var area = new Rect(a, b);
        double radius = t.Width / 2;
        area.Inflate(radius, radius);
        foreach (var stroke in index.Query(area))
        {
            if (t.Tool == Tool.Eraser && !stroke.Hit(a, b, radius)) continue;
            var pieces = t.Tool == Tool.Eraser ? Array.Empty<Stroke>() : stroke.Cut(a, b, radius).ToArray();
            if (pieces.Length == 1 && pieces[0] == stroke) continue;
            Replace(strokes.IndexOf(stroke), 1, pieces);
        }
    }

    public bool Recognize()
    {
        if (last == null || Active?.Style.Tool is not (Tool.Pen or Tool.Marker) || Shapes.Recognize(Active) is not Stroke shape) return false;
        recognized = Active = shape;
        pivot = new(shape.Bounds.Left + shape.Bounds.Width / 2, shape.Bounds.Top + shape.Bounds.Height / 2);
        if (shape.Style.Tool != Tool.Line) origin = last.Value.Position;
        Changed?.Invoke();
        return true;
    }

    public void Finish(bool cancel = false)
    {
        if (last == null) return;
        var tool = style!.Tool;
        last = null;
        if (cancel)
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var c = pending[i]; Apply(c.At, c.After.Length, c.Before);
            }
            pending.Clear();
        }
        else if (Active is Stroke ink)
        {
            if (tool == Tool.Fade) Temporary.Add(new(ink, Environment.TickCount64, ink.Style.Lifetime));
            else if (!tool.IsShape() || Math.Max(ink.Bounds.Width, ink.Bounds.Height) > ink.Style.Width + 1)
                Replace(strokes.Count, 0, ink);
        }
        else if (tool == Tool.Lasso)
        {
            if (transforming && !Preview.IsIdentity) TransformSelection(Preview, false);
            else if (!transforming) SelectInside();
        }
        Commit();
        Active = recognized = null;
        Preview = Matrix.Identity;
        transforming = resizing = false;
        path.Clear();
        var region = Region;
        Region = Rect.Empty;
        Changed?.Invoke();
        if (tool == Tool.Region && !cancel) Capture?.Invoke(region);
    }

    void SelectInside()
    {
        if (path.Count < 3) return;
        var area = Rect.Empty;
        foreach (var p in path) area.Union(p);
        bool Contains(Point p)
        {
            bool inside = false;
            var a = path[^1];
            foreach (var b in path)
            {
                if ((a.Y > p.Y) != (b.Y > p.Y) && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
                a = b;
            }
            return inside;
        }
        foreach (var item in index.Query(area))
        {
            var box = item.Bounds;
            if (Contains(new Point(box.Left + box.Width / 2, box.Top + box.Height / 2))) { selected.Add(item); continue; }
            // Include strokes whose ink lies mostly inside a concave outline even
            // if the bounding box center falls in empty space.
            if (item.Label != null) continue;
            double inside = 0, total = 0;
            for (int i = 1; i < item.Nodes.Count; i++)
            {
                var a = item.Nodes[i - 1].Center;
                var v = item.Nodes[i].Center - a;
                double length = v.Length;
                total += length;
                int steps = Math.Clamp((int)(length / 12) + 1, 1, 32);
                for (int k = 0; k < steps; k++)
                    if (Contains(a + v * ((k + .5) / steps))) inside += length / steps;
            }
            if (total > 0 && inside >= total * .6) selected.Add(item);
        }
        Measure();
    }
    void Measure()
    {
        var box = Rect.Empty;
        foreach (var item in selected) box.Union(item.Bounds);
        if (!box.IsEmpty) box.Inflate(8, 8);
        Selection = box;
    }
    public void Deselect()
    {
        if (selected.Count == 0) return;
        selected.Clear(); Measure(); Changed?.Invoke();
    }
    void TransformSelection(Matrix m, bool duplicate)
    {
        var originals = new HashSet<Stroke>(selected);
        selected.Clear();
        int count = strokes.Count;
        for (int index = 0; index < count; index++)
        {
            var old = strokes[index];
            if (!originals.Contains(old)) continue;
            var copy = old.Transform(m);
            Replace(duplicate ? strokes.Count : index, duplicate ? 0 : 1, copy);
            selected.Add(copy);
        }
        Measure();
    }
    public void Duplicate()
    {
        TransformSelection(new Matrix(1, 0, 0, 1, 20, 20), true);
        Commit(); Changed?.Invoke();
    }
    public void Delete()
    {
        for (int i = strokes.Count - 1; i >= 0; i--) if (selected.Contains(strokes[i])) Replace(i, 1);
        Commit(); Deselect();
    }
    public Stroke? TextAt(Point p) => strokes.LastOrDefault(s => s.Label != null && s.Bounds.Contains(p));
    public void SetText(Stroke? old, Point p, Style font, Label text)
    {
        if (string.IsNullOrWhiteSpace(text.Value))
        {
            if (old != null) Replace(strokes.IndexOf(old), 1);
        }
        else Replace(old == null ? strokes.Count : strokes.IndexOf(old), old == null ? 0 : 1, Stroke.Text(p, font, text));
        Commit(); Changed?.Invoke();
    }

    public void Clear()
    {
        Finish(); Deselect(); Temporary.Clear();
        if (strokes.Count > 0) Replace(0, strokes.Count);
        Commit(); Changed?.Invoke();
    }

    public void Undo() => Replay(undo, redo, true);
    public void Redo() => Replay(redo, undo, false);
    void Replay(Stack<List<Change>> from, Stack<List<Change>> to, bool reverse)
    {
        Finish(); Deselect();
        if (!from.TryPop(out var edit)) return;
        if (reverse) foreach (var c in edit.AsEnumerable().Reverse()) Apply(c.At, c.After.Length, c.Before);
        else foreach (var c in edit) Apply(c.At, c.Before.Length, c.After);
        to.Push(edit);
        Changed?.Invoke();
    }
}

public record Transient(Stroke Ink, long Start, int Lifetime)
{
    public double Alpha(long now)
    {
        double left = 1 - (now - Start) / (double)Lifetime;
        return Math.Clamp(Ink.Style.Tool == Tool.Laser ? left : left * 3, 0, 1);
    }
}
