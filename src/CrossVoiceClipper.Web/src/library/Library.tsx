// L3.5: the project's «Biblioteca» tab (S5's 62 A; S7's 71 A with the sheets 72–74, D106, D108–D114, D164), the Desktop's LibraryView one to
// one: on the left the state filter, the search and the character, category and kind lists, the reclassification notice (D22), the table and
// the note after a decision with «Deshacer»; on the right the chosen clip's editor with its waveform, «Clip / Con contexto», listening,
// splitting, joining, undo, the character and category of each fragment, «Cómo se decidió» and the decision. A divider between both drags
// left and right (D113); each browser keeps its place. The work is in model.ts and editor.ts. N2 (156 A, 156 B, 159 B, D212): the
// «Compuestas» filter and mark, the composed detail with its pieces and takes (and «Categoría» when it came without one), and the «Cobertura»
// view. M4 (D254, 182 B): the decision sits just below the character and the category, and the grid of published clips by category has a
// panel of its own under the editor. M2 (D248): the table draws only the rows in view and a margin around them (ClipList), so a Library of 70,000 clips stays usable.
import { memo, useEffect, useLayoutEffect, useMemo, useRef, useState, type KeyboardEvent as ReactKeyboardEvent, type MouseEvent as ReactMouseEvent, type PointerEvent as ReactPointerEvent } from 'react';
import { layoutFor, readSize, useArrangement, useRoom, writeSize } from '../arrange';
import { Button, ErrorText, Pill, type PillKind } from '../components';
import { LibraryColumns, type ClipDto } from '../generated/contracts';
import { ComposedMark, ComposedWave, PieceRow } from '../composer/parts';
import { composedMeta, inScene, piecesChip } from '../composer/text';
import { bytes } from '../display';
import { locale, plural, t, textDirection, tf, number, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { drawnRows, RowHeights } from '../windowing';
import { ClipWave } from './ClipWave';
import { MinFragmentMs, type ClipDraft } from './editor';
import { levelText, NoCategory, RetiredCategory, SoundsKind, SpeechKind, type LibraryModel, type StateFilter } from './model';
import {
  category, character, decisions, editorReason, mainReason, meta, reason as reasonText, plainCategory, seconds, showReviewed, stateColor, stateText, title, under, underMuted,
} from './text';

const EditorWidthKey = 'clipper.libraryEditorWidth';
const TableHeightKey = 'clipper.libraryTableHeight';
/** The table's five columns with its padding, which the Library needs beside the editor to sit side by side; dragged narrower (D113), the
 * table keeps 480 and, under its five columns, shows each clip's state under its words. */
const TableNeed = 660;
const TableMin = 480;
const EditorMin = 460;
const DividerWidth = 16;

/** D254 (182 B): the editor's waveform gives height back in a low window, so the decision under it stays in sight: «EditorRows» is what the
 * editor shows from its top to its decision without the waveform. */
const EditorRows = 322;
function useWaveHeight() {
  const scroll = useRef<HTMLDivElement>(null);
  const [height, setHeight] = useState(132);
  useLayoutEffect(() => {
    const element = scroll.current;
    if (!element) return;
    const read = () => setHeight(Math.min(132, Math.max(84, element.clientHeight - EditorRows)));
    read();
    const observer = new ResizeObserver(read);
    observer.observe(element);
    return () => observer.disconnect();
  }, []);
  return { scroll, height };
}

function readWidth(): number {
  try {
    const value = Number(window.localStorage.getItem(EditorWidthKey));
    return Number.isFinite(value) && value >= EditorMin && value < 4000 ? value : 600;
  } catch {
    return 600;
  }
}

function writeWidth(value: number) {
  try { window.localStorage.setItem(EditorWidthKey, String(Math.round(value))); } catch { /* a convenience only */ }
}

/** Firefox's own Escape could stop the page's live connection (L3.2): it is kept from the browser in the Library's fields. */
const keepEscape = (e: React.KeyboardEvent) => { if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); } };

function PlayButton({ playing, onClick, testId, top }: { playing: boolean; onClick: () => void; testId?: string; top?: boolean }) {
  const label = playing ? t('Voices.Stop') : t('Voices.Play');
  return (
    <button type="button" className={'phrase-play' + (playing ? ' on' : '')} onClick={e => { e.stopPropagation(); onClick(); }} title={label} aria-label={label}
      data-testid={testId} style={top ? { alignSelf: 'flex-start' } : undefined}>
      <Icon name={playing ? 'stop' : 'play'} size={12} color={playing ? 'var(--accent)' : 'var(--text)'} />
    </button>
  );
}

/** One row; drawn again only when its clip, its choice or its playing changes (review of L3.5: the playhead redraws the page 25 times a
 * second). The list keeps the chosen row in view (ClipList). */
const ClipRowView = memo(function ClipRowView({ clip, model, selected, playing }: {
  clip: ClipDto; model: LibraryModel; selected: boolean; playing: boolean;
}) {
  const who = character(clip);
  const chip = clip.categoryName !== null;
  const reason = mainReason(clip);
  const text = under(clip);
  return (
    <div id={'clip-' + clip.id} role="option" aria-selected={selected} className={'clip-row' + (selected ? ' sel' : '')} onClick={() => model.select(clip.id)}
      data-testid="ClipRow" data-clip={clip.id} data-state={clip.state}>
      <PlayButton playing={playing} onClick={() => void model.toggle(clip.id)} testId="ClipPlay" />
      <div className="clip-cell">
        <div className="strong clip-title" dir={textDirection(clip.text)}>{title(clip)}</div>
        {text && <div className={'small clip-under' + (underMuted(clip) ? ' muted' : ' secondary')}>{text}</div>}
        {/* 240 B: in a narrow table, the state and its reason under the words. */}
        <div className="small clip-state-under"><span style={{ color: stateColor(clip) }}>{stateText(clip)}</span>{reason && <span className="secondary"> · {reason}</span>}</div>
        {clip.composed && <div style={{ marginTop: 3 }}><ComposedMark testId="ClipComposedMark" /></div>}
      </div>
      <div className="clip-cell">{who ? <span>{who}</span> : <span className="muted">—</span>}</div>
      <div className="clip-cell">
        {chip ? <span className="catchip" title={category(clip) ?? undefined}>{clip.categoryName}</span>
          : clip.composed && clip.categoryId === null ? <span className="muted">—</span> : <span className="small muted">{plainCategory(clip)}</span>}
      </div>
      <div className="clip-cell">
        <div className="row" style={{ gap: 5, flexWrap: 'wrap', rowGap: 0 }}>
          <span style={{ color: stateColor(clip) }}>{stateText(clip)}</span>
          {showReviewed(clip) && <span className="small accent-text" data-testid="ClipReviewed">{t('Clips.Reviewed')}</span>}
        </div>
        {reason && <div className="small secondary" style={{ marginTop: 2 }}>{reason}</div>}
      </div>
    </div>
  );
});

