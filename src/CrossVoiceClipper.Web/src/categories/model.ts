// L3.1: the Categories page (screen 31 A, D73, D74, D83) as the Desktop's CategoriesPageViewModel and CategoryEditorViewModel,
// one to one: templates, the selected template's categories as one list of chips with a search, and the selected category's
// editor. Every template is edited, built-in ones are not renamed or deleted (D72); every edit saves itself after a short pause,
// sending only the fields that changed, and reaches the projects that use the template at once (D83). The browser adds one
// thing (D152): a pending edit is also sent when the tab closes or hides (flushOnLeave).
import { useSyncExternalStore } from 'react';
import { api, ApiError, sendKeepalive } from '../api';
import {
  CategoryKinds, ErrorCodes, type CategoryDto, type CategorySuggestionDto, type CategorySuggestionsDto, type CategoryTextDto,
  type CategoryUpdateRequest, type TemplateDetailDto, type TemplateSummaryDto,
} from '../generated/contracts';
import { errorHelp, errorTitle, language, plural, t, tf } from '../i18n';
import type { ConfirmRequest } from '../confirm';
import { AllSoundGroups, categoryText, fold } from './display';

/** Something the React side re-renders on: each change moves the version on. */
class Observable {
  #listeners = new Set<() => void>();
  #version = 0;
  subscribe = (listener: () => void) => { this.#listeners.add(listener); return () => { this.#listeners.delete(listener); }; };
  version = () => this.#version;
  protected changed() {
    this.#version++;
    this.#listeners.forEach(listener => listener());
  }
}

export function useObservable(model: Observable | null): void {
  useSyncExternalStore(model?.subscribe ?? noSubscribe, model?.version ?? zero);
}
const noSubscribe = () => () => {};
const zero = () => 0;

export type Shell = { showError: (error: unknown) => void; confirm: (request: ConfirmRequest) => Promise<boolean> };

function message(error: unknown): string {
  const code = error instanceof ApiError ? error.code : ErrorCodes.Unexpected;
  const args = error instanceof ApiError ? error.args : {};
  return errorTitle(code, args) + '. ' + errorHelp(code, args);
}

/** What a category had before «Usar», so «Deshacer» puts it back (D73). */
type SuggestionUndo = { name: string; kind: string; sounds: readonly string[]; text: CategoryTextDto };

export class CategoriesModel extends Observable {
  readonly shell: Shell;
  templates: TemplateSummaryDto[] = [];
  selectedId: string | null = null;
  detail: TemplateDetailDto | null = null;
  selectedChipId: string | null = null;
  editor: CategoryEditor | null = null;
  error: string | null = null;
  suggestions: CategorySuggestionsDto | null = null;
  #query = '';
  /** Keyed by template and category: copies keep category ids. */
  readonly #undo = new Map<string, SuggestionUndo>();
  readonly #reopened = new Set<string>();
  readonly #removing = new Set<string>();
  #lastRemoval = 0;
  #loading = 0;

  constructor(shell: Shell) {
    super();
    this.shell = shell;
  }

  // ------------------------------------------------------------------ the list and the chips

