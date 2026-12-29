using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>One word of a transcript, with its times in seconds from the start of the prepared audio.</summary>
internal sealed record TranscriptWord(double Start, double End, string Text, double Probability);

/// <summary>One segment of a transcript as faster-whisper returns it: its words and its quality.</summary>
internal sealed record TranscriptSegment(double Start, double End, string Text, double AverageLogProbability, IReadOnlyList<TranscriptWord> Words);

/// <summary>A file's transcript: the language it was transcribed in and its segments.</summary>
internal sealed record Transcript(string? Language, double DurationSeconds, IReadOnlyList<TranscriptSegment> Segments);

/// <summary>A phrase of a prepared file (S4): a stretch of speech short enough to be a clip, with its
/// text, in seconds from the start of the prepared audio.</summary>
internal sealed record SplitPhrase(double Start, double End, string Text, double Quality, IReadOnlyList<TranscriptWord>? Words = null);

/// <summary>The numbers of slice S4's preparation and voices (D15, D85–D87). The ones marked
/// «measured» come from the fixture measurement in research/s4-voices.</summary>
internal static class VoiceRules
{
    /// <summary>A phrase starts again after a pause longer than this, in seconds (prototype).</summary>
    public const double PauseSplit = 0.45;
    /// <summary>A sentence end followed by at least this gap starts a new phrase (prototype).</summary>
    public const double SentenceGap = 0.04;
    /// <summary>A phrase that runs longer than this is cut at the next word (prototype).</summary>
    public const double MaxRunning = 8.5;
    public const double MinPhrase = 0.12;
    public const double MaxPhrase = 10;
    /// <summary>Phrases shorter than this get no voice fingerprint (prototype).</summary>
    public const double MinFingerprint = 0.4;
    /// <summary>A phrase longer than this whose first and last <see cref="EdgeSeconds"/> sound like
    /// different voices is mixed («unstable», prototype).</summary>
    public const double StableCheck = 3.5;
    public const double EdgeSeconds = 1.8;
    public const double StableMinimum = 0.50;
    /// <summary>Voice groups merge while their average cosine distance is below this (prototype).</summary>
    public const double GroupDistance = 0.48;
    /// <summary>Samples are 0.6–7 s long and at least 12 s apart within a group (prototype).</summary>
    public const double SampleMin = 0.6;
    public const double SampleMax = 7;
    public const double SampleSpacing = 12;
    public const double SampleShort = 1.4;
    /// <summary>Varied samples per source (D87 point 3), at most three per voice group.</summary>
    public const int SampleLimit = 24;
    public const int SamplesPerGroup = 3;
    /// <summary>«Otras 10».</summary>
    public const int MoreSamples = 10;
    /// <summary>A character is recognized from this many references (D87 point 5).</summary>
    public const int MinReferences = 3;
    /// <summary>A source asks the single-voice question when its largest voice group holds at least
    /// this share of its speech (D85, D87 point 6), with groups merged up to
    /// <see cref="SingleVoiceDistance"/>. Measured on the S4 fixtures: single-voice files 0.90–1.00,
    /// mixed files 0.34–0.75. The sample groups (0.48) split one voice into many and cannot decide this.</summary>
    public const double SingleVoiceShare = 0.85;
    public const double SingleVoiceDistance = 0.80;
    /// <summary>A single-voice source asks its question only while more than this share of its speech
    /// matches no character (D87 point 7; D90 removed the notice for other files).</summary>
    public const double UnrecognizedShare = 0.25;
    /// <summary>A character's suggestions (D90, D91: fewer, since they renew with every answer): doubtful
    /// phrases, then phrases already attributed to it.</summary>
    public const int SuggestionLimit = 3;
    public const int AttributedLimit = 1;
    /// <summary>D278 (<see cref="Domain.NearestAnswers"/>): my nearest answer names the voice of a phrase nobody answered when the two
    /// fingerprints are at least <see cref="NearAnswer"/> alike; otherwise, the nearest at least <see cref="AgreeSimilarity"/> alike,
    /// <see cref="AgreeAnswers"/> of the <see cref="NearestCount"/> nearest that agree (measured on copies of «The simpsons» and
    /// «Futurama», 2026-12-22).</summary>
    public const double NearAnswer = 0.5;
    public const int NearestCount = 5;
    public const int AgreeAnswers = 4;
    public const double AgreeSimilarity = 0.35;
    /// <summary>D278: two samples whose fingerprints are at least this alike count as the same voice, which never comes twice in a row
    /// when another sample can come between.</summary>
    public const double SameVoice = 0.5;
    /// <summary>D278: «No» answers are one voice while their fingerprints are this alike on average (average linkage), and that voice
    /// is offered as a possible new character from this many «No» in this many files.</summary>
    public const double NewVoiceSimilarity = 0.5;
    public const int NewVoiceAnswers = 3;
    public const int NewVoiceItems = 2;
    /// <summary>D278: a possible new character lets me hear this many of its «No», the most typical first.</summary>
    public const int NewVoicePhrases = 6;
    /// <summary>D307 (<see cref="Domain.NearName"/>): how far from a phrase that says a character's name its voice is looked for, at most
    /// this many phrases before and as many after; names said within a minute are one moment.</summary>
    public const long NameReachMs = 20_000;
    public const int NameTurns = 4;
    public const long NameMomentMs = 60_000;
    /// <summary>D307: a phrase shorter than this says too little about a voice nobody has confirmed.</summary>
    public const double NameSampleMin = 1.0;
    /// <summary>D307: this many phrases near the name, spread over the project, are compared with as many heard anywhere (half of what
    /// was measured first found the same voices in a fifth of the time); the voices offered in turns, and the cards.</summary>
    public const int NamePhrases = 1500;
    public const int NameVoices = 3;
    public const int NameLimit = 24;
    /// <summary>D307: a character's own name said fewer times than this may be written another way in the transcripts: the name one letter
    /// away that is said at least as many times more often is looked for instead, when it has this many letters.</summary>
    public const int NameSaidEnough = 10;
    public const int NameLetters = 5;
    /// <summary>D307: the names I can look for in one character.</summary>
    public const int NameMax = 5;
    /// <summary>The meter (D93) compares recognition now with recognition before the project's last answers.</summary>
    public const int LearningAnswers = 5;
    /// <summary>D314: a character has enough answers with this many references once the bar is this high, or with
    /// <see cref="EnoughAnyway"/> whatever the bar says, since with few phrases it keeps jumping. Measured on 18 characters of eight
    /// projects of mine by giving recognition only my first answers: a bar of 0.95 asks for 22 references instead of 16 (median) and
    /// recognizes the same (EXPERIMENT_LOG, 2026-12-27).</summary>
    public const int EnoughReferences = 10;
    public const double EnoughSettled = 0.90;
    public const int EnoughAnyway = 40;
    /// <summary>A sample plays a little before its start and after its end (D94, measured: speech goes on past
    /// the stored end by 0.26 s at p90), never into its neighbours.</summary>
    public const long PlayLeadMs = 100;
    public const long PlayTailMs = 250;
    /// <summary>The automatic minimum similarity (D91) is searched between these, by hundredths: D88's scale,
    /// from «Muy permisiva» to «Muy estricta» (review: a tight set of references must not push it higher).</summary>
    public const double AutoMinLow = 0.25;
    public const double AutoMinHigh = 0.45;
    /// <summary>A phrase is doubtful for its likeliest character when it comes this close to the
    /// strictness without passing it.</summary>
    public const double DoubtfulBand = 0.10;
    /// <summary>How a phrase is compared with a character's references: the centroid had the best
    /// recall at every error level on the S4 fixtures, and its false accepts do not grow with more
    /// references (D88).</summary>
    public const VoiceScoring Scoring = VoiceScoring.Centroid;
    /// <summary>Changes when phrases, fingerprints or groups would come out differently.</summary>
    public const string PipelineVersion = "s5-prepare-1";

