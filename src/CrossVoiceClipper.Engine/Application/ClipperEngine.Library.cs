using System.Globalization;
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
            List<ScannedProject> projects;
            try { projects = Scan(root); }
            catch (ClipperException ex) { return Unavailable(root, ex.Detail); }
            NoteAvailability(root, true, null);
            var used = projects.Sum(p => SafeMeasure(p.Folder).Bytes);
            var (free, total) = Space(root);
            return new LibraryDto(root, true, true, projects.Count, used, DriveName(root), free, total);
        }
    }

    LibraryDto Unavailable(string root, string? detail)
    {
        NoteAvailability(root, false, detail);
        return new LibraryDto(root, true, false, 0, 0, DriveName(root), null, null);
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
        var sameVolume = !_forceCopy && Folders.SameVolume(current, target);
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
        try { return Path.GetPathRoot(path)?.TrimEnd('\\'); }
        catch (ArgumentException) { return null; }
    }

    static (long? Free, long? Total) Space(string path)
    {
        try
        {
            var root = Path.GetPathRoot(path);
            if (string.IsNullOrEmpty(root)) return (null, null);
            var drive = new DriveInfo(root);
            return drive.IsReady ? (drive.AvailableFreeSpace, drive.TotalSize) : (null, null);
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            return (null, null);
        }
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
