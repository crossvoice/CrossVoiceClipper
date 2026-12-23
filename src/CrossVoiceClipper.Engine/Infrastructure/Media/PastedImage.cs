using System.IO.Compression;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Infrastructure.Media;

/// <summary>An image pasted in the assistant (D292), as the Engine keeps it in memory only: an 8-bit RGBA PNG with its pixels and nothing else, written again
/// from what the client sent, so the model reads only pixels. It is never written to disk.</summary>
internal sealed record PastedImage(byte[] Png, int Width, int Height)
{
    /// <summary>The PNG a client encoded (8 bits, RGB or RGBA, not interlaced), within <see cref="AssistantImages.MaxSide"/> and <see cref="AssistantImages.MaxBytes"/>; null when it
    /// is not such an image.</summary>
    public static PastedImage? Read(ReadOnlySpan<byte> png) =>
        CoverPng.Decode(png, AssistantImages.MaxSide, AssistantImages.MaxBytes) is { } image
            ? new PastedImage(CoverPng.Write(image.Rgba, image.Width, image.Height, CompressionLevel.Fastest), image.Width, image.Height) : null;

    /// <summary>A part of the image at its own size (a zoom of the model's), as a PNG.</summary>
    public byte[] Crop(int x, int y, int width, int height)
    {
        var (rgba, w, _) = CoverPng.Decode(Png, AssistantImages.MaxSide, int.MaxValue) ?? throw new InvalidOperationException("a kept image no longer reads");
        var part = new byte[width * height * 4];
        for (var row = 0; row < height; row++)
            rgba.AsSpan(((y + row) * w + x) * 4, width * 4).CopyTo(part.AsSpan(row * width * 4));
        return CoverPng.Write(part, width, height, CompressionLevel.Fastest);
    }

    /// <summary>The PNG the model gets: the image itself, or, when its PNG is over <see cref="AssistantImages.SentBytes"/>, a copy with the pixels llama-server would leave of it anyway
    /// (<see cref="AssistantImages.Seen"/>). A zoom still cuts the whole one.</summary>
    public byte[] ToSend()
    {
        if (Png.Length <= AssistantImages.SentBytes) return Png;
        var (width, height) = AssistantImages.Seen(Width, Height);
        return width < Width || height < Height ? Scaled(width, height).Png : Png;
    }

    /// <summary>The image within <paramref name="side"/> pixels a side; itself when it is already that small.</summary>
    public PastedImage Within(int side)
    {
        if (Width <= side && Height <= side) return this;
        var scale = Math.Max((double)Width / side, (double)Height / side);
        return Scaled(Math.Max(1, (int)Math.Round(Width / scale)), Math.Max(1, (int)Math.Round(Height / scale)));
    }

    /// <summary>The image at a smaller size, each pixel the mean of what it covers, a pixel's part counted as its part.</summary>
    PastedImage Scaled(int width, int height)
    {
        var (rgba, w, h) = CoverPng.Decode(Png, AssistantImages.MaxSide, int.MaxValue) ?? throw new InvalidOperationException("a kept image no longer reads");
        var small = new byte[width * height * 4];
        var line = new float[w * 4];
        var (stepX, stepY) = ((float)w / width, (float)h / height);
        for (var y = 0; y < height; y++)
        {
            Array.Clear(line);
            var (top, bottom) = (y * stepY, Math.Min(h, (y + 1) * stepY));
            for (var row = (int)top; row < bottom; row++)
            {
                var part = Math.Min(bottom, row + 1) - Math.Max(top, row);
                var from = rgba.AsSpan(row * w * 4, w * 4);
                for (var i = 0; i < line.Length; i++) line[i] += from[i] * part;
            }
            for (var x = 0; x < width; x++)
            {
                var (left, right) = (x * stepX, Math.Min(w, (x + 1) * stepX));
                float r = 0, g = 0, b = 0, a = 0, all = 0;
                for (var column = (int)left; column < right; column++)
                {
                    var part = Math.Min(right, column + 1) - Math.Max(left, column);
                    var at = column * 4;
                    (r, g, b, a, all) = (r + line[at] * part, g + line[at + 1] * part, b + line[at + 2] * part, a + line[at + 3] * part, all + part);
                }
                all *= bottom - top;
                var to = (y * width + x) * 4;
                (small[to], small[to + 1], small[to + 2], small[to + 3]) = (Level(r / all), Level(g / all), Level(b / all), Level(a / all));
            }
        }
        return new PastedImage(CoverPng.Write(small, width, height, CompressionLevel.Fastest), width, height);

        static byte Level(float value) => (byte)Math.Clamp((int)(value + .5f), 0, 255);
    }
}
