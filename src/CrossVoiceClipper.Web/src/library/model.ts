// L3.5: the Desktop's LibraryViewModel (S5's Library, 62 A; S7's, 71 A, D106, D108–D113) for the web client: the project's clips filtered
// by state, character, category, kind and a search, played from their masters, and the chosen clip in the editor (editor.ts). It lives
// with the project's page, not with the tab, so a draft stays while another tab shows (the Desktop's «a draft stays for when the Library
// shows again»), and it is read whatever tab shows, since it gives the tab its badge. «clips.changed» reads it again at most once every
// 600 ms; a decision shows its answer at once. One clip plays at a time: a master from the table, the audio copy for a draft or context.
import { useEffect, useRef, useSyncExternalStore } from 'react';
import { api, ApiError } from '../api';
import { PcmPlayer } from '../audio';
import type { ConfirmRequest } from '../confirm';
import { ErrorCodes, HostEventKinds, type ClipChangeDto, type ClipDto, type ClipLibraryDto } from '../generated/contracts';
import { errorHelp, errorTitle, number, t, tf } from '../i18n';
import { useConnection, useHostEvents } from '../live';
import { voiceError } from '../voices/text';
import { ClipDraft, type JoinCheck } from './editor';
import { plain, retired } from './text';

export type StateFilter = 'all' | 'published' | 'pending' | 'rejected';
export type Option = { id: string | null; name: string };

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

