namespace CrossVoiceClipper.Engine.Domain;

/// <summary>D316: one tone for a character's clips. Each scene colours a voice its own way (a thin phone, a boomy room, a street), so two
/// clips of one character side by side sound like two recordings. A clip's tone is its average spectrum in 21 third-octave bands from
/// 100 Hz to 10 kHz, over the frames where it speaks; the character's is the median of its clips'. Evening a clip is an equalizer from the
/// first to the second, applied when the clip is played or exported, never to the master. A short clip says less about its scene and more
/// about its own words, so it is corrected less; the correction is smoothed over neighbouring bands and held to ±<see cref="MaxDb"/>, and
/// the clip keeps its loudness. It does not take a room's echo away, nor turn a whisper into a shout.</summary>
public static class ClipTone
{
    public const int Bands = 21;
    /// <summary>The most a band is raised or lowered: above it the clips come hardly closer and more of them gain noise.</summary>
    public const double MaxDb = 12;
    /// <summary>The frames of voice (about half a second) at which a clip gets half of its correction.</summary>
    public const double HalfTrustFrames = 50;
    /// <summary>The frames of voice a clip needs to count for its character's tone.</summary>
    public const int MinFrames = 60;
    /// <summary>A character with fewer clips than this has no usual tone yet, and its clips stay as they are.</summary>
    public const int MinClips = 5;
    /// <summary>How many of a character's clips its tone is taken from: more move it by under 2 dB in its worst band.</summary>
    public const int MaxClips = 200;

    /// <summary>The rule's revision, kept in an export's encoding key (D118): a later change of the rule writes the files again.</summary>
    public const string Revision = "tn1";

    const int Rate = 48000;
    const int Frame = 2048;
    const int Hop = 512;
    // The bands a tone is centred on, 200 Hz to 5 kHz: the correction is around the voice's own level.
    const int CentreFrom = 3, CentreTo = 18;
    // The equalizer: a symmetric (zero-phase) filter of this many samples, applied in blocks.
    const int Taps = 2048;
    const int Block = 4096;

    static readonly double[] Centres = [.. Enumerable.Range(0, Bands).Select(k => 100 * Math.Pow(2, k / 3.0))];
    static readonly (int From, int To)[] BandBins = [.. Centres.Select(BinsOf)];
    static readonly double[] Hann = [.. Enumerable.Range(0, Frame).Select(n => 0.5 - 0.5 * Math.Cos(2 * Math.PI * n / (Frame - 1)))];
    static readonly double[] Hann2 = [.. Enumerable.Range(0, Taps).Select(n => 0.5 - 0.5 * Math.Cos(2 * Math.PI * n / Taps))];

    static (int From, int To) BinsOf(double centre)
    {
        double low = centre / Math.Pow(2, 1 / 6.0), high = centre * Math.Pow(2, 1 / 6.0), width = (double)Rate / Frame;
        int from = (int)Math.Ceiling(low / width), to = (int)Math.Ceiling(high / width);
        if (to > from) return (from, to);
        var nearest = (int)Math.Round(centre / width);
        return (nearest, nearest + 1);
    }

    /// <summary>A clip's tone: its bands in dB around their own average, and how many frames of voice they come from (none in silence).</summary>
    public readonly record struct Tone(double[] Bands, int Frames);

    /// <summary>Measures 48 kHz mono samples. The frames within 20 dB of the loudest ones are the voice.</summary>
    public static Tone Measure(ReadOnlySpan<float> samples)
    {
        var length = Math.Max(samples.Length, 2 * Frame);
        var frames = (length - Frame) / Hop + 1;
        var energy = new double[frames];
        var power = new double[frames * Bands];
        var fft = new Fft(Frame);
        double[] re = new double[Frame], im = new double[Frame];
        double width = (double)Rate / Frame;
        int voiceFrom = (int)Math.Floor(150 / width) + 1, voiceTo = (int)Math.Ceiling(8000 / width);
        // Two real frames per transform: one in its real part, the next in its imaginary part.
        for (var t = 0; t < frames; t += 2)
        {
            for (var n = 0; n < Frame; n++)
            {
                int a = t * Hop + n, b = a + Hop;
                re[n] = a < samples.Length ? samples[a] * Hann[n] : 0;
                im[n] = t + 1 < frames && b < samples.Length ? samples[b] * Hann[n] : 0;
            }
            fft.Forward(re, im);
            for (var which = 0; which < 2 && t + which < frames; which++)
            {
                double Power(int k)
                {
                    int m = Frame - k;
                    double x = which == 0 ? re[k] + re[m] : im[k] + im[m], y = which == 0 ? im[k] - im[m] : re[m] - re[k];
                    return (x * x + y * y) / 4;
                }
                double voice = 0;
                for (var k = voiceFrom; k < voiceTo; k++) voice += Power(k);
                energy[t + which] = 10 * Math.Log10(voice + 1e-12);
                for (var band = 0; band < Bands; band++)
                {
                    var (from, to) = BandBins[band];
                    double sum = 0;
                    for (var k = from; k < to; k++) sum += Power(k);
                    power[(t + which) * Bands + band] = sum / (to - from);
                }
            }
        }
        var sorted = (double[])energy.Clone();
        Array.Sort(sorted);
        var top = sorted[(int)Math.Round((frames - 1) * 0.95)];
        // Silence, or a noise floor below −80 dBFS, says nothing of a voice.
        if (top < 10 * Math.Log10(1e-8 * Frame * Frame / 16)) return new Tone(new double[Bands], 0);
        var count = 0;
        var bands = new double[Bands];
        for (var t = 0; t < frames; t++)
        {
            if (energy[t] <= top - 20) continue;
            count++;
            for (var band = 0; band < Bands; band++) bands[band] += power[t * Bands + band];
        }
        for (var band = 0; band < Bands; band++) bands[band] = 10 * Math.Log10(bands[band] / count + 1e-14);
        Centre(bands);
        return new Tone(bands, count);
    }

