using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;

namespace CrossVoiceClipper.Engine.Infrastructure.Models;

/// <summary>The global model store (D11, D66): a fixed folder under the application data.
/// A package is installed when its marker records the catalog fingerprint it was installed
/// from; files alone do not count, so a half-installed package is never taken as ready.</summary>
internal sealed class ModelStore(string root)
{
    const string MarkerFolder = "installed";

    public string Root { get; } = root;

    public string FilePath(CatalogFile file) => Path.Combine(Root, file.Path.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>L1: a program's file name on this OS («ffmpeg.exe» on Windows, «ffmpeg» on Linux).</summary>
    public static string Program(string name) => OperatingSystem.IsWindows() ? name + ".exe" : name;

    public string PythonFolder => Path.Combine(Root, "engine", "python");
    /// <summary>python-build-standalone's interpreter: «python.exe» at the top on Windows, «bin/python3» on Linux.</summary>
    public string PythonExe => OperatingSystem.IsWindows() ? Path.Combine(PythonFolder, "python.exe") : Path.Combine(PythonFolder, "bin", "python3");
    public string LlamaFolder => Path.Combine(Root, "engine", "llama");
    public string LlamaServerExe => Path.Combine(LlamaFolder, Program("llama-server"));
    public string LockFile => Path.Combine(Root, "engine", "requirements.lock");
    /// <summary>The acquisition tools (D77): FFmpeg and Deno pinned, yt-dlp updating itself.</summary>
    public string FfmpegFolder => Path.Combine(Root, "tools", "ffmpeg");
    public string FfmpegExe => Path.Combine(FfmpegFolder, Program("ffmpeg"));
    public string FfprobeExe => Path.Combine(FfmpegFolder, Program("ffprobe"));
    public string DenoFolder => Path.Combine(Root, "tools", "deno");
    public string DenoExe => Path.Combine(DenoFolder, Program("deno"));
    public string YtDlpFolder => Path.Combine(Root, "tools", "yt-dlp");
    public string YtDlpExe => Path.Combine(YtDlpFolder, Program("yt-dlp"));
    public string ImportedFolder(string id) => Path.Combine(Root, "llm", id);

    sealed record Marker(string Fingerprint, DateTimeOffset InstalledUtc, string? Detail);

    /// <summary>S9: how many times a marker's replacement is tried, 20 ms apart.</summary>
    const int MarkerAttempts = 25;

    string MarkerPath(string id) => Path.Combine(Root, MarkerFolder, id + ".json");

    public bool IsInstalled(string id, string fingerprint)
    {
        try
        {
            var path = MarkerPath(id);
            if (!File.Exists(path)) return false;
            // S9: read with delete sharing, so a marker being replaced (File.Move over it) never fails because the Models
            // page is reading it at that moment (the intermittent «a new Python means installing the packages again»).
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var marker = JsonSerializer.Deserialize<Marker>(stream);
            return marker?.Fingerprint == fingerprint;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public void MarkInstalled(string id, string fingerprint, string? detail = null)
    {
        var path = MarkerPath(id);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(new Marker(fingerprint, DateTimeOffset.UtcNow, detail)));
        // S9: Windows refuses to replace a file someone has open, even for an instant (the Models page reading markers:
        // the intermittent «a new Python means installing the packages again»), so the replacement is tried again briefly.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Move(temporary, path, overwrite: true);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException && attempt < MarkerAttempts)
            {
                Thread.Sleep(20);
            }
        }
    }

    public void ClearMarker(string id)
    {
        var path = MarkerPath(id);
        if (File.Exists(path)) File.Delete(path);
    }

    /// <summary>What the store's own files take. An imported LLM is usually a hard link to the
    /// user's file (D66): while that file still exists the data is shared, so it is not counted.</summary>
    public long UsedBytes()
    {
        if (!Directory.Exists(Root)) return 0;
        var imported = Path.Combine(Root, "llm", "imported-");
        long total = 0;
        foreach (var file in new DirectoryInfo(Root).EnumerateFiles("*", SearchOption.AllDirectories))
        {
            try
            {
                if (file.FullName.StartsWith(imported, StringComparison.OrdinalIgnoreCase) && LinkCount(file.FullName) > 1) continue;
                total += file.Length;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return total;
    }

    internal static uint LinkCount(string path)
    {
        // L1: st_nlink on Linux.
        if (!OperatingSystem.IsWindows()) return (uint)Math.Min(Platform.Posix.LinkCount(path), uint.MaxValue);
        using var handle = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return GetFileInformationByHandle(handle, out var info) ? info.NumberOfLinks : 1;
    }

    // BY_HANDLE_FILE_INFORMATION: its FILETIMEs are pairs of DWORDs, so 4-byte packing.
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    struct FileInformation
    {
        public uint FileAttributes;
        public long CreationTime, LastAccessTime, LastWriteTime;
        public uint VolumeSerialNumber, FileSizeHigh, FileSizeLow, NumberOfLinks, FileIndexHigh, FileIndexLow;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetFileInformationByHandle(SafeFileHandle file, out FileInformation information);
}
