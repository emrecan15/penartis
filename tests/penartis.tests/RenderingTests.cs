using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using penartis.Ink;
using penartis.Rendering;
using Xunit;

namespace penartis.tests;

public class RenderingTests
{
    [Fact]
    public async Task OverlappingChunksKeepOpacityAcrossRapidCommits()
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var host = new CanvasHost();
                host.Measure(new Size(100, 100));
                host.Arrange(new Rect(0, 0, 100, 100));
                var doc = new Document();
                var marker = new Ink.Style(Tool.Highlighter, Colors.Yellow, 12, .4);
                Sample At(int x, int y) => new(new Point(x, y), 0, 1, Device.Pen, 1);
                byte Alpha(int y)
                {
                    var image = new RenderTargetBitmap(100, 100, 96, 96, PixelFormats.Pbgra32);
                    image.Render(host);
                    var pixel = new byte[4];
                    image.CopyPixels(new Int32Rect(50, y, 1, 1), pixel, 4, 0);
                    return pixel[3];
                }
                doc.Begin(At(10, 20), marker);
                for (int i = 11; i <= 90; i++) doc.Move(At(i, 20));
                for (int i = 89; i >= 10; i--) doc.Move(At(i, 20));
                host.Update(doc);
                Assert.InRange((int)Alpha(20), 100, 104);
                doc.Finish();
                doc.Begin(At(50, 60), marker);
                host.Update(doc);
                Assert.InRange((int)Alpha(20), 100, 104);
                Assert.InRange((int)Alpha(60), 100, 104);
                doc.Finish();
                doc.Clear();
                host.Update(doc);
                Assert.Equal(0, Alpha(20));
                doc.Undo();
                host.Update(doc);
                Assert.InRange((int)Alpha(60), 100, 104);
                done.SetResult();
            }
            catch (Exception error) { done.SetException(error); }
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await done.Task.WaitAsync(TimeSpan.FromSeconds(15));
    }
}
