// M8 with M7.2 (D255, D256): the assistant's state in this tab, the Desktop's AssistantViewModel. One conversation per tab, kept by the Host until
// «+» or until Clipper closes; the tab remembers its id and whether the panel is open while it reloads, and the browser remembers the width
// (195). What a question says about where I am comes from the page shown (setWhere), and a request that only opens or filters comes back as
// a place (onGo).
import { useEffect, useSyncExternalStore } from 'react';
import { api, ApiError } from '../api';
import { AssistantPages, type AssistantCardDto, type AssistantConversationDto, type AssistantDto, type AssistantPlaceDto, type AssistantTurnDto } from '../generated/contracts';

/** 195: the panel's width: its smallest, the usual one a double click goes back to, and what the page keeps for itself, which is what it has in
 * the smallest window (1180 pixels with the 180 of the navigation). */
export const MinWidth = 360;
export const UsualWidth = 460;
export const PageMinWidth = 1000;
export const SideWidth = 180;
export const RailWidth = 46;

const WidthKey = 'clipper.assistant.width';
const OpenKey = 'clipper.assistant.open';
const TalkKey = 'clipper.assistant.conversation';

type Where = { page: string; projectId: string | null; projectName: string | null; clipId: string | null };

function stored(storage: Storage, key: string): string | null {
  try { return storage.getItem(key); } catch { return null; }
}
function store(storage: Storage, key: string, value: string) {
  try { storage.setItem(key, value); } catch { /* a convenience only */ }
}

/** A clip's mark on a step of a card. */
export const clipMark = (step: string, clip: string) => `${step}/${clip}`;

export const waiting = (turn: AssistantTurnDto | undefined) => turn !== undefined && (turn.state === 'Waiting' || turn.state === 'Loading' || turn.state === 'Answering' || turn.state === 'Writing');

export class AssistantModel {
  open = stored(window.sessionStorage, OpenKey) === '1';
  width = Math.max(MinWidth, Number(stored(window.localStorage, WidthKey)) || UsualWidth);
  info: AssistantDto | null = null;
  talk: AssistantConversationDto | null = null;
  text = '';
  /** Why the last button or question could not go, as its typed error. */
  error: ApiError | null = null;
  sending = false;
  /** Seconds each question has been loading the model, by turn. */
  loadingSince = new Map<string, number>();
  /** Per card, the steps and the clips I took the mark off. */
  readonly unmarked = new Map<string, Set<string>>();
  where: Where = { page: AssistantPages.Projects, projectId: null, projectName: null, clipId: null };
  /** Opens a place of Clipper; the shell sets it. */
  onGo: ((place: AssistantPlaceDto) => void) | null = null;
  /** Something asked for the box's focus (Ctrl + J, an example). */
  focusRequests = 0;

  private id = stored(window.sessionStorage, TalkKey) ?? this.newId();
  private went = new Set<string>();
  /** The panel just opened: a page asked for while it was closed is not opened now, its link is there. */
  private opened = false;
  private version = 0;
  private ticket = 0;
  private readonly listeners = new Set<() => void>();

  subscribe = (listener: () => void) => { this.listeners.add(listener); return () => { this.listeners.delete(listener); }; };
  snapshot = () => this.version;
  changed() { this.version++; this.listeners.forEach(l => l()); }

  private newId(): string {
    const id = crypto.randomUUID();
    store(window.sessionStorage, TalkKey, id);
    return id;
  }

  get turns(): AssistantTurnDto[] { return this.talk?.turns ?? []; }
  get last(): AssistantTurnDto | undefined { return this.turns[this.turns.length - 1]; }
  get busy(): boolean { return this.sending || waiting(this.last); }
  /** The project the assistant answers about and acts on, or null for all of Clipper. */
  get project(): string | null { return this.where.projectId; }
  get over(): number { return Math.max(0, this.text.trim().length - (this.info?.questionMaxChars ?? 1200)); }
  get canSend(): boolean { return !this.busy && this.text.trim().length > 0 && this.over === 0; }

  // ------------------------------------------------------------------ the panel

  setOpen(open: boolean) {
    if (this.open === open) return;
    this.open = open;
    store(window.sessionStorage, OpenKey, open ? '1' : '0');
    if (open) { this.focusRequests++; this.opened = true; }
    this.changed();
    void this.tell();
    if (open) void this.refresh();
  }

  toggle() { this.setOpen(!this.open); }

  /** Tells the Host whether this tab's panel is open: closed, a model loaded only for questions leaves the memory. */
  async tell() {
    try { await (this.open ? api.openAssistant() : api.closeAssistant()); } catch { /* the live connection says it */ }
  }

  setWidth(width: number, keep = false) {
    this.width = Math.round(width);
    if (keep) store(window.localStorage, WidthKey, String(this.width));
    this.changed();
  }

  setWhere(where: Partial<Where>) {
    const next = { ...this.where, ...where };
    if (next.page === this.where.page && next.projectId === this.where.projectId && next.projectName === this.where.projectName && next.clipId === this.where.clipId) return;
    // Another project's clip is not this one's.
    if (next.projectId !== this.where.projectId && where.clipId === undefined) next.clipId = null;
    this.where = next;
    this.changed();
  }

  // ------------------------------------------------------------------ the conversation

