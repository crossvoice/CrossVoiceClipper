using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

// M5 (D253, 185 A and 186 A): a project duplicated with the parts chosen. The copy is made aside in the library, in a «.copying-» folder
// that is never listed, and takes its name in one step at the end, so a copy cut short leaves no half project.
public sealed partial class ClipperEngine
{
    const string CopyingMarker = ".copying-";
    const string PeaksExtension = ".peaks";
    const string WordKindsPrefix = "word_kinds:";

    /// <summary>The stages of a copy, as its progress names them.</summary>
    const string CopyStageAudio = "audio";
    const string CopyStageClips = "clips";
    const string CopyStageData = "data";

    readonly object _duplicateSync = new();
    (Guid Project, CancellationTokenSource Cancel)? _duplicating;
    /// <summary>The folder of the copy being made, which the library's cleaning leaves alone.</summary>
    volatile string? _duplicateStaging;
    long _lastDuplicateProgress;

    /// <summary>For the tests: copies the audio whole, as on a drive that cannot share files.</summary>
    internal bool NeverShareAudio { get; set; }
    /// <summary>For the tests: called before each file is copied, outside the Engine's lock.</summary>
    internal Action<string>? BeforeDuplicateFile { get; set; }
    /// <summary>For the tests: called once the database is copied but for its end, outside the Engine's lock.</summary>
    internal Action? BeforeDuplicateEnd { get; set; }

    /// <summary>«Duplicar…» (185 A): what each part of the project holds and how much disk its copy would take.</summary>
    public ProjectDuplicateInfoDto GetDuplicateInfo(Guid id)
    {
        string root, folder;
        ProjectSources sources;
        ProjectVoicesData voices;
        ProjectDto project;
        lock (_sync)
        {
            root = RequireRoot();
            var found = Readable(Find(root, id));
            folder = found.Folder;
            sources = ProjectStore.ReadSources(folder);
            voices = ProjectStore.ReadVoices(folder, withVectors: false, withPhrases: false);
            project = ToDto(found);
        }
        var files = sources.Sources.SelectMany(s => Visible(sources, s.Id)).ToList();
        long audio = 0, data = 0, clips = 0;
        foreach (var file in CopyFiles(folder, new DuplicateParts(true, true, true, true)))
        {
            if (file.Stage == CopyStageClips) clips += file.Bytes;
            else if (file.Share) audio += file.Bytes;
            else data += file.Bytes;
        }
        var (free, _) = Space(root);
        return new ProjectDuplicateInfoDto(id, project.Name, sources.Sources.Count, sources.Sources.Count(s => s.Kind == SourceKind.Folder), files.Count,
            files.Sum(f => f.DurationMs ?? 0), project.Template, voices.Voices.Count, voices.Labels.Count(l => l.Kind == PhraseLabelKind.Voice),
            project.ClipCount, clips, data + FileLength(ProjectStore.DatabasePath(folder)), audio, SharesAudio(root), DriveName(root), free);
    }

