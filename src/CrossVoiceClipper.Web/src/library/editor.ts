// L3.5: the Desktop's ClipDetail and FragmentDraft (S7, 71 A and 72, D106, D112) for the web client: the chosen clip's draft, with its
// edges (dragged into the context too), cut marks with one character and category per fragment, a join with the next clip, the view of the
// clip or of the audio copy around it («Con contexto», 5 s each side, «‹ ›» up to 30 s), the playhead, and what the main action says
// and allows. Changes stay a draft until «Aprobar» or «Guardar cambios» stores them. Times are milliseconds in the audio copy; what the
// waveform draws is relative to the view's start. Every change calls <changed>, so the page draws again.
import { CategoryKinds, type ClipCategoryChoiceDto, type ClipDto, type ClipLibraryDto, type ClipOptionDto, type ClipSaveRequest } from '../generated/contracts';
import { number, t, tf } from '../i18n';
import { title } from './text';

/** What «Con contexto» opens on each side, what «‹» and «›» add, and how far they go (D112 point 2). */
export const ContextStepMs = 5000;
export const ContextMaxMs = 30_000;
export const MinFragmentMs = 120;

export type Fragment = { number: number; start: number; end: number; voiceId: string | null; categoryId: string | null };
export type JoinCheck = { next: ClipDto | null; problem: string | null };

/** A clip's sound: a clip cut again keeps its name with other edges (D322), so its waveform is another one. */
export const soundKey = (clip: ClipDto) => `${clip.id}:${clip.startMs}:${clip.endMs}`;

export type DraftHost = {
  library: () => ClipLibraryDto | null;
  /** The next clip of the same file that «Unir con el siguiente» could join, and why not (D112 point 5). */
  nextToJoin: (clip: ClipDto, draftStart: number) => JoinCheck;
  /** What is shown changed: its waveform is read again (from the master or the copy). */
  viewChanged: (draft: ClipDraft) => void;
  /** The clip sounds now, from the table or from the editor; and stopping it. */
  playing: () => boolean;
  stop: () => void;
  changed: () => void;
};

export class ClipDraft {
  clip: ClipDto;
  /** L3.5: the clip as it was when the draft started; another tab may change it meanwhile (D164 point 5). */
  base: ClipDto;
  peaks: number[] | null = null;
  /** Its audio could not be played or read (S0: the error at the action). */
  error: string | null = null;
  /** A failed action, at the action, with «Reintentar» and «Descartar los cambios» (D112 point 11). */
  saveError: string | null = null;
  retry: (() => Promise<void>) | null = null;
  retryText = '';
  saving = false;
  position = 0;
  start: number;
  end: number;
  cuts: number[] = [];
  joined: ClipDto | null = null;
  context = false;
  before = ContextStepMs;
  after = ContextStepMs;
  viewStart = 0;
  viewEnd = 0;
  fileEnd: number | null = null;
  fragments: Fragment[] = [];
  private initialVoice: string | null = null;
  private initialCategory: string | null = null;
  /** The end was moved while it sounds: it stops there (followEdges). */
  private stopAtEnd = false;

  constructor(clip: ClipDto, private readonly host: DraftHost) {
    this.clip = clip;
    this.base = clip;
    this.start = clip.startMs;
    this.end = clip.endMs;
    this.reset(false);
  }

  /** Another tab stored a decision on this clip after the draft started: saving the draft would put it back unseen. The Engine only
   * refuses a clip that changes during the save itself (clip.changed), so the browser checks what it last read. */
  get changedElsewhere(): boolean {
    const a = this.base;
    const b = this.clip;
    return a.startMs !== b.startMs || a.endMs !== b.endMs || a.voiceId !== b.voiceId || a.categoryId !== b.categoryId || a.state !== b.state
      || a.reviewed !== b.reviewed || a.undoSteps !== b.undoSteps;
  }

  /** The user saw the change and saves the draft over it («Reintentar»). */
  rebase() { this.base = this.clip; }

  get id() { return this.clip.id; }
  get itemId() { return this.clip.itemId; }
  get isPending() { return this.clip.state === 'Pending'; }
  get isPublished() { return this.clip.state === 'Published'; }
  get isRejected() { return this.clip.state === 'Rejected'; }
  get isSound() { return this.clip.kind === 'Sound'; }
  get editorKey() { return 'editor:' + this.clip.id; }