/** «Clips | Cobertura» (156 B). */
function ViewSwitch({ model }: { model: LibraryModel }) {
  return (
    <div className="segment" role="radiogroup" aria-label={t('Web.Clips.View')}>
      <button type="button" role="radio" aria-checked={model.view === 'clips'} className={model.view === 'clips' ? 'on' : ''} onClick={() => model.setView('clips')}
        data-testid="LibraryViewClips">{t('Clips.View.Clips')}</button>
      <button type="button" role="radio" aria-checked={model.view === 'coverage'} className={model.view === 'coverage' ? 'on' : ''} onClick={() => model.setView('coverage')}
        data-testid="LibraryViewCoverage">{t('Clips.View.Coverage')}</button>
    </div>
  );
}

function Filters({ model }: { model: LibraryModel }) {
  const data = model.data!;
  const states: [StateFilter, string, string][] = [
    ['all', tf('Clips.Filter.All', { count: number(data.total) }), 'LibraryAll'],
    ['published', tf('Clips.Filter.Published', { count: number(data.published) }), 'LibraryPublished'],
    ['pending', tf('Clips.Filter.Pending', { count: number(data.pending) }), 'LibraryPending'],
    ['rejected', tf('Clips.Filter.Rejected', { count: number(data.rejected) }), 'LibraryRejected'],
    ['composed', tf('Clips.Filter.Composed', { count: number(data.composed) }), 'LibraryComposed'],
  ];
  const optionName = (id: string | null, name: string) => (id === NoCategory ? t('Clips.Filter.NoCategory') : id === RetiredCategory ? t('Clips.RetiredCategory') : name);
  return (
    <>
      <div className="row" style={{ gap: 10, marginBottom: 10, flexWrap: 'wrap' }}>
        <ViewSwitch model={model} />
        <div className="segment" role="radiogroup">
          {states.map(([value, label, testId]) => (
            <button key={value} type="button" role="radio" aria-checked={model.state === value} className={model.state === value ? 'on' : ''}
              onClick={() => model.setState(value)} data-testid={testId}>{label}</button>
          ))}
        </div>
      </div>
      <div className="library-filters">
        <div className="search">
          <Icon name="search" size={15} />
          <input className="field" value={model.search} onChange={e => model.setSearch(e.target.value)} onKeyDown={keepEscape}
            placeholder={t('Clips.Search')} aria-label={t('Clips.Search')} data-testid="LibrarySearch" />
        </div>
        <select className="field" value={model.character ?? ''} onChange={e => model.setCharacter(e.target.value || null)} onKeyDown={keepEscape}
          aria-label={t('Clips.Column.Character')} data-testid="LibraryCharacter">
          <option value="">{t('Clips.Filter.AllCharacters')}</option>
          {model.characters.map(o => <option key={o.id} value={o.id ?? ''}>{o.name}</option>)}
        </select>
        <select className="field" value={model.category ?? ''} onChange={e => model.setCategory(e.target.value || null)} onKeyDown={keepEscape}
          aria-label={t('Clips.Column.Category')} data-testid="LibraryCategory">
          <option value="">{t('Clips.Filter.AllCategories')}</option>
          {model.categories.map(o => <option key={o.id} value={o.id ?? ''}>{optionName(o.id, o.name)}</option>)}
        </select>
        <select className="field" value={model.kind ?? ''} onChange={e => model.setKind(e.target.value || null)} onKeyDown={keepEscape}
          aria-label={t('Clips.Filter.AllKinds')} data-testid="LibraryKind">
          <option value="">{t('Clips.Filter.AllKinds')}</option>
          <option value={SpeechKind}>{t('Clips.Filter.Speech')}</option>
          <option value={SoundsKind}>{t('Clips.Filter.Sounds')}</option>
        </select>
        {/* D241: why a doubtful clip waits. */}
        <select className="field" value={model.reason ?? ''} onChange={e => model.setReason(e.target.value || null)} onKeyDown={keepEscape}
          aria-label={t('Clips.Filter.AllReasons')} data-testid="LibraryReason">
          <option value="">{t('Clips.Filter.AllReasons')}</option>
          {model.reasons.map(r => <option key={r} value={r}>{reasonText(r)}</option>)}
        </select>
      </div>
      {/* M9.5 (252 C): the rejected ones listed, deleted together. */}
      {model.state === 'rejected' && model.rows.length > 0 && (
        <div className="inline-info rejected-bar" data-testid="LibraryRejectedBar">
          <Icon name="alert" size={16} color="var(--secondary)" />
          <span className="grow">{model.rejectedBytes === null ? t('Clips.Delete.Checking') : tf('Clips.Delete.Bar', { size: bytes(model.rejectedBytes) })}</span>
          <Button kind="compact danger" icon="trash" onClick={() => void model.deleteRejected(model.rows.map(r => r.id))} testId="LibraryDeleteRejected">{plural('Clips.Delete.All', model.rows.length)}</Button>
        </div>
      )}
      {model.hasDue && (
        <div className="inline-info" data-testid="LibraryDue">
          <Icon name="refresh" size={16} color="var(--accent)" />
          <span className="grow">{model.dueText}</span>
          <Button kind="compact" onClick={() => void model.reclassify()} testId="LibraryReclassify">{t('Clips.Due.Action')}</Button>
        </div>
      )}
      {model.isReclassifying && (
        <div className="inline-info" data-testid="LibraryReclassifying">
          <Icon name="refresh" size={16} color="var(--accent)" />
          <span className="grow">{model.reclassifyingText}</span>
        </div>
      )}
    </>
  );
}

/** How far beyond the visible part of the list rows are drawn, and the height a row is taken to have until rows were drawn. */
const OverscanPx = 600;
const RowEstimatePx = 58;

/** M2: the table's rows, drawn only around what is in view: the rest is space of their measured height, or an estimate until a row was
 * drawn once (windowing.ts). A row chosen from outside the list (a filter, a refresh, a decision, Up and Down, playing another clip) is
 * scrolled into view, drawn or not. */
