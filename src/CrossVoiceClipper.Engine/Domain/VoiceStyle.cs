using System.Buffers.Binary;
using System.Numerics;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>How a phrase sounds beyond its fingerprint (D234): pitch, roughness, brightness and timbre, from 16 kHz mono
/// samples, on the CPU and deterministic. The voice fingerprint is trained to ignore pitch and style, so two characters of
/// one actor sit close; these 36 values tell them apart (measured on one series: the median pitch alone separated its two
/// characters with an AUC of 0.999). A port of <c>research/voices-one-actor/features.py</c> without its speaking rate,
/// which told nothing and needs word times: YIN pitch (median, 10th and 90th percentile and their range, in semitones over
/// 100 Hz; the median jump between frames), the voiced share, periodicity, spectral centroid, tilt and the share above
/// 3 kHz, and 13 MFCC means and spreads. A value that cannot be measured (no voiced frame) is NaN.</summary>
internal static class VoiceStyle
{
    public const int SampleRate = 16000;
    public const int Count = 36;
    const int Frame = 640;   // 40 ms
    const int Hop = 160;     // 10 ms
    const int Half = Frame / 2;
    const int LagMin = (int)(SampleRate / 600.0);   // 600 Hz
    const int LagMax = (int)(SampleRate / 60.0);    // 60 Hz
    const int Bins = Frame / 2 + 1;
    const int Mels = 40;
    const int Mfccs = 13;

    static readonly double[] Window = Enumerable.Range(0, Frame).Select(n => 0.5 - 0.5 * Math.Cos(2 * Math.PI * n / (Frame - 1))).ToArray();
    static readonly double[,] MelBank = BuildMelBank();
    static readonly double[,] Dct = BuildDct();
    // The 640-point spectrum: five 128-point FFTs joined by a radix-5 step.
    static readonly double[] TwiddleCos = Enumerable.Range(0, Frame).Select(k => Math.Cos(-2 * Math.PI * k / Frame)).ToArray();
    static readonly double[] TwiddleSin = Enumerable.Range(0, Frame).Select(k => Math.Sin(-2 * Math.PI * k / Frame)).ToArray();
    static readonly int[] Reverse128 = Enumerable.Range(0, 128).Select(i => Reverse(i, 7)).ToArray();

