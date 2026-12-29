// L3.5: the Desktop's LibraryViewModel (S5's Library, 62 A; S7's, 71 A, D106, D108–D113) for the web client: the project's clips filtered
// by state, character, category, kind and a search, played from their masters, and the chosen clip in the editor (editor.ts). It lives
// with the project's page, not with the tab, so a draft stays while another tab shows (the Desktop's «a draft stays for when the Library
// shows again»), and it is read whatever tab shows, since it gives the tab its badge. «clips.changed» reads it again at most once every
// 600 ms; a decision shows its answer at once. One clip plays at a time: a master from the table, the audio copy for a draft or context.
// N2 (156 A, 156 B, 159 B, D212): the «Compuestas» filter, a composed clip's takes and pieces played alone, and the «Cobertura» view with
// its cell's clips, approved or rejected there.
// M2 (D248): a «clips.changed» newer than the shown Library reads only what changed since the shown revision (`?since=`), merged in place
// in one pass over the rows; any other reason to refresh (the tab shown, other events, a reconnection) reads the whole Library as before.
// With a Library of 70,000 clips the table draws only the rows in view (Library.tsx).
// 227 A: a click on a header orders the rows by that column after the filters (order.ts); the order is the project's, kept by the Engine and
// taken from each whole read that no click came after.
import { useEffect, useRef, useSyncExternalStore } from 'react';
import { api, ApiError } from '../api';
import { PcmPlayer } from '../audio';
import type { ConfirmRequest } from '../confirm';
import { bytes } from '../display';
import {
  ClipReasons, ErrorCodes, HostEventKinds, type ClipChangeDto, type ClipDto, type ClipLibraryDto, type ComposedPieceDto, type ComposedPieceRef, type AssistantPlaceDto,
  type LibraryOrderDto,
} from '../generated/contracts';
import { errorHelp, errorTitle, forPlatform, language, number, plural, t, tf } from '../i18n';
import { useConnection, useHostEvents } from '../live';
import { voiceError } from '../voices/text';
import { ClipDraft, soundKey, type JoinCheck } from './editor';
import { plain, retired } from './text';
import { keyOf, known, next, sorted, Unordered, type OrderKey } from './order';
import { MontageMaxMs, montageSource, refOf, takeOf, withinReach, type EdgePanelState, type Edges } from '../composer/text';

export type StateFilter = 'all' | 'published' | 'pending' | 'rejected' | 'composed';
export type CoverageCell = { voiceId: string; categoryId: string };
export type CoverageRow = { voiceId: string; name: string; cells: { categoryId: string; real: number; doubtful: number; composed: number }[] };
export type Option = { id: string | null; name: string };
/** D254 (182 B): a category of the grid under the editor, with its published clips for the character filter; «listed» when some clip has it,
 * so the category list offers it too. */
export type CategoryCount = { id: string; name: string; count: number; listed: boolean };

export const NoCategory = '\u0000none';
export const RetiredCategory = '\u0000retired';
const Speech = 'speech';
const Sounds = 'sounds';
/** How long a gap «Unir con el siguiente» bridges (D112 point 5), as the Engine checks it. */
const JoinGapMs = 1500;
/** «clips.changed» while files are extracted and translated: at most one read every 600 ms. */
const RefreshEveryMs = 600;
const NoticeMs = 8000;

/** The loudest sample of each of <count> stretches of 16-bit mono PCM, scaled so the loudest stretch fills the height. */
export function peaksOf(pcm: ArrayBuffer, count: number): number[] {
  const samples = Math.floor(pcm.byteLength / 2);
  if (samples === 0) return [];
  const view = new DataView(pcm);
  const peaks = new Array<number>(Math.min(count, samples)).fill(0);
  for (let i = 0; i < peaks.length; i++) {
    const from = Math.floor((i * samples) / peaks.length);
    const to = Math.floor(((i + 1) * samples) / peaks.length);
    let top = 0;
    for (let j = from; j < to; j++) top = Math.max(top, Math.abs(view.getInt16(j * 2, true)));
    peaks[i] = top / 32768;
  }
  const loudest = Math.max(...peaks);
  return loudest > 0.01 ? peaks.map(p => p / loudest) : peaks;
}

/** D251: context audio (16-bit mono) with the clip's gain, never past −1 dBFS: a passage louder than the clip lowers the gain of its
 * piece, so it is not clipped (the clip's own audio comes levelled from the Engine). */
export function levelled(pcm: ArrayBuffer, gainDb: number): ArrayBuffer {
  const source = new Int16Array(pcm, 0, Math.floor(pcm.byteLength / 2));
  let peak = 0;
  for (let i = 0; i < source.length; i++) peak = Math.max(peak, Math.abs(source[i]!));
  const ceiling = peak > 0 ? -1 - 20 * Math.log10(peak / 32768) : gainDb;
  const gain = Math.min(gainDb, ceiling);
  if (gain === 0 || gainDb === 0) return pcm;
  const factor = Math.pow(10, gain / 20);
  const result = new Int16Array(source.length);
  for (let i = 0; i < source.length; i++) result[i] = Math.max(-32768, Math.min(32767, Math.round(source[i]! * factor)));
  return result.buffer;
}

/** «+21 dB», «−8 dB», «0 dB»: a gain in whole decibels with its sign. */
export function levelText(gainDb: number): string {
  // Half away from zero, as the Desktop rounds it.
  const rounded = Math.sign(gainDb) * Math.round(Math.abs(gainDb));
  return (rounded > 0 ? '+' : rounded < 0 ? '−' : '') + Math.abs(rounded) + ' dB';
}

export class LibraryModel {
  data: ClipLibraryDto | null = null;
  all: ClipDto[] = [];
  rows: ClipDto[] = [];
  private searchable = new Map<string, string>();
  state: StateFilter = 'all';
  character: string | null = null;
  category: string | null = null;
  kind: string | null = null;
  /** D241: one reason a doubtful clip waits for, as the state column says it; null for every reason. */
  reason: string | null = null;
  search = '';
  private plainSearch = '';
  characters: Option[] = [];
  categories: Option[] = [];
  selectedId: string | null = null;
  draft: ClipDraft | null = null;
  /** D251 (180 A3): the chosen clip's level, for its chip and for context audio; null until read or when it could not be. */
  level: { clipId: string; levelled: boolean; gainDb: number } | null = null;
  notice: { text: string; undo: string | null } | null = null;
  playingId: string | null = null;
  /** The Library tab shows: waveforms are read only then (the Desktop's review 7). */
  visible = false;
  /** The page's question (useConfirm), set by the project's page. */
  ask: ((request: ConfirmRequest) => Promise<boolean>) | null = null;
  showError: (error: unknown) => void = () => {};
  /** A row chosen from outside the list (a filter, a refresh, a decision, a new order) is scrolled into view. */
  reveal = 0;
  /** 227 A: the project's order of the table; no column is «Más recientes primero». */
  order: LibraryOrderDto = Unordered;
  /** A click since a whole read began: that read's order is older than the one shown, so it is not taken. */
  private orderClicks = 0;
  /** The orders go to the project one after another, so quick clicks reach it in their order. */
  private keeping: Promise<void> = Promise.resolve();
  /** Each clip's key for the column that orders, worked out once while the clip, the column and the language stay the same. */
  private orderKeys = new WeakMap<ClipDto, { column: string; language: string; key: OrderKey }>();
  version = 0;
  private choosing = false;
  private refreshing = false;
  private refreshAgain = false;
  /** A whole read was asked while another read ran: the next read is whole. */
  private wholeAgain = false;
  /** D241: the reasons the doubtful clips have, found once per change of the clips. */
  private reasonList: string[] = [];
  private soon: number | null = null;
  /** D231: the «clips.changed» count the shown Library includes, the latest one heard, and whether a refresh was asked for another reason. */
  private revision = 0;
  private awaited = 0;
  private forced = false;
  private noticeTimer: number | null = null;
  private playheadTimer: number | null = null;
  private readonly peaks = new Map<string, number[]>();
  private readonly loading = new Set<string>();
  private readonly listeners = new Set<() => void>();
  private readonly player = new PcmPlayer();
  private alive = true;