function ClipList({ model }: { model: LibraryModel }) {
  const list = useRef<HTMLDivElement>(null);
  const heights = useRef(new RowHeights());
  const [measured, setMeasured] = useState(0);
  const [view, setView] = useState({ top: 0, height: 800 });
  const rows = model.rows;
  // «measured» moves when a drawn row's height changed.
  const offsets = useMemo(() => heights.current.offsets(rows, RowEstimatePx), [rows, measured]);
  const { first, last } = drawnRows(offsets, view.top, view.height, OverscanPx);
  const drawn = last >= first ? rows.slice(first, last + 1) : [];

  // The list's own size, and where it is scrolled.
  useLayoutEffect(() => {
    const element = list.current;
    if (!element) return;
    const read = () => setView(v => (v.top === element.scrollTop && v.height === element.clientHeight ? v : { top: element.scrollTop, height: element.clientHeight }));
    read();
    const observer = new ResizeObserver(read);
    observer.observe(element);
    return () => observer.disconnect();
  }, []);
  // The rows whose end the list is scrolled to: the last rows, drawn for the first time, may be taller than was taken, and the end stays in view.
  const atEnd = useRef<readonly unknown[] | null>(null);
  const scrolled = () => {
    const element = list.current;
    if (element) setView(v => (v.top === element.scrollTop && v.height === element.clientHeight ? v : { top: element.scrollTop, height: element.clientHeight }));
  };

  // The drawn rows' heights, kept for when they are not drawn; and where the list is now, since a height that changed can move it without
  // a scroll event.
  useLayoutEffect(() => {
    const element = list.current;
    if (!element) return;
    if (heights.current.measure(element.querySelectorAll<HTMLElement>('.clip-row[data-clip]'), row => row.dataset.clip)) setMeasured(m => m + 1);
    if (atEnd.current === rows) element.scrollTop = element.scrollHeight;
    scrolled();
  });

  // A chosen row is brought into view once per choice: drawn, it scrolls into view; not drawn, the list scrolls to where it is and the next
  // drawing finishes the job.
  const revealing = useRef(false);
  useLayoutEffect(() => { revealing.current = model.selectedId !== null; }, [model.selectedId, model.reveal]);
  useLayoutEffect(() => {
    const element = list.current;
    if (!revealing.current || !element || model.selectedId === null) return;
    const row = element.querySelector<HTMLElement>(`#${CSS.escape('clip-' + model.selectedId)}`);
    if (row) { atEnd.current = null; row.scrollIntoView({ block: 'nearest' }); revealing.current = false; return; }
    const index = rows.findIndex(r => r.id === model.selectedId);
    if (index < 0) { revealing.current = false; return; }
    atEnd.current = null;
    const top = offsets[index]!;
    const bottom = offsets[index + 1]!;
    if (top < element.scrollTop) element.scrollTop = top;
    else if (bottom > element.scrollTop + element.clientHeight) element.scrollTop = bottom - element.clientHeight;
    scrolled();
  });

  return (
    <div ref={list} className="clip-list" role="listbox" aria-label={t('Project.Tab.Library')} tabIndex={0} data-focus-back data-testid="LibraryClips" data-rows={rows.length}
      aria-activedescendant={model.selectedId ? 'clip-' + model.selectedId : undefined}
      onScroll={e => { const el = e.currentTarget; atEnd.current = el.scrollTop > 0 && el.scrollTop + el.clientHeight >= el.scrollHeight - 1 ? rows : null; scrolled(); }}
      onKeyDown={e => {
        keepEscape(e);
        if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { e.preventDefault(); model.step(e.key === 'ArrowDown' ? 1 : -1); }
      }}>
      {model.noMatches && (
        <div style={{ marginBlock: '14px 0', marginInline: '12px 0' }}>
          <div className="small muted">{t('Clips.NoMatches')}</div>
          {model.showSearchAll && <div style={{ marginTop: 8 }}><Button kind="compact" onClick={() => model.setState('all')} testId="LibrarySearchAll">{t('Clips.SearchAll')}</Button></div>}
        </div>
      )}
      {drawn.length > 0 && <div style={{ height: offsets[first] }} aria-hidden="true" />}
      {drawn.map(clip => (
        <ClipRowView key={clip.id} clip={clip} model={model} selected={clip.id === model.selectedId} playing={model.isPlaying(clip.id)} />
      ))}
      {drawn.length > 0 && <div style={{ height: offsets[rows.length]! - offsets[last + 1]! }} aria-hidden="true" />}
    </div>
  );
}

const OrderBy: Record<string, string> = {
  [LibraryColumns.Clip]: 'Clips.Order.ByClip',
  [LibraryColumns.Character]: 'Clips.Order.ByCharacter',
  [LibraryColumns.Category]: 'Clips.Order.ByCategory',
  [LibraryColumns.State]: 'Clips.Order.ByState',
};

/** 227 A: a header that orders the table. While it orders, its title is white with ↑ or ↓; under the pointer it shows ↕; its tooltip says
 * what the next click does, and a screen reader hears how it orders now. */
function OrderHead({ model, column, label, testId }: { model: LibraryModel; column: string; label: string; testId: string }) {
  const ordering = model.order.column === column;
  const descending = ordering && model.order.descending;
  const state = column === LibraryColumns.State;
  const tip = !ordering ? t(OrderBy[column]!)
    : !descending ? t(state ? 'Clips.Order.Next.PublishedFirst' : 'Clips.Order.Next.Descending')
    : t('Clips.Order.Next.Newest');
  const name = !ordering ? label
    : tf(state ? (descending ? 'Clips.Order.Now.PublishedFirst' : 'Clips.Order.Now.DoubtfulFirst')
      : descending ? 'Clips.Order.Now.Descending' : 'Clips.Order.Now.Ascending', { column: label });
  return (
    <button type="button" className={'order-head' + (ordering ? ' on' : '')} title={tip} aria-label={name} data-testid={testId}
      data-order={ordering ? (descending ? 'descending' : 'ascending') : undefined} onClick={() => model.orderBy(column)}>
      <span>{label}</span>
      <Icon name={!ordering ? 'upDown' : descending ? 'down' : 'up'} size={13} />
    </button>
  );
}

function Table({ model }: { model: LibraryModel }) {
  return (
    <div className="panel library-table" data-testid="LibraryTable">
      <Filters model={model} />
      {/* 227 A: a click orders by the column from A to Z, another from Z to A, a third goes back to «Más recientes primero». */}
      <div className="clip-grid clip-head">
        <span />
        <OrderHead model={model} column={LibraryColumns.Clip} label={t('Clips.Column.Clip')} testId="LibraryOrderClip" />
        <OrderHead model={model} column={LibraryColumns.Character} label={t('Clips.Column.Character')} testId="LibraryOrderCharacter" />
        <OrderHead model={model} column={LibraryColumns.Category} label={t('Clips.Column.Category')} testId="LibraryOrderCategory" />
        <OrderHead model={model} column={LibraryColumns.State} label={t('Clips.Column.State')} testId="LibraryOrderState" />
      </div>
      <ClipList model={model} />
      {model.notice && (
        <div className="library-notice" role="status" data-testid="LibraryNotice">
          <Icon name="check" size={15} color="var(--active)" />
          <span>{model.notice.text}</span>
          {model.notice.undo !== null && (
            <Button kind="compact" icon="undo" onClick={() => void model.undo(model.notice!.undo!)} testId="LibraryNoticeUndo">{t('Clips.Edit.Undo')}</Button>
          )}
        </div>
      )}
    </div>
  );
}

/** A character or category choice by id, with a hint in the warning color while none is chosen. */
function Choice({ value, options, hint, label, onChange, testId }: {
  value: string | null; options: { id: string; name: string }[]; hint: string; label: string; onChange: (id: string | null) => void; testId?: string;
}) {
  return (
    <select className={'field choice' + (value === null ? ' unset' : '')} value={value ?? ''} onChange={e => onChange(e.target.value || null)} onKeyDown={keepEscape}
      aria-label={label} data-testid={testId}>
      {value === null && <option value="">{hint}</option>}
      {options.map(o => <option key={o.id} value={o.id}>{o.name}</option>)}
    </select>
  );
}

