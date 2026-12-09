// L3.5: the Desktop's ReextractLibraryDialog (74, D109): «Volver a extraer toda la Biblioteca» keeps what the user reviewed or deletes
// everything, each choice with its counts, then the queue extracts every file again with the active model. The call runs here, so a
// failure shows in place; the language model loads first, so a model that does not load deletes nothing (s8.1).
import { useState } from 'react';
import { api } from '../api';
import { Button, Dialog, DialogHead, ErrorText } from '../components';
import type { ClipLibraryDto } from '../generated/contracts';
import { number, t, tf } from '../i18n';
import { voiceError } from '../voices/text';

export function ReextractLibraryDialog({ projectId, projectName, library, onDone, onClose }: {
  projectId: string; projectName: string; library: ClipLibraryDto; onDone: (result: ClipLibraryDto) => void; onClose: () => void;
}) {
  const [keep, setKeep] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const clips = library.clips;
  const approved = clips.filter(c => c.reviewed && c.state === 'Published').length;
  const rejected = clips.filter(c => c.state === 'Rejected').length;
  const kept = approved + rejected;
  const published = clips.filter(c => !c.reviewed && c.state === 'Published').length;
  const pending = clips.filter(c => c.state === 'Pending').length;
  const keepText = kept === 0
    ? tf('Clips.Reextract.KeepNone', { total: number(clips.length) })
    : tf('Clips.Reextract.KeepText', { kept: number(kept), approved: number(approved), rejected: number(rejected), auto: number(published + pending),
      published: number(published), pending: number(pending) });
  const wipeText = kept === 0
    ? tf('Clips.Reextract.WipeNone', { total: number(clips.length) })
    : tf('Clips.Reextract.WipeText', { total: number(clips.length), kept: number(kept) });

  const act = async () => {
    if (busy) return;
    setBusy(true);
    setError(null);
    try {
      onDone(await api.reextractLibrary(projectId, keep));
    } catch (failure) {
      setError(voiceError(failure));
      setBusy(false);
    }
  };

  return (
    <Dialog onClose={onClose} busy={busy} width={640} label={t('Clips.Reextract.Caption')} testId="ReextractDialog">
      <DialogHead eyebrow={t('Clips.Reextract.Caption')} title={tf('Clips.Reextract.Question', { project: projectName })} onClose={onClose} busy={busy} />
      <div className="small secondary" style={{ margin: '8px 0 14px' }} data-testid="ReextractModel">{tf('Clips.Reextract.Model', { model: library.activeModel ?? '' })}</div>
      <div className="stack" style={{ gap: 10 }}>
        <button type="button" className={'radio' + (keep ? ' on' : '')} disabled={busy} onClick={() => setKeep(true)} aria-pressed={keep} data-testid="ReextractKeep">
          <span className="dot" />
          <span><span className="strong" style={{ display: 'block' }}>{t('Clips.Reextract.Keep')}</span>
            <span className="small secondary" style={{ display: 'block', marginTop: 3 }} data-testid="ReextractKeepText">{keepText}</span></span>
        </button>
        <button type="button" className={'radio' + (!keep ? ' on' : '')} disabled={busy} onClick={() => setKeep(false)} aria-pressed={!keep} data-testid="ReextractWipe">
          <span className="dot" />
          <span><span className="strong" style={{ display: 'block' }}>{t('Clips.Reextract.Wipe')}</span>
            <span className="small secondary" style={{ display: 'block', marginTop: 3 }} data-testid="ReextractWipeText">{wipeText}</span></span>
        </button>
      </div>
      <div style={{ marginTop: 10 }}><ErrorText message={error} testId="ReextractError" /></div>
      {busy && <div className="small secondary" style={{ marginTop: 10 }} data-testid="ReextractLoading">{t('Clips.Reextract.Loading')}</div>}
      <div className="dialog-actions">
        <Button onClick={onClose} disabled={busy} autoFocus testId="ReextractCancel">{t('Common.Cancel')}</Button>
        <Button kind="primary" icon="refresh" onClick={() => void act()} disabled={busy} testId="ReextractAction">{t('Clips.Reextract.Action')}</Button>
      </div>
    </Dialog>
  );
}
