// N2: the Compositor tab (157 C, 158 A, D212): the project's characters with an inventory, the chosen character's words, «Proponer» and
// «Otras tres» with the local model, ▶ and «A la Biblioteca» of each proposal, and the editor that replaces the proposals («Ajustar», «Escribir
// yo la frase», or «Ajustar en el Compositor» from the Library) with «Montar», the pieces and their takes, the missing words, ▶ «Escuchar» and «A
// la Biblioteca». It lives with the project's page, so what was proposed or written stays while another tab shows, and the Library can
// open the editor. One line or piece plays at a time; leaving the tab stops it.
import { useEffect, useRef, useSyncExternalStore } from 'react';
import { api, ApiError } from '../api';
import { PcmPlayer } from '../audio';
import {
  ErrorCodes, HostEventKinds, type ClipDto, type ComposedLineDto, type ComposedOrigin, type ComposedPieceRef, type ComposedSwapDto, type ComposerDto, type ComposerProgressDto,
  WordKinds, type InventoryDto, type InventoryRunDto, type InventoryWordDto, type WordKindsDto,
} from '../generated/contracts';
import { useConnection, useHostEvents } from '../live';
import { t } from '../i18n';
import { voiceError } from '../voices/text';
import { MontageMaxMs, montageSource, refOf, runMs, takeOf, withinReach, type Edges } from './text';
import { plain } from '../library/text';

export type Editor = {
  /** «Ajustar la frase» (a proposal or a clip of the Library) or «Escribir la frase» (empty). */
  kind: 'adjust' | 'write';
  origin: ComposedOrigin;
  model: string | null;
  text: string;
  line: ComposedLineDto | null;
  /** The text the pieces were montaged from: an edit after «Montar» needs «Montar» again before «A la Biblioteca». */
  montaged: string;
  takes: number[];
  /** D219: each piece's edges moved by hand, or null for its take's own. */
  edges: (Edges | null)[];
  montaging: boolean;
  saving: boolean;
  saved: boolean;
  error: string | null;
};

type Sent = { saving: boolean; saved: boolean; error: string | null };

/** D233 (169 A): the inventory's two tabs and the «Frases» tab's orders. */
export type InventoryTab = 'phrases' | 'words';
export type InventorySort = 'shortest' | 'longest' | 'az' | 'joined';

export class ComposerModel {
  data: ComposerDto | null = null;
  voiceId: string | null = null;
  inventory: InventoryDto | null = null;
  search = '';
  inventoryTab: InventoryTab = 'phrases';
  sort: InventorySort = 'shortest';
  /** «Mostrar también las N palabras que solo dijo en habla seguida» (the «Palabras» tab). */
  showFluent = false;
  /** Where the caret was last in the editor's line: + inserts there (at the end when unknown). */
  caret: number | null = null;
  request = '';
  proposals: ComposedLineDto[] | null = null;
  proposalsModel = '';
  proposing = false;
  proposeError: string | null = null;
  /** D229: the running request as the Host last told it (round, stage, lines so far), and when it was asked here (its clock). */
  live: ComposerProgressDto | null = null;
  liveStarted = 0;
  private liveTicket = 0;
  private liveClock: number | null = null;
  /** The keys of every proposal shown for this request, left out of «Otras tres». */
  private shown: string[] = [];
  readonly sent = new Map<string, Sent>();
  editor: Editor | null = null;
  playingKey: string | null = null;
  visible = false;
  showError: (error: unknown) => void = () => {};
  version = 0;
  private readonly listeners = new Set<() => void>();
  private readonly player = new PcmPlayer();
  private alive = true;
  private refreshing = false;
  private again = false;
  private inventoryTicket = 0;

  constructor(readonly projectId: string) {
    this.player.onEnded = () => this.setPlaying(null);
    this.player.onFailed = failure => {
      this.setPlaying(null);
      const message = voiceError(failure);
      if (this.editor) this.editor = { ...this.editor, error: message };
      else this.proposeError = message;
      this.changed();
    };
  }

