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
    public const double MinDriverVersion = 572.61;

    public static GpuStatus Evaluate(string? name, long? memoryBytes, string? driverVersion, string? computeCapability)
    {
        if (string.IsNullOrWhiteSpace(name)) return GpuStatus.NotFound;
        if (!TryNumber(computeCapability, out var capability) || capability < MinComputeCapability
            || memoryBytes is null || memoryBytes < MinMemoryBytes)
            return GpuStatus.BelowFloor;
        if (!TryNumber(driverVersion, out var driver) || driver < MinDriverVersion) return GpuStatus.DriverTooOld;
        return GpuStatus.Compatible;
    }

    static bool TryNumber(string? text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
}
