// Generated from CrossVoiceClipper.Engine.Contracts by «CrossVoiceClipper.Tests --generate-web». Do not edit.

export interface AnsweredItemDto {
  itemId: string;
  itemName: string;
  sourceId: string;
  sourceName: string;
  voiceId: string;
}

export interface ApiErrorDto {
  code: string;
  args: Record<string, string>;
  detail: string | null;
}

export const ApiInfo = {
  Version: 1,
  BaseAddress: "http://clipper.host/",
} as const;

export interface ApplySuggestionRequest {
  suggestionId: string;
}

export interface AssistantAskRequest {
  question: string;
  projectId: string | null;
  page: string | null;
  clipId: string | null;
  browser: boolean;
  pasted: string | null;
  pastedOf: string | null;
  images: string[] | null;
}

export interface AssistantBlockDto {
  text: AssistantTextDto | null;
  lines: AssistantLineDto[] | null;
  figures: AssistantFiguresDto | null;
  link: AssistantLinkDto | null;
  card: AssistantCardDto | null;
  noModel: boolean;
  guide: AssistantGuideDto | null;
  note: AssistantTextDto | null;
  draft: AssistantDraftDto | null;
  web: AssistantWebDto | null;
  paste: boolean;
  looks: AssistantLooksDto | null;
  open: string | null;
  search: string | null;
  sources: AssistantDraftPageDto[] | null;
  code: AssistantCodeDto | null;
}

export interface AssistantCardDto {
  id: string;
  deletes: boolean;
  open: boolean;
  projectId: string | null;
  steps: AssistantStepDto[];
}

export interface AssistantClipDto {
  id: string;
  text: string;
  translation: string | null;
  durationMs: number;
  voiceName: string | null;
  categoryName: string | null;
  state: ClipState | null;
  bytes: number | null;
  exported: boolean;
}

export interface AssistantCodeDto {
  version: string;
  files: AssistantCodeFileDto[];
}

export interface AssistantCodeFileDto {
  name: string;
  folder: string;
  fromLine: number;
  toLine: number;
  address: string | null;
}

export interface AssistantConversationDto {
  id: string;
  turns: AssistantTurnDto[];
}

export interface AssistantDraftCategoryDto {
  id: string;
  name: string;
  kind: string;
  soundGroups: string[];
  text: CategoryTextDto;
  on: boolean;
  state: AssistantDraftState;
  from: AssistantTextDto | null;
  looks: AssistantTextDto[];
}

export interface AssistantDraftCategoryRequest {
  on: boolean | null;
  change: CategoryUpdateRequest | null;
}

export interface AssistantDraftDto {
  id: string;
  name: string;
  language: string;
  writing: boolean;
  done: number;
  total: number;
  left: number;
  ready: number;
  categories: AssistantDraftCategoryDto[];
  notes: AssistantTextDto[];
  errorReason: string | null;
  pages: AssistantDraftPageDto[] | null;
}

export interface AssistantDraftPageDto {
  title: string;
  address: string;
  wiki: string;
  licence: string;
  licenceAddress: string | null;
}

export type AssistantDraftState = "Waiting" | "Writing" | "Ready" | "Failed";

export interface AssistantDraftWriteRequest {
  category: string | null;
  words: string | null;
}

export interface AssistantDto {
  mode: string;
  modes: string[];
  model: string | null;
  blocked: string | null;
  questionMaxChars: number;
  pastedMaxChars: number;
  internet: string;
  internetModes: string[] | null;
  images: AssistantImagesDto | null;
}

export interface AssistantFigureDto {
  name: AssistantTextDto;
  value: AssistantTextDto;
  empty: boolean;
}

export interface AssistantFiguresDto {
  heading: AssistantTextDto | null;
  cells: AssistantFigureDto[];
  rows: AssistantFigureDto[];
  links: AssistantLinkDto[];
}

export interface AssistantFileDto {
  id: string;
  name: string;
  note: AssistantTextDto;
  durationMs: number | null;
  takes: AssistantTakesDto | null;
}

export interface AssistantGuideDto {
  found: boolean;
  links: AssistantGuideLinkDto[];
}

export interface AssistantGuideLinkDto {
  id: string;
  page: string;
  heading: string;
}

export interface AssistantGuideSectionDto {
  id: string;
  page: string;
  heading: string;
  lines: AssistantLineDto[];
}

export interface AssistantImageDto {
  id: string;
  width: number;
  height: number;
}

export const AssistantImageStates = {
  Ready: "ready",
  Missing: "missing",
  Model: "model",
} as const;

export interface AssistantImagesDto {
  state: string;
  most: number;
  maxSide: number;
  maxBytes: number;
  readerBytes: number;
}

export interface AssistantLineDto {
  kind: string;
  spans: AssistantSpanDto[];
  mark: string | null;
  level: number;
}

export const AssistantLineKinds = {
  Text: "text",
  Item: "item",
  Step: "step",
  Head: "head",
  Code: "code",
} as const;

export interface AssistantLinkDto {
  text: AssistantTextDto;
  place: AssistantPlaceDto;
}

export interface AssistantLookDto {
  kind: string;
  tables: string[];
  words: string | null;
  found: number | null;
  state: AssistantLookState;
}

export const AssistantLookKinds = {
  Query: "query",
  Read: "read",
  Compare: "compare",
  Guide: "guide",
  Zoom: "zoom",
  Clipper: "clipper",
  Code: "code",
  File: "file",
} as const;

export type AssistantLookState = "Going" | "Done" | "Failed";

export interface AssistantLooksDto {
  looking: boolean;
  checking: boolean;
  ended: boolean;
  used: number;
  mostLooks: number;
  looks: AssistantLookDto[];
  id: string | null;
  more: boolean;
  next: number;
}

export interface AssistantMarkDto {
  step: string;
  clips: string[] | null;
  files: string[] | null;
  text: CategoryTextDto | null;
}

export interface AssistantModeRequest {
  mode: string;
}

export const AssistantModes = {
  Off: "off",
  Ask: "ask",
  Auto: "auto",
} as const;

export const AssistantPages = {
  Projects: "projects",
  Categories: "categories",
  Models: "models",
  ExportProfiles: "exportProfiles",
  Settings: "settings",
  Issues: "issues",
  Summary: "summary",
  Sources: "sources",
  Voices: "voices",
  Extraction: "extraction",
  Library: "library",
  Composer: "composer",
  Export: "export",
  ProjectSettings: "projectSettings",
} as const;

export interface AssistantPastedDto {
  text: string;
}

export interface AssistantPhraseDto {
  id: string;
  voiceId: string;
  text: string;
  pieces: ComposedPieceRef[];
  score: number | null;
  review: string | null;
  lowScore: boolean;
}

export interface AssistantPlaceDto {
  page: string;
  projectId: string | null;
  state: ClipState | null;
  voiceId: string | null;
  categoryId: string | null;
  search: string | null;
  coverage: boolean;
  addSource: boolean;
  templateId: string | null;
}

export interface AssistantRowDto {
  name: AssistantTextDto;
  values: AssistantTextDto[];
  checked: boolean;
}

export interface AssistantRunRequest {
  steps: AssistantMarkDto[] | null;
  other: boolean;
}

export interface AssistantSpanDto {
  text: string;
  style: string;
  address: string | null;
}

export const AssistantSpanStyles = {
  Plain: "",
  Bold: "bold",
  Code: "code",
  Source: "source",
} as const;

export interface AssistantStepDto {
  id: string;
  action: string;
  state: AssistantStepState;
  title: AssistantTextDto;
  details: AssistantTextDto[];
  button: AssistantTextDto;
  clips: AssistantClipDto[] | null;
  canUndo: boolean;
  canStop: boolean;
  progress: AssistantTextDto | null;
  percent: number | null;
  note: AssistantTextDto | null;
  error: string | null;
  errorArgs: Record<string, string> | null;
  link: AssistantLinkDto | null;
  files: AssistantFileDto[] | null;
  words: AssistantWordsDto | null;
  phrases: AssistantPhraseDto[] | null;
  rows: AssistantRowDto[] | null;
  other: AssistantTextDto | null;
}

export type AssistantStepState = "Waiting" | "Skipped" | "Running" | "Done" | "Undone" | "Failed" | "Changed";

export interface AssistantTakesDto {
  phrases: number;
  clips: number;
  published: number;
  samples: number;
}

export interface AssistantTextDto {
  key: string;
  values: Record<string, AssistantValueDto> | null;
  count: number | null;
}

