using System.Diagnostics;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Platform;

namespace CrossVoiceClipper.Engine.Infrastructure.FileSystem;

/// <summary>L2 (D147 121 A, D148 point 7): the folders of the PC for the web client's folder browser. A browser gives no paths,
/// so the Host lists them: the user's folders and the drives (Windows) or mounted devices (Linux), a folder's entries without
/// hidden ones, a new folder with Windows' name rules, and opening a folder in the system's file manager.</summary>
internal static class FolderBrowser
{
    /// <summary>The longest a listing spends counting the folders inside its folders; the rest are left uncounted.</summary>
    static readonly TimeSpan CountBudget = TimeSpan.FromMilliseconds(400);
    /// <summary>A folder's folders are counted up to this many.</summary>
    const int CountCap = 999;

    public static PlacesDto Places()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var places = new List<PlaceDto>();
        void Add(string kind, string? path)
        {
            if (!string.IsNullOrEmpty(path) && Directory.Exists(path) && places.All(p => !Folders.SamePath(p.Path, path)))
                places.Add(new PlaceDto(kind, Path.TrimEndingDirectorySeparator(path)));
        }
        string? documents;
        Add(PlaceKinds.Home, home);
        if (OperatingSystem.IsWindows())
        {
            documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            Add(PlaceKinds.Desktop, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
            Add(PlaceKinds.Documents, documents);
            Add(PlaceKinds.Downloads, Path.Combine(home, "Downloads"));
            Add(PlaceKinds.Videos, Environment.GetFolderPath(Environment.SpecialFolder.MyVideos));
            Add(PlaceKinds.Music, Environment.GetFolderPath(Environment.SpecialFolder.MyMusic));
        }
        else
        {
            documents = LinuxSystem.DocumentsFolder();
            Add(PlaceKinds.Desktop, LinuxSystem.UserFolder("DESKTOP") ?? Path.Combine(home, "Desktop"));
            Add(PlaceKinds.Documents, documents);
            Add(PlaceKinds.Downloads, LinuxSystem.UserFolder("DOWNLOAD") ?? Path.Combine(home, "Downloads"));
            Add(PlaceKinds.Videos, LinuxSystem.UserFolder("VIDEOS") ?? Path.Combine(home, "Videos"));
            Add(PlaceKinds.Music, LinuxSystem.UserFolder("MUSIC") ?? Path.Combine(home, "Music"));
        }
        return new PlacesDto(Path.DirectorySeparatorChar.ToString(), home, string.IsNullOrEmpty(documents) ? null : documents, places, Drives());
    }