    /// <summary>Splits each segment's words into phrases like the prototype: on a pause, on a sentence
    /// end followed by a gap, or when a phrase runs too long; phrases outside 0.12–10 s are dropped.</summary>
    public static IReadOnlyList<SplitPhrase> Split(Transcript transcript)
    {
        var phrases = new List<SplitPhrase>();
        foreach (var segment in transcript.Segments)
        {
            var pending = new List<TranscriptWord>();
            foreach (var word in segment.Words)
            {
                if (word.End <= word.Start || string.IsNullOrWhiteSpace(word.Text)) continue;
                if (pending.Count > 0)
                {
                    var gap = word.Start - pending[^1].End;
                    var sentenceEnd = pending[^1].Text.TrimEnd().EndsWith('.') || pending[^1].Text.TrimEnd().EndsWith('?') || pending[^1].Text.TrimEnd().EndsWith('!');
                    var elapsed = word.End - pending[0].Start;
                    if (gap > PauseSplit || (sentenceEnd && gap >= SentenceGap) || elapsed > MaxRunning)
                    {
                        Add(phrases, pending, segment.AverageLogProbability);
                        pending = [];
                    }
                }
                pending.Add(word);
            }
            if (pending.Count > 0) Add(phrases, pending, segment.AverageLogProbability);
        }
        return phrases;
    }

    static void Add(List<SplitPhrase> phrases, List<TranscriptWord> words, double quality)
    {
        var start = words[0].Start;
        var end = words[^1].End;
        if (end - start < MinPhrase || end - start > MaxPhrase) return;
        var text = string.Concat(words.Select(w => w.Text)).Trim();
        phrases.Add(new SplitPhrase(start, end, text, quality, words.ToList()));
    }

    /// <summary>A phrase's identity: its file's audio and its span, so preparing the same audio again
    /// gives the same phrases the same ids, wherever the library is.</summary>
    public static string PhraseId(string audioSha256, long startMs, long endMs) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{audioSha256}|{startMs}|{endMs}")))[..20];

    /// <summary>What a preparation depends on: the audio, the range, the language, the models and this
    /// pipeline. A file whose stored identity differs is prepared again.</summary>
    public static string PreparationIdentity(string audioSha256, long? rangeStartMs, long? rangeEndMs, string? language, string modelsFingerprint) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{PipelineVersion}|{audioSha256}|{rangeStartMs}|{rangeEndMs}|{language}|{modelsFingerprint}")))[..32];
}

internal enum VoiceScoring { Centroid, TopTwo, Max }

/// <summary>Vector helpers for L2-normalised voice fingerprints.</summary>
internal static class VoiceMath
{
    public static double Dot(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        double sum = 0;
        for (var i = 0; i < a.Length && i < b.Length; i++) sum += a[i] * (double)b[i];
        return sum;
    }

    /// <summary>D278: <see cref="Dot"/> in single precision, several values at once: for comparing a phrase with many answers, where
    /// the last digits never decide.</summary>
    public static double DotFast(float[] a, float[] b)
    {
        var length = Math.Min(a.Length, b.Length);
        var width = System.Numerics.Vector<float>.Count;
        var sum = System.Numerics.Vector<float>.Zero;
        var i = 0;
        for (; i + width <= length; i += width)
            sum += new System.Numerics.Vector<float>(a, i) * new System.Numerics.Vector<float>(b, i);
        double total = System.Numerics.Vector.Sum(sum);
        for (; i < length; i++) total += a[i] * (double)b[i];
        return total;
    }

