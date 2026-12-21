// L3.4: the project's extraction as the Desktop's ExtractionViewModel keeps it (S5, screen 61 A, D105): read from the Host after an
// extraction, source, voice, clip or model change (at most one refresh every 400 ms, calls that arrive while one runs folded into one
// more), whatever tab shows, since it gives the hero its pill and buttons and the footer its «Extrayendo». «extraction.progress» moves
// one file's stage and percentage without a read. Every command result moves a stamp on, so a read that started before it is dropped
// (the Desktop's review 4). A tab whose project waits for another tab (D156, D162 point 4) shows the queue as it was left: «En espera».
// The «Modelo local» boxes live here too, so they stay as they were when the tab is shown again.
// M2 (178 B, D249): the same read gives the banner the sources' work: «● Preparando N de M» with «Pausar» while some file is still to be
// copied or prepared and no extraction runs, «● En pausa · N de M» with «Reanudar» once paused. It follows the preparation on every tab: a
// file that reaches another stage reads the extraction again, as at most one read every 400 ms.
import { useCallback, useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { ErrorCodes, HostEventKinds, type ExtractionConsoleDto, type ExtractionDto, type ExtractionStage } from '../generated/contracts';
import { number, plural, t, tf } from '../i18n';
import type { PillKind } from '../components';
import { useConnection, useHostEvents } from '../live';
import { isActiveRow } from './text';

export type ProjectExtraction = {
  data: ExtractionDto | null;
  /** This tab's project waits for another tab (D156): nothing moves until «Trabajar aquí». */
  waiting: boolean;
  refresh: () => Promise<void>;
  /** Replaces the data with a command's answer and drops reads that started before it. */
  applyCommand: (next: ExtractionDto) => void;
  /** A command that answered with something else started a new run («Volver a extraer toda la Biblioteca»): what shows (the previous
   * run, maybe finished, with «Ver en la Biblioteca») goes, reads that started before it are dropped, and the extraction is read again. */
  restarted: () => void;
  /** The «Modelo local» boxes: which are open, and what each read last. */
  consoles: Map<string, ExtractionConsoleDto>;
  open: Set<string>;
  toggleConsole: (itemId: string) => void;
  loadConsole: (itemId: string) => void;
};

export type Derived = {
  stopped: boolean;
  running: boolean;
  paused: boolean;
  active: boolean;
  finished: boolean;
  done: number;
  failed: number;
  showPause: boolean;
  showResume: boolean;
  showCancel: boolean;
  /** «Ver en la Biblioteca»: finished with clips, and the automatic composition not working (N2). */
  showLibrary: boolean;
  showRetryFailed: boolean;
  pill: [string, PillKind] | null;
  /** The footer says «Extrayendo «X»»: running, not finished, and this tab's project is the one that works. */
  extracting: boolean;
  /** M2 (178 B): no extraction runs and the sources' work is under way or paused: the banner shows its pill and «Pausar» or «Reanudar»
   * in «Renombrar»'s place. */
  work: boolean;
  workPaused: boolean;
  workPill: [string, PillKind] | null;
};

export function derive(data: ExtractionDto | null, waiting: boolean): Derived {
  const stopped = data?.run === 'Stopped';
  const running = data?.run === 'Running';
  const paused = data?.run === 'Paused';
  const active = running || paused;
  const items = data?.items ?? [];
  // 61 sheet, case 7: running with every file extracted or failed; a file prepared later still joins.
  const finished = running && items.length > 0 && items.every(i => i.stage === 'Done' || i.stage === 'Failed');
  const done = items.filter(i => i.stage === 'Done').length;
  const failed = items.filter(i => i.stage === 'Failed').length;
  const ended = done + failed;
  // N2 (D212): while the pass proposes, montages or stores, the queue still works: «Pausar» and «Cancelar» stay, as the Desktop's.
  const stage = data?.composition?.stage;
  const composing = stage === 'Proposing' || stage === 'Montaging' || stage === 'Storing';
  let pill: [string, PillKind] | null = null;
  if (data && active) {
    // Green when every file was extracted; amber when some failed or it is paused; red when every file failed.
    if (finished) pill = done === 0 ? [plural('Extraction.Pill.AllFailed', failed), 'err']
      : failed > 0 ? [plural('Extraction.Pill.FinishedFailed', failed), 'warn']
      : [plural('Extraction.Pill.Finished', items.length), 'ok'];
    else if (paused) pill = [tf('Extraction.Pill.Paused', { done: ended, total: items.length }), 'warn'];
    else if (waiting) pill = [tf('Web.Extraction.Pill.Waiting', { done: ended, total: items.length }), 'warn'];
    else pill = [tf('Extraction.Pill.Running', { current: Math.min(ended + 1, items.length), total: items.length }), 'info'];
  }
  // 178 B: with nothing to extract (never started, or every file done) the sources' work has its own pill and button; a project whose work
  // waits for another tab (D156) prepares nothing, so it shows them only once paused.
  const workPaused = data?.workPaused === true;
  const work = data !== null && (!active || finished) && (workPaused || (data.sourcesBusy && !waiting));
  const progress = { done: number(data?.prepared ?? 0), total: number(data?.files ?? 0) };
  const workPill: [string, PillKind] | null = !work ? null
    : workPaused ? [tf('Project.Work.Pill.Paused', progress), 'warn'] : [tf('Project.Work.Pill.Preparing', progress), 'info'];
  return {
    work, workPaused, workPill,
    stopped, running, paused, active, finished, done, failed,
    showPause: running && (!finished || composing),
    showResume: paused,
    showCancel: paused || (running && (!finished || composing)),
    showLibrary: finished && done > 0 && !composing,
    showRetryFailed: finished && failed > 0,
    pill,
    extracting: running && !finished && !waiting,
  };
}

/** The question of the 61 sheet, case 3: what is kept and what stops. */
export function cancelConsequence(data: ExtractionDto | null): string {
  const parts = [data && data.extracted > 0 ? plural('Extraction.Cancel.Kept', data.extracted) : t('Extraction.Cancel.KeptNone')];
  const running = data?.items.find(isActiveRow);
  if (running) parts.push(tf('Extraction.Cancel.Running', { name: running.name }));
  parts.push(t('Extraction.Cancel.New'));
  return parts.join(' ');
}

export function useProjectExtraction(projectId: string, extractionTab: boolean, waiting: boolean): ProjectExtraction {
  const shell = useShell();
  const { generation } = useConnection();
  const [data, setData] = useState<ExtractionDto | null>(null);
  const [consoles, setConsoles] = useState(() => new Map<string, ExtractionConsoleDto>());
  const [open, setOpen] = useState(() => new Set<string>());
  const running = useRef(false);
  const again = useRef(false);
  const soon = useRef<number | null>(null);
  const stamp = useRef(0);
  const alive = useRef(true);
  const tabShown = useRef(extractionTab);
  tabShown.current = extractionTab;
  // The user closed the active file's box: the next active files keep it closed until a box is opened again.
  const closedByUser = useRef(false);
  const active = useRef(new Set<string>());
  const consoleLoading = useRef(new Set<string>());
  const consoleAgain = useRef(new Set<string>());
  const openRef = useRef(open);
  openRef.current = open;
  useEffect(() => { alive.current = true; return () => { alive.current = false; if (soon.current !== null) window.clearTimeout(soon.current); }; }, []);

  /** Reads a box from the Host; calls that arrive while one runs are folded into one more. */
  const loadConsole = useCallback((itemId: string) => {
    if (consoleLoading.current.has(itemId)) { consoleAgain.current.add(itemId); return; }
    consoleLoading.current.add(itemId);
    void (async () => {
      try {
        do {
          consoleAgain.current.delete(itemId);
          try {
            const next = await api.extractionConsole(projectId, itemId);
            if (!alive.current) return;
            setConsoles(current => new Map(current).set(itemId, next));
          } catch { /* the box keeps what it showed */ }
        } while (consoleAgain.current.has(itemId));
      } finally {
        consoleLoading.current.delete(itemId);
      }
    })();
  }, [projectId]);

  const setBox = useCallback((itemId: string, value: boolean) => {
    setOpen(current => {
      if (current.has(itemId) === value) return current;
      const next = new Set(current);
      if (value) next.add(itemId); else next.delete(itemId);
      return next;
    });
    if (value) loadConsole(itemId);
  }, [loadConsole]);

  /** The active file's box opens by itself (unless the user closed one) and closes when the file is done. */
  const follow = useCallback((next: ExtractionDto) => {
    const now = new Set(next.items.filter(isActiveRow).map(i => i.itemId));
    for (const id of now) if (!active.current.has(id) && !closedByUser.current) setBox(id, true);
    for (const id of active.current) if (!now.has(id)) setBox(id, false);
    active.current = now;
  }, [setBox]);

  const dataRef = useRef(data);
  const show = useCallback((next: ExtractionDto) => {
    dataRef.current = next;
    setData(next);
    follow(next);
  }, [follow]);

  const refresh = useCallback(async () => {
    if (running.current) { again.current = true; return; }
    running.current = true;
    try {
      do {
        again.current = false;
        const before = stamp.current;
        const next = await api.extraction(projectId);
        if (!alive.current) return;
        if (before !== stamp.current) continue;
        show(next);
      } while (again.current);
    } catch (failure) {
      if (!(failure instanceof ApiError && (failure.code === ErrorCodes.ProjectNotFound || failure.code === ErrorCodes.LibraryRootUnavailable))) shell.showError(failure);
    } finally {
      running.current = false;
    }
  }, [projectId, shell, show]);

  const refreshSoon = useCallback(() => {
    if (soon.current !== null) return;
    soon.current = window.setTimeout(() => { soon.current = null; void refresh(); }, 400);
  }, [refresh]);

  const applyCommand = useCallback((next: ExtractionDto) => {
    stamp.current++;
    show(next);
  }, [show]);

  // «Trabajar aquí», or another tab taking the work, changes what moves.
  useEffect(() => { void refresh(); }, [refresh, generation, waiting]);
  // Showing the tab reads the extraction again, and its open boxes, as the Desktop's SetTab does.
  useEffect(() => {
    if (!extractionTab) return;
    void refresh();
    for (const id of openRef.current) loadConsole(id);
  }, [extractionTab, refresh, loadConsole]);

  const mine = (event: { data: Record<string, string> }) => event.data.project === projectId;
  useHostEvents([HostEventKinds.ExtractionChanged, HostEventKinds.SourcesChanged, HostEventKinds.VoicesChanged, HostEventKinds.ClipsChanged],
    event => { if (mine(event)) refreshSoon(); });
  // S5: the models decide whether «Extraer» is possible (61 sheet, cases 9 and «faltan modelos»).
  useHostEvents([HostEventKinds.ModelsChanged], () => refreshSoon());
  // 61 A: the Engine gives a preparing file its percentage; the Preparar line follows while the tab shows. M2 (178 B): on any tab, a file
  // that reaches another stage reads it again, so the banner's «Preparando N de M» follows the preparation.
  const stages = useRef(new Map<string, string>());
  useHostEvents([HostEventKinds.PreparationProgress], event => {
    if (!mine(event)) return;
    const item = event.data.item ?? '';
    const stage = event.data.stage ?? '';
    const moved = stages.current.get(item) !== stage;
    if (moved) stages.current.set(item, stage);
    if (tabShown.current || moved) refreshSoon();
  });
  // «extraction.progress»: one file's stage and percentage, without a read; a stage the row does not know yet asks for one, since
  // the totals change with it.
  useHostEvents([HostEventKinds.ExtractionProgress], event => {
    if (!mine(event) || !event.data.item) return;
    const item = event.data.item;
    const stage = event.data.stage as ExtractionStage;
    const value = Number.parseInt(event.data.percent ?? '0', 10) || 0;
    const current = dataRef.current;
    if (!current) return;
    const row = current.items.find(i => i.itemId === item);
    if (!row || row.stage !== stage) refreshSoon();
    if (!row || (row.stage === stage && row.percent === value)) return;
    show({ ...current, items: current.items.map(i => (i.itemId === item ? { ...i, stage, percent: value } : i)) });
  });
  // «extraction.console»: an open box reads its file's responses again.
  useHostEvents([HostEventKinds.ExtractionConsole], event => {
    if (mine(event) && event.data.item && openRef.current.has(event.data.item) && tabShown.current) loadConsole(event.data.item);
  });

  /** «Ver el modelo» / «Ocultar el modelo»: closing the active file's box keeps the next ones closed; opening any lets them open. */
  const toggleConsole = useCallback((itemId: string) => {
    const opening = !openRef.current.has(itemId);
    if (opening) closedByUser.current = false;
    else if (active.current.has(itemId)) closedByUser.current = true;
    setBox(itemId, opening);
  }, [setBox]);

  const restarted = useCallback(() => {
    stamp.current++;
    dataRef.current = null;
    setData(null);
    void refresh();
  }, [refresh]);

  return { data, waiting, refresh, applyCommand, restarted, consoles, open, toggleConsole, loadConsole };
}
