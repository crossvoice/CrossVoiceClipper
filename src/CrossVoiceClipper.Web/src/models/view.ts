// What the models' pages say, as the Desktop's ModelRow, LlmCard, ModelsBanner, ActiveModelStrip, GpuChoice and the texts of
// ModelsState: pure functions of the store's snapshot, computed again on every change and in the current language.
import { bytes, gigabytes, gpuMemory, percent, systemMemory } from '../display';
import { ErrorCodes, LlmExtraMemory, ModelGroups, type LlmDto, type ModelsDto, type PackageState } from '../generated/contracts';
import { errorHelp, errorTitle, number, plural, t, tf } from '../i18n';
import type { IconName } from '../icons';
import type { ActionError, ModelsSnapshot } from './state';

export type RowKind = 'Engine' | 'Tools' | 'Transcription' | 'Voices' | 'Sounds' | 'Denoise' | 'Echo' | 'Llm';

/** What a download row or a model tile says about its state (screens 22 B and 21 A). */
export type RowState = 'Missing' | 'Waiting' | 'Downloading' | 'Offline' | 'Paused' | 'Installing' | 'Checking' | 'Installed' | 'Verified' | 'Ready' | 'Failed';

/** A pill's or a text's color: neutral, ok, info, warn or err. */
export type Tone = '' | 'ok' | 'info' | 'warn' | 'err';

/** One line of the download (22 B) and one tile of «Incluido con esta versión» (21 A): the models' engine as one row, the tools
 * as one row, an audio model, or the active language model. */
export type Row = {
  kind: RowKind;
  llm: LlmDto | null;
  size: number;
  /** The bytes the Host reported; progress events add to it while it downloads. */
  baseDone: number;
  done: number;
  state: RowState;
  errorCode: string | null;
  errorArgs: Record<string, string> | null;
  /** M1 (174 B): the recommended model on a PC short of system memory, listed at the first start but not downloaded; note says why. */
  notDownloaded?: boolean;
  note?: string;
  /** M1 (173 A): the first start shows the model's note right under this row, which then has no line of its own. */
  noteBelow?: boolean;
};

export type RowView = {
  key: string;
  icon: IconName;
  title: string;
  description: string;
  /** The tiles have less room: the engine drops «se instala una vez». */
  tileDescription: string;
  sizeText: string;
  progress: number;
  stateText: string;
  tone: Tone;
  /** Waiting and not downloaded read as plain text, as in the mockups; the rest as pills. */
  stateIsPill: boolean;
  barTone: Tone;
  /** A tile shows its bar while it is on its way: not before, after or when it failed. */
  showBar: boolean;
  failed: boolean;
  verified: boolean;
  /** One line on why it failed, in place of its description (23 A, case 3). */
  reason: string;
  reasonHelp: string;
  /** M1 (174 B): «Sugerido para este PC» next to the language model's name. */
  suggested: boolean;
  /** M1 (174 B): not downloaded on this PC, with its reason and «Descargarlo igualmente», which makes it the active model. */
  notDownloaded: boolean;
  note: string | null;
  llmId: string | null;
  noteBelow: boolean;
};

/** A language model card (21 A): the catalog's ones and the imported ones. */
export type CardView = {
  id: string;
  llm: LlmDto;
  /** The «Recomendado» mark: the catalog's recommended model only (M1, D244). */
  recommended: boolean;
  /** M1 (174 B): «Sugerido para este PC» in place of «Recomendado». */
  suggested: boolean;
  imported: boolean;
  active: boolean;
  title: string;
  description: string;
  sizeText: string;
  /** 250 A: its package brings the image reader, which its size says. */
  readsImages: boolean;
  memoryText: string;
  /** The active model's download while it is not there yet, shown as the rows show it. */
  download: RowView | null;
  showRetry: boolean;
  showDownloadPill: boolean;
  showDownloadText: boolean;
  /** The download bar; an imported model is never downloaded, so it has none. */
  showDownloadBar: boolean;
  showVerified: boolean;
  showUse: boolean;
  /** A model on the PC that is not active can be removed (D66); a recommended one comes back with «Descargar y usar». An imported
   * model that lacks one of its files can be removed too, since it cannot be used. */
  showRemove: boolean;
  /** A catalog model that is not on the PC: activating it starts its download. One already on its way to become active (M1) shows its
   * download instead. */
  showDownload: boolean;
  /** M1 (172 A): the model does not fit whole on the card shown, so it will be slower there. */
  showSlowNote: boolean;
  /** M1 (174 B): this PC has less system memory than the model needs; this note takes the place of 172 A's. */
  memoryNote: string | null;
  /** M1 (D247): downloading while the active model keeps working; it becomes active when its download ends. */
  activatesWhenReady: boolean;
};

/** The active language model strip and its four states (21 A and its states sheet). */
export type StripView = {
  name: string;
  text: string;
  failed: boolean;
  loading: boolean;
  icon: IconName;
  statusText: string;
  statusTone: Tone;
  memoryPercent: number;
  memoryText: string;
  /** «Cargar ahora» needs the model file, llama-server and a compatible graphics card. */
  canLoad: boolean;
  showLoad: boolean;
  showCancel: boolean;
  showRelease: boolean;
  showRetry: boolean;
  showUseRecommended: boolean;
  useRecommendedText: string;
  recommendedId: string | null;
};

