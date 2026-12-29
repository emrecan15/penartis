using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using penartis.Ink;
using penartis.Services;
using penartis.ViewModels;
using Xunit;
using Xunit.Abstractions;
using Style = penartis.Ink.Style;

namespace penartis.tests;

public class DrawingTests(ITestOutputHelper output)
{
    static readonly Style Pen = new(Tool.Pen, Colors.Crimson, 6, .7, Smoothing: 0);
    static Sample S(double x, double y) => new(new Point(x, y), 12, 1, Device.Pen, .6);
    static void Drag(Document d, Tool tool, double x, double y, double u, double v)
    {
        d.Begin(S(x, y), Pen with { Tool = tool });
        d.Move(S(u, v));
        d.Finish();
    }
    static Stroke Trace(params Point[] points) => Stroke.Path(Pen, points);

    [Fact]
    public void PartialEraseInterpolatesWidthAndReplaysOneGesture()
    {
        var d = new Document();
        d.Begin(S(0, 0) with { Pressure = 0 }, Pen);
        d.Move(S(120, 0) with { Pressure = 1 });
        d.Finish();
        var original = Assert.Single(d.Strokes);
        Drag(d, Tool.PointEraser, 60, -80, 60, 80);
        Assert.Equal(2, d.Strokes.Count);
        Assert.Equal(Pen, d.Strokes[0].Style);
        Assert.InRange(d.Strokes[0].Nodes[^1].Radius, 1.5, 1.8);
        Assert.InRange(d.Strokes[1].Nodes[0].Center.X, 64, 66);
        d.Undo(); Assert.Same(original, Assert.Single(d.Strokes));
        d.Redo(); Assert.Equal(2, d.Strokes.Count);
        Drag(d, Tool.Eraser, 100, 0, 99, 0);
        Assert.Single(d.Strokes);
    }

    [Theory]
    [InlineData(Tool.Highlighter)]
    [InlineData(Tool.Line)]
    [InlineData(Tool.Rectangle)]
    [InlineData(Tool.Ellipse)]
    public void FastCutLeavesNoBridge(Tool tool)
    {
        var d = new Document();
        Drag(d, tool, -200, -40, 200, 40);
        Drag(d, Tool.PointEraser, 0, -100, 0, 100);
        Assert.True(d.Strokes.Count >= 2);
        Assert.All(d.Strokes, s => Assert.False(s.Hit(new(0, -100), new(0, 100), 2)));
        d.Undo(); Assert.Single(d.Strokes);
    }
    [Fact]
    public void PointEraseRemovesDotsAndCancellationRestoresThem()
    {
        var d = new Document();
        Drag(d, Tool.Marker, 0, 0, 0, 0);
        d.Begin(S(0, 0), Pen with { Tool = Tool.PointEraser });
        Assert.Empty(d.Strokes);
        d.Finish(true);
        Assert.Single(d.Strokes);
    }

    [Fact]
    public void ClosedPolygonsAndLine()
    {
        Assert.Equal(Tool.Line, Shapes.Recognize(Trace(new(0, 0), new(50, 2), new(100, 0)))?.Style.Tool);
        Assert.Equal(Tool.Rectangle, Shapes.Recognize(Trace(new(0, 0), new(80, 40), new(60, 80), new(-20, 40), new(0, 0)))?.Style.Tool);
        Assert.Equal(Tool.Triangle, Shapes.Recognize(Trace(new(0, 0), new(50, 95), new(100, 0), new(3, 1)))?.Style.Tool);
    }

    [Theory]
    [InlineData(65, 65, Tool.Circle)]
    [InlineData(120, 52, Tool.Ellipse)]
    public void NoisyOval(int rx, int ry, Tool expected)
    {
        var ink = Trace(Enumerable.Range(0, 91).Select(i => new Point(rx * Math.Cos(i * Math.Tau / 90) + 2 * Math.Sin(i * 3),
            ry * Math.Sin(i * Math.Tau / 90) + Math.Cos(i * 5))).ToArray());
        Assert.Equal(expected, Shapes.Recognize(ink)?.Style.Tool);
    }