  constructor(readonly projectId: string) {
    this.player.onEnded = () => this.setPlaying(null);
    this.player.onFailed = failure => {
      this.setPlaying(null);
      // A failure without a typed code (the browser's audio) says «Clips.PlayFailed», as the Desktop's ErrorText.
      this.draft?.setError(failure instanceof ApiError ? voiceError(failure) : t('Clips.PlayFailed'));
      if (failure instanceof ApiError && failure.code === ErrorCodes.ClipNotFound) this.refreshSoon();
    };
  }

  // ------------------------------------------------------------------ the store

  subscribe = (listener: () => void) => { this.listeners.add(listener); return () => { this.listeners.delete(listener); }; };
  snapshot = () => this.version;
  changed = () => { this.version++; this.listeners.forEach(l => l()); };

  /** The page shows the project (again, under React's strict mode). */
  activate() { this.alive = true; }

  /** The page goes away: playback and timers stop. */
  dispose() {
    this.alive = false;
    this.stop();
    for (const timer of [this.soon, this.noticeTimer]) if (timer !== null) window.clearTimeout(timer);
    if (this.sizing !== null) window.clearTimeout(this.sizing);
    this.sizing = null;
    this.sized = '';
    this.edgeDraft = null;
    this.soon = null;
    this.noticeTimer = null;
  }

  get loaded() { return this.data !== null; }
  get isEmpty() { return this.data !== null && this.data.clips.length === 0; }
  get hasClips() { return this.data !== null && this.data.clips.length > 0; }
  get noMatches() { return this.hasClips && this.rows.length === 0; }
  get total() { return this.data?.total ?? 0; }
  /** Whether a clip has a draft that would be lost (D112 point 11). */
  get hasDraft() { return this.draft?.dirty === true; }

  // ------------------------------------------------------------------ filters (client side)

  setState(state: StateFilter) {
    if (this.state === state) return;
    this.state = state;
    this.filter();
  }

  setCharacter(id: string | null) { if (this.character !== id) { this.character = id; this.filter(); } }
  setCategory(id: string | null) { if (this.category !== id) { this.category = id; this.filter(); } }
  setKind(id: string | null) { if (this.kind !== id) { this.kind = id; this.filter(); } }
  setReason(id: string | null) { if (this.reason !== id) { this.reason = id; this.filter(); } }

  /** M8: a place asked before the clips were read, and the character and the category one asked for, which are choices even while no clip has them. */
  private asked: AssistantPlaceDto | null = null;
  private askedCharacter: string | null = null;
  private askedCategory: string | null = null;

  /** M8: what the assistant was asked to show: the state, character, category and words, or «Cobertura»; the other filters are taken off. A
   * place without filters leaves the Library as it is. */
  async show(place: AssistantPlaceDto) {
    // A project just opened: its clips are read first.
    if (this.data === null) { this.asked = place; return; }
    if (place.coverage) { this.setView('coverage'); return; }
    if (place.state === null && place.voiceId === null && place.categoryId === null && place.search === null) return;
    if (!(await this.askDiscard())) return;
    this.draft?.reset();
    this.view = 'clips';
    this.state = place.state === 'Pending' ? 'pending' : place.state === 'Published' ? 'published' : place.state === 'Rejected' ? 'rejected' : 'all';
    this.character = this.askedCharacter = place.voiceId;
    this.category = this.askedCategory = place.categoryId;
    this.kind = null;
    this.reason = null;
    this.rebuildOptions(this.data);
    this.search = place.search ?? '';
    this.plainSearch = plain(this.search.trim());
    this.filter();
  }

  /** D241: the reasons doubtful clips have, in the order the state column ranks them. */
  get reasons(): string[] { return this.reasonList; }

  /** The search over the text and the translation, ignoring case and accents (71 A). */
  setSearch(value: string) {
    if (this.search === value) return;
    this.search = value;
    this.plainSearch = plain(value.trim());
    this.filter();
  }

  /** «Buscar en todos»: the search finds nothing in this state but does in another (73, case 8). */
  get showSearchAll() {
    return this.noMatches && this.plainSearch.length > 0 && this.state !== 'all'
      && this.all.some(c => c.state !== 'Rejected' && (this.searchable.get(c.id) ?? '').includes(this.plainSearch));
  }

  private matches(clip: ClipDto): boolean {
    const state = this.state === 'all' ? clip.state !== 'Rejected'
      : this.state === 'published' ? clip.state === 'Published'
      : this.state === 'pending' ? clip.state === 'Pending'
      : this.state === 'composed' ? clip.composed && clip.state !== 'Rejected'
      : clip.state === 'Rejected';
    if (!state) return false;
    if (this.character !== null && clip.voiceId !== this.character) return false;
    if (this.category !== null) {
      const ok = this.category === NoCategory ? clip.categoryId === null
        : this.category === RetiredCategory ? retired(clip)
        : clip.categoryId === this.category && clip.categoryName !== null;
      if (!ok) return false;
    }
    if (this.kind !== null && (this.kind === Sounds) !== (clip.kind === 'Sound')) return false;
    if (this.reason !== null && !clip.reasons.includes(this.reason)) return false;
    return this.plainSearch.length === 0 || (this.searchable.get(clip.id) ?? '').includes(this.plainSearch);
  }

  /** D254 (182 B): the project's active categories in their order, each with what a .cvo would hold of it: published clips with a character,
   * the filter's or anyone. */
  categoryGrid: CategoryCount[] = [];
  get categoryGridTotal() { return this.categoryGrid.reduce((sum, c) => sum + c.count, 0); }

  private countCategories() {
    const counts = new Map((this.data?.categoryChoices ?? []).map(c => [c.id, 0]));
    for (const clip of this.all) {
      if (clip.state !== 'Published' || clip.voiceId === null || clip.categoryId === null) continue;
      if (this.character !== null && clip.voiceId !== this.character) continue;
      const count = counts.get(clip.categoryId);
      if (count !== undefined) counts.set(clip.categoryId, count + 1);
    }
    const listed = new Set(this.categories.map(o => o.id));
    this.categoryGrid = (this.data?.categoryChoices ?? []).map(c => ({ id: c.id, name: c.name, count: counts.get(c.id) ?? 0, listed: listed.has(c.id) }));
  }

  /** `read`: the Library was read, not filtered by hand; a clip being decided can be out of the list before its own answer arrives. */
  private filter(read = false) {
    this.countCategories();
    this.rows = this.ordered(this.all.filter(c => this.matches(c)));
    this.sizeRejected();
    // A draft stays in the editor even when a filter, the search or a refresh takes its clip out of the list (D112 point 11, the
    // Desktop's review 2); a save then says what changed.
    // So does a decision that has not been answered yet: its answer chooses the clip below.
    const waits = this.hasDraft || (read && this.draft?.saving === true);
    if ((this.selectedId === null || !this.rows.some(r => r.id === this.selectedId)) && !waits) this.choose(this.rows[0]?.id ?? null);
    this.changed();
  }

