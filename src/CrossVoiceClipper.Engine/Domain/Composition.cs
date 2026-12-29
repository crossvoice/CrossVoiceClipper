using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>A phrase of a character as the composer's inventory reads it (N2, D212): its file, its words and where the phrases
/// around it in the file end and start.</summary>
internal sealed record InventoryPhrase(string PhraseId, Guid ItemId, string Text, IReadOnlyList<PhraseWord> Words, long? PreviousEnd, long? NextStart);

/// <summary>A quiet stretch found in the audio between two words, in milliseconds of the audio copy. The experiment's rules
/// (<see cref="CutRule"/>) also note the quiet level it was found at (<see cref="Quiet"/>, 0 for the phrase's own) and mark a phrase's
/// outer edge taken from its words rather than from a pause (<see cref="Assumed"/>), and a pause after a sentence's last word that ends a
/// piece though shorter than <see cref="Composition.MinEndPauseMs"/> (<see cref="SentenceEnd"/>).</summary>
internal sealed record Pause(long StartMs, long EndMs, int Quiet = 0, bool Assumed = false, bool SentenceEnd = false);

/// <summary>Experiment (2026-12-12, the cut rule under music): alternatives read only by the live test mode «--live-cut-rule»; the
/// product always uses the default, both off. <see cref="LocalDipDb"/>: a frame is also quiet when it is this many dB under the voice of
/// the words beside the boundary (the 90th-percentile peak of their frames), so a pause over a steady music floor counts.
/// <see cref="PhraseEdges"/>: where no pause is found at a phrase's first or last edge (or the last one is shorter than
/// <see cref="Composition.MinEndPauseMs"/>), the edge is the phrase's own, cut as a clip is (<see cref="ExtractionRules.Cut"/>: 100 ms
/// before the first word, 250 ms after the last, never into a neighbouring phrase), when the neighbouring phrase on that side is at least
/// <see cref="EdgeGapMs"/> away from the phrase's words; <see cref="EdgeTailMs"/> replaces the clip's 250 ms after the last word.
/// <see cref="SentenceEnds"/>: a pause after a phrase's last word that ends a sentence («.», «?», «!») ends a piece at
/// <see cref="Composition.MinPauseFrames"/> (120 ms), not <see cref="Composition.MinEndPauseMs"/>: the next phrase is a reply or a new
/// sentence, not the same sentence going on.</summary>
internal sealed record CutRule(double LocalDipDb = 0, bool PhraseEdges = false, long EdgeGapMs = 200, long EdgeTailMs = ExtractionRules.TailMs,
    bool SentenceEnds = false)
{
    public static readonly CutRule Default = new();
}

/// <summary>A run of words of one phrase whose two edges fall on a real pause (N2 audit §5 A): where it is cut in the audio copy, its
/// words as said (<see cref="Text"/>) and as compared (<see cref="Key"/>), and the transcription's mean probability.</summary>
internal sealed record CutRun(Guid ItemId, string PhraseId, string PhraseText, int First, int Last, string Text, string Key, long StartMs, long EndMs,
    double Probability, int Clean = 0)
{
    /// <summary>D319: set when this is two sentences joined inside a scene: it has its own sound, and the edges here are its first piece's.</summary>
    public JoinedLine? Joined { get; init; }

    public long DurationMs => Joined?.DurationMs ?? EndMs - StartMs;
}

/// <summary>A word of the inventory: how often the character said it and whether it can be cut on its own (both edges on a pause);
/// a word that is not can still be part of a longer run.</summary>
internal sealed record InventoryWord(string Key, string Text, int Count, bool Cuttable);

/// <summary>M2: one phrase's share of an inventory (<see cref="Composition.Part"/>).</summary>
internal sealed record InventoryPart(IReadOnlyList<string> Counted, IReadOnlyList<CutRun> Runs);

/// <summary>A character's inventory: every word it said in the phrases recognized as its own, and its cuttable runs by key, each key with
/// its takes (the same words cut from different places), best take first.</summary>
internal sealed record Inventory(IReadOnlyList<InventoryWord> Words, IReadOnlyDictionary<string, IReadOnlyList<CutRun>> Runs)
{
    public static readonly Inventory Empty = new([], new Dictionary<string, IReadOnlyList<CutRun>>());

    /// <summary>A short signature of the runs, so a composition tried on this inventory is not tried again until it changes.</summary>
    public string Signature => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', Runs.Keys.Order(StringComparer.Ordinal)))))[..16];

    string? _version;
    int? _whole;

    /// <summary>D233: what a client shows of the inventory, as a short hash: the words with their counts and marks, and each run with its
    /// best take. Computed once per inventory (an inventory is kept while the same phrases make it, D231).</summary>
    public string Version => _version ??= Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
        string.Join('\n', Words.Select(w => $"{w.Key}:{w.Count}:{w.Cuttable}")) + "\n\n" +
        string.Join('\n', Runs.OrderBy(r => r.Key, StringComparer.Ordinal).Select(r => $"{r.Key}:{r.Value[0].ItemId:N}:{r.Value[0].StartMs}:{r.Value[0].EndMs}")))))[..16];

    /// <summary>D233 (169 A): the runs that are a whole phrase (some take of them says every word of its phrase).</summary>
    public int Whole => _whole ??= Runs.Count(r => r.Value.Any(t => Composition.LineKey(t.PhraseText) == r.Key));
}

/// <summary>D233 (169 A): a run that holds a word the line misses: its best take, the line's words it stands for, and the line with them
/// replaced by its text.</summary>
internal sealed record LineSwap(string Missing, CutRun Run, string Replaces, string Line);