    static IReadOnlyList<DriveDto> Drives()
    {
        var drives = new List<DriveDto>();
        if (!OperatingSystem.IsWindows())
        {
            foreach (var mount in LinuxSystem.UserMounts())
            {
                var (free, total) = Folders.Space(mount);
                drives.Add(new DriveDto(mount, mount == "/" ? "/" : Path.GetFileName(mount), null, free, total));
            }
            return drives;
        }
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType is not (DriveType.Fixed or DriveType.Removable or DriveType.Network)) continue;
                // A network drive that is not connected can take seconds to answer: it waits at most one.
                var ready = drive.DriveType == DriveType.Network
                    ? Task.Run(() => drive.IsReady).Wait(TimeSpan.FromSeconds(1)) && drive.IsReady
                    : drive.IsReady;
                if (!ready) continue;
                string? label = null;
                try { label = drive.VolumeLabel is { Length: > 0 } l ? l : null; }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                drives.Add(new DriveDto(drive.RootDirectory.FullName, drive.Name.TrimEnd('\\'), label, drive.AvailableFreeSpace, drive.TotalSize));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return drives;
    }

    public static FolderListDto List(FolderListRequest request)
    {
        var folder = Full(request.Path);
        if (File.Exists(folder)) throw new ClipperException(ErrorCodes.FilesNotFound, args: ClipperException.Arg("path", folder), detail: $"not a folder: {folder}");
        if (!Directory.Exists(folder)) throw new ClipperException(ErrorCodes.FilesNotFound, args: ClipperException.Arg("path", folder), detail: $"no such folder: {folder}");
        var extensions = (request.Extensions ?? []).Select(e => "." + e.TrimStart('.')).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var folders = new List<DirectoryInfo>();
        var files = new List<FileInfo>();
        try
        {
            foreach (var entry in new DirectoryInfo(folder).EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = false, AttributesToSkip = 0 }))
            {
                if (Hidden(entry)) continue;
                if (entry is DirectoryInfo directory) folders.Add(directory);
                else if (entry is FileInfo file && extensions.Contains(file.Extension)) files.Add(file);
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new ClipperException(ErrorCodes.FilesAccessDenied, args: ClipperException.Arg("path", folder), detail: ex.Message, inner: ex);
        }
        catch (IOException ex) when (!Directory.Exists(folder))
        {
            throw new ClipperException(ErrorCodes.FilesNotFound, args: ClipperException.Arg("path", folder), detail: ex.Message, inner: ex);
        }
        catch (IOException ex)
        {
            throw new ClipperException(ErrorCodes.FilesAccessDenied, args: ClipperException.Arg("path", folder), detail: ex.Message, inner: ex);
        }
        var budget = Stopwatch.StartNew();
        var entries = new List<FolderEntryDto>();
        foreach (var directory in folders.OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase))
            entries.Add(Describe(directory, budget));
        foreach (var file in files.OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase))
            entries.Add(new FolderEntryDto(file.Name, file.FullName, false, Modified(file), SafeLength(file), null, null, true));
        return new FolderListDto(folder, Parent(folder), Parts(folder), entries);
    }

    static FolderEntryDto Describe(DirectoryInfo directory, Stopwatch budget)
    {
        int? count = null;
        bool? empty = null;
        var readable = true;
        if (budget.Elapsed < CountBudget)
        {
            try
            {
                var folders = 0;
                var any = false;
                // Not ignoring the inaccessible: a folder the system does not let Clipper open must say so, not look empty (seen on Linux).
                foreach (var child in directory.EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = false, AttributesToSkip = 0 }))
                {
                    if (Hidden(child)) continue;
                    any = true;
                    if (child is DirectoryInfo && ++folders >= CountCap) break;
                }
                count = folders;
                empty = !any;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
            {
                readable = false;
            }
        }
        return new FolderEntryDto(directory.Name, directory.FullName, true, Modified(directory), null, count, empty, readable);
    }

    public static FolderEntryDto Create(FolderCreateRequest request)
    {
        var parent = Full(request.Parent);
        var name = (request.Name ?? "").Trim();
        if (name.Length == 0 || name.Length > 255 || name is "." or ".." || name.EndsWith('.') || name.Any(ProjectName.IsInvalidNameChar)
            || ProjectName.IsReservedDeviceName(name))
            throw new ClipperException(ErrorCodes.FilesNameInvalid, args: ClipperException.Arg("name", name), detail: $"not a folder name: {name}");
        if (!Directory.Exists(parent)) throw new ClipperException(ErrorCodes.FilesNotFound, args: ClipperException.Arg("path", parent), detail: $"no such folder: {parent}");
        var target = Path.Combine(parent, name);
        // Windows' rules on every OS: a name that differs only by case from one already there is taken (seen on Linux, whose file
        // systems tell them apart), so the folder can still be copied to Windows.
        if (Directory.Exists(target) || File.Exists(target) || Taken(parent, name))
            throw new ClipperException(ErrorCodes.FilesExists, args: ClipperException.Arg("name", name), detail: $"already there: {target}");
        try
        {
            var created = Directory.CreateDirectory(target);
            return new FolderEntryDto(created.Name, created.FullName, true, Modified(created), null, 0, true, true);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new ClipperException(ErrorCodes.FilesAccessDenied, args: ClipperException.Arg("path", parent), detail: ex.Message, inner: ex);
        }
        catch (IOException ex)
        {
            throw new ClipperException(ErrorCodes.FilesFailed, args: ClipperException.Arg("path", target), detail: ex.Message, inner: ex);
        }
    }

    static bool Taken(string parent, string name)
    {
        try { return new DirectoryInfo(parent).EnumerateFileSystemInfos().Any(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>Opens the folder (a file's own folder) in the system's file manager; nothing is ever opened with a program, so a
    /// path cannot start anything (a Linux «.desktop» file opened with xdg-open could).</summary>
    public static void Reveal(RevealRequest request)
    {
        var path = Full(request.Path);
        var folder = Directory.Exists(path) ? path : File.Exists(path) ? Path.GetDirectoryName(path) : null;
        if (folder is null || !Directory.Exists(folder)) throw new ClipperException(ErrorCodes.FilesNotFound, args: ClipperException.Arg("path", path), detail: $"no such folder: {path}");
        try
        {
            var info = OperatingSystem.IsWindows()
                ? new ProcessStartInfo("explorer.exe") { UseShellExecute = false }
                : new ProcessStartInfo("xdg-open") { UseShellExecute = false };
            info.ArgumentList.Add(folder);
            // L3.6: the Host is not the foreground process, so on Windows the new Explorer window is brought to the front by hand.
            var before = OperatingSystem.IsWindows() ? WindowsForeground.ExplorerWindows() : null;
            using var process = Process.Start(info);
            if (before is not null && OperatingSystem.IsWindows()) WindowsForeground.RaiseNewExplorerWindow(before);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
        {
            throw new ClipperException(ErrorCodes.FilesFailed, args: ClipperException.Arg("path", folder), detail: ex.Message, inner: ex);
        }
    }

    static string Full(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path.Trim()))
            throw new ClipperException(ErrorCodes.FilesNotFound, args: ClipperException.Arg("path", path ?? ""), detail: $"not an absolute path: {path}");
        try
        {
            var full = Path.GetFullPath(path.Trim());
            var root = Path.GetPathRoot(full);
            return root is not null && full.Length <= root.Length ? root : Path.TrimEndingDirectorySeparator(full);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new ClipperException(ErrorCodes.FilesNotFound, args: ClipperException.Arg("path", path), detail: ex.Message, inner: ex);
        }
    }

    /// <summary>Hidden entries: Windows' hidden or system attribute; on Linux a name that starts with a dot.</summary>
    static bool Hidden(FileSystemInfo entry)
    {
        if (OperatingSystem.IsWindows()) return (entry.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0;
        return entry.Name.StartsWith('.');
    }

    static string? Parent(string folder) => Path.GetDirectoryName(folder) is { Length: > 0 } parent ? parent : null;

    /// <summary>The folders from the root down to <paramref name="folder"/>: «C:» then each name on Windows, «/» then each name on
    /// Linux.</summary>
    public static IReadOnlyList<PathPartDto> Parts(string folder)
    {
        var parts = new List<PathPartDto>();
        var current = folder;
        while (!string.IsNullOrEmpty(current))
        {
            var parent = Path.GetDirectoryName(current);
            var name = parent is null ? (OperatingSystem.IsWindows() ? current.TrimEnd('\\') : current) : Path.GetFileName(current);
            parts.Insert(0, new PathPartDto(name, current));
            if (parent is null) break;
            current = parent;
        }
        return parts;
    }

    static DateTimeOffset? Modified(FileSystemInfo entry)
    {
        try { return new DateTimeOffset(entry.LastWriteTimeUtc, TimeSpan.Zero); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    static long? SafeLength(FileInfo file)
    {
        try { return file.Length; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }
}
