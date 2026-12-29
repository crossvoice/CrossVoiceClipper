using System.Security.Cryptography;
using System.Text;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>A phrase as extraction sees it (S5): its words, whose it is and how sure.</summary>
internal sealed record ExtractionPhrase(
    string Id,
    long StartMs,
    long EndMs,
    string Text,
    double Quality,
    IReadOnlyList<PhraseWord> Words,
    // The character it is (by label, answered source or recognition), or its likeliest one when doubtful.
    Guid? VoiceId,
    bool Doubtful,
    // «Es X, con ruido» (D92).
    bool Noisy)
{
    public long DurationMs => EndMs - StartMs;
}

/// <summary>What the language model classifies: one phrase, or a phrase that ends unfinished joined with
/// the next one of the same character.</summary>
internal sealed record ExtractionUnit(string Id, IReadOnlyList<ExtractionPhrase> Phrases)
{
    public IReadOnlyList<PhraseWord> Words { get; } = Phrases.SelectMany(p => p.Words).ToList();
    public Guid? VoiceId => Phrases[0].VoiceId;
    public bool Doubtful => Phrases.Any(p => p.Doubtful);
    public bool Noisy => Phrases.Any(p => p.Noisy);
    public string Text => string.Join(" ", Phrases.Select(p => p.Text.Trim()));
    public long StartMs => Phrases[0].StartMs;
    public long EndMs => Phrases[^1].EndMs;
}

/// <summary>A special sound found in a file's windows (D96), and whether its edges are clear of words.</summary>
internal sealed record SoundEvent(long StartMs, long EndMs, string Group, double Score, bool CleanEdges = true);

/// <summary>What decides whether a clip publishes by itself (D24, D102).</summary>
internal sealed record ClipFacts(
    ClipKind Kind,
    bool VoiceRecognized,
    bool CategoryVerified,
    bool Uncategorized,
    bool CleanEdges,
    bool Confident,
    bool TooLong,
    bool Background,
    bool SoundCertain = false,
    string? SoundGroup = null);

/// <summary>The numbers and rules of slice S5's extraction (D96–D106). The ones marked «measured» come
/// from research/s5-extraction.</summary>
internal static class ExtractionRules
{
    /// <summary>Changes when clips would come out differently from the same preparation.</summary>
    public const string PipelineVersion = "s5-extract-1";
    /// <summary>A window holds a special sound from this group score (measured: every wordless window at
    /// 0.15 or more held one in my check, 16 of 16).</summary>
    public const double SoundThreshold = 0.15;
    /// <summary>Words below this probability do not count as speech when looking for a wordless sound.</summary>
    public const double SpeechWordProbability = 0.5;
    /// <summary>A window is wordless while confident words cover at most this share of it (measured: windows
    /// with no transcribed words held a sound 16 of 16 times, windows with words 2 of 4).</summary>
    public const double WordShare = 0.1;
    /// <summary>A wordless stretch shorter than this is not a special sound.</summary>
    public const long MinSoundMs = 300;
    /// <summary>A special sound takes the character of the phrases this close before or after it (D102).</summary>
    public const long ContextMs = 1500;
    /// <summary>A clip starts this long before its first word and ends this long after its last (D94, measured).</summary>
    public const long LeadMs = 100;
    public const long TailMs = 250;
    /// <summary>An edge is clean when no other word lies within this of it.</summary>
    public const long EdgeGapMs = 60;
    /// <summary>The prototype's transcription confidence: segment quality and mean word probability.</summary>
    public const double MinQuality = -1.0;
    public const double MinWordProbability = 0.65;
    /// <summary>The prototype's background thresholds on AST's music and effects scores.</summary>
    public const double MusicThreshold = 0.20;
    public const double EffectsThreshold = 0.30;
    /// <summary>A clip whose voice stands less than this over what is behind it, in dB, has background too (D313, measured): the hiss,
    /// the room or the steady hum that the sound model does not call music or an effect, and that levelling a quiet clip brings up.</summary>
    public const double VoiceOverNoise = 20;
    /// <summary>A phrase that ends unfinished joins the next one when it starts within this.</summary>
    public const long BridgeGapMs = 1500;
    /// <summary>Units per request to the language model (measured on the fixtures).</summary>
    public const int BatchSize = 5;
    /// <summary>Units classified and checked per call to the classifier: a pause keeps the calls that finished
    /// (README point 2), and the checks still go in full batches.</summary>
    public const int ClassifyChunk = 20;
    /// <summary>Context around a clip cleaned of noise, at each side.</summary>
    public const long CleanContextMs = 500;
    /// <summary>D318: what the echo model hears on each side of what it is asked for: with less, it does not know the room yet.</summary>
    public const long EchoContextMs = 4000;
    /// <summary>A master fades in and out over this.</summary>
    public const long FadeMs = 10;
    /// <summary>Special sounds that may publish by themselves (D102).</summary>
    public static readonly IReadOnlyList<string> AutoPublishSounds = [SoundGroups.Laughter, SoundGroups.Screams];

