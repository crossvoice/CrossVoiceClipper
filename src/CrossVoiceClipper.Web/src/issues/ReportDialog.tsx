// S11.4b (D197, D199 121 B): «Informar en GitHub», the Desktop's ReportWindow as a dialog over «Incidencias». The Host gathers the
// diagnostics with names and paths replaced; the dialog shows the exact English text that «Copiar» and «Copiar y abrir GitHub» put on
// the clipboard. «Copiar y abrir GitHub» opens a new issue in another browser tab, with no data in its address, and closes the dialog.
// When the clipboard fails, the text stays to be selected and GitHub is not opened. Clipper sends nothing.
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { api, ApiError } from '../api';
import { Button, Dialog } from '../components';
import { bytes } from '../display';
import { ErrorCodes, ReportCatalog, ReportCatalogTokenKinds, type ReportPreviewDto } from '../generated/contracts';
import { errorHelp, errorTitle, language, number, t, tf, tfIn, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { eventTitleIn, issueText } from './text';

export function ReportDialog({ onClose }: { onClose: () => void }) {
  useLanguage();
  const [preview, setPreview] = useState<ReportPreviewDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<ApiError | null>(null);
  const [copied, setCopied] = useState(false);
  const [copyFailed, setCopyFailed] = useState(false);
  const area = useRef<HTMLPreElement>(null);
  const timer = useRef<number | null>(null);

  /** Gathers the diagnostics, with the replaced words in English like the rest of the text. */
  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const words = Object.fromEntries(ReportCatalogTokenKinds.map(k => [k, tfIn('Report.Token.' + k, 'en')]));
      setPreview(await api.previewReport({ language: language(), words }));
    } catch (failure) {
      setPreview(null);
      setError(failure instanceof ApiError ? failure : new ApiError(ErrorCodes.Unexpected, {}, String(failure), 0));
    } finally {
      setLoading(false);
    }
  }, []);
  useEffect(() => { void load(); }, [load]);
  useEffect(() => () => { if (timer.current !== null) window.clearTimeout(timer.current); }, []);

  const text = useMemo(() => (preview ? issueText(preview, e => eventTitleIn(e.code, e.args, 'en')) : ''), [preview]);
  const canCopy = !loading && preview !== null && text.length > 0;
  const summary = preview ? tf('Report.Summary', { count: number(preview.errors + preview.warnings), size: bytes(new TextEncoder().encode(text).length) }) : '';

  const copy = async () => {
    if (!canCopy) return false;
    try {
      await navigator.clipboard.writeText(text);
      setCopyFailed(false);
      return true;
    } catch {
      setCopyFailed(true);
      // The text stays to be selected and copied by hand (sheet 122 case 4).
      const range = document.createRange();
      if (area.current) {
        range.selectNodeContents(area.current);
        const selection = window.getSelection();
        selection?.removeAllRanges();
        selection?.addRange(range);
      }
      return false;
    }
  };

  const copyOnly = async () => {
    if (!(await copy())) return;
    setCopied(true);
    if (timer.current !== null) window.clearTimeout(timer.current);
    timer.current = window.setTimeout(() => { timer.current = null; setCopied(false); }, 2000);
  };

  const copyAndOpen = async () => {
    if (!(await copy())) return;
    window.open(ReportCatalog.IssueAddress, '_blank', 'noopener,noreferrer');
    onClose();
  };

  return (
    <Dialog onClose={onClose} width={960} label={t('Report.Title')} testId="ReportDialog">
      <div className="dialog-title">{t('Report.Title')}</div>
      <p className="secondary" style={{ margin: '4px 0 14px' }}>{t('Report.Intro')}</p>
      <div className="spread" style={{ marginBottom: 8 }}>
        <span className="secondary" style={{ fontSize: 13 }}>{t('Report.WhatGoes')}</span>
        <span className="small muted" data-testid="ReportSummary">{summary}</span>
      </div>
      {loading && !preview ? (
        <div className="code-block report-text center-fill" style={{ whiteSpace: 'normal' }}><span className="spinner" /><span className="secondary">{t('Report.Events.Title.Loading')}</span></div>
      ) : (
        <pre className="code-block report-text" ref={area} tabIndex={0} data-testid="ReportText">{text}</pre>
      )}
      {error && (
        <div className="banner err" role="alert" style={{ marginTop: 12 }} data-testid="ReportError">
          <Icon name="alert" size={16} color="var(--error)" />
          <div className="grow" style={{ fontSize: 13 }}>{errorTitle(error.code, error.args) + ' ' + errorHelp(error.code, error.args)}</div>
          <Button kind="compact" onClick={() => void load()} testId="ReportRetry">{t('Report.Retry')}</Button>
        </div>
      )}
      {copyFailed && (
        <div className="banner err" role="alert" style={{ marginTop: 12 }} data-testid="ReportCopyFailed">
          <Icon name="alert" size={16} color="var(--error)" />
          <div className="grow" style={{ fontSize: 13 }}>{t('Report.CopyFailed')}</div>
        </div>
      )}
      <div className="row" style={{ marginTop: 14, alignItems: 'flex-start', gap: 8 }}>
        <Icon name="shield" size={15} color="var(--active)" />
        <span className="small secondary" style={{ lineHeight: 1.45 }}>{t('Report.Never')}</span>
      </div>
      <div className="report-public">
        <Icon name="info" size={15} color="var(--warning)" />
        <span className="secondary" style={{ fontSize: 13 }} data-testid="ReportPublic">{t('Report.Public')}</span>
      </div>
      <div className="dialog-actions">
        <Button onClick={onClose} testId="ReportClose">{t('Common.Cancel')}</Button>
        <Button icon={copied ? 'check' : 'copy'} onClick={() => void copyOnly()} disabled={!canCopy} testId="ReportCopy">{t(copied ? 'Report.Copied' : 'Report.Copy')}</Button>
        <Button kind="primary" icon="external" onClick={() => void copyAndOpen()} disabled={!canCopy} testId="ReportCopyOpen">{t('Report.CopyOpen')}</Button>
      </div>
    </Dialog>
  );
}
