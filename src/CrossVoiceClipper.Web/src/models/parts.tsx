// The pieces the Models page and the first start's step 2 share: the banner of 23 A (the Desktop's ModelsBannerView), the bars in
// the colors of the states, and the confirmation that removes a language model (RemoveModelDialog).
import { useEffect, useState } from 'react';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { Banner, Button, Dialog, ErrorText } from '../components';
import { gigabytes } from '../display';
import { ErrorCodes, type LlmDto } from '../generated/contracts';
import { errorHelp, errorTitle, t, tf } from '../i18n';
import { Icon, type IconName } from '../icons';
import { retryModels, retryModelsNow } from './state';
import type { BannerView, Tone } from './view';
import './models.css';

/** A state's color, as the Desktop's Display.KindBrush (neutral reads secondary). */
export function toneColor(tone: Tone): string {
  switch (tone) {
    case 'ok': return 'var(--active)';
    case 'info': return 'var(--accent)';
    case 'warn': return 'var(--warning)';
    case 'err': return 'var(--error)';
    default: return 'var(--secondary)';
  }
}

/** A progress bar in a state's color. */
export function ToneBar({ value, tone }: { value: number; tone: Tone }) {
  const width = Math.max(0, Math.min(100, value));
  return (
    <div className={'bar md-bar ' + tone} role="progressbar" aria-valuemin={0} aria-valuemax={100} aria-valuenow={Math.round(width)}>
      <i style={{ width: `${width}%` }} />
    </div>
  );
}

/** Work without a measurable amount (a model moving to the graphics card, an import being checked): a short segment that runs
 * along the track. */
export function BusyBar({ width }: { width?: number }) {
  return <div className="md-busy" style={{ width }} role="progressbar" aria-busy="true"><i /></div>;
}

/** M1 (172 A, 173 A, 174 B): an amber note about a language model: slower on this card, or too little system memory for it. */
export function ModelNote({ icon, text, testId }: { icon: IconName; text: string; testId?: string }) {
  return (
    <div className="md-note" data-testid={testId}>
      <Icon name={icon} size={16} color="var(--warning)" />
      <span>{text}</span>
    </div>
  );
}

/** A problem of the whole download or of Clipper (23 A): red when it blocks, yellow when Clipper keeps working. The lost
 * connection's message counts down to the next automatic retry. */
export function ModelsBanner({ banner, busy }: { banner: BannerView; busy: boolean }) {
  const shell = useShell();
  const [, setTick] = useState(0);
  useEffect(() => {
    if (!banner.countdown) return;
    const timer = window.setInterval(() => setTick(tick => tick + 1), 1000);
    return () => window.clearInterval(timer);
  }, [banner.countdown]);
  const retry = () => { void (banner.retry === 'now' ? retryModelsNow(shell.showError) : retryModels(shell.showError)); };
  return (
    <Banner kind={banner.warning ? 'warn' : 'err'} icon={banner.icon} title={banner.title} message={banner.message(Date.now())} testId="ModelsBanner">
      {banner.retry !== null && (
        <Button kind="compact" icon="refresh" onClick={retry} disabled={busy} testId="ModelsBannerRetry">{banner.retryText}</Button>
      )}
    </Banner>
  );
}

/** «Quitar» on a language model that is not active (21 A, D66): S0's confirmation (14 A), with Cancel focused. An imported model
 * loses only Clipper's copy, never the original file; a recommended one can be downloaded again with «Descargar y usar». Once
 * the removal has started, it finishes: Escape, Cancel and close wait for it. */
export function RemoveModelDialog({ model, onDone, onClose }: { model: LlmDto; onDone: () => void; onClose: () => void }) {
  const [error, setError] = useState(null as ApiError | null);
  const [busy, setBusy] = useState(false);
  const imported = model.source === 'Imported';
  const name = imported ? tf('Models.Llm.ImportedName', { name: model.name }) : model.name;

  const remove = async () => {
    setBusy(true);
    setError(null);
    try {
      await api.removeLlm(model.id);
      onDone();
    } catch (failure) {
      setBusy(false);
      setError(failure instanceof ApiError ? failure : new ApiError(ErrorCodes.Unexpected, {}, String(failure), 0));
    }
  };

  return (
    <Dialog onClose={onClose} busy={busy} width={600} label={t('Models.RemoveDialog.Caption')} testId="RemoveModelDialog">
      <div className="row" style={{ alignItems: 'flex-start', gap: 14 }}>
        <Icon name="trash" size={22} color="var(--error)" />
        <div className="grow">
          <div className="strong" style={{ fontSize: 16 }}>{tf('Models.RemoveDialog.Question', { name })}</div>
          <div style={{ margin: '8px 0 14px' }}>{imported ? t('Models.RemoveDialog.Text') : t('Models.RemoveDialog.RecommendedText')}</div>
          <div className="panel raised row" style={{ gap: 8 }}>
            <Icon name="chip" color="var(--secondary)" />
            <span className="grow ellipsis">{name}</span>
            <span className="small secondary nowrap" style={{ marginInlineStart: 4 }}>{gigabytes(model.sizeBytes)}</span>
          </div>
          <div style={{ marginTop: 10 }}>
            <ErrorText message={error ? errorTitle(error.code, error.args) + '. ' + errorHelp(error.code, error.args) : null} testId="RemoveModelError" />
          </div>
        </div>
      </div>
      <div className="dialog-actions">
        <Button onClick={onClose} disabled={busy} autoFocus testId="RemoveModelCancel">{t('Common.Cancel')}</Button>
        <Button kind="danger-fill" icon="trash" onClick={remove} disabled={busy} testId="RemoveModelConfirm">{t('Models.Llm.Remove')}</Button>
      </div>
    </Dialog>
  );
}
