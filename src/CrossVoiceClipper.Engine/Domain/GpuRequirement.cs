using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>The GPU Clipper needs (D61, D62, D64): an NVIDIA card of the RTX 3070 class or newer.
/// The technical rule is compute capability 8.6 (Ampere) or later and at least 8 GB, which the
/// S1 measurement showed is enough for every stage with the LLM loaded; and a driver recent
/// enough for the CUDA 12.8 build of the inference engine (D63).</summary>
public static class GpuRequirement
{
    public const double MinComputeCapability = 8.6;
    /// <summary>8 GB cards report 8 GiB minus a little; 7.5 GiB keeps them in.</summary>
    public const long MinMemoryBytes = 7_516_192_768;
    /// <summary>NVIDIA's minimum Windows driver for CUDA 12.8 Update 1.</summary>
    public const string MinWindowsDriver = "572.61";
    /// <summary>L1: NVIDIA's minimum Linux driver for CUDA 12.8 Update 1. Linux drivers are numbered in three parts.</summary>
    public const string MinLinuxDriver = "570.124.06";

    /// <summary>The minimum driver on this OS.</summary>
    public static string MinDriverVersion => OperatingSystem.IsWindows() ? MinWindowsDriver : MinLinuxDriver;

    public static GpuStatus Evaluate(string? name, long? memoryBytes, string? driverVersion, string? computeCapability) =>
        Evaluate(name, memoryBytes, driverVersion, computeCapability, MinDriverVersion);

    public static GpuStatus Evaluate(string? name, long? memoryBytes, string? driverVersion, string? computeCapability, string minDriver)
    {
        if (string.IsNullOrWhiteSpace(name)) return GpuStatus.NotFound;
        if (!double.TryParse(computeCapability, NumberStyles.Float, CultureInfo.InvariantCulture, out var capability) || capability < MinComputeCapability
            || memoryBytes is null || memoryBytes < MinMemoryBytes)
            return GpuStatus.BelowFloor;
        if (!DriverAtLeast(driverVersion, minDriver)) return GpuStatus.DriverTooOld;
        return GpuStatus.Compatible;
    }

    /// <summary>True when <paramref name="driver"/> is <paramref name="min"/> or later, compared part by part as numbers
    /// («581.08» after «572.61»; «570.124.06» after «570.26»). A version that does not read as numbers is not.</summary>
    public static bool DriverAtLeast(string? driver, string min)
    {
        if (!TryParts(driver, out var have) || !TryParts(min, out var need)) return false;
        for (var i = 0; i < Math.Max(have.Length, need.Length); i++)
        {
            var a = i < have.Length ? have[i] : 0;
            var b = i < need.Length ? need[i] : 0;
            if (a != b) return a > b;
        }
        return true;
    }

    static bool TryParts(string? version, out int[] parts)
    {
        parts = [];
        if (string.IsNullOrWhiteSpace(version)) return false;
        var texts = version.Trim().Split('.');
        var values = new int[texts.Length];
        for (var i = 0; i < texts.Length; i++)
            if (!int.TryParse(texts[i], NumberStyles.None, CultureInfo.InvariantCulture, out values[i])) return false;
        parts = values;
        return true;
    }
}
