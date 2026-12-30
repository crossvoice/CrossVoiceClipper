// L3.1: the Desktop's TemplateNameDialog (a new template, empty or a copy; duplicating one; renaming one) and AddCategoryDialog
// (a category added by its name, D74: no groups).
import { useEffect, useState } from 'react';
import { api, ApiError } from '../api';
import { Banner, Button, Dialog, DialogHead, ErrorText } from '../components';
import { ErrorCodes, type CategoryAddedDto, type TemplateDetailDto, type TemplateSummaryDto } from '../generated/contracts';
import { errorHelp, errorTitle, plural, t, tf } from '../i18n';

/** A failure that is not the Host's (a network error) still shows, as «unexpected» (review of L3.1). */
export function asApiError(failure: unknown): ApiError {
  return failure instanceof ApiError ? failure : new ApiError(ErrorCodes.Unexpected, {}, String(failure), 0);
}

const TemplateNameCodes = new Set<string>([ErrorCodes.TemplateNameEmpty, ErrorCodes.TemplateNameTooLong, ErrorCodes.TemplateNameTaken]);
const CategoryNameCodes = new Set<string>([ErrorCodes.CategoryNameEmpty, ErrorCodes.CategoryNameTooLong, ErrorCodes.CategoryNameInvalid, ErrorCodes.CategoryNameTaken]);

export function TemplateNameDialog({ copyFrom, rename, onDone, onClose }: {
  copyFrom: TemplateSummaryDto | null; rename: TemplateSummaryDto | null; onDone: (detail: TemplateDetailDto) => void; onClose: () => void;
}) {
  const key = rename ? 'Rename' : copyFrom ? 'Duplicate' : 'New';
  const [name, setName] = useState(rename?.name ?? (copyFrom ? tf('Templates.NameDialog.CopyName', { name: copyFrom.name }) : ''));
  const [sources, setSources] = useState<TemplateSummaryDto[]>([]);
  // The one to duplicate is known before the list arrives.
  const [source, setSource] = useState<string | null>(copyFrom?.id ?? null);
  const [copy, setCopy] = useState(true);
  const [error, setError] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (rename) return;
    let cancelled = false;
    api.templates().then(list => {
      if (cancelled) return;
      const usable = list.filter(x => x.categoryCount > 0);
      setSources(usable);
      setSource((usable.find(x => x.id === copyFrom?.id) ?? usable.find(x => x.id === 'squire-boy') ?? usable[0])?.id ?? null);
    }).catch(failure => { if (!cancelled) setError(asApiError(failure)); });
    return () => { cancelled = true; };
  }, [rename, copyFrom]);

  // A copy waits until there is one to copy: without it the Host would make an empty template.
  const ready = rename !== null || !copy || source !== null;
  const confirm = async () => {
    if (busy || !ready) return;
    setBusy(true);
    try {
      const result = rename ? await api.renameTemplate(rename.id, name) : await api.createTemplate(name, copy ? source : null);
      onDone(result);
    } catch (failure) {
      setError(asApiError(failure));
      setBusy(false);
    }
  };

  const nameProblem = error !== null && TemplateNameCodes.has(error.code);
  const message = error === null ? null : nameProblem ? errorHelp(error.code, error.args) : errorTitle(error.code, error.args) + '. ' + errorHelp(error.code, error.args);
  return (
    <Dialog onClose={onClose} busy={busy} width={560} label={t(`Templates.NameDialog.${key}.Caption`)} testId="TemplateNameDialog">
      <DialogHead title={t(`Templates.NameDialog.${key}.Caption`)} onClose={onClose} busy={busy} />
      <div style={{ marginTop: 16 }}>
        <label className="label" htmlFor="template-name">{t('Templates.NameDialog.Name')}</label>
        <input id="template-name" className={'field' + (nameProblem ? ' invalid' : '')} value={name} maxLength={60} autoFocus onFocus={e => e.target.select()}
          onChange={e => { setName(e.target.value); setError(null); }} onKeyDown={e => { if (e.key === 'Enter') void confirm(); }} data-testid="TemplateNameBox" />
        <div style={{ marginTop: 8 }}><ErrorText message={message} testId="TemplateNameError" /></div>
      </div>
      {!rename && (
        <div style={{ marginTop: 12 }}>
          <div className="label">{t('Templates.NameDialog.Start')}</div>
          <div className="stack" style={{ gap: 8 }}>
            <button type="button" className={'radio' + (!copy ? ' on' : '')} onClick={() => setCopy(false)} aria-pressed={!copy} data-testid="TemplateStartEmpty">
              <span className="dot" /><span className="grow"><span className="strong" style={{ display: 'block' }}>{t('Templates.NameDialog.Empty')}</span>
                <span className="small secondary">{t('Templates.NameDialog.EmptyText')}</span></span>
            </button>
            <div className={'radio' + (copy ? ' on' : '')} onClick={() => setCopy(true)} role="button" aria-pressed={copy} tabIndex={0} data-testid="TemplateStartCopy"
              onKeyDown={e => { if (e.target === e.currentTarget && (e.key === 'Enter' || e.key === ' ')) { e.preventDefault(); setCopy(true); } }}>
              <span className="dot" /><span className="grow"><span className="strong" style={{ display: 'block' }}>{t('Templates.NameDialog.Copy')}</span>
                <select className="field" style={{ marginTop: 8 }} value={source ?? ''} onChange={e => { setSource(e.target.value); setCopy(true); }} onFocus={() => setCopy(true)}
                  aria-label={t('Templates.NameDialog.Copy')} data-testid="TemplateCopySource">
                  {sources.map(x => <option key={x.id} value={x.id}>{tf('Templates.Source', { name: x.name, categories: plural('Templates.CategoryCount', x.categoryCount) })}</option>)}
                </select></span>
            </div>
          </div>
        </div>
      )}
      <div className="dialog-actions">
        <Button onClick={onClose} disabled={busy}>{t('Common.Cancel')}</Button>
        <Button kind="primary" onClick={confirm} disabled={busy || !ready} testId="TemplateNameConfirm">{t(`Templates.NameDialog.${key}.Action`)}</Button>
      </div>
    </Dialog>
  );
}

