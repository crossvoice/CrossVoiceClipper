// M8 with M7.2 (D255, D256): the assistant's state in this tab, the Desktop's AssistantViewModel. One conversation per tab, kept by the Host until
// «+» or until Clipper closes; the tab remembers its id and whether the panel is open while it reloads, and the browser remembers the width
// (195). What a question says about where I am comes from the page shown (setWhere), and a request that only opens or filters comes back as
// a place (onGo).
import { useEffect, useSyncExternalStore } from 'react';
import { api, ApiError, sendKeepalive } from '../api';
import { CoverError, readImage } from '../covers/image';
import { AssistantImageStates, AssistantPages, ErrorCodes, type AssistantCardDto, type AssistantConversationDto, type AssistantDraftCategoryRequest, type AssistantDto, type AssistantPlaceDto,
  type AssistantStepDto, type AssistantTurnDto, type CategoryTextDto } from '../generated/contracts';

/** 195: the panel's width: its smallest, the usual one a double click goes back to, and what the page keeps for itself, which is what it has in
 * the smallest window (1180 pixels with the 180 of the navigation). */
export const MinWidth = 360;
export const UsualWidth = 460;
export const PageMinWidth = 1000;
export const SideWidth = 180;
export const RailWidth = 46;
/** The vertical window (242): the Library's table and editor need this much until they can go one above the other (V2). */
export const LibraryPageMinWidth = 1190;

/** The sidebar's width at a window's width, the Desktop's WindowSteps: 180, 156 from 1150 to 1400, a bar of icons under 1150. */
export const sideWidth = (window: number) => window < 1150 ? 64 : window < 1400 ? 156 : SideWidth;
/** What the page shown keeps beside the panel, or the panel goes over it. */
export const pageMinWidth = (page: string) => page === 'library' ? LibraryPageMinWidth : PageMinWidth;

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

/** M9.5 (256 C): what is written in the boxes of a category's text on a card; the examples, one per line. */
export type Written = { definition: string; examples: string; exclude: string };
const writtenOf = (text: CategoryTextDto): Written => ({ definition: text.definition, examples: text.examples.join('\n'), exclude: text.exclude });

/** A clip's mark on a step of a card. */
export const clipMark = (step: string, clip: string) => `${step}/${clip}`;

export const waiting = (turn: AssistantTurnDto | undefined) => turn !== undefined && (turn.state === 'Waiting' || turn.state === 'Loading' || turn.state === 'Answering' || turn.state === 'Listing' || turn.state === 'Writing');

/** Lines with something in them, as the Engine counts them. */
export const linesOf = (text: string) => text.split('\n').filter(l => l.trim().length > 0).length;
/** M6.1: from so many lines on, what is pasted goes apart from the question, and is shown with its lines counted. */
const PastedLines = 5;

/** Fields saved a moment after the last key: «flush» saves them now and says whether everything was stored; «leave» sends them as the page goes. */
export interface Typing { flush(): Promise<boolean>; leave?(): void }

/** D292 (248 A, 251 A): an image in the box: its id in the Engine's memory, its size as pasted, and its thumbnail, made here. */
export type BoxImage = { id: string; width: number; height: number; thumbnail: string };

/** A question's images on any PC (the Engine's AssistantImages.Most); a PC whose conversation is shorter takes fewer, and the box says so. */
export const MostImages = 10;

/** The image files a paste or a drop carries, in their order; a paste of text alone has none. */
export function imagesIn(data: DataTransfer | null | undefined): File[] {
  const items = [...(data?.items ?? [])].filter(item => item.kind === 'file' && item.type.startsWith('image/')).map(item => item.getAsFile()).filter((file): file is File => file !== null);
  return items.length > 0 ? items : [...(data?.files ?? [])].filter(file => file.type.startsWith('image/'));
}

/** The box's thumbnail, twice its 92 × 52 for a sharp screen. */
const ThumbnailWidth = 184;
const ThumbnailHeight = 104;

function drawn(image: ImageBitmap, scale: number): HTMLCanvasElement {
  const canvas = document.createElement('canvas');
  canvas.width = Math.max(1, Math.round(image.width * scale));
  canvas.height = Math.max(1, Math.round(image.height * scale));
  const context = canvas.getContext('2d');
  if (!context) throw new CoverError('Damaged');
  context.imageSmoothingEnabled = true;
  context.imageSmoothingQuality = 'high';
  context.drawImage(image, 0, 0, canvas.width, canvas.height);
  return canvas;
}