    public static float[] Normalize(float[] vector)
    {
        var norm = Math.Sqrt(Dot(vector, vector));
        if (norm <= 1e-8) return vector;
        var result = new float[vector.Length];
        for (var i = 0; i < vector.Length; i++) result[i] = (float)(vector[i] / norm);
        return result;
    }

    public static float[] Mean(IEnumerable<float[]> vectors)
    {
        float[]? sum = null;
        var count = 0;
        foreach (var vector in vectors)
        {
            sum ??= new float[vector.Length];
            for (var i = 0; i < vector.Length && i < sum.Length; i++) sum[i] += vector[i];
            count++;
        }
        if (sum is null) return [];
        for (var i = 0; i < sum.Length; i++) sum[i] /= count;
        return sum;
    }

    public static byte[] ToBytes(float[] vector)
    {
        var bytes = new byte[vector.Length * 4];
        Buffer.BlockCopy(vector, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    public static float[] FromBytes(byte[] bytes)
    {
        var vector = new float[bytes.Length / 4];
        Buffer.BlockCopy(bytes, 0, vector, 0, vector.Length * 4);
        return vector;
    }

    /// <summary>How much a vector resembles a set of references, by <paramref name="scoring"/>.</summary>
    public static double Score(float[] vector, IReadOnlyList<float[]> references, VoiceScoring scoring, float[]? centroid = null)
    {
        if (references.Count == 0) return double.NegativeInfinity;
        switch (scoring)
        {
            case VoiceScoring.Centroid:
                return Dot(vector, centroid ?? Normalize(Mean(references)));
            case VoiceScoring.Max:
                return references.Max(r => Dot(vector, r));
            default:
                double first = double.NegativeInfinity, second = double.NegativeInfinity;
                foreach (var reference in references)
                {
                    var value = Dot(vector, reference);
                    if (value > first)
                    {
                        second = first;
                        first = value;
                    }
                    else if (value > second) second = value;
                }
                return double.IsNegativeInfinity(second) ? first : (first + second) / 2;
        }
    }
}

/// <summary>M2: fingerprints laid out for comparing a great many phrases with them (the «No es de la lista» answers, D237), so a
/// project ten times Futurama's is recognized in well under a second instead of 40 (EXPERIMENT_LOG, 2026-12-17). They are kept in
/// blocks of <see cref="Vector{T}.Count"/> fingerprints, dimension by dimension, so one multiply-add compares a phrase with a whole
/// block. Those single-precision sums only choose the candidates: the highest is <see cref="VoiceMath.Dot"/>'s double-precision value of
/// the fingerprints within a bound of the best sum, so <see cref="Max"/> answers what the plain loop over every fingerprint answers, to
/// the last digit. A fingerprint of another length (an older voice model) or holding a value that is not a number is compared one by
/// one, as before.</summary>
internal sealed class FingerprintSet
{
    static readonly int Width = Vector<float>.Count;
    readonly float[][] _block;
    readonly float[][] _loose;
    readonly float[] _packed;
    readonly int _size;
    readonly int _blocks;
    readonly double _norm;

    public FingerprintSet(IReadOnlyList<float[]> fingerprints)
    {
        Count = fingerprints.Count;
        // The block takes the commonest length among the fingerprints whose values are all numbers.
        _size = fingerprints.Where(Finite).GroupBy(f => f.Length).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key).FirstOrDefault()?.Key ?? 0;
        _block = fingerprints.Where(f => f.Length == _size && _size > 0 && Finite(f)).ToArray();
        _loose = fingerprints.Where(f => !(f.Length == _size && _size > 0 && Finite(f))).ToArray();
        _blocks = (_block.Length + Width - 1) / Width;
        _packed = new float[_blocks * _size * Width];
        for (var i = 0; i < _block.Length; i++)
        {
            var (block, lane) = Math.DivRem(i, Width);
            for (var d = 0; d < _size; d++) _packed[(block * _size + d) * Width + lane] = _block[i][d];
            _norm = Math.Max(_norm, Math.Sqrt(VoiceMath.Dot(_block[i], _block[i])));
        }
    }

    public static readonly FingerprintSet Empty = new([]);

    public int Count { get; }

    /// <summary>Room <see cref="Max"/> needs for its sums.</summary>
    public int ScratchLength => _blocks * Width;

    static bool Finite(float[] vector)
    {
        foreach (var value in vector)
            if (!float.IsFinite(value)) return false;
        return true;
    }

    /// <summary>The highest <see cref="VoiceMath.Dot"/> of <paramref name="vector"/> with these fingerprints, as
    /// <c>Enumerable.Max</c> gives it over all of them (a value that is not a number counts only when every one is); negative infinity
    /// without fingerprints. <paramref name="scratch"/> holds at least <see cref="ScratchLength"/> values.</summary>
    public double Max(float[] vector, float[] scratch)
    {
        if (Count == 0) return double.NegativeInfinity;
        if (vector.Length != _size || _block.Length == 0 || !Finite(vector)) return Finish(vector, null);
        Sums(vector, scratch);
        return Finish(vector, scratch);
    }

    /// <summary>M2: <see cref="Max"/> for four phrases at once, so the fingerprints are read from memory once for the four (one phrase
    /// at a time, reading them was what took the time). <paramref name="scratch"/> holds four times <see cref="ScratchLength"/>.</summary>
    public void Max4(float[] a, float[] b, float[] c, float[] d, Span<double> results, float[] scratch)
    {
        if (Count == 0)
        {
            results[..4].Fill(double.NegativeInfinity);
            return;
        }
        if (!(Width == 8 && System.Runtime.Intrinsics.X86.Fma.IsSupported) || _block.Length == 0 || !Fits(a) || !Fits(b) || !Fits(c) || !Fits(d))
        {
            results[0] = Max(a, scratch);
            results[1] = Max(b, scratch);
            results[2] = Max(c, scratch);
            results[3] = Max(d, scratch);
            return;
        }
        Sums4(a, b, c, d, scratch);
        var length = ScratchLength;
        results[0] = Finish(a, scratch.AsSpan(0, length));
        results[1] = Finish(b, scratch.AsSpan(length, length));
        results[2] = Finish(c, scratch.AsSpan(2 * length, length));
        results[3] = Finish(d, scratch.AsSpan(3 * length, length));
    }

    bool Fits(float[] vector) => vector.Length == _size && Finite(vector);

    /// <summary>The highest exact product, from the single-precision sums when there are some (null: every fingerprint compared one by
    /// one), then the loose fingerprints.</summary>
    double Finish(float[] vector, ReadOnlySpan<float> sums)
    {
        var best = double.NaN;
        void Take(double value)
        {
            if (double.IsNaN(best) || value > best) best = value;
        }
        if (sums.IsEmpty)
        {
            foreach (var row in _block) Take(VoiceMath.Dot(vector, row));
        }
        else
        {
            var count = _block.Length;
            var i = 0;
            var top = float.NegativeInfinity;
            if (Vector.IsHardwareAccelerated && count >= Width)
            {
                var highest = new Vector<float>(float.NegativeInfinity);
                for (; i + Width <= count; i += Width) highest = Vector.Max(highest, new Vector<float>(sums.Slice(i, Width)));
                for (var k = 0; k < Width; k++) top = Math.Max(top, highest[k]);
            }
            for (; i < count; i++) top = Math.Max(top, sums[i]);
            // Each sum is within size · 2^-24 · |vector| · |fingerprint| of the exact product (one rounding per multiply-add); four
            // times that bound, on each side, keeps every fingerprint that could be the true highest.
            var bound = 4 * _size * Math.ScaleB(1.0, -24) * Math.Sqrt(VoiceMath.Dot(vector, vector)) * _norm * 2 + 1e-12;
            var floor = (float)(top - bound);
            i = 0;
            if (Vector.IsHardwareAccelerated)
            {
                var low = new Vector<float>(floor);
                for (; i + Width <= count; i += Width)
                {
                    if (!Vector.GreaterThanOrEqualAny(new Vector<float>(sums.Slice(i, Width)), low)) continue;
                    for (var k = i; k < i + Width; k++)
                        if (sums[k] >= top - bound) Take(VoiceMath.Dot(vector, _block[k]));
                }
            }
            for (; i < count; i++)
                if (sums[i] >= top - bound) Take(VoiceMath.Dot(vector, _block[i]));
        }
        foreach (var row in _loose) Take(VoiceMath.Dot(vector, row));
        return best;
    }

    /// <summary>The sums of four phrases with the whole block: two blocks at a time, each block's fingerprints loaded once for the
    /// four phrases.</summary>
    void Sums4(float[] a, float[] b, float[] c, float[] d, float[] scratch)
    {
        const int W = 8;
        var size = _size;
        var stride = size * W;
        var length = ScratchLength;
        ref var packed = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(_packed);
        ref var output = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(scratch);
        ref var ra = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(a);
        ref var rb = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(b);
        ref var rc = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(c);
        ref var rd = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(d);
        var block = 0;
        for (; block < _blocks; block += 2)
        {
            var two = block + 1 < _blocks;
            var o0 = block * stride;
            var o1 = two ? o0 + stride : o0;
            var zero = System.Runtime.Intrinsics.Vector256<float>.Zero;
            System.Runtime.Intrinsics.Vector256<float> a0 = zero, b0 = zero, c0 = zero, d0 = zero, a1 = zero, b1 = zero, c1 = zero, d1 = zero;
            for (var k = 0; k < size; k++)
            {
                var p0 = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, (nuint)(o0 + k * W));
                var p1 = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, (nuint)(o1 + k * W));
                var x = System.Runtime.Intrinsics.Vector256.Create(System.Runtime.CompilerServices.Unsafe.Add(ref ra, k));
                var y = System.Runtime.Intrinsics.Vector256.Create(System.Runtime.CompilerServices.Unsafe.Add(ref rb, k));
                var z = System.Runtime.Intrinsics.Vector256.Create(System.Runtime.CompilerServices.Unsafe.Add(ref rc, k));
                var w = System.Runtime.Intrinsics.Vector256.Create(System.Runtime.CompilerServices.Unsafe.Add(ref rd, k));
                a0 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(x, p0, a0);
                b0 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(y, p0, b0);
                c0 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(z, p0, c0);
                d0 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(w, p0, d0);
                a1 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(x, p1, a1);
                b1 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(y, p1, b1);
                c1 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(z, p1, c1);
                d1 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(w, p1, d1);
            }
            var at = (nuint)(block * W);
            System.Runtime.Intrinsics.Vector256.StoreUnsafe(a0, ref output, at);
            System.Runtime.Intrinsics.Vector256.StoreUnsafe(b0, ref output, at + (nuint)length);
            System.Runtime.Intrinsics.Vector256.StoreUnsafe(c0, ref output, at + (nuint)(2 * length));
            System.Runtime.Intrinsics.Vector256.StoreUnsafe(d0, ref output, at + (nuint)(3 * length));
            if (!two) continue;
            System.Runtime.Intrinsics.Vector256.StoreUnsafe(a1, ref output, at + W);
            System.Runtime.Intrinsics.Vector256.StoreUnsafe(b1, ref output, at + W + (nuint)length);
            System.Runtime.Intrinsics.Vector256.StoreUnsafe(c1, ref output, at + W + (nuint)(2 * length));
            System.Runtime.Intrinsics.Vector256.StoreUnsafe(d1, ref output, at + W + (nuint)(3 * length));
        }
    }

    /// <summary>The single-precision dot products of <paramref name="vector"/> with every fingerprint of the block, four blocks at a
    /// time with two sums each, so the processor's multiply-adds overlap. With AVX2 and FMA (every card Clipper runs with has such a
    /// processor beside it) the multiply-add is one instruction; elsewhere a multiply and an add.</summary>
    void Sums(float[] vector, float[] scratch)
    {
        if (Width == 8 && System.Runtime.Intrinsics.X86.Fma.IsSupported) SumsFma(vector, scratch);
        else SumsPortable(vector, scratch);
    }

    void SumsFma(float[] vector, float[] scratch)
    {
        const int W = 8;
        var size = _size;
        var stride = size * W;
        ref var packed = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(_packed);
        ref var output = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(scratch);
        ref var input = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(vector);
        var b = 0;
        for (; b + 4 <= _blocks; b += 4)
        {
            var a0 = System.Runtime.Intrinsics.Vector256<float>.Zero;
            var a1 = a0; var a2 = a0; var a3 = a0; var c0 = a0; var c1 = a0; var c2 = a0; var c3 = a0;
            var o = b * stride;
            var d = 0;
            for (; d + 2 <= size; d += 2)
            {
                var x = System.Runtime.Intrinsics.Vector256.Create(System.Runtime.CompilerServices.Unsafe.Add(ref input, d));
                var y = System.Runtime.Intrinsics.Vector256.Create(System.Runtime.CompilerServices.Unsafe.Add(ref input, d + 1));
                var at = (nuint)(o + d * W);
                a0 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(x, System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, at), a0);
                a1 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(x, System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, at + (nuint)stride), a1);
                a2 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(x, System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, at + (nuint)(2 * stride)), a2);
                a3 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(x, System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, at + (nuint)(3 * stride)), a3);
                c0 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(y, System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, at + W), c0);
                c1 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(y, System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, at + W + (nuint)stride), c1);
                c2 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(y, System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, at + W + (nuint)(2 * stride)), c2);
                c3 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(y, System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, at + W + (nuint)(3 * stride)), c3);
            }
            for (; d < size; d++)
            {
                var x = System.Runtime.Intrinsics.Vector256.Create(System.Runtime.CompilerServices.Unsafe.Add(ref input, d));
                var at = (nuint)(o + d * W);
                a0 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(x, System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, at), a0);
                a1 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(x, System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, at + (nuint)stride), a1);
                a2 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(x, System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, at + (nuint)(2 * stride)), a2);
                a3 = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(x, System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, at + (nuint)(3 * stride)), a3);
            }
            System.Runtime.Intrinsics.Vector256.StoreUnsafe(a0 + c0, ref output, (nuint)(b * W));
            System.Runtime.Intrinsics.Vector256.StoreUnsafe(a1 + c1, ref output, (nuint)((b + 1) * W));
            System.Runtime.Intrinsics.Vector256.StoreUnsafe(a2 + c2, ref output, (nuint)((b + 2) * W));
            System.Runtime.Intrinsics.Vector256.StoreUnsafe(a3 + c3, ref output, (nuint)((b + 3) * W));
        }
        for (; b < _blocks; b++)
        {
            var a = System.Runtime.Intrinsics.Vector256<float>.Zero;
            var o = b * stride;
            for (var d = 0; d < size; d++)
                a = System.Runtime.Intrinsics.X86.Fma.MultiplyAdd(System.Runtime.Intrinsics.Vector256.Create(System.Runtime.CompilerServices.Unsafe.Add(ref input, d)),
                    System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref packed, (nuint)(o + d * W)), a);
            System.Runtime.Intrinsics.Vector256.StoreUnsafe(a, ref output, (nuint)(b * W));
        }
    }

    void SumsPortable(float[] vector, float[] scratch)
    {
        var size = _size;
        var stride = size * Width;
        ref var packed = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(_packed);
        for (var b = 0; b < _blocks; b++)
        {
            Vector<float> a = default, c = default;
            var o = b * stride;
            var d = 0;
            for (; d + 2 <= size; d += 2)
            {
                a += new Vector<float>(vector[d]) * Vector.LoadUnsafe(ref packed, (nuint)(o + d * Width));
                c += new Vector<float>(vector[d + 1]) * Vector.LoadUnsafe(ref packed, (nuint)(o + (d + 1) * Width));
            }
            for (; d < size; d++) a += new Vector<float>(vector[d]) * Vector.LoadUnsafe(ref packed, (nuint)(o + d * Width));
            (a + c).CopyTo(scratch, b * Width);
        }
    }
}

