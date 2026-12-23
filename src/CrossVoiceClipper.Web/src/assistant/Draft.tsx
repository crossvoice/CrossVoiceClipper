// M6.1 (D255, D267): a template's draft in the conversation. 197 A: a row for each category, with its mark; 207: the rows fill one by one while the model writes them;
// 208 A: a row unfolds where it is to change its name, kind and texts, or to have it written again; 210: what is worth a look, and what is left to write. It is a
// template only with «Crear plantilla».
import { useContext, useEffect, useReducer, useRef, useState, type ReactNode } from 'react';
import type { ApiError } from '../api';
import { AllSoundGroups, soundName } from '../categories/display';
import { Bar, Button } from '../components';
import { CategoryKinds, ErrorCodes, type AssistantDraftCategoryDto, type AssistantDraftDto, type AssistantDraftPageDto, type CategoryUpdateRequest } from '../generated/contracts';
import { errorHelp, errorTitle, has, number, plural, t, tf } from '../i18n';
import { Icon } from '../icons';
import type { AssistantModel, Typing } from './model';
import { Stay, spoken } from './spoken';
import { plainText, say } from './text';

export const Draft = spoken(({ model, draft }: { model: AssistantModel; draft: AssistantDraftDto }): ReactNode => {
  const stay = useContext(Stay);
  const [open, setOpen] = useState<string | null>(null);
  const marked = draft.categories.filter(c => c.on).length;
  const looks = draft.categories.filter(c => c.looks.length > 0).length;
  const left = !draft.writing && draft.left > 0;
  useEffect(() => {
    const leave = () => model.typing.forEach(t => t.leave?.());
    const hide = () => { if (document.visibilityState === 'hidden') model.typing.forEach(t => void t.flush()); };
    window.addEventListener('pagehide', leave);
    document.addEventListener('visibilitychange', hide);
    return () => { window.removeEventListener('pagehide', leave); document.removeEventListener('visibilitychange', hide); };
  }, [model]);
  return (
    <div className="assistant-card ask draft" data-testid="AssistantDraft" data-writing={draft.writing} data-name={draft.name}>
      <div className="ct">
        <Icon name="tag" size={17} color="var(--accent)" />
        <Name model={model} draft={draft} />
        <span className="pill warn">{t('Assistant.Draft.Tag')}</span>
        <span className="grow" />
        <span className="small secondary" data-testid="AssistantDraftMarked">{tf('Assistant.Draft.Marked', { on: number(marked), total: number(draft.categories.length) })}{looks > 0 && ' · ' + plural('Assistant.Draft.Looks', looks)}</span>
      </div>
      {draft.writing && (
        <div className="writing" role="status" data-testid="AssistantDraftWriting">
          <span className="spinner" /><span className="grow">{tf('Assistant.Draft.Writing', { at: number(Math.min(draft.done + 1, draft.total)), total: number(draft.total) })}</span>
          <button type="button" className="link-button" onClick={() => void model.stopDraft(draft.id)} data-testid="AssistantDraftStop">{t('Assistant.Draft.Stop')}</button>
          <div className="step-bar"><Bar value={draft.total === 0 ? 0 : 100 * draft.done / draft.total} /></div>
        </div>
      )}
      {draft.errorReason && <div className="cs error-text" role="alert" data-testid="AssistantDraftError">{t(has(`Assistant.Draft.Stopped.${draft.errorReason}`) ? `Assistant.Draft.Stopped.${draft.errorReason}` : 'Assistant.Draft.Stopped.other')}</div>}
      <div className="draft-rows" aria-live="off" data-testid="AssistantDraftRows">
        {draft.categories.map(c => (
          <Row key={c.id} model={model} draft={draft} category={c} open={open === c.id} onToggle={() => { stay(); setOpen(open === c.id ? null : c.id); }} />
        ))}
      </div>
      {draft.notes.map((note, i) => <div key={i} className="cn" data-testid="AssistantDraftNote">{say(note)}</div>)}
      {draft.pages && draft.pages.length > 0 && <Pages pages={draft.pages} />}
      <div className="buttons">
        <Button kind="compact" onClick={() => void model.discardDraft(draft.id)} testId="AssistantDraftDiscard">{t('Assistant.Draft.Discard')}</Button>
        <Button kind={left ? 'compact' : 'compact primary'} disabled={draft.writing || draft.ready === 0} onClick={() => void model.createFromDraft(draft.id)} testId="AssistantDraftCreate">
          {draft.ready > 0 && !draft.writing ? tf('Assistant.Draft.CreateWith', { count: number(draft.ready) }) : t('Assistant.Draft.Create')}
        </Button>
        {left && <Button kind="compact primary" onClick={() => void model.writeDraft(draft.id)} testId="AssistantDraftWriteLeft">{plural('Assistant.Draft.WriteLeft', draft.left)}</Button>}
      </div>
    </div>
  );
});