  // ------------------------------------------------------------------ the order (227 A)

  /** A click on a header: from A to Z, from Z to A, then «Más recientes primero». The project keeps it; the chosen clip is brought into
   * view in its new place. */
  orderBy(column: string) {
    this.order = next(this.order, column);
    this.orderClicks++;
    this.reveal++;
    this.filter();
    const order = this.order;
    this.keeping = this.keeping.then(() => api.setLibraryOrder(this.projectId, order)).then(() => {}, failure => {
      if (!(failure instanceof ApiError && (failure.code === ErrorCodes.ProjectNotFound || failure.code === ErrorCodes.LibraryRootUnavailable))) this.showError(failure);
    });
  }

  /** The rows in the project's order; without one, as they are (the Engine's «Más recientes primero»). */
  private ordered(rows: ClipDto[]): ClipDto[] {
    const column = this.order.column;
    if (column === null || rows.length < 2) return rows;
    const now = language();
    const keys = rows.map(clip => {
      const kept = this.orderKeys.get(clip);
      if (kept && kept.column === column && kept.language === now) return kept.key;
      const key = keyOf(clip, column);
      this.orderKeys.set(clip, { column, language: now, key });
      return key;
    });
    return sorted(rows, keys, this.order.descending);
  }

  /** The row below the clip `id` as the table shows it, before a decision moves it to its place in the order. */
  private rowBelow(id: string): string | null {
    if (this.order.column === null) return null;
    const index = this.rows.findIndex(r => r.id === id);
    return index >= 0 ? this.rows[index + 1]?.id ?? null : null;
  }

  /** The character and category choices follow the clips; a choice that still exists stays. One pass over the clips (M2). */
  private rebuildOptions(data: ClipLibraryDto) {
    this.characters = data.voices.map(v => ({ id: v.id, name: v.name }));
    const wanted = this.askedCharacter !== null && this.askedCharacter === this.character ? (data.characterChoices ?? []).find(v => v.id === this.askedCharacter) : undefined;
    if (wanted && !this.characters.some(o => o.id === wanted.id)) this.characters.push({ id: wanted.id, name: wanted.name });
    if (this.character !== null && !this.characters.some(o => o.id === this.character)) this.character = null;
    const named = new Set<string>();
    const reasons = new Set<string>();
    let anyRetired = false;
    let anyNone = false;
    for (const clip of data.clips) {
      if (clip.categoryId === null) anyNone = true;
      else if (clip.categoryName === null) anyRetired = true;
      else named.add(clip.categoryId);
      if (clip.state === 'Pending') for (const r of clip.reasons) reasons.add(r);
    }
    this.reasonList = Object.values(ClipReasons).filter(r => reasons.has(r));
    // Categories still in the template by name; every removed one is one choice, «Categoría retirada» (the Desktop's review 2), and
    // «Sin categoría» is for clips without one.
    const categories: Option[] = data.categories
      .filter(c => c.name.length > 0 && (named.has(c.id) || (c.id === this.askedCategory && c.id === this.category)))
      .map(c => ({ id: c.id, name: c.name }));
    if (anyRetired) categories.push({ id: RetiredCategory, name: '' });
    if (anyNone) categories.push({ id: NoCategory, name: '' });
    this.categories = categories;
    if (this.category !== null && !categories.some(o => o.id === this.category)) this.category = null;
  }

  // ------------------------------------------------------------------ reclassification (D22) and extracting again (D109)

  get hasDue() { return this.data !== null && this.data.due > 0 && this.data.reclassifying === null; }
  get isReclassifying() { return this.data?.reclassifying != null; }
  get canReclassify() { return this.hasDue; }
  get canReextract() { return this.hasClips; }

  /** The notice above the table: pending clips classified with another model or an older text of their category (73, cases 5 and 6). */
  get dueText(): string {
    const data = this.data;
    if (!data || data.due <= 0) return '';
    const count = number(data.due);
    if (data.dueModels && data.dueModels.length > 0) return tf('Clips.Due.Model', { count, models: data.dueModels.join(', '), active: data.activeModel ?? '' });
    return tf('Clips.Due.Category', { count, categories: (data.dueCategories ?? []).map(c => tf('Voices.Quote', { text: c })).join(', ') });
  }

  get reclassifyingText(): string {
    const r = this.data?.reclassifying;
    return r ? tf('Clips.Due.Running', { done: number(r.done), total: number(r.total) }) : '';
  }

  async reclassify() {
    const data = this.data;
    if (!data || data.due <= 0 || !this.ask) return;
    const consequence = data.dueModels && data.dueModels.length > 0
      ? tf('Clips.Reclassify.Model', { models: data.dueModels.join(', '), active: data.activeModel ?? '' })
      : tf('Clips.Reclassify.Category', { active: data.activeModel ?? '' });
    await this.ask({
      caption: t('Clips.Reclassify.Caption'), question: tf('Clips.Reclassify.Question', { count: number(data.due) }), consequence,
      action: t('Clips.Reclassify.Action'), danger: false, run: async () => { this.apply(await api.reclassify(this.projectId)); },
    });
  }

  // ------------------------------------------------------------------ selection and editor

  get selected(): ClipDto | null { return this.selectedId === null ? null : this.all.find(c => c.id === this.selectedId) ?? null; }

  /** The user chooses a clip in the list: leaving a draft asks first (D112 point 11). */
  select(id: string) { void this.chooseAsking(id); }

  private async chooseAsking(id: string): Promise<boolean> {
    if (id === this.selectedId) return true;
    if (!this.choosing && this.draft?.dirty) {
      const draft = this.draft;
      if (!(await this.askDiscard())) return false;
      if (this.draft !== draft) return false;
      draft.reset();
      if (!this.rows.some(r => r.id === id)) return false;
    }
    this.choose(id);
    return true;
  }

  /** Asks whether to drop the draft; true when there is none or the user drops it. */
  async askDiscard(): Promise<boolean> {
    if (!this.draft?.dirty) return true;
    if (!this.ask) return false;
    return this.ask({
      caption: t('Clips.Discard.Caption'), question: t('Clips.Discard.Question'), consequence: t('Clips.Discard.Consequence'),
      action: t('Clips.Discard.Action'), danger: true, keep: t('Clips.Discard.Keep'), run: async () => {},
    });
  }

  private choose(id: string | null) {
    if (id === this.selectedId) return;
    this.selectedId = id;
    this.reveal++;
    if (this.playingId !== null && this.playingId !== id) this.stop();
    const clip = id === null ? null : this.all.find(c => c.id === id) ?? null;
    this.draft = clip ? new ClipDraft(clip, this.draftHost) : null;
    if (this.draft && this.visible) {
      void this.loadPeaks(this.draft);
      void this.loadLevel(this.draft.id);
      this.prefetch();
      // A cleaned clip: its cleaning is made ready, so its save does not wait for it to start; ready or not, the save says what fails.
      if (clip && clip.cleaned && !clip.composed && clip.state !== 'Rejected') void api.readyCleaning(this.projectId).catch(() => {});
    }
    this.changed();
  }

  /** D251: the gain the chosen clip plays and exports with; a failure only leaves the chip out. */
  private async loadLevel(clipId: string) {
    try {
      const level = await api.clipLevel(this.projectId, clipId);
      if (this.draft?.id === clipId) { this.level = { clipId, levelled: level.levelled, gainDb: level.gainDb }; this.changed(); }
    } catch {
      if (this.draft?.id === clipId && this.level?.clipId === clipId) { this.level = null; this.changed(); }
    }
  }