/** The image as the PNG the Engine keeps: its longest side within «maxSide», smaller by a quarter each time while it is over «maxBytes». Drawn again,
 * so nothing of the file but its pixels goes (a photo's place and camera stay here). With it, a small copy written in its own address for the
 * thumbnail: the page shows images of its own origin or written so, never an object URL (the Host's img-src). */
async function pngOf(file: Blob, maxSide: number, maxBytes: number): Promise<{ png: Blob; thumbnail: string }> {
  const image = await readImage(file);
  try {
    const thumbnail = drawn(image, Math.min(1, Math.max(ThumbnailWidth / image.width, ThumbnailHeight / image.height))).toDataURL('image/png');
    let scale = Math.min(1, maxSide / Math.max(image.width, image.height));
    for (;;) {
      const canvas = drawn(image, scale);
      const png = await new Promise<Blob | null>(done => canvas.toBlob(done, 'image/png'));
      if (!png) throw new CoverError('Damaged');
      if (png.size <= maxBytes || (canvas.width === 1 && canvas.height === 1)) return { png, thumbnail };
      scale *= 0.75;
    }
  } finally {
    image.close();
  }
}

/** Why an image did not join the box, as the line over it says it. */
function unusable(failure: unknown): string {
  const problem = failure instanceof CoverError ? failure.problem : null;
  return problem === 'NotImage' ? 'Assistant.Image.Unusable.Type' : problem === 'TooLarge' ? 'Assistant.Image.Unusable.Big' : 'Assistant.Image.Unusable.Read';
}

const textOf = (written: Written): CategoryTextDto =>
  ({ definition: written.definition.trim(), examples: written.examples.split('\n').map(e => e.trim()).filter(e => e.length > 0), exclude: written.exclude.trim() });

export class AssistantModel {
  open = stored(window.sessionStorage, OpenKey) === '1';
  width = Math.max(MinWidth, Number(stored(window.localStorage, WidthKey)) || UsualWidth);
  info: AssistantDto | null = null;
  talk: AssistantConversationDto | null = null;
  text = '';
  /** M6.1 (197 A): the longer text pasted, which goes with the question apart from it. */
  pasted: string | null = null;
  /** 251 A: the images in the box, numbered in the order I added them. */
  images: BoxImage[] = [];
  /** Images still being read or sent; they join the box one after another. */
  adding = 0;
  /** How many of the last images added did not fit a question (251). */
  left = 0;
  /** Why the last image added could not be used: one line over the box (249). */
  imageProblem: string | null = null;
  /** 249: a question carries images or a pasted text: the pasted text the images replaced, or the images a pasted text replaced, kept to bring back. */
  replacedText: string | null = null;
  replacedImages: BoxImage[] | null = null;
  /** 251 A: the image of my question open over the conversation, by turn and place. */
  viewing: { turn: string; index: number } | null = null;
  /** Why the last button or question could not go, as its typed error. */
  error: ApiError | null = null;
  sending = false;
  /** Seconds each question has been loading the model, by turn. */
  loadingSince = new Map<string, number>();
  /** Per card, the steps and the clips I took the mark off. */
  readonly unmarked = new Map<string, Set<string>>();
  /** 256 C: the boxes I changed on a card, by step. */
  private readonly written = new Map<string, Written>();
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
  /** The images added go to the Engine one after another, so the box keeps their order. */
  private adds: Promise<void> = Promise.resolve();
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
  get overPasted(): number { return Math.max(0, (this.pasted?.trim().length ?? 0) - (this.info?.pastedMaxChars ?? 12000)); }
  get canSend(): boolean {
    return !this.busy && (this.text.trim().length > 0 || this.pasted !== null || this.images.length > 0) && this.over === 0 && this.overPasted === 0 && this.adding === 0 && !this.imagesBlocked;
  }
  /** How many images a question takes on this PC now. */
  get mostImages(): number { return this.info?.images?.most ?? 0; }
  /** The images in the box cannot go: the model does not read them, its reader is missing, or they are more than fit now (249, 251). */
  get imagesBlocked(): boolean {
    return this.images.length > 0 && ((this.info?.images?.state ?? AssistantImageStates.Ready) !== AssistantImageStates.Ready || this.images.length > this.mostImages);
  }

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

