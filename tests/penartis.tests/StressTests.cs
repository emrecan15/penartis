using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using penartis.Ink;
using penartis.Rendering;
using Xunit;
using Xunit.Abstractions;
using Style = penartis.Ink.Style;

namespace penartis.tests;

[CollectionDefinition("Stress", DisableParallelization = true)]
public class StressCollection { }

[Collection("Stress")]
public class StressTests(ITestOutputHelper log)
{
    [Theory]
    [InlineData(1000)]
    [InlineData(3000)]
    [InlineData(10000)]
    public async Task MixedSession(int count)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                int rounds = int.TryParse(Environment.GetEnvironmentVariable("PENARTIS_STRESS_ROUNDS"), out int n) ? Math.Clamp(n, 1, 12) : 1;
                for (int i = 0; i < rounds; i++) Run(count);
                done.SetResult();
            }
            catch (Exception e) { done.SetException(e); }
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await done.Task.WaitAsync(TimeSpan.FromMinutes(3));
    }

    void Run(int count)
    {
        using var process = Process.GetCurrentProcess();
        var host = new CanvasHost();
        var workspace = new Workspace();
        var d = workspace.Current;
        host.Measure(new Size(1600, 1000)); host.Arrange(new Rect(0, 0, 1600, 1000)); host.Update(d);
        var target = new RenderTargetBitmap(1600, 1000, 96, 96, PixelFormats.Pbgra32);
        var pen = new Style(Tool.Pen, Colors.Indigo, 3, 1);
        Sample At(double x, double y, double pressure = .6) => new(new Point(x, y), 1, 1, Device.Pen, pressure);
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        var timer = Stopwatch.StartNew();
        for (int i = 0; i < count; i++)
        {
            int x = 16 * (i % 100) + 2, y = 10 * (i / 100) + 4;
            var tool = (i % 20) switch { 0 => Tool.Text, 1 => Tool.Rectangle, 2 => Tool.Ellipse, 3 or 4 => Tool.Highlighter, _ => Tool.Pen };
            if (tool == Tool.Text)
            {
                d.SetText(null, new(x, y - 4), pen with { Tool = tool, Width = 8 }, new("hi", false, false)); continue;
            }
            d.Begin(At(x, y, .1), pen with { Tool = tool, Opacity = tool == Tool.Highlighter ? .35 : 1 });
            if (tool.IsShape()) d.Move(At(x + 11, y + 4));
            else for (int j = 1; j <= 16; j++)
            {
                d.Move(At(x + j * .7, y + 2 * Math.Sin(j * .5), j / 16d));
                if (i % 10 == 9 && j % 4 == 0) host.Update(d);
            }
            d.Finish();
        }
        double build = timer.Elapsed.TotalMilliseconds;
        timer.Restart(); host.Update(d); target.Render(host);
        double render = timer.Elapsed.TotalMilliseconds;
        Assert.Equal(count, d.Strokes.Count);
        var pixel = new byte[4];
        target.CopyPixels(new Int32Rect(1586, (count / 100 - 1) * 10 + 4, 1, 1), pixel, 4, 0);
        Assert.True(pixel[3] > 0);
        timer.Restart();
        var lasso = pen with { Tool = Tool.Lasso };
        d.Begin(At(-4, -4), lasso);
        d.Move(At(1200, -4)); d.Move(At(1200, 1010)); d.Move(At(-4, 1010)); d.Finish();
        Assert.True(d.Selected.Count >= count * .7);
        d.Begin(At(200, 30), lasso); d.Move(At(210, 34)); host.Update(d); d.Finish(); host.Update(d);
        var q = d.Selection.BottomRight;
        d.Begin(At(q.X, q.Y), lasso); d.Move(At(q.X * .95, q.Y * .95)); host.Update(d); d.Finish(); host.Update(d);
        double transform = timer.Elapsed.TotalMilliseconds;
        timer.Restart();
        for (int i = 0; i < 6; i++)
        {
            d.Begin(At(50 + 150 * i, 0), pen with { Tool = Tool.PointEraser });
            d.Move(At(50 + 150 * i, 1000)); d.Finish(); host.Update(d);
        }
        double erase = timer.Elapsed.TotalMilliseconds;
        for (int i = 0; i < 3; i++)
        {
            d.Undo(); host.Update(d); d.Redo(); host.Update(d);
            workspace.Switch(Board.White); host.Update(workspace.Current);
            workspace.Switch(Board.Desktop); host.Update(d);
            d.Clear(); host.Update(d); Assert.Empty(d.Strokes); d.Undo(); host.Update(d); Assert.NotEmpty(d.Strokes);
        }
        target.Clear(); target.Render(host);
        host.Detach();
        process.Refresh();
        log.WriteLine($"stress {count}: build+live {build:F1}, flush+render {render:F1}, transforms {transform:F1}, erase {erase:F1} ms; allocated {(GC.GetAllocatedBytesForCurrentThread() - allocated) / 1048576d:F1} MiB, private {process.PrivateMemorySize64 / 1048576d:F1} MiB, handles {process.HandleCount}");
    }
}
