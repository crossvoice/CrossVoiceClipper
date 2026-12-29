using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

// D317: the automatic pass. Each line is parts a character said in one scene, from two to four (D320), joined with its own pause or inside a word both
// have, where they sound alike (SceneJoins). The sound chooses the joins, the language model the ones that read as a line and their category, and each
// line made is listened to again before it reaches the Library.
public sealed partial class ClipperEngine
{
    const string ScenePrefix = "composition_scene:";

    /// <summary>What is known of a character's possible lines, kept with the project so that only new ones are asked about:
    /// <see cref="Categories"/> the categories <see cref="Category"/> was chosen among ("" for none), and
    /// <see cref="Out"/> why a line that was made was left out.</summary>
    sealed record SceneState(string? Categories, Dictionary<string, int> Sense, Dictionary<string, string> Category, Dictionary<string, string> Out)
    {
        public static SceneState New => new(null, [], [], []);
    }

    /// <summary>A character whose scenes the pass still has to look at.</summary>
    sealed record SceneDue(Guid VoiceId, string VoiceName, string PhrasesKey, IReadOnlyList<PhraseRecord> Phrases, string Signature);

    /// <summary>A character's possible lines, the ones that sound best first, and its usual pause; kept while its phrases stay the same.</summary>
    sealed record SceneWork(Guid ProjectId, Guid VoiceId, string PhrasesKey, IReadOnlyList<SceneLine> Lines, long PauseMs);

    /// <summary>The characters measured last, so that a rejected line does not measure its character's files again.</summary>
    readonly List<SceneWork> _sceneWorks = [];
    const int SceneWorksKept = 6;

    /// <summary>The lines this Clipper could not read, give a category or make, left for when it starts again: one that fails does not keep the
    /// others from being made. Under <see cref="_extractSync"/>.</summary>
    readonly HashSet<(Guid VoiceId, string Key)> _sceneSkipped = [];

    /// <summary>Steps in a row where every line failed: from <see cref="MaxSceneFailures"/> on it is not the lines.</summary>
    int _sceneFailures;
    const int MaxSceneFailures = 3;

    /// <summary>The running step of the pass, to stop it when its file has to move. Under <see cref="_extractSync"/>.</summary>
    CancellationTokenSource? _composeJob;

    SceneWork? KeptWork(Guid projectId, SceneDue due)
    {
        lock (_sceneWorks) return _sceneWorks.Find(w => w.ProjectId == projectId && w.VoiceId == due.VoiceId && w.PhrasesKey == due.PhrasesKey);
    }

    static SceneState ReadScenes(string folder, Guid voiceId)
    {
        try { return JsonSerializer.Deserialize<SceneState>(ProjectStore.ReadSetting(folder, $"{ScenePrefix}{voiceId:N}") ?? "null") ?? SceneState.New; }
        catch (JsonException) { return SceneState.New; }
    }

    static void WriteScenes(string folder, Guid voiceId, SceneState? state) =>
        ProjectStore.WriteSetting(folder, $"{ScenePrefix}{voiceId:N}", state is null ? null : JsonSerializer.Serialize(state));

