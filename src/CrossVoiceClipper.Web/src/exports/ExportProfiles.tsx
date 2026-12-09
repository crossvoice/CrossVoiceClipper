// L3.6: the global «Exportación» page (S8, screen 82 B, D120, D166), the Desktop's ExportProfilesView with ExportProfilesPageViewModel and
// ExportProfileDialog one to one: every export profile in one table with «Nuevo perfil», «Editar» for the user's own (a dialog with
// «Guardar» and «Eliminar») and «Duplicar» for any; the four built-in ones are read-only (D29). The subtitle names the export folder,
// with «Cambiar en Ajustes».
import { useCallback, useEffect, useState } from 'react';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { Button, Dialog, DialogHead, ErrorText } from '../components';
import { useConfirm } from '../confirm';
import { dateAndTime } from '../display';
import { ErrorCodes, ExportFormats, HostEventKinds, type ExportFolderDto, type ExportProfileDto, type ExportTarget } from '../generated/contracts';
import { errorHelp, errorTitle, t, tf, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { useConnection, useHostEvents } from '../live';
import { Bitrates, extension, formatText, Formats, isLossless, rate, SampleRates, target } from './text';

type Editing = { edit: ExportProfileDto | null; copyFrom: ExportProfileDto | null } | null;

export function ExportProfiles() {
  useLanguage();
  const shell = useShell();
  const { generation } = useConnection();
  const [profiles, setProfiles] = useState<ExportProfileDto[] | null>(null);
  const [folder, setFolder] = useState<ExportFolderDto | null>(null);
  const [editing, setEditing] = useState<Editing>(null);

  const refresh = useCallback(async () => {
    try {
      const [list, where] = await Promise.all([api.exportProfiles(), api.exportFolder()]);
      setProfiles(list);
      setFolder(where);
    } catch (failure) {
      shell.showError(failure);
    }
  }, [shell]);

  useEffect(() => { void refresh(); }, [refresh, generation]);
  // S8: the profiles or the export folder changed, here, in another tab or by an export (its «Último uso»).
  useHostEvents([HostEventKinds.ExportsChanged], () => { void refresh(); });

  return (
    <div className="page" style={{ overflow: 'auto' }} data-testid="ExportProfilesPage">
      <div className="spread" style={{ alignItems: 'flex-end', marginBottom: 18 }}>
        <div style={{ minWidth: 0 }}>
          <div className="eyebrow">{t('Export.Profiles.Eyebrow')}</div>
          <h1 className="page-title">{t('Export.Profiles.Title')}</h1>
          <p className="subtitle" style={{ marginBottom: 0 }}>
            <span data-testid="ExportProfilesFolder">{tf('Export.Profiles.Subtitle', { folder: folder?.folder ?? '' })}</span>
            {' · '}
            <button type="button" className="btn link" onClick={shell.showSettings} data-testid="ExportProfilesSettings">{t('Export.Profiles.ChangeInSettings')}</button>
          </p>
        </div>
        <Button kind="primary" icon="plus" onClick={() => setEditing({ edit: null, copyFrom: null })} testId="ExportNewProfile">{t('Export.Profiles.New')}</Button>
      </div>
      <div className="panel export-table" data-testid="ExportProfileTable">
        <div className="export-table-row head small secondary">
          <span>{t('Export.Profiles.Column.Profile')}</span><span>{t('Export.Profiles.Column.Target')}</span>
          <span>{t('Export.Profiles.Column.Format')}</span><span>{t('Export.Profiles.Column.LastUse')}</span><span />
        </div>
        {profiles === null && <div className="center-fill" style={{ padding: 24 }}><span className="spinner" /></div>}
        {profiles?.map(p => (
          <div key={p.id} className="export-table-row" data-testid={'ExportProfileRow_' + p.id} data-name={p.name}>
            <span className="row" style={{ gap: 10, minWidth: 0 }}>
              <span className="strong ellipsis">{p.name}</span>
              <span className="mini-chip">{t(p.builtIn ? 'Export.Profile.BuiltIn' : 'Export.Profile.Yours')}</span>
            </span>
            <span style={{ fontSize: 13 }}>{target(p)}</span>
            <span className="small secondary ellipsis" title={formatText(p)}>{formatText(p)}</span>
            <span className="small secondary">{p.lastUsedUtc ? dateAndTime(p.lastUsedUtc) : '—'}</span>
            <span className="row" style={{ justifyContent: 'flex-end' }}>
              {!p.builtIn && <Button kind="compact" icon="pencil" onClick={() => setEditing({ edit: p, copyFrom: null })} testId="ExportEditProfile">{t('Export.Profiles.Edit')}</Button>}
              <Button kind="compact" icon="copy" onClick={() => setEditing({ edit: null, copyFrom: p })} testId="ExportDuplicateProfile">{t('Export.Profiles.Duplicate')}</Button>
            </span>
          </div>
        ))}
        <div className="small muted" style={{ margin: '12px 10px 6px' }}>{t('Export.Profiles.Note')}</div>
      </div>
      {editing && profiles && (
        <ExportProfileDialog edit={editing.edit} copyFrom={editing.copyFrom} existing={profiles}
          onClose={() => setEditing(null)} onDone={() => { setEditing(null); void refresh(); }} />
      )}
    </div>
  );
}

const NameCodes = new Set<string>([ErrorCodes.ExportProfileNameEmpty, ErrorCodes.ExportProfileNameTooLong, ErrorCodes.ExportProfileNameTaken, ErrorCodes.ExportProfileNameInvalid]);
const NameMax = 40;

/** «MP3 copia», «MP3 copia 2»…: a name no other profile has, as the Desktop's UniqueCopyName. */
function uniqueCopyName(name: string, existing: ExportProfileDto[]): string {
  const copy = tf('Export.Edit.CopyName', { name });
  let candidate = copy;
  for (let n = 2; existing.some(p => p.name.toLocaleLowerCase() === candidate.toLocaleLowerCase()); n++) candidate = `${copy} ${n}`;
  return candidate.length > NameMax ? candidate.slice(0, NameMax) : candidate;
}

/** 82 B's dialog (D121 point 15): a profile of the user's own, new, duplicated or edited: name, target, format, quality and sample rate,
 * always mono; the file names (D26, D119) and the catalog (D30) are fixed. */
function ExportProfileDialog({ edit, copyFrom, existing, onClose, onDone }: {
  edit: ExportProfileDto | null; copyFrom: ExportProfileDto | null; existing: ExportProfileDto[]; onClose: () => void; onDone: () => void;
}) {
  const start = edit ?? copyFrom;
  const [name, setName] = useState(edit?.name ?? (copyFrom ? uniqueCopyName(copyFrom.name, existing) : ''));
  const [targetKind, setTargetKind] = useState<ExportTarget>(start?.target === 'Cvo' ? 'Cvo' : 'AudioFolder');
  const [format, setFormat] = useState<string>(start?.target === 'AudioFolder' && Formats.includes(start.format) ? start.format : ExportFormats.Mp3);
  const [bitrate, setBitrate] = useState<number>(start?.bitrateKbps ?? 192);
  const [sampleRate, setSampleRate] = useState<number>(start?.sampleRate ?? 48000);
  const [error, setError] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);
  const [confirm, ask] = useConfirm();
  const cvo = targetKind === 'Cvo';
  const lossless = isLossless(format);
  // A bitrate not in the list keeps Opus's 96 or 192, and Opus has only 48 kHz, as the Desktop's FormatChanged.
  const bitrates = Bitrates;
  const shownBitrate = bitrates.includes(bitrate) ? bitrate : format === ExportFormats.Opus ? 96 : 192;
  const rates = format === ExportFormats.Opus ? [48000] : SampleRates;
  const shownRate = rates.includes(sampleRate) ? sampleRate : rates[0]!;
  const nameInvalid = error !== null && NameCodes.has(error.code);
  const caption = t(edit ? 'Export.Edit.Edit.Caption' : copyFrom ? 'Export.Edit.Duplicate.Caption' : 'Export.Edit.New.Caption');

  /** As the Desktop's FormatChanged: the quality and rate shown stay when the new format has them, else its defaults (Opus 96, the rest
   * 192 kbps; 48 kHz). */
  const chooseFormat = (next: string) => {
    if (next === format) return;
    const keepBitrate = lossless ? null : shownBitrate;
    setBitrate(keepBitrate !== null && Bitrates.includes(keepBitrate) ? keepBitrate : next === ExportFormats.Opus ? 96 : 192);
    setSampleRate(next === ExportFormats.Opus ? 48000 : shownRate);
    setFormat(next);
  };

  const save = async () => {
    if (busy) return;
    setBusy(true);
    setError(null);
    try {
      const request = { name, target: targetKind, format, bitrateKbps: lossless ? null : shownBitrate, sampleRate: shownRate };
      if (edit) await api.updateExportProfile(edit.id, request);
      else await api.createExportProfile(request);
      onDone();
    } catch (failure) {
      setError(failure instanceof ApiError ? failure : new ApiError(ErrorCodes.Unexpected, {}, String(failure), 0));
      setBusy(false);
    }
  };

  const remove = async () => {
    if (busy || !edit) return;
    const done = await ask({
      caption: t('Export.Delete.Caption'), question: tf('Export.Delete.Question', { name: edit.name }), consequence: t('Export.Delete.Consequence'),
      action: t('Export.Edit.Delete'), danger: true, run: () => api.deleteExportProfile(edit.id),
    });
    if (done) onDone();
  };

  const message = !error ? null : NameCodes.has(error.code) ? errorHelp(error.code, error.args) : errorTitle(error.code, error.args) + '. ' + errorHelp(error.code, error.args);
  return (
    <Dialog onClose={onClose} busy={busy} width={820} label={caption} testId="ExportProfileDialog">
      <DialogHead title={caption} onClose={onClose} busy={busy} />
      <form onSubmit={e => { e.preventDefault(); void save(); }}>
        <div className="export-dialog-top">
          <label style={{ minWidth: 0 }}>
            <span className="label">{t('Export.Edit.Name')}</span>
            <input className={'field' + (nameInvalid ? ' invalid' : '')} value={name} maxLength={NameMax} autoFocus disabled={busy}
              onChange={e => { setName(e.target.value); setError(null); }} onFocus={e => e.currentTarget.select()} data-testid="ExportProfileName" />
          </label>
          <div>
            <span className="label">{t('Export.Edit.Target')}</span>
            <div className="segment" role="radiogroup" aria-label={t('Export.Edit.Target')}>
              <button type="button" role="radio" aria-checked={!cvo} className={!cvo ? 'on' : ''} onClick={() => setTargetKind('AudioFolder')} data-testid="ExportTargetFolder">{t('Export.Target.Folder')}</button>
              <button type="button" role="radio" aria-checked={cvo} className={cvo ? 'on' : ''} onClick={() => setTargetKind('Cvo')} data-testid="ExportTargetCvo">{t('Export.Target.Cvo')}</button>
            </div>
          </div>
        </div>
        {!cvo ? (
          <div style={{ marginTop: 16 }}>
            <span className="label">{t('Export.Edit.Format')}</span>
            <div className="export-formats" role="radiogroup" aria-label={t('Export.Edit.Format')}>
              {Formats.map(f => (
                <button type="button" key={f} role="radio" aria-checked={f === format} className={'radio' + (f === format ? ' on' : '')} onClick={() => chooseFormat(f)} data-testid={'ExportFormat_' + f}>
                  <span className="dot" />
                  <span><span className="strong" style={{ display: 'block' }}>{t('Export.Format.' + f)}</span>
                    <span className="small secondary" style={{ display: 'block', marginTop: 2 }}>{t('Export.Format.' + f + '.Text')}</span></span>
                </button>
              ))}
            </div>
            <div className="export-dialog-fields">
              <label>
                <span className="label">{t('Export.Edit.Quality')}</span>
                <select className="field" value={lossless ? 0 : shownBitrate} disabled={lossless || busy} onChange={e => setBitrate(Number(e.target.value))} data-testid="ExportProfileQuality">
                  {lossless ? <option value={0}>{t('Export.Quality.Lossless')}</option>
                    : bitrates.map(b => <option key={b} value={b}>{tf('Export.Quality.Kbps', { n: b })}</option>)}
                </select>
              </label>
              <label>
                <span className="label">{t('Export.Edit.Rate')}</span>
                <select className="field" value={shownRate} disabled={rates.length < 2 || busy} onChange={e => setSampleRate(Number(e.target.value))} data-testid="ExportProfileRate">
                  {rates.map(r => <option key={r} value={r}>{rate(r)}</option>)}
                </select>
              </label>
              <div>
                <span className="label">{t('Export.Edit.Channels')}</span>
                <div className="export-mono secondary">{t('Export.Edit.Mono')}</div>
              </div>
            </div>
          </div>
        ) : (
          <div className="inline-info" style={{ marginTop: 16 }} data-testid="ExportCvoNote">
            <Icon name="info" size={18} color="var(--accent)" /><span style={{ fontSize: 13 }}>{t('Export.Edit.CvoNote')}</span>
          </div>
        )}
        <span className="label" style={{ marginTop: 16 }}>{t('Export.Edit.Names')}</span>
        <div className="export-mono secondary" data-testid="ExportProfileNames">{cvo ? t('Export.Edit.NamesCvo') : tf('Export.Edit.NamesText', { ext: extension(format) })}</div>
        <span className="label" style={{ marginTop: 16 }}>{t('Export.Edit.Catalog')}</span>
        <div className="small secondary">{t('Export.Edit.CatalogText')}</div>
        <div style={{ marginTop: 12 }}><ErrorText message={message} testId="ExportProfileError" /></div>
        <div className="dialog-actions" style={{ justifyContent: 'space-between' }}>
          <span>{edit && <Button kind="danger" icon="trash" onClick={() => void remove()} disabled={busy} testId="ExportProfileDelete">{t('Export.Edit.Delete')}</Button>}</span>
          <span className="row">
            <Button onClick={onClose} disabled={busy}>{t('Common.Cancel')}</Button>
            <Button kind="primary" icon="check" type="submit" disabled={busy} testId="ExportProfileSave">{t(edit ? 'Export.Edit.Save' : 'Export.Edit.Create')}</Button>
          </span>
        </div>
      </form>
      {confirm}
    </Dialog>
  );
}
