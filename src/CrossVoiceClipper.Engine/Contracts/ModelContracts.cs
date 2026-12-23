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
    bool GpuMemoryMeasured = false,
    // M1 (D244): on the card shown, the model does not fit whole with the inference process's room left, so part of it would stay
    // in system memory and it would run slower.
    bool SlowerOnThisCard = false,
    // M1 (D246, 174 B): the system memory the model needs, when it has such a need; this PC has less of it; the model suggested in
    // place of the recommended one on such a PC.
    long? MinSystemMemoryBytes = null,
    bool SystemMemoryShort = false,
    bool SuggestedForThisPc = false,
    // M1 (D247): it becomes active when its download ends; the active model keeps working meanwhile.
    bool ActivatesWhenReady = false,
    // M1 (D244): the catalog's recommended model; since M1 the catalog also holds an optional one, so Source alone no longer says it.
    bool Recommended = false,
    // D295 (250 A): its package brings the image reader, counted in its size.
    bool ReadsImages = false);

public enum LlmRuntimeState { NotLoaded, Loading, Loaded, Failed }

/// <summary>The language model's runtime; <see cref="ErrorReason"/> is a failed load's «reason» (s8.1), such as
/// «unsupported» or «memory».</summary>
/// <param name="PartlyInSystemMemory">M1 (D244): the loaded model keeps part of itself in system memory, so it runs slower.</param>
/// <param name="ExtraMemoryMib">M1 (D259): the extra memory the model was loaded with; null while none is loaded.</param>
public sealed record LlmRuntimeDto(LlmRuntimeState State, string? LlmId, long? GpuMemoryBytes, string? ErrorCode, string? ErrorReason = null,
    bool PartlyInSystemMemory = false, int? ExtraMemoryMib = null);

/// <summary>M1 (D259): «Memoria extra», the system memory where llama-server keeps the prompts it has already read
/// («--cache-ram», in MiB), so it does not read them again. 0 keeps none.</summary>
public static class LlmExtraMemory
{
    /// <summary>2 GB (D266): a question to the assistant makes three requests, and what is kept of them needs a little more than 1 GB.</summary>
    public const int DefaultMib = 2048;
    public static readonly IReadOnlyList<int> ChoicesMib = [0, 1024, 2048, 4096, 8192];
}

/// <summary>D283 (234 B): how many requests to the internet the assistant makes at most for a template or a question before it asks whether to go on; 0 is no limit.</summary>
public static class LlmWebRequests
{
    public const int Default = 30;
    public static readonly IReadOnlyList<int> Choices = [30, 50, 100, 200, 0];
}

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
    string? ChosenGpu = null,
    // M1 (D246): the PC's system memory, null when it cannot be read.
    long? SystemMemoryBytes = null,
    // M1 (D245, 175 A): offer the recommended model once, after an update with the 4B active.
    bool OfferRecommended = false,
    // M1 (D259, 202 A): the extra memory chosen for the language model, in MiB, and the values to choose from. A loaded model keeps
    // the one it was loaded with (LlmRuntimeDto.ExtraMemoryMib) until its next load.
    int ExtraMemoryMib = LlmExtraMemory.DefaultMib,
    IReadOnlyList<int>? ExtraMemoryChoicesMib = null,
    // D283 (234 B): the assistant's requests to the internet for a search, with the language model's options, and the values to choose from (0: no limit).
    int WebRequests = LlmWebRequests.Default,
    IReadOnlyList<int>? WebRequestsChoices = null);

/// <summary>S4: the graphics card Clipper uses, by its UUID.</summary>
public sealed record GpuChoiceRequest(string Uuid);

/// <summary>M1 (D259): the language model's extra memory, one of <see cref="LlmExtraMemory.ChoicesMib"/>.</summary>
public sealed record LlmExtraMemoryRequest(int Mib);

/// <summary>D283: the assistant's requests to the internet for a search, one of <see cref="LlmWebRequests.Choices"/>.</summary>
public sealed record LlmWebRequestsRequest(int Requests);

public sealed record LlmImportRequest(string Path);

public static class ModelGroups
{
    public const string Engine = "engine";
    public const string Audio = "audio";
    /// <summary>The acquisition tools (D77): FFmpeg, Deno and yt-dlp.</summary>
    public const string Tools = "tools";
}