  // ------------------------------------------------------------------ the choices

  get voiceChoices(): ClipOptionDto[] { return this.host.library()?.characterChoices ?? []; }

  /** The active categories that fit the clip's kind (D112 point 6). */
  get categoryChoices(): ClipCategoryChoiceDto[] {
    const speech = this.clip.kind === 'Speech';
    return (this.host.library()?.categoryChoices ?? []).filter(c => speech
      ? c.kind === CategoryKinds.Speech || c.kind === CategoryKinds.SpeechOrSound
      : c.kind === CategoryKinds.Sound || c.kind === CategoryKinds.SpeechOrSound);
  }

  private get maxClipMs(): number { return this.host.library()?.maxClipMs ?? 0; }

  // ------------------------------------------------------------------ the waveform

  get viewDuration() { return Math.max(1, this.viewEnd - this.viewStart); }
  /** The master's waveform serves while the view is the clip as it was. */
  get usesMaster() { return this.viewStart === this.clip.startMs && this.viewEnd === this.clip.endMs; }
  get peaksKey() { return this.usesMaster ? soundKey(this.clip) : `${this.clip.itemId}:${this.viewStart}:${this.viewEnd}`; }
  get rangeStart() { return this.start - this.viewStart; }
  get rangeEnd() { return this.end - this.viewStart; }
  get originalStart() { return this.clip.startMs - this.viewStart; }
  get originalEnd() { return this.clip.endMs - this.viewStart; }
  get origin() { return this.clip.startMs - this.viewStart; }
  get maxRange() { return this.maxClipMs > 0 && this.cuts.length === 0 ? this.maxClipMs : Number.MAX_SAFE_INTEGER; }
  /** The cut marks as the waveform draws them, relative to what is shown. */
  get cutMarks() { return this.cuts.map(c => c - this.viewStart); }

  setRangeStart(value: number) {
    const start = Math.min(Math.max(this.viewStart + value, 0), this.end - MinFragmentMs);
    if (start === this.start) return;
    const before = this.start;
    this.start = start;
    this.followEdges(before, this.end);
    this.rebuild();
  }

  setRangeEnd(value: number) {
    let end = Math.max(this.start + MinFragmentMs, this.viewStart + value);
    if (this.joined) end = Math.max(end, this.joined.startMs + MinFragmentMs);
    if (end === this.end) return;
    const before = this.end;
    this.end = end;
    this.followEdges(this.start, before);
    this.rebuild();
  }

  setCutMarks(value: number[]) {
    const cuts = value.map(v => v + this.viewStart).filter(c => c - this.start >= MinFragmentMs && this.end - c >= MinFragmentMs).sort((a, b) => a - b);
    if (cuts.length === this.cuts.length && cuts.every((c, i) => c === this.cuts[i])) return;
    this.cuts = cuts;
    this.rebuild();
  }

  setPosition(value: number) {
    const next = Math.min(Math.max(value, 0), this.viewDuration);
    if (next === this.position) return;
    this.position = next;
    this.host.changed();
  }

  /** The playhead goes with the clip's edges, given as they were: at the start it stays at the start, and one that an edge leaves outside goes
   * back to it. One put outside on purpose, to hear the context, stays. While it sounds the sound goes on, up to where the end is now. */
  private followEdges(start: number, end: number) {
    const follow = (at: number) => (at === start || (at > start && at < this.start) || (at < end && at >= this.end) ? this.start : at);
    const now = this.viewStart + this.position;
    if (!this.host.playing()) this.position = Math.min(Math.max(follow(now) - this.viewStart, 0), this.viewDuration);
    else if (this.end !== end && now < end) this.stopAtEnd = true;
  }

  /** «0,8 / 2,9 s»: where the playhead is in the clip, and how long the clip is now. */
  get timeText() {
    return tf('Clips.Edit.Time', { at: number(Math.max(0, this.viewStart + this.position - this.start) / 1000, 1), length: number((this.end - this.start) / 1000, 1) });
  }

  // ------------------------------------------------------------------ state of the draft

