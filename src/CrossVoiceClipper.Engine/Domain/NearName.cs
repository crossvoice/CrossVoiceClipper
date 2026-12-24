using System.Globalization;
using System.Text;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>D307: a name as it is looked for in what is said: whole words, whatever their case, accents, hyphens or apostrophes. In
/// scripts written without spaces a name is found inside the text, and a Korean name also with the particle that follows it.</summary>
internal sealed class SpokenName
{
    /// <summary>Characters up to here that lose their marks (Latin, Greek and Cyrillic), each folded once.</summary>
    const int Table = 0x2000;
    static readonly char[] Folds = BuildFolds();

    readonly string _key;
    readonly bool _plain;
    readonly bool _anyBefore;
    readonly bool _anyAfter;

    public SpokenName(string name)
    {
        Name = name.Trim();
        var key = new StringBuilder();
        foreach (var c in Name.Normalize(NormalizationForm.FormC))
            if (Fold(c) is { } f && (f != ' ' || key.Length > 0 && key[^1] != ' ')) key.Append(f);
        _key = key.ToString().TrimEnd();
        _plain = _key.Length > 0 && _key.All(char.IsAsciiLetterOrDigit);
        _anyBefore = _key.Length > 0 && Unspaced(_key[0]);
        _anyAfter = _key.Length > 0 && (Unspaced(_key[^1]) || _key[^1] is >= '\uAC00' and <= '\uD7A3');
    }

    public string Name { get; }
    /// <summary>What it is compared by; empty for a name without letters or digits.</summary>
    public string Key => _key;
    /// <summary>A form of address or a rank, and not a name.</summary>
    public bool IsTitle => Titles.Contains(_key);

    /// <summary>Where <paramref name="text"/> first says it, or null.</summary>
    public (int Start, int Length)? In(string text)
    {
        if (_key.Length == 0) return null;
        if (_plain && Ascii.IsValid(text))
        {
            for (var at = 0; at <= text.Length - _key.Length; at++)
            {
                var found = text.AsSpan(at).IndexOf(_key, StringComparison.OrdinalIgnoreCase);
                if (found < 0) return null;
                at += found;
                if ((at == 0 || !char.IsAsciiLetterOrDigit(text[at - 1])) && (at + _key.Length == text.Length || !char.IsAsciiLetterOrDigit(text[at + _key.Length])))
                    return (at, _key.Length);
            }
            return null;
        }
        // The folded text keeps where each of its characters was.
        var folded = new StringBuilder(text.Length);
        var places = new List<int>(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            if (Fold(text[i]) is not { } f || f == ' ' && folded.Length > 0 && folded[^1] == ' ') continue;
            folded.Append(f);
            places.Add(i);
        }
        var plain = folded.ToString();
        for (var at = plain.IndexOf(_key, StringComparison.Ordinal); at >= 0; at = plain.IndexOf(_key, at + 1, StringComparison.Ordinal))
        {
            var end = at + _key.Length;
            if (!_anyBefore && at > 0 && plain[at - 1] != ' ' || !_anyAfter && end < plain.Length && plain[end] != ' ') continue;
            // Up to the next character, so an accent written apart stays with its letter.
            var stop = places[end - 1] + 1;
            while (stop < text.Length && Fold(text[stop]) is null) stop++;
            return (places[at], stop - places[at]);
        }
        return null;
    }

    /// <summary>A character as it is compared: in lower case and without its mark; a space for what is no letter, digit or vowel sign; null
    /// for a mark written apart.</summary>
    static char? Fold(char c)
    {
        if (c is >= '\u0300' and <= '\u036F' or >= '\u064B' and <= '\u065F') return null;
        if (c < Table) return Folds[c];
        return Kept(c) || char.IsSurrogate(c) ? char.ToLowerInvariant(c) : ' ';
    }

    static bool Kept(char c) => char.IsLetterOrDigit(c) || CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;

    static bool Unspaced(char c) => c is >= '\u0E00' and <= '\u0E7F' or >= '\u3040' and <= '\u30FF' or >= '\u3400' and <= '\u4DBF' or >= '\u4E00' and <= '\u9FFF';

    static char[] BuildFolds()
    {
        var folds = new char[Table];
        for (var i = 0; i < Table; i++)
        {
            var c = (char)i;
            var folded = c is < '\u0530' or >= '\u1E00' && char.IsLetter(c) ? c.ToString().Normalize(NormalizationForm.FormD)[0] : c;
            folds[i] = Kept(folded) ? char.ToLowerInvariant(folded) : ' ';
        }
        return folds;
    }

    // ------------------------------------------------------------------ the name looked for when I set none