export interface AssistantTurnDto {
  id: string;
  projectId: string | null;
  projectName: string | null;
  question: string;
  state: AssistantTurnState;
  askedUtc: string;
  blocks: AssistantBlockDto[];
  errorReason: string | null;
  go: AssistantPlaceDto | null;
  language: string;
  pastedLines: number;
  images: AssistantImageDto[] | null;
}

export type AssistantTurnState = "Waiting" | "Loading" | "Answering" | "Writing" | "Listing" | "Done" | "Cancelled" | "Failed";

export interface AssistantValueDto {
  kind: string;
  text: string;
  unit: string | null;
}

export const AssistantValueKinds = {
  Text: "text",
  Code: "code",
  Number: "number",
  Count: "count",
  Bytes: "bytes",
  Seconds: "seconds",
  Date: "date",
  Key: "key",
  Page: "page",
} as const;

export interface AssistantWebDto {
  id: string;
  auto: boolean;
  asks: boolean;
  thinking: boolean;
  writing: boolean;
  ended: boolean;
  used: number;
  mostRequests: number;
  requests: AssistantWebRequestDto[];
  widen: boolean;
  more: boolean;
  level: number;
  next: number;
  purpose: string;
}

export const AssistantWebKinds = {
  Search: "search",
  Page: "page",
  Card: "card",
} as const;

export interface AssistantWebRequestDto {
  id: string;
  kind: string;
  site: string;
  wiki: string;
  licence: string;
  words: string;
  state: AssistantWebState;
  note: AssistantTextDto | null;
  address: string | null;
  source: string;
}

export const AssistantWebSources = {
  Wiki: "wiki",
  Steam: "steam",
  Web: "web",
  GitHub: "github",
} as const;

export type AssistantWebState = "Going" | "Read" | "Refused" | "Missing" | "Failed" | "Stopped";

export interface AssistantWordsDto {
  text: CategoryTextDto;
  now: CategoryTextDto | null;
}

export interface AudioTrackDto {
  index: number;
  language: string | null;
  title: string | null;
  channels: number;
  main: boolean;
}

export interface AudioTrackUsedDto {
  index: number;
  count: number;
  language: string | null;
  title: string | null;
  fallback: boolean;
  wanted: string | null;
  wantedIndex: number | null;
}

export interface CategoryAddRequest {
  name: string;
  group: string | null;
}

export interface CategoryAddedDto {
  template: TemplateDetailDto;
  categoryId: string;
}

export interface CategoryDto {
  id: string;
  name: string;
  group: string | null;
  kind: string;
  soundGroups: string[];
  texts: Record<string, CategoryTextDto>;
  multiSentence?: boolean;
}

export const CategoryKinds = {
  Speech: "speech",
  Sound: "sound",
  SpeechOrSound: "speechOrSound",
} as const;

export interface CategorySuggestionDto {
  id: string;
  group: string;
  name: string;
  kind: string;
  soundGroups: string[];
  aliases: string[];
  label: Record<string, string>;
  texts: Record<string, CategoryTextDto>;
}

export interface CategorySuggestionsDto {
  groups: SuggestionGroupDto[];
  suggestions: CategorySuggestionDto[];
}

export interface CategorySwitchRequest {
  enabled: boolean;
}

export interface CategoryTextDto {
  definition: string;
  examples: string[];
  exclude: string;
}

export const CategoryTexts = {
  Own: "*",
} as const;

export interface CategoryUpdateRequest {
  name: string | null;
  group: string | null;
  kind: string | null;
  soundGroups: string[] | null;
  definition: string | null;
  examples: string[] | null;
  exclude: string | null;
  language: string;
  multiSentence: boolean | null;
}

export interface ClipCategoryChoiceDto {
  id: string;
  name: string;
  kind: string;
}

export interface ClipChangeDto {
  library: ClipLibraryDto;
  produced: string[];
  partial: boolean;
}

export interface ClipDeleteCheckDto {
  clips: number;
  exported: number;
  sizeBytes: number;
  fitsRecycleBin: boolean;
}

export interface ClipDto {
  id: string;
  itemId: string;
  itemName: string;
  sourceName: string;
  kind: ClipKind;
  startMs: number;
  endMs: number;
  text: string;
  translation: string | null;
  voiceId: string | null;
  voiceName: string | null;
  voiceProposed: boolean;
  categoryId: string | null;
  categoryName: string | null;
  soundGroup: string | null;
  state: ClipState;
  reasons: string[];
  model: string;
  cleaned: boolean;
  durationMs: number;
  createdUtc: string;
  reviewed: boolean;
  due: boolean;
  undoSteps: number;
  composed: boolean;
  pieces: ComposedPieceDto[] | null;
  origin: ComposedOrigin | null;
  modelReason: string | null;
  checkReason: string | null;
}

export interface ClipFragmentRequest {
  voiceId: string | null;
  categoryId: string | null;
}

export interface ClipIdsRequest {
  ids: string[];
}

export type ClipKind = "Speech" | "Sound";

export interface ClipLevelDto {
  levelled: boolean;
  gainDb: number;
}

export interface ClipLibraryDto {
  projectId: string;
  total: number;
  published: number;
  pending: number;
  clips: ClipDto[];
  voices: ClipOptionDto[];
  categories: ClipOptionDto[];
  rejected: number;
  due: number;
  reclassifying: ReclassifyProgressDto | null;
  characterChoices: ClipOptionDto[] | null;
  categoryChoices: ClipCategoryChoiceDto[] | null;
  activeModel: string | null;
  dueModels: string[] | null;
  dueCategories: string[] | null;
  maxClipMs: number;
  composed: number;
  revision: number;
  partial: boolean;
  changedItems: string[] | null;
  changedClips: string[] | null;
  changedComposed: boolean;
  order: LibraryOrderDto | null;
  removesEcho: boolean;
}

export interface ClipOptionDto {
  id: string;
  name: string;
  count: number;
}

export const ClipReasons = {
  Voice: "voice",
  Category: "category",
  Uncategorized: "uncategorized",
  Edges: "edges",
  Transcription: "transcription",
  Background: "background",
  TooLong: "tooLong",
  SoundWho: "soundWho",
  SoundGroup: "soundGroup",
  Composed: "composed",
} as const;

export interface ClipSaveRequest {
  startMs: number;
  endMs: number;
  cuts: number[] | null;
  fragments: ClipFragmentRequest[];
  joinNext: string | null;
}

export type ClipState = "Published" | "Pending" | "Rejected";

export const ComposeOutcomes = {
  Used: "used",
  OnePiece: "onePiece",
  Missing: "missing",
  TooManyPieces: "tooManyPieces",
  RepeatedPiece: "repeatedPiece",
  Idea: "idea",
  LowScore: "lowScore",
  SingleWords: "singleWords",
  Proposed: "proposed",
  TooLong: "tooLong",
  NearRepeat: "nearRepeat",
  NotNeeded: "notNeeded",
  Reads: "reads",
  Fits: "fits",
  NoCategory: "noCategory",
  Inventory: "inventory",
  Noisy: "noisy",
  Join: "join",
  Heard: "heard",
} as const;

export interface ComposedLineDto {
  text: string;
  key: string;
  pieces: ComposedPieceDto[];
  missing: string[];
  score: number | null;
  review: string | null;
  lowScore: boolean;
  swaps: ComposedSwapDto[] | null;
}

export type ComposedOrigin = "Pass" | "Request" | "Typed";

export interface ComposedPieceDto {
  itemId: string;
  itemName: string;
  sourceName: string;
  startMs: number;
  endMs: number;
  text: string;
  context: string;
  sourceRemoved: boolean;
  take: number;
  takes: ComposedTakeDto[];
  key: string;
  join: string | null;
}

export interface ComposedPieceRef {
  itemId: string;
  startMs: number;
  endMs: number;
  key: string | null;
}

export interface ComposedPiecesRequest {
  pieces: ComposedPieceRef[];
}

export interface ComposedSwapDto {
  missing: string;
  text: string;
  key: string;
  itemId: string;
  startMs: number;
  endMs: number;
  replaces: string;
  line: string;
}

export interface ComposedTakeDto {
  itemId: string;
  itemName: string;
  startMs: number;
  endMs: number;
  context: string;
  clean: number;
}

export interface ComposerCharacterDto {
  voiceId: string;
  name: string;
  words: number;
  runs: number;
  version: string;
}

export interface ComposerConsoleDto {
  projectId: string;
  trimmed: boolean;
  entries: ComposerLogEntryDto[];
}

