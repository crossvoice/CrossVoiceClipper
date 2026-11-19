namespace CrossVoiceClipper.Engine.Contracts;

/// <summary>What a source is (D25): a local file, a folder of files, or one YouTube or Twitch video.</summary>
public enum SourceKind { File, Folder, Link }

/// <summary>Where one file of a source is in its acquisition (S3): links download, every file is
/// copied as lossless audio into the project (D76), and its language is detected (D18) before it
/// is ready for preparation (S4).</summary>
public enum SourceItemState
{
    /// <summary>Queued: it starts when the project is open and the items before it are done.</summary>
    Waiting,
    Downloading,
    Copying,
    DetectingLanguage,
    /// <summary>Copied, but the audio models are not installed yet, so its language waits (sheet case 4).</summary>
    WaitingForModels,
    Ready,
    Failed,
    /// <summary>A file of a folder whose audio is already in the project. Its row is kept, hidden, so
    /// watching the folder does not add it again; it is never listed.</summary>
    Duplicate,
}

/// <summary>A file's language (D18). <see cref="Code"/> is a Whisper language code, or null while it
/// is not known. A language chosen by hand is never replaced by detection.</summary>
public sealed record SourceLanguageDto(string? Code, bool Manual, bool Doubtful, int Agreeing, int Counted);

public sealed record SourceItemDto(
    Guid Id,
    string Name,
    // Inside a folder source, the file's path relative to the folder.
    string? RelativePath,
    long? DurationMs,
    SourceItemState State,
    // 0–100 while it downloads or copies.
    int? ProgressPercent,
    string? ErrorCode,
    IReadOnlyDictionary<string, string> ErrorArgs,
    SourceLanguageDto Language,
    long AudioBytes,
    // The project's audio copy (48 kHz mono FLAC), for preview; null until copied.
    string? AudioPath,
    // Added by watching its folder after the source was added (D78).
    bool AddedByWatch,
    // S4: its preparation (53 A), with the percent while it runs and the code when it failed.
    PreparationState Preparation = PreparationState.NotReady,
    int? PreparationPercent = null,
    string? PreparationErrorCode = null,
    // S4: the characters heard in it once prepared (53 A).
    ItemVoicesDto? Voices = null);

/// <summary>A range inside a single-file or link source, in milliseconds.</summary>
public sealed record SourceRangeDto(long StartMs, long EndMs);

public sealed record SourceDto(
    Guid Id,
    SourceKind Kind,
    string Name,
    // Provenance only, never identity: the original file or folder path, or the link.
    string Origin,
    DateTimeOffset AddedUtc,
    IReadOnlyList<SourceItemDto> Items,
    SourceRangeDto? Range,
    // The source's own language: the one its files share, null when they differ or are
    // not known yet; LanguageManual when chosen by hand for the whole source.
    string? Language,
    bool LanguageManual,
    bool LanguageMixed,
    // A watched folder that cannot be reached right now (sheet case 5).
    bool OriginUnavailable,
    long AudioBytes);

public sealed record ProjectSourcesDto(
    Guid ProjectId,
    IReadOnlyList<SourceDto> Sources,
    long AudioBytes,
    long? DurationMs,
    // FFmpeg, Deno and yt-dlp are installed (D77); until then nothing is copied.
    bool ToolsReady,
    // The audio models are installed, so languages can be detected.
    bool LanguageModelsReady,
    // A page condition (sheet case 7), such as a full disk; null when there is none.
    string? BlockingCode,
    IReadOnlyDictionary<string, string> BlockingArgs);

public sealed record SourceAddRequest(SourceKind Kind, IReadOnlyList<string>? Paths, string? Url);

/// <summary>The sources an add created, and the dropped paths that are not video or audio files.</summary>
public sealed record SourcesAddedDto(ProjectSourcesDto Sources, IReadOnlyList<Guid> Added, IReadOnlyList<string> Skipped);

public sealed record LinkCheckRequest(string Url);

/// <summary>What a link is before it is added (42 A). A refused link carries the reason
/// (<see cref="ErrorCodes"/>) and is never downloaded.</summary>
public sealed record LinkCheckDto(
    string Url,
    bool Accepted,
    string? RefusalCode,
    string? Title,
    string? Uploader,
    string? Site,
    long? DurationMs,
    long? AudioBytesEstimate);

/// <summary>A hand choice of language: for the whole source, or for one of its files. A null
/// language goes back to the detected one.</summary>
public sealed record SourceLanguageRequest(string? Language, Guid? ItemId);

/// <summary>A null start and end mean the whole content.</summary>
public sealed record SourceRangeRequest(long? StartMs, long? EndMs);

/// <summary>The loudness of a file's audio copy, for the preview's waveform (43 A): one value per
/// bin, 0–1.</summary>
public sealed record WaveformDto(long DurationMs, IReadOnlyList<float> Peaks);

/// <summary>The languages Whisper detects and transcribes (faster-whisper 1.2.1, large-v3-turbo).</summary>
public static class SourceLanguages
{
    public static readonly IReadOnlyList<string> Codes =
    [
        "af", "am", "ar", "as", "az", "ba", "be", "bg", "bn", "bo", "br", "bs", "ca", "cs", "cy", "da", "de", "el", "en", "es",
        "et", "eu", "fa", "fi", "fo", "fr", "gl", "gu", "ha", "haw", "he", "hi", "hr", "ht", "hu", "hy", "id", "is", "it", "ja",
        "jw", "ka", "kk", "km", "kn", "ko", "la", "lb", "ln", "lo", "lt", "lv", "mg", "mi", "mk", "ml", "mn", "mr", "ms", "mt",
        "my", "ne", "nl", "nn", "no", "oc", "pa", "pl", "ps", "pt", "ro", "ru", "sa", "sd", "si", "sk", "sl", "sn", "so", "sq",
        "sr", "su", "sv", "sw", "ta", "te", "tg", "th", "tk", "tl", "tr", "tt", "uk", "ur", "uz", "vi", "yi", "yo", "zh", "yue",
    ];

    public static bool IsSupported(string? code) => code is not null && Codes.Contains(code);
}
