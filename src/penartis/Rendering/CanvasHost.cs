using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using penartis.Ink;

namespace penartis.Rendering;

public sealed class CanvasHost : FrameworkElement
{
    readonly VisualCollection children;
    readonly ContainerVisual scene = new();
    readonly ContainerVisual completed = new();
    // History owns the stroke data. Only attached visuals need a strong reference.
    readonly ConditionalWeakTable<Stroke, WeakReference<DrawingVisual>> cache = new();
    readonly Dictionary<Color, SolidColorBrush> brushes = new();
    bool hudVisible;
    DrawingVisual VisualFor(Stroke stroke)
    {
        if (cache.TryGetValue(stroke, out var reference) && reference.TryGetTarget(out var existing)) return existing;
        var visual = Bake(stroke);
        if (reference == null) cache.Add(stroke, new(visual));
        else reference.SetTarget(visual);
        return visual;
    }
    ContainerVisual? live;
    Stroke? current;
    DrawingVisual? tail;
    int offset;
    Document? bound;
    readonly ContainerVisual temporary = new();
    readonly DrawingVisual hud = new();
    readonly Queue<(int At, int Count, Stroke[] After)> edits = new();
    readonly HashSet<Stroke> transformed = [];
    readonly MatrixTransform selectionTransform = new();
    public Rect Viewport { get; set; }
    public Point? Pointer { get; set; }
    public Ink.Style? CursorStyle { get; set; }
    public bool Clean { get; set; }
    public void Detach()
    {
        if (bound != null) bound.Spliced -= Splice;
        bound = null;
        edits.Clear();
        completed.Children.Clear();
    }
    void Splice(int at, int count, Stroke[] after) => edits.Enqueue((at, count, after));

