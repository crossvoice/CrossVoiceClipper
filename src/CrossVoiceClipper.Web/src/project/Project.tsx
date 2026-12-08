// L3.1: an open project (screen 17 B) as 131 A (D150): the Desktop's hero and only the tabs the browser has. In L3.1 those are
// «Resumen» and «Ajustes del proyecto» (33 B); each later L3 slice adds its tab in the Desktop's order. The browser does not open
// the project in the Engine in L3.1 (D152): its sources are not acquired, its extraction does not go on and no other project's work
// stops; L3.2 and L3.4 decide what «open» means with several tabs.
import { useCallback, useEffect, useState } from 'react';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { Button, Cover, Pill, type PillKind } from '../components';
import { bytes, dateAndTime, day } from '../display';
import { ErrorCodes, HostEventKinds, type ProjectDto } from '../generated/contracts';
import { errorTitle, libraryFolder, plural, t, tf, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { useConnection, useHostEvents } from '../live';
import { MoreMenu } from '../menu';
import { DeleteProjectDialog } from '../pages/DeleteProjectDialog';
import { ProjectNameDialog } from '../pages/ProjectNameDialog';
import { ProjectSettings } from './ProjectSettings';

type Tab = 'summary' | 'settings';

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
  const [dialog, setDialog] = useState<'rename' | 'delete' | null>(null);
  const [failed, setFailed] = useState(false);

  const gone = useCallback(() => shell.showProjects(), [shell]);
  const refresh = useCallback(async () => {
    try {
      const next = await api.project(projectId);
      setFailed(false);
      setProject(next);
      shell.setProjectName(next.name);
      // A project without a template, or whose template was deleted, opens on its settings, where it chooses one (33, case 1; D83).
      setTab(current => current ?? (next.template === null || next.template.templateDeleted ? 'settings' : 'summary'));
    } catch (failure) {
      if (failure instanceof ApiError && (failure.code === ErrorCodes.ProjectNotFound || failure.code === ErrorCodes.LibraryRootUnavailable)) gone();
      else { setFailed(true); shell.showError(failure); }
    }
  }, [projectId, shell, gone]);

  useEffect(() => { void refresh(); }, [refresh, generation]);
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
            <Cover name={project.name} size="lg" />
            <div style={{ minWidth: 0 }}>
              <div className="project-title ellipsis" data-testid="ProjectTitle">{project.name}</div>
              <div className="small secondary" style={{ margin: '3px 0 8px' }} data-testid="ProjectMeta">{meta}</div>
              <Pill kind={stateKind}>{project.problemCode !== null ? errorTitle(project.problemCode) : stateText}</Pill>
            </div>
          </div>
          <div className="row">
            {project.problemCode === null && <Button icon="pencil" onClick={() => setDialog('rename')} testId="RenameProject">{t('Detail.Rename')}</Button>}
            <MoreMenu title={t('Project.More')} testId="ProjectMenu" items={[
              ...(project.problemCode === null ? [{ label: t('Detail.Rename'), icon: 'pencil' as const, hint: 'F2', onClick: () => setDialog('rename') }] : []),
              { label: shell.platform === 'linux' ? t('Common.OpenInFileManager') : t('Project.Menu.OpenFolder'), icon: 'external', onClick: () => void reveal(), testId: 'ProjectMenuOpenFolder' },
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
        <button type="button" role="tab" aria-selected={tab === 'settings'} className={'tab' + (tab === 'settings' ? ' on' : '')} onClick={() => setTab('settings')} data-testid="ProjectTabSettings">
          {t('Project.Tab.Settings')}
        </button>
      </div>
      <div className="tab-body">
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
                ) : <div className="section-title" style={{ fontSize: 26, marginTop: 18 }} data-testid="ProjectSourceCount">{plural('Project.Sources.Count', project.sourceCount)}</div>}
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
      {dialog === 'delete' && <DeleteProjectDialog project={project} onClose={() => setDialog(null)} onDone={() => { setDialog(null); shell.showProjects(); }} />}
    </div>
  );
}