export function AddCategoryDialog({ template, onDone, onClose }: { template: TemplateDetailDto; onDone: (added: CategoryAddedDto) => void; onClose: () => void }) {
  const [name, setName] = useState('');
  const [error, setError] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);
  const confirm = async () => {
    if (busy) return;
    setBusy(true);
    try {
      onDone(await api.addCategory(template.summary.id, name));
    } catch (failure) {
      setError(asApiError(failure));
      setBusy(false);
    }
  };
  const caption = tf('Category.AddDialog.Caption', { name: template.summary.name });
  return (
    <Dialog onClose={onClose} busy={busy} width={560} label={caption} testId="AddCategoryDialog">
      <DialogHead title={caption} onClose={onClose} busy={busy} />
      <div style={{ marginTop: 16 }}>
        <label className="label" htmlFor="category-name">{t('Category.Editor.Name')}</label>
        <input id="category-name" className={'field' + (error && CategoryNameCodes.has(error.code) ? ' invalid' : '')} value={name} maxLength={40} autoFocus
          onChange={e => { setName(e.target.value); setError(null); }} onKeyDown={e => { if (e.key === 'Enter') void confirm(); }} data-testid="AddCategoryName" />
      </div>
      {error && <div style={{ marginTop: 12 }}><Banner title={errorTitle(error.code, error.args)} message={errorHelp(error.code, error.args)} testId="AddCategoryError" /></div>}
      <div className="dialog-actions">
        <Button onClick={onClose} disabled={busy}>{t('Common.Cancel')}</Button>
        <Button kind="primary" onClick={confirm} disabled={busy} testId="AddCategoryConfirm">{t('Category.AddDialog.Action')}</Button>
      </div>
    </Dialog>
  );
}
