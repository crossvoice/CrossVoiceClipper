using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>D235 (170 C): the files of a watched folder that left it. The project keeps its own copy of every file, so a file moved out
/// of the folder stays usable; a scan that listed the folder marks it «Ya no está en la carpeta», and nothing is ever deleted on its own.
/// Several files at once can be kept without a notice, excluded from the project (reversible) or removed from it with what they hold.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>A scan that listed a watched folder: its files no longer at their place are marked gone, and the ones back lose the
    /// mark. Only a listing marks anything: an unreachable folder or drive never gets here, and an empty listing marks nothing (a
    /// drive coming back can list nothing for a moment, and a folder emptied on purpose is the rare case).</summary>
    void MarkGone(Guid projectId, Guid sourceId, string origin, IReadOnlyList<string> files)
    {
        if (files.Count == 0) return;
        var present = files.Select(f => Path.GetRelativePath(origin, f)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var gone = new List<Guid>();
        var back = new List<Guid>();
        string name;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            if (data.Sources.FirstOrDefault(s => s.Id == sourceId) is not { Kind: SourceKind.Folder } source
                || !string.Equals(source.Origin, origin, StringComparison.OrdinalIgnoreCase)) return;
            name = source.Name;
            foreach (var item in Shown(data, sourceId))
            {
                if (item.RelativePath is null) continue;
                var missing = !present.Contains(item.RelativePath);
                if (missing && !item.Gone) gone.Add(item.Id);
                else if (!missing && item.Gone) back.Add(item.Id);
            }
            if (gone.Count == 0 && back.Count == 0) return;
            ProjectStore.SetGone(folder, gone, back, _time.GetUtcNow());
        }
        if (gone.Count > 0)
            SafeLog(DiagnosticLevels.Info, EventCodes.SourceItemsGone, new Dictionary<string, string>
            {
                ["source"] = name, ["count"] = gone.Count.ToString(CultureInfo.InvariantCulture),
            });
        RaiseSources(projectId);
    }

    /// <summary>The files of a folder source that a request names; every one must be listed in the source. D271: <paramref name="anyKind"/> takes the file of a
    /// file or link source too, for «Excluir del proyecto».</summary>
    static (SourceRecord Source, List<SourceItemRecord> Items) FolderItems(ProjectSources data, Guid sourceId, IReadOnlyList<Guid>? ids, bool anyKind = false)
    {
        var source = data.Sources.FirstOrDefault(s => s.Id == sourceId) ?? throw new ClipperException(ErrorCodes.SourceNotFound, sourceId.ToString("D"));
        if (source.Kind != SourceKind.Folder && !anyKind) throw new ClipperException(ErrorCodes.InvalidRequest, $"{source.Name} is not a folder");
        if (ids is null || ids.Count == 0) throw new ClipperException(ErrorCodes.InvalidRequest, "no file given");
        var shown = Shown(data, sourceId).ToDictionary(i => i.Id);
        var items = new List<SourceItemRecord>();
        foreach (var id in ids.Distinct())
            items.Add(shown.GetValueOrDefault(id) ?? throw new ClipperException(ErrorCodes.SourceNotFound, id.ToString("D")));
        return (source, items);
    }

    static Dictionary<string, string> ItemsArgs(SourceRecord source, int count) => new()
    {
        ["name"] = source.Name, ["count"] = count.ToString(CultureInfo.InvariantCulture),
    };

    /// <summary>«Mantener y no avisar más»: the files gone from the folder stay as they are and stop counting as a notice. Files still
    /// in the folder have nothing to keep.</summary>
    public ProjectSourcesDto KeepGoneItems(Guid projectId, Guid sourceId, SourceItemsRequest request)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            var (source, items) = FolderItems(data, sourceId, request.ItemIds);
            var gone = items.Where(i => i.Gone && !i.GoneKept).Select(i => i.Id).ToList();
            if (gone.Count > 0)
            {
                ProjectStore.SetItemsFlag(folder, gone, SourceItemFlags.GoneKept, true, _time.GetUtcNow());
                Log(DiagnosticLevels.Info, EventCodes.SourceItemsKept, ItemsArgs(source, gone.Count));
                RaiseSources(projectId);
            }
            return SourcesDto(projectId, folder, ProjectStore.ReadSources(folder));
        }
    }

    /// <summary>«Excluir del proyecto» or «Incluir de nuevo». An excluded file is not acquired, prepared, extracted or recognized, its
    /// phrases are no piece of a composed line, and it is not copied again when it comes back to the folder (its row stays, so the
    /// folder's scan knows it); its audio copy, phrases, clips and composed lines stay. Its running work stops first. D271: a file or a link
    /// added on its own can be excluded too, so Clipper's choice of a repeated file to leave out can always be carried out.</summary>
    public ProjectSourcesDto SetItemsExcluded(Guid projectId, Guid sourceId, SourceItemsExcludeRequest request)
    {
        var ids = (request.ItemIds ?? []).ToHashSet();
        if (request.Excluded) StopWorkOf(projectId, ids);
        ProjectSourcesDto dto;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            var (source, items) = FolderItems(data, sourceId, request.ItemIds, anyKind: true);
            var changed = items.Where(i => i.Excluded != request.Excluded).Select(i => i.Id).ToList();
            if (changed.Count > 0)
            {
                ProjectStore.SetItemsFlag(folder, changed, SourceItemFlags.Excluded, request.Excluded, _time.GetUtcNow());
                lock (_acquisitionSync) foreach (var id in changed) { _progress.Remove(id); _retryAfter.Remove(id); }
                Log(DiagnosticLevels.Info, request.Excluded ? EventCodes.SourceItemsExcluded : EventCodes.SourceItemsIncluded, ItemsArgs(source, changed.Count));
                InvalidateRecognition();
                RaiseSources(projectId);
                RaiseVoices(projectId);
                RaiseExtraction(projectId);
            }
            dto = SourcesDto(projectId, folder, ProjectStore.ReadSources(folder));
        }
        if (!request.Excluded)
        {
            KickAcquisition();
            KickPreparation();
        }
        KickExtraction();
        return dto;
    }

    /// <summary>What removing some files, or a source of any kind (D299), would take with them, for the questions that remove them: one query.</summary>
    public SourceItemsImpactDto GetItemsImpact(Guid projectId, Guid sourceId, SourceItemsRequest request)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var (_, items) = FolderItems(ProjectStore.ReadSources(folder), sourceId, request.ItemIds, anyKind: true);
            var impact = ProjectStore.ReadItemsImpact(folder, items.Select(i => i.Id).ToList());
            return new SourceItemsImpactDto(items.Count, impact.Phrases, impact.Clips, impact.Published, impact.Composed, impact.Samples);
        }
    }

    /// <summary>«Quitarlos del proyecto»: the files go with everything they hold, as a source's removal (D80 point 8) does for a whole
    /// source: their copies are moved aside first (one in use refuses the removal, and the ones moved go back), then in one transaction
    /// the composed lines that use a piece of theirs and their rows, which take their preparation, phrases, references, answers,
    /// extraction and clips (published ones too) with them. The other files' references and clips are not touched. The copies go to the
    /// Recycle Bin after the Engine's lock is released (D231: nothing holds it for seconds); the originals are never touched.</summary>
    public ProjectSourcesDto RemoveItems(Guid projectId, Guid sourceId, SourceItemsRequest request)
    {
        var ids = (request.ItemIds ?? []).ToHashSet();
        StopWorkOf(projectId, ids);
        string? aside;
        ProjectSourcesDto dto;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            var (source, items) = FolderItems(data, sourceId, request.ItemIds);
            WaitForDecodes();
            aside = MoveAudioAside(folder, items.Where(i => i.AudioFile is not null).ToList(), source.Name);
            int composed;
            try
            {
                // D299: the folder's scan does not take back a file removed while it is still there.
                var stay = items.Where(i => !i.Gone && i.RelativePath is not null).Select(i => i.RelativePath!).ToList();
                composed = ProjectStore.DeleteItems(folder, items.Select(i => i.Id).ToList(),
                    stay.Count > 0 ? (RemovedFilesKey(sourceId), JsonSerializer.Serialize(RemovedFiles(folder, sourceId).Union(stay, StringComparer.OrdinalIgnoreCase))) : null);
            }
            catch (ClipperException)
            {
                if (aside is not null)
                    try { ReturnReferencedCopies(folder, aside); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ClipperException)
                    {
                        SafeLog(DiagnosticLevels.Error, EventCodes.ProjectLeftover, ClipperException.Arg("path", aside), ex.Message);
                    }
                throw;
            }
            // Files hidden as duplicates of a removed file's audio are now the only copy: they go on.
            var removed = items.Select(i => i.Id.ToString("D")).ToHashSet();
            foreach (var orphan in data.Items.Where(i => i.State == SourceItemState.Duplicate && !ids.Contains(i.Id)
                         && i.ErrorArgs?.GetValueOrDefault("twin") is { } twin && removed.Contains(twin)))
                ProjectStore.UpdateItem(folder, orphan with { State = SourceItemState.Waiting, ErrorCode = null, ErrorArgs = null, OriginalSha256 = null, OriginalSize = null });
            lock (_acquisitionSync) foreach (var item in items) { _progress.Remove(item.Id); _retryAfter.Remove(item.Id); }
            var args = ItemsArgs(source, items.Count);
            args["composed"] = composed.ToString(CultureInfo.InvariantCulture);
            Log(DiagnosticLevels.Info, EventCodes.SourceItemsRemoved, args);
            // Their clips and composed lines went with their rows, so their masters go.
            SweepMasters(folder);
            InvalidateRecognition();
            RaiseSources(projectId);
            RaiseVoices(projectId);
            RaiseClips(projectId);
            RaiseExtraction(projectId);
            dto = SourcesDto(projectId, folder, ProjectStore.ReadSources(folder));
        }
        if (aside is not null) RecycleAside(aside);
        KickAcquisition();
        KickExtraction();
        return dto;
    }

    const string RemovedFilesPrefix = "removed_files:";
    static string RemovedFilesKey(Guid sourceId) => RemovedFilesPrefix + sourceId.ToString("D");

    /// <summary>D299: a folder's files removed from the project that were still in it, by their place in it.</summary>
    static HashSet<string> RemovedFiles(string folder, Guid sourceId)
    {
        try { return new HashSet<string>(JsonSerializer.Deserialize<List<string>>(ProjectStore.ReadSetting(folder, RemovedFilesKey(sourceId)) ?? "[]") ?? [], StringComparer.OrdinalIgnoreCase); }
        catch (JsonException) { return []; }
    }

    /// <summary>The removed files a scan still finds in the folder. One that left it is forgotten: back in it, it is new, as any other. A listing with
    /// nothing in it forgets none (D235: a drive coming back can list nothing for a moment).</summary>
    static HashSet<string> RemovedStillThere(string folder, Guid sourceId, string origin, IReadOnlyList<string> files)
    {
        var removed = RemovedFiles(folder, sourceId);
        if (removed.Count == 0 || files.Count == 0) return removed;
        var still = files.Select(f => Path.GetRelativePath(origin, f)).Where(removed.Contains).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (still.Count < removed.Count) ProjectStore.WriteSetting(folder, RemovedFilesKey(sourceId), still.Count == 0 ? null : JsonSerializer.Serialize(still));
        return still;
    }

    /// <summary>Stops the acquisition, preparation or extraction running on one of these files of the project.</summary>
    void StopWorkOf(Guid projectId, IReadOnlySet<Guid> ids)
    {
        foreach (var id in ids) CancelJobOf(projectId, null, id);
        CancellationTokenSource? prepare = null;
        lock (_prepareSync)
            if (_prepareJob is not null && _prepareProject == projectId && _prepareItem is { } preparing && ids.Contains(preparing)) prepare = _prepareJob;
        try { prepare?.Cancel(); }
        catch (ObjectDisposedException) { }
        bool extracting;
        lock (_extractSync) extracting = _extractProject == projectId && _extractItem is { } item && ids.Contains(item);
        if (extracting) CancelExtraction();
    }
}