  /** The setting may have changed: the chosen clip's level is read again. */
  levelChanged() { if (this.draft && this.visible) void this.loadLevel(this.draft.id); }

  /** The chosen clip's level when it is levelled, for the editor's chip. */
  levelOf(clipId: string): number | null {
    return this.level && this.level.clipId === clipId && this.level.levelled ? this.level.gainDb : null;
  }

  private readonly draftHost = {
    library: () => this.data,
    nextToJoin: (clip: ClipDto, draftStart: number) => this.nextToJoin(clip, draftStart),
    viewChanged: (draft: ClipDraft) => { if (draft === this.draft && this.visible) void this.loadPeaks(draft); },
    playing: () => this.editorPlaying,
    stop: () => this.stop(),
    changed: () => this.changed(),
  };

  /** The next clip of the same file that «Unir con el siguiente» could join, and why not (D112 point 5). */
  nextToJoin(clip: ClipDto, draftStart: number): JoinCheck {
    const next = this.all.filter(c => c.itemId === clip.itemId && c.id !== clip.id && c.state !== 'Rejected' && c.startMs > clip.startMs)
      .sort((a, b) => a.startMs - b.startMs)[0] ?? null;
    if (!next) return { next: null, problem: 'none' };
    if (next.startMs - clip.endMs > JoinGapMs) return { next, problem: 'gap' };
    if (next.kind !== clip.kind) return { next, problem: 'kind' };
    if (next.voiceId !== clip.voiceId) return { next, problem: 'voice' };
    const max = this.data?.maxClipMs ?? 0;
    if (max > 0 && next.endMs - draftStart > max) return { next, problem: 'long' };
    return { next, problem: null };
  }

  /** The tab shows or hides: waveforms are read only while it shows; leaving it stops a clip that plays, and a draft stays. */
  setVisible(visible: boolean) {
    if (this.visible === visible) return;
    this.visible = visible;
    if (!visible) this.stop();
    else if (this.draft && this.draft.peaks === null) { void this.loadPeaks(this.draft); this.prefetch(); }
    // «Igualar el volumen de los clips» is changed in other tabs (D251).
    if (visible && this.draft) void this.loadLevel(this.draft.id);
  }

  private async loadPeaks(draft: ClipDraft) {
    const key = draft.peaksKey;
    const known = this.peaks.get(key);
    if (known) { draft.setPeaks(known); return; }
    if (this.loading.has(key)) return;
    this.loading.add(key);
    try {
      let peaks: number[];
      if (draft.usesMaster) {
        const duration = Math.min(Math.max(draft.viewDuration, 1), 30_000);
        peaks = peaksOf(await api.clipAudio(this.projectId, draft.id, 0, duration), 160);
      } else {
        // The copy in pieces of at most 30 s; a shorter answer means the file ends there.
        const start = draft.viewStart;
        const end = draft.viewEnd;
        const pieces: Uint8Array[] = [];
        for (let at = start; at < end; at += 30_000) {
          const length = Math.min(30_000, end - at);
          const piece = await api.sourceAudio(this.projectId, draft.itemId, at, length);
          pieces.push(new Uint8Array(piece));
          if (piece.byteLength < length * 96 - 96) {
            if (draft === this.draft) draft.fileEnds(at + Math.floor(piece.byteLength / 96));
            break;
          }
        }
        const size = pieces.reduce((n, p) => n + p.byteLength, 0);
        const all = new Uint8Array(size);
        let offset = 0;
        for (const p of pieces) { all.set(p, offset); offset += p.byteLength; }
        peaks = peaksOf(all.buffer, Math.min(Math.max(Math.floor((end - start) / 25), 160), 4000));
      }
      if (this.peaks.size > 500) this.peaks.clear();
      this.peaks.set(key, peaks);
      if (draft === this.draft && draft.peaksKey === key) draft.setPeaks(peaks);
    } catch (failure) {
      // No waveform: the frame stays empty and the typed error says why (S0: the error at the action).
      if (draft === this.draft) draft.setError(voiceError(failure));
      if (failure instanceof ApiError && failure.code === ErrorCodes.ClipNotFound) this.refreshSoon();
    } finally {
      this.loading.delete(key);
    }
  }

  /** The next two clips' waveforms are read ahead, so moving on is immediate (I found the prototype slow from one clip to the
   * next). */
  private prefetch() {
    const index = this.rows.findIndex(r => r.id === this.selectedId);
    if (index < 0) return;
    for (const row of this.rows.slice(index + 1, index + 3)) {
      const key = soundKey(row);
      if (this.peaks.has(key) || this.loading.has(key)) continue;
      this.loading.add(key);
      const duration = Math.min(Math.max(row.durationMs, 1), 30_000);
      api.clipAudio(this.projectId, row.id, 0, duration)
        .then(pcm => {
          const peaks = peaksOf(pcm, 160);
          if (this.peaks.size <= 500) this.peaks.set(key, peaks);
          // The clip was chosen while it was read ahead: its editor gets the waveform now (review of L3.5).
          const draft = this.draft;
          if (draft && draft.peaksKey === key && draft.peaks === null) draft.setPeaks(peaks);
        }, () => {})
        .finally(() => this.loading.delete(key));
    }
  }

  // ------------------------------------------------------------------ playback

  /** Play or stop a clip's master (one at a time); playing a clip also chooses it, and when a draft is kept instead (its question
   * answered «Seguir editando») the clip plays without being chosen. */
  async toggle(id: string) {
    if (this.playingId === id) { this.stop(); return; }
    await this.chooseAsking(id);
    const clip = this.all.find(c => c.id === id);
    if (!clip) return;
    this.stop();
    const draft = this.draft;
    if (draft && draft.id === id) draft.setError(null);
    this.setPlaying(id);
    this.player.play((start, length, signal) => api.clipAudio(this.projectId, id, start, length, signal), 0, clip.durationMs);
  }

  /** «Escuchar» in the editor, from the playhead: the master as it is, or the audio copy for a draft or with context (D112 point 2); a
   * cleaned clip's copy cleaned as its save cleans it (and without the room's echo when it loses it), asked once for the whole stretch, so no seam between two cleanings is heard. */
  playEditor() {
    const draft = this.draft;
    if (!draft) return;
    if (this.playingId === draft.id || this.playingId === draft.editorKey) { this.stop(); return; }
    draft.setError(null);
    const range = draft.playRange();
    this.stop();
    if (range.master) {
      const id = draft.id;
      this.setPlaying(id);
      this.player.play((start, length, signal) => api.clipAudio(this.projectId, id, start, length, signal), range.from, draft.clip.durationMs);
      return;
    }
    const item = draft.itemId;
    const { from, to } = range;
    // D251: with the clip's own gain, so it sounds as loud with its context as alone.
    const gain = this.levelOf(draft.id) ?? 0;
    this.setPlaying(draft.editorKey);
    const clean = draft.hearsCleaned;
    if (clean || draft.hearsNoEcho) {
      let whole: Promise<ArrayBuffer> | null = null;
      this.player.play(async (start, length, signal) => {
        whole ??= api.cleanAudio(this.projectId, item, from, to - from, clean, signal);
        const offset = Math.round((start - from) * 48) * 2;
        return levelled((await whole).slice(offset, offset + Math.round(length * 48) * 2), gain);
      }, from, to);
      return;
    }
    this.player.play(async (start, length, signal) => levelled(await api.sourceAudio(this.projectId, item, start, length, signal), gain), from, to);
  }

  isPlaying(id: string) { return this.playingId === id; }
  get editorPlaying() { return this.draft !== null && (this.playingId === this.draft.id || this.playingId === this.draft.editorKey); }

