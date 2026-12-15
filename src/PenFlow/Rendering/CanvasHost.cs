using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using PenFlow.Ink;

namespace PenFlow.Rendering;

public sealed class CanvasHost : FrameworkElement
{
    readonly VisualCollection children;
    readonly ContainerVisual scene = new();
    readonly ContainerVisual completed = new();
    readonly ConditionalWeakTable<Stroke, DrawingVisual> cache = new();
    ContainerVisual? live;
    Stroke? current;
    DrawingVisual? tail;
    int offset;
    long revision = -1;

    public CanvasHost()
    {
        children = new(this) { scene };
        scene.Children.Add(completed);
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
        if (revision != doc.Revision)
        {
            var list = completed.Children;
            // The common append path leaves every previously committed visual untouched.
            if (doc.Revision == revision + 1 && list.Count + 1 == doc.Strokes.Count &&
                (list.Count == 0 || list[^1] == cache.GetValue(doc.Strokes[^2], Bake)))
                list.Add(cache.GetValue(doc.Strokes[^1], Bake));
            else
            {
                list.Clear();
                foreach (var stroke in doc.Strokes) list.Add(cache.GetValue(stroke, Bake));
            }
            revision = doc.Revision;
        }
        if (current == null) return;
        if (live == null)
        {
            live = new() { Opacity = current.Style.Opacity };
            scene.Children.Add(live);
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

    static DrawingVisual Bake(Stroke stroke)
    {
        var visual = new DrawingVisual { Opacity = stroke.Style.Opacity };
        Draw(visual, stroke, 0, stroke.Nodes.Count);
        return visual;
    }

    static void Draw(DrawingVisual visual, Stroke stroke, int start, int end)
    {
        var brush = new SolidColorBrush(stroke.Style.Color);
        brush.Freeze();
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