const saying = (error: ApiError) => `${errorTitle(error.code, error.args)}. ${errorHelp(error.code, error.args)}`;

/** The template's name, changed where it is. */
const Name = spoken(({ model, draft }: { model: AssistantModel; draft: AssistantDraftDto }): ReactNode => {
  const [typed, setTyped] = useState<string | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const save = async () => {
    if (typed === null) return true;
    if (typed.trim() === draft.name) { setTyped(null); setError(null); return true; }
    const failed = await model.renameDraft(draft.id, typed);
    setError(failed);
    if (!failed) setTyped(null);
    return failed === null;
  };
  const latest = useRef(save);
  latest.current = save;
  useEffect(() => {
    const typing = { flush: () => latest.current() };
    model.typing.add(typing);
    return () => { model.typing.delete(typing); };
  }, [model]);
  if (typed === null) return (
    <button type="button" className="draft-name" onClick={() => setTyped(draft.name)} title={t('Assistant.Draft.Rename')} data-testid="AssistantDraftName"><b>{draft.name}</b><Icon name="pencil" size={13} color="var(--muted)" /></button>
  );
  return (
    <span className="draft-name-edit">
      <input className={'field' + (error ? ' invalid' : '')} value={typed} maxLength={60} autoFocus aria-label={t('Assistant.Draft.Rename')} onChange={e => { setTyped(e.currentTarget.value); setError(null); }} onBlur={() => void save()}
        onKeyDown={e => { if (e.key === 'Enter') void save(); if (e.key === 'Escape') { e.stopPropagation(); setTyped(null); setError(null); } }} data-testid="AssistantDraftNameField" />
      {error && <span className="cs error-text" role="alert" data-testid="AssistantDraftNameError">{saying(error)}</span>}
    </span>
  );
});

const Row = spoken(({ model, draft, category, open, onToggle }: { model: AssistantModel; draft: AssistantDraftDto; category: AssistantDraftCategoryDto; open: boolean; onToggle: () => void }): ReactNode => {
  const writing = category.state === 'Writing';
  const under = writing ? t('Assistant.Draft.State.Writing') : category.text.definition.length > 0 ? category.text.definition : category.on && draft.writing ? t('Assistant.Draft.State.Waiting') : t('Assistant.Draft.State.Left');
  const look = category.looks.length > 0;
  // The mark follows the press at once; the Engine's answer comes a moment later.
  const [asked, setAsked] = useState<boolean | null>(null);
  const mark = async (on: boolean) => { setAsked(on); try { await model.changeDraft(draft.id, category.id, { on, change: null }); } finally { setAsked(null); } };
  return (
    <div className={'draft-row' + (category.on ? '' : ' off') + (writing ? ' now' : category.text.definition.length === 0 ? ' wait' : '') + (open ? ' open' : '')} data-testid="AssistantDraftRow" data-name={category.name} data-state={category.state} data-on={category.on} data-look={look}>
      <div className="line">
        {writing ? <span className="spinner" />
          : <input type="checkbox" checked={asked ?? category.on} onChange={e => void mark(e.currentTarget.checked)} aria-label={category.name} data-testid="AssistantDraftMark" />}
        <button type="button" onClick={onToggle} aria-expanded={open} title={open ? undefined : category.text.definition || undefined} data-testid="AssistantDraftOpen">
          <b><span>{category.name}{category.kind !== CategoryKinds.Speech && <span className="kind">{t(category.kind === CategoryKinds.Sound ? 'Category.Suffix.Sound' : 'Category.Suffix.SpeechOrSound')}</span>}</span>{look && <><Icon name="alert" size={13} color="var(--warning)" /><span className="unseen">{plural('Assistant.Draft.Looks', category.looks.length)}</span></>}</b> <span className="d">{under}</span><Icon name={open ? 'chevronDown' : 'chevronRight'} size={14} color={open ? 'var(--accent)' : 'var(--secondary)'} />
        </button>
      </div>
      {open && <Editor model={model} draft={draft} category={category} />}
    </div>
  );
});

