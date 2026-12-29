using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

public sealed class VoicesOptions
{
    /// <summary>Where preparation stages its audio; by default «work\prepare» under the application
    /// data. It is emptied at every start (retention).</summary>
    public string? WorkFolder { get; init; }
    /// <summary>How long a file waits before it is prepared again after its first failure.</summary>
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(2);
    internal IVoicePreparer? Preparer { get; init; }
    /// <summary>S5: the special-sound step. By default the inference process's when the preparer is the real one;
    /// with a fake preparer and none given, no windows are stored (tests).</summary>
    internal ISoundDetector? SoundDetector { get; init; }
    /// <summary>D234: the phrases' style worked out in the background. By default when the preparer is the real one; tests
    /// with a fake preparer turn it on when they need it.</summary>
    internal bool? StyleBackfill { get; init; }
}

/// <summary>Slice S4, preparation (D87 points 1, 2, 11): every ready file of the open project is
/// transcribed with word times, split into phrases, given a voice fingerprint per phrase, grouped by
/// voice and its varied samples chosen, one file at a time. A preparation records what it depended on
/// (the audio, the range, the language, the models), so moving the library never prepares a file again
/// and changing its range or language does. When the inference process fails, the file is prepared once
/// more; a second failure leaves it failed until «Reintentar».</summary>
public sealed partial class ClipperEngine
{
    IVoicePreparer _preparer = null!;
    ISoundDetector? _soundDetector;
    InferenceHost _inference = null!;
    string _prepareFolder = null!;
    TimeSpan _prepareRetry;

    /// <summary>Guards the preparation state below; taken inside the Engine's lock, never around it.</summary>
    readonly object _prepareSync = new();
    bool _preparing;
    bool _prepareAgain;
    CancellationTokenSource? _prepareJob;
    /// <summary>The running job's project: a copy's files and sources have the ids of its original's (M5).</summary>
    Guid? _prepareProject;
    Guid? _prepareItem;
    Guid? _prepareSource;
    PreparationState _prepareStage;
    int _preparePercent;
    long _lastPrepareProgress;
    /// <summary>Failed attempts per file, for the identity they were made for: an attempt under another
    /// identity (a new range or language) starts the count again (review 14).</summary>
    readonly Dictionary<Guid, (string Identity, int Count)> _prepareAttempts = [];
    string? _prepareIdentity;
    bool _prepareSecondPass;
    /// <summary>The file prepared again after the audio engine failed during its first attempt, for the
    /// Voices tab's notice (sheet case 3), until that file is done.</summary>
    (Guid Project, Guid Item, string Name)? _prepareRestarted;
    readonly Dictionary<Guid, long> _prepareRetryAfter = [];

