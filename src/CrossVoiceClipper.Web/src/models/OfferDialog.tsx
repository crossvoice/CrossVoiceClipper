// M1 (175 A, D245, D247): «Hay un modelo recomendado nuevo», as the Desktop's OfferRecommendedDialog, once when a tab opens Clipper on a PC
// updated with the 4B active. The active model, the recommended one and its download, that the active one keeps working until the download
// ends, the card and, where the recommended model does not fit whole on it, 172 A's note. «Descargar y usar» asks the Host here and shows a
// failure in place; «Ahora no», the ×, Escape and a click outside answer «Ahora no». «Ahora no» has the focus: a 26 GB download is never
// started by a stray Enter.
import { useState } from 'react';
import { api, ApiError } from '../api';
import { Button, Dialog, ErrorText } from '../components';
import { ErrorCodes, type ModelsDto } from '../generated/contracts';
import { errorHelp, errorTitle, t } from '../i18n';
import { Icon } from '../icons';
import type { OfferView } from './view';

export function OfferDialog({ offer, onLater, onDone }: { offer: OfferView; onLater: () => void; onDone: (models: ModelsDto) => void }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState(null as ApiError | null);

  const accept = async () => {
    setBusy(true);
    setError(null);
    try {
      onDone(await api.downloadAndUseLlm(offer.recommendedId));
    } catch (failure) {
      setBusy(false);
      setError(failure instanceof ApiError ? failure : new ApiError(ErrorCodes.Unexpected, {}, String(failure), 0));
    }
  };

  return (
    <Dialog onClose={onLater} busy={busy} width={720} label={t('Models.Offer.Title')} testId="OfferRecommended">
      <div className="row" style={{ alignItems: 'flex-start', gap: 16 }}>
        <div className="offer-ico"><Icon name="spark" size={22} color="var(--accent)" /></div>
        <div className="grow">
          <div className="dialog-title">{t('Models.Offer.Title')}</div>
          <div className="small secondary" style={{ marginTop: 4 }} data-testid="OfferSubtitle">{offer.subtitle}</div>
        </div>
        <button type="button" className="close-x" onClick={onLater} disabled={busy} title={t('Common.Close')} aria-label={t('Common.Close')} data-testid="OfferClose">
          <Icon name="close" size={18} />
        </button>
      </div>
      <dl className="offer-rows">
        <dt>{t('Models.Offer.Now')}</dt>
        <dd data-testid="OfferNow">{offer.nowValue}</dd>
        <dt>{t('Models.Offer.Recommended')}</dt>
        <dd data-testid="OfferRecommendedModel">{offer.recommendedBefore}<b>{offer.recommendedName}</b>{offer.recommendedAfter}</dd>
        <dt>{t('Models.Offer.Meanwhile')}</dt>
        <dd>{offer.meanwhileValue}</dd>
        <dt>{t('Models.Offer.Card')}</dt>
        <dd data-testid="OfferCard">{offer.card}</dd>
      </dl>
      {offer.slower && (
        <div className="md-note offer-note" data-testid="OfferSlowNote">
          <Icon name="clock" size={18} color="var(--warning)" />
          <span>{t('Models.Llm.SlowerOnThisCard')}</span>
        </div>
      )}
      {error && <div style={{ marginTop: 12 }}><ErrorText message={errorTitle(error.code, error.args) + '. ' + errorHelp(error.code, error.args)} testId="OfferError" /></div>}
      <div className="spread offer-foot">
        <span className="small secondary">{t('Models.Offer.Footer')}</span>
        <div className="row">
          <Button onClick={onLater} disabled={busy} testId="OfferLater">{t('Models.Offer.Later')}</Button>
          <Button kind="primary" icon="download" onClick={() => { void accept(); }} disabled={busy} testId="OfferAccept">{t('Models.Llm.DownloadAndUse')}</Button>
        </div>
      </div>
    </Dialog>
  );
}
