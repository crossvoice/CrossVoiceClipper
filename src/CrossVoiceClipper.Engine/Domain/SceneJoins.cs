using System.Globalization;
using System.Text.Json.Serialization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>A phrase recognized as a character's, with its words and where the phrases around it in its file end and start.</summary>
internal sealed record ScenePhrase(string PhraseId, Guid ItemId, string Text, IReadOnlyList<PhraseWord> Words, long? PreviousEnd, long? NextStart);

/// <summary>A sentence a character said: its words, the phrase it starts in, and where the word before it ends and the one after it starts,
/// whoever says them.</summary>
internal sealed record SceneSentence(Guid ItemId, string PhraseId, string PhraseText, IReadOnlyList<PhraseWord> Words, IReadOnlyList<string> Keys,
    long PreviousEnd, long NextStart)
{
    public long StartMs => Words[0].StartMs;
    public long EndMs => Words[^1].EndMs;
    public string Key { get; } = string.Join(' ', Keys);

    /// <summary>Whether it starts as a sentence does; a script without capitals always does.</summary>
    public bool Starts => Words[0].Text.FirstOrDefault(char.IsLetter) is var c && c != default && !char.IsLower(c);
    public bool Ends => SceneJoins.EndsSentence(Words[^1].Text);
    /// <summary>Whether it is one word, said by itself.</summary>
    public bool Alone => Words.Count == 1;
    public bool Sure(int from, int to) => Words.Skip(from).Take(to - from).All(w => w.Probability >= Composition.MinWordProbability);
}

/// <summary>One of the parts a line is made of: the words of a sentence from <see cref="From"/> to <see cref="To"/> (not included), and how it is joined to the
/// part before it (null in the first).</summary>
internal sealed record ScenePart(SceneSentence Sentence, int From, int To, string Text, string Key, string? Join);

/// <summary>A line that two sentences of one scene can make: the first one up to word <see cref="FirstEnd"/> (not included) and the second one from
/// <see cref="SecondStart"/>; in a word join both have that word, and the line says it once. <see cref="Cost"/> is how far apart the two parts
/// sound at the join (less is better) and <see cref="Cut"/> where each one is cut, in seconds, once their sound was compared. With <see cref="Then"/>
/// it goes on (D320): the second sentence is left at the next join, for a third one.</summary>
internal sealed record SceneLine(string Kind, SceneSentence First, int FirstEnd, SceneSentence Second, int SecondStart, string FirstText, string SecondText)
{
    /// <summary>The next join, whose first sentence is this one's second.</summary>
    public SceneLine? Then { get; init; }

    public IEnumerable<SceneLine> Joins
    {
        get { for (var join = this; join is not null; join = join.Then) yield return join; }
    }

    public IEnumerable<SceneSentence> Sentences => Joins.Select(j => j.Second).Prepend(First);

    public IReadOnlyList<ScenePart> Parts => [new(First, 0, FirstEnd, FirstText, FirstKey, null), .. Joins.Select(j =>
        j.Then is { FirstEnd: var to } && to < j.Second.Words.Count
            ? new ScenePart(j.Second, j.SecondStart, to, SceneJoins.SecondSays(j, to), string.Join(' ', j.Second.Keys.Skip(j.SecondStart).Take(to - j.SecondStart)), j.Kind)
            : new ScenePart(j.Second, j.SecondStart, j.Second.Words.Count, j.SecondText, j.SecondKey, j.Kind))];

    /// <summary>With nothing between its parts in a language written without spaces.</summary>
    public string Text => FirstText + string.Concat(Joins.Zip(Parts.Skip(1), (join, part) =>
        (char.IsWhiteSpace(join.First.Words[Math.Min(join.FirstEnd, join.First.Words.Count - 1)].Text.FirstOrDefault()) ? " " : "") + part.Text));
    public string FirstKey { get; } = string.Join(' ', First.Keys.Take(FirstEnd));
    public string SecondKey { get; } = string.Join(' ', Second.Keys.Skip(SecondStart));
    public string Key => Then is null ? FirstKey + " " + SecondKey : string.Join(' ', Parts.Select(p => p.Key));
    public bool HasAlone => Sentences.Any(s => s.Alone);
    public double Cost { get; init; }
    public (double First, double Second)? Cut { get; init; }
    /// <summary>Whether the voice sounds at the cut (an «s» does not), where two waves that do not run together are heard.</summary>
    public bool Voiced { get; init; }
}