    /// <summary>Forms of address and ranks: people say the name after them more than them alone, so they are tried last.</summary>
    static readonly HashSet<string> Titles = Keys("""
        mr mrs ms miss sr sra srta dra profa mme mlle hr fr mister sir madam lady lord dr doc doctor prof professor captain cap commander general major colonel lieutenant sergeant corporal
        private officer agent detective inspector chief king queen prince princess duke duchess count countess baron emperor empress president mayor judge
        reverend father mother brother sister uncle aunt grandpa grandma master engineer old young little big fat
        señor señora señorita don doña doctora profesor profesora capitán capitana comandante mayor coronel teniente sargento cabo oficial agente inspectora
        jefe jefa rey reina príncipe princesa duque duquesa conde condesa barón emperador emperatriz presidente presidenta alcalde alcaldesa juez jueza
        reverendo padre madre hermano hermana tío tía abuelo abuela maestro maestra ingeniero ingeniera viejo vieja joven pequeño pequeña gran
        monsieur madame mademoiselle docteur professeur capitaine colonel sergent roi reine père mère oncle tante maître
        herr frau fräulein doktor professorin kapitän könig königin prinz prinzessin vater mutter onkel tante meister
        signor signore signora signorina dottor dottore dottoressa professore professoressa capitano re regina principe principessa zio zia
        senhor senhora doutor doutora professora capitão rei rainha tio tia mestre
        господин госпожа доктор профессор капитан дядя тётя пан пані pan pani pán paní doktor kapitan
        meneer mevrouw domnul doamna herra rouva fru frøken úr κύριος κυρία bay bayan tuan nyonya ông bà
        さん 씨 先生 女士 小姐 श्री श्रीमती นาย นาง นางสาว السيد السيدة
        """);

    /// <summary>Words that say nothing alone.</summary>
    static readonly HashSet<string> Fillers = Keys("the of a an and el la los las un una de del y e le les des du et der die das den von und il lo gli i di e o os as da do dos das van");

    static HashSet<string> Keys(string words) => [.. words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(w => new SpokenName(w).Key)];

    /// <summary>The words of a character's name to look for, the likeliest first: those that are no title, then the titles; the whole
    /// name when it has no such word.</summary>
    public static IReadOnlyList<SpokenName> Of(string character)
    {
        var words = character.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(w => new SpokenName(w.Trim('.', ',', '"', '«', '»', '(', ')', '\'')))
            .Where(w => w.Key.Length > (w._anyBefore ? 0 : 1) && !Fillers.Contains(w.Key)).DistinctBy(w => w.Key).ToList();
        if (words.Count == 0) return new SpokenName(character) is { Key.Length: > 0 } whole ? [whole] : [];
        return [.. words.Where(w => !Titles.Contains(w.Key)), .. words.Where(w => Titles.Contains(w.Key))];
    }
}

/// <summary>D307: a name I wrote with one letter more, less or changed («Zorm» for «Zorn»), or that the transcripts spell another way.</summary>
internal static class NameSpelling
{
    /// <summary>The name one letter away from <paramref name="name"/> said most often, when it is said <see cref="VoiceRules.NameSaidEnough"/>
    /// times more than <paramref name="said"/>; null when there is none. A word counts as a name while it is written with a capital more
    /// often than without.</summary>
    public static SpokenName? Closest(SpokenName name, int said, IReadOnlyList<IReadOnlyList<PhraseRecord>> files)
    {
        var key = name.Key;
        if (key.Length < VoiceRules.NameLetters || !key.All(char.IsLetter)) return null;
        var words = new Dictionary<string, (int Names, int Others, string Written)>(StringComparer.Ordinal);
        foreach (var phrase in files.SelectMany(f => f))
        {
            var text = phrase.Text;
            for (var i = 0; i < text.Length; i++)
            {
                if (!char.IsLetter(text[i])) continue;
                var start = i;
                while (i < text.Length && char.IsLetter(text[i])) i++;
                if (Math.Abs(i - start - key.Length) > 1) continue;
                var written = text[start..i];
                var word = new SpokenName(written).Key;
                if (word == key || !OneApart(word, key)) continue;
                var (names, others, first) = words.GetValueOrDefault(word, (0, 0, written));
                words[word] = char.IsUpper(written[0]) ? (names + 1, others, char.IsUpper(first[0]) ? first : written) : (names, others + 1, first);
            }
        }
        var best = words.Values.Where(w => w.Names > w.Others).OrderByDescending(w => w.Names).ThenBy(w => w.Written, StringComparer.Ordinal).FirstOrDefault();
        return best.Names >= VoiceRules.NameSaidEnough * Math.Max(1, said) ? new SpokenName(best.Written) : null;
    }

