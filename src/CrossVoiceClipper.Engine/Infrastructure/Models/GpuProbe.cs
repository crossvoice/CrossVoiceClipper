using System.Diagnostics;
using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Infrastructure.Models;

internal interface IGpuProbe
{
    GpuDto Probe();
}

/// <summary>Reads the NVIDIA GPU through nvidia-smi, which the NVIDIA driver installs. It runs
/// only when the Models page or the first start asks, never per pipeline step, and gives up
/// after a few seconds if the driver does not answer.</summary>
internal sealed class NvidiaSmiProbe : IGpuProbe
{
    static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    static readonly GpuDto None = new(null, null, null, null, GpuStatus.NotFound);

    public GpuDto Probe()
    {
        var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "nvidia-smi.exe");
        if (!File.Exists(exe)) return None;
        var output = Run(exe, "name,memory.total,driver_version,compute_cap");
        if (output is not null) return Parse(output);
        // Drivers older than the compute_cap field reject the query: ask without it, so the
        // answer says the driver is too old rather than that there is no GPU.
        var legacy = Run(exe, "name,memory.total,driver_version");
        return legacy is null ? None : ParseLegacy(legacy);
    }

    /// <summary>The query's output, or null when nvidia-smi fails or does not answer in time.</summary>
    static string? Run(string exe, string fields)
    {
        try
        {
            var start = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            start.ArgumentList.Add($"--query-gpu={fields}");
            start.ArgumentList.Add("--format=csv,noheader,nounits");
            using var process = Process.Start(start)!;
            var read = process.StandardOutput.ReadToEndAsync();
            if (!process.WaitForExit(Timeout))
            {
                try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
                return null;
            }
            return process.ExitCode == 0 && read.Wait(Timeout) ? read.Result : null;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Picks the most capable GPU from nvidia-smi's CSV lines
    /// («name, MiB, driver, capability»).</summary>
    public static GpuDto Parse(string csv)
    {
        GpuDto? best = null;
        foreach (var line in csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length < 4) continue;
            var memory = Memory(parts[1]);
            var gpu = new GpuDto(parts[0], memory, parts[2], parts[3], GpuRequirement.Evaluate(parts[0], memory, parts[2], parts[3]));
            if (best is null || Rank(gpu).CompareTo(Rank(best)) > 0) best = gpu;
        }
        return best ?? None;
    }

    /// <summary>Lines without the compute capability, from an old driver.</summary>
    public static GpuDto ParseLegacy(string csv)
    {
        var parts = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(l => l.Split(',', StringSplitOptions.TrimEntries)).FirstOrDefault(p => p.Length >= 3);
        if (parts is null) return None;
        var memory = Memory(parts[1]);
        var oldDriver = !double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var driver)
            || driver < GpuRequirement.MinDriverVersion;
        return new GpuDto(parts[0], memory, parts[2], null, oldDriver ? GpuStatus.DriverTooOld : GpuStatus.BelowFloor);
    }

    static long? Memory(string mib) =>
        long.TryParse(mib, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value * 1024 * 1024 : null;

    static (int, long) Rank(GpuDto gpu) => (gpu.Status == GpuStatus.Compatible ? 1 : 0, gpu.MemoryBytes ?? 0);
}
