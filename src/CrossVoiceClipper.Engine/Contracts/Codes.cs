namespace CrossVoiceClipper.Engine.Contracts;

/// <summary>Typed error codes. The Engine never returns user-facing text: clients turn each
/// code into a localized title and help text, and keep the technical detail for diagnostics.</summary>
public static class ErrorCodes
{
    public const string Unexpected = "unexpected";
    public const string InvalidRequest = "request.invalid";

    public const string HostUnreachable = "host.unreachable";
    public const string HostIncompatible = "host.incompatible";
    /// <summary>L2 (D147): another Clipper already has this data folder open; which client in "client" (desktop or web, empty when
    /// it cannot be told). One Clipper runs per data folder, whichever client opens it.</summary>
    public const string HostDataInUse = "host.data_in_use";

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
    // D254: a project's cover: an image that is not one, a cover that is not there, and one that cannot be saved or removed.
    public const string ProjectCoverInvalid = "project.cover_invalid";
    public const string ProjectCoverMissing = "project.cover_missing";
    public const string ProjectCoverFailed = "project.cover_failed";
    // M5 (D253): duplicating a project: another one is being duplicated, the disk has no room for the copy, it failed, or it was cancelled.
    public const string ProjectCopyRunning = "project.copy_running";
    public const string ProjectCopyNoSpace = "project.copy_no_space";
    public const string ProjectCopyFailed = "project.copy_failed";
    public const string ProjectCopyCancelled = "project.copy_cancelled";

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
    public const string ModelsImportPartMissing = "models.import_part_missing";

    public const string SettingsOutOfRange = "settings.out_of_range";

    public const string TemplateNotFound = "template.not_found";
    public const string TemplateNameEmpty = "template.name_empty";
    public const string TemplateNameTooLong = "template.name_too_long";
    public const string TemplateNameTaken = "template.name_taken";
    public const string TemplateReadOnly = "template.read_only";
    public const string TemplateEmpty = "template.empty";
    public const string TemplateLastCategory = "template.last_category";

    public const string CategoryNotFound = "category.not_found";
    public const string CategoryNameEmpty = "category.name_empty";
    public const string CategoryNameTooLong = "category.name_too_long";
    public const string CategoryNameInvalid = "category.name_invalid";
    public const string CategoryNameTaken = "category.name_taken";

    public const string ProjectLastCategory = "project.last_category";
    public const string ProjectTemplateMissing = "project.template_missing";