/// <summary>Groups phrases whose voices are alike (prototype: agglomerative, cosine distance, average
/// linkage, merged while under 0.48). The groups are only a starting point for choosing varied
/// samples and for the single-voice question; they never become a character (D87 point 4).</summary>
internal static class VoiceGrouping
{
    /// <summary>Above this many phrases the groups are worked out on an even subset and the rest join
    /// the group of their most similar phrase, so a very long stream stays within memory.</summary>
    public const int MaxDirect = 4000;

    /// <summary>One group number per vector, numbered from 0 by first appearance.</summary>
    public static int[] Group(IReadOnlyList<float[]> vectors, double threshold = VoiceRules.GroupDistance)
    {
        var n = vectors.Count;
        if (n == 0) return [];
        if (n > MaxDirect)
        {
            var step = (double)n / MaxDirect;
            var subset = Enumerable.Range(0, MaxDirect).Select(i => (int)(i * step)).Distinct().ToList();
            var subsetGroups = Group(subset.Select(i => vectors[i]).ToList(), threshold);
            var result = new int[n];
            for (var i = 0; i < n; i++)
            {
                var best = 0;
                var bestValue = double.NegativeInfinity;
                for (var j = 0; j < subset.Count; j++)
                {
                    var value = VoiceMath.Dot(vectors[i], vectors[subset[j]]);
                    if (value > bestValue)
                    {
                        bestValue = value;
                        best = j;
                    }
                }
                result[i] = subsetGroups[best];
            }
            return Renumber(result);
        }
        // Average linkage by the nearest-neighbour chain, O(n²): the merges below the threshold give
        // the same groups as cutting the full tree, because average linkage never merges lower than
        // an earlier merge of the same branch.
        var distance = new float[n * n];
        for (var i = 0; i < n; i++)
        for (var j = i + 1; j < n; j++)
        {
            var d = (float)(1 - VoiceMath.Dot(vectors[i], vectors[j]));
            distance[i * n + j] = d;
            distance[j * n + i] = d;
        }
        var size = Enumerable.Repeat(1, n).ToArray();
        var active = Enumerable.Repeat(true, n).ToArray();
        var parent = Enumerable.Range(0, n).ToArray();
        int Find(int x)
        {
            while (parent[x] != x) x = parent[x] = parent[parent[x]];
            return x;
        }
        var chain = new List<int>();
        var remaining = n;
        while (remaining > 1)
        {
            if (chain.Count == 0) chain.Add(Array.IndexOf(active, true));
            var a = chain[^1];
            var previous = chain.Count >= 2 ? chain[^2] : -1;
            var b = -1;
            var best = float.PositiveInfinity;
            if (previous >= 0)
            {
                b = previous;
                best = distance[a * n + previous];
            }
            for (var k = 0; k < n; k++)
            {
                if (!active[k] || k == a) continue;
                var d = distance[a * n + k];
                if (d < best)
                {
                    best = d;
                    b = k;
                }
            }
            if (b == previous && previous >= 0)
            {
                chain.RemoveAt(chain.Count - 1);
                chain.RemoveAt(chain.Count - 1);
                if (best < threshold) parent[Find(b)] = Find(a);
                // Lance–Williams for average linkage: the merged cluster lives on in a.
                for (var k = 0; k < n; k++)
                {
                    if (!active[k] || k == a || k == b) continue;
                    var d = (size[a] * distance[a * n + k] + size[b] * distance[b * n + k]) / (size[a] + size[b]);
                    distance[a * n + k] = d;
                    distance[k * n + a] = d;
                }
                size[a] += size[b];
                active[b] = false;
                remaining--;
            }
            else chain.Add(b);
        }
        var groups = new int[n];
        for (var i = 0; i < n; i++) groups[i] = Find(i);
        return Renumber(groups);
    }