const DecisionIcon = { ok: ['check', 'var(--active)'], doubt: ['alert', 'var(--warning)'], fact: ['info', 'var(--secondary)'] } as const;

/** A failed action at the editor, with «Reintentar» and «Descartar los cambios» (D112 point 11). */
function SaveError({ model, draft }: { model: LibraryModel; draft: ClipDraft }) {
  // D254: the decision is inside the editor's scroll, so a failure that appears there is brought into view.
  const box = useRef<HTMLDivElement>(null);
  const failed = draft.saveError !== null;
  useEffect(() => { if (failed) box.current?.scrollIntoView({ block: 'nearest' }); }, [failed]);
  if (!draft.saveError) return null;
  return (
    <div ref={box} className="banner err" role="alert" style={{ padding: '10px 12px', marginBottom: 10 }} data-testid="EditorSaveError">
      <Icon name="alert" size={16} color="var(--error)" />
      <div className="grow">
        <div style={{ fontSize: 13 }}>{draft.saveError}</div>
        <div className="small secondary" style={{ marginTop: 3 }}>{t('Clips.Edit.KeptHere')}</div>
        <div className="row" style={{ marginTop: 8 }}>
          <Button kind="compact" onClick={() => void (draft.retry ?? (() => model.save()))()} disabled={draft.saving} testId="EditorRetry">{draft.retryText}</Button>
          <Button kind="compact" onClick={() => model.discard()} testId="EditorDiscard">{t('Clips.Edit.Discard')}</Button>
        </div>
      </div>
    </div>
  );
}

/** A composed clip (156 A, 159 B): no edges or undo; its pieces with their takes, ▶ of each, and «Categoría» when it came without one. */
function ComposedEditor({ model, draft, onAdjust }: { model: LibraryModel; draft: ClipDraft; onAdjust: (clip: ClipDto) => void }) {
  const clip = draft.clip;
  const pieces = clip.pieces ?? [];
  const playing = model.editorPlaying;
  const pill: PillKind = clip.state === 'Published' ? 'ok' : clip.state === 'Rejected' ? '' : 'warn';
  // 159 B: a line without a category, or whose category is no longer one of the project's speech categories, chooses one here.
  const choosing = !draft.isRejected && (clip.categoryId === null || !draft.categoryChoices.some(c => c.id === clip.categoryId));
  const categories = draft.categoryChoices.map(c => ({ id: c.id, name: c.name }));
  const chosen = draft.fragments[0]?.categoryId ?? null;
  // While the line plays, the waveform's playhead follows it, read 25 times a second here rather than redrawing the whole page.
  const [played, setPlayed] = useState(-1);
  useEffect(() => {
    if (!playing) { setPlayed(-1); return; }
    const read = () => setPlayed(model.playedMs);
    read();
    const timer = window.setInterval(read, 40);
    return () => window.clearInterval(timer);
  }, [playing, model]);
  return (
    <div className="clip-editor" data-testid="ClipEditor" data-clip={clip.id} data-composed="true">
      <div className="clip-editor-scroll">
        <div className="row" style={{ alignItems: 'flex-start', gap: 12 }}>
          <PlayButton playing={playing} onClick={() => model.playEditor()} testId="ClipDetailPlay" top />
          <div className="grow">
            <div className="clip-editor-title" data-testid="ClipDetailTitle" dir={textDirection(clip.text)}>{title(clip)}</div>
            {under(clip) && <div className="small secondary" style={{ marginTop: 2, fontSize: 13 }}>{under(clip)}</div>}
          </div>
        </div>
        <div className="row" style={{ gap: 8, marginTop: 10, flexWrap: 'wrap' }}>
          <span className="composed-mark big" data-testid="ComposedPieces"><Icon name="grid" size={12} />{piecesChip(pieces.length)}</span>
          <Pill kind={pill} testId="ClipDetailState">{stateText(clip)}</Pill>
          <span className="small muted" data-testid="ClipDetailMeta">{composedMeta(clip)}</span>
          <LevelChip gainDb={model.levelOf(clip.id)} />
        </div>
        <div className="secondary" style={{ fontSize: 13, marginTop: 6 }} data-testid="ClipDetailReason">{editorReason(clip)}</div>
        <div style={{ marginTop: 12 }}><ComposedWave peaks={draft.peaks} pieces={pieces} testId="ComposedWave" positionMs={played} durationMs={clip.durationMs} /></div>
        <div style={{ marginTop: draft.error ? 8 : 0 }}><ErrorText message={draft.error} testId="EditorError" /></div>
        <div style={{ marginTop: 12 }} data-testid="ComposedPieceRows">
          {pieces.map((piece, i) => (
            <PieceRow key={i} index={i} piece={piece} take={piece.take} playing={model.isPlaying(`piece:${clip.id}:${i}`)} busy={draft.saving || !draft.isPending}
              onTake={take => void model.setTake(i, take)} onPlay={() => model.playPiece(clip, i)}
              scene={inScene(pieces, i)}
              edges={draft.isPending && !inScene(pieces, i) ? {
                projectId: model.projectId, value: model.pieceEdges(clip, i), onCommit: next => model.setPieceEdges(i, next), playedMs: () => model.playedMs,
                panel: model.edgePanel(clip, i), onPanel: state => model.setEdgePanel(clip, i, state),
              } : undefined} />
          ))}
        </div>
        <div className="row small secondary" style={{ gap: 8, marginTop: 10, alignItems: 'flex-start' }} data-testid="ComposedNever">
          <Icon name="info" size={14} /><span>{tf('Clips.Composed.Never', { voice: clip.voiceName ?? '' })}</span>
        </div>

      <div className="clip-editor-decision" data-testid="ClipEditorDecision">
        <SaveError model={model} draft={draft} />
        {draft.saving && <div className="small secondary" style={{ marginBottom: 8 }} data-testid="EditorSaving">{draft.savingText}</div>}
        {choosing && (
          <div className="composed-category">
            <div>
              <div className="label">{t('Clips.Composed.Category')}</div>
              <Choice value={chosen} options={categories} hint={t('Clips.Composed.ChooseCategory')} label={t('Clips.Composed.Category')}
                onChange={id => draft.setFragment(0, { categoryId: id })} testId="ComposedCategory" />
            </div>
            {chosen === null && <span className="warn-text row" style={{ gap: 6, fontSize: 13 }} data-testid="ComposedCategoryHint"><Icon name="info" size={14} />{t('Clips.Composed.CategoryHint')}</span>}
          </div>
        )}
        <div className="row" style={{ gap: 8, flexWrap: 'wrap' }}>
          <Button kind="compact primary" icon={draft.isRejected ? 'undo' : 'check'} onClick={() => void model.save()} disabled={!draft.canMain} testId="EditorMain">{draft.mainText}</Button>
          {draft.isPending && <Button kind="compact" icon="skip" onClick={() => model.skip()} disabled={draft.saving} testId="EditorSkip">{t('Clips.Edit.Skip')}</Button>}
          {!draft.isRejected && <Button kind="compact danger" icon="close" onClick={() => void model.reject()} disabled={draft.saving} testId="EditorReject">{t('Clips.Edit.Reject')}</Button>}
          {draft.isRejected && <Button kind="compact danger" icon="trash" onClick={() => void model.deleteRejected([draft.id])} disabled={draft.saving} title={t('Clips.Edit.Delete.Tip')} testId="EditorDelete">{t('Clips.Edit.Delete')}</Button>}
          <span className="grow" />
          {clip.voiceId !== null && <Button kind="compact" icon="grid" onClick={() => onAdjust(clip)} disabled={draft.saving} testId="EditorAdjust">{t('Clips.Composed.Adjust')}</Button>}
        </div>
      </div>
      </div>
    </div>
  );
}