  /** What is pasted in the box: a list or a longer text goes apart, and joins the one there already is; a few words stay where I write. */
  paste(text: string): boolean {
    const clean = text.replace(/\r\n?/g, '\n').trim();
    if (linesOf(clean) < PastedLines && this.text.length + clean.length <= (this.info?.questionMaxChars ?? 1200)) return false;
    // 249: it replaces the images in the box, which can come back.
    if (this.images.length > 0) {
      this.replacedImages = this.images;
      this.images = [];
      this.left = 0;
    }
    this.replacedText = null;
    this.setPasted(this.pasted === null ? clean : this.pasted + '\n' + clean);
    return true;
  }

  // ------------------------------------------------------------------ images in the box (D292, 248 A, 249, 251 A)

  /** Pasted, dropped or chosen: each one read, made the PNG the Engine takes and sent, in the order given; the ones beyond what a question takes are not. */
  addImages(files: readonly File[]): Promise<void> {
    if (files.length === 0) return this.adds;
    const id = this.id;
    this.adding += files.length;
    this.left = 0;
    this.imageProblem = null;
    this.changed();
    const batch = async () => {
      let left = 0;
      let problem: string | null = null;
      // Added right as the panel opens, they wait until it has read what a question takes; without the Host, the live connection says it.
      for (let tries = 0; !this.info && tries < 3; tries++) await this.refresh();
      for (const file of files) {
        try {
          const rules = this.info?.images;
          if (this.id !== id || !rules) continue;
          if (this.images.length >= rules.most) { left++; continue; }
          let made: { png: Blob; thumbnail: string };
          try { made = await pngOf(file, rules.maxSide, rules.maxBytes); } catch (failure) { problem = unusable(failure); continue; }
          let image;
          try { image = await api.addAssistantImage(id, made.png); } catch (failure) {
            if (failure instanceof ApiError && failure.code === ErrorCodes.AssistantNotReady && failure.args.reason === 'image') problem = 'Assistant.Image.Unusable.Read';
            else if (failure instanceof ApiError && this.id === id) this.error = failure;
            continue;
          }
          if (this.id === id) this.keep({ ...image, thumbnail: made.thumbnail });
        } finally {
          this.adding--;
          this.changed();
        }
      }
      if (this.id !== id) return;
      this.left = left;
      this.imageProblem = problem;
      this.changed();
    };
    this.adds = this.adds.then(batch, batch);
    return this.adds;
  }

  /** An image joins the box: a pasted text there goes, kept to bring back, and images a pasted text replaced are gone for good. */
  private keep(image: BoxImage) {
    if (this.pasted !== null) {
      this.replacedText = this.pasted;
      this.pasted = null;
    }
    this.drop(this.replacedImages);
    this.replacedImages = null;
    this.images = [...this.images, image];
    this.error = null;
    this.pasteHint = false;
  }

  /** Images that are gone from the box leave the Engine's memory too, so a later one never takes the place of one still there. */
  private drop(images: readonly { id: string }[] | null) {
    const id = this.id;
    images?.forEach(image => { void api.removeAssistantImage(id, image.id).catch(() => {}); });
  }

  removeImage(id: string) {
    this.drop(this.images.filter(image => image.id === id));
    this.images = this.images.filter(image => image.id !== id);
    this.left = 0;
    this.imageProblem = null;
    this.error = null;
    this.changed();
  }

  /** «Recuperar el texto»: the pasted text the images replaced comes back, and the images go. */
  restoreText() {
    if (this.replacedText === null) return;
    this.drop(this.images);
    this.images = [];
    this.left = 0;
    this.pasted = this.replacedText;
    this.replacedText = null;
    this.error = null;
    this.changed();
  }

  /** «Recuperar las imágenes»: the images the pasted text replaced come back, and the text goes. */
  restoreImages() {
    if (this.replacedImages === null) return;
    this.images = this.replacedImages;
    this.replacedImages = null;
    this.pasted = null;
    this.error = null;
    this.changed();
  }

  /** 251 A: one of my question's images, larger over the conversation; null closes it. */
  view(at: { turn: string; index: number } | null) { this.viewing = at; this.changed(); }

  /** Where an image of this conversation is shown from. */
  imageAddress(image: string) { return api.assistantImageUrl(this.id, image); }

  setPasted(text: string | null) { this.pasted = text; this.error = null; this.pasteHint = false; this.changed(); }