    [Fact]
    public void RejectsIncompleteAndHandwriting()
    {
        Assert.Null(Shapes.Recognize(Trace(new(0, 0), new(100, 0), new(100, 100), new(0, 100))));
        Assert.Null(Shapes.Recognize(Trace(new(0, 0), new(5, 20), new(12, 0), new(18, 20), new(24, 0))));
        Assert.Null(Shapes.Recognize(Trace(new(0, 0), new(20, 8), new(40, -19), new(70, 5), new(110, -10))));
        Assert.Null(Shapes.Recognize(Trace(new(0, 0), new(8, 8), new(3, 14), new(0, 0))));
    }
    [Fact]
    public void HoldToleratesDriftAndRestartsAfterMovement()
    {
        var h = new Hold(); h.Reset(new(0, 0), 100);
        for (int i = 1; i <= 10; i++) h.Observe(new(i % 4, -2), 100 + 50 * i);
        Assert.Equal(0, h.Remaining(600, 500));
        h.Observe(new(11, 0), 650);
        Assert.Equal(400, h.Remaining(750, 500));
    }

    [Fact]
    public void ConversionReplacesActiveInk()
    {
        var d = new Document();
        d.Begin(S(0, 0), Pen); d.Move(S(50, 1)); d.Move(S(100, 0));
        Assert.True(d.Recognize());
        d.Move(S(120, 0)); d.Finish();
        Assert.Equal(Tool.Line, Assert.Single(d.Strokes).Style.Tool);
        Assert.Equal(Pen.Opacity, d.Strokes[0].Style.Opacity);
        d.Undo(); Assert.Empty(d.Strokes);
    }
    [Fact]
    public void ConstrainAndCancel()
    {
        var circle = Shapes.Make(Pen with { Tool = Tool.Circle }, new(0, 0), new(-50, 35));
        Assert.Equal(circle.Bounds.Width, circle.Bounds.Height, 1);
        var line = Shapes.Make(Pen with { Tool = Tool.Arrow }, new(0, 0), new(50, 2), true);
        Assert.Equal(0, line.Nodes[1].Center.Y);
        var d = new Document();
        d.Begin(S(0, 0), Pen with { Tool = Tool.Rectangle }); d.Move(S(50, 50)); d.Finish(true);
        Assert.Empty(d.Strokes);
    }
    static void Select(Document d)
    {
        d.Begin(S(-20, -20), Pen with { Tool = Tool.Lasso });
        d.Move(S(200, -20)); d.Move(S(200, 180)); d.Move(S(-20, 180)); d.Finish();
    }
    [Fact]
    public void LassoMoveResizeDuplicateAndDelete()
    {
        var d = new Document();
        Drag(d, Tool.Pen, 0, 0, 80, 30);
        Drag(d, Tool.Rectangle, 30, 20, 90, 70);
        Drag(d, Tool.Marker, 400, 0, 440, 30);
        Select(d); Assert.Equal(2, d.Selected.Count);
        Drag(d, Tool.Lasso, 40, 30, 60, 40);
        Assert.Equal(new Point(20, 10), d.Strokes[0].Nodes[0].Center);
        var handle = d.Selection.BottomRight;
        Drag(d, Tool.Lasso, handle.X, handle.Y, handle.X + 100, handle.Y + 80);
        Assert.True(d.Strokes[0].Nodes[0].Radius > 2);
        Assert.Equal(.6, d.Strokes[0].Samples[0].Pressure);
        d.Duplicate(); Assert.Equal(5, d.Strokes.Count);
        d.Delete(); Assert.Equal(3, d.Strokes.Count);
        d.Undo(); Assert.Equal(5, d.Strokes.Count);
        d.Undo(); d.Undo(); d.Undo();
        Assert.Equal(new Point(), d.Strokes[0].Nodes[0].Center);
    }
    [Fact]
    public void BoardHistoryIsIndependent()
    {
        var w = new Workspace();
        Drag(w.Current, Tool.Pen, 0, 0, 100, 0);
        w.Switch(Board.White); Assert.Empty(w.Current.Strokes);
        Drag(w.Current, Tool.Line, 1, 1, 2, 10); w.Current.Undo();
        w.Switch(Board.Black); w.Current.Redo(); Assert.Empty(w.Current.Strokes);
        w.Switch(Board.Desktop); Assert.Single(w.Current.Strokes);
        w.Switch(Board.White); w.Current.Redo(); Assert.Equal(Tool.Line, Assert.Single(w.Current.Strokes).Style.Tool);
    }
    [Theory]
    [InlineData(Tool.Fade)]
    [InlineData(Tool.Laser)]
    public void TemporaryInkExpiresWithoutHistory(Tool tool)
    {
        var d = new Document();
        Drag(d, Tool.Pen, 0, 0, 10, 10);
        Drag(d, tool, 20, 20, 30, 30);
        var t = d.Temporary[^1];
        Assert.Equal(1, t.Alpha(t.Start));
        Assert.InRange(t.Alpha(t.Start + 2700), .01, .99);
        Assert.Equal(0, t.Alpha(t.Start + 3000));
        d.Undo(); Assert.Empty(d.Strokes);
    }
    [Fact]
    public void GhostRestoresAndPresetsRemainIndependent()
    {
        var t = new Tools(new());
        t.Select(Tool.Marker); t.Width = 23; t.Opacity = .38; t.ColorIndex = 4;
        t.Select(Tool.Line); t.Width = 6; t.Select(Tool.Marker);
        t.Ghost(); Assert.True(t.Hidden); Assert.False(t.Drawing);
        t.Ghost(); Assert.Equal(Tool.Marker, t.Current); Assert.Equal(23, t.Width); Assert.Equal(.38, t.Opacity); Assert.Equal(4, t.ColorIndex);
    }
    [Fact]
    public async Task TextHistoryAndTransparentExport()
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var d = new Document();
                var font = Pen with { Tool = Tool.Text, Width = 20 };
                d.SetText(null, new(10, 10), font, new("one", false, true));
                var old = Assert.Single(d.Strokes);
                d.SetText(old, new(10, 10), font, new("two\nlines", true, false));
                d.Undo(); Assert.Same(old, Assert.Single(d.Strokes));
                d.Redo(); Assert.True(d.Strokes[0].Label!.Bold);
                Drag(d, Tool.Line, 0, 100, 100, 100);
                Select(d); Assert.Equal(2, d.Selected.Count);
                var bmp = Capture.Transparent(d, new Rect(-50, -50, 300, 250));
                var pixel = new byte[4];
                bmp.CopyPixels(new Int32Rect(100, 150, 1, 1), pixel, 4, 0);
                Assert.InRange((int)pixel[3], 175, 181);
                bmp.CopyPixels(new Int32Rect(5, 5, 1, 1), pixel, 4, 0);
                Assert.Equal(0, pixel[3]);
                var host = new penartis.Rendering.CanvasHost { Clean = true };
                host.Measure(new Size(300, 250));
                host.Arrange(new Rect(0, 0, 300, 250));
                host.Update(d);
                d.Begin(S(50, 50), Pen with { Tool = Tool.Lasso });
                d.Move(S(70, 80)); host.Update(d);
                d.Move(S(90, 100)); host.Update(d);
                d.Finish(); host.Update(d);
                Assert.NotNull(d.TextAt(new(55, 65)));
                d.Undo(); host.Update(d);
                Assert.NotNull(d.TextAt(new(15, 15)));
                host.Detach();
                done.SetResult();
            }
            catch (Exception e) { done.SetException(e); }
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA); thread.Start();
        await done.Task.WaitAsync(TimeSpan.FromSeconds(15));
    }
    [Fact]
    public void ContinuousTrimReplaysOriginalAndFinalPieces()
    {
        var d = new Document();
        Drag(d, Tool.Line, -100, 0, 100, 0);
        var original = Assert.Single(d.Strokes);
        d.Begin(S(-25, 0), Pen with { Tool = Tool.PointEraser });
        for (int i = -24; i < 30; i++) d.Move(S(i, 0));
        d.Finish();
        var pieces = d.Strokes.ToArray();
        Assert.Equal(2, pieces.Length);
        Assert.InRange(pieces[1].Nodes[0].Center.X, 34.99, 35.01);
        d.Undo(); Assert.Same(original, Assert.Single(d.Strokes));
        d.Redo(); Assert.Equal(pieces, d.Strokes);
    }

    [Fact]
    public void JitterDuringHoldDoesNotSpoilALine()
    {
        var d = new Document();
        d.Begin(S(0, 0), Pen);
        for (int i = 1; i <= 40; i++) d.Move(S(3 * i, 0));
        for (int i = 0; i < 30; i++) d.Move(S(120 + i % 2, i % 3));
        Assert.True(d.Recognize());
        d.Finish();
        Assert.Equal(Tool.Line, Assert.Single(d.Strokes).Style.Tool);
    }

    [Fact]
    public void RegionSupportsNegativeCoordinatesAndCancel()
    {
        var d = new Document();
        var captured = Rect.Empty;
        d.Capture += area => captured = area;
        d.Begin(S(-100, -20), Pen with { Tool = Tool.Region });
        d.Move(S(50, 60)); d.Finish(true);
        Assert.True(captured.IsEmpty);
        Drag(d, Tool.Region, 50, 60, -100, -20);
        Assert.Equal(new Rect(-100, -20, 150, 80), captured);
        Assert.Empty(d.Strokes);
    }

    [Fact]
    public async Task RenderThreeThousandStrokesAndEncodePng()
    {
        var done = new TaskCompletionSource<double>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var d = new Document();
                for (int i = 0; i < 3000; i++)
                {
                    int x = (i % 75) * 24 + 3, y = (i / 75) * 24 + 3;
                    Drag(d, Tool.Line, x, y, x + 14, y + 14);
                }
                var timer = Stopwatch.StartNew();
                var image = Capture.Transparent(d, new Rect(0, 0, 1800, 960));
                var render = timer.Elapsed.TotalMilliseconds;
                var pixel = new byte[4];
                image.CopyPixels(new Int32Rect(1786, 946, 1, 1), pixel, 4, 0);
                Assert.True(pixel[3] > 0);
                string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"penartis-{Guid.NewGuid()}.png");
                try
                {
                    Capture.Save(image, file);
                    var bytes = System.IO.File.ReadAllBytes(file);
                    Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, bytes[..8]);
                }
                finally { System.IO.File.Delete(file); }
                done.SetResult(render);
            }
            catch (Exception error) { done.SetException(error); }
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA); thread.Start();
        var elapsed = await done.Task.WaitAsync(TimeSpan.FromSeconds(30));
        output.WriteLine($"3000x lines offscreen render {elapsed:F2} ms");
    }

    [Fact]
    public void IndexedWorkload()
    {
        var d = new Document();
        var timer = Stopwatch.StartNew();
        for (int i = 0; i < 3000; i++)
        {
            int x = (i % 75) * 24, y = (i / 75) * 24;
            d.Begin(S(x, y), Pen);
            for (int j = 1; j < 16; j++) d.Move(S(x + j, y + j % 4));
            d.Finish();
        }
        var drawing = timer.Elapsed.TotalMilliseconds;
        timer.Restart();
        Drag(d, Tool.PointEraser, 8, -10, 8, 960);
        double erase = timer.Elapsed.TotalMilliseconds;
        Assert.True(d.Strokes.Count > 3000);
        d.Undo(); Assert.Equal(3000, d.Strokes.Count);
        timer.Restart(); Select(d);
        output.WriteLine($"3000x16 samples {drawing:F2} ms, swept erase {erase:F2} ms, lasso {timer.Elapsed.TotalMilliseconds:F2} ms");
        Assert.NotEmpty(d.Selected);
    }
}
