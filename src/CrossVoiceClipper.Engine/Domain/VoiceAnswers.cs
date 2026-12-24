using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>D278: what my answers already say about a phrase I have not answered, from the answers nearest it by fingerprint: the
/// nearest one, when at least <see cref="VoiceRules.NearAnswer"/> alike, names the voice; otherwise, when the nearest is at least
/// <see cref="VoiceRules.AgreeSimilarity"/> alike, <see cref="VoiceRules.AgreeAnswers"/> of the <see cref="VoiceRules.NearestCount"/>
/// nearest that name the same one. A voice is a character (a reference or «con ruido») or a «No». Measured on copies of two real
/// projects (2026-12-22), each answer against the answers given before it: the rule named 71 % and 86 % of the answers, 90.4 % and
/// 91.6 % of them right, where recognition's own doubt about a character was right 31–64 % of the time; of the answers that named a
/// voice new to me then, it took 5 of 63 and 4 of 107 for a character I already had.</summary>
internal sealed class NearestAnswers
{
    readonly float[][] _vectors;
    readonly Guid?[] _voices;

    /// <param name="answers">The answers to compare with; «Varias voces» and answers without a fingerprint are left out.</param>
    public NearestAnswers(IEnumerable<LabelRecord> answers)
    {
        var usable = answers.Where(a => a.Vector is not null && a.Kind is PhraseLabelKind.Voice or PhraseLabelKind.Noisy or PhraseLabelKind.Other).ToList();
        _vectors = [.. usable.Select(a => a.Vector!)];
        _voices = [.. usable.Select(a => a.Kind == PhraseLabelKind.Other ? null : a.VoiceId)];
    }

    public int Count => _vectors.Length;

    /// <summary>The voice my answers name for <paramref name="vector"/>: its character, or null for a «No» (<c>Found</c> tells the two
    /// «nothing» apart).</summary>
    /// <param name="alone">D307: only the nearest answer counts, not several farther ones that agree.</param>
    public (bool Found, Guid? Voice) Nearest(float[] vector, bool alone = false)
    {
        const int Kept = VoiceRules.NearestCount;
        Span<double> top = stackalloc double[Kept];
        Span<int> at = stackalloc int[Kept];
        top.Fill(double.NegativeInfinity);
        at.Fill(-1);
        for (var i = 0; i < _vectors.Length; i++)
        {
            var value = VoiceMath.DotFast(vector, _vectors[i]);
            if (value <= top[Kept - 1]) continue;
            var place = Kept - 1;
            while (place > 0 && value > top[place - 1])
            {
                top[place] = top[place - 1];
                at[place] = at[place - 1];
                place--;
            }
            top[place] = value;
            at[place] = i;
        }
        if (at[0] < 0) return (false, null);
        if (top[0] >= VoiceRules.NearAnswer - 1e-9) return (true, _voices[at[0]]);
        if (alone || top[0] < VoiceRules.AgreeSimilarity - 1e-9) return (false, null);
        for (var a = 0; a < Kept && at[a] >= 0; a++)
        {
            var agree = 0;
            for (var b = 0; b < Kept && at[b] >= 0; b++)
                if (_voices[at[b]] == _voices[at[a]]) agree++;
            if (agree >= VoiceRules.AgreeAnswers) return (true, _voices[at[a]]);
        }
        return (false, null);
    }
}

/// <summary>D278: an order in which no two items in a row are the same voice, when another item can come between them: an item that
/// sounds like the one before waits, and goes out as soon as it no longer follows its own voice. Items keep their order otherwise, and
/// the order depends only on the items before, so a longer read begins as a shorter one did.</summary>
internal static class VoiceSpread
{
    /// <summary>At most this many items wait at once; beyond them the oldest goes out even after its own voice.</summary>
    const int Waiting = 8;

