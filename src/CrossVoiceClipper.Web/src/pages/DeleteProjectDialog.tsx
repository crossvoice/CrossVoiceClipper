// Screen 14 A: deleting a project after a confirmation (D58), as the Desktop's DeleteProjectDialog. Its folder goes to the
// Recycle Bin (Windows) or the Trash (Linux, L1); when it cannot, the dialog says so and offers a permanent delete instead.
import { useCallback, useEffect, useState } from 'react';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { Button, Dialog, ErrorText } from '../components';
import { bytes } from '../display';
import { ErrorCodes, type DeleteCheckDto, type ProjectDto } from '../generated/contracts';
import { errorHelp, errorTitle, libraryFolder, plural, t, tf } from '../i18n';
import { Icon } from '../icons';

export function DeleteProjectDialog({ project, onDone, onClose }: { project: ProjectDto; onDone: () => void; onClose: () => void }) {
  const linux = useShell().platform === 'linux';
  const [check, setCheck] = useState<DeleteCheckDto | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    try { setCheck(await api.checkDelete(project.id)); }
    catch (failure) { if (failure instanceof ApiError) setError(failure); }
  }, [project.id]);

  useEffect(() => { void load(); }, [load]);

  const permanent = check !== null && !check.fitsRecycleBin;
  const remove = async () => {
    setBusy(true);
    try {
      await api.deleteProject(project.id, permanent);
      onDone();
    } catch (failure) {
      setBusy(false);
      if (failure instanceof ApiError) {
        setError(failure);
        // The Recycle Bin capacity can change between the check and the delete.
        if (failure.code === ErrorCodes.RecycleBinTooLarge || failure.code === ErrorCodes.RecycleBinUnavailable) await load();
      }
    }
  };

  let consequence = t(linux ? 'Delete.Consequence.Linux' : 'Delete.Consequence');
  if (permanent && check) {
    const tooLarge = check.reasonCode === ErrorCodes.RecycleBinTooLarge;
    consequence = tf(tooLarge ? 'Delete.Permanent.TooLarge' : linux ? 'Delete.Permanent.Unavailable.Linux' : 'Delete.Permanent.Unavailable', { size: bytes(check.sizeBytes) });
  }
  return (
    <Dialog onClose={onClose} busy={busy} width={600} label={t('Delete.Caption')} testId="DeleteProjectDialog">
      <div className="row" style={{ alignItems: 'flex-start', gap: 14 }}>
        <Icon name="trash" size={22} color="var(--error)" />
        <div className="grow">
          <div className="strong" style={{ fontSize: 16 }}>{tf('Delete.Question', { name: project.name })}</div>
          <div style={{ margin: '8px 0 14px', color: permanent ? 'var(--warning)' : undefined }} data-testid="DeleteConsequence">{consequence}</div>
          <div className="panel raised row" style={{ gap: 8 }}>
            <Icon name="folder" color="var(--secondary)" />
            <span className="grow ellipsis">{libraryFolder(project.folderName)}</span>
            {check && <span className="small secondary nowrap">{plural('Delete.Summary', check.fileCount, { size: bytes(check.sizeBytes) })}</span>}
          </div>
          <div className="small muted" style={{ marginTop: 10 }}>{t('Delete.ExportsUntouched')}</div>
          <div style={{ marginTop: 10 }}><ErrorText message={error ? errorTitle(error.code, error.args) + '. ' + errorHelp(error.code, error.args) : null} testId="DeleteError" /></div>
        </div>
      </div>
      <div className="dialog-actions">
        <Button onClick={onClose} disabled={busy} autoFocus testId="DeleteCancel">{t('Common.Cancel')}</Button>
        <Button kind="danger-fill" icon="trash" onClick={remove} disabled={busy || check === null} testId="DeleteConfirm">
          {check === null ? t('Delete.Checking') : t(permanent ? 'Delete.Permanent.Action' : 'Delete.Action')}
        </Button>
      </div>
    </Dialog>
  );
}