    static readonly HashSet<string> FunctionWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "and", "or", "but", "the", "a", "an", "to", "of", "in", "on", "at", "for", "with", "if", "that", "my", "your", "his", "her",
        "our", "their", "so", "because", "is", "are", "was", "y", "o", "pero", "el", "la", "los", "las", "un", "una", "de", "del", "en",
        "con", "por", "para", "que", "si", "mi", "tu", "su", "porque", "es",
    };

    /// <summary>What a file's extraction depends on: its preparation and this pipeline (README point 3:
    /// later changes in Voces or categories do not extract it again by themselves).</summary>
    public static string Identity(string preparationIdentity) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{PipelineVersion}|{preparationIdentity}")))[..32];

    public static string ClipId(string audioSha256, ClipKind kind, long startMs, long endMs) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{audioSha256}|{kind}|{startMs}|{endMs}")))[..20];

    /// <summary>A phrase ends unfinished when its last character is a comma, colon or dash, or its last
    /// word is a function word (English or Spanish).</summary>
    public static bool Unfinished(string text)
    {
        var t = text.Trim();
        if (t.Length == 0) return false;
        if (t.EndsWith(',') || t.EndsWith(':') || t.EndsWith('-') || t.EndsWith('–') || t.EndsWith('—')) return true;
        if (t.EndsWith('.') || t.EndsWith('?') || t.EndsWith('!') || t.EndsWith('…')) return false;
        var last = t.Split(' ', StringSplitOptions.RemoveEmptyEntries)[^1].Trim('"', '\'', '«', '»', '¿', '¡');
        return FunctionWords.Contains(last);
    }

    /// <summary>The units of a file, from its phrases in time order that belong to (or are doubtful for) a
    /// character: a phrase ending unfinished joins the very next phrase of the file when it is the same
    /// character's, within <see cref="BridgeGapMs"/>, while the whole fits <paramref name="maxMs"/>. A phrase
    /// nobody holds in between keeps them apart (review 9).</summary>
    public static List<ExtractionUnit> Units(IReadOnlyList<ExtractionPhrase> phrases, long maxMs)
    {
        var units = new List<ExtractionUnit>();
        var ordered = phrases.OrderBy(p => p.StartMs).ToList();
        var i = 0;
        while (i < ordered.Count)
        {
            if (ordered[i].VoiceId is null)
            {
                i++;
                continue;
            }
            var group = new List<ExtractionPhrase> { ordered[i] };
            while (i + 1 < ordered.Count)
            {
                var current = group[^1];
                var next = ordered[i + 1];
                if (!Unfinished(current.Text) || next.VoiceId is null || next.VoiceId != current.VoiceId || next.StartMs - current.EndMs > BridgeGapMs
                    || next.EndMs - group[0].StartMs > maxMs) break;
                group.Add(next);
                i++;
            }
            units.Add(new ExtractionUnit($"u{units.Count}", group));
            i++;
        }
        return units;
    }

    /// <summary>D114: the longest pause between two sentences of one line of a category that spans sentences.</summary>
    public const long SpanGapMs = 1000;

    /// <summary>The units of a file for the categories that span sentences (D114): consecutive phrases of the same
    /// character join while each pause is under <see cref="SpanGapMs"/> (or a phrase ends unfinished within
    /// <see cref="BridgeGapMs"/>) and the whole fits <paramref name="maxMs"/>; a phrase nobody holds keeps them apart.</summary>
    public static List<ExtractionUnit> SpanningUnits(IReadOnlyList<ExtractionPhrase> phrases, long maxMs)
    {
        var units = new List<ExtractionUnit>();
        var ordered = phrases.OrderBy(p => p.StartMs).ToList();
        var i = 0;
        while (i < ordered.Count)
        {
            if (ordered[i].VoiceId is null)
            {
                i++;
                continue;
            }
            var group = new List<ExtractionPhrase> { ordered[i] };
            while (i + 1 < ordered.Count)
            {
                var current = group[^1];
                var next = ordered[i + 1];
                var gap = next.StartMs - current.EndMs;
                if (next.VoiceId is null || next.VoiceId != current.VoiceId || next.EndMs - group[0].StartMs > maxMs) break;
                if (gap >= SpanGapMs && !(Unfinished(current.Text) && gap <= BridgeGapMs)) break;
                group.Add(next);
                i++;
            }
            units.Add(new ExtractionUnit($"m{units.Count}", group));
            i++;
        }
        return units;
    }

    /// <summary>Whether a word ends a sentence: a full stop, question or exclamation mark, or an ellipsis, before any
    /// closing quote or bracket.</summary>
    public static bool EndsSentence(string word)
    {
        var text = word.Trim().TrimEnd('"', '\'', '»', ')', ']', '”', '’');
        return text.EndsWith('.') || text.EndsWith('?') || text.EndsWith('!') || text.EndsWith('…');
    }

    /// <summary>The sentences of a line as ranges of its words: each ends at a word that ends a sentence, and the
    /// words after the last such word form one more (S9, D130).</summary>
    public static IReadOnlyList<(int First, int Last)> SentenceRanges(IReadOnlyList<string> words)
    {
        var ranges = new List<(int, int)>();
        var start = 0;
        for (var i = 0; i < words.Count; i++)
        {
            if (!EndsSentence(words[i])) continue;
            ranges.Add((start, i));
            start = i + 1;
        }
        if (start < words.Count) ranges.Add((start, words.Count - 1));
        return ranges;
    }

    /// <summary>The part of a line the model chose, widened to whole sentences: it starts after the sentence end
    /// before it and ends at the end of its last sentence. The model gives the part as word positions it counts
    /// itself and miscounts long lines (my check of s7: 21 of 45 clips stopped 1–3 words early); a part
    /// that stops mid-sentence is taken to the end of that sentence.</summary>
    public static (int First, int Last) SnapToSentences(IReadOnlyList<string> words, int first, int last)
    {
        if (words.Count == 0) return (first, last);
        first = Math.Clamp(first, 0, words.Count - 1);
        last = Math.Clamp(last, first, words.Count - 1);
        while (first > 0 && !EndsSentence(words[first - 1])) first--;
        while (last < words.Count - 1 && !EndsSentence(words[last])) last++;
        return (first, last);
    }

    /// <summary>A clip's span from its words: <see cref="LeadMs"/> before the first and <see cref="TailMs"/>
    /// after the last, never into the previous or next word of the file, nor past its ends. The margins shrink
    /// so the clip fits <paramref name="maxMs"/>; it is too long only when its words alone are (review 5). Its
    /// edges are clean when no other word lies within <see cref="EdgeGapMs"/> of its words.</summary>
    public static (long Start, long End, bool CleanEdges, bool TooLong) Cut(long firstStart, long lastEnd, long? previousEnd, long? nextStart,
        long fileEndMs, long maxMs)
    {
        var words = lastEnd - firstStart;
        long lead = LeadMs, tail = TailMs;
        var spare = maxMs - words;
        if (spare >= 0 && spare < LeadMs + TailMs)
        {
            lead = spare * LeadMs / (LeadMs + TailMs);
            tail = spare - lead;
        }
        var start = Math.Max(firstStart - lead, Math.Max(previousEnd ?? 0, 0));
        var end = Math.Min(lastEnd + tail, Math.Min(nextStart ?? long.MaxValue, fileEndMs));
        var clean = (previousEnd is not { } p || firstStart - p >= EdgeGapMs) && (nextStart is not { } n || n - lastEnd >= EdgeGapMs);
        return (start, Math.Max(end, start + 1), clean, words > maxMs);
    }

    /// <summary>The prototype's confidence: the phrase quality and the words' mean probability.</summary>
    public static bool Confident(double quality, IReadOnlyList<PhraseWord> words) =>
        quality >= MinQuality - 1e-9 && (words.Count == 0 || words.Average(w => w.Probability) >= MinWordProbability - 1e-9);

    /// <summary>The music and effects behind a span: the highest of the windows it covers by at least half
    /// a window, or of the window it overlaps most when it is shorter.</summary>
    public static (double Music, double Effects) Background(SoundWindowsRecord? windows, long startMs, long endMs)
    {
        if (windows is null || windows.Rows.Count == 0) return (0, 0);
        int music = windows.Column("music"), effects = windows.Column("effects");
        if (music < 0 || effects < 0) return (0, 0);
        var windowMs = (long)(windows.WindowSeconds * 1000);
        var hopMs = (long)(windows.HopSeconds * 1000);
        var need = Math.Min(windowMs / 2, Math.Max(1, (endMs - startMs) / 2));
        double m = 0, e = 0;
        var found = false;
        // M2: only the windows that can overlap the span are looked at (every window of the file was, for every piece of an inventory);
        // the check below decides as before.
        int first = 0, last = windows.Rows.Count - 1;
        if (hopMs > 0)
        {
            first = (int)Math.Clamp((startMs - windowMs - windows.OffsetMs) / hopMs - 1, 0, windows.Rows.Count);
            last = (int)Math.Clamp((endMs - windows.OffsetMs) / hopMs + 1, -1, windows.Rows.Count - 1);
        }
        for (var i = first; i <= last; i++)
        {
            var ws = windows.OffsetMs + i * hopMs;
            var overlap = Math.Min(endMs, ws + windowMs) - Math.Max(startMs, ws);
            if (overlap < need) continue;
            found = true;
            m = Math.Max(m, windows.Rows[i][music]);
            e = Math.Max(e, windows.Rows[i][effects]);
        }
        return found ? (m, e) : (0, 0);
    }

    public static bool Noisy((double Music, double Effects) background) =>
        background.Music >= MusicThreshold - 1e-9 || background.Effects >= EffectsThreshold - 1e-9;

    /// <summary>D313: the same, from the clip's own sound. A clip too short to tell counts as clean.</summary>
    public static bool Noisy(double? voiceOverNoise) => voiceOverNoise < VoiceOverNoise;

    /// <summary>The special sounds of a file (D96): runs of windows whose best group reaches
    /// <see cref="SoundThreshold"/>, anchored on the run's strongest wordless window (confident words cover at
    /// most <see cref="WordShare"/> of it, as measured; a run without one is speech, review 7), cut to the
    /// stretch between the confident words before and after that window (at least <see cref="MinSoundMs"/>), at
    /// most <paramref name="maxMs"/> long around it. Its edges are clean when no word, however unsure, crosses
    /// them or lies within <see cref="EdgeGapMs"/> outside them (review 6).</summary>
    public static List<SoundEvent> SoundEvents(SoundWindowsRecord? windows, IReadOnlyList<PhraseWord> fileWords, long maxMs)
    {
        var events = new List<SoundEvent>();
        if (windows is null || windows.Rows.Count == 0) return events;
        var groups = SoundGroups.All.Select(g => (Group: g, Column: windows.Column(g))).Where(g => g.Column >= 0).ToList();
        if (groups.Count == 0) return events;
        var windowMs = (long)(windows.WindowSeconds * 1000);
        var hopMs = (long)(windows.HopSeconds * 1000);
        var words = fileWords.OrderBy(w => w.StartMs).ToList();
        var speech = words.Where(w => w.Probability >= SpeechWordProbability).ToList();
        double Best(int i) => groups.Max(g => windows.Rows[i][g.Column]);
        bool Wordless(int i)
        {
            var from = windows.OffsetMs + i * hopMs;
            var to = from + windowMs;
            return speech.Sum(w => Math.Max(0, Math.Min(to, w.EndMs) - Math.Max(from, w.StartMs))) <= WordShare * windowMs + 1e-9;
        }
        var i = 0;
        while (i < windows.Rows.Count)
        {
            if (Best(i) < SoundThreshold - 1e-9)
            {
                i++;
                continue;
            }
            var first = i;
            while (i + 1 < windows.Rows.Count && Best(i + 1) >= SoundThreshold - 1e-9) i++;
            var last = i;
            i++;
            var wordless = Enumerable.Range(first, last - first + 1).Where(Wordless).ToList();
            if (wordless.Count == 0) continue;
            var peak = wordless.MaxBy(Best);
            var group = groups.MaxBy(g => wordless.Max(k => windows.Rows[k][g.Column])).Group;
            var score = Best(peak);
            var runStart = windows.OffsetMs + first * hopMs;
            var runEnd = windows.OffsetMs + last * hopMs + windowMs;
            var center = windows.OffsetMs + peak * hopMs + windowMs / 2;
            if (speech.Any(w => w.StartMs <= center && w.EndMs >= center)) continue;
            var before = speech.LastOrDefault(w => w.EndMs <= center)?.EndMs;
            var after = speech.FirstOrDefault(w => w.StartMs >= center)?.StartMs;
            var start = Math.Max(runStart, before ?? long.MinValue);
            var end = Math.Min(runEnd, after ?? long.MaxValue);
            if (end - start < MinSoundMs) continue;
            if (end - start > maxMs)
            {
                start = Math.Max(start, center - maxMs / 2);
                end = Math.Min(end, start + maxMs);
            }
            var clean = !words.Any(w => w.StartMs < start && w.EndMs > start - EdgeGapMs) && !words.Any(w => w.EndMs > end && w.StartMs < end + EdgeGapMs);
            if (events.Count > 0 && start < events[^1].EndMs)
            {
                var previous = events[^1];
                if (score > previous.Score)
                    events[^1] = new SoundEvent(previous.StartMs, Math.Max(previous.EndMs, end), group, score, previous.CleanEdges && clean);
                continue;
            }
            events.Add(new SoundEvent(start, end, group, score, clean));
        }
        return events;
    }

    /// <summary>The category a special sound goes to (D71): among the project's active categories that take
    /// its group, a sound-only one first, then one for speech or sound, in template order.</summary>
    public static CategoryDto? SoundCategory(string group, IReadOnlyList<CategoryDto> active) =>
        active.FirstOrDefault(c => c.Kind == CategoryKinds.Sound && c.SoundGroups.Contains(group))
        ?? active.FirstOrDefault(c => c.Kind == CategoryKinds.SpeechOrSound && c.SoundGroups.Contains(group));

    /// <summary>Whose a special sound is (D102), from context only: the character a single-voice source was
    /// answered for (certain), or the character of the phrases within <see cref="ContextMs"/> before and after
    /// it when they agree (proposed). A voice fingerprint is never used (measured: chance with four).</summary>
    public static (Guid? Voice, bool Certain) SoundVoice(Guid? answered, IReadOnlyList<ExtractionPhrase> phrases, long startMs, long endMs)
    {
        if (answered is { } a) return (a, true);
        var recognized = phrases.Where(p => p.VoiceId is not null && !p.Doubtful).ToList();
        var before = recognized.Where(p => p.EndMs <= startMs + 50 && startMs - p.EndMs <= ContextMs).MaxBy(p => p.EndMs);
        var after = recognized.Where(p => p.StartMs >= endMs - 50 && p.StartMs - endMs <= ContextMs).MinBy(p => p.StartMs);
        if (before is not null && after is not null) return before.VoiceId == after.VoiceId ? (before.VoiceId, false) : (null, false);
        return ((before ?? after)?.VoiceId, false);
    }

    /// <summary>Published or pending, with the reasons (D24, D102).</summary>
    public static (ClipState State, List<string> Reasons) Decide(ClipFacts f)
    {
        var reasons = new List<string>();
        if (f.Kind == ClipKind.Speech)
        {
            if (!f.VoiceRecognized) reasons.Add(ClipReasons.Voice);
            if (f.Uncategorized) reasons.Add(ClipReasons.Uncategorized);
            else if (!f.CategoryVerified) reasons.Add(ClipReasons.Category);
            if (!f.Confident) reasons.Add(ClipReasons.Transcription);
        }
        else
        {
            if (!f.SoundCertain) reasons.Add(ClipReasons.SoundWho);
            if (f.SoundGroup is null || !AutoPublishSounds.Contains(f.SoundGroup)) reasons.Add(ClipReasons.SoundGroup);
        }
        if (!f.CleanEdges) reasons.Add(ClipReasons.Edges);
        if (f.TooLong) reasons.Add(ClipReasons.TooLong);
        if (f.Background) reasons.Add(ClipReasons.Background);
        return (reasons.Count == 0 ? ClipState.Published : ClipState.Pending, reasons);
    }

    /// <summary>The text a category is classified with (D101, D104): its English texts, or the user's own
    /// text (translated by the caller when it is not English). Null when it is incomplete: a speech category
    /// without a definition is left out (TemplateContent).</summary>
    public static CategoryTextDto? ClassificationText(CategoryDto category)
    {
        if (category.Texts.TryGetValue(Languages.English, out var english) && !string.IsNullOrWhiteSpace(english.Definition)) return english;
        if (category.Texts.TryGetValue(CategoryTexts.Own, out var own) && !string.IsNullOrWhiteSpace(own.Definition)) return own;
        return null;
    }

    public static string TextHash(CategoryTextDto text) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{text.Definition}\u0001{string.Join('\u0002', text.Examples)}\u0001{text.Exclude}")))[..32];
}