    static int[] Renumber(int[] groups)
    {
        var map = new Dictionary<int, int>();
        var result = new int[groups.Length];
        for (var i = 0; i < groups.Length; i++)
        {
            if (!map.TryGetValue(groups[i], out var number)) map[groups[i]] = number = map.Count;
            result[i] = number;
        }
        return result;
    }

    /// <summary>The share of the speech held by the largest group, by duration.</summary>
    public static double LargestShare(IReadOnlyList<int> groups, IReadOnlyList<double> durations)
    {
        var total = durations.Sum();
        if (total <= 0 || groups.Count == 0) return 0;
        return groups.Select((g, i) => (g, d: durations[i])).GroupBy(x => x.g).Max(g => g.Sum(x => x.d)) / total;
    }
}

/// <summary>One phrase as sample selection sees it.</summary>
internal sealed record SampleCandidate(int Index, double Start, double End, float[]? Vector, bool Unstable, int? Group);

/// <summary>Chooses varied samples like the prototype (D87 point 3): the best-supported group first,
/// then the groups farthest from those chosen; each group gives a central sample, a short one, then
/// other speaking styles, at least 12 s apart; at most three per group, 24 in all. The rest of the
/// eligible phrases follow, longest first, for «Otras 10».</summary>
internal static class SampleRanking
{
    const int MaxMembers = 600;

