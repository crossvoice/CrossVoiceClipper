using System.Text;

namespace CrossVoiceClipper.Engine.Infrastructure.Platform;

/// <summary>L1 (D140): what Clipper reads from a Linux system: the mount that holds a folder, the user's documents folder
/// and the distribution's name. The readers of each file are separate from its parser, so the parsers are tested on any
/// OS.</summary>
internal static class LinuxSystem
{
    // ------------------------------------------------------------------ mounts

    /// <summary>The volume of a folder for a library move: its mount point and its file system's device («/home|2051»), so a
    /// rename is tried only within one mount of one file system (a bind mount is another mount point; a btrfs subvolume,
    /// another device). Null when it cannot be told: a copy is always right.</summary>
    public static string? VolumeOf(string path)
    {
        try
        {
            var existing = NearestExisting(path);
            if (existing is null || MountPointOf(existing) is not { } mount || Posix.DeviceOf(existing) is not { } device) return null;
            return mount + "|" + device.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    /// <summary>The mount point that holds <paramref name="path"/> (its nearest existing folder, with every link resolved);
    /// null when it cannot be told. Two folders on one mount point can be renamed into each other; a bind mount of the same
    /// disk is another mount point, and Linux's rename refuses to cross it.</summary>
    public static string? MountPointOf(string path)
    {
        try
        {
            var existing = NearestExisting(path);
            var real = existing is null ? null : Posix.RealPath(existing);
            if (real is null) return null;
            return LongestMountPoint(real, ParseMountPoints(File.ReadAllText("/proc/self/mountinfo")));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    /// <summary>The mount points of a <c>/proc/self/mountinfo</c> text: the fifth field of each line, with the kernel's octal
    /// escapes («\040» for a space) undone.</summary>
    public static IReadOnlyList<string> ParseMountPoints(string mountinfo)
    {
        var points = new List<string>();
        foreach (var line in mountinfo.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var fields = line.Split(' ');
            if (fields.Length > 4 && fields[4].StartsWith('/')) points.Add(Unescape(fields[4]));
        }
        return points;
    }

    /// <summary>L2: the devices a user mounts, for the folder browser's «Dispositivos»: the root, and the real file systems
    /// mounted under «/media», «/run/media» or «/mnt» (a USB disk, a second disk), in mountinfo's order.</summary>
    public static IReadOnlyList<string> UserMounts()
    {
        try { return UserMountsOf(File.ReadAllText("/proc/self/mountinfo")); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return ["/"]; }
    }

    static readonly HashSet<string> PseudoFileSystems = new(StringComparer.Ordinal)
    {
        "proc", "sysfs", "tmpfs", "devtmpfs", "devpts", "cgroup", "cgroup2", "securityfs", "pstore", "bpf", "debugfs", "tracefs",
        "configfs", "fusectl", "mqueue", "hugetlbfs", "autofs", "binfmt_misc", "overlay", "squashfs", "nsfs", "efivarfs", "ramfs",
        "rpc_pipefs", "fuse.snapfuse", "fuse.portal", "fuse.gvfsd-fuse",
    };

    /// <summary>The user's mounts in a <c>/proc/self/mountinfo</c> text (see <see cref="UserMounts"/>).</summary>
    public static IReadOnlyList<string> UserMountsOf(string mountinfo)
    {
        var mounts = new List<string> { "/" };
        foreach (var line in mountinfo.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var fields = line.Split(' ');
            var dash = Array.IndexOf(fields, "-");
            if (fields.Length < 5 || dash < 0 || dash + 1 >= fields.Length) continue;
            var point = Unescape(fields[4]);
            var type = fields[dash + 1];
            if (PseudoFileSystems.Contains(type)) continue;
            var user = point.StartsWith("/media/", StringComparison.Ordinal) || point.StartsWith("/run/media/", StringComparison.Ordinal)
                || point.StartsWith("/mnt/", StringComparison.Ordinal);
            if (user && !mounts.Contains(point)) mounts.Add(point);
        }
        return mounts;
    }

    /// <summary>The longest mount point that holds <paramref name="realPath"/>.</summary>
    public static string? LongestMountPoint(string realPath, IReadOnlyList<string> mountPoints)
    {
        string? best = null;
        foreach (var point in mountPoints)
        {
            var holds = point == "/" || realPath == point || realPath.StartsWith(point + "/", StringComparison.Ordinal);
            if (holds && (best is null || point.Length > best.Length)) best = point;
        }
        return best;
    }

    static string Unescape(string field)
    {
        if (!field.Contains('\\')) return field;
        var builder = new StringBuilder(field.Length);
        for (var i = 0; i < field.Length; i++)
        {
            if (field[i] == '\\' && i + 3 < field.Length && IsOctal(field[i + 1]) && IsOctal(field[i + 2]) && IsOctal(field[i + 3]))
            {
                builder.Append((char)((field[i + 1] - '0') * 64 + (field[i + 2] - '0') * 8 + (field[i + 3] - '0')));
                i += 3;
            }
            else builder.Append(field[i]);
        }
        return builder.ToString();
    }

    static bool IsOctal(char c) => c is >= '0' and <= '7';

    static string? NearestExisting(string path)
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

    // ------------------------------------------------------------------ the documents folder

    /// <summary>The user's documents folder: XDG's «XDG_DOCUMENTS_DIR» from <c>user-dirs.dirs</c> («~/Documentos» on a
    /// Spanish desktop), else «~/Documents». .NET's <c>MyDocuments</c> is the home folder itself on Linux.</summary>
    public static string DocumentsFolder() => UserFolder("DOCUMENTS") ?? Path.Combine(Home(), "Documents");

    /// <summary>L2: one of XDG's user folders («DESKTOP», «DOCUMENTS», «DOWNLOAD», «VIDEOS», «MUSIC»), as <c>user-dirs.dirs</c>
    /// names it; null when the file does not name it or names the home folder itself.</summary>
    public static string? UserFolder(string key)
    {
        var home = Home();
        var config = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } c && Path.IsPathRooted(c) ? c : Path.Combine(home, ".config");
        try
        {
            var file = Path.Combine(config, "user-dirs.dirs");
            if (File.Exists(file)) return UserFolderFromUserDirs(File.ReadAllText(file), home, key);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return null;
    }

    static string Home() => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary>The documents folder a <c>user-dirs.dirs</c> text names (<c>XDG_DOCUMENTS_DIR="$HOME/Documentos"</c>), or
    /// null. The home folder alone does not count: that is how the file says «no documents folder».</summary>
    public static string? DocumentsFromUserDirs(string text, string home) => UserFolderFromUserDirs(text, home, "DOCUMENTS");

    /// <summary>The folder a <c>user-dirs.dirs</c> text names for <c>XDG_&lt;key&gt;_DIR</c>, or null (missing, relative, or the
    /// home folder itself).</summary>
    public static string? UserFolderFromUserDirs(string text, string home, string key)
    {
        var prefix = "XDG_" + key + "_DIR=";
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (!line.StartsWith(prefix, StringComparison.Ordinal)) continue;
            var value = line[prefix.Length..].Trim().Trim('"');
            if (value.StartsWith("$HOME", StringComparison.Ordinal)) value = home + value["$HOME".Length..];
            if (!Path.IsPathRooted(value)) return null;
            var folder = Path.TrimEndingDirectorySeparator(value);
            return folder == Path.TrimEndingDirectorySeparator(home) ? null : folder;
        }
        return null;
    }

    // ------------------------------------------------------------------ the system's name

    /// <summary>The distribution and the kernel, as a report carries them: «Ubuntu 24.04.3 LTS (Linux 6.8.0-49-generic)».</summary>
    public static string SystemName()
    {
        string? pretty = null;
        foreach (var file in new[] { "/etc/os-release", "/usr/lib/os-release" })
        {
            try
            {
                if (File.Exists(file)) { pretty = PrettyName(File.ReadAllText(file)); break; }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        string? kernel = null;
        try { kernel = File.ReadAllText("/proc/sys/kernel/osrelease").Trim(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        kernel ??= Environment.OSVersion.Version.ToString();
        return $"{pretty ?? "Linux"} (Linux {kernel})";
    }

    /// <summary>«PRETTY_NAME» of an os-release text, else «NAME VERSION», else null.</summary>
    public static string? PrettyName(string osRelease)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var raw in osRelease.Split('\n'))
        {
            var line = raw.Trim();
            var equals = line.IndexOf('=');
            if (line.StartsWith('#') || equals <= 0) continue;
            values[line[..equals]] = line[(equals + 1)..].Trim().Trim('"', '\'');
        }
        if (values.GetValueOrDefault("PRETTY_NAME") is { Length: > 0 } pretty) return pretty;
        var name = values.GetValueOrDefault("NAME");
        var version = values.GetValueOrDefault("VERSION");
        return name is { Length: > 0 } ? (name + " " + version).Trim() : null;
    }
}