    /// <summary>The 36 values of one phrase's samples; all NaN when it is shorter than one 40 ms frame.</summary>
    public static float[] Compute(ReadOnlySpan<float> samples)
    {
        var result = new float[Count];
        if (samples.Length < Frame)
        {
            Array.Fill(result, float.NaN);
            return result;
        }
        var frames = 1 + (samples.Length - Frame) / Hop;
        var x = new double[samples.Length];
        for (var i = 0; i < x.Length; i++) x[i] = samples[i];

        var rms = new double[frames];
        var f0 = new double[frames];
        var best = new double[frames];
        var power = new double[frames][];
        var frame = new double[Frame];
        var d = new double[LagMax + 2];
        var cmndf = new double[LagMax + 2];
        var work = new Fft640();
        for (var t = 0; t < frames; t++)
        {
            var span = x.AsSpan(t * Hop, Frame);
            double sum = 0, squares = 0;
            foreach (var v in span)
            {
                sum += v;
                squares += v * v;
            }
            rms[t] = Math.Sqrt(squares / Frame + 1e-12);
            var mean = sum / Frame;
            for (var i = 0; i < Frame; i++) frame[i] = span[i] - mean;
            (f0[t], best[t]) = Yin(frame, d, cmndf);
            for (var i = 0; i < Frame; i++) frame[i] = span[i] * Window[i];
            power[t] = work.Power(frame);
        }

        var loudLimit = Math.Max(Percentile(rms, 90) * 0.1, 1e-4);
        var loud = rms.Select(r => r > loudLimit).ToArray();
        var loudCount = loud.Count(l => l);
        var voiced = new bool[frames];
        var semitones = new List<double>();
        for (var t = 0; t < frames; t++)
        {
            voiced[t] = loud[t] && !double.IsNaN(f0[t]);
            if (voiced[t]) semitones.Add(12 * Math.Log2(f0[t] / 100.0));
        }
        double median = double.NaN, p10 = double.NaN, p90 = double.NaN, jump = double.NaN;
        if (semitones.Count >= 3)
        {
            var sorted = semitones.ToArray();
            median = Percentile(sorted, 50);
            p10 = Percentile(sorted, 10);
            p90 = Percentile(sorted, 90);
            var jumps = new List<double>();
            for (var t = 1; t < frames; t++)
                if (voiced[t] && voiced[t - 1]) jumps.Add(Math.Abs(12 * Math.Log2(f0[t] / 100.0) - 12 * Math.Log2(f0[t - 1] / 100.0)));
            if (jumps.Count > 0) jump = Percentile(jumps.ToArray(), 50);
        }
        var periodicity = loudCount > 0 ? 1 - Percentile(best.Where((_, t) => loud[t]).ToArray(), 50) : double.NaN;

        // The spectrum of the loud frames (all of them when fewer than three are loud).
        var chosen = Enumerable.Range(0, frames).Where(t => loudCount < 3 || loud[t]).ToList();
        var total = new double[Bins];
        foreach (var t in chosen)
            for (var k = 0; k < Bins; k++) total[k] += power[t][k];
        for (var k = 0; k < Bins; k++) total[k] += 1e-12;
        double all = 0, weighted = 0, high = 0;
        for (var k = 0; k < Bins; k++)
        {
            var hz = k * (double)SampleRate / Frame;
            all += total[k];
            weighted += hz * total[k];
            if (hz >= 3000) high += total[k];
        }
        // The tilt: the slope of the level (dB) against octaves, 100 Hz–5 kHz.
        double sx = 0, sy = 0, sxx = 0, sxy = 0;
        var n = 0;
        for (var k = 0; k < Bins; k++)
        {
            var hz = k * (double)SampleRate / Frame;
            if (hz < 100 || hz > 5000) continue;
            var a = Math.Log2(hz);
            var b = 10 * Math.Log10(total[k]);
            sx += a;
            sy += b;
            sxx += a * a;
            sxy += a * b;
            n++;
        }
        var tilt = (n * sxy - sx * sy) / (n * sxx - sx * sx);

        // MFCCs per chosen frame: log mel energies, then the orthonormal DCT-II.
        var means = new double[Mfccs];
        var squaresSum = new double[Mfccs];
        var mel = new double[Mels];
        foreach (var t in chosen)
        {
            for (var m = 0; m < Mels; m++)
            {
                double e = 0;
                for (var k = 0; k < Bins; k++) e += power[t][k] * MelBank[m, k];
                mel[m] = Math.Log(e + 1e-10);
            }
            for (var c = 0; c < Mfccs; c++)
            {
                double v = 0;
                for (var m = 0; m < Mels; m++) v += Dct[c, m] * mel[m];
                means[c] += v;
                squaresSum[c] += v * v;
            }
        }

        result[0] = (float)median;
        result[1] = (float)p10;
        result[2] = (float)p90;
        result[3] = (float)(p90 - p10);
        result[4] = (float)jump;
        result[5] = (float)(voiced.Count(v => v) / (double)frames);
        result[6] = (float)periodicity;
        result[7] = (float)(weighted / all);
        result[8] = (float)tilt;
        result[9] = (float)(high / all);
        for (var c = 0; c < Mfccs; c++)
        {
            var mean = means[c] / chosen.Count;
            result[10 + c] = (float)mean;
            result[10 + Mfccs + c] = (float)Math.Sqrt(Math.Max(0, squaresSum[c] / chosen.Count - mean * mean));
        }
        return result;
    }

    /// <summary>YIN on one mean-removed frame: its pitch in Hz (NaN when unvoiced) and its smallest normalized difference in
    /// the 60–600 Hz lags (low is periodic).</summary>
    static (double F0, double Best) Yin(double[] f, double[] d, double[] cmndf)
    {
        double energy0 = 0;
        for (var j = 0; j < Half; j++) energy0 += f[j] * f[j];
        // The energy of f[tau .. tau+Half), rolled along.
        var shifted = energy0;
        d[0] = 0;
        for (var tau = 1; tau < d.Length; tau++)
        {
            shifted += f[tau + Half - 1] * f[tau + Half - 1] - f[tau - 1] * f[tau - 1];
            d[tau] = energy0 + shifted - 2 * Dot(f.AsSpan(0, Half), f.AsSpan(tau, Half));
        }
        cmndf[0] = 1;
        double running = 0;
        for (var tau = 1; tau < d.Length; tau++)
        {
            running += d[tau];
            cmndf[tau] = d[tau] / Math.Max(running / tau, 1e-12);
        }
        var count = LagMax - LagMin;
        var least = double.PositiveInfinity;
        var argmin = 0;
        var below = -1;
        for (var k = 0; k < count; k++)
        {
            var v = cmndf[k + LagMin];
            if (v < least)
            {
                least = v;
                argmin = k;
            }
            if (below < 0 && v < 0.15) below = k;
        }
        var chosen = argmin;
        if (below >= 0)
        {
            chosen = below;
            while (chosen + 1 < count && cmndf[chosen + 1 + LagMin] < cmndf[chosen + LagMin]) chosen++;
        }
        if (cmndf[chosen + LagMin] >= 0.35) return (double.NaN, least);
        double lag = chosen + LagMin;
        if (lag >= 1 && lag < Half)
        {
            var t = (int)lag;
            double a = cmndf[t - 1], b = cmndf[t], c = cmndf[t + 1];
            var den = a - 2 * b + c;
            if (Math.Abs(den) > 1e-12) lag += 0.5 * (a - c) / den;
        }
        return (SampleRate / lag, least);
    }

