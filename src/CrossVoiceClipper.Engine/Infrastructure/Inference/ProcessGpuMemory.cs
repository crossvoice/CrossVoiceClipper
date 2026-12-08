using System.Diagnostics;
using System.Globalization;
using System.Runtime.Versioning;
using CrossVoiceClipper.Engine.Infrastructure.Models;

namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

/// <summary>GPU memory a process uses. On Windows, from its «GPU Process Memory» counters (the figure Task Manager shows),
/// which work for any GPU API. On Linux (L1), from nvidia-smi's list of compute processes, where the driver reports each
/// process's memory; null when the process is not listed there.</summary>
internal static class ProcessGpuMemory
{
    public static long? Read(int processId) => OperatingSystem.IsWindows() ? ReadCounters(processId) : ReadNvidiaSmi(processId);

    [SupportedOSPlatform("windows")]
    static long? ReadCounters(int processId)
    {
        try
        {
            var category = new PerformanceCounterCategory("GPU Process Memory");
            long total = 0;
            var found = false;
            foreach (var instance in category.GetInstanceNames().Where(n => n.StartsWith($"pid_{processId}_", StringComparison.Ordinal)))
            {
                using var dedicated = new PerformanceCounter("GPU Process Memory", "Dedicated Usage", instance, true);
                total += dedicated.RawValue;
                found = true;
            }
            return found ? total : null;
        }
        catch (Exception ex) when (ex is InvalidOperationException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    static long? ReadNvidiaSmi(int processId)
    {
        var exe = NvidiaSmiProbe.Locate();
        if (exe is null) return null;
        var output = NvidiaSmiProbe.Run(exe, "--query-compute-apps=pid,used_memory");
        return output is null ? null : ParseComputeApps(output, processId);
    }

    /// <summary>The memory of <paramref name="processId"/> in nvidia-smi's «pid, MiB» lines, summed over the cards it uses.</summary>
    internal static long? ParseComputeApps(string csv, int processId)
    {
        long total = 0;
        var found = false;
        foreach (var line in csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length < 2 || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var pid) || pid != processId) continue;
            if (!long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var mib)) continue;
            total += mib * 1024 * 1024;
            found = true;
        }
        return found ? total : null;
    }
}
