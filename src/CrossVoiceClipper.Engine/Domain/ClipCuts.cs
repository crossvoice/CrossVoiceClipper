using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>The times of a phrase's words and of the ones beside it, in milliseconds: what a clip's edges are looked for from (D322).</summary>
internal sealed record ClipWordTimes(long FirstStartMs, long FirstEndMs, long LastEndMs, long? PreviousEndMs, long? NextStartMs)
{
    /// <summary>The same times from another moment on.</summary>
    public ClipWordTimes From(long ms) => new(FirstStartMs - ms, FirstEndMs - ms, LastEndMs - ms, PreviousEndMs - ms, NextStartMs - ms);
}

/// <summary>Where a clip starts and ends, and whether either edge may hold a bit of something else or miss some of a word, so it is worth
/// hearing (D322).</summary>
internal sealed record ClipEdges(long StartMs, long EndMs, bool Doubtful = false);

/// <summary>A clip to be heard on its own: its edges and its words' times in a WAV of it and what is around it, what it says, and what is said
/// beside it (D322).</summary>
internal sealed record ClipToHear(string Wav, long StartMs, long EndMs, ClipWordTimes Words, string Text, string Before, string After);

/// <summary>D322: one cut for every clip somebody speaks in. The edges are found in the sound (clip_cuts.py); here is what does not need it.</summary>
internal static class ClipCuts
{
    /// <summary>What is taken around a phrase to look for its edges: the farthest one is 650 ms after the last word, and the cleaning needs what is
    /// around it.</summary>
    public const long AroundMs = 1000;
    /// <summary>How many words beside a phrase the second listening is told.</summary>
    public const int WordsBeside = 3;

    /// <summary>The edges within the file and the longest clip: what is over goes from after the last word first, and then from before the first
    /// one. Words that are too long by themselves are left whole.</summary>
    public static ClipEdges Within(ClipEdges edges, ClipWordTimes words, long fileEndMs, long maxMs)
    {
        var start = Math.Max(0, edges.StartMs);
        var end = fileEndMs > 0 ? Math.Min(edges.EndMs, fileEndMs) : edges.EndMs;
        if (end - start > maxMs && words.LastEndMs - words.FirstStartMs <= maxMs)
        {
            end = Math.Min(end, Math.Max(start + maxMs, words.LastEndMs));
            start = Math.Max(start, end - maxMs);
        }
        return edges with { StartMs = start, EndMs = Math.Max(end, start + 1) };
    }

    /// <summary>The words a stored clip says, among its phrases' words in order: the run with the clip's own text that lies most inside it, or null
    /// when they no longer say it (its file was prepared again).</summary>
    public static (int First, int Last)? Find(IReadOnlyList<PhraseWord> words, string text, long startMs, long endMs)
    {
        (int, int)? best = null;
        var most = 0L;
        for (var first = 0; first < words.Count; first++)
        {
            var said = "";
            for (var last = first; last < words.Count && said.TrimStart().Length < text.Length; last++)
            {
                said += words[last].Text;
                if (said.Trim() != text) continue;
                var inside = Math.Min(endMs, words[last].EndMs) - Math.Max(startMs, words[first].StartMs);
                if (inside > most) (best, most) = ((first, last), inside);
            }
        }
        return best;
    }
}
