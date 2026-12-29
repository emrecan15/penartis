using System.Windows;
using System.Windows.Media;
using System.Globalization;

namespace penartis.Ink;

public record Label(string Value, bool Bold, bool Italic)
{
    public FormattedText Format(Style style) => new(Value, CultureInfo.CurrentCulture,
        FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"),
        Italic ? FontStyles.Italic : FontStyles.Normal, Bold ? FontWeights.Bold : FontWeights.Normal,
        FontStretches.Normal), style.Width, new SolidColorBrush(style.Color), 1);
}

public sealed partial class Stroke
{
    public Label? Label { get; private set; }
    public static Stroke Text(Point origin, Style style, Label label)
    {
        var formatted = label.Format(style);
        var result = new Stroke(style) { Label = label, Bounds = new(origin, new Size(formatted.WidthIncludingTrailingWhitespace, formatted.Height)) };
        result.nodes.Add(new(origin, 0));
        return result;
    }
    public static Stroke Path(Style style, IEnumerable<Point> points)
    {
        var stroke = new Stroke(style);
        foreach (var p in points) stroke.Add(p, style.Width / 2);
        return stroke;
    }
    public Stroke Transform(Matrix m)
    {
        double scale = Math.Sqrt(Math.Abs(m.Determinant));
        var changed = style with { Width = style.Width * scale, Minimum = style.Minimum * scale };
        if (Label != null) return Text(m.Transform(Bounds.TopLeft), changed, Label);
        var copy = new Stroke(changed);
        copy.samples.EnsureCapacity(samples.Count);
        copy.nodes.EnsureCapacity(nodes.Count);
        foreach (var n in nodes) copy.Add(m.Transform(n.Center), n.Radius * scale);
        foreach (var s in samples) copy.samples.Add(s with { Position = m.Transform(s.Position) });
        return copy;
    }

    // The distance to the swept eraser minus interpolated radius is convex along each edge.
    // Locate the two boundaries even when neither sample lies inside the erased interval.
    public IReadOnlyList<Stroke> Cut(Point start, Point end, double radius)
    {
        if (!Hit(start, end, radius)) return [this];
        if (Label != null || nodes.Count == 1) return [];
        List<Stroke> pieces = [];
        Stroke? part = null;
        int source = 0;
        void Keep(Node n)
        {
            if (part == null) { part = new(style); pieces.Add(part); }
            if (part.nodes.Count > 0 && (part.nodes[^1].Center - n.Center).LengthSquared < 1e-8) return;
            part.Add(n.Center, n.Radius);
            if (samples.Count > 0)
            {
                // Preserve the device and pressure of the nearest original sample.
                while (source + 1 < samples.Count &&
                    (samples[source + 1].Position - n.Center).LengthSquared <= (samples[source].Position - n.Center).LengthSquared) source++;
                var raw = samples[source];
                part.samples.Add(raw with
                {
                    Position = n.Center,
                    Pressure = raw.Pressure.HasValue && style.Pressure && (style.Tool is Tool.Pen or Tool.Marker) && style.Width > style.Minimum ?
                    Math.Pow(Math.Clamp((2 * n.Radius - style.Minimum) / (style.Width - style.Minimum), 0, 1), 1 / style.Curve) : raw.Pressure
                });
            }
        }
        bool touched = false;
        for (int i = 1; i < nodes.Count; i++)
        {
            Node a = nodes[i - 1], b = nodes[i];
            Node At(double t) => new(a.Center + t * (b.Center - a.Center), a.Radius + t * (b.Radius - a.Radius));
            double Gap(double t) { var n = At(t); return Distance(n.Center, start, end) - radius - n.Radius; }
            var box = new Rect(a.Center, b.Center);
            double reach = radius + Math.Max(a.Radius, b.Radius);
            box.Inflate(reach, reach);
            if (!box.IntersectsWith(new Rect(start, end))) { Keep(a); Keep(b); continue; }
            double lo = 0, hi = 1;
            for (int j = 0; j < 28; j++)
            {
                double d = (hi - lo) / 3;
                if (Gap(lo + d) < Gap(hi - d)) hi -= d; else lo += d;
            }
            double mid = (lo + hi) / 2;
            if (Gap(mid) >= 0) { Keep(a); Keep(b); continue; }
            touched = true;
            Node Boundary(double outside)
            {
                double inside = mid;
                for (int j = 0; j < 22; j++)
                {
                    double t = (inside + outside) / 2;
                    if (Gap(t) < 0) inside = t; else outside = t;
                }
                return At(outside);
            }
            if (Gap(0) > 0) { Keep(a); Keep(Boundary(0)); }
            part = null;
            if (Gap(1) > 0) { Keep(Boundary(1)); Keep(b); }
        }
        return touched ? pieces : [this];
    }
}

internal sealed class SpatialIndex
{
    readonly Dictionary<(int, int), HashSet<Stroke>> cells = [];
    static IEnumerable<(int, int)> Keys(Rect r)
    {
        for (int x = (int)Math.Floor(r.Left / 256); x <= Math.Floor(r.Right / 256); x++)
            for (int y = (int)Math.Floor(r.Top / 256); y <= Math.Floor(r.Bottom / 256); y++) yield return (x, y);
    }
    public void Add(Stroke s)
    {
        foreach (var key in Keys(s.Bounds))
        {
            if (!cells.TryGetValue(key, out var set)) cells[key] = set = [];
            set.Add(s);
        }
    }
    public void Remove(Stroke s)
    {
        foreach (var key in Keys(s.Bounds))
        {
            var set = cells[key];
            set.Remove(s);
            if (set.Count == 0) cells.Remove(key);
        }
    }
    public HashSet<Stroke> Query(Rect area)
    {
        HashSet<Stroke> hits = [];
        foreach (var key in Keys(area))
            if (cells.TryGetValue(key, out var set))
                foreach (var s in set) if (s.Bounds.IntersectsWith(area)) hits.Add(s);
        return hits;
    }
}