export interface ComposerDto {
  projectId: string;
  characters: ComposerCharacterDto[];
  model: string | null;
  blocked: string | null;
  noticeSeen: boolean;
}

export interface ComposerLineRequest {
  voiceId: string;
  text: string;
}

export interface ComposerLogEntryDto {
  sequence: number;
  utc: string;
  voiceName: string;
  categoryName: string | null;
  request: string | null;
  model: string;
  lines: ComposerLogLineDto[];
}

export interface ComposerLogLineDto {
  line: string;
  outcome: string;
  score: number | null;
  review: string | null;
  part: string | null;
}

export interface ComposerMontageRequest {
  voiceId: string;
  pieces: ComposedPieceRef[];
  origin: ComposedOrigin;
  model: string | null;
}

export interface ComposerProgressDto {
  projectId: string;
  running: boolean;
  voiceId: string | null;
  voiceName: string | null;
  request: string | null;
  model: string | null;
  stage: string | null;
  round: number;
  rounds: number;
  startedUtc: string | null;
  wanted: number;
  good: number;
  reviewMin: number;
  roundLog: ComposerRoundDto[] | null;
  paused: boolean;
}

export interface ComposerProposalsDto {
  voiceId: string;
  model: string;
  proposals: ComposedLineDto[];
  cancelled: boolean;
}

export interface ComposerProposeRequest {
  voiceId: string;
  request: string;
  exclude: string[] | null;
}

export interface ComposerRoundDto {
  round: number;
  asked: number;
  lines: ComposerLogLineDto[];
}

export const ComposerStages = {
  Writing: "writing",
  Preparing: "preparing",
  Ideas: "ideas",
  Lines: "lines",
  Reviewing: "reviewing",
} as const;

export interface CompositionCharacterDto {
  voiceId: string;
  name: string;
  words: number;
  runs: number;
  composed: number;
  target: number;
  pendingPass: number;
}

export interface CompositionDto {
  enabled: boolean;
  stage: CompositionStage;
  percent: number | null;
  voiceName: string | null;
  composed: number;
  target: number;
  model: string | null;
  characters: CompositionCharacterDto[];
  pendingPass: number;
  perCategory: number;
}

export type CompositionStage = "Waiting" | "Inventory" | "Proposing" | "Montaging" | "Storing" | "Done" | "Paused";

export interface DeleteCheckDto {
  id: string;
  sizeBytes: number;
  fileCount: number;
  fitsRecycleBin: boolean;
  reasonCode: string | null;
}

export interface DiagnosticEventDto {
  time: string;
  level: string;
  code: string;
  args: Record<string, string>;
  detail: string | null;
  source: string;
}

export const DiagnosticLevels = {
  Info: "info",
  Warning: "warning",
  Error: "error",
} as const;

export interface DiagnosticReportRequest {
  events: DiagnosticEventDto[];
}

export interface DriveDto {
  path: string;
  name: string;
  label: string | null;
  freeBytes: number | null;
  totalBytes: number | null;
}

export const ErrorCodes = {
  Unexpected: "unexpected",
  InvalidRequest: "request.invalid",
  HostUnreachable: "host.unreachable",
  HostIncompatible: "host.incompatible",
  HostDataInUse: "host.data_in_use",
  LanguageUnsupported: "settings.language_unsupported",
  FirstStartRequired: "settings.first_start_required",
  LibraryNotConfigured: "library.not_configured",
  LibraryRootUnavailable: "library.root_unavailable",
  LibraryPathInvalid: "library.path_invalid",
  LibraryNotWritable: "library.not_writable",
  LibraryNested: "library.nested",
  LibraryMoveConflict: "library.move_conflict",
  LibraryMoveFailed: "library.move_failed",
  LibraryMovePartial: "library.move_partial",
  LibraryNotEnoughSpace: "library.not_enough_space",
  ProjectNameEmpty: "project.name_empty",
  ProjectNameTooLong: "project.name_too_long",
  ProjectNameInvalid: "project.name_invalid",
  ProjectNameTaken: "project.name_taken",
  ProjectFolderExists: "project.folder_exists",
  ProjectNotFound: "project.not_found",
  ProjectUnreadable: "project.unreadable",
  ProjectDuplicate: "project.duplicate",
  ProjectCreateFailed: "project.create_failed",
  ProjectRenameBlocked: "project.rename_blocked",
  ProjectDeleteBlocked: "project.delete_blocked",
  ProjectCoverInvalid: "project.cover_invalid",
  ProjectCoverMissing: "project.cover_missing",
  ProjectCoverFailed: "project.cover_failed",
  ProjectCopyRunning: "project.copy_running",
  ProjectCopyNoSpace: "project.copy_no_space",
  ProjectCopyFailed: "project.copy_failed",
  ProjectCopyCancelled: "project.copy_cancelled",
  RecycleBinTooLarge: "recycle_bin.too_large",
  RecycleBinUnavailable: "recycle_bin.unavailable",
  StorageNewerVersion: "storage.newer_version",
  StorageFailed: "storage.failed",
  ModelsGpuUnavailable: "models.gpu_unavailable",
  ModelsDiskSpaceInsufficient: "models.disk_space_insufficient",
  ModelsDownloadInterrupted: "models.download_interrupted",
  ModelsDownloadFailed: "models.download_failed",
  ModelsVerificationFailed: "models.verification_failed",
  ModelsInstallFailed: "models.install_failed",
  ModelsEngineCheckFailed: "models.engine_check_failed",
  ModelsNotReady: "models.not_ready",
  ModelsLlmLoadFailed: "models.llm_load_failed",
  ModelsLlmNotFound: "models.llm_not_found",
  ModelsLlmInUse: "models.llm_in_use",
  ModelsImportInvalid: "models.import_invalid",
  ModelsImportFailed: "models.import_failed",
  ModelsImportPartMissing: "models.import_part_missing",
  SettingsOutOfRange: "settings.out_of_range",
  TemplateNotFound: "template.not_found",
  TemplateNameEmpty: "template.name_empty",
  TemplateNameTooLong: "template.name_too_long",
  TemplateNameTaken: "template.name_taken",
  TemplateReadOnly: "template.read_only",
  TemplateEmpty: "template.empty",
  TemplateLastCategory: "template.last_category",
  CategoryNotFound: "category.not_found",
  CategoryNameEmpty: "category.name_empty",
  CategoryNameTooLong: "category.name_too_long",
  CategoryNameInvalid: "category.name_invalid",
  CategoryNameTaken: "category.name_taken",
  ProjectLastCategory: "project.last_category",
  ProjectTemplateMissing: "project.template_missing",
  SourceNotFound: "source.not_found",
  SourcePathInvalid: "source.path_invalid",
  SourceFileUnsupported: "source.file_unsupported",
  SourceFolderEmpty: "source.folder_empty",
  SourceNoAudio: "source.no_audio",
  SourceDuplicate: "source.duplicate",
  SourceCopyFailed: "source.copy_failed",
  SourceDiskFull: "source.disk_full",
  SourceOriginUnavailable: "source.origin_unavailable",
  SourceToolsMissing: "source.tools_missing",
  SourceRangeInvalid: "source.range_invalid",
  SourceRangeNotAllowed: "source.range_not_allowed",
  SourceLanguageUnsupported: "source.language_unsupported",
  SourceLanguageFailed: "source.language_failed",
  SourceRemoveBlocked: "source.remove_blocked",
  SourceAudioFailed: "source.audio_failed",
  SourceFolderTooLarge: "source.folder_too_large",
  SourceFolderInLibrary: "source.folder_in_library",
  LinkInvalid: "link.invalid",
  LinkUnsupportedSite: "link.unsupported_site",
  LinkPlaylist: "link.playlist",
  LinkLive: "link.live",
  LinkProtected: "link.protected",
  LinkUnavailable: "link.unavailable",
  LinkCheckFailed: "link.check_failed",
  LinkDownloadFailed: "link.download_failed",
  VoiceNotFound: "voice.not_found",
  VoiceNameEmpty: "voice.name_empty",
  VoiceNameTooLong: "voice.name_too_long",
  VoiceNameInvalid: "voice.name_invalid",
  VoiceNameTaken: "voice.name_taken",
  PhraseNotFound: "voice.phrase_not_found",
  ItemNotPrepared: "voice.item_not_prepared",
  PreparationFailed: "voice.prepare_failed",
  VoiceVideoNone: "voice.video_none",
  VoiceVideoLink: "voice.video_link",
  VoiceVideoMissing: "voice.video_missing",
  VoiceVideoFailed: "voice.video_failed",
  ExtractionFailed: "extraction.failed",
  ExtractionNotReady: "extraction.not_ready",
  ClipNotFound: "clip.not_found",
  ClipAudioFailed: "clip.audio_failed",
  ClipEditInvalid: "clip.edit_invalid",
  ClipChanged: "clip.changed",
  ClipDiskFull: "clip.disk_full",
  ClipUndoUnavailable: "clip.undo_unavailable",
  ClipDeleteBlocked: "clip.delete_blocked",
  ComposerFailed: "composer.failed",
  ComposerLineInvalid: "composer.line_invalid",
  ComposerNotReady: "composer.not_ready",
  AssistantFailed: "assistant.failed",
  AssistantNotReady: "assistant.not_ready",
  AssistantGone: "assistant.gone",
  ExportProfileNotFound: "export.profile_not_found",
  ExportProfileNameEmpty: "export.profile_name_empty",
  ExportProfileNameTooLong: "export.profile_name_too_long",
  ExportProfileNameTaken: "export.profile_name_taken",
  ExportProfileReadOnly: "export.profile_read_only",
  ExportProfileInvalid: "export.profile_invalid",
  ExportFolderUnavailable: "export.folder_unavailable",
  ExportBlocked: "export.blocked",
  ExportNameTaken: "export.name_taken",
  ExportDiskFull: "export.disk_full",
  ExportFailed: "export.failed",
  ExportProfileNameInvalid: "export.profile_name_invalid",
  ExportFolderInLibrary: "export.folder_in_library",
  ExportFileInUse: "export.file_in_use",
  ExportIncomplete: "export.incomplete",
  ExportToolsMissing: "export.tools_missing",
  FilesNotFound: "files.not_found",
  FilesAccessDenied: "files.access_denied",
  FilesNameInvalid: "files.name_invalid",
  FilesExists: "files.exists",
  FilesFailed: "files.failed",
} as const;

