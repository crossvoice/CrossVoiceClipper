// L3.1: «Cambiar plantilla» (D82), the Desktop's ChangeTemplateDialog: the project chooses another template from the cards of the
// create dialog (32 B), without its own. The dialog says what the change does; once made, all the new template's categories are on.
import { useEffect, useState } from 'react';
import { api, ApiError } from '../api';
import { Button, Dialog, DialogHead, ErrorText, Pill } from '../components';
import type { ProjectCategoriesDto, ProjectTemplateDto, TemplateSummaryDto } from '../generated/contracts';
import { errorHelp, errorTitle, plural, t, tf } from '../i18n';
import { Icon } from '../icons';
import { asApiError } from '../categories/dialogs';
import { templateCardMeta } from '../categories/display';

type Card = { template: TemplateSummaryDto; names: string[] };

export function ChangeTemplateDialog({ projectId, projectName, current, onDone, onClose }: {
  projectId: string; projectName: string; current: ProjectTemplateDto; onDone: (result: ProjectCategoriesDto) => void; onClose: () => void;
}) {
  const [cards, setCards] = useState<Card[] | null>(null);
  const [chosen, setChosen] = useState<string | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    let cancelled = false;
    (async () => {
      try {
        const loaded: Card[] = [];
        for (const template of (await api.templates()).filter(x => x.categoryCount > 0 && x.id !== current.templateId)) {
          const detail = await api.template(template.id);
          loaded.push({ template, names: detail.categories.map(c => c.name) });
        }
        if (cancelled) return;
        setCards(loaded);
        setChosen(loaded[0]?.template.id ?? null);
      } catch (failure) {
        if (!cancelled) { setCards([]); setError(asApiError(failure)); }
      }
    })();
    return () => { cancelled = true; };
  }, [current.templateId]);

  const confirm = async () => {
    if (busy || chosen === null) return;
    setBusy(true);
    setError(null);
    try {
      onDone(await api.setProjectTemplate(projectId, chosen));
    } catch (failure) {
      setError(asApiError(failure));
      setBusy(false);
    }
  };

  const card = cards?.find(c => c.template.id === chosen) ?? null;
  const preview = (list: string[]) => list.length <= 8 ? list : [...list.slice(0, 7), '+' + (list.length - 7)];
  return (
    <Dialog onClose={onClose} busy={busy} width={680} label={t('ChangeTemplate.Title')} testId="ChangeTemplateDialog">
      <DialogHead eyebrow={t('ChangeTemplate.Eyebrow')} title={tf('ChangeTemplate.Heading', { name: projectName })} onClose={onClose} busy={busy} />
      <div className="secondary" style={{ fontSize: 13, marginTop: 8 }}>
        {tf('ChangeTemplate.Current', { template: current.name, categories: plural('Templates.CategoryCount', current.categoryCount) })}
      </div>
      {cards !== null && cards.length > 0 && (
        <div style={{ marginTop: 16 }}>
          <div className="label">{t('NameDialog.Template')}</div>
          <div className="stack" style={{ gap: 8, maxHeight: 330, overflow: 'auto' }} data-testid="TemplateCards">
            {cards.map(c => (
              <button type="button" key={c.template.id} className={'radio' + (chosen === c.template.id ? ' on' : '')} onClick={() => setChosen(c.template.id)}
                aria-pressed={chosen === c.template.id} data-testid={'TemplateCard_' + c.template.id}>
                <span className="dot" />
                <span className="grow">
                  <span className="spread"><span className="strong" style={{ fontSize: 15 }}>{c.template.name}</span>
                    <Pill kind={c.template.builtIn ? '' : 'info'}>{t(c.template.builtIn ? 'Templates.Tag.BuiltIn' : 'Templates.Tag.Mine')}</Pill></span>
                  <span className="small secondary" style={{ display: 'block', margin: '2px 0 6px' }}>{templateCardMeta(c.template)}</span>
                  <span className="chips">{preview(c.names).map(n => <span key={n} className="mini-chip">{n}</span>)}</span>
                </span>
              </button>
            ))}
          </div>
        </div>
      )}
      {cards !== null && cards.length === 0 && error === null && <div className="small secondary" style={{ marginTop: 16 }} data-testid="ChangeTemplateNone">{t('ChangeTemplate.None')}</div>}
      {card && (
        <div className="panel raised row" style={{ marginTop: 10, alignItems: 'flex-start' }}>
          <Icon name="info" color="var(--accent)" />
          <span data-testid="ChangeTemplateEffect">{tf('ChangeTemplate.Effect', {
            project: projectName, template: card.template.name, categories: plural('Templates.CategoryCount', card.template.categoryCount), current: current.name,
          })}</span>
        </div>
      )}
      <div style={{ marginTop: 10 }}><ErrorText message={error ? errorTitle(error.code, error.args) + '. ' + errorHelp(error.code, error.args) : null} testId="ChangeTemplateError" /></div>
      <div className="dialog-actions">
        <Button onClick={onClose} disabled={busy}>{t('Common.Cancel')}</Button>
        <Button kind="primary" onClick={confirm} disabled={busy || chosen === null} testId="ChangeTemplateConfirm">{t('ChangeTemplate.Action')}</Button>
      </div>
    </Dialog>
  );
}