    /// <summary>One letter added, taken out or changed.</summary>
    internal static bool OneApart(string a, string b)
    {
        if (a.Length > b.Length) (a, b) = (b, a);
        if (b.Length - a.Length > 1 || a == b) return false;
        var i = 0;
        while (i < a.Length && a[i] == b[i]) i++;
        return a.AsSpan(a.Length == b.Length ? Math.Min(i + 1, a.Length) : i).SequenceEqual(b.AsSpan(i + 1));
    }
}

/// <summary>D307: a phrase said near a character's name, with the phrase that says it; in how many files, and in how many moments, a voice
/// like its own comes back near the name (none when it does not come back).</summary>
internal sealed record NearNameCard(PhraseRecord Phrase, PhraseRecord Said, int Start, int Length, int Files, int Moments);

/// <summary>D307: a character I have not found yet is often near the places where the name is said: whoever is called answers. The voices
/// heard around those places are grouped, and the one that comes back there in the most moments, against how often it is heard anywhere, goes
/// first. Measured on copies of two of my projects (2026-12-24), hiding in turn each character I had confirmed: the first card was that
/// character's 7 times of 7, so three answers were enough; of the first 200 samples to assign, one had 31 of the character's, one had
/// one, and five had none.</summary>
internal static class NearName
{
    /// <summary>A phrase that says the name, and where.</summary>
    public sealed record Mention(int File, int Index, int Start, int Length);

    /// <summary>Every phrase of <paramref name="files"/> (each one's in the order they are said) that says one of the names.</summary>
    public static List<Mention> Mentions(IReadOnlyList<IReadOnlyList<PhraseRecord>> files, IReadOnlyList<SpokenName> names)
    {
        var found = new List<Mention>();
        for (var f = 0; f < files.Count; f++)
            for (var i = 0; i < files[f].Count; i++)
                foreach (var name in names)
                    if (name.In(files[f][i].Text) is { } at)
                    {
                        found.Add(new Mention(f, i, at.Start, at.Length));
                        break;
                    }
        return found;
    }

    /// <summary>The cards, the likeliest first: one of each voice in turns, each voice's from different files first and the most typical
    /// first; then the phrases nearest the name whose voice does not come back.</summary>
    /// <param name="usable">A phrase that may be the character's: long enough, with a fingerprint, and nobody's yet.</param>
    /// <param name="mine">False for a voice my answers already name as another one; asked only of the phrases compared.</param>
    public static List<NearNameCard> Cards(IReadOnlyList<IReadOnlyList<PhraseRecord>> files, IReadOnlyList<Mention> mentions, Func<PhraseRecord, bool> usable,
        Func<PhraseRecord, bool> mine, int limit)
    {
        var near = new Dictionary<string, Near>(StringComparer.Ordinal);
        Mention? last = null;
        var moment = -1;
        foreach (var mention in mentions)
        {
            var phrases = files[mention.File];
            var said = phrases[mention.Index];
            // Names said a minute apart or less are one moment: the same talk counts once.
            if (last is null || last.File != mention.File || said.StartMs - phrases[last.Index].EndMs > VoiceRules.NameMomentMs) moment++;
            last = mention;
            foreach (var step in (ReadOnlySpan<int>)[1, -1])
            {
                var taken = 0;
                for (var j = mention.Index + step; j >= 0 && j < phrases.Count && taken < VoiceRules.NameTurns; j += step)
                {
                    var phrase = phrases[j];
                    var gap = step > 0 ? phrase.StartMs - said.EndMs : said.StartMs - phrase.EndMs;
                    if (gap > VoiceRules.NameReachMs) break;
                    // Whoever says the name is not the one called by it. Another voice's phrase that says it too stays: characters say their own
                    // name often enough that without those phrases fewer cards were theirs (39 of the first 84, and 42 with them).
                    if (!usable(phrase) || phrase.Group is not null && phrase.Group == said.Group) continue;
                    taken++;
                    if (!near.TryGetValue(phrase.Id, out var known)) near[phrase.Id] = new Near(phrase, mention.File, moment, gap, said, mention.Start, mention.Length);
                    else if (gap < known.Gap) near[phrase.Id] = known with { Gap = gap, Said = said, Start = mention.Start, Length = mention.Length };
                }
            }
        }
        var heard = Even(Even([.. near.Values.OrderBy(n => n.File).ThenBy(n => n.Phrase.StartMs)], 2 * VoiceRules.NamePhrases).Where(n => mine(n.Phrase)).ToList(),
            VoiceRules.NamePhrases);
        if (heard.Count == 0) return [];
        var anywhere = Even(Even([.. files.SelectMany(f => f).Where(usable)], 2 * VoiceRules.NamePhrases).Where(mine).ToList(), VoiceRules.NamePhrases);
        var voices = Voices(heard, anywhere);
        var cards = new List<NearNameCard>();
        var turns = voices.Select(v => new Queue<Near>(FilesFirst(v.Members))).ToList();
        while (cards.Count < limit && turns.Any(t => t.Count > 0))
            for (var v = 0; v < turns.Count && cards.Count < limit; v++)
                if (turns[v].TryDequeue(out var next))
                    cards.Add(new NearNameCard(next.Phrase, next.Said, next.Start, next.Length, voices[v].Files, voices[v].Moments));
        var shown = voices.SelectMany(v => v.Members).Select(n => n.Phrase.Id).ToHashSet(StringComparer.Ordinal);
        cards.AddRange(FilesFirst([.. heard.Where(n => !shown.Contains(n.Phrase.Id)).OrderBy(n => n.Gap)]).Take(limit - cards.Count)
            .Select(n => new NearNameCard(n.Phrase, n.Said, n.Start, n.Length, 0, 0)));
        return cards;
    }