export const EventCodes = {
  HostStarted: "host.started",
  HostRestarted: "host.restarted",
  FirstStartCompleted: "settings.first_start_completed",
  LanguageChanged: "settings.language_changed",
  TextsUntranslated: "settings.texts_untranslated",
  LibraryOpened: "library.opened",
  LibraryChanged: "library.changed",
  LibraryMoved: "library.moved",
  LibraryOldCopyLeft: "library.old_copy_left",
  LibraryMoveIncomplete: "library.move_incomplete",
  ProjectCreated: "project.created",
  ProjectRenamed: "project.renamed",
  ProjectRenameIncomplete: "project.rename_incomplete",
  ProjectLeftover: "project.leftover",
  ProjectRecycled: "project.recycled",
  ProjectOpened: "project.opened",
  ProjectDeletedPermanently: "project.deleted_permanently",
  ProjectCoverSet: "project.cover_set",
  ProjectCoverRemoved: "project.cover_removed",
  ProjectCopied: "project.copied",
  DiagnosticsPruned: "diagnostics.pruned",
  ModelsProvisioningStarted: "models.provisioning_started",
  ModelsPackageReady: "models.package_ready",
  ModelsEngineVerified: "models.engine_verified",
  ModelsProvisioningCompleted: "models.provisioning_completed",
  ModelsLlmActivated: "models.llm_activated",
  ModelsLlmImported: "models.llm_imported",
  ModelsLlmRemoved: "models.llm_removed",
  ModelsLlmLoaded: "models.llm_loaded",
  ModelsLlmReleased: "models.llm_released",
  ProcessingSettingsChanged: "settings.processing_changed",
  TemplateCreated: "template.created",
  TemplateRenamed: "template.renamed",
  TemplateDeleted: "template.deleted",
  TemplateCategoryRemoved: "template.category_removed",
  BuiltInTemplateUpdated: "template.builtin_updated",
  ProjectTemplateChosen: "project.template_chosen",
  ProjectTemplateChanged: "project.template_changed",
  BuiltInTemplateUpdateAvailable: "template.builtin_update_available",
  BuiltInTemplateUpdateAccepted: "template.builtin_update_accepted",
  BuiltInTemplateUpdateKept: "template.builtin_update_kept",
  SourceAdded: "source.added",
  SourceRemoved: "source.removed",
  SourceItemReady: "source.item_ready",
  SourceItemWatched: "source.item_watched",
  SourceDuplicateSkipped: "source.duplicate_skipped",
  SourceLanguageDetected: "source.language_detected",
  SourceLanguageChosen: "source.language_chosen",
  SourceOriginLost: "source.origin_lost",
  SourceOriginBack: "source.origin_back",
  SourceItemsGone: "source.items_gone",
  SourceItemsKept: "source.items_kept",
  SourceItemsExcluded: "source.items_excluded",
  SourceItemsIncluded: "source.items_included",
  SourceItemsRemoved: "source.items_removed",
  SourceRepeatsCompared: "source.repeats_compared",
  LinkToolUpdated: "link.tool_updated",
  LinkToolUpdateFailed: "link.tool_update_failed",
  PreparationDone: "voice.prepared",
  PreparationRetried: "voice.prepare_retried",
  VoiceAdded: "voice.added",
  VoiceRenamed: "voice.renamed",
  VoiceRemoved: "voice.removed",
  VoiceStrictnessChanged: "voice.strictness_changed",
  VoiceMomentCut: "voice.moment_cut",
  SourceAnswered: "voice.source_answered",
  NewVoiceNamed: "voice.new_named",
  NewVoiceSetAside: "voice.new_set_aside",
  GpuChosen: "models.gpu_chosen",
  ExtractionStarted: "extraction.started",
  ExtractionPaused: "extraction.paused",
  ExtractionResumed: "extraction.resumed",
  ExtractionCancelled: "extraction.cancelled",
  ProjectWorkPaused: "project.work_paused",
  ProjectWorkResumed: "project.work_resumed",
  ExtractionDone: "extraction.item_done",
  ExtractionRetried: "extraction.item_retried",
  ExtractionFailedRetried: "extraction.failed_retried",
  TranslationFailed: "extraction.translation_failed",
  ClassificationRetried: "extraction.classification_retried",
  ClipEdited: "clip.edited",
  ClipRejected: "clip.rejected",
  ClipRecovered: "clip.recovered",
  ClipsDeleted: "clip.deleted",
  ClipUndone: "clip.undone",
  CompositionDone: "composer.pass_done",
  CompositionFailed: "composer.pass_failed",
  ComposedSaved: "composer.saved",
  CompositionRestarted: "composer.restarted",
  LibraryReextracted: "clip.library_reextracted",
  LibraryReextractedVoice: "clip.library_reextracted_voice",
  LibraryRecut: "clip.library_recut",
  ClipsRecut: "clip.recut",
  ReclassifyRequested: "clip.reclassify_requested",
  ReclassifyDone: "clip.reclassify_done",
  ExportDone: "export.done",
  ExportCancelled: "export.cancelled",
  ExportProfileCreated: "export.profile_created",
  ExportProfileChanged: "export.profile_changed",
  ExportProfileDeleted: "export.profile_deleted",
  ExportFolderChanged: "export.folder_changed",
  ExportFileUntouched: "export.file_untouched",
  AssistantActed: "assistant.acted",
  AssistantAnswered: "assistant.answered",
  AssistantChecked: "assistant.checked",
  AssistantDrafted: "assistant.drafted",
  AssistantWeb: "assistant.web",
  RetentionDone: "retention.done",
  RetentionFailed: "retention.failed",
  ProjectRestored: "project.restored",
  DiagnosticsDayFull: "diagnostics.day_full",
  LibraryMoveRecovered: "library.move_recovered",
  UpdateAvailable: "update.available",
  UpdateCheckFailed: "update.check_failed",
  UpdateCurrent: "update.current",
  FolderCreated: "files.folder_created",
  HostIdleStopped: "host.idle_stopped",
  HostHandedOver: "host.handed_over",
} as const;

export interface ExportCharacterDto {
  id: string;
  name: string;
  published: number;
  pending: number;
}

export interface ExportFolderDto {
  folder: string;
  isDefault: boolean;
}

export interface ExportFolderRequest {
  path: string;
}

export const ExportFormats = {
  Wav: "wav",
  Flac: "flac",
  Opus: "opus",
  Mp3: "mp3",
  Vorbis: "vorbis",
  Aac: "aac",
  OverlayOpusKbps: 96,
  MinKbps: 32,
  MaxKbps: 320,
} as const;

export interface ExportHistoryDto {
  id: number;
  profileName: string;
  target: ExportTarget;
  voiceName: string | null;
  path: string;
  files: number;
  voicelines: number;
  utc: string;
}

