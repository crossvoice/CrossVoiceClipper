using System.Globalization;
using System.Text;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>M7.4 (D270): the files of a project that say what another one says, told by their transcriptions. Clipper only knows the very same audio
/// (D80), so the same episode encoded again, renamed, cut or inside a longer file comes in as new. Two files share runs of five words in a row; what two
/// copies of one episode share is most of the shorter one's runs, and two different episodes share almost none (M7.3's trial §5: copies 85–100 %, a short
/// inside an episode 67–99 %, recaps, clip shows and trailers 10–53 %, other episodes 7 % at most). The rule is Clipper's: the model never decides it.</summary>
internal static class TextRepeats
{
    /// <summary>Words in a run.</summary>
    public const int Run = 5;
    /// <summary>A file with fewer runs than this is not compared: a few lines prove nothing.</summary>
    public const int FewestRuns = 40;
    /// <summary>A run that more files than this say is an opening, a song or a set phrase, and counts for none.</summary>
    public const int Common = 8;
    /// <summary>The least share worth saying: below it, two files only share a phrase or two.</summary>
    public const double Least = 0.10;
    /// <summary>From this share of the shorter file's runs on, it says what the other says.</summary>
    public const double Most = 0.60;
    /// <summary>From this ratio of the shorter file's runs to the longer one's, two files that say the same are one episode; below it, the shorter is inside the longer.</summary>
    public const double Alike = 0.60;

    /// <summary>What two files are to each other.</summary>
    public enum Kind
    {
        /// <summary>The same episode, or nearly: a copy in another quality, renamed, or cut at its ends.</summary>
        Same,
        /// <summary>Most of the shorter file is inside the longer one: a short, a scene or an intro inside a whole episode.</summary>
        Inside,
        /// <summary>Some parts in common: a recap, a clip show, a trailer, a compilation.</summary>
        Parts,
    }

    /// <summary>Two files that share what is said in them. <see cref="Shorter"/> has the fewer runs; <see cref="Share"/> is the share of its runs that
    /// <see cref="Longer"/> says too.</summary>
    public sealed record Pair(Guid Shorter, Guid Longer, int Shared, double Share, Kind Kind)
    {
        public int Percent => (int)Math.Round(Share * 100, MidpointRounding.AwayFromZero);
        public Guid Other(Guid file) => file == Shorter ? Longer : Shorter;
    }

