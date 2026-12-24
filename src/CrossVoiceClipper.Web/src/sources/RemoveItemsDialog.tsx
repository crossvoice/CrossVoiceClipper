// D235: the Desktop's RemoveSourceItemsDialog («Quitar del proyecto…», the dialog shared by the 170 mockups): what the selected files of a
// folder hold, counted by the Host, and the choice, «Mantenerlos en el proyecto» by default. Keeping marks the ones gone from the folder
// as kept; removing deletes them with their phrases, clips and the composed lines that use their pieces. The call runs here, so a
// failure shows in place.
import { useEffect, useState } from 'react';
import { api, ApiError } from '../api';
import { Button, Dialog, DialogHead, ErrorText } from '../components';
import type { ProjectSourcesDto, SourceDto, SourceItemDto, SourceItemsImpactDto } from '../generated/contracts';
import { errorHelp, errorTitle, number, plural, t, tf } from '../i18n';

function failure(error: unknown): string {
  const code = error instanceof ApiError ? error.code : 'unexpected';
  const args = error instanceof ApiError ? error.args : {};
  return errorTitle(code, args) + '. ' + errorHelp(code, args);
}

/** «S07E01», without its extension. */
function stem(name: string): string {
  const dot = name.lastIndexOf('.');
  return dot > 0 ? name.slice(0, dot) : name;
}

export function RemoveItemsDialog({ projectId, source, files, onDone, onClose }: {
  projectId: string; source: SourceDto; files: SourceItemDto[]; onDone: (result: ProjectSourcesDto | null) => void; onClose: () => void;
}) {
  const [remove, setRemove] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [impact, setImpact] = useState<SourceItemsImpactDto | null>(null);
  const ids = files.map(f => f.id);
  const key = ids.join(',');
  // Every file chosen left the folder (and none is excluded): the mockup's texts.
  const gone = files.every(f => f.gone && !f.excluded);
  const names = files.length === 1 ? stem(files[0]!.name) : tf('Sources.RemoveItems.Range', { first: stem(files[0]!.name), last: stem(files[files.length - 1]!.name) });

  useEffect(() => {
    let live = true;
    api.itemsImpact(projectId, source.id, key.split(',')).then(i => { if (live) setImpact(i); }, e => { if (live) setError(failure(e)); });
    return () => { live = false; };
  }, [projectId, source.id, key]);

  const summary = impact
    ? plural(gone ? 'Sources.RemoveItems.GoneText' : 'Sources.RemoveItems.Text', files.length, {
      names, source: source.name, phrases: number(impact.phrases), clips: number(impact.clips), published: number(impact.published), composed: number(impact.composed),
    })
    : error ? '' : t('Sources.RemoveItems.Counting');

  const apply = async () => {
    if (busy) return;
    if (!remove && !files.some(f => f.gone && !f.goneKept && !f.excluded)) { onDone(null); return; }
    setBusy(true);
    setError(null);
    try {
      onDone(remove ? await api.removeItems(projectId, source.id, ids) : await api.keepGoneItems(projectId, source.id, ids));
    } catch (e) {
      setError(failure(e));
      setBusy(false);
    }
  };

  return (
    <Dialog onClose={onClose} busy={busy} width={640} label={t('Sources.RemoveItems.Caption')} testId="RemoveItemsDialog">
      <DialogHead eyebrow={t('Sources.RemoveItems.Caption')} title={plural(gone ? 'Sources.RemoveItems.GoneTitle' : 'Sources.RemoveItems.Title', files.length)}
        onClose={onClose} busy={busy} />
      <p className="secondary" style={{ margin: '8px 0 14px', lineHeight: 1.5 }} data-testid="RemoveItemsText">{summary}</p>
      <div className="stack" style={{ gap: 10 }}>
        <button type="button" className={'radio' + (!remove ? ' on' : '')} disabled={busy} onClick={() => setRemove(false)} aria-pressed={!remove} data-testid="RemoveItemsKeep">
          <span className="dot" />
          <span><span className="strong" style={{ display: 'block' }}>{plural('Sources.RemoveItems.Keep', files.length)}</span>
            <span className="small secondary" style={{ display: 'block', marginTop: 3 }}>{t(gone ? 'Sources.RemoveItems.KeepGoneText' : 'Sources.RemoveItems.KeepText')}</span></span>
        </button>
        <button type="button" className={'radio' + (remove ? ' on' : '')} disabled={busy} onClick={() => setRemove(true)} aria-pressed={remove} data-testid="RemoveItemsRemove">
          <span className="dot" />
          <span><span className="strong" style={{ display: 'block' }}>{plural('Sources.RemoveItems.Remove', files.length)}</span>
            <span className="small secondary" style={{ display: 'block', marginTop: 3 }}>{t('Sources.RemoveItems.RemoveText')}</span>
            {/* M9.6: the voice samples that are theirs go with them. */}
            {impact !== null && impact.samples > 0 && <span className="small secondary" style={{ display: 'block', marginTop: 3 }} data-testid="RemoveItemsSamples">{plural('Sources.Remove.Samples', impact.samples)}</span>}</span>
        </button>
      </div>
      <div style={{ marginTop: 10 }}><ErrorText message={error} testId="RemoveItemsError" /></div>
      <div className="dialog-actions">
        <Button onClick={onClose} disabled={busy} autoFocus testId="RemoveItemsCancel">{t('Common.Cancel')}</Button>
        <Button kind="primary" onClick={() => void apply()} disabled={busy} testId="RemoveItemsApply">{t('Sources.RemoveItems.Apply')}</Button>
      </div>
    </Dialog>
  );
}