export type ExportOutcome = "Running" | "Done" | "Cancelled" | "Failed";

export interface ExportPreviewDto {
  projectId: string;
  profileId: string;
  target: ExportTarget;
  voiceId: string | null;
  destination: string;
  fileName: string | null;
  files: number;
  voicelines: ExportVoicelineDto[];
  pending: number;
  otherCategories: number;
  longClips: number;
  sync: ExportSyncDto | null;
  characters: ExportCharacterDto[];
  blocked: string | null;
  previousUtc: string | null;
  profileName: string | null;
}

export interface ExportProfileDto {
  id: string;
  name: string;
  builtIn: boolean;
  target: ExportTarget;
  format: string;
  bitrateKbps: number | null;
  sampleRate: number;
  lastUsedUtc: string | null;
  folderName: string;
}

export interface ExportProfileRequest {
  name: string;
  target: ExportTarget;
  format: string;
  bitrateKbps: number | null;
  sampleRate: number;
}

export interface ExportRequest {
  profileId: string;
  voiceId: string | null;
}

export interface ExportRunDto {
  projectId: string;
  profileId: string;
  profileName: string;
  target: ExportTarget;
  outcome: ExportOutcome;
  done: number;
  total: number;
  path: string;
  sync: ExportSyncDto | null;
  voicelines: number;
  variants: number;
  bytes: number;
  error: string | null;
  errorArgs: Record<string, string> | null;
  startedUtc: string;
}

export interface ExportStateDto {
  projectId: string;
  profiles: ExportProfileDto[];
  folder: ExportFolderDto;
  lastProfileId: string | null;
  lastVoiceId: string | null;
  lastAllCharacters: boolean;
  run: ExportRunDto | null;
  history: ExportHistoryDto[];
}

export interface ExportSyncDto {
  added: number;
  changed: number;
  removed: number;
  same: number;
  untouched: number;
}

export type ExportTarget = "AudioFolder" | "Cvo";

export interface ExportVoicelineDto {
  categoryId: string;
  name: string;
  variants: number;
}

export interface ExtractionConsoleDto {
  projectId: string;
  itemId: string;
  activity: ModelActivity;
  trimmed: boolean;
  responses: ModelResponseDto[];
  restored: number;
}

export interface ExtractionDto {
  projectId: string;
  run: ExtractionRun;
  canStart: boolean;
  blocked: string | null;
  prepared: number;
  extracted: number;
  published: number;
  pending: number;
  secondsLeft: number | null;
  voices: ExtractionVoiceDto[];
  activeCategories: number;
  noiseReduction: boolean;
  items: ExtractionItemDto[];
  composition: CompositionDto | null;
  secondsWorked: number;
  workPaused: boolean;
  files: number;
  sourcesBusy: boolean;
  translates: boolean;
}

export interface ExtractionItemDto {
  itemId: string;
  sourceId: string;
  name: string;
  sourceName: string;
  stage: ExtractionStage;
  percent: number | null;
  published: number;
  pending: number;
  error: string | null;
  new: boolean;
  modelResponses: number;
}

export type ExtractionRun = "Stopped" | "Running" | "Paused";

export type ExtractionStage = "Preparing" | "Queued" | "Classifying" | "Cleaning" | "Publishing" | "Done" | "Failed";

export interface ExtractionVoiceDto {
  id: string;
  name: string;
  references: number;
  progress: number | null;
  recognized: boolean;
  published: number;
}

export interface FirstStartRequest {
  language: string;
  libraryRoot: string;
}

export interface FolderCreateRequest {
  parent: string;
  name: string;
}

export interface FolderEntryDto {
  name: string;
  path: string;
  isFolder: boolean;
  modifiedUtc: string | null;
  sizeBytes: number | null;
  folders: number | null;
  empty: boolean | null;
  readable: boolean;
}

export interface FolderListDto {
  path: string;
  parent: string | null;
  parts: PathPartDto[];
  entries: FolderEntryDto[];
}

export interface FolderListRequest {
  path: string;
  extensions: string[] | null;
}

export interface GpuChoiceRequest {
  uuid: string;
}

export interface GpuDto {
  name: string | null;
  memoryBytes: number | null;
  driverVersion: string | null;
  computeCapability: string | null;
  status: GpuStatus;
  uuid: string | null;
}

export type GpuStatus = "Compatible" | "NotFound" | "BelowFloor" | "DriverTooOld" | "Unsupported";

export interface HostEventDto {
  kind: string;
  data: Record<string, string>;
}

export const HostEventKinds = {
  ProjectsChanged: "projects.changed",
  LibraryChanged: "library.changed",
  LibraryMoveProgress: "library.move.progress",
  ProjectDuplicateProgress: "projects.duplicate.progress",
  SettingsChanged: "settings.changed",
  DiagnosticsAdded: "diagnostics.added",
  ModelsChanged: "models.changed",
  ModelsProgress: "models.progress",
  TemplatesChanged: "templates.changed",
  SourcesChanged: "sources.changed",
  SourcesProgress: "sources.progress",
  SourcesDuplicate: "sources.duplicate",
  VoicesChanged: "voices.changed",
  PreparationProgress: "preparation.progress",
  ExtractionChanged: "extraction.changed",
  ExtractionProgress: "extraction.progress",
  ExtractionConsole: "extraction.console",
  ComposerProgress: "composer.progress",
  ClipsChanged: "clips.changed",
  ExportsChanged: "exports.changed",
  ExportProgress: "exports.progress",
  ProjectOpenChanged: "projects.open_changed",
  AssistantChanged: "assistant.changed",
} as const;

export const HostExitCodes = {
  StartupError: 3,
  DataInUse: 4,
  StartupErrorFile: "host-startup-error.json",
} as const;

export const InstanceClients = {
  Desktop: "desktop",
  Web: "web",
} as const;

export interface InstanceNoteDto {
  client: string;
  processId: number;
  startedUtc: string;
  address: string | null;
  launcher: string | null;
}

export interface InventoryDto {
  voiceId: string;
  name: string;
  words: InventoryWordDto[];
  runs: number;
  whole: number;
  phrases: InventoryRunDto[] | null;
  version: string;
  joined: number;
}

export interface InventoryJoinDto {
  places: JoinPlaceDto[];
  durationMs: number;
  pieces: ComposedPieceRef[];
}

export interface InventoryRunDto {
  text: string;
  key: string;
  itemId: string;
  startMs: number;
  endMs: number;
  join: InventoryJoinDto | null;
}

export interface InventoryWordDto {
  text: string;
  count: number;
  cuttable: boolean;
}

export interface ItemVoicesDto {
  characters: string[];
  speechMs: number;
  unrecognizedMs: number;
  askForVoices: boolean;
}

export interface JoinPlaceDto {
  kind: string;
  word: string | null;
}

export interface LanguageRequest {
  language: string;
}

export const Languages = {
  Spanish: "es",
  English: "en",
} as const;

