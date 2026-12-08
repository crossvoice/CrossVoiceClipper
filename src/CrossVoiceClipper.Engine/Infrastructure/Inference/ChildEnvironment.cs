using System.Diagnostics;

namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

/// <summary>Keeps the user's own Python and pip settings out of Clipper's engine: a PYTHONPATH
/// pointing at another torch, or PIP_USER or PIP_TARGET, would change what the engine imports
/// or where pip installs.</summary>
internal static class ChildEnvironment
{
    public static void IsolatePython(ProcessStartInfo start)
    {
        foreach (var key in start.Environment.Keys.ToList())
            if (key.StartsWith("PYTHON", StringComparison.OrdinalIgnoreCase) || key.StartsWith("PIP_", StringComparison.OrdinalIgnoreCase))
                start.Environment.Remove(key);
        start.Environment["PYTHONNOUSERSITE"] = "1";
        start.Environment["PYTHONIOENCODING"] = "utf-8";
        // L1: Windows' null device is «NUL», Linux's «/dev/null».
        start.Environment["PIP_CONFIG_FILE"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
    }

    /// <summary>L1: on Linux, CTranslate2 finds cuBLAS and cuDNN through the dynamic loader, which reads its library path
    /// only when a process starts; on Windows they are inside the torch wheel. The installed <c>nvidia/*/lib</c> folders of
    /// the engine's Python go first on <c>LD_LIBRARY_PATH</c>.</summary>
    public static void AddCudaLibraries(ProcessStartInfo start, string pythonExe)
    {
        if (OperatingSystem.IsWindows()) return;
        var folders = CudaLibraryFolders(pythonExe);
        if (folders.Count == 0) return;
        var current = start.Environment.TryGetValue("LD_LIBRARY_PATH", out var value) && !string.IsNullOrEmpty(value) ? value : null;
        start.Environment["LD_LIBRARY_PATH"] = string.Join(':', current is null ? folders : [.. folders, current]);
    }

    /// <summary>The <c>lib</c> folders of the <c>nvidia-*</c> wheels installed next to the interpreter
    /// (<c>python/bin/python3</c> → <c>python/lib/python3.*/site-packages/nvidia/*/lib</c>), in a stable order.</summary>
    internal static IReadOnlyList<string> CudaLibraryFolders(string pythonExe)
    {
        var python = Path.GetDirectoryName(Path.GetDirectoryName(pythonExe));
        var lib = python is null ? null : Path.Combine(python, "lib");
        if (lib is null || !Directory.Exists(lib)) return [];
        var result = new List<string>();
        foreach (var version in Directory.EnumerateDirectories(lib, "python3*").Order(StringComparer.Ordinal))
        {
            var nvidia = Path.Combine(version, "site-packages", "nvidia");
            if (!Directory.Exists(nvidia)) continue;
            foreach (var package in Directory.EnumerateDirectories(nvidia).Order(StringComparer.Ordinal))
            {
                var folder = Path.Combine(package, "lib");
                if (Directory.Exists(folder)) result.Add(folder);
            }
        }
        return result;
    }

    /// <summary>A log another process may still read (FileShare.ReadWrite), so a leftover handle
    /// never blocks the next attempt.</summary>
    public static StreamWriter OpenLog(string path, bool append)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var stream = new FileStream(path, append ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        return new StreamWriter(stream, new System.Text.UTF8Encoding(false)) { AutoFlush = true };
    }
}