/** A banner for a problem of the whole download or of Clipper (23 A): red when it blocks, yellow when Clipper keeps working. */
export type BannerView = {
  warning: boolean;
  icon: IconName;
  title: string;
  /** The message; the lost connection's counts down to the next automatic retry. */
  message: (now: number) => string;
  countdown: boolean;
  retryText: string | null;
  retry: 'start' | 'now' | null;
  /** S11.1: the amber warning of a card below the floor, which leaves the first start's information in view. */
  gpuWarning?: boolean;
};

/** S11.1 (D174, 114 A): a compatible card, or one below the floor, which works with a warning. */
export function gpuUsable(status: string | undefined): boolean {
  return status === 'Compatible' || status === 'BelowFloor';
}

export type GpuChoiceView = { uuid: string; name: string };

/** M1 (D259, 202 A): the active model strip's second line. The note gives the recommended value, or says that a loaded model keeps
 * the memory it was loaded with. */
export type ExtraMemoryView = { steps: { mib: number; label: string; chosen: boolean }[]; note: string };

/** D283 (234 B): the assistant's requests to the internet for a search, under the extra memory; 0 is no limit. */
export type WebRequestsView = { steps: { requests: number; label: string; chosen: boolean }[]; note: string };

function webRequests(dto: ModelsDto, chosen: number): WebRequestsView {
  return {
    steps: (dto.webRequestsChoices ?? []).map(n => ({ requests: n, label: n === 0 ? t('Models.WebRequests.NoLimit') : number(n), chosen: n === chosen })),
    note: t(chosen === 0 ? 'Models.WebRequests.Note.NoLimit' : 'Models.WebRequests.Note'),
  };
}

function extraMemory(dto: ModelsDto, chosen: number): ExtraMemoryView {
  const label = (mib: number) => mib === 0 ? t('Models.ExtraMemory.None') : tf('Models.ExtraMemory.Gigabytes', { n: mib / 1024 });
  const loaded = dto.runtime.extraMemoryMib;
  return {
    steps: (dto.extraMemoryChoicesMib ?? []).map(mib => ({ mib, label: label(mib), chosen: mib === chosen })),
    note: loaded !== null && loaded !== chosen ? t('Models.ExtraMemory.Pending') : tf('Models.ExtraMemory.Recommended', { size: label(LlmExtraMemory.DefaultMib) }),
  };
}

const LlamaPackage = 'engine.llama';
const EchoPackage = 'audio.echo';
const AudioRows: readonly (readonly [string, RowKind])[] = [
  ['audio.transcription', 'Transcription'],
  ['audio.voices', 'Voices'],
  ['audio.sounds', 'Sounds'],
  // S5: MossFormer2_SE_48K (D103).
  ['audio.denoise', 'Denoise'],
  // D318: only while its option is on.
  [EchoPackage, 'Echo'],
];

// ------------------------------------------------------------------ the rows

/** D318: the option that takes out the room's echo is on, and its model is not on the PC yet. */
export function echoMissing(dto: ModelsDto | null): boolean {
  return !!dto && dto.packages.some(p => p.id === EchoPackage && p.state !== 'Ready');
}

/** The connection dropped and the Host retries by itself (23 A, case 2). */
export function isOffline(dto: ModelsDto | null): boolean {
  return !!dto && dto.provisioning.running && dto.provisioning.retryAtUtc !== null;
}

export function isPaused(dto: ModelsDto | null): boolean {
  return !!dto && (isOffline(dto) || (dto.provisioning.running && dto.provisioning.paused));
}

function argsFor(dto: ModelsDto, code: string | null): Record<string, string> | null {
  return code !== null && dto.provisioning.errorCode === code ? dto.provisioning.errorArgs : null;
}

function mapState(state: PackageState, offline: boolean, imported: boolean): RowState {
  switch (state) {
    case 'Ready': return imported ? 'Ready' : 'Verified';
    case 'Downloading': return offline ? 'Offline' : 'Downloading';
    case 'Installing': return 'Installing';
    case 'Checking': return 'Checking';
    case 'Paused': return 'Paused';
    case 'Failed': return 'Failed';
    case 'Waiting': return 'Waiting';
    default: return 'Missing';
  }
}

function row(kind: RowKind, llm: LlmDto | null, size: number, done: number, state: RowState, errorCode: string | null, errorArgs: Record<string, string> | null): Row {
  return { kind, llm, size, baseDone: done, done, state, errorCode, errorArgs };
}

/** The engine's parts (Python, llama-server, the packages and their check on the graphics card) as one row: its size is their
 * downloads, and it is verified only when all of them are. The acquisition tools (S3) are one row the same way. */
function groupRow(dto: ModelsDto, offline: boolean, group: string, kind: RowKind): Row {
  const parts = dto.packages.filter(p => p.group === group);
  const failed = parts.find(p => p.state === 'Failed');
  const some = (state: PackageState) => parts.some(p => p.state === state);
  const state: RowState =
    parts.length > 0 && parts.every(p => p.state === 'Ready') ? 'Verified'
    : failed ? 'Failed'
    : some('Downloading') ? (offline ? 'Offline' : 'Downloading')
    : some('Installing') ? 'Installing'
    : some('Checking') ? 'Checking'
    : some('Paused') ? 'Paused'
    // Downloaded and installed; the check on the graphics card runs once everything else is there.
    : parts.filter(p => p.downloadBytes > 0).every(p => p.state === 'Ready') ? 'Installed'
    : some('Waiting') ? 'Waiting'
    : 'Missing';
  const code = failed?.errorCode ?? null;
  return row(kind, null, parts.reduce((sum, p) => sum + p.downloadBytes, 0), parts.reduce((sum, p) => sum + p.doneBytes, 0), state, code, argsFor(dto, code));
}