export const LanguagesRoster = [{"code":"en","nativeName":"English","englishName":"English","flag":"gb","culture":"en-US","plurals":["one","other"],"translated":false},{"code":"es","nativeName":"Espa\u00F1ol","englishName":"Spanish","flag":"es","culture":"es-ES","plurals":["one","many","other"],"translated":false},{"code":"fr","nativeName":"Fran\u00E7ais","englishName":"French","flag":"fr","culture":"fr-FR","plurals":["one","many","other"],"translated":true},{"code":"de","nativeName":"Deutsch","englishName":"German","flag":"de","culture":"de-DE","plurals":["one","other"],"translated":true},{"code":"it","nativeName":"Italiano","englishName":"Italian","flag":"it","culture":"it-IT","plurals":["one","many","other"],"translated":true},{"code":"pt-BR","nativeName":"Portugu\u00EAs (Brasil)","englishName":"Portuguese (Brazil)","flag":"br","culture":"pt-BR","plurals":["one","many","other"],"translated":true},{"code":"pt-PT","nativeName":"Portugu\u00EAs (Portugal)","englishName":"Portuguese (Portugal)","flag":"pt","culture":"pt-PT","plurals":["one","many","other"],"translated":true},{"code":"nl","nativeName":"Nederlands","englishName":"Dutch","flag":"nl","culture":"nl-NL","plurals":["one","other"],"translated":true},{"code":"pl","nativeName":"Polski","englishName":"Polish","flag":"pl","culture":"pl-PL","plurals":["one","few","many","other"],"translated":true},{"code":"cs","nativeName":"\u010Ce\u0161tina","englishName":"Czech","flag":"cz","culture":"cs-CZ","plurals":["one","few","other"],"translated":true},{"code":"sk","nativeName":"Sloven\u010Dina","englishName":"Slovak","flag":"sk","culture":"sk-SK","plurals":["one","few","other"],"translated":true},{"code":"hu","nativeName":"Magyar","englishName":"Hungarian","flag":"hu","culture":"hu-HU","plurals":["one","other"],"translated":true},{"code":"ro","nativeName":"Rom\u00E2n\u0103","englishName":"Romanian","flag":"ro","culture":"ro-RO","plurals":["one","few","other"],"translated":true},{"code":"sv","nativeName":"Svenska","englishName":"Swedish","flag":"se","culture":"sv-SE","plurals":["one","other"],"translated":true},{"code":"da","nativeName":"Dansk","englishName":"Danish","flag":"dk","culture":"da-DK","plurals":["one","other"],"translated":true},{"code":"nb-NO","nativeName":"Norsk bokm\u00E5l","englishName":"Norwegian Bokm\u00E5l","flag":"no","culture":"nb-NO","plurals":["one","other"],"translated":true},{"code":"fi","nativeName":"Suomi","englishName":"Finnish","flag":"fi","culture":"fi-FI","plurals":["one","other"],"translated":true},{"code":"el","nativeName":"\u0395\u03BB\u03BB\u03B7\u03BD\u03B9\u03BA\u03AC","englishName":"Greek","flag":"gr","culture":"el-GR","plurals":["one","other"],"translated":true},{"code":"uk","nativeName":"\u0423\u043A\u0440\u0430\u0457\u043D\u0441\u044C\u043A\u0430","englishName":"Ukrainian","flag":"ua","culture":"uk-UA","plurals":["one","few","many","other"],"translated":true},{"code":"ja","nativeName":"\u65E5\u672C\u8A9E","englishName":"Japanese","flag":"jp","culture":"ja-JP","plurals":["other"],"translated":true},{"code":"ko","nativeName":"\uD55C\uAD6D\uC5B4","englishName":"Korean","flag":"kr","culture":"ko-KR","plurals":["other"],"translated":true},{"code":"zh-Hans","nativeName":"\u7B80\u4F53\u4E2D\u6587","englishName":"Chinese (Simplified)","flag":"cn","culture":"zh-CN","plurals":["other"],"translated":true},{"code":"zh-Hant","nativeName":"\u7E41\u9AD4\u4E2D\u6587","englishName":"Chinese (Traditional)","flag":"tw","culture":"zh-TW","plurals":["other"],"translated":true},{"code":"hi","nativeName":"\u0939\u093F\u0928\u094D\u0926\u0940","englishName":"Hindi","flag":"in","culture":"hi-IN","plurals":["one","other"],"translated":true},{"code":"th","nativeName":"\u0E44\u0E17\u0E22","englishName":"Thai","flag":"th","culture":"th-TH","plurals":["other"],"translated":true},{"code":"vi","nativeName":"Ti\u1EBFng Vi\u1EC7t","englishName":"Vietnamese","flag":"vn","culture":"vi-VN","plurals":["other"],"translated":true},{"code":"id","nativeName":"Bahasa Indonesia","englishName":"Indonesian","flag":"id","culture":"id-ID","plurals":["other"],"translated":true},{"code":"tr","nativeName":"T\u00FCrk\u00E7e","englishName":"Turkish","flag":"tr","culture":"tr-TR","plurals":["one","other"],"translated":true},{"code":"ar","nativeName":"\u0627\u0644\u0639\u0631\u0628\u064A\u0629","englishName":"Arabic","flag":"sa","culture":"ar-SA","plurals":["zero","one","two","few","many","other"],"translated":true},{"code":"ru","nativeName":"\u0420\u0443\u0441\u0441\u043A\u0438\u0439","englishName":"Russian","flag":"ru","culture":"ru-RU","plurals":["one","few","many","other"],"translated":true}] as const;

export const LanguagesSupported = ["en","es","fr","de","it","pt-BR","pt-PT","nl","pl","cs","sk","hu","ro","sv","da","nb-NO","fi","el","uk","ja","ko","zh-Hans","zh-Hant","hi","th","vi","id","tr","ar","ru"] as const;

export interface LaunchDto {
  launch: string;
}

export type LibraryChangeMode = "Move" | "Switch";

export interface LibraryChangeRequest {
  path: string;
  mode: LibraryChangeMode;
}

export interface LibraryCheckDto {
  path: string;
  exists: boolean;
  writable: boolean;
  isEmpty: boolean;
  projectsFound: number;
  driveName: string | null;
  freeBytes: number | null;
  moveBytes: number;
  moveConflicts: string[];
  sameAsCurrent: boolean;
  problemCode: string | null;
}

export interface LibraryCheckRequest {
  path: string;
}

export const LibraryColumns = {
  Clip: "clip",
  Character: "character",
  Category: "category",
  State: "state",
} as const;

export interface LibraryDto {
  root: string | null;
  configured: boolean;
  available: boolean;
  projectCount: number;
  usedBytes: number;
  driveName: string | null;
  freeBytes: number | null;
  totalBytes: number | null;
  recovery: LibraryRecoveryDto | null;
}

export interface LibraryOrderDto {
  column: string | null;
  descending: boolean;
}

export interface LibraryRecoveryDto {
  kind: string;
  from: string;
  to: string;
  projects: number;
}

export const LibraryRecoveryDtoValues = {
  Undone: "undone",
  Finished: "finished",
} as const;

export interface LibraryReextractRequest {
  keepReviewed: boolean;
  voiceId: string | null;
  onlyCut: boolean;
}

export interface LicenseItemDto {
  name: string;
  version: string | null;
  license: string;
  notice: string;
  text: string | null;
  url: string | null;
}

export interface LicensesDto {
  version: string;
  license: string;
  licenseText: string;
  notice: string;
  included: LicenseItemDto[];
  downloaded: LicenseItemDto[];
  notices: string;
}

export interface LinkCheckDto {
  url: string;
  accepted: boolean;
  refusalCode: string | null;
  title: string | null;
  uploader: string | null;
  site: string | null;
  durationMs: number | null;
  audioBytesEstimate: number | null;
}

export interface LinkCheckRequest {
  url: string;
}

export interface LlmDto {
  id: string;
  name: string;
  quantization: string | null;
  source: LlmSource;
  sizeBytes: number;
  gpuMemoryBytes: number | null;
  state: PackageState;
  doneBytes: number;
  active: boolean;
  errorCode: string | null;
  gpuMemoryMeasured: boolean;
  slowerOnThisCard: boolean;
  minSystemMemoryBytes: number | null;
  systemMemoryShort: boolean;
  suggestedForThisPc: boolean;
  activatesWhenReady: boolean;
  recommended: boolean;
  readsImages: boolean;
}

export const LlmExtraMemory = {
  DefaultMib: 2048,
} as const;

export interface LlmExtraMemoryRequest {
  mib: number;
}

export interface LlmImportRequest {
  path: string;
}

export interface LlmRuntimeDto {
  state: LlmRuntimeState;
  llmId: string | null;
  gpuMemoryBytes: number | null;
  errorCode: string | null;
  errorReason: string | null;
  partlyInSystemMemory: boolean;
  extraMemoryMib: number | null;
}

export type LlmRuntimeState = "NotLoaded" | "Loading" | "Loaded" | "Failed";

export type LlmSource = "Recommended" | "Imported";

export const LlmWebRequests = {
  Default: 30,
} as const;

export interface LlmWebRequestsRequest {
  requests: number;
}

export const MediaExtensionsVideo = ["mp4","mkv","avi","mov","webm","m4v","wmv","flv","ts","mts","m2ts","mpg","mpeg","3gp","ogv"] as const;

export const MediaExtensionsAudio = ["mp3","wav","flac","m4a","aac","ogg","oga","opus","wma","aif","aiff","mka","ac3","eac3"] as const;

export type ModelActivity = "Idle" | "Loading" | "Classifying" | "Checking" | "Translating";

export const ModelGroups = {
  Engine: "engine",
  Audio: "audio",
  Tools: "tools",
} as const;

export interface ModelLineDto {
  fragment: string;
  categoryId: string | null;
  categoryName: string | null;
  fits: boolean | null;
  reason: string;
}

export interface ModelPackageDto {
  id: string;
  group: string;
  state: PackageState;
  downloadBytes: number;
  doneBytes: number;
  errorCode: string | null;
}

