// M5 (185 A and 186 A, D253): «Duplicar…», as the Desktop's DuplicateProjectDialog: the copy's name and one mark per part, then its
// progress with «Cancelar» and what it has once it is ready. The voices need the sources and the clips need the other three parts; a
// part taken off with one it needs comes back with it. The Host makes the copy: if this tab leaves or the connection drops, it goes on
// and shows in Proyectos when it ends.
import { useEffect, useRef, useState, type ReactNode } from 'react';
import { api, ApiError } from '../api';
import { Bar, Button, Cover, Dialog, DialogHead, ErrorText } from '../components';
import { bytes, percent } from '../display';
import { ErrorCodes, HostEventKinds, ProjectNaming, type ProjectDto, type ProjectDuplicateInfoDto, type ProjectTemplateDto, type TemplateSummaryDto } from '../generated/contracts';
import { errorHelp, errorTitle, libraryFolder, number, plural, t, tf } from '../i18n';
import { Icon } from '../icons';
import { useHostEvents } from '../live';
import { total } from '../sources/text';
import { projectFolderName } from './ProjectNameDialog';

const NameCodes = new Set<string>([ErrorCodes.ProjectNameEmpty, ErrorCodes.ProjectNameTooLong, ErrorCodes.ProjectNameInvalid, ErrorCodes.ProjectNameTaken, ErrorCodes.ProjectFolderExists]);

/** «Futurama (copia)», or «Futurama (copia 2)» when that name is taken, within a name's length. */
export function copyName(name: string, taken: string[]): string {
  const used = new Set(taken.map(x => x.toLocaleLowerCase()));
  for (let n = 1; ; n++) {
    const named = (original: string) => n === 1 ? tf('Duplicate.CopyName', { name: original }) : tf('Duplicate.CopyNameNumbered', { name: original, n });
    let copy = named(name);
    if (copy.length > ProjectNaming.MaxLength) copy = named(name.slice(0, Math.max(1, name.length - (copy.length - ProjectNaming.MaxLength))).trimEnd());
    if (!used.has(copy.toLocaleLowerCase())) return copy;
  }
}

function templateLine(key: string, template: ProjectTemplateDto | null): string | null {
  return template && !template.templateDeleted ? tf(key, { template: template.name, on: template.enabledCount, total: template.categoryCount }) : null;
}

function Part({ title, meta, text, checked, disabled, onChange, testId, children }: {
  title: string; meta: string; text: string; checked: boolean; disabled?: boolean; onChange: (on: boolean) => void; testId: string; children?: ReactNode;
}) {
  return (
    <div className={'part' + (checked ? ' on' : '') + (disabled ? ' off' : '')}>
      <label>
        <input type="checkbox" checked={checked} disabled={disabled} onChange={e => onChange(e.target.checked)} data-testid={testId} />
        <span className="grow">
          <span className="part-title">{title}</span> <span className="small secondary" data-testid={testId + 'Meta'}>{meta}</span>
          <span className="small secondary part-text">{text}</span>
        </span>
      </label>
      {children}
    </div>
  );
}

type Progress = { stage: string; done: number; total: number; doneBytes: number; totalBytes: number };

