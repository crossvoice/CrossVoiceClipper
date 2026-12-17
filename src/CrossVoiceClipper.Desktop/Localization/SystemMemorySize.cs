namespace CrossVoiceClipper.Desktop.Localization;

/// <summary>M1 (174 B): system memory as a PC is sold. A PC reports less than its modules (a 32 GB PC reads about 31 GiB, the
/// catalog's threshold is 30 GiB), so the GiB are rounded up to the next size PCs are sold with. Pure code, with no WPF, so the
/// tests compile this file and check it.</summary>
public static class SystemMemorySize
{
    static readonly int[] Sizes = [8, 12, 16, 24, 32, 48, 64, 96, 128];

    /// <summary>The whole GB shown: the next of 8, 12, 16, 24, 32, 48, 64, 96 and 128 GiB; below 8 or above 128, the GiB rounded up.</summary>
    public static int Gigabytes(long bytes)
    {
        var gib = bytes / (1024.0 * 1024 * 1024);
        var whole = (int)Math.Max(1, Math.Ceiling(gib));
        if (gib < Sizes[0] || gib > Sizes[^1]) return whole;
        return Sizes.First(size => size >= gib);
    }
}