  subscribe = (listener: () => void) => { this.listeners.add(listener); return () => { this.listeners.delete(listener); }; };
  snapshot = () => this.version;
  changed = () => { this.version++; this.listeners.forEach(l => l()); };

  activate() { this.alive = true; }
  dispose() { this.alive = false; this.stop(); if (this.liveClock !== null) { window.clearInterval(this.liveClock); this.liveClock = null; } }

  /** The characters with an inventory: the tab's badge. */
  get count() { return this.data?.characters.length ?? 0; }
  get character() { return this.data?.characters.find(c => c.voiceId === this.voiceId) ?? null; }
  get noModel() { return this.data?.blocked === 'noModels'; }
  get canPropose() { return this.voiceId !== null && this.request.trim().length > 0 && !this.noModel && !this.proposing; }

  setVisible(visible: boolean) {
    if (this.visible === visible) return;
    this.visible = visible;
    if (!visible) this.stop();
  }

  async refresh() {
    if (this.refreshing) { this.again = true; return; }
    this.refreshing = true;
    try {
      do {
        this.again = false;
        const data = await api.composer(this.projectId);
        if (!this.alive) return;
        this.data = data;
        // A character that is no longer listed gives way to the first one, through setVoice (its proposals and editor go).
        if (this.voiceId === null || !data.characters.some(c => c.voiceId === this.voiceId)) {
          const first = data.characters[0]?.voiceId ?? null;
          if (first !== null) { this.setVoice(first); continue; }
          this.clearVoice();
        }
        this.changed();
        await this.loadInventory();
      } while (this.again);
    } catch (failure) {
      if (!(failure instanceof ApiError && (failure.code === ErrorCodes.ProjectNotFound || failure.code === ErrorCodes.LibraryRootUnavailable))) this.showError(failure);
    } finally {
      this.refreshing = false;
    }
  }

  private async loadInventory() {
    const voiceId = this.voiceId;
    // D233: the inventory (thousands of runs in a large project) is read again only when its version changes.
    const version = this.character?.version ?? '';
    if (voiceId !== null && this.inventory?.voiceId === voiceId && version !== '' && this.inventory.version === version) return;
    const ticket = ++this.inventoryTicket;
    if (voiceId === null) { this.inventory = null; this.changed(); return; }
    try {
      const inventory = await api.inventory(this.projectId, voiceId);
      if (ticket === this.inventoryTicket) {
        this.inventory = inventory;
        this.changed();
        if (this.inventoryTab === 'words') void this.loadKinds();
      }
    } catch (failure) {
      if (ticket === this.inventoryTicket) this.showError(failure);
    }
  }

  /** No character has an inventory: nothing is shown or kept. */
  private clearVoice() {
    if (this.voiceId === null) return;
    this.stop();
    this.voiceId = null;
    this.inventory = null;
    this.proposals = null;
    this.shown = [];
    this.sent.clear();
    this.editor = null;
    this.proposeError = null;
  }

  setVoice(voiceId: string) {
    if (voiceId === this.voiceId) return;
    this.stop();
    this.voiceId = voiceId;
    this.inventory = null;
    // The proposals and the editor were for the other character's words.
    this.proposals = null;
    this.shown = [];
    this.sent.clear();
    this.editor = null;
    this.proposeError = null;
    this.changed();
    void this.loadInventory();
  }

  setSearch(value: string) { this.search = value; this.changed(); }
  setRequest(value: string) { this.request = value; this.changed(); }
  setInventoryTab(tab: InventoryTab) { this.inventoryTab = tab; this.changed(); if (tab === 'words') void this.loadKinds(); }

  // ------------------------------------------------------------------ D242: the loose words by kind (171 A with colours)