    /// <summary>A character's usual tone: the median, band by band, of the clips that say enough; null with fewer than <see cref="MinClips"/>.</summary>
    public static double[]? Usual(IEnumerable<Tone> clips)
    {
        var useful = clips.Where(c => c.Frames >= MinFrames).ToList();
        if (useful.Count < MinClips) return null;
        var usual = new double[Bands];
        for (var band = 0; band < Bands; band++)
        {
            var values = useful.Select(c => c.Bands[band]).Order().ToList();
            var half = values.Count / 2;
            usual[band] = values.Count % 2 == 1 ? values[half] : (values[half - 1] + values[half]) / 2;
        }
        return usual;
    }

    /// <summary>The correction of each band in dB, from a clip's tone to its character's.</summary>
    public static double[] GainsDb(Tone clip, IReadOnlyList<double> usual)
    {
        var gains = new double[Bands];
        if (clip.Frames == 0) return gains;
        var trust = clip.Frames / (clip.Frames + HalfTrustFrames);
        double Away(int band)
        {
            band = Math.Clamp(band, 0, Bands - 1);
            return usual[band] - clip.Bands[band];
        }
        for (var band = 0; band < Bands; band++) gains[band] = trust * (0.25 * Away(band - 1) + 0.5 * Away(band) + 0.25 * Away(band + 1));
        Centre(gains);
        for (var band = 0; band < Bands; band++) gains[band] = Math.Clamp(gains[band], -MaxDb, MaxDb);
        return gains;
    }

    /// <summary>The samples with their tone brought to the character's, each stretch on its own: a clip is one, a composed line has one per
    /// piece (<paramref name="stretches"/>, each overlapping the next where they were joined). Every stretch keeps its loudness.</summary>
    public static float[] Even(float[] samples, IReadOnlyList<double> usual, IReadOnlyList<(int Start, int End)>? stretches = null)
    {
        if (stretches is not { Count: > 1 }) stretches = [(0, samples.Length)];
        var result = new float[samples.Length];
        for (var i = 0; i < stretches.Count; i++)
        {
            var (start, end) = stretches[i];
            var own = samples.AsSpan(start, end - start);
            // The filter reads what sounds around the stretch, so its ends do not start from nothing.
            int from = Math.Max(0, start - Taps / 2), to = Math.Min(samples.Length, end + Taps / 2);
            var evened = Filter(samples.AsSpan(from, to - from), GainsDb(Measure(own), usual)).AsSpan(start - from, end - start);
            var factor = ClipLevel.IntegratedLufs(own) is { } before && ClipLevel.IntegratedLufs(evened) is { } after ? ClipLevel.Factor(before - after) : 1;
            // Joined as the line was: one stretch fades into the next over their overlap.
            var fadeIn = i > 0 ? Math.Max(0, stretches[i - 1].End - start) : 0;
            var fadeOut = i + 1 < stretches.Count ? Math.Max(0, end - stretches[i + 1].Start) : 0;
            for (var n = 0; n < evened.Length; n++)
            {
                var weight = factor;
                if (n < fadeIn) weight *= (n + 0.5) / fadeIn;
                if (n >= evened.Length - fadeOut) weight *= (evened.Length - n - 0.5) / fadeOut;
                result[start + n] += (float)(evened[n] * weight);
            }
        }
        return result;
    }

