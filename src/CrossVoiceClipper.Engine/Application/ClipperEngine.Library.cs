using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

public sealed partial class ClipperEngine
{
    /// <summary>The library root with its size and free space. An unreachable root (for example
    /// a disconnected drive) is reported, not thrown, so the client can show the banner of 16 A.</summary>
    public LibraryDto GetLibrary()
    {
        lock (_sync)
        {
            var root = ConfiguredRoot();
            if (root is null) return new LibraryDto(null, false, false, 0, 0, null, null, null);
            if (!Directory.Exists(root)) return Unavailable(root, $"{root} does not exist or is not reachable");
            TidyLibrary(root);
            List<ScannedProject> projects;
            try { projects = Scan(root); }
            catch (ClipperException ex) { return Unavailable(root, ex.Detail); }
            NoteAvailability(root, true, null);
            var used = projects.Sum(p => SafeMeasure(p.Folder).Bytes);
            var (free, total) = Space(root);
            return new LibraryDto(root, true, true, projects.Count, used, DriveName(root), free, total, ReadRecovery());
        }
    }

    LibraryDto Unavailable(string root, string? detail)
    {
        NoteAvailability(root, false, detail);
        return new LibraryDto(root, true, false, 0, 0, DriveName(root), null, null, ReadRecovery());
    }

    /// <summary>Records in diagnostics when the library stops or starts being reachable, once
    /// per change rather than on every refresh.</summary>
    void NoteAvailability(string root, bool available, string? detail)
    {
        if (_libraryAvailable == available && _libraryAvailableRoot == root) return;
        var first = _libraryAvailable is null;
        _libraryAvailable = available;
        _libraryAvailableRoot = root;
        if (!available) Log(DiagnosticLevels.Error, ErrorCodes.LibraryRootUnavailable, ClipperException.Arg("path", root), detail);
        else if (!first) Log(DiagnosticLevels.Info, EventCodes.LibraryOpened, ClipperException.Arg("path", root));
    }

    /// <summary>What changing the library root would mean (dialog 15 C). Problems are returned,
    /// not thrown, so the dialog can explain them before the user confirms.</summary>
    public LibraryCheckDto CheckLibrary(string path)
    {
        lock (_sync)
        {
            string target;
            try { target = Folders.Normalize(path); }
            catch (ClipperException ex) { return new LibraryCheckDto(path, false, false, true, 0, null, null, 0, [], false, ex.Code); }
            var current = ConfiguredRoot();
            var same = current is not null && Folders.SamePath(current, target);
            var exists = Directory.Exists(target);
            var empty = !exists || !SafeAny(target);
            var found = exists ? SafeCount(target) : 0;
            var writable = exists ? Folders.CanWrite(target, create: false) : Folders.CanCreateUnder(target);
            var (free, _) = Space(target);
            long moveBytes = 0;
            var conflicts = new List<string>();
            if (current is not null && !same && Directory.Exists(current))
            {
                try
                {
                    foreach (var project in Scan(current))
                    {
                        moveBytes += SafeMeasure(project.Folder).Bytes;
                        if (exists && Directory.Exists(Path.Combine(target, project.FolderName))) conflicts.Add(project.FolderName);
                    }
                }
                catch (ClipperException) { }
            }
            string? problem = null;
            if (!writable) problem = ErrorCodes.LibraryNotWritable;
            else if (current is not null && !same && Folders.Nested(current, target)) problem = ErrorCodes.LibraryNested;
            return new LibraryCheckDto(target, exists, writable, empty, found, DriveName(target), free, moveBytes, conflicts, same, problem);
        }
    }

