using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>Why an image cannot be a cover; each one has its text, <c>Cover.Problem.*</c>.</summary>
public enum CoverProblem { NotImage, TooLarge, Damaged, Unreadable, DropOne, ClipboardEmpty }

public sealed class CoverProblemException(CoverProblem problem, Exception? inner = null) : Exception(problem.ToString(), inner)
{
    public CoverProblem Problem { get; } = problem;
}

/// <summary>An image read for a cover, upright: its pixels to frame, and the size it has in its file (a large one is framed smaller).</summary>
public sealed record CoverPicture(BitmapSource Image, int Width, int Height);

/// <summary>D254 (183 A): reads the image chosen for a cover and writes the framed part as the PNG the Engine keeps. The limits are
/// Overlay's for a Profile's cover, so an image that works here works there.</summary>
public static class CoverImaging
{
    public const long MaxBytes = 16 * 1024 * 1024;
    public const int MaxSourceSide = 8192;
    /// <summary>The kept cover's largest side, as the Engine asks (CoverPng.MaxSide).</summary>
    public const int MaxSide = 1024;
    /// <summary>A larger photo is worked with at this size: a cover cut from its smallest framing still has pixels to spare.</summary>
    const int WorkingSide = 4096;

    public static byte[] ReadFile(string path)
    {
        try
        {
            var info = new FileInfo(path);
            if (info.Length > MaxBytes) throw new CoverProblemException(CoverProblem.TooLarge);
            return File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new CoverProblemException(CoverProblem.Unreadable, ex);
        }
    }

    static bool IsPng(byte[] b) => b.AsSpan().StartsWith((ReadOnlySpan<byte>)[137, 80, 78, 71, 13, 10, 26, 10]);
    static bool IsJpeg(byte[] b) => b.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]);

    /// <summary>The image upright (a photo's own orientation applied) and in sRGB (its own color profile applied, as a browser does), as
    /// frozen 32-bit pixels at 96 dpi, so its size in pixels is its size.</summary>
    public static CoverPicture Read(byte[] bytes)
    {
        if (!IsPng(bytes) && !IsJpeg(bytes)) throw new CoverProblemException(CoverProblem.NotImage);
        if (bytes.Length > MaxBytes) throw new CoverProblemException(CoverProblem.TooLarge);
        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            // The header alone says the size, before any pixel is decoded.
            var header = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0];
            if (header.PixelWidth > MaxSourceSide || header.PixelHeight > MaxSourceSide) throw new CoverProblemException(CoverProblem.TooLarge);
            stream.Position = 0;
            // The profile is applied below, once: without this option WPF applies it too, and fails on one it cannot use.
            var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames[0];
            BitmapSource image = frame;
            var transform = new TransformGroup();
            var side = Math.Max(frame.PixelWidth, frame.PixelHeight);
            if (side > WorkingSide) transform.Children.Add(new ScaleTransform((double)WorkingSide / side, (double)WorkingSide / side));
            var orientation = Orientation(frame);
            Upright(transform, orientation);
            if (transform.Children.Count > 0) image = new TransformedBitmap(image, transform);
            var (width, height) = orientation >= 5 ? (frame.PixelHeight, frame.PixelWidth) : (frame.PixelWidth, frame.PixelHeight);
            return new CoverPicture(InSrgb(image, frame) ?? Pixels(image), width, height);
        }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or ArgumentException or OverflowException or InvalidOperationException
            or IOException or System.Runtime.InteropServices.COMException or OutOfMemoryException)
        {
            throw new CoverProblemException(CoverProblem.Damaged, ex);
        }
    }

    /// <summary>An image that is already decoded (pasted from another program), without its transparency: the clipboard's often says 0
    /// for every pixel.</summary>
    public static BitmapSource FromClipboard(BitmapSource image)
    {
        if (image.PixelWidth > MaxSourceSide || image.PixelHeight > MaxSourceSide) throw new CoverProblemException(CoverProblem.TooLarge);
        try { return Pixels(new FormatConvertedBitmap(image, PixelFormats.Bgr32, null, 0)); }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            throw new CoverProblemException(CoverProblem.Damaged, ex);
        }
    }

    static BitmapSource Pixels(BitmapSource image)
    {
        var converted = image.Format == PixelFormats.Bgra32 ? image : new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        var stride = converted.PixelWidth * 4;
        var pixels = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        var result = BitmapSource.Create(converted.PixelWidth, converted.PixelHeight, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        result.Freeze();
        return result;
    }

    /// <summary>The pixels converted from the image's own color profile; null without one, or when Windows cannot use it.</summary>
    static BitmapSource? InSrgb(BitmapSource image, BitmapFrame frame)
    {
        try
        {
            return frame.ColorContexts is [{ } profile, ..]
                ? Pixels(new ColorConvertedBitmap(image, profile, new ColorContext(PixelFormats.Bgra32), PixelFormats.Bgra32)) : null;
        }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or ArgumentException or InvalidOperationException or IOException
            or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }

    static int Orientation(BitmapFrame frame)
    {
        try
        {
            if (frame.Metadata is not BitmapMetadata metadata) return 1;
            foreach (var query in new[] { "/app1/ifd/{ushort=274}", "/eXIf/ifd/{ushort=274}" })
                if (metadata.ContainsQuery(query) && metadata.GetQuery(query) is ushort value) return value;
        }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException or IOException or InvalidOperationException or System.Runtime.InteropServices.COMException) { }
        return 1;
    }

    /// <summary>Exif's eight orientations as the turn and mirror that put the image upright.</summary>
    static void Upright(TransformGroup transform, int orientation)
    {
        if (orientation is 2 or 4 or 5 or 7) transform.Children.Add(new ScaleTransform(-1, 1));
        var turn = orientation switch { 3 or 4 => 180, 6 or 7 => 90, 5 or 8 => 270, _ => 0 };
        if (turn != 0) transform.Children.Add(new RotateTransform(turn));
    }

    /// <summary>The framed part of the image as a PNG of at most <see cref="MaxSide"/> per side.</summary>
    public static byte[] Encode(BitmapSource image, Int32Rect region)
    {
        try { return Write(image, region); }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException or OverflowException or InvalidOperationException or IOException
            or System.Runtime.InteropServices.COMException or OutOfMemoryException)
        {
            throw new CoverProblemException(CoverProblem.Damaged, ex);
        }
    }

    static byte[] Write(BitmapSource image, Int32Rect region)
    {
        BitmapSource part = region.X == 0 && region.Y == 0 && region.Width == image.PixelWidth && region.Height == image.PixelHeight
            ? image : new CroppedBitmap(image, region);
        var side = Math.Max(part.PixelWidth, part.PixelHeight);
        if (side > MaxSide) part = new TransformedBitmap(part, new ScaleTransform((double)MaxSide / side, (double)MaxSide / side));
        var encoder = new PngBitmapEncoder { Interlace = PngInterlaceOption.Off };
        encoder.Frames.Add(BitmapFrame.Create(Pixels(part)));
        using var png = new MemoryStream();
        encoder.Save(png);
        return png.ToArray();
    }

    /// <summary>A kept cover decoded for showing it at <paramref name="width"/> pixels; null when the bytes are not an image.</summary>
    public static ImageSource? Thumbnail(byte[] png, int width)
    {
        try
        {
            using var stream = new MemoryStream(png, writable: false);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = width;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or ArgumentException or InvalidOperationException or IOException
            or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }
}

