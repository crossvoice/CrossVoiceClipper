// Screens 13 A (create and rename) and 32 B (D69: one card per template): the Desktop's ProjectNameDialog. The cover and the
// folder preview follow the name as it is typed; the Engine decides the real folder name (Windows' rules on every OS).
import { useEffect, useState } from 'react';
import { api, ApiError } from '../api';
import { Button, Cover, Dialog, DialogHead, ErrorText, Pill } from '../components';
import { ErrorCodes, ProjectNaming, type ProjectDto, type TemplateSummaryDto } from '../generated/contracts';
import { errorHelp, errorTitle, libraryFolder, t } from '../i18n';
import { Icon } from '../icons';
import { templateCardMeta } from '../categories/display';

const NameCodes = new Set<string>([ErrorCodes.ProjectNameEmpty, ErrorCodes.ProjectNameTooLong, ErrorCodes.ProjectNameInvalid, ErrorCodes.ProjectNameTaken, ErrorCodes.ProjectFolderExists]);
const Reserved = new Set(['CON', 'PRN', 'AUX', 'NUL', ...[1, 2, 3, 4, 5, 6, 7, 8, 9].flatMap(n => ['COM' + n, 'LPT' + n])]);

/** The folder a project name gets, as the Engine's ProjectName.ToFolderName: Windows' forbidden characters and control characters
 * become «_», trailing dots and spaces go, and a device name gets «_» after its stem. Only a preview: the Engine decides. */
export function projectFolderName(name: string): string {
  const replaced = [...name.trim()].map(c => ('<>:"/\\|?*'.includes(c) || c.charCodeAt(0) < 32 || (c.charCodeAt(0) >= 127 && c.charCodeAt(0) <= 159)) ? '_' : c).join('');
  let folder = replaced.replace(/[. ]+$/, '').trim();
  if (folder.length === 0) return '_';
  const stem = folder.split('.')[0]!.replace(/ +$/, '');
  if (Reserved.has(stem.toUpperCase())) folder = stem + '_' + folder.slice(stem.length);
  return folder;
}

type Card = { template: TemplateSummaryDto; names: string[] };