    /// <summary>Changes the library root (D58): either moves every project there (copy or move,
    /// verify, switch, then remove the old copies) or switches to the folder as it is.</summary>
    public LibraryDto ChangeLibrary(LibraryChangeRequest request)
    {
        lock (_sync)
        {
            var target = Folders.Normalize(request.Path);
            var current = ConfiguredRoot() ?? throw new ClipperException(ErrorCodes.FirstStartRequired);
            if (Folders.SamePath(current, target)) return GetLibrary();
            if (Folders.Nested(current, target))
                throw new ClipperException(ErrorCodes.LibraryNested, $"{current} <-> {target}", ClipperException.Arg("path", target));
            if (request.Mode == LibraryChangeMode.Switch)
            {
                if (!Folders.CanWrite(target, create: true))
                    throw new ClipperException(ErrorCodes.LibraryNotWritable, target, ClipperException.Arg("path", target));
                _app.Set((AppStore.KeyLibraryRoot, target));
                Log(DiagnosticLevels.Info, EventCodes.LibraryChanged, new Dictionary<string, string> { ["from"] = current, ["to"] = target });
            }
            else
            {
                MoveLibrary(RequireRoot(), target);
            }
            Raise(HostEventKinds.LibraryChanged);
            Raise(HostEventKinds.ProjectsChanged);
            return GetLibrary();
        }
    }

    void MoveLibrary(string current, string target)
    {
        var projects = Scan(current);
        if (!Folders.CanWrite(target, create: true))
            throw new ClipperException(ErrorCodes.LibraryNotWritable, target, ClipperException.Arg("path", target));
        var conflicts = projects.Where(p => Directory.Exists(Path.Combine(target, p.FolderName))).Select(p => p.FolderName).ToList();
        if (conflicts.Count > 0)
            throw new ClipperException(ErrorCodes.LibraryMoveConflict, string.Join(", ", conflicts), ClipperException.Arg("names", string.Join(", ", conflicts)));
        // Review of S9: Windows moves a folder only between paths with the same root, even on one volume (a junction, a
        // volume mounted in a folder), so those are copied. On Linux (L1) every root is «/» and the volume is the mount point.
        var sameVolume = !_forceCopy && Folders.SameVolume(current, target)
            && string.Equals(Path.GetPathRoot(current), Path.GetPathRoot(target), StringComparison.OrdinalIgnoreCase);
        if (!sameVolume)
        {
            var needed = projects.Sum(p => SafeMeasure(p.Folder).Bytes);
            var (free, _) = Space(target);
            if (free is not null && needed > free)
                throw new ClipperException(ErrorCodes.LibraryNotEnoughSpace, $"{needed} > {free}", ClipperException.Arg("path", target));
        }

        var done = new List<(string From, string To)>();
        var index = 0;
        var failing = "";
        WaitForDecodes();
        // S9: a journal first, so a Clipper closed in the middle is put right at the next start (RecoverLibraryMove).
        WriteMoveJournal(new LibraryMoveJournal(current, target, !sameVolume, [.. projects.Select(p => p.FolderName)]));
        try
        {
            foreach (var project in projects)
            {
                failing = project.FolderName;
                Progress(index++, projects.Count, project.FolderName);
                var destination = Path.Combine(target, project.FolderName);
                if (sameVolume) Directory.Move(project.Folder, destination);
                else Folders.CopyVerified(project.Folder, destination);
                done.Add((project.Folder, destination));
            }
            failing = "";
            _app.Set((AppStore.KeyLibraryRoot, target));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ClipperException)
        {
            // Undo what was already moved or copied: the library stays where it was. Any
            // project that cannot be put back is recorded with the folder where it is.
            var stranded = new List<string>();
            foreach (var (from, to) in Enumerable.Reverse(done))
            {
                if (!sameVolume) { Folders.TryDelete(to); continue; }
                try { Directory.Move(to, from); }
                catch (Exception undo) when (undo is IOException or UnauthorizedAccessException)
                {
                    stranded.Add(Path.GetFileName(to));
                    Log(DiagnosticLevels.Error, EventCodes.LibraryMoveIncomplete,
                        new Dictionary<string, string> { ["name"] = Path.GetFileName(to), ["path"] = to }, undo.Message);
                }
            }
            // Projects that could not be put back keep the journal, so the next start tries again.
            if (stranded.Count == 0) DeleteMoveJournal();
            if (stranded.Count > 0)
                throw new ClipperException(ErrorCodes.LibraryMovePartial, ex.Message,
                    new Dictionary<string, string> { ["names"] = string.Join(", ", stranded), ["path"] = target }, ex);
            throw new ClipperException(ErrorCodes.LibraryMoveFailed, $"{failing}: {ex.Message}", ClipperException.Arg("name", failing), ex);
        }
        if (!sameVolume)
        {
            foreach (var (from, _) in done)
            {
                try { Directory.Delete(from, recursive: true); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Log(DiagnosticLevels.Warning, EventCodes.LibraryOldCopyLeft, ClipperException.Arg("path", from), ex.Message);
                }
            }
        }
        DeleteMoveJournal();
        Progress(projects.Count, projects.Count, null);
        Log(DiagnosticLevels.Info, EventCodes.LibraryMoved, new Dictionary<string, string>
        {
            ["from"] = current, ["to"] = target, ["count"] = projects.Count.ToString(CultureInfo.InvariantCulture),
        });
    }

