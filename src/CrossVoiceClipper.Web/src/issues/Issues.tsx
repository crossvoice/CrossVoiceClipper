// L3.7 (D170): «Incidencias», the Desktop's diagnostics window (16 A, 101 A) as a page of the shell: the filters with their counts, the
// last 7 days' events newest first, the selected event's technical details, «Abrir carpeta de registros» (the PC's file manager through
// the Host), «Copiar detalles» and «Informar en GitHub» (S11.4b), which opens the text it copies (121 B) as a dialog over the page.
// Nothing here leaves the PC. While the page shows, the errors it lists count as seen (the shell marks them).
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { api } from '../api';
import { useShell } from '../App';
import { Button } from '../components';
import { DiagnosticLevels, HostEventKinds, type DiagnosticEventDto } from '../generated/contracts';
import { t, tf, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { useConnection, useHostEvents } from '../live';
import { ReportDialog } from './ReportDialog';
import { diagnosticDetails, eventKey, eventMessage, shortTime } from './text';

type Filter = 'all' | 'error' | 'warning';
const Days = 7;

export function Issues() {
  useLanguage();
  const shell = useShell();
  const { generation } = useConnection();
  const [items, setItems] = useState<DiagnosticEventDto[] | null>(null);
  const [filter, setFilter] = useState<Filter>('all');
  const [selected, setSelected] = useState<string | null>(null);
  const [copied, setCopied] = useState(false);
  const [reporting, setReporting] = useState(false);
  const timer = useRef<number | null>(null);

  const refresh = useCallback(async () => {
    try {
      const list = await api.diagnostics();
      setItems([...list].sort((a, b) => Date.parse(b.time) - Date.parse(a.time)));
    } catch (failure) {
      shell.showError(failure);
    }
  }, [shell]);

  useEffect(() => { void refresh(); }, [refresh, generation]);
  // As the Desktop's shell: a burst of events is read once, 400 ms after the last.
  useHostEvents([HostEventKinds.DiagnosticsAdded], () => {
    if (timer.current !== null) window.clearTimeout(timer.current);
    timer.current = window.setTimeout(() => { timer.current = null; void refresh(); }, 400);
  });
  useEffect(() => () => { if (timer.current !== null) window.clearTimeout(timer.current); }, []);

  const rows = useMemo(() => (items ?? []).filter(i => filter === 'all' || i.level === filter), [items, filter]);
  // The selection stays on the same event across a refresh or a filter, else the first row.
  const current = rows.find(r => eventKey(r) === selected) ?? rows[0] ?? null;
  const details = current ? diagnosticDetails(current) : '';
  useEffect(() => { setCopied(false); }, [current ? eventKey(current) : null]);

  const count = (level: string | null) => (items ?? []).filter(i => level === null || i.level === level).length;
  const filters: [Filter, string, string][] = [
    ['all', tf('Diagnostics.All', { count: count(null) }), 'DiagnosticsAll'],
    ['error', tf('Diagnostics.Errors', { count: count(DiagnosticLevels.Error) }), 'DiagnosticsErrors'],
    ['warning', tf('Diagnostics.Warnings', { count: count(DiagnosticLevels.Warning) }), 'DiagnosticsWarnings'],
  ];

  const copy = async () => {
    if (!details) return;
    try {
      await navigator.clipboard.writeText(details);
      setCopied(true);
    } catch (failure) {
      shell.showError(failure);
    }
  };

  const openFolder = async () => {
    try { await api.reveal(await api.diagnosticsFolder()); } catch (failure) { shell.showError(failure); }
  };

  const move = (step: number) => {
    if (rows.length === 0) return;
    const index = current ? rows.indexOf(current) : -1;
    const next = rows[Math.max(0, Math.min(rows.length - 1, index + step))]!;
    setSelected(eventKey(next));
    document.getElementById('diag-' + rows.indexOf(next))?.scrollIntoView({ block: 'nearest' });
  };

  return (
    <div className="page issues" data-testid="IssuesPage">
      <div style={{ marginBottom: 14 }}>
        <h1 className="page-title">{t('Nav.Issues')}</h1>
        <p className="subtitle">{t('Settings.Diagnostics.Text')}</p>
      </div>
      <div className="segment" role="radiogroup" aria-label={t('Nav.Issues')} style={{ alignSelf: 'flex-start', marginBottom: 10 }}>
        {filters.map(([value, label, testId]) => (
          <button key={value} type="button" role="radio" aria-checked={filter === value} className={filter === value ? 'on' : ''}
            onClick={() => setFilter(value)} data-testid={testId}>{label}</button>
        ))}
      </div>
      <div className="panel issues-list" role="listbox" tabIndex={0} aria-label={t('Nav.Issues')} data-testid="DiagnosticsEvents"
        onKeyDown={e => {
          if (e.key === 'ArrowDown') { e.preventDefault(); move(1); }
          if (e.key === 'ArrowUp') { e.preventDefault(); move(-1); }
          if (e.key === 'Escape') e.preventDefault();
        }}>
        {items === null && <div className="center-fill"><span className="spinner" /></div>}
        {items !== null && rows.length === 0 && (
          <div className="center-fill secondary" data-testid="DiagnosticsEmpty">{tf('Diagnostics.Empty', { days: Days })}</div>
        )}
        {rows.map((item, index) => {
          const on = current === item;
          const color = item.level === DiagnosticLevels.Error ? 'var(--error)' : item.level === DiagnosticLevels.Warning ? 'var(--warning)' : 'var(--muted)';
          return (
            <div key={eventKey(item) + index} id={'diag-' + index} role="option" aria-selected={on} className={'issue-row' + (on ? ' on' : '')}
              onClick={() => setSelected(eventKey(item))} data-testid="DiagnosticsRow" data-code={item.code} data-level={item.level}>
              <span className="small secondary">{shortTime(item.time)}</span>
              <Icon name={item.level === DiagnosticLevels.Error || item.level === DiagnosticLevels.Warning ? 'alert' : 'info'} size={16} color={color} />
              <span className="strong ellipsis">{eventMessage(item.code, item.args)}</span>
              <span className="mono small muted">{item.code}</span>
            </div>
          );
        })}
      </div>
      <div style={{ marginTop: 10 }}>
        <span className="label">{t('Diagnostics.Details')}</span>
        <pre className="code-block issues-details" data-testid="DiagnosticsDetails">{details}</pre>
      </div>
      <div className="spread" style={{ marginTop: 12, flexWrap: 'wrap', rowGap: 8 }}>
        <span className="small muted" data-testid="DiagnosticsFooter">{tf('Diagnostics.Footer', { days: Days })}</span>
        <div className="row" style={{ flexWrap: 'wrap', rowGap: 8 }}>
          <Button kind="compact" icon="folder" onClick={() => void openFolder()} testId="DiagnosticsOpenFolder">{t('Diagnostics.OpenFolder')}</Button>
          <Button kind="compact" icon="copy" onClick={() => void copy()} disabled={!details} testId="DiagnosticsCopy">{t(copied ? 'Diagnostics.Copied' : 'Diagnostics.Copy')}</Button>
          <Button kind="compact primary" icon="external" onClick={() => setReporting(true)} testId="DiagnosticsReportGitHub">{t('Report.Open')}</Button>
        </div>
      </div>
      {reporting && <ReportDialog onClose={() => setReporting(false)} />}
    </div>
  );
}
