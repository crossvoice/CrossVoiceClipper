using System.Numerics;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Tests;

/// <summary>Research copy of D234's <see cref="VoiceClassifier"/> for <c>--live-voice-replay</c> only, with the variants it
/// measures: «none» as a class or not, which «No es de la lista» answers count as «none», and how the «sure» threshold is
/// chosen (the product's cross-validated global threshold, a fixed one, or one per character). With «none» included, every
/// rejection counted and the cross-validated threshold, it must give exactly what the product's class gives (checked).</summary>
sealed class ReplayClassifier
{
    public sealed record Options(bool IncludeNone = true, bool NoneOnlyWithoutVoice = false, double? FixedThreshold = null, bool PerClass = false,
        double TargetError = 0.02, int MinAnswers = 8);

    /// <summary>One answered phrase: the product's sample plus whether a «No es de la lista» came from a character's suggestion.</summary>
    public sealed record Sample(float[] Vector, float[] Style, Guid? Voice, Guid Group, bool OtherWithVoice);

    const double C = 0.3;
    const int MaxFolds = 12;

    readonly Guid?[] _classes;
    readonly int _size;
    readonly double[] _median, _mean, _scale, _weights;
    public double[] Thresholds { get; private set; } = [];
    public IReadOnlyList<(double Tau, int Decided, int WrongCharacter, int NoneTaken, int OtherWithVoiceTaken)> CvTable { get; private set; } = [];
    public IReadOnlyList<Guid?> Classes => _classes;
    public double Threshold => Thresholds.Length == 0 ? double.NaN : Thresholds.Where(t => !double.IsNaN(t)).DefaultIfEmpty(double.NaN).Min();

    ReplayClassifier(Guid?[] classes, int size, double[] median, double[] mean, double[] scale, double[] weights)
    {
        _classes = classes;
        _size = size;
        _median = median;
        _mean = mean;
        _scale = scale;
        _weights = weights;
    }