  stop() {
    this.player.stop();
    this.setPlaying(null);
  }

  private setPlaying(id: string | null) {
    if (this.playingId === id) return;
    const was = this.playingId;
    this.playingId = id;
    if (id === null && was !== null) this.draft?.played();
    if (id === null) {
      if (this.playheadTimer !== null) window.clearInterval(this.playheadTimer);
      this.playheadTimer = null;
    } else if (this.playheadTimer === null) {
      this.playheadTimer = window.setInterval(() => {
        const draft = this.draft;
        if (draft && this.editorPlaying) draft.playhead(this.player.positionMs, this.playingId === draft.editorKey);
      }, 40);
    }
    this.changed();
  }

  // ------------------------------------------------------------------ decisions (D112)

  /** «Aprobar y siguiente», «Guardar cambios» or «Recuperar»: one call; a pending clip moves on to the next one of the list (D112 point
   * 7). A failure stays at the action with the draft (point 11). */
  async save() {
    const draft = this.draft;
    if (!draft || draft.saving) return;
    this.stop();
    const index = this.rows.findIndex(r => r.id === this.selectedId);
    const below = this.rowBelow(draft.id);
    const advance = draft.isPending;
    const recover = draft.isRejected;
    const fragments = draft.fragments.length;
    const joined = draft.joined !== null;
    // Another tab changed this clip after the draft started (D164 point 5): said first, as the Desktop's clip.changed; «Reintentar» then
    // saves the draft over it, «Descartar los cambios» shows the clip as it is now.
    if (!recover && draft.changedElsewhere) {
      draft.setFailure(errorTitle(ErrorCodes.ClipChanged) + '. ' + errorHelp(ErrorCodes.ClipChanged), async () => { draft.rebase(); await this.save(); });
      return;
    }
    draft.setFailure(null);
    draft.setSaving(true);
    try {
      const change = recover ? await api.recoverClip(this.projectId, draft.id) : await api.saveClip(this.projectId, draft.id, draft.request());
      draft.setSaving(false);
      this.applyChange(change, advance ? index : -1, draft, below);
      this.setNotice(recover ? t('Clips.Notice.Recovered') : fragments > 1 ? t('Clips.Notice.Split') : joined ? t('Clips.Notice.Joined')
        : advance ? t('Clips.Notice.Approved') : t('Clips.Notice.Saved'), draft.clip.composed ? null : change.produced[0] ?? null);
    } catch (failure) {
      draft.setFailure(voiceError(failure));
      if (failure instanceof ApiError && (failure.code === ErrorCodes.ClipNotFound || failure.code === ErrorCodes.ClipChanged)) this.refreshSoon();
    } finally {
      draft.setSaving(false);
    }
  }

  /** «Rechazar» (D108): the clip moves to «Rechazados» and the next one is chosen. */
  async reject() {
    const draft = this.draft;
    if (!draft || draft.saving) return;
    this.stop();
    const index = this.rows.findIndex(r => r.id === this.selectedId);
    const below = this.rowBelow(draft.id);
    draft.setFailure(null);
    draft.setSaving(true);
    try {
      const change = await api.rejectClip(this.projectId, draft.id);
      draft.setSaving(false);
      this.applyChange(change, index, draft, below);
      // A composed clip has no undo (D212): it is recovered from «Rechazados».
      this.setNotice(t('Clips.Notice.Rejected'), draft.clip.composed ? null : draft.id);
    } catch (failure) {
      draft.setFailure(voiceError(failure), () => this.reject(), t('Clips.Edit.RetryReject'));
      if (failure instanceof ApiError && (failure.code === ErrorCodes.ClipNotFound || failure.code === ErrorCodes.ClipChanged)) this.refreshSoon();
    } finally {
      draft.setSaving(false);
    }
  }

  // ------------------------------------------------------------------ deleting rejected clips (M9.5, 252 C, 253 A)

  /** What the audio of the rejected clips shown takes, for the bar over them; null until it is read. */
  rejectedBytes: number | null = null;
  private sized = '';
  private sizing: number | null = null;

  /** «Rechazados» shows: the bar says what the ones listed take, read again when they are others. */
  private sizeRejected() {
    const ids = this.state === 'rejected' ? this.rows.map(r => r.id) : [];
    const key = [...ids].sort().join(' ');
    if (key === this.sized) return;
    this.sized = key;
    this.rejectedBytes = null;
    if (this.sizing !== null) window.clearTimeout(this.sizing);
    this.sizing = ids.length === 0 ? null : window.setTimeout(() => {
      this.sizing = null;
      api.checkDeleteClips(this.projectId, ids).then(check => {
        if (this.sized !== key) return;
        this.rejectedBytes = check.sizeBytes;
        this.changed();
      }, () => { if (this.sized === key) this.sized = ''; });
    }, 150);
  }

  private deleting = false;

  /** «Borrar» of the open rejected clip, or of every one listed: it asks first, with where their audio goes, and nothing brings them back. */
  async deleteRejected(ids: string[]) {
    if (ids.length === 0 || !this.ask || this.deleting || this.draft?.saving) return;
    let check;
    // A second press while it looks at what would go does not ask twice.
    this.deleting = true;
    try { check = await api.checkDeleteClips(this.projectId, ids); } catch (failure) {
      this.showError(failure);
      this.refreshSoon();
      return;
    } finally { this.deleting = false; }
    const size = bytes(check.sizeBytes);
    const consequence = [
      tf(forPlatform(check.fitsRecycleBin ? 'Clips.Delete.Recycled' : 'Clips.Delete.Forever'), { size }), plural('Clips.Delete.NoUndo', check.clips),
    ].join(' ') + (check.exported > 0 ? '\n\n' + plural('Assistant.Do.ClipsDelete.Exported', check.exported) : '');
    await this.ask({
      caption: t('Clips.Edit.Delete'), question: plural('Clips.Delete.Question', check.clips), consequence, action: plural('Assistant.Button.DeleteClips.Marked', check.clips), danger: true,
      run: async () => {
        this.stop();
        const index = this.rows.findIndex(r => r.id === this.selectedId);
        try {
          // The editor of another clip with a draft stays as it is.
          const from = this.draft?.dirty && !ids.includes(this.draft.id) ? null : this.draft;
          this.applyChange(await api.deleteClips(this.projectId, ids), index, from);
          this.setNotice(plural('Clips.Notice.Deleted', ids.length), null);
        } catch (failure) {
          this.refreshSoon();
          throw failure;
        }
      },
    });
  }

  /** «Saltar»: the next clip of the list, without changes (a draft asks first). */
  skip() {
    const index = this.rows.findIndex(r => r.id === this.selectedId);
    if (index >= 0 && index + 1 < this.rows.length) this.select(this.rows[index + 1]!.id);
  }

  /** The editor's «Deshacer»: a draft is dropped; otherwise the last saved change of the clip is undone. */
  undoEditor() {
    const draft = this.draft;
    if (!draft) return;
    if (draft.dirty) this.discard();
    else if (draft.clip.undoSteps > 0) void this.undo(draft.id);
  }

  /** «Descartar los cambios», or «Deshacer» of a draft: back to the clip as stored; a clip no longer listed gives way to the list's first
   * clip (the Desktop's DraftChanged). */
  discard() {
    const draft = this.draft;
    if (!draft) return;
    draft.reset();
    if (!this.choosing && !this.rows.some(r => r.id === this.selectedId)) this.choose(this.rows[0]?.id ?? null);
  }