  /** The kinds of the shown character's words, for the inventory's version they were read for. */
  kinds: { voiceId: string; version: string; dto: WordKindsDto } | null = null;
  kindsLoading = false;

  /** Asked when «Palabras» shows: the first time the model tags the words (seconds); after, only words new to the inventory. */
  async loadKinds() {
    const inventory = this.inventory;
    if (!inventory || this.kindsLoading) return;
    const known = this.kinds;
    if (known && known.voiceId === inventory.voiceId && known.version === inventory.version && known.dto.tagged) return;
    this.kindsLoading = true;
    this.changed();
    try {
      const dto = await api.wordKinds(this.projectId, inventory.voiceId);
      if (this.inventory?.voiceId === inventory.voiceId) this.kinds = { voiceId: inventory.voiceId, version: inventory.version, dto };
    } catch {
      // The words stay in one list; the next time «Palabras» shows they are asked again.
    } finally {
      this.kindsLoading = false;
      this.changed();
    }
  }

  /** «Palabras» by kind: nouns, verbs, adjectives, pronouns and others, then the words said only in fluent speech; one untitled list while
   * the kinds are not known. */
  get wordGroups(): { kind: string | null; words: InventoryWordDto[] }[] {
    const words = this.words;
    const kinds = this.kinds && this.kinds.voiceId === this.inventory?.voiceId ? this.kinds.dto.kinds : null;
    if (!kinds) return words.length > 0 ? [{ kind: null, words }] : [];
    const groups = Object.values(WordKinds).map(kind => ({ kind: kind as string | null, words: words.filter(w => w.cuttable && (kinds[w.text] ?? WordKinds.Other) === kind) }));
    groups.push({ kind: 'fluent', words: words.filter(w => !w.cuttable) });
    return groups.filter(g => g.words.length > 0);
  }

  /** «Ordenando las palabras por tipo…» while the model tags them; why they are not sorted when it could not. */
  get kindsNote(): string | null {
    if (this.kindsLoading) return t('Composer.Kinds.Tagging');
    return this.kinds && this.kinds.voiceId === this.inventory?.voiceId && !this.kinds.dto.tagged ? t('Composer.Kinds.Later') : null;
  }
  setSort(sort: InventorySort) { this.sort = sort; this.changed(); }
  /** The switch changes only «Palabras»: turned on, that tab shows. */
  setShowFluent(show: boolean) { this.showFluent = show; if (show) this.inventoryTab = 'words'; this.changed(); }

  private get terms() { return plain(this.search).split(/\s+/).filter(s => s.length > 0); }

  /** D233 (169 A): «Palabras» shows the words cut between pauses, and with «Mostrar también» the ones said only in fluent speech; the
   * search keeps those that contain any of the words searched, ignoring case and accents (the Desktop's ClipText.Plain). */
  get words() {
    const all = (this.inventory?.words ?? []).filter(w => w.cuttable || this.showFluent);
    const terms = this.terms;
    return terms.length === 0 ? all : all.filter(w => { const word = plain(w.text); return terms.some(term => word.includes(term)); });
  }

  /** D233 (169 A): «Frases», the runs the montage can cut, with every word searched, in the order chosen. */
  get phrases(): InventoryRunDto[] {
    // Kept while the inventory, the search and the order are the same: every change of the tab (a ▶ that starts) draws it again.
    const memo = this.phrasesMemo;
    if (memo && memo.inventory === this.inventory && memo.search === this.search && memo.sort === this.sort) return memo.rows;
    const terms = this.terms;
    const all = (this.inventory?.phrases ?? []).filter(p => { const text = plain(p.text); return terms.every(term => text.includes(term)); });
    const rows = this.sort === 'longest' ? [...all].sort((a, b) => runMs(b) - runMs(a) || a.key.localeCompare(b.key))
      : this.sort === 'joined' ? [...all.filter(p => p.join), ...all.filter(p => !p.join)]
      : this.sort === 'az' ? [...all].sort((a, b) => plain(a.text).localeCompare(plain(b.text))) : all;
    this.phrasesMemo = { inventory: this.inventory, search: this.search, sort: this.sort, rows };
    return rows;
  }