    public static ReplayClassifier? Train(IReadOnlyList<Sample> all, IReadOnlyCollection<Guid> characters, Options o)
    {
        if (all.Count == 0) return null;
        var vectorSize = all.GroupBy(s => s.Vector.Length).MaxBy(g => g.Count())!.Key;
        var samples = all.Where(s => s.Vector.Length == vectorSize && s.Style.Length == VoiceStyle.Count).ToList();
        if (o.NoneOnlyWithoutVoice) samples = samples.Where(s => !s.OtherWithVoice).ToList();
        var counts = samples.Where(s => s.Voice is not null).GroupBy(s => s.Voice!.Value).ToDictionary(g => g.Key, g => g.Count());
        var kept = characters.Where(c => counts.GetValueOrDefault(c) >= o.MinAnswers).OrderBy(c => c).ToList();
        var keptSet = kept.ToHashSet();
        if (!o.IncludeNone) samples = samples.Where(s => s.Voice is { } v && keptSet.Contains(v)).ToList();
        var rejected = samples.Count(s => s.Voice is null || !keptSet.Contains(s.Voice.Value));
        if (kept.Count < 2 || o.IncludeNone && rejected < o.MinAnswers) return null;
        var labels = samples.Select(s => s.Voice is { } v && keptSet.Contains(v) ? (Guid?)v : null).ToArray();
        var classes = o.IncludeNone ? kept.Select(c => (Guid?)c).Prepend(null).ToArray() : kept.Select(c => (Guid?)c).ToArray();
        var classOf = labels.Select(l => Array.IndexOf(classes, l)).ToArray();
        var rows = samples.Select(s => Row(s.Vector, s.Style)).ToArray();
        var groups = samples.Select(s => s.Group).Distinct().Order().ToList();
        if (groups.Count < 2) return null;
        var foldOf = groups.Select((g, i) => (g, i)).ToDictionary(x => x.g, x => x.i % MaxFolds);
        var folds = Math.Min(groups.Count, MaxFolds);
        var final = Fit(rows, classOf, classes, null);
        var predicted = new int[rows.Length];
        var confidence = new double[rows.Length];
        for (var fold = 0; fold < folds; fold++)
        {
            var train = Enumerable.Range(0, rows.Length).Where(i => foldOf[samples[i].Group] != fold).ToArray();
            var test = Enumerable.Range(0, rows.Length).Where(i => foldOf[samples[i].Group] == fold).ToArray();
            var model = Fit(train.Select(i => rows[i]).ToArray(), train.Select(i => classOf[i]).ToArray(), classes, final._weights);
            foreach (var i in test)
            {
                var p = model.Probabilities(rows[i]);
                var top = Array.IndexOf(p, p.Max());
                predicted[i] = top;
                confidence[i] = p[top];
            }
        }
        bool IsNone(int c) => o.IncludeNone && c == 0;
        // The inner cross-validation, for the report: at each threshold, the answers given a character and the wrong ones by kind.
        var table = new List<(double, int, int, int, int)>();
        for (var step = 50; step <= 99; step++)
        {
            var tau = step / 100.0;
            int decided = 0, wrongCharacter = 0, noneTaken = 0, otherWithVoiceTaken = 0;
            for (var i = 0; i < rows.Length; i++)
            {
                if (confidence[i] < tau - 1e-12 || IsNone(predicted[i])) continue;
                decided++;
                if (predicted[i] == classOf[i]) continue;
                if (labels[i] is null) { if (samples[i].OtherWithVoice) otherWithVoiceTaken++; else noneTaken++; }
                else wrongCharacter++;
            }
            table.Add((tau, decided, wrongCharacter, noneTaken, otherWithVoiceTaken));
        }
        final.CvTable = table;
        if (o.FixedThreshold is { } fixedValue)
        {
            final.Thresholds = Enumerable.Repeat(fixedValue, classes.Length).ToArray();
            return final;
        }
        double? Choose(Func<int, bool> among)
        {
            for (var step = 50; step <= 99; step++)
            {
                var tau = step / 100.0;
                int decided = 0, wrong = 0;
                for (var i = 0; i < rows.Length; i++)
                {
                    if (confidence[i] < tau - 1e-12 || IsNone(predicted[i]) || !among(predicted[i])) continue;
                    decided++;
                    if (predicted[i] != classOf[i]) wrong++;
                }
                if (decided == 0) return null;
                if (wrong <= o.TargetError * decided + 1e-9) return tau;
            }
            return null;
        }
        if (o.PerClass)
        {
            final.Thresholds = classes.Select((_, c) => IsNone(c) ? double.NaN : Choose(p => p == c) ?? double.NaN).ToArray();
            return final.Thresholds.Any(t => !double.IsNaN(t)) ? final : null;
        }
        if (Choose(_ => true) is not { } chosen) return null;
        final.Thresholds = Enumerable.Repeat(chosen, classes.Length).ToArray();
        return final;
    }

    static double[] Row(float[] vector, float[] style)
    {
        var row = new double[vector.Length + style.Length];
        for (var i = 0; i < vector.Length; i++) row[i] = vector[i];
        for (var i = 0; i < style.Length; i++) row[vector.Length + i] = style[i];
        return row;
    }

    /// <summary>The likeliest class and its probability (for listing).</summary>
    public (Guid? Class, double P) Top(float[] vector, float[] style)
    {
        var p = Probabilities(Row(vector, style));
        var top = Array.IndexOf(p, p.Max());
        return (_classes[top], p[top]);
    }

    public Guid? Decide(float[] vector, float[] style)
    {
        if (vector.Length + style.Length != _size) return null;
        var p = Probabilities(Row(vector, style));
        var top = Array.IndexOf(p, p.Max());
        var t = Thresholds[top];
        return !double.IsNaN(t) && p[top] >= t - 1e-12 ? _classes[top] : null;
    }

