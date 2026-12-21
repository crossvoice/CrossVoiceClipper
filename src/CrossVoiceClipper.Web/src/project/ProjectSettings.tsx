// L3.1: the «Ajustes del proyecto» tab (screen 33 B, D69), as the Desktop's ProjectSettingsView and ProjectSettingsViewModel: the
// template, which the project follows as it is now and can change (D82, D83), the category switches with «Activar todas» (D36)
// and the noise reduction override (D14). A project without a template, or whose template was deleted, chooses one in a banner. N2 (161 B,
// D212) adds «Composición» after «Audio»: the project follows Ajustes' automatic composition or fixes it on or off, as noise reduction.
import { useCallback, useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { Button } from '../components';
import { ErrorCodes, HostEventKinds, type ProjectCategoriesDto, type TemplateSummaryDto } from '../generated/contracts';
import { errorHelp, errorTitle, t, tf, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { useConnection, useHostEvents } from '../live';
import { categoryTooltip, kindSuffix } from '../categories/display';
import { ChangeTemplateDialog } from './ChangeTemplateDialog';

export function ProjectSettings({ projectId, projectName, onProjectChanged, onGone }: {
  projectId: string; projectName: string; onProjectChanged: () => void; onGone: () => void;
}) {
  useLanguage();
  const shell = useShell();
  const { generation } = useConnection();
  const [data, setData] = useState<ProjectCategoriesDto | null>(null);
  const [choices, setChoices] = useState<TemplateSummaryDto[]>([]);
  const [chosen, setChosen] = useState<string | null>(null);
  const [switchError, setSwitchError] = useState<string | null>(null);
  const [changing, setChanging] = useState(false);
  const [busy, setBusy] = useState(false);
  // Only the latest answer is shown: switches, «Activar todas» and the audio can be clicked quickly one after another, and their
  // answers can arrive out of order (review of L3.1).
  const sequence = useRef(0);
  const latest = (next: ProjectCategoriesDto, ticket: number) => { if (ticket === sequence.current) setData(next); };

  const noTemplate = data !== null && (data.template === null || data.template.templateDeleted);
  const hasTemplate = data !== null && data.template !== null && !data.template.templateDeleted;

  const refresh = useCallback(async () => {
    try {
      const ticket = sequence.current;
      const next = await api.projectCategories(projectId);
      if (ticket !== sequence.current) return;
      setData(next);
      if (next.template === null || next.template.templateDeleted) {
        const [templates, suggested] = await Promise.all([api.templates(), api.suggestedTemplate()]);
        const usable = templates.filter(x => x.categoryCount > 0);
        setChoices(usable);
        setChosen(current => (usable.find(x => x.id === current) ?? usable.find(x => x.id === suggested) ?? usable[0])?.id ?? null);
      }
    } catch (failure) {
      if (failure instanceof ApiError && (failure.code === ErrorCodes.ProjectNotFound || failure.code === ErrorCodes.LibraryRootUnavailable)) onGone();
      else shell.showError(failure);
    }
  }, [projectId, shell, onGone]);

  useEffect(() => { void refresh(); }, [refresh, generation]);
  useHostEvents([HostEventKinds.TemplatesChanged, HostEventKinds.ProjectsChanged, HostEventKinds.SettingsChanged], () => { void refresh(); });

  const run = async (action: () => Promise<ProjectCategoriesDto>) => {
    const ticket = ++sequence.current;
    setBusy(true);
    try { latest(await action(), ticket); } catch (failure) { shell.showError(failure); void refresh(); } finally { setBusy(false); }
  };

  const toggle = async (categoryId: string, enabled: boolean) => {
    setSwitchError(null);
    // The switch moves at once and goes back if the Host refuses (the Desktop's Revert).
    const ticket = ++sequence.current;
    setData(current => current && { ...current, categories: current.categories.map(c => c.category.id === categoryId ? { ...c, enabled } : c) });
    try {
      latest(await api.setCategoryEnabled(projectId, categoryId, enabled), ticket);
    } catch (failure) {
      // What is stored is read again rather than guessed (a newer answer may already be shown).
      void refresh();
      if (failure instanceof ApiError && failure.code === ErrorCodes.ProjectLastCategory) setSwitchError(errorTitle(failure.code, failure.args) + '. ' + errorHelp(failure.code, failure.args));
      else shell.showError(failure);
    }
  };

  const choose = async () => {
    if (chosen === null) return;
    await run(() => api.setProjectTemplate(projectId, chosen));
    onProjectChanged();
  };

  if (data === null) return null;
  const template = data.template;
  const audioValue = data.noiseReductionOverride === null ? 'global' : data.noiseReductionOverride ? 'on' : 'off';
  const compositionValue = data.compositionOverride === null ? 'global' : data.compositionOverride ? 'on' : 'off';
  const levelValue = data.levelVolumeOverride === null ? 'global' : data.levelVolumeOverride ? 'on' : 'off';
  return (
    <div className="stack" style={{ gap: 0, maxWidth: 1180 }} data-testid="ProjectSettings">
      {noTemplate && (
        <div className="banner warn" style={{ marginBottom: 14 }} data-testid="ProjectNoTemplate">
          <Icon name="layers" size={20} color="var(--warning)" />
          <div className="grow">
            <div className="t" data-testid="ProjectNoTemplateTitle">{template?.templateDeleted ? tf('Project.TemplateDeleted.Title', { name: template.name }) : t('Project.NoTemplate.Title')}</div>
            <div className="s">{template?.templateDeleted ? t('Project.TemplateDeleted.Text') : t('Project.NoTemplate.Text')}</div>
            <div className="actions">
              <select className="field" style={{ width: 260 }} value={chosen ?? ''} onChange={e => setChosen(e.target.value)} aria-label={t('Detail.Template')} data-testid="ProjectTemplateChoice">
                {choices.map(x => <option key={x.id} value={x.id}>{x.name}</option>)}
              </select>
              <Button kind="primary" onClick={choose} disabled={chosen === null || busy} testId="ProjectUseTemplate">{t('Project.NoTemplate.Use')}</Button>
            </div>
          </div>
        </div>
      )}
      {hasTemplate && template && (
        <>
          <div className="group-title">{t('Project.Settings.Template')}</div>
          <div className="panel" style={{ padding: '12px 16px' }}>
            <div className="spread">
              <div className="row" style={{ gap: 14 }}>
                <Icon name="layers" size={20} color="var(--accent)" />
                <div><div className="strong" data-testid="ProjectTemplateTitle">{template.name}</div><div className="small secondary" style={{ marginTop: 2 }}>{t('Project.Template.Note')}</div></div>
              </div>
              <Button kind="compact" icon="layers" onClick={() => setChanging(true)} testId="ProjectChangeTemplate">{t('Project.Template.Change')}</Button>
            </div>
          </div>
          <div className="group-title" style={{ marginTop: 14 }}>{t('Project.Settings.Categories')}</div>
          <div className="panel" style={{ padding: '12px 16px' }}>
            <div className="spread" style={{ marginBottom: 4 }}>
              <span className="small secondary"><b className="strong" style={{ color: 'var(--text)' }} data-testid="ProjectEnabledText">
                {tf('Project.Categories.Enabled', { on: template.enabledCount, total: template.categoryCount })}</b>{t('Project.Categories.Hint')}</span>
              <Button kind="compact" onClick={() => { setSwitchError(null); void run(() => api.enableAllCategories(projectId)); }}
                disabled={busy || template.enabledCount >= template.categoryCount} testId="EnableAllCategories">{t('Project.Categories.EnableAll')}</Button>
            </div>
            {switchError && (
              <div className="banner warn" style={{ padding: '8px 10px', margin: '6px 0 4px' }}>
                <Icon name="alert" size={16} color="var(--warning)" /><div className="small" role="alert" data-testid="ProjectSwitchError">{switchError}</div>
              </div>
            )}
            <div className="chips" style={{ gap: 7, marginTop: 6 }}>
              {data.categories.map(c => (
                <label key={c.category.id} className={'switch-chip' + (c.enabled ? '' : ' off')} title={categoryTooltip(c.category)} data-testid={'Switch_' + c.category.id}>
                  <input type="checkbox" checked={c.enabled} onChange={e => void toggle(c.category.id, e.target.checked)} aria-label={c.category.name} />
                  <span className="track" aria-hidden="true" />
                  <span>{c.category.name}{kindSuffix(c.category) && <span className="k">{kindSuffix(c.category)}</span>}</span>
                </label>
              ))}
            </div>
          </div>
        </>
      )}
      <div className="group-title" style={{ marginTop: 14 }}>{t('Project.Settings.Audio')}</div>
      <div className="panel" style={{ padding: '12px 16px' }}>
        <div className="spread">
          <div className="row" style={{ gap: 14 }}>
            <Icon name="volume" size={20} color="var(--accent)" />
            <div><div className="strong">{t('Settings.Noise.Title')}</div><div className="small secondary" style={{ marginTop: 2 }}>{t('Project.Audio.Text')}</div></div>
          </div>
          <select className="field" style={{ width: 320 }} value={audioValue} disabled={busy} aria-label={t('Settings.Noise.Title')} data-testid="ProjectNoiseReduction"
            onChange={e => void run(() => api.setProjectAudio(projectId, e.target.value === 'global' ? null : e.target.value === 'on'))}>
            <option value="global">{tf('Project.Audio.Global', { state: t(data.noiseReductionDefault ? 'Project.Audio.On' : 'Project.Audio.Off') })}</option>
            <option value="on">{t('Project.Audio.ForceOn')}</option>
            <option value="off">{t('Project.Audio.ForceOff')}</option>
          </select>
        </div>
      </div>
      {/* D251 (180 A2): «Igualar el volumen de los clips» follows Ajustes or is fixed for this project, like noise reduction. */}
      <div className="panel" style={{ padding: '12px 16px', marginTop: 8 }}>
        <div className="spread">
          <div className="row" style={{ gap: 14 }}>
            <Icon name="level" size={20} color="var(--accent)" />
            <div><div className="strong">{t('Project.Level.Title')}</div><div className="small secondary" style={{ marginTop: 2 }}>{t('Project.Level.Text')}</div></div>
          </div>
          <select className="field" style={{ width: 320 }} value={levelValue} disabled={busy} aria-label={t('Project.Level.Title')} data-testid="ProjectLevelVolume"
            onChange={e => void run(() => api.setProjectLevel(projectId, e.target.value === 'global' ? null : e.target.value === 'on'))}>
            <option value="global">{tf('Project.Level.Global', { state: t(data.levelVolumeDefault ? 'Project.Level.On' : 'Project.Level.Off') })}</option>
            <option value="on">{t('Project.Level.ForceOn')}</option>
            <option value="off">{t('Project.Level.ForceOff')}</option>
          </select>
        </div>
      </div>
      <div className="group-title" style={{ marginTop: 14 }}>{t('Project.Composition.Group')}</div>
      <div className="panel" style={{ padding: '12px 16px' }}>
        <div className="spread">
          <div className="row" style={{ gap: 14 }}>
            <Icon name="grid" size={20} color="var(--accent)" />
            <div><div className="strong">{t('Project.Composition.Title')}</div><div className="small secondary" style={{ marginTop: 2 }}>{t('Project.Composition.Text')}</div></div>
          </div>
          <select className="field" style={{ width: 320 }} value={compositionValue} disabled={busy} aria-label={t('Project.Composition.Title')} data-testid="ProjectComposition"
            onChange={e => void run(() => api.setProjectComposition(projectId, e.target.value === 'global' ? null : e.target.value === 'on'))}>
            <option value="global">{tf('Project.Composition.Global', { state: t(data.compositionDefault ? 'Project.Composition.On' : 'Project.Composition.Off') })}</option>
            <option value="on">{t('Project.Composition.ForceOn')}</option>
            <option value="off">{t('Project.Composition.ForceOff')}</option>
          </select>
        </div>
      </div>
      {changing && template && (
        <ChangeTemplateDialog projectId={projectId} projectName={projectName} current={template} onClose={() => setChanging(false)}
          onDone={result => { setChanging(false); setData(result); onProjectChanged(); }} />
      )}
    </div>
  );
}