    /// <summary>The candidates' indices in the order they are offered.</summary>
    public static IReadOnlyList<int> Rank(IReadOnlyList<SampleCandidate> candidates, int limit = VoiceRules.SampleLimit, int perGroup = VoiceRules.SamplesPerGroup)
    {
        var eligible = candidates.Where(c => c.Vector is not null && !c.Unstable
            && c.End - c.Start >= VoiceRules.SampleMin && c.End - c.Start <= VoiceRules.SampleMax).ToList();
        if (eligible.Count == 0) return [];
        var groups = eligible.GroupBy(c => c.Group ?? 0).ToDictionary(g => g.Key, g => g.ToList());
        var ordered = groups.Keys.OrderBy(k => -groups[k].Count).ThenBy(k => k).ToList();
        var centers = ordered.Select(k => VoiceMath.Normalize(VoiceMath.Mean(groups[k].Select(c => c.Vector!)))).ToList();
        var chosen = new List<int> { 0 };
        var remaining = new SortedSet<int>(Enumerable.Range(1, ordered.Count - 1));
        var nearestCenter = centers.Select(c => VoiceMath.Dot(c, centers[0])).ToArray();
        while (remaining.Count > 0 && chosen.Count < limit)
        {
            var index = remaining.OrderByDescending(i => 1 - nearestCenter[i]).ThenBy(i => i).First();
            chosen.Add(index);
            remaining.Remove(index);
            for (var i = 0; i < centers.Count; i++) nearestCenter[i] = Math.Max(nearestCenter[i], VoiceMath.Dot(centers[i], centers[index]));
        }
        // Each chosen group gets one turn before a second or a third sample.
        var quotas = chosen.ToDictionary(i => ordered[i], _ => 0);
        var budget = limit;
        for (var round = 0; round < perGroup; round++)
        foreach (var key in chosen.Select(i => ordered[i]))
            if (budget > 0 && quotas[key] < groups[key].Count)
            {
                quotas[key]++;
                budget--;
            }
        var picksByGroup = new List<List<SampleCandidate>>();
        foreach (var key in chosen.Select(i => ordered[i]))
        {
            // A huge group (a long stream with one voice) is sampled evenly, so its similarity matrix stays
            // small; it gives three samples at most (review 9).
            var members = groups[key].Count <= MaxMembers ? groups[key]
                : Enumerable.Range(0, MaxMembers).Select(i => groups[key][(int)((long)i * groups[key].Count / MaxMembers)]).ToList();
            var center = VoiceMath.Normalize(VoiceMath.Mean(members.Select(c => c.Vector!)));
            var similarity = new double[members.Count, members.Count];
            for (var i = 0; i < members.Count; i++)
            for (var j = 0; j < members.Count; j++)
                similarity[i, j] = VoiceMath.Dot(members[i].Vector!, members[j].Vector!);
            var top = Math.Min(5, members.Count);
            var density = Enumerable.Range(0, members.Count)
                .Select(i => Enumerable.Range(0, members.Count).Select(j => similarity[i, j]).OrderByDescending(v => v).Take(top).Average()).ToArray();
            var nearest = Enumerable.Repeat(-1.0, members.Count).ToArray();
            var picks = new List<SampleCandidate>();
            for (var iteration = 0; iteration < quotas[key]; iteration++)
            {
                var available = Enumerable.Range(0, members.Count)
                    .Where(i => !picks.Any(p => Math.Abs(members[i].Start - p.Start) < VoiceRules.SampleSpacing)).ToList();
                if (iteration == 1)
                {
                    var shortOnes = available.Where(i => members[i].End - members[i].Start < VoiceRules.SampleShort).ToList();
                    if (shortOnes.Count > 0) available = shortOnes;
                }
                if (available.Count == 0) break;
                var pick = picks.Count == 0
                    ? available.OrderByDescending(i => VoiceMath.Dot(members[i].Vector!, center)).ThenBy(i => i).First()
                    : available.OrderByDescending(i => (1 - nearest[i]) * Math.Max(density[i], 0)).ThenBy(i => i).First();
                picks.Add(members[pick]);
                for (var i = 0; i < members.Count; i++) nearest[i] = Math.Max(nearest[i], similarity[i, pick]);
            }
            picksByGroup.Add(picks);
        }
        // Offered round by round: the first sample of every group, then the second ones, and so on.
        var result = new List<int>();
        for (var round = 0; picksByGroup.Any(p => p.Count > round); round++)
            foreach (var picks in picksByGroup.Where(p => p.Count > round))
                result.Add(picks[round].Index);
        var taken = result.ToHashSet();
        result.AddRange(eligible.Where(c => !taken.Contains(c.Index)).OrderByDescending(c => c.End - c.Start).ThenBy(c => c.Index).Select(c => c.Index));
        return result;
    }
}