    public double[] Probabilities(double[] raw)
    {
        var x = new double[_size + 1];
        for (var j = 0; j < _size; j++)
        {
            var v = double.IsNaN(raw[j]) ? _median[j] : raw[j];
            x[j] = (v - _mean[j]) / _scale[j];
        }
        x[_size] = 1;
        var k = _classes.Length;
        var z = new double[k];
        for (var c = 0; c < k; c++) z[c] = Dot(_weights.AsSpan(c * (_size + 1), _size + 1), x);
        var max = z.Max();
        var p = new double[k];
        double sum = 0;
        for (var c = 0; c < k; c++) sum += p[c] = Math.Exp(z[c] - max);
        for (var c = 0; c < k; c++) p[c] /= sum;
        return p;
    }

    /// <summary>D234's rule with this classifier, as <see cref="VoiceClassifier.Combine"/> writes it.</summary>
    public static VoiceMatch Combine(VoiceMatch match, VoiceModel? likeliest, float[] vector, float[]? style, ReplayClassifier? classifier)
    {
        if (classifier is null || style is null || match.VoiceId is not null || likeliest is null || match.BestId != likeliest.Id
            || !VoiceMatcher.Doubtful(match, likeliest)) return match;
        return classifier.Decide(vector, style) is { } voice ? match with { VoiceId = voice } : match;
    }

