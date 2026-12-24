// The web client's shell (L2, D141): the Desktop's main window without its caption (the browser has one), with the pages the browser
// has (D148 point 9): the first start, Projects and Models (L2), and Categories, Ajustes and a project's page with «Resumen» and
// «Ajustes del proyecto» (L3.1, D150-D152). Every other section comes with its L3 slice and is not shown. L3.6 adds «Exportación», the
// global export profiles (82 B, D166), between Modelos and Ajustes as in the Desktop. L3.7 (D170) adds «Incidencias» at the bottom of the
// sidebar with its count of new errors (101 A), a page with the diagnostics and the report form, and the version notice (103 A) next to
// the version, read by the Host; with it every accepted screen is in the browser, and the footer shows every tip. M1 (175 A, D245): once
// per tab, over the first page, «Hay un modelo recomendado nuevo» when the Host offers the recommended model.
import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { api, ApiError } from './api';
import { Banner, Button } from './components';
import { ErrorCodes, HostEventKinds, type PlacesDto, type StatusDto } from './generated/contracts';
import { errorHelp, errorTitle, number, plural, setLanguage, setPlatform, t, tf, useLanguage, browserLanguage } from './i18n';
import { Icon, Logo } from './icons';
import { retryLive, startLive, useConnection, useHostEvents } from './live';
import { OfferDialog } from './models/OfferDialog';
import { applyModels, dismissRecommendedOffer } from './models/state';
import { useModelsSummary } from './models/summary';
import { FirstStart, type FirstStartChoice } from './pages/FirstStart';
import { FirstStartModels } from './pages/FirstStartModels';
import { FirstStartTemplates } from './pages/FirstStartTemplates';
import { ModelsPage } from './pages/Models';
import { Projects } from './pages/Projects';
import { Settings } from './pages/Settings';
import { Categories } from './categories/Categories';
import { ProjectPage } from './project/Project';
import { ExportProfiles } from './exports/ExportProfiles';
import { Issues } from './issues/Issues';
import { IssuesSeenKey, issuesSeen, markIssuesSeen } from './issues/text';
import { Assistant } from './assistant/Assistant';
import { askPlace, assistant, dropPlace } from './assistant/model';

export type Page = 'loading' | 'first-start' | 'first-start-models' | 'first-start-templates' | 'projects' | 'models' | 'categories' | 'exports' | 'settings' | 'issues' | 'project';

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
  /** L3.7 (D170): «Incidencias», the diagnostics (16 A, 101 A). */
  showIssues: () => void;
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
  /** N1 (D208): the first start's step 3, the templates (132 B). */
  showFirstStartTemplates: () => void;
  /** N1: Categories with a template selected (the end of the first start, 133 A), or Projects with it chosen for the first project
   * (131 A). The page shown reads it with templateHandoff; any other way to a page clears it. */
  showCategoriesWith: (template: string | null) => void;
  showProjectsWith: (template: string | null) => void;
  templateHandoff: () => string | null;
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

// L3.7 (D170): every screen is in the browser, so the footer shows the Desktop's tips: «double click to open» no longer applies, since
// one click opens a project (D153), and the Recycle Bin tip has a Linux form.
// N2 (D212) adds the phrase composer's general tips to the same rotation; «Tip.Composer.Editor» and «Tip.Composer.NoCategory» belong to one
// screen each and are not shown elsewhere. D235 adds the Sources tab's filter and selection (170 C).
const TipKeys = ['Tip.2', 'Tip.3', 'Tip.4', 'Tip.5', 'Tip.6', 'Tip.7', 'Tip.8', 'Tip.9', 'Tip.10', 'Tip.11', 'Tip.12', 'Tip.13', 'Tip.14', 'Tip.15', 'Tip.16', 'Tip.Voices.Named',
  'Tip.Composer.Extraction', 'Tip.Composer.Library', 'Tip.Composer.Coverage', 'Tip.Composer.Tab', 'Tip.Composer.Inventory', 'Tip.Sources.Gone', 'Tip.Assistant.Open', 'Tip.Assistant.Width', 'Tip.Assistant.Template'];

