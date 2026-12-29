using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>D312, the second pass (<see cref="SecondPass"/>). A file prepared from now on has it; one prepared before is as good as it
/// was, and gets it when it is extracted again. Then only what is new is worked out: its phrases, their fingerprints, my answers and the
/// special sounds stay as they are. The project's settings keep which preparations have it and which files wait for it, so the
/// project's database does not change and an earlier Clipper still opens it.</summary>
public sealed partial class ClipperEngine
{
    const string SecondPassKey = "second_pass";

    /// <summary>The files whose stored preparation has the second pass, by when it was made (a file prepared again by a Clipper without
    /// it has another time), and the ones that wait for it.</summary>
    sealed record SecondPassState(Dictionary<Guid, string> Done, HashSet<Guid> Asked)
    {
        public bool Has(PreparationRecord preparation) => Done.TryGetValue(preparation.ItemId, out var utc) && utc == Stamp(preparation);
        public static string Stamp(PreparationRecord preparation) => preparation.PreparedUtc.ToString("O", CultureInfo.InvariantCulture);
    }

    static SecondPassState ReadSecondPass(string folder)
    {
        try
        {
            if (ProjectStore.ReadSetting(folder, SecondPassKey) is { } text && JsonSerializer.Deserialize<SecondPassState>(text) is { Done: not null, Asked: not null } state)
                return state;
        }
        catch (JsonException) { }
        return new SecondPassState([], []);
    }

    static void WriteSecondPass(string folder, SecondPassState state) =>
        ProjectStore.WriteSetting(folder, SecondPassKey, state.Done.Count + state.Asked.Count == 0 ? null : JsonSerializer.Serialize(state));

    /// <summary>The file's stored preparation has the second pass now. Called inside the Engine's lock.</summary>
    static void SecondPassDone(string folder, PreparationRecord preparation)
    {
        var state = ReadSecondPass(folder);
        state.Done[preparation.ItemId] = SecondPassState.Stamp(preparation);
        state.Asked.Remove(preparation.ItemId);
        WriteSecondPass(folder, state);
    }

    /// <summary>The files that wait for their second pass now: with the extraction cancelled, none, until «Extraer».</summary>
    HashSet<Guid> SecondPassWaiting(string folder) => ReadRun(folder) == ExtractionRun.Stopped ? [] : ReadSecondPass(folder).Asked;

    /// <summary>«Cancelar» stops the second pass at work, not the preparation of a new file.</summary>
    void CancelSecondPass(Guid projectId)
    {
        CancellationTokenSource? stop = null;
        lock (_prepareSync) if (_prepareSecondPass && _prepareProject == projectId) stop = _prepareJob;
        try { stop?.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    /// <summary>The second pass of a file prepared before failed twice: the file goes on as it was. Called inside the Engine's lock.</summary>
    static void SecondPassGivenUp(string folder, Guid itemId)
    {
        var state = ReadSecondPass(folder);
        if (state.Asked.Remove(itemId)) WriteSecondPass(folder, state);
    }

    /// <summary>The files given are to be extracted again: the ones prepared without the second pass get it first. Called inside the
    /// Engine's lock; the caller wakes the preparation.</summary>
    void AskSecondPass(string folder, Func<Guid, bool> wanted)
    {
        var data = ProjectStore.ReadSources(folder);
        var preparations = ProjectStore.ReadPreparations(folder).ToDictionary(p => p.ItemId);
        var state = ReadSecondPass(folder);
        var asked = 0;
        foreach (var source in data.Sources)
        foreach (var item in Visible(data, source.Id))
        {
            if (!wanted(item.Id) || item.State != SourceItemState.Ready || item.AudioFile is null) continue;
            if (!preparations.TryGetValue(item.Id, out var preparation) || preparation.State != PreparationState.Prepared || !IsCurrent(source, item, preparation)) continue;
            if (!state.Has(preparation) && state.Asked.Add(item.Id)) asked++;
        }
        if (asked > 0) WriteSecondPass(folder, state);
    }

    /// <summary>Whether a file's extraction started on what it no longer is: its second pass was asked for, or ended, meanwhile.
    /// Called inside the Engine's lock.</summary>
    static bool PreparedAgain(string folder, PreparationRecord preparation) => ReadSecondPass(folder).Asked.Contains(preparation.ItemId)
        || ProjectStore.ReadPreparations(folder).FirstOrDefault(p => p.ItemId == preparation.ItemId)?.PreparedUtc != preparation.PreparedUtc;

    /// <summary>What a stored preparation already has, for its second pass, in seconds from the start of the prepared audio.</summary>
    sealed record StoredPreparation(string? Language, IReadOnlyList<PreparedPhrase> Phrases, SoundWindowsRecord? Sounds);

    static StoredPreparation ReadStoredPreparation(string folder, PreparationRecord preparation, double offset)
    {
        var words = ProjectStore.ReadPhraseWords(folder, preparation.ItemId);
        var phrases = ProjectStore.ReadPhrases(folder, [preparation.ItemId]).GetValueOrDefault(preparation.ItemId) ?? [];
        return new StoredPreparation(preparation.Language, phrases.Select(p => new PreparedPhrase(
            new SplitPhrase(p.StartMs / 1000.0 - offset, p.EndMs / 1000.0 - offset, p.Text, p.Quality,
                (words.TryGetValue(p.Id, out var list) ? list : []).Select(w => new TranscriptWord(w.StartMs / 1000.0 - offset, w.EndMs / 1000.0 - offset, w.Text, w.Probability)).ToList()),
            p.Vector, p.Unstable, p.Style)).ToList(), ProjectStore.ReadSoundWindows(folder, preparation.ItemId));
    }
}

/// <summary>A phrase with what the models say of its voice.</summary>
internal sealed record PreparedPhrase(SplitPhrase Phrase, float[]? Vector, bool Unstable, float[]? Style = null);