export interface ModelResponseDto {
  sequence: number;
  kind: ModelResponseKind;
  batch: number;
  batches: number;
  attempt: number;
  oneByOne: boolean;
  lines: ModelLineDto[];
}

export type ModelResponseKind = "Classification" | "Check" | "Retry";

export interface ModelStorageDto {
  folder: string;
  usedBytes: number;
  driveName: string | null;
  freeBytes: number | null;
  requiredBytes: number;
  installedBytes: number;
}

export interface ModelsDto {
  gpu: GpuDto;
  storage: ModelStorageDto;
  provisioning: ProvisioningDto;
  packages: ModelPackageDto[];
  llms: LlmDto[];
  runtime: LlmRuntimeDto;
  ready: boolean;
  gpus: GpuDto[] | null;
  chosenGpu: string | null;
  systemMemoryBytes: number | null;
  offerRecommended: boolean;
  extraMemoryMib: number;
  extraMemoryChoicesMib: number[] | null;
  webRequests: number;
  webRequestsChoices: number[] | null;
}

export interface MomentPhrasesDto {
  itemId: string;
  windowStartMs: number;
  windowEndMs: number;
  phrases: PhraseDto[];
}

export interface MomentVideoDto {
  itemId: string;
  itemName: string;
  windowStartMs: number;
  windowEndMs: number;
  phraseStartMs: number;
  phraseEndMs: number;
  videoPath: string;
  originalPath: string;
}

export interface NameSaidDto {
  phraseId: string;
  text: string;
  startMs: number;
  endMs: number;
  start: number;
  length: number;
  items: number;
  moments: number;
}

export interface NewVoiceDto {
  id: string;
  phraseIds: string[];
  items: number;
  phrases: PhraseDto[];
  notOf: string[];
  listed: number;
}

export interface NewVoiceNameRequest {
  phraseIds: string[];
  voiceId: string | null;
  newVoiceName: string | null;
}

export interface NewVoiceSetAsideRequest {
  phraseIds: string[];
}

export interface OpenProjectDto {
  projectId: string | null;
  name: string | null;
}

export type PackageState = "Missing" | "Waiting" | "Downloading" | "Paused" | "Installing" | "Checking" | "Ready" | "Failed";

export interface PathPartDto {
  name: string;
  path: string;
}

export interface PhraseDto {
  id: string;
  itemId: string;
  itemName: string;
  sourceId: string;
  sourceName: string;
  startMs: number;
  endMs: number;
  text: string;
  audioPath: string | null;
  label: PhraseLabelKind | null;
  voiceId: string | null;
  similarity: number | null;
  attributed: boolean;
  playStartMs: number | null;
  playEndMs: number | null;
  named: NameSaidDto | null;
}

export type PhraseLabelKind = "Voice" | "Other" | "Mixed" | "Noisy";

export interface PhraseLabelRequest {
  kind: PhraseLabelKind | null;
  voiceId: string | null;
  newVoiceName: string | null;
}

export interface PlaceDto {
  kind: string;
  path: string;
}

export const PlaceKinds = {
  Home: "home",
  Desktop: "desktop",
  Documents: "documents",
  Downloads: "downloads",
  Videos: "videos",
  Music: "music",
} as const;

export interface PlacesDto {
  separator: string;
  home: string;
  documents: string | null;
  places: PlaceDto[];
  drives: DriveDto[];
}

export type PreparationState = "NotReady" | "WaitingForModels" | "Queued" | "Transcribing" | "AnalyzingVoices" | "DetectingSounds" | "Prepared" | "Failed";

export const ProcessingLimits = {
  DefaultNoiseReduction: true,
  DefaultLevelVolume: true,
  DefaultEvenTone: false,
  DefaultRemoveEcho: false,
  DefaultMinSimilarity: 0.35,
  DefaultMargin: 0.1,
  DefaultClipMaxSeconds: 10,
  MinSimilarityLow: 0.1,
  MinSimilarityHigh: 0.7,
  MarginLow: 0,
  MarginHigh: 0.4,
  ClipSecondsLow: 2,
  ClipSecondsHigh: 30,
  DefaultComposition: false,
  DefaultCompositionPerCategory: 100,
  CompositionPerCategoryLow: 3,
} as const;

export interface ProcessingSettingsDto {
  noiseReduction: boolean;
  voiceMinSimilarity: number;
  voiceMargin: number;
  clipMaxSeconds: number;
  composition: boolean;
  composerNoticeSeen: boolean;
  compositionPerCategory: number;
  levelVolume: boolean;
  evenTone: boolean;
  removeEcho: boolean;
}

export interface ProjectAudioRequest {
  noiseReduction: boolean | null;
}

export interface ProjectCategoriesDto {
  projectId: string;
  template: ProjectTemplateDto | null;
  categories: ProjectCategoryDto[];
  noiseReductionOverride: boolean | null;
  noiseReductionDefault: boolean;
  compositionOverride: boolean | null;
  compositionDefault: boolean;
  levelVolumeOverride: boolean | null;
  levelVolumeDefault: boolean;
}

export interface ProjectCategoryDto {
  category: CategoryDto;
  enabled: boolean;
}

export interface ProjectCompositionRequest {
  composition: boolean | null;
}

export interface ProjectCreateRequest {
  name: string;
  templateId: string | null;
}

export interface ProjectDto {
  id: string;
  name: string;
  folderName: string;
  folderPath: string;
  createdUtc: string;
  openedUtc: string | null;
  sizeBytes: number;
  problemCode: string | null;
  template: ProjectTemplateDto | null;
  sourceCount: number;
  clipCount: number;
  pendingCount: number;
  voiceCount: number;
  cover: string | null;
}

export interface ProjectDuplicateInfoDto {
  id: string;
  name: string;
  sources: number;
  folders: number;
  files: number;
  durationMs: number;
  template: ProjectTemplateDto | null;
  voices: number;
  references: number;
  clips: number;
  clipBytes: number;
  dataBytes: number;
  audioBytes: number;
  audioShared: boolean;
  driveName: string | null;
  freeBytes: number | null;
}

export interface ProjectDuplicateRequest {
  name: string;
  sources: boolean;
  settings: boolean;
  voices: boolean;
  clips: boolean;
  templateId: string | null;
}

export interface ProjectLevelRequest {
  levelVolume: boolean | null;
}

export interface ProjectNameRequest {
  name: string;
}

export const ProjectNaming = {
  MaxLength: 80,
} as const;

export interface ProjectSourcesDto {
  projectId: string;
  sources: SourceDto[];
  audioBytes: number;
  durationMs: number | null;
  toolsReady: boolean;
  languageModelsReady: boolean;
  blockingCode: string | null;
  blockingArgs: Record<string, string>;
  repeats: SourceRepeatsDto | null;
}

export interface ProjectTemplateDto {
  templateId: string;
  name: string;
  templateDeleted: boolean;
  categoryCount: number;
  enabledCount: number;
}

export interface ProjectTemplateRequest {
  templateId: string;
}

export interface ProjectVoicesDto {
  projectId: string;
  voices: VoiceDto[];
  pool: PhraseDto[];
  poolAssigned: number;
  poolMore: number;
  poolItems: number;
  questions: SingleVoiceQuestionDto[];
  answered: AnsweredItemDto[];
  itemsPrepared: number;
  itemsTotal: number;
  itemsPreparing: number;
  modelsReady: boolean;
  minReferences: number;
  restartedItem: string | null;
  newVoices: NewVoiceDto[] | null;
  enough: VoicesEnoughDto | null;
}

export interface ProvisioningDto {
  running: boolean;
  paused: boolean;
  doneBytes: number;
  totalBytes: number;
  retryAtUtc: string | null;
  errorCode: string | null;
  errorArgs: Record<string, string>;
}

export interface ReclassifyProgressDto {
  done: number;
  total: number;
}

export const ReportCatalog = {
  MaxEvents: 300,
  IssueAddress: "https://github.com/crossvoice/CrossVoiceClipper/issues/new?template=bug_report.yml",
  MaxIssueText: 60000,
} as const;

export const ReportCatalogTokenKinds = ["project","source","file","folder","character","template","category","profile","link","name","value","library","export","user","computer","removed"] as const;

export interface ReportEventDto {
  time: string;
  level: string;
  code: string;
  args: Record<string, string>;
  detail: string | null;
  detailRemoved: boolean;
}

export interface ReportPreviewDto {
  system: ReportSystemDto;
  events: ReportEventDto[];
  errors: number;
  warnings: number;
}

export interface ReportPreviewRequest {
  language: string;
  words: Record<string, string>;
}

