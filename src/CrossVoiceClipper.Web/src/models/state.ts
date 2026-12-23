// The models as the Host reports them, as the Desktop's ModelsState: one store for the whole tab, shared by the first start's
// step 2 (22 B), the Models page (21 A), the «Modelos» entry, the footer and the Projects note (22 B2). It refetches on
// «models.changed», moves the progress bars on «models.progress» and loads again after a reconnection. The texts the pages
// show come from it through view.ts; product rules stay in the Host.
import { useEffect, useSyncExternalStore } from 'react';
import { api, ApiError } from '../api';
import { ErrorCodes, HostEventKinds, type HostEventDto, type ModelsDto } from '../generated/contracts';
import { useConnection, useHostEvents } from '../live';
import { anyFailed, chosenGpu, gpuUsable } from './view';

export type Sample = { time: number; done: number };

/** A failure shown at the action that caused it (S0: the error at the action), as a typed code to format in the current language. */
export type ActionError = { code: string; args: Record<string, string> };

export type ModelsSnapshot = {
  dto: ModelsDto | null;
  /** The bytes downloaded and to download: the Host's figures, then the progress events'. */
  done: number;
  total: number;
  /** Recent progress, for the time left. */
  samples: readonly Sample[];
  /** A command runs: the others wait (the Desktop's RunAsync). */
  busy: boolean;
  importing: boolean;
  importError: ActionError | null;
  /** The graphics card shown as chosen; a new choice shows at once, before the Host answers. */
  selectedGpu: string | null;
  gpuError: ActionError | null;
  /** M1 (D259): the extra memory just chosen, shown before the Host answers. */
  chosenExtraMemory: number | null;
  /** D283: the request limit just chosen, shown before the Host answers. */
  chosenWebRequests: number | null;
};

/** Where a failed command is shown: the page's banner (the shell's showError). */
export type Report = (error: unknown) => void;

let snapshot: ModelsSnapshot = {
  dto: null, done: 0, total: 0, samples: [], busy: false, importing: false, importError: null, selectedGpu: null, gpuError: null, chosenExtraMemory: null, chosenWebRequests: null,
};
const listeners = new Set<() => void>();
/** A later refresh or command result is newer: it wins over an older one that answers late. */
let version = 0;
let choosingGpu = false;
let starting: Promise<void> | null = null;
/** The connection generation the models were loaded for. */
let loadedFor = -1;
/** Every component that follows the store registers the same handler; one event is applied once. */
let lastEvent: HostEventDto | null = null;

function publish(next: Partial<ModelsSnapshot>) {
  snapshot = { ...snapshot, ...next };
  listeners.forEach(listener => listener());
}

function subscribe(listener: () => void) {
  listeners.add(listener);
  return () => { listeners.delete(listener); };
}

function actionError(error: unknown): ActionError {
  return error instanceof ApiError ? { code: error.code, args: error.args } : { code: ErrorCodes.Unexpected, args: {} };
}

function apply(dto: ModelsDto) {
  const provisioning = dto.provisioning;
  // Paused or stopped: the speed starts again from the next progress.
  const flowing = provisioning.running && provisioning.retryAtUtc === null && !provisioning.paused;
  publish({ dto, done: provisioning.doneBytes, total: provisioning.totalBytes, samples: flowing ? snapshot.samples : [], selectedGpu: chosenGpu(dto) });
}

/** A command's own answer. A read asked while the command ran is newer by count but may say what was true before the command ended (a
 * load read as «Cargando», its «cargado» event missed while the live link reconnected); so when that read has taken the command's
 * place, the models are read once more, now that the command is over. */
function settle(mine: number, result: ModelsDto) {
  if (mine === version) apply(result);
  else void refreshModels();
}

/** Asks the Host for the models; false when it did not answer. */
export async function refreshModels(refreshGpu = false): Promise<boolean> {
  const mine = ++version;
  try {
    const dto = await api.models(refreshGpu);
    if (mine === version) apply(dto);
    return true;
  } catch {
    // An unreachable Host has its own notice; the next connection refreshes again.
    return false;
  }
}

/** «models.progress»: moves the bars without asking the Host. */
function onProgress(done: number, total: number) {
  if (!snapshot.dto) return;
  const now = Date.now();
  let samples = [...snapshot.samples];
  const last = samples[samples.length - 1];
  // A gap (an installation, a lost connection) would make the speed look slower than it is.
  if (last && (done < last.done || now - last.time > 10_000)) samples = [];
  samples.push({ time: now, done });
  while (samples.length > 2 && now - samples[0]!.time > 30_000) samples.shift();
  publish({ done, total, samples });
}

function onEvent(event: HostEventDto) {
  if (event === lastEvent) return;
  lastEvent = event;
  if (event.kind === HostEventKinds.ModelsChanged) void refreshModels();
  else if (event.kind === HostEventKinds.ModelsProgress) {
    const done = Number(event.data.done);
    const total = Number(event.data.total);
    if (event.data.done && event.data.total && Number.isFinite(done) && Number.isFinite(total)) onProgress(done, total);
  }
}

const Kinds = [HostEventKinds.ModelsChanged, HostEventKinds.ModelsProgress];

/** The models' store; the first component that shows it loads it, and it loads again after a reconnection. */
export function useModels(): ModelsSnapshot {
  const connection = useConnection();
  useHostEvents(Kinds, onEvent);
  useEffect(() => {
    if (connection.state !== 'online' || loadedFor === connection.generation) return;
    const generation = connection.generation;
    loadedFor = generation;
    void refreshModels().then(answered => { if (!answered && loadedFor === generation) loadedFor = -1; });
  }, [connection.state, connection.generation]);
  return useSyncExternalStore(subscribe, () => snapshot);
}

// ------------------------------------------------------------------ commands

