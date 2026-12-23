using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>D292 (248 A, 251): an image pasted, dropped or chosen for the assistant, read as a cover is (<see cref="CoverImaging"/>: PNG or JPEG, 16 MB, 8,192 pixels a side,
/// upright, in sRGB) and written as the PNG the Engine takes: within 4,096 pixels a side and 16 MiB (AssistantImages.MaxSide, MaxBytes). It is never written to disk.</summary>
public static class PastedImaging
{
    public const int MaxSide = 4096;
    public const int MaxBytes = 16 * 1024 * 1024;

    /// <summary>The image as PNG, smaller while it does not fit.</summary>
    public static byte[] Png(BitmapSource image)
    {
        try
        {
            var side = Math.Max(image.PixelWidth, image.PixelHeight);
            var scale = side > MaxSide ? (double)MaxSide / side : 1.0;
            while (true)
            {
                BitmapSource sized = scale < 1 ? new TransformedBitmap(image, new ScaleTransform(scale, scale)) : image;
                var encoder = new PngBitmapEncoder { Interlace = PngInterlaceOption.Off };
                encoder.Frames.Add(BitmapFrame.Create(sized.Format == PixelFormats.Bgra32 ? sized : new FormatConvertedBitmap(sized, PixelFormats.Bgra32, null, 0)));
                using var png = new MemoryStream();
                encoder.Save(png);
                if (png.Length <= MaxBytes) return png.ToArray();
                scale *= 0.75;
            }
        }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException or OverflowException or InvalidOperationException or IOException
            or System.Runtime.InteropServices.COMException or OutOfMemoryException)
        {
            throw new CoverProblemException(CoverProblem.Damaged, ex);
        }
    }

    /// <summary>A file's image as PNG.</summary>
    public static byte[] FromFile(string path) => Png(CoverImaging.Read(CoverImaging.ReadFile(path)).Image);

    /// <summary>Bytes that are a PNG or a JPEG (a browser's copied image), as PNG.</summary>
    public static byte[] FromBytes(byte[] bytes) => Png(CoverImaging.Read(bytes).Image);

    /// <summary>Why an image could not be added, as the box says it.</summary>
    public static string ProblemKey(CoverProblem problem) => problem switch
    {
        CoverProblem.NotImage => "Assistant.Image.Unusable.Type",
        CoverProblem.TooLarge => "Assistant.Image.Unusable.Big",
        _ => "Assistant.Image.Unusable.Read",
    };
}
