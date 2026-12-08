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
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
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
            // without settings yet uses Windows' default size: let the shell decide; a delete it
            // would make permanent is refused by Recycle (S9), never deleted.
            return IsFixed(folder) ? new(true, null, null) : new(false, ErrorCodes.RecycleBinUnavailable, null);
        }
        if (key.GetValue("NukeOnDelete") is int nuke && nuke != 0) return new(false, ErrorCodes.RecycleBinUnavailable, 0);
        if (key.GetValue("MaxCapacity") is not int maxMegabytes) return new(true, null, null);
        var capacity = (long)maxMegabytes * 1024 * 1024;
        return sizeBytes <= capacity ? new(true, null, capacity) : new(false, ErrorCodes.RecycleBinTooLarge, capacity);
    }

    public void Recycle(string folder)
    {
        RecycleItems([folder], ErrorCodes.ProjectDeleteBlocked);
        if (Directory.Exists(folder))
            throw new ClipperException(ErrorCodes.ProjectDeleteBlocked, $"{folder} still exists after the shell's delete");
    }

    public void RecycleFiles(IReadOnlyList<string> files)
    {
        if (files.Count == 0) return;
        RecycleItems(files, ErrorCodes.ExportFailed);
    }

    /// <summary>S9: the shell's IFileOperation with no interface at all (the Host has no window, so Windows' own «delete
    /// permanently?» prompt could stay hidden behind the Desktop while the Engine waits). An item Windows would delete
    /// permanently instead of recycling is refused before it is touched (<see cref="ErrorCodes.RecycleBinUnavailable"/>),
    /// so the caller follows its own path: the project's explicit permanent delete (D58), or deleting Clipper's own copies.
    /// It runs on a thread of its own in a single-threaded apartment, as the shell expects.</summary>
    static void RecycleItems(IReadOnlyList<string> paths, string failCode)
    {
        Exception? error = null;
        var refused = new List<string>();
        var thread = new Thread(() =>
        {
            try { refused.AddRange(RecycleOnThread(paths)); }
            catch (Exception ex) { error = ex; }
        }) { IsBackground = true, Name = "Clipper recycle" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (refused.Count > 0)
            throw new ClipperException(ErrorCodes.RecycleBinUnavailable, $"Windows would delete permanently: {string.Join(", ", refused)}");
        if (error is ClipperException typed) throw typed;
        if (error is not null) throw new ClipperException(failCode, $"the shell's delete failed: {error.Message}", inner: error);
    }

    static List<string> RecycleOnThread(IReadOnlyList<string> paths)
    {
        var operation = (IFileOperation)Activator.CreateInstance(Type.GetTypeFromCLSID(FileOperationClsid, throwOnError: true)!)!;
        var sink = new PermanentDeleteGuard();
        try
        {
            operation.SetOperationFlags(FofAllowUndo | FofNoUi);
            operation.Advise(sink, out var cookie);
            try
            {
                var shellItem = typeof(IShellItem).GUID;
                foreach (var path in paths)
                {
                    var full = Path.GetFullPath(path).TrimEnd('\\');
                    var hr = SHCreateItemFromParsingName(full, IntPtr.Zero, ref shellItem, out var item);
                    if (hr != 0) throw new IOException($"{full}: SHCreateItemFromParsingName 0x{hr:X8}");
                    operation.DeleteItem(item, null);
                }
                // An item the guard refused makes PerformOperations report a cancellation: that is the answer, not a failure.
                var result = operation.PerformOperations();
                if (result != 0 && sink.Refused.Count == 0) throw new IOException($"PerformOperations 0x{result:X8}");
            }
            finally
            {
                operation.Unadvise(cookie);
            }
            operation.GetAnyOperationsAborted(out var aborted);
            if (aborted && sink.Refused.Count == 0) throw new IOException("the shell aborted the delete");
            return sink.Refused;
        }
        finally
        {
            Marshal.ReleaseComObject(operation);
        }
    }

    /// <summary>Told before each item is deleted: one without <see cref="TsfDeleteRecycleIfPossible"/> would be deleted
    /// permanently, so it is cancelled.</summary>
    [ComVisible(true)]
    sealed class PermanentDeleteGuard : IFileOperationProgressSink
    {
        public readonly List<string> Refused = [];

        public int PreDeleteItem(uint flags, IShellItem item)
        {
            if ((flags & TsfDeleteRecycleIfPossible) != 0) return 0;
            Refused.Add(DisplayName(item));
            return ErrorCancelled;
        }

        static string DisplayName(IShellItem item)
        {
            try
            {
                item.GetDisplayName(SigdnFileSysPath, out var name);
                try { return Marshal.PtrToStringUni(name) ?? "?"; }
                finally { Marshal.FreeCoTaskMem(name); }
            }
            catch (COMException) { return "?"; }
        }

        public int StartOperations() => 0;
        public int FinishOperations(int result) => 0;
        public int PreRenameItem(uint flags, IShellItem item, string? newName) => 0;
        public int PostRenameItem(uint flags, IShellItem item, string? newName, int result, IShellItem? created) => 0;
        public int PreMoveItem(uint flags, IShellItem item, IShellItem destination, string? newName) => 0;
        public int PostMoveItem(uint flags, IShellItem item, IShellItem destination, string? newName, int result, IShellItem? created) => 0;
        public int PreCopyItem(uint flags, IShellItem item, IShellItem destination, string? newName) => 0;
        public int PostCopyItem(uint flags, IShellItem item, IShellItem destination, string? newName, int result, IShellItem? created) => 0;
        public int PostDeleteItem(uint flags, IShellItem item, int result, IShellItem? created) => 0;
        public int PreNewItem(uint flags, IShellItem destination, string? newName) => 0;
        public int PostNewItem(uint flags, IShellItem destination, string? newName, string? template, uint attributes, int result, IShellItem? created) => 0;
        public int UpdateProgress(uint total, uint done) => 0;
        public int ResetTimer() => 0;
        public int PauseTimer() => 0;
        public int ResumeTimer() => 0;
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

    static readonly Guid FileOperationClsid = new("3ad05575-8857-4850-9277-11b85bdb8e09");
    const uint FofAllowUndo = 0x0040;
    // FOF_SILENT | FOF_NOCONFIRMATION | FOF_NOERRORUI | FOF_NOCONFIRMMKDIR: no interface of any kind.
    const uint FofNoUi = 0x0004 | 0x0010 | 0x0400 | 0x0200;
    const uint TsfDeleteRecycleIfPossible = 0x00000080;
    const int ErrorCancelled = unchecked((int)0x800704C7);
    const uint SigdnFileSysPath = 0x80058000;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    static extern int SHCreateItemFromParsingName(string path, IntPtr bindContext, ref Guid riid, out IShellItem item);

    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IShellItem
    {
        void BindToHandler(IntPtr bindContext, ref Guid handler, ref Guid riid, out IntPtr result);
        void GetParent(out IShellItem parent);
        void GetDisplayName(uint form, out IntPtr name);
        void GetAttributes(uint mask, out uint attributes);
        void Compare(IShellItem other, uint hint, out int order);
    }

    [ComImport, Guid("04b0f1a7-9490-44bc-96e1-4296a31252e2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IFileOperationProgressSink
    {
        [PreserveSig] int StartOperations();
        [PreserveSig] int FinishOperations(int result);
        [PreserveSig] int PreRenameItem(uint flags, IShellItem item, [MarshalAs(UnmanagedType.LPWStr)] string? newName);
        [PreserveSig] int PostRenameItem(uint flags, IShellItem item, [MarshalAs(UnmanagedType.LPWStr)] string? newName, int result, IShellItem? created);
        [PreserveSig] int PreMoveItem(uint flags, IShellItem item, IShellItem destination, [MarshalAs(UnmanagedType.LPWStr)] string? newName);
        [PreserveSig] int PostMoveItem(uint flags, IShellItem item, IShellItem destination, [MarshalAs(UnmanagedType.LPWStr)] string? newName, int result, IShellItem? created);
        [PreserveSig] int PreCopyItem(uint flags, IShellItem item, IShellItem destination, [MarshalAs(UnmanagedType.LPWStr)] string? newName);
        [PreserveSig] int PostCopyItem(uint flags, IShellItem item, IShellItem destination, [MarshalAs(UnmanagedType.LPWStr)] string? newName, int result, IShellItem? created);
        [PreserveSig] int PreDeleteItem(uint flags, IShellItem item);
        [PreserveSig] int PostDeleteItem(uint flags, IShellItem item, int result, IShellItem? created);
        [PreserveSig] int PreNewItem(uint flags, IShellItem destination, [MarshalAs(UnmanagedType.LPWStr)] string? newName);
        [PreserveSig] int PostNewItem(uint flags, IShellItem destination, [MarshalAs(UnmanagedType.LPWStr)] string? newName,
            [MarshalAs(UnmanagedType.LPWStr)] string? template, uint attributes, int result, IShellItem? created);
        [PreserveSig] int UpdateProgress(uint total, uint done);
        [PreserveSig] int ResetTimer();
        [PreserveSig] int PauseTimer();
        [PreserveSig] int ResumeTimer();
    }

    [ComImport, Guid("947aab5f-0a5c-4c13-b4d6-4bf7836fc9f8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileOperation
    {
        void Advise(IFileOperationProgressSink sink, out uint cookie);
        void Unadvise(uint cookie);
        void SetOperationFlags(uint flags);
        void SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)] string message);
        void SetProgressDialog(IntPtr dialog);
        void SetProperties(IntPtr properties);
        void SetOwnerWindow(IntPtr owner);
        void ApplyPropertiesToItem(IShellItem item);
        void ApplyPropertiesToItems([MarshalAs(UnmanagedType.IUnknown)] object items);
        void RenameItem(IShellItem item, [MarshalAs(UnmanagedType.LPWStr)] string newName, IFileOperationProgressSink? sink);
        void RenameItems([MarshalAs(UnmanagedType.IUnknown)] object items, [MarshalAs(UnmanagedType.LPWStr)] string newName);
        void MoveItem(IShellItem item, IShellItem destination, [MarshalAs(UnmanagedType.LPWStr)] string? newName, IFileOperationProgressSink? sink);
        void MoveItems([MarshalAs(UnmanagedType.IUnknown)] object items, IShellItem destination);
        void CopyItem(IShellItem item, IShellItem destination, [MarshalAs(UnmanagedType.LPWStr)] string? newName, IFileOperationProgressSink? sink);
        void CopyItems([MarshalAs(UnmanagedType.IUnknown)] object items, IShellItem destination);
        void DeleteItem(IShellItem item, IFileOperationProgressSink? sink);
        void DeleteItems([MarshalAs(UnmanagedType.IUnknown)] object items);
        void NewItem(IShellItem destination, uint attributes, [MarshalAs(UnmanagedType.LPWStr)] string name,
            [MarshalAs(UnmanagedType.LPWStr)] string? template, IFileOperationProgressSink? sink);
        [PreserveSig] int PerformOperations();
        void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)] out bool aborted);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetVolumePathNameW(string fileName, StringBuilder volumePathName, int bufferLength);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetVolumeNameForVolumeMountPointW(string volumeMountPoint, StringBuilder volumeName, int bufferLength);
}
