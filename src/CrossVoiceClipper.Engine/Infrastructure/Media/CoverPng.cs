using System.Buffers.Binary;
using System.IO.Compression;

namespace CrossVoiceClipper.Engine.Infrastructure.Media;

/// <summary>A project's cover (183 A) as Clipper keeps it: an 8-bit RGBA PNG without interlacing, with its pixels and nothing else.</summary>
internal sealed record CoverPng(byte[] Bytes, int Width, int Height)
{
    /// <summary>The largest side. A cover shows at 96 pixels in Clipper and little more in Overlay's cards; at 1024 its pixels take
    /// 4 MiB before compressing, so it always fits Overlay's limits for a Profile's cover (2048 per side, 4,194,304 pixels, 8 MiB).</summary>
    public const int MaxSide = 1024;
    /// <summary>What a client may send: the cover already framed, scaled and written as PNG.</summary>
    public const int MaxBytes = 8 * 1024 * 1024;

    static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];
    static readonly uint[] Crc = MakeCrc();

    /// <summary>Reads the PNG a client encoded (8 bits, RGB or RGBA, not interlaced) and writes it again with only its pixels: the name,
    /// place, camera or text an image carries never reaches the project nor a .cvo, and Overlay refuses any chunk it does not
    /// know. Null when the bytes are not such an image.</summary>
    public static CoverPng? Read(ReadOnlySpan<byte> png) =>
        Decode(png, MaxSide, MaxBytes) is { } image ? new CoverPng(Write(image.Rgba, image.Width, image.Height), image.Width, image.Height) : null;

    /// <summary>The pixels of a PNG a client encoded (8 bits, RGB or RGBA, not interlaced), as RGBA, within <paramref name="maxSide"/> and <paramref name="maxBytes"/>; null when the bytes are
    /// not such an image. A pasted image is read the same way (D292).</summary>
    internal static (byte[] Rgba, int Width, int Height)? Decode(ReadOnlySpan<byte> png, int maxSide, int maxBytes)
    {
        if (png.Length > maxBytes || !png.StartsWith(Signature)) return null;
        int width = 0, height = 0, channels = 0;
        using var data = new MemoryStream();
        var ended = false;
        for (var at = Signature.Length; !ended;)
        {
            if (png.Length - at < 12) return null;
            var length = BinaryPrimitives.ReadUInt32BigEndian(png[at..]);
            if (length > (uint)(png.Length - at - 12)) return null;
            var size = (int)length;
            var type = png.Slice(at + 4, 4);
            var body = png.Slice(at + 8, size);
            if (BinaryPrimitives.ReadUInt32BigEndian(png[(at + 8 + size)..]) != Checksum(png.Slice(at + 4, size + 4))) return null;
            if (type.SequenceEqual("IHDR"u8))
            {
                if (channels != 0 || size != 13 || body[8] != 8 || body[9] is not (2 or 6) || body[10] != 0 || body[11] != 0 || body[12] != 0) return null;
                var (w, h) = (BinaryPrimitives.ReadUInt32BigEndian(body), BinaryPrimitives.ReadUInt32BigEndian(body[4..]));
                if (w is 0 || w > (uint)maxSide || h is 0 || h > (uint)maxSide) return null;
                (width, height, channels) = ((int)w, (int)h, body[9] == 6 ? 4 : 3);
            }
            else if (channels == 0) return null;
            else if (type.SequenceEqual("IDAT"u8)) data.Write(body);
            else if (type.SequenceEqual("IEND"u8)) ended = true;
            // Any other critical chunk changes what the pixels mean; the ancillary ones are left out.
            else if ((type[0] & 0x20) == 0) return null;
            at += size + 12;
        }
        data.Position = 0;
        var rgba = Pixels(data, width, height, channels);
        return rgba is null ? null : (rgba, width, height);
    }

    /// <summary>The image's pixels as RGBA, with each row's filter undone; null when the data is damaged, short or long.</summary>
    static byte[]? Pixels(Stream compressed, int width, int height, int channels)
    {
        var stride = width * channels;
        var raw = new byte[(stride + 1) * height];
        try
        {
            using var inflate = new ZLibStream(compressed, CompressionMode.Decompress);
            inflate.ReadExactly(raw);
            if (inflate.ReadByte() >= 0) return null;
        }
        catch (Exception ex) when (ex is InvalidDataException or EndOfStreamException) { return null; }
        var rgba = new byte[width * height * 4];
        var above = new byte[stride];
        for (var y = 0; y < height; y++)
        {
            var filter = raw[y * (stride + 1)];
            if (filter > 4) return null;
            var row = raw.AsSpan(y * (stride + 1) + 1, stride);
            for (var i = 0; i < stride; i++)
            {
                var left = i >= channels ? row[i - channels] : 0;
                row[i] += (byte)Predict(filter, left, above[i], i >= channels ? above[i - channels] : 0);
            }
            row.CopyTo(above);
            var line = rgba.AsSpan(y * width * 4);
            for (var x = 0; x < width; x++)
            {
                row.Slice(x * channels, 3).CopyTo(line[(x * 4)..]);
                line[x * 4 + 3] = channels == 4 ? row[x * 4 + 3] : (byte)255;
            }
        }
        return rgba;
    }

    static int Predict(int filter, int left, int up, int corner)
    {
        switch (filter)
        {
            case 1: return left;
            case 2: return up;
            case 3: return (left + up) / 2;
            case 4:
                var estimate = left + up - corner;
                var (a, b, c) = (Math.Abs(estimate - left), Math.Abs(estimate - up), Math.Abs(estimate - corner));
                return a <= b && a <= c ? left : b <= c ? up : corner;
            default: return 0;
        }
    }

    /// <summary>RGBA pixels as an 8-bit RGBA PNG with nothing else. <paramref name="level"/>: a pasted image is written fast, a cover small.</summary>
    internal static byte[] Write(byte[] rgba, int width, int height, CompressionLevel level = CompressionLevel.Optimal)
    {
        var stride = width * 4;
        using var data = new MemoryStream();
        using (var deflate = new ZLibStream(data, level, leaveOpen: true))
        {
            var above = new byte[stride];
            var (best, tried) = (new byte[stride + 1], new byte[stride + 1]);
            for (var y = 0; y < height; y++)
            {
                var row = rgba.AsSpan(y * stride, stride);
                var least = long.MaxValue;
                // The filter whose differences are smallest compresses best (the PNG specification's own advice).
                for (var filter = 0; filter <= 4; filter++)
                {
                    tried[0] = (byte)filter;
                    var sum = 0L;
                    for (var i = 0; i < stride; i++)
                    {
                        var value = (byte)(row[i] - Predict(filter, i >= 4 ? row[i - 4] : 0, above[i], i >= 4 ? above[i - 4] : 0));
                        tried[i + 1] = value;
                        sum += Math.Abs((int)(sbyte)value);
                    }
                    if (sum >= least) continue;
                    least = sum;
                    (best, tried) = (tried, best);
                }
                deflate.Write(best);
                row.CopyTo(above);
            }
        }
        using var png = new MemoryStream();
        png.Write(Signature);
        var header = new byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(header, (uint)width);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4), (uint)height);
        (header[8], header[9]) = (8, 6);
        Chunk(png, "IHDR"u8, header);
        Chunk(png, "sRGB"u8, [0]);
        Chunk(png, "IDAT"u8, data.ToArray());
        Chunk(png, "IEND"u8, []);
        return png.ToArray();
    }

    static void Chunk(Stream png, ReadOnlySpan<byte> type, ReadOnlySpan<byte> body)
    {
        var chunk = new byte[body.Length + 12];
        BinaryPrimitives.WriteUInt32BigEndian(chunk, (uint)body.Length);
        type.CopyTo(chunk.AsSpan(4));
        body.CopyTo(chunk.AsSpan(8));
        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(8 + body.Length), Checksum(chunk.AsSpan(4, body.Length + 4)));
        png.Write(chunk);
    }

    static uint Checksum(ReadOnlySpan<byte> bytes)
    {
        var crc = uint.MaxValue;
        foreach (var b in bytes) crc = Crc[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return ~crc;
    }

    static uint[] MakeCrc()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            var c = n;
            for (var k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[n] = c;
        }
        return table;
    }
}
