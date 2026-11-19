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

    public string PythonFolder => Path.Combine(Root, "engine", "python");
    public string PythonExe => Path.Combine(PythonFolder, "python.exe");
    public string LlamaFolder => Path.Combine(Root, "engine", "llama");
    public string LlamaServerExe => Path.Combine(LlamaFolder, "llama-server.exe");
    public string LockFile => Path.Combine(Root, "engine", "requirements.lock");
    /// <summary>The acquisition tools (D77): FFmpeg and Deno pinned, yt-dlp updating itself.</summary>
    public string FfmpegFolder => Path.Combine(Root, "tools", "ffmpeg");
    public string FfmpegExe => Path.Combine(FfmpegFolder, "ffmpeg.exe");
    public string FfprobeExe => Path.Combine(FfmpegFolder, "ffprobe.exe");
    public string DenoFolder => Path.Combine(Root, "tools", "deno");
    public string DenoExe => Path.Combine(DenoFolder, "deno.exe");
    public string YtDlpFolder => Path.Combine(Root, "tools", "yt-dlp");
    public string YtDlpExe => Path.Combine(YtDlpFolder, "yt-dlp.exe");
    public string ImportedFolder(string id) => Path.Combine(Root, "llm", id);

    sealed record Marker(string Fingerprint, DateTimeOffset InstalledUtc, string? Detail);

    string MarkerPath(string id) => Path.Combine(Root, MarkerFolder, id + ".json");

    public bool IsInstalled(string id, string fingerprint)
    {
        try
        {
            var path = MarkerPath(id);
            if (!File.Exists(path)) return false;
            var marker = JsonSerializer.Deserialize<Marker>(File.ReadAllText(path));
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
        File.Move(temporary, path, overwrite: true);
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