  setText(text: string) { this.text = text; this.error = null; this.pasteHint = false; this.changed(); }

  /** An example of the empty panel: it is asked at once. */
  async example(text: string) { this.text = text; await this.send(); }

  /** Sends what I wrote with what I pasted and the images in the box, or a question again, with the text or the images that went with it. */
  async send(again?: string, turn?: AssistantTurnDto) {
    const question = (again ?? this.text).trim();
    const pasted = again === undefined ? this.pasted : null;
    const images = again === undefined ? this.images : [];
    const ids = again === undefined ? images.map(image => image.id) : (turn?.images ?? []).map(image => image.id);
    if ((question.length === 0 && pasted === null && !turn?.pastedLines && ids.length === 0) || this.busy || (again === undefined && !this.canSend)) return;
    const replaced = again === undefined ? { text: this.replacedText, images: this.replacedImages } : { text: null, images: null };
    this.sending = true;
    this.error = null;
    if (again === undefined) {
      this.text = '';
      this.pasted = null;
      this.images = [];
      this.replacedText = null;
      this.replacedImages = null;
      this.left = 0;
      this.imageProblem = null;
    }
    this.changed();
    try {
      const ticket = ++this.ticket;
      const talk = await api.askAssistant(this.id, { question, projectId: this.where.projectId, page: this.where.page, clipId: this.where.clipId, browser: true, pasted,
        pastedOf: turn?.pastedLines ? turn.id : null, images: ids.length > 0 ? ids : null });
      if (ticket === this.ticket) this.apply(talk);
    } catch (failure) {
      // What I wrote is not lost, nor the images I added.
      if (again === undefined && this.text.length === 0) this.text = question;
      if (again === undefined && this.pasted === null) this.pasted = pasted;
      if (again === undefined) {
        this.images = [...images, ...this.images];
        this.replacedText ??= replaced.text;
        this.replacedImages ??= replaced.images;
      }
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
    this.written.clear();
    this.error = null;
    // The images wait in the old conversation's memory, which goes with it.
    this.images = [];
    this.replacedImages = null;
    this.replacedText = null;
    this.left = 0;
    this.imageProblem = null;
    this.viewing = null;
    this.focusRequests++;
    this.changed();
    // A template's draft is not the conversation's: it is the first thing of the new one.
    void api.forgetAssistant(old).catch(() => {}).then(() => this.refresh());
  }

  async setMode(mode: string) {
    try { this.info = await api.setAssistantMode(mode); this.error = null; } catch (failure) { this.error = failure instanceof ApiError ? failure : null; }
    this.changed();
  }

  /** M6.2 (D272): the internet's own permission. */
  async setInternet(mode: string) {
    try { this.info = await api.setAssistantInternet(mode); this.error = null; } catch (failure) { this.error = failure instanceof ApiError ? failure : null; }
    this.changed();
  }

  // ------------------------------------------------------------------ a template's requests to wikis (M6.2, D273)

  goWeb(web: string) { return this.act(() => api.goWeb(this.id, web)); }
  skipWeb(web: string) { return this.act(() => api.skipWeb(this.id, web)); }
  stopWeb(web: string) { return this.act(() => api.stopWeb(this.id, web)); }
  widenWeb(web: string, widen: boolean) { return this.act(() => api.widenWeb(this.id, web, widen)); }
  moreWeb(web: string, more: boolean) { return this.act(() => api.moreWeb(this.id, web, more)); }
  /** M9.3 (255 A): at the limit of the looks at my projects: on, or the answer with what it has seen. */
  moreLooks(look: string, more: boolean) { return this.act(() => api.moreLooks(this.id, look, more)); }
  /** «Pegar el texto»: the box, ready for the page's text, with a line that says so. */
  pasteHere() { this.pasteHint = true; this.focusRequests++; this.changed(); }
  /** The hint of «Pegar el texto», until something is written or pasted. */
  pasteHint = false;

  // ------------------------------------------------------------------ cards

  /** Marked at first, but for the Compositor's phrases that did not reach its bar (257 A), unless there is only one, which has no mark to put. */
  private off(card: AssistantCardDto): Set<string> {
    return this.unmarked.get(card.id) ?? new Set(card.steps.flatMap(s => (s.phrases ?? []).filter((p, _, all) => p.lowScore && all.length > 1).map(p => clipMark(s.id, p.id))));
  }

  isMarked(card: AssistantCardDto, id: string) { return !this.off(card).has(id); }

  /** 256 C: a category's text as it is in its boxes. */
  writtenIn(step: AssistantStepDto): Written { return this.written.get(step.id) ?? writtenOf(step.words!.text); }
  write(step: AssistantStepDto, change: Partial<Written>) {
    this.written.set(step.id, { ...this.writtenIn(step), ...change });
    this.changed();
  }

  mark(card: AssistantCardDto, id: string, on: boolean) {
    const off = this.off(card);
    if (on) off.delete(id); else off.add(id);
    this.unmarked.set(card.id, off);
    this.changed();
  }

  /** The steps left marked, each with its own clips or files left (M7.4): the same clip can be on two of them. One with none left is not done. */
  marked(card: AssistantCardDto) {
    return card.steps.filter(s => this.isMarked(card, s.id))
      .map(s => ({
        step: s.id,
        clips: (s.clips ?? s.phrases)?.filter(c => this.isMarked(card, clipMark(s.id, c.id))).map(c => c.id) ?? null,
        files: s.files?.filter(f => this.isMarked(card, clipMark(s.id, f.id))).map(f => f.id) ?? null,
        text: s.words ? textOf(this.writtenIn(s)) : null,
      }))
      .filter(s => (s.clips === null || s.clips.length > 0) && (s.files === null || s.files.length > 0) && (s.text === null || s.text.definition.length > 0));
  }

  /** «other»: the card's second button, which does it another way (258). */
  run(card: AssistantCardDto, other = false) { return this.act(() => api.runAssistantCard(this.id, card.id, { steps: this.marked(card), other })); }
  /** «Más» (257 A). */
  more(card: AssistantCardDto) { return this.act(() => api.moreOfAssistantCard(this.id, card.id)); }

  dismiss(card: AssistantCardDto) { return this.act(() => api.dismissAssistantCard(this.id, card.id)); }
  undo(step: string) { return this.act(() => api.undoAssistantStep(this.id, step)); }
  stop(step: string) { return this.act(() => api.stopAssistantStep(this.id, step)); }

  // ------------------------------------------------------------------ a template's draft (M6.1)

  /** The text pasted with a question, to read it again. */
  async pastedOf(turn: string): Promise<string> { return (await api.assistantPasted(this.id, turn)).text; }

  /** Changes a row of the draft; why it could not be, for the row to say it. */
  async changeDraft(draft: string, category: string, request: AssistantDraftCategoryRequest): Promise<ApiError | null> { return this.quietly(() => api.changeDraftCategory(this.id, draft, category, request)); }
  async renameDraft(draft: string, name: string): Promise<ApiError | null> { return this.quietly(() => api.renameDraft(this.id, draft, name)); }

  private async quietly(call: () => Promise<AssistantConversationDto>): Promise<ApiError | null> {
    const ticket = ++this.ticket;
    try {
      const talk = await call();
      // Something newer was asked for meanwhile, perhaps read before this change: read again, after it.
      if (ticket === this.ticket) this.apply(talk); else await this.refresh();
      return null;
    } catch (failure) {
      if (failure instanceof ApiError) return failure;
      throw failure;
    }
  }

  writeDraft(draft: string, category: string | null = null, words: string | null = null) { return this.act(() => api.writeDraft(this.id, draft, { category, words })); }
  stopDraft(draft: string) { return this.act(() => api.stopDraft(this.id, draft)); }
  /** What is still being typed in the draft goes in too; a name that cannot be is said where it is, and nothing is created. */
  async createFromDraft(draft: string) {
    const saved = await Promise.all([...this.typing].map(t => t.flush()));
    if (saved.every(Boolean)) await this.act(() => api.createFromDraft(this.id, draft));
  }
  fail(error: ApiError) { this.error = error; this.changed(); }
  /** The fields of the draft being typed in. */
  readonly typing = new Set<Typing>();
  /** The tab closes or hides (D152): what is being typed goes with keepalive, which the browser finishes after the page is gone. */
  leaveDraft(draft: string, category: string, request: AssistantDraftCategoryRequest) { sendKeepalive('PUT', `assistant/conversations/${this.id}/draft/${draft}/categories/${category}`, request); }
  discardDraft(draft: string) { return this.act(() => api.discardDraft(this.id, draft)); }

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