/// <summary>What the sound of a possible join says (the inference process measures it): for a word, how far apart its two takes sound where
/// they are most alike, where that is and the pitch jump there (null when it is not voiced).</summary>
internal sealed record SceneWordFit(double Cost, double First, double Second, double? Pitch);

/// <summary>How far apart two sentences sound: their tone (dB), their pitch (semitones), how loud they are and what is behind them (dB).</summary>
internal sealed record ScenePhraseFit(double Tone, double Pitch, double Loudness, double Background);

/// <summary>What came out of making a line: how much the cleaning took off each part (dB), how alike the two waves run at the cut of each word
/// join (null for a pause), whether a sentence before a pause was still sounding where its stretch ends, each part's edges in its file, and the
/// quiet the scene did not have for the pauses (it is silence). <see cref="Doubtful"/>: where the line starts or ends may hold a bit of something
/// else, so it is heard once more, as a clip is (D322).</summary>
internal sealed record SceneJoinResult(IReadOnlyList<double> NoiseDb, IReadOnlyList<double?> Likes, bool RunsOn, IReadOnlyList<(long StartMs, long EndMs)> Parts,
    double PauseMs = 0, double MissingMs = 0, bool Doubtful = false);

/// <summary>D319: a line joined inside a scene as the Compositor's inventory has it: its words, its own sound (<see cref="MasterFile"/>, in the
/// project's folder) and the pieces it was made of, two or more. <see cref="LineKey"/> is the scene line's own key.</summary>
internal sealed record JoinedLine(string Id, string LineKey, string Text, string MasterFile, long DurationMs, bool Cleaned, IReadOnlyList<ComposedPieceRecord> Pieces)
{
    /// <summary>Its words as a typed line's are compared.</summary>
    [JsonIgnore] public string Key { get; } = Composition.LineKey(Text);

    /// <summary>It as one more run of the inventory.</summary>
    public CutRun Run() => new(Pieces[0].ItemId, Pieces[0].PhraseId, Pieces[0].PhraseText, 0, 0, Text, Key, Pieces[0].StartMs, Pieces[0].EndMs, 1) { Joined = this };
}

/// <summary>D317, the automatic pass's lines (Technical Architecture §31): parts a character said in one scene, joined where the ear does
/// not hear it. Loose pieces of different scenes never sounded as one line, whatever was done to their tone, their pauses or their takes: what
/// gives a line away is the change from one sample to the next (heard on 2026-12-28). Inside a scene the same room, the same mood and the same
/// distance to the microphone make both parts one voice.</summary>
internal static class SceneJoins
{
    // ------------------------------------------------------------------ what is a scene, and what can be joined
    /// <summary>How far apart two sentences joined with a pause can be.</summary>
    public const long PauseReachMs = 45_000;
    /// <summary>Closer than this they were said in a row: the line would be one the character said.</summary>
    public const long PauseApartMs = 1_500;
    public const long MinSentenceMs = 700;
    public const long MaxSentenceMs = 4_000;
    public const int MinFirstWords = 3;
    public const int MinSecondWords = 2;
    /// <summary>How far apart two sentences that share a word can start.</summary>
    public const long WordReachMs = 60_000;
    /// <summary>The words said before the shared one: with fewer, the line is the second sentence with another start.</summary>
    public const int MinBeforeWord = 2;
    public const int MinLineWords = 4;
    public const int MaxLineWords = 14;
    /// <summary>A word said alone («Absolutely.») is a sentence too (D320), and shorter than the others.</summary>
    public const long MinAloneMs = 200;

    // ------------------------------------------------------------------ lines of more than two parts (D320)
    /// <summary>A fifth part gave the same few sentences in another order.</summary>
    public const int MaxParts = 4;
    public const int MaxLongWords = 18;
    public const long MaxLongMs = 8_000;
    /// <summary>Between two joins inside a word, the least of a sentence that is heard as part of it.</summary>
    public const long MinMiddleMs = 180;
    /// <summary>The most lines of more than two parts the language model reads of a character, and how many of them can have the same sentence.</summary>
    public const int MaxLong = 600;
    public const int MaxLongPerSentence = 12;
    /// <summary>The most lines with a word said alone it reads.</summary>
    public const int MaxAlone = 200;

    /// <summary>How far a part may run into what is around it without being part of it: Whisper's words are off by some hundredths.</summary>
    public const long EdgeMs = 100;

