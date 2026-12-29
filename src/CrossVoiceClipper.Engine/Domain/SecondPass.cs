namespace CrossVoiceClipper.Engine.Domain;

/// <summary>D312: a second look at what the transcript left without words. The transcription's own voice detector leaves out quiet
/// lines, lines under music and lines far from the microphone, so nobody ever hears them. The stretches without words are transcribed
/// again without that detector, with the speech around them; since the model makes words up in a silence, only what passes these rules
/// is kept. The numbers were measured against the subtitles of six films (EXPERIMENT_LOG, 2026-12-27).</summary>
internal static class SecondPass
{
    /// <summary>A stretch without words at least this long, in seconds, is looked at again.</summary>
    public const double MinGap = 1.0;
    /// <summary>The audio goes in windows of at most this, cut in the middle of stretches without words, never shorter than
    /// <see cref="MinWindow"/> when there is another place to cut.</summary>
    public const double MaxWindow = 25;
    public const double MinWindow = 5;
    /// <summary>A window with less than this without words is not looked at.</summary>
    public const double MinMissing = 0.5;
    /// <summary>A phrase is kept from this mean probability of its words and this quality of its window.</summary>
    public const double MinProbability = 0.6;
    public const double MinQuality = -0.7;
    /// <summary>And where the sound model hears someone speak (AST's «speech»), which is what tells a line from the words made up over
    /// music, noise or silence.</summary>
    public const double MinSpeech = 0.4;
    /// <summary>A piece of up to this many words cut from a sentence the first pass already has is not a phrase.</summary>
    public const int FragmentWords = 2;
    const double FragmentGap = 0.3;
    /// <summary>A word that overlaps a word of the first pass by more than this is that same word heard again.</summary>
    const double Overlap = 0.02;

    /// <summary>The stretches of the audio to transcribe again, in seconds.</summary>
    public static IReadOnlyList<(double Start, double End)> Windows(IEnumerable<TranscriptWord> words, double duration)
    {
        var gaps = new List<(double Start, double End)>();
        var until = 0.0;
        foreach (var word in words.OrderBy(w => w.Start))
        {
            if (word.Start - until >= MinGap) gaps.Add((until, word.Start));
            until = Math.Max(until, word.End);
        }
        if (duration - until >= MinGap) gaps.Add((until, duration));
        var windows = new List<(double Start, double End)>();
        var cuts = gaps.Select(g => (g.Start + g.End) / 2).ToList();
        var next = 0;
        for (var start = 0.0; start < duration - MinMissing;)
        {
            var end = Math.Min(duration, start + MaxWindow);
            while (next < cuts.Count && cuts[next] <= start + MinWindow) next++;
            for (; end < duration && next < cuts.Count && cuts[next] <= start + MaxWindow; next++) end = cuts[next];
            if (gaps.Any(g => Math.Min(end, g.End) - Math.Max(start, g.Start) >= MinMissing)) windows.Add((start, end));
            start = end;
        }
        return windows;
    }

    /// <summary>The phrases of the second pass where the first one has no words, without the ones the model is not sure of.
    /// <see cref="Spoken"/> still has to be asked of each.</summary>
    public static IReadOnlyList<SplitPhrase> Phrases(Transcript second, IEnumerable<TranscriptWord> first)
    {
        var known = first.Where(w => w.End > w.Start).OrderBy(w => w.Start).ToList();
        var longest = known.Count == 0 ? 0 : known.Max(w => w.End - w.Start);
        bool Known(TranscriptWord word)
        {
            var middle = (word.Start + word.End) / 2;
            for (var i = FirstFrom(known, word.End) - 1; i >= 0 && known[i].Start > word.Start - longest - Overlap; i--)
                if (Math.Min(word.End, known[i].End) - Math.Max(word.Start, known[i].Start) > Overlap
                    || known[i].Start <= middle && middle <= known[i].End) return true;
            return false;
        }

        var phrases = new List<SplitPhrase>();
        foreach (var segment in second.Segments)
        {
            if (segment.AverageLogProbability <= MinQuality) continue;
            var words = segment.Words.Where(w => w.End > w.Start && !string.IsNullOrWhiteSpace(w.Text)).ToList();
            for (var i = 0; i < words.Count;)
            {
                if (Known(words[i])) { i++; continue; }
                var run = words.Skip(i).TakeWhile(w => !Known(w)).ToList();
                var part = new Transcript(second.Language, second.DurationSeconds, [segment with { Words = run }]);
                foreach (var phrase in VoiceRules.Split(part))
                {
                    var own = phrase.Words!;
                    if (own.Average(w => w.Probability) < MinProbability) continue;
                    // The rest of the sentence is the first pass's: what is left says nothing by itself.
                    var before = ReferenceEquals(own[0], run[0]) && i > 0 && Continues(words[i - 1], own[0]);
                    var after = ReferenceEquals(own[^1], run[^1]) && i + run.Count < words.Count && Continues(own[^1], words[i + run.Count]);
                    if (own.Count <= FragmentWords && (before || after)) continue;
                    phrases.Add(phrase);
                }
                i += run.Count;
            }
        }
        return phrases;
    }

    /// <summary>Whether the sound model hears speech where a phrase is; <paramref name="rows"/> are its windows and
    /// <paramref name="column"/> the speech score. Without windows there (none were asked for), nothing is left out.</summary>
    public static bool Spoken(SplitPhrase phrase, double window, double hop, int column, IReadOnlyList<float[]> rows)
    {
        if (column < 0 || rows.Count == 0 || hop <= 0) return true;
        var first = Math.Clamp((int)Math.Floor((phrase.Start - window) / hop) + 1, 0, rows.Count - 1);
        var last = Math.Clamp((int)Math.Floor(phrase.End / hop), first, rows.Count - 1);
        for (var i = first; i <= last; i++)
            if (rows[i][column] >= MinSpeech) return true;
        return false;
    }

    static bool Continues(TranscriptWord word, TranscriptWord next) =>
        next.Start - word.End < FragmentGap && word.Text.TrimEnd() is { Length: > 0 } text && text[^1] is not ('.' or '?' or '!');

    /// <summary>The first word that starts at or after a time.</summary>
    static int FirstFrom(List<TranscriptWord> words, double time)
    {
        int low = 0, high = words.Count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (words[middle].Start < time) low = middle + 1; else high = middle;
        }
        return low;
    }
}