    // S3: sources and acquisition (D25, D76–D78, D80).
    public const string SourceNotFound = "source.not_found";
    public const string SourcePathInvalid = "source.path_invalid";
    public const string SourceFileUnsupported = "source.file_unsupported";
    public const string SourceFolderEmpty = "source.folder_empty";
    public const string SourceNoAudio = "source.no_audio";
    public const string SourceDuplicate = "source.duplicate";
    public const string SourceCopyFailed = "source.copy_failed";
    public const string SourceDiskFull = "source.disk_full";
    public const string SourceOriginUnavailable = "source.origin_unavailable";
    public const string SourceToolsMissing = "source.tools_missing";
    public const string SourceRangeInvalid = "source.range_invalid";
    public const string SourceRangeNotAllowed = "source.range_not_allowed";
    public const string SourceLanguageUnsupported = "source.language_unsupported";
    public const string SourceLanguageFailed = "source.language_failed";
    public const string SourceRemoveBlocked = "source.remove_blocked";
    public const string SourceAudioFailed = "source.audio_failed";
    // M2 (D249): a folder of more than SourceFolderLimit audio and video files (176 D), or one inside Clipper's library (177 A).
    public const string SourceFolderTooLarge = "source.folder_too_large";
    public const string SourceFolderInLibrary = "source.folder_in_library";
    public const string LinkInvalid = "link.invalid";
    public const string LinkUnsupportedSite = "link.unsupported_site";
    public const string LinkPlaylist = "link.playlist";
    public const string LinkLive = "link.live";
    public const string LinkProtected = "link.protected";
    public const string LinkUnavailable = "link.unavailable";
    public const string LinkCheckFailed = "link.check_failed";
    public const string LinkDownloadFailed = "link.download_failed";
    public const string VoiceNotFound = "voice.not_found";
    public const string VoiceNameEmpty = "voice.name_empty";
    public const string VoiceNameTooLong = "voice.name_too_long";
    public const string VoiceNameInvalid = "voice.name_invalid";
    public const string VoiceNameTaken = "voice.name_taken";
    public const string PhraseNotFound = "voice.phrase_not_found";
    public const string ItemNotPrepared = "voice.item_not_prepared";
    public const string PreparationFailed = "voice.prepare_failed";
    /// <summary>N2 (163 A): «Vídeo del momento» — the original has no picture (an audio file).</summary>
    public const string VoiceVideoNone = "voice.video_none";
    /// <summary>N2 (163 A): a link source keeps only its audio, so it has no video to show.</summary>
    public const string VoiceVideoLink = "voice.video_link";
    /// <summary>N2 (163 A): the original file is not where it was (moved, a drive not connected, or an upload not kept).</summary>
    public const string VoiceVideoMissing = "voice.video_missing";
    /// <summary>N2 (163 A): FFmpeg could not cut the moment.</summary>
    public const string VoiceVideoFailed = "voice.video_failed";
    public const string ExtractionFailed = "extraction.failed";
    public const string ExtractionNotReady = "extraction.not_ready";
    public const string ClipNotFound = "clip.not_found";
    public const string ClipAudioFailed = "clip.audio_failed";
    /// <summary>S7: a save the Engine cannot apply (edges, fragments, the join or the choices); its reason in "reason".</summary>
    public const string ClipEditInvalid = "clip.edit_invalid";
    /// <summary>S7: the clip changed since the editor read it (another save, an extraction or a reclassification).</summary>
    public const string ClipChanged = "clip.changed";
    /// <summary>S9: a decision in the Library could not write its audio because the library's disk is full; nothing changed.</summary>
    public const string ClipDiskFull = "clip.disk_full";
    /// <summary>S7: nothing to undo, or a later change of one of its clips must be undone first.</summary>
    public const string ClipUndoUnavailable = "clip.undo_unavailable";
    public const string ClipDeleteBlocked = "clip.delete_blocked";
    // N2: the phrase composer (D212).
    /// <summary>The language model or the montage failed; "llm" or "audio" in "reason".</summary>
    public const string ComposerFailed = "composer.failed";
    /// <summary>A line the composer cannot montage; "missing" (a word no cuttable run says, the words in "words"), "pieces" (a piece that is
    /// not one of the character's cuttable runs), "empty" or "long" in "reason".</summary>
    public const string ComposerLineInvalid = "composer.line_invalid";
    /// <summary>The composer cannot ask the model now: "noModels" or "noInventory" in "reason".</summary>
    public const string ComposerNotReady = "composer.not_ready";
    // M8: the assistant (D255, D256).
    /// <summary>The language model did not answer the assistant; "llm", "time" or "unreadable" in "reason".</summary>
    public const string AssistantFailed = "assistant.failed";
    /// <summary>A question the assistant cannot take: "empty", "long", "pasted" (the text that goes with it is too long), "busy" (another one is being answered) or
    /// "noModels" in "reason"; of a template's draft, "writing" (it is still being written) or "nothing" (no category to create).</summary>
    public const string AssistantNotReady = "assistant.not_ready";
    /// <summary>A card, a step or a «Deshacer» of the assistant that is not there any more or was already used.</summary>
    public const string AssistantGone = "assistant.gone";
    // S8: exports (D116–D121).
    public const string ExportProfileNotFound = "export.profile_not_found";
    public const string ExportProfileNameEmpty = "export.profile_name_empty";
    public const string ExportProfileNameTooLong = "export.profile_name_too_long";
    public const string ExportProfileNameTaken = "export.profile_name_taken";
    /// <summary>A built-in export profile cannot be edited or deleted (D29); it can be duplicated.</summary>
    public const string ExportProfileReadOnly = "export.profile_read_only";
    /// <summary>A format, quality or sample rate an export profile cannot take; the field in "field".</summary>
    public const string ExportProfileInvalid = "export.profile_invalid";
    /// <summary>The export folder cannot be created or written; its path in "path".</summary>
    public const string ExportFolderUnavailable = "export.folder_unavailable";
    /// <summary>An export that cannot start; why in "reason" (ExportPreviewDto.Blocked).</summary>
    public const string ExportBlocked = "export.blocked";
    /// <summary>A file Clipper did not write has the name an exported clip needs; its name in "name".</summary>
    public const string ExportNameTaken = "export.name_taken";
    public const string ExportDiskFull = "export.disk_full";
    /// <summary>Encoding or writing an export failed; nothing in the destination changed.</summary>
    public const string ExportFailed = "export.failed";
    /// <summary>A profile name Windows cannot use as a folder (CON, NUL…).</summary>
    public const string ExportProfileNameInvalid = "export.profile_name_invalid";
    /// <summary>The export folder would be the library or inside it (D117).</summary>
    public const string ExportFolderInLibrary = "export.folder_in_library";
    /// <summary>A file the export must replace or move is open in another program; its name in "name". Nothing changed.</summary>
    public const string ExportFileInUse = "export.file_in_use";
    /// <summary>An export stopped after it started changing the folder; exporting again finishes it.</summary>
    public const string ExportIncomplete = "export.incomplete";
    /// <summary>FFmpeg, which encodes exports, is not installed yet (it comes with the models).</summary>
    public const string ExportToolsMissing = "export.tools_missing";
    // L2: the folder browser the Host serves to the web client (121 A, 124).
    /// <summary>The folder or file does not exist.</summary>
    public const string FilesNotFound = "files.not_found";
    /// <summary>The system does not let Clipper read the folder.</summary>
    public const string FilesAccessDenied = "files.access_denied";
    /// <summary>A new folder's name is empty, too long, or not allowed by Windows' rules.</summary>
    public const string FilesNameInvalid = "files.name_invalid";
    /// <summary>A folder or file with that name is already there.</summary>
    public const string FilesExists = "files.exists";
    /// <summary>The folder could not be created, or the system's file manager could not open it.</summary>
    public const string FilesFailed = "files.failed";

