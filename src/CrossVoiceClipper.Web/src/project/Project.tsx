// L3.1: an open project (screen 17 B) as 131 A (D150): the Desktop's hero and only the tabs the browser has, in the Desktop's order;
// L3.2 adds «Fuentes» (41 B), where a project with a template opens, as in the Desktop. L3.2 (D156): opening the page opens the
// project in the Engine, so its sources are acquired, watched and prepared; if another tab then opens another project, this one
// waits and says so with «Trabajar aquí» (141 A). After a reconnection the tab only says again which project it shows. L3.3 adds
// «Voces» (51 A, D160) between Fuentes and Ajustes del proyecto, whose data also gives the tab its badge and the hero «Voces por confirmar».
// L3.4 adds «Extracción» (61 A, D162) between Voces and Ajustes del proyecto, whose data gives the hero its extraction pill and buttons
// (in «Renombrar»'s place while it runs) and the footer its «Extrayendo»; a tab whose project waits shows «En espera».
// L3.5 adds «Biblioteca» (71 A, D164) between Extracción and Ajustes del proyecto, with every non-rejected clip as its badge, «Ver en la
// Biblioteca» in the hero after a finished extraction, and the Library's actions in the «⋯» menu while it shows; a clip's draft asks
// before it is lost when the page leaves, and the browser's own warning covers closing or reloading the tab.
// L3.6 adds «Exportación» (81 B, D166) between Biblioteca and Ajustes del proyecto, without a badge.
// M2 (178 B, D249): with no extraction running, the sources' work under way or paused gives the hero its pill and «Pausar» or «Reanudar»
// in «Renombrar»'s place, on every tab. «Eliminar proyecto…» from here works while the project works: the Engine closes it first.
// M4 (183 A, D254): the hero's cover is the project's image or its initials, and opens «Editar portada» with its pencil; so does the «⋯» menu.
// N2 (157 C, D212) adds «Compositor» between Biblioteca and Exportación, with the characters that have an inventory as its badge; the
// Library's «Ajustar en el Compositor» opens it with that clip in the editor, and the hero says «Componiendo frases» while the pass works.
import { useCallback, useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { Button, Cover, Pill, type PillKind } from '../components';
import { ProjectCoverDialog } from '../covers/ProjectCoverDialog';
import { bytes, dateAndTime, day } from '../display';
import { ErrorCodes, HostEventKinds, type OpenProjectDto, type ProjectDto } from '../generated/contracts';
import { errorTitle, libraryFolder, number, plural, t, tf, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { useConnection, useHostEvents } from '../live';
import { useConfirm } from '../confirm';
import { MoreMenu } from '../menu';
import { DeleteProjectDialog } from '../pages/DeleteProjectDialog';
import { DuplicateProjectDialog } from '../pages/DuplicateProjectDialog';
import { ProjectNameDialog } from '../pages/ProjectNameDialog';
import { SourcesTab } from '../sources/Sources';
import { ExtractionHeroButtons, ExtractionTab } from '../extraction/Extraction';
import { derive, useProjectExtraction } from '../extraction/model';
import { needsAttention, useProjectVoices } from '../voices/model';
import { VoicesTab } from '../voices/Voices';
import { LibraryTab } from '../library/Library';
import { useProjectLibrary } from '../library/model';
import { ReextractLibraryDialog } from '../library/ReextractLibraryDialog';
import { ExportTab } from '../exports/Export';
import { ComposerHeroButtons, ComposerHeroPill, ComposerTab } from '../composer/Composer';
import { useProjectComposer } from '../composer/model';
import { composing } from '../extraction/text';
import { ProjectSettings } from './ProjectSettings';
import { assistant, usePlace } from '../assistant/model';

type Tab = 'summary' | 'sources' | 'voices' | 'extraction' | 'library' | 'composer' | 'export' | 'settings';

function state(p: ProjectDto): [string, PillKind] {
  if (p.problemCode !== null) return [t('Projects.State.Problem'), 'err'];
  return p.sourceCount > 0 ? [plural('Project.Sources.Count', p.sourceCount), 'info'] : [t('Projects.State.Empty'), ''];
}

export function ProjectPage({ projectId }: { projectId: string }) {
  useLanguage();
  const shell = useShell();
  const { generation } = useConnection();
  const [project, setProject] = useState<ProjectDto | null>(null);
  const [tab, setTab] = useState<Tab | null>(null);
  const [dialog, setDialog] = useState<'rename' | 'cover' | 'duplicate' | 'delete' | 'reextract' | null>(null);
  const [failed, setFailed] = useState(false);
  const [working, setWorking] = useState<OpenProjectDto | null>(null);
  const [opened, setOpened] = useState(false);
  // The voices give the tab its badge and the hero its pill, whatever tab shows (S4).
  const voices = useProjectVoices(projectId, tab === 'voices');
  const attention = needsAttention(voices.data);
  const characters = voices.data?.voices.length ?? 0;
  // The extraction gives the hero its pill and buttons and the footer its «Extrayendo», whatever tab shows (S5); a project another tab
  // took waits (D156, D162 point 4).
  const waiting = opened && working !== null && working.projectId !== projectId;
  const extraction = useProjectExtraction(projectId, tab === 'extraction', waiting);
  const extractionState = derive(extraction.data, waiting);
  useEffect(() => { shell.setProjectExtracting(extractionState.extracting); }, [shell, extractionState.extracting]);
  // The Library gives the tab its badge whatever tab shows, and keeps a clip's draft while another tab shows (S5, S7).
  const library = useProjectLibrary(projectId, tab === 'library', shell.showError);
  // N2: the Compositor gives its tab a badge and keeps its proposals and editor while another tab shows.
  const composer = useProjectComposer(projectId, tab === 'composer', shell.showError);
  const [confirm, ask] = useConfirm();
  library.ask = ask;
  // D112 point 11: leaving the project with a draft asks first; closing or reloading the tab gets the browser's own warning (D164).
  const hasDraft = library.hasDraft;
  useEffect(() => {
    shell.setLeaveGuard(() => library.askDiscard());
    return () => shell.setLeaveGuard(null);
  }, [shell, library]);
  useEffect(() => {
    if (!hasDraft) return;
    const warn = (e: BeforeUnloadEvent) => { e.preventDefault(); e.returnValue = ''; };
    window.addEventListener('beforeunload', warn);
    return () => window.removeEventListener('beforeunload', warn);
  }, [hasDraft]);

  // M8: the assistant is told which tab and which clip I have in front, and shows the tab, the clips or «Añadir fuente» it is asked for.
  const [addSource, setAddSource] = useState(0);
  const openClip = tab === 'library' ? library.selectedId : null;
  useEffect(() => { if (tab !== null) assistant.setWhere({ page: tab === 'settings' ? 'projectSettings' : tab, clipId: openClip }); }, [tab, openClip]);
  usePlace(projectId, tab !== null, place => {
    const next = place.page === 'projectSettings' ? 'settings' : place.page as Tab;
    setTab(next);
    if (next === 'library') void library.show(place);
    if (next === 'sources' && place.addSource) setAddSource(n => n + 1);
  });

  const gone = useCallback(() => shell.showProjectsNow(), [shell]);
  const refresh = useCallback(async () => {
    try {
      const next = await api.project(projectId);
      setFailed(false);
      setProject(next);
      shell.setProjectName(next.name);
      // A project without a template, or whose template was deleted, opens on its settings, where it chooses one (33, case 1; D83).
      setTab(current => current ?? (next.template === null || next.template.templateDeleted ? 'settings' : 'sources'));
    } catch (failure) {
      if (failure instanceof ApiError && (failure.code === ErrorCodes.ProjectNotFound || failure.code === ErrorCodes.LibraryRootUnavailable)) gone();
      else { setFailed(true); shell.showError(failure); }
    }
  }, [projectId, shell, gone]);

  useEffect(() => { void refresh(); }, [refresh, generation]);

  // D156: the page opens the project in the Engine once; after a reconnection it only says again which project it shows.
  // The open is asked again until it worked once (review of L3.2: a failed first open must not leave the tab only looking).
  const firstOpen = useRef(true);
  useEffect(() => {
    const take = firstOpen.current;
    (take ? api.openProject(projectId).then(() => { firstOpen.current = false; }) : api.viewProject(projectId))
      .then(() => setOpened(true))
      .catch(failure => { if (!(failure instanceof ApiError && failure.code === ErrorCodes.ProjectNotFound)) shell.showError(failure); });
  }, [projectId, generation, shell]);
  // Only the latest answer is shown, so two quick changes never leave the banner on the older one (review of L3.2).
  const workingTicket = useRef(0);
  const readWorking = useCallback(() => {
    const ticket = ++workingTicket.current;
    api.openProjectNow().then(next => { if (ticket === workingTicket.current) setWorking(next); }, () => {});
  }, []);
  useEffect(() => { if (opened) readWorking(); }, [opened, readWorking, generation]);
  useHostEvents([HostEventKinds.ProjectOpenChanged], readWorking);
  const workHere = async () => {
    try { await api.openProject(projectId); readWorking(); } catch (failure) { shell.showError(failure); }
  };
  useHostEvents([HostEventKinds.ProjectsChanged, HostEventKinds.LibraryChanged, HostEventKinds.TemplatesChanged], () => { void refresh(); });

  // F2 renames the open project wherever the focus is, as the Desktop's window does (not while typing or with a dialog open).
  const renamable = project !== null && project.problemCode === null && dialog === null;
  useEffect(() => {
    if (!renamable) return;
    const key = (e: KeyboardEvent) => {
      const target = e.target as HTMLElement;
      if (e.key !== 'F2' || target.tagName === 'INPUT' || target.tagName === 'TEXTAREA' || target.tagName === 'SELECT' || document.querySelector('.scrim')) return;
      e.preventDefault();
      setDialog('rename');
    };
    window.addEventListener('keydown', key);
    return () => window.removeEventListener('keydown', key);
  }, [renamable]);

  const reveal = async () => {
    if (!project) return;
    try { await api.reveal(project.folderPath); } catch (failure) { shell.showError(failure); }
  };

  // A first load that failed offers to try again instead of a spinner that never ends (review of L3.1); the banner says why.
  if (!project || tab === null) return (
    <div className="center-fill">
      {failed ? <Button icon="refresh" onClick={() => void refresh()} testId="ProjectRetry">{t('Banner.Retry')}</Button> : <span className="spinner" />}
    </div>
  );
  const [stateText, stateKind] = state(project);
  const folder = libraryFolder(project.folderName);
  const template = project.template && !project.template.templateDeleted ? project.template : null;
  const meta = template
    ? tf('Project.MetaTemplate', { date: day(project.createdUtc), folder, size: bytes(project.sizeBytes), template: template.name })
    : tf('Project.Meta', { date: day(project.createdUtc), folder, size: bytes(project.sizeBytes) });
  const openLabel = t(shell.platform === 'linux' ? 'Common.OpenInFileManager' : 'Common.OpenInExplorer');
  return (
    <div className="page" data-testid="ProjectPage">
      <div style={{ marginBottom: 12 }}>
        <button type="button" className="back-link" onClick={shell.showProjects} data-testid="BackToProjects"><Icon name="back" size={14} /><span>{t('Nav.Projects')}</span></button>
      </div>
      <div className="panel hero">
        <div className="spread">
          <div className="row" style={{ gap: 18, minWidth: 0 }}>
            {/* D254 (183 A1): the cover opens «Editar portada»; the pencil shows under the pointer or with the focus. */}
            {project.problemCode === null ? (
              <button type="button" className="cover-button" onClick={() => setDialog('cover')} title={t('Project.Cover.Edit')} aria-label={t('Project.Cover.Edit')} data-testid="ProjectCover">
                <Cover name={project.name} size="lg" project={project} />
                <span className="cover-pencil"><Icon name="pencil" size={14} /></span>
              </button>
            ) : <Cover name={project.name} size="lg" />}
            <div style={{ minWidth: 0 }}>
              <div className="project-title ellipsis" data-testid="ProjectTitle">{project.name}</div>
              <div className="small secondary" style={{ margin: '3px 0 8px' }} data-testid="ProjectMeta">{meta}</div>
              <div className="row" style={{ gap: 8 }}>
                <Pill kind={stateKind}>{project.problemCode !== null ? errorTitle(project.problemCode) : stateText}</Pill>
                {/* S5 (61 A): «Extrayendo 4 de 9», «En pausa · 3 de 9», «Extracción terminada»; «En espera» while another tab works. */}
                {/* While «Proponer» runs the banner is the request's: the extraction waits paused (the GPU does one thing at a time). */}
                {extractionState.pill && !composer.proposing && <Pill kind={extractionState.pill[1]} testId="ExtractionPill">{extractionState.pill[0]}</Pill>}
                {/* M2 (178 B): «● Preparando 1.234 de 70.412», or «● En pausa · 1.234 de 70.412». */}
                {extractionState.workPill && !composer.proposing && <Pill kind={extractionState.workPill[1]} testId="WorkPill">{extractionState.workPill[0]}</Pill>}
                <ComposerHeroPill model={composer} />
                {composing(extraction.data?.composition) && <Pill kind="info" testId="ComposingPill">{t('Extraction.Composition.Badge')}</Pill>}
                {attention && <Pill kind="warn" testId="VoicesAttention">{t('Voices.Hero.Attention')}</Pill>}
              </div>
            </div>
          </div>
          <div className="row">
            {composer.proposing
              ? <ComposerHeroButtons model={composer} />
              : <ExtractionHeroButtons projectId={project.id} extraction={extraction} onShowLibrary={() => setTab('library')} />}
            {/* «Renombrar» gives its place to the extraction's buttons (61 A); the «⋯» menu keeps it. */}
            {project.problemCode === null && !extractionState.active && !extractionState.work && !composer.proposing && <Button icon="pencil" onClick={() => setDialog('rename')} testId="RenameProject">{t('Detail.Rename')}</Button>}
            <MoreMenu title={t('Project.More')} testId="ProjectMenu" items={[
              ...(project.problemCode === null ? [{ label: t('Detail.Rename'), icon: 'pencil' as const, hint: 'F2', onClick: () => setDialog('rename') },
                { label: t('Project.Menu.EditCover'), icon: 'image' as const, onClick: () => setDialog('cover'), testId: 'ProjectMenuCover' },
                // M5 (185 A, D253): the project goes on as it is, unless its copy is opened.
                { label: t('Project.Menu.Duplicate'), icon: 'copy' as const, onClick: () => setDialog('duplicate'), testId: 'ProjectMenuDuplicate' }] : []),
              { label: shell.platform === 'linux' ? t('Common.OpenInFileManager') : t('Project.Menu.OpenFolder'), icon: 'external', onClick: () => void reveal(), testId: 'ProjectMenuOpenFolder' },
              // S7 (D22, D109): the Library's own actions, while it shows.
              ...(tab === 'library' ? ['separator' as const,
                { label: t('Clips.Menu.Reclassify'), icon: 'refresh' as const, onClick: () => void library.reclassify(), disabled: !library.canReclassify, testId: 'LibraryMenuReclassify' },
                { label: t('Clips.Menu.Reextract'), icon: 'refresh' as const, onClick: () => setDialog('reextract'), disabled: !library.canReextract, testId: 'LibraryMenuReextract' }] : []),
              'separator',
              { label: t('Project.Menu.Delete'), icon: 'trash', danger: true, onClick: () => setDialog('delete'), testId: 'ProjectMenuDelete' },
            ]} />
          </div>
        </div>
      </div>
      <div className="tabs" role="tablist">
        <button type="button" role="tab" aria-selected={tab === 'summary'} className={'tab' + (tab === 'summary' ? ' on' : '')} onClick={() => setTab('summary')} data-testid="ProjectTabSummary">
          {t('Project.Tab.Summary')}
        </button>
        <button type="button" role="tab" aria-selected={tab === 'sources'} className={'tab' + (tab === 'sources' ? ' on' : '')} onClick={() => setTab('sources')} data-testid="ProjectTabSources">
          {t('Project.Tab.Sources')}{project.sourceCount > 0 && <span className="count">{project.sourceCount}</span>}
        </button>
        <button type="button" role="tab" aria-selected={tab === 'voices'} className={'tab' + (tab === 'voices' ? ' on' : '')} onClick={() => setTab('voices')} data-testid="ProjectTabVoices">
          {t('Project.Tab.Voices')}{characters > 0 && <span className={'count' + (attention ? ' warn' : '')} data-testid="VoicesBadge">{characters}</span>}
        </button>
        <button type="button" role="tab" aria-selected={tab === 'extraction'} className={'tab' + (tab === 'extraction' ? ' on' : '')} onClick={() => setTab('extraction')} data-testid="ProjectTabExtraction">
          {t('Project.Tab.Extraction')}
        </button>
        <button type="button" role="tab" aria-selected={tab === 'library'} className={'tab' + (tab === 'library' ? ' on' : '')} onClick={() => setTab('library')} data-testid="ProjectTabLibrary">
          {t('Project.Tab.Library')}{library.total > 0 && <span className="count" data-testid="LibraryBadge">{number(library.total)}</span>}
        </button>
        <button type="button" role="tab" aria-selected={tab === 'composer'} className={'tab' + (tab === 'composer' ? ' on' : '')} onClick={() => setTab('composer')} data-testid="ProjectTabComposer">
          {t('Project.Tab.Composer')}{composer.count > 0 && <span className="count" data-testid="ComposerBadge">{number(composer.count)}</span>}
        </button>
        <button type="button" role="tab" aria-selected={tab === 'export'} className={'tab' + (tab === 'export' ? ' on' : '')} onClick={() => setTab('export')} data-testid="ProjectTabExport">
          {t('Project.Tab.Export')}
        </button>
        <button type="button" role="tab" aria-selected={tab === 'settings'} className={'tab' + (tab === 'settings' ? ' on' : '')} onClick={() => setTab('settings')} data-testid="ProjectTabSettings">
          {t('Project.Tab.Settings')}
        </button>
      </div>
      {opened && working && working.projectId !== project.id && (
        <div className="work-banner" role="status" data-testid="WorkingElsewhere">
          <Icon name="info" size={20} color="var(--accent)" />
          <div className="grow">
            <div className="t">{working.name ? tf('Web.Project.Waiting.Title', { name: working.name }) : t('Web.Project.Waiting.TitleNone')}</div>
            <div className="s">{tf('Web.Project.Waiting.Text', { project: project.name })}</div>
          </div>
          <Button kind="primary" onClick={() => void workHere()} testId="WorkHere">{t('Web.Project.WorkHere')}</Button>
        </div>
      )}
      <div className="tab-body">
        {tab === 'sources' && <SourcesTab projectId={project.id} addRequest={addSource} onAddRequest={() => setAddSource(0)} workPaused={extraction.data?.workPaused === true} onCountChanged={() => void refresh()} />}
        {tab === 'voices' && <VoicesTab projectId={project.id} voices={voices} onShowSources={() => setTab('sources')} />}
        {tab === 'extraction' && (
          <ExtractionTab projectId={project.id} projectName={project.name} templateName={template?.name ?? null} extraction={extraction}
            onShowSources={() => setTab('sources')} onShowVoices={() => setTab('voices')} />
        )}
        {tab === 'library' && <LibraryTab model={library} onShowExtraction={() => setTab('extraction')} onAdjust={clip => { composer.adjustClip(clip); setTab('composer'); }} />}
        {tab === 'composer' && <ComposerTab model={composer} />}
        {tab === 'export' && <ExportTab project={project} />}
        {tab === 'settings' && <ProjectSettings projectId={project.id} projectName={project.name} onProjectChanged={() => void refresh()} onGone={gone} />}
        {tab === 'summary' && (
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 380px', gap: 18, flex: 1, minHeight: 0 }} data-testid="ProjectSummary">
            <div className="panel center-fill">
              <div style={{ width: 620, textAlign: 'center' }} className="stack">
                <div className="empty-ico" style={{ alignSelf: 'center' }}><Icon name="folder" size={30} /></div>
                {project.sourceCount === 0 ? (
                  <>
                    <div className="section-title" style={{ fontSize: 26, marginTop: 18 }}>{t('Project.Empty.Title')}</div>
                    <div className="subtitle" style={{ marginTop: 12 }}>{t('Project.Empty.Text')}</div>
                  </>
                ) : (
                  <>
                    <div className="section-title" style={{ fontSize: 26, marginTop: 18 }} data-testid="ProjectSourceCount">{plural('Project.Sources.Count', project.sourceCount)}</div>
                    <div className="subtitle" style={{ marginTop: 12 }}>{t('Project.Sources.Next')}</div>
                    <div className="row" style={{ justifyContent: 'center', marginTop: 18 }}>
                      <Button kind="primary" icon="arrow" onClick={() => setTab('sources')} testId="SummaryShowSources">{t('Project.Sources.Show')}</Button>
                      <Button kind="accent-outline" icon="voice" onClick={() => setTab('voices')} testId="SummaryShowVoices">{t('Project.Voices.Show')}</Button>
                    </div>
                  </>
                )}
              </div>
            </div>
            <div className="panel stack">
              <div className="subhead" style={{ marginBottom: 14 }}>{t('Project.Details')}</div>
              <div className="panel raised">
                <div className="label">{t('Detail.Folder')}</div>
                <div className="row" style={{ gap: 8 }}><Icon name="folder" color="var(--accent)" /><span className="ellipsis">{folder}</span></div>
              </div>
              <div className="kv" style={{ marginTop: 14, gridTemplateColumns: '140px 1fr' }}>
                <span className="k">{t('Detail.Created')}</span><span>{dateAndTime(project.createdUtc)}</span>
                <span className="k">{t('Detail.Opened')}</span><span>{project.openedUtc ? dateAndTime(project.openedUtc) : t('Detail.NeverOpened')}</span>
                <span className="k">{t('Detail.Used')}</span><span>{bytes(project.sizeBytes)}</span>
              </div>
              <div className="divider" style={{ margin: '16px 0' }} />
              <div className="row"><Button icon="external" onClick={() => void reveal()} testId="ProjectOpenFolder">{openLabel}</Button></div>
            </div>
          </div>
        )}
      </div>
      {dialog === 'rename' && <ProjectNameDialog project={project} onClose={() => setDialog(null)} onDone={renamed => { setDialog(null); setProject(renamed); shell.setProjectName(renamed.name); }} />}
      {dialog === 'cover' && <ProjectCoverDialog project={project} onClose={() => setDialog(null)} onDone={changed => { setDialog(null); setProject(changed); }} />}
      {dialog === 'duplicate' && (
        <DuplicateProjectDialog project={project} open onClose={() => setDialog(null)} onDone={() => {}} onOpen={copy => { setDialog(null); shell.showProject(copy.id); }} />
      )}
      {dialog === 'delete' && <DeleteProjectDialog project={project} onClose={() => setDialog(null)} onDone={() => { setDialog(null); shell.showProjectsNow(); }} />}
      {dialog === 'reextract' && library.data && (
        <ReextractLibraryDialog projectId={project.id} projectName={project.name} library={library.data} onClose={() => setDialog(null)}
          onDone={result => { setDialog(null); library.reextracted(result); setTab('extraction'); extraction.restarted(); }} />
      )}
      {confirm}
    </div>
  );
}
