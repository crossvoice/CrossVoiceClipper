// The web client's shell (L2, D141): the Desktop's main window without its caption (the browser has one), with the pages L2
// brings (D148 point 9): the first start, Projects and Models. Every other section comes with its L3 slice and is not shown.
import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { api, ApiError } from './api';
import { Banner, Button } from './components';
import { ErrorCodes, HostEventKinds, type PlacesDto, type StatusDto } from './generated/contracts';
import { errorHelp, errorTitle, plural, setLanguage, setPlatform, t, useLanguage, browserLanguage } from './i18n';
import { Icon, Logo } from './icons';
import { retryLive, startLive, useConnection, useHostEvents } from './live';
import { useModelsSummary } from './models/summary';
import { FirstStart, type FirstStartChoice } from './pages/FirstStart';
import { FirstStartModels } from './pages/FirstStartModels';
import { ModelsPage } from './pages/Models';
import { Projects } from './pages/Projects';

export type Page = 'loading' | 'first-start' | 'first-start-models' | 'projects' | 'models';

export type Shell = {
  page: Page;
  showProjects: () => void;
  showModels: () => void;
  showFirstStart: () => void;
  showFirstStartModels: () => void;
  /** A failed action outside a dialog: a dismissible banner, or nothing when the live connection already says the Host is gone. */
  showError: (error: unknown) => void;
  /** Projects tells the footer how many projects there are, or that the library is unavailable. */
  setProjectsStatus: (status: { count: number; unavailable: boolean }) => void;
  platform: 'windows' | 'linux';
  places: PlacesDto | null;
  firstStart: FirstStartChoice;
  setFirstStart: (choice: FirstStartChoice) => void;
};

const ShellContext = createContext<Shell | null>(null);

export function useShell(): Shell {
  const shell = useContext(ShellContext);
  if (!shell) throw new Error('outside the shell');
  return shell;
}

// The tips that speak of what the web client has in L2 (the others name what comes with L3, opening a project included).
const TipKeys = ['Tip.2', 'Tip.4', 'Tip.5', 'Tip.7', 'Tip.8'];

function pageFromHash(): Page {
  return window.location.hash === '#/models' ? 'models' : 'projects';
}