    /// <summary>A text's words as they are compared: lowercase, without accents or punctuation.</summary>
    public static IEnumerable<string> Words(string text)
    {
        var word = new StringBuilder();
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) word.Append(char.ToLowerInvariant(c));
            else if (word.Length > 0)
            {
                yield return word.ToString();
                word.Clear();
            }
        }
        if (word.Length > 0) yield return word.ToString();
    }

    /// <summary>The runs of a file's phrases, in the order they are said, each as a number, sorted and without repeats. A run goes on from one phrase into
    /// the next, as speech does.</summary>
    public static ulong[] Runs(IEnumerable<string> phrases)
    {
        var words = new List<ulong>();
        foreach (var phrase in phrases)
            foreach (var word in Words(phrase))
                words.Add(Hash(word));
        if (words.Count < Run) return [];
        var runs = new ulong[words.Count - Run + 1];
        for (var i = 0; i < runs.Length; i++)
        {
            var h = 1469598103934665603UL;
            for (var k = 0; k < Run; k++) h = (h ^ words[i + k]) * 1099511628211UL + (ulong)k;
            runs[i] = h;
        }
        Array.Sort(runs);
        var distinct = 0;
        for (var i = 0; i < runs.Length; i++)
            if (i == 0 || runs[i] != runs[distinct - 1]) runs[distinct++] = runs[i];
        return distinct == runs.Length ? runs : runs[..distinct];
    }

    static ulong Hash(string word)
    {
        var h = 14695981039346656037UL;
        foreach (var c in word) h = (h ^ c) * 1099511628211UL;
        return h;
    }

    /// <summary>Every pair of files that shares at least <see cref="Least"/> of the shorter one's runs, the most first. Files with fewer than
    /// <see cref="FewestRuns"/> runs are left out, and a run said by more than <see cref="Common"/> files counts for none.</summary>
    public static IReadOnlyList<Pair> Compare(IReadOnlyList<(Guid Id, ulong[] Runs)> files, CancellationToken cancellation = default)
    {
        var compared = files.Where(f => f.Runs.Length >= FewestRuns).ToList();
        var total = compared.Sum(f => (long)f.Runs.Length);
        var hashes = new ulong[total];
        var owners = new int[total];
        var at = 0;
        for (var f = 0; f < compared.Count; f++)
        {
            compared[f].Runs.CopyTo(hashes, at);
            Array.Fill(owners, f, at, compared[f].Runs.Length);
            at += compared[f].Runs.Length;
        }
        cancellation.ThrowIfCancellationRequested();
        Array.Sort(hashes, owners);
        cancellation.ThrowIfCancellationRequested();
        var shared = new Dictionary<long, int>();
        for (var start = 0; start < hashes.Length;)
        {
            var end = start + 1;
            while (end < hashes.Length && hashes[end] == hashes[start]) end++;
            // Each file's runs have no repeats, so a group holds different files.
            var count = end - start;
            if (count is >= 2 and <= Common)
                for (var i = start; i < end; i++)
                    for (var j = i + 1; j < end; j++)
                    {
                        var (a, b) = owners[i] < owners[j] ? (owners[i], owners[j]) : (owners[j], owners[i]);
                        var key = (long)a << 32 | (uint)b;
                        shared[key] = shared.GetValueOrDefault(key) + 1;
                    }
            start = end;
        }
        var pairs = new List<Pair>();
        foreach (var (key, n) in shared)
        {
            var (a, b) = (compared[(int)(key >> 32)], compared[(int)(key & 0xFFFFFFFF)]);
            // The shorter is the one with fewer runs; between equals, the first by its id, so the result does not depend on the order.
            var aShorter = a.Runs.Length < b.Runs.Length || a.Runs.Length == b.Runs.Length && a.Id.CompareTo(b.Id) < 0;
            var (shorter, longer) = aShorter ? (a, b) : (b, a);
            var share = n / (double)shorter.Runs.Length;
            if (share < Least) continue;
            var kind = share < Most ? Kind.Parts : shorter.Runs.Length >= Alike * longer.Runs.Length ? Kind.Same : Kind.Inside;
            pairs.Add(new Pair(shorter.Id, longer.Id, n, share, kind));
        }
        return [.. pairs.OrderByDescending(p => p.Share).ThenBy(p => p.Shorter).ThenBy(p => p.Longer)];
    }

    /// <summary>What Clipper knows of a file to choose which copy stays: whether it is already excluded, the clips I have of it, how much is said in it, and
    /// its place in Fuentes.</summary>
    public sealed record Standing(bool Excluded, int Published, int Clips, int Runs, int Order);

    /// <summary>The files proposed to leave out of the project, each with the file it repeats that stays.</summary>
    public sealed record Decision(IReadOnlyDictionary<Guid, Guid> LeftOver);

    /// <summary>Which files are left over, by Clipper's rule (D270):
    /// <list type="bullet">
    /// <item>copies of one episode (<see cref="Kind.Same"/>, joined when there are three or more) keep one: the one with the most published clips, then the most
    /// clips, then the one that says the most (the whole one, the one heard best), then the first in Fuentes;</item>
    /// <item>a file inside another (<see cref="Kind.Inside"/>) is left over when the longer one stays;</item>
    /// <item>parts in common leave nothing over, and a file already excluded is never proposed, nor kept in place of one that is not.</item>
    /// </list></summary>
    public static Decision Decide(IReadOnlyList<Pair> pairs, IReadOnlyDictionary<Guid, Standing> files)
    {
        var left = new Dictionary<Guid, Guid>();
        bool Live(Guid id) => files.TryGetValue(id, out var s) && !s.Excluded;
        // Copies of one episode, joined into groups.
        var parent = new Dictionary<Guid, Guid>();
        Guid Root(Guid id)
        {
            while (parent[id] != id) id = parent[id] = parent[parent[id]];
            return id;
        }
        foreach (var pair in pairs.Where(p => p.Kind == Kind.Same && Live(p.Shorter) && Live(p.Longer)))
        {
            parent.TryAdd(pair.Shorter, pair.Shorter);
            parent.TryAdd(pair.Longer, pair.Longer);
            var (a, b) = (Root(pair.Shorter), Root(pair.Longer));
            if (a != b) parent[b] = a;
        }
        foreach (var group in parent.Keys.GroupBy(Root))
        {
            var kept = group.OrderByDescending(f => files[f].Published).ThenByDescending(f => files[f].Clips).ThenByDescending(f => files[f].Runs)
                .ThenBy(f => files[f].Order).ThenBy(f => f).First();
            foreach (var file in group.Where(f => f != kept)) left[file] = kept;
        }
        // A file inside another, the longest first: a scene inside a short that is itself inside an episode goes with the episode.
        foreach (var pair in pairs.Where(p => p.Kind == Kind.Inside).OrderByDescending(p => files.GetValueOrDefault(p.Longer)?.Runs ?? 0).ThenByDescending(p => p.Share))
        {
            if (!Live(pair.Shorter) || !Live(pair.Longer) || left.ContainsKey(pair.Shorter) || left.ContainsKey(pair.Longer)) continue;
            left[pair.Shorter] = pair.Longer;
        }
        // The file that stays in a file's place is never itself left over: a copy of a file inside another goes with the longer one.
        foreach (var file in left.Keys.ToList())
        {
            var kept = left[file];
            for (var hops = 0; hops < left.Count && left.TryGetValue(kept, out var next); hops++) kept = next;
            left[file] = kept;
        }
        return new Decision(left);
    }
}
