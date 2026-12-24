using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>D307 (261 A): «Buscar donde dicen su nombre». While a character's voice is not recognized, its suggestions also bring what is
/// said near the places that say its name (<see cref="NearName"/>), from the text and fingerprints already prepared. It turns itself off
/// when the voice is recognized; what I set by hand stays.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>What was found near a character's name.</summary>
    sealed record NamedSearch(IReadOnlyList<string> Names, int Mentions, int Items, IReadOnlyList<NearNameCard> Cards);

    static bool SearchesName(Recognition r, VoiceRecord voice) => voice.NamedOn ?? !r.Recognizes(voice.Id);

    static (VoiceNamedDto Dto, IReadOnlyList<PhraseDto> Suggestions) Named(string folder, Recognition r, VoiceRecord voice)
    {
        var (byHand, own) = (voice.NamedOn is not null, voice.NamedWords is null);
        if (!SearchesName(r, voice))
            return (new VoiceNamedDto(false, byHand, voice.NamedWords ?? [.. SpokenName.Of(voice.Name).Take(1).Select(n => n.Name)], own, 0, 0), []);
        if (!r.Named.TryGetValue(voice.Id, out var search)) r.Named[voice.Id] = search = SearchName(r, voice);
        return (new VoiceNamedDto(true, byHand, search.Names, own, search.Mentions, search.Items),
            [.. search.Cards.Select(c => Phrase(folder, r, c.Phrase) with
            {
                Named = new NameSaidDto(c.Said.Id, c.Said.Text, c.Said.StartMs, c.Said.EndMs, c.Start, c.Length, c.Files, c.Moments),
            })]);
    }

    static NamedSearch SearchName(Recognition r, VoiceRecord voice)
    {
        var files = r.Files.Where(f => r.Current.Contains(f.Item)).Select(f => f.Phrases).ToList();
        IReadOnlyList<SpokenName> names;
        List<NearName.Mention> mentions;
        if (voice.NamedWords is { } mine) mentions = NearName.Mentions(files, names = [.. mine.Select(n => new SpokenName(n))]);
        else (names, mentions) = OwnName(files, voice.Name);
        // Another character's voice, or one I said «No» to, only when it is as alike as two phrases of one voice are: recognition gives a
        // voice nobody has confirmed yet to the character it resembles a little, and its phrases must still come here.
        var answers = AnswersAgainst(r, voice.Id);
        var others = r.Models.Values.Where(m => m.Id != voice.Id && r.Recognizes(m.Id)).Select(m => m.Centroid).ToList();
        var cards = NearName.Cards(files, mentions,
            p => p.DurationMs is >= (long)(VoiceRules.NameSampleMin * 1000) and <= (long)(VoiceRules.SampleMax * 1000) && MaySuggest(r, voice.Id, p),
            p => !(answers.Nearest(p.Vector!, alone: true) is (true, var named) && named != voice.Id)
                && !others.Any(center => VoiceMath.DotFast(p.Vector!, center) >= VoiceRules.SameVoice), VoiceRules.NameLimit);
        return new NamedSearch([.. names.Select(n => n.Name)], mentions.Count, mentions.Select(m => m.File).Distinct().Count(), cards);
    }

    /// <summary>The character's own name as it is said: the first of its words said often enough; hardly said, the way the transcripts write
    /// it with one letter more, less or changed; else the first word said at all. A title and an everyday word («Will», «Doctor») are said for
    /// other things, so they come after the rest.</summary>
    static (IReadOnlyList<SpokenName> Names, List<NearName.Mention> Mentions) OwnName(List<IReadOnlyList<PhraseRecord>> files, string character)
    {
        var words = SpokenName.Of(character);
        var said = new List<(SpokenName Word, List<NearName.Mention> Mentions, bool Everyday)>();
        foreach (var word in words)
        {
            var mentions = NearName.Mentions(files, [word]);
            var everyday = word.IsTitle || 2 * mentions.Count(m => char.IsLower(files[m.File][m.Index].Text[m.Start])) > mentions.Count;
            if (!everyday && mentions.Count >= VoiceRules.NameSaidEnough) return ([word], mentions);
            said.Add((word, mentions, everyday));
        }
        foreach (var (word, mentions, _) in said.Where(s => !s.Word.IsTitle && s.Mentions.Count < VoiceRules.NameSaidEnough))
            if (NameSpelling.Closest(word, mentions.Count, files) is { } closest) return ([closest], NearName.Mentions(files, [closest]));
        var first = said.OrderBy(s => s.Everyday).FirstOrDefault(s => s.Mentions.Count > 0);
        return first.Word is { } found ? ([found], first.Mentions) : ([.. words.Take(1)], []);
    }

    /// <summary>Turns the search on or off, or changes the names looked for. Asking for what it would do by itself leaves it to itself
    /// again, so it still turns off once the voice is recognized.</summary>
    public VoiceDto SetVoiceNamed(Guid projectId, Guid voiceId, VoiceNamedRequest request)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var r = RecognitionFor(projectId, folder);
            var voice = r.Voices.GetValueOrDefault(voiceId) ?? throw new ClipperException(ErrorCodes.VoiceNotFound, voiceId.ToString("D"));
            var on = request.On is { } wanted ? wanted == !r.Recognizes(voiceId) ? null : wanted : voice.NamedOn;
            var words = request.Names is { } names ? CheckSpokenNames(names) : voice.NamedWords;
            ProjectStore.SetVoiceNamed(folder, voiceId, on, words);
            VoicesChanged(projectId);
            return VoiceOf(projectId, folder, voiceId);
        }
    }

    /// <summary>The names to look for as written, each once; none, null: the character's own.</summary>
    static IReadOnlyList<string>? CheckSpokenNames(IReadOnlyList<string> names)
    {
        var spoken = names.Select(n => new SpokenName(n ?? "")).Where(n => n.Name.Length > 0).ToList();
        if (spoken.FirstOrDefault(n => n.Name.Length > VoiceNameMaxLength) is { } tooLong)
            throw new ClipperException(ErrorCodes.VoiceNameTooLong, tooLong.Name, ClipperException.Arg("max", VoiceNameMaxLength.ToString(CultureInfo.InvariantCulture)));
        spoken = [.. spoken.Where(n => n.Key.Length > 0).DistinctBy(n => n.Key)];
        if (spoken.Count > VoiceRules.NameMax) throw new ClipperException(ErrorCodes.InvalidRequest, $"{spoken.Count} names");
        return spoken.Count == 0 ? null : [.. spoken.Select(n => n.Name)];
    }
}