export function ProjectNameDialog({ project, onDone, onClose }: { project: ProjectDto | null; onDone: (project: ProjectDto) => void; onClose: () => void }) {
  const rename = project !== null;
  const [name, setName] = useState(project?.name ?? '');
  const [cards, setCards] = useState<Card[] | null>(rename ? [] : null);
  const [chosen, setChosen] = useState<string | null>(null);
  const [suggested, setSuggested] = useState<string | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (rename) return;
    let cancelled = false;
    (async () => {
      try {
        const [first, templates] = await Promise.all([api.suggestedTemplate(), api.templates()]);
        const loaded: Card[] = [];
        for (const template of templates.filter(x => x.categoryCount > 0)) {
          const detail = await api.template(template.id);
          loaded.push({ template, names: detail.categories.map(c => c.name) });
        }
        if (cancelled) return;
        setSuggested(first);
        setCards(loaded);
        setChosen((loaded.find(c => c.template.id === first) ?? loaded[0])?.template.id ?? null);
      } catch (failure) {
        if (!cancelled) { setCards([]); if (failure instanceof ApiError) setError(failure); }
      }
    })();
    return () => { cancelled = true; };
  }, [rename]);

  const confirm = async () => {
    if (busy) return;
    setBusy(true);
    try {
      const result = project
        ? await api.renameProject(project.id, name)
        : await api.createProject(name, chosen ?? suggested ?? 'game-communication');
      onDone(result);
    } catch (failure) {
      if (failure instanceof ApiError) setError(failure);
      setBusy(false);
    }
  };

  const trimmed = name.trim();
  const nameProblem = error !== null && NameCodes.has(error.code);
  const message = error === null ? null : nameProblem ? errorHelp(error.code, error.args) : errorTitle(error.code, error.args) + '. ' + errorHelp(error.code, error.args);
  const preview = (list: string[]) => list.length <= 8 ? list : [...list.slice(0, 7), '+' + (list.length - 7)];
  return (
    <Dialog onClose={onClose} busy={busy} width={760} label={t(rename ? 'NameDialog.Rename.Title' : 'NameDialog.Create.Title')} testId="ProjectNameDialog">
      <DialogHead eyebrow={t(rename ? 'NameDialog.Rename.Eyebrow' : 'NameDialog.Create.Eyebrow')} title={t(rename ? 'NameDialog.Rename.Title' : 'NameDialog.Create.Title')} onClose={onClose} busy={busy} />
      <div style={{ display: 'grid', gridTemplateColumns: 'auto 1fr', gap: 18, marginTop: 22 }}>
        <div style={{ marginTop: 20 }}><Cover name={trimmed.length === 0 ? '?' : trimmed} size="md" project={project ?? undefined} /></div>
        <div>
          <label className="label" htmlFor="project-name">{t('NameDialog.Name')}</label>
          <input id="project-name" className={'field' + (nameProblem ? ' invalid' : '')} value={name} maxLength={ProjectNaming.MaxLength} autoFocus
            onChange={e => { setName(e.target.value); setError(null); }} onFocus={e => e.target.select()}
            onKeyDown={e => { if (e.key === 'Enter') void confirm(); }} data-testid="ProjectNameBox" />
          <div style={{ marginTop: 8 }}><ErrorText message={message} testId="ProjectNameError" /></div>
          <div className="small muted" style={{ marginTop: 8 }}>{t(rename ? 'NameDialog.RenameHint' : 'NameDialog.CoverHint')}</div>
        </div>
      </div>
      {!rename && cards !== null && cards.length > 0 && (
        <div style={{ marginTop: 18 }}>
          <div className="label">{t('NameDialog.Template')}</div>
          <div className="stack" style={{ gap: 8, maxHeight: 330, overflow: 'auto' }} data-testid="TemplateCards">
            {cards.map(card => (
              <button type="button" key={card.template.id} className={'radio' + (chosen === card.template.id ? ' on' : '')} onClick={() => setChosen(card.template.id)}
                aria-pressed={chosen === card.template.id} data-testid={'TemplateCard_' + card.template.id}>
                <span className="dot" />
                <span className="grow">
                  <span className="spread"><span className="strong" style={{ fontSize: 15 }}>{card.template.name}</span>
                    <Pill kind={card.template.builtIn ? '' : 'info'}>{t(card.template.builtIn ? 'Templates.Tag.BuiltIn' : 'Templates.Tag.Mine')}</Pill></span>
                  <span className="small secondary" style={{ display: 'block', margin: '2px 0 6px' }}>{templateCardMeta(card.template)}</span>
                  <span className="chips">{preview(card.names).map(n => <span key={n} className="mini-chip">{n}</span>)}</span>
                </span>
              </button>
            ))}
          </div>
        </div>
      )}
      <div className="panel raised" style={{ marginTop: 10 }}>
        <div className="label">{t(rename ? 'NameDialog.NewFolder' : 'NameDialog.SavedIn')}</div>
        <div className="row" style={{ gap: 8 }}>
          <Icon name="folder" color="var(--accent)" />
          <span className="ellipsis" data-testid="ProjectFolderPreview">{libraryFolder(trimmed.length === 0 ? '…' : projectFolderName(trimmed))}</span>
        </div>
      </div>
      <div className="spread" style={{ marginTop: 22 }}>
        <span className="small muted">{t('NameDialog.Keys')}</span>
        <div className="row">
          <Button onClick={onClose} disabled={busy}>{t('Common.Cancel')}</Button>
          <Button kind="primary" icon="check" onClick={confirm} disabled={busy || (!rename && cards === null)} testId="ProjectNameConfirm">
            {t(rename ? 'NameDialog.Rename.Action' : 'NameDialog.Create.Action')}
          </Button>
        </div>
      </div>
    </Dialog>
  );
}