  private phrasesMemo: { inventory: InventoryDto | null; search: string; sort: InventorySort; rows: InventoryRunDto[] } | null = null;

  get cuttableCount() { return this.inventory?.words.filter(w => w.cuttable).length ?? 0; }
  get fluentCount() { return (this.inventory?.words.length ?? 0) - this.cuttableCount; }

  /** + of a run or a click on a word: its text in the editor's line at the caret (or at its end), opening «Escribir la frase» when no
   * editor shows. */
  insert(text: string) {
    if (this.voiceId === null) return;
    if (!this.editor) this.write();
    const editor = this.editor!;
    if (editor.montaging) return;
    const at = this.caret === null || this.caret > editor.text.length ? editor.text.length : this.caret;
    const before = editor.text.slice(0, at);
    const after = editor.text.slice(at);
    const lead = before.length > 0 && !/\s$/.test(before) ? ' ' : '';
    const tail = after.length > 0 && !/^\s/.test(after) ? ' ' : '';
    this.caret = before.length + lead.length + text.length;
    this.setText(before + lead + text + tail + after);
  }

  /** ▶ of a run of the inventory. */
  playRun(run: InventoryRunDto) {
    this.play('run:' + run.key, run.join?.pieces ?? [{ itemId: run.itemId, startMs: run.startMs, endMs: run.endMs, key: run.key }], 'Typed', null);
  }

  /** ▶ of a run offered for a missing word. */
  playSwap(swap: ComposedSwapDto) {
    this.play('swap:' + swap.missing + ':' + swap.key, [{ itemId: swap.itemId, startMs: swap.startMs, endMs: swap.endMs, key: swap.key }], 'Typed', null);
  }

  /** D233: «Usar» of a run offered for a missing word: the line with the run in place of the words it says, montaged again. */
  useSwap(swap: ComposedSwapDto) {
    if (!this.editor || this.editor.montaging) return;
    this.caret = null;
    this.setText(swap.line);
    void this.montage();
  }

  // ------------------------------------------------------------------ proposals (157 C)

  /** «Proponer» (a new request) or «Más» (the same one, without what was shown): up to Ajustes' lines per category, which may take a while. */
  async propose(more: boolean) {
    const voiceId = this.voiceId;
    if (voiceId === null || this.proposing || this.request.trim().length === 0) return;
    this.stop();
    if (!more) { this.shown = []; this.sent.clear(); }
    this.proposing = true;
    this.proposeError = null;
    this.editor = null;
    this.live = null;
    this.liveStarted = Date.now();
    // The elapsed time over the console moves every second.
    this.liveClock = window.setInterval(this.changed, 1000);
    this.changed();
    void this.readLive();
    try {
      const answer = await api.propose(this.projectId, voiceId, this.request.trim(), more ? [...this.shown] : null);
      // «Cancelar» in the banner: nothing is shown, as before «Proponer».
      if (this.voiceId !== voiceId || answer.cancelled) return;
      this.proposals = answer.proposals;
      this.proposalsModel = answer.model;
      this.shown.push(...answer.proposals.map(p => p.key));
    } catch (failure) {
      this.proposeError = voiceError(failure);
    } finally {
      this.proposing = false;
      this.endLive();
      this.changed();
    }
  }

  /** D229: the running request's round, stage and lines, read again whenever the Host says it moved; the newest answer wins. */
  async readLive() {
    if (!this.proposing) return;
    const ticket = ++this.liveTicket;
    try {
      const live = await api.composerProgress(this.projectId);
      if (ticket !== this.liveTicket || !this.proposing) return;
      this.live = live.running && live.voiceId === this.voiceId ? live : this.live;
      this.applyBanner(live);
      this.changed();
    } catch {
      // The console is a view of the work: a failed read leaves it as it was, the request's own answer still comes.
    }
  }