export type Rows = { rows: Row[]; tiles: Row[]; llmRow: Row | null; pendingRow: Row | null };

/** M1 (174 B): «Necesita 32 GB de memoria del sistema y este PC tiene 16 GB.» */
export function memoryNote(dto: ModelsDto, llm: LlmDto): string {
  return tf('Models.Llm.SystemMemoryShort', { need: systemMemory(llm.minSystemMemoryBytes), have: systemMemory(dto.systemMemoryBytes) });
}

/** M1 (173 A, 174 B): the note under the active language model at the first start: too little system memory for it, else slower on
 * this card. */
export function llmNote(dto: ModelsDto): { text: string; memory: boolean } | null {
  const active = dto.llms.find(l => l.active);
  if (!active) return null;
  if (active.systemMemoryShort) return { text: memoryNote(dto, active), memory: true };
  return active.slowerOnThisCard ? { text: t('Models.Llm.SlowerOnThisCard'), memory: false } : null;
}

/** The download rows (22 B): the engine, the tools, the audio models and the active language model; the tiles (21 A) are the same
 * rows without the language model. <done> is the progress events' figure: the bytes since the Host's last report belong to the
 * row that is downloading, since downloads run one at a time. */
export function buildRows(dto: ModelsDto, done?: number): Rows {
  const offline = isOffline(dto);
  const rows: Row[] = [groupRow(dto, offline, ModelGroups.Engine, 'Engine')];
  // S3: FFmpeg, Deno and yt-dlp as one row, after the engine (sheet 41, case 9).
  if (dto.packages.some(p => p.group === ModelGroups.Tools)) rows.push(groupRow(dto, offline, ModelGroups.Tools, 'Tools'));
  for (const [id, kind] of AudioRows) {
    const found = dto.packages.find(p => p.id === id);
    if (found) rows.push(row(kind, null, found.downloadBytes, found.doneBytes, mapState(found.state, offline, false), found.errorCode, argsFor(dto, found.errorCode)));
  }
  const tiles = [...rows];
  const active = dto.llms.find(l => l.active);
  const recommended = dto.llms.find(l => l.recommended);
  const llmRow = active
    ? row('Llm', active, active.sizeBytes, active.doneBytes, mapState(active.state, offline, active.source === 'Imported'), active.errorCode, argsFor(dto, active.errorCode))
    : null;
  if (llmRow) llmRow.noteBelow = llmNote(dto) !== null;
  // M1 (174 B): on a PC short of system memory the suggested model is the one downloaded; the recommended one is listed above it,
  // greyed, with the reason and «Descargarlo igualmente».
  if (active?.suggestedForThisPc && recommended && recommended.systemMemoryShort && !recommended.active && !recommended.activatesWhenReady
    && recommended.state !== 'Ready')
    rows.push({ ...row('Llm', recommended, recommended.sizeBytes, 0, 'Missing', null, null), notDownloaded: true, note: memoryNote(dto, recommended) });
  if (llmRow) rows.push(llmRow);
  // M1 (D247): a model downloading to become active, whose card shows its download as the active one does.
  const pending = dto.llms.find(l => l.activatesWhenReady && !l.active && l.state !== 'Ready');
  const pendingRow = pending
    ? row('Llm', pending, pending.sizeBytes, pending.doneBytes, mapState(pending.state, offline, false), pending.errorCode, argsFor(dto, pending.errorCode))
    : null;
  const live = rows.find(r => r.state === 'Downloading') ?? (pendingRow?.state === 'Downloading' ? pendingRow : undefined);
  if (live && done !== undefined) {
    const delta = done - dto.provisioning.doneBytes;
    live.done = Math.min(Math.max(live.baseDone + delta, live.baseDone), Math.max(live.baseDone, live.size));
  }
  return { rows, tiles, llmRow, pendingRow };
}

export function anyFailed(dto: ModelsDto): boolean {
  return buildRows(dto).rows.some(r => r.state === 'Failed');
}

function rowIcon(kind: RowKind): IconName {
  switch (kind) {
    case 'Engine': return 'engine';
    case 'Tools': return 'tool';
    case 'Transcription': return 'wave';
    case 'Voices': return 'voice';
    case 'Sounds': return 'spark';
    case 'Denoise': return 'denoise';
    case 'Echo': return 'echo';
    default: return 'chip';
  }
}

function rowTitle(r: Row): string {
  switch (r.kind) {
    case 'Engine': return t('Models.Engine.Name');
    case 'Tools': return t('Models.Tools.Name');
    case 'Transcription': return t('Models.Transcription.Name');
    case 'Voices': return t('Models.Voices.Name');
    case 'Sounds': return t('Models.Sounds.Name');
    case 'Denoise': return t('Models.Denoise.Name');
    case 'Echo': return t('Models.Echo.Name');
    // M1 (D244): only the recommended model says so; the optional one (the 4B) is its name.
    default: return r.llm?.source === 'Imported' ? tf('Models.Llm.ImportedName', { name: r.llm.name })
      : r.llm?.recommended ? tf('Models.Llm.RowName', { name: r.llm.name }) : r.llm?.name ?? '';
  }
}

