using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>D322: every clip somebody speaks in is cut where its voice starts and ends, found in its sound, and not at a fixed distance from the
/// transcription's words. The clips whose edges may hold a bit of something else, or miss some of a word, are heard once more on
/// their own. The clips there already were can be cut again without extracting: the project keeps the audio and every word's time.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>A phrase to cut from its file's audio copy: <see cref="Name"/> names its files while it is made.</summary>
    sealed record PhraseToCut(string Name, ClipWordTimes Words, string Text, string Before, string After, bool Clean);

    /// <summary>The words said just before and after a stretch of a file's words.</summary>
    static (string Before, string After) Beside(IReadOnlyList<PhraseWord> words, long startMs, long endMs) => (
        string.Concat(words.Where(w => w.EndMs <= startMs).TakeLast(ClipCuts.WordsBeside).Select(w => w.Text)),
        string.Concat(words.Where(w => w.StartMs >= endMs).Take(ClipCuts.WordsBeside).Select(w => w.Text)));

    /// <summary>The times a stretch of a file's words is cut by: its own and those of the words beside it.</summary>
    static ClipWordTimes TimesOf(IReadOnlyList<PhraseWord> words, PhraseWord first, PhraseWord last) => new(first.StartMs, first.EndMs, last.EndMs,
        words.LastOrDefault(w => w.EndMs <= first.StartMs && !ReferenceEquals(w, first))?.EndMs,
        words.FirstOrDefault(w => w.StartMs >= last.EndMs && !ReferenceEquals(w, last))?.StartMs);

    /// <summary>Cuts phrases of a file, each into «<see cref="PhraseToCut.Name"/>.cut.wav» in <paramref name="work"/>, and gives where each one was
    /// cut. The edges are looked for in the cleaned sound whenever noise reduction is on (<paramref name="look"/>), also those of a clip that is not
    /// cleaned: the voice is easier to tell there.</summary>
    async Task<IReadOnlyList<ClipEdges>> CutPhrasesAsync(string flac, IReadOnlyList<PhraseToCut> phrases, bool look, bool echo, string? language, long fileEndMs,
        long maxMs, string work, Action<double> progress, CancellationToken cancellation)
    {
        var result = new ClipEdges[phrases.Count];
        var waiting = new List<(int At, long FromMs, string Used, string Heard)>();
        async Task FinishAsync(int at, long fromMs, string used, string heard)
        {
            var edges = result[at] = ClipCuts.Within(result[at], phrases[at].Words, fileEndMs, maxMs);
            await _clipAudio.TrimAsync(used, edges.StartMs - fromMs, edges.EndMs - edges.StartMs, Path.Combine(work, phrases[at].Name + ".cut.wav"), ExtractionRules.FadeMs, cancellation)
                .ConfigureAwait(false);
            TryDelete(used);
            TryDelete(heard);
        }
        for (var i = 0; i < phrases.Count; i++)
        {
            var phrase = phrases[i];
            var from = Math.Max(0, phrase.Words.FirstStartMs - ClipCuts.AroundMs);
            var raw = Path.Combine(work, phrase.Name + ".raw.wav");
            await CutPieceAsync(flac, from, phrase.Words.LastEndMs + ClipCuts.AroundMs - from, echo, raw, cancellation).ConfigureAwait(false);
            var heard = raw;
            if (phrase.Clean || look)
            {
                heard = Path.Combine(work, phrase.Name + ".clean.wav");
                await _clipAudio.DenoiseAsync(raw, heard, cancellation).ConfigureAwait(false);
            }
            var used = phrase.Clean ? heard : raw;
            if (phrase.Clean) TryDelete(raw);
            var edges = await _clipAudio.EdgesAsync(heard, phrase.Words.From(from), cancellation).ConfigureAwait(false);
            result[i] = new ClipEdges(edges.StartMs + from, edges.EndMs + from, edges.Doubtful);
            if (edges.Doubtful) waiting.Add((i, from, used, heard));
            else await FinishAsync(i, from, used, heard).ConfigureAwait(false);
            progress((i + 1) / (double)phrases.Count * 0.9);
        }
        if (waiting.Count == 0) return result;
        var heardAt = await ListenAsync(waiting.Select(w => new ClipToHear(w.Heard, result[w.At].StartMs - w.FromMs, result[w.At].EndMs - w.FromMs,
            phrases[w.At].Words.From(w.FromMs), phrases[w.At].Text, phrases[w.At].Before, phrases[w.At].After)).ToList(), language, cancellation).ConfigureAwait(false);
        foreach (var (w, edges) in waiting.Zip(heardAt))
        {
            result[w.At] = new ClipEdges(edges.StartMs + w.FromMs, edges.EndMs + w.FromMs, true);
            await FinishAsync(w.At, w.FromMs, w.Used, w.Heard).ConfigureAwait(false);
        }
        progress(1);
        return result;
    }

    /// <summary>The second listening. It betters a cut that is good already, so when it cannot be done (a card without room for one more model) the
    /// clips keep theirs and the diagnostics say so.</summary>
    async Task<IReadOnlyList<ClipEdges>> ListenAsync(IReadOnlyList<ClipToHear> clips, string? language, CancellationToken cancellation)
    {
        try
        {
            return await _clipAudio.ListenAsync(clips, language, cancellation).ConfigureAwait(false);
        }
        catch (ClipperException ex) when (!cancellation.IsCancellationRequested)
        {
            SafeLog(DiagnosticLevels.Warning, ex.Code, ex.Args, ex.ToString());
            return [.. clips.Select(c => new ClipEdges(c.StartMs, c.EndMs, true))];
        }
    }

    // ------------------------------------------------------------------ the clips there already are

    /// <summary>The stored clips a new cut can change: speech that was not rejected nor cut by hand, of one character or of all. Called inside the
    /// Engine's lock.</summary>
    static List<ClipRecord> ToRecut(string folder, Guid itemId, IReadOnlyCollection<Guid> voices)
    {
        // A cut made in the editor gives the clip a new name: whatever came from one, or from a join, keeps its edges.
        var byHand = ProjectStore.ReadEdits(folder).Where(e => e.Before.Count != 1 || e.After.Count != 1 || e.Before[0].Id != e.After[0]).SelectMany(e => e.After).ToHashSet();
        return ProjectStore.ReadItemClips(folder, itemId).Where(c => c.Kind == ClipKind.Speech && c.State != ClipState.Rejected && !byHand.Contains(c.Id)
            && (voices.Count == 0 || c.VoiceId is { } v && voices.Contains(v))).ToList();
    }

    /// <summary>Cuts a file's clips again: each keeps its name, text, category, translation and decision, and only its edges and its sound change. One
    /// changed meanwhile, or whose words are no longer the file's, stays as it was.</summary>
    async Task RecutAsync(ExtractJob job, SourceRecord source, SourceItemRecord item, string identity, PreparationRecord preparation, ReextractScope scope, string flac, string work,
        CancellationToken cancellation)
    {
        List<ClipRecord> clips;
        List<PhraseWord> fileWords;
        IReadOnlyDictionary<string, IReadOnlyList<PhraseWord>> words;
        bool look;
        long maxMs;
        lock (_sync)
        {
            var folder = ProjectFolder(job.ProjectId);
            clips = ToRecut(folder, item.Id, scope.Recut!);
            words = ProjectStore.ReadPhraseWords(folder, item.Id).ToDictionary(p => p.Key, p => p.Value);
            fileWords = words.Values.SelectMany(w => w).OrderBy(w => w.StartMs).ToList();
            look = NoiseReductionFor(folder);
            maxMs = ReadProcessing().ClipMaxSeconds * 1000L;
        }
        ExtractProgress(job, ExtractionStage.Cleaning, 0);
        var echo = EchoNow();
        var due = new List<(ClipRecord Clip, PhraseToCut Phrase)>();
        foreach (var clip in clips)
        {
            var own = clip.PhraseIds.SelectMany(id => words.TryGetValue(id, out var w) ? w : []).OrderBy(w => w.StartMs).ToList();
            if (ClipCuts.Find(own, clip.Text, clip.StartMs, clip.EndMs) is not { } span) continue;
            var (first, last) = (own[span.First], own[span.Last]);
            var (before, after) = Beside(fileWords, first.StartMs, last.EndMs);
            due.Add((clip, new PhraseToCut(clip.Id, TimesOf(fileWords, first, last), clip.Text, before, after, clip.Cleaned)));
        }
        var cut = await CutPhrasesAsync(flac, due.Select(d => d.Phrase).ToList(), look, echo, preparation.Language, item.DurationMs ?? 0, maxMs, work,
            done => ExtractProgress(job, ExtractionStage.Cleaning, done), cancellation).ConfigureAwait(false);
        ExtractProgress(job, ExtractionStage.Publishing, 0);
        var changed = due.Zip(cut).Select(x => (Was: x.First.Clip, Now: x.First.Clip with
        {
            StartMs = x.Second.StartMs, EndMs = x.Second.EndMs, Sha256 = Sha256Of(Path.Combine(work, x.First.Clip.Id + ".cut.wav")),
        })).Where(c => c.Was.Sha256 != c.Now.Sha256).ToList();
        IReadOnlyList<ClipRecord> stored;
        lock (_sync)
        {
            var folder = ProjectFolder(job.ProjectId);
            var data = ProjectStore.ReadSources(folder);
            var currentSource = data.Sources.FirstOrDefault(s => s.Id == job.SourceId);
            var currentItem = data.Items.FirstOrDefault(i => i.Id == job.ItemId);
            if (currentSource is null || currentItem is null || ExtractionIdentity(currentSource, currentItem) != identity) throw new OperationCanceledException();
            if (ReadRun(folder) == ExtractionRun.Stopped || PreparedAgain(folder, preparation)) throw new OperationCanceledException();
            // Something else was asked for this file meanwhile: it starts again with it.
            var scopes = ReadReextractScopes(folder);
            if (!scopes.TryGetValue(item.Id, out var now) || now.Identity != identity || now.Recut is null || !now.Recut.SequenceEqual(scope.Recut!)) throw new OperationCanceledException();
            var edits = ProjectStore.ReadEdits(folder);
            var history = Path.Combine(folder, ClipsFolder, HistoryFolder);
            // A character asked for as well keeps the file in the queue, now for that character alone.
            var all = ProjectStore.ReadItemClips(folder, item.Id);
            var extraction = now.Voices.Count > 0 ? null : new ExtractionRecord(item.Id, identity, ExtractionStage.Done, null,
                all.Count(c => c.State == ClipState.Published), all.Count(c => c.State == ClipState.Pending), _time.GetUtcNow());
            stored = ProjectStore.SaveRecut(folder, extraction, changed, clip =>
            {
                var master = MasterPath(folder, clip);
                // «Deshacer» brings back the clip as it was before its decision, so its sound of then is kept too.
                foreach (var edit in edits.Where(e => e.After.Contains(clip.Id) && e.Before.Any(b => b.Id == clip.Id)))
                {
                    var kept = Path.Combine(history, edit.Id.ToString(CultureInfo.InvariantCulture), Path.GetFileName(master));
                    if (File.Exists(kept) || !File.Exists(master)) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(kept)!);
                    File.Copy(master, kept);
                }
                File.Copy(Path.Combine(work, clip.Id + ".cut.wav"), master, overwrite: true);
            });
            if (now.Voices.Count > 0) scopes[item.Id] = now with { Recut = null };
            else scopes.Remove(item.Id);
            WriteReextractScopes(folder, scopes);
        }
        lock (_extractSync)
        {
            _extractAttempts.Remove(job.ItemId);
            _extractRetryAfter.Remove(job.ItemId);
        }
        SafeLog(DiagnosticLevels.Info, EventCodes.ClipsRecut, new Dictionary<string, string>
        {
            ["name"] = item.Name, ["clips"] = clips.Count.ToString(CultureInfo.InvariantCulture), ["changed"] = stored.Count.ToString(CultureInfo.InvariantCulture),
        });
        RaiseClips(job.ProjectId, ClipSelection.OfItem(job.ItemId));
        ExtractProgress(job, ExtractionStage.Publishing, 1);
    }

    /// <summary>«Solo volver a cortar» (D322): no language model is needed, so none is loaded.</summary>
    ClipLibraryDto RecutLibrary(Guid projectId, Guid? voice)
    {
        bool restart;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            // As «Extraer»: the project's paused work goes on, or its files would wait for it.
            ClearWorkPause(folder);
            restart = ScopeRecut(projectId, folder, voice);
            ProjectStore.WriteSetting(folder, WorkedKey, "0");
        }
        if (restart) CancelExtraction();
        RaiseExtraction(projectId);
        KickPaused(projectId);
        KickExtraction();
        return GetClips(projectId);
    }

    /// <summary>What «Solo volver a cortar» asks: every extracted file waits in the queue to have its clips, or one character's, cut again. Returns whether
    /// the running file is one of them. Called inside the Engine's lock.</summary>
    bool ScopeRecut(Guid projectId, string folder, Guid? voice)
    {
        var data = ProjectStore.ReadSources(folder);
        var extractions = ProjectStore.ReadExtractions(folder).ToDictionary(e => e.ItemId);
        var scopes = ReadReextractScopes(folder);
        var queued = new List<Guid>();
        foreach (var source in data.Sources)
        foreach (var item in Visible(data, source.Id))
        {
            if (item.State != SourceItemState.Ready || item.AudioFile is null) continue;
            var identity = ExtractionIdentity(source, item);
            var waiting = scopes.TryGetValue(item.Id, out var scope) && scope.Identity == identity ? scope : null;
            // A file that is not extracted, or is to be extracted again whole, gets the new cut then.
            if (waiting is null && !(extractions.TryGetValue(item.Id, out var e) && e.Identity == identity && e.Stage == ExtractionStage.Done)) continue;
            List<Guid> voices = voice is not { } one || waiting?.Recut is { Count: 0 } ? [] : [.. (waiting?.Recut ?? []).Append(one).Distinct()];
            scopes[item.Id] = new ReextractScope(identity, waiting?.Voices ?? [], voices);
            ProjectStore.ClearExtraction(folder, item.Id);
            lock (_extractSync)
            {
                _extractAttempts.Remove(item.Id);
                _extractRetryAfter.Remove(item.Id);
            }
            queued.Add(item.Id);
        }
        WriteReextractScopes(folder, scopes);
        ProjectStore.WriteSetting(folder, ExtractionKey, ExtractionStarted);
        Log(DiagnosticLevels.Info, EventCodes.LibraryRecut, new Dictionary<string, string>
        {
            ["project"] = projectId.ToString("D"), ["voice"] = voice?.ToString("D") ?? "", ["files"] = queued.Count.ToString(CultureInfo.InvariantCulture),
        });
        lock (_extractSync) return _extractProject == projectId && _extractItem is { } running && queued.Contains(running);
    }
}
