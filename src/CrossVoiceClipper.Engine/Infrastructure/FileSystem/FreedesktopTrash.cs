using System.Globalization;
using System.Text;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Platform;

namespace CrossVoiceClipper.Engine.Infrastructure.FileSystem;

/// <summary>L1 (D140): the freedesktop.org Trash, which KDE, GNOME and the file managers of Linux desktops share, in place
/// of Windows' Recycle Bin. A folder or file is moved, never copied, into the Trash of its own mount: the home Trash
/// (<c>~/.local/share/Trash</c>) for the home's mount, else <c>$topdir/.Trash/$uid</c> when the mount's administrator made
/// <c>$topdir/.Trash</c> (sticky, not a link), else <c>$topdir/.Trash-$uid</c>. Each item gets its
/// <c>info/&lt;name&gt;.trashinfo</c> with its original path and the deletion date, so the desktop's Trash can restore it.
/// A mount where none of these can be written has no Trash: the caller's explicit permanent delete applies, as for a
/// Windows volume without a Recycle Bin. The Trash has no size limit of its own.</summary>
internal sealed class FreedesktopTrash(string homeTrash, Func<string, string?> mountOf, uint userId, TimeProvider time) : IRecycleBin
{
    public static FreedesktopTrash ForCurrentUser() =>
        new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "Trash"),
            LinuxSystem.MountPointOf, Posix.UserId(), TimeProvider.System);

    public RecycleCapacity Check(string folder, long sizeBytes) =>
        TrashFor(folder, create: false) is not null ? new(true, null, null) : new(false, ErrorCodes.RecycleBinUnavailable, null);

    public void Recycle(string folder)
    {
        Trash(folder, ErrorCodes.ProjectDeleteBlocked);
        if (Directory.Exists(folder))
            throw new ClipperException(ErrorCodes.ProjectDeleteBlocked, $"{folder} still exists after it was moved to the Trash");
    }

    public void RecycleFiles(IReadOnlyList<string> files)
    {
        foreach (var file in files) Trash(file, ErrorCodes.ExportFailed);
    }

    /// <summary>The Trash folder for an item and whether its «Path» is written relative to the mount; null when its mount
    /// has no usable Trash. With <paramref name="create"/> false nothing is created: a Trash that does not exist yet counts
    /// when it could be made.</summary>
    internal (string Folder, string? TopDir)? TrashFor(string path, bool create)
    {
        var full = Path.GetFullPath(path);
        var mount = mountOf(full);
        if (mount is null) return null;
        var homeMount = mountOf(homeTrash);
        if (homeMount is not null && string.Equals(homeMount, mount, StringComparison.Ordinal))
            return Usable(homeTrash, create) ? (homeTrash, null) : null;
        // The administrator's «.Trash» shared by every user, with one folder per user inside.
        var shared = Path.Combine(mount, ".Trash");
        if (SharedTrashAllowed(shared))
        {
            var mine = Path.Combine(shared, userId.ToString(CultureInfo.InvariantCulture));
            if (Usable(mine, create)) return (mine, mount);
        }
        var own = Path.Combine(mount, ".Trash-" + userId.ToString(CultureInfo.InvariantCulture));
        return Usable(own, create) ? (own, mount) : null;
    }

    void Trash(string path, string failCode)
    {
        var trash = TrashFor(path, create: true)
            ?? throw new ClipperException(ErrorCodes.RecycleBinUnavailable, $"{path}: its mount has no Trash Clipper can use");
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        var files = Path.Combine(trash.Folder, "files");
        var info = Path.Combine(trash.Folder, "info");
        string? infoFile = null;
        try
        {
            Directory.CreateDirectory(files);
            Directory.CreateDirectory(info);
            var name = Path.GetFileName(full);
            // The .trashinfo file is created first, exclusively: it reserves the name against another program trashing an
            // item of the same name at the same moment (the specification's rule).
            for (var n = 1; ; n++)
            {
                var candidate = n == 1 ? name : $"{name}.{n.ToString(CultureInfo.InvariantCulture)}";
                if (Directory.Exists(Path.Combine(files, candidate)) || File.Exists(Path.Combine(files, candidate))) continue;
                var reserved = Path.Combine(info, candidate + ".trashinfo");
                try
                {
                    using var stream = new FileStream(reserved, FileMode.CreateNew, FileAccess.Write);
                    var date = time.GetLocalNow().ToString("yyyy-MM-dd'T'HH':'mm':'ss", CultureInfo.InvariantCulture);
                    // The mount point is a real path, so the path below it is taken from the item's real path (review of L1).
                    var real = OperatingSystem.IsWindows() ? full : Posix.RealPath(full) ?? full;
                    var text = $"[Trash Info]\nPath={TrashPath(trash.TopDir is null ? full : real, trash.TopDir)}\nDeletionDate={date}\n";
                    stream.Write(Encoding.UTF8.GetBytes(text));
                }
                catch (IOException) when (File.Exists(reserved)) { continue; }
                infoFile = reserved;
                if (Directory.Exists(full)) Directory.Move(full, Path.Combine(files, candidate));
                else File.Move(full, Path.Combine(files, candidate));
                return;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (infoFile is not null)
            {
                try { File.Delete(infoFile); }
                catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            }
            throw new ClipperException(failCode, $"{path}: {ex.Message}", inner: ex);
        }
    }

    /// <summary>The «Path» key: the absolute path for the home Trash, the path below the mount for a mount's Trash, each part
    /// percent-encoded as the specification asks (RFC 2396).</summary>
    internal static string TrashPath(string full, string? topDir)
    {
        var path = topDir is null ? full : Path.GetRelativePath(topDir, full);
        return string.Join('/', path.Replace('\\', '/').Split('/').Select(Uri.EscapeDataString));
    }

    /// <summary>A Trash folder that can be written; made only for the user (rwx------) when <paramref name="create"/> is true.</summary>
    static bool Usable(string folder, bool create)
    {
        try
        {
            // Only the shared «.Trash» must not be a link (SharedTrashAllowed); a home Trash that is a link is still the user's.
            if (Directory.Exists(folder)) return Folders.CanWrite(folder, create: false);
            if (!create) return Folders.CanCreateUnder(folder);
            if (!OperatingSystem.IsWindows())
                Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            else Directory.CreateDirectory(folder);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>A mount's shared «.Trash»: a real folder (not a link) with the sticky bit, as the specification requires;
    /// anything else is ignored.</summary>
    static bool SharedTrashAllowed(string shared)
    {
        if (OperatingSystem.IsWindows() || !Directory.Exists(shared) || IsLink(shared)) return false;
        try { return (File.GetUnixFileMode(shared) & UnixFileMode.StickyBit) != 0; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    static bool IsLink(string folder) => new DirectoryInfo(folder).LinkTarget is not null;
}