/** How long after the first page a tab asks for the version notice, as the Desktop's UpdateDelay (D138 point 11). */
const UpdateDelay = 4000;

type Route = { page: Page; project: string | null };

function routeFromHash(): Route {
  const hash = window.location.hash;
  if (hash === '#/models') return { page: 'models', project: null };
  if (hash === '#/categories') return { page: 'categories', project: null };
  if (hash === '#/exports') return { page: 'exports', project: null };
  if (hash === '#/settings') return { page: 'settings', project: null };
  if (hash === '#/issues') return { page: 'issues', project: null };
  const project = /^#\/project\/([0-9a-fA-F-]{36})$/.exec(hash);
  if (project) return { page: 'project', project: project[1]!.toLowerCase() };
  return { page: 'projects', project: null };
}

const HashOf: Partial<Record<Page, string>> = { projects: '#/', models: '#/models', categories: '#/categories', exports: '#/exports', settings: '#/settings', issues: '#/issues' };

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
  const [issues, setIssues] = useState(0);
  const [update, setUpdate] = useState<{ version: string; page: string | null } | null>(null);
  // M1 (175 A): answered in this tab, so it is not shown again while the Host's answer arrives.
  const [offerAnswered, setOfferAnswered] = useState(false);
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
  const where = useRef({ page, projectId });
  where.current = { page, projectId };
  const handoff = useRef<string | null>(null);
  // A template handed to Categorías when that page is already there.
  const [handoffs, setHandoffs] = useState(0);
  const templateHandoff = useCallback(() => handoff.current, []);
  const go = useCallback((next: Page, project: string | null = null, force = false, template: string | null = null, kept?: () => void) => {
    // The page already shown stays as it is, without asking (review of L3.7).
    if (!force && where.current.page === next && where.current.projectId === project) return;
    const show = () => {
      handoff.current = template;
      if (template !== null) setHandoffs(n => n + 1);
      setPage(next);
      setProjectId(project);
      if (next !== 'project') { setProjectName(''); setProjectExtracting(false); }
      const hash = next === 'project' && project ? '#/project/' + project : HashOf[next];
      if (hash) history.replaceState(null, '', hash);
    };
    // L3.5: a clip's draft asks first (the Desktop's LeaveThenAsync).
    const guard = force ? null : leaveGuard.current;
    if (guard) void guard().then(leave => { if (leave) show(); else kept?.(); });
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
        void setLanguage(settings.language ?? firstStartLanguage.current);
        setPage(current => {
          if (!settings.firstStartCompleted) return current === 'first-start-models' || current === 'first-start-templates' ? current : 'first-start';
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
      void setLanguage(settings.language);
      setPage(current => current === 'first-start' ? 'projects' : current);
    }).catch(() => {});
  });

  // L3.7 (D170, D138 point 1): the errors recorded since this browser last showed «Incidencias». While the page shows, and when it is
  // left, what it lists counts as seen; another tab of this browser follows through the storage event.
  const pageRef = useRef(page);
  const refreshIssues = useCallback(async (fromOtherTab = false) => {
    // Another tab's mark is not marked again here: two tabs showing the page would write to each other without end (review of L3.7).
    const onIssues = () => pageRef.current === 'issues';
    if (onIssues()) { if (!fromOtherTab) markIssuesSeen(); setIssues(0); return; }
    try {
      const count = await api.diagnosticErrors(issuesSeen());
      // A count asked before the page showed is not shown on it (review of L3.7).
      if (!onIssues()) setIssues(count);
    } catch { /* the count waits for the next event */ }
  }, []);
  useEffect(() => {
    const previous = pageRef.current;
    pageRef.current = page;
    if (page === 'issues' || previous === 'issues') { markIssuesSeen(); setIssues(0); }
  }, [page]);
  useEffect(() => { if (connection.state === 'online') void refreshIssues(); }, [connection.state, connection.generation, refreshIssues]);
  const issuesTimer = useRef<number | null>(null);
  useHostEvents([HostEventKinds.DiagnosticsAdded], () => {
    if (issuesTimer.current !== null) window.clearTimeout(issuesTimer.current);
    issuesTimer.current = window.setTimeout(() => { issuesTimer.current = null; void refreshIssues(); }, 400);
  });
  useEffect(() => {
    const storage = (e: StorageEvent) => { if (e.key === IssuesSeenKey) void refreshIssues(true); };
    window.addEventListener('storage', storage);
    return () => window.removeEventListener('storage', storage);
  }, [refreshIssues]);

  // L3.7 (D170, D136): the version notice, asked once a few seconds after the first page; the Host reads the release once per start.
  const asked = useRef(false);
  const shown = connection.state === 'online' && page !== 'loading';
  useEffect(() => {
    if (asked.current || !shown) return;
    const timer = window.setTimeout(() => {
      asked.current = true;
      // A tab that lost its Host before the answer asks again once it is back.
      api.update().then(notice => { if (notice.version) setUpdate({ version: notice.version, page: notice.page }); }).catch(() => { asked.current = false; });
    }, UpdateDelay);
    return () => window.clearTimeout(timer);
  }, [shown]);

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
    showIssues: () => go('issues'),
    showProject: (id: string) => go('project', id),
    setProjectName,
    setProjectExtracting,
    setLeaveGuard: (guard: (() => Promise<boolean>) | null) => { leaveGuard.current = guard; },
    showFirstStart: () => go('first-start', null, true),
    showFirstStartModels: () => go('first-start-models', null, true),
    showFirstStartTemplates: () => go('first-start-templates', null, true),
    showCategoriesWith: (template: string | null) => go('categories', null, false, template),
    showProjectsWith: (template: string | null) => go('projects', null, false, template),
    templateHandoff,
    showError,
    setProjectsStatus,
    platform: places?.separator === '/' ? 'linux' : 'windows',
    places,
    firstStart,
    setFirstStart,
  }), [page, go, templateHandoff, handoffs, showError, places, firstStart]);

  // M8: the assistant knows where I am, and opens the pages it is asked for (a project's tab waits for its page).
  useEffect(() => {
    assistant.setWhere(page === 'project' ? { projectId, projectName } : { page: page === 'exports' ? 'exportProfiles' : page, projectId: null, projectName: null, clipId: null });
  }, [page, projectId, projectName]);
  useEffect(() => {
    assistant.onGo = place => {
      const pages: Record<string, Page> = { projects: 'projects', categories: 'categories', models: 'models', exportProfiles: 'exports', settings: 'settings', issues: 'issues' };
      const next = pages[place.page];
      // A template just created is shown in Categorías, also when that page is already there.
      if (next) { go(next, null, place.templateId !== null && where.current.page === next, place.templateId); return; }
      if (!place.projectId) return;
      askPlace(place);
      if (where.current.page !== 'project' || where.current.projectId?.toLowerCase() !== place.projectId.toLowerCase()) go('project', place.projectId.toLowerCase(), false, null, dropPlace);
    };
    return () => { assistant.onGo = null; };
  }, [go]);

  const firstStarting = page === 'first-start' || page === 'first-start-models' || page === 'first-start-templates';
  const navEnabled = !firstStarting && page !== 'loading';
  const offer = !offerAnswered && navEnabled && connection.state === 'online' && !startError ? models.offer : null;
  const statusText = !firstStarting && models.footerStatus ? models.footerStatus
    : firstStarting ? t('Footer.Status.FirstStart')
    : page === 'models' || page === 'categories' || page === 'exports' || page === 'settings' || page === 'issues' ? t('Footer.Status.Global')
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
      {page === 'first-start-templates' && <FirstStartTemplates />}
      {page === 'projects' && <Projects />}
      {page === 'models' && <ModelsPage />}
      {page === 'categories' && <Categories />}
      {page === 'exports' && <ExportProfiles />}
      {page === 'settings' && <Settings />}
      {page === 'issues' && <Issues />}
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
              {/* N1 (D208): a project starts from a template, so Categories comes before Projects. */}
              <button type="button" className={page === 'categories' ? 'on' : ''} disabled={!navEnabled} onClick={() => go('categories')} title={t('Nav.Categories')} data-testid="NavCategories">
                <Icon name="tag" /><span>{t('Nav.Categories')}</span><span />
              </button>
              <button type="button" className={page === 'projects' || page === 'project' ? 'on' : ''} disabled={!navEnabled} onClick={() => go('projects')} title={t('Nav.Projects')} data-testid="NavProjects">
                <Icon name="grid" /><span>{t('Nav.Projects')}</span><span />
              </button>
              <button type="button" className={page === 'models' ? 'on' : ''} disabled={!navEnabled} onClick={() => go('models')} title={navEnabled && models.downloading && models.navTooltip ? models.navTooltip : t('Nav.Models')} data-testid="NavModels">
                <Icon name="chip" /><span>{t('Nav.Models')}</span>
                {navEnabled && models.downloading ? <span className="nav-percent" data-testid="NavModelsProgress">{models.navPercentText}</span> : <span />}
                {navEnabled && models.downloading && <span className="nav-bar"><i style={{ width: `${models.percent}%` }} /></span>}
              </button>
              <button type="button" className={page === 'exports' ? 'on' : ''} disabled={!navEnabled} onClick={() => go('exports')} title={t('Nav.Exports')} data-testid="NavExports">
                <Icon name="export" /><span>{t('Nav.Exports')}</span><span />
              </button>
              <button type="button" className={page === 'settings' ? 'on' : ''} disabled={!navEnabled} onClick={() => go('settings')} title={t('Nav.Settings')} data-testid="NavSettings">
                <Icon name="sliders" /><span>{t('Nav.Settings')}</span><span />
              </button>
            </nav>
            <div className="bottom">
              {/* S10 (101 A): «Incidencias» with the errors recorded since the diagnostics last showed. */}
              <nav className="nav bottom-nav" aria-label={t('Nav.Issues')}>
                <button type="button" className={page === 'issues' ? 'on' : ''} disabled={!navEnabled} onClick={() => go('issues')}
                  title={issues === 0 ? t('Nav.Issues.Tooltip') : plural('Nav.Issues.TooltipNew', issues)} data-testid="NavIssues">
                  <Icon name="alert" /><span>{t('Nav.Issues')}</span>
                  {navEnabled && issues > 0 && page !== 'issues' ? <span className="nav-count" data-testid="NavIssuesCount">{issues > 99 ? '99+' : number(issues)}</span> : <span />}
                </button>
              </nav>
              <div className="tagline">{t('Brand.Tagline')}</div>
              {status && <div className="version" data-testid="Version">{status.version}</div>}
              {/* S10 (103 A, D136): a newer release, next to the version; «Descargar» opens its page in a new tab. */}
              {update && (
                <div className="update-notice" data-testid="UpdateNotice">
                  <span className="t" data-testid="UpdateNoticeText">{tf('Update.Available', { version: update.version })}</span>
                  <button type="button" className="btn" disabled={!update.page} title={tf('Update.Available', { version: update.version })} onClick={() => { if (update.page) window.open(update.page, '_blank', 'noopener,noreferrer'); }}
                    data-testid="UpdateDownload">{t('Update.Download')}</button>
                </div>
              )}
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
          {navEnabled && connection.state !== 'closed' && !startError && <Assistant />}
        </div>
        {offer && (
          <OfferDialog offer={offer}
            onLater={() => { setOfferAnswered(true); void dismissRecommendedOffer(showError); }}
            onDone={result => { setOfferAnswered(true); applyModels(result); }} />
        )}
        <footer className="footer">
          {/* The vertical window (242): under 1000 the footer keeps its status only. */}
          <span className="footer-tip"><b>{t('Footer.Tip')}</b><span className="tip-icon"><Icon name="bulb" size={13} /></span><span>{t(TipKeys[tip] === 'Tip.3' && shell.platform === 'linux' ? 'Tip.3.Linux' : TipKeys[tip]!)}</span></span>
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