    void InitializeVoices(EngineOptions options)
    {
        var voices = options.Voices;
        _preparer = voices.Preparer ?? new InferenceVoicePreparer(AudioEngineReady, _inference);
        _soundDetector = voices.SoundDetector ?? (voices.Preparer is null ? new InferenceSoundDetector(_inference) : null);
        _prepareFolder = voices.WorkFolder ?? Path.Combine(options.DataDirectory, "work", "prepare");
        _prepareRetry = voices.RetryDelay;
        _styleEnabled = voices.StyleBackfill ?? voices.Preparer is null;
        try { if (Directory.Exists(_prepareFolder)) Directory.Delete(_prepareFolder, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        Directory.CreateDirectory(_prepareFolder);
    }

    /// <summary>The models a preparation depends on: the transcription, voice and sound models of this Clipper (S5).</summary>
    string PreparationModels() =>
        string.Concat(_catalog.Packages.Where(p => p.Id is "audio.transcription" or "audio.voices" or "audio.sounds").Select(p => p.Fingerprint));

    /// <summary>The language a file is transcribed in: chosen by hand, or detected.</summary>
    static string? PreparationLanguage(SourceRecord source, SourceItemRecord item) =>
        item.ManualLanguage ?? source.ManualLanguage ?? item.DetectedLanguage;

    /// <summary>A range applies to a single file or a link (S3), never to a folder's files.</summary>
    static (long? Start, long? End) PreparationRange(SourceRecord source) =>
        source.Kind != SourceKind.Folder && source.RangeStartMs is { } start && source.RangeEndMs is { } end ? (start, end) : (null, null);

    string PreparationIdentity(SourceRecord source, SourceItemRecord item)
    {
        var (start, end) = PreparationRange(source);
        return VoiceRules.PreparationIdentity(item.AudioSha256 ?? "", start, end, PreparationLanguage(source, item), PreparationModels());
    }

    /// <summary>A file whose stored preparation matches what it depends on now.</summary>
    bool IsCurrent(SourceRecord source, SourceItemRecord item, PreparationRecord? preparation) =>
        preparation is not null && preparation.Identity == PreparationIdentity(source, item);

    /// <summary>Where a file is in its preparation, for the Sources tab (53 A). One prepared that waits for its second pass
    /// (<paramref name="asked"/>, D312) is in the queue again.</summary>
    (PreparationState State, int? Percent, string? Error) PreparationOf(Guid projectId, SourceRecord source, SourceItemRecord item, PreparationRecord? preparation, bool modelsReady,
        bool asked = false)
    {
        if (item.State != SourceItemState.Ready || item.AudioFile is null) return (PreparationState.NotReady, null, null);
        lock (_prepareSync)
            if (_prepareProject == projectId && _prepareItem == item.Id) return (_prepareStage, _preparePercent, null);
        if (IsCurrent(source, item, preparation) && !(asked && modelsReady && preparation!.State == PreparationState.Prepared))
            return preparation!.State == PreparationState.Failed ? (PreparationState.Failed, null, preparation.ErrorCode) : (PreparationState.Prepared, null, null);
        if (!modelsReady) return (PreparationState.WaitingForModels, null, null);
        return (PreparationState.Queued, null, null);
    }

    // ------------------------------------------------------------------ the worker

    /// <summary>D312: <c>SecondPassOnly</c>, a file already prepared that only lacks the second pass.</summary>
    sealed record PrepareJob(Guid ProjectId, Guid SourceId, Guid ItemId, bool SecondPassOnly = false);

    void KickPreparation()
    {
        if (_preparer is null || _media is null) return;
        lock (_prepareSync)
        {
            if (_preparing)
            {
                _prepareAgain = true;
                return;
            }
            _preparing = true;
            _prepareAgain = false;
        }
        _ = Task.Run(PrepareLoopAsync);
    }

    void KickPreparationLater(TimeSpan delay) => _ = Task.Delay(delay).ContinueWith(_ => KickPreparation(), TaskScheduler.Default);

    /// <summary>One file at a time, until nothing is left. Nothing inside it can leave it stopped: any
    /// failure ends this run, and another is scheduled.</summary>
    async Task PrepareLoopAsync()
    {
        try
        {
            while (true)
            {
                PrepareJob? job;
                try { job = NextPreparation(); }
                catch (Exception ex)
                {
                    SafeLog(DiagnosticLevels.Error, ex is ClipperException typed ? typed.Code : ErrorCodes.Unexpected, null, ex.ToString());
                    lock (_prepareSync) _preparing = false;
                    KickPreparationLater(_diskRetry);
                    return;
                }
                if (job is null)
                {
                    lock (_prepareSync)
                    {
                        if (_prepareAgain)
                        {
                            _prepareAgain = false;
                            continue;
                        }
                        _preparing = false;
                        return;
                    }
                }
                await PrepareAsync(job).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            lock (_prepareSync) _preparing = false;
            KickPreparationLater(_diskRetry);
            SafeLog(DiagnosticLevels.Error, ErrorCodes.Unexpected, null, ex.ToString());
        }
    }

    PrepareJob? NextPreparation()
    {
        Guid? project;
        lock (_acquisitionSync) project = _openProject;
        if (project is not { } projectId || !_preparer.Ready || !_media.Ready) return null;
        long? soonest = null;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            // M2 (178 B): nothing is prepared while the project's work is paused.
            if (WorkPaused(folder)) return null;
            var data = ProjectStore.ReadSources(folder);
            var preparations = ProjectStore.ReadPreparations(folder).ToDictionary(p => p.ItemId);
            var asked = SecondPassWaiting(folder);
            var now = Environment.TickCount64;
            foreach (var source in data.Sources)
            foreach (var item in Visible(data, source.Id))
            {
                if (item.State != SourceItemState.Ready || item.AudioFile is null) continue;
                preparations.TryGetValue(item.Id, out var preparation);
                var second = IsCurrent(source, item, preparation);
                if (second && (preparation!.State != PreparationState.Prepared || !asked.Contains(item.Id))) continue;
                long until;
                lock (_prepareSync) until = _prepareRetryAfter.GetValueOrDefault(item.Id);
                if (until > now)
                {
                    soonest = Math.Min(soonest ?? long.MaxValue, until - now);
                    continue;
                }
                return new PrepareJob(projectId, source.Id, item.Id, second);
            }
        }
        // A file waiting for its retry is looked at again when its wait ends, whatever woke this run.
        if (soonest is { } wait) KickPreparationLater(TimeSpan.FromMilliseconds(wait + 20));
        return null;
    }

    async Task PrepareAsync(PrepareJob job)
    {
        using var stop = new CancellationTokenSource();
        lock (_prepareSync)
        {
            // Only the open project is prepared (D40). The check and the job's registration happen together,
            // so a switch either drops the job here or finds it to cancel (review 18).
            lock (_acquisitionSync) if (_openProject != job.ProjectId) return;
            _prepareJob = stop;
            _prepareProject = job.ProjectId;
            _prepareItem = job.ItemId;
            _prepareSource = job.SourceId;
            _prepareSecondPass = job.SecondPassOnly;
            _prepareStage = PreparationState.Transcribing;
            _preparePercent = 0;
        }
        RaiseSources(job.ProjectId);
        var work = Path.Combine(_prepareFolder, job.ItemId.ToString("N"));
        string? identity = null;
        string? itemName = null;
        StoredPreparation? stored = null;
        try
        {
            if (Directory.Exists(work)) Directory.Delete(work, recursive: true);
            Directory.CreateDirectory(work);
            SourceRecord source;
            SourceItemRecord item;
            var flac = Path.Combine(work, "audio.flac");
            lock (_sync)
            {
                var folder = ProjectFolder(job.ProjectId);
                var data = ProjectStore.ReadSources(folder);
                source = data.Sources.FirstOrDefault(s => s.Id == job.SourceId) ?? throw new OperationCanceledException();
                item = data.Items.FirstOrDefault(i => i.Id == job.ItemId) ?? throw new OperationCanceledException();
                if (item.AudioFile is null) throw new OperationCanceledException();
                identity = PreparationIdentity(source, item);
                itemName = item.Name;
                lock (_prepareSync) _prepareIdentity = identity;
                if (job.SecondPassOnly)
                {
                    var before = ProjectStore.ReadPreparations(folder).FirstOrDefault(p => p.ItemId == item.Id);
                    if (before is not { State: PreparationState.Prepared } || !IsCurrent(source, item, before)) throw new OperationCanceledException();
                    stored = ReadStoredPreparation(folder, before, (PreparationRange(source).Start ?? 0) / 1000.0);
                }
                // A copy, so the project's file is never held open while the models run, and a rename
                // of the project finds nothing open. It is made inside the Engine's lock, as S3's language
                // detection does, so a rename never meets the file half read (review 5: a long VOD's copy
                // holds the other calls for a few seconds; accepted).
                File.Copy(AudioPath(folder, item.AudioFile), flac, overwrite: true);
            }
            var (rangeStart, rangeEnd) = PreparationRange(source);
            var offset = (rangeStart ?? 0) / 1000.0;
            var seconds = ((rangeEnd ?? item.DurationMs ?? 0) - (rangeStart ?? 0)) / 1000.0;
            var wav = Path.Combine(work, "speech.wav");
            try { await _media.ExtractPieceAsync(flac, offset, Math.Max(seconds, 0.1), wav, stop.Token).ConfigureAwait(false); }
            catch (ClipperException ex) { throw new ClipperException(ErrorCodes.PreparationFailed, ex.Detail, ClipperException.Arg("reason", "audio"), ex); }

            var language = PreparationLanguage(source, item);
            var transcript = stored is not null ? null : await _preparer.TranscribeAsync(wav, language, seconds,
                p => PrepareProgress(job, PreparationState.Transcribing, p * 0.5), stop.Token).ConfigureAwait(false);
            var unknown = language is null;
            language = transcript?.Language ?? stored?.Language ?? language;
            // D312: what was left without words is transcribed again without the voice detector. The words of every segment count as
            // heard, also the ones too short to make a phrase.
            var known = transcript?.Segments.SelectMany(s => s.Words).ToList() ?? stored!.Phrases.SelectMany(p => p.Phrase.Words!).ToList();
            var windows = SecondPass.Windows(known, seconds);
            IReadOnlyList<SplitPhrase> second = [];
            var secondDone = true;
            if (windows.Count > 0)
                try
                {
                    // Where nothing was heard, the language of the first pass is a guess on silence.
                    unknown &= known.Count == 0;
                    var heard = await _preparer.TranscribeWindowsAsync(wav, unknown ? null : language, seconds, windows,
                        p => PrepareProgress(job, PreparationState.Transcribing, stored is null ? 0.5 + p * 0.5 : p), stop.Token).ConfigureAwait(false);
                    second = SecondPass.Phrases(heard, known);
                    if (unknown && second.Count > 0) language = heard.Language ?? language;
                }
                catch (ClipperException ex) when (!job.SecondPassOnly && FailedBefore(job.ItemId, identity))
                {
                    // A new file that fails again is prepared with what was heard, and gets its second pass when it is extracted again.
                    secondDone = false;
                    SafeLog(DiagnosticLevels.Error, ex.Code, ex.Args, ex.ToString());
                }
            // The phrases whose voice is still to be looked at: all of them, or the second pass's.
            var split = (transcript is null ? [] : VoiceRules.Split(transcript)).Concat(second).ToList();
            var firstCount = split.Count - second.Count;

            PrepareProgress(job, PreparationState.AnalyzingVoices, 0);
            // One fingerprint per phrase long enough, plus its first and last 1.8 s when it is long, to
            // find phrases where the voice changes (prototype's «unstable»).
            var spans = new List<(double Start, double End)>();
            var spanOf = new Dictionary<int, (int Main, int Head, int Tail)>();
            for (var i = 0; i < split.Count; i++)
            {
                var phrase = split[i];
                if (phrase.End - phrase.Start < VoiceRules.MinFingerprint) continue;
                var main = spans.Count;
                spans.Add((phrase.Start, phrase.End));
                int head = -1, tail = -1;
                if (phrase.End - phrase.Start > VoiceRules.StableCheck)
                {
                    head = spans.Count;
                    spans.Add((phrase.Start, phrase.Start + VoiceRules.EdgeSeconds));
                    tail = spans.Count;
                    spans.Add((phrase.End - VoiceRules.EdgeSeconds, phrase.End));
                }
                spanOf[i] = (main, head, tail);
            }
            var vectors = await _preparer.EmbedAsync(wav, spans, p => PrepareProgress(job, PreparationState.AnalyzingVoices, p * 0.9), stop.Token).ConfigureAwait(false);

            // S5 (D96): AST's windows for the special sounds, found later by extraction.
            var sounds = stored?.Sounds;
            if (sounds is null && _soundDetector is not null)
            {
                PrepareProgress(job, PreparationState.DetectingSounds, 0);
                var detected = await _soundDetector.DetectAsync(wav, seconds, p => PrepareProgress(job, PreparationState.DetectingSounds, p), stop.Token).ConfigureAwait(false);
                sounds = new SoundWindowsRecord(job.ItemId, detected.WindowSeconds, detected.HopSeconds, (long)Math.Round(offset * 1000), detected.Columns, detected.Rows);
            }

            var prepared = split.Select((phrase, i) =>
            {
                if (!spanOf.TryGetValue(i, out var at)) return new PreparedPhrase(phrase, null, false);
                var unstable = at.Head >= 0 && vectors[at.Head] is { } head && vectors[at.Tail] is { } tail && VoiceMath.Dot(head, tail) < VoiceRules.StableMinimum;
                return new PreparedPhrase(phrase, vectors[at.Main], unstable);
            }).ToList();
            // D312: and of the second pass, only where the sound model hears speech.
            if (sounds is not null)
            {
                var speech = sounds.Column("speech");
                prepared = prepared.Where((p, i) => i < firstCount || SecondPass.Spoken(p.Phrase, sounds.WindowSeconds, sounds.HopSeconds, speech, sounds.Rows)).ToList();
            }
            var added = prepared.Count - firstCount;
            prepared = [.. (stored?.Phrases ?? []).Concat(prepared).OrderBy(p => p.Phrase.Start)];
            var records = BuildPhrases(item, prepared, offset, out var speechMs, out var share, out var words);
            var preparation = new PreparationRecord(job.ItemId, identity, PreparationState.Prepared, null, null, language,
                speechMs, share, _time.GetUtcNow());
            lock (_sync)
            {
                var folder = ProjectFolder(job.ProjectId);
                // The file as it is now: removed meanwhile, or its range or language changed, it is not stored.
                var now = ProjectStore.ReadSources(folder);
                var currentSource = now.Sources.FirstOrDefault(s => s.Id == job.SourceId);
                var currentItem = now.Items.FirstOrDefault(i => i.Id == job.ItemId);
                if (currentSource is null || currentItem is null || PreparationIdentity(currentSource, currentItem) != identity) throw new OperationCanceledException();
                if (job.SecondPassOnly)
                {
                    // The style of its phrases may have been worked out meanwhile (D234).
                    var styles = (ProjectStore.ReadPhrases(folder, [job.ItemId]).GetValueOrDefault(job.ItemId) ?? []).Where(p => p.Style is not null).ToDictionary(p => p.Id, p => p.Style);
                    records = records.Select(r => styles.TryGetValue(r.Id, out var style) ? r with { Style = style } : r).ToList();
                    // An earlier Clipper may have extracted it without this: it was asked to be extracted with it.
                    if (added > 0) ProjectStore.ClearExtraction(folder, job.ItemId);
                }
                ProjectStore.SavePreparation(folder, preparation, records, words, sounds);
                if (secondDone) SecondPassDone(folder, preparation);
                // Inside the lock, so extraction never reads recognition built on the previous preparation (review 17).
                InvalidateRecognition();
            }
            lock (_prepareSync)
            {
                _prepareAttempts.Remove(job.ItemId);
                _prepareRetryAfter.Remove(job.ItemId);
                if (_prepareRestarted?.Item == job.ItemId) _prepareRestarted = null;
            }
            InvalidateRecognition();
            // S5 (D98): a file prepared after «Extraer» joins the queue by itself.
            KickExtraction();
            // D234: and its phrases get their style.
            KickStyle();
            SafeLog(DiagnosticLevels.Info, EventCodes.PreparationDone, new Dictionary<string, string>
            {
                ["name"] = item.Name, ["phrases"] = records.Count.ToString(CultureInfo.InvariantCulture),
                ["share"] = share.ToString("0.00", CultureInfo.InvariantCulture),
                ["second"] = added.ToString(CultureInfo.InvariantCulture),
            });
        }
        catch (OperationCanceledException)
        {
            // Removed, changed, or the project closed: it is prepared again when it is next due. The
            // restart notice stays; the Voices tab shows it only while that file exists and is not prepared.
        }
        catch (Exception ex) when (IsDiskFull(ex))
        {
            // A full disk is not the file's fault (S3's contract): it waits and is tried again, without
            // counting an attempt (review 4).
            lock (_prepareSync) _prepareRetryAfter[job.ItemId] = Environment.TickCount64 + (long)_diskRetry.TotalMilliseconds;
            SafeLog(DiagnosticLevels.Error, ErrorCodes.SourceDiskFull, null, ex.ToString());
            KickPreparationLater(_diskRetry);
        }
        catch (Exception ex)
        {
            var code = ex is ClipperException typed ? typed.Code : ex is IOException or UnauthorizedAccessException ? ErrorCodes.PreparationFailed : ErrorCodes.Unexpected;
            var args = ex is ClipperException { Args.Count: > 0 } withArgs ? withArgs.Args : null;
            int attempts;
            lock (_prepareSync)
            {
                var previous = _prepareAttempts.GetValueOrDefault(job.ItemId);
                attempts = (identity is not null && previous.Identity == identity ? previous.Count : 0) + 1;
                _prepareAttempts[job.ItemId] = (identity ?? "", attempts);
                // Before its identity is known (its work folder could not be made), a file waits longer.
                _prepareRetryAfter[job.ItemId] = Environment.TickCount64 + (long)(identity is null ? _failureBackoff : _prepareRetry).TotalMilliseconds;
            }
            SafeLog(DiagnosticLevels.Error, code, args, ex.ToString());
            if (identity is null) KickPreparationLater(_failureBackoff);
            else if (attempts < 2)
            {
                // The inference process was stopped with the failed request; the next one starts it again.
                lock (_prepareSync) _prepareRestarted = (job.ProjectId, job.ItemId, itemName ?? "");
                SafeLog(DiagnosticLevels.Info, EventCodes.PreparationRetried, ClipperException.Arg("item", job.ItemId.ToString("D")));
                KickPreparationLater(_prepareRetry);
            }
            else
            {
                lock (_prepareSync)
                {
                    _prepareAttempts.Remove(job.ItemId);
                    if (_prepareRestarted?.Item == job.ItemId) _prepareRestarted = null;
                }
                try
                {
                    // D312: a file that was already prepared stays as it was, and is extracted without its second pass.
                    if (job.SecondPassOnly) lock (_sync) SecondPassGivenUp(ProjectFolder(job.ProjectId), job.ItemId);
                    else lock (_sync)
                        ProjectStore.SavePreparationFailure(ProjectFolder(job.ProjectId), new PreparationRecord(job.ItemId, identity, PreparationState.Failed,
                            code == ErrorCodes.Unexpected ? ErrorCodes.PreparationFailed : code, args, null, 0, 0, _time.GetUtcNow()));
                }
                catch (Exception store) when (store is ClipperException or IOException or UnauthorizedAccessException)
                {
                    // The failure could not be stored: the file waits before it is tried again (review 4).
                    lock (_prepareSync) _prepareRetryAfter[job.ItemId] = Environment.TickCount64 + (long)_failureBackoff.TotalMilliseconds;
                    SafeLog(DiagnosticLevels.Error, ErrorCodes.StorageFailed, null, store.ToString());
                    KickPreparationLater(_failureBackoff);
                }
                InvalidateRecognition();
                // A queue waiting for this file stops waiting (review 20).
                KickExtraction();
            }
        }
        finally
        {
            lock (_prepareSync)
            {
                _prepareJob = null;
                _prepareProject = null;
                _prepareItem = null;
                _prepareSource = null;
                _prepareIdentity = null;
                _prepareSecondPass = false;
            }
            try { if (Directory.Exists(work)) Directory.Delete(work, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            RaiseSources(job.ProjectId);
            RaiseVoices(job.ProjectId);
        }
    }

    /// <summary>Whether this preparation of the file is its second try.</summary>
    bool FailedBefore(Guid itemId, string? identity)
    {
        lock (_prepareSync) return _prepareAttempts.TryGetValue(itemId, out var before) && before.Identity == identity && before.Count > 0;
    }

    /// <summary>The phrases of a prepared file: their ids, fingerprints, mixed-voice marks, voice groups
    /// and sample order. Times move from the prepared range to the whole audio copy.</summary>
    static List<PhraseRecord> BuildPhrases(SourceItemRecord item, IReadOnlyList<PreparedPhrase> phrases, double offset, out long speechMs, out double share,
        out Dictionary<string, IReadOnlyList<PhraseWord>> words)
    {
        words = [];
        var withVector = phrases.Select((p, i) => (p, i)).Where(x => x.p.Vector is not null).ToList();
        var groups = VoiceGrouping.Group(withVector.Select(x => x.p.Vector!).ToList());
        var groupOf = new Dictionary<int, int>();
        for (var k = 0; k < withVector.Count; k++) groupOf[withVector[k].i] = groups[k];
        var durations = withVector.Select(x => x.p.Phrase.End - x.p.Phrase.Start).ToList();
        share = VoiceGrouping.LargestShare(VoiceGrouping.Group(withVector.Select(x => x.p.Vector!).ToList(), VoiceRules.SingleVoiceDistance), durations);
        var ranking = SampleRanking.Rank(phrases.Select((p, i) => new SampleCandidate(i, p.Phrase.Start, p.Phrase.End, p.Vector, p.Unstable,
            groupOf.TryGetValue(i, out var g) ? g : null)).ToList());
        var rankOf = ranking.Select((index, rank) => (index, rank)).ToDictionary(x => x.index, x => x.rank);
        var records = new List<PhraseRecord>();
        var seen = new HashSet<string>();
        for (var i = 0; i < phrases.Count; i++)
        {
            var (phrase, vector, unstable, style) = phrases[i];
            var startMs = (long)Math.Round((phrase.Start + offset) * 1000);
            var endMs = (long)Math.Round((phrase.End + offset) * 1000);
            var id = VoiceRules.PhraseId(item.AudioSha256 ?? item.Id.ToString("N"), startMs, endMs);
            if (!seen.Add(id)) continue;
            // S5: the words with their times in the audio copy, for classification and cutting.
            words[id] = (phrase.Words ?? []).Select(w => new PhraseWord((long)Math.Round((w.Start + offset) * 1000), (long)Math.Round((w.End + offset) * 1000),
                w.Text, w.Probability)).ToList();
            records.Add(new PhraseRecord(id, item.Id, startMs, endMs, phrase.Text, phrase.Quality, vector, unstable,
                groupOf.TryGetValue(i, out var group) ? group : null, rankOf.TryGetValue(i, out var rank) ? rank : null, style));
        }
        speechMs = records.Sum(r => r.DurationMs);
        return records;
    }

    void PrepareProgress(PrepareJob job, PreparationState stage, double fraction)
    {
        var percent = (int)Math.Round(Math.Clamp(fraction, 0, 1) * 100);
        lock (_prepareSync)
        {
            if (_prepareItem != job.ItemId || (_prepareStage == stage && _preparePercent == percent)) return;
            var changedStage = _prepareStage != stage;
            _prepareStage = stage;
            _preparePercent = percent;
            if (changedStage) Interlocked.Exchange(ref _lastPrepareProgress, 0);
        }
        var now = Environment.TickCount64;
        if (now - Interlocked.Read(ref _lastPrepareProgress) < 250 && percent < 100 && percent > 0) return;
        Interlocked.Exchange(ref _lastPrepareProgress, now);
        Raise(HostEventKinds.PreparationProgress, new Dictionary<string, string>
        {
            ["project"] = job.ProjectId.ToString("D"), ["source"] = job.SourceId.ToString("D"), ["item"] = job.ItemId.ToString("D"),
            ["stage"] = stage.ToString(), ["percent"] = percent.ToString(CultureInfo.InvariantCulture),
        });
    }

    /// <summary>Stops the file being prepared when it belongs to the project's source given, or any when null.</summary>
    void CancelPreparationOf((Guid Project, Guid Id)? source)
    {
        CancellationTokenSource? stop = null;
        lock (_prepareSync)
            if (_prepareJob is not null && (source is not { } of || _prepareProject == of.Project && _prepareSource == of.Id)) stop = _prepareJob;
        try { stop?.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    /// <summary>After a range or language change: the running file stops only when what it depends on
    /// changed (review 15), so confirming the same language does not restart a long transcription.
    /// Called inside the Engine's lock.</summary>
    void CancelStalePreparation(Guid projectId, string folder)
    {
        Guid? project, itemId;
        string? identity;
        CancellationTokenSource? stop;
        lock (_prepareSync) (project, itemId, identity, stop) = (_prepareProject, _prepareItem, _prepareIdentity, _prepareJob);
        if (stop is null || project != projectId || itemId is null || identity is null) return;
        var data = ProjectStore.ReadSources(folder);
        var item = data.Items.FirstOrDefault(i => i.Id == itemId);
        var source = item is null ? null : data.Sources.FirstOrDefault(s => s.Id == item.SourceId);
        if (item is not null && source is not null && PreparationIdentity(source, item) == identity) return;
        try { stop.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    /// <summary>«Reintentar» (sheet case 3): a source's failed preparations are queued again.</summary>
    void RetryPreparation(string folder, Guid sourceId)
    {
        var items = ProjectStore.ReadSources(folder).ItemsOf(sourceId).Select(i => i.Id).ToHashSet();
        foreach (var preparation in ProjectStore.ReadPreparations(folder).Where(p => items.Contains(p.ItemId) && p.State == PreparationState.Failed))
            ProjectStore.ClearPreparation(folder, preparation.ItemId);
        lock (_prepareSync)
            foreach (var id in items)
            {
                _prepareAttempts.Remove(id);
                _prepareRetryAfter.Remove(id);
            }
    }

    void RaiseVoices(Guid projectId) =>
        Raise(HostEventKinds.VoicesChanged, ClipperException.Arg("project", projectId.ToString("D")));

    async Task StopPreparationAsync()
    {
        CancelStyle(wait: true);
        CancelPreparationOf(null);
        await _inference.StopAsync().ConfigureAwait(false);
    }
}