    static ReplayClassifier Fit(double[][] rows, int[] classOf, Guid?[] classIds, double[]? start)
    {
        var classes = classIds.Length;
        var n = rows.Length;
        var size = rows[0].Length;
        var median = new double[size];
        var mean = new double[size];
        var scale = new double[size];
        var column = new List<double>(n);
        for (var j = 0; j < size; j++)
        {
            column.Clear();
            foreach (var row in rows)
                if (!double.IsNaN(row[j])) column.Add(row[j]);
            column.Sort();
            median[j] = column.Count == 0 ? 0 : column.Count % 2 == 1 ? column[column.Count / 2] : (column[column.Count / 2 - 1] + column[column.Count / 2]) / 2;
            double sum = 0, squares = 0;
            foreach (var row in rows)
            {
                var v = double.IsNaN(row[j]) ? median[j] : row[j];
                sum += v;
                squares += v * v;
            }
            mean[j] = sum / n;
            var variance = squares / n - mean[j] * mean[j];
            scale[j] = variance > 1e-24 ? Math.Sqrt(variance) : 1;
        }
        var stride = size + 1;
        var x = new double[n * stride];
        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j < size; j++)
            {
                var v = double.IsNaN(rows[i][j]) ? median[j] : rows[i][j];
                x[i * stride + j] = (v - mean[j]) / scale[j];
            }
            x[i * stride + size] = 1;
        }
        var counts = new int[classes];
        foreach (var c in classOf) counts[c]++;
        var present = counts.Count(c => c > 0);
        var weight = classOf.Select(c => n / (double)(present * counts[c])).ToArray();
        var weights = start is { Length: > 0 } && start.Length == classes * stride ? (double[])start.Clone() : new double[classes * stride];
        Minimize(weights, w => Loss(w, x, classOf, weight, n, stride, classes));
        return new ReplayClassifier(classIds, size, median, mean, scale, weights);
    }

    static (double Value, double[] Gradient) Loss(double[] w, double[] x, int[] classOf, double[] weight, int n, int stride, int classes)
    {
        var gradient = new double[w.Length];
        double value = 0;
        var z = new double[classes];
        for (var i = 0; i < n; i++)
        {
            var row = x.AsSpan(i * stride, stride);
            var max = double.NegativeInfinity;
            for (var c = 0; c < classes; c++)
            {
                z[c] = Dot(w.AsSpan(c * stride, stride), row);
                max = Math.Max(max, z[c]);
            }
            double sum = 0;
            for (var c = 0; c < classes; c++) sum += Math.Exp(z[c] - max);
            var log = max + Math.Log(sum);
            value += weight[i] * (log - z[classOf[i]]);
            for (var c = 0; c < classes; c++)
            {
                var residual = weight[i] * (Math.Exp(z[c] - log) - (c == classOf[i] ? 1 : 0));
                if (residual != 0) Axpy(residual, row, gradient.AsSpan(c * stride, stride));
            }
        }
        for (var c = 0; c < classes; c++)
        for (var j = 0; j < stride - 1; j++)
        {
            var v = w[c * stride + j];
            value += v * v / (2 * C);
            gradient[c * stride + j] += v / C;
        }
        return (value, gradient);
    }

    static void Minimize(double[] w, Func<double[], (double Value, double[] Gradient)> f)
    {
        const int Memory = 10;
        const int MaxIterations = 400;
        var (value, gradient) = f(w);
        var tolerance = 1e-6 * Math.Max(1, Math.Abs(value));
        var s = new List<double[]>();
        var y = new List<double[]>();
        var rho = new List<double>();
        for (var iteration = 0; iteration < MaxIterations; iteration++)
        {
            if (gradient.Max(Math.Abs) <= 1e-5 * Math.Max(1, w.Length / 100.0)) break;
            var q = (double[])gradient.Clone();
            var alpha = new double[s.Count];
            for (var k = s.Count - 1; k >= 0; k--)
            {
                alpha[k] = rho[k] * Dot(s[k], q);
                Axpy(-alpha[k], y[k], q);
            }
            var gamma = s.Count > 0 ? Dot(s[^1], y[^1]) / Dot(y[^1], y[^1]) : 1 / Math.Max(1e-12, Math.Sqrt(Dot(gradient, gradient)));
            for (var i = 0; i < q.Length; i++) q[i] *= gamma;
            for (var k = 0; k < s.Count; k++)
            {
                var beta = rho[k] * Dot(y[k], q);
                Axpy(alpha[k] - beta, s[k], q);
            }
            var slope = -Dot(gradient, q);
            if (slope >= 0)
            {
                s.Clear();
                y.Clear();
                rho.Clear();
                q = (double[])gradient.Clone();
                var scale = 1 / Math.Max(1e-12, Math.Sqrt(Dot(gradient, gradient)));
                for (var i = 0; i < q.Length; i++) q[i] *= scale;
                slope = -Dot(gradient, q);
            }
            var step = 1.0;
            double[] next;
            double nextValue;
            double[] nextGradient;
            while (true)
            {
                next = new double[w.Length];
                for (var i = 0; i < w.Length; i++) next[i] = w[i] - step * q[i];
                (nextValue, nextGradient) = f(next);
                if (nextValue <= value + 1e-4 * step * slope || step < 1e-10) break;
                step *= 0.5;
            }
            if (step < 1e-10) break;
            var sk = new double[w.Length];
            var yk = new double[w.Length];
            for (var i = 0; i < w.Length; i++)
            {
                sk[i] = next[i] - w[i];
                yk[i] = nextGradient[i] - gradient[i];
            }
            var sy = Dot(sk, yk);
            if (sy > 1e-12)
            {
                if (s.Count == Memory)
                {
                    s.RemoveAt(0);
                    y.RemoveAt(0);
                    rho.RemoveAt(0);
                }
                s.Add(sk);
                y.Add(yk);
                rho.Add(1 / sy);
            }
            var decrease = value - nextValue;
            Array.Copy(next, w, w.Length);
            value = nextValue;
            gradient = nextGradient;
            if (decrease <= tolerance * 1e-3) break;
        }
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

    static void Axpy(double a, ReadOnlySpan<double> x, Span<double> y)
    {
        var width = Vector<double>.Count;
        var factor = new Vector<double>(a);
        var i = 0;
        for (; i <= x.Length - width; i += width) (new Vector<double>(y.Slice(i, width)) + factor * new Vector<double>(x.Slice(i, width))).CopyTo(y.Slice(i, width));
        for (; i < x.Length; i++) y[i] += a * x[i];
    }
}