    static double Dot(ReadOnlySpan<double> a, ReadOnlySpan<double> b)
    {
        var width = Vector<double>.Count;
        var acc = Vector<double>.Zero;
        var i = 0;
        for (; i <= a.Length - width; i += width) acc += new Vector<double>(a.Slice(i, width)) * new Vector<double>(b.Slice(i, width));
        var sum = Vector.Sum(acc);
        for (; i < a.Length; i++) sum += a[i] * b[i];
        return sum;
    }

    /// <summary>numpy's default percentile: linear between the closest ranks.</summary>
    static double Percentile(double[] values, double q)
    {
        var sorted = (double[])values.Clone();
        Array.Sort(sorted);
        var position = q / 100 * (sorted.Length - 1);
        var low = (int)Math.Floor(position);
        var high = Math.Min(low + 1, sorted.Length - 1);
        return sorted[low] + (sorted[high] - sorted[low]) * (position - low);
    }

    static double[,] BuildMelBank()
    {
        static double ToMel(double hz) => 2595 * Math.Log10(1 + hz / 700);
        static double ToHz(double mel) => 700 * (Math.Pow(10, mel / 2595) - 1);
        var low = ToMel(60);
        var high = ToMel(7600);
        var bins = Enumerable.Range(0, Mels + 2).Select(i => (int)Math.Floor((Frame + 1) * ToHz(low + (high - low) * i / (Mels + 1)) / SampleRate)).ToArray();
        var bank = new double[Mels, Bins];
        for (var m = 1; m <= Mels; m++)
        {
            int a = bins[m - 1], b = bins[m], c = bins[m + 1];
            for (var k = a; k < b; k++) bank[m - 1, k] = (k - a) / (double)Math.Max(b - a, 1);
            for (var k = b; k < c; k++) bank[m - 1, k] = (c - k) / (double)Math.Max(c - b, 1);
        }
        return bank;
    }

    static double[,] BuildDct()
    {
        var dct = new double[Mfccs, Mels];
        for (var c = 0; c < Mfccs; c++)
        for (var m = 0; m < Mels; m++)
            dct[c, m] = Math.Sqrt((c == 0 ? 1.0 : 2.0) / Mels) * Math.Cos(Math.PI * c * (2 * m + 1) / (2.0 * Mels));
        return dct;
    }

    static int Reverse(int value, int bits)
    {
        var result = 0;
        for (var i = 0; i < bits; i++) result |= ((value >> i) & 1) << (bits - 1 - i);
        return result;
    }

    /// <summary>|rfft|² of a 640-sample frame, with its own buffers.</summary>
    sealed class Fft640
    {
        readonly double[][] _re = Enumerable.Range(0, 5).Select(_ => new double[128]).ToArray();
        readonly double[][] _im = Enumerable.Range(0, 5).Select(_ => new double[128]).ToArray();

        public double[] Power(double[] frame)
        {
            for (var r = 0; r < 5; r++)
            {
                for (var m = 0; m < 128; m++)
                {
                    _re[r][Reverse128[m]] = frame[5 * m + r];
                    _im[r][Reverse128[m]] = 0;
                }
                Fft128(_re[r], _im[r]);
            }
            var power = new double[Bins];
            for (var k = 0; k < Bins; k++)
            {
                double re = 0, im = 0;
                var index = k % 128;
                for (var r = 0; r < 5; r++)
                {
                    var w = r * k % Frame;
                    double c = TwiddleCos[w], s = TwiddleSin[w], a = _re[r][index], b = _im[r][index];
                    re += a * c - b * s;
                    im += a * s + b * c;
                }
                power[k] = re * re + im * im;
            }
            return power;
        }

