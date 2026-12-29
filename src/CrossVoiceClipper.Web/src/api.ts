// L2: the Host's API from the browser, on the Host's own origin; the HttpOnly cookie travels by itself (Technical Architecture
// §17). Every failure is an ApiError with the Engine's typed code; a Host that does not answer is «host.unreachable», and the
// live connection (live.ts) decides whether it is reconnecting or closed.
import type {
  ApiErrorDto, CategoryAddedDto, CategorySuggestionsDto, CategoryUpdateRequest, DeleteCheckDto, FirstStartRequest, FolderEntryDto,
  FolderListDto, LibraryChangeMode, LibraryCheckDto, LibraryDto, ModelsDto, PlacesDto, ProcessingSettingsDto, ProjectCategoriesDto,
  ProjectDto, ProjectDuplicateInfoDto, ProjectDuplicateRequest, SettingsDto, StatusDto, TemplateDetailDto, TemplateSummaryDto,
} from './generated/contracts';
import { ErrorCodes } from './generated/contracts';
import type {
  LinkCheckDto, OpenProjectDto, ProjectSourcesDto, SourceAddRequest, SourceFolderCheckDto, SourceItemsImpactDto, SourcesAddedDto, SourceTrackChoice, TrackProbeDto,
  UploadDto, WaveformDto,
} from './generated/contracts';
import type { MomentPhrasesDto, MomentVideoDto, PhraseLabelKind, ProjectVoicesDto, VoiceDetailDto, VoiceDto } from './generated/contracts';
import type { ExtractionConsoleDto, ExtractionDto } from './generated/contracts';
import type { ClipChangeDto, ClipDeleteCheckDto, ClipLevelDto, ClipLibraryDto, ClipSaveRequest, LibraryOrderDto } from './generated/contracts';
import type { ExportFolderDto, ExportPreviewDto, ExportProfileDto, ExportProfileRequest, ExportRequest, ExportRunDto, ExportStateDto } from './generated/contracts';
import type { DiagnosticEventDto, ReportPreviewDto, ReportPreviewRequest, UpdateNoticeDto } from './generated/contracts';
import type { LicensesDto } from './generated/contracts';
import type {
  AssistantAskRequest, AssistantConversationDto, AssistantDraftCategoryRequest, AssistantDraftWriteRequest, AssistantDto, AssistantGuideSectionDto, AssistantImageDto, AssistantPastedDto, AssistantRunRequest,
} from './generated/contracts';
import type {
  ComposedLineDto, ComposedPieceRef, ComposerConsoleDto, ComposerDto, ComposerMontageRequest, ComposerProgressDto, ComposerProposalsDto, InventoryDto, WordKindsDto,
} from './generated/contracts';

export class ApiError extends Error {
  constructor(public readonly code: string, public readonly args: Record<string, string>, public readonly detail: string | null, public readonly status: number) {
    super(code + (detail ? ': ' + detail : ''));
  }
}


type Listener = (error: ApiError) => void;
const unreachable = new Set<Listener>();

/** Called when a call finds no Host (the network failed, or the cookie is gone). */
export function onUnreachable(listener: Listener): () => void {
  unreachable.add(listener);
  return () => unreachable.delete(listener);
}

/** L3.2 (D156): the tab's id, set by live.ts, sent on every call so the Host knows which tab opens or leaves a project. */
let tab: string | null = null;
export function setTab(id: string) { tab = id; }

function headers(json: boolean): Record<string, string> {
  const result: Record<string, string> = {};
  if (json) result['Content-Type'] = 'application/json';
  if (tab) result['X-Clipper-Tab'] = tab;
  return result;
}