function rowDescription(r: Row): string {
  switch (r.kind) {
    case 'Engine': return t('Models.Engine.Text');
    case 'Tools': return t('Models.Tools.Text');
    case 'Transcription': return t('Models.Transcription.Text');
    case 'Voices': return t('Models.Voices.Text');
    case 'Sounds': return t('Models.Sounds.Text');
    case 'Denoise': return t('Models.Denoise.Text');
    case 'Echo': return t('Models.Echo.Text');
    default: {
      // S9 (sheet 93 case 6): an imported model's figure measured at its last load, not the estimate from its files.
      const memory = r.llm?.gpuMemoryBytes;
      if (memory === null || memory === undefined) return t('Models.Active.Text');
      return r.llm!.gpuMemoryMeasured ? tf('Models.Llm.RowTextMeasured', { memory: bytes(memory) }) : tf('Models.Llm.RowText', { memory: bytes(memory) });
    }
  }
}

function rowStateText(r: Row, progress: number): string {
  if (r.notDownloaded) return t('FirstStart.Models.NotDownloaded');
  switch (r.state) {
    case 'Verified': return t('Models.State.Verified');
    case 'Ready': return t('Models.State.Ready');
    case 'Downloading': return tf('Models.State.Downloading', { percent: percent(progress) });
    case 'Offline': return t('Models.State.Offline');
    case 'Paused': return t('Models.State.Paused');
    case 'Installing': return t('Models.State.Installing');
    case 'Checking': return t('Models.State.Checking');
    case 'Installed': return t('Models.State.Installed');
    case 'Waiting': return t('Models.State.Waiting');
    case 'Failed': return t('Models.State.Failed');
    // An imported model is never downloaded: a missing one lacks one of its files.
    default: return r.llm?.source === 'Imported' ? t('Models.State.FilesMissing') : t('Models.State.Missing');
  }
}

function rowTone(state: RowState): Tone {
  switch (state) {
    case 'Verified': case 'Ready': return 'ok';
    case 'Downloading': case 'Installing': case 'Checking': return 'info';
    case 'Offline': case 'Paused': return 'warn';
    case 'Failed': return 'err';
    default: return '';
  }
}

function rowReason(r: Row): string {
  if (r.state !== 'Failed') return '';
  switch (r.errorCode) {
    case ErrorCodes.ModelsVerificationFailed: return t('Models.Reason.Verification');
    case ErrorCodes.ModelsDownloadFailed: return t('Models.Reason.Download');
    case ErrorCodes.ModelsInstallFailed: return t('Models.Reason.Install');
    case ErrorCodes.ModelsEngineCheckFailed: return t('Models.Reason.EngineCheck');
    case null: return errorTitle(ErrorCodes.Unexpected);
    default: return errorTitle(r.errorCode, r.errorArgs ?? undefined);
  }
}

export function viewRow(r: Row, index: number): RowView {
  const progress = r.state === 'Verified' || r.state === 'Ready' ? 100 : r.size > 0 ? (100 * r.done) / r.size : 0;
  const tone = rowTone(r.state);
  const description = rowDescription(r);
  const failed = r.state === 'Failed';
  return {
    key: r.llm ? `llm:${r.llm.id}` : `${r.kind}:${index}`,
    icon: rowIcon(r.kind),
    title: rowTitle(r),
    description,
    tileDescription: r.kind === 'Engine' ? t('Models.Engine.TileText') : r.kind === 'Tools' ? t('Models.Tools.TileText') : description,
    sizeText: gigabytes(r.size),
    progress,
    stateText: rowStateText(r, progress),
    tone,
    stateIsPill: r.state !== 'Missing' && r.state !== 'Waiting',
    barTone: tone === '' ? 'info' : tone,
    showBar: r.state === 'Downloading' || r.state === 'Offline' || r.state === 'Paused' || r.state === 'Installing' || r.state === 'Checking',
    failed,
    verified: r.state === 'Verified' || r.state === 'Ready',
    reason: rowReason(r),
    reasonHelp: failed ? errorHelp(r.errorCode ?? ErrorCodes.Unexpected, r.errorArgs ?? undefined) : '',
    suggested: r.kind === 'Llm' && r.llm?.suggestedForThisPc === true,
    notDownloaded: r.notDownloaded === true,
    note: r.note ?? null,
    llmId: r.llm?.id ?? null,
    noteBelow: r.noteBelow === true,
  };
}

// ------------------------------------------------------------------ the language model cards and the strip

/** M1: each catalog model's own description, by its id; a model without one shows none. */
function description(dto: LlmDto): string {
  if (dto.source !== 'Recommended') return '';
  switch (dto.id) {
    case 'qwen4-35b-a3b-ud-iq2_m': return t('Models.Llm.Qwen4.Text');
    case 'qwen3.5-4b-q4_k_s': return t('Models.Llm.Qwen35.Text');
    default: return '';
  }
}