/// <summary>A character as recognition sees it: its references and its strictness (D15).</summary>
internal sealed record VoiceModel(Guid Id, IReadOnlyList<float[]> References, double MinSimilarity, double Margin)
{
    public float[] Centroid { get; } = VoiceMath.Normalize(VoiceMath.Mean(References));
}

/// <summary>A character's automatic strictness (D91): the minimum similarity that best separates its
/// references, each held out from the others, from the voices marked «No es de la lista» — the most
/// references passing minus the most rejected voices passing, the higher value on a tie. Measured on the
/// my answers on one series, where a rejected voice can resemble the character more than some of its
/// own references; a rule chasing the most alike rejection cut recognition by more than half.</summary>
internal static class AutoStrictness
{
    /// <summary>The minimum similarity, or <paramref name="fallback"/> (Settings') without a rejection, with
    /// fewer than two references, or when no value separates them at all (review 1: a tie at nothing would
    /// otherwise pick the highest value and stop recognizing the character).</summary>
    public static double Minimum(IReadOnlyList<float[]> references, IReadOnlyList<float[]> rejected, double fallback)
    {
        // Fingerprints of another length (an older voice model) are left out rather than compared (review 9).
        if (references.Count == 0) return fallback;
        var size = references[0].Length;
        references = references.Where(v => v.Length == size).ToList();
        rejected = rejected.Where(v => v.Length == size).ToList();
        if (references.Count < 2 || rejected.Count == 0) return fallback;
        var sum = new double[references[0].Length];
        foreach (var r in references)
            for (var i = 0; i < sum.Length; i++) sum[i] += r[i];
        var held = new double[references.Count];
        for (var k = 0; k < references.Count; k++)
        {
            var rest = new float[sum.Length];
            for (var i = 0; i < sum.Length; i++) rest[i] = (float)(sum[i] - references[k][i]);
            held[k] = VoiceMath.Dot(references[k], VoiceMath.Normalize(rest));
        }
        var center = VoiceMath.Normalize(VoiceMath.Mean(references));
        var against = rejected.Select(v => VoiceMath.Dot(v, center)).ToArray();
        double best = double.MinValue, chosen = fallback;
        for (var step = (int)Math.Round(VoiceRules.AutoMinLow * 100); step <= (int)Math.Round(VoiceRules.AutoMinHigh * 100); step++)
        {
            var t = step / 100.0;
            var value = held.Count(s => s >= t) / (double)held.Length - against.Count(s => s >= t) / (double)against.Length;
            if (value >= best - 1e-12)
            {
                best = Math.Max(best, value);
                chosen = t;
            }
        }
        return best <= 1e-12 ? fallback : chosen;
    }
}