  // ------------------------------------------------------------------ the project banner while a request runs

  /** The banner's pill and buttons while a request runs, as an extraction's: the GPU does one thing at a time. */
  banner = { paused: false, round: 0, rounds: 0 };
  bannerBusy = false;

  private applyBanner(live: ComposerProgressDto) {
    if (live.running) this.banner = { paused: live.paused, round: live.round, rounds: live.rounds };
  }

  /** «Pausar», «Reanudar» or «Cancelar» in the banner. */
  async changeRequest(call: (id: string) => Promise<ComposerProgressDto>) {
    if (this.bannerBusy || !this.proposing) return;
    this.bannerBusy = true;
    this.changed();
    try {
      const live = await call(this.projectId);
      this.applyBanner(live);
      if (live.running && live.voiceId === this.voiceId) this.live = live;
    } catch (failure) {
      this.showError(failure);
    } finally {
      this.bannerBusy = false;
      this.changed();
    }
  }

  private endLive() {
    this.banner = { paused: false, round: 0, rounds: 0 };
    this.liveTicket++;
    this.live = null;
    if (this.liveClock !== null) { window.clearInterval(this.liveClock); this.liveClock = null; }
  }

  /** ▶ of a proposal: the line as its best takes join. */
  playLine(line: ComposedLineDto) {
    this.play('line:' + line.key, line.pieces.map(p => refOf(takeOf(p, p.take), p.key)), 'Request', this.proposalsModel);
  }

  /** «A la Biblioteca» of a proposal: pending, without a category; the card then says so. */
  async sendProposal(line: ComposedLineDto) {
    const voiceId = this.voiceId;
    const state = this.sent.get(line.key);
    if (voiceId === null || state?.saving || state?.saved) return;
    this.sent.set(line.key, { saving: true, saved: false, error: null });
    this.changed();
    try {
      await api.saveComposed(this.projectId, { voiceId, pieces: line.pieces.map(p => refOf(takeOf(p, p.take), p.key)), origin: 'Request', model: this.proposalsModel });
      this.sent.set(line.key, { saving: false, saved: true, error: null });
    } catch (failure) {
      this.sent.set(line.key, { saving: false, saved: false, error: voiceError(failure) });
    }
    this.changed();
  }

  // ------------------------------------------------------------------ the editor (158 A)

  private open(editor: Omit<Editor, 'montaging' | 'saving' | 'saved' | 'error' | 'montaged' | 'edges'>, edges: (Edges | null)[] = []) {
    this.stop();
    this.caret = null;
    this.editor = { ...editor, edges, montaged: editor.line ? editor.text.trim() : '', montaging: false, saving: false, saved: false, error: null };
    this.changed();
  }

  /** «Ajustar» of a proposal: its line in the editor. */
  adjust(line: ComposedLineDto) {
    this.open({ kind: 'adjust', origin: 'Request', model: this.proposalsModel, text: line.text, line, takes: line.pieces.map(p => p.take) });
  }

  /** «Escribir yo la frase»: the editor empty. */
  write() { this.open({ kind: 'write', origin: 'Typed', model: null, text: '', line: null, takes: [] }); }

  /** «Ajustar en el Compositor» of a composed clip of the Library: its character and pieces in the editor. */
  adjustClip(clip: ClipDto) {
    if (clip.voiceId === null || !this.data?.characters.some(c => c.voiceId === clip.voiceId)) return;
    this.setVoice(clip.voiceId);
    const pieces = clip.pieces ?? [];
    const typed = clip.origin === 'Typed';
    this.open({
      kind: 'adjust', origin: typed ? 'Typed' : 'Request', model: typed ? null : clip.model, text: clip.text,
      line: { text: clip.text, key: '', pieces, missing: [], score: null, review: null, lowScore: false, swaps: null }, takes: pieces.map(p => p.take),
    }, pieces.map(p => {
      // A piece whose edges were moved in the Library keeps them.
      const take = takeOf(p, p.take);
      return take.startMs === p.startMs && take.endMs === p.endMs ? null : { startMs: p.startMs, endMs: p.endMs };
    }));
  }