  /** Up and Down in the list choose the clip before or after the chosen one (the Desktop's ListBox). */
  step(delta: number) {
    const index = this.rows.findIndex(r => r.id === this.selectedId);
    const next = this.rows[index < 0 ? 0 : Math.min(Math.max(index + delta, 0), this.rows.length - 1)];
    if (next) this.select(next.id);
  }

  /** «Deshacer» of the last saved change of a clip (D112 point 10); the note's «Deshacer» while another clip has a draft asks first. */
  async undo(clipId: string) {
    if (!(await this.askDiscard())) return;
    this.stop();
    const from = this.draft;
    try {
      const change = await api.undoClip(this.projectId, clipId);
      this.applyChange(change, -1, from);
      this.setNotice(t('Clips.Notice.Undone'), null);
    } catch (failure) {
      if (this.draft) this.draft.setFailure(voiceError(failure), () => this.undo(clipId), t('Clips.Edit.RetryUndo'));
      else this.showError(failure);
    }
  }

  /** Shows what a decision left at once, without waiting for «clips.changed»: after a pending clip the next one of the list (the clip at
   * the same place, now that it left the filter), otherwise the first clip produced. 227 A: in an order the decision can change, the next
   * is `below`, the clip that was below the decided one, wherever it goes; taken before asking, since the Library can be read again, with
   * the decided clip already in its new place, before the answer arrives. */
  private applyChange(change: ClipChangeDto, advanceFrom: number, from: ClipDraft | null, below: string | null = null) {
    // The user moved to another clip while it was stored: that editor and its draft stay (the Desktop's review 2).
    const stayed = this.draft === from;
    this.choosing = true;
    try {
      if (stayed && this.draft) this.draft.reset(false);
      this.applyDecision(change);
      if (!stayed) return;
      let target: string | null = null;
      if (advanceFrom >= 0) {
        const produced = new Set(change.produced);
        const still = this.rows.filter(r => produced.has(r.id));
        if (below !== null && !produced.has(below) && this.rows.some(r => r.id === below)) target = below;
        else if (still.length > 0) {
          const last = this.rows.indexOf(still[still.length - 1]!);
          target = (this.rows[last + 1] ?? still[still.length - 1]!).id;
        } else target = this.rows[Math.min(advanceFrom, this.rows.length - 1)]?.id ?? null;
      } else {
        target = change.produced.map(id => this.rows.find(r => r.id === id)).find(r => r !== undefined)?.id ?? null;
      }
      if (target !== null) {
        // Choosing the same clip again opens a fresh editor on its stored state.
        if (target === this.selectedId) this.selectedId = null;
        this.choose(target);
      }
    } finally {
      this.choosing = false;
    }
  }

  private setNotice(text: string | null, undo: string | null) {
    this.notice = text === null ? null : { text, undo };
    if (this.noticeTimer !== null) window.clearTimeout(this.noticeTimer);
    this.noticeTimer = text === null ? null : window.setTimeout(() => { this.noticeTimer = null; this.setNotice(null, null); }, NoticeMs);
    this.changed();
  }

  // ------------------------------------------------------------------ N2: composed clips (156 A, 159 B)

  /** How far what plays now has played, in its own milliseconds (a piece's montage and a composed master start at 0): «Bordes» and the
   * composed clip's waveform move their playheads by it. */
  get playedMs() { return this.player.positionMs; }

  /** ▶ of one piece of a composed clip: that piece alone, as the Host cuts it from its file, with its edges as they are now (D219). */
  playPiece(clip: ClipDto, index: number) {
    const key = `piece:${clip.id}:${index}`;
    if (this.playingId === key) { this.stop(); return; }
    const piece = clip.pieces?.[index];
    if (!piece || clip.voiceId === null) return;
    const edges = this.pieceEdges(clip, index);
    this.stop();
    this.draft?.setError(null);
    this.setPlaying(key);
    this.player.play(montageSource(this.projectId, {
      voiceId: clip.voiceId, pieces: [{ itemId: piece.itemId, startMs: edges.startMs, endMs: edges.endMs, key: piece.key }], origin: clip.origin ?? 'Pass', model: null,
    }), 0, MontageMaxMs);
  }

  /** The pieces as stored, each with its own edges (moved by hand or not). */
  private storedRefs(pieces: ComposedPieceDto[]) { return pieces.map(p => ({ itemId: p.itemId, startMs: p.startMs, endMs: p.endMs, key: p.key })); }

  /** «‹ toma k de n ›»: the composed clip montaged again with that take (its edges as the take has them); it may come back with a new id,
   * which stays chosen. */
  async setTake(index: number, take: number) {
    const clip = this.draft?.clip;
    const pieces = clip?.pieces;
    if (!clip || !pieces || take < 0 || take >= (pieces[index]?.takes.length ?? 0)) return;
    // Another take drops edges still on their way: they were for the take shown.
    this.edgeDraft = null;
    const refs = this.storedRefs(pieces).map((r, i) => (i === index ? refOf(takeOf(pieces[i]!, take), pieces[i]!.key) : r));
    await this.sendPieces(refs, () => this.setTake(index, take));
  }

  // D219, 162 C: edges by hand. The edges a drag left show at once and the clip is montaged again with them.
  private edgeDraft: { clipId: string; edges: Map<number, Edges> } | null = null;

  // Which pieces show «Bordes», and with «Con contexto» or not, kept here so they stay open when the clip comes back under a new id.
  private edgePanels: { clipId: string; open: Map<number, boolean> } | null = null;

  edgePanel(clip: ClipDto, index: number): EdgePanelState {
    const context = this.edgePanels?.clipId === clip.id ? this.edgePanels.open.get(index) : undefined;
    return { open: context !== undefined, context: context ?? false };
  }

  setEdgePanel(clip: ClipDto, index: number, state: EdgePanelState) {
    const open = new Map(this.edgePanels?.clipId === clip.id ? this.edgePanels.open : []);
    if (state.open) open.set(index, state.context);
    else open.delete(index);
    this.edgePanels = { clipId: clip.id, open };
    this.changed();
  }

  /** A piece's edges now: the ones on their way to a montage, or the stored ones. */
  pieceEdges(clip: ClipDto, index: number): Edges {
    const gathered = this.edgeDraft?.clipId === clip.id ? this.edgeDraft.edges.get(index) : undefined;
    const piece = clip.pieces?.[index];
    return gathered ?? { startMs: piece?.startMs ?? 0, endMs: piece?.endMs ?? 0 };
  }

  /** «Bordes» (162 C): when a drag of a piece's edge ends, the clip is montaged again with the edges it left, within 500 ms of the take's own. */
  setPieceEdges(index: number, next: Edges) {
    const draft = this.draft;
    const clip = draft?.clip;
    const piece = clip?.pieces?.[index];
    if (!draft || !clip || !piece || draft.saving || !draft.isPending) return;
    if (!withinReach(takeOf(piece, piece.take), next)) return;
    const now = this.pieceEdges(clip, index);
    if (now.startMs === next.startMs && now.endMs === next.endMs) return;
    this.edgeDraft = { clipId: clip.id, edges: new Map([[index, next]]) };
    this.changed();
    void this.flushEdges();
  }

  private async flushEdges() {
    const gathered = this.edgeDraft;
    this.edgeDraft = null;
    const clip = gathered ? this.all.find(c => c.id === gathered.clipId) : undefined;
    if (!gathered || !clip?.pieces || this.draft?.clip.id !== clip.id) { this.changed(); return; }
    const refs = this.storedRefs(clip.pieces).map((r, i) => { const e = gathered.edges.get(i); return e ? { ...r, startMs: e.startMs, endMs: e.endMs } : r; });
    // The edges show until the montage comes back.
    this.edgeDraft = gathered;
    try {
      await this.sendPieces(refs, async () => { await this.sendPieces(refs, null); });
    } finally {
      if (this.edgeDraft === gathered) { this.edgeDraft = null; this.changed(); }
    }
  }

