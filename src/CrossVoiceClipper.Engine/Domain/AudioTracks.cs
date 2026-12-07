using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>S9 (D129, D131): which audio track a file is copied from, and what the «Añadir fuente» dialog shows before it is
/// added.</summary>
internal static class AudioTracks
{
    /// <summary>The track a file is copied from. Without a choice (a source added before S9, or a file of one track) the
    /// first track, as until S9. With a language, the file's track in that language (the chosen number first, then the main
    /// one); a file without it uses its main track and says so. With a number only, that track, or the main one when the
    /// file has fewer.</summary>
    public static AudioTrackUsedDto Resolve(IReadOnlyList<AudioTrackDto> tracks, SourceTrackChoice? choice)
    {
        if (tracks.Count == 0) return new AudioTrackUsedDto(0, 0, null, null, false, null);
        var main = tracks.FirstOrDefault(t => t.Main) ?? tracks[0];
        if (choice is null) return Used(tracks[0], tracks.Count, false, null);
        if (choice.Language is { } language)
        {
            var match = tracks.Where(t => t.Language == language)
                .OrderByDescending(t => t.Index == choice.Index).ThenByDescending(t => t.Main).ThenBy(t => t.Index).FirstOrDefault();
            return match is not null ? Used(match, tracks.Count, false, null) : Used(main, tracks.Count, true, language);
        }
        return choice.Index >= 0 && choice.Index < tracks.Count
            ? Used(tracks[choice.Index], tracks.Count, false, null)
            : Used(main, tracks.Count, true, null) with { WantedIndex = choice.Index };
    }

    static AudioTrackUsedDto Used(AudioTrackDto track, int count, bool fallback, string? wanted) =>
        new(track.Index, count, track.Language, track.Title, fallback, wanted);

    /// <summary>What to ask about the files of <paramref name="probed"/> (91 A, sheet 92): nothing when none brings several
    /// tracks; their tracks when every one that does brings the same (same number of tracks, same languages in the same order);
    /// otherwise each language with how many of those files bring it, most common first.</summary>
    public static TrackProbeDto Summarize(IReadOnlyList<(string Path, IReadOnlyList<AudioTrackDto> Tracks)> probed)
    {
        var several = probed.Where(p => p.Tracks.Count > 1).ToList();
        if (several.Count == 0) return new TrackProbeDto(probed.Count, 0, [], [], null);
        var first = several[0];
        static string Signature(IReadOnlyList<AudioTrackDto> tracks) => string.Join("|", tracks.Select(t => t.Language ?? "?"));
        var same = several.All(p => Signature(p.Tracks) == Signature(first.Tracks));
        if (same) return new TrackProbeDto(probed.Count, several.Count, first.Tracks, [], first.Path);
        var languages = several.SelectMany(p => p.Tracks.Select(t => t.Language).Where(l => l is not null).Distinct())
            .GroupBy(l => l!).Select(g => new TrackLanguageDto(g.Key, g.Count(), first.Tracks.FirstOrDefault(t => t.Language == g.Key)?.Index))
            .OrderByDescending(l => l.Files).ThenBy(l => l.Language, StringComparer.Ordinal).ToList();
        // Files that name no languages at all are chosen by number, as one list.
        return languages.Count == 0
            ? new TrackProbeDto(probed.Count, several.Count, first.Tracks, [], first.Path)
            : new TrackProbeDto(probed.Count, several.Count, [], languages, first.Path);
    }
}