    public static readonly IReadOnlyList<string> All =
    [
        Unexpected, InvalidRequest, HostUnreachable, HostIncompatible, HostDataInUse, LanguageUnsupported, FirstStartRequired,
        LibraryNotConfigured, LibraryRootUnavailable, LibraryPathInvalid, LibraryNotWritable, LibraryNested,
        LibraryMoveConflict, LibraryMoveFailed, LibraryMovePartial, LibraryNotEnoughSpace,
        ProjectNameEmpty, ProjectNameTooLong, ProjectNameInvalid, ProjectNameTaken, ProjectFolderExists,
        ProjectNotFound, ProjectUnreadable, ProjectDuplicate, ProjectCreateFailed, ProjectRenameBlocked, ProjectDeleteBlocked,
        ProjectCoverInvalid, ProjectCoverMissing, ProjectCoverFailed,
        ProjectCopyRunning, ProjectCopyNoSpace, ProjectCopyFailed, ProjectCopyCancelled,
        RecycleBinTooLarge, RecycleBinUnavailable, StorageNewerVersion, StorageFailed,
        ModelsGpuUnavailable, ModelsDiskSpaceInsufficient, ModelsDownloadInterrupted, ModelsDownloadFailed,
        ModelsVerificationFailed, ModelsInstallFailed, ModelsEngineCheckFailed, ModelsNotReady,
        ModelsLlmLoadFailed, ModelsLlmNotFound, ModelsLlmInUse, ModelsImportInvalid, ModelsImportFailed, ModelsImportPartMissing,
        SettingsOutOfRange, TemplateNotFound, TemplateNameEmpty, TemplateNameTooLong, TemplateNameTaken, TemplateReadOnly,
        TemplateEmpty, TemplateLastCategory, CategoryNotFound, CategoryNameEmpty, CategoryNameTooLong, CategoryNameInvalid,
        CategoryNameTaken, ProjectLastCategory, ProjectTemplateMissing,
        SourceNotFound, SourcePathInvalid, SourceFileUnsupported, SourceFolderEmpty, SourceNoAudio, SourceDuplicate,
        SourceCopyFailed, SourceDiskFull, SourceOriginUnavailable, SourceToolsMissing, SourceRangeInvalid, SourceRangeNotAllowed,
        SourceLanguageUnsupported, SourceLanguageFailed, SourceRemoveBlocked, SourceAudioFailed, SourceFolderTooLarge, SourceFolderInLibrary, LinkInvalid, LinkUnsupportedSite, LinkPlaylist, LinkLive, LinkProtected,
        LinkUnavailable, LinkCheckFailed, LinkDownloadFailed,
        VoiceNotFound, VoiceNameEmpty, VoiceNameTooLong, VoiceNameInvalid, VoiceNameTaken, PhraseNotFound, ItemNotPrepared,
        PreparationFailed, VoiceVideoNone, VoiceVideoLink, VoiceVideoMissing, VoiceVideoFailed, ExtractionFailed, ExtractionNotReady, ClipNotFound, ClipAudioFailed, ClipEditInvalid, ClipChanged, ClipDiskFull, ClipUndoUnavailable, ClipDeleteBlocked,
        ComposerFailed, ComposerLineInvalid, ComposerNotReady, AssistantFailed, AssistantNotReady, AssistantGone,
        ExportProfileNotFound, ExportProfileNameEmpty, ExportProfileNameTooLong, ExportProfileNameTaken, ExportProfileReadOnly,
        ExportProfileInvalid, ExportFolderUnavailable, ExportBlocked, ExportNameTaken, ExportDiskFull, ExportFailed,
        ExportProfileNameInvalid, ExportFolderInLibrary, ExportFileInUse, ExportIncomplete, ExportToolsMissing,
        FilesNotFound, FilesAccessDenied, FilesNameInvalid, FilesExists, FilesFailed,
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
    /// <summary>I1 (D287): the interface's language lacks texts its English catalog has, which show in English ("language", "count").</summary>
    public const string TextsUntranslated = "settings.texts_untranslated";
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
    public const string ProjectCoverSet = "project.cover_set";
    public const string ProjectCoverRemoved = "project.cover_removed";
    /// <summary>M5: a project was duplicated; name (the copy), from (the original).</summary>
    public const string ProjectCopied = "project.copied";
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
    public const string TemplateCategoryRemoved = "template.category_removed";
    public const string BuiltInTemplateUpdated = "template.builtin_updated";
    public const string ProjectTemplateChosen = "project.template_chosen";
    public const string ProjectTemplateChanged = "project.template_changed";
    public const string BuiltInTemplateUpdateAvailable = "template.builtin_update_available";
    public const string BuiltInTemplateUpdateAccepted = "template.builtin_update_accepted";
    public const string BuiltInTemplateUpdateKept = "template.builtin_update_kept";
    public const string SourceAdded = "source.added";
    public const string SourceRemoved = "source.removed";
    public const string SourceItemReady = "source.item_ready";
    public const string SourceItemWatched = "source.item_watched";
    public const string SourceDuplicateSkipped = "source.duplicate_skipped";
    public const string SourceLanguageDetected = "source.language_detected";
    public const string SourceLanguageChosen = "source.language_chosen";
    public const string SourceOriginLost = "source.origin_lost";
    public const string SourceOriginBack = "source.origin_back";
    // D235 (170 C): a folder's files that left it, kept, excluded, included again or removed.
    public const string SourceItemsGone = "source.items_gone";
    public const string SourceItemsKept = "source.items_kept";
    public const string SourceItemsExcluded = "source.items_excluded";
    public const string SourceItemsIncluded = "source.items_included";
    public const string SourceItemsRemoved = "source.items_removed";
    // M7.4 (D270): the comparison of what is said in a project's files found another number of repeats.
    public const string SourceRepeatsCompared = "source.repeats_compared";
    public const string LinkToolUpdated = "link.tool_updated";
    public const string LinkToolUpdateFailed = "link.tool_update_failed";
    public const string PreparationDone = "voice.prepared";
    public const string PreparationRetried = "voice.prepare_retried";
    public const string VoiceAdded = "voice.added";
    public const string VoiceRenamed = "voice.renamed";
    public const string VoiceRemoved = "voice.removed";
    public const string VoiceStrictnessChanged = "voice.strictness_changed";
    /// <summary>N2 (163 A): a moment of a phrase cut from its original for «Vídeo del momento».</summary>
    public const string VoiceMomentCut = "voice.moment_cut";
    public const string SourceAnswered = "voice.source_answered";
    /// <summary>D278: a voice I said «No» to several times, named as a character, or set aside («No me interesa»).</summary>
    public const string NewVoiceNamed = "voice.new_named";
    public const string NewVoiceSetAside = "voice.new_set_aside";
    public const string GpuChosen = "models.gpu_chosen";
    public const string ExtractionStarted = "extraction.started";
    public const string ExtractionPaused = "extraction.paused";
    public const string ExtractionResumed = "extraction.resumed";
    public const string ExtractionCancelled = "extraction.cancelled";
    /// <summary>M2 (178 B): «Pausar» and «Reanudar» in the project banner, for the sources' work and the extraction together.</summary>
    public const string ProjectWorkPaused = "project.work_paused";
    public const string ProjectWorkResumed = "project.work_resumed";
    public const string ExtractionDone = "extraction.item_done";
    public const string ExtractionRetried = "extraction.item_retried";
    public const string ExtractionFailedRetried = "extraction.failed_retried";
    public const string TranslationFailed = "extraction.translation_failed";
    public const string ClassificationRetried = "extraction.classification_retried";
    public const string ClipEdited = "clip.edited";
    public const string ClipRejected = "clip.rejected";
    public const string ClipRecovered = "clip.recovered";
    public const string ClipsDeleted = "clip.deleted";
    public const string ClipUndone = "clip.undone";
    /// <summary>N2: the automatic pass composed lines for a character and category; "voice", "category" and "count".</summary>
    public const string CompositionDone = "composer.pass_done";
    /// <summary>N2: the automatic pass could not compose for a character and category (warning); "voice" and "category".</summary>
    public const string CompositionFailed = "composer.pass_failed";
    /// <summary>N2: a line from the Compositor went to the Library; "id".</summary>
    public const string ComposedSaved = "composer.saved";
    /// <summary>D217: «Volver a componer» removed the pass's pending lines to compose them again; "project" and "count".</summary>
    public const string CompositionRestarted = "composer.restarted";
    public const string LibraryReextracted = "clip.library_reextracted";
    /// <summary>D226: one character's part of the Library is extracted again.</summary>
    public const string LibraryReextractedVoice = "clip.library_reextracted_voice";
    /// <summary>D322: the clips there already are, cut again without extracting: asked for, and a file's done.</summary>
    public const string LibraryRecut = "clip.library_recut";
    public const string ClipsRecut = "clip.recut";
    public const string ReclassifyRequested = "clip.reclassify_requested";
    public const string ReclassifyDone = "clip.reclassify_done";
    public const string ExportDone = "export.done";
    public const string ExportCancelled = "export.cancelled";
    public const string ExportProfileCreated = "export.profile_created";
    public const string ExportProfileChanged = "export.profile_changed";
    public const string ExportProfileDeleted = "export.profile_deleted";
    public const string ExportFolderChanged = "export.folder_changed";
    /// <summary>A file of an earlier export changed outside Clipper, so it was left as it is (D118).</summary>
    public const string ExportFileUntouched = "export.file_untouched";

    /// <summary>M8: an action of the assistant I confirmed, or that went by itself, and how it ended; "action" and "outcome", never the words
    /// of the request.</summary>
    public const string AssistantActed = "assistant.acted";
    /// <summary>M8: a question answered; "kind", "seconds" and "tokens", never its words.</summary>
    public const string AssistantAnswered = "assistant.answered";
    /// <summary>M7.1: what became of an answer's sentences: how many were shown, why each other was left out, and the sections of the guide it used; never the words.</summary>
    public const string AssistantChecked = "assistant.checked";
    /// <summary>M6.1: the categories of a template's draft were written; "written", "failed" and "seconds", never their names.</summary>
    public const string AssistantDrafted = "assistant.drafted";
    /// <summary>M6.2: a request to a wiki; "site" (the host), "kind" (search or page), "outcome", "status" and "seconds", never its words or its page.</summary>
    public const string AssistantWeb = "assistant.web";

    /// <summary>S9 retention: what a sweep removed (edits past 7 days, files nothing names, a database compacted).</summary>
    public const string RetentionDone = "retention.done";
    /// <summary>S9 retention: a sweep that could not finish; it is tried again at the next open or start.</summary>
    public const string RetentionFailed = "retention.failed";
    /// <summary>S9: a project caught in a rename of its letter case got its folder's name back.</summary>
    public const string ProjectRestored = "project.restored";
    /// <summary>S9: a day's diagnostics file reached its limit; what followed that day was not written.</summary>
    public const string DiagnosticsDayFull = "diagnostics.day_full";
    /// <summary>S9: a library move interrupted by a closed Clipper was undone or finished at the next start.</summary>
    public const string LibraryMoveRecovered = "library.move_recovered";
    /// <summary>S10 (D136): the latest release names a newer Clipper; its version in "version" (recorded by the Desktop).</summary>
    public const string UpdateAvailable = "update.available";
    /// <summary>S10 (D136): the latest release could not be read; why in "reason" (recorded by the Desktop, as information).</summary>
    public const string UpdateCheckFailed = "update.check_failed";
    /// <summary>S10 (D136): the latest release is this Clipper's version or an older one; its version in "version".</summary>
    public const string UpdateCurrent = "update.current";
    /// <summary>L2: a folder was created in the web client's folder browser (the path in the detail).</summary>
    public const string FolderCreated = "files.folder_created";
    /// <summary>L2 (D144): the web Host stopped by itself, with no tab open and no work running for the idle time.</summary>
    public const string HostIdleStopped = "host.idle_stopped";
    /// <summary>S11.2 (D182): the web Host stopped so the desktop app could open, with no tab open; its work resumes there.</summary>
    public const string HostHandedOver = "host.handed_over";

    public static readonly IReadOnlyList<string> All =
    [
        FolderCreated, HostIdleStopped, HostHandedOver, UpdateAvailable, UpdateCheckFailed, UpdateCurrent, RetentionDone, RetentionFailed, ProjectRestored, DiagnosticsDayFull, LibraryMoveRecovered, HostStarted, HostRestarted, FirstStartCompleted, LanguageChanged, TextsUntranslated, LibraryOpened, LibraryChanged,
        LibraryMoved, LibraryOldCopyLeft, LibraryMoveIncomplete, ProjectCreated, ProjectRenamed,
        ProjectRenameIncomplete, ProjectLeftover, ProjectRecycled, ProjectOpened, ProjectDeletedPermanently, ProjectCoverSet, ProjectCoverRemoved, ProjectCopied, DiagnosticsPruned,
        ModelsProvisioningStarted, ModelsPackageReady, ModelsEngineVerified, ModelsProvisioningCompleted,
        ModelsLlmActivated, ModelsLlmImported, ModelsLlmRemoved, ModelsLlmLoaded, ModelsLlmReleased,
        ProcessingSettingsChanged, TemplateCreated, TemplateRenamed, TemplateDeleted, TemplateCategoryRemoved,
        BuiltInTemplateUpdated, ProjectTemplateChosen, ProjectTemplateChanged, BuiltInTemplateUpdateAvailable,
        BuiltInTemplateUpdateAccepted, BuiltInTemplateUpdateKept, SourceAdded, SourceRemoved, SourceItemReady, SourceItemWatched,
        SourceDuplicateSkipped, SourceLanguageDetected, SourceLanguageChosen, SourceOriginLost, SourceOriginBack, SourceItemsGone, SourceItemsKept, SourceItemsExcluded,
        SourceItemsIncluded, SourceItemsRemoved, SourceRepeatsCompared, LinkToolUpdated,
        LinkToolUpdateFailed, PreparationDone, PreparationRetried, VoiceAdded, VoiceRenamed, VoiceRemoved, VoiceStrictnessChanged, VoiceMomentCut,
        SourceAnswered, NewVoiceNamed, NewVoiceSetAside, GpuChosen, ExtractionStarted, ExtractionPaused, ExtractionResumed, ExtractionCancelled, ProjectWorkPaused, ProjectWorkResumed, ExtractionDone,
        ExtractionRetried, ExtractionFailedRetried, TranslationFailed, ClassificationRetried, ClipEdited, ClipRejected, ClipRecovered, ClipsDeleted, ClipUndone,
        CompositionDone, CompositionFailed, ComposedSaved, CompositionRestarted,
        LibraryReextracted, LibraryReextractedVoice, LibraryRecut, ClipsRecut, ReclassifyRequested, ReclassifyDone, ExportDone, ExportCancelled, ExportProfileCreated,
        ExportProfileChanged, ExportProfileDeleted, ExportFolderChanged, ExportFileUntouched, AssistantActed, AssistantAnswered, AssistantChecked, AssistantDrafted, AssistantWeb,
    ];
}

/// <summary>The folder a project name maps to, so clients can preview it (D58). The rule
/// itself lives in the Engine's domain.</summary>
public static class ProjectNaming
{
    public const int MaxLength = Domain.ProjectName.MaxLength;
    public static string FolderName(string name) => Domain.ProjectName.ToFolderName(name.Trim());
}

/// <summary>The interface languages (D10, D286): CrossVoice Overlay's 30, in the order of its <c>languages.json</c>, with their native names,
/// flags and CLDR plural forms, and the ones Clipper ships a catalog for. Spanish and English are written by hand; the others are translated by a
/// language model (D287) and say so under the selector until a native speaker has read them.</summary>
public static class Languages
{
    public const string Spanish = "es";
    public const string English = "en";