    void Progress(int done, int total, string? project)
    {
        var data = new Dictionary<string, string>
        {
            ["done"] = done.ToString(CultureInfo.InvariantCulture),
            ["total"] = total.ToString(CultureInfo.InvariantCulture),
        };
        if (project is not null) data["project"] = project;
        Raise(HostEventKinds.LibraryMoveProgress, data);
    }

    static string? DriveName(string path)
    {
        // L1: on Linux every root is «/», so the mount point names the volume.
        if (!OperatingSystem.IsWindows()) return Folders.VolumeLabel(path);
        try { return Path.GetPathRoot(path)?.TrimEnd('\\'); }
        catch (ArgumentException) { return null; }
    }

    // S9: the volume that holds the folder, also one mounted in a folder (not the drive letter's).
    static (long? Free, long? Total) Space(string path) => Folders.Space(path);

    // ------------------------------------------------------------------ S9: an interrupted move

    /// <summary>What a library move is doing, written before anything moves (S9, §15).</summary>
    sealed record LibraryMoveJournal(string From, string To, bool Copy, IReadOnlyList<string> Projects);

    const string MoveJournalFile = "library-move.json";
    const string RecoveryKey = "library_recovery";

    string MoveJournalPath => Path.Combine(_dataDirectory, MoveJournalFile);