/// <summary>What recognition says about one phrase: the character it is (or null), and its likeliest
/// character with the score and the lead over the next one.</summary>
internal sealed record VoiceMatch(Guid? VoiceId, Guid? BestId, double BestScore, double Lead);

/// <summary>Recognition across a project (D86, D87 point 7): a phrase is a character's when it
/// resembles that character's references at least as much as its strictness asks and stands out from
/// the next character, or from what the user marked «No es de la lista», by its margin.</summary>
internal static class VoiceMatcher
{
    /// <summary><paramref name="against"/> (D237): the «No es de la lista» said on a character's own suggestions, which count in the
    /// lead only when that character is the likeliest («not X» says nothing about the others).</summary>
    public static VoiceMatch Match(float[] vector, IReadOnlyList<VoiceModel> voices, IReadOnlyList<float[]> others, VoiceScoring scoring = VoiceRules.Scoring,
        IReadOnlyDictionary<Guid, IReadOnlyList<float[]>>? against = null)
    {
        Guid? bestId = null;
        var best = double.NegativeInfinity;
        var second = double.NegativeInfinity;
        VoiceModel? bestVoice = null;
        foreach (var voice in voices)
        {
            if (voice.References.Count < VoiceRules.MinReferences) continue;
            var score = VoiceMath.Score(vector, voice.References, scoring, voice.Centroid);
            if (score > best)
            {
                second = best;
                best = score;
                bestId = voice.Id;
                bestVoice = voice;
            }
            else if (score > second) second = score;
        }
        // «No es de la lista» holds many different people, so the closest of them counts.
        if (others.Count > 0) second = Math.Max(second, VoiceMath.Score(vector, others, VoiceScoring.Max));
        if (bestVoice is null) return new VoiceMatch(null, null, 0, 0);
        if (against is not null && against.TryGetValue(bestVoice.Id, out var own) && own.Count > 0)
            second = Math.Max(second, VoiceMath.Score(vector, own, VoiceScoring.Max));
        var lead = double.IsNegativeInfinity(second) ? 1 : best - second;
        var recognized = best >= bestVoice.MinSimilarity - 1e-9 && lead >= bestVoice.Margin - 1e-9;
        return new VoiceMatch(recognized ? bestId : null, bestId, best, lead);
    }

    /// <summary>M2: <see cref="Match(float[], IReadOnlyList{VoiceModel}, IReadOnlyList{float[]}, VoiceScoring, IReadOnlyDictionary{Guid, IReadOnlyList{float[]}}?)"/>
    /// with the rejections laid out for speed (<see cref="FingerprintSet"/>), giving the same answer to the last digit; the centroids
    /// are compared as before. <paramref name="scratch"/> holds at least the longest set's <see cref="FingerprintSet.ScratchLength"/>.</summary>
    public static VoiceMatch Match(float[] vector, IReadOnlyList<VoiceModel> voices, FingerprintSet others, IReadOnlyDictionary<Guid, FingerprintSet>? against,
        float[] scratch, double? othersMax = null)
    {
        Guid? bestId = null;
        var best = double.NegativeInfinity;
        var second = double.NegativeInfinity;
        VoiceModel? bestVoice = null;
        foreach (var voice in voices)
        {
            if (voice.References.Count < VoiceRules.MinReferences) continue;
            var score = VoiceMath.Dot(vector, voice.Centroid);
            if (score > best)
            {
                second = best;
                best = score;
                bestId = voice.Id;
                bestVoice = voice;
            }
            else if (score > second) second = score;
        }
        if (others.Count > 0) second = Math.Max(second, othersMax ?? others.Max(vector, scratch));
        if (bestVoice is null) return new VoiceMatch(null, null, 0, 0);
        if (against is not null && against.TryGetValue(bestVoice.Id, out var own) && own.Count > 0)
            second = Math.Max(second, own.Max(vector, scratch));
        var lead = double.IsNegativeInfinity(second) ? 1 : best - second;
        var recognized = best >= bestVoice.MinSimilarity - 1e-9 && lead >= bestVoice.Margin - 1e-9;
        return new VoiceMatch(recognized ? bestId : null, bestId, best, lead);
    }

    /// <summary>A phrase that is <paramref name="voice"/>'s likeliest but misses its strictness by a
    /// little: S5 sends such clips to review.</summary>
    public static bool Doubtful(VoiceMatch match, VoiceModel voice) =>
        match.VoiceId is null && match.BestId == voice.Id && match.BestScore >= voice.MinSimilarity - VoiceRules.DoubtfulBand;
}
