using System.Buffers.Binary;
using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>Slice N2, the phrase composer (D212, Technical Architecture §31): each character's inventory of words with the runs that can
/// be cut between real pauses; the automatic pass that, after a project's files are extracted, composes up to 3 lines for every
/// character and active category and stores them pending; the Compositor's requests and typed lines; and composed clips in the
/// Library. Composed clips live in their own table and folder, apart from <c>clips</c>: extraction, reclassification, «Volver a
/// extraer» and retention never touch them.</summary>
public sealed partial class ClipperEngine
{
    const string ComposedFolder = "composed";
    const string CompositionKey = "composition";
    /// <summary>Per character and category, the inventory signature the pass last composed it for (so it is not tried again until the
    /// inventory changes).</summary>
    const string CompositionTriedKey = "composition_tried";

    IPhraseComposer _composer = null!;

    /// <summary>The inventories already built, by project and character, while the project's recognition is the same object.</summary>
    readonly Dictionary<(Guid Project, Guid Voice), (long MaxMs, string Published, Inventory Value)> _inventories = [];

    /// <summary>The automatic pass while it runs (guarded by <see cref="_extractSync"/>).</summary>
    (Guid Project, CompositionStage Stage, string? Voice, int Done, int Total)? _composing;
    int _composeDone;
    /// <summary>Pairs whose request to the model failed in this session (an HTTP error, a timeout): not asked again until Clipper starts
    /// again or the inventory changes, but not marked tried for good (review of N2). Guarded by <see cref="_extractSync"/>.</summary>
    readonly HashSet<string> _composeFailed = [];
    /// <summary>The Compositor's own use of the language model: a load it causes is not the queue's, and the queue does not release the
    /// model while one of its requests runs (review of N2).</summary>
    readonly AsyncLocal<bool> _userLlm = new();
    int _userLlmRequests;

    int _perCategoryOverride;

    void InitializeComposer(EngineOptions options)
    {
        // D232: the grounded prompt for requests when the loaded context holds it; ClassicComposer is only an escape hatch for checks.
        _composer = options.Extraction.Composer ?? new LlmPhraseComposer(LlmEndpointAsync, () => _llmContext, _llmTurn, () => _userLlm.Value) { Classic = options.Extraction.ClassicComposer };
        _perCategoryOverride = options.Extraction.ComposePerCategory;
    }

    /// <summary>The most lines per character and category: Ajustes' value (D219), or the tests' own.</summary>
    int PerCategory => _perCategoryOverride > 0 ? _perCategoryOverride : ReadProcessing().CompositionPerCategory;

    /// <summary>D218: the lines «Volver a componer» removed, by character, never proposed again.</summary>
    const string CompositionRetiredKey = "composition_retired";

    static Dictionary<string, List<string>> ReadRetired(string folder)
    {
        try { return JsonSerializer.Deserialize<Dictionary<string, List<string>>>(ProjectStore.ReadSetting(folder, CompositionRetiredKey) ?? "{}") ?? []; }
        catch (JsonException) { return []; }
    }

    bool? CompositionOverride(string folder) => ProjectStore.ReadSetting(folder, CompositionKey) switch
    {
        "true" => true,
        "false" => false,
        _ => null,
    };

    bool CompositionFor(string folder) => CompositionOverride(folder) ?? ReadProcessing().Composition;

    // ------------------------------------------------------------------ the inventory

    /// <summary>A character's inventory: every phrase of a current file recognized as the character with a sure voice (D88, D102; a
    /// doubtful voice and a phrase marked «con ruido» stay out), in a category or not. Called inside the Engine's lock; a caller that
    /// already read the project's clips passes them (D231: the Library read them again for every composed line).</summary>
    Inventory InventoryOf(Guid projectId, string folder, Recognition r, Guid voiceId, IReadOnlyList<ClipRecord>? clips = null)
    {
        var maxMs = Composition.MaxComposedMs;
        clips ??= ProjectStore.ReadClipVoices(folder);
        var (chosen, phrasesKey) = Chosen(r, voiceId, clips);
        lock (_inventories)
            if (_inventories.TryGetValue((projectId, voiceId), out var cached) && cached.MaxMs == maxMs && cached.Published == phrasesKey)
                return cached.Value;
        var Peaks = PeaksOf(folder, r);
        Inventory inventory;
        if (Composition.Built is not null)
        {
            // The cut-rule experiment reads the phrases the inventory is built from.
            var words = new Dictionary<Guid, IReadOnlyDictionary<string, IReadOnlyList<PhraseWord>>>();
            var phrases = new List<InventoryPhrase>();
            foreach (var p in chosen)
            {
                if (!words.TryGetValue(p.ItemId, out var fileWords)) words[p.ItemId] = fileWords = ProjectStore.ReadPhraseWords(folder, p.ItemId);
                if (!fileWords.TryGetValue(p.Id, out var list) || list.Count == 0) continue;
                var (previous, next) = r.Neighbours.GetValueOrDefault(p.Id);
                phrases.Add(new InventoryPhrase(p.Id, p.ItemId, p.Text, list, previous, next));
            }
            inventory = Composition.Build(phrases, Peaks, maxMs, id => ProjectStore.ReadSoundWindows(folder, id));
        }
        else inventory = Composition.Merge(InventoryParts(projectId, folder, r, chosen, maxMs, Peaks));
        lock (_inventories) _inventories[(projectId, voiceId)] = (maxMs, phrasesKey, inventory);
        return inventory;
    }

    /// <summary>M2: <see cref="ChosenFor"/> worked out once per recognition and clips read: an extraction read asks for it six times.</summary>
    (List<PhraseRecord> Chosen, string Key) Chosen(Recognition r, Guid voiceId, IReadOnlyList<ClipRecord> clips)
    {
        lock (_inventories)
        {
            if (_chosen is not { } kept || !ReferenceEquals(kept.R, r) || !ReferenceEquals(kept.Clips, clips)) _chosen = kept = (r, clips, []);
            if (kept.ByVoice.TryGetValue(voiceId, out var known)) return known;
        }
        var value = ChosenFor(r, voiceId, clips);
        lock (_inventories)
            if (_chosen is { } kept && ReferenceEquals(kept.R, r) && ReferenceEquals(kept.Clips, clips)) kept.ByVoice[voiceId] = value;
        return value;
    }

    (Recognition R, IReadOnlyList<ClipRecord> Clips, Dictionary<Guid, (List<PhraseRecord>, string)> ByVoice)? _chosen;