        /// <summary>In place, on bit-reversed input.</summary>
        static void Fft128(double[] re, double[] im)
        {
            for (var size = 2; size <= 128; size *= 2)
            {
                var half = size / 2;
                for (var start = 0; start < 128; start += size)
                for (var j = 0; j < half; j++)
                {
                    // W_size^j = W_640^(j * 640 / size)
                    var w = j * (Frame / size) % Frame;
                    double c = TwiddleCos[w], s = TwiddleSin[w];
                    int a = start + j, b = a + half;
                    var tr = re[b] * c - im[b] * s;
                    var ti = re[b] * s + im[b] * c;
                    re[b] = re[a] - tr;
                    im[b] = im[a] - ti;
                    re[a] += tr;
                    im[a] += ti;
                }
            }
        }
    }

    // ------------------------------------------------------------------ the prepared audio

    /// <summary>The data chunk of a 16 kHz mono 32-bit float WAV (FFmpeg's <c>pcm_f32le</c>, RIFF or RF64), or an
    /// <see cref="InvalidDataException"/>.</summary>
    public static (long Start, long Length) FloatWav(Stream stream)
    {
        Span<byte> header = stackalloc byte[12];
        stream.ReadExactly(header);
        var rf64 = header[..4].SequenceEqual("RF64"u8);
        if (!(rf64 || header[..4].SequenceEqual("RIFF"u8)) || !header[8..12].SequenceEqual("WAVE"u8)) throw new InvalidDataException("not a WAV file");
        Span<byte> chunk = stackalloc byte[8];
        Span<byte> body = stackalloc byte[16];
        long dataSize = -1;
        var format = false;
        while (stream.Position + 8 <= stream.Length)
        {
            stream.ReadExactly(chunk);
            var size = (long)BinaryPrimitives.ReadUInt32LittleEndian(chunk[4..]);
            if (chunk[..4].SequenceEqual("ds64"u8))
            {
                stream.ReadExactly(body);
                dataSize = (long)BinaryPrimitives.ReadUInt64LittleEndian(body[8..]);
                stream.Position += size - 16 + (size & 1);
            }
            else if (chunk[..4].SequenceEqual("fmt "u8))
            {
                var fmt = body;
                stream.ReadExactly(fmt);
                var tag = BinaryPrimitives.ReadUInt16LittleEndian(fmt);
                var channels = BinaryPrimitives.ReadUInt16LittleEndian(fmt[2..]);
                var rate = BinaryPrimitives.ReadUInt32LittleEndian(fmt[4..]);
                var bits = BinaryPrimitives.ReadUInt16LittleEndian(fmt[14..]);
                // 3 is IEEE float; 0xFFFE is WAVE_FORMAT_EXTENSIBLE, which FFmpeg writes for float too.
                if (tag is not (3 or 0xFFFE) || channels != 1 || rate != SampleRate || bits != 32) throw new InvalidDataException("not 16 kHz mono float");
                format = true;
                stream.Position += size - 16 + (size & 1);
            }
            else if (chunk[..4].SequenceEqual("data"u8))
            {
                if (!format) throw new InvalidDataException("data before fmt");
                var length = rf64 && size == uint.MaxValue && dataSize >= 0 ? dataSize : size;
                return (stream.Position, Math.Min(length, stream.Length - stream.Position));
            }
            else stream.Position += size + (size & 1);
        }
        throw new InvalidDataException("no data chunk");
    }

    /// <summary>The samples of <paramref name="startMs"/>–<paramref name="endMs"/> of a float WAV whose first sample is at
    /// <paramref name="wavStartMs"/>, as features.py cuts them (whole samples, rounded down).</summary>
    public static float[] Samples(Stream stream, (long Start, long Length) data, long wavStartMs, long startMs, long endMs)
    {
        var first = Math.Max(0, (startMs - wavStartMs) * SampleRate / 1000);
        var last = Math.Min(data.Length / 4, (endMs - wavStartMs) * SampleRate / 1000);
        if (last <= first) return [];
        var bytes = new byte[(last - first) * 4];
        stream.Position = data.Start + first * 4;
        stream.ReadExactly(bytes);
        var samples = new float[last - first];
        Buffer.BlockCopy(bytes, 0, samples, 0, bytes.Length);
        return samples;
    }
}