export interface ReportSystemDto {
  clipperVersion: string;
  language: string;
  operatingSystem: string;
  gpuName: string | null;
  gpuMemoryBytes: number | null;
  gpuDriver: string | null;
}

export interface RevealRequest {
  path: string;
}

export const SceneJoinKinds = {
  Pause: "pause",
  Word: "word",
} as const;

export interface SettingsDto {
  language: string | null;
  libraryRoot: string | null;
  firstStartCompleted: boolean;
}

export interface SingleVoiceQuestionDto {
  itemId: string;
  itemName: string;
  sourceId: string;
  sourceName: string;
  sourceKind: SourceKind;
  samples: PhraseDto[];
  suggestedVoiceId: string | null;
}

export const SoundGroups = {
  Laughter: "laughter",
  Screams: "screams",
  CryingWhimpering: "cryingWhimpering",
  SighsEffort: "sighsEffort",
} as const;

export interface SourceAddRequest {
  kind: SourceKind;
  paths: string[] | null;
  url: string | null;
  track: SourceTrackChoice | null;
}

export interface SourceAnswerRequest {
  voiceId: string | null;
  newVoiceName: string | null;
}

export interface SourceDto {
  id: string;
  kind: SourceKind;
  name: string;
  origin: string;
  addedUtc: string;
  items: SourceItemDto[];
  range: SourceRangeDto | null;
  language: string | null;
  languageManual: boolean;
  languageMixed: boolean;
  originUnavailable: boolean;
  audioBytes: number;
  uploaded: boolean;
  goneNotice: number;
}

export interface SourceFolderCheckDto {
  path: string;
  name: string;
  files: number;
  bytes: number;
  limit: number;
  problem: string | null;
  project: string | null;
}

export interface SourceFolderCheckRequest {
  path: string;
}

export interface SourceItemDto {
  id: string;
  name: string;
  relativePath: string | null;
  durationMs: number | null;
  state: SourceItemState;
  progressPercent: number | null;
  errorCode: string | null;
  errorArgs: Record<string, string>;
  language: SourceLanguageDto;
  audioBytes: number;
  audioPath: string | null;
  addedByWatch: boolean;
  preparation: PreparationState;
  preparationPercent: number | null;
  preparationErrorCode: string | null;
  voices: ItemVoicesDto | null;
  track: AudioTrackUsedDto | null;
  gone: boolean;
  goneKept: boolean;
  excluded: boolean;
  paused: boolean;
  repeats: SourceRepeatDto[] | null;
  leftOverFor: string | null;
}

export type SourceItemState = "Waiting" | "Downloading" | "Copying" | "DetectingLanguage" | "WaitingForModels" | "Ready" | "Failed" | "Duplicate";

export interface SourceItemsExcludeRequest {
  itemIds: string[];
  excluded: boolean;
}

export interface SourceItemsImpactDto {
  items: number;
  phrases: number;
  clips: number;
  published: number;
  composed: number;
  samples: number;
}

export interface SourceItemsRequest {
  itemIds: string[];
}

export type SourceKind = "File" | "Folder" | "Link";

export interface SourceLanguageDto {
  code: string | null;
  manual: boolean;
  doubtful: boolean;
  agreeing: number;
  counted: number;
}

export interface SourceLanguageRequest {
  language: string | null;
  itemId: string | null;
}

export const SourceLanguagesCodes = ["af","am","ar","as","az","ba","be","bg","bn","bo","br","bs","ca","cs","cy","da","de","el","en","es","et","eu","fa","fi","fo","fr","gl","gu","ha","haw","he","hi","hr","ht","hu","hy","id","is","it","ja","jw","ka","kk","km","kn","ko","la","lb","ln","lo","lt","lv","mg","mi","mk","ml","mn","mr","ms","mt","my","ne","nl","nn","no","oc","pa","pl","ps","pt","ro","ru","sa","sd","si","sk","sl","sn","so","sq","sr","su","sv","sw","ta","te","tg","th","tk","tl","tr","tt","uk","ur","uz","vi","yi","yo","zh","yue"] as const;

export interface SourceRangeDto {
  startMs: number;
  endMs: number;
}

export interface SourceRangeRequest {
  startMs: number | null;
  endMs: number | null;
}

export interface SourceRepeatDto {
  itemId: string;
  sourceId: string;
  name: string;
  kind: SourceRepeatKind;
  percent: number;
}

export type SourceRepeatKind = "Same" | "Inside" | "Holds" | "Parts";

export interface SourceRepeatsDto {
  comparing: boolean;
  compared: number;
  notTranscribed: number;
  littleSaid: number;
  repeated: number;
  leftOver: number;
  languages: string[];
}

export interface SourceTrackChoice {
  index: number;
  language: string | null;
}

export interface SourcesAddedDto {
  sources: ProjectSourcesDto;
  added: string[];
  skipped: string[];
}

export interface StatusDto {
  version: string;
  apiVersion: number;
  processId: number;
}

export interface SuggestionGroupDto {
  id: string;
  label: Record<string, string>;
}

export interface TemplateCreateRequest {
  name: string;
  copyFrom: string | null;
}

export interface TemplateDetailDto {
  summary: TemplateSummaryDto;
  categories: CategoryDto[];
}

export interface TemplateNameRequest {
  name: string;
}

export interface TemplateSummaryDto {
  id: string;
  name: string;
  builtIn: boolean;
  categoryCount: number;
  basedOn: string | null;
  projectCount: number;
  builtInUpdate: number | null;
}

export interface TrackAudioRequest {
  path: string;
  track: number;
  startMs: number;
  lengthMs: number;
}

export interface TrackLanguageDto {
  language: string;
  files: number;
  sampleIndex: number | null;
}

export interface TrackProbeDto {
  files: number;
  withTracks: number;
  tracks: AudioTrackDto[];
  languages: TrackLanguageDto[];
  sample: string | null;
  sampleDurationMs: number;
}

export interface TrackProbeRequest {
  kind: SourceKind;
  paths: string[];
}

export interface UpdateNoticeDto {
  version: string | null;
  page: string | null;
}

export interface UploadDto {
  path: string;
  name: string;
}

export interface VoiceCountDto {
  phrases: number;
  speechMs: number;
  items: number;
  doubtful: number;
}

export interface VoiceCreateRequest {
  name: string;
}

export interface VoiceDetailDto {
  projectId: string;
  voice: VoiceDto;
  references: PhraseDto[];
  suggestions: PhraseDto[];
  count: VoiceCountDto;
  named: VoiceNamedDto | null;
}

export interface VoiceDto {
  id: string;
  name: string;
  references: number;
  state: VoiceState;
  strictness: VoiceStrictnessDto;
  answeredSources: number;
  security: number | null;
  learning: number | null;
  searchesName: boolean;
  enough: VoiceEnough;
  progress: number | null;
}

export type VoiceEnough = "Missing" | "More" | "Almost" | "Settled" | "Many" | "NothingLeft";

export interface VoiceNameRequest {
  name: string;
}

export interface VoiceNamedDto {
  on: boolean;
  byHand: boolean;
  names: string[];
  ownNames: boolean;
  mentions: number;
  items: number;
}

export interface VoiceNamedRequest {
  on: boolean | null;
  names: string[] | null;
}

export type VoiceState = "NoReferences" | "NeedsMore" | "Recognized" | "AnsweredOnly";

export const VoiceStrictnessSteps = [{"key":"veryLenient","minSimilarity":0.25,"margin":0.05},{"key":"lenient","minSimilarity":0.3,"margin":0.08},{"key":"normal","minSimilarity":0.35,"margin":0.1},{"key":"strict","minSimilarity":0.4,"margin":0.13},{"key":"veryStrict","minSimilarity":0.45,"margin":0.16}] as const;

export interface VoiceStrictnessDto {
  minSimilarity: number;
  margin: number;
  automatic: boolean;
}

export interface VoiceStrictnessRequest {
  minSimilarity: number | null;
  margin: number | null;
}

export interface VoicesEnoughDto {
  references: number;
  settled: number;
  many: number;
  apart: number;
  ready: number;
  next: string | null;
  total: VoiceCountDto | null;
}

export interface WaveformDto {
  durationMs: number;
  peaks: number[];
}

export const WordKinds = {
  Noun: "noun",
  Verb: "verb",
  Adjective: "adjective",
  Pronoun: "pronoun",
  Other: "other",
} as const;

export interface WordKindsDto {
  voiceId: string;
  kinds: Record<string, string>;
  tagged: boolean;
}