  /** «Volver a las propuestas». */
  back() { this.stop(); this.editor = null; this.changed(); }

  setText(text: string) {
    if (!this.editor || this.editor.montaging) return;
    this.editor = { ...this.editor, text, saved: false };
    this.changed();
  }

  /** «Montar»: the line cut again into runs the character said between pauses; the words no run says are listed. */
  async montage() {
    const editor = this.editor;
    const voiceId = this.voiceId;
    if (!editor || voiceId === null || editor.montaging || editor.text.trim().length === 0) return;
    this.stop();
    this.editor = { ...editor, montaging: true, error: null, saved: false };
    this.changed();
    try {
      const line = await api.coverLine(this.projectId, voiceId, editor.text.trim());
      if (this.editor?.text !== editor.text) { if (this.editor) this.editor = { ...this.editor, montaging: false }; return; }
      this.editor = { ...this.editor, line, montaged: editor.text.trim(), takes: line.pieces.map(p => p.take), edges: [], montaging: false };
    } catch (failure) {
      if (this.editor) this.editor = { ...this.editor, montaging: false, error: voiceError(failure) };
    } finally {
      this.changed();
    }
  }

  /** The arrows of a piece choose another take, in the editor only (nothing is stored until «A la Biblioteca»). */
  setTake(index: number, take: number) {
    const editor = this.editor;
    const piece = editor?.line?.pieces[index];
    if (!editor || !piece || take < 0 || take >= piece.takes.length) return;
    this.stop();
    // Another take has its own edges: the ones moved by hand go.
    this.editor = { ...editor, takes: editor.takes.map((t, i) => (i === index ? take : t)), edges: editor.edges.map((e, i) => (i === index ? null : e)), saved: false };
    this.changed();
  }

  /** A piece's edges in the editor: moved by hand, or its chosen take's. */
  edgesOf(index: number): Edges {
    const editor = this.editor;
    const piece = editor?.line?.pieces[index];
    if (!editor || !piece) return { startMs: 0, endMs: 0 };
    const take = takeOf(piece, editor.takes[index] ?? piece.take);
    return editor.edges[index] ?? { startMs: take.startMs, endMs: take.endMs };
  }

  /** «Bordes» in the editor (D219, 162 C): the edges a drag left; only the line's reference moves, nothing is stored until «A la Biblioteca». */
  setEdges(index: number, next: Edges) {
    const editor = this.editor;
    const piece = editor?.line?.pieces[index];
    if (!editor || !piece || editor.saving || editor.montaging) return;
    if (!withinReach(takeOf(piece, editor.takes[index] ?? piece.take), next)) return;
    this.stop();
    const edges = [...editor.edges];
    edges[index] = next;
    this.editor = { ...editor, edges, saved: false };
    this.changed();
  }

  private editorRefs() {
    const editor = this.editor;
    return (editor?.line?.pieces ?? []).map((p, i) => ({ itemId: takeOf(p, editor!.takes[i] ?? p.take).itemId, ...this.edgesOf(i), key: p.key }));
  }

  get canSave() {
    const e = this.editor;
    return e !== null && e.line !== null && e.line.pieces.length > 0 && e.line.missing.length === 0 && !e.saving && !e.montaging && !e.saved
      && e.text.trim() === e.montaged;
  }

  playPiece(index: number) {
    const editor = this.editor;
    const piece = editor?.line?.pieces[index];
    if (!editor || !piece) return;
    this.play(`piece:${index}`, [{ itemId: takeOf(piece, editor.takes[index] ?? piece.take).itemId, ...this.edgesOf(index), key: piece.key }], editor.origin, editor.model);
  }

