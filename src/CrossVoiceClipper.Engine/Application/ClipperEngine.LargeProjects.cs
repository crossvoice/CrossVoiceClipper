using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>M2 «Large projects» (D248, D249): a folder source of at most <see cref="SourceFolderLimit"/> audio and video files and
/// never one of Clipper's own library (176 D, 177 A), one pause for a project's sources and extraction (178 B), and a project closed
/// before it is deleted.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>D249: folders of up to this many audio and video files are added; a whole series of episodes fits, another project's
    /// clips folder does not.</summary>
    public const int SourceFolderLimit = 1000;

    const string WorkPausedKey = "work_paused";

    // ------------------------------------------------------------------ 176 D, 177 A: a folder before it is added

    /// <summary>A folder about to be added, counted outside the Engine's lock: its audio and video files and their bytes, and why it
    /// would be refused.</summary>
    public SourceFolderCheckDto CheckSourceFolder(Guid projectId, string path)
    {
        string? root;
        lock (_sync)
        {
            ProjectFolder(projectId);
            root = ConfiguredRoot();
        }
        var folder = ExistingFolder(path);
        var name = FolderName(folder);
        if (InLibrary(root, folder) is { } library)
            return new SourceFolderCheckDto(folder, name, 0, 0, SourceFolderLimit, ErrorCodes.SourceFolderInLibrary, library.Project);
        var files = ListFolder(folder, root);
        long bytes = 0;
        foreach (var file in files)
            try { bytes += new FileInfo(file).Length; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return new SourceFolderCheckDto(folder, name, files.Count, bytes, SourceFolderLimit,
            files.Count > SourceFolderLimit ? ErrorCodes.SourceFolderTooLarge : null, null);
    }

    /// <summary>The folder a source would watch, refused when it belongs to Clipper's library or holds too many files; its media
    /// files, outside the library, in a stable order.</summary>
    IReadOnlyList<string> CheckedFolderFiles(string folder)
    {
        string? root;
        lock (_sync) root = ConfiguredRoot();
        var name = FolderName(folder);
        if (InLibrary(root, folder) is { } library)
            throw new ClipperException(ErrorCodes.SourceFolderInLibrary, folder, new Dictionary<string, string> { ["name"] = name, ["project"] = library.Project ?? "" });
        var files = ListFolder(folder, root);
        if (files.Count > SourceFolderLimit)
            throw new ClipperException(ErrorCodes.SourceFolderTooLarge, $"{folder}: {files.Count} files", new Dictionary<string, string>
            {
                ["name"] = name, ["count"] = files.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["limit"] = SourceFolderLimit.ToString(System.Globalization.CultureInfo.InvariantCulture),
            });
        return files;
    }

    /// <summary>The library root, when <paramref name="folder"/> holds it, so listing the folder leaves the library out.</summary>
    string? LibrarySkip(string folder)
    {
        string? root;
        lock (_sync) root = ConfiguredRoot();
        try { return root is not null && Inside(root, Path.GetFullPath(folder)) ? Path.GetFullPath(root) : null; }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { return null; }
    }

    static string ExistingFolder(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ClipperException(ErrorCodes.SourcePathInvalid, "no folder given");
        string folder;
        try { folder = Path.GetFullPath(path); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new ClipperException(ErrorCodes.SourcePathInvalid, path, ClipperException.Arg("path", path), ex);
        }
        if (!Directory.Exists(folder)) throw new ClipperException(ErrorCodes.SourcePathInvalid, folder, ClipperException.Arg("path", folder));
        return folder;
    }

    static string FolderName(string folder) => Path.GetFileName(folder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)) is { Length: > 0 } n ? n : folder;

    static IReadOnlyList<string> ListFolder(string folder, string? root)
    {
        // A folder that holds the library (a parent of it) lists everything but the library.
        var skip = root is not null && Inside(root, folder) ? Path.GetFullPath(root) : null;
        try { return MediaFiles.Enumerate(folder, skip); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ClipperException(ErrorCodes.SourcePathInvalid, $"{folder}: {ex.Message}", ClipperException.Arg("path", folder), ex);
        }
    }

    /// <summary>177 A: the folder is Clipper's library root, inside it, or inside any project folder (one of another library too, found
    /// by its database); <see cref="LibraryFolder.Project"/> names the project whose folder it is, null for the library's own folder.</summary>
    static LibraryFolder? InLibrary(string? root, string folder)
    {
        for (var at = folder; !string.IsNullOrEmpty(at); at = Path.GetDirectoryName(at))
        {
            if (ProjectStore.IsProjectFolder(at)) return new LibraryFolder(ProjectNameOf(at));
            if (root is not null && Folders.SamePath(at, root)) return new LibraryFolder(null);
        }
        return null;
    }

    sealed record LibraryFolder(string? Project);

    static string ProjectNameOf(string projectFolder)
    {
        try { return ProjectStore.Read(projectFolder)?.Name ?? Path.GetFileName(projectFolder); }
        catch (Exception ex) when (ex is ClipperException or IOException or UnauthorizedAccessException) { return Path.GetFileName(projectFolder); }
    }

    // ------------------------------------------------------------------ 178 B: one pause for the sources and the extraction

    /// <summary>Whether «Pausar» in the banner holds the project's work: no file is copied, its language detected, prepared, given its
    /// style or extracted until «Reanudar».</summary>
    static bool WorkPaused(string projectFolder) => ProjectStore.ReadSetting(projectFolder, WorkPausedKey) == "1";

    /// <summary>The file whose preparation «Pausar» stopped, shown «En pausa» rather than «En cola» while the work is paused.</summary>
    (Guid Project, Guid Item)? _pausedPreparation;

    /// <summary>178 B «Pausar»: the sources' work stops where it is (a file half copied starts that copy again, a half prepared one its
    /// preparation), and a running extraction pauses as its own «Pausar» does.</summary>
    public ExtractionDto PauseWork(Guid projectId)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            ProjectStore.WriteSetting(folder, WorkPausedKey, "1");
            if (ReadRun(folder) == ExtractionRun.Running) ProjectStore.WriteSetting(folder, ExtractionKey, ExtractionPausedValue);
            PausedByHand(projectId);
            Log(DiagnosticLevels.Info, EventCodes.ProjectWorkPaused, ClipperException.Arg("project", projectId.ToString("D")));
        }
        bool open;
        lock (_acquisitionSync) open = _openProject == projectId;
        if (open)
        {
            lock (_prepareSync)
                if (_prepareItem is { } item) _pausedPreparation = (projectId, item);
            CancelJobOf(null, null, null);
            CancelPreparationOf(null);
            CancelStyle(wait: false);
        }
        StopExtractionJob(projectId);
        RaiseExtraction(projectId);
        RaiseSources(projectId);
        // An idle queue that kept the language model releases it now.
        KickExtraction();
        lock (_sync) return GetExtraction(projectId);
    }

    /// <summary>178 B «Reanudar»: the sources' work goes on, and an extraction paused goes on with it.</summary>
    public ExtractionDto ResumeWork(Guid projectId) => ResumeWork(projectId, extraction: true);

    /// <summary>M8: without <paramref name="extraction"/>, only the sources' work: an extraction paused on its own stays so.</summary>
    ExtractionDto ResumeWork(Guid projectId, bool extraction)
    {
        // «Reanudar» tries the language model again after it did not load (s8.1), as the extraction's own does.
        _llmFailure = null;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            ProjectStore.WriteSetting(folder, WorkPausedKey, null);
            if (extraction && ReadRun(folder) == ExtractionRun.Paused) ProjectStore.WriteSetting(folder, ExtractionKey, ExtractionStarted);
            Log(DiagnosticLevels.Info, EventCodes.ProjectWorkResumed, ClipperException.Arg("project", projectId.ToString("D")));
        }
        _pausedPreparation = null;
        RaiseSources(projectId);
        KickAcquisition();
        KickPreparation();
        KickStyle();
        // The GPU does one thing at a time (D238): during a Compositor request the extraction stays paused until it ends.
        if (HeldByComposer(projectId) || HeldByDraft(projectId)) return PauseExtraction(projectId);
        RaiseExtraction(projectId);
        KickExtraction();
        lock (_sync) return GetExtraction(projectId);
    }

    /// <summary>«Extraer» starts the project's work again when it was paused.</summary>
    void ClearWorkPause(string folder)
    {
        if (!WorkPaused(folder)) return;
        ProjectStore.WriteSetting(folder, WorkPausedKey, null);
        _pausedPreparation = null;
    }

    /// <summary>What a pause had stopped, or a file asked for its second pass (D312), goes on.</summary>
    void KickPaused(Guid projectId)
    {
        RaiseSources(projectId);
        KickAcquisition();
        KickPreparation();
        KickStyle();
    }

    /// <summary>A file shown «En pausa» (178 B): the work is paused and the file still had to be copied or have its language detected,
    /// or its preparation was the one «Pausar» stopped.</summary>
    bool PausedItem(Guid projectId, SourceItemRecord item, bool paused) =>
        paused && !item.Excluded && (item.State is SourceItemState.Waiting or SourceItemState.Downloading or SourceItemState.Copying
            or SourceItemState.DetectingLanguage || _pausedPreparation is { } stopped && stopped.Project == projectId && stopped.Item == item.Id);

    // ------------------------------------------------------------------ the Library read since a revision

    /// <summary>The last «clips.changed» of every project, with what each touched; a read «since» one of them answers what changed after
    /// it. Older ones are forgotten, and a client that shows one of those reads the whole Library.</summary>
    readonly List<(long Revision, Guid Project, ClipSelection? Scope)> _clipJournal = [];
    const int ClipJournalSize = 512;

    /// <summary>Counts a «clips.changed» and remembers what it touched (null: it cannot say).</summary>
    long Journal(Guid projectId, ClipSelection? scope)
    {
        lock (_clipJournal)
        {
            var revision = Interlocked.Increment(ref _clipsRevision);
            _clipJournal.Add((revision, projectId, scope));
            if (_clipJournal.Count > ClipJournalSize) _clipJournal.RemoveRange(0, _clipJournal.Count - ClipJournalSize);
            return revision;
        }
    }

    /// <summary>What changed in a project after <paramref name="since"/>, and the revision that includes it; a null scope when the
    /// journal no longer reaches that far back or a change after it cannot say what it touched.</summary>
    (ClipSelection? Scope, long Revision) ChangesSince(Guid projectId, long since)
    {
        lock (_clipJournal)
        {
            var now = Interlocked.Read(ref _clipsRevision);
            if (since > now) return (null, now);
            if (since == now) return (ClipSelection.None(), now);
            // Every revision after «since» must still be in the journal.
            if (_clipJournal.Count == 0 || _clipJournal[0].Revision > since + 1) return (null, now);
            var scope = ClipSelection.None();
            foreach (var (revision, project, touched) in _clipJournal)
            {
                if (revision <= since || project != projectId) continue;
                if (touched is null) return (null, now);
                scope.Add(touched);
            }
            return (scope, now);
        }
    }

    /// <summary>M2: the Library after a change, for a client that shows revision <paramref name="since"/>: what changed after it, with
    /// the whole Library's counters and choices (<see cref="ClipLibraryDto.Partial"/>); the whole Library when that cannot be told.</summary>
    public ClipLibraryDto GetClipsSince(Guid projectId, long since)
    {
        var (scope, revision) = ChangesSince(projectId, since);
        if (scope is null) return GetClips(projectId);
        return GetClips(projectId, scope, revision) with
        {
            Partial = true, ChangedItems = [.. scope.Items], ChangedClips = [.. scope.Clips], ChangedComposed = scope.Composed,
        };
    }

    // ------------------------------------------------------------------ deleting the open project

    /// <summary>A project deleted while it is open is closed first (D248): its copying, preparation, style and extraction stop, and
    /// the delete waits a moment for them to let go of its files.</summary>
    void CloseBeforeDelete(Guid projectId)
    {
        bool open;
        lock (_acquisitionSync) open = _openProject == projectId;
        if (open) SetOpenProject(null);
        CancelStyle(wait: true);
        var until = Environment.TickCount64 + 15_000;
        while (Environment.TickCount64 < until && WorkingOn(projectId)) Thread.Sleep(50);
    }

    bool WorkingOn(Guid projectId)
    {
        bool acquiring, preparing, extracting;
        lock (_acquisitionSync) acquiring = _currentJob is not null;
        lock (_prepareSync) preparing = _prepareJob is not null;
        lock (_extractSync) extracting = _extractProject == projectId && _extractJob is not null;
        return acquiring || preparing || extracting;
    }
}

/// <summary>M2: which clips a Library change touched: some clips by id, every clip of some files, or every composed clip.</summary>
sealed class ClipSelection
{
    public HashSet<string> Clips { get; } = new(StringComparer.Ordinal);
    public HashSet<Guid> Items { get; } = [];
    public bool Composed { get; set; }

    public static ClipSelection Of(IEnumerable<string> clips)
    {
        var selection = new ClipSelection();
        selection.Clips.UnionWith(clips);
        return selection;
    }

    public static ClipSelection OfItem(Guid item)
    {
        var selection = new ClipSelection();
        selection.Items.Add(item);
        return selection;
    }

    public static ClipSelection AllComposed() => new() { Composed = true };

    /// <summary>A change of counters only (reclassification's progress).</summary>
    public static ClipSelection None() => new();

    public bool Includes(string id, Guid item, bool composed) => Clips.Contains(id) || (composed ? Composed : Items.Contains(item));

    public void Add(ClipSelection other)
    {
        Clips.UnionWith(other.Clips);
        Items.UnionWith(other.Items);
        Composed |= other.Composed;
    }
}