async function run(action: () => Promise<ModelsDto>, report: Report) {
  if (snapshot.busy) return;
  publish({ busy: true });
  try {
    const mine = ++version;
    const result = await action();
    settle(mine, result);
  } catch (error) {
    if (error instanceof ApiError && (error.code === ErrorCodes.ModelsGpuUnavailable || error.code === ErrorCodes.ModelsLlmLoadFailed)) {
      // The page shows these itself: the graphics card banner, or the strip's failed state.
      await refreshModels(error.code === ErrorCodes.ModelsGpuUnavailable);
    } else {
      report(error);
      await refreshModels();
    }
  } finally {
    publish({ busy: false });
  }
}

/** Starts or resumes the download when something is missing and the graphics card can run it (D61). After a problem, only the
 * first start's step retries by itself; the Models page leaves that to the banner's or the row's «Reintentar». */
export function startModelsIfNeeded(retryProblems: boolean, report: Report): Promise<void> {
  starting ??= (async () => {
    try {
      await refreshModels(true);
      const dto = snapshot.dto;
      if (!dto || dto.ready || !gpuUsable(dto.gpu.status)) return;
      if (dto.provisioning.running && !dto.provisioning.paused) return;
      if (!retryProblems && (dto.provisioning.errorCode !== null || anyFailed(dto))) return;
      await run(() => api.startModels(), report);
    } finally {
      starting = null;
    }
  })();
  return starting;
}

/** «Reintentar»: the banner's and a failed row's. */
export function retryModels(report: Report) {
  return run(() => api.startModels(), report);
}

/** «Reintentar ahora» skips the wait: pausing ends it, and starting resumes where the download stopped. */
export function retryModelsNow(report: Report) {
  return run(async () => {
    await api.pauseModels();
    return api.startModels();
  }, report);
}

/** «Usar», «Descargar y usar» and «Usar <recomendado>». */
export function activateLlm(id: string, report: Report) {
  return run(() => api.activateLlm(id), report);
}

/** M1 (175 A): a command's answer obtained elsewhere («Descargar y usar» in the notice): it is newer than any read in flight. */
export function applyModels(dto: ModelsDto) {
  ++version;
  apply(dto);
}

/** M1 (D245, 175 A): «Ahora no», or closing the notice: the recommended model is not offered again. */
export function dismissRecommendedOffer(report: Report) {
  return run(() => api.dismissRecommendedOffer(), report);
}

/** «Liberar memoria», and «Cancelar» while the model loads (releasing stops the load at once). */
export function releaseLlm(report: Report) {
  return run(() => api.releaseLlm(), report);
}

/** «Cargar ahora» (D66). It can take a while, so it does not block the other actions. */
export async function loadLlm(report: Report) {
  try {
    const mine = ++version;
    const result = await api.loadLlm();
    settle(mine, result);
  } catch (error) {
    if (!(error instanceof ApiError && error.code === ErrorCodes.ModelsLlmLoadFailed)) report(error);
    await refreshModels();
  }
}

/** A graphics card chosen in the strip's list (S4, 54 B); the Host is told at once. */
export async function chooseGpu(uuid: string) {
  if (uuid === snapshot.selectedGpu) return;
  publish({ selectedGpu: uuid });
  const dto = snapshot.dto;
  if (uuid === (dto?.chosenGpu ?? dto?.gpu.uuid) || choosingGpu) return;
  choosingGpu = true;
  publish({ gpuError: null });
  try {
    const mine = ++version;
    const result = await api.chooseGpu(uuid);
    settle(mine, result);
  } catch (error) {
    publish({ gpuError: actionError(error) });
    await refreshModels(true);
  } finally {
    choosingGpu = false;
  }
}

/** M1 (D259, 202 A): a value of «Memoria extra»; the Host is told at once, and the model uses it from its next load. */
export async function chooseExtraMemory(mib: number, report: Report) {
  if (mib === (snapshot.chosenExtraMemory ?? snapshot.dto?.extraMemoryMib)) return;
  publish({ chosenExtraMemory: mib });
  // A later choice is still on its way: its own answer follows.
  const done = () => { if (snapshot.chosenExtraMemory === mib) publish({ chosenExtraMemory: null }); };
  try {
    const mine = ++version;
    const result = await api.setLlmExtraMemory(mib);
    if (mine === version) apply(result);
    else await refreshModels();
    done();
  } catch (error) {
    done();
    report(error);
    await refreshModels();
  }
}

/** D283 (234 B): a value of «Peticiones a internet»; the Host is told at once, and a search under way keeps the limit it started with. */
export async function chooseWebRequests(requests: number, report: Report) {
  if (requests === (snapshot.chosenWebRequests ?? snapshot.dto?.webRequests)) return;
  publish({ chosenWebRequests: requests });
  const done = () => { if (snapshot.chosenWebRequests === requests) publish({ chosenWebRequests: null }); };
  try {
    const mine = ++version;
    const result = await api.setWebRequests(requests);
    if (mine === version) apply(result);
    else await refreshModels();
    done();
  } catch (error) {
    done();
    report(error);
    await refreshModels();
  }
}

/** «Importar modelo…» once a .gguf file is chosen. Its own problems show under the tile (S0, D58); the others on the page. */
export async function importLlm(path: string, report: Report) {
  if (snapshot.importing) return;
  publish({ importing: true, importError: null });
  try {
    const mine = ++version;
    const result = await api.importLlm(path);
    settle(mine, result);
  } catch (error) {
    if (error instanceof ApiError && (error.code === ErrorCodes.ModelsImportInvalid || error.code === ErrorCodes.ModelsImportPartMissing))
      publish({ importError: actionError(error) });
    else report(error);
  } finally {
    publish({ importing: false });
  }
}