export class LibraryModel {
  data: ClipLibraryDto | null = null;
  all: ClipDto[] = [];
  rows: ClipDto[] = [];
  private searchable = new Map<string, string>();
  state: StateFilter = 'all';
  character: string | null = null;
  category: string | null = null;
  kind: string | null = null;
  search = '';
  private plainSearch = '';
  characters: Option[] = [];
  categories: Option[] = [];
  selectedId: string | null = null;
  draft: ClipDraft | null = null;
  notice: { text: string; undo: string | null } | null = null;
  playingId: string | null = null;
  /** The Library tab shows: waveforms are read only then (the Desktop's review 7). */
  visible = false;
  /** The page's question (useConfirm), set by the project's page. */
  ask: ((request: ConfirmRequest) => Promise<boolean>) | null = null;
  showError: (error: unknown) => void = () => {};
  /** A row chosen from outside the list (a filter, a refresh, a decision) is scrolled into view. */
  reveal = 0;
  version = 0;
  private choosing = false;
  private refreshing = false;
  private refreshAgain = false;
  private soon: number | null = null;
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
    return this.plainSearch.length === 0 || (this.searchable.get(clip.id) ?? '').includes(this.plainSearch);
  }

  private filter() {
    this.rows = this.all.filter(c => this.matches(c));
    // A draft stays in the editor even when a filter, the search or a refresh takes its clip out of the list (D112 point 11, the
    // Desktop's review 2); a save then says what changed.
    if ((this.selectedId === null || !this.rows.some(r => r.id === this.selectedId)) && !this.hasDraft) this.choose(this.rows[0]?.id ?? null);
    this.changed();
  }

  /** The character and category choices follow the clips; a choice that still exists stays. */
  private rebuildOptions(data: ClipLibraryDto) {
    this.characters = data.voices.map(v => ({ id: v.id, name: v.name }));
    if (this.character !== null && !this.characters.some(o => o.id === this.character)) this.character = null;
    // Categories still in the template by name; every removed one is one choice, «Categoría retirada» (the Desktop's review 2), and
    // «Sin categoría» is for clips without one.
    const categories: Option[] = data.categories
      .filter(c => c.name.length > 0 && data.clips.some(clip => clip.categoryId === c.id && clip.categoryName !== null))
      .map(c => ({ id: c.id, name: c.name }));
    if (data.clips.some(retired)) categories.push({ id: RetiredCategory, name: '' });
    if (data.clips.some(c => c.categoryId === null)) categories.push({ id: NoCategory, name: '' });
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
      this.prefetch();
    }
    this.changed();
  }

  private readonly draftHost = {
    library: () => this.data,
    nextToJoin: (clip: ClipDto, draftStart: number) => this.nextToJoin(clip, draftStart),
    viewChanged: (draft: ClipDraft) => { if (draft === this.draft && this.visible) void this.loadPeaks(draft); },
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
      if (this.peaks.has(row.id) || this.loading.has(row.id)) continue;
      this.loading.add(row.id);
      const duration = Math.min(Math.max(row.durationMs, 1), 30_000);
      api.clipAudio(this.projectId, row.id, 0, duration)
        .then(pcm => {
          const peaks = peaksOf(pcm, 160);
          if (this.peaks.size <= 500) this.peaks.set(row.id, peaks);
          // The clip was chosen while it was read ahead: its editor gets the waveform now (review of L3.5).
          const draft = this.draft;
          if (draft && draft.peaksKey === row.id && draft.peaks === null) draft.setPeaks(peaks);
        }, () => {})
        .finally(() => this.loading.delete(row.id));
    }
  }

  // ------------------------------------------------------------------ playback

  /** Play or stop a clip's master (one at a time); playing a clip also chooses it. */
  async toggle(id: string) {
    if (this.playingId === id) { this.stop(); return; }
    if (!(await this.chooseAsking(id)) || this.selectedId !== id) return;
    const clip = this.selected;
    if (!clip) return;
    this.stop();
    const draft = this.draft;
    if (draft && draft.id === id) { draft.setError(null); draft.masterPlayed(); }
    this.setPlaying(id);
    this.player.play((start, length, signal) => api.clipAudio(this.projectId, id, start, length, signal), 0, clip.durationMs);
  }

  /** «Escuchar» in the editor: the master as it is, or the audio copy for a draft or with context (D112 point 2). */
  playEditor() {
    const draft = this.draft;
    if (!draft) return;
    if (this.playingId === draft.id || this.playingId === draft.editorKey) { this.stop(); return; }
    draft.setError(null);
    const range = draft.playRange();
    if (range.master) { void this.toggle(draft.id); return; }
    this.stop();
    const item = draft.itemId;
    this.setPlaying(draft.editorKey);
    this.player.play((start, length, signal) => api.sourceAudio(this.projectId, item, start, length, signal), range.from, range.to);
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
      this.applyChange(change, advance ? index : -1, draft);
      this.setNotice(recover ? t('Clips.Notice.Recovered') : fragments > 1 ? t('Clips.Notice.Split') : joined ? t('Clips.Notice.Joined')
        : advance ? t('Clips.Notice.Approved') : t('Clips.Notice.Saved'), change.produced[0] ?? null);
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
    draft.setFailure(null);
    draft.setSaving(true);
    try {
      const change = await api.rejectClip(this.projectId, draft.id);
      this.applyChange(change, index, draft);
      this.setNotice(t('Clips.Notice.Rejected'), draft.id);
    } catch (failure) {
      draft.setFailure(voiceError(failure), () => this.reject(), t('Clips.Edit.RetryReject'));
      if (failure instanceof ApiError && (failure.code === ErrorCodes.ClipNotFound || failure.code === ErrorCodes.ClipChanged)) this.refreshSoon();
    } finally {
      draft.setSaving(false);
    }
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
   * the same place, now that it left the filter), otherwise the first clip produced. */
  private applyChange(change: ClipChangeDto, advanceFrom: number, from: ClipDraft | null) {
    // The user moved to another clip while it was stored: that editor and its draft stay (the Desktop's review 2).
    const stayed = this.draft === from;
    this.choosing = true;
    try {
      if (stayed && this.draft) this.draft.reset(false);
      this.apply(change.library);
      if (!stayed) return;
      let target: string | null = null;
      if (advanceFrom >= 0) {
        const produced = new Set(change.produced);
        const still = this.rows.filter(r => produced.has(r.id));
        if (still.length > 0) {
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

  // ------------------------------------------------------------------ refresh

  refreshSoon() {
    if (this.soon !== null) return;
    this.soon = window.setTimeout(() => { this.soon = null; void this.refresh(); }, RefreshEveryMs);
  }

  async refresh() {
    if (this.refreshing) { this.refreshAgain = true; return; }
    this.refreshing = true;
    try {
      do {
        this.refreshAgain = false;
        const next = await api.clips(this.projectId);
        if (!this.alive) return;
        this.apply(next);
      } while (this.refreshAgain);
    } catch (failure) {
      if (!(failure instanceof ApiError && (failure.code === ErrorCodes.ProjectNotFound || failure.code === ErrorCodes.LibraryRootUnavailable))) this.showError(failure);
    } finally {
      this.refreshing = false;
    }
  }

  /** Shows the Host's clips: the selection, the filters that still exist and a draft stay. */
  apply(data: ClipLibraryDto) {
    this.data = data;
    this.all = data.clips;
    this.searchable = new Map(data.clips.map(c => [c.id, plain(`${c.text} ${c.translation ?? ''}`)]));
    if (this.playingId !== null && !this.all.some(c => c.id === this.playingId) && this.draft?.editorKey !== this.playingId) this.stop();
    this.rebuildOptions(data);
    const choosing = this.choosing;
    this.choosing = true;
    try { this.filter(); } finally { this.choosing = choosing; }
    const draft = this.draft;
    if (draft) {
      const clip = this.all.find(c => c.id === draft.id);
      if (clip) draft.update(clip);
      // The tab just showed: the chosen clip's waveform is read now.
      if (this.visible && draft.peaks === null) void this.loadPeaks(draft);
    }
    this.changed();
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
  useHostEvents([HostEventKinds.ClipsChanged, HostEventKinds.VoicesChanged], event => { if (mine(event)) model.refreshSoon(); });
  // The Desktop reads the open project again when projects, the library or the settings change; templates and models change what is due.
  useHostEvents([HostEventKinds.TemplatesChanged, HostEventKinds.ModelsChanged, HostEventKinds.ProjectsChanged, HostEventKinds.LibraryChanged,
    HostEventKinds.SettingsChanged], () => model.refreshSoon());
  return model;
}

export { Speech as SpeechKind, Sounds as SoundsKind };