async function call<T>(method: string, path: string, body?: unknown, signal?: AbortSignal): Promise<T> {
  let response: Response;
  try {
    response = await fetch('/api/' + path, {
      method,
      credentials: 'same-origin',
      cache: 'no-store',
      signal,
      headers: headers(body !== undefined),
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch (cause) {
    if (signal?.aborted) throw cause;
    const error = new ApiError(ErrorCodes.HostUnreachable, {}, String(cause), 0);
    unreachable.forEach(listener => listener(error));
    throw error;
  }
  return answer<T>(response);
}

/** D254: a file made in the page (a project's cover), sent as the body. */
async function sendBlob<T>(method: string, path: string, body: Blob): Promise<T> {
  let response: Response;
  try {
    response = await fetch('/api/' + path, { method, credentials: 'same-origin', cache: 'no-store', headers: { ...headers(false), 'Content-Type': body.type }, body });
  } catch (cause) {
    const error = new ApiError(ErrorCodes.HostUnreachable, {}, String(cause), 0);
    unreachable.forEach(listener => listener(error));
    throw error;
  }
  return answer<T>(response);
}

/** Bytes of the Host (pieces of audio as 48 kHz mono 16-bit samples). */
async function bytesOf(method: string, path: string, body: unknown, signal?: AbortSignal): Promise<ArrayBuffer> {
  let response: Response;
  try {
    response = await fetch('/api/' + path, {
      method, credentials: 'same-origin', cache: 'no-store', signal, headers: headers(body !== undefined),
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch (cause) {
    if (signal?.aborted) throw cause;
    throw new ApiError(ErrorCodes.HostUnreachable, {}, String(cause), 0);
  }
  if (!response.ok) return answer<ArrayBuffer>(response);
  return response.arrayBuffer();
}

/** L3.2 (D157): a dropped file sent as the body, with its progress; the answer is where the Host keeps it. */
export function upload(projectId: string, file: File, progress: (sent: number) => void, signal: AbortSignal): Promise<UploadDto> {
  return new Promise((resolve, reject) => {
    const request = new XMLHttpRequest();
    request.open('POST', `/api/projects/${projectId}/uploads?name=${encodeURIComponent(file.name)}`);
    request.withCredentials = true;
    if (tab) request.setRequestHeader('X-Clipper-Tab', tab);
    request.upload.onprogress = e => progress(e.loaded);
    request.onload = () => {
      if (request.status >= 200 && request.status < 300) { resolve(JSON.parse(request.responseText) as UploadDto); return; }
      let dto: ApiErrorDto | null = null;
      try { dto = JSON.parse(request.responseText) as ApiErrorDto; } catch { dto = null; }
      reject(new ApiError(dto?.code ?? ErrorCodes.Unexpected, dto?.args ?? {}, dto?.detail ?? `HTTP ${request.status}`, request.status));
    };
    request.onerror = () => reject(new ApiError(ErrorCodes.HostUnreachable, {}, 'upload failed', 0));
    request.onabort = () => reject(new DOMException('aborted', 'AbortError'));
    if (signal.aborted) { reject(new DOMException('aborted', 'AbortError')); return; }
    signal.addEventListener('abort', () => request.abort());
    request.send(file);
  });
}

/** A response of the Host: a refusal (no session), a typed error, nothing, or its JSON. */
async function answer<T>(response: Response): Promise<T> {
  if (response.status === 401 || response.status === 403) {
    // A bare refusal from the loopback checks: this tab has no session with this Clipper.
    const error = new ApiError(ErrorCodes.HostUnreachable, {}, `refused (${response.status})`, response.status);
    unreachable.forEach(listener => listener(error));
    throw error;
  }
  if (!response.ok) {
    let dto: ApiErrorDto | null = null;
    try { dto = (await response.json()) as ApiErrorDto; } catch { dto = null; }
    throw new ApiError(dto?.code ?? ErrorCodes.Unexpected, dto?.args ?? {}, dto?.detail ?? `HTTP ${response.status}`, response.status);
  }
  if (response.status === 204) return undefined as T;
  return (await response.json()) as T;
}

/** L2 review: a call that can take longer than a browser waits for an answer (Firefox gives up after 300 s): the Host starts
 * answering at once, writes a space now and then while it works, and ends the body with {"result":…} or {"error":…}. */
async function long<T>(path: string, body: unknown): Promise<T> {
  let response: Response;
  try {
    response = await fetch('/api/' + path, {
      method: 'POST', credentials: 'same-origin', cache: 'no-store',
      headers: { 'Content-Type': 'application/json', 'X-Clipper-Long': '1' }, body: JSON.stringify(body),
    });
  } catch (cause) {
    const error = new ApiError(ErrorCodes.HostUnreachable, {}, String(cause), 0);
    unreachable.forEach(listener => listener(error));
    throw error;
  }
  if (!response.ok) return answer<T>(response);
  let data: { result?: T; error?: ApiErrorDto };
  try {
    data = JSON.parse(await response.text()) as { result?: T; error?: ApiErrorDto };
  } catch (cause) {
    // The answer was cut: the Host or the connection went away while it worked.
    const error = new ApiError(ErrorCodes.HostUnreachable, {}, String(cause), 0);
    unreachable.forEach(listener => listener(error));
    throw error;
  }
  if (data.error) throw new ApiError(data.error.code, data.error.args ?? {}, data.error.detail, 409);
  return data.result as T;
}

/** L3.1: a save sent while the tab closes or hides (the category editor's pending edit), which the browser finishes after the page
 * is gone. Its answer is not read. */
export function sendKeepalive(method: 'PUT', path: string, body: unknown): void {
  try {
    void fetch('/api/' + path, { method, credentials: 'same-origin', keepalive: true, headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
  } catch { /* the page is going away */ }
}

/** L3.2 (review): a tab's open, view and close of a project are sent one after another, so a close asked right after an open never
 * reaches the Host first (it would find nothing to close, and the open would then take the work for a tab on Projects). */
let projectCalls: Promise<unknown> = Promise.resolve();
function inOrder<T>(send: () => Promise<T>): Promise<T> {
  const next = projectCalls.then(send, send);
  projectCalls = next.catch(() => undefined);
  return next;
}

const esc = (id: string) => encodeURIComponent(id);
const get = <T>(path: string) => call<T>('GET', path);
const post = <T>(path: string, body?: unknown) => call<T>('POST', path, body ?? {});
const put = <T>(path: string, body: unknown) => call<T>('PUT', path, body);
const del = <T>(path: string) => call<T>('DELETE', path);

export const api = {
  status: () => get<StatusDto>('status'),
  settings: () => get<SettingsDto>('settings'),
  setLanguage: (language: string) => put<SettingsDto>('settings/language', { language }),
  completeFirstStart: (request: FirstStartRequest) => post<SettingsDto>('first-start', request),

  library: () => get<LibraryDto>('library'),
  checkLibrary: (path: string) => post<LibraryCheckDto>('library/check', { path }),
  changeLibrary: (path: string, mode: LibraryChangeMode) => long<LibraryDto>('library/change', { path, mode }),
  dismissLibraryRecovery: () => post<LibraryDto>('library/recovery/dismiss'),

  projects: () => get<ProjectDto[]>('projects'),
  project: (id: string) => get<ProjectDto>(`projects/${id}`),
  createProject: (name: string, templateId: string | null) => post<ProjectDto>('projects', { name, templateId }),
  suggestedTemplate: () => get<string>('projects/suggested-template'),
  // D254: a project's cover, and the framed PNG that takes its place.
  projectCover: (id: string) => bytesOf('GET', `projects/${id}/cover`, undefined),
  setProjectCover: (id: string, png: Blob) => sendBlob<ProjectDto>('PUT', `projects/${id}/cover`, png),
  removeProjectCover: (id: string) => del<ProjectDto>(`projects/${id}/cover`),
  renameProject: (id: string, name: string) => put<ProjectDto>(`projects/${id}/name`, { name }),
  // M5 (D253): what each part of a copy holds, the copy (which ends when it is ready) and its «Cancelar».
  duplicateInfo: (id: string) => get<ProjectDuplicateInfoDto>(`projects/${id}/duplicate`),
  duplicateProject: (id: string, request: ProjectDuplicateRequest) => long<ProjectDto>(`projects/${id}/duplicate`, request),
  cancelDuplicate: (id: string) => post<void>(`projects/${id}/duplicate/cancel`),
  checkDelete: (id: string) => get<DeleteCheckDto>(`projects/${id}/delete-check`),
  deleteProject: (id: string, permanent: boolean) => del<void>(`projects/${id}?permanent=${permanent ? 'true' : 'false'}`),
  templates: () => get<TemplateSummaryDto[]>('templates'),
  template: (id: string) => get<TemplateDetailDto>(`templates/${esc(id)}`),

  // L3.1: S2's templates and categories (Technical Architecture §9).
  createTemplate: (name: string, copyFrom: string | null) => post<TemplateDetailDto>('templates', { name, copyFrom }),
  renameTemplate: (id: string, name: string) => put<TemplateDetailDto>(`templates/${esc(id)}/name`, { name }),
  deleteTemplate: (id: string) => del<void>(`templates/${esc(id)}`),
  addCategory: (id: string, name: string) => post<CategoryAddedDto>(`templates/${esc(id)}/categories`, { name, group: null }),
  updateCategory: (id: string, categoryId: string, request: CategoryUpdateRequest) => put<TemplateDetailDto>(`templates/${esc(id)}/categories/${esc(categoryId)}`, request),
  removeCategory: (id: string, categoryId: string) => del<TemplateDetailDto>(`templates/${esc(id)}/categories/${esc(categoryId)}`),
  acceptBuiltInUpdate: (id: string) => post<TemplateDetailDto>(`templates/${esc(id)}/builtin-update/accept`),
  keepBuiltInEdits: (id: string) => post<TemplateDetailDto>(`templates/${esc(id)}/builtin-update/keep`),
  suggestions: () => get<CategorySuggestionsDto>('categories/suggestions'),
  applySuggestion: (id: string, categoryId: string, suggestionId: string) =>
    post<TemplateDetailDto>(`templates/${esc(id)}/categories/${esc(categoryId)}/suggestion`, { suggestionId }),

  projectCategories: (id: string) => get<ProjectCategoriesDto>(`projects/${id}/categories`),
  setProjectTemplate: (id: string, templateId: string) => put<ProjectCategoriesDto>(`projects/${id}/template`, { templateId }),
  setCategoryEnabled: (id: string, categoryId: string, enabled: boolean) => put<ProjectCategoriesDto>(`projects/${id}/categories/${esc(categoryId)}`, { enabled }),
  enableAllCategories: (id: string) => post<ProjectCategoriesDto>(`projects/${id}/categories/enable-all`),
  setProjectAudio: (id: string, noiseReduction: boolean | null) => put<ProjectCategoriesDto>(`projects/${id}/audio`, { noiseReduction }),
  // D251: the project's «Igualar el volumen de los clips»; null follows Ajustes.
  setProjectLevel: (id: string, levelVolume: boolean | null) => put<ProjectCategoriesDto>(`projects/${id}/level`, { levelVolume }),

  processing: () => get<ProcessingSettingsDto>('settings/processing'),
  setProcessing: (value: ProcessingSettingsDto) => put<ProcessingSettingsDto>('settings/processing', value),

  models: (refresh = false) => get<ModelsDto>(refresh ? 'models?refresh=true' : 'models'),
  startModels: () => post<ModelsDto>('models/start'),
  pauseModels: () => post<ModelsDto>('models/pause'),
  activateLlm: (id: string) => post<ModelsDto>(`models/llms/${encodeURIComponent(id)}/activate`),
  // M1 (D245, D247, 175 A): the offer after an update.
  downloadAndUseLlm: (id: string) => post<ModelsDto>(`models/llms/${encodeURIComponent(id)}/download-and-use`),
  dismissRecommendedOffer: () => post<ModelsDto>('models/offer/dismiss'),
  importLlm: (path: string) => long<ModelsDto>('models/llms/import', { path }),
  removeLlm: (id: string) => del<ModelsDto>(`models/llms/${encodeURIComponent(id)}`),
  loadLlm: () => post<ModelsDto>('models/llm/load'),
  releaseLlm: () => post<ModelsDto>('models/llm/release'),
  chooseGpu: (uuid: string | null) => post<ModelsDto>('models/gpu', { uuid }),
  /** M1 (D259): the language model's extra memory, used from its next load. */
  setLlmExtraMemory: (mib: number) => post<ModelsDto>('models/extra-memory', { mib }),
  setWebRequests: (requests: number) => post<ModelsDto>('models/web-requests', { requests }),

  // L2: the folder browser (121 A) and opening a folder in the system's file manager.
  places: () => get<PlacesDto>('files/places'),
  listFolder: (path: string, extensions?: string[]) => post<FolderListDto>('files/list', { path, extensions: extensions ?? null }),
  createFolder: (parent: string, name: string) => post<FolderEntryDto>('files/folder', { parent, name }),
  reveal: (path: string) => post<void>('files/reveal', { path }),

  // L3.2 (D156): opening a project in a tab takes the work; leaving it lets it stop when no other tab shows it.
  openProject: (id: string) => inOrder(() => post<ProjectDto>(`projects/${id}/open`)),
  viewProject: (id: string) => inOrder(() => post<void>(`projects/${id}/view`)),
  closeProject: (id: string) => inOrder(() => post<void>(`projects/${id}/close`)),
  openProjectNow: () => get<OpenProjectDto>('projects/open'),

  // L3.2: S3 and S9's sources (Technical Architecture §10, §15).
  sources: (id: string) => get<ProjectSourcesDto>(`projects/${id}/sources`),
  addSources: (id: string, request: SourceAddRequest) => post<SourcesAddedDto>(`projects/${id}/sources`, request),
  removeSource: (id: string, sourceId: string) => del<ProjectSourcesDto>(`projects/${id}/sources/${sourceId}`),
  retrySource: (id: string, sourceId: string) => post<ProjectSourcesDto>(`projects/${id}/sources/${sourceId}/retry`),
  // D235 (170 C): several files of a folder at once.
  keepGoneItems: (id: string, sourceId: string, itemIds: string[]) => post<ProjectSourcesDto>(`projects/${id}/sources/${sourceId}/items/keep`, { itemIds }),
  setItemsExcluded: (id: string, sourceId: string, itemIds: string[], excluded: boolean) =>
    post<ProjectSourcesDto>(`projects/${id}/sources/${sourceId}/items/exclude`, { itemIds, excluded }),
  itemsImpact: (id: string, sourceId: string, itemIds: string[]) => post<SourceItemsImpactDto>(`projects/${id}/sources/${sourceId}/items/impact`, { itemIds }),
  removeItems: (id: string, sourceId: string, itemIds: string[]) => post<ProjectSourcesDto>(`projects/${id}/sources/${sourceId}/items/remove`, { itemIds }),
  setSourceLanguage: (id: string, sourceId: string, language: string, item: string | null) =>
    put<ProjectSourcesDto>(`projects/${id}/sources/${sourceId}/language`, { language, item }),
  setSourceRange: (id: string, sourceId: string, startMs: number | null, endMs: number | null) =>
    put<ProjectSourcesDto>(`projects/${id}/sources/${sourceId}/range`, { startMs, endMs }),
  waveform: (id: string, itemId: string, bins: number) => get<WaveformDto>(`projects/${id}/sources/items/${itemId}/waveform?bins=${bins}`),
  sourceAudio: (id: string, itemId: string, start: number, length: number, signal?: AbortSignal) =>
    bytesOf('GET', `projects/${id}/sources/items/${itemId}/audio?start=${Math.round(start)}&length=${Math.round(length)}`, undefined, signal),
  // A piece of the copy cleaned as a save cleans a clip, or, not <clean>, only without the room's echo (D318), in one piece up to two minutes
  // (Technical Architecture §13).
  cleanAudio: (id: string, itemId: string, start: number, length: number, clean: boolean, signal?: AbortSignal) =>
    bytesOf('GET', `projects/${id}/sources/items/${itemId}/audio?start=${Math.round(start)}&length=${Math.round(length)}&${clean ? 'clean' : 'echo'}=true`, undefined, signal),
  checkLink: (url: string, signal?: AbortSignal) => call<LinkCheckDto>('POST', 'links/check', { url }, signal),
  // M2 (176 D, 177 A): a folder counted before it is added, and why it would be refused.
  checkSourceFolder: (id: string, path: string) => post<SourceFolderCheckDto>(`projects/${id}/sources/folder-check`, { path }),
  probeTracks: (id: string, kind: SourceAddRequest['kind'], paths: string[]) => post<TrackProbeDto>(`projects/${id}/sources/tracks`, { kind, paths }),
  trackAudio: (path: string, track: number, startMs: number, lengthMs: number, signal?: AbortSignal) =>
    bytesOf('POST', 'tracks/audio', { path, track, startMs, lengthMs }, signal),

  // L3.3: S4's voices (Technical Architecture §11).
  voices: (id: string, pool: number) => get<ProjectVoicesDto>(`projects/${id}/voices?pool=${pool}`),
  addVoice: (id: string, name: string) => post<VoiceDto>(`projects/${id}/voices`, { name }),
  voice: (id: string, voiceId: string) => get<VoiceDetailDto>(`projects/${id}/voices/${voiceId}`),
  renameVoice: (id: string, voiceId: string, name: string) => put<VoiceDto>(`projects/${id}/voices/${voiceId}/name`, { name }),
  removeVoice: (id: string, voiceId: string) => del<void>(`projects/${id}/voices/${voiceId}`),
  setVoiceStrictness: (id: string, voiceId: string, minSimilarity: number | null, margin: number | null) =>
    put<VoiceDto>(`projects/${id}/voices/${voiceId}/strictness`, { minSimilarity, margin }),
  // D307 (261 A): the search near the places that say the character's name.
  setVoiceNamed: (id: string, voiceId: string, on: boolean | null, names: string[] | null) => put<VoiceDto>(`projects/${id}/voices/${voiceId}/named`, { on, names }),
  setPhraseLabel: (id: string, phraseId: string, kind: PhraseLabelKind | null, voiceId: string | null, newVoiceName: string | null) =>
    put<void>(`projects/${id}/phrases/${esc(phraseId)}/label`, { kind, voiceId, newVoiceName }),
  answerSource: (id: string, itemId: string, voiceId: string | null, newVoiceName: string | null) =>
    put<void>(`projects/${id}/sources/items/${itemId}/answer`, { voiceId, newVoiceName }),
  declineSingleVoice: (id: string, itemId: string) => post<void>(`projects/${id}/sources/items/${itemId}/decline-single`),
  // D278 (225 A2): a voice I keep saying «No» to, named, undone or set aside.
  nameNewVoice: (id: string, phraseIds: string[], voiceId: string | null, newVoiceName: string | null) =>
    post<VoiceDto>(`projects/${id}/voices/new/name`, { phraseIds, voiceId, newVoiceName }),
  undoNewVoice: (id: string, voiceId: string) => post<void>(`projects/${id}/voices/${voiceId}/new/undo`),
  setAsideNewVoice: (id: string, phraseIds: string[]) => post<void>(`projects/${id}/voices/new/aside`, { phraseIds }),
  // N2 (163 A): «Vídeo del momento»: the phrase's moment cut from its original, the address of its MP4, and the original opened.
  momentVideo: (id: string, itemId: string, start: number, end: number, signal?: AbortSignal) =>
    call<MomentVideoDto>('GET', `projects/${id}/sources/items/${itemId}/moment?start=${Math.round(start)}&end=${Math.round(end)}`, undefined, signal),
  momentVideoUrl: (id: string, itemId: string, start: number, end: number) =>
    `/api/projects/${id}/sources/items/${itemId}/moment/video?start=${Math.round(start)}&end=${Math.round(end)}`,
  momentPhrases: (id: string, itemId: string, start: number, end: number) =>
    get<MomentPhrasesDto>(`projects/${id}/sources/items/${itemId}/moment/phrases?start=${Math.round(start)}&end=${Math.round(end)}`),
  openOriginal: (id: string, itemId: string) => post<void>(`projects/${id}/sources/items/${itemId}/open-original`),

  // L3.4: S5's extraction queue (Technical Architecture §12).
  extraction: (id: string) => get<ExtractionDto>(`projects/${id}/extraction`),
  startExtraction: (id: string) => post<ExtractionDto>(`projects/${id}/extraction/start`),
  pauseExtraction: (id: string) => post<ExtractionDto>(`projects/${id}/extraction/pause`),
  resumeExtraction: (id: string) => post<ExtractionDto>(`projects/${id}/extraction/resume`),
  // M2 (178 B): the banner's «Pausar» and «Reanudar», for the sources' work and the extraction together.
  pauseWork: (id: string) => post<ExtractionDto>(`projects/${id}/work/pause`),
  resumeWork: (id: string) => post<ExtractionDto>(`projects/${id}/work/resume`),
  cancelExtraction: (id: string) => post<ExtractionDto>(`projects/${id}/extraction/cancel`),
  retryFailedExtraction: (id: string) => post<ExtractionDto>(`projects/${id}/extraction/retry-failed`),
  reextract: (id: string, itemId: string) => post<ExtractionDto>(`projects/${id}/sources/items/${itemId}/reextract`),
  extractionConsole: (id: string, itemId: string) => get<ExtractionConsoleDto>(`projects/${id}/extraction/items/${itemId}/console`),

  // L3.5: S7's Library and its editing (Technical Architecture §13).
  clips: (id: string) => get<ClipLibraryDto>(`projects/${id}/clips`),
  // M2: only what changed after a revision this tab shows, when the Engine still remembers it (partial); otherwise the whole Library.
  clipsSince: (id: string, since: number) => get<ClipLibraryDto>(`projects/${id}/clips?since=${since}`),
  // 227 A: the project's order of the Library's table; no column is «Más recientes primero».
  setLibraryOrder: (id: string, order: LibraryOrderDto) => put<LibraryOrderDto>(`projects/${id}/library/order`, order),
  clipAudio: (id: string, clipId: string, start: number, length: number, signal?: AbortSignal) =>
    bytesOf('GET', `projects/${id}/clips/${esc(clipId)}/audio?start=${Math.round(start)}&length=${Math.round(length)}`, undefined, signal),
  // D251: the gain a clip plays and exports with.
  clipLevel: (id: string, clipId: string) => get<ClipLevelDto>(`projects/${id}/clips/${esc(clipId)}/level`),
  // The editor shows a cleaned clip: its cleaning is made ready ahead of the save (§13).
  readyCleaning: (id: string) => post<void>(`projects/${id}/clips/cleaning`),
  saveClip: (id: string, clipId: string, request: ClipSaveRequest) => post<ClipChangeDto>(`projects/${id}/clips/${esc(clipId)}/save`, request),
  rejectClip: (id: string, clipId: string) => post<ClipChangeDto>(`projects/${id}/clips/${esc(clipId)}/reject`),
  // M9.5 (252 C, 253 A): what deleting rejected clips takes, and deleting them.
  checkDeleteClips: (id: string, ids: string[]) => post<ClipDeleteCheckDto>(`projects/${id}/clips/delete/check`, { ids }),
  deleteClips: (id: string, ids: string[]) => post<ClipChangeDto>(`projects/${id}/clips/delete`, { ids }),
  recoverClip: (id: string, clipId: string) => post<ClipChangeDto>(`projects/${id}/clips/${esc(clipId)}/recover`),
  undoClip: (id: string, clipId: string) => post<ClipChangeDto>(`projects/${id}/clips/${esc(clipId)}/undo`),
  reclassify: (id: string) => post<ClipLibraryDto>(`projects/${id}/clips/reclassify`),
  // D226: with a character, only that character's part of the Library (keeping what was reviewed).
  reextractLibrary: (id: string, keepReviewed: boolean, voiceId: string | null = null, onlyCut = false) =>
    post<ClipLibraryDto>(`projects/${id}/clips/reextract`, { keepReviewed, voiceId, onlyCut }),

  // L3.6: S8's exports (Technical Architecture §14): the global profiles and export folder, a project's export.
  exportProfiles: () => get<ExportProfileDto[]>('exports/profiles'),
  createExportProfile: (request: ExportProfileRequest) => post<ExportProfileDto>('exports/profiles', request),
  updateExportProfile: (profileId: string, request: ExportProfileRequest) => put<ExportProfileDto>(`exports/profiles/${esc(profileId)}`, request),
  deleteExportProfile: (profileId: string) => del<void>(`exports/profiles/${esc(profileId)}`),
  exportFolder: () => get<ExportFolderDto>('exports/folder'),
  setExportFolder: (path: string) => put<ExportFolderDto>('exports/folder', { path }),
  exportState: (id: string) => get<ExportStateDto>(`projects/${id}/export`),
  previewExport: (id: string, request: ExportRequest) => post<ExportPreviewDto>(`projects/${id}/export/preview`, request),
  startExport: (id: string, request: ExportRequest) => post<ExportRunDto>(`projects/${id}/export/start`, request),
  cancelExport: (id: string) => post<ExportRunDto | null>(`projects/${id}/export/cancel`),

  // L3.7: S9's diagnostics and what «Informar en GitHub» copies (Technical Architecture §15, §16, §30), and the version notice the Host reads (D170).
  diagnostics: () => get<DiagnosticEventDto[]>('diagnostics'),
  diagnosticsFolder: () => get<string>('diagnostics/folder'),
  /** S11.1 (D176 112 A): Clipper's license and the third-party components. */
  licenses: () => get<LicensesDto>('licenses'),
  diagnosticErrors: (since: string) => get<number>(`diagnostics/errors?since=${encodeURIComponent(since)}`),
  previewReport: (request: ReportPreviewRequest) => post<ReportPreviewDto>('reports/preview', request),
  update: () => get<UpdateNoticeDto>('update'),

  // N2: the phrase composer (D212): the Compositor, a composed clip's takes, the project's override and the first-use notice.
  composer: (id: string) => get<ComposerDto>(`projects/${id}/composer`),
  inventory: (id: string, voiceId: string) => get<InventoryDto>(`projects/${id}/composer/voices/${voiceId}/inventory`),
  wordKinds: (id: string, voiceId: string) => get<WordKindsDto>(`projects/${id}/composer/voices/${voiceId}/word-kinds`),
  propose: (id: string, voiceId: string, request: string, exclude: string[] | null) =>
    post<ComposerProposalsDto>(`projects/${id}/composer/propose`, { voiceId, request, exclude }),
  coverLine: (id: string, voiceId: string, text: string) => post<ComposedLineDto>(`projects/${id}/composer/cover`, { voiceId, text }),
  composedAudio: (id: string, request: ComposerMontageRequest, signal?: AbortSignal) => bytesOf('POST', `projects/${id}/composer/audio`, request, signal),
  saveComposed: (id: string, request: ComposerMontageRequest) => post<ClipChangeDto>(`projects/${id}/composer/save`, request),
  setComposedPieces: (id: string, clipId: string, pieces: ComposedPieceRef[]) => post<ClipChangeDto>(`projects/${id}/clips/${esc(clipId)}/pieces`, { pieces }),
  /** D219: what the local model was asked for composed lines in this session, and what became of each line. */
  composerConsole: (id: string) => get<ComposerConsoleDto>(`projects/${id}/composition/console`),
  /** D229: the running Compositor request, for its live console. */
  composerProgress: (id: string) => get<ComposerProgressDto>(`projects/${id}/composer/progress`),
  pauseComposer: (id: string) => post<ComposerProgressDto>(`projects/${id}/composer/pause`),
  resumeComposer: (id: string) => post<ComposerProgressDto>(`projects/${id}/composer/resume`),
  cancelComposer: (id: string) => post<ComposerProgressDto>(`projects/${id}/composer/cancel`),
  /** D217: the automatic pass's pending lines go and the pass composes again. */
  /** D217: every character's pass composed again, or only <voiceId>'s. */
  recompose: (id: string, voiceId?: string) =>
    post<ExtractionDto>(`projects/${id}/composition/recompose` + (voiceId ? `?voice=${encodeURIComponent(voiceId)}` : '')),
  setProjectComposition: (id: string, composition: boolean | null) => put<ProjectCategoriesDto>(`projects/${id}/composition`, { composition }),
  dismissComposerNotice: () => post<ProcessingSettingsDto>('settings/composer-notice'),

  // M8: the assistant (D255, D256); this tab's conversation, whose id is its own.
  assistant: () => get<AssistantDto>('assistant'),
  setAssistantMode: (mode: string) => put<AssistantDto>('assistant/mode', { mode }),
  openAssistant: () => post<void>('assistant/open'),
  closeAssistant: () => post<void>('assistant/close'),
  assistantConversation: (id: string) => get<AssistantConversationDto>(`assistant/conversations/${id}`),
  guideSection: (id: string, language: string) => get<AssistantGuideSectionDto>(`assistant/guide/${id}?language=${language}`),
  forgetAssistant: (id: string) => del<void>(`assistant/conversations/${id}`),
  askAssistant: (id: string, request: AssistantAskRequest) => post<AssistantConversationDto>(`assistant/conversations/${id}/ask`, request),
  cancelAssistant: (id: string) => post<AssistantConversationDto>(`assistant/conversations/${id}/cancel`),
  runAssistantCard: (id: string, card: string, request: AssistantRunRequest) => post<AssistantConversationDto>(`assistant/conversations/${id}/cards/${card}/run`, request),
  // M9.5 (257 A): other phrases like the ones on the card.
  moreOfAssistantCard: (id: string, card: string) => post<AssistantConversationDto>(`assistant/conversations/${id}/cards/${card}/more`),
  dismissAssistantCard: (id: string, card: string) => post<AssistantConversationDto>(`assistant/conversations/${id}/cards/${card}/dismiss`),
  undoAssistantStep: (id: string, step: string) => post<AssistantConversationDto>(`assistant/conversations/${id}/steps/${step}/undo`),
  stopAssistantStep: (id: string, step: string) => post<AssistantConversationDto>(`assistant/conversations/${id}/steps/${step}/stop`),
  // M6.1: the text pasted with a question, and a template's draft.
  assistantPasted: (id: string, turn: string) => get<AssistantPastedDto>(`assistant/conversations/${id}/turns/${turn}/pasted`),
  renameDraft: (id: string, draft: string, name: string) => put<AssistantConversationDto>(`assistant/conversations/${id}/draft/${draft}`, { name }),
  changeDraftCategory: (id: string, draft: string, category: string, request: AssistantDraftCategoryRequest) => put<AssistantConversationDto>(`assistant/conversations/${id}/draft/${draft}/categories/${category}`, request),
  writeDraft: (id: string, draft: string, request: AssistantDraftWriteRequest) => post<AssistantConversationDto>(`assistant/conversations/${id}/draft/${draft}/write`, request),
  stopDraft: (id: string, draft: string) => post<AssistantConversationDto>(`assistant/conversations/${id}/draft/${draft}/stop`),
  createFromDraft: (id: string, draft: string) => post<AssistantConversationDto>(`assistant/conversations/${id}/draft/${draft}/create`),
  discardDraft: (id: string, draft: string) => post<AssistantConversationDto>(`assistant/conversations/${id}/draft/${draft}/discard`),
  // M6.2 (D272, D273): the internet's permission, and a template's requests to wikis.
  setAssistantInternet: (mode: string) => put<AssistantDto>('assistant/internet', { mode }),
  goWeb: (id: string, web: string) => post<AssistantConversationDto>(`assistant/conversations/${id}/web/${web}/go`),
  skipWeb: (id: string, web: string) => post<AssistantConversationDto>(`assistant/conversations/${id}/web/${web}/skip`),
  stopWeb: (id: string, web: string) => post<AssistantConversationDto>(`assistant/conversations/${id}/web/${web}/stop`),
  // D283 (233 A): beyond the wikis, or not; on after the limit, or write with what was read.
  widenWeb: (id: string, web: string, widen: boolean) => post<AssistantConversationDto>(`assistant/conversations/${id}/web/${web}/${widen ? 'widen' : 'keep'}`),
  // M9.3 (255 A): the same at the limit of the looks at my projects.
  moreLooks: (id: string, look: string, more: boolean) => post<AssistantConversationDto>(`assistant/conversations/${id}/looks/${look}/${more ? 'more' : 'enough'}`),
  moreWeb: (id: string, web: string, more: boolean) => post<AssistantConversationDto>(`assistant/conversations/${id}/web/${web}/${more ? 'more' : 'enough'}`),
  // D292 (248 A, 251 A): an image of the box as PNG, kept in the Engine's memory until a question names it, and its address to show it again.
  addAssistantImage: (id: string, png: Blob) => sendBlob<AssistantImageDto>('POST', `assistant/conversations/${id}/images`, png),
  assistantImageUrl: (id: string, image: string) => `/api/assistant/conversations/${id}/images/${image}`,
  removeAssistantImage: (id: string, image: string) => del<void>(`assistant/conversations/${id}/images/${image}`),
};

export type { SourceTrackChoice };