function card(models: ModelsDto, dto: LlmDto, download: RowView | null): CardView {
  // A model of CrossVoice's catalog: checked by its hash and downloaded again with «Descargar y usar».
  const catalog = dto.source === 'Recommended';
  const imported = dto.source === 'Imported';
  const active = dto.active;
  const ready = dto.state === 'Ready';
  const memory = dto.gpuMemoryBytes;
  return {
    id: dto.id,
    llm: dto,
    recommended: dto.recommended,
    suggested: dto.suggestedForThisPc,
    imported,
    active,
    title: imported ? tf('Models.Llm.ImportedName', { name: dto.name }) : dto.name,
    description: description(dto),
    sizeText: gigabytes(dto.sizeBytes),
    readsImages: dto.readsImages,
    memoryText: memory === null ? '—' : dto.gpuMemoryMeasured ? tf('Models.Llm.MemoryMeasured', { size: bytes(memory) }) : tf('Models.Llm.MemoryValue', { size: bytes(memory) }),
    download,
    showRetry: download?.failed === true,
    showDownloadPill: download?.stateIsPill === true,
    showDownloadText: download !== null && !download.stateIsPill,
    showDownloadBar: download !== null && !imported,
    showVerified: active && ready && catalog,
    showUse: !active && ready,
    showRemove: !active && (ready || imported),
    showDownload: !active && !ready && catalog && !dto.activatesWhenReady,
    showSlowNote: dto.slowerOnThisCard && !dto.systemMemoryShort,
    memoryNote: dto.systemMemoryShort ? memoryNote(models, dto) : null,
    activatesWhenReady: dto.activatesWhenReady,
  };
}

function strip(dto: ModelsDto, llm: LlmDto): StripView {
  const runtime = dto.runtime.state;
  const recommended = dto.llms.find(l => l.recommended) ?? null;
  const failed = runtime === 'Failed';
  const used = dto.runtime.gpuMemoryBytes ?? llm.gpuMemoryBytes;
  const total = dto.gpu.memoryBytes;
  const expected = llm.gpuMemoryBytes === null ? '—' : bytes(llm.gpuMemoryBytes);
  const canLoad = llm.state === 'Ready' && gpuUsable(dto.gpu.status) && dto.packages.some(p => p.id === LlamaPackage && p.state === 'Ready');
  const name = llm.source === 'Imported' ? tf('Models.Llm.ImportedName', { name: llm.name })
    : llm.quantization ? tf('Models.Active.Name', { name: llm.name, quantization: llm.quantization }) : llm.name;
  const reason = dto.runtime.errorReason;
  let statusText: string;
  let statusTone: Tone;
  let memoryText: string;
  switch (runtime) {
    case 'Loading':
      statusText = t('Models.Runtime.Loading');
      statusTone = 'info';
      memoryText = tf('Models.Runtime.LoadingText', { size: expected });
      break;
    case 'Loaded':
      statusText = t('Models.Runtime.Loaded');
      statusTone = 'ok';
      memoryText = tf('Models.Runtime.LoadedText', { used: bytes(used), total: total === null ? '—' : gpuMemory(total) });
      break;
    case 'Failed':
      statusText = t('Models.Runtime.Failed');
      statusTone = 'err';
      memoryText = tf('Models.Runtime.FailedText', { size: expected });
      break;
    default:
      statusText = t('Models.Runtime.NotLoaded');
      statusTone = '';
      memoryText = canLoad ? t('Models.Runtime.NotLoadedText') : t('Models.Runtime.NotReadyText');
  }
  return {
    name,
    text: failed ? errorHelp(dto.runtime.errorCode ?? ErrorCodes.ModelsLlmLoadFailed, reason ? { reason } : undefined) : t('Models.Active.Text'),
    failed,
    loading: runtime === 'Loading',
    icon: failed ? 'alert' : 'gpu',
    statusText,
    statusTone,
    memoryPercent: runtime === 'Loaded' && used !== null && total !== null && total > 0 ? Math.min(100, (100 * used) / total) : 0,
    memoryText,
    canLoad,
    showLoad: runtime === 'NotLoaded',
    showCancel: runtime === 'Loading',
    showRelease: runtime === 'Loaded',
    showRetry: failed,
    showUseRecommended: failed && recommended !== null && recommended.state === 'Ready' && recommended.id !== llm.id,
    useRecommendedText: tf('Models.UseRecommended', { name: recommended?.name }),
    recommendedId: recommended?.id ?? null,
  };
}

// ------------------------------------------------------------------ banners

function retryCountdown(dto: ModelsDto, now: number): string {
  const at = dto.provisioning.retryAtUtc;
  const seconds = at ? Math.ceil((Date.parse(at) - now) / 1000) : 0;
  return seconds > 0 ? tf('Models.Banner.Retrying', { seconds }) : t('Models.Banner.RetryingNow');
}

/** The disk space banner with sizes, from the Host's byte counts (23 A, case 1). */
function diskTexts(args: Record<string, string>): { title: string; message: string } {
  const integer = /^-?\d+$/;
  if (!integer.test(args.free ?? '') || !integer.test(args.needed ?? ''))
    return { title: errorTitle(ErrorCodes.ModelsDiskSpaceInsufficient, args), message: errorHelp(ErrorCodes.ModelsDiskSpaceInsufficient, args) };
  const free = Number(args.free);
  const needed = Number(args.needed);
  // Rounded up to a tenth of a GB, so freeing what it says is always enough.
  const tenth = (1024 * 1024 * 1024) / 10;
  const missing = Math.ceil(Math.max(0, needed - free) / tenth) * tenth;
  return {
    title: tf('Models.Banner.Disk.Title', { drive: args.drive ?? '' }),
    message: tf('Models.Banner.Disk.Text', { needed: bytes(needed), free: bytes(free), missing: bytes(missing) }),
  };
}

