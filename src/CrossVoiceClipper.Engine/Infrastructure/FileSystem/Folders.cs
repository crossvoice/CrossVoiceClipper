using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Platform;

namespace CrossVoiceClipper.Engine.Infrastructure.FileSystem;

internal sealed record FolderSize(long Bytes, int Files);

/// <summary>Folder operations used by projects and the library.</summary>
internal static class Folders
{
    public static string Normalize(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ClipperException(ErrorCodes.LibraryPathInvalid, "empty path");
        try
        {
            var full = Path.GetFullPath(path.Trim());
            if (!Path.IsPathFullyQualified(path.Trim())) throw new ClipperException(ErrorCodes.LibraryPathInvalid, $"not an absolute path: {path}");
            return Path.TrimEndingDirectorySeparator(full);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new ClipperException(ErrorCodes.LibraryPathInvalid, ex.Message, inner: ex);
        }
    }

    public static bool SamePath(string a, string b) =>
        string.Equals(Path.TrimEndingDirectorySeparator(a), Path.TrimEndingDirectorySeparator(b), StringComparison.OrdinalIgnoreCase);

    /// <summary>True when one folder is inside the other (or they are the same folder).</summary>
    public static bool Nested(string a, string b)
    {
        // A drive root keeps its separator («D:\»), so add one only where it is missing.
        static string WithSeparator(string path) =>
            Path.EndsInDirectorySeparator(path) ? path : path + Path.DirectorySeparatorChar;
        var x = WithSeparator(a);
        var y = WithSeparator(b);
        return x.StartsWith(y, StringComparison.OrdinalIgnoreCase) || y.StartsWith(x, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>S9: whether two folders (or the nearest folders that exist above them) are on the same volume, by the
    /// volume's identity rather than the drive letter, so a volume mounted in a folder, a junction to another drive or a
    /// subst drive are told apart. When either cannot be told, false: a copy is always right, only slower.</summary>
    public static bool SameVolume(string a, string b)
    {
        var x = VolumeOf(a);
        var y = VolumeOf(b);
        return x is not null && y is not null
            && string.Equals(x, y, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }

    /// <summary>The volume a folder is on («Volume{GUID}»), from the final path of its nearest existing folder; null on a
    /// network share or when it cannot be opened. On Linux (L1) it is the mount point that holds the folder and its file
    /// system's device, since a rename works only within one mount of one file system.</summary>
    internal static string? VolumeOf(string path)
    {
        if (!OperatingSystem.IsWindows()) return LinuxSystem.VolumeOf(path);
        var existing = NearestExisting(path);
        if (existing is null) return null;
        using var handle = CreateFileW(existing, FileReadAttributes, FileShareAll, IntPtr.Zero, OpenExisting, FileFlagBackupSemantics, IntPtr.Zero);
        if (handle.IsInvalid) return null;
        var buffer = new StringBuilder(1024);
        var length = GetFinalPathNameByHandleW(handle, buffer, buffer.Capacity, VolumeNameGuid);
        if (length == 0 || length >= buffer.Capacity) return null;
        var final = buffer.ToString();
        var start = final.IndexOf("Volume{", StringComparison.OrdinalIgnoreCase);
        var end = start < 0 ? -1 : final.IndexOf('}', start);
        return start < 0 || end < 0 ? null : final[start..(end + 1)];
    }

    /// <summary>Free and total bytes of the volume that holds <paramref name="path"/> (S9: a volume mounted in a folder
    /// counts, not the drive letter's).</summary>
    public static (long? Free, long? Total) Space(string path)
    {
        var existing = NearestExisting(path);
        if (existing is null) return (null, null);
        if (!OperatingSystem.IsWindows())
        {
            // L1: on Linux a DriveInfo of any folder reads its file system (statvfs), a mount in a folder included.
            try
            {
                var drive = new DriveInfo(existing);
                return (drive.AvailableFreeSpace, drive.TotalSize);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return (null, null); }
        }
        return GetDiskFreeSpaceExW(existing.EndsWith('\\') ? existing : existing + "\\", out var free, out var total, out _)
            ? ((long)free, (long)total) : (null, null);
    }

    /// <summary>L1: the volume's name in messages («D:» on Windows, as before; the mount point on Linux, where every path's
    /// root is «/»). Empty when it cannot be told.</summary>
    public static string VolumeLabel(string path)
    {
        try
        {
            if (OperatingSystem.IsWindows()) return Path.GetPathRoot(path)?.TrimEnd('\\') ?? "";
            return LinuxSystem.MountPointOf(path) ?? "/";
        }
        catch (ArgumentException) { return ""; }
    }

    static string? NearestExisting(string path)
    {
        try
        {
            var current = Path.GetFullPath(path);
            while (!Directory.Exists(current))
            {
                var parent = Path.GetDirectoryName(current);
                if (parent is null) return null;
                current = parent;
            }
            return current;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { return null; }
    }

    const uint FileReadAttributes = 0x80;
    const uint FileShareAll = 0x1 | 0x2 | 0x4;
    const uint OpenExisting = 3;
    const uint FileFlagBackupSemantics = 0x02000000;
    const uint VolumeNameGuid = 0x1;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern int GetFinalPathNameByHandleW(SafeFileHandle file, StringBuilder path, int length, uint flags);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetDiskFreeSpaceExW(string directory, out ulong freeForCaller, out ulong total, out ulong free);

    public static FolderSize Measure(string folder)
    {
        long bytes = 0;
        var files = 0;
        foreach (var file in new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories))
        {
            bytes += file.Length;
            files++;
        }
        return new FolderSize(bytes, files);
    }

    /// <summary>Checks that a folder can be written by creating and deleting a probe file.
    /// The folder is created when <paramref name="create"/> is true.</summary>
    public static bool CanWrite(string folder, bool create)
    {
        try
        {
            if (!Directory.Exists(folder))
            {
                if (!create) return false;
                Directory.CreateDirectory(folder);
            }
            var probe = Path.Combine(folder, ".clipper-write-probe-" + Guid.NewGuid().ToString("N"));
            File.WriteAllBytes(probe, []);
            File.Delete(probe);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Whether the folder that would hold <paramref name="folder"/> can be written,
    /// without creating anything: the nearest existing ancestor is probed.</summary>
    public static bool CanCreateUnder(string folder)
    {
        var current = Path.GetDirectoryName(folder);
        while (current is not null && !Directory.Exists(current)) current = Path.GetDirectoryName(current);
        return current is not null && CanWrite(current, create: false);
    }

    /// <summary>Copies a folder and verifies every file by size and SHA-256. On failure the
    /// partial copy is removed and the source is untouched.</summary>
    public static void CopyVerified(string source, string destination)
    {
        if (Directory.Exists(destination)) throw new IOException($"{destination} already exists");
        try
        {
            foreach (var directory in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
                Directory.CreateDirectory(Path.Combine(destination, Path.GetRelativePath(source, directory)));
            Directory.CreateDirectory(destination);
            foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                var target = Path.Combine(destination, Path.GetRelativePath(source, file));
                File.Copy(file, target, overwrite: false);
                if (new FileInfo(file).Length != new FileInfo(target).Length || !SameHash(file, target))
                    throw new IOException($"verification failed for {target}");
            }
        }
        catch
        {
            TryDelete(destination);
            throw;
        }
    }

    public static void TryDelete(string folder)
    {
        try
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort: the caller reports what is left behind.
        }
    }

    static bool SameHash(string a, string b)
    {
        using var x = File.OpenRead(a);
        using var y = File.OpenRead(b);
        return SHA256.HashData(x).AsSpan().SequenceEqual(SHA256.HashData(y));
    }
}