    /// <summary>Equalizes samples with a gain per band: straight lines between the bands' centres over the logarithm of the frequency; below the
    /// first and above the last a cut goes on and a raise fades out within half an octave, where there is more hum or hiss than voice.</summary>
    static float[] Filter(ReadOnlySpan<float> samples, double[] gains)
    {
        var result = new float[samples.Length];
        if (samples.IsEmpty) return result;
        // The filter: the response sampled on a grid, brought to time, shortened with a window and centred.
        var fft = new Fft(Block);
        double[] hr = new double[Block], hi = new double[Block];
        for (var k = 0; k <= Block / 2; k++) hr[k] = hr[(Block - k) % Block] = Math.Pow(10, GainAt(k * (double)Rate / Block, gains) / 20);
        fft.Forward(hr, hi);
        double[] tr = new double[Block], ti = new double[Block];
        for (var n = 0; n < Taps; n++) tr[n] = hr[(n - Taps / 2 + Block) % Block] / Block * Hann2[n];
        fft.Forward(tr, ti);
        // Overlap-add, two blocks of real samples per transform; the inverse is a forward transform of the conjugate.
        const int step = Block - Taps;
        double[] xr = new double[Block], xi = new double[Block];
        for (var at = 0; at < samples.Length; at += 2 * step)
        {
            for (var n = 0; n < Block; n++)
            {
                xr[n] = n < step && at + n < samples.Length ? samples[at + n] : 0;
                xi[n] = n < step && at + step + n < samples.Length ? samples[at + step + n] : 0;
            }
            fft.Forward(xr, xi);
            for (var k = 0; k < Block; k++)
            {
                double a = xr[k], b = xi[k];
                xr[k] = a * tr[k] - b * ti[k];
                xi[k] = -(a * ti[k] + b * tr[k]);
            }
            fft.Forward(xr, xi);
            for (var n = 0; n < Block; n++)
            {
                int first = at + n - Taps / 2, second = first + step;
                if (first >= 0 && first < result.Length) result[first] += (float)(xr[n] / Block);
                if (second >= 0 && second < result.Length) result[second] += (float)(-xi[n] / Block);
            }
        }
        return result;
    }

    static double GainAt(double hz, double[] gains)
    {
        // The position in thirds of an octave above the first band's centre.
        var at = hz <= 0 ? double.NegativeInfinity : 3 * Math.Log2(hz / Centres[0]);
        if (at < 0) return gains[0] <= 0 ? gains[0] : gains[0] * Math.Max(0, 1 + at / 1.5);
        if (at > Bands - 1) return gains[^1] <= 0 ? gains[^1] : gains[^1] * Math.Max(0, 1 - (at - (Bands - 1)) / 1.5);
        var band = Math.Min((int)at, Bands - 2);
        return gains[band] + (gains[band + 1] - gains[band]) * (at - band);
    }

    static void Centre(double[] bands)
    {
        var mean = bands[CentreFrom..CentreTo].Average();
        for (var i = 0; i < bands.Length; i++) bands[i] -= mean;
    }

    /// <summary>A radix-2 transform in place, with its tables made once per size.</summary>
    sealed class Fft
    {
        static readonly System.Collections.Concurrent.ConcurrentDictionary<int, (int[] Reverse, double[] Cos, double[] Sin)> Tables = new();
        readonly int _size;
        readonly int[] _reverse;
        readonly double[] _cos, _sin;

        public Fft(int size)
        {
            _size = size;
            (_reverse, _cos, _sin) = Tables.GetOrAdd(size, n =>
            {
                var reverse = new int[n];
                for (var i = 1; i < n; i++) reverse[i] = reverse[i >> 1] >> 1 | ((i & 1) == 1 ? n >> 1 : 0);
                return (reverse, [.. Enumerable.Range(0, n / 2).Select(k => Math.Cos(2 * Math.PI * k / n))],
                    [.. Enumerable.Range(0, n / 2).Select(k => -Math.Sin(2 * Math.PI * k / n))]);
            });
        }

        public void Forward(double[] re, double[] im)
        {
            for (var i = 0; i < _size; i++)
            {
                var j = _reverse[i];
                if (j <= i) continue;
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }
            for (var size = 2; size <= _size; size *= 2)
            {
                int half = size / 2, stride = _size / size;
                for (var start = 0; start < _size; start += size)
                    for (var j = 0; j < half; j++)
                    {
                        double c = _cos[j * stride], s = _sin[j * stride];
                        int a = start + j, b = a + half;
                        double x = re[b] * c - im[b] * s, y = re[b] * s + im[b] * c;
                        (re[b], im[b]) = (re[a] - x, im[a] - y);
                        re[a] += x;
                        im[a] += y;
                    }
            }
        }
    }
}
