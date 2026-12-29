using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>Editing in the Library (slice S7, D106, D108–D112; Technical Architecture §13): a clip's draft is saved
/// as one decision (edges, cut marks, fragments, a join), a clip is rejected or recovered, any decision can be
/// undone, and a whole Library can be extracted again.</summary>
public sealed partial class ClipperEngine
{
    const string HistoryFolder = "history";
    /// <summary>The shortest fragment a save accepts (the prototype's 0.12 s).</summary>
    const long MinFragmentMs = 120;
    /// <summary>The longest gap to the next clip that «Unir con el siguiente» joins (D112 point 5).</summary>
    const long JoinGapMs = 1500;

    static ClipperException Invalid(string reason, string detail) =>
        new(ErrorCodes.ClipEditInvalid, detail, ClipperException.Arg("reason", reason));

    static ClipperException NotFound(string clipId) => new(ErrorCodes.ClipNotFound, clipId, ClipperException.Arg("id", clipId));

    static bool Fits(string categoryKind, ClipKind kind) => kind == ClipKind.Speech
        ? categoryKind is CategoryKinds.Speech or CategoryKinds.SpeechOrSound
        : categoryKind is CategoryKinds.Sound or CategoryKinds.SpeechOrSound;

    /// <summary>The next clip of the same file after <paramref name="clip"/> that «Unir con el siguiente» could join,
    /// and why it cannot when it cannot: "none", "gap", "voice", "kind" or "long" (D112 point 5).</summary>
    static (ClipRecord? Next, string? Problem) NextToJoin(IReadOnlyList<ClipRecord> clips, ClipRecord clip, long draftStart, long maxMs, bool checkLength = true)
    {
        var next = clips.Where(c => c.ItemId == clip.ItemId && c.Id != clip.Id && c.State != ClipState.Rejected && c.StartMs > clip.StartMs)
            .OrderBy(c => c.StartMs).FirstOrDefault();
        if (next is null) return (null, "none");
        if (next.StartMs - clip.EndMs > JoinGapMs) return (next, "gap");
        if (next.Kind != clip.Kind) return (next, "kind");
        if (next.VoiceId != clip.VoiceId) return (next, "voice");
        if (checkLength && next.EndMs - draftStart > maxMs) return (next, "long");
        return (next, null);
    }

