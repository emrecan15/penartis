using System.Windows;

namespace penartis.Ink;

public static class Shapes
{
    public static bool IsShape(this Tool tool) => tool is >= Tool.Line and <= Tool.Triangle;
    public static Stroke Make(Style style, Point a, Point b, bool shift = false)
    {
        var d = b - a;
        if (style.Tool is Tool.Line or Tool.Arrow)
        {
            if (shift)
            {
                var angle = Math.Round(Math.Atan2(d.Y, d.X) * 4 / Math.PI) * Math.PI / 4;
                d = d.Length * new Vector(Math.Cos(angle), Math.Sin(angle));
                b = a + d;
            }
            if (style.Tool == Tool.Line || d.Length < 1) return Stroke.Path(style, [a, b]);
            var wing = d * Math.Min(.4, Math.Max(14, style.Width * 3) / d.Length);
            var side = new Vector(-wing.Y, wing.X) * .55;
            return Stroke.Path(style, [a, b, b - wing + side, b, b - wing - side]);
        }
        if (shift || style.Tool == Tool.Circle)
        {
            var n = Math.Max(Math.Abs(d.X), Math.Abs(d.Y));
            b = a + new Vector(Math.CopySign(n, d.X), Math.CopySign(n, d.Y));
        }
        var r = new Rect(a, b);
        if (style.Tool == Tool.Triangle) return Stroke.Path(style, [new(r.Left + r.Width / 2, r.Top), r.BottomRight, r.BottomLeft, new(r.Left + r.Width / 2, r.Top)]);
        if (style.Tool == Tool.Rectangle) return Stroke.Path(style, [r.TopLeft, r.TopRight, r.BottomRight, r.BottomLeft, r.TopLeft]);
        return Oval(style, new(r.Left + r.Width / 2, r.Top + r.Height / 2), new(r.Width / 2, 0), new(0, r.Height / 2));
    }
    static Stroke Oval(Style style, Point c, Vector x, Vector y)
    {
        int count = Math.Clamp((int)(Math.Sqrt(Math.Max(x.Length, y.Length)) * 10), 40, 512);
        count = (count + 3) / 4 * 4;
        return Stroke.Path(style, Enumerable.Range(0, count + 1).Select(i => c + Math.Cos(i * Math.Tau / count) * x + Math.Sin(i * Math.Tau / count) * y));
    }

