namespace CrossVoiceClipper.Engine.Contracts;

/// <summary>Data exchanged between the Host's local API and its clients. Plain records only:
/// clients such as the Desktop reference these types and the <see cref="Client.HostClient"/>,
/// never the Engine's internal layers.</summary>
public static class ApiInfo
{
    public const int Version = 1;
    public const string BaseAddress = "http://clipper.host/";

    /// <summary>L1: the loopback transport's cookie, which carries the Host's per-start key. It is named after the Host's
    /// port, since a browser shares the cookies of one host between its ports.</summary>
    public static string LoopbackCookie(int port) => "clipper-" + port.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

public sealed record StatusDto(string Version, int ApiVersion, int ProcessId);

/// <summary>L3.7 (D170, D136): the latest release when it is newer than this Clipper, read once per start by the browser version's
/// Host; both null when there is none, nothing to read, or the read failed. <see cref="Page"/> is an https release page, or null.</summary>
public sealed record UpdateNoticeDto(string? Version, string? Page);

/// <summary>How the Host process ends when it cannot start its API.</summary>
public static class HostExitCodes
{
    public const int StartupError = 3;
    /// <summary>L2: the web launcher (<c>--open</c>) found the data folder open in the desktop app (D147).</summary>
    public const int DataInUse = 4;
    /// <summary>Under the data folder's «diagnostics»: the <see cref="ApiErrorDto"/> of a
    /// failed start.</summary>
    public const string StartupErrorFile = "host-startup-error.json";
}

public sealed record SettingsDto(string? Language, string? LibraryRoot, bool FirstStartCompleted);

public sealed record LanguageRequest(string Language);

public sealed record FirstStartRequest(string Language, string LibraryRoot);

public sealed record LibraryDto(
    string? Root,
    bool Configured,
    bool Available,
    int ProjectCount,
    long UsedBytes,
    string? DriveName,
    long? FreeBytes,
    long? TotalBytes,
    LibraryRecoveryDto? Recovery = null);

/// <summary>S9: a library move that a closed Clipper interrupted, and what the next start did about it, shown once on the
/// Projects page until dismissed. <see cref="Kind"/> is <see cref="Undone"/> (the projects already moved went back to
/// <see cref="From"/>) or <see cref="Finished"/> (the library was already in <see cref="To"/>; the old copy was removed).</summary>
public sealed record LibraryRecoveryDto(string Kind, string From, string To, int Projects)
{
    public const string Undone = "undone";
    public const string Finished = "finished";
}

public sealed record LibraryCheckRequest(string Path);

/// <summary>What changing the library root to <see cref="Path"/> would mean. A non-null
/// <see cref="ProblemCode"/> is an <see cref="ErrorCodes"/> value that blocks the change.</summary>
public sealed record LibraryCheckDto(
    string Path,
    bool Exists,
    bool Writable,
    bool IsEmpty,
    int ProjectsFound,
    string? DriveName,
    long? FreeBytes,
    long MoveBytes,
    IReadOnlyList<string> MoveConflicts,
    bool SameAsCurrent,
    string? ProblemCode);

public enum LibraryChangeMode
{
    /// <summary>Move every current project to the new folder: copy, verify, then remove.</summary>
    Move,
    /// <summary>Use the new folder as it is; current projects stay where they are.</summary>
    Switch,
}

public sealed record LibraryChangeRequest(string Path, LibraryChangeMode Mode);

public sealed record ProjectDto(
    Guid Id,
    string Name,
    string FolderName,
    string FolderPath,
    DateTimeOffset CreatedUtc,
    DateTimeOffset? OpenedUtc,
    long SizeBytes,
    string? ProblemCode,
    ProjectTemplateDto? Template = null,
    int SourceCount = 0,
    // S5: the project's clips, and how many of them are pending (D24, D106).
    int ClipCount = 0,
    int PendingCount = 0,
    // S7: the project's characters (the Projects card).
    int VoiceCount = 0,
    // D254 (183 A): a key of the project's cover, new whenever the image changes; null while the project shows its initials.
    string? Cover = null);

public sealed record ProjectNameRequest(string Name);

/// <summary>M5 (185 A): what a project holds in each part a copy can take, and the disk each would use. <see cref="DataBytes"/> goes with
/// the sources (the database and the waveforms); <see cref="AudioBytes"/> only when the drive cannot share the audio between projects
/// (<see cref="AudioShared"/> false); <see cref="ClipBytes"/> with the Library's clips.</summary>
public sealed record ProjectDuplicateInfoDto(
    Guid Id,
    string Name,
    int Sources,
    int Folders,
    int Files,
    long DurationMs,
    ProjectTemplateDto? Template,
    int Voices,
    int References,
    int Clips,
    long ClipBytes,
    long DataBytes,
    long AudioBytes,
    bool AudioShared,
    string? DriveName,
    long? FreeBytes);

/// <summary>M5 (D253): the copy's name and its parts. The voices need the sources, and the clips need the other three;
/// <see cref="TemplateId"/> is the copy's template when it does not take the settings.</summary>
public sealed record ProjectDuplicateRequest(string Name, bool Sources, bool Settings, bool Voices, bool Clips, string? TemplateId = null);

/// <summary>What deleting a project would do. When <see cref="FitsRecycleBin"/> is false the
/// folder would be deleted permanently, and <see cref="ReasonCode"/> says why.</summary>
public sealed record DeleteCheckDto(Guid Id, long SizeBytes, int FileCount, bool FitsRecycleBin, string? ReasonCode);

public sealed record DiagnosticEventDto(
    DateTimeOffset Time,
    string Level,
    string Code,
    IReadOnlyDictionary<string, string> Args,
    string? Detail,
    string Source);

public sealed record DiagnosticReportRequest(IReadOnlyList<DiagnosticEventDto> Events);

public sealed record ApiErrorDto(string Code, IReadOnlyDictionary<string, string> Args, string? Detail);

/// <summary>One progress or change event from the Host's event stream.</summary>
public sealed record HostEventDto(string Kind, IReadOnlyDictionary<string, string> Data);

public static class HostEventKinds
{
    public const string ProjectsChanged = "projects.changed";
    public const string LibraryChanged = "library.changed";
    public const string LibraryMoveProgress = "library.move.progress";
    /// <summary>M5: a project being duplicated; data: project (the original), stage (audio, clips or data), done and total files,
    /// doneBytes and totalBytes.</summary>
    public const string ProjectDuplicateProgress = "projects.duplicate.progress";
    public const string SettingsChanged = "settings.changed";
    public const string DiagnosticsAdded = "diagnostics.added";
    /// <summary>Model packages, the GPU, the active LLM or its runtime changed.</summary>
    public const string ModelsChanged = "models.changed";
    /// <summary>Download progress; data: done and total bytes.</summary>
    public const string ModelsProgress = "models.progress";
    /// <summary>A category template was created, edited, renamed or deleted, or a project changed
    /// its template.</summary>
    public const string TemplatesChanged = "templates.changed";
    /// <summary>A project's sources changed: added, removed, a state, a language or a range; data:
    /// project.</summary>
    public const string SourcesChanged = "sources.changed";
    /// <summary>Download or copy progress of one file; data: project, source, item, percent.</summary>
    public const string SourcesProgress = "sources.progress";
    /// <summary>A file was not added because its audio is already in the project (sheet case 3);
    /// data: project, name, source, item (where it already is).</summary>
    public const string SourcesDuplicate = "sources.duplicate";
    /// <summary>A project's characters, references, answers or recognition changed, or a file finished
    /// its preparation (S4); data: project.</summary>
    public const string VoicesChanged = "voices.changed";
    /// <summary>Preparation progress of one file; data: project, item, stage, percent.</summary>
    public const string PreparationProgress = "preparation.progress";
    /// <summary>A project's extraction started, paused, resumed, was cancelled, or a file changed stage
    /// (S5); data: project.</summary>
    public const string ExtractionChanged = "extraction.changed";
    /// <summary>Extraction progress of one file; data: project, item, stage, percent.</summary>
    public const string ExtractionProgress = "extraction.progress";
    /// <summary>A file's «Modelo local» box changed: a response finished or the model's activity moved.</summary>
    public const string ExtractionConsole = "extraction.console";
    /// <summary>D229: a running Compositor request moved (a round started, was written or reviewed) or ended; data: project.</summary>
    public const string ComposerProgress = "composer.progress";
    /// <summary>A project's clips changed: a file's clips were stored or translated (S5); data: project.</summary>
    public const string ClipsChanged = "clips.changed";
    /// <summary>Export profiles, the export folder, or a project's export changed (S8); data: project, when it is one.</summary>
    public const string ExportsChanged = "exports.changed";
    /// <summary>A running export's progress; data: project, done, total.</summary>
    public const string ExportProgress = "exports.progress";
    /// <summary>L3.2 (D156): the project the Engine has open changed (opened, taken by another tab, closed); data: project, empty
    /// when none is open.</summary>
    public const string ProjectOpenChanged = "projects.open_changed";
    /// <summary>M8: the assistant's conversation moved (an answer, a card, a step) or its permission changed; data: conversation, empty for
    /// the permission.</summary>
    public const string AssistantChanged = "assistant.changed";
}

public static class DiagnosticLevels
{
    public const string Info = "info";
    public const string Warning = "warning";
    public const string Error = "error";
}

/// <summary>L2 (D147, D148): who has a data folder open, written by its Host beside the lock it holds (<c>host.json</c>, readable
/// only by the user). <see cref="Client"/> is one of <see cref="InstanceClients"/>; a web Host adds its address and the secret
/// with which a launcher asks it for a one-time launch address.</summary>
public sealed record InstanceNoteDto(string Client, int ProcessId, DateTimeOffset StartedUtc, string? Address, string? Launcher);

public static class InstanceClients
{
    public const string Desktop = "desktop";
    public const string Web = "web";
}

/// <summary>A one-time launch address of a web Host (60 s, D148 point 3).</summary>
public sealed record LaunchDto(string Launch);