  /** Anything changed since the clip was read (D112 point 11 asks before it is lost). */
  get dirty() {
    return this.audioChanged || this.fragments.length !== 1 || this.fragments[0]!.voiceId !== this.initialVoice || this.fragments[0]!.categoryId !== this.initialCategory;
  }

  get audioChanged() { return this.start !== this.clip.startMs || this.end !== this.clip.endMs || this.cuts.length > 0 || this.joined !== null; }

  /** Cleaning a trimmed clip again takes a few seconds on the graphics card (D112 point 3). */
  get savingText() { return this.saving ? (this.audioChanged && this.clip.cleaned ? t('Clips.Edit.SavingCleaning') : t('Clips.Edit.Saving')) : ''; }

  setSaving(value: boolean) { this.saving = value; this.host.changed(); }

  /** A failed action at the editor: its message and, unless it was a save, the action «Reintentar» repeats (S9). */
  setFailure(message: string | null, retry: (() => Promise<void>) | null = null, retryText = t('Clips.Edit.Retry')) {
    this.saveError = message;
    this.retry = retry;
    this.retryText = retryText;
    this.host.changed();
  }

  setError(message: string | null) { this.error = message; this.host.changed(); }

  /** Why the main action is not possible yet, or empty. */
  get hint(): string {
    if (this.isRejected || this.saving) return '';
    if (this.fragments.some(f => f.voiceId === null)) return this.isSound ? t('Clips.Edit.HintWho') : t('Clips.Edit.HintVoice');
    if (this.fragments.some(f => f.categoryId === null)) return t('Clips.Edit.HintCategory');
    const max = this.maxClipMs;
    if (max > 0 && this.fragments.some(f => f.end - f.start > max)) return tf('Clips.Edit.HintTooLong', { seconds: number(max / 1000) });
    return '';
  }

  get canMain() {
    // N2: a composed line is approved with its category; its length was the montage's, so the clip limit's hint does not apply.
    if (this.clip.composed) return !this.saving && (this.isRejected || (this.isPending && this.fragments[0]?.categoryId != null));
    return !this.saving && (this.isRejected || (this.hint.length === 0 && (this.isPending || this.dirty)));
  }

  get mainText() {
    if (this.isRejected) return t('Clips.Edit.Recover');
    if (this.isPublished) return t('Clips.Edit.SaveChanges');
    if (this.cuts.length > 0) return tf('Clips.Edit.ApproveFragments', { count: number(this.cuts.length + 1) });
    return t('Clips.Edit.ApproveNext');
  }

  // ------------------------------------------------------------------ split, join and undo

  get canSplit() {
    if (this.saving || this.isRejected) return false;
    const at = this.viewStart + this.position;
    return at - this.start >= MinFragmentMs && this.end - at >= MinFragmentMs && this.cuts.every(c => Math.abs(c - at) >= MinFragmentMs);
  }

  split() {
    if (!this.canSplit) return;
    this.cuts = [...this.cuts, this.viewStart + this.position].sort((a, b) => a - b);
    this.rebuild();
  }

  clearCuts() {
    if (this.cuts.length === 0) return;
    this.cuts = [];
    this.rebuild();
  }

  private nextToJoin(): JoinCheck { return this.host.nextToJoin(this.clip, this.start); }

  get canJoin() { return !this.saving && !this.isRejected && (this.joined !== null || this.nextToJoin().problem === null); }
  get joinText() { return this.joined === null ? t('Clips.Edit.Join') : t('Clips.Edit.Unjoin'); }

  /** Why «Unir con el siguiente» is not possible, said on hover (72, case 4). */
  get joinTooltip(): string {
    if (this.joined) return t('Clips.Edit.UnjoinHelp');
    const { next, problem } = this.nextToJoin();
    switch (problem) {
      case null: return tf('Clips.Edit.JoinHelp', { text: next ? title(next) : '' });
      case 'gap': return next ? tf('Clips.Edit.JoinGap', { seconds: number((next.startMs - this.clip.endMs) / 1000, 1) }) : t('Clips.Edit.JoinNone');
      case 'voice': return t('Clips.Edit.JoinVoice');
      case 'kind': return t('Clips.Edit.JoinKind');
      case 'long': return t('Clips.Edit.JoinLong');
      default: return t('Clips.Edit.JoinNone');
    }
  }