    // ------------------------------------------------------------------ how alike they have to sound
    public const double MaxWordCost = 8.1;
    public const double MaxWordPitch = 2.5;
    /// <summary>Two waves less alike than this at the cut of a voiced word are heard as a click or a double voice.</summary>
    public const double MinWaveLikeness = 0.5;
    public const double MaxTone = 6.5;
    public const double MaxPitch = 4;
    public const double MaxLoudness = 5;
    public const double MaxBackground = 5;
    /// <summary>A part the cleaning takes more than this off was said over a train or a crowd, and comes out robotic.</summary>
    public const double MaxNoiseDb = 2;

    /// <summary>The most lines of a character the language model reads: the ones that sound best, half of each kind when there are more.</summary>
    public const int MaxJudged = 1_000;
    /// <summary>Lines the language model reads in one request, and in one step of the pass.</summary>
    public const int JudgeBatch = 20;
    public const int JudgeStep = 60;
    /// <summary>A line reads as one natural line from this score on (0 to 10).</summary>
    public const int MinSense = 7;
    /// <summary>A line joined inside a word is one new sentence, and at 7 the model still lets broken ones through («I know what Ebola is not the
    /// problem, Jesse.»).</summary>
    public const int MinWordSense = 8;

    /// <summary>Whether a line makes enough sense to be made.</summary>
    public static bool ReadsWell(SceneLine line, int score) => score >= (line.Kind == SceneJoinKinds.Word || line.Then is not null ? MinWordSense : MinSense);
    /// <summary>How sure the second reading (<see cref="Infrastructure.Inference.IPhraseComposer.WholeAsync"/>) has to be that a line of more than two parts is whole:
    /// more joins, more places to break, and the first reading alone let through one broken line in four.</summary>
    public const double MinWhole = 0.92;
    /// <summary>What a long line that reads well is left with when the second reading finds it broken.</summary>
    public const int BrokenSense = 4;
    /// <summary>Lines made in one step of the pass, so they are listened to again together.</summary>
    public const int MakeStep = 8;
    /// <summary>The most lines one sentence is part of, so a character's lines are not one sentence with many endings.</summary>
    public const int MaxPerSentence = 3;

    /// <summary>A character's pause between two of its sentences when it said too few in a row to know it.</summary>
    public const long DefaultPauseMs = 400;
    public const int MinPauses = 10;

    /// <summary>The rules' revision, part of what a character's pass was done with: a change of the rules looks at its scenes again.</summary>
    public const string Revision = "sj3";