/** The coverage table (156 B, turned by 167 A, D228): one row per active category, one column per character with clips, «R +C» in each cell
 * on a light heat by how many; it grows downwards only, never sideways. */
function Coverage({ model }: { model: LibraryModel }) {
  const categories = model.coverageColumns;
  const rows = model.coverage;
  const template = `minmax(120px, 1.3fr) repeat(${rows.length}, minmax(0, 1fr))`;
  const most = Math.max(1, ...rows.flatMap(r => r.cells.map(c => c.real + c.doubtful + c.composed)));
  // «Clips reales · +dudosos · +compuestas dudosas»: each «+» part in its cell number's colour.
  const legend = t('Clips.Coverage.Legend').split(/(?=\+)/);
  return (
    <div className="panel library-table" data-testid="LibraryCoverage">
      <div className="spread" style={{ marginBottom: 10 }}>
        <ViewSwitch model={model} />
        <span className="small secondary" data-testid="CoverageLegend">
          {legend[0]}{legend[1] !== undefined && <span className="warning-text">{legend[1]}</span>}{legend[2] !== undefined && <span className="violet-text">{legend[2]}</span>}
        </span>
      </div>
      {rows.length === 0 ? <div className="small muted">{t('Clips.Coverage.Empty')}</div> : (
        <div className="coverage-scroll">
          <div className="coverage-grid coverage-head" style={{ gridTemplateColumns: template }}>
            <span>{t('Library.Coverage.Category')}</span>
            {rows.map(r => <span key={r.voiceId} className="ellipsis" data-testid="CoverageCharacter" data-voice={r.voiceId}>{r.name}</span>)}
          </div>
          {categories.map((category, k) => (
            <div key={category.id} className="coverage-grid coverage-row" style={{ gridTemplateColumns: template }} data-testid="CoverageRow" data-category={category.id}>
              <span><span className="catchip">{category.name}</span></span>
              {rows.map(row => {
                const cell = row.cells[k]!;
                const selected = model.cell?.voiceId === row.voiceId && model.cell.categoryId === cell.categoryId;
                const count = cell.real + cell.doubtful + cell.composed;
                const empty = count === 0;
                // A light heat by how many clips the cell has, the most in the table at its strongest.
                const heat = empty || selected ? undefined : { background: `rgba(88, 166, 255, ${(0.06 + 0.24 * count / most).toFixed(3)})` };
                return (
                  <button key={row.voiceId} type="button" className={'coverage-cell' + (selected ? ' on' : '')} disabled={empty} style={heat}
                    onClick={() => model.chooseCell({ voiceId: row.voiceId, categoryId: cell.categoryId })} data-testid="CoverageCell" data-category={cell.categoryId}
                    data-voice={row.voiceId} data-real={cell.real} data-doubtful={cell.doubtful} data-composed={cell.composed} aria-pressed={selected}>
                    {empty ? <span className="muted">—</span> : <>{number(cell.real)}{cell.doubtful > 0 && <span className="warning-text"> +{number(cell.doubtful)}</span>}
                      {cell.composed > 0 && <span className="violet-text"> +{number(cell.composed)}</span>}</>}
                  </button>
                );
              })}
            </div>
          ))}
        </div>
      )}
      <div className="small secondary" style={{ marginTop: 12 }}>{t('Clips.Coverage.Note')}</div>
      {model.notice && (
        <div className="library-notice" role="status" data-testid="LibraryNotice">
          <Icon name="check" size={15} color="var(--active)" /><span>{model.notice.text}</span>
        </div>
      )}
    </div>
  );
}

/** The chosen cell's clips (156 B): published real ones and composed lines, each playable; a pending composed line is approved or rejected here. */
function CoveragePanel({ model }: { model: LibraryModel }) {
  const cell = model.cell;
  if (!cell) return <div className="small muted">{t('Clips.Coverage.Note')}</div>;
  const clips = model.cellClips;
  const voice = model.coverage.find(r => r.voiceId === cell.voiceId)?.name ?? '';
  const category = model.coverageColumns.find(c => c.id === cell.categoryId)?.name ?? '';
  const selected = model.coverageSelected;
  const peaks = selected?.composed ? model.peaksFor(selected.id) : null;
  return (
    <div className="clip-editor" data-testid="CoveragePanel">
      <div className="clip-editor-scroll">
        <div className="spread">
          <span className="clip-editor-title" data-testid="CoverageCellTitle">{tf('Clips.Coverage.Cell', { voice, category })}</span>
          <span className="small secondary" data-testid="CoverageCellCounts">
            {tf('Clips.Coverage.Counts', { real: number(clips.filter(c => c.state === 'Published').length),
              doubtful: number(clips.filter(c => !c.composed && c.state === 'Pending').length), composed: number(clips.filter(c => c.composed && c.state === 'Pending').length) })}
          </span>
        </div>
        <div style={{ marginTop: 12 }}>
          {clips.map(clip => (
            <div key={clip.id} className={'coverage-clip' + (clip.id === model.coverageClip ? ' on' : '')} onClick={() => model.chooseCoverageClip(clip.id)}
              role="button" tabIndex={0} aria-pressed={clip.id === model.coverageClip}
              onKeyDown={e => { if (e.target === e.currentTarget && (e.key === 'Enter' || e.key === ' ')) { e.preventDefault(); model.chooseCoverageClip(clip.id); } }}
              data-testid="CoverageClip" data-clip={clip.id} data-state={clip.state} data-composed={clip.composed}>
              <PlayButton playing={model.isPlaying(clip.id)} onClick={() => model.playCoverage(clip.id)} testId="CoverageClipPlay" top />
              <div className="grow" style={{ minWidth: 0 }}>
                <div className="strong clip-title" dir={textDirection(clip.text)}>{title(clip)}</div>
                <div className="row" style={{ gap: 8, marginTop: 3 }}>
                  {clip.composed && <ComposedMark />}
                  <span className="small" style={{ color: stateColor(clip) }}>{stateText(clip)}</span>
                </div>
              </div>
            </div>
          ))}
        </div>
        {selected?.composed && <div style={{ marginTop: 12 }}><ComposedWave peaks={peaks} pieces={selected.pieces ?? []} testId="CoverageWave" /></div>}
        <div style={{ marginTop: 8 }}><ErrorText message={model.coverageError} testId="CoverageError" /></div>
      </div>
      {selected?.composed && selected.state === 'Pending' && (
        <div className="clip-editor-foot row" style={{ gap: 10 }}>
          <Button kind="primary" icon="check" onClick={() => void model.decideCoverage(true)} disabled={model.coverageBusy} testId="CoverageApprove">{t('Clips.Coverage.Approve')}</Button>
          <Button kind="danger" icon="close" onClick={() => void model.decideCoverage(false)} disabled={model.coverageBusy} testId="CoverageReject">{t('Clips.Coverage.Reject')}</Button>
        </div>
      )}
    </div>
  );
}