  async refresh() {
    const ticket = ++this.ticket;
    const first = this.talk === null;
    try {
      const [info, talk] = await Promise.all([api.assistant(), api.assistantConversation(this.id)]);
      if (ticket !== this.ticket) return;
      this.info = info;
      // A page a reloaded tab already went to is not opened again.
      if (first || this.opened) talk.turns.filter(turn => !waiting(turn)).forEach(turn => this.went.add(turn.id));
      this.opened = false;
      this.apply(talk);
    } catch { /* the live connection says it */ }
  }

  /** Another tab, or this one, changed a conversation; an empty id may be any. */
  moved(conversation: string | undefined) {
    if (!this.open || (conversation && conversation !== this.id)) return;
    void this.refresh();
  }

  private apply(talk: AssistantConversationDto) {
    if (talk.id !== this.id) return;
    this.talk = talk;
    for (const turn of talk.turns) {
      if (turn.state === 'Loading' && !this.loadingSince.has(turn.id)) this.loadingSince.set(turn.id, Date.now());
      if (turn.go && turn.state === 'Done' && !this.went.has(turn.id)) {
        this.went.add(turn.id);
        this.go(turn.go);
      }
    }
    this.changed();
  }

  go(place: AssistantPlaceDto) { this.onGo?.(place); }

  setText(text: string) { this.text = text; this.error = null; this.changed(); }

  /** An example of the empty panel: it is asked at once. */
  async example(text: string) { this.text = text; await this.send(); }

  async send(again?: string) {
    const question = (again ?? this.text).trim();
    if (question.length === 0 || this.busy || (again === undefined && this.over > 0)) return;
    this.sending = true;
    this.error = null;
    if (again === undefined) this.text = '';
    this.changed();
    try {
      const ticket = ++this.ticket;
      const talk = await api.askAssistant(this.id, { question, projectId: this.where.projectId, page: this.where.page, clipId: this.where.clipId, browser: true });
      if (ticket === this.ticket) this.apply(talk);
    } catch (failure) {
      // What I wrote is not lost.
      if (again === undefined && this.text.length === 0) this.text = question;
      this.error = failure instanceof ApiError ? failure : null;
    } finally {
      this.sending = false;
      this.changed();
    }
  }

  cancel() { return this.act(() => api.cancelAssistant(this.id)); }

  /** «+»: another conversation; what the last one started goes on by itself. */
  startNew() {
    const old = this.id;
    this.id = this.newId();
    this.talk = { id: this.id, turns: [] };
    this.went.clear();
    this.unmarked.clear();
    this.error = null;
    this.focusRequests++;
    this.changed();
    void api.forgetAssistant(old).catch(() => {});
  }

  async setMode(mode: string) {
    try { this.info = await api.setAssistantMode(mode); this.error = null; } catch (failure) { this.error = failure instanceof ApiError ? failure : null; }
    this.changed();
  }

  // ------------------------------------------------------------------ cards

  isMarked(card: AssistantCardDto, id: string) { return !this.unmarked.get(card.id)?.has(id); }

  mark(card: AssistantCardDto, id: string, on: boolean) {
    const off = this.unmarked.get(card.id) ?? new Set<string>();
    if (on) off.delete(id); else off.add(id);
    this.unmarked.set(card.id, off);
    this.changed();
  }

  /** The steps left marked, each with its own clips left: the same clip can be on two of them. One with none left is not done. */
  marked(card: AssistantCardDto) {
    return card.steps.filter(s => this.isMarked(card, s.id))
      .map(s => ({ step: s.id, clips: s.clips?.filter(c => this.isMarked(card, clipMark(s.id, c.id))).map(c => c.id) ?? null }))
      .filter(s => s.clips === null || s.clips.length > 0);
  }

  run(card: AssistantCardDto) { return this.act(() => api.runAssistantCard(this.id, card.id, { steps: this.marked(card) })); }

  dismiss(card: AssistantCardDto) { return this.act(() => api.dismissAssistantCard(this.id, card.id)); }
  undo(step: string) { return this.act(() => api.undoAssistantStep(this.id, step)); }
  stop(step: string) { return this.act(() => api.stopAssistantStep(this.id, step)); }

  private async act(call: () => Promise<AssistantConversationDto>) {
    const ticket = ++this.ticket;
    this.error = null;
    try {
      const talk = await call();
      if (ticket === this.ticket) this.apply(talk);
    } catch (failure) {
      this.error = failure instanceof ApiError ? failure : null;
      this.changed();
      void this.refresh();
    }
  }
}

export const assistant = new AssistantModel();

export function useAssistant(): AssistantModel {
  useSyncExternalStore(assistant.subscribe, assistant.snapshot);
  return assistant;
}

/** A place the assistant asked the open project's page to show; the page takes it once it is there. */
let pending: AssistantPlaceDto | null = null;
const waitingForPlace = new Set<() => void>();

export function askPlace(place: AssistantPlaceDto) {
  pending = place;
  waitingForPlace.forEach(l => l());
}

/** The page stayed where it was (a clip's draft was kept): the place is not opened some other time. */
export function dropPlace() { pending = null; }

export function usePlace(projectId: string, ready: boolean, show: (place: AssistantPlaceDto) => void) {
  useEffect(() => {
    const take = () => {
      if (!ready || pending === null || pending.projectId?.toLowerCase() !== projectId.toLowerCase()) return;
      const place = pending;
      pending = null;
      show(place);
    };
    waitingForPlace.add(take);
    take();
    return () => { waitingForPlace.delete(take); };
  });
}
