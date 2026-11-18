namespace CrossVoiceClipper.Engine.Contracts;

/// <summary>Typed error codes. The Engine never returns user-facing text: clients turn each
/// code into a localized title and help text, and keep the technical detail for diagnostics.</summary>
public static class ErrorCodes
{
    public const string Unexpected = "unexpected";
    public const string InvalidRequest = "request.invalid";

    public const string HostUnreachable = "host.unreachable";
    public const string HostIncompatible = "host.incompatible";

    public const string LanguageUnsupported = "settings.language_unsupported";
    public const string FirstStartRequired = "settings.first_start_required";

    public const string LibraryNotConfigured = "library.not_configured";
    public const string LibraryRootUnavailable = "library.root_unavailable";
    public const string LibraryPathInvalid = "library.path_invalid";
    public const string LibraryNotWritable = "library.not_writable";
    public const string LibraryNested = "library.nested";
    public const string LibraryMoveConflict = "library.move_conflict";
    public const string LibraryMoveFailed = "library.move_failed";
    public const string LibraryMovePartial = "library.move_partial";
    public const string LibraryNotEnoughSpace = "library.not_enough_space";

    public const string ProjectNameEmpty = "project.name_empty";
    public const string ProjectNameTooLong = "project.name_too_long";
    public const string ProjectNameInvalid = "project.name_invalid";
    public const string ProjectNameTaken = "project.name_taken";
    public const string ProjectFolderExists = "project.folder_exists";
    public const string ProjectNotFound = "project.not_found";
    public const string ProjectUnreadable = "project.unreadable";
    public const string ProjectDuplicate = "project.duplicate";
    public const string ProjectCreateFailed = "project.create_failed";
    public const string ProjectRenameBlocked = "project.rename_blocked";
    public const string ProjectDeleteBlocked = "project.delete_blocked";

    public const string RecycleBinTooLarge = "recycle_bin.too_large";
    public const string RecycleBinUnavailable = "recycle_bin.unavailable";

    public const string StorageNewerVersion = "storage.newer_version";
    public const string StorageFailed = "storage.failed";

    public static readonly IReadOnlyList<string> All =
    [
        Unexpected, InvalidRequest, HostUnreachable, HostIncompatible, LanguageUnsupported, FirstStartRequired,
        LibraryNotConfigured, LibraryRootUnavailable, LibraryPathInvalid, LibraryNotWritable, LibraryNested,
        LibraryMoveConflict, LibraryMoveFailed, LibraryMovePartial, LibraryNotEnoughSpace,
        ProjectNameEmpty, ProjectNameTooLong, ProjectNameInvalid, ProjectNameTaken, ProjectFolderExists,
        ProjectNotFound, ProjectUnreadable, ProjectDuplicate, ProjectCreateFailed, ProjectRenameBlocked, ProjectDeleteBlocked,
        RecycleBinTooLarge, RecycleBinUnavailable, StorageNewerVersion, StorageFailed,
    ];
}

/// <summary>Codes of informational and warning diagnostics events. Errors use
/// <see cref="ErrorCodes"/>.</summary>
public static class EventCodes
{
    public const string HostStarted = "host.started";
    public const string HostRestarted = "host.restarted";
    public const string FirstStartCompleted = "settings.first_start_completed";
    public const string LanguageChanged = "settings.language_changed";
    public const string LibraryOpened = "library.opened";
    public const string LibraryChanged = "library.changed";
    public const string LibraryMoved = "library.moved";
    public const string LibraryOldCopyLeft = "library.old_copy_left";
    public const string LibraryMoveIncomplete = "library.move_incomplete";
    public const string ProjectCreated = "project.created";
    public const string ProjectRenamed = "project.renamed";
    public const string ProjectRenameIncomplete = "project.rename_incomplete";
    public const string ProjectLeftover = "project.leftover";
    public const string ProjectRecycled = "project.recycled";
    public const string ProjectOpened = "project.opened";
    public const string ProjectDeletedPermanently = "project.deleted_permanently";
    public const string DiagnosticsPruned = "diagnostics.pruned";

    public static readonly IReadOnlyList<string> All =
    [
        HostStarted, HostRestarted, FirstStartCompleted, LanguageChanged, LibraryOpened, LibraryChanged,
        LibraryMoved, LibraryOldCopyLeft, LibraryMoveIncomplete, ProjectCreated, ProjectRenamed,
        ProjectRenameIncomplete, ProjectLeftover, ProjectRecycled, ProjectOpened, ProjectDeletedPermanently, DiagnosticsPruned,
    ];
}

/// <summary>The folder a project name maps to, so clients can preview it (D58). The rule
/// itself lives in the Engine's domain.</summary>
public static class ProjectNaming
{
    public static int MaxLength => Domain.ProjectName.MaxLength;
    public static string FolderName(string name) => Domain.ProjectName.ToFolderName(name.Trim());
}

public static class Languages
{
    public const string Spanish = "es";
    public const string English = "en";
    public static readonly IReadOnlyList<string> Supported = [Spanish, English];
    public static bool IsSupported(string? language) => language is Spanish or English;
}
