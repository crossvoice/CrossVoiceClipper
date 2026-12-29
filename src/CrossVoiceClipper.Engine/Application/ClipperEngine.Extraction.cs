using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

public sealed class ExtractionOptions
{
    /// <summary>Where extraction stages its audio; by default «work\extract» under the application data,
    /// emptied at every start (retention).</summary>
    public string? WorkFolder { get; init; }
    /// <summary>How long a file waits before it is extracted again after its first failure.</summary>
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(2);
    internal IClipClassifier? Classifier { get; init; }
    internal IClipAudio? Audio { get; init; }
    /// <summary>N2: the language model's side of the phrase composer (tests use a fake).</summary>
    internal IPhraseComposer? Composer { get; init; }
    /// <summary>N2: the most lines per character and category in place of Ajustes' value (tests use fewer); 0 follows Ajustes (D219).</summary>
    internal int ComposePerCategory { get; init; }
    /// <summary>D232's escape hatch: the Compositor's earlier, short prompt for every request whatever the context (tests, live checks).</summary>
    internal bool ClassicComposer { get; init; }
    /// <summary>Units per call to the classifier (<see cref="ExtractionRules.ClassifyChunk"/>; tests use fewer).</summary>
    internal int ClassifyChunk { get; init; } = ExtractionRules.ClassifyChunk;
}

/// <summary>Slice S5, extraction (D96–D106, Technical Architecture §12): once the user presses «Extraer», every
/// prepared file of the open project is extracted, one at a time: its phrases are classified by the local
/// language model and its special sounds mapped to categories, noisy clips are cleaned, each clip is checked
/// and published by itself or left pending with its reasons, and its master is written. A file is extracted
/// once; preparing it again extracts it again.</summary>
public sealed partial class ClipperEngine
{
    const string ExtractionKey = "extraction";
    const string ExtractionStarted = "started";
    const string ExtractionPausedValue = "paused";
    const string ClipsFolder = "clips";

    IClipClassifier _classifier = null!;
    IClipAudio _clipAudio = null!;
    string _extractFolder = null!;
    TimeSpan _extractRetry;
    int _classifyChunk;

    /// <summary>Guards the extraction state below; taken inside the Engine's lock, never around it.</summary>
    readonly object _extractSync = new();
    bool _extracting;
    bool _extractAgain;
    CancellationTokenSource? _extractJob;
    Guid? _extractItem;
    Guid? _extractProject;
    ExtractionStage _extractStage;
    int _extractPercent;
    long _lastExtractProgress;
    bool _extractLoadedLlm;
    readonly Dictionary<Guid, (string Identity, int Count)> _extractAttempts = [];
    readonly Dictionary<Guid, long> _extractRetryAfter = [];
    /// <summary>What the language model already answered for a file's units, by the units' content, while the
    /// Clipper runs: a paused or interrupted file goes on from it (README point 2, review 2).</summary>
    readonly Dictionary<Guid, (string Key, Dictionary<string, ClassifyMatch> Units)> _classifyMemo = [];
    /// <summary>Clips whose translation was tried in this session, by project, clip, language and model (review 16): a copy's clips have the ids of
    /// its original's (M5), and one a model could not translate is tried again with another (D296).</summary>
    readonly HashSet<string> _translateTried = [];

    /// <summary>A file's «Modelo local» box (the prototype's model console): what the model is doing for it and
    /// its latest responses, kept while the Clipper runs.</summary>
    sealed class ItemConsole
    {
        public ModelActivity Activity;
        public readonly List<ModelResponseDto> Responses = [];
        public bool Trimmed;
        public int Sequence;
        public int Checks;
        /// <summary>S9: how many of the first responses came from before a restart.</summary>
        public int Restored;
    }

    /// <summary>S9: a box as it is stored with the file's answers.</summary>
    sealed record StoredConsole(bool Trimmed, int Sequence, int Checks, List<ModelResponseDto> Responses);

    static readonly System.Text.Json.JsonSerializerOptions MemoJson = new(System.Text.Json.JsonSerializerDefaults.Web);

    /// <summary>S9: the classifier's way of asking (D130's sentence format); answers kept under another one are not reused.</summary>
    const string ClassifierVersion = "s9-sentences";

    /// <summary>By project too: a duplicated project (M5) has files with the original's ids.</summary>
    readonly Dictionary<(Guid Project, Guid Item), ItemConsole> _consoles = [];
    /// <summary>Responses kept per file (the prototype kept 40 in all).</summary>
    const int ConsoleResponses = 60;

