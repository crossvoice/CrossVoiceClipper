using System.Security.Cryptography;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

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

    public static bool SameVolume(string a, string b) =>
        string.Equals(Path.GetPathRoot(a), Path.GetPathRoot(b), StringComparison.OrdinalIgnoreCase);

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