    /// <summary>The phrases a character's inventory is made of, in the order it is built in, and a key that changes when they or their
    /// files' preparations change.</summary>
    static (List<PhraseRecord> Chosen, string Key) ChosenFor(Recognition r, Guid voiceId, IReadOnlyList<ClipRecord> clips)
    {
        // D222: a phrase of a clip I published with this character is its sure voice too, whatever recognition said (a doubtful voice
        // left most of Dr. Evil's lines out of his inventory: Mike Myers plays three characters).
        var published = clips.Where(c => c.State == ClipState.Published && c.VoiceId == voiceId)
            .SelectMany(c => c.PhraseIds).ToHashSet(StringComparer.Ordinal);
        // D230: a phrase whose clip the Library shows with «Voz dudosa» (not published, not rejected) is not a sure voice for the
        // inventory either, whatever recognition says now: one «sure voice» everywhere (Futurama: 51 of Bender's composed lines used
        // such phrases, and some were not Bender).
        var doubtful = DoubtfulPhrases(clips);
        // D235: an excluded file's phrases are no pieces, even those of clips I published.
        var excluded = r.Sources.Items.Where(i => i.Excluded).Select(i => i.Id).ToHashSet();
        // The files in their identity's order, each file's phrases by their start: the order the inventory was always built in. M2: the
        // character's phrases are kept with the recognition in that order, and its published phrases join them by their place.
        var candidates = r.InventoryPhrases(voiceId).ToList();
        foreach (var id in published)
            if (r.InventoryOrder.TryGetValue(id, out var placed) && r.PhraseVoice.GetValueOrDefault(id) != voiceId) candidates.Add(placed);
        if (candidates.Count > 0 && published.Count > 0) candidates.Sort((a, b) => a.Order.CompareTo(b.Order));
        var chosen = new List<PhraseRecord>();
        foreach (var (_, p) in candidates)
        {
            if (excluded.Contains(p.ItemId)) continue;
            if (doubtful.Contains(p.Id) && !published.Contains(p.Id)) continue;
            if (r.Labels.TryGetValue(p.Id, out var label) && label.Kind == PhraseLabelKind.Noisy) continue;
            chosen.Add(p);
        }
        // D231: the inventory is the same while the same phrases make it: approving or rejecting a clip whose phrases stay in (or out) no
        // longer builds it again (half a second of the Engine's lock after a decision in Futurama). M2: nor does recognition worked out
        // again while those phrases' files stay as they were prepared (a file prepared elsewhere in a large folder), so the key holds the
        // phrases and their files' preparations.
        var keyText = new System.Text.StringBuilder(chosen.Count * 22);
        Guid? last = null;
        foreach (var p in chosen)
        {
            if (p.ItemId != last) keyText.Append(r.FileStamp(p.ItemId)).Append(';');
            last = p.ItemId;
            keyText.Append(p.Id).Append(',');
        }
        var phrasesKey = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(keyText.ToString())));
        return (chosen, phrasesKey);
    }

    /// <summary>M2: the parts of several characters' inventories cut in one pass over their files (each file read once for all of them),
    /// before each inventory is put together from what is kept.</summary>
    void PrefetchInventories(Guid projectId, string folder, Recognition r, IEnumerable<Guid> voices, IReadOnlyList<ClipRecord> clips)
    {
        if (Composition.Built is not null) return;
        var maxMs = Composition.MaxComposedMs;
        var union = new List<PhraseRecord>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var voice in voices)
        {
            var (chosen, key) = Chosen(r, voice, clips);
            lock (_inventories)
                if (_inventories.TryGetValue((projectId, voice), out var cached) && cached.MaxMs == maxMs && cached.Published == key) continue;
            foreach (var p in chosen)
                if (seen.Add(p.Id)) union.Add(p);
        }
        if (union.Count > 0) InventoryParts(projectId, folder, r, union, maxMs, PeaksOf(folder, r));
    }

    static Func<Guid, byte[]?> PeaksOf(string folder, Recognition r)
    {
        var items = r.Sources.Items.ToDictionary(i => i.Id);
        return itemId =>
        {
            if (!items.TryGetValue(itemId, out var item) || item.AudioFile is null) return null;
            try { return File.ReadAllBytes(Path.ChangeExtension(AudioPath(folder, item.AudioFile), ".peaks")); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
        };
    }

    /// <summary>M2: each phrase's share of an inventory, kept by file while the file stays as it was prepared, so a character's inventory
    /// that changes by a few phrases (a clip published, a file prepared) cuts only those again; files with phrases to cut are read and
    /// cut on every core.</summary>
    sealed class FileParts(string stamp)
    {
        public string Stamp { get; } = stamp;
        public Dictionary<string, InventoryPart> Parts { get; } = new(StringComparer.Ordinal);
    }

    (Guid Project, long MaxMs, Dictionary<Guid, FileParts> Files)? _inventoryParts;
    /// <summary>The live check's timings of the inventories' parts, summed over the cores (stopwatch ticks).</summary>
    internal static long PartsWordsTicks, PartsPeaksTicks, PartsCutTicks, PartsPhrases;
    static readonly InventoryPart NoPart = new([], []);

    List<InventoryPart> InventoryParts(Guid projectId, string folder, Recognition r, IReadOnlyList<PhraseRecord> chosen, long maxMs, Func<Guid, byte[]?> peaksOf)
    {
        var stamps = r.Files.ToDictionary(f => f.Item, f => f.Stamp);
        var neighbours = r.Neighbours;
        var work = new List<(FileParts File, Guid Item, List<PhraseRecord> Missing)>();
        Dictionary<Guid, FileParts> files;
        lock (_inventories)
        {
            if (_inventoryParts is not { } kept || kept.Project != projectId || kept.MaxMs != maxMs) _inventoryParts = kept = (projectId, maxMs, []);
            files = kept.Files;
            foreach (var gone in files.Keys.Where(k => !stamps.ContainsKey(k)).ToList()) files.Remove(gone);
            foreach (var group in chosen.GroupBy(p => p.ItemId))
            {
                var stamp = stamps.GetValueOrDefault(group.Key) ?? "";
                if (!files.TryGetValue(group.Key, out var file) || file.Stamp != stamp) files[group.Key] = file = new FileParts(stamp);
                var missing = group.Where(p => !file.Parts.ContainsKey(p.Id)).ToList();
                if (missing.Count > 0) work.Add((file, group.Key, missing));
            }
        }
        // A few files at once on each core, each core with one connection to the project (M2).
        var cores = Math.Min(work.Count, Math.Max(1, Environment.ProcessorCount));
        Parallel.For(0, cores, core =>
        {
            if (cores == 0) return;
            using var reader = new ProjectStore.Reader(folder);
            for (var at = core; at < work.Count; at += cores)
            {
                var job = work[at];
                var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                var words = reader.Words(job.Missing.Select(p => p.Id));
                var t1 = System.Diagnostics.Stopwatch.GetTimestamp();
                var peaks = peaksOf(job.Item);
                var t2 = System.Diagnostics.Stopwatch.GetTimestamp();
                Interlocked.Add(ref PartsWordsTicks, t1 - t0);
                Interlocked.Add(ref PartsPeaksTicks, t2 - t1);
                SoundWindowsRecord? windows = null;
                var read = false;
                SoundWindowsRecord? Windows()
                {
                    if (!read) { windows = reader.SoundWindows(job.Item); read = true; }
                    return windows;
                }
                var made = new List<(string Id, InventoryPart Part)>();
                foreach (var p in job.Missing)
                {
                    // A phrase without its words gives nothing, as before.
                    if (!words.TryGetValue(p.Id, out var json) || ProjectStore.ParseWords(p.Id, json) is not { Count: > 0 } list) { made.Add((p.Id, NoPart)); continue; }
                    var (previous, next) = neighbours.GetValueOrDefault(p.Id);
                    made.Add((p.Id, Composition.Part(new InventoryPhrase(p.Id, p.ItemId, p.Text, list, previous, next), peaks, maxMs, Windows)));
                }
                Interlocked.Add(ref PartsCutTicks, System.Diagnostics.Stopwatch.GetTimestamp() - t2);
                Interlocked.Add(ref PartsPhrases, job.Missing.Count);
                lock (job.File) foreach (var (id, part) in made) job.File.Parts[id] = part;
            }
        });
        lock (_inventories) return chosen.Select(p => files[p.ItemId].Parts[p.Id]).ToList();
    }

    /// <summary>D230: the phrases of clips the Library shows as a doubtful voice: pending with the «voice» reason.</summary>
    static HashSet<string> DoubtfulPhrases(IReadOnlyList<ClipRecord> clips) =>
        clips.Where(c => c.State == ClipState.Pending && c.Reasons.Contains(ClipReasons.Voice)).SelectMany(c => c.PhraseIds).ToHashSet(StringComparer.Ordinal);

    /// <summary>D230: the automatic pass's pending lines with a piece from a doubtful-voice phrase are removed (not retired: their pairs
    /// are composed again from the inventory as it is now). Returns how many. Called inside the Engine's lock.</summary>
    int DropDoubtfulComposed(Guid projectId, string folder)
    {
        var doubtful = DoubtfulPhrases(ProjectStore.ReadClips(folder));
        if (doubtful.Count == 0) return 0;
        var gone = ProjectStore.ReadComposed(folder).Where(c => c.Origin == ComposedOrigin.Pass && c.State == ClipState.Pending
            && c.Pieces.Any(p => doubtful.Contains(p.PhraseId))).ToList();
        if (gone.Count == 0) return 0;
        var tried = ReadTried(folder);
        foreach (var clip in gone)
        {
            ProjectStore.DeleteComposed(folder, clip.Id);
            TryDelete(Path.Combine(folder, clip.MasterFile.Replace('/', Path.DirectorySeparatorChar)));
            if (clip.VoiceId is { } v && clip.CategoryId is { } cat) tried.Remove(CellKey(v, cat));
        }
        ProjectStore.WriteSetting(folder, CompositionTriedKey, JsonSerializer.Serialize(tried));
        return gone.Count;
    }

    /// <summary>The pieces of a line by their keys, each with its best take.</summary>
    static List<CutRun> TakesFor(Inventory inventory, IEnumerable<string> keys) => keys.Select(k => inventory.Runs[k][0]).ToList();

    ComposedPieceDto PieceDto(Inventory inventory, Recognition r, ComposedPieceRecord piece)
    {
        var items = r.Sources.Items.ToDictionary(i => i.Id);
        var sources = r.Sources.Sources.ToDictionary(s => s.Id);
        string ItemName(Guid id) => items.TryGetValue(id, out var item) ? item.Name : "";
        var removed = !items.ContainsKey(piece.ItemId);
        var takes = inventory.Runs.TryGetValue(piece.Key, out var runs) ? runs.ToList() : [];
        // The take this piece is, its edges nudged or not (D219).
        var index = takes.Select((t, i) => (t, i)).Where(x => x.t.ItemId == piece.ItemId && Math.Abs(x.t.StartMs - piece.StartMs) <= Composition.NudgeMs
            && Math.Abs(x.t.EndMs - piece.EndMs) <= Composition.NudgeMs).OrderBy(x => Math.Abs(x.t.StartMs - piece.StartMs) + Math.Abs(x.t.EndMs - piece.EndMs))
            .Select(x => x.i).DefaultIfEmpty(-1).First();
        var list = takes.Select(t => new ComposedTakeDto(t.ItemId, ItemName(t.ItemId), t.StartMs, t.EndMs, t.PhraseText, t.Clean)).ToList();
        if (index < 0)
        {
            list.Insert(0, new ComposedTakeDto(piece.ItemId, removed ? piece.ItemName : ItemName(piece.ItemId), piece.StartMs, piece.EndMs, piece.PhraseText));
            index = 0;
        }
        var sourceName = items.TryGetValue(piece.ItemId, out var it) && sources.TryGetValue(it.SourceId, out var source) ? source.Name : piece.SourceName;
        return new ComposedPieceDto(piece.ItemId, removed ? piece.ItemName : ItemName(piece.ItemId), sourceName, piece.StartMs, piece.EndMs, piece.Text,
            piece.PhraseText, removed, index, list, piece.Key);
    }

    static ComposedPieceRecord PieceRecord(CutRun run, Recognition r)
    {
        var item = r.Sources.Items.FirstOrDefault(i => i.Id == run.ItemId);
        var source = item is null ? null : r.Sources.Sources.FirstOrDefault(s => s.Id == item.SourceId);
        var origin = source?.Kind == SourceKind.Link ? source.Origin : item?.RelativePath ?? item?.Name ?? "";
        return new ComposedPieceRecord(run.ItemId, run.StartMs, run.EndMs, run.Text, run.Key, run.PhraseId, run.PhraseText, item?.Name ?? "",
            source?.Name ?? "", origin);
    }

    ComposedLineDto LineDto(Inventory inventory, Recognition r, IReadOnlyList<CutRun> runs, IReadOnlyList<string>? missing = null) =>
        new(Composition.DisplayText(runs.Select(x => x.Text)), string.Join(' ', runs.Select(x => x.Key)),
            runs.Select(x => PieceDto(inventory, r, PieceRecord(x, r))).ToList(), missing ?? []);

    /// <summary>The model's lines that can be montaged: split into two to four different runs, none missing, within the duration limit, not in
    /// <paramref name="avoid"/> and each once.</summary>
    static List<List<CutRun>> Usable(Inventory inventory, IEnumerable<string> lines, ISet<string> avoid, long maxMs,
        int maxPieces = Composition.MaxProposedPieces, int maxSingles = Composition.MaxSingleWordPieces, List<string>? siblings = null,
        List<ComposerLogLineDto>? log = null)
    {
        var keys = inventory.Runs.Keys.ToHashSet();
        var result = new List<List<CutRun>>();
        foreach (var line in lines)
        {
            // A planned line's idea (requests): shown in «Ver el modelo», never montaged.
            if (line.StartsWith(Composition.IdeaPrefix, StringComparison.Ordinal))
            {
                log?.Add(new ComposerLogLineDto(line[Composition.IdeaPrefix.Length..].Trim(), ComposeOutcomes.Idea));
                continue;
            }
            string Outcome()
            {
                var (pieces, missing) = Composition.Segment(line, keys);
                if (missing.Count > 0) return ComposeOutcomes.Missing;
                // A line that starts repeating itself («great job kid great job kid …») ends where the repeat starts: the model did not stop
                // the line, it did not mean the repeat (my check of D220).
                pieces = Composition.UntilRepeat(pieces);
                if (pieces.Count < Composition.MinProposedPieces) return ComposeOutcomes.OnePiece;
                if (pieces.Count > maxPieces) return ComposeOutcomes.TooManyPieces;
                // The same piece twice in one line («11, 11») is never a line (my check of the N2 candidate).
                if (pieces.Distinct().Count() != pieces.Count || Composition.PieceInside(pieces)) return ComposeOutcomes.RepeatedPiece;
                if (pieces.Count(p => !p.Contains(' ')) > maxSingles) return ComposeOutcomes.SingleWords;
                var key = string.Join(' ', pieces);
                if (avoid.Contains(key)) return ComposeOutcomes.Proposed;
                var runs = TakesFor(inventory, pieces);
                if (runs.Sum(x => x.DurationMs) > maxMs) return ComposeOutcomes.TooLong;
                // Nearly the same as another line of the same character and category, or of this answer: left out (D217).
                if (siblings is not null && siblings.Any(s => Composition.NearDuplicate(s, key))) return ComposeOutcomes.NearRepeat;
                avoid.Add(key);
                siblings?.Add(key);
                result.Add(runs);
                return ComposeOutcomes.Used;
            }
            log?.Add(new ComposerLogLineDto(line, Outcome()));
        }
        return result;
    }

    // ------------------------------------------------------------------ the «Modelo local» box (D219)

    readonly Dictionary<Guid, (List<ComposerLogEntryDto> Entries, bool Trimmed, int Sequence)> _composerLog = [];
    const int ComposerLogEntries = 60;

    void AddLog(Guid projectId, string voice, string? category, string? request, string model, IReadOnlyList<ComposerLogLineDto> lines)
    {
        lock (_composerLog)
        {
            var (entries, trimmed, sequence) = _composerLog.TryGetValue(projectId, out var log) ? log : ([], false, 0);
            entries.Add(new ComposerLogEntryDto(++sequence, _time.GetUtcNow(), voice, category, request, model, lines.ToList()));
            while (entries.Count > ComposerLogEntries)
            {
                entries.RemoveAt(0);
                trimmed = true;
            }
            _composerLog[projectId] = (entries, trimmed, sequence);
        }
        // The box follows the Extraction tab's own event.
        RaiseExtraction(projectId);
    }

    /// <summary>«Ver el modelo» on the «Frases compuestas» row (D219): the composer's latest requests in this session.</summary>
    public ComposerConsoleDto GetComposerConsole(Guid projectId)
    {
        lock (_composerLog)
            return _composerLog.TryGetValue(projectId, out var log)
                ? new ComposerConsoleDto(projectId, log.Trimmed, log.Entries.ToList())
                : new ComposerConsoleDto(projectId, false, []);
    }

    /// <summary>The usable lines of one answer checked against the category (D219): the ones that do not fit are left out and logged so.</summary>
    async Task<List<List<CutRun>>> CheckedAsync(List<List<CutRun>> usable, ClassifyCategory category, List<ComposerLogLineDto> log, CancellationToken cancellation)
    {
        if (usable.Count == 0) return usable;
        var texts = usable.Select(runs => Composition.DisplayText(runs.Select(x => x.Text))).ToList();
        var fits = await _classifier.CheckLinesAsync(texts, category, cancellation).ConfigureAwait(false);
        var kept = new List<List<CutRun>>();
        for (var i = 0; i < usable.Count; i++)
        {
            if (i < fits.Count && fits[i]) { kept.Add(usable[i]); continue; }
            var key = string.Join(' ', usable[i].Select(x => x.Key));
            var at = log.FindIndex(l => l.Outcome == ComposeOutcomes.Used && Composition.LineKey(l.Line) == key);
            if (at >= 0) log[at] = log[at] with { Outcome = ComposeOutcomes.NotFit };
        }
        return kept;
    }

    // ------------------------------------------------------------------ the montage

    /// <summary>Cuts each piece from its file's 48 kHz copy, joins them with a short crossfade into one master, and cleans the whole
    /// montage when the project cleans noise, so cleaned and raw pieces never meet (audit §2). Returns the master's duration.</summary>
    async Task<long> MontageAsync(IReadOnlyList<(string Flac, long StartMs, long EndMs)> pieces, bool clean, string work, string master, CancellationToken cancellation,
        Action? cut = null)
    {
        if (!_clipAudio.Ready) throw new ClipperException(ErrorCodes.ModelsNotReady, "the audio work is not ready");
        Directory.CreateDirectory(work);
        var cuts = new List<string>();
        for (var i = 0; i < pieces.Count; i++)
        {
            var piece = Path.Combine(work, $"piece{i}.wav");
            await _clipAudio.CutRawAsync(pieces[i].Flac, pieces[i].StartMs, pieces[i].EndMs - pieces[i].StartMs, piece, cancellation).ConfigureAwait(false);
            cuts.Add(piece);
        }
        // The copies are no longer read: a move or a removal need not wait for the rest (review of N2).
        cut?.Invoke();
        // D222: each piece is cleaned on its own: cleaned as one line, MossFormer2 took a last piece said in another voice for noise
        // and erased it («… you look so... Fat.», my check of `n2.11`).
        var samples = new List<float[]>();
        for (var i = 0; i < cuts.Count; i++)
        {
            var input = cuts[i];
            if (clean)
            {
                input = Path.Combine(work, $"piece{i}.clean.wav");
                await _clipAudio.DenoiseAsync(cuts[i], input, cancellation).ConfigureAwait(false);
            }
            samples.Add(ReadWavSamples(input));
        }
        // D222: and brought to one loudness, so a whispered piece and a shouted one sound like one line.
        var joined = Composition.Join(Composition.MatchLoudness(samples), Composition.CrossfadeMs * 48);
        var raw = Path.Combine(work, "joined.wav");
        WriteFloatWav(raw, joined);
        var length = Math.Max(1, joined.Length / 48);
        await _clipAudio.TrimAsync(raw, 0, length, master, ExtractionRules.FadeMs, cancellation).ConfigureAwait(false);
        return length;
    }

    /// <summary>The samples of a mono PCM16 or float32 WAV as floats.</summary>
    internal static float[] ReadWavSamples(string path)
    {
        using var stream = File.OpenRead(path);
        return ReadWavSamples(stream);
    }

    static float[] ReadWavSamples(FileStream stream)
    {
        Span<byte> header = stackalloc byte[12];
        stream.ReadExactly(header);
        if (!header[..4].SequenceEqual("RIFF"u8) || !header[8..12].SequenceEqual("WAVE"u8)) throw new InvalidDataException("not a WAV file");
        var format = 1;
        var bits = 16;
        var channels = 1;
        Span<byte> chunk = stackalloc byte[8];
        while (stream.Position + 8 <= stream.Length)
        {
            stream.ReadExactly(chunk);
            var size = BinaryPrimitives.ReadUInt32LittleEndian(chunk[4..]);
            if (chunk[..4].SequenceEqual("fmt "u8))
            {
                var fmt = new byte[size];
                stream.ReadExactly(fmt);
                format = BinaryPrimitives.ReadUInt16LittleEndian(fmt);
                channels = BinaryPrimitives.ReadUInt16LittleEndian(fmt.AsSpan(2));
                bits = BinaryPrimitives.ReadUInt16LittleEndian(fmt.AsSpan(14));
                if (format == 0xFFFE && size >= 26) format = BinaryPrimitives.ReadUInt16LittleEndian(fmt.AsSpan(24));
                if ((size & 1) == 1) stream.Position++;
                continue;
            }
            if (!chunk[..4].SequenceEqual("data"u8))
            {
                stream.Position += size + (size & 1);
                continue;
            }
            var length = (int)Math.Min(size, stream.Length - stream.Position);
            var data = new byte[length];
            stream.ReadExactly(data);
            var width = bits / 8 * Math.Max(1, channels);
            var result = new float[length / width];
            for (var i = 0; i < result.Length; i++)
            {
                var at = data.AsSpan(i * width);
                result[i] = format == 3 && bits == 32 ? BinaryPrimitives.ReadSingleLittleEndian(at) : BinaryPrimitives.ReadInt16LittleEndian(at) / 32768f;
            }
            return result;
        }
        throw new InvalidDataException("no data chunk");
    }

    internal static void WriteFloatWav(string path, float[] samples)
    {
        using var stream = File.Create(path);
        Span<byte> header = stackalloc byte[44];
        "RIFF"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], 36 + samples.Length * 4);
        "WAVEfmt "u8.CopyTo(header[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[16..], 16);
        BinaryPrimitives.WriteInt16LittleEndian(header[20..], 3);
        BinaryPrimitives.WriteInt16LittleEndian(header[22..], 1);
        BinaryPrimitives.WriteInt32LittleEndian(header[24..], 48000);
        BinaryPrimitives.WriteInt32LittleEndian(header[28..], 48000 * 4);
        BinaryPrimitives.WriteInt16LittleEndian(header[32..], 4);
        BinaryPrimitives.WriteInt16LittleEndian(header[34..], 32);
        "data"u8.CopyTo(header[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[40..], samples.Length * 4);
        stream.Write(header);
        var bytes = new byte[samples.Length * 4];
        for (var i = 0; i < samples.Length; i++) BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(i * 4), samples[i]);
        stream.Write(bytes);
    }

    /// <summary>The audio copies of the pieces' files, counted as decodes so a move or a removal waits for the montage (S3 review 3).
    /// Called inside the Engine's lock.</summary>
    List<(string Flac, long StartMs, long EndMs)> PieceAudio(string folder, Recognition r, IReadOnlyList<CutRun> runs)
    {
        var items = r.Sources.Items.ToDictionary(i => i.Id);
        return runs.Select(x => items.TryGetValue(x.ItemId, out var item) && item.AudioFile is not null
            ? (AudioPath(folder, item.AudioFile), x.StartMs, x.EndMs)
            : throw new ClipperException(ErrorCodes.ComposerLineInvalid, $"{x.ItemId:D} has no audio copy", ClipperException.Arg("reason", "pieces"))).ToList();
    }

    void EndDecode()
    {
        lock (_decodeSync)
        {
            _decodes--;
            Monitor.PulseAll(_decodeSync);
        }
    }

    /// <summary>Montages a line and stores it as a composed clip (pending); the same montage of the same character is the same clip,
    /// and one rejected before comes back pending only when asked for again from the Compositor.</summary>
    async Task<ComposedRecord?> ComposeClipAsync(Guid projectId, Guid voiceId, string? categoryId, IReadOnlyList<CutRun> runs, ComposedOrigin origin, string model,
        CancellationToken cancellation, Func<bool>? stillWanted = null)
    {
        string folder;
        List<(string Flac, long StartMs, long EndMs)> audio;
        List<ComposedPieceRecord> pieces;
        bool clean;
        lock (_sync)
        {
            folder = ProjectFolder(projectId);
            var r = RecognitionFor(projectId, folder);
            audio = PieceAudio(folder, r, runs);
            pieces = runs.Select(x => PieceRecord(x, r)).ToList();
            clean = NoiseReductionFor(folder);
            lock (_decodeSync) _decodes++;
        }
        var id = Composition.ClipId(voiceId, runs.Select(x => (x.ItemId, x.StartMs, x.EndMs)));
        var work = Path.Combine(_extractFolder, "compose-" + Guid.NewGuid().ToString("N"));
        try
        {
            var wav = Path.Combine(work, $"{id}.wav");
            long duration;
            var ended = 0;
            void End()
            {
                if (Interlocked.Exchange(ref ended, 1) == 0) EndDecode();
            }
            try { duration = await MontageAsync(audio, clean, work, wav, cancellation, End).ConfigureAwait(false); }
            finally { End(); }
            lock (_sync)
            {
                if (stillWanted?.Invoke() == false) return null;
                folder = ProjectFolder(projectId);
                if (ProjectStore.ReadVoiceList(folder).All(v => v.Id != voiceId)) return null;
                var existing = ProjectStore.ReadComposedClip(folder, id);
                if (existing is not null && (existing.State != ClipState.Rejected || origin == ComposedOrigin.Pass)) return existing;
                var record = new ComposedRecord(id, voiceId, categoryId ?? existing?.CategoryId, Composition.DisplayText(runs.Select(x => x.Text)),
                    string.Join(' ', runs.Select(x => x.Key)), null, null, ClipState.Pending, origin, model, clean, $"{ComposedFolder}/{id}.wav", Sha256Of(wav),
                    duration, pieces, false, _time.GetUtcNow());
                var target = Path.Combine(folder, ComposedFolder);
                ProjectStore.SaveComposed(folder, record, () =>
                {
                    Directory.CreateDirectory(target);
                    File.Copy(wav, Path.Combine(target, $"{id}.wav"), overwrite: true);
                });
                return record;
            }
        }
        finally
        {
            try { if (Directory.Exists(work)) Directory.Delete(work, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>Translates composed lines into the interface language (D32), from the language of their first piece's file; a failure
    /// leaves them untranslated.</summary>
    async Task TranslateComposedAsync(Guid projectId, IReadOnlyList<ComposedRecord> clips, CancellationToken cancellation)
    {
        string language;
        List<(string Id, string Text)> texts;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            language = _app.Get(AppStore.KeyLanguage) ?? Languages.English;
            if (!TranslatesClips(language)) return;
            var spoken = ProjectStore.ReadPreparations(folder).ToDictionary(p => p.ItemId, p => p.Language);
            texts = clips.Where(c => c.Pieces.Count > 0 && spoken.GetValueOrDefault(c.Pieces[0].ItemId) is { } from && !Languages.Same(from, language))
                .Select(c => (c.Id, c.Text)).ToList();
        }
        if (texts.Count == 0) return;
        try
        {
            var translations = await _classifier.TranslateAsync(texts, language, cancellation).ConfigureAwait(false);
            if (translations.Count > 0) lock (_sync) ProjectStore.SaveComposedTranslations(ProjectFolder(projectId), translations, language);
        }
        catch (Exception ex) when (ex is ClipperException { Code: not ErrorCodes.ModelsLlmLoadFailed } or IOException)
        {
            SafeLog(DiagnosticLevels.Warning, EventCodes.TranslationFailed, ClipperException.Arg("name", "composed"), ex.ToString());
        }
    }

    // ------------------------------------------------------------------ the automatic pass

    sealed record Cell(Guid VoiceId, string VoiceName, CategoryDto Category, int Missing, Inventory Inventory, string Key, int Have = 0);

    static string CellKey(Guid voiceId, string categoryId) => voiceId.ToString("N") + "|" + categoryId;

    static Dictionary<string, string> ReadTried(string folder)
    {
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(ProjectStore.ReadSetting(folder, CompositionTriedKey) ?? "{}") ?? []; }
        catch (JsonException) { return []; }
    }

    void MarkTried(Guid projectId, Cell cell)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var tried = ReadTried(folder);
            tried[cell.Key] = cell.Inventory.Signature;
            ProjectStore.WriteSetting(folder, CompositionTriedKey, JsonSerializer.Serialize(tried));
        }
    }

    /// <summary>The characters and active speech categories still short of their lines (D218) and not yet found done with the
    /// character's inventory as it is. Called inside the Engine's lock.</summary>
    List<Cell> DueCells(Guid projectId, ScannedProject project, Recognition r, IReadOnlyList<ClipRecord>? clips = null,
        IReadOnlyList<ComposedRecord>? composed = null)
    {
        var folder = project.Folder;
        var (_, speech) = ActiveCategories(project);
        composed ??= ProjectStore.ReadComposed(folder);
        var tried = ReadTried(folder);
        // D231: Ajustes' value is read once, not twice per character and category.
        var perCategory = PerCategory;
        var due = new List<Cell>();
        foreach (var voice in r.Voices.Values.OrderBy(v => v.Position))
        {
            var inventory = InventoryOf(projectId, folder, r, voice.Id, clips);
            if (inventory.Runs.Count == 0) continue;
            foreach (var category in speech)
            {
                var have = composed.Count(c => c.VoiceId == voice.Id && c.CategoryId == category.Id && c.State != ClipState.Rejected);
                var key = CellKey(voice.Id, category.Id);
                bool failed;
                lock (_extractSync) failed = _composeFailed.Contains(key + "|" + inventory.Signature);
                if (have < perCategory && tried.GetValueOrDefault(key) != inventory.Signature && !failed)
                    due.Add(new Cell(voice.Id, voice.Name, category, Math.Min(Composition.PerStep, perCategory - have), inventory, key, have));
            }
        }
        // Round every pair, the ones with fewest lines first, so they all grow together (D218).
        return due.OrderBy(c => c.Have).ToList();
    }

    void SetComposing(Guid projectId, CompositionStage stage, string? voice, int done, int total)
    {
        lock (_extractSync) _composing = (projectId, stage, voice, done, total);
        RaiseExtraction(projectId);
    }

    /// <summary>One step of the automatic pass (D212): once the open project's running queue has no file left to extract, the first
    /// character and category still due is composed (the model proposes, Clipper montages, the lines are stored pending). Returns
    /// whether it did any work, so the worker looks again.</summary>
    async Task<bool> ComposeStepAsync()
    {
        Guid? open;
        lock (_acquisitionSync) open = _openProject;
        if (open is not { } projectId || !_clipAudio.Ready) return false;
        Cell cell;
        int total;
        HashSet<string> avoid;
        List<string> siblings;
        long maxMs;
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
                if (DropDoubtfulComposed(projectId, folder) > 0) RaiseClips(projectId, ClipSelection.AllComposed());
                var due = DueCells(projectId, project, r);
                if (due.Count == 0)
                {
                    bool wasRunning;
                    lock (_extractSync)
                    {
                        wasRunning = _composing is { } c && c.Project == projectId && c.Stage != CompositionStage.Done;
                        if (wasRunning) _composing = (projectId, CompositionStage.Done, null, _composeDone, _composeDone);
                        _composeDone = 0;
                    }
                    if (wasRunning) RaiseExtraction(projectId);
                    return false;
                }
                cell = due[0];
                lock (_extractSync) total = _composeDone + due.Count;
                var mine = ProjectStore.ReadComposed(folder).Where(c => c.VoiceId == cell.VoiceId).ToList();
                avoid = mine.Select(c => c.LineKey).ToHashSet();
                foreach (var retired in ReadRetired(folder).GetValueOrDefault(cell.VoiceId.ToString("N")) ?? []) avoid.Add(retired);
                foreach (var line in ProjectStore.ReadDeletedLines(folder, cell.VoiceId)) avoid.Add(line);
                siblings = mine.Where(c => c.CategoryId == cell.Category.Id && c.State != ClipState.Rejected).Select(c => c.LineKey).ToList();
                maxMs = Composition.MaxComposedMs;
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
            _extractJob = stop;
            _extractProject = projectId;
        }
        var jobLlm = ActiveLlmId();
        // A pause between the check above and the job being published found nothing to stop (review of N2).
        try
        {
            lock (_sync)
                if (ReadRun(ProjectFolder(projectId)) != ExtractionRun.Running)
                {
                    lock (_extractSync) (_extractJob, _extractProject) = (null, null);
                    return false;
                }
        }
        catch (ClipperException)
        {
            lock (_extractSync) (_extractJob, _extractProject) = (null, null);
            return false;
        }
        int done;
        lock (_extractSync) done = _composeDone;
        SetComposing(projectId, CompositionStage.Proposing, cell.VoiceName, done, total);
        try
        {
            var text = ExtractionRules.ClassificationText(cell.Category)!;
            if (!cell.Category.Texts.ContainsKey(Languages.English) || string.IsNullOrWhiteSpace(cell.Category.Texts[Languages.English].Definition))
                text = await EnglishTextAsync(text, stop.Token).ConfigureAwait(false);
            var keys = cell.Inventory.Runs.Keys.ToList();
            var chosen = new List<List<CutRun>>();
            for (var attempt = 0; attempt < 2 && chosen.Count < cell.Missing; attempt++)
            {
                var lines = await _composer.ProposeAsync(new ComposeAsk(cell.VoiceName, cell.Category.Name, text, null, keys, avoid.ToList(), Composition.LinesAsked),
                    stop.Token).ConfigureAwait(false);
                var log = new List<ComposerLogLineDto>();
                var usable = await CheckedAsync(Usable(cell.Inventory, lines, avoid, maxMs, siblings: siblings, log: log),
                    new ClassifyCategory(cell.Category.Id, text), log, stop.Token).ConfigureAwait(false);
                foreach (var extra in usable.Skip(cell.Missing - chosen.Count))
                {
                    var key = string.Join(' ', extra.Select(x => x.Key));
                    var at = log.FindIndex(l => l.Outcome == ComposeOutcomes.Used && Composition.LineKey(l.Line) == key);
                    if (at >= 0) log[at] = log[at] with { Outcome = ComposeOutcomes.NotNeeded };
                }
                chosen.AddRange(usable.Take(cell.Missing - chosen.Count));
                AddLog(projectId, cell.VoiceName, cell.Category.Name, null, model, log);
            }
            SetComposing(projectId, CompositionStage.Montaging, cell.VoiceName, done, total);
            var stored = new List<ComposedRecord>();
            foreach (var runs in chosen)
            {
                var record = await ComposeClipAsync(projectId, cell.VoiceId, cell.Category.Id, runs, ComposedOrigin.Pass, model, stop.Token,
                    () => !stop.IsCancellationRequested && ReadRun(ProjectFolder(projectId)) == ExtractionRun.Running).ConfigureAwait(false);
                if (record is not null) stored.Add(record);
            }
            SetComposing(projectId, CompositionStage.Storing, cell.VoiceName, done, total);
            await TranslateComposedAsync(projectId, stored, stop.Token).ConfigureAwait(false);
            // Paused or cancelled meanwhile: the pair is composed again later, never marked tried with nothing stored (review of N2).
            stop.Token.ThrowIfCancellationRequested();
            lock (_sync)
                if (ReadRun(ProjectFolder(projectId)) != ExtractionRun.Running) throw new OperationCanceledException();
            // A step that gave no new line means the model has no more for this pair with this inventory (D218).
            if (stored.Count == 0) MarkTried(projectId, cell);
            lock (_extractSync) _composeDone++;
            SafeLog(DiagnosticLevels.Info, EventCodes.CompositionDone, new Dictionary<string, string>
            {
                ["voice"] = cell.VoiceName, ["category"] = cell.Category.Name, ["count"] = stored.Count.ToString(CultureInfo.InvariantCulture),
            });
            RaiseClips(projectId, ClipSelection.AllComposed());
        }
        catch (Exception) when (stop.IsCancellationRequested)
        {
            // Paused, cancelled or the project closed: the character and category are composed again later.
        }
        catch (OperationCanceledException)
        {
        }
        catch (ClipperException ex) when (ex.Code == ErrorCodes.ModelsLlmLoadFailed)
        {
            // The language model did not load (s8.1): the queue pauses with the reason, as extraction does.
            if (_llmFailure?.LlmId != jobLlm) _llmFailure = new LlmFailure(jobLlm, LoadReason(ex));
            SafeLog(DiagnosticLevels.Error, ex.Code, ex.Args, ex.ToString());
            try
            {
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
            // Anything else: this character and category wait for the inventory to change, so the pass never loops on a failure.
            SafeLog(DiagnosticLevels.Warning, EventCodes.CompositionFailed, new Dictionary<string, string>
            {
                ["voice"] = cell.VoiceName, ["category"] = cell.Category.Name,
            }, ex.ToString());
            try
            {
                // A request the model did not answer is asked again at the next start; anything else waits for new words.
                if (ex is ClipperException { Code: ErrorCodes.ComposerFailed } failed && failed.Args.GetValueOrDefault("reason") == "llm")
                    lock (_extractSync) _composeFailed.Add(cell.Key + "|" + cell.Inventory.Signature);
                else MarkTried(projectId, cell);
                lock (_extractSync) _composeDone++;
            }
            catch (ClipperException) { }
        }
        finally
        {
            lock (_extractSync)
            {
                _extractJob = null;
                _extractProject = null;
                if (_composing is { } c && c.Project == projectId && c.Stage != CompositionStage.Done) _composing = (projectId, CompositionStage.Waiting, null, c.Done, c.Total);
            }
            RaiseExtraction(projectId);
        }
        return true;
    }

    /// <summary>155 A's row and box: the pass's stage and every character's composed lines. Called inside the Engine's lock.</summary>
    CompositionDto? CompositionOf(Guid projectId, ScannedProject project, Recognition r)
    {
        var folder = project.Folder;
        var enabled = CompositionFor(folder);
        var (_, speech) = ActiveCategories(project);
        var composed = ProjectStore.ReadComposed(folder);
        // D231: the clips are read once for every character's inventory, here and in the due cells; M2: only what an inventory reads.
        var clips = r.Voices.Count > 0 ? ProjectStore.ReadClipVoices(folder) : [];
        var perCategory = PerCategory;
        var characters = new List<CompositionCharacterDto>();
        PrefetchInventories(projectId, folder, r, r.Voices.Keys, clips);
        foreach (var voice in r.Voices.Values.OrderBy(v => v.Position))
        {
            var inventory = InventoryOf(projectId, folder, r, voice.Id, clips);
            if (inventory.Words.Count == 0) continue;
            var count = speech.Sum(c => Math.Min(perCategory,
                composed.Count(x => x.VoiceId == voice.Id && x.CategoryId == c.Id && x.State != ClipState.Rejected)));
            characters.Add(new CompositionCharacterDto(voice.Id, voice.Name, inventory.Words.Count, inventory.Runs.Count, count, speech.Count * perCategory,
                composed.Count(c => c.VoiceId == voice.Id && c.Origin == ComposedOrigin.Pass && c.State == ClipState.Pending)));
        }
        if (characters.Count == 0 && !enabled) return null;
        (Guid Project, CompositionStage Stage, string? Voice, int Done, int Total)? state;
        lock (_extractSync) state = _composing is { } s && s.Project == projectId ? s : null;
        var stage = state?.Stage ?? CompositionStage.Waiting;
        if (stage is CompositionStage.Waiting or CompositionStage.Done && enabled && characters.Count > 0)
            stage = DueCells(projectId, project, r, clips, composed).Count == 0 ? CompositionStage.Done : CompositionStage.Waiting;
        // Paused with lines still due: the row says so, instead of waiting for files that are all done (my check of `n2.8`).
        if (stage == CompositionStage.Waiting && enabled && characters.Count > 0 && ReadRun(folder) == ExtractionRun.Paused) stage = CompositionStage.Paused;
        var idle = stage is CompositionStage.Waiting or CompositionStage.Done or CompositionStage.Paused;
        var target = characters.Sum(c => c.Target);
        int? percent = target > 0 && !idle ? characters.Sum(c => c.Composed) * 100 / target : null;
        return new CompositionDto(enabled, stage, percent, idle ? null : state?.Voice,
            characters.Sum(c => c.Composed), characters.Sum(c => c.Target), ActiveModelOrNull(), characters,
            composed.Count(c => c.Origin == ComposedOrigin.Pass && c.State == ClipState.Pending), perCategory);
    }

    /// <summary>«Volver a componer» (D217): the automatic pass's pending lines go with their masters, the inventory is built again, and
    /// every character and category is composed again; approved and rejected lines, and the Compositor's, stay; real clips are not touched and nothing is extracted again.</summary>
    public ExtractionDto Recompose(Guid projectId, Guid? voiceId = null)
    {
        // D225: one character's lines alone, when a character is given: the others' pending lines stay (my check of `n2.15`: Zoiberg
        // had few lines and Bender's 155 were not to be thrown away).
        var only = voiceId?.ToString("N");
        int removed;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var gone = ProjectStore.ReadComposed(folder).Where(c => c.Origin == ComposedOrigin.Pass && c.State == ClipState.Pending
                && (voiceId is null || c.VoiceId == voiceId)).ToList();
            // The removed lines are never proposed again (D218).
            var retired = ReadRetired(folder);
            foreach (var clip in gone.Where(c => c.VoiceId is not null))
            {
                var list = retired.TryGetValue(clip.VoiceId!.Value.ToString("N"), out var l) ? l : retired[clip.VoiceId.Value.ToString("N")] = [];
                if (!list.Contains(clip.LineKey)) list.Add(clip.LineKey);
            }
            ProjectStore.WriteSetting(folder, CompositionRetiredKey, JsonSerializer.Serialize(retired));
            foreach (var clip in gone)
            {
                ProjectStore.DeleteComposed(folder, clip.Id);
                TryDelete(Path.Combine(folder, clip.MasterFile.Replace('/', Path.DirectorySeparatorChar)));
            }
            if (only is null) ProjectStore.WriteSetting(folder, CompositionTriedKey, null);
            else
            {
                var tried = ReadTried(folder);
                foreach (var key in tried.Keys.Where(k => k.StartsWith(only + "|", StringComparison.Ordinal)).ToList()) tried.Remove(key);
                ProjectStore.WriteSetting(folder, CompositionTriedKey, JsonSerializer.Serialize(tried));
            }
            removed = gone.Count;
            // The inventory is built again too, with the cut rules of the Clipper that runs.
            lock (_inventories)
                foreach (var key in _inventories.Keys.Where(k => k.Project == projectId && (voiceId is null || k.Voice == voiceId)).ToList()) _inventories.Remove(key);
            lock (_extractSync)
            {
                if (only is null) _composeFailed.Clear();
                else _composeFailed.RemoveWhere(k => k.StartsWith(only + "|", StringComparison.Ordinal));
                _composeDone = 0;
                if (_composing is { } c && c.Project == projectId) _composing = null;
            }
        }
        SafeLog(DiagnosticLevels.Info, EventCodes.CompositionRestarted, new Dictionary<string, string>
        {
            ["project"] = projectId.ToString("D"), ["count"] = removed.ToString(CultureInfo.InvariantCulture),
            ["voice"] = voiceId?.ToString("D") ?? "",
        });
        RaiseClips(projectId, ClipSelection.AllComposed());
        RaiseExtraction(projectId);
        KickExtraction();
        lock (_sync) return GetExtraction(projectId);
    }

    // ------------------------------------------------------------------ the Compositor (157 C)

    string? ComposerBlocked()
    {
        if (_composer is LlmPhraseComposer && ListLlms().FirstOrDefault(l => l.Active)?.State != PackageState.Ready) return "noModels";
        return LlmFailureReason is { } reason ? reason switch { "unsupported" => "llmUnsupported", "memory" => "llmMemory", _ => "llmFailed" } : null;
    }

    public ComposerDto GetComposer(Guid projectId)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), projectId));
            var r = RecognitionFor(projectId, project.Folder);
            // M2: the clips are read once for every character's inventory, only what an inventory reads.
            var clips = r.Voices.Count > 0 ? ProjectStore.ReadClipVoices(project.Folder) : [];
            PrefetchInventories(projectId, project.Folder, r, r.Voices.Keys, clips);
            var characters = r.Voices.Values.OrderBy(v => v.Position)
                .Select(v => (Voice: v, Inventory: InventoryOf(projectId, project.Folder, r, v.Id, clips)))
                .Where(x => x.Inventory.Words.Count > 0)
                .Select(x => new ComposerCharacterDto(x.Voice.Id, x.Voice.Name, x.Inventory.Words.Count, x.Inventory.Runs.Count, x.Inventory.Version)).ToList();
            return new ComposerDto(projectId, characters, ActiveModelOrNull(), ComposerBlocked(), ReadProcessing().ComposerNoticeSeen);
        }
    }

    (Recognition R, Inventory Inventory, string Name) Character(Guid projectId, Guid voiceId)
    {
        var project = Readable(Find(RequireRoot(), projectId));
        var r = RecognitionFor(projectId, project.Folder);
        var voice = r.Voices.GetValueOrDefault(voiceId) ?? throw new ClipperException(ErrorCodes.VoiceNotFound, voiceId.ToString("D"));
        return (r, InventoryOf(projectId, project.Folder, r, voiceId), voice.Name);
    }

    public InventoryDto GetInventory(Guid projectId, Guid voiceId)
    {
        lock (_sync)
        {
            var (_, inventory, name) = Character(projectId, voiceId);
            // D233 (169 A): each run with its best take, shortest first; a client reads this again only when the Version changes.
            var phrases = inventory.Runs.Values.Select(takes => takes[0]).OrderBy(t => t.DurationMs).ThenBy(t => t.Key, StringComparer.Ordinal)
                .Select(t => new InventoryRunDto(t.Text.Trim(), t.Key, t.ItemId, t.StartMs, t.EndMs)).ToList();
            return new InventoryDto(voiceId, name, inventory.Words.Select(w => new InventoryWordDto(w.Text, w.Count, w.Cuttable)).ToList(), inventory.Runs.Count,
                inventory.Whole, phrases, inventory.Version);
        }
    }

    /// <summary>D242: the kind of each cuttable word of the character, for the Compositor's «Palabras». Kinds are kept in the project by
    /// word, so only words new to the inventory go to the model, each with a line the character said it in. The GPU does one thing at a
    /// time (D238): while the project extracts, or with no language model, nothing is asked and the words not tagged yet stay «other».</summary>
    public async Task<WordKindsDto> GetWordKindsAsync(Guid projectId, Guid voiceId, CancellationToken cancellation)
    {
        Inventory inventory;
        string folder;
        Dictionary<string, string> kinds;
        bool canAsk;
        // A finished extraction stays «running» (it takes files added later): what counts is the queue working now.
        bool queueWorking;
        lock (_extractSync) queueWorking = _extracting;
        lock (_sync)
        {
            (_, inventory, _) = Character(projectId, voiceId);
            folder = ProjectFolder(projectId);
            kinds = ReadWordKinds(folder, voiceId);
            canAsk = ComposerBlocked() != "noModels" && !(queueWorking && ReadRun(folder) == ExtractionRun.Running);
        }
        var words = inventory.Words.Where(w => w.Cuttable).ToList();
        var missing = words.Where(w => !kinds.ContainsKey(w.Key)).ToList();
        if (missing.Count > 0 && canAsk)
        {
            var asks = missing.Select(w => (w.Text, ExampleLine(inventory, w.Key))).ToList();
            IReadOnlyList<string> tagged = [];
            await AsUserAsync(async () => tagged = await _composer.TagWordsAsync(asks, cancellation).ConfigureAwait(false)).ConfigureAwait(false);
            for (var i = 0; i < missing.Count && i < tagged.Count; i++) kinds[missing[i].Key] = tagged[i];
            lock (_sync) ProjectStore.WriteSetting(ProjectFolder(projectId), WordKindsKey(voiceId), System.Text.Json.JsonSerializer.Serialize(kinds));
        }
        return new WordKindsDto(voiceId, words.GroupBy(w => w.Text).ToDictionary(g => g.Key, g => kinds.GetValueOrDefault(g.First().Key, WordKinds.Other)),
            words.All(w => kinds.ContainsKey(w.Key)));
    }

    static string WordKindsKey(Guid voiceId) => $"{WordKindsPrefix}{voiceId:N}";

    /// <summary>The live check (D242): a voice's kept kinds cleared, so it is tagged again.</summary>
    internal void ClearWordKindsForTests(Guid projectId, Guid voiceId)
    {
        lock (_sync) ProjectStore.WriteSetting(ProjectFolder(projectId), WordKindsKey(voiceId), null);
    }

    /// <summary>The live check (D242): the line each cuttable word is asked with, by its text.</summary>
    internal Dictionary<string, string> WordLinesForTests(Guid projectId, Guid voiceId)
    {
        lock (_sync)
        {
            var (_, inventory, _) = Character(projectId, voiceId);
            return inventory.Words.Where(w => w.Cuttable).GroupBy(w => w.Text).ToDictionary(g => g.Key, g => ExampleLine(inventory, g.First().Key));
        }
    }

    static Dictionary<string, string> ReadWordKinds(string folder, Guid voiceId)
    {
        if (ProjectStore.ReadSetting(folder, WordKindsKey(voiceId)) is not { Length: > 0 } json) return [];
        try { return System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? []; }
        catch (System.Text.Json.JsonException) { return []; }
    }

    /// <summary>A line the character said the word in: the phrase of its own cuttable run, or of the shortest run that holds it.</summary>
    static string ExampleLine(Inventory inventory, string key)
    {
        if (inventory.Runs.TryGetValue(key, out var takes) && takes.Count > 0) return takes[0].PhraseText.Trim();
        var holder = inventory.Runs.Where(r => (" " + r.Key + " ").Contains(" " + key + " ", StringComparison.Ordinal))
            .OrderBy(r => r.Key.Length).Select(r => r.Value[0].PhraseText).FirstOrDefault();
        return holder?.Trim() ?? key;
    }

    /// <summary>«Proponer» (157 C): three lines for the character from what it should say, without a category.</summary>
    public async Task<ComposerProposalsDto> ProposeAsync(Guid projectId, ComposerProposeRequest request, CancellationToken cancellation)
    {
        Recognition r;
        Inventory inventory;
        string name, model;
        HashSet<string> avoid;
        long maxMs;
        lock (_sync)
        {
            if (string.IsNullOrWhiteSpace(request.Request))
                throw new ClipperException(ErrorCodes.ComposerLineInvalid, "empty request", ClipperException.Arg("reason", "empty"));
            (r, inventory, name) = Character(projectId, request.VoiceId);
            if (inventory.Runs.Count == 0) throw new ClipperException(ErrorCodes.ComposerNotReady, "no cuttable runs", ClipperException.Arg("reason", "noInventory"));
            if (ComposerBlocked() == "noModels") throw new ClipperException(ErrorCodes.ComposerNotReady, "no language model", ClipperException.Arg("reason", "noModels"));
            avoid = ProjectStore.ReadComposed(ProjectFolder(projectId)).Where(c => c.VoiceId == request.VoiceId && c.State == ClipState.Rejected)
                .Select(c => c.LineKey).ToHashSet();
            foreach (var line in ProjectStore.ReadDeletedLines(ProjectFolder(projectId), request.VoiceId)) avoid.Add(line);
            foreach (var key in request.Exclude ?? []) avoid.Add(Composition.LineKey(key));
            maxMs = Composition.MaxComposedMs;
            model = ActiveLlmName();
        }
        var keys = inventory.Runs.Keys.ToList();
        var chosen = new List<List<CutRun>>();
        var scores = new List<(int Score, string Reason, bool Low)>();
        var siblings = new List<string>();
        // D229: what the request does, round by round, for the live console; gone when it ends.
        using var live = new LiveRequest(projectId, request.VoiceId, name, request.Request!, model, _time.GetUtcNow(), cancellation);
        // The GPU does one thing at a time: a request pauses a running extraction and resumes it when it ends; the banner shows the
        // request's state and buttons in the extraction's place.
        Publish(live, ComposerStages.Writing, []);
        HoldExtraction(live);
        try
        {
            await AsUserAsync(async () =>
            {
                // D220: the model writes rounds of lines and reviews every usable one; the best that make sense and do what was asked are
                // proposed. D222: as many as Ajustes' «Frases por categoría» (at least 3), and when none reaches the bar the best three are
                // shown anyway with their scores, so I decide (my check of `n2.11`).
                var wanted = Math.Max(3, PerCategory);
                var log = new List<ComposerLogLineDto>();
                var candidates = new List<(List<CutRun> Runs, int Log, int Score, string Reason)>();
                var rounds = Math.Min(Composition.MaxRequestRounds, wanted / 3 + 2);
                live.Wanted = wanted;
                live.Rounds = rounds;
                for (var round = 0; round < rounds && candidates.Count(c => c.Score >= Composition.ReviewMin) < wanted; round++)
                {
                    var from = log.Count;
                    live.Starts.Add(from);
                    Publish(live, ComposerStages.Writing, log);
                    // D232: the grounded composer reads the whole inventory and the earlier rounds' reviews, and says which stage it is in.
                    var feedback = candidates.Select(c => (Composition.DisplayText(c.Runs.Select(x => x.Text)), c.Score, c.Reason)).ToList();
                    var lines = await StepAsync(live, token => _composer.ProposeAsync(new ComposeAsk(name, null, null, request.Request, keys,
                        avoid.ToList(), Composition.LinesAsked, inventory, feedback, stage => Publish(live, stage, log)), token)).ConfigureAwait(false);
                    var usable = Usable(inventory, lines, avoid, maxMs, Composition.RequestMaxPieces, Composition.RequestMaxSingleWordPieces, siblings, log);
                    Publish(live, ComposerStages.Reviewing, log);
                    if (usable.Count == 0 && round >= 1) break;
                    var texts = usable.Select(u => Composition.DisplayText(u.Select(x => x.Text))).ToList();
                    var reviews = await StepAsync(live, token => _composer.ReviewAsync(name, request.Request!, texts, token)).ConfigureAwait(false);
                    var at = from;
                    for (var i = 0; i < usable.Count; i++)
                    {
                        while (log[at].Outcome != ComposeOutcomes.Used) at++;
                        // The score shows in the live console at once; which lines are proposed is decided at the end.
                        // D232: the part the review says fails is shown on its own, in the client's language.
                        var (part, reason) = LlmPhraseComposer.SplitPart(reviews[i].Reason);
                        log[at] = log[at] with { Score = reviews[i].Score, Review = reason, Part = part };
                        candidates.Add((usable[i], at++, reviews[i].Score, reviews[i].Reason));
                    }
                    live.Good = candidates.Count(c => c.Score >= Composition.ReviewMin);
                    Publish(live, ComposerStages.Reviewing, log);
                }
                var good = candidates.Where(c => c.Score >= Composition.ReviewMin).OrderByDescending(c => c.Score).Take(wanted).ToList();
                var low = good.Count == 0;
                if (low) good = candidates.OrderByDescending(c => c.Score).Take(3).ToList();
                foreach (var c in candidates)
                {
                    var keep = good.Any(g => g.Log == c.Log);
                    var (part, reason) = LlmPhraseComposer.SplitPart(c.Reason);
                    log[c.Log] = log[c.Log] with { Outcome = keep && !low ? ComposeOutcomes.Used : c.Score >= Composition.ReviewMin ? ComposeOutcomes.NotNeeded : ComposeOutcomes.LowScore,
                        Score = c.Score, Review = reason, Part = part };
                }
                chosen.AddRange(good.Select(g => g.Runs));
                scores.AddRange(good.Select(g => (g.Score, LlmPhraseComposer.SplitPart(g.Reason).Reason, low)));
                AddLog(projectId, name, null, request.Request, model, log);
            }).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (live.Cancelled && !cancellation.IsCancellationRequested)
        {
            // «Cancelar» in the banner: nothing is proposed and nothing is kept.
            return new ComposerProposalsDto(request.VoiceId, model, [], Cancelled: true);
        }
        finally
        {
            EndLive(live);
            ReleaseExtraction(live);
        }
        lock (_sync) return new ComposerProposalsDto(request.VoiceId, model, chosen.Select((runs, i) => LineDto(inventory, r, runs) with
            { Score = scores[i].Score, Review = scores[i].Reason, LowScore = scores[i].Low }).ToList());
    }

    // ------------------------------------------------------------------ the live console of a request (D229)

    /// <summary>A running Compositor request: its fixed facts, and where each round's lines start in its log.</summary>
    sealed class LiveRequest(Guid project, Guid voiceId, string voiceName, string request, string model, DateTimeOffset started,
        CancellationToken caller) : IDisposable
    {
        public readonly Guid Project = project, VoiceId = voiceId;
        public readonly string VoiceName = voiceName, Request = request, Model = model;
        public readonly DateTimeOffset Started = started;
        public readonly List<int> Starts = [];
        public int Wanted, Rounds, Good;
        /// <summary>Ends the request: the caller went away, or «Cancelar» in the banner.</summary>
        public readonly CancellationTokenSource Stop = CancellationTokenSource.CreateLinkedTokenSource(caller);
        public volatile bool Cancelled;
        /// <summary>The banner's «Pausar»: the running step is cut and waits for <see cref="Resumed"/> (guarded by <see cref="Gate"/>).</summary>
        public readonly object Gate = new();
        public bool Paused;
        public CancellationTokenSource? Step;
        public TaskCompletionSource Resumed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>This request paused the project's running extraction, so it resumes it when it ends.</summary>
        public volatile bool HoldsExtraction;

        public void Dispose() => Stop.Dispose();
    }

    /// <summary>One call to the model that «Pausar» can cut: it waits while paused, and a cut call runs again from its start on «Reanudar».</summary>
    static async Task<T> StepAsync<T>(LiveRequest live, Func<CancellationToken, Task<T>> step)
    {
        while (true)
        {
            Task resumed;
            lock (live.Gate) resumed = live.Paused ? live.Resumed.Task : Task.CompletedTask;
            await resumed.WaitAsync(live.Stop.Token).ConfigureAwait(false);
            CancellationTokenSource cut;
            lock (live.Gate)
            {
                if (live.Paused) continue;
                cut = CancellationTokenSource.CreateLinkedTokenSource(live.Stop.Token);
                live.Step = cut;
            }
            try
            {
                return await step(cut.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!live.Stop.IsCancellationRequested && cut.IsCancellationRequested)
            {
                // Paused: the step runs again once resumed.
            }
            finally
            {
                lock (live.Gate) if (live.Step == cut) live.Step = null;
                cut.Dispose();
            }
        }
    }

    LiveRequest? LiveFor(Guid projectId)
    {
        lock (_composerLive) return _composerLive.TryGetValue(projectId, out var live) ? live.Owner : null;
    }

    /// <summary>The banner's «Pausar» while a Compositor request runs: the model stops at once; what earlier rounds wrote is kept.</summary>
    public ComposerProgressDto PauseComposer(Guid projectId)
    {
        if (LiveFor(projectId) is { } live)
        {
            CancellationTokenSource? cut;
            lock (live.Gate)
            {
                if (live.Paused) return GetComposerProgress(projectId);
                live.Paused = true;
                live.Resumed = new(TaskCreationOptions.RunContinuationsAsynchronously);
                cut = live.Step;
            }
            try { cut?.Cancel(); } catch (ObjectDisposedException) { }
            ShowPaused(live, paused: true);
        }
        return GetComposerProgress(projectId);
    }

    /// <summary>The banner's «Reanudar»: the cut step runs again.</summary>
    public ComposerProgressDto ResumeComposer(Guid projectId)
    {
        if (LiveFor(projectId) is { } live)
        {
            TaskCompletionSource resumed;
            lock (live.Gate)
            {
                if (!live.Paused) return GetComposerProgress(projectId);
                live.Paused = false;
                resumed = live.Resumed;
            }
            ShowPaused(live, paused: false);
            resumed.TrySetResult();
        }
        return GetComposerProgress(projectId);
    }

    /// <summary>The banner's «Cancelar»: the request ends without lines; an extraction it paused resumes.</summary>
    public ComposerProgressDto CancelComposer(Guid projectId)
    {
        if (LiveFor(projectId) is { } live)
        {
            live.Cancelled = true;
            try { live.Stop.Cancel(); } catch (ObjectDisposedException) { }
        }
        return GetComposerProgress(projectId);
    }

    /// <summary>A request that starts while the project's extraction runs pauses it, as the banner's «Pausar» would.</summary>
    void HoldExtraction(LiveRequest live)
    {
        lock (_sync)
            if (ReadRun(ProjectFolder(live.Project)) != ExtractionRun.Running) return;
        live.HoldsExtraction = true;
        PauseExtraction(live.Project);
    }

    /// <summary>When a request that paused the extraction ends, the extraction resumes, unless something else changed it meanwhile.</summary>
    void ReleaseExtraction(LiveRequest live)
    {
        if (!live.HoldsExtraction) return;
        try
        {
            lock (_sync)
                if (ReadRun(ProjectFolder(live.Project)) != ExtractionRun.Paused) return;
            ResumeExtraction(live.Project);
        }
        catch (ClipperException)
        {
            // The project closed or its folder went away: there is nothing to resume.
        }
    }

    /// <summary>«Extraer» or «Reanudar» while a request runs: the extraction waits, paused, and the request resumes it when it ends.</summary>
    bool HeldByComposer(Guid projectId)
    {
        if (LiveFor(projectId) is not { } live) return false;
        live.HoldsExtraction = true;
        return true;
    }

    /// <summary>Each project's running request as its console shows it (guarded by itself); a newer request of the same project takes the
    /// place of an older one.</summary>
    readonly Dictionary<Guid, (LiveRequest Owner, ComposerProgressDto Progress)> _composerLive = [];

    /// <summary>The request's state after a round started, was written or was reviewed: copied, so a reader never sees the log change.</summary>
    void Publish(LiveRequest live, string stage, List<ComposerLogLineDto> log)
    {
        bool paused;
        lock (live.Gate) paused = live.Paused;
        var rounds = live.Starts.Select((from, i) => new ComposerRoundDto(i + 1, Composition.LinesAsked,
            log.GetRange(from, (i + 1 < live.Starts.Count ? live.Starts[i + 1] : log.Count) - from))).ToList();
        var progress = new ComposerProgressDto(live.Project, true, live.VoiceId, live.VoiceName, live.Request, live.Model, stage, live.Starts.Count,
            live.Rounds, live.Started, live.Wanted, live.Good, Composition.ReviewMin, rounds, paused);
        lock (_composerLive)
        {
            // An older request still running does not hide a newer one's console.
            if (_composerLive.TryGetValue(live.Project, out var current) && current.Owner != live && current.Owner.Started > live.Started) return;
            _composerLive[live.Project] = (live, progress);
        }
        Raise(HostEventKinds.ComposerProgress, ClipperException.Arg("project", live.Project.ToString("D")));
    }

    /// <summary>The request's last published state with «Pausar»'s state changed, so the banner shows it at once.</summary>
    void ShowPaused(LiveRequest live, bool paused)
    {
        lock (_composerLive)
        {
            if (!_composerLive.TryGetValue(live.Project, out var current) || current.Owner != live) return;
            _composerLive[live.Project] = (live, current.Progress with { Paused = paused });
        }
        Raise(HostEventKinds.ComposerProgress, ClipperException.Arg("project", live.Project.ToString("D")));
    }

    void EndLive(LiveRequest live)
    {
        lock (_composerLive)
        {
            if (!_composerLive.TryGetValue(live.Project, out var current) || current.Owner != live) return;
            _composerLive.Remove(live.Project);
        }
        Raise(HostEventKinds.ComposerProgress, ClipperException.Arg("project", live.Project.ToString("D")));
    }

    /// <summary>D229: the project's running Compositor request, for its live console; not running when there is none.</summary>
    public ComposerProgressDto GetComposerProgress(Guid projectId)
    {
        lock (_composerLive)
            return _composerLive.TryGetValue(projectId, out var live) ? live.Progress : new ComposerProgressDto(projectId, false);
    }

    /// <summary>The active model's review of given lines, as a request's lines are reviewed; a live check scores hand-made reference lines
    /// with it (D232).</summary>
    internal async Task<IReadOnlyList<(int Score, string Reason)>> ReviewLinesAsync(string character, string request, IReadOnlyList<string> lines,
        CancellationToken cancellation)
    {
        IReadOnlyList<(int Score, string Reason)> result = [];
        await AsUserAsync(async () => result = await _composer.ReviewAsync(character, request, lines, cancellation).ConfigureAwait(false)).ConfigureAwait(false);
        return result;
    }

    /// <summary>A character's inventory, for a live check's view of what the grounded composer shows (D232).</summary>
    internal Inventory ComposerInventory(Guid projectId, Guid voiceId)
    {
        lock (_sync) return Character(projectId, voiceId).Inventory;
    }

    /// <summary>Runs a Compositor request to the language model as the user's, not the queue's.</summary>
    async Task AsUserAsync(Func<Task> body)
    {
        Interlocked.Increment(ref _userLlmRequests);
        _userLlm.Value = true;
        try { await body().ConfigureAwait(false); }
        finally
        {
            _userLlm.Value = false;
            Interlocked.Decrement(ref _userLlmRequests);
        }
    }

    /// <summary>«Escribir yo la frase»: the typed line covered with the fewest runs; the words no run says are listed.</summary>
    public ComposedLineDto CoverLine(Guid projectId, ComposerLineRequest request)
    {
        lock (_sync)
        {
            var (r, inventory, _) = Character(projectId, request.VoiceId);
            var (pieces, missing) = Composition.Segment(request.Text ?? "", inventory.Runs.Keys.ToHashSet());
            var runs = TakesFor(inventory, pieces.Where(p => !missing.Contains(p)));
            var line = LineDto(inventory, r, runs, missing);
            if (missing.Count == 0) return line;
            // D233 (169 A): the runs that say a missing word, for «Usar».
            var swaps = Composition.Swaps(request.Text ?? "", missing, inventory.Runs)
                .Select(s => new ComposedSwapDto(s.Missing, s.Run.Text.Trim(), s.Run.Key, s.Run.ItemId, s.Run.StartMs, s.Run.EndMs, s.Replaces, s.Line)).ToList();
            return line with { Swaps = swaps };
        }
    }

    /// <summary>The runs a client sent back, each one of the character's current cuttable runs.</summary>
    List<CutRun> Resolve(Guid projectId, Guid voiceId, IReadOnlyList<ComposedPieceRef> pieces)
    {
        var (_, inventory, _) = Character(projectId, voiceId);
        if (pieces.Count == 0) throw new ClipperException(ErrorCodes.ComposerLineInvalid, "no pieces", ClipperException.Arg("reason", "empty"));
        if (pieces.Count > Composition.MaxPieces) throw new ClipperException(ErrorCodes.ComposerLineInvalid, "too many pieces", ClipperException.Arg("reason", "long"));
        // A piece is one of the character's runs, its edges moved out by hand at most NudgeMs (D219) and in as far as it still keeps voice (D239).
        var all = inventory.Runs.Values.SelectMany(x => x).ToList();
        var runs = pieces.Select(p =>
        {
            // A piece's own words first: an edge dragged 500 ms can be nearer another, longer run of the same file (D220).
            var run = all.Where(x => x.ItemId == p.ItemId && p.StartMs >= x.StartMs - Composition.NudgeMs && p.StartMs < x.EndMs
                    && p.EndMs <= x.EndMs + Composition.NudgeMs && p.EndMs > x.StartMs)
                .OrderBy(x => string.IsNullOrEmpty(p.Key) || x.Key == p.Key ? 0 : 1).ThenBy(x => Math.Abs(x.StartMs - p.StartMs) + Math.Abs(x.EndMs - p.EndMs)).FirstOrDefault();
            if (run is null || p.StartMs < 0 || p.EndMs - p.StartMs < Composition.MinVoiceMs)
                throw new ClipperException(ErrorCodes.ComposerLineInvalid, $"{p.ItemId:D} {p.StartMs}–{p.EndMs}", ClipperException.Arg("reason", "pieces"));
            return run with { StartMs = p.StartMs, EndMs = p.EndMs };
        }).ToList();
        // A composed line may be longer than the clip duration limit (a joke), up to Overlay's 10 minutes (D167).
        if (runs.Sum(x => x.DurationMs) > Composition.MaxComposedMs)
            throw new ClipperException(ErrorCodes.ComposerLineInvalid, "longer than the clip limit", ClipperException.Arg("reason", "long"));
        return runs;
    }

    /// <summary>▶ on a proposal: the whole montage as raw 48 kHz mono 16-bit samples, not cleaned and not stored; levelled as the
    /// Library would play it (D251), and with the character's tone when Ajustes evens it out (D316).</summary>
    public async Task<byte[]> PreviewMontageAsync(Guid projectId, ComposerMontageRequest request, CancellationToken cancellation)
    {
        List<(string Flac, long StartMs, long EndMs)> audio;
        bool level;
        string? toned;
        lock (_sync) toned = EvenToneOn() ? ProjectFolder(projectId) : null;
        // Before the montage, not after it: a project renamed meanwhile no longer has this folder.
        var tone = toned is null ? null : ToneOf(toned, request.VoiceId);
        lock (_sync)
        {
            level = LevelFor(ProjectFolder(projectId));
            var runs = Resolve(projectId, request.VoiceId, request.Pieces);
            audio = PieceAudio(ProjectFolder(projectId), RecognitionFor(projectId, ProjectFolder(projectId)), runs);
            lock (_decodeSync) _decodes++;
        }
        var work = Path.Combine(_extractFolder, "preview-" + Guid.NewGuid().ToString("N"));
        try
        {
            var wav = Path.Combine(work, "montage.wav");
            var ended = 0;
            void End()
            {
                if (Interlocked.Exchange(ref ended, 1) == 0) EndDecode();
            }
            try { await MontageAsync(audio, false, work, wav, cancellation, End).ConfigureAwait(false); }
            finally { End(); }
            var samples = ReadWavSamples(wav);
            if (tone is not null)
            {
                var evened = Evened(samples, new Evening(tone, [.. audio.Select(p => (p.StartMs, p.EndMs))]), level);
                return evened.Length <= Composition.MaxComposedMs * 96 ? evened : evened[..(int)(Composition.MaxComposedMs * 96)];
            }
            if (level) ClipLevel.Apply(samples.AsSpan(), ClipLevel.GainDb(samples));
            var count = (int)Math.Min(samples.Length, Composition.MaxComposedMs * 48);
            var bytes = new byte[count * 2];
            for (var i = 0; i < count; i++)
                BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i * 2), (short)Math.Clamp(samples[i] * 32768f, short.MinValue, short.MaxValue));
            return bytes;
        }
        finally
        {
            try { if (Directory.Exists(work)) Directory.Delete(work, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>«A la Biblioteca» (157 C): the line is montaged and stored pending and without a category, chosen when it is published.</summary>
    public async Task<ClipChangeDto> SaveComposedAsync(Guid projectId, ComposerMontageRequest request, CancellationToken cancellation)
    {
        List<CutRun> runs;
        lock (_sync) runs = Resolve(projectId, request.VoiceId, request.Pieces);
        var origin = request.Origin == ComposedOrigin.Pass ? ComposedOrigin.Request : request.Origin;
        var model = origin == ComposedOrigin.Typed ? "" : request.Model ?? "";
        var record = await ComposeClipAsync(projectId, request.VoiceId, null, runs, origin, model, cancellation).ConfigureAwait(false)
            ?? throw new ClipperException(ErrorCodes.VoiceNotFound, request.VoiceId.ToString("D"));
        // Translated now only when the model is already loaded; otherwise the queue translates it later (review of N2).
        if (record.Translation is null && _llm is { HasExited: false })
            try { await AsUserAsync(() => TranslateComposedAsync(projectId, [record], cancellation)).ConfigureAwait(false); }
            catch (Exception ex) when (ex is ClipperException or IOException or HttpRequestException)
            {
                SafeLog(DiagnosticLevels.Warning, EventCodes.TranslationFailed, ClipperException.Arg("name", "composed"), ex.ToString());
            }
        SafeLog(DiagnosticLevels.Info, EventCodes.ComposedSaved, ClipperException.Arg("id", record.Id));
        RaiseClips(projectId, ClipSelection.Of([record.Id]));
        return new ClipChangeDto(GetClips(projectId), [record.Id]);
    }

    /// <summary>Another take of a stored composed clip's pieces (156 A): the clip is montaged again with them and stays pending.</summary>
    public async Task<ClipChangeDto> SetComposedPiecesAsync(Guid projectId, string clipId, ComposedPiecesRequest request, CancellationToken cancellation)
    {
        ComposedRecord old;
        List<CutRun> runs;
        lock (_sync)
        {
            old = ProjectStore.ReadComposedClip(ProjectFolder(projectId), clipId) ?? throw NotFound(clipId);
            if (old.VoiceId is not { } voice) throw Invalid("voice", $"{clipId} has no character");
            // A stored line's pieces keep their words: a client that sends no key gets the stored one, piece by piece.
            var pieces = request.Pieces.Select((p, i) => string.IsNullOrEmpty(p.Key) && i < old.Pieces.Count ? p with { Key = old.Pieces[i].Key } : p).ToList();
            runs = Resolve(projectId, voice, pieces);
            if (string.Join(' ', runs.Select(x => x.Key)) != old.LineKey) throw Invalid("pieces", "the pieces say another line");
            var target = Composition.ClipId(voice, runs.Select(x => (x.ItemId, x.StartMs, x.EndMs)));
            if (target != old.Id && ProjectStore.ReadComposedClip(ProjectFolder(projectId), target) is { State: ClipState.Rejected })
                throw Invalid("rejected", $"{target} is rejected");
        }
        var record = await ComposeClipAsync(projectId, old.VoiceId.Value, old.CategoryId, runs, old.Origin, old.Model, cancellation).ConfigureAwait(false)
            ?? throw NotFound(clipId);
        if (record.Id != old.Id)
            lock (_sync)
            {
                var folder = ProjectFolder(projectId);
                ProjectStore.SaveComposed(folder, record with { Translation = old.Translation, TranslationLanguage = old.TranslationLanguage, CreatedUtc = old.CreatedUtc });
                ProjectStore.MoveExportRecords(folder, old.Id, record.Id);
                ProjectStore.DeleteComposed(folder, old.Id);
                TryDelete(Path.Combine(folder, old.MasterFile.Replace('/', Path.DirectorySeparatorChar)));
            }
        RaiseClips(projectId, ClipSelection.Of([old.Id, record.Id]));
        return new ClipChangeDto(GetClips(projectId), [record.Id]);
    }

    // ------------------------------------------------------------------ in the Library

    /// <summary>The composed clips as the Library shows them (156 A), marked, with their pieces and takes. Called inside the Engine's lock.</summary>
    List<ClipDto> ComposedClips(Guid projectId, string folder, IReadOnlyDictionary<Guid, VoiceRecord> voices, IReadOnlyDictionary<string, CategoryDto> categories,
        string language, IReadOnlyList<ClipRecord> clips, ProjectSources sources, ClipSelection? only = null)
    {
        var composed = ProjectStore.ReadComposed(folder);
        if (composed.Count == 0) return [];
        var r = RecognitionFor(projectId, folder, sources);
        // D231: one inventory per character, not one per line.
        var inventories = new Dictionary<Guid, Inventory>();
        return composed.Select(c =>
        {
            // D231: a decision's answer builds the pieces of the lines it changed only; the others count.
            List<ComposedPieceDto>? pieces = null;
            if (only is null || only.Includes(c.Id, Guid.Empty, composed: true))
            {
                var inventory = c.VoiceId is { } v && r.Voices.ContainsKey(v)
                    ? inventories.TryGetValue(v, out var known) ? known : inventories[v] = InventoryOf(projectId, folder, r, v, clips)
                    : Inventory.Empty;
                pieces = c.Pieces.Select(p => PieceDto(inventory, r, p)).ToList();
            }
            return new ClipDto(c.Id, Guid.Empty, "", "", ClipKind.Speech, 0, c.DurationMs, c.Text, c.TranslationLanguage == language ? c.Translation : null,
                c.VoiceId, c.VoiceId is { } id && voices.TryGetValue(id, out var voice) ? voice.Name : null, false,
                c.CategoryId, c.CategoryId is { } k && categories.TryGetValue(k, out var category) ? category.Name : null, null, c.State,
                c.State == ClipState.Pending ? [ClipReasons.Composed] : [], c.Model, c.Cleaned, c.DurationMs, c.CreatedUtc, c.Reviewed, false, 0,
                true, pieces, c.Origin);
        }).ToList();
    }

    /// <summary>«Aprobar» on a composed clip: it is published with its character and the category chosen (a line from the Compositor
    /// has none until then).</summary>
    ClipChangeDto ApproveComposed(Guid projectId, string clipId, ClipSaveRequest request)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), projectId));
            var clip = ProjectStore.ReadComposedClip(project.Folder, clipId) ?? throw NotFound(clipId);
            if (clip.State == ClipState.Rejected) throw Invalid("rejected", $"{clipId} is rejected");
            var choice = request.Fragments.Count == 1 ? request.Fragments[0] : throw Invalid("fragments", "a composed clip has one fragment");
            var voices = ProjectStore.ReadVoiceList(project.Folder).Select(v => v.Id).ToHashSet();
            var voice = choice.VoiceId ?? clip.VoiceId;
            if (voice is not { } who || !voices.Contains(who)) throw Invalid("voice", clipId);
            var (active, _) = ActiveCategories(project);
            var category = (choice.CategoryId ?? clip.CategoryId) is { } k && active.FirstOrDefault(c => c.Id == k) is { } dto && Fits(dto.Kind, ClipKind.Speech) ? k
                : throw Invalid("category", $"{clipId} needs a category");
            ProjectStore.SaveComposed(project.Folder, clip with { VoiceId = who, CategoryId = category, State = ClipState.Published, Reviewed = true });
        }
        SafeLog(DiagnosticLevels.Info, EventCodes.ClipEdited, ClipperException.Arg("id", clipId));
        RaiseClips(projectId, ClipSelection.Of([clipId]));
        return Change(projectId, [clipId], [clipId]);
    }

    ClipChangeDto SetComposedState(Guid projectId, string clipId, ClipState state)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var clip = ProjectStore.ReadComposedClip(folder, clipId) ?? throw NotFound(clipId);
            if (state == ClipState.Pending && clip.State != ClipState.Rejected) return Change(projectId, [clipId], [clipId]);
            ProjectStore.SaveComposed(folder, clip with { State = state, Reviewed = state == ClipState.Rejected });
            // A rejected line of a character and category frees its place: the pair is composed again, without it (my check of the N2
            // candidate: rejected lines were not replaced while the inventory stayed the same).
            if (state == ClipState.Rejected && clip.VoiceId is { } voice && clip.CategoryId is { } category)
            {
                var tried = ReadTried(folder);
                if (tried.Remove(CellKey(voice, category))) ProjectStore.WriteSetting(folder, CompositionTriedKey, JsonSerializer.Serialize(tried));
            }
        }
        SafeLog(DiagnosticLevels.Info, state == ClipState.Rejected ? EventCodes.ClipRejected : EventCodes.ClipRecovered, ClipperException.Arg("id", clipId));
        RaiseClips(projectId, ClipSelection.Of([clipId]));
        if (state == ClipState.Rejected) KickExtraction();
        return Change(projectId, [clipId], [clipId]);
    }

    /// <summary>Retention: composed masters no composed clip names any more. Called inside the Engine's lock.</summary>
    static int SweepComposed(string folder)
    {
        var composed = Path.Combine(folder, ComposedFolder);
        if (!Directory.Exists(composed)) return 0;
        var kept = ProjectStore.ReadComposed(folder).Select(c => Path.GetFileName(c.MasterFile)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var removed = 0;
        foreach (var file in Directory.EnumerateFiles(composed, "*.wav"))
        {
            if (kept.Contains(Path.GetFileName(file))) continue;
            try { File.Delete(file); removed++; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return removed;
    }
}
