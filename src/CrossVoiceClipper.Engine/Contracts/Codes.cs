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

    public const string ModelsGpuUnavailable = "models.gpu_unavailable";
    public const string ModelsDiskSpaceInsufficient = "models.disk_space_insufficient";
    public const string ModelsDownloadInterrupted = "models.download_interrupted";
    public const string ModelsDownloadFailed = "models.download_failed";
    public const string ModelsVerificationFailed = "models.verification_failed";
    public const string ModelsInstallFailed = "models.install_failed";
    public const string ModelsEngineCheckFailed = "models.engine_check_failed";
    public const string ModelsNotReady = "models.not_ready";
    public const string ModelsLlmLoadFailed = "models.llm_load_failed";
    public const string ModelsLlmNotFound = "models.llm_not_found";
    public const string ModelsLlmInUse = "models.llm_in_use";
    public const string ModelsImportInvalid = "models.import_invalid";
    public const string ModelsImportFailed = "models.import_failed";

    public const string SettingsOutOfRange = "settings.out_of_range";

    public const string TemplateNotFound = "template.not_found";
    public const string TemplateNameEmpty = "template.name_empty";
    public const string TemplateNameTooLong = "template.name_too_long";
    public const string TemplateNameTaken = "template.name_taken";
    public const string TemplateReadOnly = "template.read_only";
    public const string TemplateNotPublished = "template.not_published";
    public const string TemplateEmpty = "template.empty";

    public const string CategoryNotFound = "category.not_found";
    public const string CategoryNameEmpty = "category.name_empty";
    public const string CategoryNameTooLong = "category.name_too_long";
    public const string CategoryNameInvalid = "category.name_invalid";
    public const string CategoryNameTaken = "category.name_taken";
    public const string CategoryDefinitionEmpty = "category.definition_empty";
    public const string CategorySoundGroupsRequired = "category.sound_groups_required";

    public const string ProjectLastCategory = "project.last_category";
    public const string ProjectTemplateAssigned = "project.template_assigned";
    public const string ProjectTemplateMissing = "project.template_missing";
    public const string ProjectUpToDate = "project.up_to_date";
    public const string ProjectUpdateStale = "project.update_stale";

    public static readonly IReadOnlyList<string> All =
    [
        Unexpected, InvalidRequest, HostUnreachable, HostIncompatible, LanguageUnsupported, FirstStartRequired,
        LibraryNotConfigured, LibraryRootUnavailable, LibraryPathInvalid, LibraryNotWritable, LibraryNested,
        LibraryMoveConflict, LibraryMoveFailed, LibraryMovePartial, LibraryNotEnoughSpace,
        ProjectNameEmpty, ProjectNameTooLong, ProjectNameInvalid, ProjectNameTaken, ProjectFolderExists,
        ProjectNotFound, ProjectUnreadable, ProjectDuplicate, ProjectCreateFailed, ProjectRenameBlocked, ProjectDeleteBlocked,
        RecycleBinTooLarge, RecycleBinUnavailable, StorageNewerVersion, StorageFailed,
        ModelsGpuUnavailable, ModelsDiskSpaceInsufficient, ModelsDownloadInterrupted, ModelsDownloadFailed,
        ModelsVerificationFailed, ModelsInstallFailed, ModelsEngineCheckFailed, ModelsNotReady,
        ModelsLlmLoadFailed, ModelsLlmNotFound, ModelsLlmInUse, ModelsImportInvalid, ModelsImportFailed,
        SettingsOutOfRange, TemplateNotFound, TemplateNameEmpty, TemplateNameTooLong, TemplateNameTaken, TemplateReadOnly,
        TemplateNotPublished, TemplateEmpty, CategoryNotFound, CategoryNameEmpty, CategoryNameTooLong, CategoryNameInvalid,
        CategoryNameTaken, CategoryDefinitionEmpty, CategorySoundGroupsRequired, ProjectLastCategory, ProjectTemplateAssigned,
        ProjectTemplateMissing, ProjectUpToDate, ProjectUpdateStale,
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
    public const string ModelsProvisioningStarted = "models.provisioning_started";
    public const string ModelsPackageReady = "models.package_ready";
    public const string ModelsEngineVerified = "models.engine_verified";
    public const string ModelsProvisioningCompleted = "models.provisioning_completed";
    public const string ModelsLlmActivated = "models.llm_activated";
    public const string ModelsLlmImported = "models.llm_imported";
    public const string ModelsLlmRemoved = "models.llm_removed";
    public const string ModelsLlmLoaded = "models.llm_loaded";
    public const string ModelsLlmReleased = "models.llm_released";
    public const string ProcessingSettingsChanged = "settings.processing_changed";
    public const string TemplateCreated = "template.created";
    public const string TemplateRenamed = "template.renamed";
    public const string TemplateDeleted = "template.deleted";
    public const string TemplatePublished = "template.published";
    public const string TemplateDraftDiscarded = "template.draft_discarded";
    public const string BuiltInTemplateUpdated = "template.builtin_updated";
    public const string ProjectTemplateChosen = "project.template_chosen";
    public const string ProjectTemplateUpdated = "project.template_updated";
    public const string BuiltInTemplateUpdateAvailable = "template.builtin_update_available";
    public const string BuiltInTemplateUpdateAccepted = "template.builtin_update_accepted";
    public const string BuiltInTemplateUpdateKept = "template.builtin_update_kept";

    public static readonly IReadOnlyList<string> All =
    [
        HostStarted, HostRestarted, FirstStartCompleted, LanguageChanged, LibraryOpened, LibraryChanged,
        LibraryMoved, LibraryOldCopyLeft, LibraryMoveIncomplete, ProjectCreated, ProjectRenamed,
        ProjectRenameIncomplete, ProjectLeftover, ProjectRecycled, ProjectOpened, ProjectDeletedPermanently, DiagnosticsPruned,
        ModelsProvisioningStarted, ModelsPackageReady, ModelsEngineVerified, ModelsProvisioningCompleted,
        ModelsLlmActivated, ModelsLlmImported, ModelsLlmRemoved, ModelsLlmLoaded, ModelsLlmReleased,
        ProcessingSettingsChanged, TemplateCreated, TemplateRenamed, TemplateDeleted, TemplatePublished, TemplateDraftDiscarded,
        BuiltInTemplateUpdated, ProjectTemplateChosen, ProjectTemplateUpdated, BuiltInTemplateUpdateAvailable,
        BuiltInTemplateUpdateAccepted, BuiltInTemplateUpdateKept,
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
