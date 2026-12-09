// S11.1 (112 A, D176): Ajustes' «Ver licencias» in the browser, as the Desktop's LicensesWindow: Clipper's Apache-2.0 license with its
// NOTICE, «Incluido en Clipper» and «Se descarga al primer inicio», each with «Ver texto» shown in the dialog itself, and «Copiar todo»
// (THIRD-PARTY-NOTICES.txt, from the same data).

import { useEffect, useState } from 'react';
import { api } from '../api';
import { useShell } from '../App';
import { Button, Dialog, DialogHead } from '../components';
import type { LicenseItemDto, LicensesDto } from '../generated/contracts';
import { t, tf } from '../i18n';
import { Icon } from '../icons';

type Row = { name: string; version: string; license: string; text: string };

export function licenseRows(dto: LicensesDto): { included: Row[]; downloaded: Row[] } {
  const row = (item: LicenseItemDto): Row => ({
    name: item.name,
    version: item.version ?? '—',
    license: item.license,
    text: item.text !== null ? item.notice + '\n\n' + item.text
      : item.notice + (item.url !== null ? '\n\n' + tf('Licenses.Upstream', { url: item.url }) : ''),
  });
  const clipper: Row = { name: t('App.Title'), version: dto.version, license: dto.license + ' · NOTICE', text: dto.notice + '\n\n' + dto.licenseText };
  return { included: [clipper, ...dto.included.map(row)], downloaded: dto.downloaded.map(row) };
}

export function LicensesDialog({ onClose }: { onClose: () => void }) {
  const shell = useShell();
  const [dto, setDto] = useState<LicensesDto | null>(null);
  const [open, setOpen] = useState<Row | null>(null);
  const [copied, setCopied] = useState(false);

  // Read once when the dialog opens (the list changes only with a new version of Clipper).
  useEffect(() => {
    let live = true;
    api.licenses().then(d => { if (live) setDto(d); }, failure => { if (live) { shell.showError(failure); onClose(); } });
    return () => { live = false; };
  }, []);
  useEffect(() => {
    if (!copied) return;
    const timer = window.setTimeout(() => setCopied(false), 2000);
    return () => window.clearTimeout(timer);
  }, [copied]);

  const copyAll = async () => {
    if (!dto) return;
    try {
      await navigator.clipboard.writeText(dto.notices);
      setCopied(true);
    } catch (failure) {
      shell.showError(failure);
    }
  };

  const rows = dto ? licenseRows(dto) : null;
  const table = (items: Row[], testId: string) => (
    <div className="panel licenses-list" data-testid={testId}>
      {items.map(item => (
        <div className="license-row" key={item.name}>
          <span className="strong">{item.name}</span>
          <span className="small secondary nowrap">{item.version}</span>
          <span className="small">{item.license}</span>
          <Button kind="link" onClick={() => setOpen(item)} title={item.name}>{t('Licenses.ViewText')}</Button>
        </div>
      ))}
    </div>
  );

  return (
    <Dialog onClose={onClose} width={1180} label={t('Licenses.Title')} testId="LicensesDialog">
      <DialogHead title={t('Licenses.Title')} onClose={onClose} />
      <div className="spread" style={{ marginTop: 2 }}>
        <div className="small secondary">{tf('Licenses.Subtitle', { license: 'Apache 2.0' })}</div>
        <Button kind="compact" icon="copy" onClick={() => void copyAll()} disabled={!dto} testId="LicensesCopyAll">
          {t(copied ? 'Diagnostics.Copied' : 'Licenses.CopyAll')}
        </Button>
      </div>
      {open ? (
        <div className="licenses-text-view">
          <div className="row" style={{ gap: 14, margin: '14px 0 10px' }}>
            <Button kind="link" onClick={() => setOpen(null)} testId="LicensesBack"><Icon name="back" size={14} /> {t('Licenses.Back')}</Button>
            <span className="strong">{open.name}</span>
          </div>
          <pre className="panel licenses-text" data-testid="LicensesText">{open.text}</pre>
        </div>
      ) : rows && (
        <div className="licenses-columns">
          <div><div className="group-title">{t('Licenses.Included')}</div>{table(rows.included, 'LicensesIncluded')}</div>
          <div><div className="group-title">{t('Licenses.Downloaded')}</div>{table(rows.downloaded, 'LicensesDownloaded')}</div>
        </div>
      )}
      <div className="dialog-actions"><Button onClick={onClose}>{t('Common.Close')}</Button></div>
    </Dialog>
  );
}