  get joinedText() { return this.joined ? tf('Clips.Edit.Joined', { text: title(this.joined) }) : ''; }

  toggleJoin() {
    const before = this.end;
    if (this.joined) {
      this.joined = null;
      this.end = Math.min(this.end, this.clip.endMs);
      this.cuts = this.cuts.filter(c => c - this.start >= MinFragmentMs && this.end - c >= MinFragmentMs);
    } else {
      const { next, problem } = this.nextToJoin();
      if (!next || problem !== null) return;
      this.joined = next;
      this.end = Math.max(this.end, next.endMs);
    }
    this.followEdges(this.start, before);
    this.view();
    this.rebuild();
  }

  /** «Deshacer»: with a draft it is dropped; otherwise the last saved change is undone (D112 point 10). */
  get canUndo() { return !this.saving && (this.dirty || this.clip.undoSteps > 0); }
  get undoText() { return !this.dirty && this.clip.undoSteps > 0 ? tf('Clips.Edit.UndoCount', { count: number(this.clip.undoSteps) }) : t('Clips.Edit.Undo'); }

  setFragment(index: number, change: { voiceId?: string | null; categoryId?: string | null }) {
    const fragment = this.fragments[index];
    if (!fragment) return;
    this.fragments = this.fragments.map((f, i) => (i === index ? { ...f, ...change } : f));
    this.host.changed();
  }

  // ------------------------------------------------------------------ changes

  /** The draft as the Host saves it (Technical Architecture §13). */
  request(): ClipSaveRequest {
    return {
      startMs: this.start, endMs: this.end, cuts: this.cuts.length === 0 ? null : [...this.cuts],
      fragments: this.fragments.map(f => ({ voiceId: f.voiceId, categoryId: f.categoryId })), joinNext: this.joined?.id ?? null,
    };
  }

  /** Back to the clip as it is stored: its edges, no marks, no join, its character and category. */
  reset(notify = true) {
    this.base = this.clip;
    this.start = this.clip.startMs;
    this.end = this.clip.endMs;
    this.cuts = [];
    this.joined = null;
    this.initialVoice = this.normalVoice();
    this.initialCategory = this.normalCategory();
    this.fragments = [];
    this.saveError = null;
    this.retry = null;
    // The Desktop's Reset calls View, which reads the waveform again when what is shown changed (review of L3.5).
    this.view(notify);
    this.rebuild(false);
    this.position = Math.min(Math.max(this.origin, 0), this.viewDuration);
    if (notify) this.host.changed();
  }

  /** The character the editor starts with: the clip's, when it is one of the choices; a special sound whose character is only proposed
   * starts without one, so it is chosen before approving (D102, the Desktop's review 3). */
  private normalVoice(): string | null {
    const v = this.clip.voiceId;
    return v !== null && !(this.clip.kind === 'Sound' && this.clip.voiceProposed) && this.voiceChoices.some(c => c.id === v) ? v : null;
  }

  private normalCategory(): string | null {
    const k = this.clip.categoryId;
    return k !== null && this.categoryChoices.some(c => c.id === k) ? k : null;
  }

  /** The fragments follow the edges and marks; existing ones keep their choices. */
  private rebuild(notify = true) {
    const bounds = [this.start, ...this.cuts, this.end];
    const kept = this.fragments.map(f => [f.voiceId, f.categoryId] as const);
    const fragments: Fragment[] = [];
    for (let i = 0; i + 1 < bounds.length; i++) {
      const [voiceId, categoryId] = i < kept.length ? kept[i]! : kept.length > 0 ? kept[kept.length - 1]! : [this.initialVoice, this.initialCategory];
      fragments.push({ number: i + 1, start: bounds[i]!, end: bounds[i + 1]!, voiceId, categoryId });
    }
    this.fragments = fragments;
    if (notify) this.host.changed();
  }