function Editor({ model, draft }: { model: LibraryModel; draft: ClipDraft }) {
  const clip = draft.clip;
  const playing = model.editorPlaying;
  const pill: PillKind = clip.state === 'Published' ? 'ok' : clip.state === 'Rejected' ? '' : 'warn';
  const editing = !draft.isRejected;
  const voices = draft.voiceChoices.map(v => ({ id: v.id, name: v.name }));
  const categories = draft.categoryChoices.map(c => ({ id: c.id, name: c.name }));
  const single = draft.fragments.length === 1 ? draft.fragments[0]! : null;
  const who = t('Clips.Edit.ChooseWho');
  const hint = draft.hint;
  const wave = useWaveHeight();
  return (
    <div className="clip-editor" data-testid="ClipEditor" data-clip={clip.id}>
      <div className="clip-editor-scroll" ref={wave.scroll} data-testid="ClipEditorScroll">
        <div className="row" style={{ alignItems: 'flex-start', gap: 12 }}>
          <PlayButton playing={playing} onClick={() => model.playEditor()} testId="ClipDetailPlay" top />
          <div className="grow">
            <div className="clip-editor-title" data-testid="ClipDetailTitle" dir={textDirection(clip.text)}>{title(clip)}</div>
            {under(clip) && <div className={'small' + (underMuted(clip) ? ' muted' : ' secondary')} style={{ marginTop: 2, fontSize: 13 }}>{under(clip)}</div>}
            <div className="small muted" style={{ marginTop: 4 }} data-testid="ClipDetailMeta">{meta(clip)}</div>
          </div>
        </div>
        <div className="row" style={{ gap: 8, marginTop: 10, flexWrap: 'wrap' }}>
          <Pill kind={pill} testId="ClipDetailState">{stateText(clip)}</Pill>
          <span className="secondary" style={{ fontSize: 13 }} data-testid="ClipDetailReason">{editorReason(clip)}</span>
          <LevelChip gainDb={model.levelOf(clip.id)} />
        </div>

        <div className="row clip-wave-row">
          {draft.context && (
            <button type="button" className="btn side" onClick={() => draft.widen(true)} disabled={!draft.canMoreBefore} title={t('Clips.Edit.MoreBefore')}
              aria-label={t('Clips.Edit.MoreBefore')} data-testid="EditorMoreBefore"><Icon name="chevronLeft" size={14} /></button>
          )}
          <div className="grow">
            <ClipWave height={wave.height} peaks={draft.peaks} duration={draft.viewDuration} showRange={editing} rangeStart={draft.rangeStart} rangeEnd={draft.rangeEnd}
              position={draft.position} originalStart={draft.originalStart} originalEnd={draft.originalEnd} cuts={draft.cutMarks}
              minRange={MinFragmentMs} maxRange={draft.maxRange} origin={draft.origin} label={title(clip)}
              onRangeStart={ms => draft.setRangeStart(ms)} onRangeEnd={ms => draft.setRangeEnd(ms)} onCuts={cuts => draft.setCutMarks(cuts)}
              onSeek={ms => draft.setPosition(ms)} />
          </div>
          {draft.context && (
            <button type="button" className="btn side" onClick={() => draft.widen(false)} disabled={!draft.canMoreAfter} title={t('Clips.Edit.MoreAfter')}
              aria-label={t('Clips.Edit.MoreAfter')} data-testid="EditorMoreAfter"><Icon name="chevronRight" size={14} /></button>
          )}
        </div>
        <div style={{ marginTop: draft.error ? 8 : 0 }}><ErrorText message={draft.error} testId="EditorError" /></div>

        <div className="spread" style={{ marginTop: 10 }}>
          <div className="segment" role="radiogroup">
            <button type="button" role="radio" aria-checked={!draft.context} className={!draft.context ? 'on' : ''} onClick={() => draft.setContext(false)}
              data-testid="EditorClipView">{t('Clips.Edit.ClipView')}</button>
            <button type="button" role="radio" aria-checked={draft.context} className={draft.context ? 'on' : ''} onClick={() => draft.setContext(true)}
              data-testid="EditorContextView">{t('Clips.Edit.ContextView')}</button>
          </div>
          <span className="small secondary" data-testid="EditorTime">{draft.timeText}</span>
        </div>
        <div className="row clip-actions">
          <Button kind="compact primary" icon={playing ? 'stop' : 'play'} onClick={() => model.playEditor()} testId="EditorListen">{t('Clips.Edit.Listen')}</Button>
          {editing && (
            <span title={t('Clips.Edit.SplitHelp')}>
              <Button kind="compact" icon="scissors" onClick={() => draft.split()} disabled={!draft.canSplit} testId="EditorSplit">{t('Clips.Edit.Split')}</Button>
            </span>
          )}
          {editing && (
            <span title={draft.joinTooltip} data-testid="EditorJoinHelp">
              <Button kind="compact" icon="join" onClick={() => draft.toggleJoin()} disabled={!draft.canJoin} testId="EditorJoin">{draft.joinText}</Button>
            </span>
          )}
          <Button kind="compact" icon="undo" onClick={() => model.undoEditor()} disabled={!draft.canUndo} testId="EditorUndo">{draft.undoText}</Button>
          {draft.cuts.length > 0 && <Button kind="compact" onClick={() => draft.clearCuts()} testId="EditorClearCuts">{t('Clips.Edit.ClearCuts')}</Button>}
        </div>
        {draft.joined && <div className="small secondary" style={{ marginTop: 2 }} data-testid="EditorJoined">{draft.joinedText}</div>}

        {single && (
          <div className="clip-choices">
            <div>
              <div className="label">{t('Clips.Detail.Character')}</div>
              <Choice value={single.voiceId} options={voices} hint={who} label={t('Clips.Detail.Character')} onChange={id => draft.setFragment(0, { voiceId: id })} testId="EditorCharacter" />
            </div>
            <div>
              <div className="label">{t('Clips.Detail.Category')}</div>
              <Choice value={single.categoryId} options={categories} hint={t('Clips.Edit.ChooseCategory')} label={t('Clips.Detail.Category')}
                onChange={id => draft.setFragment(0, { categoryId: id })} testId="EditorCategory" />
            </div>
          </div>
        )}
        {draft.fragments.length > 1 && (
          <div style={{ marginTop: 10 }} data-testid="EditorFragments">
            <div className="label">{t('Clips.Edit.Fragments')}</div>
            {draft.fragments.map((f, i) => (
              <div key={f.number} className="panel raised fragment-row" data-testid="EditorFragment">
                <span className="fragment-number">{number(f.number)}</span>
                <div style={{ minWidth: 0 }}>
                  <div className="strong" style={{ fontSize: 13 }}>{tf('Clips.Edit.Fragment', { n: number(f.number) })}</div>
                  <div className="small secondary">{seconds(f.end - f.start)}</div>
                </div>
                <Choice value={f.voiceId} options={voices} hint={who} label={t('Clips.Detail.Character')} onChange={id => draft.setFragment(i, { voiceId: id })} />
                <Choice value={f.categoryId} options={categories} hint={t('Clips.Edit.ChooseCategory')} label={t('Clips.Detail.Category')} onChange={id => draft.setFragment(i, { categoryId: id })} />
              </div>
            ))}
          </div>
        )}

        {/* D254: the decision just below the character and the category. */}
        <div className="clip-editor-decision" data-testid="ClipEditorDecision">
          <SaveError model={model} draft={draft} />
          {draft.saving && <div className="small secondary" style={{ marginBottom: 8 }} data-testid="EditorSaving">{draft.savingText}</div>}
          <div className="row" style={{ gap: 8, flexWrap: 'wrap' }}>
            <Button kind="compact primary" icon={draft.isRejected ? 'undo' : 'check'} onClick={() => void model.save()} disabled={!draft.canMain} testId="EditorMain">{draft.mainText}</Button>
            {draft.isPending && <Button kind="compact" icon="skip" onClick={() => model.skip()} disabled={draft.saving} testId="EditorSkip">{t('Clips.Edit.Skip')}</Button>}
            {!draft.isRejected && <Button kind="compact danger" icon="close" onClick={() => void model.reject()} disabled={draft.saving} testId="EditorReject">{t('Clips.Edit.Reject')}</Button>}
            {draft.isRejected && <Button kind="compact danger" icon="trash" onClick={() => void model.deleteRejected([draft.id])} disabled={draft.saving} title={t('Clips.Edit.Delete.Tip')} testId="EditorDelete">{t('Clips.Edit.Delete')}</Button>}
            {hint && <span className="warn-text" style={{ fontSize: 13 }} data-testid="EditorHint">{hint}</span>}
          </div>
        </div>

        <div className="secondary" style={{ fontSize: 12, margin: '12px 0 4px' }}>{t('Clips.Detail.How')}</div>
        <div className="decisions" data-testid="ClipDetailHow">
          {decisions(clip, locale()).map((line, i) => (
            <span key={i} className="decision"><Icon name={DecisionIcon[line.kind][0]} size={13} color={DecisionIcon[line.kind][1]} /><span>{line.text}</span></span>
          ))}
        </div>
        {/* D241: the language model's own words for its category and its check, in English as it wrote them. */}
        {clip.modelReason !== null && <div className="small secondary" style={{ marginTop: 6 }} data-testid="ClipDetailModelReason">{tf('Clips.Detail.ModelReason', { reason: clip.modelReason })}</div>}
        {clip.checkReason !== null && <div className="small secondary" style={{ marginTop: 3 }} data-testid="ClipDetailCheckReason">{tf('Clips.Detail.CheckReason', { reason: clip.checkReason })}</div>}
        {!clip.composed && clip.kind === 'Speech' && clip.modelReason === null && clip.checkReason === null
          && <div className="small muted" style={{ marginTop: 6 }} data-testid="ClipDetailNoReason">{t('Clips.Detail.NoReason')}</div>}
      </div>
    </div>
  );
}