    public static IEnumerable<T> Spread<T>(IEnumerable<T> items, Func<T, T, bool> sameVoice) where T : class
    {
        var waiting = new List<T>();
        T? last = null;
        foreach (var item in items)
        {
            // A waiting item goes first once it no longer follows its own voice.
            for (var released = true; released && waiting.Count > 0;)
            {
                released = false;
                var index = last is null ? 0 : waiting.FindIndex(w => !sameVoice(last, w));
                if (index < 0) continue;
                last = waiting[index];
                waiting.RemoveAt(index);
                released = true;
                yield return last;
            }
            if (last is not null && sameVoice(last, item))
            {
                waiting.Add(item);
                if (waiting.Count <= Waiting) continue;
                last = waiting[0];
                waiting.RemoveAt(0);
                yield return last;
                continue;
            }
            last = item;
            yield return item;
        }
        while (waiting.Count > 0)
        {
            var index = last is null ? 0 : waiting.FindIndex(w => !sameVoice(last, w));
            if (index < 0) index = 0;
            last = waiting[index];
            waiting.RemoveAt(index);
            yield return last;
        }
    }
}

/// <summary>D278: the voices I keep saying «No» to. Every «No» (in «Muestras por asignar» or on a character's suggestions) with a
/// fingerprint is grouped by average linkage while the group's fingerprints are <see cref="VoiceRules.NewVoiceSimilarity"/> alike on
/// average; a group with <see cref="VoiceRules.NewVoiceAnswers"/> «No» not set aside, from <see cref="VoiceRules.NewVoiceItems"/> files,
/// may be a character I am missing (one actor's other voice, a character I did not create). On copies of my projects (2026-12-22) such
/// groups were Lisa, the film's trailer voice and the news reader in «The simpsons», and Nixon's head, Leela and the Professor in
/// «Futurama».</summary>
internal static class NewVoiceGroups
{
    /// <summary>Every group of «No» answers with at least <see cref="VoiceRules.NewVoiceAnswers"/> of them in
    /// <see cref="VoiceRules.NewVoiceItems"/> files, each with its answers, the most typical first (nearest the group's centre); worked out
    /// once per recognition, before what was set aside is taken out.</summary>
    public static List<List<LabelRecord>> Group(IEnumerable<LabelRecord> labels)
    {
        var rejections = labels.Where(l => l.Kind == PhraseLabelKind.Other && l.Vector is not null).OrderBy(l => l.LabeledUtc).ToList();
        if (rejections.Count < VoiceRules.NewVoiceAnswers) return [];
        var groups = VoiceGrouping.Group(rejections.Select(l => l.Vector!).ToList(), 1 - VoiceRules.NewVoiceSimilarity);
        var result = new List<List<LabelRecord>>();
        foreach (var members in rejections.Select((label, i) => (label, group: groups[i])).GroupBy(x => x.group).Select(g => g.Select(x => x.label).ToList()))
        {
            if (members.Count < VoiceRules.NewVoiceAnswers || members.Select(m => m.ItemId).Distinct().Count() < VoiceRules.NewVoiceItems) continue;
            var center = VoiceMath.Normalize(VoiceMath.Mean(members.Select(m => m.Vector!)));
            result.Add([.. members.OrderByDescending(m => VoiceMath.Dot(m.Vector!, center)).ThenBy(m => m.PhraseId, StringComparer.Ordinal)]);
        }
        return [.. result.OrderByDescending(g => g.Count).ThenBy(g => g.Min(m => m.LabeledUtc))];
    }

    /// <summary>The groups offered: those with at least <see cref="VoiceRules.NewVoiceAnswers"/> «No» not set aside.</summary>
    public static List<List<LabelRecord>> Offered(IEnumerable<List<LabelRecord>> groups, IReadOnlySet<string> setAside) =>
        [.. groups.Where(g => g.Count(m => !setAside.Contains(m.PhraseId)) >= VoiceRules.NewVoiceAnswers)];

    /// <summary>The groups offered, from the answers.</summary>
    public static List<List<LabelRecord>> Find(IEnumerable<LabelRecord> labels, IReadOnlySet<string> setAside) => Offered(Group(labels), setAside);
}
