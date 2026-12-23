// L3.1: the Desktop's ConfirmDialog: a question that runs its action itself and shows a failure in place, so the user can try
// again or cancel. useConfirm gives a page an «ask» that resolves true once the action ran, false when cancelled, so the page's
// code reads as the Desktop's «await ConfirmAsync(…)».
import { useCallback, useRef, useState, type ReactNode } from 'react';
import { ApiError } from './api';
import { Button, Dialog, DialogHead, ErrorText } from './components';
import { errorHelp, errorTitle, t } from './i18n';

export type ConfirmRequest = {
  caption: string; question: string; consequence: string; action: string; danger: boolean; run: (choice: string | null) => Promise<void>;
  /** The cancel button's text, «Cancelar» by default (L3.4: «Seguir extrayendo», 61 sheet case 3). */
  keep?: string;
  /** A choice the action takes (D217: «De quién» of «Volver a componer»): the first option by default; the consequence follows it. */
  choice?: { label: string; options: { value: string; label: string }[]; consequence: (value: string) => string };
};

function ConfirmDialog({ request, onDone }: { request: ConfirmRequest; onDone: (done: boolean) => void }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [choice, setChoice] = useState<string | null>(request.choice?.options[0]?.value ?? null);
  const consequence = request.choice && choice !== null ? request.choice.consequence(choice) : request.consequence;
  const act = async () => {
    if (busy) return;
    setBusy(true);
    setError(null);
    try {
      await request.run(choice);
      onDone(true);
    } catch (failure) {
      const code = failure instanceof ApiError ? failure.code : 'unexpected';
      const args = failure instanceof ApiError ? failure.args : {};
      setError(errorTitle(code, args) + '. ' + errorHelp(code, args));
      setBusy(false);
    }
  };
  return (
    <Dialog onClose={() => onDone(false)} busy={busy} width={600} label={request.caption} testId="ConfirmDialog">
      <DialogHead eyebrow={request.caption} title={request.question} onClose={() => onDone(false)} busy={busy} />
      {request.choice && (
        <div style={{ marginTop: 12 }}>
          <label className="label" htmlFor="confirm-choice">{request.choice.label}</label>
          <select id="confirm-choice" className="field" value={choice ?? ''} onChange={e => setChoice(e.target.value)} disabled={busy} data-testid="ConfirmChoice">
            {request.choice.options.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}
          </select>
        </div>
      )}
      {consequence && <p className="secondary" style={{ marginTop: 10, lineHeight: 1.5, whiteSpace: 'pre-line' }} data-testid="ConfirmText">{consequence}</p>}
      <div style={{ marginTop: 10 }}><ErrorText message={error} testId="ConfirmError" /></div>
      <div className="dialog-actions">
        <Button onClick={() => onDone(false)} disabled={busy} autoFocus testId="ConfirmCancel">{request.keep ?? t('Common.Cancel')}</Button>
        <Button kind={request.danger ? 'danger-fill' : 'primary'} onClick={act} disabled={busy} testId="ConfirmAction">{request.action}</Button>
      </div>
    </Dialog>
  );
}

export function useConfirm(): [ReactNode, (request: ConfirmRequest) => Promise<boolean>] {
  const [request, setRequest] = useState<ConfirmRequest | null>(null);
  const resolve = useRef<((done: boolean) => void) | null>(null);
  const ask = useCallback((next: ConfirmRequest) => new Promise<boolean>(r => {
    // L3.5 (review): a question asked while another is open answers the first with «no», so its caller never waits for ever.
    resolve.current?.(false);
    resolve.current = r;
    setRequest(next);
  }), []);
  const element = request && (
    <ConfirmDialog request={request} onDone={done => { setRequest(null); resolve.current?.(done); resolve.current = null; }} />
  );
  return [element, ask];
}
