using System.Windows;
using System.Windows.Media;

namespace penartis.Ink;

public enum Tool { Mouse, Pen, Highlighter, Eraser, PointEraser, Marker, Line, Arrow, Rectangle, Ellipse, Circle, Triangle, Lasso, Text, Laser, Fade, Spotlight, Region }
public enum Device { Mouse, Pen }
public readonly record struct Sample(Point Position, uint Time, uint Id, Device Device, double? Pressure);
public readonly record struct Node(Point Center, double Radius);
public record Style(Tool Tool, Color Color, double Width, double Opacity,
    double Minimum = 1, double Curve = 1, double Smoothing = .35, int Lifetime = 3000, bool Pressure = true, double Jitter = 0)
{
    public static double? Normalize(uint? pressure) =>
        pressure.HasValue ? Math.Min(1, pressure.Value / 1024d) : null;

    public static double Response(double pressure, double curve) => Math.Pow(
        double.IsFinite(pressure) ? Math.Clamp(pressure, 0, 1) : 0, double.IsFinite(curve) ? Math.Clamp(curve, .1, 5) : 1);
    public double Diameter(double? pressure) => Pressure && (Tool is Tool.Pen or Tool.Marker) && pressure is double p
        ? Minimum + (Width - Minimum) * Response(p, Curve)
        : Width;
}

public sealed partial class Stroke(Style style)
{
    readonly List<Sample> samples = [];
    readonly List<Node> nodes = [];
    public Style Style => style;
    public IReadOnlyList<Sample> Samples => samples;
    public IReadOnlyList<Node> Nodes => nodes;
    public Rect Bounds { get; private set; } = Rect.Empty;

    public bool Append(Sample sample)
    {
        samples.Add(sample);
        var point = sample.Position;
        if (nodes.Count > 0)
        {
            if (point == samples[^2].Position || (sample.Device == Device.Pen && (point - nodes[^1].Center).LengthSquared < style.Jitter * style.Jitter))
            {
                // Pressure can rise after initial contact without any pixel movement.
                if (nodes.Count != 1 || point != nodes[0].Center || sample.Pressure == null || style.Diameter(sample.Pressure) <= 2 * nodes[0].Radius) return false;
                var center = nodes[0].Center;
                nodes.Clear(); Add(center, style.Diameter(sample.Pressure) / 2);
                return true;
            }
            var delta = point - samples[^2].Position;
            // Stop filtering at sharp turns and limit the spatial lag even at high speed.
            bool corner = samples.Count > 2 &&
                Vector.Multiply(delta, samples[^2].Position - samples[^3].Position) <= 0;
            var offset = nodes[^1].Center - point;
            if (!corner && offset.Length > 0)
                point += offset * (style.Smoothing * Math.Min(.72, 1.5 / offset.Length));
        }
        var radius = style.Diameter(sample.Pressure) / 2;
        Add(point, radius);
        return true;
    }
    void Add(Point point, double radius)
    {
        nodes.Add(new(point, radius));
        Bounds = Rect.Union(Bounds, new Rect(point.X - radius, point.Y - radius, 2 * radius, 2 * radius));
    }

    public bool Hit(Point start, Point end, double radius)
    {
        var area = new Rect(start, end);
        area.Inflate(radius, radius);
        if (!area.IntersectsWith(Bounds)) return false;
        if (Label != null)
        {
            var box = Bounds;
            box.Inflate(radius, radius);
            return box.Contains(start) || box.Contains(end) || Crosses(start, end, box.TopLeft, box.TopRight) ||
                Crosses(start, end, box.TopRight, box.BottomRight) || Crosses(start, end, box.BottomRight, box.BottomLeft) ||
                Crosses(start, end, box.BottomLeft, box.TopLeft);
        }
        var a = nodes[0];
        foreach (var b in nodes)
        {
            var reach = radius + Math.Max(a.Radius, b.Radius);
            if (Distance(a.Center, start, end) <= reach || Distance(b.Center, start, end) <= reach ||
                Distance(start, a.Center, b.Center) <= reach || Distance(end, a.Center, b.Center) <= reach ||
                Crosses(a.Center, b.Center, start, end))
            {
                if (a.Radius == b.Radius || TaperTouches(a, b, start, end, radius)) return true;
            }
            a = b;
        }
        return false;
    }

    // On tapered edges the larger endpoint radius overestimates the contact.
    static bool TaperTouches(Node a, Node b, Point start, Point end, double radius)
    {
        double Gap(double t) => Distance(a.Center + t * (b.Center - a.Center), start, end) - radius - a.Radius - t * (b.Radius - a.Radius);
        if (Gap(0) <= 0 || Gap(1) <= 0) return true;
        double lo = 0, hi = 1;
        for (int j = 0; j < 30; j++)
        {
            var step = (hi - lo) / 3;
            if (Gap(lo + step) < Gap(hi - step)) hi -= step; else lo += step;
        }
        return Gap((lo + hi) / 2) <= 0;
    }
    static bool Crosses(Point a, Point b, Point c, Point d) =>
        Vector.CrossProduct(b - a, c - a) * Vector.CrossProduct(b - a, d - a) < 0 &&
        Vector.CrossProduct(d - c, a - c) * Vector.CrossProduct(d - c, b - c) < 0;

    public static double Distance(Point p, Point a, Point b)
    {
        var v = b - a;
        var t = v.LengthSquared == 0 ? 0 : Math.Clamp(Vector.Multiply(p - a, v) / v.LengthSquared, 0, 1);
        return (p - (a + t * v)).Length;
    }
}
