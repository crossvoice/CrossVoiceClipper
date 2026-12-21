namespace CrossVoiceClipper.Engine.Contracts;

/// <summary>What an export profile produces (D8, D17): a folder of audio files with their catalog, or a CrossVoice
/// Overlay Profile.</summary>
public enum ExportTarget
{
    AudioFolder,
    Cvo,
}

/// <summary>The audio formats of export profiles (D17, D121 point 15).</summary>
public static class ExportFormats
{
    public const string Wav = "wav";
    public const string Flac = "flac";
    public const string Opus = "opus";
    public const string Mp3 = "mp3";
    public const string Vorbis = "vorbis";
    public const string Aac = "aac";

    public static readonly IReadOnlyList<string> All = [Wav, Flac, Opus, Mp3, Vorbis, Aac];

    public static bool IsLossless(string format) => format is Wav or Flac;

    /// <summary>The file extension of a format, with its dot: Ogg Opus is «.opus», as Overlay reads it, and Ogg Vorbis «.ogg».</summary>
    public static string Extension(string format) => format switch
    {
        Wav => ".wav",
        Flac => ".flac",
        Opus => ".opus",
        Mp3 => ".mp3",
        Vorbis => ".ogg",
        Aac => ".m4a",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, null),
    };

    /// <summary>Overlay's own Opus (D45): 96 kbps VBR, complexity 10, 20 ms frames, the «audio» application, 48 kHz.</summary>
    public const int OverlayOpusKbps = 96;
    public const int MinKbps = 32;
    public const int MaxKbps = 320;
    public static readonly IReadOnlyList<int> SampleRates = [48000, 44100];
}

/// <summary>An export profile (D17, D29): global, usable by every project. Built-in profiles are read-only
/// (screen 82 B); <see cref="BitrateKbps"/> is null for lossless formats.</summary>
public sealed record ExportProfileDto(
    string Id,
    string Name,
    bool BuiltIn,
    ExportTarget Target,
    string Format,
    int? BitrateKbps,
    int SampleRate,
    DateTimeOffset? LastUsedUtc,
    // The folder its exports go to inside a project's folder in the export folder (D117).
    string FolderName);

/// <summary>A profile of the user's own, created or edited (D121 point 15). A .cvo profile always uses Overlay's Opus.</summary>
public sealed record ExportProfileRequest(string Name, ExportTarget Target, string Format, int? BitrateKbps, int SampleRate);

/// <summary>The export folder (D117): the one set, or the default one when none is set yet.</summary>
public sealed record ExportFolderDto(string Folder, bool IsDefault);

public sealed record ExportFolderRequest(string Path);

/// <summary>What an export of a project would do, for the Exportación tab (81 B): its destination, the Overlay page or
/// the files, what stays out and, for a folder exported before, what changes (D118). <see cref="Blocked"/> says why it
/// cannot run: "noClips" (no published clip), "noCharacter" (a .cvo needs one), "exporting" or "unknownProfile".</summary>
public sealed record ExportPreviewDto(
    Guid ProjectId,
    string ProfileId,
    ExportTarget Target,
    Guid? VoiceId,
    // The folder the files or the .cvo go to.
    string Destination,
    // A .cvo's file name; null for a folder.
    string? FileName,
    int Files,
    // A .cvo's Voicelines in template order, each with its number of variants (D116, D121 point 3).
    IReadOnlyList<ExportVoicelineDto> Voicelines,
    // Published clips of the chosen characters that stay out: pending ones wait for review (D24).
    int Pending,
    // Published clips of a category that is switched off or no longer in the template.
    int OtherCategories,
    // Clips longer than Overlay's limit in a .cvo, 10 minutes since D167 (10 s in S8): Overlay asks to trim them after the import (D121 point 4).
    int LongClips,
    ExportSyncDto? Sync,
    IReadOnlyList<ExportCharacterDto> Characters,
    string? Blocked,
    // A .cvo or a folder exported before to the same place.
    DateTimeOffset? PreviousUtc,
    // D254 (184 A): the Profile's name in Overlay, for how a .cvo with the project's cover will look there; null for a folder.
    string? ProfileName = null);

public sealed record ExportVoicelineDto(string CategoryId, string Name, int Variants);

public sealed record ExportCharacterDto(Guid Id, string Name, int Published, int Pending);

/// <summary>Against the previous export to the same folder (D118): new files, files written again (an edited clip, a
/// changed text or profile), files of clips no longer published, files that stay, and recorded files changed outside
/// Clipper, which are never touched.</summary>
public sealed record ExportSyncDto(int Added, int Changed, int Removed, int Same, int Untouched);

public enum ExportOutcome
{
    Running,
    Done,
    Cancelled,
    Failed,
}

/// <summary>A project's export while it runs and once it ended: <see cref="Done"/> of <see cref="Total"/> files, the
/// result and, when it failed, a typed error code with its arguments.</summary>
public sealed record ExportRunDto(
    Guid ProjectId,
    string ProfileId,
    string ProfileName,
    ExportTarget Target,
    ExportOutcome Outcome,
    int Done,
    int Total,
    // The .cvo file, or the folder.
    string Path,
    ExportSyncDto? Sync,
    int Voicelines,
    int Variants,
    long Bytes,
    string? Error,
    IReadOnlyDictionary<string, string>? ErrorArgs,
    DateTimeOffset StartedUtc);

/// <summary>One finished export of a project (81 B's «Exportaciones anteriores»).</summary>
public sealed record ExportHistoryDto(long Id, string ProfileName, ExportTarget Target, string? VoiceName, string Path, int Files,
    int Voicelines, DateTimeOffset Utc);

/// <summary>The Exportación tab: the profiles, the export folder, the last choice of the project, its exports and the
/// one running or just ended.</summary>
public sealed record ExportStateDto(
    Guid ProjectId,
    IReadOnlyList<ExportProfileDto> Profiles,
    ExportFolderDto Folder,
    string? LastProfileId,
    Guid? LastVoiceId,
    bool LastAllCharacters,
    ExportRunDto? Run,
    IReadOnlyList<ExportHistoryDto> History);

/// <summary>An export: the profile and, for a .cvo, the character; a folder takes every character when
/// <see cref="VoiceId"/> is null.</summary>
public sealed record ExportRequest(string ProfileId, Guid? VoiceId);
