// N2 (160, D213): «Antes de componer frases», shown once when automatic composition is turned on in Ajustes. It says what a composed line
// is and that Clipper marks it; it never claims the marks cannot be removed. «Entendido», the × or Escape all close it, and it is not shown
// again.
import { Button, Dialog } from '../components';
import { t } from '../i18n';
import { Icon } from '../icons';

export function ComposerNoticeDialog({ onClose }: { onClose: () => void }) {
  const lines = ['Composer.Notice.Said', 'Composer.Notice.Real', 'Composer.Notice.Law'];
  return (
    <Dialog onClose={onClose} width={760} label={t('Composer.Notice.Title')} testId="ComposerNotice">
      <div className="row" style={{ gap: 16, alignItems: 'center' }}>
        <div className="notice-ico"><Icon name="grid" size={22} color="var(--violet)" /></div>
        <div className="dialog-title">{t('Composer.Notice.Title')}</div>
      </div>
      <div style={{ marginTop: 18 }}>
        {lines.map(key => (
          <div key={key} className="row notice-line">
            <Icon name="alert" size={18} color="var(--warning)" />
            <span>{t(key)}</span>
          </div>
        ))}
      </div>
      <div className="notice-marks row">
        <Icon name="check" size={18} color="var(--violet)" />
        <span data-testid="ComposerNoticeMarks">{t('Composer.Notice.Marks')}</span>
      </div>
      <div className="dialog-actions">
        <Button kind="primary" icon="check" onClick={onClose} autoFocus testId="ComposerNoticeOk">{t('Composer.Notice.Ok')}</Button>
      </div>
    </Dialog>
  );
}