/// <summary>The phrase composer's rules (N2, D212, Technical Architecture §31): the inventory with its cut rule, the grammar that holds
/// the language model to the character's runs, a line split back into runs, and the montage of the pieces.</summary>
internal static class Composition
{
    /// <summary>The peaks are one byte per 10 ms frame of the audio copy (S3).</summary>
    public const int FrameMs = 10;
    /// <summary>The shortest quiet stretch that counts as a pause: 120 ms, longer than a consonant's closure inside a word (60 ms let
    /// «There it is» be cut as if «it» stood between pauses, my check of the N2 candidate).</summary>
    public const int MinPauseFrames = 12;
    /// <summary>How far from faster-whisper's word edge a pause is looked for: the N2 measurement found its edges 100–200 ms off.</summary>
    public const long Reach = 200;
    /// <summary>How much further a phrase's first and last edge are looked past, so a whole pause fits beyond Whisper's late start or early
    /// end (never past the neighbouring phrases).</summary>
    public const long EdgeReach = 150;
    /// <summary>A frame is quiet when its peak is at most the phrase's level divided by this (about −24 dB).</summary>
    public const int QuietRatio = 16;
    /// <summary>How much of the pause a piece keeps before its first word and after its last.</summary>
    public const long Margin = 60;
    /// <summary>How much of the pause a piece keeps before its first word (<see cref="LeadMs"/>) and after its last (<see cref="TailMs"/>),
    /// from the pause's edges as <see cref="Refine"/> finds them: 60 ms cut soft endings («some», «oppositely», «and»; my check of the N2
    /// candidate).</summary>
    public const long LeadMs = 100;
    /// <summary>The shortest pause after a piece's last word: a word another follows almost at once (120–200 ms) is in connected speech, and
    /// cut alone its ending sounds clipped («get some training», «and so»; my check of the N2 candidate).</summary>
    public static long MinEndPauseMs = 200;
    /// <summary>How far a piece's edges can be nudged by hand from its run's (D219).</summary>
    public const long NudgeMs = 500;
    public const long TailMs = 150;
    /// <summary>The least voice between a piece's two pauses: 80 ms, and at least <see cref="MinVoiceShare"/> of its words' span as
    /// faster-whisper times it. Without it, a word Whisper places in a silence gets two pauses in that one silence and a piece with nothing
    /// in it (my check of the N2 candidate: «You're», a cut with its text and no voice).</summary>
    public const long MinVoiceMs = 80;
    public const double MinVoiceShare = 0.3;
    /// <summary>The most voice between a piece's pauses: 1.6 times its words' span as faster-whisper times it, plus 150 ms. More means the
    /// pauses are not the words' own and the piece says something else.</summary>
    public const double MaxVoiceRatio = 1.6;
    public const long MaxVoiceExtraMs = 150;
    public const int MaxRunWords = 10;
    /// <summary>The least faster-whisper probability of a word in a run (D220): below it, 1.4 % of a real project's words.</summary>
    public const double MinWordProbability = 0.5;
    /// <summary>The fewest pieces in a line the model proposes: one run alone is a line the character said, not a new one.</summary>
    public const int MinProposedPieces = 2;
    /// <summary>The most pieces in a line the model proposes: more made lines of loose fragments with no sense (my check of the N2
    /// candidate, «Fight for the King has something to Do 11, 11?»); a typed line keeps <see cref="MaxPieces"/>.</summary>
    public const int MaxProposedPieces = 4;
    /// <summary>The most single-word pieces in a line the model proposes: the rest are runs of several words, so a line is a few phrases
    /// joined, not loose words strung together (my check of the N2 candidate).</summary>
    public const int MaxSingleWordPieces = 1;
    /// <summary>A request in the Compositor can ask for longer lines than a soundboard category: a joke has a setup and a punchline, up to
    /// about 40 words (my note on the N2 candidate). Six pieces were too few for one (my check of `n2.8`, «a joke about anything»): its
    /// lines may have up to twelve pieces, several sentences, three of them single words.</summary>
    public const int RequestMaxPieces = 12;
    public const int RequestMaxSingleWordPieces = 3;
    /// <summary>The longest composed line: Overlay's limit, 10 minutes (D167), not the clip duration limit of extraction (D19).</summary>
    public const long MaxComposedMs = 10 * 60 * 1000;
    /// <summary>The most pieces in one composed line: as many as a request's line.</summary>
    public const int MaxPieces = RequestMaxPieces;
    /// <summary>The longest grammar the model is given: the runs with most words are dropped first.</summary>
    public const int MaxGrammarRuns = 4000;
    /// <summary>The crossfade at each join (audit §2).</summary>
    public const int CrossfadeMs = 10;
    /// <summary>Lines asked of the model in one request: twice the lines kept, since many are left out (one run, a repeated piece, a line
    /// already composed), so a request more often gives its three (my check of the N2 candidate: «so few proposals»).</summary>
    public const int LinesAsked = 6;
    /// <summary>D220: a Compositor request's usable lines are reviewed by the model, 0 to 10; the best three of at least
    /// <see cref="ReviewMin"/> are proposed. A second round is asked while fewer than <see cref="ReviewPool"/> are usable.</summary>
    public const int ReviewMin = 6;
    public const int ReviewPool = 9;
    /// <summary>D222: the most rounds one Compositor request asks the model for, however many lines Ajustes wants.</summary>
    public const int MaxRequestRounds = 20;
    /// <summary>The most lines the automatic pass composes for each character and active category: 100, while the model still finds new
    /// ones (D218; 3 until then, D212). A pair whose step gives no new line is done for the inventory as it is.</summary>
    public const int PerCategory = ProcessingLimits.DefaultCompositionPerCategory;
    /// <summary>The lines one step of the pass keeps for a character and category: the pass goes round every pair, the ones with fewest
    /// lines first, so they all grow together (D218).</summary>
    public const int PerStep = 3;

