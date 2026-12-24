// L3.2: the «Fuentes» tab (41 B with S4's 53 A columns, D80, D158), the Desktop's SourcesViewModel one to one: one table with folders
// unfolding into their episodes, the language in the row with ✓ for a doubtful one, the state as a pill, a bar or a line, «Voces
// que se oyen», the row's menu, the 41 sheet's page conditions, the empty project (42 C) and the preview panel (43 A). The browser
// adds (D157): files dropped from the file manager are uploaded, each with its bar, then added like chosen files; a dropped folder
// says how to add it; Ctrl+V with a link opens «Añadir fuente» on it. D235 (170 C): an unfolded folder has a filter («Todos · En la
// carpeta · Ya no están · Excluidos»), a check box per episode (Shift+click takes a range) and, for the
// selection, «Mantener y no avisar más», «Excluir del proyecto…» (or «Incluir de nuevo») and «Quitar del proyecto…».
// M2 (D248, 178 B): a folder of more than 200 files opens folded, and unfolded it draws only the files in view (windowing.ts), with the
// same filter, check boxes, select-all and Shift+click; while the project's work is paused a file stopped or not copied yet says «En pausa»
// with an amber dot, and a folder not fully prepared says «En pausa · N de M».
// D299: as in Proyectos, each file has a bin on the row under the pointer, its «⋯» and a right click; the folder's «⋯» and a selected
// file's menu act on the selected ones, whose count shows beside the filter. There is no bar under the files any more.
import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { layoutFor, useArrangement, useOffer, useRoom } from '../arrange';
import { api, ApiError, upload } from '../api';
import { useShell } from '../App';
import { Bar, Button, Pill } from '../components';
import { useConfirm } from '../confirm';
import { bytes } from '../display';
import {
  ErrorCodes, HostEventKinds, type PreparationState, type ProjectSourcesDto, type SourceDto, type SourceItemDto, type SourceRepeatDto, type SourcesAddedDto,
} from '../generated/contracts';
import { errorHelp, errorTitle, number, plural, t, tf, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { useConnection, useHostEvents } from '../live';
import { MoreMenu, PointMenu, type MenuItem, type MenuPlace } from '../menu';
import { drawnRows, RowHeights } from '../windowing';
import { AddSourceDialog, MediaExtensions, skippedNotice, type PendingTracks } from './AddSourceDialog';
import { SourceDetail } from './Detail';
import { LanguageSelect } from './LanguageSelect';
import { RemoveItemsDialog } from './RemoveItemsDialog';
import { stillSelected } from './selection';
import {
  clock, heard, inPreparation, isAudio, itemError, itemState, kind as kindText, languageName, linkKind, progressText, total,
  trackUsed, unrecognized,
} from './text';

type Live = { progress?: number; stage?: PreparationState; stagePercent?: number };
/** D235: what an unfolded folder lists. */
type Filter = 'all' | 'inFolder' | 'repeats' | 'gone' | 'excluded';

/** M2: a folder with more files than this opens folded, and its list is drawn only around what is in view. */
const FoldAbove = 200;
/** How far beyond the visible part of the table a long folder's files are drawn, and a file row's height until rows were drawn. */
const OverscanPx = 500;
const FileRowEstimatePx = 46;

/** What a source's row says about all its files, worked out once per read of the sources (a folder can hold thousands). */
type Summary = {
  hasFailures: boolean; anyPreparation: boolean; prepared: number; ready: number; duration: number | null; hasLanguage: boolean;
  anyDoubtful: boolean; counts: Record<Filter, number>; voices: { names: string; unrecognizedMs: number };
  /** M7.4 (214 A): its files Clipper would leave out, since they repeat what another one says. */
};

function summarize(source: SourceDto): Summary {
  let hasFailures = false, anyPreparation = false, prepared = 0, ready = 0, anyDuration = false, duration = 0, anyAudio = false, anyDoubtful = false;
  const counts: Record<Filter, number> = { all: 0, inFolder: 0, repeats: 0, gone: 0, excluded: 0 };
  for (const i of source.items) {
    const preparing = inPreparation(i);
    // An excluded file is not retried, so its failure asks for nothing.
    if (!i.excluded && (i.state === 'Failed' || (preparing && i.preparation === 'Failed'))) hasFailures = true;
    if (preparing) { anyPreparation = true; if (i.preparation === 'Prepared') prepared++; }
    if (i.state === 'Ready') ready++;
    if (i.durationMs !== null) { anyDuration = true; duration += i.durationMs; }
    if (i.audioPath !== null) anyAudio = true;
    if (i.language.doubtful) anyDoubtful = true;
    counts.all++;
    if (shows('inFolder', i)) counts.inFolder++;
    if (shows('repeats', i)) counts.repeats++;
    if (shows('gone', i)) counts.gone++;
    if (shows('excluded', i)) counts.excluded++;
  }
  return {
    hasFailures, anyPreparation, prepared, ready, duration: anyDuration ? duration : null, hasLanguage: anyAudio || source.language !== null,
    anyDoubtful, counts, voices: heard(source.items),
  };
}

/** M7.4 (214 A): what a file says that another one says too, the same episode or inside it; parts in common are not marked in Fuentes. */
function repeatsOf(item: SourceItemDto): SourceRepeatDto[] { return (item.repeats ?? []).filter(r => r.kind !== 'Parts'); }

/** A text of the catalogs with a name in bold where its {name} goes. */
function named(key: string, name: string, values: Record<string, string> = {}): ReactNode {
  const [before, after] = tf(key, { ...values, name: '\u0000' }).split('\u0000');
  return <>{before}<b className="repeat-name">{name}</b>{after}</>;
}

/** Under a file's name: what it repeats and how much. */
function RepeatLine({ item }: { item: SourceItemDto }) {
  const first = repeatsOf(item)[0];
  if (!first) return null;
  const key = first.kind === 'Same' ? 'Sources.Repeat.Same' : first.kind === 'Inside' ? 'Sources.Repeat.Inside' : 'Sources.Repeat.Holds';
  return (
    <span className="small secondary ellipsis repeat-line" data-testid="SourceRepeat" data-kind={first.kind}>
      {named(key, first.name, { percent: number(first.percent) })}
    </span>
  );
}

/** «Se queda» on the file Clipper would keep of the ones that repeat each other, and «Sobra» on a copy it would leave out. */
function RepeatPill({ item, names, stays }: { item: SourceItemDto; names: ReadonlyMap<string, string>; stays: ReadonlySet<string> }) {
  if (item.excluded) return null;
  if (item.leftOverFor === null) return stays.has(item.id) ? <Pill kind="ok" testId="SourceKept">{t('Sources.Repeat.Kept')}</Pill> : null;
  return <span title={tf('Sources.Repeat.LeftOver.Tooltip', { name: names.get(item.leftOverFor) ?? '' })}><Pill kind="info" testId="SourceLeftOver">{t('Sources.Repeat.LeftOver')}</Pill></span>;
}

function isLeftOver(item: SourceItemDto): boolean { return item.leftOverFor !== null && !item.excluded; }

/** A folder's files as its filter shows them. D299: «Repetidos» shows each file that stays with its copies under it, so what goes with what is in sight. */
function filtered(source: SourceDto, filter: Filter): SourceItemDto[] {
  if (filter !== 'repeats') return source.items.filter(i => shows(filter, i));
  const copies = new Map<string, SourceItemDto[]>();
  for (const i of source.items) if (isLeftOver(i)) copies.set(i.leftOverFor!, [...copies.get(i.leftOverFor!) ?? [], i]);
  const here = new Set(source.items.map(i => i.id));
  return source.items.flatMap(i => isLeftOver(i) ? (here.has(i.leftOverFor!) ? [] : [i]) : copies.has(i.id) ? [i, ...copies.get(i.id)!] : []);
}

/** The copies drawn under the file that stays, and the rows with a copy after them. */
function pairsOf(shown: SourceItemDto[], filter: Filter): { under: ReadonlySet<string>; joins: ReadonlySet<string> } {
  const under = new Set<string>(), joins = new Set<string>();
  if (filter !== 'repeats') return { under, joins };
  const here = new Set(shown.map(i => i.id));
  shown.forEach((item, at) => {
    if (!isLeftOver(item) || !here.has(item.leftOverFor!)) return;
    under.add(item.id);
    joins.add(shown[at - 1]!.id);
  });
  return { under, joins };
}

function shows(filter: Filter, item: SourceItemDto): boolean {
  if (filter === 'inFolder') return !item.gone && !item.excluded;
  if (filter === 'repeats') return isLeftOver(item);
  if (filter === 'gone') return item.gone && !item.excluded;
  if (filter === 'excluded') return item.excluded;
  return true;
}

/** A file that left the folder and whose notice still shows. */
function canKeep(item: SourceItemDto): boolean {
  return item.gone && !item.goneKept && !item.excluded;
}

type Upload = { id: string; name: string; size: number; sent: number; error: string | null };

function failure(error: unknown): string {
  const code = error instanceof ApiError ? error.code : 'unexpected';
  const args = error instanceof ApiError ? error.args : {};
  return errorTitle(code, args) + '. ' + errorHelp(code, args);
}

function isMedia(name: string): boolean {
  const dot = name.lastIndexOf('.');
  return dot >= 0 && MediaExtensions.includes(name.slice(dot + 1).toLowerCase());
}

/** A file's state cell (41 B with 53 A): a green pill when ready or prepared, a red one when it failed, a bar while it downloads,
 * copies, transcribes or analyzes, and a line with a dot otherwise. */
function StateCell({ item, live, toolsReady }: { item: SourceItemDto; live: Live | undefined; toolsReady: boolean }) {
  // M2 (178 B): the project's work is paused and this file was stopped or not copied yet.
  if (item.paused) return (
    <div className="stack" style={{ gap: 3 }} data-testid="SourceState" data-state={item.state} data-paused="true">
      <span className="row small secondary" style={{ gap: 7 }} data-testid="SourceItemPaused"><span className="dotc" style={{ background: 'var(--warning)' }} />{t('Sources.Item.Paused')}</span>
    </div>
  );
  const stage = live?.stage ?? item.preparation;
  const preparing = item.state === 'Ready' && stage !== 'NotReady';
  const text = itemState(item, toolsReady, stage);
  const progress = preparing ? live?.stagePercent ?? item.preparationPercent : live?.progress ?? item.progressPercent;
  const ok = preparing ? stage === 'Prepared' : item.state === 'Ready';
  const failed = preparing ? stage === 'Failed' : item.state === 'Failed';
  const showBar = preparing ? (stage === 'Transcribing' || stage === 'AnalyzingVoices' || stage === 'DetectingSounds') : (item.state === 'Downloading' || item.state === 'Copying') && progress !== null && progress !== undefined;
  const track = item.track?.fallback ? trackUsed(item.track) : null;
  return (
    <div className="stack" style={{ gap: 3 }} data-testid="SourceState" data-state={item.state}>
      {ok && <Pill kind="ok">{text}</Pill>}
      {failed && <span title={itemError(item) ?? undefined}><Pill kind="err">{text}</Pill></span>}
      {showBar && (
        <div style={{ width: 200 }}>
          <div className="spread small secondary"><span>{text}</span><span>{progressText(progress ?? 0)}</span></div>
          <Bar value={progress ?? 0} />
        </div>
      )}
      {!ok && !failed && !showBar && (
        <span className="row small secondary" style={{ gap: 7 }}>
          <span className="dotc" style={{ background: !preparing ? 'var(--accent)' : stage === 'WaitingForModels' ? 'var(--warning)' : 'var(--muted)' }} />{text}
        </span>
      )}
      {track && <span className="small warn-text" data-testid="SourceTrackNote">{track}</span>}
    </div>
  );
}

function Voices({ items, value = heard(items) }: { items: SourceItemDto[]; value?: { names: string; unrecognizedMs: number } }) {
  const extra = unrecognized(value);
  return (
    <span className="ellipsis small" title={value.names || undefined}>
      {value.names}{extra && <span className="warn-text">{extra}</span>}{!value.names && !extra && <span className="muted">—</span>}
    </span>
  );
}

export function SourcesTab({ projectId, workPaused, onCountChanged, addRequest = 0, onAddRequest }: { projectId: string; workPaused: boolean; onCountChanged: () => void;
  /** M8: the assistant asked for the window to add sources. */ addRequest?: number; onAddRequest?: () => void }) {
  useLanguage();
  const shell = useShell();
  const { generation } = useConnection();
  const [data, setData] = useState<ProjectSourcesDto | null>(null);
  const [expanded, setExpanded] = useState<Set<string>>(new Set());
  const [live, setLive] = useState<Record<string, Live>>({});
  const [notice, setNotice] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [detail, setDetail] = useState<string | null>(null);
  const [adding, setAdding] = useState<{ start?: 'files' | 'folder' | null; link?: string | null; pending?: PendingTracks | null } | null>(null);
  const [uploads, setUploads] = useState<Upload[]>([]);
  const [dragging, setDragging] = useState(false);
  const [confirmDialog, ask] = useConfirm();
  // D235: each folder's filter, its selected files and the last one clicked (for Shift+click), and the open «Quitar del proyecto…».
  const [filters, setFilters] = useState<Record<string, Filter>>({});
  const [selected, setSelected] = useState<Record<string, string[]>>({});
  const anchors = useRef<Record<string, string>>({});
  // What `accept` compares new data with: the data and the filters on screen.
  const onScreen = useRef<{ data: ProjectSourcesDto | null; filters: Record<string, Filter> }>({ data: null, filters: {} });
  onScreen.current.filters = filters;
  const [removing, setRemoving] = useState<{ source: SourceDto; files: SourceItemDto[] } | null>(null);
  // D299: a file's or a source's actions, from its «⋯» or a right click on its row.
  const [menu, setMenu] = useState<{ id: string; place: MenuPlace; items: MenuItem[]; button: HTMLElement | null } | null>(null);
  const closeMenu = useCallback(() => setMenu(null), []);
  const known = useRef<Set<string> | null>(null);
  // Uploads go on when the tab or the page changes (review of L3.2); only what they show stops with the component.
  const uploadAbort = useRef(new AbortController());
  const mounted = useRef(true);
  // A track step asked while another dialog is open waits for it (review of L3.2: two drops replaced each other's step).
  const waiting = useRef<PendingTracks[]>([]);
  const dialogOpen = useRef(false);
  const refreshing = useRef<Promise<void> | null>(null);
  const again = useRef(false);
  // M2: the table's scroll, and for each long unfolded folder where its files start in it and how tall they were drawn.
  const scroller = useRef<HTMLDivElement>(null);
  const [view, setView] = useState({ top: 0, height: 800 });
  const [blockTops, setBlockTops] = useState<Record<string, number>>({});
  const fileHeights = useRef(new Map<string, RowHeights>());
  // Moves when a drawn file's height changed, so the spacers follow.
  const [measured, setMeasured] = useState(0);
  const heightsOf = (id: string) => { let h = fileHeights.current.get(id); if (!h) { h = new RowHeights(); fileHeights.current.set(id, h); } return h; };
  // A long folder's offsets, kept while its list and its drawn heights stay (a scroll draws the table again).
  const offsetCache = useRef(new Map<string, { shown: SourceItemDto[]; measured: number; offsets: Float64Array }>());
  const offsetsOf = (id: string, shown: SourceItemDto[]) => {
    const kept = offsetCache.current.get(id);
    if (kept && kept.shown === shown && kept.measured === measured) return kept.offsets;
    const offsets = heightsOf(id).offsets(shown, FileRowEstimatePx);
    offsetCache.current.set(id, { shown, measured, offsets });
    return offsets;
  };

  const accept = useCallback((next: ProjectSourcesDto) => {
    // A new folder opens unfolded the first time it shows, unless it has very many files (M2).
    if (known.current) {
      const added = next.sources.filter(s => s.kind === 'Folder' && !known.current!.has(s.id) && s.items.length <= FoldAbove).map(s => s.id);
      if (added.length > 0) setExpanded(current => new Set([...current, ...added]));
    }
    known.current = new Set(next.sources.map(s => s.id));
    // D299: what is out of sight, or now stays in place of the others, is not selected any more.
    const { data: before, filters: chosen } = onScreen.current;
    setSelected(current => Object.fromEntries(next.sources.filter(s => current[s.id]?.length).map(s => [s.id,
      stillSelected(current[s.id]!, before?.sources.find(b => b.id === s.id)?.items ?? [], s.items, filtered(s, chosen[s.id] ?? 'all'), chosen[s.id] === 'repeats')])));
    onScreen.current.data = next;
    setData(next);
    setLive({});
  }, []);

  /** Refreshes from the Host; calls that arrive while one runs are folded into one more. */
  const refresh = useCallback(async () => {
    if (refreshing.current) { again.current = true; return; }
    const run = (async () => {
      do {
        again.current = false;
        try { accept(await api.sources(projectId)); }
        catch (failed) {
          if (failed instanceof ApiError && (failed.code === ErrorCodes.ProjectNotFound || failed.code === ErrorCodes.LibraryRootUnavailable)) return;
          shell.showError(failed);
          return;
        }
      } while (again.current);
    })();
    refreshing.current = run;
    try { await run; } finally { refreshing.current = null; }
  }, [projectId, accept, shell]);

  useEffect(() => { void refresh(); }, [refresh, generation]);
  useEffect(() => { mounted.current = true; return () => { mounted.current = false; }; }, []);

  const mine = (event: { data: Record<string, string> }) => !event.data.project || event.data.project === projectId;
  useHostEvents([HostEventKinds.SourcesChanged, HostEventKinds.VoicesChanged, HostEventKinds.ModelsChanged], event => {
    if (mine(event)) void refresh();
  });
  // The project that lost the work is told too (its event names the project that took it): its rows and conditions refresh.
  useHostEvents([HostEventKinds.ProjectOpenChanged], () => { void refresh(); });
  useHostEvents([HostEventKinds.SourcesProgress], event => {
    if (!mine(event) || !event.data.item) return;
    const percent = Number(event.data.percent);
    setLive(current => ({ ...current, [event.data.item!]: { ...current[event.data.item!], progress: percent } }));
  });
  useHostEvents([HostEventKinds.PreparationProgress], event => {
    if (!mine(event) || !event.data.item) return;
    const stage = event.data.stage as PreparationState;
    const percent = Number(event.data.percent);
    setLive(current => ({ ...current, [event.data.item!]: { ...current[event.data.item!], stage, stagePercent: percent } }));
  });
  useHostEvents([HostEventKinds.SourcesDuplicate], event => {
    if (!mine(event)) return;
    setNotice(tf('Sources.Duplicate', { name: event.data.name ?? '', item: event.data.item ?? '', source: event.data.source ?? '' }));
  });

  const showAdding = (next: { start?: 'files' | 'folder' | null; link?: string | null; pending?: PendingTracks | null }) => {
    dialogOpen.current = true;
    setAdding(next);
  };
  useEffect(() => {
    if (addRequest === 0 || dialogOpen.current) return;
    showAdding({});
    onAddRequest?.();
  }, [addRequest]);
  const closeAdding = () => {
    const next = waiting.current.shift();
    if (next) { setAdding({ pending: next }); return; }
    dialogOpen.current = false;
    setAdding(null);
  };

  const added = (result: SourcesAddedDto) => {
    closeAdding();
    setError(null);
    const big = new Set(result.sources.sources.filter(s => s.items.length > FoldAbove).map(s => s.id));
    setExpanded(current => new Set([...current, ...result.added.filter(id => !big.has(id))]));
    setNotice(skippedNotice(result.skipped));
    accept(result.sources);
    onCountChanged();
  };

  const setLanguage = async (source: SourceDto, item: string | null, code: string) => {
    try { accept(await api.setSourceLanguage(projectId, source.id, code, item)); }
    catch (failed) { setError(failure(failed)); void refresh(); }
  };

  // D299: it says when it is a whole folder, and the phrases and clips that go with it. The composed lines that use its pieces stay.
  const remove = async (source: SourceDto) => {
    const folder = source.kind === 'Folder';
    let lost = '';
    try {
      if (source.items.length > 0) {
        const impact = await api.itemsImpact(projectId, source.id, source.items.map(i => i.id));
        if (folder || impact.phrases + impact.clips > 0) lost = tf(folder ? 'Sources.Remove.FolderLost' : 'Sources.Remove.Lost', {
          files: number(source.items.length), phrases: number(impact.phrases), clips: number(impact.clips), published: number(impact.published),
        });
        // M9.6: and the voice samples that are its files'.
        if (impact.samples > 0) lost += (lost ? ' ' : '') + plural('Sources.Remove.Samples', impact.samples);
      }
    } catch (failed) { setError(failure(failed)); return; }
    const size = source.audioBytes;
    const audio = size > 0 ? tf(shell.platform === 'linux' ? 'Web.Sources.Remove.Text.Linux' : 'Sources.Remove.Text', { size: bytes(size) }) : t('Sources.Remove.TextNothing');
    const removed = await ask({
      caption: t('Sources.Remove.Caption'), question: tf(folder ? 'Sources.Remove.FolderQuestion' : 'Sources.Remove.Question', { name: source.name }),
      consequence: lost ? lost + '\n\n' + audio : audio,
      action: t('Sources.Remove.Action'), danger: true,
      run: async () => {
        // The preview holds the copy's audio: it closes first.
        if (detail === source.id) setDetail(null);
        accept(await api.removeSource(projectId, source.id));
      },
    });
    if (removed) onCountChanged();
  };

  const retry = async (source: SourceDto) => {
    try { accept(await api.retrySource(projectId, source.id)); }
    catch (failed) { setError(failed instanceof ApiError ? errorTitle(failed.code, failed.args) : failure(failed)); }
  };

  const openOrigin = async (source: SourceDto) => {
    try { await api.reveal(source.origin); } catch (failed) { shell.showError(failed); }
  };

  // ------------------------------------------------------------------ D235 (170 C): several files of a folder

  const filterOf = (source: SourceDto): Filter => filters[source.id] ?? 'all';
  /** The selected files the folder's filter shows, in its order. */
  const selectedOf = (source: SourceDto): SourceItemDto[] => {
    const ids = new Set(selected[source.id] ?? []);
    return filtered(source, filterOf(source)).filter(i => ids.has(i.id));
  };
  const setFilter = (source: SourceDto, filter: Filter) => {
    setFilters(current => ({ ...current, [source.id]: filter }));
    setSelected(current => ({ ...current, [source.id]: [] }));
    delete anchors.current[source.id];
  };
  const toggleItem = (source: SourceDto, item: SourceItemDto, range: boolean) => {
    const shown = filtered(source, filterOf(source));
    const current = new Set(selectedOf(source).map(i => i.id));
    const value = !current.has(item.id);
    const from = shown.findIndex(i => i.id === anchors.current[source.id]);
    const to = shown.findIndex(i => i.id === item.id);
    if (range && from >= 0 && to >= 0) {
      for (let i = Math.min(from, to); i <= Math.max(from, to); i++) { if (value) current.add(shown[i]!.id); else current.delete(shown[i]!.id); }
    } else if (value) current.add(item.id); else current.delete(item.id);
    anchors.current[source.id] = item.id;
    setSelected(all => ({ ...all, [source.id]: [...current] }));
  };
  const toggleAll = (source: SourceDto) => {
    // D299: with «Repetidos», the copies left over: the one that stays of each is never taken by it.
    const repeats = filterOf(source) === 'repeats';
    const shown = filtered(source, filterOf(source)).filter(i => !repeats || isLeftOver(i));
    const chosen = new Set(selected[source.id] ?? []);
    const all = shown.length > 0 && shown.every(i => chosen.has(i.id));
    setSelected(current => ({ ...current, [source.id]: all ? [] : shown.map(i => i.id) }));
    delete anchors.current[source.id];
  };
  const keepItems = async (source: SourceDto, items = selectedOf(source).filter(canKeep)) => {
    try { accept(await api.keepGoneItems(projectId, source.id, items.map(i => i.id))); }
    catch (failed) { setError(failure(failed)); }
  };
  const includeItems = async (source: SourceDto, items = selectedOf(source)) => {
    try { accept(await api.setItemsExcluded(projectId, source.id, items.map(i => i.id), false)); }
    catch (failed) { setError(failure(failed)); }
  };
  // D271: a file or a link added on its own is excluded from its «⋯».
  const excludeFile = async (source: SourceDto, item: SourceItemDto) => {
    await ask({
      caption: t('Sources.Exclude.Caption'), question: tf('Sources.ExcludeFile.Question', { name: item.name }), consequence: t('Sources.ExcludeFile.Text'),
      action: t('Sources.Exclude.Action'), danger: false,
      run: async () => accept(await api.setItemsExcluded(projectId, source.id, [item.id], true)),
    });
  };
  const includeFile = async (source: SourceDto, item: SourceItemDto) => {
    try { accept(await api.setItemsExcluded(projectId, source.id, [item.id], false)); }
    catch (failed) { setError(failure(failed)); }
  };
  const excludeItems = async (source: SourceDto, items = selectedOf(source)) => {
    const ids = items.map(i => i.id);
    await ask({
      caption: t('Sources.Exclude.Caption'), question: plural('Sources.Exclude.Question', ids.length), consequence: t('Sources.Exclude.Text'),
      action: t('Sources.Exclude.Action'), danger: false,
      run: async () => accept(await api.setItemsExcluded(projectId, source.id, ids, true)),
    });
  };

  // ------------------------------------------------------------------ dropped files (D157) and a pasted link

  const uploadFiles = async (files: File[]) => {
    const media = files.filter(f => isMedia(f.name));
    const skipped = files.filter(f => !isMedia(f.name)).map(f => f.name);
    if (skipped.length > 0) setNotice(skippedNotice(skipped));
    if (media.length === 0) return;
    const batch: Upload[] = media.map(f => ({ id: crypto.randomUUID(), name: f.name, size: f.size, sent: 0, error: null }));
    setUploads(current => [...current, ...batch]);
    const paths: string[] = [];
    for (let i = 0; i < media.length; i++) {
      const id = batch[i]!.id;
      try {
        const result = await upload(projectId, media[i]!, sent => setUploads(current => current.map(u => u.id === id ? { ...u, sent } : u)), uploadAbort.current.signal);
        paths.push(result.path);
        setUploads(current => current.filter(u => u.id !== id));
      } catch (failed) {
        const text = failed instanceof ApiError ? errorTitle(failed.code, failed.args) : t('Web.Sources.UploadFailed');
        setUploads(current => current.map(u => u.id === id ? { ...u, error: text } : u));
      }
    }
    if (paths.length === 0) return;
    // As the Desktop's dropped files: several audio tracks ask which one in «Añadir fuente»; otherwise they are added at once.
    let probe = null;
    try { probe = await api.probeTracks(projectId, 'File', paths); } catch { probe = null; }
    if (probe && probe.withTracks > 0 && mounted.current) {
      const pending: PendingTracks = { kind: 'File', paths, probe, uploaded: true };
      if (dialogOpen.current) waiting.current.push(pending); else showAdding({ pending });
      return;
    }
    // A page that is gone adds them as the Desktop adds files without a choice: each file's first track (§15).
    try {
      const result = await api.addSources(projectId, { kind: 'File', paths, url: null, track: null });
      if (!mounted.current) return;
      if (dialogOpen.current) { accept(result.sources); onCountChanged(); } else added(result);
      // The files that were not video or audio, never uploaded, are still told.
      if (skipped.length > 0) setNotice(skippedNotice(skipped));
    }
    catch (failed) { if (mounted.current) setError(failure(failed)); }
  };

  const drop = (e: React.DragEvent) => {
    e.preventDefault();
    setDragging(false);
    const items = [...e.dataTransfer.items];
    const folders = items.some(item => item.kind === 'file' && item.webkitGetAsEntry?.()?.isDirectory);
    if (folders) setNotice(t('Web.Sources.DropFolder'));
    const files = items.filter(item => item.kind === 'file' && !item.webkitGetAsEntry?.()?.isDirectory).map(item => item.getAsFile()).filter((f): f is File => f !== null);
    if (files.length > 0) void uploadFiles(files);
  };
  const dragOver = (e: React.DragEvent) => {
    if (![...e.dataTransfer.types].includes('Files')) return;
    e.preventDefault();
    e.dataTransfer.dropEffect = 'copy';
    setDragging(true);
  };

  useEffect(() => {
    const paste = (e: ClipboardEvent) => {
      const target = e.target as HTMLElement;
      if (target.tagName === 'INPUT' || target.tagName === 'TEXTAREA' || document.querySelector('.scrim')) return;
      const text = e.clipboardData?.getData('text')?.trim() ?? '';
      if (!/^https?:\/\//i.test(text) && !/^(www\.)?(youtube\.com|youtu\.be|twitch\.tv)\//i.test(text)) return;
      e.preventDefault();
      showAdding({ link: text });
    };
    window.addEventListener('paste', paste);
    return () => window.removeEventListener('paste', paste);
  }, []);

  const summaries = useMemo(() => new Map((data?.sources ?? []).map(source => [source.id, summarize(source)])), [data]);
  // M7.4: every file's name, and the files that stay in place of one left over.
  const { names, stays } = useMemo(() => {
    const names = new Map<string, string>();
    const stays = new Set<string>();
    for (const source of data?.sources ?? []) for (const item of source.items) {
      names.set(item.id, item.name);
      if (item.leftOverFor !== null && !item.excluded) stays.add(item.leftOverFor);
    }
    return { names, stays };
  }, [data]);
  // Each unfolded folder's files as its filter shows them, kept between drawings.
  const shownLists = useMemo(() => {
    const lists = new Map<string, SourceItemDto[]>();
    for (const source of data?.sources ?? []) if (source.kind === 'Folder' && expanded.has(source.id)) lists.set(source.id, filtered(source, filters[source.id] ?? 'all'));
    return lists;
  }, [data, filters, expanded]);

  // M2: the table's scroll and size, for the long folders' files.
  const scrolled = useCallback(() => {
    const element = scroller.current;
    if (element) setView(v => (v.top === element.scrollTop && v.height === element.clientHeight ? v : { top: element.scrollTop, height: element.clientHeight }));
  }, []);
  const hasTable = data !== null && data.sources.length > 0;
  useLayoutEffect(() => {
    const element = scroller.current;
    if (!element) return;
    scrolled();
    const observer = new ResizeObserver(scrolled);
    observer.observe(element);
    return () => observer.disconnect();
  }, [hasTable, scrolled]);
  // After each drawing: where each long folder's files start in the table, and the drawn files' heights.
  useLayoutEffect(() => {
    const element = scroller.current;
    if (!element) return;
    const box = element.getBoundingClientRect();
    const tops: Record<string, number> = {};
    let changed = false;
    for (const spacer of element.querySelectorAll<HTMLElement>('tr[data-window-top]')) {
      const id = spacer.dataset.windowTop!;
      tops[id] = Math.round(spacer.getBoundingClientRect().top - box.top + element.scrollTop);
      const rows = element.querySelectorAll<HTMLElement>(`tr[data-window-source="${CSS.escape(id)}"]`);
      if (heightsOf(id).measure(rows, row => row.dataset.item)) changed = true;
    }
    setBlockTops(current => {
      const keys = Object.keys(tops);
      return keys.length === Object.keys(current).length && keys.every(k => current[k] === tops[k]) ? current : tops;
    });
    if (changed) setMeasured(m => m + 1);
    scrolled();
  });

  const detailSource = useMemo(() => {
    const source = data?.sources.find(s => s.id === detail) ?? null;
    return source && source.kind !== 'Folder' && source.items[0]?.audioPath ? source : null;
  }, [data, detail]);
  useEffect(() => { if (detail && data && !detailSource) setDetail(null); }, [detail, data, detailSource]);
  // V3 (246): a file's detail beside the table while both fit; below it, at the whole width, otherwise or as «Colocación» says.
  const split = useRef<HTMLDivElement>(null);
  const arrange = useArrangement('sources');
  const room = useRoom(split, [data !== null]);
  useOffer('sources', detailSource !== null);

  if (!data) return <div className="center-fill"><span className="spinner" /></div>;
  const toolsReady = data.toolsReady;
  const dialog = adding && (
    <AddSourceDialog key={(adding.pending?.paths ?? []).join('|') + '#' + (adding.link ?? '') + '#' + (adding.start ?? '')} projectId={projectId} start={adding.start} link={adding.link} pending={adding.pending} onAdded={added} onClose={closeAdding} />
  );
  const uploadRows = uploads.length > 0 && (
    <div className="stack" style={{ gap: 4, marginBottom: 10 }} data-testid="Uploads">
      {uploads.map(u => (
        <div key={u.id} className="upload-row" data-testid="UploadRow">
          <Icon name="upload" size={15} color="var(--secondary)" />
          <span className="ellipsis">{u.name}</span>
          {u.error ? <span className="small error-text">{u.error}</span> : (
            <div><div className="spread small secondary"><span>{t('Web.Sources.Uploading')}</span><span>{progressText(u.size > 0 ? (u.sent / u.size) * 100 : 0)}</span></div><Bar value={u.size > 0 ? (u.sent / u.size) * 100 : 0} /></div>
          )}
          <span className="small secondary">{bytes(u.size)}</span>
          {u.error ? <button type="button" className="close-x" onClick={() => setUploads(c => c.filter(x => x.id !== u.id))} title={t('Common.Close')} aria-label={t('Common.Close')}><Icon name="close" size={12} /></button> : <span />}
        </div>
      ))}
    </div>
  );
  const dropTarget = { onDragOver: dragOver, onDragLeave: (e: React.DragEvent) => { if (e.currentTarget === e.target) setDragging(false); }, onDrop: drop };

  // 42 C: a project without sources.
  if (data.sources.length === 0) return (
    <div className={'panel center-fill' + (dragging ? ' dropping' : '')} {...dropTarget} data-testid="SourcesEmpty">
      <div style={{ width: 640, textAlign: 'center' }} className="stack">
        <div className="empty-ico" style={{ alignSelf: 'center' }}><Icon name="plus" size={30} /></div>
        <div className="section-title" style={{ fontSize: 26, marginTop: 18 }}>{t('Sources.Empty.Title')}</div>
        <div className="subtitle" style={{ marginTop: 12 }}>{t('Sources.Empty.Text')}</div>
        <div className="drop-box" style={{ marginTop: 22 }}>
          <div style={{ fontWeight: 600, marginBottom: 12 }}>{t('Web.Sources.Empty.Drop')}</div>
          <div className="row" style={{ justifyContent: 'center' }}>
            <Button onClick={() => showAdding({ start: 'files' })} testId="EmptyAddFiles">{t('Sources.Add.Files')}</Button>
            <Button onClick={() => showAdding({ start: 'folder' })} testId="EmptyAddFolder">{t('Sources.Add.Folder')}</Button>
            <Button kind="accent-outline" icon="link" onClick={() => showAdding({ link: '' })} testId="EmptyAddLink">{t('Sources.Add.PasteLink')}</Button>
          </div>
        </div>
        <div className="small muted" style={{ marginTop: 12 }}>{t('Sources.Empty.Refused')}</div>
        {uploadRows}
        {notice && <div className="small secondary" style={{ marginTop: 10 }} data-testid="SourcesNotice">{notice}</div>}
        {error && <div className="error-text" style={{ marginTop: 10 }} role="alert">{error}</div>}
      </div>
      {dialog}
      {confirmDialog}
    </div>
  );

  const toggle = (id: string) => setExpanded(current => { const next = new Set(current); if (next.has(id)) next.delete(id); else next.add(id); return next; });
  const rows: React.ReactNode[] = [];
  for (const source of data.sources) {
    const folder = source.kind === 'Folder';
    const single = folder ? null : source.items[0] ?? null;
    const open = folder && expanded.has(source.id);
    const canPreview = !folder && single?.audioPath !== null && single !== null;
    const summary = summaries.get(source.id) ?? summarize(source);
    const { hasFailures, anyPreparation, prepared, ready, hasLanguage } = summary;
    const count = anyPreparation ? prepared : ready;
    const folderKind = count === source.items.length ? 'ok' : hasFailures ? 'warn' : 'info';
    // 178 B: while the project's work is paused, a folder not fully prepared says so in amber.
    const folderPaused = folder && workPaused && count < source.items.length;
    const duration = folder ? summary.duration : single?.durationMs ?? null;
    const doubtful = !folder && single?.language.doubtful === true;
    const anyDoubtful = folder && summary.anyDoubtful;
    const typeText = source.kind === 'Link' ? linkKind(source.origin) : kindText(source.kind);
    const filter = filterOf(source);
    const chosen = open ? selectedOf(source) : [];
    // D299: the selection's actions, in the folder's «⋯» and in the menu of a selected file.
    const keepable = chosen.filter(canKeep);
    const ofSelected = (at: string): MenuItem[] => [
      ...(keepable.length > 0 ? [{ label: tf('Sources.Menu.KeepSelected', { count: number(keepable.length) }), icon: 'check' as const, onClick: () => void keepItems(source), testId: at + 'KeepSelected' }] : []),
      chosen.length > 0 && chosen.every(i => i.excluded)
        ? { label: tf('Sources.Menu.IncludeSelected', { count: number(chosen.length) }), icon: 'undo', onClick: () => void includeItems(source), testId: at + 'IncludeSelected' }
        : { label: tf('Sources.Menu.ExcludeSelected', { count: number(chosen.length) }), icon: 'ban', disabled: chosen.length === 0, onClick: () => void excludeItems(source), testId: at + 'ExcludeSelected' },
      { label: tf('Sources.Menu.RemoveSelected', { count: number(chosen.length) }), icon: 'trash', danger: true, disabled: chosen.length === 0, onClick: () => setRemoving({ source, files: chosen }), testId: at + 'RemoveSelected' },
    ];
    const actions: MenuItem[] = [
      ...(canPreview ? [{ label: t('Sources.Menu.Preview'), icon: 'wave' as const, onClick: () => setDetail(source.id), testId: 'SourceMenuPreview' }] : []),
      ...(hasFailures ? [{ label: t('Sources.Menu.Retry'), icon: 'refresh' as const, onClick: () => void retry(source), testId: 'SourceMenuRetry' }] : []),
      ...(single ? [single.excluded
        ? { label: t('Sources.Menu.Include'), icon: 'undo' as const, onClick: () => void includeFile(source, single), testId: 'SourceMenuInclude' }
        : { label: t('Sources.Menu.Exclude'), icon: 'ban' as const, onClick: () => void excludeFile(source, single), testId: 'SourceMenuExclude' }] : []),
      ...(source.kind !== 'Link' && !source.uploaded ? [{ label: t('Sources.Menu.OpenOrigin'), icon: 'external' as const, onClick: () => void openOrigin(source), testId: 'SourceMenuOpenOrigin' }] : []),
      'separator' as const,
      ...(folder ? [...ofSelected('SourceMenu'), 'separator' as const] : []),
      { label: t(folder ? 'Sources.Menu.RemoveFolder' : 'Sources.Menu.Remove'), icon: 'trash', danger: true, onClick: () => void remove(source), testId: 'SourceMenuRemove' },
    ];
    const icon = folder ? 'folder' : source.kind === 'Link' ? 'link' : isAudio(source.origin) ? 'music' : 'film';
    rows.push(
      <tr key={source.id} className={'source-row' + (detail === source.id ? ' sel' : '') + (menu?.id === source.id ? ' menu-on' : '')} onDoubleClick={() => { if (canPreview) setDetail(source.id); }}
        onContextMenu={e => { e.preventDefault(); setMenu({ id: source.id, items: actions, place: { x: e.clientX, y: e.clientY, align: 'left' }, button: null }); }}
        data-testid="SourceRow" data-name={source.name} data-kind={source.kind}>
        <td>
          <span className="row" style={{ gap: 8, minWidth: 0 }} title={tf('Sources.Tooltip', { kind: typeText, origin: source.uploaded ? t('Web.Sources.Uploaded') : source.origin })}>
            {folder
              ? <button type="button" className="caption-btn" onClick={() => toggle(source.id)} aria-expanded={open} aria-label={source.name} data-testid="SourceToggle"><Icon name={open ? 'chevronDown' : 'chevronRight'} size={14} /></button>
              : <span style={{ width: 22 }} />}
            <Icon name={icon} size={17} color={folder ? 'var(--accent)' : 'var(--secondary)'} />
            <b className="ellipsis" style={{ fontWeight: 600 }}>{source.name}</b>
            {single && <RepeatPill item={single} names={names} stays={stays} />}
            {folder && !source.originUnavailable && <span className="watch" title={t('Sources.Watched.Tooltip')} data-testid="SourceWatched"><Icon name="eye" size={12} color="var(--active)" />{t('Sources.Watched')}</span>}
            {folder && source.originUnavailable && <span className="watch off" title={t('Sources.Unavailable.Tooltip')} data-testid="SourceUnavailable"><Icon name="eye" size={12} color="var(--warning)" />{t('Sources.Unavailable')}</span>}
          </span>
          {folder && source.goneNotice > 0 && <div className="warn-text" style={{ paddingInlineStart: 52, marginTop: 3 }} data-testid="SourceGoneNotice">{plural('Sources.Gone.Notice', source.goneNotice)}</div>}
          {folder && summary.counts.repeats > 0 && <div className="accent-text" style={{ paddingInlineStart: 52, marginTop: 3 }} data-testid="SourceRepeatsNotice">{plural('Sources.Repeats.Notice', summary.counts.repeats)}</div>}
          {single && repeatsOf(single).length > 0 && <div style={{ paddingInlineStart: 52, marginTop: 2 }}><RepeatLine item={single} /></div>}
        </td>
        <td className="tnum">{total(duration)}</td>
        <td>
          <span className="row" style={{ gap: 8 }}>
            {hasLanguage ? <LanguageSelect compact value={source.language} onChange={code => { if (code !== source.language || (!source.languageManual && folder)) void setLanguage(source, null, code); }} testId="SourceLanguage" />
              : <span className="muted">{t('Sources.Unknown')}</span>}
            {source.languageMixed && <span className="small muted">{t('Sources.Mixed')}</span>}
            {doubtful && <span title={t('Sources.Doubtful.Tooltip')}><Icon name="alert" size={15} color="var(--warning)" /></span>}
            {anyDoubtful && <span title={t('Sources.Doubtful.FolderTooltip')}><Icon name="alert" size={15} color="var(--warning)" /></span>}
            {doubtful && single?.language.code && (
              <button type="button" className="confirm-btn" title={tf('Sources.Confirm.Tooltip', { language: languageName(single.language.code) })}
                aria-label={tf('Sources.Confirm.Tooltip', { language: languageName(single.language.code) })} onClick={() => void setLanguage(source, null, single.language.code!)} data-testid="SourceConfirm">
                <Icon name="check" size={13} />
              </button>
            )}
          </span>
        </td>
        <td>{folder
          ? folderPaused
            ? <Pill kind="warn" testId="SourceFolderPaused"><span className="pill-dot" />{tf('Sources.Folder.Paused', { prepared: number(count), total: number(source.items.length) })}</Pill>
            : <Pill kind={folderKind}>{anyPreparation ? tf('Sources.Folder.Prepared', { prepared: number(prepared), total: number(source.items.length) }) : tf('Sources.Folder.Ready', { ready: number(ready), total: number(source.items.length) })}</Pill>
          : single && (single.excluded ? <Pill testId="SourceItemExcluded">{t('Sources.Item.Excluded')}</Pill> : <StateCell item={single} live={live[single.id]} toolsReady={toolsReady} />)}</td>
        <td style={{ maxWidth: 260 }}><Voices items={source.items} value={summary.voices} /></td>
        <td style={{ width: 40 }}>
          <span className="row" style={{ gap: 6, justifyContent: 'flex-end' }}>
            {/* A folder's removal stays in its «⋯», by its name. */}
            {!folder && <span className="row-bin"><Button kind="compact danger" icon="trash" title={t('Sources.Menu.Remove')} onClick={() => void remove(source)} testId="SourceRowRemove" /></span>}
            <MoreMenu title={t('Sources.Menu.More')} testId="SourceMenu" items={actions} />
          </span>
        </td>
      </tr>,
    );
    const shown = open ? shownLists.get(source.id) ?? filtered(source, filter) : [];
    const chosenIds = new Set(chosen.map(i => i.id));
    if (open) {
      const count = (f: Filter) => number(summary.counts[f]);
      const segments: [Filter, string, string][] = [
        ['all', tf('Sources.Filter.All', { count: count('all') }), 'SourceFilterAll'],
        ['inFolder', tf('Sources.Filter.InFolder', { count: count('inFolder') }), 'SourceFilterInFolder'],
        // M7.4 (214 A): only while some file repeats another, or while it is chosen.
        ...(summary.counts.repeats > 0 || filter === 'repeats' ? [['repeats', tf('Sources.Filter.Repeats', { count: count('repeats') }), 'SourceFilterRepeats'] as [Filter, string, string]] : []),
        ['gone', tf('Sources.Filter.Gone', { count: count('gone') }), 'SourceFilterGone'],
        ['excluded', tf('Sources.Filter.Excluded', { count: count('excluded') }), 'SourceFilterExcluded'],
      ];
      const picks = filter === 'repeats' ? shown.filter(isLeftOver) : shown;
      const all = picks.length > 0 && picks.every(i => chosenIds.has(i.id));
      rows.push(
        <tr key={source.id + '#tools'} className="child tools" data-testid="SourceItemsTools">
          <td colSpan={6}>
            <span className="row" style={{ gap: 12, paddingInlineStart: 26 }}>
              <input type="checkbox" className="pick" checked={all} ref={e => { if (e) e.indeterminate = !all && chosen.length > 0; }} onChange={() => toggleAll(source)}
                title={t(filter === 'repeats' ? 'Sources.Select.LeftOver' : 'Sources.Select.All')} aria-label={t(filter === 'repeats' ? 'Sources.Select.LeftOver' : 'Sources.Select.All')} data-testid="SourceSelectAll" />
              <span className="segment" role="group" aria-label={t('Sources.Filter.Label')}>
                {segments.map(([value, text, testId]) => (
                  <button key={value} type="button" className={filter === value ? 'on' : ''} aria-pressed={filter === value} onClick={() => setFilter(source, value)} data-testid={testId}>{text}</button>
                ))}
              </span>
              {chosen.length > 0 && <b className="nowrap" data-testid="SourceSelectedCount">{plural('Sources.Bulk.Selected', chosen.length)}</b>}
              <span className="small muted" data-testid="SourceSelectHint">{t(filter === 'repeats' ? 'Sources.Select.LeftOver.Hint' : 'Sources.Select.Hint')}</span>
            </span>
          </td>
        </tr>,
      );
      if (shown.length === 0) rows.push(<tr key={source.id + '#empty'} className="child"><td colSpan={6}><span className="small muted" style={{ paddingInlineStart: 52 }}>{t('Sources.Filter.Empty')}</span></td></tr>);
    }
    // M2: a long folder draws only the files around the view, between two spacers of the height the others take.
    const windowed = open && shown.length > FoldAbove;
    let drawn = shown;
    let below = 0;
    if (windowed) {
      const offsets = offsetsOf(source.id, shown);
      const { first, last } = drawnRows(offsets, view.top - (blockTops[source.id] ?? 0), view.height, OverscanPx);
      drawn = last >= first ? shown.slice(first, last + 1) : [];
      below = offsets[shown.length]! - offsets[last + 1]!;
      rows.push(<tr key={source.id + '#above'} className="child window-spacer" data-window-top={source.id} aria-hidden="true"><td colSpan={6} style={{ height: offsets[first] }} /></tr>);
    }
    // D299: they act on this file alone; one that is selected with others offers those too.
    const fileActions = (item: SourceItemDto): MenuItem[] => [
      ...(canKeep(item) ? [{ label: t('Sources.Bulk.Keep'), icon: 'check' as const, onClick: () => void keepItems(source, [item]), testId: 'SourceItemMenuKeep' }] : []),
      item.excluded
        ? { label: t('Sources.Menu.Include'), icon: 'undo', onClick: () => void includeItems(source, [item]), testId: 'SourceItemMenuInclude' }
        : { label: t('Sources.Menu.Exclude'), icon: 'ban', onClick: () => void excludeItems(source, [item]), testId: 'SourceItemMenuExclude' },
      'separator',
      { label: t('Sources.Bulk.Remove'), icon: 'trash', danger: true, onClick: () => setRemoving({ source, files: [item] }), testId: 'SourceItemMenuRemove' },
      ...(chosen.length > 1 && chosenIds.has(item.id) ? ['separator' as const, ...ofSelected('SourceItemMenu')] : []),
    ];
    const { under, joins } = pairsOf(shown, filter);
    for (const item of drawn) {
      const fileDoubtful = item.language.doubtful;
      const fileHasLanguage = item.audioPath !== null || item.language.code !== null;
      rows.push(
        <tr key={item.id} className={'child file' + (chosenIds.has(item.id) ? ' picked' : '') + (menu?.id === item.id ? ' menu-on' : '') + (under.has(item.id) || joins.has(item.id) ? ' pair' + (under.has(item.id) ? '' : ' first') + (joins.has(item.id) ? '' : ' last') : '')} data-testid="SourceFileRow" data-name={item.name}
          onContextMenu={e => { e.preventDefault(); setMenu({ id: item.id, items: fileActions(item), place: { x: e.clientX, y: e.clientY, align: 'left' }, button: null }); }}
          data-item={item.id} data-window-source={windowed ? source.id : undefined}>
          <td>
            <span className="row" style={{ gap: 8, paddingInlineStart: under.has(item.id) ? 54 : 26 }}>
              <input type="checkbox" className="pick" checked={chosenIds.has(item.id)} onChange={() => undefined}
                onClick={e => toggleItem(source, item, e.shiftKey)} aria-label={tf('Sources.Select.Item', { name: item.name })} data-testid="SourceItemSelect" />
              <span className="stack" style={{ gap: 1, minWidth: 0 }}>
                <span className="row" style={{ gap: 8, minWidth: 0 }}>
                  <span className="ellipsis">{item.name}</span>
                  {item.addedByWatch && item.state !== 'Ready' && <span className="tag new">{t('Sources.New')}</span>}
                  <RepeatPill item={item} names={names} stays={stays} />
                </span>
                <RepeatLine item={item} />
              </span>
            </span>
          </td>
          <td className="tnum secondary">{clock(item.durationMs)}</td>
          <td>
            <span className="row" style={{ gap: 8 }}>
              {fileHasLanguage ? <LanguageSelect compact value={item.language.code} onChange={code => { if (code !== item.language.code) void setLanguage(source, item.id, code); }} testId="FileLanguage" />
                : <span className="muted">{t('Sources.Unknown')}</span>}
              {fileDoubtful && <span title={t('Sources.Doubtful.Tooltip')}><Icon name="alert" size={15} color="var(--warning)" /></span>}
              {fileDoubtful && item.language.code && (
                <button type="button" className="confirm-btn" title={tf('Sources.Confirm.Tooltip', { language: languageName(item.language.code) })}
                  aria-label={tf('Sources.Confirm.Tooltip', { language: languageName(item.language.code) })} onClick={() => void setLanguage(source, item.id, item.language.code!)} data-testid="FileConfirm">
                  <Icon name="check" size={13} />
                </button>
              )}
            </span>
          </td>
          <td>{item.excluded ? <Pill testId="SourceItemExcluded">{t('Sources.Item.Excluded')}</Pill>
            : item.gone ? <Pill kind="warn" testId="SourceItemGone">{t('Sources.Item.Gone')}</Pill>
              : <StateCell item={item} live={live[item.id]} toolsReady={toolsReady} />}</td>
          <td style={{ maxWidth: 260 }}><Voices items={[item]} /></td>
          <td style={{ width: 84 }}>
            <span className="row" style={{ gap: 6, justifyContent: 'flex-end' }}>
              <span className="row-bin"><Button kind="compact danger" icon="trash" title={t('Sources.Bulk.Remove')} onClick={() => setRemoving({ source, files: [item] })} testId="SourceItemRemove" /></span>
              <button type="button" className={'btn compact icon row-more' + (menu?.id === item.id && menu.button ? ' on' : '')} title={t('Sources.Menu.More')} aria-label={t('Sources.Menu.More')}
                aria-haspopup="menu" aria-expanded={menu?.id === item.id && menu.button !== null} data-testid="SourceItemMenu"
                onClick={e => {
                  const button = e.currentTarget;
                  if (menu?.button === button) { setMenu(null); return; }
                  const box = button.getBoundingClientRect();
                  setMenu({ id: item.id, items: fileActions(item), place: { x: box.right, y: box.bottom + 4, align: 'right' }, button });
                }}>
                <Icon name="dots" size={16} />
              </button>
            </span>
          </td>
        </tr>,
      );
    }
    if (windowed) rows.push(<tr key={source.id + '#below'} className="child window-spacer" aria-hidden="true"><td colSpan={6} style={{ height: below }} /></tr>);
  }

  return (
    <div ref={split} className={'sources' + (detailSource ? ' with-detail ' + sourcesLayout(arrange, room) : '') + (arrange.secondFirst ? ' swap' : '')} data-testid="SourcesTab"
      data-layout={detailSource ? sourcesLayout(arrange, room) : undefined}>
      <div className={'panel sources-main' + (dragging ? ' dropping' : '')} {...dropTarget}>
        {!toolsReady && (
          <div className="banner warn" style={{ marginBottom: 12 }} data-testid="SourcesToolsMissing">
            <Icon name="download" size={20} color="var(--warning)" />
            <div className="grow"><div className="t">{t('Sources.Tools.Title')}</div><div className="s">{t('Sources.Tools.Text')}</div></div>
            <Button kind="compact" onClick={shell.showModels}>{t('Sources.Tools.Show')}</Button>
          </div>
        )}
        {data.blockingCode && (
          <div className="banner err" style={{ marginBottom: 12 }} data-testid="SourcesBlocking">
            <Icon name="alert" size={20} color="var(--error)" />
            <div className="grow"><div className="t">{errorTitle(data.blockingCode, data.blockingArgs)}</div><div className="s">{errorHelp(data.blockingCode, data.blockingArgs)}</div></div>
          </div>
        )}
        {notice && (
          <div className="inline-info" style={{ marginBottom: 12 }} data-testid="SourcesNotice">
            <Icon name="info" size={16} color="var(--accent)" /><span className="grow">{notice}</span>
            <button type="button" className="close-x" onClick={() => setNotice(null)} title={t('Common.Close')} aria-label={t('Common.Close')}><Icon name="close" size={12} /></button>
          </div>
        )}
        {error && (
          <div className="banner warn" style={{ marginBottom: 12 }} role="alert" data-testid="SourcesError">
            <Icon name="alert" size={18} color="var(--warning)" /><div className="grow s">{error}</div>
            <button type="button" className="close-x" onClick={() => setError(null)} title={t('Common.Close')} aria-label={t('Common.Close')}><Icon name="close" size={12} /></button>
          </div>
        )}
        <div className="spread sources-head" style={{ marginBottom: 10 }}>
          <div className="row" style={{ gap: 14 }}>
            <div className="subhead nowrap" data-testid="SourcesCount">{plural('Sources.Header.Count', data.sources.length)}</div>
            {data.durationMs !== null && <span className="small secondary nowrap">{tf('Sources.Header.Meta', { duration: total(data.durationMs), size: bytes(data.audioBytes) })}</span>}
            {data.repeats?.comparing && data.repeats.compared === 0 && <span className="small muted nowrap row" style={{ gap: 6 }} data-testid="SourcesComparing"><span className="spinner small" />{t('Sources.Repeats.Comparing')}</span>}
          </div>
          <div className="row" style={{ gap: 12 }}>
            <span className="small muted drop-hint">{t('Web.Sources.Header.Drop')}</span>
            <Button kind="primary" icon="plus" onClick={() => showAdding({})} testId="AddSource">{t('Sources.Add.Button')}</Button>
          </div>
        </div>
        {uploadRows}
        <div className="table-scroll" ref={scroller} onScroll={scrolled} data-testid="SourcesScroll">
          <table className="compact sources-table">
            <thead><tr>
              <th style={{ width: '32%' }}>{t('Sources.Column.Source')}</th><th>{t('Sources.Column.Duration')}</th><th>{t('Sources.Column.Language')}</th>
              <th>{t('Sources.Column.Preparation')}</th><th>{t('Sources.Column.Voices')}</th><th />
            </tr></thead>
            <tbody>{rows}</tbody>
          </table>
        </div>
      </div>
      {detailSource && (
        <SourceDetail key={detailSource.id} projectId={projectId} source={detailSource} onClose={() => setDetail(null)} onRemove={() => void remove(detailSource)}
          onLanguage={code => { if (code !== detailSource.items[0]!.language.code || detailSource.items[0]!.language.doubtful) void setLanguage(detailSource, null, code); }}
          onReplace={accept} />
      )}
      {dialog}
      {confirmDialog}
      {menu && <PointMenu place={menu.place} items={menu.items} onClose={closeMenu} keep={menu.button} testId="SourcePointMenu" />}
      {removing && (
        <RemoveItemsDialog projectId={projectId} source={removing.source} files={removing.files} onClose={() => setRemoving(null)}
          onDone={result => { setRemoving(null); if (result) { accept(result); onCountChanged(); } }} />
      )}
    </div>
  );
}

/** The file's detail keeps 600 beside a table of at least 600. */
function sourcesLayout(arrange: ReturnType<typeof useArrangement>, room: { width: number; height: number }) {
  return room.width === 0 ? 'beside' : layoutFor(arrange, room.width, room.height, room.width >= 600 + 16 + 600);
}
