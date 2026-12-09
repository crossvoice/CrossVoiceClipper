using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>The GPU Clipper needs (D61, D62, D64): an NVIDIA card of the RTX 3070 class or newer.
/// The technical rule is compute capability 8.6 (Ampere) or later and at least 8 GB, which the
/// S1 measurement showed is enough for every stage with the LLM loaded; and a driver recent
/// enough for the CUDA 12.8 build of the inference engine (D63).
/// S11.1 (D174, 114 A): a card below that floor is warned and works; only a card the engine cannot run is refused.</summary>
public static class GpuRequirement
{
    public const double MinComputeCapability = 8.6;
    /// <summary>S11.1: the transcription asks CTranslate2 for float16, which needs compute capability 7.0 (Volta, Turing and newer;
    /// S1 report §2.6). PyTorch's CUDA 12.8 wheel reaches back to Pascal (`sm_61`), but a Pascal card could not transcribe, so it is
    /// refused rather than warned. Inferred from the libraries' documentation: no card below the floor has been run.</summary>
    public const double MinUsableComputeCapability = 7.0;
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
        if (!double.TryParse(computeCapability, NumberStyles.Float, CultureInfo.InvariantCulture, out var capability) || capability < MinUsableComputeCapability)
            return GpuStatus.Unsupported;
        if (!DriverAtLeast(driverVersion, minDriver)) return GpuStatus.DriverTooOld;
        if (capability < MinComputeCapability || memoryBytes is null || memoryBytes < MinMemoryBytes) return GpuStatus.BelowFloor;
        return GpuStatus.Compatible;
    }

    /// <summary>S11.1 (D174): whether Clipper downloads, loads and extracts on this card: a compatible one, or one below the floor
    /// with its warning.</summary>
    public static bool IsUsable(GpuStatus status) => status is GpuStatus.Compatible or GpuStatus.BelowFloor;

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
