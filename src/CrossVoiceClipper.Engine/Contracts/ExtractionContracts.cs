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
    /// <summary>Rejected by the user (D108): kept with its audio in «Rechazados», never exported, and never
    /// created again by an extraction.</summary>
    Rejected,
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
    /// <summary>N2: a composed line, which waits until it is listened to (D212).</summary>
    public const string Composed = "composed";

    public static readonly IReadOnlyList<string> All = [Voice, Category, Uncategorized, Edges, Transcription, Background, TooLong, SoundWho, SoundGroup, Composed];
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
/// while the Clipper runs (the prototype's model console); <see cref="Trimmed"/> when older ones were dropped. S9: a file not
/// stored yet keeps them across a restart, and <see cref="Restored"/> says how many of the first came from before it.</summary>
public sealed record ExtractionConsoleDto(Guid ProjectId, Guid ItemId, ModelActivity Activity, bool Trimmed, IReadOnlyList<ModelResponseDto> Responses,
    int Restored = 0);

/// <summary>The Extraction tab (61 A): whether it runs, the totals and every file. <see cref="CanStart"/> is
/// false until one file is prepared and one character recognized (README point 1).</summary>
public sealed record ExtractionDto(
    Guid ProjectId,
    ExtractionRun Run,
    bool CanStart,
    // Why «Extraer» is not possible yet: "noPrepared", "noVoices", "noModels", "noGpu", or null. Or (s8.1) why the
    // active language model did not load, "llmUnsupported", "llmMemory" or "llmFailed": the queue paused, and
    // «Extraer» and «Reanudar» try it again, so CanStart stays true.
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
    IReadOnlyList<ExtractionItemDto> Items,
    // N2: the automatic composition after the files (155 A); null when the project has no characters.
    CompositionDto? Composition = null,
    // D220: seconds the queue spent working since «Extraer» (files and composed lines; pauses and time with Clipper closed do not count).
    double SecondsWorked = 0,
    // M2 (178 B): the project's work (its sources' copying and preparation, and the extraction) is paused by «Pausar» in the banner;
    // the files the project uses (shown, not excluded) and whether any of them is still to be copied or prepared.
    bool WorkPaused = false,
    int Files = 0,
    bool SourcesBusy = false,
    // D296: whether the active language model translates the clips into Clipper's language; the page says that it is done only then.
    bool Translates = true);

/// <summary>A character of the project; <c>Progress</c> is <see cref="VoiceDto.Progress"/>, 1 with enough answers or a whole source of theirs.</summary>
public sealed record ExtractionVoiceDto(Guid Id, string Name, int References, double? Progress, bool Recognized,
    // D228: the character's published clips, for the «Clips publicados» tile (166 A).
    int Published = 0);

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
    DateTimeOffset CreatedUtc,
    // S7: the user approved, edited or rejected it (D112 point 9); no extraction or reclassification changes it.
    bool Reviewed = false,
    // S7: pending and classified with another model or an older text of its category (D22, D70, D83).
    bool Due = false,
    // S7: how many saved changes «Deshacer» can take back (D112 point 10).
    int UndoSteps = 0,
    // N2: a composed line (D212), kept apart from real clips and always marked; it has no file of its own (ItemId is empty, its
    // edges are 0 and its duration), and its pieces say where each part comes from.
    bool Composed = false,
    IReadOnlyList<ComposedPieceDto>? Pieces = null,
    ComposedOrigin? Origin = null,
    // D241: the language model's reason for its category and its check's, in the model's words (English); null when none was kept.
    string? ModelReason = null,
    string? CheckReason = null);