    /// <summary>Changes what is known of a character's lines, unless the project was closed or the character removed meanwhile.</summary>
    void ChangeScenes(Guid projectId, Guid voiceId, Func<SceneState, SceneState> change)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            if (ProjectStore.ReadVoiceList(folder).Any(v => v.Id == voiceId)) WriteScenes(folder, voiceId, change(ReadScenes(folder, voiceId)));
        }
    }

    // ------------------------------------------------------------------ in the Compositor's inventory (D319)

    const string JoinedPrefix = "composition_inventory:";
    /// <summary>Under <see cref="ComposedFolder"/>: the sound of the lines the inventory has and the Library does not.</summary>
    const string JoinedFolder = "inventory";

    static string InProject(string folder, string file) => Path.Combine(folder, file.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>The lines joined inside a scene that are in the inventory alone: they read well and sound well, and none of the project's categories
    /// takes them, or theirs has no room.</summary>
    static List<JoinedLine> ReadJoined(string folder, Guid voiceId)
    {
        try { return JsonSerializer.Deserialize<List<JoinedLine>>(ProjectStore.ReadSetting(folder, $"{JoinedPrefix}{voiceId:N}") ?? "[]") ?? []; }
        catch (JsonException) { return []; }
    }

    static void WriteJoined(string folder, Guid voiceId, List<JoinedLine> lines) =>
        ProjectStore.WriteSetting(folder, $"{JoinedPrefix}{voiceId:N}", lines.Count == 0 ? null : JsonSerializer.Serialize(lines));

    /// <summary>Every line joined inside a scene of a character, whatever was decided about it: the Library's and the inventory's.</summary>
    static List<JoinedLine> Joins(string folder, Guid voiceId, IReadOnlyList<ComposedRecord> composed) =>
        [.. composed.Where(c => c.VoiceId == voiceId && IsScene(c)).Select(c => new JoinedLine(c.Id, c.LineKey, c.Text, c.MasterFile, c.DurationMs, c.Cleaned,
            [c.Pieces[0], .. c.Pieces.Skip(1).Select(p => p with { JoinMs = c.DurationMs })])), .. ReadJoined(folder, voiceId)];

    /// <summary>The ones the inventory shows: not what was rejected or removed, nor a line of a file that is gone or of a voice that is not surely the
    /// character's (D230). Called inside the Engine's lock.</summary>
    static List<JoinedLine> ListedJoins(string folder, Recognition r, Guid voiceId, Inventory inventory, IReadOnlyList<ClipRecord>? clips = null, IReadOnlyList<ComposedRecord>? composed = null)
    {
        composed ??= ProjectStore.ReadComposed(folder);
        var all = Joins(folder, voiceId, composed);
        if (all.Count == 0) return [];
        HashSet<string> gone = [.. composed.Where(c => c.VoiceId == voiceId && c.State == ClipState.Rejected).Select(c => c.LineKey),
            .. ReadRetired(folder).GetValueOrDefault(voiceId.ToString("N")) ?? [], .. ProjectStore.ReadDeletedLines(folder, voiceId)];
        var items = r.Sources.Items.Select(i => i.Id).ToHashSet();
        var doubtful = new DoubtfulVoices(clips ?? ProjectStore.ReadClipVoices(folder), r);
        return [.. all.Where(j => !gone.Contains(j.LineKey) && !inventory.Runs.ContainsKey(j.Key)
                && j.Pieces.All(p => items.Contains(p.ItemId) && !doubtful.Has(voiceId, p.PhraseId) && !doubtful.Over(voiceId, p.ItemId, p.StartMs, p.EndMs)))
            .DistinctBy(j => j.Key, StringComparer.Ordinal)];
    }

    /// <summary>What a client compares to know whether to read the inventory again (<see cref="Inventory.Version"/>), with its joined lines.</summary>
    static string VersionOf(Inventory inventory, IReadOnlyList<JoinedLine> joined) =>
        joined.Count == 0 ? inventory.Version : ShortHash(inventory.Version + string.Join(';', joined.Select(j => j.Id)));

    static InventoryJoinDto JoinDto(JoinedLine line) => new([.. line.Pieces.Skip(1).Select(p => new JoinPlaceDto(p.Join!,
        p.Join == SceneJoinKinds.Word ? p.Text.Trim().Split(' ')[0].TrimEnd('.', ',', ';', ':', '!', '?', '…') : null))], line.DurationMs,
        [.. line.Pieces.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs, p.Key))]);

    /// <summary>The inventory's own lines go, to be made again (D217); not the ones a line of the Library is made of, whose other pieces could not be
    /// changed without them. Called inside the Engine's lock.</summary>
    static void DropJoined(string folder, Guid voiceId)
    {
        var lines = ReadJoined(folder, voiceId);
        if (lines.Count == 0) return;
        var used = ProjectStore.ReadComposed(folder).Where(c => c.VoiceId == voiceId && !IsScene(c))
            .SelectMany(c => Stretches(c.Pieces)).Where(s => s.Count > 1).Select(s => Composition.ClipId(voiceId, s.Select(p => (p.ItemId, p.StartMs, p.EndMs)))).ToHashSet();
        WriteJoined(folder, voiceId, [.. lines.Where(l => used.Contains(l.Id))]);
        foreach (var line in lines.Where(l => !used.Contains(l.Id))) TryDelete(InProject(folder, line.MasterFile));
    }

    /// <summary>A line's pieces by the sound they have: each loose one by itself, and the ones joined inside a scene in a row.</summary>
    static List<List<ComposedPieceRecord>> Stretches(IReadOnlyList<ComposedPieceRecord> pieces)
    {
        var result = new List<List<ComposedPieceRecord>>();
        foreach (var piece in pieces)
            if (piece.Join is not null && result.Count > 0) result[^1].Add(piece);
            else result.Add([piece]);
        return result;
    }

    /// <summary>Retention, with the composed masters' (<see cref="SweepComposed"/>): the lines whose file or sound is gone, and the sounds no line names.</summary>
    static int SweepJoined(string folder)
    {
        var place = Path.Combine(folder, ComposedFolder, JoinedFolder);
        if (!Directory.Exists(place)) return 0;
        var items = ProjectStore.ReadSources(folder).Items.Select(i => i.Id).ToHashSet();
        var kept = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var voice in ProjectStore.ReadVoiceList(folder))
        {
            var lines = ReadJoined(folder, voice.Id);
            var here = lines.Where(l => l.Pieces.All(p => items.Contains(p.ItemId)) && File.Exists(InProject(folder, l.MasterFile))).ToList();
            if (here.Count < lines.Count) WriteJoined(folder, voice.Id, here);
            kept.UnionWith(here.Select(l => Path.GetFileName(l.MasterFile)));
        }
        var removed = 0;
        foreach (var file in Directory.EnumerateFiles(place, "*.wav"))
        {
            if (kept.Contains(Path.GetFileName(file))) continue;
            try { File.Delete(file); removed++; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return removed;
    }

    static string ShortHash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];

    static string CategoriesKey(IEnumerable<CategoryDto> speech) =>
        ShortHash(string.Join('\n', speech.OrderBy(c => c.Id, StringComparer.Ordinal).Select(c => c.Id + JsonSerializer.Serialize(ExtractionRules.ClassificationText(c)))));

    /// <summary>The characters whose phrases, or the project's categories, are not the ones the pass last finished with. Called inside the
    /// Engine's lock.</summary>
    List<SceneDue> DueScenes(ScannedProject project, Recognition r, IReadOnlyList<ClipRecord>? clips = null)
    {
        var due = new List<SceneDue>();
        var (_, speech) = ActiveCategories(project);
        // Without categories nothing goes to the Library, and the inventory is made all the same (D320).
        clips ??= ProjectStore.ReadClipVoices(project.Folder);
        var tried = ReadTried(project.Folder);
        var asked = $"{SceneJoins.Revision}|{CategoriesKey(speech)}|{PerCategory}";
        foreach (var voice in r.Voices.Values.OrderBy(v => v.Position))
        {
            var (chosen, key) = Chosen(r, voice.Id, clips);
            if (chosen.Count == 0) continue;
            var signature = ShortHash($"{asked}|{key}");
            bool failed;
            lock (_extractSync) failed = _composeFailed.Contains($"{voice.Id:N}|{signature}");
            if (!failed && tried.GetValueOrDefault(voice.Id.ToString("N")) != signature) due.Add(new SceneDue(voice.Id, voice.Name, key, chosen, signature));
        }
        return due;
    }

    /// <summary>An audio copy, kept in its place until <see cref="EndDecode"/>.</summary>
    string HoldAudio(Guid projectId, Guid itemId)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var file = RecognitionFor(projectId, folder).Sources.Items.FirstOrDefault(i => i.Id == itemId)?.AudioFile
                ?? throw new ClipperException(ErrorCodes.ComposerLineInvalid, $"{itemId:D} has no audio copy", ClipperException.Arg("reason", "pieces"));
            var path = AudioPath(folder, file);
            lock (_decodeSync) _decodes++;
            return path;
        }
    }

    /// <summary>A character's possible lines: every pair of its sentences in one scene that can make one, of those the ones whose sound goes together, and
    /// the longer ones these make (D320), of <paramref name="parts"/> at most.</summary>
    async Task<SceneWork> SceneWorkAsync(Guid projectId, SceneDue due, CancellationToken cancellation, int parts = SceneJoins.MaxParts)
    {
        if (parts == SceneJoins.MaxParts && KeptWork(projectId, due) is { } kept) return kept;
        var said = new List<(PhraseRecord Phrase, string Words, long? Previous, long? Next)>();
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var r = RecognitionFor(projectId, folder);
            using var reader = new ProjectStore.Reader(folder);
            foreach (var file in due.Phrases.GroupBy(p => p.ItemId))
            {
                var words = reader.Words(file.Select(p => p.Id));
                foreach (var p in file)
                {
                    if (!words.TryGetValue(p.Id, out var json)) continue;
                    var (previous, next) = r.Neighbours.GetValueOrDefault(p.Id);
                    said.Add((p, json, previous, next));
                }
            }
        }
        var phrases = new List<ScenePhrase>();
        foreach (var (p, json, previous, next) in said)
            if (ProjectStore.ParseWords(p.Id, json) is { Count: > 0 } list) phrases.Add(new ScenePhrase(p.Id, p.ItemId, p.Text, list, previous, next));
        var fitting = new List<SceneLine>();
        var (files, failed) = (0, 0);
        var sentences = SceneJoins.Sentences(phrases);
        var known = new SceneJoins.Said(sentences);
        foreach (var file in SceneJoins.Lines(sentences, cancellation, known).GroupBy(l => l.First.ItemId))
        {
            files++;
            cancellation.ThrowIfCancellationRequested();
            var words = file.Where(l => l.Kind == SceneJoinKinds.Word).ToList();
            var pauses = file.Where(l => l.Kind == SceneJoinKinds.Pause).ToList();
            var (spokenWords, whole) = (new Places(), new Places());
            var request = new SceneFitRequest(spokenWords.Spans,
                words.Select(l => (spokenWords.Of(l.First.Words[l.FirstEnd]), spokenWords.Of(l.Second.Words[l.SecondStart]))).ToList(), whole.Spans,
                pauses.Select(l => (whole.Of(l.First.StartMs, l.First.EndMs), whole.Of(l.Second.StartMs, l.Second.EndMs))).ToList());
            try
            {
                var audio = HoldAudio(projectId, file.Key);
                try
                {
                    var fits = await _clipAudio.SceneFitAsync(audio, request, cancellation).ConfigureAwait(false);
                    List<SceneLine> joins = [.. words.Select((l, i) => SceneJoins.Fitting(l, fits.Words[i])).OfType<SceneLine>(),
                        .. pauses.Select((l, i) => SceneJoins.Fitting(l, fits.Phrases[i])).OfType<SceneLine>()];
                    fitting.AddRange(joins);
                    var ends = SceneJoins.Ends(joins, parts);
                    if (ends.Count == 0) continue;
                    var places = new Places();
                    var pairs = ends.Select(e => (places.Of(e.First.StartMs, e.First.EndMs), places.Of(e.Second.StartMs, e.Second.EndMs))).ToList();
                    var alike = (await _clipAudio.SceneFitAsync(audio, new SceneFitRequest([], [], places.Spans, pairs), cancellation).ConfigureAwait(false)).Phrases
                        .Zip(ends).Where(x => SceneJoins.Alike(x.First)).Select(x => x.Second).ToHashSet();
                    fitting.AddRange(SceneJoins.Longer(joins, known, (a, b) => alike.Contains(a.StartMs < b.StartMs ? (a, b) : (b, a)), parts, cancellation));
                }
                finally { EndDecode(); }
            }
            catch (Exception ex) when (IsSceneFailure(ex, cancellation))
            {
                // A file whose audio cannot be read gives no line; the character's others do.
                failed++;
                SceneFailed(due, ex);
                if (failed == MaxSceneFailures && failed == files) throw;
            }
        }
        if (failed > 0 && failed == files) throw new ClipperException(ErrorCodes.ExtractionFailed, $"none of {files} files could be measured", ClipperException.Arg("reason", "audio"));
        // A live check of longer lines gets every one that fits.
        if (parts != SceneJoins.MaxParts) return new SceneWork(projectId, due.VoiceId, due.PhrasesKey, fitting, SceneJoins.UsualPause(phrases));
        var work = new SceneWork(projectId, due.VoiceId, due.PhrasesKey, SceneJoins.Best(fitting), SceneJoins.UsualPause(phrases));
        // One that lacks a file is not kept: the next time it may be there.
        if (failed == 0)
            lock (_sceneWorks)
            {
                _sceneWorks.RemoveAll(w => w.ProjectId != projectId || w.VoiceId == due.VoiceId);
                if (_sceneWorks.Count >= SceneWorksKept) _sceneWorks.RemoveAt(0);
                _sceneWorks.Add(work);
            }
        return work;
    }

    /// <summary>A failure of one file or one line, which the rest of the pass goes on without.</summary>
    static bool IsSceneFailure(Exception ex, CancellationToken cancellation) =>
        !cancellation.IsCancellationRequested && ex is ClipperException or IOException or UnauthorizedAccessException or InvalidDataException;

    void SceneFailed(SceneDue due, Exception ex) =>
        SafeLog(DiagnosticLevels.Warning, EventCodes.CompositionFailed, new Dictionary<string, string> { ["voice"] = due.VoiceName, ["category"] = "" }, ex.ToString());

    /// <summary>The stretches of a file to measure, each once.</summary>
    sealed class Places
    {
        readonly Dictionary<(long, long), int> _at = [];
        public List<(long StartMs, long EndMs)> Spans { get; } = [];

        public int Of(PhraseWord word) => Of(word.StartMs, word.EndMs);

        public int Of(long startMs, long endMs)
        {
            if (_at.TryGetValue((startMs, endMs), out var at)) return at;
            Spans.Add((startMs, endMs));
            return _at[(startMs, endMs)] = Spans.Count - 1;
        }
    }

    /// <summary>A live check's view of a character's possible lines, before the language model reads any.</summary>
    internal async Task<(IReadOnlyList<SceneLine> Lines, long PauseMs)> ScenesForCheckAsync(Guid projectId, Guid voiceId, CancellationToken cancellation,
        int parts = SceneJoins.MaxParts)
    {
        SceneDue due;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var r = RecognitionFor(projectId, folder);
            var (chosen, key) = Chosen(r, voiceId, ProjectStore.ReadClipVoices(folder));
            due = new SceneDue(voiceId, r.Voices[voiceId].Name, key, chosen, "");
        }
        var work = await SceneWorkAsync(projectId, due, cancellation, parts).ConfigureAwait(false);
        return (work.Lines, work.PauseMs);
    }

    /// <summary>A live check's own reading of some lines, by the active language model.</summary>
    internal async Task<IReadOnlyList<(int Score, string? Reason)>> JudgeForCheckAsync(string character, IReadOnlyList<SceneLine> lines, CancellationToken cancellation)
    {
        IReadOnlyList<(int, string?)> result = [];
        await AsUserAsync(async () => result = await ReadLinesAsync(character, lines, cancellation).ConfigureAwait(false)).ConfigureAwait(false);
        return result;
    }

    /// <summary>A live check's lines made as the pass makes them, into a folder of its own: why each one would be left out, or null.</summary>
    internal async Task<IReadOnlyList<(string? Fault, SceneJoinResult? Result, string Wav)>> MakeForCheckAsync(Guid projectId, IReadOnlyList<SceneLine> lines, long pauseMs, string folder,
        CancellationToken cancellation)
    {
        var result = new List<(string?, SceneJoinResult?, string)>();
        foreach (var line in lines)
        {
            var wav = Path.Combine(folder, ShortHash(line.Key) + ".wav");
            var audio = HoldAudio(projectId, line.First.ItemId);
            try
            {
                var made = await _clipAudio.SceneJoinAsync(audio, line, pauseMs, true, EchoNow(), wav, cancellation).ConfigureAwait(false);
                var fault = SceneJoins.Fault(line, made);
                if (fault is null && !SceneJoins.StillSays(line.Text, (await _clipAudio.HeardAsync([wav], null, cancellation).ConfigureAwait(false))[0])) fault = ComposeOutcomes.Heard;
                result.Add((fault, made, wav));
            }
            catch (Exception ex) when (IsSceneFailure(ex, cancellation)) { result.Add((ex.Message, null, wav)); }
            finally { EndDecode(); }
        }
        return result;
    }

    /// <summary>What the language model says of some lines: how each reads, and a second time, one by one, those of more than two parts that read well
    /// (D320). A score below zero is no answer.</summary>
    async Task<IReadOnlyList<(int Score, string? Reason)>> ReadLinesAsync(string character, IReadOnlyList<SceneLine> lines, CancellationToken cancellation)
    {
        var scores = (await _composer.JudgeAsync(character, lines.Select(SceneJoins.Display).ToList(), cancellation).ConfigureAwait(false)).Select(s => (s.Score, (string?)s.Reason)).ToList();
        var again = Enumerable.Range(0, scores.Count).Where(i => lines[i].Then is not null && SceneJoins.ReadsWell(lines[i], scores[i].Score)).ToList();
        if (again.Count == 0) return scores;
        var whole = await _composer.WholeAsync(again.Select(i => SceneJoins.Display(lines[i])).ToList(), cancellation).ConfigureAwait(false);
        foreach (var (i, sure) in again.Zip(whole))
            if (sure is null) scores[i] = (-1, null);
            else if (sure < SceneJoins.MinWhole) scores[i] = (SceneJoins.BrokenSense, null);
        return scores;
    }

    void SetComposing(Guid projectId, CompositionStage stage, string? voice, int done, int total)
    {
        lock (_extractSync) _composing = (projectId, stage, voice, done, total);
        RaiseExtraction(projectId);
    }

    /// <summary>One step of the automatic pass (D212, D317): once the open project's running queue has no file left to extract, the first character
    /// whose scenes are not looked at goes one step further: the language model reads some of its possible lines, or gives a category to the
    /// ones that read well, or some of those are made, listened to and stored pending. Returns whether it did any work, so the worker looks
    /// again.</summary>
    async Task<bool> ComposeStepAsync()
    {
        Guid? open;
        lock (_acquisitionSync) open = _openProject;
        if (open is not { } projectId || !_clipAudio.Ready) return false;
        SceneDue due;
        List<CategoryDto> speech;
        string model;
        try
        {
            lock (_sync)
            {
                var folder = ProjectFolder(projectId);
                if (ReadRun(folder) != ExtractionRun.Running || !CompositionFor(folder)) return false;
                if (ExtractionWorkAhead()) return false;
                var project = Readable(Find(RequireRoot(), projectId));
                var r = RecognitionFor(projectId, folder);
                if (r.Current.Count == 0) return false;
                // D230: lines built from a doubtful voice go before the pass looks for what is due.
                if (DropDoubtfulComposed(folder, r) > 0) RaiseClips(projectId, ClipSelection.AllComposed());
                if (DueScenes(project, r).FirstOrDefault() is not { } first)
                {
                    bool wasRunning;
                    lock (_extractSync)
                    {
                        wasRunning = _composing is { } c && c.Project == projectId && c.Stage != CompositionStage.Done;
                        if (wasRunning) _composing = (projectId, CompositionStage.Done, null, 0, 0);
                    }
                    if (wasRunning) RaiseExtraction(projectId);
                    return false;
                }
                due = first;
                speech = [.. ActiveCategories(project).Speech];
                model = ActiveLlmName();
            }
        }
        catch (ClipperException)
        {
            return false;
        }

        using var stop = new CancellationTokenSource();
        lock (_extractSync)
        {
            _extractJob = _composeJob = stop;
            _extractProject = projectId;
        }
        var jobLlm = ActiveLlmId();
        // A pause between the check above and the job being published found nothing to stop (review of N2).
        try
        {
            lock (_sync)
                if (ReadRun(ProjectFolder(projectId)) != ExtractionRun.Running)
                {
                    lock (_extractSync) (_extractJob, _composeJob, _extractProject) = (null, null, null);
                    return false;
                }
        }
        catch (ClipperException)
        {
            lock (_extractSync) (_extractJob, _composeJob, _extractProject) = (null, null, null);
            return false;
        }
        try
        {
            await SceneStepAsync(projectId, due, speech, model, stop.Token).ConfigureAwait(false);
        }
        catch (Exception) when (stop.IsCancellationRequested)
        {
            // Paused, cancelled or the project closed: the character goes on later from what is stored.
        }
        catch (OperationCanceledException)
        {
        }
        catch (ClipperException ex) when (ex.Code == ErrorCodes.ModelsLlmLoadFailed)
        {
            // The language model did not load (s8.1): the queue pauses with the reason, as extraction does.
            try
            {
                if (_llmFailure?.LlmId != jobLlm) _llmFailure = new LlmFailure(jobLlm, LoadReason(ex));
                SafeLog(DiagnosticLevels.Error, ex.Code, ex.Args, ex.ToString());
                lock (_sync)
                {
                    var folder = ProjectFolder(projectId);
                    if (ReadRun(folder) == ExtractionRun.Running)
                    {
                        ProjectStore.WriteSetting(folder, ExtractionKey, ExtractionPausedValue);
                        Log(DiagnosticLevels.Info, EventCodes.ExtractionPaused, new Dictionary<string, string>
                        {
                            ["project"] = projectId.ToString("D"), ["reason"] = _llmFailure?.Reason ?? "start",
                        });
                    }
                }
            }
            catch (ClipperException store)
            {
                SafeLog(DiagnosticLevels.Error, ErrorCodes.StorageFailed, null, store.ToString());
            }
        }
        catch (Exception ex) when (ex is ClipperException or IOException or UnauthorizedAccessException or InvalidDataException)
        {
            // Anything else: the character waits until Clipper starts again or it says something new, so the pass never loops on a failure.
            SceneFailed(due, ex);
            lock (_extractSync) _composeFailed.Add($"{due.VoiceId:N}|{due.Signature}");
        }
        finally
        {
            lock (_extractSync)
            {
                _extractJob = null;
                _composeJob = null;
                _extractProject = null;
                if (_composing is { } c && c.Project == projectId && c.Stage != CompositionStage.Done) _composing = (projectId, CompositionStage.Waiting, null, c.Done, c.Total);
            }
            RaiseExtraction(projectId);
        }
        return true;
    }

    /// <summary>The next thing to do for a character: read, give a category, make, or nothing more.</summary>
    async Task SceneStepAsync(Guid projectId, SceneDue due, IReadOnlyList<CategoryDto> speech, string model, CancellationToken cancellation)
    {
        void Running()
        {
            cancellation.ThrowIfCancellationRequested();
            lock (_sync)
                if (ReadRun(ProjectFolder(projectId)) != ExtractionRun.Running) throw new OperationCanceledException();
        }
        void Skip(IEnumerable<SceneLine> lines)
        {
            lock (_extractSync) _sceneSkipped.UnionWith(lines.Select(l => (due.VoiceId, l.Key)));
        }
        if (KeptWork(projectId, due) is null) SetComposing(projectId, CompositionStage.Inventory, due.VoiceName, 0, 0);
        var work = await SceneWorkAsync(projectId, due, cancellation).ConfigureAwait(false);

        // What is stored is read once the files are measured, which can take minutes: a line rejected or «Volver a componer» meanwhile counts, and
        // so does one that comes between looking for something to do and noting that there is nothing.
        SceneState state;
        List<SceneLine> open, unread, unplaced, next = [], spare = [];
        Dictionary<string, JoinedLine> joined;
        HashSet<string> orders;
        var categories = CategoriesKey(speech);
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            state = ReadScenes(folder, due.VoiceId);
            if (state.Categories != categories)
            {
                // Other categories: the lines were read already, but each is given its category again.
                state = state with { Categories = categories, Category = [] };
                ChangeScenes(projectId, due.VoiceId, s => s with { Categories = categories, Category = [] });
            }
            var mine = ProjectStore.ReadComposed(folder).Where(c => c.VoiceId == due.VoiceId).ToList();
            HashSet<string> gone = [.. mine.Select(c => c.LineKey), .. ReadRetired(folder).GetValueOrDefault(due.VoiceId.ToString("N")) ?? [],
                .. ProjectStore.ReadDeletedLines(folder, due.VoiceId)];
            lock (_extractSync) gone.UnionWith(_sceneSkipped.Where(k => k.VoiceId == due.VoiceId).Select(k => k.Key));
            var doubtful = new DoubtfulVoices(ProjectStore.ReadClipVoices(folder), RecognitionFor(projectId, folder));
            open = work.Lines.Where(l => !gone.Contains(l.Key) && !state.Out.ContainsKey(l.Key) && !RunsOverDoubtful(l, doubtful, due.VoiceId)).ToList();
            unread = open.Where(l => !state.Sense.ContainsKey(l.Key)).Take(SceneJoins.JudgeStep).ToList();
            unplaced = unread.Count > 0 || speech.Count == 0 ? [] : open.Where(l => SceneJoins.ReadsWell(l, state.Sense[l.Key]) && !state.Category.ContainsKey(l.Key)).Take(ClassifyChunkNow).ToList();
            joined = ReadJoined(folder, due.VoiceId).DistinctBy(j => j.LineKey).ToDictionary(j => j.LineKey, StringComparer.Ordinal);
            orders = [.. mine.Select(c => c.LineKey).Concat(joined.Keys).Select(SceneJoins.AnyOrder)];
            if (unread.Count == 0 && unplaced.Count == 0) next = NextScenes(work, open, state, mine);
            // D319: with the Library's lines done, the others that read well are the Compositor's: it has no categories to fit nor places to fill.
            if (unread.Count == 0 && unplaced.Count == 0 && next.Count == 0)
                spare = [.. BestFirst(open.Where(l => SceneJoins.ReadsWell(l, state.Sense[l.Key]) && !Kept(l)), state)
                    .DistinctBy(SceneJoins.Once).Take(SceneJoins.MakeStep)];
            if (unread.Count == 0 && unplaced.Count == 0 && next.Count == 0 && spare.Count == 0)
            {
                var tried = ReadTried(folder);
                tried[due.VoiceId.ToString("N")] = due.Signature;
                WriteTried(folder, tried);
                SafeLog(DiagnosticLevels.Info, EventCodes.CompositionDone, new Dictionary<string, string>
                {
                    ["voice"] = due.VoiceName, ["category"] = "", ["count"] = mine.Count(c => c.Origin == ComposedOrigin.Pass).ToString(CultureInfo.InvariantCulture),
                });
                return;
            }
        }
        // The character has it already, or one of the same words in another order (D320).
        bool Kept(SceneLine l) => joined.ContainsKey(l.Key) || (l.Then is not null || l.HasAlone) && orders.Contains(SceneJoins.Once(l));
        bool Settled(SceneLine l) => state.Sense.TryGetValue(l.Key, out var s) && (!SceneJoins.ReadsWell(l, s) || Kept(l));
        void Show(CompositionStage stage) => SetComposing(projectId, stage, due.VoiceName, work.Lines.Count - open.Count(l => !Settled(l)), work.Lines.Count);

        if (unread.Count > 0)
        {
            Show(CompositionStage.Proposing);
            var scores = await ReadLinesAsync(due.VoiceName, unread, cancellation).ConfigureAwait(false);
            Running();
            // One it gave no answer about was not read: no score is made up for it.
            var read = unread.Zip(scores).Where(x => x.Second.Score >= 0).ToList();
            Skip(unread.Except(read.Select(x => x.First)));
            ChangeScenes(projectId, due.VoiceId, s =>
            {
                foreach (var (line, (score, _)) in read) s.Sense[line.Key] = score;
                return s;
            });
            if (read.Count > 0) AddLog(projectId, due.VoiceName, null, null, model, read.Select(x => new ComposerLogLineDto(SceneJoins.Display(x.First),
                SceneJoins.ReadsWell(x.First, x.Second.Score) ? ComposeOutcomes.Reads : ComposeOutcomes.LowScore, x.Second.Score, x.Second.Reason)).ToList());
            return;
        }

        if (unplaced.Count > 0)
        {
            Show(CompositionStage.Proposing);
            var texts = new List<ClassifyCategory>();
            foreach (var c in speech)
            {
                var text = ExtractionRules.ClassificationText(c)!;
                if (!c.Texts.TryGetValue(Languages.English, out var english) || string.IsNullOrWhiteSpace(english.Definition))
                    text = await EnglishTextAsync(text, cancellation).ConfigureAwait(false);
                texts.Add(new ClassifyCategory(c.Id, text));
            }
            var units = unplaced.Select((l, i) => new ClassifyUnit($"s{i}", SceneJoins.Display(l).Split(' '), null, null)).ToList();
            var matches = await _classifier.ClassifyAsync(units, texts, _ => { }, _ => { }, cancellation).ConfigureAwait(false);
            Running();
            // The model can name a category for one of its sentences: the one that takes in most of the line is the line's.
            var found = matches.Where(m => m is { CategoryId: not null, Verified: true, Failed: false }).GroupBy(m => m.UnitId)
                .ToDictionary(g => g.Key, g => g.MaxBy(m => m.LastWord - m.FirstWord)!.CategoryId!);
            // A line it finds none for takes the one a phrase of its own has already, if it still is one of the project's.
            IReadOnlyList<(Guid ItemId, long StartMs, long EndMs, string CategoryId)> categorized;
            lock (_sync) categorized = ProjectStore.ReadCategorized(ProjectFolder(projectId), due.VoiceId);
            categorized = [.. categorized.Where(c => speech.Any(s => s.Id == c.CategoryId))];
            for (var i = 0; i < unplaced.Count; i++)
                if (!found.ContainsKey($"s{i}") && SceneJoins.Inherited(unplaced[i], categorized) is { } category) found[$"s{i}"] = category;
            var unanswered = matches.Where(m => m.Failed).Select(m => m.UnitId).Except(found.Keys).ToHashSet(StringComparer.Ordinal);
            Skip(unplaced.Where((_, i) => unanswered.Contains($"s{i}")));
            ChangeScenes(projectId, due.VoiceId, s =>
            {
                for (var i = 0; i < unplaced.Count; i++)
                    if (!unanswered.Contains($"s{i}")) s.Category[unplaced[i].Key] = found.GetValueOrDefault($"s{i}") ?? "";
                return s;
            });
            foreach (var group in unplaced.Select((l, i) => (Line: l, Unit: $"s{i}")).Where(x => !unanswered.Contains(x.Unit))
                         .Select(x => (x.Line, Category: found.GetValueOrDefault(x.Unit))).GroupBy(x => x.Category))
                AddLog(projectId, due.VoiceName, speech.FirstOrDefault(c => c.Id == group.Key)?.Name, null, model,
                    group.Select(x => new ComposerLogLineDto(SceneJoins.Display(x.Line), x.Category is null ? ComposeOutcomes.NoCategory : ComposeOutcomes.Fits)).ToList());
            return;
        }

        Show(CompositionStage.Montaging);
        // One the inventory has already goes to the Library as it is.
        var ready = next.Where(l => joined.ContainsKey(l.Key)).ToList();
        if (ready.Count > 0) await PlaceJoinedAsync(projectId, due, ready, state, model, cancellation).ConfigureAwait(false);
        next = [.. next.Except(ready)];
        if (next.Count + spare.Count > 0)
            await MakeScenesAsync(projectId, due, work.PauseMs, next.Count > 0 ? next : spare, next.Count > 0 ? state : null, model, Running, cancellation).ConfigureAwait(false);
    }

    /// <summary>Lines of the inventory a category has room for now: they are the Library's, pending, with the sound they have.</summary>
    async Task PlaceJoinedAsync(Guid projectId, SceneDue due, IReadOnlyList<SceneLine> lines, SceneState state, string model, CancellationToken cancellation)
    {
        var stored = new List<ComposedRecord>();
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var joined = ReadJoined(folder, due.VoiceId);
            foreach (var line in lines)
                if (joined.Find(j => j.LineKey == line.Key) is { } found)
                {
                    var from = InProject(folder, found.MasterFile);
                    // Without its sound it is made again at the next step.
                    if (File.Exists(from)) stored.Add(StoreScene(folder, due.VoiceId, found, state.Category[line.Key], model, from));
                    joined.Remove(found);
                    TryDelete(from);
                }
            WriteJoined(folder, due.VoiceId, joined);
        }
        await ScenesStoredAsync(projectId, due, stored, model, cancellation).ConfigureAwait(false);
    }

    /// <summary>A line joined inside a scene into the Library, pending. Called inside the Engine's lock.</summary>
    ComposedRecord StoreScene(string folder, Guid voiceId, JoinedLine line, string category, string model, string wav)
    {
        var target = Path.Combine(folder, ComposedFolder);
        var record = new ComposedRecord(line.Id, voiceId, category, line.Text, line.LineKey, null, null, ClipState.Pending,
            ComposedOrigin.Pass, model, line.Cleaned, $"{ComposedFolder}/{line.Id}.wav", Sha256Of(wav), line.DurationMs, line.Pieces, false, _time.GetUtcNow());
        ProjectStore.SaveComposed(folder, record, () =>
        {
            Directory.CreateDirectory(target);
            File.Copy(wav, Path.Combine(target, $"{line.Id}.wav"), overwrite: true);
        });
        return record;
    }

    /// <summary>What follows new lines in the Library: «Ver el modelo», their translation and the clients.</summary>
    async Task ScenesStoredAsync(Guid projectId, SceneDue due, IReadOnlyList<ComposedRecord> stored, string model, CancellationToken cancellation, bool log = true)
    {
        if (log && stored.Count > 0) AddLog(projectId, due.VoiceName, null, null, model, stored.Select(c => new ComposerLogLineDto(c.Text, ComposeOutcomes.Used)).ToList());
        RaiseClips(projectId, ClipSelection.AllComposed());
        if (stored.Count == 0) return;
        await TranslateComposedAsync(projectId, stored, cancellation).ConfigureAwait(false);
        RaiseClips(projectId, ClipSelection.AllComposed());
    }

    /// <summary>D230: whether a sentence of a line runs over a phrase that is not surely the character's; the phrase it starts in is.</summary>
    static bool RunsOverDoubtful(SceneLine line, DoubtfulVoices doubtful, Guid voiceId) => line.Parts.Any(p =>
        doubtful.Over(voiceId, p.Sentence.ItemId, p.Sentence.Words[p.From].StartMs, p.Sentence.Words[Math.Min(p.To, p.Sentence.Words.Count - 1)].EndMs));

    /// <summary>The ones that read best; of those, the ones with fewer joins (D320), and then the ones that sound best.</summary>
    static IEnumerable<SceneLine> BestFirst(IEnumerable<SceneLine> lines, SceneState state) =>
        lines.OrderByDescending(l => state.Sense[l.Key]).ThenBy(l => l.Joins.Count()).ThenBy(l => l.Cost);

    /// <summary>The lines to make now, the best first (<see cref="BestFirst"/>), while their category has room; none nearly
    /// the same as another of its category (D217), and no sentence in more than <see cref="SceneJoins.MaxPerSentence"/>.</summary>
    List<SceneLine> NextScenes(SceneWork work, IReadOnlyList<SceneLine> open, SceneState state, IReadOnlyList<ComposedRecord> mine)
    {
        var perCategory = PerCategory;
        var kept = mine.Where(c => c.State != ClipState.Rejected && c.CategoryId is not null).GroupBy(c => c.CategoryId!)
            .ToDictionary(g => g.Key, g => g.Select(c => c.LineKey).ToList());
        var made = mine.Where(c => c.State != ClipState.Rejected).Select(c => c.LineKey).ToHashSet(StringComparer.Ordinal);
        var uses = new Dictionary<SceneSentence, int>(ReferenceEqualityComparer.Instance);
        void Use(SceneLine l)
        {
            foreach (var s in l.Sentences.Distinct<SceneSentence>(ReferenceEqualityComparer.Instance)) uses[s] = uses.GetValueOrDefault(s) + 1;
        }
        foreach (var line in work.Lines.Where(l => made.Contains(l.Key))) Use(line);
        var next = new List<SceneLine>();
        foreach (var line in BestFirst(open, state))
        {
            if (next.Count == SceneJoins.MakeStep) break;
            if (state.Category.GetValueOrDefault(line.Key) is not { Length: > 0 } category) continue;
            var siblings = kept.TryGetValue(category, out var list) ? list : kept[category] = [];
            if (siblings.Count >= perCategory || siblings.Any(s => Composition.NearDuplicate(s, line.Key))) continue;
            if (line.Sentences.Any(s => uses.GetValueOrDefault(s) >= SceneJoins.MaxPerSentence)) continue;
            siblings.Add(line.Key);
            Use(line);
            next.Add(line);
        }
        return next;
    }

    /// <summary>Makes lines and stores the good ones: pending in the Library with the category <paramref name="placed"/> gives them, or, without it, in the
    /// Compositor's inventory (D319). A line is left out for good when a part was said over noise, when its parts do not run into each other, or when it
    /// no longer says its words.</summary>
    async Task MakeScenesAsync(Guid projectId, SceneDue due, long pauseMs, IReadOnlyList<SceneLine> lines, SceneState? placed, string model, Action running,
        CancellationToken cancellation)
    {
        bool clean;
        var echo = EchoNow();
        Dictionary<Guid, string?> spoken;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            clean = NoiseReductionFor(folder);
            spoken = ProjectStore.ReadPreparations(folder).ToDictionary(p => p.ItemId, p => p.Language);
        }
        var work = Path.Combine(_extractFolder, "scenes-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        try
        {
            var outcomes = new Dictionary<string, string>(StringComparer.Ordinal);
            var made = new List<(SceneLine Line, SceneJoinResult Result, string Wav, long DurationMs)>();
            var failed = new List<SceneLine>();
            for (var i = 0; i < lines.Count; i++)
            {
                var (raw, wav) = (Path.Combine(work, $"line{i}.raw.wav"), Path.Combine(work, $"line{i}.wav"));
                SceneJoinResult result;
                try
                {
                    var audio = HoldAudio(projectId, lines[i].First.ItemId);
                    try { result = await _clipAudio.SceneJoinAsync(audio, lines[i], pauseMs, clean, echo, raw, cancellation).ConfigureAwait(false); }
                    finally { EndDecode(); }
                    _sceneFailures = 0;
                }
                catch (Exception ex) when (IsSceneFailure(ex, cancellation))
                {
                    SceneFailed(due, ex);
                    failed.Add(lines[i]);
                    lock (_extractSync) _sceneSkipped.Add((due.VoiceId, lines[i].Key));
                    if (failed.Count == lines.Count && ++_sceneFailures >= MaxSceneFailures)
                    {
                        _sceneFailures = 0;
                        throw;
                    }
                    continue;
                }
                if (SceneJoins.Fault(lines[i], result) is { } fault)
                {
                    outcomes[lines[i].Key] = fault;
                    continue;
                }
                made.Add((lines[i], result, wav, Math.Max(1, ReadWavSamples(raw).Length / 48)));
            }
            await HearLinesAsync(projectId, made, spoken, cancellation).ConfigureAwait(false);
            foreach (var language in made.GroupBy(m => spoken.GetValueOrDefault(m.Line.First.ItemId)).ToList())
            {
                var heard = await _clipAudio.HeardAsync(language.Select(m => m.Wav).ToList(), language.Key, cancellation).ConfigureAwait(false);
                foreach (var (item, says) in language.Zip(heard))
                    if (!SceneJoins.StillSays(item.Line.Text, says)) outcomes[item.Line.Key] = ComposeOutcomes.Heard;
            }
            running();
            SetComposing(projectId, CompositionStage.Storing, due.VoiceName, 0, 0);
            var stored = new List<ComposedRecord>();
            var kept = new List<JoinedLine>();
            lock (_sync)
            {
                var folder = ProjectFolder(projectId);
                if (ProjectStore.ReadVoiceList(folder).All(v => v.Id != due.VoiceId)) return;
                var r = RecognitionFor(projectId, folder);
                var doubtful = new DoubtfulVoices(ProjectStore.ReadClipVoices(folder), r);
                foreach (var (line, result, wav, duration) in made.Where(m => !outcomes.ContainsKey(m.Line.Key)))
                {
                    // Its file was removed meanwhile, or what was taken around its words is a voice that is not surely the character's (D230).
                    if (r.Sources.Items.All(i => i.Id != line.First.ItemId)) continue;
                    if (result.Parts.Any(at => doubtful.Over(due.VoiceId, line.First.ItemId, at.StartMs, at.EndMs))) continue;
                    ComposedPieceRecord Piece(SceneSentence s, string text, string key, (long StartMs, long EndMs) at, string? join) =>
                        PieceRecord(new CutRun(s.ItemId, s.PhraseId, s.PhraseText, 0, 0, text, key, at.StartMs, at.EndMs, 1), r) with { Join = join, JoinMs = join is null ? null : duration };
                    var pieces = line.Parts.Zip(result.Parts, (part, at) => Piece(part.Sentence, part.Text, part.Key, at, part.Join)).ToList();
                    var id = Composition.ClipId(due.VoiceId, pieces.Select(p => (p.ItemId, p.StartMs, p.EndMs)));
                    if (ProjectStore.ReadComposedClip(folder, id) is not null) continue;
                    var whole = new JoinedLine(id, line.Key, SceneJoins.Display(line), $"{ComposedFolder}/{JoinedFolder}/{id}.wav", duration, clean, pieces);
                    if (placed is not null)
                    {
                        stored.Add(StoreScene(folder, due.VoiceId, whole, placed.Category[line.Key], model, wav));
                        continue;
                    }
                    Directory.CreateDirectory(Path.Combine(folder, ComposedFolder, JoinedFolder));
                    File.Copy(wav, InProject(folder, whole.MasterFile), overwrite: true);
                    kept.Add(whole);
                }
                if (kept.Count > 0) WriteJoined(folder, due.VoiceId, [.. ReadJoined(folder, due.VoiceId).ExceptBy(kept.Select(k => k.Id), l => l.Id), .. kept]);
            }
            ChangeScenes(projectId, due.VoiceId, s =>
            {
                foreach (var (key, outcome) in outcomes) s.Out[key] = outcome;
                // One that was not stored, such as a line whose edges are another stored line's, would be made at every step.
                foreach (var (line, _, _, _) in made)
                    if (!outcomes.ContainsKey(line.Key) && stored.All(c => c.LineKey != line.Key) && kept.All(k => k.LineKey != line.Key)) s.Out[line.Key] = ComposeOutcomes.Proposed;
                return s;
            });
            if (failed.Count < lines.Count) AddLog(projectId, due.VoiceName, null, null, model, lines.Except(failed).Select(l => new ComposerLogLineDto(SceneJoins.Display(l), outcomes.GetValueOrDefault(l.Key, placed is null ? ComposeOutcomes.Inventory : ComposeOutcomes.Used))).ToList());
            if (placed is not null) await ScenesStoredAsync(projectId, due, stored, model, cancellation, log: false).ConfigureAwait(false);
        }
        finally
        {
            try { if (Directory.Exists(work)) Directory.Delete(work, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>D322: the lines whose start or end may hold a bit of something else are heard once more, as clips are, and every line gets its master.</summary>
    async Task HearLinesAsync(Guid projectId, List<(SceneLine Line, SceneJoinResult Result, string Wav, long DurationMs)> made, Dictionary<Guid, string?> spoken,
        CancellationToken cancellation)
    {
        static string Raw(string wav) => Path.ChangeExtension(wav, ".raw.wav");
        var cut = made.Select(m => new ClipEdges(0, m.DurationMs)).ToList();
        foreach (var language in Enumerable.Range(0, made.Count).Where(i => made[i].Result.Doubtful).GroupBy(i => spoken.GetValueOrDefault(made[i].Line.First.ItemId)).ToList())
        {
            var words = new Dictionary<Guid, List<PhraseWord>>();
            var clips = language.Select(i =>
            {
                var (line, result, wav, duration) = made[i];
                var (first, last) = (line.First, line.Joins.Last().Second);
                if (!words.TryGetValue(first.ItemId, out var said))
                    lock (_sync) words[first.ItemId] = said = [.. ProjectStore.ReadPhraseWords(ProjectFolder(projectId), first.ItemId).Values.SelectMany(w => w).OrderBy(w => w.StartMs)];
                // The line starts where its first part does and ends where its last one ends: from there, its words' times in it.
                var (open, close) = (result.Parts[0].StartMs, duration - result.Parts[^1].EndMs);
                return new ClipToHear(Raw(wav), 0, duration, new ClipWordTimes(first.StartMs - open, first.Words[0].EndMs - open, last.EndMs + close, null, null), line.Text,
                    Beside(said, first.StartMs, first.EndMs).Before, Beside(said, last.StartMs, last.EndMs).After);
            }).ToList();
            foreach (var (i, edges) in language.Zip(await ListenAsync(clips, language.Key, cancellation).ConfigureAwait(false))) cut[i] = edges;
        }
        for (var i = 0; i < made.Count; i++)
        {
            var (line, result, wav, duration) = made[i];
            var length = Math.Max(1, cut[i].EndMs - cut[i].StartMs);
            await _clipAudio.TrimAsync(Raw(wav), cut[i].StartMs, length, wav, ExtractionRules.FadeMs, cancellation).ConfigureAwait(false);
            if (length == duration) continue;
            var parts = result.Parts.ToList();
            parts[0] = (parts[0].StartMs + cut[i].StartMs, parts[0].EndMs);
            parts[^1] = (parts[^1].StartMs, parts[^1].EndMs - (duration - cut[i].EndMs));
            made[i] = (line, result with { Parts = parts }, wav, length);
        }
    }

    /// <summary>The stored line made of exactly these pieces, when it was joined inside a scene: its sound is its master, and it is not montaged
    /// again piece by piece. Called inside the Engine's lock.</summary>
    static ComposedRecord? SceneLineOf(string folder, Guid voiceId, IReadOnlyList<ComposedPieceRef> pieces) =>
        pieces.Count == 0 ? null : ProjectStore.ReadComposedClip(folder, Composition.ClipId(voiceId, pieces.Select(p => (p.ItemId, p.StartMs, p.EndMs)))) is { } clip
            ? IsScene(clip) ? clip : null
            // One approved with another character keeps the name it was stored with.
            : ProjectStore.ReadComposed(folder).FirstOrDefault(c => c.VoiceId == voiceId && IsScene(c)
                && c.Pieces.Select(p => (p.ItemId, p.StartMs, p.EndMs)).SequenceEqual(pieces.Select(p => (p.ItemId, p.StartMs, p.EndMs))));

    /// <summary>Whether a composed line was joined inside a scene (D317), and not montaged in the Compositor, where such a line can be one more piece.</summary>
    static bool IsScene(ComposedRecord line) => Stretches(line.Pieces) is [{ Count: > 1 }];

    /// <summary>Whether a piece is one of a line joined inside a scene: it has no other takes nor edges to drag.</summary>
    static bool InScene(IReadOnlyList<ComposedPieceRecord> pieces, int at) => pieces[at].Join is not null || at + 1 < pieces.Count && pieces[at + 1].Join is not null;
}
