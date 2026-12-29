// L3.5: the Desktop's ReextractLibraryDialog (74, D109): «Volver a extraer toda la Biblioteca» keeps what the user reviewed or deletes
// everything, each choice with its counts, then the queue extracts every file again with the active model. The call runs here, so a
// failure shows in place; the language model loads first, so a model that does not load deletes nothing (s8.1). D226: «De quién» (as
// «Volver a componer» chooses, D217) narrows it to one character, keeping what was reviewed; the texts count that character's clips.
// D322: «Solo volver a cortar» extracts nothing: only where each clip starts and ends changes.
import { useState } from 'react';
import { api } from '../api';
import { Button, Dialog, DialogHead, ErrorText } from '../components';
import type { ClipLibraryDto } from '../generated/contracts';
import { number, t, tf } from '../i18n';
import { voiceError } from '../voices/text';

export function ReextractLibraryDialog({ projectId, projectName, library, onDone, onClose }: {
  projectId: string; projectName: string; library: ClipLibraryDto; onDone: (result: ClipLibraryDto) => void; onClose: () => void;
}) {
  const [choice, setChoice] = useState<'keep' | 'recut' | 'wipe'>('keep');
  // «Todos los personajes» is '' (the default, as before D226).
  const [voice, setVoice] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const characters = library.characterChoices ?? [];
  const name = characters.find(c => c.id === voice)?.name ?? '';
  const ofVoice = (id: string) => library.clips.filter(c => !c.composed && c.voiceId === id);
  const clips = voice ? ofVoice(voice) : library.clips;
  const approved = clips.filter(c => c.reviewed && c.state === 'Published').length;
  const rejected = clips.filter(c => c.state === 'Rejected').length;
  const kept = approved + rejected;
  const published = clips.filter(c => !c.reviewed && c.state === 'Published').length;
  const pending = clips.filter(c => c.state === 'Pending').length;
  const counts = { kept: number(kept), approved: number(approved), rejected: number(rejected), auto: number(published + pending),
    published: number(published), pending: number(pending) };
  const recutting = choice === 'recut';
  const modelText = recutting ? t('Clips.Reextract.RecutModel') : voice
    ? tf('Clips.Reextract.ModelVoice', { name, model: library.activeModel ?? '' })
    : tf('Clips.Reextract.Model', { model: library.activeModel ?? '' });
  const keepText = voice
    ? (kept === 0 ? tf('Clips.Reextract.KeepVoiceNone', { name, total: number(clips.length) }) : tf('Clips.Reextract.KeepVoiceText', { name, ...counts }))
    : kept === 0 ? tf('Clips.Reextract.KeepNone', { total: number(clips.length) }) : tf('Clips.Reextract.KeepText', counts);
  // «Borrar todo» is for the whole Library only.
  const wipeText = voice
    ? t('Clips.Reextract.WipeVoice')
    : (kept === 0
      ? tf('Clips.Reextract.WipeNone', { total: number(clips.length) })
      : tf('Clips.Reextract.WipeText', { total: number(clips.length), kept: number(kept) })) + ' ' + t('Clips.Reextract.WipeDeleted');
  const keeping = choice === 'keep' || (choice === 'wipe' && voice !== '');
  const wiping = !keeping && !recutting;

  const act = async () => {
    if (busy) return;
    setBusy(true);
    setError(null);
    try {
      onDone(await api.reextractLibrary(projectId, keeping || recutting, voice || null, recutting));
    } catch (failure) {
      setError(voiceError(failure));
      setBusy(false);
    }
  };

  return (
    <Dialog onClose={onClose} busy={busy} width={640} label={t('Clips.Reextract.Caption')} testId="ReextractDialog">
      <DialogHead eyebrow={t('Clips.Reextract.Caption')} title={tf('Clips.Reextract.Question', { project: projectName })} onClose={onClose} busy={busy} />
      <div className="small secondary" style={{ margin: '8px 0 14px' }} data-testid="ReextractModel">{modelText}</div>
      <div style={{ marginBottom: 14 }}>
        <label className="label" htmlFor="reextract-who">{t('Clips.Reextract.Who')}</label>
        <select id="reextract-who" className="field" value={voice} onChange={e => setVoice(e.target.value)} disabled={busy} data-testid="ReextractWho">
          <option value="">{t('Clips.Reextract.WhoAll')}</option>
          {characters.map(c => <option key={c.id} value={c.id}>{tf('Clips.Reextract.WhoOne', { name: c.name, count: number(ofVoice(c.id).length) })}</option>)}
        </select>
      </div>
      <div className="stack" style={{ gap: 10 }}>
        <button type="button" className={'radio' + (keeping ? ' on' : '')} disabled={busy} onClick={() => setChoice('keep')} aria-pressed={keeping} data-testid="ReextractKeep">
          <span className="dot" />
          <span><span className="strong" style={{ display: 'block' }}>{t('Clips.Reextract.Keep')}</span>
            <span className="small secondary" style={{ display: 'block', marginTop: 3 }} data-testid="ReextractKeepText">{keepText}</span></span>
        </button>
        <button type="button" className={'radio' + (recutting ? ' on' : '')} disabled={busy} onClick={() => setChoice('recut')} aria-pressed={recutting} data-testid="ReextractRecut">
          <span className="dot" />
          <span><span className="strong" style={{ display: 'block' }}>{t('Clips.Reextract.Recut')}</span>
            <span className="small secondary" style={{ display: 'block', marginTop: 3 }} data-testid="ReextractRecutText">{t('Clips.Reextract.RecutText')}</span></span>
        </button>
        <button type="button" className={'radio' + (wiping ? ' on' : '')} disabled={busy || voice !== ''} onClick={() => setChoice('wipe')} aria-pressed={wiping} data-testid="ReextractWipe">
          <span className="dot" />
          <span><span className="strong" style={{ display: 'block' }}>{t('Clips.Reextract.Wipe')}</span>
            <span className="small secondary" style={{ display: 'block', marginTop: 3 }} data-testid="ReextractWipeText">{wipeText}</span></span>
        </button>
      </div>
      <div style={{ marginTop: 10 }}><ErrorText message={error} testId="ReextractError" /></div>
      {busy && !recutting && <div className="small secondary" style={{ marginTop: 10 }} data-testid="ReextractLoading">{t('Clips.Reextract.Loading')}</div>}
      <div className="dialog-actions">
        <Button onClick={onClose} disabled={busy} autoFocus testId="ReextractCancel">{t('Common.Cancel')}</Button>
        <Button kind="primary" icon="refresh" onClick={() => void act()} disabled={busy} testId="ReextractAction">{t(recutting ? 'Clips.Reextract.RecutAction' : 'Clips.Reextract.Action')}</Button>
      </div>
    </Dialog>
  );
}
