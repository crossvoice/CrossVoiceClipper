using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.UiRender;

/// <summary>«--moment-frame cut.mp4 out.png»: n2.14, a prepared moment shows its first picture before «Reproducir». The Desktop's
/// player (a WPF <see cref="MediaPlayer"/> drawn by a <see cref="VideoDrawing"/>) opens a real cut and is prepared as the deck prepares
/// it, paused at the start through <see cref="DeckPanel.ShowFirstFrame"/>; the drawing is rendered off screen and must not be black,
/// its position must still be the start, and the player must be paused. Nothing is heard: the instant of play is muted.</summary>
static class MomentFrameCheck
{
    public static async Task<int> RunAsync(string mp4, string png)
    {
        var media = new MediaPlayer { ScrubbingEnabled = true };
        var opened = new TaskCompletionSource();
        media.MediaOpened += (_, _) => { DeckPanel.ShowFirstFrame(media); opened.TrySetResult(); };
        media.MediaFailed += (_, e) => opened.TrySetException(e.ErrorException);
        media.Open(new Uri(Path.GetFullPath(mp4)));
        media.Pause();
        await Task.WhenAny(opened.Task, Task.Delay(10_000));
        if (!opened.Task.IsCompletedSuccessfully)
        {
            Console.Error.WriteLine("moment frame: the cut did not open");
            return 1;
        }
        await Task.Delay(1500);
        var (width, height) = (media.NaturalVideoWidth, media.NaturalVideoHeight);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen()) context.DrawVideo(media, new Rect(0, 0, width, height));
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var pixels = new byte[width * height * 4];
        bitmap.CopyPixels(pixels, width * 4, 0);
        var lit = 0;
        for (var i = 0; i < pixels.Length; i += 4) if (pixels[i] + pixels[i + 1] + pixels[i + 2] > 60) lit++;
        var share = lit / (double)(width * height);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var file = File.Create(png)) encoder.Save(file);
        var position = media.Position.TotalMilliseconds;
        Console.WriteLine($"moment frame: {width}x{height}, {share:P0} of the picture lit, position {position:0} ms, muted {media.IsMuted}");
        media.Close();
        var ok = share > 0.2 && position < 200 && !media.IsMuted;
        Console.WriteLine(ok ? "moment frame: the first picture shows, paused at the start" : "moment frame: FAIL");
        return ok ? 0 : 1;
    }
}