/// <summary>The Library: <see cref="Total"/> counts published and pending clips; rejected ones are counted apart
/// (D108). <see cref="Due"/> pending clips can be reclassified (D22); <see cref="Reclassifying"/> while it runs.</summary>
public sealed record ClipLibraryDto(Guid ProjectId, int Total, int Published, int Pending, IReadOnlyList<ClipDto> Clips,
    IReadOnlyList<ClipOptionDto> Voices, IReadOnlyList<ClipOptionDto> Categories,
    int Rejected = 0,
    int Due = 0,
    ReclassifyProgressDto? Reclassifying = null,
    // The editor's choices: every character of the project, and the active categories with their kind.
    IReadOnlyList<ClipOptionDto>? CharacterChoices = null,
    IReadOnlyList<ClipCategoryChoiceDto>? CategoryChoices = null,
    // The active language model's name, which reclassification uses.
    string? ActiveModel = null,
    // Why the Library has due clips: the models that classified them, and the categories whose text changed.
    IReadOnlyList<string>? DueModels = null,
    IReadOnlyList<string>? DueCategories = null,
    // The clip duration limit (D19), so the editor keeps every fragment within it.
    long MaxClipMs = 10_000,
    // N2: composed clips that are not rejected (156 A's «Compuestas»); the counts above include them.
    int Composed = 0,
    // D231: the count of «clips.changed» this read already includes; an event with this revision or an older one needs no new read.
    long Revision = 0,
    // M2: a read «since» a revision the Engine still remembers answers only what changed after it (Partial). Clips then holds the changed
    // clips as they are now. Every clip of ChangedItems' files is in it (a shown real clip of those files that is missing is gone); a shown
    // clip whose id is in ChangedClips and is missing is gone; with ChangedComposed, Clips holds every composed clip. Counters and choices
    // are the whole Library's. A client keeps a shown clip's place when it comes again, puts new real clips first (they are the newest) and
    // composed ones last, as a whole read orders them.
    bool Partial = false,
    IReadOnlyList<Guid>? ChangedItems = null,
    IReadOnlyList<string>? ChangedClips = null,
    bool ChangedComposed = false,
    // 227 A: the project's order of the Library's table; null (or no column) is «Más recientes primero», the order of Clips.
    LibraryOrderDto? Order = null,
    // D318: clips lose the room's echo as they are cut now, so the editor plays a draft and its context without it.
    bool RemovesEcho = false);

/// <summary>227 A: the columns of the Library's table that order it.</summary>
public static class LibraryColumns
{
    /// <summary>By the clip's words; sounds without words go after them, by their group's name.</summary>
    public const string Clip = "clip";
    /// <summary>By the character's name.</summary>
    public const string Character = "character";
    /// <summary>By the category's name.</summary>
    public const string Category = "category";
    /// <summary>Doubtful clips first, together by their first reason, then the published ones, then the rejected ones.</summary>
    public const string State = "state";

    public static readonly IReadOnlyList<string> All = [Clip, Character, Category, State];
}

/// <summary>227 A: how a project orders its Library: a column of <see cref="LibraryColumns"/> and its direction, or no column for
/// «Más recientes primero». Kept in the project, so both clients show the same order and it stays after Clipper closes.</summary>
public sealed record LibraryOrderDto(string? Column = null, bool Descending = false);

public sealed record ClipOptionDto(string Id, string Name, int Count);

/// <summary>An active category the editor offers, with its kind (CategoryKinds) so a clip only gets one that fits.</summary>
public sealed record ClipCategoryChoiceDto(string Id, string Name, string Kind);

/// <summary>Reclassification's progress (D22): <see cref="Done"/> of <see cref="Total"/> clips.</summary>
public sealed record ReclassifyProgressDto(int Done, int Total);

/// <summary>One fragment of a saved clip: its character and category.</summary>
public sealed record ClipFragmentRequest(Guid? VoiceId, string? CategoryId);

/// <summary>A clip's draft as the editor saves it (71 A, D112): its edges in milliseconds of the audio copy, the
/// cut marks inside them, one fragment per piece, and the next clip to join, if any. Saving approves it.</summary>
public sealed record ClipSaveRequest(long StartMs, long EndMs, IReadOnlyList<long>? Cuts, IReadOnlyList<ClipFragmentRequest> Fragments, string? JoinNext);

/// <summary>D251 (180 A): whether the project evens out its clips' loudness, and the gain in dB this clip is played and exported with
/// (0 when it is not levelled). The clip's audio already carries it; context audio is played with it too.</summary>
public sealed record ClipLevelDto(bool Levelled, double GainDb);

/// <summary>What a save, rejection, recovery or undo left: the Library as it is now and the clips it produced. D231: when the decision
/// kept the same clips (<see cref="Partial"/>), <see cref="ClipLibraryDto.Clips"/> holds only those clips, as they are now, and every other
/// field is the whole Library's; the client puts them in place of its own. Otherwise it is the whole Library.</summary>
public sealed record ClipChangeDto(ClipLibraryDto Library, IReadOnlyList<string> Produced, bool Partial = false);

/// <summary>Rejected clips by their ids, to delete them (M9.5, D302).</summary>
public sealed record ClipIdsRequest(IReadOnlyList<string> Ids);

/// <summary>What deleting some rejected clips would take (M9.5): how many they are, how many of them are still in an exported folder, how big their audio is, and whether it fits in the
/// Recycle Bin (when it does not, it is deleted for good, which the question says).</summary>
public sealed record ClipDeleteCheckDto(int Clips, int Exported, long SizeBytes, bool FitsRecycleBin);

/// <summary>«Volver a extraer toda la Biblioteca» (D109): keep the clips the user reviewed, or delete everything. D226:
/// with a character, only that character's part of the Library, keeping what was reviewed.</summary>
public sealed record LibraryReextractRequest(bool KeepReviewed, Guid? VoiceId = null, bool OnlyCut = false);
