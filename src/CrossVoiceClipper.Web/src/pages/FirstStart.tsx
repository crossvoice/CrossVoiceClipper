// Screen 11 A: the first start, step 1 of 3 (language and library folder), as the Desktop's FirstStartView. The language starts
// from the browser's (D148 point 10) and applies at once; the library folder starts at Documents\CrossVoice Clipper\<Biblioteca>,
// follows the language until the user edits it, and is checked as it changes. «Cambiar…» opens the folder browser (121 A).
import { useCallback, useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { Button, ErrorText, Pill } from '../components';
import { bytes } from '../display';
import { FolderBrowser, type FolderFacts } from '../files/FolderBrowser';
import type { LibraryCheckDto } from '../generated/contracts';
import { errorHelp, errorTitle, setLanguage, t, tf, type Language } from '../i18n';
import { Icon } from '../icons';

export type FirstStartChoice = { language: Language; path: string; edited: boolean };

export const Languages: { code: Language; name: string; flag: string }[] = [
  { code: 'es', name: 'Español', flag: 'es' },
  { code: 'en', name: 'English', flag: 'gb' },
];

/** The default library folder in a language: Documents\CrossVoice Clipper\Biblioteca (or Library). */
function defaultPath(documents: string | null | undefined, separator: string): string {
  if (!documents) return '';
  return [documents.replace(/[\\/]+$/, ''), 'CrossVoice Clipper', t('FirstStart.DefaultFolder')].join(separator);
}

/** The facts line of a checked library folder: its drive's free space and whether it can be written. */
export function libraryFacts(result: LibraryCheckDto): FolderFacts {
  const writable = result.problemCode === null;
  return {
    ok: writable,
    facts: (
      <>
        <span className="row" style={{ gap: 6 }}><Icon name="drive" size={14} color="var(--secondary)" />{tf('Common.DriveFree', { drive: result.driveName ?? '', free: bytes(result.freeBytes) })}</span>
        <Pill kind={writable ? 'ok' : 'err'} testId="LibraryWritable">{writable ? t('Common.Writable') : errorTitle(result.problemCode!)}</Pill>
      </>
    ),
  };
}

export function FirstStart() {
  const shell = useShell();
  const choice = shell.firstStart;
  const separator = shell.places?.separator ?? '\\';
  const [path, setPath] = useState(choice.path || defaultPath(shell.places?.documents, separator));
  const [result, setResult] = useState<LibraryCheckDto | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [picking, setPicking] = useState(false);
  const edited = useRef(choice.edited);
  const ticket = useRef(0);

  // The places arrive with the first data; until the user edits it, the folder follows the language.
  useEffect(() => {
    if (!edited.current && shell.places) setPath(defaultPath(shell.places.documents, separator));
  }, [shell.places, choice.language, separator]);

  useEffect(() => {
    setError(null);
    const mine = ++ticket.current;
    const timer = window.setTimeout(async () => {
      if (path.trim().length === 0) { setResult(null); return; }
      try {
        const checked = await api.checkLibrary(path);
        if (mine === ticket.current) setResult(checked);
      } catch {
        if (mine === ticket.current) setResult(null);
      }
    }, 350);
    return () => window.clearTimeout(timer);
  }, [path]);

  const remember = (next: Partial<FirstStartChoice>) => shell.setFirstStart({ language: choice.language, path, edited: edited.current, ...next });

  const chooseLanguage = (code: Language) => {
    setLanguage(code);
    remember({ language: code });
  };

  const check = useCallback(async (folder: string) => libraryFacts(await api.checkLibrary(folder)), []);

  const proceed = async () => {
    // Enter in the field and the button share this: one at a time (review of L2).
    if (busy) return;
    setBusy(true);
    try {
      await api.completeFirstStart({ language: choice.language, libraryRoot: path });
      remember({ path });
      shell.showFirstStartModels();
    } catch (failure) {
      if (failure instanceof ApiError) setError(errorTitle(failure.code, failure.args) + '. ' + errorHelp(failure.code, failure.args));
      else shell.showError(failure);
    } finally {
      setBusy(false);
    }
  };

  const facts = result ? libraryFacts(result) : null;
  return (
    <div className="center-fill" data-testid="FirstStart">
      <div className="panel fs-panel" style={{ width: '100%', maxWidth: 1000, padding: '30px 34px' }}>
        <div className="spread">
          <div className="eyebrow accent">{t('FirstStart.Eyebrow')}</div>
          <div className="progress-steps"><i className="on" /><i /><i /></div>
        </div>
        <h1 className="welcome-title">{t('FirstStart.Title')}</h1>
        <p className="subtitle">{t('FirstStart.Subtitle')}</p>
        <div className="fs-grid" style={{ display: 'grid', gridTemplateColumns: '300px 1fr', gap: '20px 28px', marginTop: 26, alignItems: 'start' }}>
          <div className="row" style={{ alignItems: 'flex-start' }}>
            <Icon name="globe" size={22} color="var(--accent)" />
            <div style={{ width: 240 }}><div className="subhead">{t('Settings.Language.Title')}</div><div className="small secondary" style={{ marginTop: 4 }}>{t('Settings.Language.Text')}</div></div>
          </div>
          <div>
            <div className="lang" style={{ width: 380, maxWidth: '100%' }}>
              <img src={`/flags/${Languages.find(l => l.code === choice.language)!.flag}.png`} alt="" />
              <select className="field" value={choice.language} onChange={e => chooseLanguage(e.target.value as Language)} aria-label={t('Settings.Language.Title')} data-testid="FirstStartLanguage">
                {Languages.map(l => <option key={l.code} value={l.code}>{l.name}</option>)}
              </select>
            </div>
            <div className="small muted" style={{ marginTop: 6 }}>{t('FirstStart.Language.BrowserHint')}</div>
          </div>
          <div className="divider" style={{ gridColumn: 'span 2', margin: '4px 0' }} />
          <div className="row" style={{ alignItems: 'flex-start' }}>
            <Icon name="folder" size={22} color="var(--accent)" />
            <div style={{ width: 240 }}><div className="subhead">{t('FirstStart.Library.Title')}</div><div className="small secondary" style={{ marginTop: 4 }}>{t('FirstStart.Library.Text')}</div></div>
          </div>
          <div>
            <div className="row">
              <input className="field grow" value={path} onChange={e => { edited.current = true; setPath(e.target.value); }} aria-label={t('FirstStart.Library.Title')} data-testid="FirstStartLibrary"
                onKeyDown={e => { if (e.key === 'Enter' && path.trim()) void proceed(); }} />
              <Button icon="folder" onClick={() => setPicking(true)} testId="FirstStartPick">{t('Settings.Library.Change')}</Button>
            </div>
            {facts && <div className="facts" style={{ marginTop: 10 }} data-testid="FirstStartFacts">{facts.facts}</div>}
            <div className="panel raised small secondary" style={{ marginTop: 14 }}>{t('FirstStart.Library.Info')}</div>
            <div style={{ marginTop: 10 }}><ErrorText message={error} testId="FirstStartError" /></div>
          </div>
        </div>
        <div className="spread" style={{ marginTop: 26 }}>
          <span className="small muted">{t('FirstStart.NextStep')}</span>
          <Button kind="primary" icon="arrow" onClick={proceed} disabled={busy || path.trim().length === 0} testId="FirstStartContinue">{t('FirstStart.Continue')}</Button>
        </div>
      </div>
      {picking && (
        <FolderBrowser title={t('FirstStart.PickFolder')} initial={path} action={t('Web.Files.Choose')} check={check}
          onChoose={folder => { edited.current = true; setPath(folder); remember({ path: folder, edited: true }); setPicking(false); }}
          onClose={() => setPicking(false)} />
      )}
    </div>
  );
}
