namespace CrossVoiceClipper.Engine.Contracts;

/// <summary>Where a file is in its extraction (S5, screen 61 A): its four stages are Preparar (S4's
/// preparation with the special sounds), Clasificar, Limpiar ruido and Publicar.</summary>
public enum ExtractionStage
{
    /// <summary>Not prepared yet, or its preparation is running.</summary>
    Preparing,
    /// <summary>Prepared; waiting for its turn, or for «Extraer».</summary>
    Queued,
    Classifying,
    Cleaning,
    Publishing,
    Done,
    Failed,
}

/// <summary>A project's extraction (D98): never started, running, paused, or with nothing left to do.</summary>
public enum ExtractionRun
{
    /// <summary>«Extraer» was never pressed, or it was cancelled.</summary>
    Stopped,
    Running,
    Paused,
}

public enum ClipKind
{
    Speech,
    /// <summary>A special sound (D35, D96): laughter, a scream, crying or whimpering, a sigh or effort.</summary>
    Sound,
}

public enum ClipState
{
    /// <summary>Passed every control and published by itself (D24).</summary>
    Published,
    /// <summary>Doubtful: it waits in the Library with its reasons; edited in S7 (D106).</summary>
    Pending,
}

/// <summary>Why a clip is pending (D24, D102), as «Cómo se decidió» shows it.</summary>
public static class ClipReasons
{
    /// <summary>Its voice is doubtful, or its character was removed.</summary>
    public const string Voice = "voice";
    /// <summary>The verification did not confirm its category.</summary>
    public const string Category = "category";
    /// <summary>Classification failed, so it has no category.</summary>
    public const string Uncategorized = "uncategorized";
    /// <summary>A word of another part lies right against an edge.</summary>
    public const string Edges = "edges";
    /// <summary>The transcription of its words is not confident.</summary>
    public const string Transcription = "transcription";
    /// <summary>Music or effects behind it that were not cleaned, or its voice changed after cleaning.</summary>
    public const string Background = "background";
    /// <summary>Longer than the duration limit (D19).</summary>
    public const string TooLong = "tooLong";
    /// <summary>A special sound whose character is only proposed by its context (D102).</summary>
    public const string SoundWho = "soundWho";
    /// <summary>A special sound of a group that does not publish by itself (D102: only laughter and screams).</summary>
    public const string SoundGroup = "soundGroup";

    public static readonly IReadOnlyList<string> All = [Voice, Category, Uncategorized, Edges, Transcription, Background, TooLong, SoundWho, SoundGroup];
}

/// <summary>One file of the extraction queue (61 A).</summary>
public sealed record ExtractionItemDto(
    Guid ItemId,
    Guid SourceId,
    string Name,
    string SourceName,
    ExtractionStage Stage,
    // The running stage's progress, 0–100; null when no stage runs.
    int? Percent,
    int Published,
    int Pending,
    // A typed error code when it failed.
    string? Error,
    // Added by a watched folder after «Extraer» (61 A's «nuevo»).
    bool New,
    // The local model's responses kept for it in this session (the «Modelo local» box).
    int ModelResponses = 0);

/// <summary>What the local language model is doing for the file being extracted (the «Modelo local» box).</summary>
public enum ModelActivity
{
    Idle,
    Loading,
    Classifying,
    Checking,
    Translating,
}

public enum ModelResponseKind
{
    /// <summary>A proposal: each line's category, or none, with its reason.</summary>
    Classification,
    /// <summary>A check: whether each categorized part fits its category's definition.</summary>
    Check,
    /// <summary>An answer that did not fit what was asked; it is asked again.</summary>
    Retry,
}

/// <summary>One line of a response, as the model answered it: the fragment, its category (null for none),
/// for a check whether it fits, and the model's literal reason (in English).</summary>
public sealed record ModelLineDto(string Fragment, string? CategoryId, string? CategoryName, bool? Fits, string Reason);

/// <summary>One finished response of the local model: a classification of group <see cref="Batch"/> of
/// <see cref="Batches"/>, a check (numbered from 1 per file) or a retry, on attempt <see cref="Attempt"/> of 3;
/// <see cref="OneByOne"/> when a group that never fitted is asked line by line.</summary>
public sealed record ModelResponseDto(int Sequence, ModelResponseKind Kind, int Batch, int Batches, int Attempt, bool OneByOne, IReadOnlyList<ModelLineDto> Lines);

/// <summary>The «Modelo local» box of a file: the model's activity and its latest responses, kept in memory
/// while the Clipper runs (the prototype's model console); <see cref="Trimmed"/> when older ones were dropped.</summary>
public sealed record ExtractionConsoleDto(Guid ProjectId, Guid ItemId, ModelActivity Activity, bool Trimmed, IReadOnlyList<ModelResponseDto> Responses);

/// <summary>The Extraction tab (61 A): whether it runs, the totals and every file. <see cref="CanStart"/> is
/// false until one file is prepared and one character recognized (README point 1).</summary>
public sealed record ExtractionDto(
    Guid ProjectId,
    ExtractionRun Run,
    bool CanStart,
    // Why «Extraer» is not possible yet: "noPrepared", "noVoices", "noModels", "noGpu", or null.
    string? Blocked,
    int Prepared,
    int Extracted,
    int Published,
    int Pending,
    // Estimated seconds left for the files still to extract; null when unknown.
    double? SecondsLeft,
    // Recognized characters with their learning meter, for the «before Extraer» panel.
    IReadOnlyList<ExtractionVoiceDto> Voices,
    int ActiveCategories,
    bool NoiseReduction,
    IReadOnlyList<ExtractionItemDto> Items);

public sealed record ExtractionVoiceDto(Guid Id, string Name, int References, double? Learning, bool Recognized);

/// <summary>A clip as the Library (62 A) shows it.</summary>
public sealed record ClipDto(
    string Id,
    Guid ItemId,
    string ItemName,
    string SourceName,
    ClipKind Kind,
    long StartMs,
    long EndMs,
    string Text,
    string? Translation,
    Guid? VoiceId,
    string? VoiceName,
    bool VoiceProposed,
    string? CategoryId,
    string? CategoryName,
    string? SoundGroup,
    ClipState State,
    IReadOnlyList<string> Reasons,
    // The model that classified it (speech) or detected it (a special sound).
    string Model,
    bool Cleaned,
    long DurationMs,
    DateTimeOffset CreatedUtc);

public sealed record ClipLibraryDto(Guid ProjectId, int Total, int Published, int Pending, IReadOnlyList<ClipDto> Clips,
    IReadOnlyList<ClipOptionDto> Voices, IReadOnlyList<ClipOptionDto> Categories);

public sealed record ClipOptionDto(string Id, string Name, int Count);
