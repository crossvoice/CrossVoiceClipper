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
        start.Environment["PIP_CONFIG_FILE"] = "NUL";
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
