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
    ItemVoicesDto? Voices = null,
    // S9 (D129): the audio track it was copied from, when the file brought several.
    AudioTrackUsedDto? Track = null,
    // D235 (170 C): a folder's file whose original is no longer at its place in the folder (seen when the folder was listed),
    // and whether I chose to keep it without a notice («Mantener y no avisar más»).
    bool Gone = false,
    bool GoneKept = false,
    // D235: excluded from the project: not prepared, extracted or recognized again, not copied again; its phrases and clips stay.
    bool Excluded = false,
    // M2 (178 B): the project's work is paused and this file was stopped or had not been copied yet («En pausa»).
    bool Paused = false,
    // M7.4 (D270): the files that say what this one says, the most first, and, when Clipper proposes leaving this one out, the file that stays in its place.
    IReadOnlyList<SourceRepeatDto>? Repeats = null,
    Guid? LeftOverFor = null);

/// <summary>M7.4 (D270): what another file is to this one, by what is said in both: the same episode, this one inside the other, the other inside this
/// one, or some parts in common.</summary>
public enum SourceRepeatKind { Same, Inside, Holds, Parts }

/// <summary>M7.4: another file that says what this one says. <see cref="Percent"/> is the share of the shorter file's runs of five words that the
/// longer one says too.</summary>
public sealed record SourceRepeatDto(Guid ItemId, Guid SourceId, string Name, SourceRepeatKind Kind, int Percent);

/// <summary>M7.4: the comparison of a project's files: whether it is being worked out, how many files were compared, how many could not be (not
/// transcribed yet, or too little said in them), how many repeat another and how many Clipper proposes to leave out, and the languages of the
/// compared files when there are several, since another dubbing of the same episode is never found.</summary>
public sealed record SourceRepeatsDto(bool Comparing, int Compared, int NotTranscribed, int LittleSaid, int Repeated, int LeftOver, IReadOnlyList<string> Languages);

/// <summary>S9 (D129, D131): an audio track of a file as ffprobe reads it. <see cref="Index"/> counts the file's audio tracks
/// from 0; <see cref="Language"/> is the file's tag (ISO 639-2, such as «eng» or «spa»), null when it names none;
/// <see cref="Main"/> is the track the file marks as default, or the first.</summary>
public sealed record AudioTrackDto(int Index, string? Language, string? Title, int Channels, bool Main);

/// <summary>S9: which track a source copies. A file goes by <see cref="Language"/> when its chosen track names one, otherwise by
/// <see cref="Index"/>; a file without that language uses its main track.</summary>
public sealed record SourceTrackChoice(int Index, string? Language);

/// <summary>S9: the track a file was copied from: its number of <see cref="Count"/>, its language and title, and
/// <see cref="Fallback"/> when it lacked the language the source chose (<see cref="Wanted"/>) and its main track was used.</summary>
public sealed record AudioTrackUsedDto(int Index, int Count, string? Language, string? Title, bool Fallback, string? Wanted, int? WantedIndex = null);

/// <summary>S9: the files or folder about to be added, to see whether they bring several audio tracks.</summary>
public sealed record TrackProbeRequest(SourceKind Kind, IReadOnlyList<string> Paths);

/// <summary>S9 (91 A, sheet 92): the audio tracks of what is about to be added. <see cref="Files"/> media files were read and
/// <see cref="WithTracks"/> of them bring several. When every one of those has the same tracks, <see cref="Tracks"/> lists them
/// (chosen by number); when they differ, <see cref="Languages"/> lists each language with how many files bring it (chosen by
/// language). <see cref="Sample"/> is the file «Escuchar» plays from. Nothing to ask when <see cref="WithTracks"/> is 0.</summary>
/// <summary>M2 (176 D, 177 A): a folder about to be added, counted before anything is added: its audio and video files and their
/// bytes, and why it would be refused: <see cref="ErrorCodes.SourceFolderTooLarge"/> above <see cref="Limit"/> files, or
/// <see cref="ErrorCodes.SourceFolderInLibrary"/> inside Clipper's library, with <see cref="Project"/> the project whose folder it
/// is (null for the library's own folder).</summary>
public sealed record SourceFolderCheckDto(string Path, string Name, int Files, long Bytes, int Limit, string? Problem, string? Project);