  /** The composed clip montaged again with these pieces; a new id that comes back stays chosen. */
  private async sendPieces(refs: ComposedPieceRef[], retry: (() => Promise<void>) | null) {
    const draft = this.draft;
    const clip = draft?.clip;
    if (!draft || !clip || draft.saving) return;
    this.stop();
    draft.setFailure(null);
    draft.setSaving(true);
    try {
      const change = await api.setComposedPieces(this.projectId, clip.id, refs);
      const id = change.produced[0] ?? clip.id;
      // The pieces' «Bordes» stay as they were open on the clip montaged again (162 C).
      if (this.edgePanels?.clipId === clip.id) this.edgePanels = { clipId: id, open: this.edgePanels.open };
      for (const key of [...this.peaks.keys()]) if (key.startsWith(`${clip.id}:`) || key.startsWith(`${id}:`)) this.peaks.delete(key);
      this.choosing = true;
      try {
        if (this.draft === draft) draft.reset(false);
        this.applyDecision(change);
        if (this.draft === draft || this.selectedId === clip.id || this.selectedId === id) {
          this.selectedId = null;
          this.choose(this.all.some(c => c.id === id) ? id : this.rows[0]?.id ?? null);
        }
      } finally {
        this.choosing = false;
      }
    } catch (failure) {
      draft.setFailure(voiceError(failure), retry);
      if (failure instanceof ApiError && failure.code === ErrorCodes.ClipNotFound) this.refreshSoon();
    } finally {
      draft.setSaving(false);
    }
  }

  // ------------------------------------------------------------------ N2: «Cobertura» (156 B)

  view: 'clips' | 'coverage' = 'clips';
  cell: CoverageCell | null = null;
  coverageClip: string | null = null;
  coverageBusy = false;
  coverageError: string | null = null;

  setView(view: 'clips' | 'coverage') {
    if (this.view === view) return;
    this.view = view;
    this.stop();
    this.changed();
  }

  /** The active categories, as the table's columns. */
  get coverageColumns() { return this.data?.categoryChoices ?? []; }

  /** One row per character with clips, real or composed; each cell its published clips (real or composed), its doubtful real clips (D240)
   * and its doubtful composed lines. */
  get coverage(): CoverageRow[] {
    const data = this.data;
    if (!data) return [];
    const columns = this.coverageColumns;
    const rows: CoverageRow[] = [];
    for (const voice of data.characterChoices ?? data.voices) {
      const mine = this.all.filter(c => c.voiceId === voice.id && c.state !== 'Rejected');
      if (mine.length === 0) continue;
      rows.push({
        voiceId: voice.id, name: voice.name,
        cells: columns.map(k => ({
          categoryId: k.id,
          real: mine.filter(c => c.state === 'Published' && c.categoryId === k.id).length,
          doubtful: mine.filter(c => !c.composed && c.state === 'Pending' && c.categoryId === k.id).length,
          composed: mine.filter(c => c.composed && c.state === 'Pending' && c.categoryId === k.id).length,
        })),
      });
    }
    return rows;
  }

  /** A cell's clips, as its counts: every clip of it but the rejected ones. */
  get cellClips(): ClipDto[] {
    const cell = this.cell;
    if (!cell) return [];
    return this.all.filter(c => c.voiceId === cell.voiceId && c.categoryId === cell.categoryId
      && c.state !== 'Rejected');
  }

  chooseCell(cell: CoverageCell) {
    this.cell = cell;
    this.coverageError = null;
    const clips = this.cellClips;
    this.coverageClip = (clips.find(c => c.composed && c.state === 'Pending') ?? clips[0])?.id ?? null;
    this.stop();
    this.changed();
  }

  chooseCoverageClip(id: string) {
    if (this.coverageClip === id) return;
    this.coverageClip = id;
    this.coverageError = null;
    this.changed();
  }

  get coverageSelected(): ClipDto | null { return this.cellClips.find(c => c.id === this.coverageClip) ?? null; }

  /** A clip's waveform from its master, read once and kept (the coverage panel's composed line). */
  peaksFor(id: string): number[] | null {
    const clip = this.all.find(c => c.id === id);
    if (!clip) return null;
    const key = soundKey(clip);
    const known = this.peaks.get(key);
    if (known) return known;
    if (this.loading.has(key)) return null;
    this.loading.add(key);
    api.clipAudio(this.projectId, id, 0, Math.min(Math.max(clip.durationMs, 1), 30_000))
      .then(pcm => { if (this.peaks.size <= 500) this.peaks.set(key, peaksOf(pcm, 160)); this.changed(); }, () => {})
      .finally(() => this.loading.delete(key));
    return null;
  }

  /** ▶ of a clip in the coverage panel: its master, without choosing it in the clips view. */
  playCoverage(id: string) {
    if (this.playingId === id) { this.stop(); return; }
    const clip = this.all.find(c => c.id === id);
    if (!clip) return;
    this.stop();
    this.setPlaying(id);
    this.player.play((start, length, signal) => api.clipAudio(this.projectId, id, start, length, signal), 0, clip.durationMs);
  }

  /** «Aprobar» or «Rechazar» of the chosen composed line in the coverage panel; the next pending one of the cell is chosen. */
  async decideCoverage(approve: boolean) {
    const clip = this.coverageSelected;
    if (!clip || this.coverageBusy || clip.state !== 'Pending') return;
    this.stop();
    this.coverageBusy = true;
    this.coverageError = null;
    this.changed();
    try {
      const change = approve
        ? await api.saveClip(this.projectId, clip.id, { startMs: 0, endMs: clip.endMs, cuts: null, fragments: [{ voiceId: clip.voiceId, categoryId: clip.categoryId }], joinNext: null })
        : await api.rejectClip(this.projectId, clip.id);
      this.applyDecision(change);
      const clips = this.cellClips;
      this.coverageClip = (clips.find(c => c.composed && c.state === 'Pending') ?? clips.find(c => c.id === clip.id) ?? clips[0])?.id ?? null;
      this.setNotice(approve ? t('Clips.Notice.Approved') : t('Clips.Notice.Rejected'), null);
    } catch (failure) {
      this.coverageError = voiceError(failure);
      if (failure instanceof ApiError && (failure.code === ErrorCodes.ClipNotFound || failure.code === ErrorCodes.ClipChanged)) this.refreshSoon();
    } finally {
      this.coverageBusy = false;
      this.changed();
    }
  }

  // ------------------------------------------------------------------ refresh

  refreshSoon() {
    this.forced = true;
    this.schedule();
  }

  /** D231: «clips.changed» reads the Library again only when what it says is not shown yet (a decision's answer already holds its own). */
  clipsChanged(revision: number) {
    if (Number.isNaN(revision)) { this.refreshSoon(); return; }
    if (revision > this.awaited) this.awaited = revision;
    if (this.awaited > this.revision) this.schedule();
  }

  private schedule() {
    if (this.soon !== null) return;
    this.soon = window.setTimeout(() => {
      this.soon = null;
      const forced = this.forced;
      this.forced = false;
      // M2: only «clips.changed» reads what changed since the shown revision; anything else reads the whole Library.
      if (forced) void this.read(true);
      else if (this.awaited > this.revision) void this.read(false);
    }, RefreshEveryMs);
  }