    void InitializeExtraction(EngineOptions options)
    {
        var extraction = options.Extraction;
        _classifier = extraction.Classifier ?? new LlmClipClassifier(LlmEndpointAsync,
            // S9: why an answer was asked again, with the file being extracted, so the diagnostics can tell.
            reason => SafeLog(DiagnosticLevels.Info, EventCodes.ClassificationRetried,
                _extractItem is { } item ? ClipperException.Arg("item", item.ToString("D")) : null, reason), _llmTurn);
        _classifyChunk = Math.Max(1, extraction.ClassifyChunk);
        _clipAudio = extraction.Audio ?? new InferenceClipAudio(() => _store.FfmpegExe, _inference, AudioEngineReady, EchoModelReady);
        _extractFolder = extraction.WorkFolder ?? Path.Combine(options.DataDirectory, "work", "extract");
        _extractRetry = extraction.RetryDelay;
        try { if (Directory.Exists(_extractFolder)) Directory.Delete(_extractFolder, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        Directory.CreateDirectory(_extractFolder);
    }

    /// <summary>A language model the queue could not load (s8.1), with llama-server's reason («unsupported»,
    /// «memory», «start» or «timeout»). While it is the active model, the queue does not try again by itself: it
    /// pauses once and the Extraction tab says why, instead of failing every file. Another model, a load that
    /// works, «Reanudar» and «Volver a extraer toda la Biblioteca» clear it.</summary>
    sealed record LlmFailure(string LlmId, string Reason);

    volatile LlmFailure? _llmFailure;

    static string LoadReason(ClipperException error) => error.Args.GetValueOrDefault("reason") ?? "start";

    /// <summary>Why the active language model did not load when the queue last tried it, or null.</summary>
    internal string? LlmFailureReason => _llmFailure is { } failed && failed.LlmId == ActiveLlmId() ? failed.Reason : null;

    /// <summary>The language model for the queue: loaded when classification needs it (D66's runtime),
    /// released when the queue pauses or ends if the queue loaded it, and kept while more files are on their way
    /// (review 20).</summary>
    async Task<(Uri BaseAddress, string ApiKey)> LlmEndpointAsync(CancellationToken cancellation)
    {
        var server = _llm;
        // D295: a question with images needs the image reader, so the model starts again with it.
        if (server is null || server.HasExited || _vision.Value && !_llmVision && ProjectorPathNow(ActiveLlmId()) is not null)
        {
            var activeId = ActiveLlmId();
            if (_llmFailure is { } failed && failed.LlmId == activeId)
                throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, "the language model did not load before", ClipperException.Arg("reason", failed.Reason));
            Guid? item, project;
            var previous = ModelActivity.Idle;
            lock (_extractSync)
            {
                (item, project) = (_extractItem, _extractProject);
                if (item is { } running && project is { } of) previous = ConsoleOf(of, running).Activity;
            }
            if (item is { } loading && project is { } owner) SetActivity(owner, loading, ModelActivity.Loading);
            try { await LoadLlmAsync(cancellation).ConfigureAwait(false); }
            catch (ClipperException error) when (error.Code == ErrorCodes.ModelsLlmLoadFailed)
            {
                _llmFailure = new LlmFailure(activeId, LoadReason(error));
                throw;
            }
            finally
            {
                if (item is { } loaded && project is { } owner2) SetActivity(owner2, loaded, previous);
            }
            // A load cancelled by «Liberar memoria» or by closing Clipper returns without a server: a cancellation,
            // never a failure the queue would remember (review of s8.1).
            server = _llm ?? throw new OperationCanceledException("the language model's load was cancelled");
            // N2: a load for the Compositor is not the queue's, so the queue does not release it (review of N2). M8: nor is one for a
            // question, which LoadLlmAsync notes as such.
            if (!_question.Value)
            {
                // A question's load this one waited for: the model is this job's now.
                _questionLoadedLlm = false;
                if (!_userLlm.Value) lock (_extractSync) _extractLoadedLlm = true;
            }
        }
        // M8: a model a question loaded becomes the queue's, or the Compositor's, once they use it, and follows their rule.
        else if (!_question.Value && _questionLoadedLlm)
        {
            _questionLoadedLlm = false;
            if (!_userLlm.Value) lock (_extractSync) _extractLoadedLlm = true;
        }
        return (server.BaseAddress, server.ApiKey);
    }

    string ActiveLlmName()
    {
        var id = ActiveLlmId();
        return _catalog.Llms.FirstOrDefault(l => l.Id == id)?.Name ?? _app.ListImportedLlms().FirstOrDefault(l => l.Id == id)?.Name ?? id;
    }

    const string SoundModelName = "AST AudioSet";

    // ------------------------------------------------------------------ state

    ExtractionRun ReadRun(string folder) => ProjectStore.ReadSetting(folder, ExtractionKey) switch
    {
        ExtractionStarted => ExtractionRun.Running,
        ExtractionPausedValue => ExtractionRun.Paused,
        _ => ExtractionRun.Stopped,
    };

    string ExtractionIdentity(SourceRecord source, SourceItemRecord item) => ExtractionRules.Identity(PreparationIdentity(source, item));

    bool NoiseReductionFor(string folder) => ProjectStore.ReadNoiseReduction(folder) ?? ReadProcessing().NoiseReduction;

    /// <summary>The project's active categories and the ones the language model classifies with: complete
    /// speech categories with their English texts (D101, D104; a user's own text is translated later).</summary>
    (IReadOnlyList<CategoryDto> Active, IReadOnlyList<CategoryDto> Speech) ActiveCategories(ScannedProject project)
    {
        var link = project.Record?.Template;
        var template = link is null ? null : _app.GetTemplate(link.TemplateId);
        if (link is null || template is null) return ([], []);
        var on = ProjectSwitches.Enabled(template.Categories, link.Switches);
        var active = template.Categories.Where(c => on.Contains(c.Id)).ToList();
        var speech = active.Where(c => c.Kind is CategoryKinds.Speech or CategoryKinds.SpeechOrSound && ExtractionRules.ClassificationText(c) is not null).ToList();
        var sound = active.Where(c => c.Kind is CategoryKinds.Sound or CategoryKinds.SpeechOrSound && c.SoundGroups.Count > 0).ToList();
        return (active.Where(c => speech.Contains(c) || sound.Contains(c)).ToList(), speech);
    }

    // ------------------------------------------------------------------ the worker

    sealed record ExtractJob(Guid ProjectId, Guid SourceId, Guid ItemId, bool Recut = false);

    void KickExtraction()
    {
        if (_classifier is null || _clipAudio is null) return;
        lock (_extractSync)
        {
            if (_extracting)
            {
                _extractAgain = true;
                return;
            }
            _extracting = true;
            _extractAgain = false;
        }
        _ = Task.Run(ExtractLoopAsync);
    }

    /// <summary>D220: the time the queue spent working for a project since «Extraer», for «Tiempo total».</summary>
    const string WorkedKey = "extraction_worked_ms";

    void AddWorked(Guid projectId, TimeSpan elapsed)
    {
        try
        {
            lock (_sync)
            {
                var folder = ProjectFolder(projectId);
                var worked = long.TryParse(ProjectStore.ReadSetting(folder, WorkedKey), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ms) ? ms : 0;
                ProjectStore.WriteSetting(folder, WorkedKey, (worked + (long)elapsed.TotalMilliseconds).ToString(CultureInfo.InvariantCulture));
            }
        }
        catch (ClipperException) { }
    }

    /// <summary>D227: the time this PC's queue spends per minute of speech, learnt from the files it extracts in this project (the
    /// fixed 75 s said 42 h for Futurama's 158 files, which took 2 h 34 min). Two counters, the files' time and their speech.</summary>
    const string RateKey = "extraction_rate_ms";
    const double FixedSecondsPerSpeechMinute = 75;

    /// <summary>D322: how long a clip takes to be cut again.</summary>
    const double SecondsPerRecut = 0.4;

    void AddRate(Guid projectId, Guid itemId, TimeSpan elapsed)
    {
        try
        {
            lock (_sync)
            {
                var folder = ProjectFolder(projectId);
                var speech = RecognitionFor(projectId, folder).Speech.GetValueOrDefault(itemId);
                // A file cut short (a pause, a cancel, a failure early on) would make the rate look fast: only a whole file with speech counts.
                if (speech < 30_000 || ProjectStore.ReadExtractions(folder).FirstOrDefault(e => e.ItemId == itemId) is not { Stage: ExtractionStage.Done }) return;
                var (time, said) = ReadRate(folder);
                ProjectStore.WriteSetting(folder, RateKey, $"{time + (long)elapsed.TotalMilliseconds} {said + speech}".ToString(CultureInfo.InvariantCulture));
            }
        }
        catch (ClipperException) { }
    }

    static (long Time, long Speech) ReadRate(string folder)
    {
        var parts = (ProjectStore.ReadSetting(folder, RateKey) ?? "").Split(' ');
        return parts.Length == 2 && long.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var t)
            && long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var s) ? (t, s) : (0, 0);
    }

    /// <summary>Seconds per minute of speech: this project's own once it has seen ten minutes of speech, the fixed guess before.</summary>
    static double SecondsPerSpeechMinute(string folder)
    {
        var (time, speech) = ReadRate(folder);
        return speech >= 10 * 60_000 ? time / 1000.0 / (speech / 60000.0) : FixedSecondsPerSpeechMinute;
    }

    void KickExtractionLater(TimeSpan delay) => _ = Task.Delay(delay).ContinueWith(_ => KickExtraction(), TaskScheduler.Default);

    async Task ExtractLoopAsync()
    {
        // One that a question or a draft set going is still the queue's work: the model it uses is its own, and it gives way to a person.
        (_userLlm.Value, _question.Value) = (false, false);
        try
        {
            while (true)
            {
                ExtractJob? job;
                try { job = NextExtraction(); }
                catch (Exception ex)
                {
                    SafeLog(DiagnosticLevels.Error, ex is ClipperException typed ? typed.Code : ErrorCodes.Unexpected, null, ex.ToString());
                    lock (_extractSync) _extracting = false;
                    KickExtractionLater(_diskRetry);
                    return;
                }
                if (job is null)
                {
                    // S7 (D22): a requested reclassification runs once no file is due.
                    if (await ReclassifyAsync().ConfigureAwait(false)) continue;
                    // N2 (D212): the automatic composition once every file is extracted.
                    Guid? composing;
                    lock (_acquisitionSync) composing = _openProject;
                    var composeWatch = System.Diagnostics.Stopwatch.StartNew();
                    if (await ComposeStepAsync().ConfigureAwait(false))
                    {
                        if (composing is { } c) AddWorked(c, composeWatch.Elapsed);
                        continue;
                    }
                    // Review 16: clips left untranslated (a pause, a failure, another interface language) are
                    // translated once nothing else waits.
                    if (await TranslateMissingAsync().ConfigureAwait(false)) continue;
                    bool release;
                    lock (_extractSync) release = _extractLoadedLlm;
                    // README point 12: the language model the queue loaded is released when it pauses or ends,
                    // not while files are still on their way (review 20). Decided before the loop ends, so no
                    // other loop is using it.
                    if (release && !ExtractionWorkAhead() && Volatile.Read(ref _userLlmRequests) == 0)
                    {
                        lock (_extractSync) _extractLoadedLlm = false;
                        await ReleaseLlmCoreAsync().ConfigureAwait(false);
                    }
                    lock (_extractSync)
                    {
                        if (_extractAgain)
                        {
                            _extractAgain = false;
                            continue;
                        }
                        _extracting = false;
                    }
                    return;
                }
                var watch = System.Diagnostics.Stopwatch.StartNew();
                await ExtractAsync(job).ConfigureAwait(false);
                AddWorked(job.ProjectId, watch.Elapsed);
                // D322: cutting again says nothing of how long extracting takes.
                if (!job.Recut) AddRate(job.ProjectId, job.ItemId, watch.Elapsed);
            }
        }
        catch (Exception ex)
        {
            lock (_extractSync) _extracting = false;
            KickExtractionLater(_diskRetry);
            SafeLog(DiagnosticLevels.Error, ErrorCodes.Unexpected, null, ex.ToString());
        }
    }

    ExtractJob? NextExtraction()
    {
        Guid? project;
        lock (_acquisitionSync) project = _openProject;
        if (project is not { } projectId || !_clipAudio.Ready) return null;
        long? soonest = null;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            if (ReadRun(folder) != ExtractionRun.Running) return null;
            var data = ProjectStore.ReadSources(folder);
            var preparations = ProjectStore.ReadPreparations(folder).ToDictionary(p => p.ItemId);
            var extractions = ProjectStore.ReadExtractions(folder).ToDictionary(e => e.ItemId);
            var secondPass = ReadSecondPass(folder).Asked;
            var scopes = ReadReextractScopes(folder);
            var now = Environment.TickCount64;
            foreach (var source in data.Sources)
            foreach (var item in Visible(data, source.Id))
            {
                if (item.State != SourceItemState.Ready || item.AudioFile is null) continue;
                if (!preparations.TryGetValue(item.Id, out var preparation) || preparation.State != PreparationState.Prepared || !IsCurrent(source, item, preparation)) continue;
                if (extractions.TryGetValue(item.Id, out var extraction) && extraction.Identity == ExtractionIdentity(source, item)) continue;
                // D312: its second pass goes first.
                if (secondPass.Contains(item.Id)) continue;
                long until;
                lock (_extractSync) until = _extractRetryAfter.GetValueOrDefault(item.Id);
                if (until > now)
                {
                    soonest = Math.Min(soonest ?? long.MaxValue, until - now);
                    continue;
                }
                return new ExtractJob(projectId, source.Id, item.Id,
                    scopes.TryGetValue(item.Id, out var scope) && scope.Recut is not null && scope.Identity == ExtractionIdentity(source, item));
            }
        }
        if (soonest is { } wait) KickExtractionLater(TimeSpan.FromMilliseconds(wait + 20));
        return null;
    }

    /// <summary>Whether the open project's running queue has files still on their way: being added, prepared,
    /// or waiting to be tried again (review 20).</summary>
    bool ExtractionWorkAhead()
    {
        Guid? project;
        lock (_acquisitionSync) project = _openProject;
        if (project is not { } projectId) return false;
        var now = Environment.TickCount64;
        lock (_extractSync)
            if (_extractRetryAfter.Values.Any(until => until > now)) return true;
        try
        {
            lock (_sync)
            {
                var folder = ProjectFolder(projectId);
                if (ReadRun(folder) != ExtractionRun.Running) return false;
                var data = ProjectStore.ReadSources(folder);
                var preparations = ProjectStore.ReadPreparations(folder).ToDictionary(p => p.ItemId);
                var extractions = ProjectStore.ReadExtractions(folder).ToDictionary(e => e.ItemId);
                foreach (var source in data.Sources)
                foreach (var item in Visible(data, source.Id))
                {
                    if (item.State is SourceItemState.Waiting or SourceItemState.Downloading or SourceItemState.Copying or SourceItemState.DetectingLanguage) return true;
                    if (item.State != SourceItemState.Ready || item.AudioFile is null) continue;
                    if (extractions.TryGetValue(item.Id, out var extraction) && extraction.Identity == ExtractionIdentity(source, item)) continue;
                    if (preparations.TryGetValue(item.Id, out var preparation) && preparation.State == PreparationState.Failed && IsCurrent(source, item, preparation)) continue;
                    return true;
                }
            }
        }
        catch (ClipperException)
        {
            return false;
        }
        return false;
    }

    /// <summary>D241: a reason as the model wrote it, or null when it wrote none.</summary>
    internal static string? Reason(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    sealed record Candidate(
        string Id,
        ClipKind Kind,
        long StartMs,
        long EndMs,
        string Text,
        Guid? VoiceId,
        bool VoiceProposed,
        string? CategoryId,
        string? SoundGroup,
        ClipFacts Facts,
        IReadOnlyList<string> PhraseIds,
        bool NeedsCleaning)
    {
        public bool Cleaned { get; set; }
        public bool VoiceLost { get; set; }
        /// <summary>D241: the language model's reason for the category and its check's.</summary>
        public string? ModelReason { get; init; }
        public string? CheckReason { get; init; }
        public string? CleanMaster { get; set; }
        /// <summary>D322: its words' times, which its edges are looked for from; a sound has none.</summary>
        public ClipWordTimes? Times { get; init; }
    }

    /// <summary>D226: an automatic clip a character's re-extraction replaces: one of those characters' (said or
    /// proposed), or one holding a phrase in the scope.</summary>
    static bool InScope(ClipRecord clip, HashSet<Guid> voices, HashSet<string> phrases) =>
        !clip.Reviewed && clip.State != ClipState.Rejected
        && (clip.VoiceId is { } v && voices.Contains(v) || clip.PhraseIds.Any(phrases.Contains));

    /// <summary>D226: the phrases a character's re-extraction takes: the ones recognition gives the characters now
    /// (sure or doubtful), and every phrase of an automatic clip it replaces, as long as that adds clips.</summary>
    static HashSet<string> ScopePhrases(string folder, Guid itemId, IReadOnlyList<ExtractionPhrase> phrases, HashSet<Guid> voices)
    {
        var scope = phrases.Where(p => p.VoiceId is { } v && voices.Contains(v)).Select(p => p.Id).ToHashSet();
        var automatic = ProjectStore.ReadItemClips(folder, itemId).Where(c => !c.Reviewed && c.State != ClipState.Rejected).ToList();
        var taken = new HashSet<string>();
        for (var grew = true; grew;)
        {
            grew = false;
            foreach (var clip in automatic)
            {
                if (taken.Contains(clip.Id) || !InScope(clip, voices, scope)) continue;
                taken.Add(clip.Id);
                scope.UnionWith(clip.PhraseIds);
                grew = true;
            }
        }
        return scope;
    }

    async Task ExtractAsync(ExtractJob job)
    {
        using var stop = new CancellationTokenSource();
        lock (_extractSync)
        {
            lock (_acquisitionSync) if (_openProject != job.ProjectId) return;
            _extractJob = stop;
            _extractItem = job.ItemId;
            _extractProject = job.ProjectId;
            _extractStage = ExtractionStage.Classifying;
            _extractPercent = 0;
        }
        RaiseExtraction(job.ProjectId);
        var work = Path.Combine(_extractFolder, job.ItemId.ToString("N"));
        var jobLlm = ActiveLlmId();
        string? identity = null;
        try
        {
            if (Directory.Exists(work)) Directory.Delete(work, recursive: true);
            Directory.CreateDirectory(work);
            var flac = Path.Combine(work, "audio.flac");
            string folder;
            SourceRecord source;
            SourceItemRecord item;
            PreparationRecord preparation;
            List<ExtractionPhrase> phrases;
            Guid? answered;
            SoundWindowsRecord? windows;
            IReadOnlyList<CategoryDto> active, speechCategories;
            Recognition recognition;
            bool noiseReduction;
            long maxMs;
            string language;
            // D226: a re-extraction for some characters: their phrases, the phrases of their automatic clips, and the
            // clips it replaces; null for a whole file.
            HashSet<Guid>? scopeVoices = null;
            HashSet<string>? scopePhrases = null;
            // D322: the file's clips are only cut again.
            ReextractScope? recut = null;
            lock (_sync)
            {
                folder = ProjectFolder(job.ProjectId);
                var project = Readable(Find(RequireRoot(), job.ProjectId));
                var data = ProjectStore.ReadSources(folder);
                source = data.Sources.FirstOrDefault(s => s.Id == job.SourceId) ?? throw new OperationCanceledException();
                item = data.Items.FirstOrDefault(i => i.Id == job.ItemId) ?? throw new OperationCanceledException();
                if (item.AudioFile is null) throw new OperationCanceledException();
                identity = ExtractionIdentity(source, item);
                recognition = RecognitionFor(job.ProjectId, folder, data);
                preparation = recognition.Preparation(item.Id) ?? throw new OperationCanceledException();
                // Review 17: only the file's current preparation is extracted.
                if (preparation.State != PreparationState.Prepared || !IsCurrent(source, item, preparation)) throw new OperationCanceledException();
                var words = ProjectStore.ReadPhraseWords(folder, item.Id);
                windows = ProjectStore.ReadSoundWindows(folder, item.Id);
                answered = recognition.Answers.TryGetValue(item.Id, out var answer) ? answer.VoiceId : null;
                phrases = [];
                foreach (var p in recognition.Data.Phrases.Where(p => p.ItemId == item.Id).OrderBy(p => p.StartMs))
                {
                    var voice = recognition.PhraseVoice.GetValueOrDefault(p.Id);
                    var doubtful = false;
                    if (voice is null && recognition.Matches.TryGetValue(p.Id, out var match) && match.BestId is { } best
                        && recognition.Models.TryGetValue(best, out var bestModel) && VoiceMatcher.Doubtful(match, bestModel))
                    {
                        voice = best;
                        doubtful = true;
                    }
                    var noisy = recognition.Labels.TryGetValue(p.Id, out var label) && label.Kind == PhraseLabelKind.Noisy;
                    var list = words.TryGetValue(p.Id, out var w) && w.Count > 0 ? w : [new PhraseWord(p.StartMs, p.EndMs, p.Text, 1)];
                    phrases.Add(new ExtractionPhrase(p.Id, p.StartMs, p.EndMs, p.Text, p.Quality, list, voice, doubtful, noisy));
                }
                if (ReadReextractScopes(folder).TryGetValue(item.Id, out var scope) && scope.Identity == identity && scope.Recut is not null) recut = scope;
                else if (scope is not null && scope.Identity == identity)
                    (scopeVoices, scopePhrases) = (scope.Voices.ToHashSet(), ScopePhrases(folder, item.Id, phrases, scope.Voices.ToHashSet()));
                (active, speechCategories) = ActiveCategories(project);
                noiseReduction = NoiseReductionFor(folder);
                maxMs = ReadProcessing().ClipMaxSeconds * 1000L;
                language = _app.Get(AppStore.KeyLanguage) ?? Languages.English;
                File.Copy(AudioPath(folder, item.AudioFile), flac, overwrite: true);
            }
            if (recut is not null)
            {
                await RecutAsync(job, source, item, identity, preparation, recut, flac, work, stop.Token).ConfigureAwait(false);
                return;
            }
            var fileEnd = item.DurationMs ?? phrases.LastOrDefault()?.EndMs ?? 0;
            var fileWords = phrases.SelectMany(p => p.Words).OrderBy(w => w.StartMs).ToList();

            // Clasificar: the units and the language model (D101, D104). Categories that span sentences (D114) are asked
            // with units of consecutive sentences; the others with one sentence per unit, as before.
            var categories = new List<(ClassifyCategory Category, bool Spans)>();
            foreach (var c in speechCategories)
            {
                var text = ExtractionRules.ClassificationText(c)!;
                if (!c.Texts.ContainsKey(Languages.English) || string.IsNullOrWhiteSpace(c.Texts[Languages.English].Definition))
                    text = await EnglishTextAsync(text, stop.Token).ConfigureAwait(false);
                categories.Add((new ClassifyCategory(c.Id, text), c.MultiSentence));
            }
            var single = categories.Where(c => !c.Spans).Select(c => c.Category).ToList();
            var spanning = categories.Where(c => c.Spans).Select(c => c.Category).ToList();
            var units = new List<ExtractionUnit>();
            // D226: outside the scope a phrase is nobody's here, so it gives no unit (its words still guard the edges).
            var unitPhrases = scopePhrases is null ? phrases
                : phrases.Select(p => scopePhrases.Contains(p.Id) ? p : p with { VoiceId = null, Doubtful = false }).ToList();
            if (single.Count > 0) units.AddRange(ExtractionRules.Units(unitPhrases, maxMs));
            var spanningUnits = spanning.Count > 0 ? ExtractionRules.SpanningUnits(unitPhrases, maxMs) : [];
            units.AddRange(spanningUnits);
            ClassifyUnit ToClassify(ExtractionUnit u) => new(u.Id, u.Words.Select(w => w.Text.Trim()).ToList(),
                PhraseText(phrases, u.StartMs, before: true), PhraseText(phrases, u.EndMs, before: false));
            var model = ActiveLlmName();
            var names = speechCategories.ToDictionary(c => c.Id, c => c.Name);
            var categoryHashes = CategoryHashes(speechCategories);
            // One memory for both passes, so a pause goes on from what either already answered (review 2).
            // S9: the classifier's version is part of it, so answers given in another line format are not reused.
            var memoScope = $"{ClassifierVersion}\u0001{model}\u0001{string.Join('\u0002', categories.Select(c => $"{c.Category.Id}:{ExtractionRules.TextHash(c.Category.Text)}:{c.Spans}"))}";
            if (units.Count > 0) SetActivity(job.ProjectId, job.ItemId, ModelActivity.Classifying);
            var matches = new List<ClassifyMatch>();
            if (single.Count > 0)
                matches.AddRange(await ClassifyAsync(job, units.Where(u => !spanningUnits.Contains(u)).Select(ToClassify).ToList(), single, names, model, stop.Token,
                    "s", memoScope).ConfigureAwait(false));
            if (spanning.Count > 0)
                matches.AddRange(await ClassifyAsync(job, spanningUnits.Select(ToClassify).ToList(), spanning, names, model, stop.Token, "m", memoScope)
                    .ConfigureAwait(false));
            SetActivity(job.ProjectId, job.ItemId, ModelActivity.Idle);

            var candidates = new List<Candidate>();
            foreach (var match in matches)
            {
                var unit = units.FirstOrDefault(u => u.Id == match.UnitId);
                if (unit is null || unit.VoiceId is null) continue;
                if (match.CategoryId is null && !match.Failed) continue;
                var first = Math.Clamp(match.FirstWord, 0, unit.Words.Count - 1);
                var last = Math.Clamp(match.LastWord, first, unit.Words.Count - 1);
                var span = unit.Words.Skip(first).Take(last - first + 1).ToList();
                // What it is judged by: its words with their margins. Where it is cut is found further on, in its sound (D322).
                var times = TimesOf(fileWords, span[0], span[^1]);
                var (start, end, clean, tooLong) = ExtractionRules.Cut(times.FirstStartMs, times.LastEndMs, times.PreviousEndMs, times.NextStartMs, fileEnd, maxMs);
                var noisy = ExtractionRules.Noisy(ExtractionRules.Background(windows, start, end)) || unit.Noisy;
                var quality = unit.Phrases.Min(p => p.Quality);
                var facts = new ClipFacts(ClipKind.Speech, !unit.Doubtful, match.Verified, match.Failed, clean,
                    ExtractionRules.Confident(quality, span), tooLong, noisy);
                var text = string.Concat(span.Select(w => w.Text)).Trim();
                // A doubtful character is only proposed (review 19).
                candidates.Add(new Candidate(ExtractionRules.ClipId(item.AudioSha256 ?? item.Id.ToString("N"), ClipKind.Speech, start, end), ClipKind.Speech,
                    start, end, text, unit.VoiceId, unit.Doubtful, match.CategoryId, null, facts, unit.Phrases.Select(p => p.Id).ToList(),
                    noisy && noiseReduction) { ModelReason = Reason(match.Reason), CheckReason = Reason(match.CheckReason), Times = times });
            }
            // Special sounds (D96, D102): from the stored windows, where no words were heard.
            foreach (var sound in ExtractionRules.SoundEvents(windows, fileWords, maxMs))
            {
                var category = ExtractionRules.SoundCategory(sound.Group, active);
                if (category is null) continue;
                var (voice, certain) = ExtractionRules.SoundVoice(answered, phrases, sound.StartMs, sound.EndMs);
                if (scopeVoices is not null && (voice is null || !scopeVoices.Contains(voice.Value))) continue;
                // The sound's own stretch, already within the limit; its edges were checked against every word (review 6).
                var start = Math.Max(0, sound.StartMs);
                var end = fileEnd > 0 ? Math.Min(sound.EndMs, fileEnd) : sound.EndMs;
                if (end - start < ExtractionRules.MinSoundMs) continue;
                var noisy = ExtractionRules.Noisy(ExtractionRules.Background(windows, start, end));
                var facts = new ClipFacts(ClipKind.Sound, true, true, false, sound.CleanEdges, true, false, noisy, certain && voice is not null, sound.Group);
                candidates.Add(new Candidate(ExtractionRules.ClipId(item.AudioSha256 ?? item.Id.ToString("N"), ClipKind.Sound, start, end), ClipKind.Sound,
                    start, end, "", voice, voice is not null && !certain, category.Id, sound.Group, facts, [], false));
            }
            candidates = candidates.GroupBy(c => c.Id).Select(g => g.First()).ToList();

            // Limpiar ruido (D99, D103): cleaned with context, then its voice checked again.
            ExtractProgress(job, ExtractionStage.Cleaning, 0);
            // D313: a clip the sound model found clean is measured, so hiss or a noisy room does not stay behind the voice. With noise
            // reduction off nothing changes: what cannot be cleaned is not held back for it.
            var quiet = noiseReduction ? Enumerable.Range(0, candidates.Count).Where(i => candidates[i] is { Kind: ClipKind.Speech, NeedsCleaning: false }).ToList() : [];
            if (quiet.Count > 0)
            {
                var over = await _clipAudio.VoiceOverNoiseAsync(flac, quiet.Select(i => (candidates[i].StartMs, candidates[i].EndMs)).ToList(), stop.Token).ConfigureAwait(false);
                for (var k = 0; k < quiet.Count; k++)
                    if (ExtractionRules.Noisy(over[k]) && candidates[quiet[k]] is var c)
                        candidates[quiet[k]] = c with { Facts = c.Facts with { Background = true }, NeedsCleaning = true };
            }
            // D322: what somebody says is cut where the voice starts and ends. D318: the room's echo goes from all of it, noisy or not.
            var spoken = Enumerable.Range(0, candidates.Count).Where(i => candidates[i].Times is not null).ToList();
            var cut = await CutPhrasesAsync(flac, spoken.Select(i =>
            {
                var c = candidates[i];
                var (before, after) = Beside(fileWords, c.Times!.FirstStartMs, c.Times.LastEndMs);
                return new PhraseToCut(c.Id, c.Times, c.Text, before, after, c.NeedsCleaning);
            }).ToList(), noiseReduction, EchoNow(), preparation.Language, fileEnd, maxMs, work, done => ExtractProgress(job, ExtractionStage.Cleaning, done * 0.8), stop.Token)
                .ConfigureAwait(false);
            foreach (var (i, edges) in spoken.Zip(cut))
            {
                var c = candidates[i];
                var id = ExtractionRules.ClipId(item.AudioSha256 ?? item.Id.ToString("N"), c.Kind, edges.StartMs, edges.EndMs);
                var master = Path.Combine(work, $"{id}.wav");
                File.Move(Path.Combine(work, $"{c.Id}.cut.wav"), master, overwrite: true);
                candidates[i] = c with { Id = id, StartMs = edges.StartMs, EndMs = edges.EndMs, CleanMaster = master };
            }
            candidates = candidates.GroupBy(c => c.Id).Select(g => g.First()).ToList();
            var cleanedWavs = candidates.Where(c => c.NeedsCleaning && c.CleanMaster is not null).Select(c => (Candidate: c, Wav: c.CleanMaster!)).ToList();
            if (cleanedWavs.Count > 0)
            {
                var vectors = await _clipAudio.FingerprintsAsync(cleanedWavs.Select(c => c.Wav).ToList(), stop.Token).ConfigureAwait(false);
                var usable = recognition.Models.Values.Where(m => m.References.Count >= VoiceRules.MinReferences).ToList();
                var (others, against) = Rejections(recognition.Data.Labels);
                for (var i = 0; i < cleanedWavs.Count; i++)
                {
                    var c = cleanedWavs[i].Candidate;
                    var hasModel = c.VoiceId is { } v && recognition.Models.TryGetValue(v, out var m) && m.References.Count >= VoiceRules.MinReferences;
                    var still = !hasModel || (vectors[i] is { } vector && VoiceMatcher.Match(vector, usable, others, against: against).VoiceId == c.VoiceId);
                    c.Cleaned = true;
                    c.VoiceLost = !still;
                }
            }
            ExtractProgress(job, ExtractionStage.Cleaning, 1);

            // Publicar: masters, the decision and the store.
            ExtractProgress(job, ExtractionStage.Publishing, 0);
            var records = new List<ClipRecord>();
            var now = _time.GetUtcNow();
            for (var i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                var master = c.CleanMaster ?? Path.Combine(work, $"{c.Id}.wav");
                if (c.CleanMaster is null)
                    await _clipAudio.CutAsync(flac, c.StartMs, c.EndMs - c.StartMs, master, ExtractionRules.FadeMs, stop.Token).ConfigureAwait(false);
                var facts = c.Facts with { Background = c.Facts.Background && (!c.Cleaned || c.VoiceLost) };
                var (state, reasons) = ExtractionRules.Decide(facts);
                if (c.Kind == ClipKind.Sound && c.VoiceId is null && !reasons.Contains(ClipReasons.SoundWho)) reasons.Insert(0, ClipReasons.SoundWho);
                records.Add(new ClipRecord(c.Id, item.Id, c.Kind, c.StartMs, c.EndMs, c.Text, null, null, c.VoiceId, c.VoiceProposed, c.CategoryId, c.SoundGroup,
                    reasons.Count == 0 ? ClipState.Published : state, reasons, c.Kind == ClipKind.Sound ? SoundModelName : model, c.Cleaned,
                    $"{ClipsFolder}/{c.Id}.wav", Sha256Of(master), c.PhraseIds, now,
                    CategoryHash: c.Kind == ClipKind.Speech && c.CategoryId is { } k ? categoryHashes.GetValueOrDefault(k) : null,
                    ModelReason: c.ModelReason, CheckReason: c.CheckReason));
                ExtractProgress(job, ExtractionStage.Publishing, (i + 1) / (double)Math.Max(1, candidates.Count) * 0.8);
            }
            IReadOnlyList<ClipRecord> replaced, stored;
            lock (_sync)
            {
                folder = ProjectFolder(job.ProjectId);
                var data = ProjectStore.ReadSources(folder);
                var currentSource = data.Sources.FirstOrDefault(s => s.Id == job.SourceId);
                var currentItem = data.Items.FirstOrDefault(i => i.Id == job.ItemId);
                if (currentSource is null || currentItem is null || ExtractionIdentity(currentSource, currentItem) != identity) throw new OperationCanceledException();
                if (ReadRun(folder) == ExtractionRun.Stopped) throw new OperationCanceledException();
                // D312: it is extracted again with the lines of its second pass.
                if (PreparedAgain(folder, preparation)) throw new OperationCanceledException();
                // D226: a character added to (or a whole extraction asked for) this file meanwhile: it starts again.
                var scopes = ReadReextractScopes(folder);
                if (scopes.TryGetValue(item.Id, out var s) && s.Identity == identity && s.Recut is not null) throw new OperationCanceledException();
                var scopeNow = s is not null && s.Identity == identity ? s.Voices.ToHashSet() : null;
                if (scopeNow is null != scopeVoices is null || scopeNow is not null && !scopeNow.SetEquals(scopeVoices!)) throw new OperationCanceledException();
                var clipsFolder = Path.Combine(folder, ClipsFolder);
                Directory.CreateDirectory(clipsFolder);
                var extraction = new ExtractionRecord(item.Id, identity, ExtractionStage.Done, null, records.Count(r => r.State == ClipState.Published),
                    records.Count(r => r.State == ClipState.Pending), now);
                // Only the masters of the clips stored are written: a kept published clip's master never changes
                // (README point 7, review 1); one replaced and not stored again is deleted (review 14).
                var (inserted, replacedNow, droppedEdits) = ProjectStore.SaveExtraction(folder, extraction, records,
                    r => File.Copy(Path.Combine(work, $"{r.Id}.wav"), Path.Combine(clipsFolder, $"{r.Id}.wav"), overwrite: true),
                    scopeVoices is null ? null : c => InScope(c, scopeVoices, scopePhrases!));
                if (scopes.Remove(item.Id)) WriteReextractScopes(folder, scopes);
                DeleteHistory(folder, droppedEdits);
                stored = inserted;
                replaced = replacedNow;
                var kept = inserted.Select(r => r.Id).ToHashSet();
                foreach (var old in replaced.Where(r => !kept.Contains(r.Id)))
                    try { File.Delete(Path.Combine(folder, old.MasterFile.Replace('/', Path.DirectorySeparatorChar))); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            lock (_extractSync)
            {
                _extractAttempts.Remove(job.ItemId);
                _extractRetryAfter.Remove(job.ItemId);
                _classifyMemo.Remove(job.ItemId);
            }
            SafeLog(DiagnosticLevels.Info, EventCodes.ExtractionDone, new Dictionary<string, string>
            {
                ["name"] = item.Name, ["published"] = stored.Count(r => r.State == ClipState.Published).ToString(CultureInfo.InvariantCulture),
                ["pending"] = stored.Count(r => r.State == ClipState.Pending).ToString(CultureInfo.InvariantCulture),
            });
            RaiseClips(job.ProjectId, ClipSelection.OfItem(job.ItemId));

            // Translation (D32): afterwards, never stopping the queue.
            var sourceLanguage = preparation.Language;
            var texts = stored.Where(r => r.Kind == ClipKind.Speech && r.Text.Length > 0).Select(r => (r.Id, r.Text)).ToList();
            if (texts.Count > 0 && sourceLanguage is not null && !Languages.Same(sourceLanguage, language) && TranslatesClips(language))
            {
                SetActivity(job.ProjectId, job.ItemId, ModelActivity.Translating);
                try
                {
                    var translations = await _classifier.TranslateAsync(texts, language, stop.Token).ConfigureAwait(false);
                    if (translations.Count > 0)
                    {
                        lock (_sync) ProjectStore.SaveTranslations(ProjectFolder(job.ProjectId), translations, language);
                        RaiseClips(job.ProjectId, ClipSelection.OfItem(job.ItemId));
                    }
                }
                catch (Exception ex) when (ex is ClipperException or IOException)
                {
                    SafeLog(DiagnosticLevels.Warning, EventCodes.TranslationFailed, ClipperException.Arg("name", item.Name), ex.ToString());
                }
                finally
                {
                    SetActivity(job.ProjectId, job.ItemId, ModelActivity.Idle);
                }
            }
            ExtractProgress(job, ExtractionStage.Publishing, 1);
        }
        catch (OperationCanceledException)
        {
            // Paused, cancelled, changed or the project closed: extracted again when it is next due.
        }
        catch (Exception) when (stop.IsCancellationRequested)
        {
            // Stopped meanwhile (a pause, «Liberar memoria», another language model or card): what failed was the
            // stop itself, not the file (review 4).
        }
        catch (ClipperException ex) when (ex.Code == ErrorCodes.ModelsLlmLoadFailed)
        {
            // The language model did not load (s8.1): the queue pauses once with the reason, which the Extraction
            // tab shows, and the file stays due; it is not counted as failed.
            if (_llmFailure?.LlmId != jobLlm) _llmFailure = new LlmFailure(jobLlm, LoadReason(ex));
            SafeLog(DiagnosticLevels.Error, ex.Code, ex.Args, ex.ToString());
            try
            {
                lock (_sync)
                {
                    var folder = ProjectFolder(job.ProjectId);
                    if (ReadRun(folder) == ExtractionRun.Running && jobLlm == ActiveLlmId())
                    {
                        ProjectStore.WriteSetting(folder, ExtractionKey, ExtractionPausedValue);
                        Log(DiagnosticLevels.Info, EventCodes.ExtractionPaused, new Dictionary<string, string>
                        {
                            ["project"] = job.ProjectId.ToString("D"), ["reason"] = _llmFailure?.Reason ?? "start",
                        });
                    }
                }
            }
            catch (Exception store) when (store is ClipperException or IOException or UnauthorizedAccessException)
            {
                SafeLog(DiagnosticLevels.Error, ErrorCodes.StorageFailed, null, store.ToString());
            }
        }
        catch (Exception ex) when (IsDiskFull(ex))
        {
            lock (_extractSync) _extractRetryAfter[job.ItemId] = Environment.TickCount64 + (long)_diskRetry.TotalMilliseconds;
            SafeLog(DiagnosticLevels.Error, ErrorCodes.SourceDiskFull, null, ex.ToString());
            KickExtractionLater(_diskRetry);
        }
        catch (Exception ex)
        {
            var code = ex is ClipperException typed ? typed.Code : ex is IOException or UnauthorizedAccessException ? ErrorCodes.ExtractionFailed : ErrorCodes.Unexpected;
            int attempts;
            lock (_extractSync)
            {
                var previous = _extractAttempts.GetValueOrDefault(job.ItemId);
                attempts = (identity is not null && previous.Identity == identity ? previous.Count : 0) + 1;
                _extractAttempts[job.ItemId] = (identity ?? "", attempts);
                _extractRetryAfter[job.ItemId] = Environment.TickCount64 + (long)(identity is null ? _failureBackoff : _extractRetry).TotalMilliseconds;
            }
            SafeLog(DiagnosticLevels.Error, code, ex is ClipperException { Args.Count: > 0 } withArgs ? withArgs.Args : null, ex.ToString());
            if (identity is null) KickExtractionLater(_failureBackoff);
            else if (attempts < 2)
            {
                SafeLog(DiagnosticLevels.Info, EventCodes.ExtractionRetried, ClipperException.Arg("item", job.ItemId.ToString("D")));
                KickExtractionLater(_extractRetry);
            }
            else
            {
                lock (_extractSync) _extractAttempts.Remove(job.ItemId);
                try
                {
                    lock (_sync)
                        ProjectStore.SaveExtractionFailure(ProjectFolder(job.ProjectId), new ExtractionRecord(job.ItemId, identity, ExtractionStage.Failed,
                            code == ErrorCodes.Unexpected ? ErrorCodes.ExtractionFailed : code, 0, 0, _time.GetUtcNow()));
                }
                catch (Exception store) when (store is ClipperException or IOException or UnauthorizedAccessException)
                {
                    lock (_extractSync) _extractRetryAfter[job.ItemId] = Environment.TickCount64 + (long)_failureBackoff.TotalMilliseconds;
                    SafeLog(DiagnosticLevels.Error, ErrorCodes.StorageFailed, null, store.ToString());
                    KickExtractionLater(_failureBackoff);
                }
            }
        }
        finally
        {
            SetActivity(job.ProjectId, job.ItemId, ModelActivity.Idle);
            lock (_extractSync)
            {
                _extractJob = null;
                _extractItem = null;
                _extractProject = null;
            }
            try { if (Directory.Exists(work)) Directory.Delete(work, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            RaiseExtraction(job.ProjectId);
        }
    }

    /// <summary>Retention: masters in the project's «clips» folder that no clip names any more (a removed source's
    /// clips went with its rows, or a Clipper closed during a save) are deleted, with the history folders of edits that no
    /// longer exist. Called inside the Engine's lock, at a source's removal and at the project's open (S9). Returns how
    /// many went.</summary>
    static int SweepMasters(string folder)
    {
        var composed = SweepComposed(folder);
        var clips = Path.Combine(folder, ClipsFolder);
        if (!Directory.Exists(clips)) return composed;
        var removed = SweepHistory(folder) + composed;
        var kept = ProjectStore.ReadClips(folder).Select(c => Path.GetFileName(c.MasterFile)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.EnumerateFiles(clips, "*.wav"))
        {
            if (kept.Contains(Path.GetFileName(file))) continue;
            try { File.Delete(file); removed++; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return removed;
    }

    /// <summary>The units of the next call to the classifier: as many times more as requests the model answers at the same time, so all of them have
    /// work. A pause loses the call being answered, some 20 seconds at most where it was 10.</summary>
    int ClassifyChunkNow => _classifyChunk * _llmTurn.Together;

    /// <summary>Classifies a file's units in calls of <see cref="ExtractionOptions.ClassifyChunk"/>, keeping each
    /// call's answers by the units' content, the model and the categories: after a pause only the rest is asked
    /// (README point 2, review 2).</summary>
    async Task<IReadOnlyList<ClassifyMatch>> ClassifyAsync(ExtractJob job, IReadOnlyList<ClassifyUnit> units, IReadOnlyList<ClassifyCategory> categories,
        IReadOnlyDictionary<string, string> categoryNames, string model, CancellationToken cancellation, string pass = "", string? memoScope = null)
    {
        if (units.Count == 0) return [];
        var memoKey = memoScope ?? $"{model}\u0001{string.Join('\u0002', categories.Select(c => c.Id + ":" + ExtractionRules.TextHash(c.Text)))}";
        Dictionary<string, ClassifyMatch> memo;
        // S9: after a restart, what was stored for the file. Read and installed in one step, the Engine's lock first (the allowed
        // order), so a whole Library extracted again meanwhile cannot bring stale answers back (review of S9).
        lock (_sync)
        lock (_extractSync)
        {
            if (!_classifyMemo.TryGetValue(job.ItemId, out var kept) || kept.Key != memoKey)
            {
                kept = (memoKey, RestoreMemo(job, memoKey) ?? []);
                _classifyMemo[job.ItemId] = kept;
            }
            memo = kept.Units;
        }
        // A pass of its own (D114) keeps a one-sentence unit asked for spanning categories apart from the same sentence asked
        // for the others.
        var keys = units.Select(u => pass + UnitKey(u)).ToList();
        List<int> todo;
        lock (_extractSync) todo = Enumerable.Range(0, units.Count).Where(i => !memo.ContainsKey(keys[i])).ToList();
        var done = units.Count - todo.Count;
        ExtractProgress(job, ExtractionStage.Classifying, done / (double)units.Count);
        var groups = (units.Count + ExtractionRules.BatchSize - 1) / ExtractionRules.BatchSize;
        for (int at = 0, taken; at < todo.Count; at += taken)
        {
            var chunk = todo.Skip(at).Take(ClassifyChunkNow).ToList();
            taken = chunk.Count;
            var before = done;
            var chunkUnits = chunk.Select(i => units[i]).ToList();
            var proposals = new Dictionary<string, ClassifierAnswer>();
            // The «Modelo local» box: each finished response, as the model gave it (README point 12's console).
            void Responded(ClassifierResponse response)
            {
                if (response.Starting)
                {
                    SetActivity(job.ProjectId, job.ItemId, ModelActivity.Checking);
                    return;
                }
                string Fragment(string unitId, int first, int last, bool whole)
                {
                    var unit = chunkUnits.FirstOrDefault(u => u.Id == unitId);
                    if (unit is null || unit.Words.Count == 0) return "";
                    if (whole) return string.Join(" ", unit.Words).Trim();
                    first = Math.Clamp(first, 0, unit.Words.Count - 1);
                    last = Math.Clamp(last, first, unit.Words.Count - 1);
                    return string.Join(" ", unit.Words.Skip(first).Take(last - first + 1)).Trim();
                }
                string? Name(string? id) => id is null ? null : categoryNames.GetValueOrDefault(id, id);
                var lines = new List<ModelLineDto>();
                foreach (var answer in response.Answers)
                {
                    if (response.Phase == ClassifierPhase.Classify)
                    {
                        proposals[answer.UnitId] = answer;
                        lines.Add(new ModelLineDto(Fragment(answer.UnitId, answer.FirstWord, answer.LastWord, answer.CategoryId is null), answer.CategoryId,
                            Name(answer.CategoryId), null, answer.Reason));
                    }
                    else
                    {
                        var proposal = proposals.GetValueOrDefault(answer.UnitId);
                        lines.Add(new ModelLineDto(proposal is null ? Fragment(answer.UnitId, 0, 0, true) : Fragment(answer.UnitId, proposal.FirstWord, proposal.LastWord, false),
                            proposal?.CategoryId, Name(proposal?.CategoryId), answer.Fits, answer.Reason));
                    }
                }
                AddResponse(job.ProjectId, job.ItemId, (sequence, checks) => response.Error is not null
                    ? new ModelResponseDto(sequence, ModelResponseKind.Retry, response.Phase == ClassifierPhase.Classify ? before / ExtractionRules.BatchSize + response.Batch : checks + 1,
                        response.Phase == ClassifierPhase.Classify ? groups : 0, response.Attempt, response.OneByOne, [])
                    : response.Phase == ClassifierPhase.Classify
                        ? new ModelResponseDto(sequence, ModelResponseKind.Classification, before / ExtractionRules.BatchSize + response.Batch, groups, response.Attempt, response.OneByOne, lines)
                        : new ModelResponseDto(sequence, ModelResponseKind.Check, checks + 1, 0, response.Attempt, false, lines),
                    countsCheck: response.Error is null && response.Phase == ClassifierPhase.Check);
            }
            SetActivity(job.ProjectId, job.ItemId, ModelActivity.Classifying);
            var answers = await _classifier.ClassifyAsync(chunkUnits, categories,
                p => ExtractProgress(job, ExtractionStage.Classifying, (before + p * chunk.Count) / units.Count), Responded, cancellation).ConfigureAwait(false);
            lock (_extractSync)
                foreach (var answer in answers)
                    if (chunk.FirstOrDefault(i => units[i].Id == answer.UnitId, -1) is var index and >= 0) memo[keys[index]] = answer;
            done += chunk.Count;
            StoreMemo(job, memoKey, memo);
        }
        lock (_extractSync)
            return units.Select((u, i) => memo.TryGetValue(keys[i], out var m) ? m with { UnitId = u.Id } : null).OfType<ClassifyMatch>().ToList();
    }

    /// <summary>S9: the answers stored for a file under <paramref name="memoKey"/>, and its box when the Clipper has none for
    /// it yet (a restart); null when nothing fits. Called inside the Engine's lock.</summary>
    Dictionary<string, ClassifyMatch>? RestoreMemo(ExtractJob job, string memoKey)
    {
        ExtractionMemoRecord? stored;
        try { stored = ProjectStore.ReadMemo(ProjectFolder(job.ProjectId), job.ItemId); }
        catch (ClipperException) { return null; }
        if (stored is null) return null;
        RestoreConsole(job.ProjectId, stored);
        if (stored.Key != memoKey) return null;
        try { return System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, ClassifyMatch>>(stored.Units, MemoJson); }
        catch (System.Text.Json.JsonException) { return null; }
    }

    /// <summary>S9: a stored box becomes the file's box when the Clipper has none for it (after a restart).</summary>
    void RestoreConsole(Guid projectId, ExtractionMemoRecord stored)
    {
        StoredConsole? console;
        try { console = System.Text.Json.JsonSerializer.Deserialize<StoredConsole>(stored.Console, MemoJson); }
        catch (System.Text.Json.JsonException) { return; }
        if (console is null) return;
        lock (_extractSync)
        {
            if (_consoles.ContainsKey((projectId, stored.ItemId))) return;
            var box = new ItemConsole { Trimmed = console.Trimmed, Sequence = console.Sequence, Checks = console.Checks, Restored = console.Responses.Count };
            box.Responses.AddRange(console.Responses);
            _consoles[(projectId, stored.ItemId)] = box;
        }
    }

    /// <summary>S9: what the model answered for the file so far and its box, stored after each call, so a restart goes on
    /// from there. A failure to store is recorded and never stops the extraction.</summary>
    void StoreMemo(ExtractJob job, string memoKey, Dictionary<string, ClassifyMatch> memo)
    {
        lock (_sync)
        {
            string units, console;
            lock (_extractSync)
            {
                // Only the memory this call works on: a file extracted again, or a whole Library, dropped it meanwhile.
                if (!_classifyMemo.TryGetValue(job.ItemId, out var kept) || kept.Key != memoKey || !ReferenceEquals(kept.Units, memo)) return;
                units = System.Text.Json.JsonSerializer.Serialize(kept.Units, MemoJson);
                var box = ConsoleOf(job.ProjectId, job.ItemId);
                console = System.Text.Json.JsonSerializer.Serialize(new StoredConsole(box.Trimmed, box.Sequence, box.Checks, [.. box.Responses]), MemoJson);
            }
            try
            {
                ProjectStore.WriteMemo(ProjectFolder(job.ProjectId), new ExtractionMemoRecord(job.ItemId, memoKey, units, console), _time.GetUtcNow());
            }
            catch (ClipperException ex)
            {
                SafeLog(DiagnosticLevels.Warning, ErrorCodes.StorageFailed, null, $"extraction memo: {ex.Detail}");
            }
        }
    }

    /// <summary>The box of a file; called inside <see cref="_extractSync"/>.</summary>
    ItemConsole ConsoleOf(Guid projectId, Guid itemId)
    {
        if (!_consoles.TryGetValue((projectId, itemId), out var console)) _consoles[(projectId, itemId)] = console = new ItemConsole();
        return console;
    }

    void SetActivity(Guid projectId, Guid itemId, ModelActivity activity)
    {
        lock (_extractSync)
        {
            var console = ConsoleOf(projectId, itemId);
            if (console.Activity == activity) return;
            console.Activity = activity;
        }
        RaiseConsole(projectId, itemId);
    }

    /// <summary>Adds a finished response to a file's box (<paramref name="make"/> gets its sequence number and the
    /// checks already shown), dropping the oldest past <see cref="ConsoleResponses"/>.</summary>
    void AddResponse(Guid projectId, Guid itemId, Func<int, int, ModelResponseDto> make, bool countsCheck)
    {
        lock (_extractSync)
        {
            var console = ConsoleOf(projectId, itemId);
            console.Responses.Add(make(++console.Sequence, console.Checks));
            if (countsCheck) console.Checks++;
            while (console.Responses.Count > ConsoleResponses)
            {
                console.Responses.RemoveAt(0);
                console.Trimmed = true;
                // The answers from before a restart are the first: one trimmed is one fewer of them (review of S9).
                if (console.Restored > 0) console.Restored--;
            }
        }
        RaiseConsole(projectId, itemId);
    }

    void RaiseConsole(Guid projectId, Guid itemId) => Raise(HostEventKinds.ExtractionConsole, new Dictionary<string, string>
    {
        ["project"] = projectId.ToString("D"), ["item"] = itemId.ToString("D"),
    });

    static string UnitKey(ClassifyUnit unit) => Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(
        $"{string.Join('\u0001', unit.Words)}\u0002{unit.Previous}\u0002{unit.Next}")))[..32];

    /// <summary>D296: whether the active model translates the clips into a language; when it does not, it is not asked and the clip keeps its own words, until a model that does
    /// is the active one.</summary>
    bool TranslatesClips(string language) => ModelLanguages.Translates(ActiveLlmId() == PreviousRecommendedLlm, language);

    static string TranslateKey(Guid projectId, string clipId, string language, string llm) => $"{projectId:N}|{clipId}|{language}|{llm}";

    /// <summary>Translates speech clips of the open project still without a translation in the interface language
    /// (a pause or failure during their file's translation, or another interface language since), each tried once
    /// per session (review 16). True when it asked the model.</summary>
    async Task<bool> TranslateMissingAsync()
    {
        Guid? project;
        lock (_acquisitionSync) project = _openProject;
        if (project is not { } projectId) return false;
        var texts = new List<(string Id, string Text)>();
        string language, name;
        var llm = ActiveLlmId();
        try
        {
            lock (_sync)
            {
                var folder = ProjectFolder(projectId);
                if (ReadRun(folder) != ExtractionRun.Running) return false;
                name = Path.GetFileName(folder);
                language = _app.Get(AppStore.KeyLanguage) ?? Languages.English;
                if (!TranslatesClips(language)) return false;
                var spoken = ProjectStore.ReadPreparations(folder).ToDictionary(p => p.ItemId, p => p.Language);
                lock (_extractSync)
                    foreach (var c in ProjectStore.ReadClips(folder))
                    {
                        if (texts.Count >= 50) break;
                        if (c.Kind != ClipKind.Speech || c.Text.Length == 0 || c.TranslationLanguage == language) continue;
                        if (spoken.GetValueOrDefault(c.ItemId) is not { } from || Languages.Same(from, language)) continue;
                        if (_translateTried.Add(TranslateKey(projectId, c.Id, language, llm))) texts.Add((c.Id, c.Text));
                    }
                // N2: composed lines too, from their first piece's file (review of N2).
                lock (_extractSync)
                    foreach (var c in ProjectStore.ReadComposed(folder))
                    {
                        if (texts.Count >= 50) break;
                        if (c.TranslationLanguage == language || c.Pieces.Count == 0) continue;
                        if (spoken.GetValueOrDefault(c.Pieces[0].ItemId) is not { } from || Languages.Same(from, language)) continue;
                        if (_translateTried.Add(TranslateKey(projectId, c.Id, language, llm))) texts.Add((c.Id, c.Text));
                    }
            }
        }
        catch (ClipperException)
        {
            return false;
        }
        if (texts.Count == 0) return false;
        using var stop = new CancellationTokenSource();
        lock (_extractSync)
        {
            _extractJob = stop;
            _extractProject = projectId;
        }
        try
        {
            var translations = await _classifier.TranslateAsync(texts, language, stop.Token).ConfigureAwait(false);
            if (translations.Count > 0)
            {
                lock (_sync)
                {
                    var folder = ProjectFolder(projectId);
                    ProjectStore.SaveTranslations(folder, translations.Where(t => !Composition.IsComposedId(t.Key)).ToDictionary(), language);
                    ProjectStore.SaveComposedTranslations(folder, translations.Where(t => Composition.IsComposedId(t.Key)).ToDictionary(), language);
                }
                RaiseClips(projectId, ClipSelection.Of(translations.Keys));
            }
        }
        catch (Exception ex) when (stop.IsCancellationRequested || ex is OperationCanceledException
            || ex is ClipperException { Code: ErrorCodes.ModelsLlmLoadFailed })
        {
            // Paused or cancelled, or the language model did not load (s8.1): they are tried again later.
            lock (_extractSync) foreach (var (id, _) in texts) _translateTried.Remove(TranslateKey(projectId, id, language, llm));
        }
        catch (Exception ex) when (ex is ClipperException or IOException)
        {
            SafeLog(DiagnosticLevels.Warning, EventCodes.TranslationFailed, ClipperException.Arg("name", name), ex.ToString());
        }
        finally
        {
            lock (_extractSync)
            {
                _extractJob = null;
                _extractProject = null;
            }
        }
        return true;
    }

    /// <summary>«Liberar memoria» while the queue uses the language model pauses the queue, so it does not load
    /// the model again by itself (review 4).</summary>
    void PauseExtractionUsingLlm()
    {
        Guid? project;
        bool using_;
        lock (_extractSync)
        {
            project = _extractProject;
            using_ = _extractLoadedLlm || _extractJob is not null;
        }
        if (!using_) return;
        lock (_acquisitionSync) project ??= _openProject;
        if (project is not { } id) return;
        try { PauseExtraction(id); }
        catch (ClipperException) { }
    }

    /// <summary>The phrase just before <paramref name="ms"/> (or just after it), as context for the model.</summary>
    static string? PhraseText(IReadOnlyList<ExtractionPhrase> phrases, long ms, bool before) =>
        before ? phrases.LastOrDefault(p => p.EndMs <= ms - 1)?.Text : phrases.FirstOrDefault(p => p.StartMs >= ms + 1)?.Text;

    /// <summary>A category the user wrote, in English for classification (D104), kept by the hash of its text.</summary>
    async Task<CategoryTextDto> EnglishTextAsync(CategoryTextDto own, CancellationToken cancellation)
    {
        var hash = ExtractionRules.TextHash(own);
        if (_app.GetCategoryTranslation(hash) is { } kept) return kept;
        // A text the model could not translate is used as the user wrote it and asked again next time (review 15).
        if (await _classifier.TranslateCategoryAsync(own, cancellation).ConfigureAwait(false) is not { } english) return own;
        _app.SetCategoryTranslation(hash, english);
        return english;
    }

    static string Sha256Of(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    void ExtractProgress(ExtractJob job, ExtractionStage stage, double fraction)
    {
        var percent = (int)Math.Round(Math.Clamp(fraction, 0, 1) * 100);
        bool changedStage;
        lock (_extractSync)
        {
            if (_extractItem != job.ItemId || (_extractStage == stage && _extractPercent == percent)) return;
            changedStage = _extractStage != stage;
            _extractStage = stage;
            _extractPercent = percent;
            if (changedStage) Interlocked.Exchange(ref _lastExtractProgress, 0);
        }
        if (changedStage) RaiseExtraction(job.ProjectId);
        var now = Environment.TickCount64;
        if (now - Interlocked.Read(ref _lastExtractProgress) < 250 && percent < 100 && percent > 0) return;
        Interlocked.Exchange(ref _lastExtractProgress, now);
        Raise(HostEventKinds.ExtractionProgress, new Dictionary<string, string>
        {
            ["project"] = job.ProjectId.ToString("D"), ["source"] = job.SourceId.ToString("D"), ["item"] = job.ItemId.ToString("D"),
            ["stage"] = stage.ToString(), ["percent"] = percent.ToString(CultureInfo.InvariantCulture),
        });
    }

    void RaiseExtraction(Guid projectId) => Raise(HostEventKinds.ExtractionChanged, ClipperException.Arg("project", projectId.ToString("D")));

    /// <summary>D231: counts every «clips.changed»; a Library read carries the count it saw, so a client that already holds it does not read
    /// the Library again for that event. It starts from the start's time (milliseconds × 1000, exact in JavaScript), so a Host started again
    /// never counts below what a client kept from the one before.</summary>
    long _clipsRevision = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1000;

    /// <summary>Tells the clients the Library changed. M2: <paramref name="scope"/> says which clips (null: it cannot say), so a client
    /// reads only those (<see cref="GetClipsSince"/>).</summary>
    void RaiseClips(Guid projectId, ClipSelection? scope = null)
    {
        if (_together.Value?.Keeps(projectId, scope) == true) return;
        Raise(HostEventKinds.ClipsChanged, new Dictionary<string, string>
        {
            ["project"] = projectId.ToString("D"),
            ["revision"] = Journal(projectId, scope).ToString(CultureInfo.InvariantCulture),
        });
    }

    /// <summary>M8: decisions about several clips in one go (a card of the assistant). Each is stored as always, but what a page is answered and the
    /// clients' notice, which read the whole Library's counters, wait: the clients are told once, at the end. Work started from in here (a
    /// translation, the queue) inherits it, so it keeps what they would have said and lets them speak again once it is over.</summary>
    readonly AsyncLocal<ClipsTogether?> _together = new();

    sealed class ClipsTogether(Guid project)
    {
        ClipSelection? _said = ClipSelection.None();
        bool _over;

        public bool Going { get { lock (this) return !_over; } }

        public bool Keeps(Guid of, ClipSelection? scope)
        {
            lock (this)
            {
                if (_over || of != project) return false;
                if (scope is null) _said = null;
                else _said?.Add(scope);
                return true;
            }
        }

        public ClipSelection? End() { lock (this) { _over = true; return _said; } }
    }

    /// <summary>D231: what a decision answers. When it kept the same clips (an approval, a rejection, a recovery, the undo of one of them),
    /// those clips with the Library's counters and choices; when it made or removed clips (a split, a join), the whole Library.</summary>
    ClipChangeDto Change(Guid projectId, IEnumerable<string> before, IReadOnlyList<string> produced)
    {
        if (_together.Value is { Going: true }) return new ClipChangeDto(null!, produced, Partial: true);
        var same = before.ToHashSet(StringComparer.Ordinal);
        return same.SetEquals(produced)
            ? new ClipChangeDto(GetClips(projectId, ClipSelection.Of(same)), produced, Partial: true)
            : new ClipChangeDto(GetClips(projectId), produced);
    }

    void CancelExtraction() => StopExtractionJob(null);

    /// <summary>Stops the running job; with a project, only when the job is that project's. L3.4: a browser tab whose project
    /// waits for another tab (D156) can pause or cancel its own queue, which must leave the working project's file alone.</summary>
    void StopExtractionJob(Guid? projectId)
    {
        CancellationTokenSource? stop;
        lock (_extractSync) stop = projectId is null || _extractProject == projectId ? _extractJob : null;
        try { stop?.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    /// <summary>Stops the running file when it belongs to the source being removed (a range or language change
    /// needs no stop: the identity check stores nothing stale).</summary>
    void CancelExtractionOf(Guid projectId, Guid sourceId, string folder)
    {
        Guid? item;
        lock (_extractSync) item = _extractProject == projectId ? _extractItem : null;
        if (item is null || ProjectStore.ReadSources(folder).Items.FirstOrDefault(i => i.Id == item)?.SourceId != sourceId) return;
        CancelExtraction();
    }

    // ------------------------------------------------------------------ API

    /// <summary>The Extraction tab (61 A).</summary>
    public ExtractionDto GetExtraction(Guid projectId)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), projectId));
            var folder = project.Folder;
            var data = ProjectStore.ReadSources(folder);
            var r = RecognitionFor(projectId, folder, data);
            // M2: the meter's earlier recognition (D93) is worked out beside the characters' inventories, both long on a large project;
            // nothing else touches it until the voices below.
            var earlier = r.PreviousPending ? Task.Run(() => r.Previous) : null;
            CompositionDto? composition;
            try { composition = CompositionOf(projectId, project, r); }
            finally { earlier?.GetAwaiter().GetResult(); }
            var extractions = ProjectStore.ReadExtractions(folder).ToDictionary(e => e.ItemId);
            var counts = ProjectStore.CountClipsByItem(folder);
            var scopes = ReadReextractScopes(folder);
            Dictionary<Guid, int> responses;
            lock (_extractSync) responses = _consoles.Where(c => c.Key.Project == projectId).ToDictionary(c => c.Key.Item, c => c.Value.Responses.Count);
            var run = ReadRun(folder);
            Guid? runningItem;
            ExtractionStage runningStage;
            int runningPercent;
            lock (_extractSync) (runningItem, runningStage, runningPercent) = (_extractProject == projectId ? _extractItem : null, _extractStage, _extractPercent);
            var startedUtc = ProjectStore.ReadSetting(folder, "extraction_started_utc") is { } text
                && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var utc) ? utc : (DateTimeOffset?)null;
            var secondPass = SecondPassWaiting(folder);
            var items = new List<ExtractionItemDto>();
            int published = 0, pending = 0, prepared = 0, usable = 0, extracted = 0;
            long remainingSpeech = 0;
            var toRecut = 0;
            var recuts = scopes.Values.Any(s => s.Recut is not null) ? ProjectStore.CountToRecut(folder) : null;
            // M2 (178 B): the banner's sources work: the files the project uses, and whether any is still to be copied or prepared.
            int files = 0;
            var sourcesBusy = false;
            foreach (var source in data.Sources)
            foreach (var item in Visible(data, source.Id))
            {
                files++;
                if (sourcesBusy || item.State == SourceItemState.Failed || r.Current.Contains(item.Id) && !secondPass.Contains(item.Id)) continue;
                sourcesBusy = item.State != SourceItemState.Ready
                    || PreparationOf(projectId, source, item, r.Preparation(item.Id), true, secondPass.Contains(item.Id)).State is not (PreparationState.Failed or PreparationState.Prepared);
            }
            foreach (var source in data.Sources)
            foreach (var item in Visible(data, source.Id))
            {
                if (item.State != SourceItemState.Ready || item.AudioFile is null) continue;
                var current = r.Current.Contains(item.Id);
                extractions.TryGetValue(item.Id, out var extraction);
                var done = extraction is not null && extraction.Identity == ExtractionIdentity(source, item);
                ExtractionStage stage;
                int? percent = null;
                if (runningItem == item.Id) { stage = runningStage; percent = runningPercent; }
                else if (!current || !done && secondPass.Contains(item.Id))
                {
                    stage = ExtractionStage.Preparing;
                    // 61 A: the Preparar line fills with the preparation's own progress.
                    var (state, preparing, _) = PreparationOf(projectId, source, item, r.Preparation(item.Id), true, secondPass.Contains(item.Id));
                    // Null while it waits for its turn: 61 A says it is queued for preparation.
                    percent = state is PreparationState.Transcribing or PreparationState.AnalyzingVoices or PreparationState.DetectingSounds ? preparing ?? 0 : null;
                }
                else if (done) stage = extraction!.Stage;
                else stage = ExtractionStage.Queued;
                if (current) usable++;
                if (current && !secondPass.Contains(item.Id)) prepared++;
                if (done && extraction!.Stage == ExtractionStage.Done) extracted++;
                // The clips as they are now, from the clips table (review 13).
                var (itemPublished, itemPending) = counts.GetValueOrDefault(item.Id);
                published += itemPublished;
                pending += itemPending;
                // D226: a file waiting for some characters' re-extraction counts their speech only.
                var scope = scopes.GetValueOrDefault(item.Id) is { } asked && asked.Identity == ExtractionIdentity(source, item) ? asked : null;
                if (!done && scope?.Recut is { } whose)
                    toRecut += recuts![item.Id].Where(c => whose.Count == 0 || c.Voice is { } v && whose.Contains(v)).Sum(c => c.Clips);
                if (!done) remainingSpeech += scope is not null
                    ? scope.Voices.Sum(v => r.VoiceSpeech.GetValueOrDefault(item.Id)?.GetValueOrDefault(v) ?? 0)
                    : r.Speech.GetValueOrDefault(item.Id);
                // 61 A «nuevo»: a file added after «Extraer», by a watched folder or by hand.
                var isNew = startedUtc is { } s && item.AddedUtc > s;
                items.Add(new ExtractionItemDto(item.Id, source.Id, item.Name, source.Name, stage, percent,
                    itemPublished, itemPending, done && extraction!.Stage == ExtractionStage.Failed ? extraction.ErrorCode : null, isNew,
                    responses.GetValueOrDefault(item.Id)));
            }
            var byVoice = ProjectStore.CountPublishedByVoice(folder);
            var voices = r.Voices.Values.OrderBy(v => v.Position).Select(v => new ExtractionVoiceDto(v.Id, v.Name, r.References(v.Id), Progress(folder, r, v.Id),
                r.Recognizes(v.Id) || r.Answers.Values.Any(a => a.VoiceId == v.Id), byVoice.GetValueOrDefault(v.Id))).ToList();
            string? blocked = null;
            GpuDto? gpu;
            lock (_modelsSync) gpu = _gpu;
            // A PC whose card is known not to be usable (D61; a card below the floor works, S11.1); an unknown card does not block.
            if (gpu is not null && !GpuRequirement.IsUsable(gpu.Status)) blocked = "noGpu";
            // The audio models and FFmpeg, and the active language model when the real one classifies.
            else if (!_clipAudio.Ready || _classifier is LlmClipClassifier && ListLlms().FirstOrDefault(l => l.Active)?.State != PackageState.Ready) blocked = "noModels";
            else if (usable == 0) blocked = "noPrepared";
            else if (!voices.Any(v => v.Recognized)) blocked = "noVoices";
            // The active language model did not load (s8.1), until another model, a load that works, «Extraer» or
            // «Reanudar».
            else if (LlmFailureReason is { } reason)
                blocked = reason switch { "unsupported" => "llmUnsupported", "memory" => "llmMemory", _ => "llmFailed" };
            var (active, _) = ActiveCategories(project);
            // A rough estimate, measured live on the RTX 5090 with Qwen 3.5 4B (two Tarkov videos, 3.8 min of
            // speech in 288 s): about 75 s per minute of speech, all stages.
            double? left = remainingSpeech > 0 || toRecut > 0 ? remainingSpeech / 60000.0 * SecondsPerSpeechMinute(folder) + toRecut * SecondsPerRecut : null;
            // A language model that did not load is said, but «Extraer» tries it again (review of s8.1).
            var canStart = blocked is null || blocked.StartsWith("llm", StringComparison.Ordinal);
            return new ExtractionDto(projectId, run, canStart, blocked, prepared, extracted, published, pending, left, voices,
                active.Count, NoiseReductionFor(folder), items, composition,
                long.TryParse(ProjectStore.ReadSetting(folder, WorkedKey), NumberStyles.Integer, CultureInfo.InvariantCulture, out var worked) ? worked / 1000.0 : 0,
                WorkPaused(folder), files, sourcesBusy, TranslatesClips(_app.Get(AppStore.KeyLanguage) ?? Languages.English));
        }
    }

    /// <summary>«Extraer» (D98): the queue takes the prepared files, and later ones by themselves.</summary>
    public ExtractionDto StartExtraction(Guid projectId)
    {
        // «Extraer» tries the language model again after it did not load (s8.1).
        _llmFailure = null;
        lock (_sync)
        {
            var dto = GetExtraction(projectId);
            if (!dto.CanStart) throw new ClipperException(ErrorCodes.ExtractionNotReady, dto.Blocked ?? "", ClipperException.Arg("reason", dto.Blocked ?? ""));
            var folder = ProjectFolder(projectId);
            ProjectStore.WriteSetting(folder, ExtractionKey, ExtractionStarted);
            // M2 (178 B): «Extraer» starts the project's paused work again.
            ClearWorkPause(folder);
            ProjectStore.WriteSetting(folder, "extraction_started_utc", _time.GetUtcNow().ToString("O", CultureInfo.InvariantCulture));
            ProjectStore.WriteSetting(folder, WorkedKey, "0");
            Log(DiagnosticLevels.Info, EventCodes.ExtractionStarted, ClipperException.Arg("project", projectId.ToString("D")));
        }
        KickPaused(projectId);
        // The GPU does one thing at a time: while a Compositor request runs, the extraction waits paused and the request resumes it.
        if (HeldByComposer(projectId) || HeldByDraft(projectId)) return PauseExtraction(projectId);
        RaiseExtraction(projectId);
        KickExtraction();
        lock (_sync) return GetExtraction(projectId);
    }

    public ExtractionDto PauseExtraction(Guid projectId)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            if (ReadRun(folder) == ExtractionRun.Running)
            {
                ProjectStore.WriteSetting(folder, ExtractionKey, ExtractionPausedValue);
                Log(DiagnosticLevels.Info, EventCodes.ExtractionPaused, ClipperException.Arg("project", projectId.ToString("D")));
            }
        }
        StopExtractionJob(projectId);
        RaiseExtraction(projectId);
        // An idle queue that kept the language model releases it now.
        KickExtraction();
        lock (_sync) return GetExtraction(projectId);
    }

    public ExtractionDto ResumeExtraction(Guid projectId)
    {
        // «Reanudar» tries the language model again after it did not load (s8.1).
        _llmFailure = null;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            if (ReadRun(folder) == ExtractionRun.Paused) ProjectStore.WriteSetting(folder, ExtractionKey, ExtractionStarted);
            Log(DiagnosticLevels.Info, EventCodes.ExtractionResumed, ClipperException.Arg("project", projectId.ToString("D")));
        }
        if (HeldByComposer(projectId) || HeldByDraft(projectId)) return PauseExtraction(projectId);
        RaiseExtraction(projectId);
        KickExtraction();
        lock (_sync) return GetExtraction(projectId);
    }

    /// <summary>Cancel (README point 2): finished files keep their clips, the running one stays unextracted, and
    /// new files wait for «Extraer».</summary>
    public ExtractionDto CancelExtraction(Guid projectId)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            ProjectStore.WriteSetting(folder, ExtractionKey, null);
            Log(DiagnosticLevels.Info, EventCodes.ExtractionCancelled, ClipperException.Arg("project", projectId.ToString("D")));
        }
        CancelSecondPass(projectId);
        RaiseSources(projectId);
        StopExtractionJob(projectId);
        RaiseExtraction(projectId);
        KickExtraction();
        lock (_sync) return GetExtraction(projectId);
    }

    /// <summary>«Reintentar las fuentes» (s8.3): every file whose extraction failed is extracted again, as «Reintentar»
    /// does for one; the files extracted are not touched. A running queue tries the language model again, as «Reanudar»
    /// does; with failed files, a reason other than the model that keeps «Extraer» from starting refuses it (review of
    /// s8.3). With nothing failed it changes nothing.</summary>
    public ExtractionDto RetryFailedExtraction(Guid projectId)
    {
        var failed = new List<Guid>();
        try
        {
            lock (_sync)
            {
                var folder = ProjectFolder(projectId);
                var dto = GetExtraction(projectId);
                var ids = dto.Items.Where(i => i.Stage == ExtractionStage.Failed).Select(i => i.ItemId).ToList();
                if (ids.Count > 0 && dto.Blocked is { } blocked && !blocked.StartsWith("llm", StringComparison.Ordinal))
                    throw new ClipperException(ErrorCodes.ExtractionNotReady, blocked, ClipperException.Arg("reason", blocked));
                if (ids.Count > 0 && ReadRun(folder) == ExtractionRun.Running) _llmFailure = null;
                foreach (var id in ids)
                {
                    ProjectStore.ClearExtraction(folder, id);
                    lock (_extractSync)
                    {
                        _extractAttempts.Remove(id);
                        _extractRetryAfter.Remove(id);
                        _classifyMemo.Remove(id);
                        _consoles.Remove((projectId, id));
                    }
                    failed.Add(id);
                }
                if (failed.Count > 0)
                    Log(DiagnosticLevels.Info, EventCodes.ExtractionFailedRetried, new Dictionary<string, string>
                    {
                        ["project"] = projectId.ToString("D"), ["count"] = failed.Count.ToString(CultureInfo.InvariantCulture),
                    });
            }
        }
        finally
        {
            // Files already back in the queue are extracted even when a later one could not be cleared (review of s8.3).
            if (failed.Count > 0)
            {
                RaiseExtraction(projectId);
                KickExtraction();
            }
        }
        lock (_sync) return GetExtraction(projectId);
    }

    /// <summary>«Volver a extraer» (README point 3): the file is extracted again; its pending clips are replaced
    /// and its published ones kept.</summary>
    public ExtractionDto Reextract(Guid projectId, Guid itemId)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            if (ProjectStore.ReadSources(folder).Items.All(i => i.Id != itemId))
                throw new ClipperException(ErrorCodes.SourceNotFound, itemId.ToString("D"), ClipperException.Arg("id", itemId.ToString("D")));
            ProjectStore.ClearExtraction(folder, itemId);
            AskSecondPass(folder, id => id == itemId);
            // D226: the whole file, not only a character's part.
            var scopes = ReadReextractScopes(folder);
            if (scopes.Remove(itemId)) WriteReextractScopes(folder, scopes);
            lock (_extractSync)
            {
                _extractAttempts.Remove(itemId);
                _extractRetryAfter.Remove(itemId);
                _classifyMemo.Remove(itemId);
                _consoles.Remove((projectId, itemId));
            }
        }
        RaiseExtraction(projectId);
        RaiseSources(projectId);
        KickPreparation();
        KickExtraction();
        lock (_sync) return GetExtraction(projectId);
    }

    /// <summary>A file's «Modelo local» box: the model's activity and its latest responses for that file.</summary>
    public ExtractionConsoleDto GetExtractionConsole(Guid projectId, Guid itemId)
    {
        ExtractionMemoRecord? stored = null;
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), projectId));
            bool known;
            lock (_extractSync) known = _consoles.ContainsKey((projectId, itemId));
            // S9: the box of a file paused before a restart comes back with its answers.
            if (!known)
                try { stored = ProjectStore.ReadMemo(project.Folder, itemId); }
                catch (ClipperException) { }
        }
        if (stored is not null) RestoreConsole(projectId, stored);
        lock (_extractSync)
            return _consoles.TryGetValue((projectId, itemId), out var console)
                ? new ExtractionConsoleDto(projectId, itemId, console.Activity, console.Trimmed, console.Responses.ToList(), console.Restored)
                : new ExtractionConsoleDto(projectId, itemId, ModelActivity.Idle, false, []);
    }

    /// <summary>The Library (62 A, 71 A): every clip of the project with its names, whether it was reviewed, can be
    /// reclassified and undone, the filters' options and the editor's choices. D231: with <paramref name="only"/>, a decision's answer:
    /// its clips only, with the counters and choices of the whole Library.</summary>
    public ClipLibraryDto GetClips(Guid projectId) => GetClips(projectId, null);

    ClipLibraryDto GetClips(Guid projectId, ClipSelection? only, long? known = null)
    {
        lock (_sync)
        {
            // Read first: a «clips.changed» with this revision or an older one is already in this answer (D231).
            var revision = known ?? Interlocked.Read(ref _clipsRevision);
            var project = Readable(Find(RequireRoot(), projectId));
            var folder = project.Folder;
            var data = ProjectStore.ReadSources(folder);
            var clips = ProjectStore.ReadClips(folder);
            var voices = ProjectStore.ReadVoiceList(folder).ToDictionary(v => v.Id);
            var link = project.Record?.Template;
            var template = link is null ? null : _app.GetTemplate(link.TemplateId);
            var categories = template?.Categories.ToDictionary(c => c.Id) ?? [];
            var (active, speech) = ActiveCategories(project);
            var hashes = CategoryHashes(speech);
            var activeModel = ActiveModelOrNull();
            var steps = UndoSteps(ProjectStore.ReadEdits(folder));
            var items = data.Items.ToDictionary(i => i.Id);
            var sources = data.Sources.ToDictionary(s => s.Id);
            var language = _app.Get(AppStore.KeyLanguage) ?? Languages.English;
            // M2: a partial answer builds only the clips it holds; the counters and choices come from every record.
            var shownClips = only is null ? clips : clips.Where(c => only.Includes(c.Id, c.ItemId, composed: false)).ToList();
            var list = shownClips.Select(c =>
            {
                items.TryGetValue(c.ItemId, out var item);
                var source = item is null ? null : sources.GetValueOrDefault(item.SourceId);
                // A translation into another language (the interface changed since) is not shown; it is redone (D32).
                var translation = c.TranslationLanguage == language ? c.Translation : null;
                return new ClipDto(c.Id, c.ItemId, item?.Name ?? "", source?.Name ?? "", c.Kind, c.StartMs, c.EndMs, c.Text, translation,
                    c.VoiceId, c.VoiceId is { } v && voices.TryGetValue(v, out var voice) ? voice.Name : null, c.VoiceProposed,
                    c.CategoryId, c.CategoryId is { } k && categories.TryGetValue(k, out var category) ? category.Name : null, c.SoundGroup,
                    c.State, c.Reasons, c.Model, c.Cleaned, c.DurationMs, c.CreatedUtc, c.Reviewed, IsDue(c, activeModel, hashes),
                    steps.GetValueOrDefault(c.Id), ModelReason: c.ModelReason, CheckReason: c.CheckReason);
            }).ToList();
            var dueClips = clips.Where(c => IsDue(c, activeModel, hashes)).ToList();
            var dueModels = dueClips.Where(c => activeModel is not null && c.Model != activeModel).Select(c => c.Model).Distinct().ToList();
            var dueCategories = dueClips.Where(c => c.CategoryId is { } id && c.CategoryHash is { } stored && hashes.TryGetValue(id, out var now) && now != stored)
                .Select(c => categories.TryGetValue(c.CategoryId!, out var dto) ? dto.Name : c.CategoryId!).Distinct().ToList();
            (Guid ProjectId, int Done, int Total)? running;
            lock (_extractSync) running = _reclassify;
            // N2: composed clips sit in the same list, marked (156 A).
            var composedClips = ComposedClips(projectId, folder, voices, categories, language, clips, data, only);
            list.AddRange(only is null ? composedClips : composedClips.Where(c => only.Includes(c.Id, c.ItemId, composed: true)));
            // Every clip, real then composed, as the counters and the filters' choices see it.
            var every = clips.Select(c => (c.State, c.VoiceId, c.CategoryId))
                .Concat(composedClips.Select(c => (c.State, c.VoiceId, c.CategoryId))).ToList();
            var characterChoices = voices.Values.OrderBy(v => v.Position).Select(v => new ClipOptionDto(v.Id.ToString("D"), v.Name, 0)).ToList();
            var categoryChoices = active.Select(c => new ClipCategoryChoiceDto(c.Id, c.Name, c.Kind)).ToList();
            var voiceOptions = every.Where(c => c.VoiceId is not null).GroupBy(c => c.VoiceId!.Value)
                .Select(g => new ClipOptionDto(g.Key.ToString("D"), voices.TryGetValue(g.Key, out var voice) ? voice.Name : "", g.Count()))
                .OrderBy(o => o.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            var categoryOptions = every.Where(c => c.CategoryId is not null).GroupBy(c => c.CategoryId!)
                // A category no longer in the template has no name: the Desktop shows it as retired (review 10).
                .Select(g => new ClipOptionDto(g.Key, categories.TryGetValue(g.Key, out var category) ? category.Name : "", g.Count()))
                .OrderBy(o => o.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            return new ClipLibraryDto(projectId, every.Count(c => c.State != ClipState.Rejected), every.Count(c => c.State == ClipState.Published),
                every.Count(c => c.State == ClipState.Pending), list, voiceOptions, categoryOptions, every.Count(c => c.State == ClipState.Rejected),
                dueClips.Count, running is { } r && r.ProjectId == projectId ? new ReclassifyProgressDto(r.Done, r.Total) : null,
                characterChoices, categoryChoices, activeModel, dueModels, dueCategories, ReadProcessing().ClipMaxSeconds * 1000L,
                composedClips.Count(c => c.State != ClipState.Rejected), revision, Order: LibraryOrderOf(folder), RemovesEcho: EchoNow());
        }
    }

    /// <summary>How many decisions «Deshacer» can take back for each clip: the chain of edits that led to it (D112
    /// point 10).</summary>
    static Dictionary<string, int> UndoSteps(IReadOnlyList<ClipEditRecord> edits)
    {
        // Edits by the clips they produced, oldest first, so each step back is a lookup (review 12).
        var byProduct = new Dictionary<string, List<ClipEditRecord>>();
        foreach (var edit in edits)
            foreach (var id in edit.After)
                (byProduct.TryGetValue(id, out var list) ? list : byProduct[id] = []).Add(edit);
        var steps = new Dictionary<string, int>();
        foreach (var id in byProduct.Keys)
        {
            var count = 0;
            var at = id;
            var below = long.MaxValue;
            // Follow each edit back to the first clip it replaced, through older edits only.
            while (count < 1000 && byProduct.TryGetValue(at, out var candidates))
            {
                var edit = candidates.LastOrDefault(e => e.Id < below);
                if (edit is null) break;
                count++;
                below = edit.Id;
                if (edit.Before.Count == 0) break;
                at = edit.Before[0].Id;
            }
            steps[id] = count;
        }
        return steps;
    }

    /// <summary>A piece of a clip's master as raw 48 kHz mono 16-bit samples, at most 30 s (like S4's source
    /// audio, D89); empty past its end. D251: levelled when the project evens out its clips, so both clients hear it so; D316: with its
    /// character's tone when Ajustes evens it out.</summary>
    public byte[] ReadClipAudio(Guid projectId, string clipId, long startMs, long lengthMs)
    {
        string path;
        IReadOnlyList<(long StartMs, long EndMs)>? pieces;
        bool level;
        (string Folder, Guid Voice)? toned = null;
        lock (_sync)
        {
            if (EvenToneOn() && ProjectFolder(projectId) is var folder && ClipSource(folder, clipId).Speaker is { } voice) toned = (folder, voice);
        }
        // Before the clip is looked for, not after: measuring takes a while the first time, and the project may be renamed meanwhile.
        var tone = toned is { } of ? ToneOf(of.Folder, of.Voice) : null;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            (path, _, pieces) = ClipSource(folder, clipId);
            level = LevelFor(folder);
        }
        try
        {
            if (tone is not null)
            {
                var whole = _evened.Read(path, new Evening(tone, pieces), level);
                var at = Math.Min(Math.Max(0, startMs) * 48 * 2, whole.Length);
                return whole.AsSpan((int)at, (int)Math.Min(Math.Clamp(lengthMs, 0, 30000) * 48 * 2, whole.Length - at)).ToArray();
            }
            using var stream = File.OpenRead(path);
            var (dataStart, dataLength) = WavData(stream);
            var from = Math.Max(0, startMs) * 48 * 2;
            var length = Math.Clamp(lengthMs, 0, 30000) * 48 * 2;
            if (from >= dataLength) return [];
            length = Math.Min(length, dataLength - from);
            var bytes = new byte[length];
            stream.Position = dataStart + from;
            stream.ReadExactly(bytes);
            if (level) ClipLevel.Apply(bytes, _levels.GainOf(path));
            return bytes;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or EndOfStreamException)
        {
            throw new ClipperException(ErrorCodes.ClipAudioFailed, $"{path}: {ex.Message}", ClipperException.Arg("id", clipId), ex);
        }
    }

    /// <summary>Where the samples of a PCM WAV start and how many bytes they take.</summary>
    static (long Start, long Length) WavData(Stream stream)
    {
        Span<byte> header = stackalloc byte[12];
        stream.ReadExactly(header);
        if (!header[..4].SequenceEqual("RIFF"u8) || !header[8..12].SequenceEqual("WAVE"u8)) throw new InvalidDataException("not a WAV file");
        Span<byte> chunk = stackalloc byte[8];
        while (stream.Position + 8 <= stream.Length)
        {
            stream.ReadExactly(chunk);
            var size = BinaryPrimitives.ReadUInt32LittleEndian(chunk[4..]);
            if (chunk[..4].SequenceEqual("data"u8)) return (stream.Position, Math.Min(size, stream.Length - stream.Position));
            stream.Position += size + (size & 1);
        }
        throw new InvalidDataException("no data chunk");
    }
}