/** D251 (180 A3): «Volumen igualado · +21 dB» while the project evens out its clips. */
function LevelChip({ gainDb }: { gainDb: number | null }) {
  if (gainDb === null) return null;
  return (
    <span className="level-chip" title={t('Library.Level.Tip')} data-testid="ClipDetailLevel">
      <Icon name="level" size={12} />{tf('Library.Level.Chip', { gain: levelText(gainDb) })}
    </span>
  );
}

/** D254 (182 B): the published clips of each active category, what a .cvo would hold, for the character filter. A click filters the Library by
 * the category exactly as its list does, and the list is where the filter is taken off. */
function CategoryGrid({ model }: { model: LibraryModel }) {
  if (model.categoryGrid.length === 0) return null;
  const who = model.characters.find(o => o.id === model.character)?.name ?? t('Clips.Filter.AllCharacters');
  return (
    <div className="panel category-grid" data-testid="LibraryCategoryGrid">
      <div className="spread" style={{ marginBottom: 7 }}>
        <span className="strong ellipsis" style={{ fontSize: 13 }}>{t('Library.Grid.Title')}</span>
        <span className="small secondary nowrap" data-testid="LibraryCategoryGridTotal">{tf('Library.Grid.Total', { who, count: number(model.categoryGridTotal) })}</span>
      </div>
      <div className="category-cells">
        {model.categoryGrid.map(c => (
          <button key={c.id} type="button" className={'category-cell' + (c.count === 0 ? ' empty' : '') + (model.category === c.id ? ' on' : '')} disabled={!c.listed}
            aria-pressed={model.category === c.id} title={tf(c.listed ? 'Library.Grid.Tip' : 'Library.Grid.TipEmpty', { category: c.name })}
            aria-label={tf('Library.Grid.Cell', { category: c.name, count: number(c.count) })} onClick={() => model.setCategory(c.id)}
            data-testid="LibraryCategoryCell" data-category={c.id} data-count={c.count}>
            <span className="ellipsis">{c.name}</span><b>{c.count === 0 ? '—' : number(c.count)}</b>
          </button>
        ))}
      </div>
    </div>
  );
}