  get query() { return this.#query; }
  set query(value: string) { this.#query = value; this.changed(); }
  get hasQuery() { return this.#query.trim().length > 0; }

  /** The template's categories in one list, in template order (D74), filtered by name. */
  get chips(): CategoryDto[] {
    const query = fold(this.#query.trim());
    return (this.detail?.categories ?? []).filter(c => query.length === 0 || fold(c.name).includes(query));
  }

  get noMatch() { return this.hasQuery && this.chips.length === 0; }

  /** «24 categorías», or «3 de 24» while searching. */
  get countText() {
    const total = this.detail?.categories.length ?? 0;
    return this.hasQuery ? tf('Templates.Categories.Filtered', { shown: this.chips.length, count: total }) : plural('Templates.Categories.Count', total);
  }

  get selected() { return this.templates.find(x => x.id === this.selectedId) ?? null; }
  get isEmpty() { return this.detail !== null && this.detail.categories.length === 0; }
  /** Only user templates are renamed or deleted (D72). */
  get canManage() { return this.detail !== null && !this.detail.summary.builtIn; }

  /** «Viene con Clipper · La usan 2 proyectos, que siguen cada cambio». */
  get subtitle() {
    const s = this.detail?.summary;
    if (!s) return '';
    const parts: string[] = [];
    if (s.builtIn) parts.push(t('Templates.Subtitle.BuiltInShort'));
    if (s.basedOn) parts.push(tf('Templates.Subtitle.BasedOn', { name: s.basedOn }));
    parts.push(s.projectCount === 0 ? t('Templates.Subtitle.NoProjects') : plural('Templates.Subtitle.Projects', s.projectCount));
    return parts.join(' · ');
  }

  setError(value: string | null) { this.error = value; this.changed(); }

  async refresh(select?: string | null) {
    try {
      // The suggestions are a help: without them the page still works and tries again at the next refresh (review of L3.1).
      if (this.suggestions === null) {
        try { this.suggestions = await api.suggestions(); } catch { /* the next refresh */ }
      }
      const list = await api.templates();
      this.templates = list;
      // One asked for that is no longer there, such as an undone draft's, is not shown.
      const id = list.find(x => x.id === select)?.id ?? (list.some(x => x.id === this.selectedId) ? this.selectedId : null) ?? list[0]?.id ?? null;
      this.selectedId = id;
      await this.#loadDetail(id, this.selectedChipId);
    } catch (error) {
      this.shell.showError(error);
    }
  }

  /** A click in the template list. */
  async select(id: string) {
    if (id === this.selectedId) return;
    this.selectedId = id;
    this.changed();
    await this.#loadDetail(id, null);
  }

  async #loadDetail(id: string | null, keep: string | null) {
    const ticket = ++this.#loading;
    if (id === null) {
      this.detail = null;
      this.#setEditor(null);
      this.selectedChipId = null;
      this.changed();
      return;
    }
    try {
      const detail = await api.template(id);
      // A later selection wins over an older answer.
      if (ticket !== this.#loading || this.selectedId !== id) return;
      this.showDetail(detail, keep);
    } catch (error) {
      this.shell.showError(error);
    }
  }

  /** Shows a template's categories; the chip with <keep> stays selected, and its editor keeps what the user is typing. */
  showDetail(detail: TemplateDetailDto, keep: string | null) {
    // Whatever is shown now is newer than a template read still on its way (review of L3.1).
    this.#loading++;
    const sameTemplate = this.detail?.summary.id === detail.summary.id;
    this.detail = detail;
    this.error = null;
    if (!sameTemplate) this.#query = '';
    const all = detail.categories;
    const target = all.find(c => c.id === keep) ?? (sameTemplate ? null : all[0] ?? null);
    if (target && this.editor && this.editor.categoryId === target.id && sameTemplate) {
      // Keep the editor (and what is being typed); only its lists follow. An editor with nothing pending shows what was saved,
      // by this tab or another one (D152 point 3).
      this.selectedChipId = target.id;
      this.editor.adopt(target);
    } else {
      const chosen = target ?? all[0] ?? null;
      this.selectedChipId = chosen?.id ?? null;
      this.#setEditor(chosen ? new CategoryEditor(this, detail, chosen) : null);
    }
    this.changed();
  }

  /** A chip was clicked. */
  selectChip(id: string) {
    if (this.selectedChipId === id || !this.detail) return;
    const category = this.detail.categories.find(c => c.id === id);
    if (!category) return;
    this.selectedChipId = id;
    this.#setEditor(new CategoryEditor(this, this.detail, category));
    this.changed();
  }

  #setEditor(editor: CategoryEditor | null) {
    const previous = this.editor;
    this.editor = editor;
    previous?.flush();
    previous?.dispose();
  }

  /** Called by the editor after it saved a change. */
  onSaved(detail: TemplateDetailDto) { this.showDetail(detail, this.editor?.categoryId ?? null); }

  /** The list's counts, without reloading the selected template. */
  async refreshList() {
    try {
      this.templates = await api.templates();
      if (!this.templates.some(x => x.id === this.selectedId)) this.selectedId = this.templates[0]?.id ?? null;
      this.changed();
    } catch { /* the next refresh shows it */ }
  }

  /** Another tab or the Host changed the templates (templates.changed): the list follows and the shown template is read again,
   * keeping what this tab's editor is typing (D152 point 3). */
  async followChange() {
    await this.refreshList();
    if (this.selectedId === this.detail?.summary.id || this.detail === null) await this.#loadDetail(this.selectedId, this.selectedChipId);
    else await this.#loadDetail(this.selectedId, null);
  }

  /** The language changed: a new editor shows the built-in texts in the new language. */
  relanguage() {
    if (!this.detail) { this.changed(); return; }
    const keep = this.selectedChipId;
    this.#setEditor(null);
    this.selectedChipId = null;
    this.showDetail(this.detail, keep);
  }

  // ------------------------------------------------------------------ template actions

  async deleteTemplate() {
    if (this.editor) await this.editor.flushAsync();
    const s = this.detail?.summary;
    if (!s) return;
    const text = s.projectCount === 0 ? t('Templates.DeleteDialog.NoProjects') : plural('Templates.DeleteDialog.Projects', s.projectCount);
    const done = await this.shell.confirm({
      caption: t('Templates.DeleteDialog.Caption'), question: tf('Templates.DeleteDialog.Question', { name: s.name }), consequence: text,
      action: t('Templates.DeleteDialog.Action'), danger: true, run: () => api.deleteTemplate(s.id),
    });
    if (done) await this.refresh(this.templates.find(x => x.id !== s.id)?.id ?? null);
  }

  /** Right after a removal the chips move, so a double click's second click would land on the next chip's «x»: clicks within half
   * a second of a removal are ignored. */
  get justRemoved() { return Date.now() - this.#lastRemoval < 500; }

  /** Removes a category after a confirmation: it cannot be undone, and the projects that use the template stop looking for it
   * (D83). What is being typed lands first; a cancelled removal lets the editor save again. */
  async removeCategory(categoryId: string) {
    const detail = this.detail;
    if (!detail || this.justRemoved) return;
    // A second click while the first removal runs does nothing.
    if (this.#removing.has(categoryId)) return;
    this.#removing.add(categoryId);
    const editor = this.editor;
    const own = editor?.categoryId === categoryId;
    let removed: TemplateDetailDto | null = null;
    try {
      if (editor) {
        if (own) await editor.freeze();
        else await editor.flushAsync();
      }
      const shown = this.detail?.summary.id === detail.summary.id ? this.detail : detail;
      const category = shown.categories.find(c => c.id === categoryId);
      if (!category) return;
      // The count is read again, so a project copied into the library since counts before an irreversible removal.
      let projects = shown.summary.projectCount;
      try {
        await api.projects();
        projects = (await api.template(detail.summary.id)).summary.projectCount;
      } catch { /* the shown count */ }
      const text = projects === 0 ? t('Templates.RemoveDialog.NoProjects') : plural('Templates.RemoveDialog.Projects', projects);
      const done = await this.shell.confirm({
        caption: t('Templates.RemoveDialog.Caption'), question: tf('Templates.RemoveDialog.Question', { name: category.name }), consequence: text,
        action: t('Templates.RemoveDialog.Action'), danger: true, run: async () => { removed = await api.removeCategory(detail.summary.id, categoryId); },
      });
      if (!done || removed === null) return;
      this.#lastRemoval = Date.now();
      if (this.detail?.summary.id === detail.summary.id) {
        if (own) this.#replaceEditor(removed, null);
        else this.showDetail(removed, this.selectedChipId);
      }
      await this.refreshList();
    } finally {
      this.#removing.delete(categoryId);
      if (own && removed === null) editor?.thaw();
    }
  }

  async builtInChoice(accept: boolean) {
    const detail = this.detail;
    if (!detail) return;
    const editor = this.editor;
    if (!accept) {
      // «Mantener la mía» changes no content: the editor stays.
      if (editor) await editor.flushAsync();
      try {
        this.showDetail(await api.keepBuiltInEdits(detail.summary.id), this.selectedChipId);
        await this.refreshList();
      } catch (error) { this.shell.showError(error); }
      return;
    }
    // Clipper's version replaces the content: nothing typed may land after it.
    if (editor) await editor.freeze();
    let updated: TemplateDetailDto | null = null;
    try {
      const latest = this.detail;
      if (!latest || latest.summary.id !== detail.summary.id) return;
      await this.shell.confirm({
        caption: tf('Templates.BuiltInUpdate.ConfirmCaption', { name: latest.summary.name }), question: t('Templates.BuiltInUpdate.ConfirmQuestion'),
        consequence: t('Templates.BuiltInUpdate.ConfirmText'), action: t('Templates.BuiltInUpdate.Accept'), danger: true,
        run: async () => { updated = await api.acceptBuiltInUpdate(latest.summary.id); },
      });
      if (updated === null) return;
      this.#forgetSuggestions(latest.summary.id);
      this.#replaceEditor(updated, this.selectedChipId);
    } finally {
      if (updated === null) editor?.thaw();
    }
    await this.refreshList();
  }

  // ------------------------------------------------------------------ suggestions (D73)

  #key(template: string, category: string) { return template + '\u0000' + category; }
  hasSuggestionUndo(template: string, category: string) { return this.#undo.has(this.#key(template, category)); }
  /** The category was edited after «Usar»: «Deshacer» would now undo those edits too, in every project, so it goes. */
  editedAfterSuggestion(template: string, category: string) { this.#undo.delete(this.#key(template, category)); }
  suggestionsReopened(template: string, category: string) { return this.#reopened.has(this.#key(template, category)); }

  #forgetSuggestions(template: string) {
    for (const key of [...this.#undo.keys()]) if (key.startsWith(template + '\u0000')) this.#undo.delete(key);
    for (const key of [...this.#reopened]) if (key.startsWith(template + '\u0000')) this.#reopened.delete(key);
  }

  async applySuggestion(editor: CategoryEditor, suggestion: CategorySuggestionDto) {
    const detail = this.detail;
    if (!detail) return;
    await editor.freeze();
    let replaced = false;
    try {
      const shown = this.detail?.summary.id === detail.summary.id ? this.detail : detail;
      const current = shown.categories.find(c => c.id === editor.categoryId);
      const updated = await api.applySuggestion(detail.summary.id, editor.categoryId, suggestion.id);
      if (current) this.#undo.set(this.#key(detail.summary.id, editor.categoryId), { name: current.name, kind: current.kind, sounds: current.soundGroups, text: categoryText(current) });
      replaced = true;
      if (this.detail?.summary.id === detail.summary.id) this.#replaceEditor(updated, editor.categoryId);
      await this.refreshList();
    } catch (error) {
      this.setError(message(error));
    } finally {
      if (!replaced) editor.thaw();
    }
  }

  async undoSuggestion(editor: CategoryEditor) {
    const detail = this.detail;
    const key = detail ? this.#key(detail.summary.id, editor.categoryId) : '';
    const previous = this.#undo.get(key);
    if (!detail || !previous) return;
    await editor.freeze();
    let replaced = false;
    try {
      const updated = await api.updateCategory(detail.summary.id, editor.categoryId, {
        name: previous.name, group: null, kind: previous.kind, soundGroups: [...previous.sounds], definition: previous.text.definition,
        examples: previous.text.examples, exclude: previous.text.exclude, language: language(), multiSentence: null,
      });
      // Removed only once it worked, so a refused undo can be tried again.
      this.#undo.delete(key);
      this.#reopened.add(key);
      replaced = true;
      if (this.detail?.summary.id === detail.summary.id) this.#replaceEditor(updated, editor.categoryId);
      await this.refreshList();
    } catch (error) {
      this.setError(message(error));
    } finally {
      if (!replaced) editor.thaw();
    }
  }

  /** Shows a template with a new editor for <categoryId>, so the fields show what the Engine stored. */
  #replaceEditor(detail: TemplateDetailDto, categoryId: string | null) {
    this.#setEditor(null);
    this.selectedChipId = null;
    this.showDetail(detail, categoryId);
  }

  /** The tab closes or reloads: what is pending is sent with keepalive. */
  flushOnLeave() { this.editor?.flushOnLeave(); }
  /** The tab only hides: what is pending is saved now, in the editor's chain, its failures shown (review of L3.1). */
  flushOnHide() { this.editor?.flush(); }
  dispose() { this.editor?.flush(); this.editor?.dispose(); }

  /** For the editor's notifications. */
  touch() { this.changed(); }
}

let exampleKey = 0;
export type ExampleItem = { key: number; text: string };

/** The category editor (31 A). Every change saves itself after a 600 ms pause, sending only the fields that changed, so a refused
 * name never blocks the definition (D70), and reaches the projects that use the template at once (D83). */
export class CategoryEditor {
  readonly page: CategoriesModel;
  readonly templateId: string;
  readonly categoryId: string;
  #chipName: string;
  name: string;
  kind: string;
  multi: boolean;
  definition: string;
  exclude: string;
  examples: ExampleItem[];
  sounds: Set<string>;
  nameError: string | null = null;
  #nameDirty = false; #kindDirty = false; #soundsDirty = false; #textDirty = false; #multiDirty = false;
  #frozen = false;
  #timer: number | null = null;
  #chain: Promise<void> = Promise.resolve();
  #disposed = false;
  readonly offersSuggestions: boolean;
  suggestionQuery = '';
  suggestionGroup: string | null = null;

  constructor(page: CategoriesModel, detail: TemplateDetailDto, category: CategoryDto) {
    this.page = page;
    this.templateId = detail.summary.id;
    this.categoryId = category.id;
    this.#chipName = category.name;
    this.name = category.name;
    this.kind = category.kind;
    this.multi = category.multiSentence ?? false;
    const text = categoryText(category);
    this.definition = text.definition;
    this.exclude = text.exclude;
    this.examples = text.examples.map(e => ({ key: ++exampleKey, text: e }));
    this.sounds = new Set(category.soundGroups);
    this.offersSuggestions = page.suggestions !== null && !page.hasSuggestionUndo(this.templateId, category.id)
      && (this.definition.trim().length === 0 || page.suggestionsReopened(this.templateId, category.id));
  }

  get title() { return this.name.trim().length > 0 ? this.name : this.#chipName; }
  get showsSounds() { return this.kind !== CategoryKinds.Speech; }
  /** D114: «Puede ocupar varias oraciones», for categories of words. */
  get showsMultiSentence() { return this.kind !== CategoryKinds.Sound; }
  get hasSuggestionUndo() { return this.page.hasSuggestionUndo(this.templateId, this.categoryId); }

  /** The suggestions that match the search and the group, without the ones the template already has («sin duplicados»). */
  get suggestionRows(): CategorySuggestionDto[] {
    const all = this.page.suggestions;
    if (!all) return [];
    const taken = new Set((this.page.detail?.categories ?? []).filter(c => c.id !== this.categoryId).map(c => fold(c.name)));
    const query = fold(this.suggestionQuery.trim());
    return all.suggestions.filter(s => {
      if (this.suggestionGroup !== null && s.group !== this.suggestionGroup) return false;
      if (taken.has(fold(s.name)) || s.aliases.some(a => taken.has(fold(a)))) return false;
      if (query.length > 0 && !fold(s.name).includes(query) && !Object.values(s.label).some(l => fold(l).includes(query)) && !s.aliases.some(a => fold(a).includes(query))) return false;
      return true;
    });
  }

  // ------------------------------------------------------------------ edits

  setName(value: string) { this.name = value; this.nameError = null; this.#nameDirty = true; this.#schedule(); }
  setKind(kind: string) {
    if (this.kind === kind) return;
    this.kind = kind;
    this.#kindDirty = true;
    this.#schedule();
  }
  setMulti(value: boolean) { this.multi = value; this.#multiDirty = true; this.#schedule(); }
  setDefinition(value: string) { this.definition = value; this.#textDirty = true; this.#schedule(); }
  setExclude(value: string) { this.exclude = value; this.#textDirty = true; this.#schedule(); }
  setExample(key: number, text: string) { this.examples = this.examples.map(e => e.key === key ? { key, text } : e); this.#textDirty = true; this.#schedule(); }
  addExample() { this.examples = [...this.examples, { key: ++exampleKey, text: '' }]; this.#textDirty = true; this.#schedule(); }
  removeExample(key: number) { this.examples = this.examples.filter(e => e.key !== key); this.#textDirty = true; this.#schedule(); }
  toggleSound(group: string) {
    const next = new Set(this.sounds);
    if (next.has(group)) next.delete(group); else next.add(group);
    this.sounds = next;
    this.#soundsDirty = true;
    this.#schedule();
  }
  setSuggestionQuery(value: string) { this.suggestionQuery = value; this.page.touch(); }
  setSuggestionGroup(value: string | null) { this.suggestionGroup = value; this.page.touch(); }

  // ------------------------------------------------------------------ saving

  get #dirty() { return this.#nameDirty || this.#kindDirty || this.#soundsDirty || this.#textDirty || this.#multiDirty; }

  #schedule() {
    this.page.touch();
    if (this.#frozen || this.#disposed) return;
    if (this.#timer !== null) window.clearTimeout(this.#timer);
    this.#timer = window.setTimeout(() => { this.#timer = null; void this.#save(); }, 600);
  }

  #stop() {
    if (this.#timer !== null) window.clearTimeout(this.#timer);
    this.#timer = null;
  }

  /** Saves what is pending, then saves nothing more: an action is about to replace this category's content, and a late save must
   * not land after it. thaw() undoes it when the action fails or is cancelled. */
  async freeze() {
    await this.flushAsync();
    this.#frozen = true;
    this.#stop();
  }

  thaw() {
    this.#frozen = false;
    if (this.#dirty) this.#schedule();
  }

  /** Saves what is pending at once: before another category or template is shown. */
  flush() {
    if (this.#timer === null) return;
    this.#stop();
    void this.#save();
  }

  /** Saves what is pending and waits until every save has landed. */
  flushAsync(): Promise<void> {
    this.#stop();
    return this.#save();
  }

  /** The tab closes or reloads (D152 point 2): what is dirty goes with keepalive, which the browser finishes after the page is gone;
   * its answer is not read (a refused name is lost with the page). A tab that only hides saves through the chain (flush). */
  flushOnLeave() {
    if (!this.#dirty || this.#frozen) return;
    this.#stop();
    this.page.editedAfterSuggestion(this.templateId, this.categoryId);
    sendKeepalive('PUT', `templates/${encodeURIComponent(this.templateId)}/categories/${encodeURIComponent(this.categoryId)}`, this.#request());
    this.#nameDirty = this.#kindDirty = this.#soundsDirty = this.#textDirty = this.#multiDirty = false;
  }

  dispose() { this.#disposed = true; this.#stop(); }

  /** The page refreshed: what the user is typing stays; with nothing pending, the fields show the stored category (another tab's
   * edit included). The suggestions stay as they were, so the layout does not move. */
  adopt(category: CategoryDto) {
    if (this.#dirty || this.#frozen || this.#timer !== null) return;
    // The Engine trims what it stores: a field equal to it but for its spaces keeps what is typed (a trailing space mid-sentence).
    const keep = (typed: string, stored: string) => typed.trim() === stored ? typed : stored;
    this.#chipName = category.name;
    this.name = keep(this.name, category.name);
    this.kind = category.kind;
    this.multi = category.multiSentence ?? false;
    const text = categoryText(category);
    this.definition = keep(this.definition, text.definition);
    this.exclude = keep(this.exclude, text.exclude);
    // Blank rows are never stored: an example row just added (still empty) stays.
    const filled = this.examples.map(e => e.text.trim()).filter(e => e.length > 0);
    const same = filled.length === text.examples.length && filled.every((e, i) => e === text.examples[i]);
    if (!same) this.examples = text.examples.map(e => ({ key: ++exampleKey, text: e }));
    this.sounds = new Set(category.soundGroups);
  }

  /** Saves run one after another, each sending what is dirty when it starts, so an older text never lands after a newer one. */
  #save(): Promise<void> {
    this.#chain = this.#chain.catch(() => {}).then(() => this.#saveOnce());
    return this.#chain;
  }

  get #isCurrent() { return this.page.editor === this && this.page.detail?.summary.id === this.templateId; }

  #deliver(detail: TemplateDetailDto) {
    if (this.#isCurrent) this.page.onSaved(detail);
    void this.page.refreshList();
  }

  #report(error: unknown) {
    if (error instanceof ApiError && error.code === ErrorCodes.HostUnreachable) this.page.shell.showError(error);
    else this.page.setError(message(error));
  }

  #request(): CategoryUpdateRequest {
    return {
      name: this.#nameDirty ? this.name : null,
      group: null,
      kind: this.#kindDirty ? this.kind : null,
      soundGroups: this.#soundsDirty || (this.#kindDirty && this.kind !== CategoryKinds.Speech) ? AllSoundGroups.filter(g => this.sounds.has(g)) : null,
      definition: this.#textDirty ? this.definition : null,
      examples: this.#textDirty ? this.examples.map(e => e.text).filter(e => e.trim().length > 0) : null,
      exclude: this.#textDirty ? this.exclude : null,
      language: language(),
      multiSentence: this.#multiDirty ? this.multi : null,
    };
  }

  async #saveOnce() {
    if (!this.#dirty || this.#frozen) return;
    const request = this.#request();
    const [name, kind, sounds, text, multi] = [this.#nameDirty, this.#kindDirty, this.#soundsDirty, this.#textDirty, this.#multiDirty];
    this.#nameDirty = this.#kindDirty = this.#soundsDirty = this.#textDirty = this.#multiDirty = false;
    this.page.editedAfterSuggestion(this.templateId, this.categoryId);
    try {
      this.#deliver(await api.updateCategory(this.templateId, this.categoryId, request));
    } catch (error) {
      const nameCode = error instanceof ApiError && ([ErrorCodes.CategoryNameEmpty, ErrorCodes.CategoryNameTaken, ErrorCodes.CategoryNameInvalid, ErrorCodes.CategoryNameTooLong] as string[]).includes(error.code);
      if (nameCode && name) {
        // The name stays as typed and is tried again with the next change; the rest is saved.
        const failure = error as ApiError;
        if (this.#isCurrent) {
          this.nameError = errorHelp(failure.code, failure.args);
          this.#nameDirty = true;
          this.page.touch();
        } else this.#report(error);
        if (kind || sounds || text || multi) {
          try {
            this.#deliver(await api.updateCategory(this.templateId, this.categoryId, { ...request, name: null }));
          } catch (other) {
            this.#kindDirty ||= kind; this.#soundsDirty ||= sounds; this.#textDirty ||= text; this.#multiDirty ||= multi;
            this.#report(other);
          }
        }
      } else {
        // Changes typed during the request stay dirty too.
        this.#nameDirty ||= name; this.#kindDirty ||= kind; this.#soundsDirty ||= sounds; this.#textDirty ||= text; this.#multiDirty ||= multi;
        this.#report(error);
      }
    }
  }
}