    /// <summary>A word as compared: lowercase, letters, digits and apostrophes only.</summary>
    public static string WordKey(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var c in text.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c)) builder.Append(c);
            else if (c is '\'' or '’') builder.Append('\'');
        }
        return builder.ToString().Trim('\'');
    }

    /// <summary>A line's words as compared, one space apart.</summary>
    public static string LineKey(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(WordKey).Where(k => k.Length > 0));

    // ------------------------------------------------------------------ the cut rule

    /// <summary>The phrase's level: the 90th percentile of its frames' peaks.</summary>
    public static int Level(byte[] peaks, long startMs, long endMs)
    {
        var from = (int)Math.Clamp(startMs / FrameMs, 0, peaks.Length);
        var to = (int)Math.Clamp((endMs + FrameMs - 1) / FrameMs, from, peaks.Length);
        if (to <= from) return 0;
        var values = peaks[from..to];
        Array.Sort(values);
        return values[Math.Min(values.Length - 1, (int)(values.Length * 0.9))];
    }

    /// <summary>The longest quiet stretch of at least <see cref="MinPauseFrames"/> frames between <paramref name="fromMs"/> and
    /// <paramref name="toMs"/>; frames outside the audio count as quiet. Null when there is none.</summary>
    public static Pause? FindPause(byte[] peaks, int level, long fromMs, long toMs) => FindQuiet(peaks, Math.Max(2, level / QuietRatio), fromMs, toMs);

    /// <summary><see cref="FindPause"/> at a given quiet level: frames at or below <paramref name="quiet"/>.</summary>
    public static Pause? FindQuiet(byte[] peaks, int quiet, long fromMs, long toMs)
    {
        var first = (int)Math.Floor(fromMs / (double)FrameMs);
        var last = (int)Math.Ceiling(toMs / (double)FrameMs);
        int bestStart = 0, bestLength = 0, runStart = 0, runLength = 0;
        for (var f = first; f < last; f++)
        {
            var silent = f < 0 || f >= peaks.Length || peaks[f] <= quiet;
            if (silent)
            {
                if (runLength == 0) runStart = f;
                runLength++;
                if (runLength > bestLength) (bestStart, bestLength) = (runStart, runLength);
            }
            else runLength = 0;
        }
        if (bestLength < MinPauseFrames) return null;
        // Frames outside the audio count as quiet, but a cut never starts before it or ends after it (review of N2).
        var audioMs = (long)peaks.Length * FrameMs;
        var start = Math.Clamp((long)bestStart * FrameMs, 0, audioMs);
        return new Pause(start, Math.Clamp((long)(bestStart + bestLength) * FrameMs, start, audioMs));
    }

    /// <summary>A pause's edges where the voice really stops and starts: the soft end or start of a word (an «m», an «-ly») lies under the
    /// phrase's quiet level but above the pause's own floor, so the pause is narrowed until its frames reach twice its floor. A pause that
    /// would get shorter than <see cref="MinPauseFrames"/> keeps its first edges.</summary>
    public static Pause Refine(byte[] peaks, Pause pause)
    {
        var from = (int)Math.Clamp(pause.StartMs / FrameMs, 0, peaks.Length);
        var to = (int)Math.Clamp(pause.EndMs / FrameMs, from, peaks.Length);
        if (to - from < MinPauseFrames) return pause;
        var values = peaks[from..to];
        Array.Sort(values);
        var floor = Math.Max(1, (int)values[values.Length / 2] * 2);
        var s = from;
        while (s < to && peaks[s] > floor) s++;
        var e = to;
        while (e > s && peaks[e - 1] > floor) e--;
        return e - s >= MinPauseFrames ? pause with { StartMs = (long)s * FrameMs, EndMs = (long)e * FrameMs } : pause;
    }

    /// <summary>The pause before each word of a phrase and after its last one (<c>Words.Count + 1</c> entries), each looked for in
    /// the audio around faster-whisper's edges, never past the neighbouring words or phrases.</summary>
    public static IReadOnlyList<Pause?> Boundaries(InventoryPhrase phrase, byte[] peaks, CutRule? rule = null)
    {
        rule ??= CutRule.Default;
        var words = phrase.Words;
        var result = new Pause?[words.Count + 1];
        if (words.Count == 0) return result;
        var level = Level(peaks, words[0].StartMs, words[^1].EndMs);
        if (level <= 0) return result;
        var quiet = Math.Max(2, level / QuietRatio);
        var dip = rule.LocalDipDb > 0 ? Math.Pow(10, -rule.LocalDipDb / 20) : 0;
        for (var k = 0; k <= words.Count; k++)
        {
            long from, to;
            if (k == 0)
            {
                from = Math.Max(words[0].StartMs - Reach - EdgeReach, phrase.PreviousEnd ?? long.MinValue);
                to = Math.Min(words[0].StartMs + Reach, (words[0].StartMs + words[0].EndMs) / 2);
            }
            else if (k == words.Count)
            {
                from = Math.Max(words[^1].EndMs - Reach, (words[^1].StartMs + words[^1].EndMs) / 2);
                to = Math.Min(words[^1].EndMs + Reach + EdgeReach, phrase.NextStart ?? long.MaxValue);
            }
            else
            {
                var (before, after) = (words[k - 1], words[k]);
                from = Math.Max(Math.Min(before.EndMs, after.StartMs) - Reach, (before.StartMs + before.EndMs) / 2);
                to = Math.Min(Math.Max(before.EndMs, after.StartMs) + Reach, (after.StartMs + after.EndMs) / 2);
            }
            var at = quiet;
            if (dip > 0)
            {
                // The experiment's local dip: the voice of the words beside the boundary, and a quiet level that many dB under it.
                var (voiceFrom, voiceTo) = k == 0 ? (words[0].StartMs, words[0].EndMs)
                    : k == words.Count ? (words[^1].StartMs, words[^1].EndMs) : (words[k - 1].StartMs, words[k].EndMs);
                at = Math.Max(quiet, (int)(Level(peaks, voiceFrom, voiceTo) * dip));
            }
            if (to - from >= MinPauseFrames * FrameMs && FindQuiet(peaks, at, from, to) is { } pause)
                result[k] = Refine(peaks, at == quiet ? pause : pause with { Quiet = at });
        }
        if (rule.SentenceEnds && result[^1] is { } final && ExtractionRules.EndsSentence(words[^1].Text)) result[^1] = final with { SentenceEnd = true };
        if (rule.PhraseEdges)
        {
            // The experiment's phrase edges: a clip's edges where the audio gives no pause (music under the voice).
            var audioMs = (long)peaks.Length * FrameMs;
            var (start, end, _, _) = ExtractionRules.Cut(words[0].StartMs, words[^1].EndMs, phrase.PreviousEnd, phrase.NextStart, audioMs, long.MaxValue / 4);
            end = Math.Min(words[^1].EndMs + rule.EdgeTailMs, Math.Min(phrase.NextStart ?? long.MaxValue, audioMs));
            if (result[0] is null && (phrase.PreviousEnd is not { } previous || words[0].StartMs - previous >= rule.EdgeGapMs))
                result[0] = new Pause(start, Math.Max(start, words[0].StartMs), Assumed: true);
            if ((result[^1] is not { } last || !last.SentenceEnd && last.EndMs - last.StartMs < MinEndPauseMs && last.EndMs < audioMs)
                && (phrase.NextStart is not { } next || next - words[^1].EndMs >= rule.EdgeGapMs))
                result[^1] = new Pause(Math.Min(words[^1].EndMs, end), end, Assumed: true);
        }
        return result;
    }

    /// <summary>Every cuttable run of a phrase: words <c>i..j</c> (at most <see cref="MaxRunWords"/>, within <paramref name="maxMs"/>)
    /// with a pause before the first and after the last. A piece starts <see cref="Margin"/> before the pause ends and ends
    /// <see cref="Margin"/> after it starts, within the pause.</summary>
    public static IReadOnlyList<CutRun> Runs(InventoryPhrase phrase, IReadOnlyList<Pause?> boundaries, long maxMs, byte[]? peaks = null,
        SoundWindowsRecord? windows = null)
    {
        var words = phrase.Words;
        var keys = words.Select(w => WordKey(w.Text)).ToList();
        // A «word» without a letter (a number Whisper heard, «-11?») is never part of a piece (my check of the N2 candidate), nor one
        // faster-whisper is unsure of: «I» at 0.04 was a breath with almost no voice (my check of `n2.9`).
        bool Usable(int k) => keys[k].Any(char.IsLetter) && words[k].Probability >= MinWordProbability;
        var runs = new List<CutRun>();
        var quiet = peaks is null || words.Count == 0 ? 0 : Math.Max(2, Level(peaks, words[0].StartMs, words[^1].EndMs) / QuietRatio);
        // A pause found at the experiment's local quiet level counts voice above that level, not the phrase's.
        long VoiceMs(long fromMs, long toMs, int at)
        {
            if (peaks is null) return long.MaxValue;
            long loud = 0;
            var threshold = Math.Max(quiet, at);
            for (var f = (int)Math.Max(0, fromMs / FrameMs); f < Math.Min(peaks.Length, (toMs + FrameMs - 1) / FrameMs); f++)
                if (peaks[f] > threshold) loud += FrameMs;
            return loud;
        }
        for (var i = 0; i < words.Count; i++)
        {
            if (boundaries[i] is not { } before || !Usable(i)) continue;
            // Never more than two thirds of a short pause, so a piece never reaches the next word's onset. An assumed edge (the
            // experiment's phrase edges) is the clip's own.
            var start = before.Assumed ? before.StartMs : Math.Max(before.EndMs - (before.EndMs - before.StartMs) * 2 / 3, before.EndMs - LeadMs);
            for (var j = i; j < words.Count && j - i < MaxRunWords && Usable(j); j++)
            {
                // The end of the audio is a pause long enough.
                if (boundaries[j + 1] is not { } after
                    || !after.Assumed && !after.SentenceEnd && after.EndMs - after.StartMs < MinEndPauseMs && !(peaks is not null && after.EndMs >= (long)peaks.Length * FrameMs)) continue;
                var end = after.Assumed ? after.EndMs : Math.Min(after.StartMs + (after.EndMs - after.StartMs) * 2 / 3, after.StartMs + TailMs);
                if (end - start > maxMs) break;
                if (end <= start) continue;
                var span = words[j].EndMs - words[i].StartMs;
                var voice = VoiceMs(before.EndMs, after.StartMs, Math.Max(before.Quiet, after.Quiet));
                if (voice < Math.Max(MinVoiceMs, (long)(MinVoiceShare * span))) continue;
                if (peaks is not null && voice > (long)(MaxVoiceRatio * span) + MaxVoiceExtraMs) continue;
                var key = string.Join(' ', keys.Skip(i).Take(j - i + 1).Where(k => k.Length > 0));
                if (key.Length == 0) continue;
                var text = string.Concat(words.Skip(i).Take(j - i + 1).Select(w => w.Text)).Trim();
                var probability = words.Skip(i).Take(j - i + 1).Average(w => w.Probability);
                var clean = peaks is null ? 0 : Cleanliness(peaks, windows, before, after, before.EndMs, after.StartMs);
                runs.Add(new CutRun(phrase.ItemId, phrase.PhraseId, phrase.Text, i, j, text, key, start, end, probability, clean));
            }
        }
        return runs;
    }

    /// <summary>How clean a take is, 0–100: the voice against the floor of the pauses around it (0 at 6 dB or less, full at 30 dB or
    /// more), times what is left once the music or effects S5's sound model heard behind it are taken out (D96). Takes of a piece are
    /// ordered by it, so the cleanest is used first.</summary>
    public static int Cleanliness(byte[] peaks, SoundWindowsRecord? windows, Pause before, Pause after, long speechStartMs, long speechEndMs)
    {
        var level = Level(peaks, speechStartMs, speechEndMs);
        double Floor(Pause p)
        {
            var from = (int)Math.Clamp(p.StartMs / FrameMs, 0, peaks.Length);
            var to = (int)Math.Clamp(p.EndMs / FrameMs, from, peaks.Length);
            return to > from ? peaks[from..to].Average(b => (double)b) : 0;
        }
        var floor = Math.Max(1, (Floor(before) + Floor(after)) / 2);
        var snr = 20 * Math.Log10(Math.Max(1, level) / floor);
        var voice = Math.Clamp((snr - 6) / 24, 0, 1);
        var (music, effects) = ExtractionRules.Background(windows, speechStartMs, speechEndMs);
        return (int)Math.Round(100 * voice * (1 - Math.Clamp(Math.Max(music, effects), 0, 1)));
    }

    /// <summary>A character's inventory from its phrases and each file's peaks and sound windows; a file without peaks gives words but no
    /// runs. Takes of a piece go cleanest first, then the surer transcription.</summary>
    public static Inventory Build(IEnumerable<InventoryPhrase> phrases, Func<Guid, byte[]?> peaksOf, long maxMs, Func<Guid, SoundWindowsRecord?>? windowsOf = null,
        CutRule? rule = null)
    {
        if (Built is not null) phrases = phrases.ToList();
        var peaksCache = new Dictionary<Guid, byte[]?>();
        var windowsCache = new Dictionary<Guid, SoundWindowsRecord?>();
        SoundWindowsRecord? Windows(Guid item)
        {
            if (!windowsCache.TryGetValue(item, out var windows)) windowsCache[item] = windows = windowsOf?.Invoke(item);
            return windows;
        }
        var inventory = Merge(phrases.Select(phrase =>
        {
            if (!peaksCache.TryGetValue(phrase.ItemId, out var peaks)) peaksCache[phrase.ItemId] = peaks = peaksOf(phrase.ItemId);
            return Part(phrase, peaks, maxMs, () => Windows(phrase.ItemId), rule);
        }));
        Built?.Invoke((IReadOnlyList<InventoryPhrase>)phrases, inventory);
        return inventory;
    }

    /// <summary>M2: what one phrase gives its character's inventory: the words it counts and the runs cut from it. It depends only on
    /// the phrase, its file's peaks and sound windows, so it is kept while the file stays as it was prepared, and an inventory that
    /// changes by a phrase or two is put together again without cutting every other phrase again.</summary>
    public static InventoryPart Part(InventoryPhrase phrase, byte[]? peaks, long maxMs, Func<SoundWindowsRecord?> windows, CutRule? rule = null)
    {
        var words = phrase.Words.Where(w => WordKey(w.Text).Length > 0).ToList();
        var counted = words.Select(w => WordKey(w.Text)).Where(key => key.Any(char.IsLetter)).ToList();
        if (peaks is null || words.Count == 0) return new InventoryPart(counted, []);
        var clean = phrase with { Words = words };
        return new InventoryPart(counted, Runs(clean, Boundaries(clean, peaks, rule), maxMs, peaks, windows()).ToList());
    }

    /// <summary>An inventory from its phrases' parts, in the phrases' order: the words with their counts, and each run's takes best
    /// first.</summary>
    public static Inventory Merge(IEnumerable<InventoryPart> parts)
    {
        var counts = new Dictionary<string, (string Text, int Count)>();
        var cuttable = new HashSet<string>();
        var runs = new Dictionary<string, List<CutRun>>();
        foreach (var part in parts)
        {
            foreach (var key in part.Counted)
                counts[key] = counts.TryGetValue(key, out var c) ? (c.Text, c.Count + 1) : (key, 1);
            foreach (var run in part.Runs)
            {
                (runs.TryGetValue(run.Key, out var list) ? list : runs[run.Key] = []).Add(run);
                // A word is cuttable when it can be cut on its own: both its edges on a pause (157 C dims the others).
                if (run.First == run.Last) cuttable.Add(run.Key);
            }
        }
        var ordered = runs.ToDictionary(r => r.Key, r => (IReadOnlyList<CutRun>)r.Value.OrderByDescending(x => x.Clean).ThenByDescending(x => x.Probability).ThenBy(x => x.ItemId).ThenBy(x => x.StartMs).ToList());
        var list2 = counts.Select(c => new InventoryWord(c.Key, c.Value.Text, c.Value.Count, cuttable.Contains(c.Key)))
            .OrderBy(w => w.Key, StringComparer.Create(CultureInfo.InvariantCulture, true)).ToList();
        return new Inventory(list2, ordered);
    }

    /// <summary>Experiment (2026-12-12): set only by the live test mode «--live-cut-rule», to read the phrases an inventory was built
    /// from and build it again with another <see cref="CutRule"/>.</summary>
    internal static Action<IReadOnlyList<InventoryPhrase>, Inventory>? Built;

    // ------------------------------------------------------------------ the grammar

    /// <summary>A GBNF grammar (llama-server) of <paramref name="lines"/> lines, each two to <see cref="MaxPieces"/> runs of the
    /// inventory joined by spaces, lowercase and without punctuation, one per line. The runs are written as a trie of their words, so
    /// a shared beginning is one rule. With <paramref name="plan"/>, each line comes after a free line «idea: …» where the model says
    /// in its own words what the line means to say (a joke's setup and punchline): bound to the runs from its first word, it strung
    /// fragments with no sense together (my check of `n2.8`). The idea lines are dropped from the answer.</summary>
    public static string Grammar(IEnumerable<string> runKeys, int lines, int maxPieces = MaxProposedPieces, bool plan = false)
    {
        var keys = runKeys.Distinct(StringComparer.Ordinal).OrderBy(k => k.Count(c => c == ' ')).ThenBy(k => k, StringComparer.Ordinal).Take(MaxGrammarRuns).ToList();
        var root = new Node();
        foreach (var key in keys)
        {
            var node = root;
            foreach (var word in key.Split(' '))
            {
                if (!node.Children.TryGetValue(word, out var child)) node.Children[word] = child = new Node();
                node = child;
            }
            node.Terminal = true;
        }
        var rules = new StringBuilder();
        var count = 0;
        string Rule(Node node)
        {
            var name = "n" + (count++).ToString(CultureInfo.InvariantCulture);
            var alternatives = new List<string>();
            foreach (var (word, child) in node.Children.OrderBy(c => c.Key, StringComparer.Ordinal))
            {
                var literal = Literal(word);
                if (child.Children.Count == 0) alternatives.Add(literal);
                else
                {
                    var next = Rule(child);
                    alternatives.Add(child.Terminal ? $"{literal} (\" \" {next})?" : $"{literal} \" \" {next}");
                }
            }
            rules.Append(name).Append(" ::= ").Append(string.Join(" | ", alternatives)).Append('\n');
            return name;
        }
        var start = root.Children.Count == 0 ? null : Rule(root);
        var header = new StringBuilder();
        var step = plan ? "idea line \"\\n\"" : "line \"\\n\"";
        header.Append("root ::= ").Append(string.Join(" ", Enumerable.Repeat(step, Math.Max(1, lines)))).Append('\n');
        if (plan) header.Append("idea ::= \"").Append(IdeaPrefix).Append("\" [^\\n]{1,").Append(IdeaMaxChars.ToString(CultureInfo.InvariantCulture)).Append("} \"\\n\"\n");
        header.Append("line ::= piece (\" \" piece){1,").Append(Math.Max(1, maxPieces - 1)).Append("}\n");
        header.Append("piece ::= ").Append(start ?? "\"\"").Append('\n');
        return header.Append(rules).ToString();
    }

    /// <summary>The start of a planned line's idea (<see cref="Grammar"/>); no run starts with it, since runs have no colon.</summary>
    public const string IdeaPrefix = "idea: ";
    public const int IdeaMaxChars = 300;

    /// <summary>Whether a piece of the line says words another piece of it also says («and i'll help you with your problem if» and
    /// «i'll help you with your problem if»): the line repeats itself (my check of `n2.8`).</summary>
    public static bool PieceInside(IReadOnlyList<string> pieces)
    {
        for (var i = 0; i < pieces.Count; i++)
            for (var j = 0; j < pieces.Count; j++)
                if (i != j && (" " + pieces[j] + " ").Contains(" " + pieces[i] + " ", StringComparison.Ordinal) && pieces[i].Contains(' ')) return true;
        return false;
    }

    /// <summary>The most a piece's loudness is changed to match the line's (D222): more would lift its background or flatten a shout.</summary>
    public const double MaxLoudnessDb = 12;

    /// <summary>D222: each piece brought to the line's common loudness: a piece's level is the energy of its voiced 10 ms frames (those at
    /// least a third of its loudest frame's level), the line's is the median of its pieces' levels, and each gain stays within
    /// ±<see cref="MaxLoudnessDb"/>; the line is then scaled down if a sample would pass 0.98, so it never clips.</summary>
    public static IReadOnlyList<float[]> MatchLoudness(IReadOnlyList<float[]> pieces)
    {
        const int frame = 480;
        static double Level(float[] samples)
        {
            var frames = new List<double>();
            for (var i = 0; i + frame <= samples.Length; i += frame)
            {
                double sum = 0;
                for (var k = i; k < i + frame; k++) sum += samples[k] * (double)samples[k];
                frames.Add(sum / frame);
            }
            if (frames.Count == 0) return 0;
            var loud = frames.Max() / 9;
            var voiced = frames.Where(f => f >= loud).ToList();
            return Math.Sqrt(voiced.Average());
        }
        var levels = pieces.Select(Level).ToList();
        var known = levels.Where(l => l > 1e-6).OrderBy(l => l).ToList();
        if (known.Count < 2) return pieces;
        var target = known[known.Count / 2];
        var limit = Math.Pow(10, MaxLoudnessDb / 20);
        var result = pieces.Select((p, i) =>
        {
            var gain = levels[i] > 1e-6 ? Math.Clamp(target / levels[i], 1 / limit, limit) : 1;
            return p.Select(x => (float)(x * gain)).ToArray();
        }).ToList();
        var peak = result.Max(p => p.Length == 0 ? 0 : p.Max(x => Math.Abs(x)));
        if (peak > 0.98f)
        {
            var scale = 0.98f / peak;
            result = result.Select(p => p.Select(x => x * scale).ToArray()).ToList();
        }
        return result;
    }

    /// <summary>The pieces before the first one that repeats an earlier piece, or says words of one (<see cref="PieceInside"/>); all of
    /// them when none does.</summary>
    public static IReadOnlyList<string> UntilRepeat(IReadOnlyList<string> pieces)
    {
        for (var n = 1; n < pieces.Count; n++)
        {
            var head = pieces.Take(n + 1).ToList();
            if (head.Distinct().Count() != head.Count || PieceInside(head)) return pieces.Take(n).ToList();
        }
        return pieces;
    }

    sealed class Node
    {
        public readonly Dictionary<string, Node> Children = new(StringComparer.Ordinal);
        public bool Terminal;
    }

    static string Literal(string word)
    {
        var escaped = new StringBuilder("\"");
        foreach (var c in word)
            escaped.Append(c switch { '"' => "\\\"", '\\' => "\\\\", _ => c.ToString() });
        return escaped.Append('"').ToString();
    }

    // ------------------------------------------------------------------ a line split into runs

    /// <summary>The fewest runs of the inventory that say <paramref name="line"/> in order (longer runs first on ties), with each
    /// word no run covers: those are listed in <c>Missing</c> and the line cannot be montaged. <paramref name="maxWords"/>: the longest run's
    /// words, more than <see cref="MaxRunWords"/> with the lines joined inside a scene (D319).</summary>
    public static (IReadOnlyList<string> Pieces, IReadOnlyList<string> Missing) Segment(string line, IReadOnlySet<string> runKeys, int maxWords = MaxRunWords)
    {
        var words = LineKey(line).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var n = words.Length;
        if (n == 0) return ([], []);
        // best[i]: the fewest pieces for words[i..], counting each uncovered word as a piece of its own that is missing.
        var best = new int[n + 1];
        var missingCount = new int[n + 1];
        var next = new int[n + 1];
        for (var i = n - 1; i >= 0; i--)
        {
            (best[i], missingCount[i], next[i]) = (int.MaxValue, int.MaxValue, i + 1);
            for (var j = Math.Min(n, i + maxWords); j > i; j--)
            {
                var key = string.Join(' ', words[i..j]);
                var covered = runKeys.Contains(key);
                if (!covered && j > i + 1) continue;
                var missing = missingCount[j] + (covered ? 0 : 1);
                var pieces = best[j] + 1;
                if (missing < missingCount[i] || missing == missingCount[i] && pieces < best[i])
                    (best[i], missingCount[i], next[i]) = (pieces, missing, j);
            }
        }
        var result = new List<string>();
        var absent = new List<string>();
        for (var i = 0; i < n; i = next[i])
        {
            var key = string.Join(' ', words[i..next[i]]);
            result.Add(key);
            if (!runKeys.Contains(key)) absent.Add(key);
        }
        return (result, absent);
    }

    /// <summary>D233: the most runs offered for one missing word.</summary>
    public const int MaxSwaps = 3;

    /// <summary>D233 (169 A): for each word of <paramref name="missing"/> (its first place in the line), up to <see cref="MaxSwaps"/> runs that
    /// say it. Each stands for the longest stretch of the line's words around the missing one that the run says in a row (words as compared:
    /// no case, no punctuation); the runs that stand for more of the line come first, then those with fewer words of their own, then the
    /// shorter. «Usar» puts the run's text in that stretch's place: lowercased when it does not start the line («I» kept), and its closing
    /// stop given the stretch's own when the line goes on.</summary>
    public static IReadOnlyList<LineSwap> Swaps(string line, IEnumerable<string> missing, IReadOnlyDictionary<string, IReadOnlyList<CutRun>> runs)
    {
        var tokens = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var at = new List<int>();
        var keys = new List<string>();
        for (var i = 0; i < tokens.Length; i++)
        {
            var key = WordKey(tokens[i]);
            if (key.Length == 0) continue;
            at.Add(i);
            keys.Add(key);
        }
        var result = new List<LineSwap>();
        foreach (var word in missing.Distinct(StringComparer.Ordinal))
        {
            var m = keys.IndexOf(word);
            if (m < 0) continue;
            var candidates = new List<(CutRun Run, int From, int To, int Words)>();
            foreach (var (key, takes) in runs)
            {
                if (takes.Count == 0 || !(" " + key + " ").Contains(" " + word + " ", StringComparison.Ordinal)) continue;
                var words = key.Split(' ');
                var (from, to) = (m, m - 1);
                for (var p = 0; p < words.Length; p++)
                {
                    if (words[p] != word) continue;
                    var left = 0;
                    while (m - left - 1 >= 0 && p - left - 1 >= 0 && keys[m - left - 1] == words[p - left - 1]) left++;
                    var right = 0;
                    while (m + right + 1 < keys.Count && p + right + 1 < words.Length && keys[m + right + 1] == words[p + right + 1]) right++;
                    if (left + right + 1 > to - from + 1) (from, to) = (m - left, m + right);
                }
                candidates.Add((takes[0], from, to, words.Length));
            }
            foreach (var (run, from, to, _) in candidates.OrderByDescending(c => c.To - c.From).ThenBy(c => c.Words).ThenBy(c => c.Run.DurationMs)
                .ThenBy(c => c.Run.Key, StringComparer.Ordinal).Take(MaxSwaps))
            {
                var (first, last) = (at[from], at[to]);
                var text = run.Text.Trim().TrimStart('-', '–', '—').Trim();
                if (first > 0 && text.Length > 1 && char.IsUpper(text[0]) && !char.IsUpper(text[1]) && text.Split(' ', '\'', '’')[0] != "I")
                    text = char.ToLower(text[0], CultureInfo.InvariantCulture) + text[1..];
                if (last < tokens.Length - 1 && !text.EndsWith("..", StringComparison.Ordinal))
                {
                    var stop = tokens[last][(tokens[last].TrimEnd('.', ',', '!', '?', ';', ':').Length)..];
                    text = text.TrimEnd('.', ',', '!', '?', ';', ':') + stop;
                }
                var replaces = string.Join(' ', tokens[first..(last + 1)]).Trim().TrimEnd('.', ',', '!', '?', ';', ':').TrimStart('¿', '¡');
                var swapped = string.Join(' ', tokens[..first].Append(text).Concat(tokens[(last + 1)..]));
                result.Add(new LineSwap(word, run, replaces, swapped));
            }
        }
        return result;
    }

    /// <summary>Whether two lines of one character and category say nearly the same: one's words hold all the other's, or they share
    /// at least <see cref="NearShare"/> of their words (my check of the N2 candidate: «Not gonna need you to scout ahead…» beside «I'm not
    /// gonna need you to scout ahead…»).</summary>
    public static bool NearDuplicate(string a, string b)
    {
        var x = LineKey(a).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        var y = LineKey(b).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        if (x.Count == 0 || y.Count == 0) return false;
        if (x.IsSubsetOf(y) || y.IsSubsetOf(x)) return true;
        return x.Intersect(y).Count() >= NearShare * x.Union(y).Count();
    }

    public const double NearShare = 0.6;

    /// <summary>A line as Clipper writes it: each piece as it was said, a full stop that ended a piece inside the line read as a comma
    /// (and the next piece's capital lowered, «I» kept), its first letter capitalized, ending with its last piece's punctuation or a full
    /// stop: «Thanks friend, follow.», not «Thanks friend. Follow.».</summary>
    public static string DisplayText(IEnumerable<string> pieceTexts)
    {
        // A stutter's leading hyphen («-Pilot») goes; a full stop, question or exclamation mark that ended a piece inside the line reads
        // as a comma (seen in the first live run, «Wait here? until I get back»).
        var pieces = pieceTexts.Select(t => t.Trim().TrimStart('-', '–', '—').Trim()).Where(t => t.Length > 0).ToList();
        for (var i = 0; i + 1 < pieces.Count; i++)
        {
            if (!(pieces[i][^1] is '.' or '?' or '!') || pieces[i].EndsWith("..", StringComparison.Ordinal)) continue;
            pieces[i] = pieces[i].TrimEnd('.', '?', '!', ',') + ",";
            var next = pieces[i + 1];
            var first = next.Split(' ', '\'', '’')[0];
            if (first != "I" && next.Length > 1 && char.IsUpper(next[0]) && !char.IsUpper(next[1]))
                pieces[i + 1] = char.ToLower(next[0], CultureInfo.InvariantCulture) + next[1..];
        }
        var text = string.Join(' ', pieces);
        if (text.Length == 0) return text;
        text = char.ToUpper(text[0], CultureInfo.InvariantCulture) + text[1..];
        return char.IsPunctuation(text[^1]) ? text : text + ".";
    }

    // ------------------------------------------------------------------ the montage

    /// <summary>Joins the pieces' samples, each crossfaded into the next over <paramref name="crossfade"/> samples (never more than a
    /// third of the shorter one), with a fade in and out of the same length at the ends.</summary>
    public static float[] Join(IReadOnlyList<float[]> pieces, int crossfade)
    {
        var result = new List<float>();
        foreach (var piece in pieces.Where(p => p.Length > 0))
        {
            if (result.Count == 0)
            {
                result.AddRange(piece);
                continue;
            }
            var overlap = Math.Min(crossfade, Math.Min(result.Count, piece.Length) / 3);
            var at = result.Count - overlap;
            for (var i = 0; i < overlap; i++)
            {
                var t = (i + 0.5f) / overlap;
                result[at + i] = result[at + i] * (1 - t) + piece[i] * t;
            }
            for (var i = overlap; i < piece.Length; i++) result.Add(piece[i]);
        }
        var samples = result.ToArray();
        var fade = Math.Min(crossfade, samples.Length / 4);
        for (var i = 0; i < fade; i++)
        {
            var gain = (i + 0.5f) / fade;
            samples[i] *= gain;
            samples[^(i + 1)] *= gain;
        }
        return samples;
    }

    /// <summary>A composed clip's id: from its character and its pieces, so the same montage is the same clip.</summary>
    public static string ClipId(Guid voiceId, IEnumerable<(Guid ItemId, long StartMs, long EndMs)> pieces) =>
        "k" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(voiceId.ToString("N") + "|" +
            string.Join(';', pieces.Select(p => $"{p.ItemId:N}:{p.StartMs}:{p.EndMs}")))))[..19];

    public static bool IsComposedId(string id) => id.Length == 20 && id[0] == 'k';
}