    public static Stroke? Recognize(Stroke ink)
    {
        var p = ink.Nodes.Select(n => n.Center).ToList();
        // Hover-like jitter at the end of a hold must not inflate length or winding.
        if (p.Count < 3) return null;
        int end = p.Count - 1;
        while (end > 1 && (p[end - 1] - p[^1]).LengthSquared <= 36) end--;
        if (end < p.Count - 1) p.RemoveRange(end, p.Count - end - 1);
        if (p.Count < 3) return null;
        double length = 0;
        for (int i = 1; i < p.Count; i++) length += (p[i] - p[i - 1]).Length;
        double span = (p[^1] - p[0]).Length;
        var style = ink.Style;
        if (span >= 50 && length < span * 1.09 && p.All(q => Stroke.Distance(q, p[0], p[^1]) < Math.Max(3, span * .035)))
            return Make(style with { Tool = Tool.Line }, p[0], p[^1]);
        if (length < 115 || span > length * .055) return null;
        var a = p[0];
        var opposite = p.MaxBy(q => (q - a).LengthSquared);
        double size = (opposite - a).Length;
        if (size < 42) return null;

        // Recursively simplify the two arcs, then discard a mid-edge starting point.
        List<Point> vertices = [];
        void Reduce(int l, int r, int depth = 0)
        {
            if (vertices.Count > 10 || depth > 18) { vertices.Add(p[l]); return; }
            double error = size * .055;
            int split = -1;
            for (int i = l + 1; i < r; i++)
            {
                var gap = Stroke.Distance(p[i], p[l], p[r]);
                if (gap > error) { error = gap; split = i; }
            }
            if (split < 0) { vertices.Add(p[l]); return; }
            if (vertices.Count > 10) return;
            Reduce(l, split, depth + 1); Reduce(split, r, depth + 1);
        }
        p.Add(a);
        int far = p.IndexOf(opposite);
        Reduce(0, far); Reduce(far, p.Count - 1);
        if (vertices.Count >= 4 && Stroke.Distance(a, vertices[^1], vertices[1]) < size * .06) vertices.RemoveAt(0);
        if (vertices.Count is 3 or 4)
        {
            int n = vertices.Count;
            Vector Edge(int i) => vertices[(i + 1) % n] - vertices[i % n];
            var perimeter = Enumerable.Range(0, n).Sum(i => Edge(i).Length);
            if (length > perimeter * 1.15 || Enumerable.Range(0, n).Any(i => Edge(i).Length < size * .2)) return null;
            if (n == 3)
            {
                if (Math.Abs(Vector.CrossProduct(Edge(0), Edge(1))) < size * size * .22) return null;
                return Stroke.Path(style with { Tool = Tool.Triangle }, [.. vertices, vertices[0]]);
            }
            for (int i = 0; i < 4; i++) if (Math.Abs(Math.Abs(Vector.AngleBetween(Edge(i), Edge(i + 1))) - 90) > 17) return null;
            var x = (Edge(0) - Edge(2)) / 4;
            var y = new Vector(-x.Y, x.X);
            y *= Vector.Multiply(y, (Edge(1) - Edge(3)) / 4) / y.LengthSquared;
            var c = new Point(vertices.Average(q => q.X), vertices.Average(q => q.Y));
            return Stroke.Path(style with { Tool = Tool.Rectangle }, [c - x - y, c + x - y, c + x + y, c - x + y, c - x - y]);
        }
        if (p.Count < 13) return null;
        // Estimate the major axis from arc-length weighted second moments.
        // Weighting by distance keeps slow, densely sampled corners from biasing rotation.
        var center = new Point((p.Max(q => q.X) + p.Min(q => q.X)) / 2, (p.Max(q => q.Y) + p.Min(q => q.Y)) / 2);
        double xx = 0, xy = 0, yy = 0;
        for (int i = 1; i < p.Count; i++)
        {
            var edge = p[i] - p[i - 1];
            var m = p[i - 1] + edge * .5 - center;
            double weight = edge.Length;
            xx += m.X * m.X * weight; xy += m.X * m.Y * weight; yy += m.Y * m.Y * weight;
        }
        double angle = .5 * Math.Atan2(2 * xy, xx - yy);
        var axis = new Vector(Math.Cos(angle), Math.Sin(angle));
        var normal = new Vector(-axis.Y, axis.X);
        double rx = 0, ry = 0;
        foreach (var q in p)
        {
            rx = Math.Max(rx, Math.Abs((q - center) * axis));
            ry = Math.Max(ry, Math.Abs((q - center) * normal));
        }
        if (Math.Min(rx, ry) < 15 || Math.Min(rx, ry) < .22 * Math.Max(rx, ry)) return null;
        double winding = 0, travel = 0, errorSum = 0;
        Vector Unit(Point q) => new(((q - center) * axis) / rx, ((q - center) * normal) / ry);
        for (int i = 1; i < p.Count; i++)
        {
            var v = Unit(p[i]);
            double error = Math.Abs(v.Length - 1);
            if (error > .21) return null;
            errorSum += error;
            double turn = Vector.AngleBetween(Unit(p[i - 1]), v);
            winding += turn; travel += Math.Abs(turn);
        }
        if (!double.IsFinite(winding) || Math.Abs(winding) < 350 || travel > 425 || errorSum / p.Count > .08) return null;
        bool circle = Math.Abs(rx - ry) < .12 * Math.Max(rx, ry);
        if (circle) rx = ry = (rx + ry) / 2;
        return Oval(style with { Tool = circle ? Tool.Circle : Tool.Ellipse }, center, axis * rx, normal * ry);
    }
}

public sealed class Hold
{
    Point anchor;
    long since;
    public void Reset(Point p, long now) { anchor = p; since = now; }
    public void Observe(Point p, long now) { if ((p - anchor).LengthSquared > 36) Reset(p, now); }
    public long Remaining(long now, int delay) => Math.Max(0, since + delay - now);
}
