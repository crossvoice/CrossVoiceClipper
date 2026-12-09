// The web client's shell (L2, D141): the Desktop's main window without its caption (the browser has one), with the pages the browser
// has (D148 point 9): the first start, Projects and Models (L2), and Categories, Ajustes and a project's page with «Resumen» and
// «Ajustes del proyecto» (L3.1, D150-D152). Every other section comes with its L3 slice and is not shown. L3.6 adds «Exportación», the
// global export profiles (82 B, D166), between Modelos and Ajustes as in the Desktop.
import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { api, ApiError } from './api';
import { Banner, Button } from './components';
import { ErrorCodes, HostEventKinds, type PlacesDto, type StatusDto } from './generated/contracts';
import { errorHelp, errorTitle, plural, setLanguage, setPlatform, t, tf, useLanguage, browserLanguage } from './i18n';
import { Icon, Logo } from './icons';
import { retryLive, startLive, useConnection, useHostEvents } from './live';
import { useModelsSummary } from './models/summary';
import { FirstStart, type FirstStartChoice } from './pages/FirstStart';
import { FirstStartModels } from './pages/FirstStartModels';
import { ModelsPage } from './pages/Models';
import { Projects } from './pages/Projects';
import { Settings } from './pages/Settings';
import { Categories } from './categories/Categories';
import { ProjectPage } from './project/Project';
import { ExportProfiles } from './exports/ExportProfiles';

export type Page = 'loading' | 'first-start' | 'first-start-models' | 'projects' | 'models' | 'categories' | 'exports' | 'settings' | 'project';

