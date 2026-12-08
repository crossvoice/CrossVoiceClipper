// Screen 15 C (D58): changing the library folder, as the Desktop's ChangeLibraryDialog: move the projects there (copy, verify,
// then remove) or use the folder as it is. «Elegir…» opens the folder browser (121 A). A move in progress finishes or undoes
// itself; the dialog stays until then, with its progress from the Host's events.
import { useCallback, useEffect, useState } from 'react';
import { api, ApiError } from '../api';
import { Bar, Button, Dialog, DialogHead, ErrorText, Pill } from '../components';
import { bytes } from '../display';
import { FolderBrowser } from '../files/FolderBrowser';
import { ErrorCodes, HostEventKinds, type LibraryChangeMode, type LibraryCheckDto, type LibraryDto } from '../generated/contracts';
import { errorHelp, errorTitle, plural, t, tf } from '../i18n';
import { useConnection, useHostEvents } from '../live';
import { libraryFacts } from './FirstStart';

export function ChangeLibraryDialog({ onDone, onClose }: { onDone: () => void; onClose: () => void }) {
  const [current, setCurrent] = useState<LibraryDto | null>(null);
  const [path, setPath] = useState('');
  const [result, setResult] = useState<LibraryCheckDto | null>(null);
  const [mode, setMode] = useState<LibraryChangeMode>('Move');
  const [error, setError] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);
  const [progress, setProgress] = useState<{ value: number; text: string } | null>(null);
  const [picking, setPicking] = useState(false);
  // Review of L2: the connection dropped while the Host moved the library; the move goes on there (D144).
  const [waiting, setWaiting] = useState(false);
  const { generation } = useConnection();

  useEffect(() => {
    api.library().then(library => { setCurrent(library); if (!library.available) setMode('Switch'); }).catch(failure => { if (failure instanceof ApiError) setError(failure); });
  }, []);

  useEffect(() => {
    setResult(null);
    setError(null);
    if (path.trim().length === 0) return;
    let cancelled = false;
    const timer = window.setTimeout(async () => {
      try { const checked = await api.checkLibrary(path); if (!cancelled) setResult(checked); }
      catch (failure) { if (!cancelled && failure instanceof ApiError) setError(failure); }
    }, 350);
    return () => { cancelled = true; window.clearTimeout(timer); };
  }, [path]);

  // Once Clipper answers again, the library says whether the change ended: in the new folder it did; otherwise it was undone.
  useEffect(() => {
    if (!waiting) return;
    api.library().then(library => {
      setWaiting(false);
      setBusy(false);
      setProgress(null);
      if (library.root?.replace(/[\\/]+$/, '').toLowerCase() === path.trim().replace(/[\\/]+$/, '').toLowerCase()) onDone();
      else setCurrent(library);
    }).catch(() => {});
    // On every reconnection while waiting.
  }, [generation]);
  useHostEvents([HostEventKinds.LibraryChanged], () => { if (waiting) onDone(); });

  useHostEvents([HostEventKinds.LibraryMoveProgress], event => {
    if (!busy || mode !== 'Move') return;
    const done = Number(event.data.done ?? 0);
    const total = Number(event.data.total ?? 0);
    const project = event.data.project;
    setProgress({
      value: total === 0 ? 100 : (100 * done) / total,
      text: project ? tf('ChangeLibrary.Progress', { project, done: done + 1, total }) : t('ChangeLibrary.Finishing'),
    });
  });

  const canMove = current?.available === true;
  let note: string | null = canMove || current === null ? null : t('ChangeLibrary.MoveUnavailable');
  if (result?.sameAsCurrent) note = t('ChangeLibrary.Same');
  else if (result && mode === 'Move' && result.moveConflicts.length > 0) note = tf('ChangeLibrary.Conflicts', { names: result.moveConflicts.join(', ') });
  const ready = !busy && result !== null && result.problemCode === null && !result.sameAsCurrent && (mode === 'Switch' || (canMove && result.moveConflicts.length === 0));

  const confirm = async () => {
    setBusy(true);
    setError(null);
    if (mode === 'Move') setProgress({ value: 0, text: t('ChangeLibrary.Finishing') });
    try {
      await api.changeLibrary(path, mode);
      onDone();
    } catch (failure) {
      if (failure instanceof ApiError && failure.code === ErrorCodes.HostUnreachable) { setWaiting(true); return; }
      setBusy(false);
      setProgress(null);
      if (failure instanceof ApiError) setError(failure);
    }
  };

  const check = useCallback(async (folder: string) => libraryFacts(await api.checkLibrary(folder)), []);
  const count = current?.projectCount ?? 0;
  return (
    <Dialog onClose={onClose} busy={busy} width={760} label={t('ChangeLibrary.Title')} testId="ChangeLibraryDialog">
      <DialogHead eyebrow={t('ChangeLibrary.Eyebrow')} title={t('ChangeLibrary.Title')} onClose={onClose} busy={busy} />
      <label className="label" htmlFor="library-path" style={{ marginTop: 18 }}>{t('ChangeLibrary.NewFolder')}</label>
      <div className="row">
        <input id="library-path" className="field grow" value={path} placeholder={t('ChangeLibrary.PathHint')} disabled={busy} autoFocus
          onChange={e => setPath(e.target.value)} data-testid="ChangeLibraryPath" />
        <Button icon="folder" onClick={() => setPicking(true)} disabled={busy} testId="ChangeLibraryPick">{t('ChangeLibrary.Pick')}</Button>
      </div>
      {result && (
        <div className="row" style={{ marginTop: 8 }}>
          <Pill kind={result.problemCode === null ? 'ok' : 'err'}>{result.problemCode === null ? t('Common.Writable') : errorTitle(result.problemCode)}</Pill>
          <span className="small secondary">
            {tf('Common.DriveFree', { drive: result.driveName ?? '', free: bytes(result.freeBytes) })} · {result.isEmpty ? t('ChangeLibrary.Empty') : plural('ChangeLibrary.Found', result.projectsFound)}
          </span>
        </div>
      )}
      <div className="label" style={{ marginTop: 18 }}>{plural('ChangeLibrary.Question', count)}</div>
      <div className="stack" style={{ gap: 10 }}>
        <button type="button" className={'radio' + (mode === 'Move' ? ' on' : '')} disabled={!canMove || busy} onClick={() => setMode('Move')} data-testid="ChangeLibraryMove">
          <span className="dot" />
          <span><span className="strong" style={{ display: 'block' }}>{t('ChangeLibrary.Move.Title')}</span>
            <span className="small secondary" style={{ display: 'block', marginTop: 3 }}>{tf('ChangeLibrary.Move.Text', { size: bytes(current?.usedBytes ?? 0) })}</span></span>
        </button>
        <button type="button" className={'radio' + (mode === 'Switch' ? ' on' : '')} disabled={busy} onClick={() => setMode('Switch')} data-testid="ChangeLibrarySwitch">
          <span className="dot" />
          <span><span className="strong" style={{ display: 'block' }}>{t('ChangeLibrary.Switch.Title')}</span>
            <span className="small secondary" style={{ display: 'block', marginTop: 3 }}>{tf('ChangeLibrary.Switch.Text', { path: current?.root ?? '' })}</span></span>
        </button>
      </div>
      {note && <div className="warn-text" style={{ marginTop: 10 }} data-testid="ChangeLibraryNote">{note}</div>}
      {progress && (
        <div style={{ marginTop: 16 }} data-testid="ChangeLibraryProgress">
          <Bar value={progress.value} />
          <div className="small secondary" style={{ marginTop: 8 }}>{progress.text}</div>
        </div>
      )}
      <div style={{ marginTop: 10 }}><ErrorText message={error ? errorTitle(error.code, error.args) + '. ' + errorHelp(error.code, error.args) : null} testId="ChangeLibraryError" /></div>
      <div className="dialog-actions">
        <Button onClick={onClose} disabled={busy}>{t('Common.Cancel')}</Button>
        <Button kind="primary" icon="arrow" onClick={confirm} disabled={!ready} testId="ChangeLibraryConfirm">{t(mode === 'Move' ? 'ChangeLibrary.Move.Action' : 'ChangeLibrary.Switch.Action')}</Button>
      </div>
      {picking && (
        <FolderBrowser title={t('ChangeLibrary.Title')} initial={path.trim() || current?.root} action={t('Web.Files.Choose')} check={check}
          onChoose={folder => { setPath(folder); setPicking(false); }} onClose={() => setPicking(false)} />
      )}
    </Dialog>
  );
}