    /// <summary>A language of the roster: its code, its own name, its English name (for the model's prompts and the reports), its flag, the culture its
    /// numbers and dates are written with, its plural forms, and whether a language model translated it.</summary>
    public sealed record Definition(string Code, string NativeName, string EnglishName, string Flag, string Culture, IReadOnlyList<string> Plurals, bool Translated);

    static Definition L(string code, string native, string english, string flag, string culture, string plurals, bool translated = true) =>
        new(code, native, english, flag, culture, plurals.Split(','), translated);

    /// <summary>Overlay's 30, in its order; Clipper ships all of them (I2), Arabic drawn right to left (I3).</summary>
    public static readonly IReadOnlyList<Definition> Roster =
    [
        L("en", "English", "English", "gb", "en-US", "one,other", translated: false),
        L("es", "Español", "Spanish", "es", "es-ES", "one,many,other", translated: false),
        L("fr", "Français", "French", "fr", "fr-FR", "one,many,other"),
        L("de", "Deutsch", "German", "de", "de-DE", "one,other"),
        L("it", "Italiano", "Italian", "it", "it-IT", "one,many,other"),
        L("pt-BR", "Português (Brasil)", "Portuguese (Brazil)", "br", "pt-BR", "one,many,other"),
        L("pt-PT", "Português (Portugal)", "Portuguese (Portugal)", "pt", "pt-PT", "one,many,other"),
        L("nl", "Nederlands", "Dutch", "nl", "nl-NL", "one,other"),
        L("pl", "Polski", "Polish", "pl", "pl-PL", "one,few,many,other"),
        L("cs", "Čeština", "Czech", "cz", "cs-CZ", "one,few,other"),
        L("sk", "Slovenčina", "Slovak", "sk", "sk-SK", "one,few,other"),
        L("hu", "Magyar", "Hungarian", "hu", "hu-HU", "one,other"),
        L("ro", "Română", "Romanian", "ro", "ro-RO", "one,few,other"),
        L("sv", "Svenska", "Swedish", "se", "sv-SE", "one,other"),
        L("da", "Dansk", "Danish", "dk", "da-DK", "one,other"),
        L("nb-NO", "Norsk bokmål", "Norwegian Bokmål", "no", "nb-NO", "one,other"),
        L("fi", "Suomi", "Finnish", "fi", "fi-FI", "one,other"),
        L("el", "Ελληνικά", "Greek", "gr", "el-GR", "one,other"),
        L("uk", "Українська", "Ukrainian", "ua", "uk-UA", "one,few,many,other"),
        L("ja", "日本語", "Japanese", "jp", "ja-JP", "other"),
        L("ko", "한국어", "Korean", "kr", "ko-KR", "other"),
        L("zh-Hans", "简体中文", "Chinese (Simplified)", "cn", "zh-CN", "other"),
        L("zh-Hant", "繁體中文", "Chinese (Traditional)", "tw", "zh-TW", "other"),
        L("hi", "हिन्दी", "Hindi", "in", "hi-IN", "one,other"),
        L("th", "ไทย", "Thai", "th", "th-TH", "other"),
        L("vi", "Tiếng Việt", "Vietnamese", "vn", "vi-VN", "other"),
        L("id", "Bahasa Indonesia", "Indonesian", "id", "id-ID", "other"),
        L("tr", "Türkçe", "Turkish", "tr", "tr-TR", "one,other"),
        L("ar", "العربية", "Arabic", "sa", "ar-SA", "zero,one,two,few,many,other"),
        L("ru", "Русский", "Russian", "ru", "ru-RU", "one,few,many,other"),
    ];

