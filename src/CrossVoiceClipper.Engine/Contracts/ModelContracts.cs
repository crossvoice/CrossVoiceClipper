namespace CrossVoiceClipper.Engine.Contracts;

/// <summary>Whether the PC's GPU can run Clipper (D61, D62, D64).</summary>
public enum GpuStatus
{
    Compatible,
    /// <summary>No NVIDIA GPU was found.</summary>
    NotFound,
    /// <summary>An NVIDIA GPU below the minimum (RTX 3070 class, 8 GB) that the engine can still run: Clipper warns and lets it
    /// work (S11.1, D174, 114 A).</summary>
    BelowFloor,
    /// <summary>A capable GPU whose driver is too old for the inference engine.</summary>
    DriverTooOld,
    /// <summary>S11.1: an NVIDIA GPU the engine cannot run at all (an architecture older than PyTorch's CUDA 12.8 build, or one that
    /// does not report it).</summary>
    Unsupported,
}

public sealed record GpuDto(string? Name, long? MemoryBytes, string? DriverVersion, string? ComputeCapability, GpuStatus Status,
    // S4: the card's UUID, which identifies it when there is more than one (D87 point 10).
    string? Uuid = null);

public enum PackageState { Missing, Waiting, Downloading, Paused, Installing, Checking, Ready, Failed }

/// <summary>One model package of the catalog: the engine parts (D63) or an audio model.</summary>
public sealed record ModelPackageDto(string Id, string Group, PackageState State, long DownloadBytes, long DoneBytes, string? ErrorCode);

public enum LlmSource { Recommended, Imported }

public sealed record LlmDto(
    string Id,
    string Name,
    string? Quantization,
    LlmSource Source,
    long SizeBytes,
    long? GpuMemoryBytes,
    PackageState State,
    long DoneBytes,
    bool Active,
    string? ErrorCode,
    bool GpuMemoryMeasured = false);

public enum LlmRuntimeState { NotLoaded, Loading, Loaded, Failed }

/// <summary>The language model's runtime; <see cref="ErrorReason"/> is a failed load's «reason» (s8.1), such as
/// «unsupported» or «memory».</summary>
public sealed record LlmRuntimeDto(LlmRuntimeState State, string? LlmId, long? GpuMemoryBytes, string? ErrorCode, string? ErrorReason = null);

/// <summary>The background download and installation (screen 22 B).</summary>
public sealed record ProvisioningDto(
    bool Running,
    bool Paused,
    long DoneBytes,
    long TotalBytes,
    DateTimeOffset? RetryAtUtc,
    string? ErrorCode,
    IReadOnlyDictionary<string, string> ErrorArgs);

/// <summary><see cref="RequiredBytes"/>: free space still needed to finish, download archives
/// included. <see cref="InstalledBytes"/>: what the engine and models take once installed.</summary>
public sealed record ModelStorageDto(string Folder, long UsedBytes, string? DriveName, long? FreeBytes, long RequiredBytes, long InstalledBytes);

/// <summary>Everything the Models page and the first-start step show.</summary>
public sealed record ModelsDto(
    GpuDto Gpu,
    ModelStorageDto Storage,
    ProvisioningDto Provisioning,
    IReadOnlyList<ModelPackageDto> Packages,
    IReadOnlyList<LlmDto> Llms,
    LlmRuntimeDto Runtime,
    bool Ready,
    // S4: every NVIDIA card, and the one chosen when more than one is compatible (54 B).
    IReadOnlyList<GpuDto>? Gpus = null,
    string? ChosenGpu = null);

/// <summary>S4: the graphics card Clipper uses, by its UUID.</summary>
public sealed record GpuChoiceRequest(string Uuid);

public sealed record LlmImportRequest(string Path);

public static class ModelGroups
{
    public const string Engine = "engine";
    public const string Audio = "audio";
    /// <summary>The acquisition tools (D77): FFmpeg, Deno and yt-dlp.</summary>
    public const string Tools = "tools";
}