/** S0's rule (16 A, D65): the whole download or Clipper gets a banner; one model, its row. The graphics card comes first, since
 * nothing else can start without it (D61). */
function banner(dto: ModelsDto, failedRow: boolean): BannerView | null {
  const provisioning = dto.provisioning;
  if (!gpuUsable(dto.gpu.status)) {
    const help = errorHelp(ErrorCodes.ModelsGpuUnavailable);
    return { warning: false, icon: 'gpu', title: errorTitle(ErrorCodes.ModelsGpuUnavailable), message: () => help, countdown: false, retryText: null, retry: null };
  }
  if (provisioning.errorCode === ErrorCodes.ModelsDiskSpaceInsufficient && !provisioning.running) {
    const { title, message } = diskTexts(provisioning.errorArgs);
    return { warning: false, icon: 'alert', title, message: () => message, countdown: false, retryText: t('Banner.Retry'), retry: 'start' };
  }
  if (isOffline(dto)) {
    const help = errorHelp(ErrorCodes.ModelsDownloadInterrupted);
    return {
      warning: true, icon: 'wifiOff', title: errorTitle(ErrorCodes.ModelsDownloadInterrupted), message: now => help + ' ' + retryCountdown(dto, now),
      countdown: true, retryText: t('Models.Banner.RetryNow'), retry: 'now',
    };
  }
  // A failure no row can show, such as an unexpected one before any model started.
  const code = provisioning.errorCode;
  if (code !== null && !provisioning.running && !failedRow) {
    const help = errorHelp(code, provisioning.errorArgs);
    return { warning: false, icon: 'alert', title: errorTitle(code, provisioning.errorArgs), message: () => help, countdown: false, retryText: t('Banner.Retry'), retry: 'start' };
  }
  // S11.1 (D174, 114 A): a card below the floor works, with an amber warning that stays while nothing more urgent shows.
  if (dto.gpu.status === 'BelowFloor') {
    const text = t('Models.Gpu.BelowFloorBanner.Text');
    return { warning: true, icon: 'alert', title: t('Models.Gpu.BelowFloorBanner.Title'), message: () => text, countdown: false, retryText: null, retry: null, gpuWarning: true };
  }
  return null;
}

// ------------------------------------------------------------------ the graphics card and its choice (S4, 54 B)

function compatibleGpus(dto: ModelsDto) {
  return (dto.gpus ?? []).filter(g => gpuUsable(g.status) && g.uuid !== null);
}

/** The card Clipper uses, among the compatible ones. */
export function chosenGpu(dto: ModelsDto): string | null {
  const compatible = compatibleGpus(dto);
  const chosen = dto.chosenGpu ?? dto.gpu.uuid;
  return compatible.find(g => g.uuid === chosen)?.uuid ?? compatible[0]?.uuid ?? null;
}

function gpuName(dto: ModelsDto | null): string {
  const gpu = dto?.gpu;
  if (!gpu || gpu.name === null) return t('Models.Gpu.NotFound');
  return gpu.memoryBytes === null ? gpu.name : tf('Models.Gpu.Name', { name: gpu.name, memory: gpuMemory(gpu.memoryBytes) });
}

function gpuStateText(dto: ModelsDto | null): string {
  switch (dto?.gpu.status) {
    case 'Compatible': return t('Models.Gpu.Compatible');
    case 'DriverTooOld': return t('Models.Gpu.OldDriver');
    case 'BelowFloor': return t('Models.Gpu.BelowFloor');
    default: return t('Models.Gpu.Incompatible');
  }
}

export function actionErrorText(error: ActionError | null): string | null {
  return error ? errorTitle(error.code, error.args) + '. ' + errorHelp(error.code, error.args) : null;
}

// ------------------------------------------------------------------ progress (the pages, the sidebar, the footer and Projects)

export type Progress = {
  loaded: boolean;
  ready: boolean;
  running: boolean;
  offline: boolean;
  paused: boolean;
  downloading: boolean;
  percent: number;
  percentText: string;
  /** «Descargado 4,1 de 8,4 GB · 49 % · quedan unos 6 min». */
  progressLine: string;
  /** The «Modelos» entry's tooltip while the models download (22 B2). */
  navTooltip: string | null;
  navPercentText: string;
  /** The footer status while the models download, on every page but the first start. */
  footerStatus: string | null;
  projectsNoteTitle: string;
};

function timeLeft(s: ModelsSnapshot): string | null {
  const first = s.samples[0];
  const last = s.samples[s.samples.length - 1];
  if (s.samples.length < 2 || !first || !last) return null;
  const seconds = (last.time - first.time) / 1000;
  if (seconds < 3 || last.done <= first.done) return null;
  const remaining = (s.total - s.done) / ((last.done - first.done) / seconds);
  return remaining < 60 ? t('Models.Progress.UnderMinute') : plural('Models.Progress.Minutes', Math.ceil(remaining / 60));
}

