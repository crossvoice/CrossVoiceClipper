// L3.3: the Desktop's VoiceNameDialog: adds a character to a project, or renames one (S4). Names are unique in the project and name
// the exported files, so a taken or invalid name shows its reason at the field.
import { useState } from 'react';
import { api } from '../api';
import { Button, Dialog, DialogHead, ErrorText } from '../components';
import type { VoiceDto } from '../generated/contracts';
import { t } from '../i18n';
import { isNameError, nameError } from './text';

export function VoiceNameDialog({ projectId, rename, onDone, onClose }: {
  projectId: string; rename: VoiceDto | null; onDone: (voice: VoiceDto) => void; onClose: () => void;
}) {
  const caption = rename ? t('Voices.NameDialog.Rename.Caption') : t('Voices.NameDialog.Add.Caption');
  const [name, setName] = useState(rename?.name ?? '');
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState(false);

  const confirm = async () => {
    if (busy) return;
    setBusy(true);
    try {
      onDone(rename ? await api.renameVoice(projectId, rename.id, name) : await api.addVoice(projectId, name));
    } catch (failure) {
      setError(failure);
      setBusy(false);
    }
  };

  return (
    <Dialog onClose={onClose} busy={busy} width={560} label={caption} testId="VoiceNameDialog">
      <DialogHead title={caption} onClose={onClose} busy={busy} />
      <div style={{ marginTop: 18 }}>
        <label className="label" htmlFor="voice-name">{t('Voices.NameDialog.Name')}</label>
        <input id="voice-name" className={'field' + (isNameError(error) ? ' invalid' : '')} value={name} maxLength={40} autoFocus
          onChange={e => { setName(e.target.value); setError(null); }} onFocus={e => e.target.select()}
          onKeyDown={e => { if (e.key === 'Enter') void confirm(); }} data-testid="VoiceNameBox" />
        <div style={{ marginTop: 8 }}><ErrorText message={error ? nameError(error) : null} testId="VoiceNameError" /></div>
        <div className="small muted" style={{ marginTop: 8 }}>{t('Voices.NameDialog.Hint')}</div>
      </div>
      <div className="dialog-actions">
        <Button onClick={onClose} disabled={busy}>{t('Common.Cancel')}</Button>
        <Button kind="primary" icon="check" onClick={() => void confirm()} disabled={busy} testId="VoiceNameConfirm">{rename ? t('Voices.NameDialog.Rename.Action') : t('Voices.NameDialog.Add.Action')}</Button>
      </div>
    </Dialog>
  );
}