public sealed record SourceFolderCheckRequest(string Path);

public sealed record TrackProbeDto(int Files, int WithTracks, IReadOnlyList<AudioTrackDto> Tracks, IReadOnlyList<TrackLanguageDto> Languages, string? Sample,
    long SampleDurationMs = 0);

/// <summary>A language some of the files bring, with how many; <see cref="SampleIndex"/> is its track in the sample file, to
/// listen to it, or null when the sample lacks it.</summary>
public sealed record TrackLanguageDto(string Language, int Files, int? SampleIndex = null);

/// <summary>S9: a piece of a track of a file not added yet, to listen to before choosing it.</summary>
public sealed record TrackAudioRequest(string Path, int Track, long StartMs, long LengthMs);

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
    long AudioBytes,
    // L3.2 (D157): a file dropped in the browser and uploaded into the project; it has no original folder to open.
    bool Uploaded = false,
    // D235 (170 C): «● N ya no están en la carpeta»: its files gone from the folder, neither kept nor excluded.
    int GoneNotice = 0);

/// <summary>D235 (170 C): some files of a folder source, for «Mantener y no avisar más», «Quitar del proyecto» and their counts.</summary>
public sealed record SourceItemsRequest(IReadOnlyList<Guid> ItemIds);

/// <summary>D235: «Excluir del proyecto» (<see cref="Excluded"/> true) or «Incluir de nuevo» (false) for some files of a folder source.</summary>
public sealed record SourceItemsExcludeRequest(IReadOnlyList<Guid> ItemIds, bool Excluded);

/// <summary>D235: what some files of a folder source hold, for the selection bar and «Quitar del proyecto»: their phrases, their clips
/// (<see cref="Published"/> of them published), the composed lines that use a piece of theirs and the voice samples confirmed in them
/// (M9.6), counted in one query.</summary>
public sealed record SourceItemsImpactDto(int Items, int Phrases, int Clips, int Published, int Composed, int Samples);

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
    IReadOnlyDictionary<string, string> BlockingArgs,
    // M7.4 (D270): the comparison of what is said in the files; null while there is no file to compare.
    SourceRepeatsDto? Repeats = null);

public sealed record SourceAddRequest(SourceKind Kind, IReadOnlyList<string>? Paths, string? Url, SourceTrackChoice? Track = null);

/// <summary>The sources an add created, and the dropped paths that are not video or audio files.</summary>
public sealed record SourcesAddedDto(ProjectSourcesDto Sources, IReadOnlyList<Guid> Added, IReadOnlyList<string> Skipped);

public sealed record LinkCheckRequest(string Url);

/// <summary>L3.2 (D157): a file dropped in the browser, received into the project's «uploads» folder; <see cref="Path"/> is then
/// added as a file source.</summary>
public sealed record UploadDto(string Path, string Name);

/// <summary>L3.2 (D156): the project the Engine has open, whose sources are acquired and prepared; null when none is.</summary>
public sealed record OpenProjectDto(Guid? ProjectId, string? Name);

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

/// <summary>The files a source accepts (D25): video and audio that FFmpeg reads, without the dot. L3.2: the web client's folder
/// window lists only these, and only these are uploaded.</summary>
public static class MediaExtensions
{
    public static readonly IReadOnlyList<string> Video =
        ["mp4", "mkv", "avi", "mov", "webm", "m4v", "wmv", "flv", "ts", "mts", "m2ts", "mpg", "mpeg", "3gp", "ogv"];
    public static readonly IReadOnlyList<string> Audio =
        ["mp3", "wav", "flac", "m4a", "aac", "ogg", "oga", "opus", "wma", "aif", "aiff", "mka", "ac3", "eac3"];
}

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
