using System.Numerics;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>One answered phrase as the classifier learns it: its fingerprint, its style (<see cref="VoiceStyle"/>), the
/// character it is (null: «No es de la lista» or a character with too few answers) and the file it comes from.</summary>
internal sealed record ClassifierSample(float[] Vector, float[] Style, Guid? Voice, Guid Group);

/// <summary>D234: a per-project classifier that tells characters apart when recognition leaves a phrase doubtful. A
/// multinomial logistic regression (L2, C 0.3, classes weighted by their size) over the standardized fingerprint and style,
/// with missing style values taken as the training median, trained on the answered phrases; a phrase is «sure» when the
/// likeliest class reaches <see cref="FixedThreshold"/> (D237). Measured on one series where one actor plays two characters
/// (EXPERIMENT_LOG 2026-12-12). It only ever chooses between characters: its «none» never rejects.</summary>
internal sealed class VoiceClassifier
{
    /// <summary>The classifier is used only with at least two characters with this many answered phrases each (references or
    /// «con ruido») and as many «No es de la lista» (measured: with 8 per class held out by episode, at most 2 % wrong).</summary>
    public const int MinAnswers = 8;
    public const double C = 0.3;
    /// <summary>D237: the classifier is sure from this probability on. It replaced D234's threshold from cross-validation (the
    /// lowest whose held-out error was at most 2 %), which a handful of confident «No es de la lista» answers drove up to 0.97–0.99
    /// and down again as answers came in; at 0.80 my listening found 6 of 7 right (the miss a mixed phrase).</summary>
    public const double FixedThreshold = 0.80;

    readonly Guid?[] _classes;
    readonly int _size;
    readonly double[] _median;
    readonly double[] _mean;
    readonly double[] _scale;
    readonly double[] _weights;   // classes × (features + 1), the bias last
    public double Threshold { get; private init; }
    public IReadOnlyList<Guid?> Classes => _classes;

    VoiceClassifier(Guid?[] classes, int size, double[] median, double[] mean, double[] scale, double[] weights)
    {
        _classes = classes;
        _size = size;
        _median = median;
        _mean = mean;
        _scale = scale;
        _weights = weights;
    }

    /// <summary>The classifier for a project's answers, or null when they are too few or come from a single file.
    /// <paramref name="characters"/> are the characters
    /// recognition can give (enough references); answers for any other character count as «none».</summary>
    public static VoiceClassifier? Train(IReadOnlyList<ClassifierSample> samples, IReadOnlyCollection<Guid> characters)
    {
        if (samples.Count == 0) return null;
        var vectorSize = samples.GroupBy(s => s.Vector.Length).MaxBy(g => g.Count())!.Key;
        var usable = samples.Where(s => s.Vector.Length == vectorSize && s.Style.Length == VoiceStyle.Count).ToList();
        var counts = usable.Where(s => s.Voice is not null).GroupBy(s => s.Voice!.Value).ToDictionary(g => g.Key, g => g.Count());
        var kept = characters.Where(c => counts.GetValueOrDefault(c) >= MinAnswers).OrderBy(c => c).ToList();
        var rejected = usable.Count(s => s.Voice is null);
        if (kept.Count < 2 || rejected < MinAnswers) return null;
        var keptSet = kept.ToHashSet();
        var labels = usable.Select(s => s.Voice is { } v && keptSet.Contains(v) ? (Guid?)v : null).ToArray();
        var classes = kept.Select(c => (Guid?)c).Prepend(null).ToArray();
        var classOf = labels.Select(l => Array.IndexOf(classes, l)).ToArray();
        var rows = usable.Select(s => Row(s.Vector, s.Style)).ToArray();

        // Answers from a single file are too narrow to trust.
        if (usable.Select(s => s.Group).Distinct().Count() < 2) return null;
        return Fit(rows, classOf, classes, null).With(FixedThreshold);
    }

    VoiceClassifier With(double threshold) => new(_classes, _size, _median, _mean, _scale, _weights) { Threshold = threshold };

    static double[] Row(float[] vector, float[] style)
    {
        var row = new double[vector.Length + style.Length];
        for (var i = 0; i < vector.Length; i++) row[i] = vector[i];
        for (var i = 0; i < style.Length; i++) row[vector.Length + i] = style[i];
        return row;
    }

    /// <summary>The character a doubtful phrase is, when the classifier is sure of one; null otherwise («none» or unsure).</summary>
    public Guid? Decide(float[] vector, float[] style)
    {
        if (vector.Length + style.Length != _size) return null;
        var p = Probabilities(Row(vector, style));
        var top = Array.IndexOf(p, p.Max());
        return p[top] >= Threshold - 1e-12 ? _classes[top] : null;
    }

    /// <summary>The class probabilities of a raw row (fingerprint then style).</summary>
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
        return Softmax(z);
    }

    static double[] Softmax(double[] z)
    {
        var max = z.Max();
        var p = new double[z.Length];
        double sum = 0;
        for (var c = 0; c < z.Length; c++) sum += p[c] = Math.Exp(z[c] - max);
        for (var c = 0; c < z.Length; c++) p[c] /= sum;
        return p;
    }

    /// <summary>Imputes, standardizes and fits on <paramref name="rows"/>, starting from <paramref name="start"/> when given.</summary>
    static VoiceClassifier Fit(double[][] rows, int[] classOf, Guid?[] classIds, double[]? start)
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
        // Classes weighted by their size («balanced»): n / (classes present × their count).
        var counts = new int[classes];
        foreach (var c in classOf) counts[c]++;
        var present = counts.Count(c => c > 0);
        var weight = classOf.Select(c => n / (double)(present * counts[c])).ToArray();
        var weights = start is { Length: > 0 } && start.Length == classes * stride ? (double[])start.Clone() : new double[classes * stride];
        Minimize(weights, w => Loss(w, x, classOf, weight, n, stride, classes));
        return new VoiceClassifier(classIds, size, median, mean, scale, weights);
    }

    /// <summary>The weighted cross-entropy plus the L2 penalty (the bias is not penalized), and its gradient.</summary>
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

    /// <summary>L-BFGS (ten pairs) with a backtracking Armijo line search; deterministic.</summary>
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
            // The two-loop recursion.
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
                // Not a descent direction: start the memory again from the gradient.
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

    /// <summary>D234's rule for one phrase that nobody labeled or answered: what recognition decides stays; a phrase it leaves
    /// doubtful for its likeliest character becomes the classifier's character when the classifier is sure of one; anything
    /// else (the classifier says «none», is unsure, is missing, or the phrase has no style yet) stays as it was.</summary>
    public static VoiceMatch Combine(VoiceMatch match, VoiceModel? likeliest, float[] vector, float[]? style, VoiceClassifier? classifier)
    {
        if (classifier is null || style is null || match.VoiceId is not null || likeliest is null || match.BestId != likeliest.Id
            || !VoiceMatcher.Doubtful(match, likeliest)) return match;
        return classifier.Decide(vector, style) is { } voice ? match with { VoiceId = voice } : match;
    }
}