    void WriteMoveJournal(LibraryMoveJournal journal)
    {
        var temporary = MoveJournalPath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(journal));
        File.Move(temporary, MoveJournalPath, overwrite: true);
    }

    void DeleteMoveJournal()
    {
        try { File.Delete(MoveJournalPath); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log(DiagnosticLevels.Warning, EventCodes.LibraryMoveIncomplete, ClipperException.Arg("path", MoveJournalPath), ex.Message);
        }
    }

    /// <summary>At start, when a library move was interrupted (S9): the stored root says how far it got. Before the
    /// switch, the projects already moved go back (on one drive) or the copies made so far are deleted (across drives);
    /// after it, the old copies are removed (across drives). The cheap moves back happen at once, before anything reads the
    /// library; deleting copies, which can be many gigabytes, happens in the background (review of S9). The user is told once,
    /// only when something was done. While a folder cannot be reached, or a step fails, the journal stays for the next start.
    /// Nothing here ever stops the Host from starting.</summary>
    void RecoverLibraryMove()
    {
        try
        {
            if (!File.Exists(MoveJournalPath)) return;
            var journal = JsonSerializer.Deserialize<LibraryMoveJournal>(File.ReadAllText(MoveJournalPath));
            if (journal is not { From.Length: > 0, To.Length: > 0, Projects: not null })
            {
                Log(DiagnosticLevels.Warning, EventCodes.LibraryMoveIncomplete, ClipperException.Arg("path", MoveJournalPath), "unreadable journal");
                DeleteMoveJournal();
                return;
            }
            if (!Directory.Exists(journal.From) || !Directory.Exists(journal.To))
            {
                Log(DiagnosticLevels.Warning, EventCodes.LibraryMoveIncomplete, ClipperException.Arg("path", journal.To), "a folder of the move cannot be reached; tried at the next start");
                return;
            }
            var root = ConfiguredRoot();
            var switched = root is not null && Folders.SamePath(root, journal.To);
            if (!journal.Copy)
            {
                // On one drive each project moved whole. Before the switch, one in the new folder goes back; after it, the
                // move had finished and there is nothing to do.
                var back = 0;
                var complete = true;
                if (!switched)
                    foreach (var name in journal.Projects)
                    {
                        var (from, to) = (Path.Combine(journal.From, name), Path.Combine(journal.To, name));
                        if (!Directory.Exists(to) || Directory.Exists(from)) continue;
                        try { Directory.Move(to, from); back++; }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                        {
                            complete = false;
                            Log(DiagnosticLevels.Warning, EventCodes.LibraryMoveIncomplete, new Dictionary<string, string> { ["name"] = name, ["path"] = to }, ex.Message);
                        }
                    }
                if (!complete) return;
                if (!switched) TellRecovery(new LibraryRecoveryDto(LibraryRecoveryDto.Undone, journal.From, journal.To, back));
                DeleteMoveJournal();
                return;
            }
            // Across drives the deletes run in the background: before the switch the copies (the originals are intact), after
            // it the old folders (the copies were verified before the switch).
            var doomed = journal.Projects
                .Select(name => (Delete: Path.Combine(switched ? journal.From : journal.To, name), Keep: Path.Combine(switched ? journal.To : journal.From, name)))
                .Where(p => Directory.Exists(p.Delete) && Directory.Exists(p.Keep)).ToList();
            if (doomed.Count == 0)
            {
                DeleteMoveJournal();
                return;
            }
            _moveRecovery = Task.Run(() =>
            {
                var complete = true;
                foreach (var (delete, _) in doomed)
                {
                    Folders.TryDelete(delete);
                    if (!Directory.Exists(delete)) continue;
                    complete = false;
                    SafeLog(DiagnosticLevels.Warning, EventCodes.LibraryMoveIncomplete, ClipperException.Arg("path", delete));
                }
                if (!complete) return;
                lock (_sync)
                {
                    try
                    {
                        TellRecovery(new LibraryRecoveryDto(switched ? LibraryRecoveryDto.Finished : LibraryRecoveryDto.Undone, journal.From, journal.To,
                            switched ? doomed.Count : 0));
                        DeleteMoveJournal();
                    }
                    catch (Exception ex) when (ex is ClipperException or IOException or UnauthorizedAccessException)
                    {
                        SafeLog(DiagnosticLevels.Warning, EventCodes.LibraryMoveIncomplete, ClipperException.Arg("path", MoveJournalPath), ex.Message);
                    }
                }
                Raise(HostEventKinds.LibraryChanged);
            });
        }
        catch (Exception ex)
        {
            SafeLog(DiagnosticLevels.Warning, EventCodes.LibraryMoveIncomplete, ClipperException.Arg("path", MoveJournalPath), ex.Message);
        }
    }

    /// <summary>The background part of a move's recovery; the tests wait for it.</summary>
    internal Task MoveRecovery => _moveRecovery;
    Task _moveRecovery = Task.CompletedTask;

    void TellRecovery(LibraryRecoveryDto recovery)
    {
        _app.Set((RecoveryKey, JsonSerializer.Serialize(recovery)));
        Log(DiagnosticLevels.Warning, EventCodes.LibraryMoveRecovered, new Dictionary<string, string>
        {
            ["from"] = recovery.From, ["to"] = recovery.To, ["kind"] = recovery.Kind, ["count"] = recovery.Projects.ToString(CultureInfo.InvariantCulture),
        });
    }

    LibraryRecoveryDto? ReadRecovery()
    {
        try { return _app.Get(RecoveryKey) is { } json ? JsonSerializer.Deserialize<LibraryRecoveryDto>(json) : null; }
        catch (JsonException) { return null; }
    }

    /// <summary>«Entendido» on the Projects page's notice of an interrupted move.</summary>
    public LibraryDto DismissLibraryRecovery()
    {
        lock (_sync) _app.Delete(RecoveryKey);
        return GetLibrary();
    }

    static bool SafeAny(string folder)
    {
        try { return Directory.EnumerateFileSystemEntries(folder).Any(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return true; }
    }

    static int SafeCount(string folder)
    {
        try { return Directory.EnumerateDirectories(folder).Count(ProjectStore.IsProjectFolder); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return 0; }
    }
}
