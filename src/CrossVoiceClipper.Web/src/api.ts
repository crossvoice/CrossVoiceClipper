// L2: the Host's API from the browser, on the Host's own origin; the HttpOnly cookie travels by itself (Technical Architecture
// §17). Every failure is an ApiError with the Engine's typed code; a Host that does not answer is «host.unreachable», and the
// live connection (live.ts) decides whether it is reconnecting or closed.
import type {
  ApiErrorDto, DeleteCheckDto, FirstStartRequest, FolderEntryDto, FolderListDto, LibraryChangeMode, LibraryCheckDto, LibraryDto,
  ModelsDto, PlacesDto, ProjectDto, SettingsDto, StatusDto, TemplateDetailDto, TemplateSummaryDto,
} from './generated/contracts';
import { ErrorCodes } from './generated/contracts';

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

async function call<T>(method: string, path: string, body?: unknown): Promise<T> {
  let response: Response;
  try {
    response = await fetch('/api/' + path, {
      method,
      credentials: 'same-origin',
      cache: 'no-store',
      headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch (cause) {
    const error = new ApiError(ErrorCodes.HostUnreachable, {}, String(cause), 0);
    unreachable.forEach(listener => listener(error));
    throw error;
  }
  return answer<T>(response);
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
  renameProject: (id: string, name: string) => put<ProjectDto>(`projects/${id}/name`, { name }),
  checkDelete: (id: string) => get<DeleteCheckDto>(`projects/${id}/delete-check`),
  deleteProject: (id: string, permanent: boolean) => del<void>(`projects/${id}?permanent=${permanent ? 'true' : 'false'}`),
  templates: () => get<TemplateSummaryDto[]>('templates'),
  template: (id: string) => get<TemplateDetailDto>(`templates/${encodeURIComponent(id)}`),

  models: (refresh = false) => get<ModelsDto>(refresh ? 'models?refresh=true' : 'models'),
  startModels: () => post<ModelsDto>('models/start'),
  pauseModels: () => post<ModelsDto>('models/pause'),
  activateLlm: (id: string) => post<ModelsDto>(`models/llms/${encodeURIComponent(id)}/activate`),
  importLlm: (path: string) => long<ModelsDto>('models/llms/import', { path }),
  removeLlm: (id: string) => del<ModelsDto>(`models/llms/${encodeURIComponent(id)}`),
  loadLlm: () => post<ModelsDto>('models/llm/load'),
  releaseLlm: () => post<ModelsDto>('models/llm/release'),
  chooseGpu: (uuid: string | null) => post<ModelsDto>('models/gpu', { uuid }),

  // L2: the folder browser (121 A) and opening a folder in the system's file manager.
  places: () => get<PlacesDto>('files/places'),
  listFolder: (path: string, extensions?: string[]) => post<FolderListDto>('files/list', { path, extensions: extensions ?? null }),
  createFolder: (parent: string, name: string) => post<FolderEntryDto>('files/folder', { parent, name }),
  reveal: (path: string) => post<void>('files/reveal', { path }),
};