    /// <summary>The languages Clipper ships a catalog for, in the roster's order. A test holds it equal to the catalogs in the Desktop and the web client.</summary>
    public static readonly IReadOnlyList<string> Supported = [.. Roster.Select(l => l.Code)];

    public static bool IsSupported(string? language) => language is not null && Supported.Contains(language);

    public static Definition? Find(string? code) => Roster.FirstOrDefault(l => l.Code == code);

    /// <summary>The name a model's prompt or a report gives a language: «German», «Portuguese (Brazil)»; a code it does not know, as it is.</summary>
    public static string EnglishName(string code) => Find(code)?.EnglishName ?? code;

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, System.Globalization.CultureInfo> Cultures = new(StringComparer.Ordinal);

    /// <summary>The culture a language's numbers and dates are written with, always on the Gregorian calendar (Arabic's and Thai's would bring
    /// another year), without the user's own regional overrides, as before; a code it does not know writes as English.</summary>
    public static System.Globalization.CultureInfo Culture(string? code) => Cultures.GetOrAdd(Find(code)?.Culture ?? "en-US", static name =>
    {
        var culture = new System.Globalization.CultureInfo(name, useUserOverride: false);
        if (culture.DateTimeFormat.Calendar is not System.Globalization.GregorianCalendar
            && culture.OptionalCalendars.OfType<System.Globalization.GregorianCalendar>().FirstOrDefault() is { } gregorian)
            culture.DateTimeFormat.Calendar = gregorian;
        return System.Globalization.CultureInfo.ReadOnly(culture);
    });

