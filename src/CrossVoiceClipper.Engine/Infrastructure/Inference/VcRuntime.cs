using System.Diagnostics;

namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

/// <summary>The Microsoft Visual C++ runtime for the Windows engine. torch, CTranslate2, ONNX Runtime and llama.cpp import
/// <c>msvcp140.dll</c> and <c>vcomp140.dll</c>, which Windows does not include and the engine's downloads do not carry. The
/// program ships them in its <c>vcruntime</c> folder (<c>tools/release/Copy-VcRuntime.ps1</c>), and they are copied next to
/// <c>python.exe</c> and <c>llama-server.exe</c> before those start: an executable's own folder is searched first, also for
/// the libraries Python's extension modules load. An engine installed by an earlier version gets them on its next start.</summary>
internal static class VcRuntime
{
    /// <summary>The program's copy, beside the Host; absent in a development build, where nothing is placed.</summary>
    public static string Source => Path.Combine(AppContext.BaseDirectory, "vcruntime");

    /// <summary>Copies each runtime DLL next to <paramref name="executable"/> when it is missing there or has an older file
    /// version (the embedded Python carries an older <c>vcruntime140.dll</c>). Windows only; a failure leaves the engine as
    /// it was, and its own start reports what is missing.</summary>
    public static void PlaceNextTo(string executable, string? source = null)
    {
        if (!OperatingSystem.IsWindows()) return;
        source ??= Source;
        var target = Path.GetDirectoryName(executable);
        if (target is null || !Directory.Exists(source) || !Directory.Exists(target)) return;
        foreach (var file in Directory.EnumerateFiles(source, "*.dll"))
        {
            var destination = Path.Combine(target, Path.GetFileName(file));
            try
            {
                if (File.Exists(destination) && !Older(destination, file)) continue;
                var temporary = destination + ".new";
                File.Copy(file, temporary, overwrite: true);
                File.Move(temporary, destination, overwrite: true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // In use by a running engine: it already has a runtime, and the next start tries again.
            }
        }
    }

    /// <summary>Whether <paramref name="existing"/>'s file version is lower than <paramref name="shipped"/>'s; a file without
    /// a readable version counts as older, unless it is the same size and bytes.</summary>
    internal static bool Older(string existing, string shipped)
    {
        var have = Version(existing);
        var ours = Version(shipped);
        if (have is not null && ours is not null) return have < ours;
        return !File.ReadAllBytes(existing).AsSpan().SequenceEqual(File.ReadAllBytes(shipped));
    }

    static Version? Version(string path)
    {
        var info = FileVersionInfo.GetVersionInfo(path);
        return info.FileMajorPart == 0 && info.FileMinorPart == 0 && info.FileBuildPart == 0 && info.FilePrivatePart == 0
            ? null : new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart, info.FilePrivatePart);
    }
}
