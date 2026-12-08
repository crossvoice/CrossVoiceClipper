// L3.2: the «Fuentes» tab (41 B with S4's 53 A columns, D80, D158), the Desktop's SourcesViewModel one to one: one table with folders
// unfolding into their episodes, the language in the row with ✓ for a doubtful one, the state as a pill, a bar or a line, «Voces
// que se oyen», the row's menu, the 41 sheet's page conditions, the empty project (42 C) and the preview panel (43 A). The browser
// adds (D157): files dropped from the file manager are uploaded, each with its bar, then added like chosen files; a dropped folder
// says how to add it; Ctrl+V with a link opens «Añadir fuente» on it.
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { api, ApiError, upload } from '../api';
import { useShell } from '../App';
import { Bar, Button, Pill } from '../components';
import { useConfirm } from '../confirm';
import { bytes } from '../display';
import { ErrorCodes, HostEventKinds, type PreparationState, type ProjectSourcesDto, type SourceDto, type SourceItemDto, type SourcesAddedDto } from '../generated/contracts';
import { errorHelp, errorTitle, plural, t, tf, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { useConnection, useHostEvents } from '../live';
import { MoreMenu } from '../menu';
import { AddSourceDialog, MediaExtensions, skippedNotice, type PendingTracks } from './AddSourceDialog';
import { SourceDetail } from './Detail';
import { LanguageSelect } from './LanguageSelect';
import {
  clock, heard, inPreparation, isAudio, itemError, itemState, kind as kindText, languageName, linkKind, progressText, total,
  trackUsed, unrecognized,
} from './text';

type Live = { progress?: number; stage?: PreparationState; stagePercent?: number };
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

function Voices({ items }: { items: SourceItemDto[] }) {
  const value = heard(items);
  const extra = unrecognized(value);
  return (
    <span className="ellipsis small" title={value.names || undefined}>
      {value.names}{extra && <span className="warn-text">{extra}</span>}{!value.names && !extra && <span className="muted">—</span>}
    </span>
  );
}

export function SourcesTab({ projectId, onCountChanged }: { projectId: string; onCountChanged: () => void }) {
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
  const known = useRef<Set<string> | null>(null);
  // Uploads go on when the tab or the page changes (review of L3.2); only what they show stops with the component.
  const uploadAbort = useRef(new AbortController());
  const mounted = useRef(true);
  // A track step asked while another dialog is open waits for it (review of L3.2: two drops replaced each other's step).
  const waiting = useRef<PendingTracks[]>([]);
  const dialogOpen = useRef(false);
  const refreshing = useRef<Promise<void> | null>(null);
  const again = useRef(false);

  const accept = useCallback((next: ProjectSourcesDto) => {
    // A new folder opens unfolded the first time it shows.
    if (known.current) {
      const added = next.sources.filter(s => s.kind === 'Folder' && !known.current!.has(s.id)).map(s => s.id);
      if (added.length > 0) setExpanded(current => new Set([...current, ...added]));
    }
    known.current = new Set(next.sources.map(s => s.id));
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
  const closeAdding = () => {
    const next = waiting.current.shift();
    if (next) { setAdding({ pending: next }); return; }
    dialogOpen.current = false;
    setAdding(null);
  };

  const added = (result: SourcesAddedDto) => {
    closeAdding();
    setError(null);
    setExpanded(current => new Set([...current, ...result.added]));
    setNotice(skippedNotice(result.skipped));
    accept(result.sources);
    onCountChanged();
  };

  const setLanguage = async (source: SourceDto, item: string | null, code: string) => {
    try { accept(await api.setSourceLanguage(projectId, source.id, code, item)); }
    catch (failed) { setError(failure(failed)); void refresh(); }
  };

  const remove = async (source: SourceDto) => {
    const size = source.audioBytes;
    const removed = await ask({
      caption: t('Sources.Remove.Caption'), question: tf('Sources.Remove.Question', { name: source.name }),
      consequence: size > 0 ? tf(shell.platform === 'linux' ? 'Web.Sources.Remove.Text.Linux' : 'Sources.Remove.Text', { size: bytes(size) }) : t('Sources.Remove.TextNothing'),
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

  const detailSource = useMemo(() => {
    const source = data?.sources.find(s => s.id === detail) ?? null;
    return source && source.kind !== 'Folder' && source.items[0]?.audioPath ? source : null;
  }, [data, detail]);
  useEffect(() => { if (detail && data && !detailSource) setDetail(null); }, [detail, data, detailSource]);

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
    const hasFailures = source.items.some(i => i.state === 'Failed' || (inPreparation(i) && i.preparation === 'Failed'));
    const anyPreparation = source.items.some(inPreparation);
    const prepared = source.items.filter(i => inPreparation(i) && i.preparation === 'Prepared').length;
    const ready = source.items.filter(i => i.state === 'Ready').length;
    const count = anyPreparation ? prepared : ready;
    const folderKind = count === source.items.length ? 'ok' : hasFailures ? 'warn' : 'info';
    const duration = folder ? (source.items.some(i => i.durationMs !== null) ? source.items.reduce((s, i) => s + (i.durationMs ?? 0), 0) : null) : single?.durationMs ?? null;
    const hasLanguage = source.items.some(i => i.audioPath !== null) || source.language !== null;
    const doubtful = !folder && single?.language.doubtful === true;
    const anyDoubtful = folder && source.items.some(i => i.language.doubtful);
    const typeText = source.kind === 'Link' ? linkKind(source.origin) : kindText(source.kind);
    const icon = folder ? 'folder' : source.kind === 'Link' ? 'link' : isAudio(source.origin) ? 'music' : 'film';
    rows.push(
      <tr key={source.id} className={'source-row' + (detail === source.id ? ' sel' : '')} onDoubleClick={() => { if (canPreview) setDetail(source.id); }}
        data-testid="SourceRow" data-name={source.name} data-kind={source.kind}>
        <td>
          <span className="row" style={{ gap: 8, minWidth: 0 }} title={tf('Sources.Tooltip', { kind: typeText, origin: source.uploaded ? t('Web.Sources.Uploaded') : source.origin })}>
            {folder
              ? <button type="button" className="caption-btn" onClick={() => toggle(source.id)} aria-expanded={open} aria-label={source.name} data-testid="SourceToggle"><Icon name={open ? 'chevronDown' : 'chevronRight'} size={14} /></button>
              : <span style={{ width: 22 }} />}
            <Icon name={icon} size={17} color={folder ? 'var(--accent)' : 'var(--secondary)'} />
            <b className="ellipsis" style={{ fontWeight: 600 }}>{source.name}</b>
            {folder && !source.originUnavailable && <span className="watch" title={t('Sources.Watched.Tooltip')} data-testid="SourceWatched"><Icon name="eye" size={12} color="var(--active)" />{t('Sources.Watched')}</span>}
            {folder && source.originUnavailable && <span className="watch off" title={t('Sources.Unavailable.Tooltip')} data-testid="SourceUnavailable"><Icon name="eye" size={12} color="var(--warning)" />{t('Sources.Unavailable')}</span>}
          </span>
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
          ? <Pill kind={folderKind}>{anyPreparation ? tf('Sources.Folder.Prepared', { prepared, total: source.items.length }) : tf('Sources.Folder.Ready', { ready, total: source.items.length })}</Pill>
          : single && <StateCell item={single} live={live[single.id]} toolsReady={toolsReady} />}</td>
        <td style={{ maxWidth: 260 }}><Voices items={source.items} /></td>
        <td style={{ width: 40 }}>
          <MoreMenu title={t('Sources.Menu.More')} testId="SourceMenu" items={[
            ...(canPreview ? [{ label: t('Sources.Menu.Preview'), icon: 'wave' as const, onClick: () => setDetail(source.id), testId: 'SourceMenuPreview' }] : []),
            ...(hasFailures ? [{ label: t('Sources.Menu.Retry'), icon: 'refresh' as const, onClick: () => void retry(source), testId: 'SourceMenuRetry' }] : []),
            ...(source.kind !== 'Link' && !source.uploaded ? [{ label: t('Sources.Menu.OpenOrigin'), icon: 'external' as const, onClick: () => void openOrigin(source), testId: 'SourceMenuOpenOrigin' }] : []),
            'separator' as const,
            { label: t('Sources.Menu.Remove'), icon: 'trash', danger: true, onClick: () => void remove(source), testId: 'SourceMenuRemove' },
          ]} />
        </td>
      </tr>,
    );
    if (open) for (const item of source.items) {
      const fileDoubtful = item.language.doubtful;
      const fileHasLanguage = item.audioPath !== null || item.language.code !== null;
      rows.push(
        <tr key={item.id} className="child" data-testid="SourceFileRow" data-name={item.name}>
          <td>
            <span className="row" style={{ gap: 8, paddingLeft: 52 }}>
              <span className="ellipsis">{item.name}</span>
              {item.addedByWatch && item.state !== 'Ready' && <span className="tag new">{t('Sources.New')}</span>}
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
          <td><StateCell item={item} live={live[item.id]} toolsReady={toolsReady} /></td>
          <td style={{ maxWidth: 260 }}><Voices items={[item]} /></td>
          <td />
        </tr>,
      );
    }
  }

  return (
    <div className={'sources' + (detailSource ? ' with-detail' : '')} data-testid="SourcesTab">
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
        <div className="spread" style={{ marginBottom: 10 }}>
          <div className="row" style={{ gap: 14 }}>
            <div className="subhead nowrap" data-testid="SourcesCount">{plural('Sources.Header.Count', data.sources.length)}</div>
            {data.durationMs !== null && <span className="small secondary nowrap">{tf('Sources.Header.Meta', { duration: total(data.durationMs), size: bytes(data.audioBytes) })}</span>}
          </div>
          <div className="row" style={{ gap: 12 }}>
            <span className="small muted drop-hint">{t('Web.Sources.Header.Drop')}</span>
            <Button kind="primary" icon="plus" onClick={() => showAdding({})} testId="AddSource">{t('Sources.Add.Button')}</Button>
          </div>
        </div>
        {uploadRows}
        <div className="table-scroll">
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
    </div>
  );
}