  /** ▶ of one take in «Recambios». */
  playTake(index: number, take: number) {
    const editor = this.editor;
    const piece = editor?.line?.pieces[index];
    if (!editor || !piece || !piece.takes[take]) return;
    this.play(`take:${index}:${take}`, [refOf(piece.takes[take]!, piece.key)], editor.origin, editor.model);
  }

  /** ▶ «Escuchar»: every piece joined. */
  playEditor() {
    const editor = this.editor;
    if (!editor?.line || editor.line.pieces.length === 0) return;
    this.play('editor', this.editorRefs(), editor.origin, editor.model);
  }

  /** «A la Biblioteca» of the editor: pending, without a category; written lines say «escrita», the others «pedida». */
  async saveEditor() {
    const editor = this.editor;
    const voiceId = this.voiceId;
    if (!editor || voiceId === null || !this.canSave) return;
    this.stop();
    this.editor = { ...editor, saving: true, error: null };
    this.changed();
    try {
      await api.saveComposed(this.projectId, { voiceId, pieces: this.editorRefs(), origin: editor.origin, model: editor.origin === 'Typed' ? null : editor.model });
      if (this.editor) this.editor = { ...this.editor, saving: false, saved: true };
    } catch (failure) {
      if (this.editor) this.editor = { ...this.editor, saving: false, error: voiceError(failure) };
    } finally {
      this.changed();
    }
  }

  // ------------------------------------------------------------------ playback

  isPlaying(key: string) { return this.playingKey === key; }

  private play(key: string, pieces: ComposedPieceRef[], origin: ComposedOrigin, model: string | null) {
    const voiceId = this.voiceId;
    if (this.playingKey === key) { this.stop(); return; }
    if (voiceId === null || pieces.length === 0) return;
    this.stop();
    this.setPlaying(key);
    this.player.play(montageSource(this.projectId, { voiceId, pieces, origin, model }), 0, MontageMaxMs);
  }

  stop() { this.player.stop(); this.setPlaying(null); }

  /** How far what plays now has played, in its own milliseconds (a piece's montage starts at 0): «Bordes» moves its playhead by it. */
  get playedMs() { return this.player.positionMs; }

  private setPlaying(key: string | null) {
    if (this.playingKey === key) return;
    this.playingKey = key;
    this.changed();
  }
}

/** The project's Compositor, read whatever tab shows (it gives the tab its badge). */
export function useProjectComposer(projectId: string, composerTab: boolean, showError: (error: unknown) => void): ComposerModel {
  const { generation } = useConnection();
  const holder = useRef<ComposerModel | null>(null);
  if (holder.current === null || holder.current.projectId !== projectId) holder.current = new ComposerModel(projectId);
  const model = holder.current;
  model.showError = showError;
  useSyncExternalStore(model.subscribe, model.snapshot);
  useEffect(() => { model.activate(); return () => model.dispose(); }, [model]);
  useEffect(() => { void model.refresh(); }, [model, generation]);
  useEffect(() => {
    model.setVisible(composerTab);
    if (composerTab) void model.refresh();
  }, [model, composerTab]);
  const mine = (event: { data: Record<string, string> }) => event.data.project === projectId;
  // The inventory follows the recognized phrases: voices, sources and the extraction change it; the models change «Proponer».
  useHostEvents([HostEventKinds.VoicesChanged, HostEventKinds.SourcesChanged, HostEventKinds.ExtractionChanged], event => { if (mine(event)) void model.refresh(); });
  // D229: a running request's live console.
  useHostEvents([HostEventKinds.ComposerProgress], event => { if (mine(event)) void model.readLive(); });
  useHostEvents([HostEventKinds.ModelsChanged, HostEventKinds.SettingsChanged, HostEventKinds.ProjectsChanged], () => { void model.refresh(); });
  return model;
}