type Example = { key: number; text: string };
let exampleKey = 0;
const examplesOf = (texts: readonly string[]): Example[] => texts.map(text => ({ key: ++exampleKey, text }));

/** What is being typed in an open row, saved a moment after the last key as in Categorías; what the Engine has of it comes in only where nothing is being typed. */
class RowEditor implements Typing {
  name: string;
  definition: string;
  exclude: string;
  examples: Example[];
  nameError: ApiError | null = null;
  private named = false;
  private texted = false;
  /** Saves going on: until they land, what the Engine tells is older than what is typed. */
  private saves = 0;
  private timer: number | null = null;
  private chain: Promise<unknown> = Promise.resolve();

  constructor(private readonly model: AssistantModel, private readonly draft: string, private readonly category: string, from: AssistantDraftCategoryDto, private readonly touch: () => void) {
    this.name = from.name;
    this.definition = from.text.definition;
    this.exclude = from.text.exclude;
    this.examples = examplesOf(from.text.examples);
  }

  setName(value: string) { this.name = value; this.nameError = null; this.named = true; this.soon(); }
  setText(change: Partial<Pick<RowEditor, 'definition' | 'exclude' | 'examples'>>) { Object.assign(this, change); this.texted = true; this.soon(); }

  adopt(from: AssistantDraftCategoryDto) {
    if (this.saves > 0) return;
    // The Engine trims what it stores: a field that is the same but for its spaces keeps what is typed.
    const keep = (typed: string, stored: string) => typed.trim() === stored ? typed : stored;
    if (!this.named && !this.nameError) this.name = keep(this.name, from.name);
    if (this.texted) return;
    this.definition = keep(this.definition, from.text.definition);
    this.exclude = keep(this.exclude, from.text.exclude);
    const typed = this.examples.map(e => e.text.trim()).filter(e => e.length > 0);
    if (typed.length !== from.text.examples.length || typed.some((e, i) => e !== from.text.examples[i])) this.examples = examplesOf(from.text.examples);
  }

  private soon(ms = 600) {
    this.stop();
    this.timer = window.setTimeout(() => void this.flush(), ms);
    this.touch();
  }

  private stop() {
    if (this.timer !== null) window.clearTimeout(this.timer);
    this.timer = null;
  }

  private typed(): Partial<CategoryUpdateRequest> {
    return {
      ...(this.named ? { name: this.name } : {}),
      ...(this.texted ? { definition: this.definition, exclude: this.exclude, examples: this.examples.map(e => e.text.trim()).filter(e => e.length > 0) } : {}),
    };
  }

  /** Saves run one after another, so an older text never lands after a newer one. False when something typed is not stored. */
  flush(): Promise<boolean> {
    this.stop();
    const saved = this.chain.then(() => this.save()).catch(() => false);
    this.chain = saved;
    return saved;
  }

  leave() {
    if (!this.named && !this.texted) return;
    this.stop();
    this.model.leaveDraft(this.draft, this.category, { on: null, change: { ...Nothing, ...this.typed() } });
    this.named = this.texted = false;
  }