export type Shell = {
  page: Page;
  showProjects: () => void;
  /** L3.5: Projects without asking about a clip's draft, for the automatic paths (the project is gone, it was deleted), as the Desktop's
   * ShowProjects outside LeaveThenAsync. */
  showProjectsNow: () => void;
  showModels: () => void;
  showCategories: () => void;
  showSettings: () => void;
  /** L3.6 (D166): the global export profiles (82 B). */
  showExports: () => void;
  /** L3.1 (D150): a project's page; since L3.2 the tab that opens it takes the work (D156). */
  showProject: (id: string) => void;
  /** The open project's name, for the footer. */
  setProjectName: (name: string) => void;
  /** L3.4: the project shown is being extracted here, so the footer says «Extrayendo «X»» (S5). */
  setProjectExtracting: (extracting: boolean) => void;
  /** L3.5 (D164): the project's page asks before a clip's draft is lost when another page is shown (D112 point 11); true lets it go. */
  setLeaveGuard: (guard: (() => Promise<boolean>) | null) => void;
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

// The tips that speak of what the web client has (the others name what comes with later L3 slices). L3.1 adds moving the library
// in Ajustes; «double click to open» no longer applies, since one click opens a project (D153).
const TipKeys = ['Tip.2', 'Tip.4', 'Tip.5', 'Tip.6', 'Tip.7', 'Tip.8'];

type Route = { page: Page; project: string | null };

function routeFromHash(): Route {
  const hash = window.location.hash;
  if (hash === '#/models') return { page: 'models', project: null };
  if (hash === '#/categories') return { page: 'categories', project: null };
  if (hash === '#/exports') return { page: 'exports', project: null };
  if (hash === '#/settings') return { page: 'settings', project: null };
  const project = /^#\/project\/([0-9a-fA-F-]{36})$/.exec(hash);
  if (project) return { page: 'project', project: project[1]!.toLowerCase() };
  return { page: 'projects', project: null };
}

const HashOf: Partial<Record<Page, string>> = { projects: '#/', models: '#/models', categories: '#/categories', exports: '#/exports', settings: '#/settings' };

export function App() {
  useLanguage();
  const connection = useConnection();
  const models = useModelsSummary();
  const [page, setPage] = useState<Page>('loading');
  const [projectId, setProjectId] = useState<string | null>(null);
  const [projectName, setProjectName] = useState('');
  const [projectExtracting, setProjectExtracting] = useState(false);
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
  // L3.2 (D156): as the Desktop's shell, a project this tab opened stays open on the other pages (Models, Categorías, Ajustes) and is
  // left when the tab goes back to Projects; the Host lets it stop only when no other tab shows it. Closing the tab stops nothing.
  const worked = useRef<string | null>(null);
  useEffect(() => {
    if (page === 'project' && projectId) { worked.current = projectId; return; }
    if ((page === 'projects' || page === 'first-start') && worked.current) {
      const id = worked.current;
      worked.current = null;
      void api.closeProject(id).catch(() => {});
    }
  }, [page, projectId]);
  useEffect(() => {
    const timer = window.setInterval(() => setTip(i => (i + 1) % TipKeys.length), 20_000);
    return () => window.clearInterval(timer);
  }, []);

  const leaveGuard = useRef<(() => Promise<boolean>) | null>(null);
  const go = useCallback((next: Page, project: string | null = null, force = false) => {
    const show = () => {
      setPage(next);
      setProjectId(project);
      if (next !== 'project') { setProjectName(''); setProjectExtracting(false); }
      const hash = next === 'project' && project ? '#/project/' + project : HashOf[next];
      if (hash) history.replaceState(null, '', hash);
    };
    // L3.5: a clip's draft asks first (the Desktop's LeaveThenAsync).
    const guard = force ? null : leaveGuard.current;
    if (guard) void guard().then(leave => { if (leave) show(); });
    else show();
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
          if (current === 'loading' || current === 'first-start') {
            const route = routeFromHash();
            setProjectId(route.project);
            return route.page;
          }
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
    showProjectsNow: () => go('projects', null, true),
    showModels: () => go('models'),
    showCategories: () => go('categories'),
    showSettings: () => go('settings'),
    showExports: () => go('exports'),
    showProject: (id: string) => go('project', id),
    setProjectName,
    setProjectExtracting,
    setLeaveGuard: (guard: (() => Promise<boolean>) | null) => { leaveGuard.current = guard; },
    showFirstStart: () => go('first-start', null, true),
    showFirstStartModels: () => go('first-start-models', null, true),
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
    : page === 'models' || page === 'categories' || page === 'exports' || page === 'settings' ? t('Footer.Status.Global')
    : page === 'project' ? tf(projectExtracting ? 'Footer.Status.Extracting' : 'Footer.Status.Project', { name: projectName })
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
      {page === 'categories' && <Categories />}
      {page === 'exports' && <ExportProfiles />}
      {page === 'settings' && <Settings />}
      {page === 'project' && projectId && <ProjectPage key={projectId} projectId={projectId} />}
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
              <button type="button" className={page === 'projects' || page === 'project' ? 'on' : ''} disabled={!navEnabled} onClick={() => go('projects')} data-testid="NavProjects">
                <Icon name="grid" /><span>{t('Nav.Projects')}</span><span />
              </button>
              <button type="button" className={page === 'categories' ? 'on' : ''} disabled={!navEnabled} onClick={() => go('categories')} data-testid="NavCategories">
                <Icon name="tag" /><span>{t('Nav.Categories')}</span><span />
              </button>
              <button type="button" className={page === 'models' ? 'on' : ''} disabled={!navEnabled} onClick={() => go('models')} title={navEnabled && models.downloading ? models.navTooltip ?? undefined : undefined} data-testid="NavModels">
                <Icon name="chip" /><span>{t('Nav.Models')}</span>
                {navEnabled && models.downloading ? <span className="nav-percent" data-testid="NavModelsProgress">{models.navPercentText}</span> : <span />}
                {navEnabled && models.downloading && <span className="nav-bar"><i style={{ width: `${models.percent}%` }} /></span>}
              </button>
              <button type="button" className={page === 'exports' ? 'on' : ''} disabled={!navEnabled} onClick={() => go('exports')} data-testid="NavExports">
                <Icon name="export" /><span>{t('Nav.Exports')}</span><span />
              </button>
              <button type="button" className={page === 'settings' ? 'on' : ''} disabled={!navEnabled} onClick={() => go('settings')} data-testid="NavSettings">
                <Icon name="sliders" /><span>{t('Nav.Settings')}</span><span />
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
