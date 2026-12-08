// Screen 22 B: the first start, step 2 of 2, as the Desktop's FirstStartModelsView. The download starts when the step appears and
// goes on in the background; «Continuar» works at once (D65) and «Atrás» goes back to step 1. Problems follow 23 A: a banner for
// the whole download, the row's state for one model.
import { useEffect } from 'react';
import { useShell } from '../App';
import { Button, Pill } from '../components';
import { t, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { ModelsBanner, ToneBar } from '../models/parts';
import { retryModels, startModelsIfNeeded, useModels, type Report } from '../models/state';
import { modelsView, type RowView } from '../models/view';

export function FirstStartModels() {
  useLanguage();
  const shell = useShell();
  const view = modelsView(useModels());
  const report: Report = shell.showError;

  // After a problem, this step retries by itself (the Models page leaves that to «Reintentar»).
  useEffect(() => { void startModelsIfNeeded(true, report); }, [report]);

  return (
    <div className="md-fs-wrap">
      <div className="panel md-fs" data-testid="FirstStartModels">
        <div className="spread">
          <div className="eyebrow accent">{t('FirstStart.Models.Eyebrow')}</div>
          <div className="progress-steps"><i className="on" /><i className="on" /></div>
        </div>
        <h1 className="welcome-title">{t('FirstStart.Models.Title')}</h1>
        <p className="subtitle">{t('FirstStart.Models.Subtitle')}</p>

        {view.banner && <div style={{ marginTop: 14 }}><ModelsBanner banner={view.banner} busy={view.busy} /></div>}

        {view.loaded && (
          <div>
            <div className="spread md-fs-gpu">
              <div className="row" style={{ minWidth: 0 }}>
                <Icon name="gpu" size={22} color={view.gpuCompatible ? 'var(--accent)' : 'var(--error)'} />
                <span className="nowrap" data-testid="FirstStartGpu">
                  {view.gpuName}{' · '}<span style={{ color: view.gpuCompatible ? 'var(--active)' : 'var(--error)' }}>{view.gpuStateText}</span>
                </span>
              </div>
              <div className="row small secondary nowrap" style={{ gap: 0 }}>
                <span style={{ marginRight: 16 }}>{view.totalsText}</span>
                <Icon name="drive" size={14} color="var(--secondary)" />
                <span style={{ marginLeft: 6 }}>{view.driveText}</span>
              </div>
            </div>

            <div className="md-table md-table-head small secondary">
              <span>{t('FirstStart.Models.Column.Download')}</span>
              <span>{t('FirstStart.Models.Column.Size')}</span>
              <span>{t('FirstStart.Models.Column.Progress')}</span>
              <span>{t('FirstStart.Models.Column.State')}</span>
            </div>
            <div data-testid="FirstStartModelRows">
              {view.rows.map(row => <DownloadRow key={row.key} row={row} busy={view.busy} report={report} />)}
            </div>
            <div className="small secondary" style={{ marginTop: 12 }} data-testid="FirstStartProgress">{view.progressLine}</div>

            {view.showFirstStartInfo && (
              <div className="panel raised row md-fs-info">
                <Icon name="info" size={18} color="var(--accent)" />
                <div className="small secondary">{view.infoBefore}<b>{t('Nav.Models')}</b>{view.infoAfter}</div>
              </div>
            )}
          </div>
        )}

        <div className="spread" style={{ marginTop: 20 }}>
          <span className="small muted">{view.firstStartHint}</span>
          <div className="row">
            <Button onClick={shell.showFirstStart} testId="FirstStartBack">{t('FirstStart.Back')}</Button>
            <Button kind="primary" icon="arrow" onClick={shell.showProjects} autoFocus testId="FirstStartModelsContinue">{t('FirstStart.Continue')}</Button>
          </div>
        </div>
      </div>
    </div>
  );
}

/** One line of the download: the engine, the tools, an audio model or the active language model. */
function DownloadRow({ row, busy, report }: { row: RowView; busy: boolean; report: Report }) {
  const retry = () => { void retryModels(report); };
  return (
    <div className="md-table md-row">
      <div style={{ minWidth: 0, marginRight: 12 }}>
        <div className="row">
          <Icon name={row.icon} color="var(--accent)" />
          <span className="strong nowrap">{row.title}</span>
        </div>
        {row.failed
          ? <div className="error-text md-row-text" title={row.reasonHelp}>{row.reason}</div>
          : <div className="small secondary md-row-text">{row.description}</div>}
      </div>
      <span className="nowrap" style={{ fontSize: 13 }}>{row.sizeText}</span>
      <div style={{ marginRight: 26 }}><ToneBar value={row.progress} tone={row.barTone} /></div>
      <div className="row" style={{ gap: 8 }}>
        {row.stateIsPill ? <Pill kind={row.tone}>{row.stateText}</Pill> : <span className="small secondary nowrap">{row.stateText}</span>}
        {row.failed && <Button kind="compact" icon="refresh" onClick={retry} disabled={busy}>{t('Banner.Retry')}</Button>}
      </div>
    </div>
  );
}
