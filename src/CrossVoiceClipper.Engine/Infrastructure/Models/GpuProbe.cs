using System.Diagnostics;
using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Infrastructure.Models;

internal interface IGpuProbe
{
    GpuDto Probe();

    /// <summary>Every NVIDIA card (S4); fakes that know one card give it alone.</summary>
    IReadOnlyList<GpuDto> ProbeAll() => [Probe()];
}

/// <summary>Reads the NVIDIA GPU through nvidia-smi, which the NVIDIA driver installs. It runs
/// only when the Models page or the first start asks, never per pipeline step, and gives up
/// after a few seconds if the driver does not answer.</summary>
internal sealed class NvidiaSmiProbe : IGpuProbe
{
    static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    static readonly GpuDto None = new(null, null, null, null, GpuStatus.NotFound);

    public GpuDto Probe() => Best(ProbeAll());

    public IReadOnlyList<GpuDto> ProbeAll()
    {
        var exe = Locate();
        if (exe is null) return [None];
        var output = Run(exe, "--query-gpu=name,memory.total,driver_version,compute_cap,uuid");
        if (output is not null) return ParseAll(output) is { Count: > 0 } all ? all : [None];
        // Drivers older than the compute_cap field reject the query: ask without it, so the
        // answer says the driver is too old rather than that there is no GPU.
        var legacy = Run(exe, "--query-gpu=name,memory.total,driver_version");
        return [legacy is null ? None : ParseLegacy(legacy)];
    }

    /// <summary>nvidia-smi, which the NVIDIA driver installs: in System32 on Windows; on Linux (L1) in <c>/usr/bin</c> or
    /// elsewhere on the <c>PATH</c>. Null when there is none.</summary>
    internal static string? Locate()
    {
        if (OperatingSystem.IsWindows())
        {
            var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "nvidia-smi.exe");
            return File.Exists(exe) ? exe : null;
        }
        var folders = new List<string> { "/usr/bin" };
        folders.AddRange((Environment.GetEnvironmentVariable("PATH") ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries).Where(Path.IsPathRooted));
        return folders.Select(f => Path.Combine(f, "nvidia-smi")).FirstOrDefault(File.Exists);
    }

    /// <summary>The CSV output of one nvidia-smi query (<paramref name="query"/> is its «--query-…=fields» argument), or
    /// null when nvidia-smi fails or does not answer in time.</summary>
    internal static string? Run(string exe, string query)
    {
        try
        {
            var start = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            start.ArgumentList.Add(query);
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
    public static GpuDto Parse(string csv) => Best(ParseAll(csv));

    /// <summary>Every card of nvidia-smi's CSV lines («name, MiB, driver, capability[, uuid]»), in its order.</summary>
    public static IReadOnlyList<GpuDto> ParseAll(string csv)
    {
        var result = new List<GpuDto>();
        foreach (var line in csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length < 4) continue;
            var memory = Memory(parts[1]);
            result.Add(new GpuDto(parts[0], memory, parts[2], parts[3], GpuRequirement.Evaluate(parts[0], memory, parts[2], parts[3]),
                parts.Length >= 5 && parts[4].Length > 0 ? parts[4] : null));
        }
        return result;
    }

    /// <summary>The most capable card: a compatible one first, then one below the floor (S11.1), then the one with the most memory.</summary>
    public static GpuDto Best(IReadOnlyList<GpuDto> gpus)
    {
        GpuDto? best = null;
        foreach (var gpu in gpus)
            if (best is null || Rank(gpu).CompareTo(Rank(best)) > 0) best = gpu;
        return best ?? None;
    }

    /// <summary>Lines without the compute capability, from an old driver.</summary>
    public static GpuDto ParseLegacy(string csv)
    {
        var parts = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(l => l.Split(',', StringSplitOptions.TrimEntries)).FirstOrDefault(p => p.Length >= 3);
        if (parts is null) return None;
        var memory = Memory(parts[1]);
        var oldDriver = !GpuRequirement.DriverAtLeast(parts[2], GpuRequirement.MinDriverVersion);
        return new GpuDto(parts[0], memory, parts[2], null, oldDriver ? GpuStatus.DriverTooOld : GpuStatus.Unsupported);
    }

    static long? Memory(string mib) =>
        long.TryParse(mib, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value * 1024 * 1024 : null;

    static (int, long) Rank(GpuDto gpu) => (gpu.Status switch { GpuStatus.Compatible => 2, GpuStatus.BelowFloor => 1, _ => 0 }, gpu.MemoryBytes ?? 0);
}