export function App() {
  useLanguage();
  const connection = useConnection();
  const models = useModelsSummary();
  const [page, setPage] = useState<Page>('loading');
  const [status, setStatus] = useState<StatusDto | null>(null);
  const [places, setPlaces] = useState<PlacesDto | null>(null);
  const [banner, setBanner] = useState<ApiError | null>(null);
  const [startError, setStartError] = useState<ApiError | null>(null);
  const [projectsStatus, setProjectsStatus] = useState({ count: 0, unavailable: false });
  const [tip, setTip] = useState(0);
  const [firstStart, setFirstStart] = useState<FirstStartChoice>({ language: browserLanguage(), path: '', edited: false });
  const firstStartLanguage = useRef(firstStart.language);
  firstStartLanguage.current = firstStart.language;

  useEffect(() => { startLive(); }, []);
  useEffect(() => {
    const timer = window.setInterval(() => setTip(i => (i + 1) % TipKeys.length), 20_000);
    return () => window.clearInterval(timer);
  }, []);

  const go = useCallback((next: Page) => {
    setPage(next);
    if (next === 'projects' || next === 'models') history.replaceState(null, '', next === 'models' ? '#/models' : '#/');
  }, []);

  // The first data, and again after a reconnection (generation), as the Desktop does when its Host becomes available.
  useEffect(() => {
    if (connection.state !== 'online') return;
    let cancelled = false;
    (async () => {
      try {
        const [settings, info, where] = await Promise.all([api.settings(), api.status(), api.places()]);
        if (cancelled) return;
        setStatus(info);
        setPlaces(where);
        setPlatform(where.separator === '/' ? 'linux' : 'windows');
        setStartError(null);
        // Before the first start is done there is no saved language: the one chosen on 11 A stays (review of L2).
        setLanguage(settings.language ?? firstStartLanguage.current);
        setPage(current => {
          if (!settings.firstStartCompleted) return current === 'first-start-models' ? current : 'first-start';
          if (current === 'loading' || current === 'first-start') return pageFromHash();
          return current;
        });
      } catch (error) {
        if (!cancelled && error instanceof ApiError && error.code !== ErrorCodes.HostUnreachable) setStartError(error);
      }
    })();
    return () => { cancelled = true; };
  }, [connection.state, connection.generation]);

  // D148 point 10: a language saved in another tab applies here too.
  // Another tab that finishes the first start takes this one to Projects, so two first starts never choose two libraries (review
  // of L2).
  useHostEvents([HostEventKinds.SettingsChanged], () => {
    api.settings().then(settings => {
      if (!settings.firstStartCompleted) return;
      setLanguage(settings.language);
      setPage(current => current === 'first-start' ? 'projects' : current);
    }).catch(() => {});
  });

  const showError = useCallback((error: unknown) => {
    if (error instanceof ApiError) {
      if (error.code !== ErrorCodes.HostUnreachable) setBanner(error);
    } else setBanner(new ApiError(ErrorCodes.Unexpected, {}, String(error), 0));
  }, []);

  const shell = useMemo<Shell>(() => ({
    page,
    showProjects: () => go('projects'),
    showModels: () => go('models'),
    showFirstStart: () => go('first-start'),
    showFirstStartModels: () => go('first-start-models'),
    showError,
    setProjectsStatus,
    platform: places?.separator === '/' ? 'linux' : 'windows',
    places,
    firstStart,
    setFirstStart,
  }), [page, go, showError, places, firstStart]);

  const firstStarting = page === 'first-start' || page === 'first-start-models';
  const navEnabled = !firstStarting && page !== 'loading';
  const statusText = !firstStarting && models.footerStatus ? models.footerStatus
    : firstStarting ? t('Footer.Status.FirstStart')
    : page === 'models' ? t('Footer.Status.Global')
    : projectsStatus.unavailable ? t('Footer.Status.Unavailable')
    : page === 'projects' ? plural('Footer.Status.Projects', projectsStatus.count)
    : t('App.Title');

  let content: ReactNode;
  if (connection.state === 'closed') content = <Closed />;
  else if (startError) content = (
    <Banner title={errorTitle(startError.code, startError.args)} message={errorHelp(startError.code, startError.args)} testId="StartError" />
  );
  else if (page === 'loading') content = <div className="center-fill"><span className="spinner" /></div>;
  else content = (
    <div className={'page' + (connection.state === 'reconnecting' ? ' inert' : '')} aria-busy={connection.state === 'reconnecting'} inert={connection.state === 'reconnecting'}>
      {page === 'first-start' && <FirstStart />}
      {page === 'first-start-models' && <FirstStartModels />}
      {page === 'projects' && <Projects />}
      {page === 'models' && <ModelsPage />}
    </div>
  );

  return (
    <ShellContext.Provider value={shell}>
      <div className="app">
        <div className="main">
          <aside className="sidebar">
            <div className="brand">
              <Logo />
              <div className="word"><div className="name">Cross<em>Voice</em></div><div className="sub">Clipper</div></div>
            </div>
            <nav className="nav" aria-label={t('App.Title')}>
              <button type="button" className={page === 'projects' ? 'on' : ''} disabled={!navEnabled} onClick={() => go('projects')} data-testid="NavProjects">
                <Icon name="grid" /><span>{t('Nav.Projects')}</span><span />
              </button>
              <button type="button" className={page === 'models' ? 'on' : ''} disabled={!navEnabled} onClick={() => go('models')} title={navEnabled && models.downloading ? models.navTooltip ?? undefined : undefined} data-testid="NavModels">
                <Icon name="chip" /><span>{t('Nav.Models')}</span>
                {navEnabled && models.downloading ? <span className="nav-percent" data-testid="NavModelsProgress">{models.navPercentText}</span> : <span />}
                {navEnabled && models.downloading && <span className="nav-bar"><i style={{ width: `${models.percent}%` }} /></span>}
              </button>
            </nav>
            <div className="bottom">
              <div className="tagline">{t('Brand.Tagline')}</div>
              {status && <div className="version" data-testid="Version">{status.version}</div>}
            </div>
          </aside>
          <main className="content">
            {connection.state === 'reconnecting' && (
              <div className="reconnect" role="status" data-testid="Reconnecting">
                <span className="spinner" />
                <div className="grow"><b className="strong">{t('Web.Reconnect.Title')}</b> <span className="secondary">{t('Web.Reconnect.Text')}</span></div>
              </div>
            )}
            {banner && connection.state === 'online' && (
              <div style={{ marginBottom: 16 }}>
                <Banner title={errorTitle(banner.code, banner.args)} message={errorHelp(banner.code, banner.args)} onDismiss={() => setBanner(null)} testId="GlobalBanner" />
              </div>
            )}
            {content}
          </main>
        </div>
        <footer className="footer">
          <b>{t('Footer.Tip')}</b><span className="tip-icon"><Icon name="bulb" size={13} /></span><span>{t(TipKeys[tip]!)}</span>
          <span className="right" data-testid="FooterStatus">{statusText}</span>
        </footer>
      </div>
    </ShellContext.Provider>
  );
}

/** 123 A: the tab's Clipper is gone (it closed by itself, D144, or with the PC). This tab cannot follow a new one, which has
 * another address; the user opens Clipper again from its shortcut or menu. */
function Closed() {
  const connection = useConnection();
  return (
    <div className="center-fill" data-testid="Closed">
      <div className="panel closed-card">
        <div className="empty-ico"><Icon name="power" size={28} /></div>
        <h1 className="welcome-title" style={{ marginTop: 18 }}>{t('Web.Closed.Title')}</h1>
        <p className="subtitle" style={{ lineHeight: 1.5 }}>{t('Web.Closed.Text')}</p>
        <div className="panel raised small secondary" style={{ marginTop: 18 }}>{t('Web.Closed.Hint')}</div>
        <div className="row" style={{ marginTop: 20 }}>
          <Button icon="refresh" onClick={retryLive} disabled={connection.state !== 'closed'} testId="ClosedRetry">{t('Web.Closed.Retry')}</Button>
        </div>
      </div>
    </div>
  );
}
