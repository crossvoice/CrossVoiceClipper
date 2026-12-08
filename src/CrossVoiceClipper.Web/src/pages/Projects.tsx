// Screens 01 B (the projects list with its side detail), 12 B (no projects yet, with 32 C's template), the unavailable library of
// 16 A, S9's interrupted library move and 22 B2's note while the models download, as the Desktop's ProjectsView. Opening a
// project comes with L3 (D148 point 9), so the web client has no «Abrir proyecto» in L2.
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { Banner, Bar, Button, Cover, ErrorText, Pill, type PillKind } from '../components';
import { bytes, dateAndTime, relative } from '../display';
import { ErrorCodes, HostEventKinds, LibraryRecoveryDtoValues, type LibraryDto, type ProjectDto, type TemplateSummaryDto } from '../generated/contracts';
import { errorHelp, errorTitle, libraryFolder, number, plural, t, tf, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { useConnection, useHostEvents } from '../live';
import { useModelsSummary } from '../models/summary';
import { ChangeLibraryDialog } from './ChangeLibraryDialog';
import { DeleteProjectDialog } from './DeleteProjectDialog';
import { ProjectNameDialog } from './ProjectNameDialog';

type Dialog = { kind: 'create' } | { kind: 'rename'; project: ProjectDto } | { kind: 'delete'; project: ProjectDto } | { kind: 'library' } | null;

function problem(project: ProjectDto) { return project.problemCode !== null; }

function subtitle(p: ProjectDto) {
  return problem(p) ? errorTitle(p.problemCode!) : p.sourceCount > 0 ? plural('Project.Sources.Count', p.sourceCount) : t('Projects.EmptyProject');
}

function state(p: ProjectDto): [string, PillKind] {
  if (problem(p)) return [t('Projects.State.Problem'), 'err'];
  return p.sourceCount > 0 ? [plural('Project.Sources.Count', p.sourceCount), 'info'] : [t('Projects.State.Empty'), ''];
}

export function Projects() {
  useLanguage();
  const shell = useShell();
  const { generation } = useConnection();
  const models = useModelsSummary();
  const [library, setLibrary] = useState<LibraryDto | null>(null);
  const [projects, setProjects] = useState<ProjectDto[]>([]);
  const [loaded, setLoaded] = useState(false);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [search, setSearch] = useState('');
  const [dialog, setDialog] = useState<Dialog>(null);
  const [templates, setTemplates] = useState<TemplateSummaryDto[]>([]);
  const [newName, setNewName] = useState('');
  const [newTemplate, setNewTemplate] = useState<string | null>(null);
  const [inlineError, setInlineError] = useState<string | null>(null);
  const creating = useRef(false);

  const refresh = useCallback(async (select?: string) => {
    try {
      const lib = await api.library();
      const all = lib.available ? await api.projects() : [];
      setLibrary(lib);
      setProjects(all);
      setLoaded(true);
      if (select) setSelectedId(select);
      if (all.length === 0 && lib.available) {
        const [list, suggested] = await Promise.all([api.templates(), api.suggestedTemplate()]);
        const usable = list.filter(x => x.categoryCount > 0);
        setTemplates(usable);
        setNewTemplate(current => usable.some(x => x.id === current) ? current : (usable.find(x => x.id === suggested) ?? usable[0])?.id ?? null);
      }
    } catch (failure) {
      if (failure instanceof ApiError && failure.code === ErrorCodes.LibraryRootUnavailable) {
        setProjects([]);
        setLoaded(true);
        try { setLibrary(await api.library()); } catch { /* keeps the last one */ }
      } else shell.showError(failure);
    }
  }, [shell]);

  useEffect(() => { void refresh(); }, [refresh, generation]);
  useHostEvents([HostEventKinds.ProjectsChanged, HostEventKinds.LibraryChanged, HostEventKinds.SettingsChanged], () => { void refresh(); });

  const unavailable = loaded && library !== null && library.configured && !library.available;
  const empty = loaded && !unavailable && projects.length === 0;
  const hasProjects = loaded && !unavailable && projects.length > 0;

  useEffect(() => { shell.setProjectsStatus({ count: projects.length, unavailable }); }, [shell, projects.length, unavailable]);

  // Most recent activity first, as the «Actividad» column reads.
  const items = useMemo(() => projects
    .filter(p => search.trim().length === 0 || p.name.toLocaleLowerCase().includes(search.trim().toLocaleLowerCase()))
    .sort((a, b) => (b.openedUtc ?? b.createdUtc).localeCompare(a.openedUtc ?? a.createdUtc)), [projects, search]);
  const selected = items.find(p => p.id === selectedId) ?? items[0] ?? null;

  const createInline = async () => {
    // Enter and the button share this: one at a time (review of L2).
    if (creating.current) return;
    creating.current = true;
    try {
      const created = await api.createProject(newName, newTemplate);
      setNewName('');
      await refresh(created.id);
    } catch (failure) {
      if (failure instanceof ApiError && failure.code !== ErrorCodes.HostUnreachable) setInlineError(errorHelp(failure.code, failure.args));
      else shell.showError(failure);
    } finally {
      creating.current = false;
    }
  };

  const reveal = async (path: string | null | undefined) => {
    if (!path) return;
    try { await api.reveal(path); } catch (failure) { shell.showError(failure); }
  };

  const openLabel = t(shell.platform === 'linux' ? 'Common.OpenInFileManager' : 'Common.OpenInExplorer');
  const recovery = library?.recovery ?? null;
  const recoveryUndone = recovery?.kind === LibraryRecoveryDtoValues.Undone;
  const diskUsed = library && library.totalBytes && library.freeBytes !== null ? (100 * (library.totalBytes - library.freeBytes)) / library.totalBytes : 0;
  const downloadNote = models.downloading && (
    <div className="inline-info" data-testid="ModelsDownloadingNote">
      <Icon name="download" size={18} color="var(--accent)" />
      <div><div className="strong" style={{ fontSize: 13 }}>{models.projectsNoteTitle}</div><div className="secondary" style={{ fontSize: 13, marginTop: 2 }}>{t('Projects.Downloading.Text')}</div></div>
    </div>
  );

  const header = (
    <div className="spread" style={{ alignItems: 'flex-start' }}>
      <div>
        <div className="eyebrow">{t('Projects.Eyebrow')}</div>
        <h1 className="page-title">{t('Projects.Title')}</h1>
        <p className="subtitle">{t('Projects.Subtitle')}</p>
      </div>
      {/* Hidden while there are no projects: the empty state's own field creates the first one (owner, S0 review). */}
      {!empty && <div style={{ marginTop: 20 }}><Button kind="primary" icon="plus" onClick={() => setDialog({ kind: 'create' })} disabled={unavailable} testId="CreateProject">{t('Projects.Create')}</Button></div>}
    </div>
  );

  const tableHead = (
    <thead><tr>
      <th>{t('Projects.Column.Project')}</th><th style={{ width: 100 }}>{t('Projects.Column.Sources')}</th><th style={{ width: 90 }}>{t('Projects.Column.Voices')}</th>
      <th style={{ width: 80 }}>{t('Projects.Column.Clips')}</th><th style={{ width: 120 }}>{t('Projects.Column.Review')}</th><th style={{ width: 140 }}>{t('Projects.Column.State')}</th>
      <th style={{ width: 140 }}>{t('Projects.Column.Activity')}</th>
    </tr></thead>
  );

  return (
    <div className="page" data-testid="ProjectsPage"
      onKeyDown={e => {
        if (dialog || !selected || (e.target as HTMLElement).tagName === 'INPUT') return;
        if (e.key === 'F2' && !problem(selected)) { e.preventDefault(); setDialog({ kind: 'rename', project: selected }); }
        if (e.key === 'Delete') { e.preventDefault(); setDialog({ kind: 'delete', project: selected }); }
      }}>
      {header}
      {recovery && (
        <div style={{ marginTop: 20 }}>
          <Banner kind="info" testId="LibraryRecoveryBanner"
            title={t(recoveryUndone ? 'Projects.Recovery.Undone.Title' : 'Projects.Recovery.Finished.Title')}
            message={!recoveryUndone ? tf('Projects.Recovery.Finished.Text', { from: recovery.from, to: recovery.to })
              : recovery.projects === 0 ? tf('Projects.Recovery.Undone.None', { from: recovery.from, to: recovery.to })
              : plural('Projects.Recovery.Undone.Text', recovery.projects, { from: recovery.from, to: recovery.to })}>
            <Button kind="compact" onClick={async () => { try { setLibrary(await api.dismissLibraryRecovery()); } catch (failure) { shell.showError(failure); } }} testId="LibraryRecoveryDismiss">
              {t('Projects.Recovery.Dismiss')}
            </Button>
          </Banner>
        </div>
      )}
      {unavailable && (
        <>
          <div style={{ marginTop: 20 }}>
            <Banner title={errorTitle(ErrorCodes.LibraryRootUnavailable)} message={errorHelp(ErrorCodes.LibraryRootUnavailable, { path: library?.root ?? '' })} testId="LibraryUnavailableBanner">
              <Button kind="compact" icon="refresh" onClick={() => refresh()}>{t('Banner.Retry')}</Button>
              <Button kind="compact" icon="folder" onClick={() => setDialog({ kind: 'library' })} testId="ChooseOtherFolder">{t('Banner.ChooseFolder')}</Button>
            </Banner>
          </div>
          <div className="panel" style={{ marginTop: 18, padding: '24px 60px' }}>
            <div className="section-title">{t('Library.Safe.Title')}</div>
            <div className="secondary" style={{ maxWidth: 520, marginTop: 8 }}>{t('Library.Safe.Text')}</div>
          </div>
        </>
      )}
      {hasProjects && (
        <div className="spread" style={{ margin: '22px 0 14px' }}>
          <span className="eyebrow">{plural('Projects.Count', projects.length)}</span>
          <div className="search" style={{ width: 260 }}>
            <Icon name="search" />
            <input className="field" value={search} onChange={e => setSearch(e.target.value)} placeholder={t('Projects.Search')} aria-label={t('Projects.Search')} data-testid="SearchProjects" />
          </div>
        </div>
      )}
      {empty && (
        <div style={{ display: 'grid', gridTemplateColumns: '1fr 360px', gap: 18, marginTop: 26, flex: 1, minHeight: 0 }}>
          <div className="panel" style={{ padding: '6px 8px', display: 'flex', flexDirection: 'column' }}>
            <table className="list">{tableHead}</table>
            <div className="center-fill">
              <div style={{ width: 640 }} data-testid="ProjectsEmpty">
                <div className="section-title" style={{ fontSize: 24 }}>{t('Projects.EmptyTitle')}</div>
                <div className="secondary" style={{ margin: '10px 0 16px' }}>{t('Projects.EmptyText')}</div>
                <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr auto', gap: '0 10px', alignItems: 'end' }}>
                  <label className="label" htmlFor="new-project">{t('NameDialog.Name')}</label>
                  <label className="label" htmlFor="new-template">{t('Projects.TemplateLabel')}</label>
                  <span />
                  <input id="new-project" className={'field' + (inlineError ? ' invalid' : '')} value={newName} placeholder={t('Projects.NamePlaceholder')}
                    onChange={e => { setNewName(e.target.value); setInlineError(null); }} onKeyDown={e => { if (e.key === 'Enter') void createInline(); }} data-testid="NewProjectName" />
                  <select id="new-template" className="field" value={newTemplate ?? ''} onChange={e => setNewTemplate(e.target.value)} data-testid="NewProjectTemplate">
                    {templates.map(x => <option key={x.id} value={x.id}>{x.name}</option>)}
                  </select>
                  <Button kind="primary" icon="plus" onClick={createInline} testId="CreateFirstProject">{t('Projects.Create')}</Button>
                </div>
                <div style={{ marginTop: 8 }}><ErrorText message={inlineError} testId="NewProjectError" /></div>
                <div className="small muted" style={{ marginTop: 10 }}>{t('Projects.EmptyHint')}</div>
                {downloadNote && <div style={{ marginTop: 20 }}>{downloadNote}</div>}
              </div>
            </div>
          </div>
          <div className="panel" style={{ display: 'flex', flexDirection: 'column' }} data-testid="LibraryPanel">
            <div className="subhead" style={{ marginBottom: 14 }}>{t('Projects.Library.Title')}</div>
            <div className="panel raised row" style={{ alignItems: 'flex-start', gap: 8 }}>
              <Icon name="folder" color="var(--accent)" />
              <span style={{ wordBreak: 'break-all' }} data-testid="LibraryPath">{library?.root}</span>
            </div>
            <div className="kv" style={{ marginTop: 14 }}>
              <span className="k">{t('Projects.Library.Projects')}</span><span>{number(library?.projectCount ?? 0)}</span>
              <span className="k">{t('Projects.Library.Used')}</span><span>{bytes(library?.usedBytes ?? 0)}</span>
              <span className="k">{tf('Projects.Library.Drive', { drive: library?.driveName ?? '' })}</span><span>{tf('Common.Free', { size: bytes(library?.freeBytes) })}</span>
            </div>
            <div style={{ margin: '14px 0 6px' }}><Bar value={diskUsed} /></div>
            <div className="small muted">{tf('Projects.Library.DiskUsed', { percent: number(Math.round(diskUsed)) })}</div>
            <div className="divider" />
            <div className="row" style={{ flexWrap: 'wrap' }}>
              <Button icon="external" onClick={() => reveal(library?.root)} testId="OpenLibraryFolder">{openLabel}</Button>
              {/* D148 point 9: the library changes from Projects while the web client has no Ajustes (L3.1). */}
              <Button icon="folder" onClick={() => setDialog({ kind: 'library' })} testId="ChangeLibrary">{t('Settings.Library.Change')}</Button>
            </div>
          </div>
        </div>
      )}
      {hasProjects && (
        <div style={{ display: 'grid', gridTemplateColumns: '1fr 360px', gap: 18, flex: 1, minHeight: 0 }}>
          <div style={{ display: 'flex', flexDirection: 'column', minHeight: 0, gap: 14 }}>
            {downloadNote}
            <div className="panel" style={{ padding: '6px 8px', flex: 1, minHeight: 0, overflow: 'auto' }}>
              <table className="list" data-testid="ProjectList">
                {tableHead}
                <tbody>
                  {items.map(p => {
                    const [stateText, stateKind] = state(p);
                    return (
                      <tr key={p.id} className={selected?.id === p.id ? 'on' : ''} onClick={() => setSelectedId(p.id)} tabIndex={0} data-testid="ProjectRow" data-name={p.name}
                        onFocus={() => setSelectedId(p.id)}>
                        <td style={{ height: 62 }}>
                          <div className="row">
                            <Cover name={p.name} />
                            <div style={{ minWidth: 0 }}><div className="strong ellipsis">{p.name}</div><div className="small secondary ellipsis">{subtitle(p)}</div></div>
                          </div>
                        </td>
                        <td>{number(p.sourceCount)}</td>
                        <td>{number(p.voiceCount)}</td>
                        <td>{number(p.clipCount)}</td>
                        <td className="muted">{p.pendingCount > 0 ? number(p.pendingCount) : '—'}</td>
                        <td><Pill kind={stateKind}>{stateText}</Pill></td>
                        <td className="secondary nowrap">{relative(p.openedUtc ?? p.createdUtc)}</td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
              {items.length === 0 && <div className="secondary" style={{ textAlign: 'center', marginTop: 40 }} data-testid="NoMatches">{tf('Projects.NoMatches', { text: search })}</div>}
            </div>
          </div>
          {selected && (
            <div className="panel" style={{ display: 'flex', flexDirection: 'column', gap: 14 }} data-testid="ProjectDetail">
              <div className="row" style={{ gap: 14 }}>
                <Cover name={selected.name} size="md" />
                <div style={{ minWidth: 0, maxWidth: 220 }}><div className="subhead">{selected.name}</div><div className="small secondary">{subtitle(selected)}</div></div>
              </div>
              {problem(selected) && <div className="warn-text">{errorHelp(selected.problemCode!, { name: selected.folderName })}</div>}
              <div className="panel raised">
                <div className="label">{t('Detail.Folder')}</div>
                <div className="row" style={{ gap: 8 }}><Icon name="folder" color="var(--accent)" /><span className="ellipsis">{libraryFolder(selected.folderName)}</span></div>
              </div>
              <div className="kv">
                <span className="k">{t('Detail.Template')}</span><span data-testid="SelectedProjectTemplate">{selected.template && !selected.template.templateDeleted ? selected.template.name : t('Detail.NoTemplate')}</span>
                <span className="k">{t('Detail.Categories')}</span>
                <span>{selected.template && !selected.template.templateDeleted ? tf('Project.Categories.Enabled', { on: selected.template.enabledCount, total: selected.template.categoryCount }) : '—'}</span>
                <span className="k">{t('Detail.Created')}</span><span>{dateAndTime(selected.createdUtc)}</span>
                <span className="k">{t('Detail.Used')}</span><span>{bytes(selected.sizeBytes)}</span>
              </div>
              <div className="divider" style={{ margin: '2px 0' }} />
              {/* As the Desktop: a readable project is renamed here (opened with L3); one that cannot be read opens its folder. */}
              {!problem(selected)
                ? <div className="row"><Button icon="pencil" onClick={() => setDialog({ kind: 'rename', project: selected })} testId="RenameSelectedProject">{t('Detail.Rename')}</Button></div>
                : <div className="row"><Button icon="external" onClick={() => reveal(selected.folderPath)} testId="OpenProjectFolder">{openLabel}</Button></div>}
              <div style={{ marginTop: 'auto' }} className="row">
                <span className="grow" />
                <Button kind="compact danger" icon="trash" onClick={() => setDialog({ kind: 'delete', project: selected })} testId="DeleteSelectedProject">{t('Detail.Delete')}</Button>
              </div>
            </div>
          )}
        </div>
      )}
      {dialog?.kind === 'create' && <ProjectNameDialog project={null} onClose={() => setDialog(null)} onDone={created => { setDialog(null); void refresh(created.id); }} />}
      {dialog?.kind === 'rename' && <ProjectNameDialog project={dialog.project} onClose={() => setDialog(null)} onDone={renamed => { setDialog(null); void refresh(renamed.id); }} />}
      {dialog?.kind === 'delete' && <DeleteProjectDialog project={dialog.project} onClose={() => setDialog(null)} onDone={() => { setDialog(null); void refresh(); }} />}
      {dialog?.kind === 'library' && <ChangeLibraryDialog onClose={() => setDialog(null)} onDone={() => { setDialog(null); void refresh(); }} />}
    </div>
  );
}