    /// <summary>The supported language that a list of preferred ones asks for, in its order (Windows' preferred UI languages, a browser's), as Overlay
    /// resolves them: the exact code, then the script (Chinese of Taiwan, Hong Kong or Macao is traditional), the region (Portuguese that is not
    /// Brazil's is Portugal's, «no» and «nb» are Norwegian Bokmål), then the language alone; none, English.</summary>
    public static string Resolve(IEnumerable<string?> preferred)
    {
        foreach (var language in preferred)
            if (Match(language) is { } found && IsSupported(found)) return found;
        return English;
    }

    static string? Match(string? language)
    {
        if (string.IsNullOrWhiteSpace(language)) return null;
        language = language.Trim().Replace('_', '-');
        if (Roster.FirstOrDefault(l => string.Equals(l.Code, language, StringComparison.OrdinalIgnoreCase)) is { } exact) return exact.Code;
        var parts = language.Split('-');
        bool Has(string part) => parts.Any(p => p.Equals(part, StringComparison.OrdinalIgnoreCase));
        return parts[0].ToLowerInvariant() switch
        {
            "zh" => Has("Hant") ? "zh-Hant" : Has("Hans") ? "zh-Hans" : Has("TW") || Has("HK") || Has("MO") || Has("CHT") ? "zh-Hant" : "zh-Hans",
            "pt" => Has("BR") ? "pt-BR" : "pt-PT",
            "nb" or "no" or "nn" => "nb-NO",
            var neutral => Roster.FirstOrDefault(l => l.Code.Equals(neutral, StringComparison.OrdinalIgnoreCase))?.Code,
        };
    }