export function LibraryTab({ model, onShowExtraction, onAdjust }: { model: LibraryModel; onShowExtraction: () => void; onAdjust: (clip: ClipDto) => void }) {
  useLanguage();
  const [editorWidth, setEditorWidth] = useState(readWidth);
  const [tableHeight, setTableHeight] = useState(() => readSize(TableHeightKey, null, 120));
  const [clipOpen, setClipOpen] = useState(false);
  const split = useRef<HTMLDivElement>(null);
  // The drag's start, and the size its last move gave: the pointer can let go before React draws that move, so what is kept is read here,
  // not from the size this render saw.
  const dragging = useRef<{ at: number; size: number; now: number } | null>(null);
  // The vertical window (240 A with B, 244 B): side by side while both fit, one above the other in a page taller than wide, the list and the
  // clip one at a time in a page too narrow and wider than tall, or as «Colocación» says.
  const arrange = useArrangement('library');
  const room = useRoom(split, [model.hasClips, model.loaded]);
  const layout = room.width === 0 ? 'beside' : layoutFor(arrange, room.width, room.height, room.width >= TableNeed + DividerWidth + EditorMin, true);
  const turns = layout === 'turns';
  // One at a time, the page goes back to the list when no clip is chosen, or when the page is no longer one at a time.
  useEffect(() => { if (!turns || model.selectedId === null) setClipOpen(false); }, [turns, model.selectedId]);

  // The width kept fits the page shown now: the table keeps its minimum.
  useEffect(() => {
    const element = split.current;
    if (!element) return;
    const observer = new ResizeObserver(() => {
      const room = element.clientWidth - TableMin - DividerWidth;
      setEditorWidth(w => (room >= EditorMin && w > room ? room : w));
    });
    observer.observe(element);
    return () => observer.disconnect();
  }, [model.hasClips]);

  if (!model.loaded) return <div className="center-fill"><span className="spinner" /></div>;
  if (model.isEmpty) return (
    <div className="panel center-fill" data-testid="LibraryEmpty">
      <div className="stack" style={{ width: 620, textAlign: 'center' }}>
        <div className="empty-ico" style={{ alignSelf: 'center' }}><Icon name="wave" size={30} color="var(--accent)" /></div>
        <div className="section-title" style={{ fontSize: 26, marginTop: 18 }}>{t('Clips.Empty.Title')}</div>
        <div className="subtitle" style={{ marginTop: 12 }}>{t('Clips.Empty.Text')}</div>
        <div className="row" style={{ justifyContent: 'center', marginTop: 18 }}>
          <Button kind="accent-outline" icon="arrow" onClick={onShowExtraction} testId="LibraryShowExtraction">{t('Clips.Empty.Show')}</Button>
        </div>
      </div>
    </div>
  );

  // D113: drag to make the table or the editor wider, or, one above the other, the table taller; the size is kept for the next time.
  const rows = layout === 'stacked';
  const swap = arrange.secondFirst;
  const tableShown = rows ? Math.min(Math.max(tableHeight ?? room.height * 0.55, 160), Math.max(160, room.height - DividerWidth - 320)) : 0;
  const down = (e: ReactPointerEvent<HTMLDivElement>) => {
    if (e.button !== 0) return;
    e.preventDefault();
    dragging.current = rows ? { at: e.clientY, size: tableShown, now: tableShown } : { at: e.clientX, size: editorWidth, now: editorWidth };
    e.currentTarget.setPointerCapture(e.pointerId);
  };
  const move = (e: ReactPointerEvent<HTMLDivElement>) => {
    const start = dragging.current;
    if (!start || !split.current) return;
    if (rows) {
      const moved = (e.clientY - start.at) * (swap ? -1 : 1);
      start.now = Math.round(Math.min(Math.max(start.size + moved, 160), Math.max(160, split.current.clientHeight - DividerWidth - 320)));
      setTableHeight(start.now);
      return;
    }
    const room = split.current.clientWidth - TableMin - DividerWidth;
    const moved = (e.clientX - start.at) * (swap ? -1 : 1);
    start.now = Math.round(Math.min(Math.max(start.size - moved, EditorMin), Math.max(EditorMin, room)));
    setEditorWidth(start.now);
  };
  const up = () => {
    const ended = dragging.current;
    if (!ended) return;
    dragging.current = null;
    if (rows) writeSize(TableHeightKey, ended.now); else writeWidth(ended.now);
  };

  const beside = `minmax(${TableMin}px, 1fr) ${DividerWidth}px ${editorWidth}px`;
  const style = layout === 'beside' ? { gridTemplateColumns: swap ? `${editorWidth}px ${DividerWidth}px minmax(${TableMin}px, 1fr)` : beside }
    : rows ? { gridTemplateColumns: 'minmax(0, 1fr)', gridTemplateRows: swap ? `minmax(0, 1fr) ${DividerWidth}px ${tableShown}px` : `${tableShown}px ${DividerWidth}px minmax(0, 1fr)` }
      : { gridTemplateColumns: 'minmax(0, 1fr)', gridTemplateRows: 'minmax(0, 1fr)' };
  const at = model.rows.findIndex(r => r.id === model.selectedId);
  // 240 B: a click on a row, not on its ▶, or Enter, opens the clip in the whole page.
  const open = (e: ReactMouseEvent<HTMLDivElement>) => {
    const target = e.target as HTMLElement;
    if (turns && target.closest('[data-testid="ClipRow"]') && !target.closest('button')) setClipOpen(true);
  };
  const openByKey = (e: ReactKeyboardEvent<HTMLDivElement>) => { if (turns && e.key === 'Enter' && model.selectedId !== null) setClipOpen(true); };
  // One at a time, the list is drawn again when it comes back, its chosen clip in sight (its rows are measured only while shown).
  const table = turns && clipOpen ? null : (
    <div key="table" className="library-turn" onClick={open} onKeyDown={openByKey}>
      {model.view === 'coverage' ? <Coverage model={model} /> : <Table model={model} />}
    </div>
  );
  const side = (
      <div key="side" className={'library-side' + (turns ? ' with-bar' : '')} hidden={turns && !clipOpen}>
        {turns && (
          <div className="library-deck-bar" data-testid="LibraryDeckBar">
            <Button icon="back" onClick={() => setClipOpen(false)} testId="LibraryDeckBack">{t('Clips.Deck.Back')}</Button>
            <span className="grow small secondary ellipsis" data-testid="LibraryDeckWhere">{tf('Clips.Deck.Where', { n: number(at + 1), count: number(model.rows.length) })}</span>
            <Button icon="chevronLeft" onClick={() => model.step(-1)} testId="LibraryDeckPrevious">{t('Clips.Deck.Previous')}</Button>
            <Button onClick={() => model.step(1)} testId="LibraryDeckNext">{t('Clips.Deck.Next')} ›</Button>
          </div>
        )}
        <div className="panel library-detail" data-testid="LibraryDetail">
          {model.view === 'coverage' ? <CoveragePanel model={model} />
            : model.draft ? (model.draft.clip.composed
              ? <ComposedEditor key={model.draft.id} model={model} draft={model.draft} onAdjust={onAdjust} />
              : <Editor key={model.draft.id} model={model} draft={model.draft} />)
            : <div className="small muted">{t('Clips.Detail.Choose')}</div>}
        </div>
        {model.view === 'clips' && <CategoryGrid model={model} />}
      </div>
  );
  const divider = (
    <div key="divider" className={'library-divider' + (rows ? ' rows' : '')} title={t(rows ? 'Clips.Divider.Rows' : 'Clips.Divider')}
      aria-label={t(rows ? 'Clips.Divider.Rows' : 'Clips.Divider')} role="separator"
      aria-orientation={rows ? 'horizontal' : 'vertical'} hidden={turns}
      onPointerDown={down} onPointerMove={move} onPointerUp={up} onPointerCancel={up} data-testid="LibraryDivider" data-width={editorWidth}><i /></div>
  );

  return (
    <div ref={split} className={'library ' + layout} style={style} data-testid="Library" data-layout={layout}>
      {swap ? [side, divider, table] : [table, divider, side]}
    </div>
  );
}