  /** D231: a decision's answer as the whole Library: a partial one (the decision kept the same clips) puts its clips in place of the shown
   * ones. Its revision counts only when no other change came between, so another change is still read. */
  private applyDecision(change: ClipChangeDto) {
    if (!change.partial || this.data === null) { this.apply(change.library); return; }
    const fresh = new Map(change.library.clips.map(c => [c.id, c]));
    const clips = this.all.map(c => fresh.get(c.id) ?? c);
    const revision = change.library.revision === this.revision + 1 ? change.library.revision : this.revision;
    this.apply({ ...change.library, clips, revision }, change.library.clips, []);
  }

  /** M2: what changed since the shown revision, merged in one pass. The answer holds the changed clips as they are now: every clip of
   * `changedItems`' files (a shown real clip of them that is missing is gone), the clips named in `changedClips` that still exist, and with
   * `changedComposed` every composed clip. A shown clip keeps its place when it comes again; new real clips go first (the newest, in the
   * answer's order) and new composed ones last, as a whole read orders them. An answer no newer than what shows is dropped: a decision's
   * answer already moved the shown revision past it. */
  private applySince(answer: ClipLibraryDto) {
    if (answer.revision <= this.revision) return;
    const fresh = new Map(answer.clips.map(c => [c.id, c]));
    const items = new Set(answer.changedItems ?? []);
    const named = new Set(answer.changedClips ?? []);
    const placed = new Set<string>();
    const gone: string[] = [];
    const kept: ClipDto[] = [];
    for (const clip of this.all) {
      const now = fresh.get(clip.id);
      if (now) { kept.push(now); placed.add(clip.id); continue; }
      if (named.has(clip.id) || (clip.composed ? answer.changedComposed : items.has(clip.itemId))) gone.push(clip.id);
      else kept.push(clip);
    }
    const newReal: ClipDto[] = [];
    const newComposed: ClipDto[] = [];
    for (const clip of answer.clips) if (!placed.has(clip.id)) (clip.composed ? newComposed : newReal).push(clip);
    const clips = newReal.length === 0 && newComposed.length === 0 ? kept : [...newReal, ...kept, ...newComposed];
    this.apply({ ...answer, clips, partial: false, changedItems: null, changedClips: null, changedComposed: false }, answer.clips, gone);
  }

  /** The whole Library, read again (the tab shown, a reconnection, a change that is not a «clips.changed»). */
  async refresh() { await this.read(true); }

  /** One read at a time; calls during a read are folded into one more, whole when any of them asked for the whole Library. A read «since»
   * needs a Library already shown. */
  private async read(whole: boolean) {
    if (this.refreshing) {
      this.refreshAgain = true;
      if (whole) this.wholeAgain = true;
      return;
    }
    this.refreshing = true;
    try {
      let wholeRead = whole;
      for (;;) {
        this.refreshAgain = false;
        this.wholeAgain = false;
        const since = !wholeRead && this.data !== null ? this.revision : null;
        // A «clips.changed» already shown (a decision's own answer) needs no read.
        if (since === null || this.awaited > since) {
          const clicks = this.orderClicks;
          const read = since === null ? await api.clips(this.projectId) : await api.clipsSince(this.projectId, since);
          if (!this.alive) return;
          // 227 A: the project's order comes with a whole read (the tab shown, the project opened, a reconnection).
          if (since === null && clicks === this.orderClicks) this.order = known(read.order);
          if (read.partial) this.applySince(read); else this.apply(read);
        }
        if (!this.refreshAgain) break;
        wholeRead = this.wholeAgain;
      }
    } catch (failure) {
      if (!(failure instanceof ApiError && (failure.code === ErrorCodes.ProjectNotFound || failure.code === ErrorCodes.LibraryRootUnavailable))) this.showError(failure);
    } finally {
      this.refreshing = false;
    }
  }

  /** Shows the Host's clips: the selection, the filters that still exist and a draft stay. With `fresh` only those clips changed (and
   * `gone` left), so the search text of every other clip is kept (M2). */
  apply(data: ClipLibraryDto, fresh: ClipDto[] | null = null, gone: string[] = []) {
    this.data = data;
    this.revision = data.revision;
    this.all = data.clips;
    if (fresh === null) this.searchable = new Map(data.clips.map(c => [c.id, plain(`${c.text} ${c.translation ?? ''}`)]));
    else {
      for (const id of gone) this.searchable.delete(id);
      for (const c of fresh) this.searchable.set(c.id, plain(`${c.text} ${c.translation ?? ''}`));
    }
    if (this.playingId !== null && !this.all.some(c => c.id === this.playingId) && this.draft?.editorKey !== this.playingId) this.stop();
    this.rebuildOptions(data);
    const choosing = this.choosing;
    this.choosing = true;
    try { this.filter(true); } finally { this.choosing = choosing; }
    const draft = this.draft;
    if (draft) {
      const clip = this.all.find(c => c.id === draft.id);
      const sound = soundKey(draft.clip);
      if (clip) draft.update(clip);
      // Cut again while it is open (D322): its level is read again too.
      if (clip && this.visible && sound !== soundKey(clip)) void this.loadLevel(draft.id);
      // The tab just showed: the chosen clip's waveform is read now.
      if (this.visible && draft.peaks === null) void this.loadPeaks(draft);
    }
    this.changed();
    const asked = this.asked;
    this.asked = null;
    if (asked) void this.show(asked);
  }

  /** «Volver a extraer toda la Biblioteca» answered (D109): its Library shows at once. */
  reextracted(data: ClipLibraryDto) { this.apply(data); }
}

/** The project's Library, read whatever tab shows (it gives the tab its badge), the draft kept while another tab shows. */
export function useProjectLibrary(projectId: string, libraryTab: boolean, showError: (error: unknown) => void): LibraryModel {
  const { generation } = useConnection();
  const holder = useRef<LibraryModel | null>(null);
  if (holder.current === null || holder.current.projectId !== projectId) holder.current = new LibraryModel(projectId);
  const model = holder.current;
  model.showError = showError;
  useSyncExternalStore(model.subscribe, model.snapshot);
  useEffect(() => { model.activate(); return () => model.dispose(); }, [model]);
  useEffect(() => { void model.refresh(); }, [model, generation]);
  useEffect(() => {
    model.setVisible(libraryTab);
    if (libraryTab) void model.refresh();
  }, [model, libraryTab]);
  const mine = (event: { data: Record<string, string> }) => event.data.project === projectId;
  // The Library's table and badge follow «clips.changed»; a voice renamed or a template changed renames its choices.
  useHostEvents([HostEventKinds.ClipsChanged], event => { if (mine(event)) model.clipsChanged(Number.parseInt(event.data.revision ?? '', 10)); });
  useHostEvents([HostEventKinds.VoicesChanged], event => { if (mine(event)) model.refreshSoon(); });
  // The Desktop reads the open project again when projects, the library or the settings change; templates and models change what is due.
  useHostEvents([HostEventKinds.TemplatesChanged, HostEventKinds.ModelsChanged, HostEventKinds.ProjectsChanged, HostEventKinds.LibraryChanged,
    HostEventKinds.SettingsChanged], () => model.refreshSoon());
  // D251: «Igualar el volumen de los clips» changes in Ajustes or in the project's settings (here, in another tab or in the Desktop).
  useHostEvents([HostEventKinds.ProjectsChanged, HostEventKinds.SettingsChanged], () => model.levelChanged());
  return model;
}

export { Speech as SpeechKind, Sounds as SoundsKind };
