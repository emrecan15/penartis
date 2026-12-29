using System.Windows;
using System.Windows.Media;
using penartis.Ink;
using penartis.Rendering;
using penartis.ViewModels;
using Xunit;
using Style = penartis.Ink.Style;

namespace penartis.tests;

public class InkTests
{
    static readonly Style Pen = new(Tool.Pen, Colors.Red, 9, 1);
    static readonly Style Eraser = Pen with { Tool = Tool.Eraser, Width = 4 };
    static Sample At(double x, double y = 0, uint id = 1) => new(new(x, y), 123, id, Device.Pen, .5);
    readonly Document doc = new();

    void Dot(int x)
    {
        doc.Begin(At(x), Pen);
        doc.Finish();
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(512, .5)]
    [InlineData(1024, 1)]
    [InlineData(5000, 1)]
    public void Pressure(uint raw, double expected) => Assert.Equal(expected, Style.Normalize(raw));

    [Fact]
    public void MouseAndCurve()
    {
        Assert.Null(Style.Normalize(null));
        Assert.Equal(9, Pen.Diameter(null));
        Assert.Equal(1, Pen.Diameter(0));
        Assert.Equal(3, (Pen with { Curve = 2 }).Diameter(.5));
        Assert.Equal(9, (Pen with { Tool = Tool.Highlighter }).Diameter(0));
    }

    [Fact]
    public void DotKeepsRawDuplicates()
    {
        doc.Begin(At(-5), Pen);
        doc.Move(At(-5) with { Time = 124 });
        doc.Finish();
        var s = Assert.Single(doc.Strokes);
        Assert.Equal(2, s.Samples.Count);
        Assert.Equal(2.5, Assert.Single(s.Nodes).Radius);
        Assert.True(s.Hit(new(-5, 0), new(-5, 0), 0));
        Assert.False(s.Hit(new(-8, 0), new(-8, 0), 0));
    }

    [Fact]
    public void ShortStrokeSurvives()
    {
        var s = new Stroke(Pen);
        s.Append(At(0));
        s.Append(At(.1));
        Assert.InRange(s.Nodes[1].Center.X, .01, .099);
        Assert.Equal(.1, s.Samples[1].Position.X);
    }

    [Fact]
    public void SmoothingIsOptionalAndBounded()
    {
        foreach (var level in new[] { 0d, 1d })
        {
            var s = new Stroke(Pen with { Smoothing = level });
            s.Append(At(0));
            s.Append(At(1));
            s.Append(At(200));
            Assert.Equal(level == 0 ? 1 : .28, s.Nodes[1].Center.X, 5);
            Assert.InRange(s.Nodes[2].Center.X, 198.5, 200);
            s.Append(At(200, 50));
            Assert.Equal(new Point(200, 50), s.Nodes[^1].Center);
        }
    }

    [Fact]
    public void InterruptionCannotBridgeContacts()
    {
        doc.Begin(At(0), Pen);
        doc.Move(At(40, id: 2));
        doc.Move(At(60) with { Device = Device.Mouse });
        doc.Finish();
        doc.Move(At(100));
        Dot(500);
        Assert.Equal(2, doc.Strokes.Count);
        Assert.All(doc.Strokes, s => Assert.Single(s.Nodes));
    }

    [Fact]
    public void SweptEraserCrossesLongSegment()
    {
        doc.Begin(At(-100), Pen);
        doc.Move(At(100));
        doc.Finish();
        doc.Begin(At(0, -100), Eraser);
        doc.Move(At(0, 100));
        doc.Finish();
        Assert.Empty(doc.Strokes);
        doc.Undo();
        Assert.Single(doc.Strokes);
    }

    [Fact]
    public void DragIsOneOrderedUndoAndClearRestoresOrder()
    {
        foreach (int x in new[] { 50, 0, 100, 200 }) Dot(x);
        var original = doc.Strokes.ToArray();
        doc.Begin(At(-10), Eraser);
        doc.Move(At(2));
        doc.Move(At(110));
        doc.Finish();
        Assert.Same(original[3], Assert.Single(doc.Strokes));
        doc.Undo();
        Assert.Equal(original, doc.Strokes);
        doc.Redo();
        Assert.Single(doc.Strokes);
        doc.Undo();
        doc.Clear();
        Assert.Empty(doc.Strokes);
        doc.Undo();
        Assert.Equal(original, doc.Strokes);
        doc.Redo();
        Assert.Empty(doc.Strokes);
    }

    [Fact]
    public void NewStrokeInvalidatesRedo()
    {
        Dot(5);
        doc.Undo();
        Dot(10);
        doc.Redo();
        Assert.Equal(10, Assert.Single(doc.Strokes).Nodes[0].Center.X);
    }

    [Fact]
    public void NegativeMonitorOriginScalesToDips()
    {
        var matrix = CanvasHost.TransformFor(-1920, -90, 1.5);
        Assert.Equal(new Point(100, 60), matrix.Transform(new Point(-1770, 0)));
        matrix.Invert();
        Assert.Equal(new Point(-1770, 0), matrix.Transform(new Point(100, 60)));
    }

    [Fact]
    public void VisibilityAndToolSettings()
    {
        var tools = new Tools(new());
        Assert.False(tools.Drawing);
        tools.Toggle();
        var initial = tools.Snapshot();
        tools.Select(Tool.Highlighter);
        tools.Width = 37;
        tools.Opacity = .4;
        tools.Visibility();
        Assert.True(tools.Hidden);
        Assert.False(tools.Drawing);
        tools.Toggle();
        Assert.False(tools.Hidden);
        Assert.Equal(37, tools.Width);
        Assert.Equal(.4, tools.Opacity);
        tools.Select(Tool.Pen);
        Assert.Equal(initial, tools.Snapshot());
    }

    [Fact]
    public void SegmentDistanceClampsToEndpoints()
    {
        Assert.Equal(5, Stroke.Distance(new(3, 4), new(), new()));
        Assert.Equal(5, Stroke.Distance(new(13, 4), new(), new(10, 0)));
        Assert.Equal(4, Stroke.Distance(new(3, 4), new(), new(10, 0)));
    }

    [Fact]
    public void ManyStrokesSurviveClearAndReplay()
    {
        for (int i = 0; i < 3000; i++) Dot(i);
        doc.Clear();
        doc.Undo();
        Assert.Equal(3000, doc.Strokes.Count);
        Assert.Equal(2999, doc.Strokes[^1].Samples[0].Position.X);
    }
}
