namespace CrossVoiceClipper.Engine.Domain;

/// <summary>D251 (screen 180 A): one loudness for the clips. A clip's level is its integrated loudness as ITU-R BS.1770-4 measures it
/// (K-weighting at 48 kHz, 400 ms blocks every 100 ms, an absolute gate at −70 LUFS and a relative one 10 LU below), the measurement
/// Overlay's own «Igualar el volumen de los sonidos» uses. Levelling brings it to <see cref="TargetLufs"/> as a gain applied when the clip
/// is played or exported, never to the master: at most <see cref="MaxBoostDb"/> up, down without limit, and never so far that its sample
/// peak passes <see cref="PeakCeilingDb"/>. −20 LUFS is the highest target about nine clips in ten reach without passing the ceiling
/// (research/clip-loudness, reports/M3-LOUDNESS-20261221.md).</summary>
public static class ClipLevel
{
    public const double TargetLufs = -20;
    public const double PeakCeilingDb = -1;
    public const double MaxBoostDb = 24;

    /// <summary>The rule's revision, kept in an export's encoding key (D118): a later change of the rule writes the files again.</summary>
    public const string Revision = "lv1";

    const int Rate = 48000;
    const int Block = Rate * 4 / 10;
    const int Step = Rate / 10;
    const double AbsoluteGate = -70;
    const double RelativeGate = -10;

    /// <summary>The integrated loudness in LUFS of 48 kHz mono samples, or null when every block is below the gates (silence). A clip
    /// shorter than one 400 ms block is measured as one block.</summary>
    public static double? IntegratedLufs(ReadOnlySpan<float> samples)
    {
        if (samples.IsEmpty) return null;
        // The BS.1770-4 pre-filter (a high shelf) and the RLB high-pass at 48 kHz, in transposed direct form II.
        const double b0 = 1.53512485958697, b1 = -2.69169618940638, b2 = 1.19839281085285, a1 = -1.69065929318241, a2 = 0.73248077421585;
        const double d1 = -1.99004745483398, d2 = 0.99007225036621;
        // The filtered signal's energy per whole 100 ms segment (a block is four of them), so a 10-minute clip keeps 6,000 values.
        var segments = new double[samples.Length / Step];
        double total = 0, s1 = 0, s2 = 0, t1 = 0, t2 = 0;
        for (var i = 0; i < samples.Length; i++)
        {
            double x = samples[i];
            var y = b0 * x + s1;
            s1 = b1 * x - a1 * y + s2;
            s2 = b2 * x - a2 * y;
            var z = y + t1;
            t1 = -2 * y - d1 * z + t2;
            t2 = y - d2 * z;
            total += z * z;
            if (i / Step < segments.Length) segments[i / Step] += z * z;
        }
        var powers = new List<double>();
        if (samples.Length < Block) powers.Add(total / samples.Length);
        else
            for (var j = 0; j + Block / Step <= segments.Length; j++)
                powers.Add((segments[j] + segments[j + 1] + segments[j + 2] + segments[j + 3]) / Block);
        static double Lufs(double meanSquare) => -0.691 + 10 * Math.Log10(meanSquare);
        var loud = powers.Where(p => p > 0 && Lufs(p) > AbsoluteGate).ToList();
        if (loud.Count == 0) return null;
        var threshold = Lufs(loud.Average()) + RelativeGate;
        var kept = loud.Where(p => Lufs(p) > threshold).ToList();
        return kept.Count == 0 ? null : Lufs(kept.Average());
    }

    /// <summary>The highest absolute sample, in dBFS; −∞ for silence.</summary>
    public static double PeakDb(ReadOnlySpan<float> samples)
    {
        var peak = 0f;
        foreach (var x in samples) peak = Math.Max(peak, Math.Abs(x));
        return peak > 0 ? 20 * Math.Log10(peak) : double.NegativeInfinity;
    }

    /// <summary>The gain in dB that levels a clip: to the target, at most <see cref="MaxBoostDb"/> up and never past the peak ceiling.
    /// Silence, and a clip under 100 ms, keep 0.</summary>
    public static double GainDb(double? lufs, double peakDb, int frames = int.MaxValue)
    {
        if (lufs is not double level || frames < Step || double.IsNegativeInfinity(peakDb)) return 0;
        var gain = Math.Min(Math.Min(TargetLufs - level, MaxBoostDb), PeakCeilingDb - peakDb);
        return double.IsFinite(gain) ? Math.Round(gain, 2) : 0;
    }

    /// <summary>The gain in dB that levels these samples.</summary>
    public static double GainDb(ReadOnlySpan<float> samples) => GainDb(IntegratedLufs(samples), PeakDb(samples), samples.Length);

    /// <summary>A gain in dB as a factor.</summary>
    public static double Factor(double gainDb) => Math.Pow(10, gainDb / 20);

    /// <summary>Raw 16-bit little-endian samples multiplied by a gain in dB, in place, held inside the 16-bit range.</summary>
    public static void Apply(Span<byte> pcm16, double gainDb)
    {
        if (gainDb == 0) return;
        var factor = Factor(gainDb);
        for (var i = 0; i + 1 < pcm16.Length; i += 2)
        {
            var value = (short)(pcm16[i] | pcm16[i + 1] << 8) * factor;
            var held = (short)Math.Clamp(Math.Round(value), short.MinValue, short.MaxValue);
            pcm16[i] = (byte)held;
            pcm16[i + 1] = (byte)(held >> 8);
        }
    }

    /// <summary>Float samples multiplied by a gain in dB, in place.</summary>
    public static void Apply(Span<float> samples, double gainDb)
    {
        if (gainDb == 0) return;
        var factor = (float)Factor(gainDb);
        for (var i = 0; i < samples.Length; i++) samples[i] = Math.Clamp(samples[i] * factor, -1f, 1f);
    }
}