    /// <summary>Saves a clip's draft (D112): approving it, with its edges, cut marks, fragments and a join. The audio
    /// is cut again from the project's copy only when the edges, cuts or join changed it.</summary>
    public async Task<ClipChangeDto> SaveClipAsync(Guid projectId, string clipId, ClipSaveRequest request, CancellationToken cancellation)
    {
        // N2: a composed clip is only approved, with its character and a category (D212).
        if (Composition.IsComposedId(clipId)) return ApproveComposed(projectId, clipId, request);
        string folder, flac, sha;
        ClipRecord clip;
        ClipRecord? next = null;
        List<(long Start, long End, ClipFragmentRequest Choice)> pieces;
        Dictionary<string, IReadOnlyList<PhraseWord>> words;
        Dictionary<string, CategoryDto> categories;
        bool audioChanged, clean;
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), projectId));
            folder = project.Folder;
            clip = ProjectStore.ReadClip(folder, clipId) ?? throw NotFound(clipId);
            if (clip.State == ClipState.Rejected) throw Invalid("rejected", $"{clipId} is rejected");
            var item = ProjectStore.ReadSources(folder).Items.FirstOrDefault(i => i.Id == clip.ItemId) ?? throw NotFound(clipId);
            if (item.AudioFile is null || item.DurationMs is not { } duration)
                throw new ClipperException(ErrorCodes.SourceNotFound, $"{item.Id:D} has no audio copy", ClipperException.Arg("id", item.Id.ToString("D")));
            var maxMs = ReadProcessing().ClipMaxSeconds * 1000L;
            if (request.StartMs < 0 || request.EndMs > duration || request.EndMs - request.StartMs < MinFragmentMs)
                throw Invalid("edges", $"{request.StartMs}–{request.EndMs} of {duration}");
            if (request.JoinNext is { } joinId)
            {
                // The saved span and each fragment are checked below against the limit (review 5).
                var (candidate, problem) = NextToJoin(ProjectStore.ReadClips(folder), clip, request.StartMs, maxMs, checkLength: false);
                if (candidate?.Id != joinId || problem is not null) throw Invalid("join", $"{joinId}: {problem ?? "not the next clip"}");
                next = candidate;
                if (request.EndMs < next.StartMs) throw Invalid("join", $"the edges end before {joinId}");
            }
            var cuts = (request.Cuts ?? []).OrderBy(c => c).ToList();
            var bounds = new List<long> { request.StartMs };
            bounds.AddRange(cuts);
            bounds.Add(request.EndMs);
            pieces = [];
            for (var i = 0; i + 1 < bounds.Count; i++)
            {
                if (bounds[i + 1] - bounds[i] < MinFragmentMs) throw Invalid("short", $"fragment {i + 1} is {bounds[i + 1] - bounds[i]} ms");
                if (bounds[i + 1] - bounds[i] > maxMs) throw Invalid("long", $"fragment {i + 1} is {bounds[i + 1] - bounds[i]} ms");
            }
            if (request.Fragments.Count != bounds.Count - 1) throw Invalid("fragments", $"{request.Fragments.Count} choices for {bounds.Count - 1} fragments");
            var voices = ProjectStore.ReadVoiceList(folder).Select(v => v.Id).ToHashSet();
            var (active, _) = ActiveCategories(project);
            categories = active.ToDictionary(c => c.Id);
            for (var i = 0; i < request.Fragments.Count; i++)
            {
                var choice = request.Fragments[i];
                if (choice.VoiceId is not { } voice || !voices.Contains(voice)) throw Invalid("voice", $"fragment {i + 1}");
                if (choice.CategoryId is not { } category || !categories.TryGetValue(category, out var dto) || !Fits(dto.Kind, clip.Kind))
                    throw Invalid("category", $"fragment {i + 1}");
                pieces.Add((bounds[i], bounds[i + 1], choice));
            }
            audioChanged = request.StartMs != clip.StartMs || request.EndMs != clip.EndMs || cuts.Count > 0 || next is not null;
            clean = clip.Cleaned || next?.Cleaned == true;
            // Only a new cut needs the file's words (D231: an approval read them for nothing).
            words = audioChanged ? ProjectStore.ReadPhraseWords(folder, item.Id).ToDictionary(p => p.Key, p => p.Value) : [];
            flac = AudioPath(folder, item.AudioFile);
            sha = item.AudioSha256 ?? item.Id.ToString("N");
            if (audioChanged)
            {
                // The same audio work extraction uses (FFmpeg and the inference process, D103).
                if (!_clipAudio.Ready) throw new ClipperException(ErrorCodes.ModelsNotReady, "the audio work is not ready");
                // Counted inside the lock, like a listened piece: a move or removal waits for this cut (S3 review 3).
                lock (_decodeSync) _decodes++;
            }
        }

        var echo = clip.Kind == ClipKind.Speech && EchoNow();
        var now = _time.GetUtcNow();
        var work = Path.Combine(_extractFolder, "edit-" + Guid.NewGuid().ToString("N"));
        var produced = new List<ClipRecord>();
        try
        {
            if (audioChanged) Directory.CreateDirectory(work);
            foreach (var (start, end, choice) in pieces)
            {
                var id = audioChanged ? ExtractionRules.ClipId(sha, clip.Kind, start, end) : clip.Id;
                var (text, phraseIds) = clip.Kind == ClipKind.Sound ? ("", (IReadOnlyList<string>)[])
                    : audioChanged ? WordsIn(words, start, end) : (clip.Text, clip.PhraseIds);
                // A text that did not change keeps its translation; a join puts both together; any other is made again (D32).
                string? translation = null, translationLanguage = null;
                if (text == clip.Text)
                    (translation, translationLanguage) = (clip.Translation, clip.TranslationLanguage);
                else if (next is not null && pieces.Count == 1 && clip.Translation is not null && next.Translation is not null && clip.TranslationLanguage == next.TranslationLanguage
                         && text == $"{clip.Text} {next.Text}".Trim())
                    (translation, translationLanguage) = ($"{clip.Translation.Trim()} {next.Translation.Trim()}", clip.TranslationLanguage);
                var master = $"{ClipsFolder}/{id}.wav";
                var hash = clip.Sha256;
                if (audioChanged)
                {
                    var wav = Path.Combine(work, $"{id}.wav");
                    await CutMasterAsync(flac, start, end, clean, echo, work, wav, cancellation).ConfigureAwait(false);
                    hash = Sha256Of(wav);
                }
                var category = choice.CategoryId!;
                produced.Add(new ClipRecord(id, clip.ItemId, clip.Kind, start, end, clip.Kind == ClipKind.Sound ? "" : text, translation, translationLanguage,
                    choice.VoiceId, false, category, clip.SoundGroup, ClipState.Published, [], clip.Model, audioChanged ? clean : clip.Cleaned, master, hash,
                    clip.Kind == ClipKind.Sound ? [] : phraseIds, clip.CreatedUtc, Reviewed: true,
                    CategoryHash: category == clip.CategoryId ? clip.CategoryHash : null,
                    // D241: the model's reasons explain its category; another category chosen by hand leaves them behind.
                    ModelReason: category == clip.CategoryId ? clip.ModelReason : null, CheckReason: category == clip.CategoryId ? clip.CheckReason : null));
            }
        }
        finally
        {
            if (audioChanged)
                lock (_decodeSync)
                {
                    _decodes--;
                    Monitor.PulseAll(_decodeSync);
                }
        }
        try
        {
            var before = next is null ? new List<ClipRecord> { clip } : [clip, next];
            Store(projectId, ClipEditKinds.Save, before, produced, audioChanged ? work : null);
        }
        finally
        {
            try { if (Directory.Exists(work)) Directory.Delete(work, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        SafeLog(DiagnosticLevels.Info, EventCodes.ClipEdited, new Dictionary<string, string>
        {
            ["id"] = clipId, ["fragments"] = produced.Count.ToString(CultureInfo.InvariantCulture), ["audio"] = audioChanged ? "true" : "false",
        });
        RaiseClips(projectId, ClipSelection.Of([clip.Id, .. next is null ? [] : new[] { next.Id }, .. produced.Select(p => p.Id)]));
        TranslateSoonIfLoaded(produced);
        return Change(projectId, next is null ? [clip.Id] : [clip.Id, next.Id], produced.Select(p => p.Id).ToList());
    }

    /// <summary>The words of a file whose middle falls inside a span, as one text, and the phrases they belong to.</summary>
    static (string Text, IReadOnlyList<string> PhraseIds) WordsIn(IReadOnlyDictionary<string, IReadOnlyList<PhraseWord>> words, long start, long end)
    {
        var inside = words.SelectMany(p => p.Value.Select(w => (Phrase: p.Key, Word: w)))
            .Where(x => (x.Word.StartMs + x.Word.EndMs) / 2 >= start && (x.Word.StartMs + x.Word.EndMs) / 2 <= end)
            .OrderBy(x => x.Word.StartMs).ToList();
        return (string.Concat(inside.Select(x => x.Word.Text)).Trim(), inside.Select(x => x.Phrase).Distinct().ToList());
    }

    /// <summary>A stretch of the copy cleaned as a save cleans a clip, by the same steps, as 48 kHz mono 16-bit samples: what the
    /// Library's editor plays for a cleaned clip's context or draft (2026-12-22: it played the copy as it is, so a cleaned clip
    /// did not sound as it would be saved).</summary>
    async Task<byte[]> CleanedPieceAsync(string flac, long startMs, long lengthMs, bool clean, bool echo, CancellationToken cancellation)
    {
        var work = Path.Combine(_extractFolder, "listen-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        try
        {
            var output = Path.Combine(work, "piece.wav");
            await CutMasterAsync(flac, startMs, startMs + lengthMs, clean, echo, work, output, cancellation).ConfigureAwait(false);
            using var stream = File.OpenRead(output);
            var (start, length) = WavData(stream);
            var bytes = new byte[length - length % 2];
            stream.Position = start;
            stream.ReadExactly(bytes);
            return bytes;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or EndOfStreamException)
        {
            throw new ClipperException(ErrorCodes.SourceAudioFailed, $"cleaning {flac} at {startMs} ms: {ex.Message}", null, ex);
        }
        finally
        {
            try { if (Directory.Exists(work)) Directory.Delete(work, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>The Library's editor shows a cleaned clip: the cleaning model is loaded while I look at it, so a save, or a cleaned
    /// listen, does not wait for the inference process and the model to start (2.5 s, 11 s after the PC started; measured
    /// 2026-12-22; the save itself then takes about 0.3 s). Not while the queue or a preparation keeps the process busy, nor without
    /// the audio work; a failure is left for the save to report. Each call puts off the process's release (§12) while clips are reviewed.</summary>
    public async Task ReadyCleaningAsync(CancellationToken cancellation)
    {
        if (!_clipAudio.Ready) return;
        lock (_extractSync) if (_extracting) return;
        lock (_prepareSync) if (_preparing) return;
        try
        {
            await _clipAudio.ReadyCleaningAsync(cancellation).ConfigureAwait(false);
        }
        catch (ClipperException) { }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
    }

    /// <summary>A stretch of the audio copy as samples to work on; without the room's echo, the model hears the scene around it (D318).</summary>
    async Task CutPieceAsync(string flac, long startMs, long lengthMs, bool echo, string output, CancellationToken cancellation)
    {
        if (!echo)
        {
            await _clipAudio.CutRawAsync(flac, startMs, lengthMs, output, cancellation).ConfigureAwait(false);
            return;
        }
        await CutSceneAsync(flac, startMs, lengthMs, output, cancellation).ConfigureAwait(false);
        await TakeEchoAsync(startMs, lengthMs, output, cancellation).ConfigureAwait(false);
    }

    static string SceneOf(string piece) => Path.ChangeExtension(piece, ".scene.wav");

    /// <summary>The stretch a piece is in with the scene around it, for <see cref="TakeEchoAsync"/>, which no longer needs the audio copy.</summary>
    Task CutSceneAsync(string flac, long startMs, long lengthMs, string piece, CancellationToken cancellation)
    {
        var lead = Math.Min(ExtractionRules.EchoContextMs, startMs);
        return _clipAudio.CutRawAsync(flac, startMs - lead, lead + lengthMs + ExtractionRules.EchoContextMs, SceneOf(piece), cancellation);
    }

    async Task TakeEchoAsync(long startMs, long lengthMs, string piece, CancellationToken cancellation)
    {
        await _clipAudio.RemoveEchoAsync(SceneOf(piece), Math.Min(ExtractionRules.EchoContextMs, startMs), lengthMs, piece, cancellation).ConfigureAwait(false);
        TryDelete(SceneOf(piece));
    }

    /// <summary>A master cut from the project's audio copy. One that is cleaned is cut with context, loses the room's echo (D318) and then the
    /// noise (D103), and is trimmed: extraction, a save and what the editor plays go through here.</summary>
    async Task CutMasterAsync(string flac, long start, long end, bool clean, bool echo, string work, string output, CancellationToken cancellation)
    {
        if (!clean && !echo)
        {
            await _clipAudio.CutAsync(flac, start, end - start, output, ExtractionRules.FadeMs, cancellation).ConfigureAwait(false);
            return;
        }
        var around = clean ? ExtractionRules.CleanContextMs : 0;
        var lead = Math.Min(around, start);
        var raw = Path.Combine(work, Path.GetFileNameWithoutExtension(output) + ".raw.wav");
        await CutPieceAsync(flac, start - lead, end - start + lead + around, echo, raw, cancellation).ConfigureAwait(false);
        var cleaned = raw;
        if (clean)
        {
            cleaned = Path.Combine(work, Path.GetFileNameWithoutExtension(output) + ".clean.wav");
            await _clipAudio.DenoiseAsync(raw, cleaned, cancellation).ConfigureAwait(false);
        }
        await _clipAudio.TrimAsync(cleaned, lead, end - start, output, ExtractionRules.FadeMs, cancellation).ConfigureAwait(false);
        // Every clip of a file passes through here: its steps do not wait for the last one.
        TryDelete(raw);
        if (clean) TryDelete(cleaned);
    }

    /// <summary>Stores a decision with its masters: the new masters go into «clips», the replaced ones are kept in
    /// «clips\history\&lt;edit&gt;» inside the transaction, and removed from «clips» once it is stored.</summary>
    void Store(Guid projectId, string kind, IReadOnlyList<ClipRecord> before, IReadOnlyList<ClipRecord> after, string? work)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var clips = Path.Combine(folder, ClipsFolder);
            var reused = after.Select(a => a.Id).ToHashSet();
            var replacedFiles = before.Where(b => !reused.Contains(b.Id)).ToList();
            try
            {
                ApplyEditWithMasters();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // S9: a master that cannot be copied (a full disk, a locked file) stores nothing and is a storage error, not
                // an unexpected one; what it left in «clips» goes at the project's next open (§15).
                throw new ClipperException(IsDiskFull(ex) ? ErrorCodes.ClipDiskFull : ErrorCodes.StorageFailed, ex.Message,
                    ClipperException.Arg("drive", Folders.VolumeLabel(folder)), ex);
            }
            if (work is null) return;
            foreach (var old in replacedFiles) TryDelete(MasterPath(folder, old));
            return;

            void ApplyEditWithMasters() => ProjectStore.ApplyEdit(folder, before[0].ItemId, kind, before, after, _time.GetUtcNow(), editId =>
            {
                if (work is null) return;
                Directory.CreateDirectory(clips);
                // Every replaced master is kept first, a reused id's too, before the new masters are written (review 13).
                var history = Path.Combine(clips, HistoryFolder, editId.ToString(CultureInfo.InvariantCulture));
                Directory.CreateDirectory(history);
                foreach (var old in before)
                {
                    var path = MasterPath(folder, old);
                    if (File.Exists(path)) File.Copy(path, Path.Combine(history, Path.GetFileName(path)), overwrite: true);
                }
                foreach (var product in after)
                    File.Copy(Path.Combine(work, $"{product.Id}.wav"), Path.Combine(clips, $"{product.Id}.wav"), overwrite: true);
            });
        }
    }

    /// <summary>Removes the history folders of dropped edits.</summary>
    static void DeleteHistory(string folder, IEnumerable<long> edits)
    {
        var history = Path.Combine(folder, ClipsFolder, HistoryFolder);
        foreach (var edit in edits)
        {
            var path = Path.Combine(history, edit.ToString(CultureInfo.InvariantCulture));
            try { if (Directory.Exists(path)) Directory.Delete(path, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>Retention (review 10): history folders whose edit no longer exists (a removed source's edits went with
    /// its rows) are deleted. Called inside the Engine's lock with the masters sweep.</summary>
    static int SweepHistory(string folder)
    {
        var history = Path.Combine(folder, ClipsFolder, HistoryFolder);
        if (!Directory.Exists(history)) return 0;
        var edits = ProjectStore.ReadEdits(folder).Select(e => e.Id).ToHashSet();
        var removed = 0;
        foreach (var path in Directory.EnumerateDirectories(history))
        {
            if (long.TryParse(Path.GetFileName(path), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && edits.Contains(id)) continue;
            try { Directory.Delete(path, recursive: true); removed++; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return removed;
    }

    /// <summary>Review 4: clips whose translation was cleared are translated at once when the language model is already
    /// loaded (the queue's idle translation, §12); otherwise the next time the queue runs, so an edit never loads it.</summary>
    void TranslateSoonIfLoaded(IReadOnlyList<ClipRecord> produced)
    {
        if (produced.All(p => p.Translation is not null || p.Text.Length == 0)) return;
        if (_llm is { HasExited: false }) KickExtraction();
    }

    static string MasterPath(string folder, ClipRecord clip) => Path.Combine(folder, clip.MasterFile.Replace('/', Path.DirectorySeparatorChar));

    static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>«Rechazar» (D108): the clip moves to «Rechazados» with its master and its reasons.</summary>
    public ClipChangeDto RejectClip(Guid projectId, string clipId)
    {
        if (Composition.IsComposedId(clipId)) return SetComposedState(projectId, clipId, ClipState.Rejected);
        ClipRecord clip;
        lock (_sync) clip = ProjectStore.ReadClip(ProjectFolder(projectId), clipId) ?? throw NotFound(clipId);
        if (clip.State == ClipState.Rejected) return Change(projectId, [clipId], [clipId]);
        Store(projectId, ClipEditKinds.Reject, [clip], [clip with { State = ClipState.Rejected, Reviewed = true }], null);
        SafeLog(DiagnosticLevels.Info, EventCodes.ClipRejected, ClipperException.Arg("id", clipId));
        RaiseClips(projectId, ClipSelection.Of([clipId]));
        return Change(projectId, [clipId], [clipId]);
    }

    /// <summary>«Recuperar» (D108): a rejected clip goes back to «Pendientes», no longer reviewed.</summary>
    public ClipChangeDto RecoverClip(Guid projectId, string clipId)
    {
        if (Composition.IsComposedId(clipId)) return SetComposedState(projectId, clipId, ClipState.Pending);
        ClipRecord clip;
        lock (_sync) clip = ProjectStore.ReadClip(ProjectFolder(projectId), clipId) ?? throw NotFound(clipId);
        if (clip.State != ClipState.Rejected) return Change(projectId, [clipId], [clipId]);
        Store(projectId, ClipEditKinds.Recover, [clip], [clip with { State = ClipState.Pending, Reviewed = false }], null);
        SafeLog(DiagnosticLevels.Info, EventCodes.ClipRecovered, ClipperException.Arg("id", clipId));
        RaiseClips(projectId, ClipSelection.Of([clipId]));
        return Change(projectId, [clipId], [clipId]);
    }

    /// <summary>«Deshacer» (D112 point 10): the latest decision that produced the clip is undone; its products go and
    /// the clips it replaced come back with their masters.</summary>
    public ClipChangeDto UndoClip(Guid projectId, string clipId)
    {
        List<string> restored, gone;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var edit = ProjectStore.ReadEdits(folder).LastOrDefault(e => e.After.Contains(clipId))
                ?? throw new ClipperException(ErrorCodes.ClipUndoUnavailable, $"{clipId} has no change to undo", ClipperException.Arg("reason", "none"));
            var clips = Path.Combine(folder, ClipsFolder);
            var history = Path.Combine(clips, HistoryFolder, edit.Id.ToString(CultureInfo.InvariantCulture));
            var removed = ProjectStore.UndoEdit(folder, edit.Id, () =>
            {
                foreach (var old in edit.Before)
                {
                    var kept = Path.Combine(history, Path.GetFileName(old.MasterFile));
                    if (File.Exists(kept)) File.Copy(kept, MasterPath(folder, old), overwrite: true);
                }
            });
            var back = edit.Before.Select(b => b.Id).ToHashSet();
            foreach (var product in removed.Where(p => !back.Contains(p.Id))) TryDelete(MasterPath(folder, product));
            try { if (Directory.Exists(history)) Directory.Delete(history, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            restored = edit.Before.Select(b => b.Id).ToList();
            gone = removed.Select(p => p.Id).ToList();
        }
        SafeLog(DiagnosticLevels.Info, EventCodes.ClipUndone, ClipperException.Arg("id", clipId));
        RaiseClips(projectId, ClipSelection.Of([clipId, .. gone, .. restored]));
        return Change(projectId, gone, restored);
    }

    /// <summary>«Volver a extraer toda la Biblioteca» (D109): the clips the user did not review go (or every clip and
    /// the history), every file's extraction is forgotten and the queue starts again with the active model. The
    /// active language model is loaded first (s8.1): one that cannot load refuses the request with its reason, and
    /// nothing is deleted. D226: with a character, only that character's part of each extracted file is extracted
    /// again (<see cref="ReextractScope"/>), keeping what the user reviewed; nothing is deleted up front. D322: or nothing is extracted, and the
    /// clips there already are, everybody's or one character's, are only cut again.</summary>
    public ClipLibraryDto ReextractLibrary(Guid projectId, LibraryReextractRequest request)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            if (request.VoiceId is { } wanted)
            {
                // «Borrar todo» is for the whole Library only.
                if (!request.KeepReviewed) throw new ClipperException(ErrorCodes.InvalidRequest, "one character keeps what was reviewed");
                if (ProjectStore.ReadVoiceList(folder).All(v => v.Id != wanted))
                    throw new ClipperException(ErrorCodes.VoiceNotFound, wanted.ToString("D"));
            }
        }
        if (request.OnlyCut) return RecutLibrary(projectId, request.VoiceId);
        _llmFailure = null;
        try { _classifier.PrepareAsync(CancellationToken.None).GetAwaiter().GetResult(); }
        catch (OperationCanceledException ex)
        {
            // «Liberar memoria» or closing Clipper during the load: nothing is deleted.
            throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, "the load was cancelled", ClipperException.Arg("reason", "start"), ex);
        }
        var restart = true;
        try
        {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            // As «Extraer»: the project's paused work goes on, or its files would wait for it.
            ClearWorkPause(folder);
            if (request.VoiceId is { } voice)
            {
                restart = ScopeReextraction(projectId, folder, voice);
                var scoped = ReadReextractScopes(folder);
                AskSecondPass(folder, scoped.ContainsKey);
                ProjectStore.WriteSetting(folder, WorkedKey, "0");
            }
            else
            {
                var (removed, dropped) = ProjectStore.ResetLibrary(folder, request.KeepReviewed);
                foreach (var clip in removed) TryDelete(MasterPath(folder, clip));
                DeleteHistory(folder, dropped);
                AskSecondPass(folder, _ => true);
                ProjectStore.WriteSetting(folder, ExtractionKey, ExtractionStarted);
                ProjectStore.WriteSetting(folder, ReclassifyKey, null);
                ProjectStore.WriteSetting(folder, ReextractScopeKey, null);
                // D227: «llevas» and «Tiempo total» count this extraction only.
                ProjectStore.WriteSetting(folder, WorkedKey, "0");
                lock (_extractSync)
                {
                    _extractAttempts.Clear();
                    _extractRetryAfter.Clear();
                    _classifyMemo.Clear();
                    _consoles.Clear();
                    _reclassify = null;
                }
                Log(DiagnosticLevels.Info, EventCodes.LibraryReextracted, new Dictionary<string, string>
                {
                    ["project"] = projectId.ToString("D"), ["kept"] = request.KeepReviewed ? "reviewed" : "none",
                    ["removed"] = removed.Count.ToString(CultureInfo.InvariantCulture),
                });
            }
        }
        }
        catch
        {
            // The model it loaded is the queue's: an idle queue releases it.
            KickExtraction();
            throw;
        }
        // The file being extracted now starts again from the beginning.
        if (restart) CancelExtraction();
        RaiseExtraction(projectId);
        RaiseClips(projectId);
        KickPaused(projectId);
        KickExtraction();
        return GetClips(projectId);
    }

    /// <summary>D226: the files a character's re-extraction still has to go through, with the identity each had then
    /// (a file prepared again since is extracted whole) and the characters asked; kept in the project's settings,
    /// so a restart goes on with it.</summary>
    const string ReextractScopeKey = "reextract_scope";

    /// <summary>D322: <see cref="Recut"/>, when the file's clips are to be cut again, has whose, and nobody in particular for everybody's; that goes
    /// first, and then the characters to extract again, if any.</summary>
    sealed record ReextractScope(string Identity, List<Guid> Voices, List<Guid>? Recut = null);

    static Dictionary<Guid, ReextractScope> ReadReextractScopes(string folder)
    {
        try { return JsonSerializer.Deserialize<Dictionary<Guid, ReextractScope>>(ProjectStore.ReadSetting(folder, ReextractScopeKey) ?? "{}") ?? []; }
        catch (JsonException) { return []; }
    }

    static void WriteReextractScopes(string folder, Dictionary<Guid, ReextractScope> scopes) =>
        ProjectStore.WriteSetting(folder, ReextractScopeKey, scopes.Count == 0 ? null : JsonSerializer.Serialize(scopes));

    /// <summary>D226: every file extracted as it is now (or already waiting for another character's re-extraction)
    /// is queued again for <paramref name="voice"/>'s part; a file not extracted yet is extracted whole anyway.
    /// Returns whether the running file is one of them (it starts again with the character added).</summary>
    bool ScopeReextraction(Guid projectId, string folder, Guid voice)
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
            var extracted = extractions.TryGetValue(item.Id, out var e) && e.Identity == identity && e.Stage == ExtractionStage.Done;
            var waiting = scopes.TryGetValue(item.Id, out var scope) && scope.Identity == identity;
            if (!extracted && !waiting) continue;
            scopes[item.Id] = new ReextractScope(identity, [.. (waiting ? scope!.Voices : []).Append(voice).Distinct()], waiting ? scope!.Recut : null);
            ProjectStore.ClearExtraction(folder, item.Id);
            lock (_extractSync)
            {
                _extractAttempts.Remove(item.Id);
                _extractRetryAfter.Remove(item.Id);
                _consoles.Remove((projectId, item.Id));
            }
            queued.Add(item.Id);
        }
        WriteReextractScopes(folder, scopes);
        ProjectStore.WriteSetting(folder, ExtractionKey, ExtractionStarted);
        Log(DiagnosticLevels.Info, EventCodes.LibraryReextractedVoice, new Dictionary<string, string>
        {
            ["project"] = projectId.ToString("D"), ["voice"] = voice.ToString("D"),
            ["files"] = queued.Count.ToString(CultureInfo.InvariantCulture),
        });
        lock (_extractSync) return _extractProject == projectId && _extractItem is { } running && queued.Contains(running);
    }
}