  private async save(): Promise<boolean> {
    if (!this.named && !this.texted) return this.nameError === null;
    const change = this.typed();
    const { named, texted } = this;
    this.named = this.texted = false;
    this.saves++;
    let failed: ApiError | null;
    try {
      failed = await this.model.changeDraft(this.draft, this.category, { on: null, change: { ...Nothing, ...change } });
      if (failed?.code.startsWith('category.name_')) {
        // A name that is not valid does not hold back the texts typed with it.
        this.nameError = failed;
        failed = texted ? await this.model.changeDraft(this.draft, this.category, { on: null, change: { ...Nothing, ...change, name: null } }) : null;
      }
    } finally { this.saves--; }
    if (failed && failed.code !== ErrorCodes.AssistantGone) {
      // Not stored: it stays as typed, and is sent again by itself once Clipper answers.
      this.named ||= named && this.nameError === null;
      this.texted ||= texted;
      if (failed.code === ErrorCodes.HostUnreachable) this.soon(3000); else this.model.fail(failed);
    }
    this.touch();
    return failed === null && this.nameError === null;
  }
}

const Nothing: CategoryUpdateRequest = { name: null, group: null, kind: null, soundGroups: null, definition: null, examples: null, exclude: null, language: 'en', multiSentence: null };

const Editor = spoken(({ model, draft, category }: { model: AssistantModel; draft: AssistantDraftDto; category: AssistantDraftCategoryDto }): ReactNode => {
  const [, touch] = useReducer((n: number) => n + 1, 0);
  const ref = useRef<RowEditor>(null);
  ref.current ??= new RowEditor(model, draft.id, category.id, category, touch);
  const editor = ref.current;
  editor.adopt(category);
  useEffect(() => {
    model.typing.add(editor);
    return () => { model.typing.delete(editor); void editor.flush(); };
  }, [model, editor]);
  const [words, setWords] = useState('');
  const writing = category.state === 'Writing';
  const change = (c: Partial<CategoryUpdateRequest>) => void model.changeDraft(draft.id, category.id, { on: null, change: { ...Nothing, ...c } });
  const again = async () => { await editor.flush(); await model.writeDraft(draft.id, category.id, words.trim() || null); setWords(''); };
  const id = `draft-${category.id}-`;
  const sounds = category.kind !== CategoryKinds.Speech;
  return (
    <div className="draft-editor" data-testid="AssistantDraftEditor">
      {category.looks.map((look, i) => <div key={i} className="look" data-testid="AssistantDraftLook"><Icon name="alert" size={15} color="var(--warning)" /><span>{say(look)}</span></div>)}
      <div className="two">
        <label htmlFor={id + 'name'}>{t('Category.Editor.Name')}
          <input id={id + 'name'} className={'field' + (editor.nameError ? ' invalid' : '')} value={editor.name} maxLength={40} onChange={e => editor.setName(e.currentTarget.value)} data-testid="AssistantDraftCategoryName" />
          {editor.nameError && <span className="cs error-text" role="alert" data-testid="AssistantDraftCategoryError">{saying(editor.nameError)}</span>}
        </label>
        <div className="label-like">{t('Category.Editor.Kind')}
          <div className="segment" role="radiogroup" aria-label={t('Category.Editor.Kind')}>
            {([[CategoryKinds.Speech, 'Category.Kind.Speech'], [CategoryKinds.Sound, 'Category.Kind.Sound'], [CategoryKinds.SpeechOrSound, 'Category.Kind.SpeechOrSound']] as const).map(([kind, key]) => (
              <button type="button" key={kind} role="radio" aria-checked={category.kind === kind} className={category.kind === kind ? 'on' : ''} onClick={() => { if (category.kind !== kind) change({ kind }); }} data-testid={'AssistantDraftKind-' + kind}>{t(key)}</button>
            ))}
          </div>
        </div>
      </div>
      {sounds && (
        <div className="chips">
          {AllSoundGroups.map(g => {
            const on = category.soundGroups.includes(g);
            return <button type="button" key={g} className={'sound-chip' + (on ? ' on' : '')} aria-pressed={on} onClick={() => change({ soundGroups: on ? category.soundGroups.filter(s => s !== g) : [...category.soundGroups, g] })} data-testid={'AssistantDraftSound-' + g}>
              {on && <span className="mark">✓</span>}{soundName(g)}</button>;
          })}
        </div>
      )}
      <div className="two">
        <div className="col">
          <label htmlFor={id + 'definition'}>{t('Category.Editor.Definition')}
            <textarea id={id + 'definition'} className="field textarea" rows={4} value={editor.definition} disabled={writing} onChange={e => editor.setText({ definition: e.currentTarget.value })} data-testid="AssistantDraftDefinition" /></label>
          <label htmlFor={id + 'exclude'}>{t('Category.Editor.Exclude')}
            <textarea id={id + 'exclude'} className="field textarea" rows={3} value={editor.exclude} disabled={writing} onChange={e => editor.setText({ exclude: e.currentTarget.value })} data-testid="AssistantDraftExclude" /></label>
        </div>
        <div className="col label-like">{t('Category.Editor.Examples')}
          {editor.examples.map(example => (
            <div key={example.key} className="example">
              <input className="field" value={example.text} disabled={writing} aria-label={t('Category.Editor.Examples')} onChange={e => editor.setText({ examples: editor.examples.map(x => x.key === example.key ? { ...x, text: e.currentTarget.value } : x) })} data-testid="AssistantDraftExample" />
              <button type="button" className="ib" disabled={writing} onClick={() => editor.setText({ examples: editor.examples.filter(x => x.key !== example.key) })} title={t('Category.Editor.RemoveExample')} aria-label={t('Category.Editor.RemoveExample')}><Icon name="close" size={12} /></button>
            </div>
          ))}
          <button type="button" className="link-button" disabled={writing} onClick={() => editor.setText({ examples: [...editor.examples, ...examplesOf([''])] })} data-testid="AssistantDraftAddExample">{t('Category.Editor.AddExample')}</button>
        </div>
      </div>
      <div className="again">
        <label htmlFor={id + 'words'}>{t('Assistant.Draft.Words')}
          <input id={id + 'words'} className="field" value={words} maxLength={300} placeholder={t('Assistant.Draft.Words.Example')} onChange={e => setWords(e.currentTarget.value)} onKeyDown={e => { if (e.key === 'Enter' && !writing) void again(); }} data-testid="AssistantDraftWords" /></label>
        <Button kind="compact" icon="refresh" disabled={writing} onClick={() => void again()} testId="AssistantDraftAgain">{t('Assistant.Draft.Again')}</Button>
      </div>
      {category.from && <div className="cn" title={plainText(category.from)} data-testid="AssistantDraftFrom">{say(category.from)}</div>}
    </div>
  );
});

/** M6.2 (220): the wiki pages the draft comes from, each a link, with the wiki and its licence. */
function Pages({ pages }: { pages: AssistantDraftPageDto[] }) {
  const wikis = [...new Set(pages.map(p => p.wiki))].join(', ');
  const licences = [...new Set(pages.map(p => p.licence).filter(l => l.length > 0))].join(', ');
  // The sentence is the catalogs'; the pages' links go where it names them. D283: a page of Steam or the web states no licence.
  const [before = '', after = ''] = tf(licences ? 'Assistant.Draft.Pages' : 'Assistant.Draft.Pages.NoLicence', { pages: '\u0000', wiki: wikis, licence: licences }).split('\u0000');
  const links = pages.map((p, i) => (
    <span key={p.address}>{i > 0 && ', '}<a href={p.address.startsWith('https://') ? p.address : undefined} target="_blank" rel="noopener noreferrer" data-testid="AssistantDraftPage">{p.title}</a></span>
  ));
  return (
    <div className="wk-from" data-testid="AssistantDraftPages"><Icon name="doc" size={13} />
      <span>{before}{links}{after}</span>
    </div>
  );
}
