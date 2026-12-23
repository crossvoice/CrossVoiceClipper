// 121 A (D147): the folder browser the Host serves, a window with places. A browser gives no paths of the PC, so the Host lists
// the folders (Technical Architecture §18): the user's folders and the drives (Windows) or mounted devices (Linux) on the left,
// the path as clickable parts on top, the folders with their date and contents, «Nueva carpeta», and the chosen path with its
// facts at the bottom. In file mode it also lists the files with the given extensions (a model's .gguf). Sheet 124 has what
// can happen: a folder that cannot be opened, a path that does not exist, a new folder, a folder that cannot be written. L3.2 (D157):
// with «multiple», several files are chosen with Ctrl or Shift, for a project's sources.
import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import { api, ApiError } from '../api';
import { Button, Dialog, DialogHead } from '../components';
import { bytes } from '../display';
import { ErrorCodes, PlaceKinds, type FolderEntryDto, type FolderListDto, type PlacesDto } from '../generated/contracts';
import { errorHelp, errorTitle, locale, plural, t, tf } from '../i18n';
import { Icon, type IconName } from '../icons';

export type FolderFacts = { ok: boolean; facts: ReactNode };

type Props = {
  title: string;
  initial?: string | null;
  mode?: 'folder' | 'file';
  extensions?: string[];
  action: string;
  /** What the chosen path means (the library's free space and whether it can be written); null when nothing is to be said. */
  check?: (path: string) => Promise<FolderFacts | null>;
  onChoose: (path: string) => void;
  /** L3.2: file mode with several files chosen at once (Ctrl or Shift, as the system's own window). */
  multiple?: boolean;
  onChooseMany?: (paths: string[]) => void;
  onClose: () => void;
  testId?: string;
};

const placeIcons: Record<string, IconName> = {
  [PlaceKinds.Home]: 'home', [PlaceKinds.Desktop]: 'desktop', [PlaceKinds.Documents]: 'doc',
  [PlaceKinds.Downloads]: 'download', [PlaceKinds.Videos]: 'film', [PlaceKinds.Music]: 'music',
};

function shortDate(iso: string | null): string {
  if (!iso) return '—';
  const when = new Date(iso);
  const now = new Date();
  if (when.toDateString() === now.toDateString()) return tf('Time.TodayAt', { time: when.toLocaleTimeString(locale(), { hour: '2-digit', minute: '2-digit' }) });
  return when.toLocaleDateString(locale(), when.getFullYear() === now.getFullYear() ? { day: 'numeric', month: 'short' } : { day: 'numeric', month: 'short', year: 'numeric' });
}

/** The folder that holds <path>, or null at a root: «D:\Clips» gives «D:\» (the Host refuses a bare «D:»), «/home» gives «/». */
export function parentOf(path: string): string | null {
  const trimmed = path.length > 3 ? path.replace(/[\\/]+$/, '') : path;
  const cut = Math.max(trimmed.lastIndexOf('/'), trimmed.lastIndexOf('\\'));
  if (cut < 0) return null;
  const head = trimmed.slice(0, cut);
  if (head.length === 0) return trimmed === '/' ? null : '/';
  if (/^[A-Za-z]:$/.test(head)) return trimmed.length > 3 ? head + '\\' : null;
  return head;
}

function contents(entry: FolderEntryDto): string {
  if (!entry.isFolder) return entry.sizeBytes === null ? '' : bytes(entry.sizeBytes);
  if (!entry.readable) return '';
  if (entry.empty) return t('Web.Files.Empty');
  return entry.folders === null ? '' : entry.folders > 0 ? plural('Web.Files.Folders', entry.folders) : '';
}

