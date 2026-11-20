using System.Runtime.InteropServices;
using System.Text;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using Microsoft.Win32;

namespace CrossVoiceClipper.Engine.Infrastructure.FileSystem;

/// <summary>Whether a folder of a given size can go to the Recycle Bin. When it cannot, the
/// reason is an <see cref="ErrorCodes"/> value and Windows would delete it permanently.</summary>
internal sealed record RecycleCapacity(bool Fits, string? ReasonCode, long? CapacityBytes);

internal interface IRecycleBin
{
    RecycleCapacity Check(string folder, long sizeBytes);
    void Recycle(string folder);
    /// <summary>S8: sends files to the Recycle Bin in one operation (the files of an earlier export, D118).</summary>
    void RecycleFiles(IReadOnlyList<string> files);
}

/// <summary>The Windows Recycle Bin (D58). Windows recycles an item only when it is no larger
/// than the volume's maximum Recycle Bin size and the volume keeps deleted files at all;
/// otherwise it deletes the item permanently. Clipper checks that first so it can warn.</summary>
internal sealed class WindowsRecycleBin : IRecycleBin
{
    const string VolumesKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\BitBucket\Volume";

    public RecycleCapacity Check(string folder, long sizeBytes)
    {
        var volumeGuid = VolumeGuid(folder);
        if (volumeGuid is null) return new(false, ErrorCodes.RecycleBinUnavailable, null);
        using var key = Registry.CurrentUser.OpenSubKey(VolumesKey + "\\" + volumeGuid);
        if (key is null)
        {
            // Windows keeps no Recycle Bin for removable and network volumes. A fixed volume
            // without settings yet uses Windows' default size: let the shell decide, and it
            // still warns before a permanent delete (FOF_WANTNUKEWARNING).
            return IsFixed(folder) ? new(true, null, null) : new(false, ErrorCodes.RecycleBinUnavailable, null);
        }
        if (key.GetValue("NukeOnDelete") is int nuke && nuke != 0) return new(false, ErrorCodes.RecycleBinUnavailable, 0);
        if (key.GetValue("MaxCapacity") is not int maxMegabytes) return new(true, null, null);
        var capacity = (long)maxMegabytes * 1024 * 1024;
        return sizeBytes <= capacity ? new(true, null, capacity) : new(false, ErrorCodes.RecycleBinTooLarge, capacity);
    }

    public void Recycle(string folder)
    {
        var operation = new ShFileOpStruct
        {
            wFunc = FoDelete,
            // Double null-terminated list with one path.
            pFrom = Path.GetFullPath(folder).TrimEnd('\\') + "\0\0",
            // FOF_WANTNUKEWARNING stays as the last safety net: if Windows decides to delete
            // permanently anyway, it asks first instead of doing it silently.
            fFlags = FofAllowUndo | FofNoConfirmation | FofNoErrorUi | FofSilent | FofWantNukeWarning,
        };
        var result = SHFileOperationW(ref operation);
        if (result != 0 || operation.fAnyOperationsAborted)
            throw new ClipperException(ErrorCodes.ProjectDeleteBlocked, $"SHFileOperation returned 0x{result:X} (aborted: {operation.fAnyOperationsAborted}) for {folder}");
        if (Directory.Exists(folder))
            throw new ClipperException(ErrorCodes.ProjectDeleteBlocked, $"{folder} still exists after SHFileOperation");
    }

    public void RecycleFiles(IReadOnlyList<string> files)
    {
        if (files.Count == 0) return;
        var operation = new ShFileOpStruct
        {
            wFunc = FoDelete,
            pFrom = string.Join("\0", files.Select(Path.GetFullPath)) + "\0\0",
            fFlags = FofAllowUndo | FofNoConfirmation | FofNoErrorUi | FofSilent | FofWantNukeWarning,
        };
        var result = SHFileOperationW(ref operation);
        if (result != 0 || operation.fAnyOperationsAborted)
            throw new ClipperException(ErrorCodes.ExportFailed, $"SHFileOperation returned 0x{result:X} (aborted: {operation.fAnyOperationsAborted}) for {files.Count} files");
    }

    static bool IsFixed(string path)
    {
        try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(path))!).DriveType == DriveType.Fixed; }
        catch (Exception ex) when (ex is ArgumentException or IOException) { return false; }
    }

    static string? VolumeGuid(string path)
    {
        var mount = new StringBuilder(260);
        if (!GetVolumePathNameW(Path.GetFullPath(path), mount, mount.Capacity)) return null;
        var volume = new StringBuilder(64);
        if (!GetVolumeNameForVolumeMountPointW(mount.ToString(), volume, volume.Capacity)) return null;
        // \\?\Volume{GUID}\ -> {GUID}
        var text = volume.ToString();
        var start = text.IndexOf('{');
        var end = text.IndexOf('}');
        return start >= 0 && end > start ? text[start..(end + 1)] : null;
    }

    const uint FoDelete = 3;
    const ushort FofSilent = 0x0004;
    const ushort FofNoConfirmation = 0x0010;
    const ushort FofAllowUndo = 0x0040;
    const ushort FofNoErrorUi = 0x0400;
    const ushort FofWantNukeWarning = 0x4000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct ShFileOpStruct
    {
        public IntPtr hwnd;
        public uint wFunc;
        [MarshalAs(UnmanagedType.LPWStr)] public string pFrom;
        [MarshalAs(UnmanagedType.LPWStr)] public string? pTo;
        public ushort fFlags;
        [MarshalAs(UnmanagedType.Bool)] public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        [MarshalAs(UnmanagedType.LPWStr)] public string? lpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern int SHFileOperationW(ref ShFileOpStruct operation);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetVolumePathNameW(string fileName, StringBuilder volumePathName, int bufferLength);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetVolumeNameForVolumeMountPointW(string volumeMountPoint, StringBuilder volumeName, int bufferLength);
}