    /// <summary>Whether a source's language (Whisper's code: «pt», «zh», «no») is the interface's (pt-BR, zh-Hans, nb-NO), so its clips need no translation.</summary>
    public static bool Same(string? spoken, string? language)
    {
        static string Base(string code) => code.Split('-')[0].ToLowerInvariant() switch { "nb" or "nn" => "no", var b => b };
        return spoken is not null && language is not null && Base(spoken) == Base(language);
    }

    /// <summary>The CLDR plural form of a whole count in a language, as Overlay's <c>LocalizationService.PluralCategory</c>: zero, one, two, few, many or
    /// other. A catalog key ends in it (<c>.One</c>, <c>.Few</c>…); a form a catalog lacks is said with <c>.Other</c>.</summary>
    public static string PluralCategory(string? language, long count)
    {
        var n = Math.Abs((decimal)count);
        var mod10 = n % 10;
        var mod100 = n % 100;
        return language switch
        {
            "ar" => n == 0 ? "zero" : n == 1 ? "one" : n == 2 ? "two" : mod100 is >= 3 and <= 10 ? "few" : mod100 is >= 11 and <= 99 ? "many" : "other",
            "ru" or "uk" => mod10 == 1 && mod100 != 11 ? "one" : mod10 is >= 2 and <= 4 && mod100 is not (>= 12 and <= 14) ? "few" : "many",
            "pl" => n == 1 ? "one" : mod10 is >= 2 and <= 4 && mod100 is not (>= 12 and <= 14) ? "few" : "many",
            "cs" or "sk" => n == 1 ? "one" : n is >= 2 and <= 4 ? "few" : "other",
            "ro" => n == 1 ? "one" : n == 0 || mod100 is >= 1 and <= 19 ? "few" : "other",
            "fr" or "pt-BR" => n is 0 or 1 ? "one" : n % 1000000 == 0 ? "many" : "other",
            "pt-PT" or "es" or "it" => n == 1 ? "one" : n != 0 && n % 1000000 == 0 ? "many" : "other",
            "hi" => n is 0 or 1 ? "one" : "other",
            "ja" or "ko" or "zh-Hans" or "zh-Hant" or "th" or "vi" or "id" => "other",
            _ => n == 1 ? "one" : "other",
        };
    }

    /// <summary>A plural form as a catalog key's last part: «one» → «One».</summary>
    public static string PluralSuffix(string category) => "." + char.ToUpperInvariant(category[0]) + category[1..];
}