    // Keep geometry preparation out of pointer handlers, even when one message
    // delivers a large batch of coalesced samples.
    void ApplyEdits()
    {
        var list = completed.Children;
        while (edits.TryDequeue(out var change))
        {
            int at = change.At;
            if (change.Count == 1 && change.After.Length == 1)
            {
                list[at] = null;
                list[at] = VisualFor(change.After[0]);
                continue;
            }
            if (change.Count > 0) list.RemoveRange(at, change.Count);
            foreach (var s in change.After) list.Insert(at++, VisualFor(s));
        }
    }
    void Sync(Document doc)
    {
        if (bound != doc)
        {
            Detach();
            foreach (var item in doc.Strokes) completed.Children.Add(VisualFor(item));
            bound = doc;
            doc.Spliced += Splice;
        }
        ApplyEdits();
        if (doc.Preview.IsIdentity)
        {
            foreach (var old in transformed) VisualFor(old).Transform = null;
            transformed.Clear();
        }
        else
        {
            selectionTransform.Matrix = doc.Preview;
            if (transformed.Count == 0) foreach (var s in doc.Selected)
            {
                VisualFor(s).Transform = selectionTransform;
                transformed.Add(s);
            }
        }
        var now = Environment.TickCount64;
        if (temporary.Children.Count > 0 || doc.Temporary.Count > 0)
        {
            int i = 0;
            var visuals = temporary.Children;
            foreach (var t in doc.Temporary)
            {
                var visual = VisualFor(t.Ink);
                visual.Opacity = t.Alpha(now) * t.Ink.Style.Opacity;
                while (i < visuals.Count && visuals[i] != visual) visuals.RemoveAt(i);
                if (i == visuals.Count) visuals.Add(visual);
                i++;
            }
            if (i < visuals.Count) visuals.RemoveRange(i, visuals.Count - i);
        }
        var show = !Clean && (!doc.Selection.IsEmpty || doc.Path.Count != 0 || !doc.Region.IsEmpty || CursorStyle != null);
        if (!show && !hudVisible) return;
        hudVisible = show;
        using var dc = hud.RenderOpen();
        if (!show) return;
        var border = new Pen(Brushes.DodgerBlue, 2) { DashStyle = DashStyles.Dash };
        if (!doc.Selection.IsEmpty)
        {
            var r = Rect.Transform(doc.Selection, doc.Preview);
            dc.DrawRectangle(null, border, r);
            foreach (var p in new[] { r.TopLeft, r.TopRight, r.BottomLeft, r.BottomRight })
                dc.DrawEllipse(Brushes.White, new Pen(Brushes.DodgerBlue, 2), p, 6, 6);
        }
        if (doc.Path.Count > 1)
        {
            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                ctx.BeginFigure(doc.Path[0], false, true);
                for (int i = 1; i < doc.Path.Count; i++) ctx.LineTo(doc.Path[i], true, false);
            }
            dc.DrawGeometry(null, border, g);
        }
        if (!doc.Region.IsEmpty) dc.DrawRectangle(null, border, doc.Region);
        if (Pointer is not Point pos || CursorStyle is not { } style) return;
        var radius = style.Width / 2;
        if (style.Tool is Tool.Eraser or Tool.PointEraser)
        {
            dc.DrawEllipse(null, new Pen(Brushes.Black, 3), pos, radius, radius);
            dc.DrawEllipse(null, new Pen(Brushes.White, 1.5), pos, radius, radius);
        }
        if (style.Tool == Tool.Spotlight && !Viewport.IsEmpty)
        {
            var dim = new SolidColorBrush(Colors.Black) { Opacity = style.Opacity };
            dc.DrawGeometry(dim, null, new CombinedGeometry(GeometryCombineMode.Exclude,
                new RectangleGeometry(Viewport), new EllipseGeometry(pos, radius, radius)));
        }
    }

    public CanvasHost()
    {
        children = new(this) { scene };
        scene.Children.Add(completed);
        scene.Children.Add(temporary);
        scene.Children.Add(hud);
        IsHitTestVisible = false;
    }
    protected override int VisualChildrenCount => children.Count;
    protected override Visual GetVisualChild(int index) => children[index];

    public static Matrix TransformFor(double left, double top, double scale) =>
        new(1 / scale, 0, 0, 1 / scale, -left / scale, -top / scale);

    public void SetViewport(double left, double top, double scale) =>
        scene.Transform = new MatrixTransform(TransformFor(left, top, scale));

    public void Update(Document doc)
    {
        if (current != doc.Active)
        {
            if (live != null) scene.Children.Remove(live);
            current = doc.Active;
            live = null;
            offset = 0;
        }
        Sync(doc);
        if (current == null) return;
        if (live == null)
        {
            live = new() { Opacity = current.Style.Opacity };
            scene.Children.Insert(1, live);
            tail = new();
            live.Children.Add(tail);
        }
        int count = current.Nodes.Count;
        while (count - offset > 48)
        {
            Draw(tail!, current, offset, offset + 48);
            offset += 48;
            tail = new();
            live.Children.Add(tail);
        }
        Draw(tail!, current, offset, count);
    }

    DrawingVisual Bake(Stroke stroke)
    {
        var visual = new DrawingVisual { Opacity = stroke.Style.Opacity };
        if (stroke.Label is { } label)
        {
            using var dc = visual.RenderOpen();
            dc.DrawText(label.Format(stroke.Style), stroke.Bounds.TopLeft);
        }
        else Draw(visual, stroke, 0, stroke.Nodes.Count);
        return visual;
    }

    void Draw(DrawingVisual visual, Stroke stroke, int start, int end)
    {
        if (!brushes.TryGetValue(stroke.Style.Color, out var brush))
        {
            if (brushes.Count >= 64) brushes.Clear();
            brush = new SolidColorBrush(stroke.Style.Color);
            brush.Freeze(); brushes.Add(stroke.Style.Color, brush);
        }
        var geometry = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var g = geometry.Open())
        {
            for (int i = start; i < end; i++)
            {
                Node b = stroke.Nodes[i];
                var x = new Vector(b.Radius, 0);
                var size = new Size(b.Radius, b.Radius);
                g.BeginFigure(b.Center - x, true, true);
                g.ArcTo(b.Center + x, size, 0, false, SweepDirection.Clockwise, true, true);
                g.ArcTo(b.Center - x, size, 0, false, SweepDirection.Clockwise, true, true);
                if (i == 0) continue;
                var a = stroke.Nodes[i - 1];
                var d = b.Center - a.Center;
                if (d.LengthSquared < .000001) continue;
                d.Normalize();
                var n = new Vector(-d.Y, d.X);
                g.BeginFigure(a.Center - n * a.Radius, true, true);
                g.LineTo(b.Center - n * b.Radius, true, true);
                g.LineTo(b.Center + n * b.Radius, true, true);
                g.LineTo(a.Center + n * a.Radius, true, true);
            }
        }
        geometry.Freeze();
        using var dc = visual.RenderOpen();
        dc.DrawGeometry(brush, null, geometry);
    }
}