    /// <summary>Duplicates a project (D253) and returns the copy. The original goes on as it was, working included: the copy has what was
    /// done at one moment near the end, and does the rest itself once it is opened. One copy at a time; its progress arrives as events.</summary>
    public ProjectDto DuplicateProject(Guid id, ProjectDuplicateRequest request)
    {
        var parts = new DuplicateParts(request.Sources, request.Settings, request.Voices, request.Clips);
        if (!parts.Sources && !parts.Settings || parts.Voices && !parts.Sources || parts.Clips && !(parts.Sources && parts.Settings && parts.Voices))
            throw new ClipperException(ErrorCodes.InvalidRequest, $"parts that need others: {parts}");
        using var cancel = new CancellationTokenSource();
        lock (_duplicateSync)
        {
            if (_duplicating is not null) throw new ClipperException(ErrorCodes.ProjectCopyRunning);
            _duplicating = (id, cancel);
        }
        var staging = "";
        var name = "";
        CopyProgress? progress = null;
        try
        {
            string root, folder, from;
            ProjectRecord record;
            // What an earlier copy could not take away goes first: it may be what fills the disk.
            lock (_sync) root = RequireRoot();
            foreach (var left in CopiesLeft(root)) Folders.TryDelete(left);
            lock (_sync)
            {
                root = RequireRoot();
                name = ProjectName.Validate(request.Name);
                var scanned = Scan(root);
                var original = Readable(Find(scanned, id));
                (folder, from) = (original.Folder, original.Record!.Name);
                CheckCopyTarget(root, scanned, name);
                var chosen = parts.Settings || request.TemplateId is null ? null : UsableTemplate(request.TemplateId);
                record = new ProjectRecord(Guid.NewGuid(), name, _time.GetUtcNow(), null, parts.Settings ? original.Record!.Template
                    : chosen is null ? null : new ProjectTemplateLink(chosen.Id, chosen.Name, new Dictionary<string, bool>()));
                _duplicateStaging = staging = Path.Combine(root, ProjectName.ToFolderName(name)) + CopyingMarker + Guid.NewGuid().ToString("N")[..8];
            }
            _copyProgress = progress = new CopyProgress(id, SharesAudio(root));
            var files = CopyFiles(folder, parts);
            progress.Database = parts.Sources ? FileLength(ProjectStore.DatabasePath(folder)) : 0;
            progress.Plan(files);
            var (free, _) = Space(root);
            if (free < progress.TotalBytes) throw NoSpace(root, progress.TotalBytes);
            Directory.CreateDirectory(staging);
            DatabaseCopy? database = null;
            while (true)
            {
                foreach (var stage in files.GroupBy(f => f.Stage)) CopyStage(folder, staging, stage.Key, [.. stage], progress, cancel.Token);
                cancel.Token.ThrowIfCancellationRequested();
                lock (_sync)
                {
                    // A project that was deleted, or a library that moved, ends the copy here.
                    CheckSameLibrary(root, name);
                    var now = Readable(Find(root, id)).Folder;
                    if (Folders.SamePath(now, folder))
                    {
                        if (parts.Sources) database = new DatabaseCopy(folder, staging);
                        break;
                    }
                    folder = now;
                }
                // Renamed meanwhile: the files still to copy are in its new folder.
                files = [.. CopyFiles(folder, parts).Where(f => !File.Exists(Path.Combine(staging, f.Relative)))];
            }
            RaiseCopyProgress(progress, CopyStageData, 0, 0, always: true);

            if (database is not null)
            {
                bool held;
                using (database)
                {
                    // A few megabytes at a time, so nothing waits for a large project's; what the original writes meanwhile starts it over.
                    while (database.Restarts < 3 && database.Step())
                    {
                        cancel.Token.ThrowIfCancellationRequested();
                        progress.DatabaseDone = (long)(progress.Database * database.Fraction);
                        RaiseCopyProgress(progress, CopyStageData, 0, 0);
                    }
                    BeforeDuplicateEnd?.Invoke();
                    lock (_sync)
                    {
                        CheckSameLibrary(root, name);
                        var original = Readable(Find(root, id));
                        database.Finish();
                        progress.DatabaseDone = progress.Database;
                        MatchFiles(original.Folder, staging, parts, progress);
                        held = LiveFor(id)?.HoldsExtraction == true;
                    }
                }
                cancel.Token.ThrowIfCancellationRequested();
                RaiseCopyProgress(progress, CopyStageData, 0, 0, always: true);
                ProjectStore.KeepParts(staging, record, parts, key => KeepsSetting(key, parts));
                // The original's extraction only waits for a request to the Compositor to end, and nobody would resume the copy's.
                if (parts.Clips && held && ReadRun(staging) == ExtractionRun.Paused) ProjectStore.WriteSetting(staging, ExtractionKey, ExtractionStarted);
                Compact(staging);
            }
            else CopySettingsOnly(folder, staging, record);
            cancel.Token.ThrowIfCancellationRequested();

            lock (_sync)
            {
                CheckSameLibrary(root, name);
                var target = CheckCopyTarget(root, Scan(root), name);
                if (!parts.Settings && record.Template is { } template) _app.Set((AppStore.KeyLastTemplate, template.TemplateId));
                // The copy is there once it has its name, so nothing after that may say that it was not made.
                var copy = ToDto(new ScannedProject(staging, ProjectStore.Read(staging), null)) with { FolderName = Path.GetFileName(target), FolderPath = target };
                MoveIntoPlace(staging, target);
                SafeLog(DiagnosticLevels.Info, EventCodes.ProjectCopied, new Dictionary<string, string> { ["name"] = name, ["from"] = from });
                Raise(HostEventKinds.ProjectsChanged);
                if (record.Template is not null) Raise(HostEventKinds.TemplatesChanged);
                return copy;
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Only this copy's own folder: shared audio loses one of its names, never the original's.
            if (staging.Length > 0) DeleteStaging(staging);
            throw CopyFailure(ex, name, staging, progress?.TotalBytes ?? 0);
        }
        finally
        {
            _duplicateStaging = null;
            _copyProgress = null;
            lock (_duplicateSync) _duplicating = null;
        }
    }

    /// <summary>«Cancelar» while a project is duplicated: the copy's call ends with <see cref="ErrorCodes.ProjectCopyCancelled"/> and
    /// nothing of the copy stays.</summary>
    public void CancelDuplicate(Guid id) => StopDuplicate(id);

    /// <summary>Stops the copy of the project given, or any when null (Clipper closes).</summary>
    void StopDuplicate(Guid? id)
    {
        lock (_duplicateSync)
            if (_duplicating is { } running && (id is null || running.Project == id)) running.Cancel.Cancel();
    }

    // ------------------------------------------------------------------ the files

    /// <summary>A file of the project the copy takes, by its path in the project's folder. <see cref="Share"/>: Clipper never writes over
    /// it, so both projects can name the same file on disk.</summary>
    sealed record CopyFile(string Relative, string Stage, bool Share, long Bytes, DateTime Written);

    /// <summary>The files of the parts chosen, as they are now. Audio copies and uploads are placed whole and never written again; the
    /// peaks beside the audio and the masters are (an undo writes a master back in place), so those are always copied.</summary>
    List<CopyFile> CopyFiles(string folder, DuplicateParts parts)
    {
        var files = new List<CopyFile>();
        void Add(string subfolder, string stage, Func<FileInfo, bool>? share)
        {
            var directory = new DirectoryInfo(Path.Combine(folder, subfolder));
            if (!directory.Exists) return;
            foreach (var file in directory.EnumerateFiles("*", SearchOption.AllDirectories))
                files.Add(new CopyFile(Path.GetRelativePath(folder, file.FullName), stage, share?.Invoke(file) == true, file.Length, file.LastWriteTimeUtc));
        }
        if (parts.Settings && new FileInfo(Path.Combine(folder, CoverFile)) is { Exists: true } cover)
            files.Add(new CopyFile(CoverFile, CopyStageData, false, cover.Length, cover.LastWriteTimeUtc));
        if (parts.Sources)
        {
            Add(SourcesFolder, CopyStageAudio, f => !f.Extension.Equals(PeaksExtension, StringComparison.OrdinalIgnoreCase));
            Add(UploadsFolder, CopyStageAudio, _ => true);
            lock (_uploading)
                files.RemoveAll(f => f.Relative.StartsWith(UploadsFolder + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                    && _uploading.Contains(Path.GetDirectoryName(Path.Combine(folder, f.Relative))!));
        }
        if (parts.Clips)
        {
            Add(ClipsFolder, CopyStageClips, null);
            Add(ComposedFolder, CopyStageClips, null);
        }
        return files;
    }

    /// <summary>Copies one stage's files outside the Engine's lock, a few at a time. A file that went meanwhile is left out;
    /// <see cref="MatchFiles"/> settles what changed.</summary>
    void CopyStage(string folder, string staging, string stage, List<CopyFile> files, CopyProgress progress, CancellationToken cancel)
    {
        // Shared audio takes an instant, so only audio really copied shows as a stage; its files are counted without their peaks.
        var shown = stage == CopyStageClips || stage == CopyStageAudio && !progress.Share;
        bool Counts(CopyFile file) => stage != CopyStageAudio || file.Share;
        var (done, total) = (0, files.Count(Counts));
        if (shown) RaiseCopyProgress(progress, stage, 0, total, always: true);
        Parallel.ForEach(files, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = cancel }, file =>
        {
            BeforeDuplicateFile?.Invoke(file.Relative);
            cancel.ThrowIfCancellationRequested();
            if (!CopyOne(folder, staging, file, progress.Share)) return;
            if (!(file.Share && progress.Share)) progress.Add(file.Bytes);
            var now = Counts(file) ? Interlocked.Increment(ref done) : Volatile.Read(ref done);
            if (shown) RaiseCopyProgress(progress, stage, now, total);
        });
    }

    /// <summary>One file into the copy, shared when it can be; false when the original no longer has it or is writing it right now, which
    /// <see cref="MatchFiles"/> settles. A file the original may write over is read without stopping that write.</summary>
    static bool CopyOne(string folder, string staging, CopyFile file, bool share)
    {
        var (from, to) = (Path.Combine(folder, file.Relative), Path.Combine(staging, file.Relative));
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        try
        {
            // Never over a file that is there: writing into a shared one would change the original's.
            if (file.Share)
            {
                if (!share || !HardLink(to, from)) File.Copy(from, to, overwrite: false);
                return true;
            }
            using (var source = new FileStream(from, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1))
            using (var target = new FileStream(to, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1))
                source.CopyTo(target, 1 << 20);
            // The time it had when it was listed: one written meanwhile has another, and is copied again.
            File.SetLastWriteTimeUtc(to, file.Written);
            return true;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException && !File.Exists(from)
            || !file.Share && ex is IOException io && BeingWritten(io) && !File.Exists(to))
        {
            return false;
        }
    }

    /// <summary>Whether a file could not be opened because Clipper is writing it right now: Windows' sharing or lock violation, and on Linux
    /// the EWOULDBLOCK of the lock .NET takes there for the same.</summary>
    static bool BeingWritten(IOException ex) =>
        OperatingSystem.IsWindows() ? (ex.HResult & 0xFFFF) is SharingViolation or LockViolation : ex.HResult == WouldBlock;

    const int SharingViolation = 32;
    const int LockViolation = 33;
    const int WouldBlock = 11;

    /// <summary>Called inside the Engine's lock, right after the database is copied: the files copied before it are made those of that
    /// moment. Usually nothing changed; while the original extracts or is reviewed, a few masters did.</summary>
    void MatchFiles(string folder, string staging, DuplicateParts parts, CopyProgress progress)
    {
        var now = CopyFiles(folder, parts);
        var copied = CopyFiles(staging, parts).ToDictionary(f => f.Relative, StringComparer.Ordinal);
        foreach (var file in now)
        {
            if (copied.Remove(file.Relative, out var old))
            {
                if (old.Bytes == file.Bytes && old.Written == file.Written) continue;
                File.Delete(Path.Combine(staging, file.Relative));
            }
            // One being written right now is read as soon as that ends.
            for (var attempt = 1; !CopyOne(folder, staging, file, progress.Share) && File.Exists(Path.Combine(folder, file.Relative)); attempt++)
            {
                if (attempt == 20) throw new IOException($"{file.Relative} is in use");
                Thread.Sleep(50);
            }
        }
        foreach (var gone in copied.Keys) File.Delete(Path.Combine(staging, gone));
    }

    /// <summary>A copy without the sources is a new project with the original's settings.</summary>
    static void CopySettingsOnly(string folder, string staging, ProjectRecord record)
    {
        ProjectStore.Create(staging, record);
        foreach (var key in new[] { ProjectStore.KeyNoiseReduction, LevelKey, CompositionKey })
            if (ProjectStore.ReadSetting(folder, key) is { } value) ProjectStore.WriteSetting(staging, key, value);
    }

    /// <summary>Which stored settings a copy takes: the project's own choices with the settings, a pause of its work with the sources
    /// (nothing starts by itself in a copy of a paused project) and how fast this PC extracts them (D227), the words grouped by kind (D242)
    /// with the voices, and what the extraction and the Compositor keep of their work with the clips. The exports' never go.</summary>
    static bool KeepsSetting(string key, DuplicateParts parts) => key switch
    {
        ProjectStore.KeyNoiseReduction or LevelKey or CompositionKey => parts.Settings,
        WorkPausedKey or RateKey or SecondPassKey => parts.Sources,
        _ when key.StartsWith(RemovedFilesPrefix, StringComparison.Ordinal) => parts.Sources,
        _ when key.StartsWith("export_", StringComparison.Ordinal) => false,
        _ when key.StartsWith(WordKindsPrefix, StringComparison.Ordinal) => parts.Voices,
        NewVoicesAsideKey or SettledKey => parts.Voices,
        _ => parts.Clips,
    };

    // ------------------------------------------------------------------ helpers

    /// <summary>The folders copies cut short left in the library; there is never one of a copy at work when this is asked.</summary>
    static List<string> CopiesLeft(string root)
    {
        try { return [.. Directory.EnumerateDirectories(root, "*" + CopyingMarker + "*").Where(d => AsideName.Match(Path.GetFileName(d)) is { Success: true } m && m.Groups["kind"].Value == "copying")]; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return []; }
    }

    /// <summary>A copy not finished goes away. An antivirus may still be reading a file just written; what stays all the same goes with the
    /// next copy or at the next start.</summary>
    void DeleteStaging(string staging)
    {
        for (var attempt = 1; Directory.Exists(staging); attempt++)
        {
            Folders.TryDelete(staging);
            if (!Directory.Exists(staging)) return;
            if (attempt == 10)
            {
                SafeLog(DiagnosticLevels.Warning, EventCodes.ProjectLeftover, ClipperException.Arg("path", staging));
                return;
            }
            Thread.Sleep(100);
        }
    }

    void CheckSameLibrary(string root, string name)
    {
        if (!Folders.SamePath(RequireRoot(), root)) throw new ClipperException(ErrorCodes.ProjectCopyFailed, "the library changed meanwhile", ClipperException.Arg("name", name));
    }

    /// <summary>The copy's folder, or why its name cannot be used.</summary>
    static string CheckCopyTarget(string root, List<ScannedProject> scanned, string name)
    {
        var folderName = ProjectName.ToFolderName(name);
        EnsureUnique(scanned, name, folderName, except: null);
        var target = Path.Combine(root, folderName);
        if (Directory.Exists(target)) throw new ClipperException(ErrorCodes.ProjectFolderExists, target, ClipperException.Arg("folder", folderName));
        return target;
    }

    /// <summary>Gives the finished copy its name. An antivirus may still be reading a file just written, which blocks a folder's rename
    /// on Windows for a moment.</summary>
    static void MoveIntoPlace(string staging, string target)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Directory.Move(staging, target);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException && attempt < 10 && !Directory.Exists(target))
            {
                Thread.Sleep(100);
            }
        }
    }

    /// <summary>Whether both projects can name the same audio file: tried with a file of its own in the library's folder.</summary>
    bool SharesAudio(string root)
    {
        if (NeverShareAudio) return false;
        var probe = Path.Combine(root, ".clipper-link-probe-" + Guid.NewGuid().ToString("N"));
        var link = probe + "-2";
        try
        {
            File.WriteAllBytes(probe, []);
            return HardLink(link, probe);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
        finally
        {
            foreach (var path in new[] { link, probe })
                try { File.Delete(path); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>The rows left out leave free pages; rewriting the database is only a saving, so a failure is recorded and nothing more.</summary>
    void Compact(string staging)
    {
        try { ProjectStore.CompactIfWorthIt(staging); }
        catch (ClipperException ex) { SafeLog(DiagnosticLevels.Warning, EventCodes.RetentionFailed, ClipperException.Arg("path", staging), ex.Detail); }
    }

    static long FileLength(string path)
    {
        try { return new FileInfo(path).Length; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return 0; }
    }

    static ClipperException NoSpace(string root, long needed) =>
        new(ErrorCodes.ProjectCopyNoSpace, $"{needed} bytes needed, {Space(root).Free} free", ClipperException.Arg("drive", DriveName(root) ?? root));

    /// <summary>Why a copy ended, typed: cancelled, a full disk, or its own reason.</summary>
    static ClipperException CopyFailure(Exception ex, string name, string staging, long needed)
    {
        if (ex is AggregateException several) ex = several.Flatten().InnerExceptions.FirstOrDefault(e => e is not OperationCanceledException) ?? several.InnerExceptions[0];
        if (ex is OperationCanceledException) return new ClipperException(ErrorCodes.ProjectCopyCancelled, args: ClipperException.Arg("name", name));
        if (IsDiskFull(ex)) return NoSpace(Path.GetDirectoryName(staging) ?? staging, needed);
        return ex as ClipperException ?? new ClipperException(ErrorCodes.ProjectCopyFailed, ex.Message, ClipperException.Arg("name", name), ex);
    }

    /// <summary>The copy going on, for the assistant's card.</summary>
    volatile CopyProgress? _copyProgress;

    sealed class CopyProgress(Guid project, bool share)
    {
        long _done;
        public Guid Project { get; } = project;
        public bool Share { get; } = share;
        public long Database { get; set; }
        /// <summary>What the copy writes: shared audio takes no room.</summary>
        public long TotalBytes { get; private set; }
        public long DoneBytes => Interlocked.Read(ref _done) + DatabaseDone;
        /// <summary>How much of the database is copied; it can go back when the original writes meanwhile.</summary>
        public long DatabaseDone { get; set; }
        public void Add(long bytes) => Interlocked.Add(ref _done, bytes);
        public void Plan(IEnumerable<CopyFile> files) => TotalBytes = Database + files.Where(f => !(f.Share && Share)).Sum(f => f.Bytes);
    }

    void RaiseCopyProgress(CopyProgress progress, string stage, int done, int total, bool always = false)
    {
        var now = Environment.TickCount64;
        var last = Interlocked.Read(ref _lastDuplicateProgress);
        if (!always && now - last < 250) return;
        if (Interlocked.CompareExchange(ref _lastDuplicateProgress, now, last) != last && !always) return;
        var invariant = CultureInfo.InvariantCulture;
        Raise(HostEventKinds.ProjectDuplicateProgress, new Dictionary<string, string>
        {
            ["project"] = progress.Project.ToString("D"), ["stage"] = stage,
            ["done"] = done.ToString(invariant), ["total"] = total.ToString(invariant),
            ["doneBytes"] = progress.DoneBytes.ToString(invariant), ["totalBytes"] = progress.TotalBytes.ToString(invariant),
        });
    }
}