export function DuplicateProjectDialog({ project, open, onDone, onOpen, onClose }: {
  project: ProjectDto;
  /** The project is the one this tab works on, so opening its copy stops its work. */
  open: boolean;
  onDone: (copy: ProjectDto) => void;
  onOpen: (copy: ProjectDto) => void;
  onClose: () => void;
}) {
  const [name, setName] = useState(() => copyName(project.name, []));
  const typed = useRef(false);
  const [info, setInfo] = useState<ProjectDuplicateInfoDto | null>(null);
  const [templates, setTemplates] = useState<TemplateSummaryDto[]>([]);
  const [template, setTemplate] = useState<string | null>(null);
  const [sources, setSources] = useState(true);
  const [settings, setSettings] = useState(true);
  const [wantsVoices, setWantsVoices] = useState(true);
  const [wantsClips, setWantsClips] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [running, setRunning] = useState(false);
  const [cancelling, setCancelling] = useState(false);
  const [progress, setProgress] = useState<Progress | null>(null);
  const [copy, setCopy] = useState<ProjectDto | null>(null);
  const box = useRef<HTMLInputElement>(null);
  const doneActions = useRef<HTMLDivElement>(null);
  const voices = sources && wantsVoices;
  const clips = sources && settings && voices && wantsClips;

  useEffect(() => {
    let cancelled = false;
    (async () => {
      try {
        const [held, all, list, suggested] = await Promise.all([api.duplicateInfo(project.id), api.projects(), api.templates(), api.suggestedTemplate()]);
        if (cancelled) return;
        const usable = list.filter(x => x.categoryCount > 0);
        setInfo(held);
        setTemplates(usable);
        setTemplate((usable.find(x => x.id === project.template?.templateId) ?? usable.find(x => x.id === suggested) ?? usable[0])?.id ?? null);
        // Not over what was typed meanwhile.
        if (!typed.current) setName(copyName(project.name, all.map(p => p.name)));
      } catch (failure) {
        if (!cancelled && failure instanceof ApiError) setError(failure);
      }
    })();
    return () => { cancelled = true; };
  }, [project.id]);
  // The proposed name is selected, ready to be typed over.
  useEffect(() => { if (!typed.current) box.current?.select(); }, [name]);
  // Enter opens the copy once it is ready, as in the Desktop.
  useEffect(() => { if (copy !== null) doneActions.current?.querySelector<HTMLElement>('.primary')?.focus(); }, [copy]);

  useHostEvents([HostEventKinds.ProjectDuplicateProgress], event => {
    if (!running || event.data.project !== project.id) return;
    const value = (key: string) => Number(event.data[key] ?? 0);
    setProgress({ stage: event.data.stage ?? 'data', done: value('done'), total: value('total'), doneBytes: value('doneBytes'), totalBytes: value('totalBytes') });
  });

  const size = info === null ? 0 : (sources ? info.dataBytes + (info.audioShared ? 0 : info.audioBytes) : 0) + (clips ? info.clipBytes : 0);
  const noRoom = info !== null && info.freeBytes !== null && info.freeBytes < size;
  const ready = info !== null && !running && (sources || settings) && !noRoom;

  const confirm = async () => {
    if (!ready) return;
    setRunning(true);
    setCancelling(false);
    setProgress(null);
    setError(null);
    try {
      const made = await api.duplicateProject(project.id, { name, sources, settings, voices, clips, templateId: settings ? null : template });
      setCopy(made);
      onDone(made);
    } catch (failure) {
      // The Host went away or the copy was cancelled: nothing more to show here (the connection has its own notice).
      if (!(failure instanceof ApiError) || failure.code === ErrorCodes.ProjectCopyCancelled || failure.code === ErrorCodes.HostUnreachable) { onClose(); return; }
      setError(failure);
      api.duplicateInfo(project.id).then(setInfo, () => {});
    } finally {
      setRunning(false);
    }
  };

  const cancel = async () => {
    setCancelling(true);
    try { await api.cancelDuplicate(project.id); } catch { setCancelling(false); }
  };

  const trimmed = name.trim();
  const cover = <Cover name={trimmed.length === 0 ? '?' : trimmed} size="md" project={settings ? project : undefined} />;

  if (copy !== null) {
    const lines = [
      sources && info !== null && info.files > 0 ? plural('Duplicate.Done.Files', info.files) : null,
      templateLine('Duplicate.Done.Settings', copy.template),
      copy.voiceCount > 0 ? plural('Duplicate.Done.Voices', copy.voiceCount) : null,
      copy.clipCount > 0 ? plural('Duplicate.Done.Clips', copy.clipCount) : null,
    ].filter(line => line !== null);
    const notes = [
      copy.sourceCount === 0 ? t('Duplicate.Done.NoSources') : copy.clipCount === 0 ? t('Duplicate.Done.NoClips') : null,
      open ? tf('Duplicate.Done.Switch', { name: project.name }) : null,
    ].filter(note => note !== null);
    return (
      <Dialog key="done" onClose={onClose} width={600} label={t('Duplicate.Eyebrow')} testId="DuplicateProjectDialog">
        <DialogHead eyebrow={t('Duplicate.Eyebrow')} title={tf('Duplicate.Done.Title', { name: copy.name })} onClose={onClose} />
        <div className="stack" style={{ gap: 9, marginTop: 18 }} data-testid="DuplicateDone">
          {lines.map(line => <div key={line} className="row" style={{ gap: 10, fontSize: 13 }}><Icon name="check" size={15} color="var(--active)" /><span>{line}</span></div>)}
        </div>
        {notes.length > 0 && <div className="small secondary" style={{ marginTop: 14 }} data-testid="DuplicateDoneNote">{notes.join(' ')}</div>}
        <div className="dialog-actions" ref={doneActions}>
          <Button onClick={onClose} testId="DuplicateClose">{t('Common.Close')}</Button>
          <Button kind="primary" icon="arrow" onClick={() => onOpen(copy)} testId="DuplicateOpen">{t('Duplicate.Done.Open')}</Button>
        </div>
      </Dialog>
    );
  }

  if (running) {
    // The last steps have no measure of their own: the bar waits just before its end.
    const value = progress && progress.totalBytes > 0 ? Math.min(99, 100 * progress.doneBytes / progress.totalBytes) : 0;
    const taken = [[sources, 'Duplicate.Sources.Title'], [settings, 'Duplicate.Settings.Title'], [voices, 'Duplicate.VoicesPart.Title'], [clips, 'Duplicate.ClipsPart.Title']] as const;
    return (
      <Dialog key="running" onClose={onClose} busy width={600} label={t('Duplicate.Eyebrow')} testId="DuplicateProjectDialog">
        <DialogHead eyebrow={t('Duplicate.Eyebrow')} title={tf('Duplicate.Running.Title', { name: project.name })} onClose={onClose} busy />
        <div className="row" style={{ gap: 14, marginTop: 18 }}>
          <div style={{ opacity: .6 }}>{cover}</div>
          <div style={{ minWidth: 0 }}>
            <div className="strong ellipsis" style={{ fontSize: 15 }}>{trimmed}</div>
            <div className="small secondary" style={{ marginTop: 2 }}>{taken.filter(([on]) => on).map(([, key]) => t(key)).join(' · ')}</div>
          </div>
        </div>
        <div className="spread" style={{ margin: '18px 0 8px', fontSize: 13 }}>
          <span data-testid="DuplicateStage">{t(cancelling ? 'Duplicate.Running.Cancelling' : 'Duplicate.Running.' + (progress?.stage ?? 'data'))}</span>
          <span className="secondary">{progress && tf('Voices.Meter.Percent', { percent: percent(value) })}</span>
        </div>
        <Bar value={value} />
        <div className="small secondary" style={{ marginTop: 8, minHeight: 17 }} data-testid="DuplicateFiles">
          {progress && progress.total > 0 && tf('Duplicate.Running.Files', {
            done: number(progress.done), total: number(progress.total), doneSize: bytes(progress.doneBytes), totalSize: bytes(progress.totalBytes),
          })}
        </div>
        <div className="small secondary" style={{ marginTop: 12 }} data-testid="DuplicateNote">
          {sources && info !== null && !info.audioShared && info.audioBytes > 0 && tf('Duplicate.Running.NotShared', { drive: info.driveName ?? '' }) + ' '}
          {tf('Duplicate.Running.Note', { name: project.name })}
        </div>
        <div className="dialog-actions"><Button onClick={() => void cancel()} disabled={cancelling} testId="DuplicateCancel">{t('Common.Cancel')}</Button></div>
      </Dialog>
    );
  }

  const nameProblem = error !== null && NameCodes.has(error.code);
  const message = error === null ? null : nameProblem ? errorHelp(error.code, error.args) : errorTitle(error.code, error.args) + '. ' + errorHelp(error.code, error.args);
  const clipsAllowed = sources && settings && voices;
  return (
    <Dialog key="choose" onClose={onClose} width={700} label={t('Duplicate.Eyebrow')} testId="DuplicateProjectDialog">
      <DialogHead eyebrow={t('Duplicate.Eyebrow')} title={tf('Duplicate.Title', { name: project.name })} onClose={onClose} />
      <div className="dialog-pair" style={{ display: 'grid', gridTemplateColumns: 'auto 1fr', gap: 16, marginTop: 18 }}>
        <div style={{ marginTop: 20 }}>{cover}</div>
        <div>
          <label className="label" htmlFor="duplicate-name">{t('NameDialog.Name')}</label>
          <input id="duplicate-name" ref={box} className={'field' + (nameProblem ? ' invalid' : '')} value={name} maxLength={ProjectNaming.MaxLength}
            onChange={e => { typed.current = true; setName(e.target.value); setError(null); }} onKeyDown={e => { if (e.key === 'Enter') void confirm(); }} data-testid="DuplicateName" />
          <div style={{ marginTop: message ? 8 : 0 }}><ErrorText message={message} testId="DuplicateError" /></div>
          <div className="small muted" style={{ marginTop: 8 }}>{tf('Duplicate.NameHint', { name: project.name })}</div>
        </div>
      </div>
      <div className="label" style={{ margin: '14px 0 6px' }}>{t('Duplicate.What')}</div>
      <div className="stack" style={{ gap: 8 }}>
        <Part title={t('Duplicate.Sources.Title')} checked={sources} onChange={setSources} testId="DuplicateSources"
          meta={info === null ? '' : info.sources === 0 ? t('Duplicate.Sources.None')
            : [info.folders === info.sources ? plural('Duplicate.Folders', info.folders) : plural('Project.Sources.Count', info.sources),
              plural('Voices.Count.Files', info.files), total(info.durationMs)].join(' · ')}
          text={t(sources ? 'Duplicate.Sources.On' : 'Duplicate.Sources.Off')} />
        <Part title={t('Duplicate.Settings.Title')} checked={settings} onChange={setSettings} testId="DuplicateSettings"
          meta={info === null ? '' : templateLine('Duplicate.Settings.Meta', info.template) ?? t('Duplicate.Settings.NoTemplate')}
          text={t(settings ? 'Duplicate.Settings.On' : 'Duplicate.Settings.Off')}>
          {!settings && (
            <div className="part-more">
              <label className="small secondary" htmlFor="duplicate-template">{t('Duplicate.Settings.Template')}</label>
              <select id="duplicate-template" className="field compact" value={template ?? ''} onChange={e => setTemplate(e.target.value)} data-testid="DuplicateTemplate">
                {templates.map(x => <option key={x.id} value={x.id}>{x.name}</option>)}
              </select>
            </div>
          )}
        </Part>
        <Part title={t('Duplicate.VoicesPart.Title')} checked={voices} disabled={!sources} onChange={setWantsVoices} testId="DuplicateVoices"
          meta={info === null ? '' : info.voices === 0 ? t('Duplicate.VoicesPart.None')
            : plural('Duplicate.Voices', info.voices) + ' · ' + plural('Voices.References.Line', info.references)}
          text={t(!sources ? 'Duplicate.VoicesPart.Needs' : voices ? 'Duplicate.VoicesPart.On' : 'Duplicate.VoicesPart.Off')} />
        <Part title={t('Duplicate.ClipsPart.Title')} checked={clips} disabled={!clipsAllowed} onChange={setWantsClips} testId="DuplicateClips"
          meta={info === null ? '' : info.clips === 0 ? t('Duplicate.ClipsPart.None') : plural('Duplicate.Clips', info.clips) + ' · ' + bytes(info.clipBytes)}
          text={t(!clipsAllowed ? 'Duplicate.ClipsPart.Needs' : clips ? 'Duplicate.ClipsPart.On' : 'Duplicate.ClipsPart.Off')} />
      </div>
      <div className="panel raised dialog-pair" style={{ marginTop: 12, display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 18 }}>
        <div style={{ minWidth: 0 }}>
          <div className="label">{t('NameDialog.SavedIn')}</div>
          <div className="row" style={{ gap: 8 }}>
            <Icon name="folder" color="var(--accent)" /><span className="ellipsis" data-testid="DuplicateFolder">{libraryFolder(trimmed.length === 0 ? '…' : projectFolderName(trimmed))}</span>
          </div>
        </div>
        <div>
          <div className="label">{t('Duplicate.Takes')}</div>
          {info !== null && (
            <div data-testid="DuplicateSize">
              {size < 1024 * 1024 ? t('Duplicate.Takes.Little') : tf('Duplicate.Takes.Size', { size: bytes(size) })}
              {sources && info.audioBytes > 0 && <span className="small muted" style={{ marginInlineStart: 8 }}>{tf(info.audioShared ? 'Duplicate.Takes.Shared' : 'Duplicate.Takes.Copied', { size: bytes(info.audioBytes) })}</span>}
            </div>
          )}
          {noRoom && <ErrorText message={tf('Duplicate.NoRoom', { drive: info.driveName ?? '', free: bytes(info.freeBytes) })} testId="DuplicateNoRoom" />}
        </div>
      </div>
      <div className="spread" style={{ marginTop: 18 }}>
        <span className="small muted">{t('NameDialog.Keys')}</span>
        <div className="row">
          <Button onClick={onClose}>{t('Common.Cancel')}</Button>
          <Button kind="primary" icon="copy" onClick={() => void confirm()} disabled={!ready} testId="DuplicateConfirm">{t('Duplicate.Action')}</Button>
        </div>
      </div>
    </Dialog>
  );
}