/// <summary>D254 (183 A): the square frame over an image. At zoom 1 the whole image is inside the square and nothing is cut; at
/// <see cref="Fill"/> the image fills it, where a new image starts. Positions are pixels of the image.</summary>
public sealed class CoverFraming
{
    public CoverFraming(int width, int height)
    {
        (Width, Height) = (width, height);
        var (large, small) = ((double)Math.Max(width, height), (double)Math.Min(width, height));
        Fill = large / small;
        // Up to eight times closer than filling the frame, and never fewer than 32 pixels in it.
        MaxZoom = Math.Max(Fill, Math.Min(Fill * 8, large / 32));
        ShowFilled();
    }

    public int Width { get; }
    public int Height { get; }
    public double Fill { get; }
    public double MaxZoom { get; }
    public double Zoom { get; private set; }
    public double CenterX { get; private set; }
    public double CenterY { get; private set; }

    double Side => Math.Max(Width, Height) / Zoom;

    public void ShowFilled() => Show(Fill);
    public void ShowWhole() => Show(1);

    void Show(double zoom)
    {
        Zoom = zoom;
        (CenterX, CenterY) = (Width / 2.0, Height / 2.0);
    }

    /// <summary>Changes the zoom keeping one point of the image where it is in the frame (the pointer's, or the center).</summary>
    public void ZoomTo(double zoom, Point? keep = null)
    {
        zoom = Math.Clamp(zoom, 1, MaxZoom);
        var point = keep ?? new Point(CenterX, CenterY);
        var ratio = Zoom / zoom;
        Zoom = zoom;
        MoveTo(point.X + (CenterX - point.X) * ratio, point.Y + (CenterY - point.Y) * ratio);
    }

    /// <summary>Moves the frame's center; along a side the image does not fill, it stays centered.</summary>
    public void MoveTo(double x, double y)
    {
        var half = Side / 2;
        CenterX = Side >= Width ? Width / 2.0 : Math.Clamp(x, half, Width - half);
        CenterY = Side >= Height ? Height / 2.0 : Math.Clamp(y, half, Height - half);
    }

    /// <summary>The pixels kept: what of the image is inside the square.</summary>
    public Int32Rect Region
    {
        get
        {
            var half = Side / 2;
            var left = (int)Math.Round(Math.Max(0, CenterX - half));
            var top = (int)Math.Round(Math.Max(0, CenterY - half));
            var right = (int)Math.Round(Math.Min(Width, CenterX + half));
            var bottom = (int)Math.Round(Math.Min(Height, CenterY + half));
            left = Math.Min(left, Width - 1);
            top = Math.Min(top, Height - 1);
            return new Int32Rect(left, top, Math.Max(1, right - left), Math.Max(1, bottom - top));
        }
    }

    /// <summary>Where the image is drawn in a frame of that size.</summary>
    public Rect Bounds(double frame)
    {
        var scale = frame / Side;
        return new Rect(frame / 2 - CenterX * scale, frame / 2 - CenterY * scale, Width * scale, Height * scale);
    }

    /// <summary>Pixels of the image per unit of a frame of that size.</summary>
    public double PixelsPer(double frame) => Side / frame;
    public Point At(Point inFrame, double frame) => new(CenterX + (inFrame.X - frame / 2) * PixelsPer(frame), CenterY + (inFrame.Y - frame / 2) * PixelsPer(frame));
}
