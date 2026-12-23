// L3.1: screen 31 A in the prototype's arrangement (D73), as the Desktop's CategoriesView: templates on the left; on the right, the
// selected template's categories as chips across the whole width, in one list (D74), with a search, and below them the selected
// category's editor, its fields on the left and the suggestions (a category without a definition) or its examples on the right.
// The logic is model.ts, the Desktop's view models one to one.
import { useEffect, useMemo, useRef, useState } from 'react';
import { layoutFor, useArrangement, useRoom } from '../arrange';
import { ArrangeMenu } from '../arrangeMenu';
import { useShell } from '../App';
import { Banner, Button, Pill } from '../components';
import { useConfirm } from '../confirm';
import { CategoryKinds, HostEventKinds, type TemplateSummaryDto } from '../generated/contracts';
import { language, plural, t, tf, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { useConnection, useHostEvents } from '../live';
import { MoreMenu } from '../menu';
import { AllSoundGroups, categoryTooltip, kindSuffix, soundName } from './display';
import { AddCategoryDialog, TemplateNameDialog } from './dialogs';
import { CategoriesModel, CategoryEditor, useObservable } from './model';

type Dialog = { kind: 'new'; copyFrom: TemplateSummaryDto | null } | { kind: 'rename'; template: TemplateSummaryDto } | { kind: 'add' } | null;

function templateMeta(x: TemplateSummaryDto) {
  const categories = plural('Templates.CategoryCount', x.categoryCount);
  const projects = x.projectCount === 0 ? t('Templates.Meta.NoProjects') : plural('Templates.Meta.Projects', x.projectCount);
  return tf('Templates.Meta', { categories, projects });
}

/** The templates' column and what the category beside it needs. */
const TemplatesWidth = 250, CategoryLeast = 560;

export function Categories() {
  const lang = useLanguage();
  const shell = useShell();
  const { generation } = useConnection();
  const [confirmElement, confirm] = useConfirm();
  const model = useMemo(() => new CategoriesModel({ showError: shell.showError, confirm }), [shell.showError, confirm]);
  useObservable(model);
  const [dialog, setDialog] = useState<Dialog>(null);

  // N1: the end of the first start and the empty Projects page's link open Categories with a template selected.
  useEffect(() => { void model.refresh(shell.templateHandoff()); }, [model, generation, shell]);
  useEffect(() => () => model.dispose(), [model]);
  // D152 point 2: a pending edit goes when the tab closes, reloads or hides.
  useEffect(() => {
    const leave = () => model.flushOnLeave();
    const hide = () => { if (document.visibilityState === 'hidden') model.flushOnHide(); };
    window.addEventListener('pagehide', leave);
    document.addEventListener('visibilitychange', hide);
    return () => { window.removeEventListener('pagehide', leave); document.removeEventListener('visibilitychange', hide); };
  }, [model]);
  const [shownLanguage, setShownLanguage] = useState(lang);
  useEffect(() => { if (lang !== shownLanguage) { setShownLanguage(lang); model.relanguage(); } }, [lang, shownLanguage, model]);
  useHostEvents([HostEventKinds.TemplatesChanged, HostEventKinds.ProjectsChanged], () => { void model.followChange(); });

  const detail = model.detail;
  const editor = model.editor;
  const update = detail?.summary.builtInUpdate ?? null;
  // V3 (243): the templates beside the category while both fit; above it, in a short list, otherwise or as «Colocación» says.
  const grid = useRef<HTMLDivElement>(null);
  const arrange = useArrangement('categories');
  const room = useRoom(grid);
  const layout = room.width === 0 ? 'beside' : layoutFor(arrange, room.width, room.height, room.width >= TemplatesWidth + 16 + CategoryLeast);
  const swap = arrange.secondFirst;
  const gridStyle = layout === 'beside' ? { gridTemplateColumns: swap ? `minmax(0, 1fr) ${TemplatesWidth}px` : `${TemplatesWidth}px minmax(0, 1fr)` }
    : { gridTemplateColumns: 'minmax(0, 1fr)', gridTemplateRows: swap ? 'auto auto' : 'auto minmax(0, 1fr)' };
  return (
    <div className="page" data-testid="CategoriesPage">
      <div className="spread" style={{ alignItems: 'flex-start' }}>
        <div>
          <div className="eyebrow">{t('Templates.Eyebrow')}</div>
          <h1 className="page-title">{t('Templates.Title')}</h1>
          <p className="subtitle">{t('Templates.Subtitle')}</p>
        </div>
        <div className="row" style={{ marginTop: 20, gap: 8 }}>
          <ArrangeMenu page="categories" />
          <Button kind="primary" icon="plus" onClick={() => setDialog({ kind: 'new', copyFrom: null })} testId="NewTemplate">{t('Templates.New')}</Button>
        </div>
      </div>
      {/* 131 A (N1, D208): while there is no project (every project uses one template, so none is counted), a strip says to start here
          and leads to the first project with the selected template; it goes away with the first project. */}
      {model.templates.length > 0 && model.templates.every(x => x.projectCount === 0) && (
        <div className="panel raised row templates-welcome" data-testid="TemplatesWelcome">
          <Icon name="info" size={20} color="var(--accent)" />
          <div className="grow"><b>{t('Templates.Welcome.Title')}</b> <span className="secondary">{t('Templates.Welcome.Text')}</span></div>
          <Button kind="primary" icon="arrow" onClick={() => shell.showProjectsWith(model.selectedId)} testId="CreateFirstProjectFromTemplate">{t('Templates.Welcome.Create')}</Button>
        </div>
      )}
      <div ref={grid} className={'cat-grid ' + layout + (swap ? ' swap' : '')} style={gridStyle} data-testid="CategoriesSplit" data-layout={layout}>
        <div className="panel cat-templates" data-testid="TemplatesPanel">
          <div className="subhead" style={{ marginBlock: '0 10px', marginInline: '4px 0' }}>{t('Templates.List')}</div>
          <div className="stack" style={{ gap: 4, overflow: 'auto', minHeight: 0, flex: 1 }} role="listbox" aria-label={t('Templates.List')} data-testid="TemplateList">
            {model.templates.map(x => (
              <button type="button" key={x.id} role="option" aria-selected={x.id === model.selectedId} className={'template-item' + (x.id === model.selectedId ? ' on' : '')}
                onClick={() => void model.select(x.id)} data-testid={'Template_' + x.id} data-name={x.name}>
                <span className="strong" style={{ fontSize: 15, display: 'block' }}>{x.name}</span>
                <span className="row" style={{ gap: 6, margin: '4px 0' }}>
                  {x.builtIn ? <Pill>{t('Templates.Tag.BuiltIn')}</Pill> : <Pill kind="info">{t('Templates.Tag.Mine')}</Pill>}
                </span>
                <span className="small secondary">{templateMeta(x)}</span>
              </button>
            ))}
          </div>
          <div className="small muted" style={{ marginBlock: '10px 0', marginInline: '4px 0' }}>{t('Templates.List.Note')}</div>
        </div>

        {detail && (
          <div className="cat-right">
            <div className="cat-scroll">
              <div className="panel" style={{ padding: '16px 18px' }} data-testid="TemplatePanel">
                <div className="spread" style={{ alignItems: 'flex-start' }}>
                  <div style={{ minWidth: 0 }}>
                    <div className="section-title ellipsis" style={{ maxWidth: 480 }} data-testid="TemplateTitle">{detail.summary.name}</div>
                    <div className="small secondary" style={{ marginTop: 4 }} data-testid="TemplateSubtitle">{model.subtitle}</div>
                  </div>
                  <div className="row" style={{ gap: 8 }}>
                    <Button kind="compact" icon="copy" onClick={() => model.selected && setDialog({ kind: 'new', copyFrom: model.selected })} disabled={detail.categories.length === 0} testId="DuplicateTemplate">
                      {t('Templates.Duplicate')}
                    </Button>
                    {model.canManage && (
                      <MoreMenu title={t('Templates.More')} testId="TemplateMenu" items={[
                        { label: t('Templates.Rename'), icon: 'pencil', onClick: () => model.selected && setDialog({ kind: 'rename', template: model.selected }), testId: 'TemplateRename' },
                        'separator',
                        { label: t('Templates.Delete'), icon: 'trash', danger: true, onClick: () => void model.deleteTemplate(), testId: 'TemplateDelete' },
                      ]} />
                    )}
                  </div>
                </div>
                {update !== null && (
                  <div className="inline-info" style={{ marginTop: 12, alignItems: 'center' }} data-testid="BuiltInUpdate">
                    <Icon name="layers" size={18} color="var(--accent)" />
                    <div className="grow">
                      <div className="strong" style={{ fontSize: 13 }}>{tf('Templates.BuiltInUpdate.Title', { name: detail.summary.name })}</div>
                      <div className="small secondary" style={{ marginTop: 2 }}>{t('Templates.BuiltInUpdate.Text')}</div>
                    </div>
                    <Button kind="compact" onClick={() => void model.builtInChoice(false)} testId="KeepBuiltIn">{t('Templates.BuiltInUpdate.Keep')}</Button>
                    <Button kind="compact" onClick={() => void model.builtInChoice(true)} testId="AcceptBuiltIn">{t('Templates.BuiltInUpdate.Accept')}</Button>
                  </div>
                )}
                <div className="row" style={{ margin: '14px 0 4px' }}>
                  <div className="search grow">
                    <Icon name="search" />
                    <input className="field" style={{ paddingInlineEnd: 34 }} value={model.query} onChange={e => { model.query = e.target.value; }}
                      placeholder={t('Templates.Categories.Search')} aria-label={t('Templates.Categories.Search')} data-testid="SearchCategories" />
                    {model.hasQuery && (
                      <button type="button" className="close-x search-clear" onClick={() => { model.query = ''; }} title={t('Templates.Categories.ClearSearch')}
                        aria-label={t('Templates.Categories.ClearSearch')} data-testid="ClearCategorySearch"><Icon name="close" size={12} /></button>
                    )}
                  </div>
                  <span className="small secondary" style={{ margin: '0 4px' }} data-testid="CategoryCount">{model.countText}</span>
                  <Button kind="compact" icon="plus" onClick={() => setDialog({ kind: 'add' })} testId="AddCategory">{t('Templates.AddCategory')}</Button>
                </div>
                <div className="cat-chips">
                  <div className="chips" style={{ gap: 7, marginTop: 6 }}>
                    {model.chips.map(c => (
                      <div key={c.id} className={'cat-chip' + (c.id === model.selectedChipId ? ' on' : '')} title={categoryTooltip(c)} data-testid={'Category_' + c.id} data-name={c.name}>
                        <button type="button" aria-pressed={c.id === model.selectedChipId} className="cat-chip-name" onClick={() => model.selectChip(c.id)}>
                          {c.name}{kindSuffix(c) && <span className="k">{kindSuffix(c)}</span>}
                        </button>
                        <button type="button" className="cat-chip-x" title={t('Category.Editor.Remove')} aria-label={t('Category.Editor.Remove') + ' · ' + c.name}
                          onClick={() => void model.removeCategory(c.id)} data-testid={'RemoveCategory_' + c.id}><Icon name="close" size={11} /></button>
                      </div>
                    ))}
                  </div>
                  {model.noMatch && <div className="small secondary" style={{ margin: '10px 0 4px' }}>{t('Templates.Categories.NoMatch')}</div>}
                  {model.isEmpty && (
                    <div style={{ margin: '14px 0 8px', textAlign: 'center' }} data-testid="TemplateEmpty">
                      <div className="subhead">{t('Templates.Empty.Title')}</div>
                      <div className="small secondary" style={{ marginTop: 6 }}>{t('Templates.Empty.Text')}</div>
                    </div>
                  )}
                </div>
              </div>

              <div className="panel cat-editor" data-testid="EditorPanel">
                {editor ? <Editor key={editor.templateId + '/' + editor.categoryId + '/' + language()} editor={editor} model={model} />
                  : <div className="center-fill small muted">{t('Category.Editor.None')}</div>}
              </div>
            </div>
            {model.error && (
              <div style={{ marginTop: 10 }}>
                <Banner title={model.error} onDismiss={() => model.setError(null)} testId="TemplateError" />
              </div>
            )}
          </div>
        )}
      </div>
      {dialog?.kind === 'new' && (
        <TemplateNameDialog copyFrom={dialog.copyFrom} rename={null} onClose={() => setDialog(null)} onDone={created => { setDialog(null); void model.refresh(created.summary.id); }} />
      )}
      {dialog?.kind === 'rename' && (
        <TemplateNameDialog copyFrom={null} rename={dialog.template} onClose={() => setDialog(null)} onDone={renamed => { setDialog(null); void model.refresh(renamed.summary.id); }} />
      )}
      {dialog?.kind === 'add' && detail && (
        <AddCategoryDialog template={detail} onClose={() => setDialog(null)}
          onDone={added => { setDialog(null); model.showDetail(added.template, added.categoryId); void model.refreshList(); }} />
      )}
      {confirmElement}
    </div>
  );
}

function Examples({ editor }: { editor: CategoryEditor }) {
  return (
    <div>
      <div className="spread" style={{ marginBottom: 5 }}>
        <span className="label" style={{ margin: 0 }}>{t('Category.Editor.Examples')}</span>
        <Button kind="link" onClick={() => editor.addExample()} testId="AddExample">{t('Category.Editor.AddExample')}</Button>
      </div>
      <div className="stack" style={{ gap: 5 }} data-testid="CategoryExamples">
        {editor.examples.map(e => (
          <div key={e.key} className="row" style={{ gap: 4 }}>
            <span className="quote-mark" aria-hidden="true">“</span>
            <input className="field quiet" style={{ minHeight: 34, fontSize: 13 }} value={e.text} onChange={x => editor.setExample(e.key, x.target.value)} aria-label={t('Category.Editor.Examples')} />
            <button type="button" className="close-x" onClick={() => editor.removeExample(e.key)} title={t('Category.Editor.RemoveExample')} aria-label={t('Category.Editor.RemoveExample')}>
              <Icon name="close" size={12} />
            </button>
          </div>
        ))}
      </div>
      <label className="label" style={{ margin: '8px 0 5px' }} htmlFor="category-exclude">{t('Category.Editor.Exclude')}</label>
      <textarea id="category-exclude" className="field textarea" style={{ minHeight: 72 }} value={editor.exclude} onChange={e => editor.setExclude(e.target.value)} data-testid="CategoryExclude" />
    </div>
  );
}

function Editor({ editor, model }: { editor: CategoryEditor; model: CategoriesModel }) {
  useLanguage();
  const suggestions = editor.offersSuggestions;
  const rows = editor.suggestionRows;
  const groups = model.suggestions?.groups ?? [];
  const pick = (label: Record<string, string>) => label[language()] ?? label['en'] ?? Object.values(label)[0] ?? '';
  return (
    <div className="stack" style={{ height: '100%' }}>
      <div className="spread" style={{ marginBottom: 12, alignItems: 'center' }}>
        <div style={{ minWidth: 0 }}>
          <div className="small secondary">{t('Category.Editor.Eyebrow')}</div>
          <div className="section-title ellipsis" style={{ maxWidth: 520, marginTop: 2 }} data-testid="CategoryTitle">{editor.title}</div>
        </div>
        <div className="row">
          <span className="small muted">{t('Category.Editor.Autosave')}</span>
          <Button kind="compact danger" icon="trash" onClick={() => void model.removeCategory(editor.categoryId)} testId="RemoveCategory">{t('Category.Editor.Remove')}</Button>
        </div>
      </div>
      <div className="cat-editor-cols">
        <div>
          <label className="label" htmlFor="category-name-edit">{t('Category.Editor.Name')}</label>
          <input id="category-name-edit" className={'field' + (editor.nameError ? ' invalid' : '')} value={editor.name} maxLength={40} onChange={e => editor.setName(e.target.value)} data-testid="CategoryName" />
          {editor.nameError && <div className="error-text" style={{ marginTop: 6 }} role="alert" data-testid="CategoryNameError">{editor.nameError}</div>}
          {editor.hasSuggestionUndo && (
            <div className="row" style={{ marginTop: 8, gap: 8 }}>
              <span className="small secondary">{t('Category.Suggestions.Applied')}</span>
              <Button kind="link" onClick={() => void model.undoSuggestion(editor)} testId="UndoSuggestion">{t('Category.Suggestions.Undo')}</Button>
            </div>
          )}
          <div className="label" style={{ margin: '12px 0 5px' }}>{t('Category.Editor.Kind')}</div>
          <div className="segment" role="radiogroup" aria-label={t('Category.Editor.Kind')}>
            {([[CategoryKinds.Speech, 'Category.Kind.Speech', 'KindSpeech'], [CategoryKinds.Sound, 'Category.Kind.Sound', 'KindSound'],
              [CategoryKinds.SpeechOrSound, 'Category.Kind.SpeechOrSound', 'KindSpeechOrSound']] as const).map(([kind, key, id]) => (
              <button type="button" key={kind} role="radio" aria-checked={editor.kind === kind} className={editor.kind === kind ? 'on' : ''} onClick={() => editor.setKind(kind)} data-testid={id}>{t(key)}</button>
            ))}
          </div>
          {!editor.showsSounds && <div className="small muted" style={{ marginTop: 5 }}>{t('Category.Editor.KindHint')}</div>}
          {editor.showsSounds && (
            <div className="chips" style={{ gap: 6, marginTop: 8 }} data-testid="CategorySounds">
              {AllSoundGroups.map(g => (
                <button type="button" key={g} className={'sound-chip' + (editor.sounds.has(g) ? ' on' : '')} aria-pressed={editor.sounds.has(g)} onClick={() => editor.toggleSound(g)} data-testid={'Sound_' + g}>
                  {editor.sounds.has(g) && <span className="mark">✓</span>}{soundName(g)}
                </button>
              ))}
            </div>
          )}
          {editor.showsMultiSentence && (
            <div style={{ marginTop: 12 }}>
              <label className="check-row">
                <input type="checkbox" checked={editor.multi} onChange={e => editor.setMulti(e.target.checked)} data-testid="CategoryMultiSentence" />
                <span>{t('Category.Editor.MultiSentence')}</span>
              </label>
              <div className="small muted" style={{ marginTop: 4 }}>{t('Category.Editor.MultiSentenceHint')}</div>
            </div>
          )}
          <label className="label" style={{ margin: '12px 0 5px' }} htmlFor="category-definition">{t('Category.Editor.Definition')}</label>
          <textarea id="category-definition" className="field textarea" style={{ minHeight: 96 }} value={editor.definition} onChange={e => editor.setDefinition(e.target.value)} data-testid="CategoryDefinition" />
          {suggestions && <div style={{ marginTop: 12 }}><Examples editor={editor} /></div>}
        </div>
        {!suggestions && <Examples editor={editor} />}
        {suggestions && (
          <div data-testid="CategorySuggestions">
            <div className="subhead">{t('Category.Suggestions.Title')}</div>
            <div className="small secondary" style={{ margin: '2px 0 10px' }}>{tf('Category.Suggestions.Subtitle', { count: model.suggestions?.suggestions.length ?? 0 })}</div>
            <input className="field quiet" value={editor.suggestionQuery} onChange={e => editor.setSuggestionQuery(e.target.value)} placeholder={t('Category.Suggestions.Search')}
              aria-label={t('Category.Suggestions.Search')} data-testid="SuggestionSearch" />
            <select className="field quiet" style={{ margin: '8px 0 10px' }} value={editor.suggestionGroup ?? ''} onChange={e => editor.setSuggestionGroup(e.target.value || null)}
              aria-label={t('Category.Suggestions.AllGroups')} data-testid="SuggestionGroup">
              <option value="">{t('Category.Suggestions.AllGroups')}</option>
              {groups.map(g => <option key={g.id} value={g.id}>{pick(g.label)}</option>)}
            </select>
            <div className="stack" style={{ gap: 6, maxHeight: 330, overflow: 'auto', paddingInlineEnd: 4 }}>
              {rows.map(s => {
                const text = s.texts[language()] ?? s.texts['en'] ?? Object.values(s.texts)[0];
                return (
                  <div key={s.id} className="suggestion" title={s.name}>
                    <div className="grow">
                      <div className="strong" style={{ fontSize: 13 }}>{pick(s.label) || s.name}</div>
                      <div className="small secondary" style={{ marginTop: 2 }}>{text?.definition}</div>
                    </div>
                    <Button kind="compact" onClick={() => void model.applySuggestion(editor, s)} testId={'UseSuggestion_' + s.id}>{t('Category.Suggestions.Use')}</Button>
                  </div>
                );
              })}
            </div>
            <div className="small muted" style={{ marginTop: 6 }}>{rows.length === 0 ? t('Category.Suggestions.None') : plural('Category.Suggestions.Count', rows.length)}</div>
          </div>
        )}
      </div>
    </div>
  );
}
