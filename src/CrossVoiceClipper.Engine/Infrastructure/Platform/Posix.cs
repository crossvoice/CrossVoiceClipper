using System.Runtime.InteropServices;

namespace CrossVoiceClipper.Engine.Infrastructure.Platform;

/// <summary>L1 (D140): the few Linux system calls .NET does not wrap, for x86-64 with glibc 2.33 or later (Ubuntu LTS,
/// D143): hard links, link counts, real paths and the user's id. «libc» is the name the .NET runtime maps to the system's
/// C library («libc.so.6»).</summary>
internal static class Posix
{
    /// <summary>Gives <paramref name="existing"/> the new name <paramref name="newFile"/> (a hard link); false when the
    /// system refuses, for example across file systems.</summary>
    public static bool Link(string existing, string newFile) => link(existing, newFile) == 0;

    /// <summary>How many names the file has (<c>st_nlink</c>); 1 when it cannot be read.</summary>
    public static ulong LinkCount(string path) => stat(path, out var info) == 0 ? info.Nlink : 1;

    /// <summary>The device of the file system that holds <paramref name="path"/> (<c>st_dev</c>); null when it cannot be read. A
    /// btrfs subvolume has its own device even without a mount of its own, and rename does not cross it.</summary>
    public static ulong? DeviceOf(string path) => stat(path, out var info) == 0 ? info.Dev : null;

    /// <summary>The path with every symbolic link, «.» and «..» resolved; null when a part of it does not exist.</summary>
    public static string? RealPath(string path)
    {
        var result = realpath(path, IntPtr.Zero);
        if (result == IntPtr.Zero) return null;
        try { return Marshal.PtrToStringUTF8(result); }
        finally { free(result); }
    }

    /// <summary>The real user id of the Host, for a mount's «.Trash-$uid» folder.</summary>
    public static uint UserId() => getuid();

    // struct stat on x86-64 Linux: 144 bytes; only the first fields are read.
    [StructLayout(LayoutKind.Sequential)]
    struct StatBuffer
    {
        public ulong Dev, Ino, Nlink;
        public uint Mode, Uid, Gid;
        public int Padding;
        public ulong Rdev;
        public long Size, BlockSize, Blocks;
        public long AccessSeconds, AccessNanoseconds, ModifySeconds, ModifyNanoseconds, ChangeSeconds, ChangeNanoseconds;
        public long Reserved0, Reserved1, Reserved2;
    }

    [DllImport("libc", SetLastError = true)]
    static extern int link(string oldPath, string newPath);

    [DllImport("libc", SetLastError = true)]
    static extern int stat(string path, out StatBuffer buffer);

    [DllImport("libc", SetLastError = true)]
    static extern IntPtr realpath(string path, IntPtr resolved);

    [DllImport("libc")]
    static extern void free(IntPtr pointer);

    [DllImport("libc")]
    static extern uint getuid();
}