export function progress(s: ModelsSnapshot, rows: readonly Row[]): Progress {
  const dto = s.dto;
  const ready = dto?.ready === true;
  const running = dto?.provisioning.running === true;
  const offline = isOffline(dto);
  const paused = isPaused(dto);
  const downloading = running && !ready;
  const value = s.total > 0 ? Math.min((100 * s.done) / s.total, ready ? 100 : 99) : 0;
  const percentText = percent(value);
  const installingNow = rows.some(r => r.state === 'Installing' || r.state === 'Checking');
  const left = installingNow || s.done >= s.total ? t('Models.Progress.Installing') : timeLeft(s) ?? t('Models.Progress.Estimating');
  const stopped = (dto?.provisioning.errorCode ?? null) !== null || rows.some(r => r.state === 'Failed');
  const tail = running ? (paused ? t('Models.Progress.Paused') : left) : stopped ? t('Models.Progress.Stopped') : null;
  const done = gigabytes(s.done);
  const total = gigabytes(s.total);
  let progressLine: string;
  if (ready) progressLine = tf('Models.Progress.Done', { total });
  else {
    const line = tf('Models.Progress.Line', { done, total, percent: percentText });
    progressLine = tail ? tf('Models.Join', { first: line, second: tail }) : line;
  }
  return {
    loaded: dto !== null,
    ready,
    running,
    offline,
    paused,
    downloading,
    percent: value,
    percentText,
    progressLine,
    navTooltip: !downloading ? null : paused ? tf('Nav.Models.TooltipPaused', { done, total }) : tf('Nav.Models.Tooltip', { done, total, left }),
    navPercentText: tf('Nav.Models.Progress', { percent: percentText }),
    footerStatus: !downloading ? null : paused ? tf('Footer.Status.DownloadPaused', { percent: percentText }) : tf('Footer.Status.Downloading', { percent: percentText }),
    projectsNoteTitle: tf('Projects.Downloading.Title', { percent: percentText }),
  };
}

// ------------------------------------------------------------------ everything a page shows

export type ModelsView = Progress & {
  busy: boolean;
  gpuUsable: boolean;
  gpuShowState: boolean;
  gpuStateColor: string;
  gpuIconColor: string;
  rows: RowView[];
  tiles: RowView[];
  cards: CardView[];
  strip: StripView | null;
  extraMemory: ExtraMemoryView | null;
  webRequests: WebRequestsView | null;
  banner: BannerView | null;
  gpuName: string;
  gpuStateText: string;
  /** Every compatible NVIDIA card; a list shows only when there is more than one (D87 point 10). */
  gpuChoices: GpuChoiceView[];
  canChooseGpu: boolean;
  selectedGpu: string | null;
  /** The NVIDIA cards that are not offered, named in a muted note. */
  incompatibleGpusText: string;
  gpuError: string | null;
  /** «Descarga 7,8 GB · ocupa ≈ 12,2 GB»: what is downloaded, and what the engine and the models take once installed. */
  totalsText: string;
  driveText: string;
  firstStartHint: string;
  infoBefore: string;
  infoAfter: string;
  showFirstStartInfo: boolean;
  includedText: string;
  includedAllVerified: boolean;
  /** The Models page shows the overall progress until everything is verified. */
  showProgressLine: boolean;
  storageFolder: string;
  storageText: string;
  importing: boolean;
  importError: string | null;
  /** M1 (173 A, 174 B): under the active language model at the first start, its note. */
  llmNote: { text: string; memory: boolean } | null;
  /** M1 (173 A): while the recommended model is not downloaded yet, the catalog model that fits whole on this card, to download in its
   * place. */
  instead: { id: string; preferSpeedText: string; insteadText: string } | null;
};

/** M1 (173 A): the model to download in place of the active recommended one that does not fit whole, or this PC is short of memory for. */
function instead(dto: ModelsDto): ModelsView['instead'] {
  const active = dto.llms.find(l => l.active);
  if (!active?.recommended || active.state === 'Ready' || !(active.slowerOnThisCard || active.systemMemoryShort)) return null;
  const others = dto.llms.filter(l => l.source === 'Recommended' && !l.active && !l.slowerOnThisCard && !l.systemMemoryShort);
  const other = others.find(l => l.suggestedForThisPc) ?? others[0];
  return other ? {
    id: other.id,
    preferSpeedText: tf('FirstStart.Models.PreferSpeed', { name: other.name, size: gigabytes(other.sizeBytes) }),
    insteadText: tf('FirstStart.Models.DownloadInstead', { name: other.name }),
  } : null;
}