  /** What is shown: the clip (or what the draft covers), or the audio copy around it with «Con contexto». */
  private view(notify = true) {
    let start: number;
    let end: number;
    if (this.context) {
      start = Math.max(0, Math.min(this.clip.startMs - this.before, this.start));
      end = Math.max(this.clip.endMs + this.after, this.end);
    } else {
      start = Math.min(this.clip.startMs, this.start);
      end = Math.max(this.clip.endMs, this.end);
    }
    if (this.fileEnd !== null) end = Math.min(end, Math.max(this.fileEnd, this.end));
    const at = this.viewStart + this.position;
    if (start === this.viewStart && end === this.viewEnd) return;
    this.viewStart = start;
    this.viewEnd = end;
    this.peaks = null;
    this.position = Math.min(Math.max(at - this.viewStart, 0), this.viewDuration);
    if (notify) {
      this.host.viewChanged(this);
      this.host.changed();
    }
  }

  setContext(context: boolean) {
    if (this.context === context) return;
    this.context = context;
    this.view();
    this.host.changed();
  }

  get canMoreBefore() { return this.context && this.before < ContextMaxMs && this.viewStart > 0; }
  get canMoreAfter() { return this.context && this.after < ContextMaxMs && (this.fileEnd === null || this.viewEnd < this.fileEnd); }

  widen(before: boolean) {
    if (before) this.before = Math.min(ContextMaxMs, this.before + ContextStepMs);
    else this.after = Math.min(ContextMaxMs, this.after + ContextStepMs);
    this.view();
  }

  /** The audio copy ends earlier than what was asked: what is shown stops there. */
  fileEnds(endMs: number) {
    if (this.fileEnd === endMs) return;
    this.fileEnd = endMs;
    this.view();
  }

  setPeaks(peaks: number[]) { this.peaks = peaks; this.host.changed(); }

  // ------------------------------------------------------------------ playback

  /** The draft or the context of a cleaned clip is heard cleaned, as its save will clean it (the save cleans when the clip or the joined
   * one was cleaned). */
  get hearsCleaned() { return this.clip.cleaned || this.joined?.cleaned === true; }

  /** D318: with the option on, a clip somebody speaks in is saved without the room's echo, cleaned or not. */
  get hearsNoEcho() { return this.clip.kind === 'Speech' && this.host.library()?.removesEcho === true; }

  /** What «Escuchar» plays, from where the playhead is drawn (where a click put it, or the trim's start; my rule of 2026-12-22): the
   * master while nothing changed and no context shows, from the playhead; otherwise the audio copy from the playhead to the end of the
   * clip (or of what is shown when the playhead is past it). */
  playRange(): { master: true; from: number } | { master: false; from: number; to: number } {
    const at = this.viewStart + this.position;
    if (!this.context && !this.audioChanged)
      return { master: true, from: at > this.clip.startMs && at < this.clip.endMs ? Math.round(at - this.clip.startMs) : 0 };
    const from = at >= this.viewStart && at < this.viewEnd ? at : this.start;
    const to = from < this.end ? this.end : this.viewEnd;
    return { master: false, from, to };
  }

  /** The player's position: absolute in the copy for the copy, from the master's start for the master. */
  playhead(positionMs: number, fromCopy: boolean) {
    this.setPosition((fromCopy ? positionMs : this.clip.startMs + positionMs) - this.viewStart);
    if (this.stopAtEnd && this.viewStart + this.position >= this.end) this.host.stop();
  }

  /** Playback ended or stopped: the playhead goes back to the trim's start, where the next «Escuchar» starts unless a click puts it
   * elsewhere (my rule of 2026-12-22). */
  played() {
    this.stopAtEnd = false;
    this.setPosition(this.start - this.viewStart);
  }

  // ------------------------------------------------------------------ refresh

  /** The Host's data changed: a clip without a draft follows it; a draft stays (a save then says the clip changed, D112 point 11). */
  update(clip: ClipDto) {
    const dirty = this.dirty;
    const sound = soundKey(this.clip);
    this.clip = clip;
    if (!dirty) this.base = clip;
    if (!dirty && (this.start !== clip.startMs || this.end !== clip.endMs || this.fragments.length !== 1
      || this.initialVoice !== this.normalVoice() || this.initialCategory !== this.normalCategory())) this.reset(false);
    // Cut again under a draft: what is shown goes with the clip's new edges.
    else if (sound !== soundKey(clip)) this.view(false);
    this.host.changed();
  }
}