    sealed record Near(PhraseRecord Phrase, int File, int Moment, long Gap, PhraseRecord Said, int Start, int Length);

    /// <summary>The voices that come back near the name, the likeliest first, at most <see cref="VoiceRules.NameVoices"/>.</summary>
    static List<(List<Near> Members, int Files, int Moments)> Voices(List<Near> heard, List<PhraseRecord> anywhere)
    {
        var n = heard.Count;
        var alike = new List<int>[n];
        for (var i = 0; i < n; i++) alike[i] = [i];
        for (var i = 0; i < n; i++)
            for (var j = i + 1; j < n; j++)
                if (VoiceMath.DotFast(heard[i].Phrase.Vector!, heard[j].Phrase.Vector!) >= VoiceRules.SameVoice)
                {
                    alike[i].Add(j);
                    alike[j].Add(i);
                }
        // How many phrases of that voice there would be here by chance, from how often it is heard anywhere.
        var chance = new double[n];
        for (var i = 0; i < n; i++)
        {
            var like = 0;
            foreach (var phrase in anywhere)
                if (VoiceMath.DotFast(heard[i].Phrase.Vector!, phrase.Vector!) >= VoiceRules.SameVoice) like++;
            chance[i] = anywhere.Count == 0 ? 0 : like / (double)anywhere.Count * n;
        }
        var moments = heard.Select(h => h.Moment).Distinct().Count();
        var left = Enumerable.Repeat(true, n).ToArray();
        var seen = new HashSet<int>();
        var voices = new List<(List<Near>, int, int)>();
        while (voices.Count < VoiceRules.NameVoices)
        {
            var best = -1;
            var bestScore = double.NegativeInfinity;
            for (var i = 0; i < n; i++)
            {
                if (!left[i]) continue;
                seen.Clear();
                foreach (var j in alike[i]) if (left[j]) seen.Add(heard[j].Moment);
                if (seen.Count < 2) continue;
                var expected = Math.Min(chance[i], moments);
                var score = (seen.Count - expected) / Math.Sqrt(expected + 1);
                if (score <= bestScore) continue;
                best = i;
                bestScore = score;
            }
            if (best < 0) break;
            var center = VoiceMath.Normalize(VoiceMath.Mean(alike[best].Where(j => left[j]).Select(j => heard[j].Phrase.Vector!)));
            var members = Enumerable.Range(0, n).Where(i => left[i]).Select(i => (Index: i, Like: VoiceMath.Dot(heard[i].Phrase.Vector!, center)))
                .Where(x => x.Like >= VoiceRules.SameVoice || x.Index == best).OrderByDescending(x => x.Like).ToList();
            foreach (var (index, _) in members) left[index] = false;
            var list = members.Select(m => heard[m.Index]).ToList();
            voices.Add((list, list.Select(m => m.File).Distinct().Count(), list.Select(m => m.Moment).Distinct().Count()));
        }
        return voices;
    }

    /// <summary>One of each file, then the second of each, and so on, in their order.</summary>
    static IEnumerable<Near> FilesFirst(IReadOnlyList<Near> list)
    {
        var turn = new Dictionary<int, int>();
        return list.Select(n => (Near: n, Turn: turn[n.File] = turn.GetValueOrDefault(n.File) + 1)).ToList().OrderBy(x => x.Turn).Select(x => x.Near);
    }

    static List<T> Even<T>(List<T> list, int count) =>
        list.Count <= count ? list : [.. Enumerable.Range(0, count).Select(i => list[(int)((long)i * list.Count / count)])];
}