    /// <summary>«Mr.» ends no sentence.</summary>
    static readonly HashSet<string> Titles = new(["mr.", "mrs.", "ms.", "dr.", "st.", "sr.", "sra.", "dra.", "prof."], StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether a word ends a sentence, with the marks of the scripts <see cref="ExtractionRules.EndsSentence"/> does not know too: without them
    /// a character who speaks Japanese or Hindi would have no line.</summary>
    public static bool EndsSentence(string word) =>
        ExtractionRules.EndsSentence(word) && !Titles.Contains(word.Trim()) || word.Trim().TrimEnd('"', '\'', '»', ')', ']', '”', '’', '」', '』', '）').LastOrDefault() is '。' or '｡' or '！' or '？' or '؟' or '۔' or '।';

    /// <summary>The sentences of a character, from its phrases in their files' order. A sentence goes on into the next phrase when that phrase is
    /// the very next one of the file, close enough to be the same breath.</summary>
    public static List<SceneSentence> Sentences(IEnumerable<ScenePhrase> phrases)
    {
        var result = new List<SceneSentence>();
        var words = new List<PhraseWord>();
        ScenePhrase? opened = null, last = null;
        long previous = 0;
        void Close(long next)
        {
            if (opened is not null && words.Count > 0)
                result.Add(new SceneSentence(opened.ItemId, opened.PhraseId, opened.Text, words.ToList(), words.Select(w => Composition.WordKey(w.Text)).ToList(), previous, next));
            words.Clear();
            opened = null;
        }
        foreach (var phrase in phrases.OrderBy(p => p.ItemId).ThenBy(p => p.Words.Count > 0 ? p.Words[0].StartMs : long.MaxValue))
        {
            var said = phrase.Words.Where(w => Composition.WordKey(w.Text).Length > 0).ToList();
            if (said.Count == 0) continue;
            // The next phrase of the file, whoever says it, is this one, and it follows within a breath.
            var follows = last is not null && last.ItemId == phrase.ItemId && last.NextStart is { } expected && Math.Abs(expected - said[0].StartMs) <= 50
                && said[0].StartMs - last.Words[^1].EndMs <= ExtractionRules.BridgeGapMs;
            if (!follows) Close(last?.NextStart ?? long.MaxValue);
            for (var i = 0; i < said.Count; i++)
            {
                if (words.Count == 0)
                {
                    opened = phrase;
                    previous = i > 0 ? said[i - 1].EndMs : phrase.PreviousEnd ?? 0;
                }
                words.Add(said[i]);
                if (EndsSentence(said[i].Text)) Close(i + 1 < said.Count ? said[i + 1].StartMs : phrase.NextStart ?? long.MaxValue);
            }
            last = phrase;
        }
        Close(last?.NextStart ?? long.MaxValue);
        return result;
    }

    /// <summary>The pause a character leaves between two sentences it says in a row, in milliseconds: the median of the time from the end of a
    /// phrase that ends a sentence to the start of its next one, when nobody speaks in between and it is less than a breath
    /// (<see cref="PauseApartMs"/>).</summary>
    public static long UsualPause(IEnumerable<ScenePhrase> phrases)
    {
        var pauses = new List<long>();
        ScenePhrase? last = null;
        foreach (var phrase in phrases.Where(p => p.Words.Count > 0).OrderBy(p => p.ItemId).ThenBy(p => p.Words[0].StartMs))
        {
            if (last is not null && last.ItemId == phrase.ItemId && last.NextStart is { } next && Math.Abs(next - phrase.Words[0].StartMs) <= 50
                && EndsSentence(last.Words[^1].Text) && phrase.Words[0].StartMs - last.Words[^1].EndMs is >= 0 and < PauseApartMs and var pause)
                pauses.Add(pause);
            last = phrase;
        }
        if (pauses.Count < MinPauses) return DefaultPauseMs;
        pauses.Sort();
        return Math.Clamp(pauses[pauses.Count / 2], 150, 500);
    }

    /// <summary>Every line two sentences of one scene can make, before their sound is compared. None says what the character already said.</summary>
    public static List<SceneLine> Lines(IReadOnlyList<SceneSentence> sentences, CancellationToken cancellation = default, Said? known = null)
    {
        var said = known ?? new Said(sentences);
        var result = new List<SceneLine>();
        foreach (var file in sentences.GroupBy(s => s.ItemId))
        {
            var ordered = file.OrderBy(s => s.StartMs).ToList();
            for (var i = 0; i < ordered.Count; i++)
            {
                cancellation.ThrowIfCancellationRequested();
                for (var j = i + 1; j < ordered.Count && ordered[j].StartMs - ordered[i].StartMs <= WordReachMs; j++)
                {
                    result.AddRange(AfterPause(ordered[i], ordered[j]).Where(l => !said.InARow(l.First, l.Second)));
                    result.AddRange(InWord(ordered[i], ordered[j], said));
                    result.AddRange(InWord(ordered[j], ordered[i], said));
                }
            }
        }
        return result;
    }

    static IEnumerable<SceneLine> AfterPause(SceneSentence a, SceneSentence b)
    {
        static SceneLine Line(SceneSentence a, SceneSentence b) =>
            new(SceneJoinKinds.Pause, a, a.Words.Count, b, 0, Spoken(a, 0, a.Words.Count), Spoken(b, 0, b.Words.Count));
        var alone = a.Alone || b.Alone;
        if (b.StartMs - a.EndMs is <= PauseApartMs or >= PauseReachMs || a.Key == b.Key || !IsWhole(a) || !IsWhole(b)) yield break;
        if (alone ? a.Alone && b.Alone : a.Keys.Count < MinFirstWords || b.Keys.Count < MinSecondWords) yield break;
        yield return Line(a, b);
        // «Definitely.» goes before or after: when it was said does not matter to it.
        if (alone) yield return Line(b, a);
    }

    /// <summary>Whether a sentence can stand between two pauses: said from its start to its end, clearly, and neither too short nor too long. A word left
    /// hanging («I...») is not one said alone.</summary>
    static bool IsWhole(SceneSentence s) => s.Starts && s.Ends && s.Sure(0, s.Words.Count) && s.EndMs - s.StartMs <= MaxSentenceMs
        && s.EndMs - s.StartMs >= (s.Alone ? MinAloneMs : MinSentenceMs) && !(s.Alone && s.Words[0].Text.TrimEnd() is var word && (word.EndsWith("..", StringComparison.Ordinal) || word.EndsWith('…')));

    static IEnumerable<SceneLine> InWord(SceneSentence a, SceneSentence b, Said said)
    {
        if (a.Keys.Count < MinFirstWords || b.Keys.Count < MinFirstWords || !a.Starts || !b.Ends) yield break;
        // Only where the line is no longer than the most: hours without a full stop are one sentence of thousands of words.
        for (var p = MinBeforeWord; p < Math.Min(a.Keys.Count, MaxLineWords); p++)
            for (var q = Math.Max(0, p + b.Keys.Count - MaxLineWords); q < b.Keys.Count - 1; q++)
            {
                // Not inside «co-worker» or «15,000», which come as two words with nothing between them.
                if (a.Keys[p] != b.Keys[q] || Glued(a.Words[p]) || Glued(b.Words[q])) continue;
                var count = p + b.Keys.Count - q;
                if (count is < MinLineWords or > MaxLineWords) continue;
                // When they share several words in a row, each of them gives the same line, and the ear chooses among them (Best).
                if (!a.Sure(0, p + 1) || !b.Sure(q, b.Words.Count)) continue;
                // The shared word is written as the first sentence has it (the second may start with it) with the second's punctuation.
                var line = new SceneLine(SceneJoinKinds.Word, a, p, b, q, Spoken(a, 0, p), Shared(a, p, b, q, b.Words.Count));
                if (!said.Already(line.Key)) yield return line;
            }
    }

    static string Shared(SceneSentence a, int p, SceneSentence b, int q, int to) =>
        (Bare(a.Words[p].Text) + Stop(b.Words[q].Text) + string.Concat(b.Words.Skip(q + 1).Take(to - q - 1).Select(w => w.Text))).Trim();

    /// <summary>What the second sentence of a join says up to one of its words, where another join leaves it.</summary>
    public static string SecondSays(SceneLine join, int to) => join.Kind == SceneJoinKinds.Word
        ? Shared(join.First, join.FirstEnd, join.Second, join.SecondStart, to) : Spoken(join.Second, join.SecondStart, to);

    static string Spoken(SceneSentence sentence, int from, int to) =>
        string.Concat(sentence.Words.Skip(from).Take(to - from).Select(w => w.Text)).Trim().TrimStart('-', '–', '—').Trim();

    /// <summary>A word written against the one before it («-worker», «,000»): Whisper starts the others with a space, or, in a language written
    /// without spaces, with a letter.</summary>
    static bool Glued(PhraseWord word) => word.Text.Length > 0 && !char.IsWhiteSpace(word.Text[0]) && !char.IsLetterOrDigit(word.Text[0]);

    static string Bare(string word)
    {
        var text = word.Trim();
        var end = text.Length;
        while (end > 0 && !char.IsLetterOrDigit(text[end - 1])) end--;
        return text[..end];
    }

    static string Stop(string word)
    {
        var text = word.Trim();
        return text[Bare(text).Length..];
    }

    // ------------------------------------------------------------------ more than two parts (D320)

    /// <summary>The sentences a longer line could have without touching, whose sound has to be compared too: with three parts, the ones on both sides
    /// of another; with more, any two of the file's.</summary>
    public static List<(SceneSentence First, SceneSentence Second)> Ends(IReadOnlyList<SceneLine> joins, int parts = MaxParts)
    {
        var result = new HashSet<(SceneSentence, SceneSentence)>();
        void Add(SceneSentence a, SceneSentence b)
        {
            if (!ReferenceEquals(a, b) && Math.Abs(a.StartMs - b.StartMs) <= WordReachMs) result.Add(a.StartMs < b.StartMs ? (a, b) : (b, a));
        }
        if (parts > 3)
        {
            var all = joins.SelectMany(j => j.Sentences).Distinct().ToList();
            for (var i = 0; i < all.Count; i++) for (var j = i + 1; j < all.Count; j++) Add(all[i], all[j]);
            return [.. result];
        }
        var into = joins.ToLookup(j => j.Second);
        foreach (var next in joins)
            foreach (var before in into[next.First]) if (Follows(before, next)) Add(before.First, next.Second);
        return [.. result];
    }

    /// <summary>Whether a sentence that <paramref name="before"/> enters can be left at <paramref name="next"/>: some of it has to be heard between the two, more
    /// than the shared words («It is the study of matter.», three sentences for four words, says nothing new).</summary>
    static bool Follows(SceneLine before, SceneLine next) =>
        next.FirstEnd - before.SecondStart >= (before.Kind == SceneJoinKinds.Word && next.Kind == SceneJoinKinds.Word ? 2 : 1)
        && !(before.Cut is { } enters && next.Cut is { } leaves && leaves.First - enters.Second < MinMiddleMs / 1000.0);

    /// <summary>The lines of three parts or more that the joins of one file make when one goes on from the sentence another one enters. The sentences that do
    /// not touch have to sound alike as well (<paramref name="alike"/>), so that the whole line is one voice in one place.</summary>
    public static List<SceneLine> Longer(IReadOnlyList<SceneLine> joins, Said said, Func<SceneSentence, SceneSentence, bool> alike, int parts = MaxParts,
        CancellationToken cancellation = default)
    {
        var result = new List<SceneLine>();
        var from = joins.ToLookup(j => j.First);
        var level = joins.ToList();
        for (var count = 3; count <= parts; count++)
        {
            var next = new List<SceneLine>();
            foreach (var line in level)
            {
                cancellation.ThrowIfCancellationRequested();
                var last = line.Joins.Last();
                foreach (var join in from[last.Second])
                    if (Follows(last, join) && GoesOn(line, join, alike) && Longer(line, join) is var longer && Fits(longer, said)) next.Add(longer);
            }
            result.AddRange(next);
            // The best of one length are the start of the next.
            level = Varied(next, MaxLong);
        }
        return result;
    }

    static bool GoesOn(SceneLine line, SceneLine join, Func<SceneSentence, SceneSentence, bool> alike)
    {
        var (added, parts) = (join.Second, line.Parts);
        for (var i = 0; i < parts.Count - 1; i++)
        {
            var part = parts[i];
            // Back to a sentence only further on in it, inside a word both times: «The truth is, I / just had to / spend another second in that house.»
            if (ReferenceEquals(part.Sentence, added))
            {
                if (join.Kind != SceneJoinKinds.Word || parts[i + 1].Join != SceneJoinKinds.Word || join.SecondStart <= part.To) return false;
            }
            else if (part.Sentence.Key == added.Key || Math.Abs(part.Sentence.StartMs - added.StartMs) > WordReachMs || !alike(part.Sentence, added)) return false;
        }
        return true;
    }

    static SceneLine Longer(SceneLine line, SceneLine join)
    {
        static SceneLine With(SceneLine line, SceneLine join) => line with { Then = line.Then is null ? join : With(line.Then, join) };
        // Both kinds of join on the scale of the words': the average of what each costs.
        static double Weight(SceneLine l) => l.Kind == SceneJoinKinds.Word || l.Then is not null ? l.Cost
            : l.Cost * MaxWordCost / (MaxTone + MaxPitch + (MaxLoudness + MaxBackground) / 2);
        var joins = line.Joins.Count();
        return With(line, join) with { Cost = (Weight(line) * joins + Weight(join)) / (joins + 1) };
    }

    /// <summary>The same for the lines of the same words in another order: of «Understand? His car is parked out front.» with a third sentence, one is enough.</summary>
    public static string AnyOrder(string key) => string.Join(' ', key.Split(' ').Order(StringComparer.Ordinal));

    /// <summary>What tells a line from another when they are made: its text or, with more than two parts or a word said alone, its words in any order (D320).</summary>
    public static string Once(SceneLine line) => line.Then is null && !line.HasAlone ? line.Key : AnyOrder(line.Key);

    static bool Fits(SceneLine line, Said said)
    {
        var parts = line.Parts;
        if (parts.Sum(p => p.To - p.From) > MaxLongWords || parts.Sum(p => p.Sentence.Words[p.To - 1].EndMs - p.Sentence.Words[p.From].StartMs) > MaxLongMs) return false;
        var key = line.Key;
        if (said.Already(key)) return false;
        // One of its sentences with less in it is no new line.
        var keys = key.Split(' ');
        return !line.Sentences.Any(s =>
        {
            var at = 0;
            foreach (var k in s.Keys) if (at < keys.Length && k == keys[at]) at++;
            return at == keys.Length;
        });
    }

    /// <summary>The ones that sound best, each text once, with the fewest joins it can have, and no sentence in more than <see cref="MaxLongPerSentence"/>. The lines with more joins inside a
    /// word, the ones that are heard least, and those with more pauses take turns.</summary>
    public static List<SceneLine> Varied(IEnumerable<SceneLine> lines, int most = MaxLong)
    {
        var groups = lines.GroupBy(l => l.Key, StringComparer.Ordinal).Select(g => g.MinBy(l => (l.Joins.Count(), l.Cost))!).GroupBy(l => l.Joins.Count(j => j.Kind == SceneJoinKinds.Word))
            .OrderByDescending(g => g.Key).Select(g => new Queue<SceneLine>(g.OrderBy(l => l.Cost).ThenBy(l => l.Joins.Count()).ThenBy(l => l.Key, StringComparer.Ordinal))).ToList();
        var uses = new Dictionary<SceneSentence, int>(ReferenceEqualityComparer.Instance);
        var result = new List<SceneLine>();
        while (result.Count < most && groups.Any(g => g.Count > 0))
            foreach (var group in groups)
                while (result.Count < most && group.TryDequeue(out var line))
                {
                    var sentences = line.Sentences.Distinct<SceneSentence>(ReferenceEqualityComparer.Instance).ToList();
                    if (sentences.Any(s => uses.GetValueOrDefault(s) >= MaxLongPerSentence)) continue;
                    foreach (var s in sentences) uses[s] = uses.GetValueOrDefault(s) + 1;
                    result.Add(line);
                    break;
                }
        return result;
    }

    /// <summary>The sentences a character said, to know a line that is part of one of them, or two of them said in a row.</summary>
    internal sealed class Said
    {
        readonly Dictionary<string, List<string>> _byStart = new(StringComparer.Ordinal);
        readonly HashSet<(string, string)> _inARow = [];

        public Said(IReadOnlyList<SceneSentence> sentences)
        {
            foreach (var file in sentences.GroupBy(s => s.ItemId))
            {
                SceneSentence? last = null;
                foreach (var sentence in file.OrderBy(s => s.StartMs))
                {
                    if (last is not null && sentence.StartMs - last.EndMs <= PauseApartMs) _inARow.Add((last.Key, sentence.Key));
                    last = sentence;
                }
            }
            foreach (var sentence in sentences)
                for (var i = 0; i + 1 < sentence.Keys.Count; i++)
                {
                    var start = sentence.Keys[i] + " " + sentence.Keys[i + 1];
                    (_byStart.TryGetValue(start, out var list) ? list : _byStart[start] = []).Add(string.Join(' ', sentence.Keys.Skip(i).Take(MaxLongWords)) + " ");
                }
        }

        public bool InARow(SceneSentence a, SceneSentence b) => _inARow.Contains((a.Key, b.Key));

        public bool Already(string key)
        {
            var second = key.IndexOf(' ', key.IndexOf(' ') + 1);
            return _byStart.TryGetValue(second < 0 ? key : key[..second], out var list) && list.Any(rest => rest.StartsWith(key + " ", StringComparison.Ordinal));
        }
    }

    // ------------------------------------------------------------------ the sound decides

    public static SceneLine? Fitting(SceneLine line, SceneWordFit? fit) =>
        fit is null || fit.Cost > MaxWordCost || fit.Pitch > MaxWordPitch ? null : line with { Cost = fit.Cost, Cut = (fit.First, fit.Second), Voiced = fit.Pitch is not null };

    public static SceneLine? Fitting(SceneLine line, ScenePhraseFit? fit) =>
        fit is null || !Alike(fit) ? null : line with { Cost = fit.Tone + fit.Pitch + fit.Loudness / 2 + fit.Background / 2 };

    /// <summary>Whether two sentences sound like one voice in one place.</summary>
    public static bool Alike(ScenePhraseFit? fit) =>
        fit is { } f && f.Tone <= MaxTone && f.Pitch <= MaxPitch && f.Loudness <= MaxLoudness && f.Background <= MaxBackground;

    /// <summary>The lines worth reading: each text once, in its best join, the ones that sound best first, and at most
    /// <see cref="MaxJudged"/>, shared between the two kinds. After them, the ones with a word said alone and the ones of more than two parts (D320), which
    /// have a place of their own.</summary>
    public static List<SceneLine> Best(IEnumerable<SceneLine> lines, int most = MaxJudged)
    {
        var each = lines.Where(l => l.Then is null).GroupBy(l => l.Key, StringComparer.Ordinal).Select(g => g.MinBy(l => l.Cost)!).ToList();
        List<SceneLine> Of(Func<SceneLine, bool> which) => [.. each.Where(which).OrderBy(l => l.Cost).ThenBy(l => l.Key, StringComparer.Ordinal)];
        var (words, pauses) = (Of(l => l.Kind == SceneJoinKinds.Word), Of(l => l.Kind == SceneJoinKinds.Pause && !l.HasAlone));
        var ofWords = Math.Min(words.Count, Math.Max(most / 2, most - pauses.Count));
        var texts = each.Select(l => l.Key).ToHashSet(StringComparer.Ordinal);
        return [.. words.Take(ofWords), .. pauses.Take(most - ofWords), .. Of(l => l.HasAlone).Take(MaxAlone),
            .. Varied(lines.Where(l => l.Then is not null && !texts.Contains(l.Key)))];
    }

    /// <summary>The category a line takes from a phrase of its own that has one already, when the model finds none for the whole («There was no fugue
    /// state. I just had to get out.» is a «No» as its first sentence is): the longest phrase that is a whole part of the line, or at least half of
    /// its words, and nothing outside it.</summary>
    public static string? Inherited(SceneLine line, IEnumerable<(Guid ItemId, long StartMs, long EndMs, string CategoryId)> clips)
    {
        var parts = line.Parts;
        var total = parts.Sum(p => p.To - p.From);
        // How many words of a part a clip holds; none when it also holds others.
        int Held(SceneSentence s, int from, int to, long startMs, long endMs)
        {
            if (startMs + EdgeMs < s.PreviousEnd || endMs - EdgeMs > s.NextStart) return 0;
            var count = 0;
            for (var i = 0; i < s.Words.Count; i++)
            {
                if ((s.Words[i].StartMs + s.Words[i].EndMs) / 2 is var middle && (middle < startMs || middle > endMs)) continue;
                if (i < from || i >= to) return 0;
                count++;
            }
            return count == to - from || count * 2 >= total ? count : 0;
        }
        return clips.Where(c => c.ItemId == line.First.ItemId)
            .Select(c => (c.CategoryId, Words: parts.Max(p => Held(p.Sentence, p.From, p.To, c.StartMs, c.EndMs))))
            .Where(c => c.Words > 0).OrderByDescending(c => c.Words).Select(c => c.CategoryId).FirstOrDefault();
    }

    /// <summary>Whether what came out is as good as it was expected to be, or why it is left out (a <see cref="Contracts.ComposeOutcomes"/>).</summary>
    public static string? Fault(SceneLine line, SceneJoinResult result)
    {
        if (result.NoiseDb.Any(n => n > MaxNoiseDb)) return Contracts.ComposeOutcomes.Noisy;
        if (result.RunsOn || line.Joins.Zip(result.Likes).Any(j => j.First.Kind == SceneJoinKinds.Word && j.First.Voiced && j.Second < MinWaveLikeness)) return Contracts.ComposeOutcomes.Join;
        return null;
    }

    /// <summary>Whether a made line still says its words, from what the transcription hears in it: a join can swallow a word or leave half of
    /// another. Beyond one letter in six it no longer does; the letters are compared without case, punctuation or spaces, since the same sound is
    /// written «all right» or «alright».</summary>
    public static bool StillSays(string line, string heard)
    {
        string a = string.Concat(line.Where(char.IsLetterOrDigit)).ToLowerInvariant(), b = string.Concat(heard.Where(char.IsLetterOrDigit)).ToLowerInvariant();
        return a == b || Distance(a, b) * 6 <= a.Length;
    }

    static int Distance(string a, string b)
    {
        var row = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var corner = row[0];
            row[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var above = row[j];
                row[j] = Math.Min(Math.Min(row[j] + 1, row[j - 1] + 1), corner + (a[i - 1] == b[j - 1] ? 0 : 1));
                corner = above;
            }
        }
        return row[b.Length];
    }

    /// <summary>The letters of a part, which with its length say how fast it was said.</summary>
    public static int Letters(string text) => text.Count(char.IsLetterOrDigit);

    /// <summary>A line as it is shown: its first letter a capital, and a full stop when it ends without a mark.</summary>
    public static string Display(SceneLine line)
    {
        var text = line.Text.Trim();
        if (text.Length == 0) return text;
        text = char.ToUpper(text[0], CultureInfo.InvariantCulture) + text[1..];
        return char.IsPunctuation(text[^1]) ? text : text + ".";
    }
}