export function FolderBrowser({ title, initial, mode = 'folder', extensions, action, check, onChoose, multiple = false, onChooseMany, onClose, testId = 'FolderBrowser' }: Props) {
  const [picked, setPicked] = useState<string[]>([]);
  const anchor = useRef<string | null>(null);
  const many = mode === 'file' && multiple;
  const [places, setPlaces] = useState<PlacesDto | null>(null);
  const [listing, setListing] = useState<FolderListDto | null>(null);
  const [history, setHistory] = useState<string[]>([]);
  const [selected, setSelected] = useState<string | null>(null);
  const [path, setPath] = useState(initial ?? '');
  const [problem, setProblem] = useState<{ error: ApiError; path: string } | null>(null);
  const [facts, setFacts] = useState<FolderFacts | null>(null);
  const [creating, setCreating] = useState<string | null>(null);
  const [createError, setCreateError] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);
  const checking = useRef(0);
  // Set once the user goes somewhere, so the first listing, still on its way, does not take them back.
  const navigated = useRef(false);
  // Set once the user types in the path field: the first listing, still on its way, never replaces what they typed.
  const typed = useRef(false);
  const pathField = useRef<HTMLInputElement>(null);
  // Only the latest listing asked for is shown (review of L2: a slow folder could replace a newer one).
  const listingTicket = useRef(0);
  const shown = useRef<string | null>(null);
  const linux = places?.separator === '/';

  const open = useCallback(async (folder: string, remember = true) => {
    navigated.current = true;
    const ticket = ++listingTicket.current;
    setBusy(true);
    try {
      const list = await api.listFolder(folder, mode === 'file' ? extensions : undefined);
      if (ticket !== listingTicket.current) return;
      const previous = shown.current;
      if (remember && previous && previous !== list.path) setHistory(h => [...h, previous]);
      shown.current = list.path;
      setListing(list);
      setSelected(null);
      setPicked([]);
      anchor.current = null;
      setProblem(null);
      setCreating(null);
      if (mode === 'folder' || multiple) setPath(list.path);
    } catch (error) {
      if (ticket === listingTicket.current && error instanceof ApiError) setProblem({ error, path: folder });
    } finally {
      if (ticket === listingTicket.current) setBusy(false);
    }
  }, [mode, extensions]);

  useEffect(() => {
    let cancelled = false;
    api.places().then(async found => {
      if (cancelled) return;
      setPlaces(found);
      const start = initial && initial.length > 0 ? initial : found.documents ?? found.home;
      // A starting folder that does not exist yet (a library to be created) opens its nearest existing parent.
      let folder: string | null = start;
      while (folder) {
        try {
          const list = await api.listFolder(folder, mode === 'file' ? extensions : undefined);
          if (cancelled || navigated.current) return;
          shown.current = list.path;
          setListing(list);
          // Nor while the field has the focus: the user is about to type there (the caret would jump past what they type).
          if ((mode === 'folder' || multiple) && !typed.current && document.activeElement !== pathField.current) setPath(folder === start ? list.path : start);
          return;
        } catch {
          const parent: string | null = parentOf(folder);
          folder = parent && parent !== folder ? parent : null;
        }
      }
      if (!navigated.current) await open(found.home, false);
    }).catch(() => {});
    return () => { cancelled = true; };
    // Opened once, from where the caller starts.
  }, []);

  // The facts of the path that would be chosen, a moment after it stops changing.
  useEffect(() => {
    if (!check || mode !== 'folder' || path.trim().length === 0) { setFacts(null); return; }
    const ticket = ++checking.current;
    const timer = window.setTimeout(async () => {
      try {
        const result = await check(path.trim());
        if (ticket === checking.current) setFacts(result);
      } catch {
        if (ticket === checking.current) setFacts(null);
      }
    }, 300);
    return () => window.clearTimeout(timer);
  }, [path, check, mode]);

  const choose = () => {
    if (many) { if (picked.length > 0) onChooseMany?.(picked); return; }
    const value = mode === 'file' ? selected : path.trim();
    if (value) onChoose(value);
  };

  const clickEntry = (entry: FolderEntryDto, keys?: { ctrl: boolean; shift: boolean }) => {
    if (many && !entry.isFolder) {
      const files = (listing?.entries ?? []).filter(e => !e.isFolder).map(e => e.path);
      setProblem(null);
      setSelected(entry.path);
      if (keys?.shift && anchor.current && files.includes(anchor.current)) {
        const [a, b] = [files.indexOf(anchor.current), files.indexOf(entry.path)].sort((x, y) => x - y);
        setPicked(files.slice(a!, b! + 1));
        return;
      }
      anchor.current = entry.path;
      setPicked(current => keys?.ctrl ? (current.includes(entry.path) ? current.filter(p => p !== entry.path) : [...current, entry.path]) : [entry.path]);
      return;
    }
    if (entry.isFolder && !entry.readable) {
      setProblem({ error: new ApiError(ErrorCodes.FilesAccessDenied, { path: entry.path }, null, 409), path: entry.path });
      setSelected(entry.path);
      return;
    }
    setProblem(null);
    setSelected(entry.path);
    if (mode === 'folder' && entry.isFolder) setPath(entry.path);
    if (mode === 'file' && !entry.isFolder) setPath(entry.path);
  };

  const openEntry = (entry: FolderEntryDto) => {
    if (entry.isFolder) { if (entry.readable) void open(entry.path); else clickEntry(entry); }
    else if (many) onChooseMany?.(picked.length > 1 && picked.includes(entry.path) ? picked : [entry.path]);
    else if (mode === 'file') onChoose(entry.path);
  };

  const goBack = () => {
    const previous = history[history.length - 1];
    if (!previous) return;
    setHistory(h => h.slice(0, -1));
    void open(previous, false);
  };

  const createFolder = async () => {
    if (!listing || creating === null) return;
    try {
      const made = await api.createFolder(listing.path, creating);
      setCreating(null);
      setCreateError(null);
      await open(listing.path, false);
      setSelected(made.path);
      if (mode === 'folder') setPath(made.path);
    } catch (error) {
      if (error instanceof ApiError) setCreateError(error);
    }
  };

  /** 124 case 4: a typed path that does not exist can be created where its parent exists. */
  const createTyped = async () => {
    const target = (problem?.path ?? path.trim()).replace(/[\\/]+$/, '');
    const parent = parentOf(target);
    if (!parent) return;
    try {
      const made = await api.createFolder(parent, target.slice(Math.max(target.lastIndexOf('/'), target.lastIndexOf('\\')) + 1));
      await open(made.path);
    } catch (error) {
      if (error instanceof ApiError) setProblem({ error, path: target });
    }
  };

  const placeName = (kind: string, folder: string) => (kind === PlaceKinds.Home && !linux)
    ? folder.split(/[\\/]/).filter(Boolean).pop() ?? folder
    : t('Web.Files.Place.' + kind.charAt(0).toUpperCase() + kind.slice(1));

  const same = (a: string, b: string) => {
    const tidy = (p: string) => (p.length > 3 ? p.replace(/[\\/]+$/, '') : p);
    return linux ? tidy(a) === tidy(b) : tidy(a).toLowerCase() === tidy(b).toLowerCase();
  };
  const isOn = (folder: string) => listing !== null && same(listing.path, folder);
  const entries = listing?.entries ?? [];
  const chosen = mode === 'file' ? selected : path.trim();
  const canChoose = many ? picked.length > 0 : !!chosen && (mode === 'file' ? entries.some(e => e.path === selected && !e.isFolder) : facts === null || facts.ok);
  const pickedBytes = entries.filter(e => picked.includes(e.path)).reduce((sum, e) => sum + (e.sizeBytes ?? 0), 0);

  return (
    <Dialog onClose={onClose} width={1000} label={title} testId={testId}>
      <div style={{ margin: '-26px -28px', display: 'flex', flexDirection: 'column', height: 640, maxHeight: 'calc(100vh - 80px)' }}>
        <div style={{ padding: '18px 22px 12px' }}><DialogHead title={title} onClose={onClose} /></div>
        <div className="spread" style={{ padding: '0 22px 12px' }}>
          <div className="row" style={{ gap: 8, minWidth: 0 }}>
            <Button kind="compact" icon="chevronLeft" title={t('Web.Files.Back')} onClick={goBack} disabled={history.length === 0} testId="FolderBack" />
            <Button kind="compact" icon="up" title={t('Web.Files.Up')} onClick={() => listing?.parent && open(listing.parent)} disabled={!listing?.parent} testId="FolderUp" />
            <div className="fb-crumbs" data-testid="FolderParts">
              {(listing?.parts ?? []).map((part, i, all) => (
                <span key={part.path} className="row" style={{ gap: 4 }}>
                  <button type="button" className={'fb-crumb' + (i === all.length - 1 ? ' last' : '')} onClick={() => open(part.path)}>
                    {part.path === '/' ? '/' : part.name}
                  </button>
                  {i < all.length - 1 && <Icon name="chevronRight" size={12} color="var(--muted)" />}
                </span>
              ))}
            </div>
          </div>
          <Button kind="compact" icon="folderPlus" onClick={() => { setCreating(''); setCreateError(null); }} disabled={!listing} testId="NewFolder">{t('ChangeLibrary.NewFolder')}</Button>
        </div>
        <div className="fb-body" style={{ display: 'grid', gridTemplateColumns: '210px 1fr', flex: 1, minHeight: 0, borderTop: '1px solid var(--border)' }}>
          <div className="fb-places" data-testid="FolderPlaces">
            <div className="g">{t('Web.Files.Places')}</div>
            {(places?.places ?? []).map(place => (
              <button type="button" key={place.path} className={'p' + (isOn(place.path) ? ' on' : '')} onClick={() => open(place.path)}>
                <Icon name={placeIcons[place.kind] ?? 'folder'} size={15} color={isOn(place.path) ? 'var(--accent)' : 'var(--secondary)'} />
                <span className="ellipsis">{placeName(place.kind, place.path)}</span>
              </button>
            ))}
            <div className="g">{t(linux ? 'Web.Files.Devices' : 'Web.Files.Drives')}</div>
            {(places?.drives ?? []).map(drive => (
              <button type="button" key={drive.path} className={'p' + (isOn(drive.path) ? ' on' : '')} onClick={() => open(drive.path)} title={drive.label ?? undefined}>
                <Icon name="drive" size={15} color={isOn(drive.path) ? 'var(--accent)' : 'var(--secondary)'} />
                <span className="ellipsis">{drive.path === '/' ? t('Web.Files.Root') : linux ? drive.name : tf('Web.Files.Drive', { drive: drive.name })}</span>
                {drive.freeBytes !== null && <span className="free">{bytes(drive.freeBytes)}</span>}
              </button>
            ))}
          </div>
          <div className="fb-rows" data-testid="FolderEntries" aria-busy={busy}>
            <div className="fb-r h"><span /><span>{t('Web.Files.Column.Name')}</span><span>{t(mode === 'file' ? 'Web.Files.Column.Size' : 'Web.Files.Column.Modified')}</span><span /></div>
            {problem && (
              <div className="fb-problem" role="alert" data-testid="FolderProblem">
                <Icon name="alert" color={problem.error.code === ErrorCodes.FilesAccessDenied ? 'var(--warning)' : 'var(--error)'} />
                <div className="grow">
                  <div className={problem.error.code === ErrorCodes.FilesAccessDenied ? 'warn-text' : 'error-text'} style={{ fontSize: 13 }}>
                    {errorTitle(problem.error.code, problem.error.args)}. {errorHelp(problem.error.code, problem.error.args)}
                  </div>
                </div>
                {problem.error.code === ErrorCodes.FilesNotFound && mode === 'folder' && (
                  <Button kind="compact" icon="folderPlus" onClick={createTyped} testId="CreateTyped">{t('Web.Files.CreateIt')}</Button>
                )}
              </div>
            )}
            {creating !== null && (
              <div className="fb-r on">
                <Icon name="folderPlus" size={16} color="var(--accent)" />
                <input className={'field' + (createError ? ' invalid' : '')} style={{ minHeight: 30, padding: '4px 8px' }} autoFocus value={creating}
                  placeholder={t('Web.Files.NewFolderName')} aria-label={t('Web.Files.NewFolderName')}
                  onChange={e => { setCreating(e.target.value); setCreateError(null); }}
                  onKeyDown={e => { if (e.key === 'Enter') void createFolder(); if (e.key === 'Escape') { e.stopPropagation(); setCreating(null); } }} data-testid="NewFolderName" />
                <span />
                <Button kind="compact primary" onClick={createFolder} disabled={creating.trim().length === 0} testId="NewFolderCreate">{t('Web.Files.Create')}</Button>
              </div>
            )}
            {createError && <div className="fb-problem error-text" role="alert" data-testid="NewFolderError">{errorTitle(createError.code, createError.args)}. {errorHelp(createError.code, createError.args)}</div>}
            {entries.map(entry => {
              const on = many ? picked.includes(entry.path) : selected === entry.path;
              const icon: IconName = entry.isFolder ? (entry.readable ? 'folder' : 'lock') : 'box';
              return (
                <div key={entry.path} role="button" tabIndex={0} className={'fb-r' + (on ? ' on' : '') + (entry.isFolder && !entry.readable ? ' dim' : '')}
                  onClick={e => clickEntry(entry, { ctrl: e.ctrlKey || e.metaKey, shift: e.shiftKey })} onDoubleClick={() => openEntry(entry)}
                  onKeyDown={e => { if (e.key === 'Enter') openEntry(entry); if (e.key === ' ' && many) { e.preventDefault(); clickEntry(entry, { ctrl: true, shift: false }); } }}
                  data-testid="FolderEntry" data-name={entry.name} aria-selected={on}>
                  {many && !entry.isFolder
                    ? <span className={'ck' + (on ? ' on' : '')}>{on && <Icon name="check" size={12} color="var(--window)" />}</span>
                    : <Icon name={entry.isFolder || !many ? icon : 'film'} size={16} color={on ? 'var(--accent)' : entry.isFolder && !entry.readable ? 'var(--warning)' : 'var(--secondary)'} />}
                  <span className="ellipsis">{entry.name}</span>
                  <span className="meta">{entry.isFolder ? shortDate(entry.modifiedUtc) : contents(entry)}</span>
                  <span className="meta">{entry.isFolder ? contents(entry) : ''}</span>
                </div>
              );
            })}
            {listing && entries.length === 0 && creating === null && !problem && (
              <div className="fb-problem muted" data-testid="FolderNothing">{many ? t('Web.Files.NothingMedia') : mode === 'file' ? tf('Web.Files.NothingFiles', { extensions: (extensions ?? []).map(e => '.' + e).join(', ') }) : t('Web.Files.Nothing')}</div>
            )}
          </div>
        </div>
        <div className="fb-foot">
          <div className="row">
            <span className="small secondary" style={{ width: 64 }}>{t(mode === 'file' && !many ? 'Web.Files.File' : 'Web.Files.Path')}</span>
            <input className="field grow" value={path} ref={pathField}
              onChange={e => { typed.current = true; setPath(e.target.value); setSelected(null); }} readOnly={mode === 'file' && !many}
              onKeyDown={e => { if (e.key === 'Enter' && path.trim()) void open(path.trim()); }} aria-label={t(mode === 'file' ? 'Web.Files.File' : 'Web.Files.Path')} data-testid="FolderPath" />
          </div>
          <div className="spread">
            <div className="facts" data-testid="FolderFacts">
              {many ? <span className="small secondary" data-testid="FolderChosen">{picked.length > 0 ? plural('Web.Files.Chosen', picked.length, { size: bytes(pickedBytes) }) : t('Web.Files.ManyHint')}</span>
                : mode === 'file' ? <span className="small secondary">{tf('Web.Files.OnlyExtensions', { extensions: (extensions ?? []).map(e => '.' + e).join(', ') })}</span> : facts?.facts}
            </div>
            <div className="row">
              <Button onClick={onClose} testId="FolderCancel">{t('Common.Cancel')}</Button>
              <Button kind="primary" icon="check" onClick={choose} disabled={!canChoose} testId="FolderChoose">{action}</Button>
            </div>
          </div>
        </div>
      </div>
    </Dialog>
  );
}