export function modelsView(s: ModelsSnapshot): ModelsView {
  const dto = s.dto;
  const built: Rows = dto ? buildRows(dto, s.done) : { rows: [], tiles: [], llmRow: null, pendingRow: null };
  const views = new Map(built.rows.map((r, i) => [r, viewRow(r, i)] as const));
  const rows = built.rows.map(r => views.get(r)!);
  const tiles = built.tiles.map(r => views.get(r)!);
  const llmRow = built.llmRow ? views.get(built.llmRow)! : null;
  const failedRow = built.rows.some(r => r.state === 'Failed');
  const offline = isOffline(dto);

  const cards: CardView[] = [];
  if (dto) {
    // The recommended model first, then the rest of the catalog, then the imported ones.
    const ordered = [...dto.llms.filter(l => l.recommended), ...dto.llms.filter(l => l.source === 'Recommended' && !l.recommended),
      ...dto.llms.filter(l => l.source !== 'Recommended')];
    for (const llm of ordered) {
      // An imported model that lacks one of its files says so on its card, active or not. M1 (D247): a model downloading to become
      // active shows its download as the active one does.
      const download = llm.state === 'Ready' ? null
        : llm.active ? llmRow
        : built.pendingRow?.llm === llm ? viewRow(built.pendingRow, 0)
        : llm.source === 'Imported' ? viewRow(row('Llm', llm, llm.sizeBytes, llm.doneBytes, 'Missing', null, null), 0)
        : null;
      cards.push(card(dto, llm, download));
    }
  }
  const active = dto?.llms.find(l => l.active) ?? null;
  const shownBanner = dto ? banner(dto, failedRow) : null;

  const choices = dto ? compatibleGpus(dto).map(g => ({
    uuid: g.uuid!,
    name: g.memoryBytes === null ? g.name ?? g.uuid! : tf('Models.Gpu.Name', { name: g.name ?? g.uuid ?? '', memory: gpuMemory(g.memoryBytes) }),
  })) : [];
  const canChooseGpu = choices.length > 1;
  const others = (dto?.gpus ?? []).filter(g => !gpuUsable(g.status) && g.name !== null).map(g => g.name!);

  const verified = tiles.filter(tile => tile.verified).length;
  const info = t('FirstStart.Models.Info').split('{models}');
  const storage = dto?.storage;

  return {
    ...progress(s, built.rows),
    busy: s.busy,
    gpuUsable: gpuUsable(dto?.gpu.status),
    gpuShowState: !!dto && dto.gpu.status !== 'Compatible',
    gpuStateColor: dto?.gpu.status === 'Compatible' ? 'var(--active)' : dto?.gpu.status === 'BelowFloor' ? 'var(--warning)' : 'var(--error)',
    gpuIconColor: dto?.gpu.status === 'Compatible' ? 'var(--accent)' : dto?.gpu.status === 'BelowFloor' ? 'var(--warning)' : 'var(--error)',
    rows,
    tiles,
    cards,
    strip: dto && active ? strip(dto, active) : null,
    extraMemory: dto ? extraMemory(dto, s.chosenExtraMemory ?? dto.extraMemoryMib) : null,
    webRequests: dto ? webRequests(dto, s.chosenWebRequests ?? dto.webRequests) : null,
    banner: shownBanner,
    gpuName: gpuName(dto),
    gpuStateText: gpuStateText(dto),
    gpuChoices: choices,
    canChooseGpu,
    selectedGpu: s.selectedGpu ?? choices[0]?.uuid ?? null,
    incompatibleGpusText: !canChooseGpu || others.length === 0 ? ''
      : plural('Models.Gpu.Others', others.length, { names: others.join(t('Models.Gpu.NamesSeparator')) }),
    gpuError: actionErrorText(s.gpuError),
    totalsText: dto ? tf('Models.Totals', { download: gigabytes(dto.provisioning.totalBytes), disk: bytes(dto.storage.installedBytes) }) : '',
    driveText: tf('Common.DriveFree', { drive: storage?.driveName ?? '', free: bytes(storage?.freeBytes) }),
    firstStartHint: dto && !gpuUsable(dto.gpu.status) ? t('FirstStart.Models.NoGpuHint')
      : offline ? t('FirstStart.Models.OfflineHint')
      : t('FirstStart.Models.LaterHint'),
    infoBefore: info[0] ?? '',
    infoAfter: info.length > 1 ? info[1]! : '',
    showFirstStartInfo: shownBanner === null || shownBanner.gpuWarning === true,
    includedText: verified === tiles.length ? tf('Models.Included.AllVerified', { count: verified }) : tf('Models.Included.SomeVerified', { count: verified, total: tiles.length }),
    includedAllVerified: tiles.length > 0 && verified === tiles.length,
    showProgressLine: dto !== null && !dto.ready,
    storageFolder: storage?.folder ?? '',
    storageText: tf('Models.Storage.Text', { used: bytes(storage?.usedBytes ?? 0), drive: storage?.driveName ?? '', free: bytes(storage?.freeBytes) }),
    importing: s.importing,
    importError: actionErrorText(s.importError),
    llmNote: dto ? llmNote(dto) : null,
    instead: dto ? instead(dto) : null,
  };
}

// ------------------------------------------------------------------ M1: the recommended model's notice (175 A, D245)

export type OfferView = {
  recommendedId: string;
  subtitle: string;
  nowValue: string;
  /** «{name} · descarga de {size}», split around the recommended model's name, which shows in bold. */
  recommendedBefore: string;
  recommendedName: string;
  recommendedAfter: string;
  meanwhileValue: string;
  card: string;
  /** 172 A's note, where the recommended model does not fit whole on the card. */
  slower: boolean;
};

/** What «Hay un modelo recomendado nuevo» says, when the Host offers the recommended model. */
export function offerView(dto: ModelsDto | null): OfferView | null {
  if (!dto?.offerRecommended) return null;
  const recommended = dto.llms.find(l => l.recommended);
  const active = dto.llms.find(l => l.active);
  if (!recommended || !active) return null;
  const mark = '\u0001';
  const parts = tf('Models.Offer.RecommendedValue', { name: mark, size: gigabytes(recommended.sizeBytes) }).split(mark);
  return {
    recommendedId: recommended.id,
    subtitle: tf('Models.Offer.Subtitle', { recommended: recommended.name, active: active.name }),
    nowValue: tf('Models.Offer.NowValue', { name: active.name }),
    recommendedBefore: parts[0] ?? '',
    recommendedName: recommended.name,
    recommendedAfter: parts.slice(1).join(mark),
    meanwhileValue: tf('Models.Offer.MeanwhileValue', { name: active.name }),
    card: gpuName(dto),
    slower: recommended.slowerOnThisCard,
  };
}
