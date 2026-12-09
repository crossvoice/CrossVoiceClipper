// L3.7 (D170): the report form, the Desktop's ReportWindow and ReportViewModel (102 B, D138), as a dialog over «Incidencias»: what the
// user writes on the left and, always on the right, everything else the report carries, gathered by the Host as a draft with names and
// paths replaced. «Enviar informe» sends that draft as shown, and nothing sends it by itself (D33). Closing with something written asks
// first (point 8), inside Clipper with the Desktop's question and, for the browser tab, with the browser's own leave warning; nothing
// closes it while a report is being sent. The privacy notice and the sent reports open as small dialogs over it.
import { useCallback, useEffect, useMemo, useRef, useState, type KeyboardEvent, type ReactNode } from 'react';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { Button, Dialog, DialogHead } from '../components';
import { useConfirm } from '../confirm';
import { bytes, dateAndTime, gpuMemory } from '../display';
import {
  DiagnosticLevels, ErrorCodes, ReportCatalog, ReportCatalogSuggestionAreas, ReportCatalogTechnicalAreas, ReportCatalogTokenKinds,
  type ReportEventDto, type ReportPreviewDto, type ReportSentDto,
} from '../generated/contracts';
import { errorHelp, errorTitle, language, number, t, tf, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { eventHelpIn, eventMessage, eventTitleIn, reportDetails, reportTime } from './text';

type ReportType = typeof ReportCatalog.Technical | typeof ReportCatalog.Suggestion;

// The service checks the email as Overlay's does (the Desktop's ContactInvalid).
const EmailPattern = /^[A-Za-z0-9.!#$%&'*+/=?^_`{|}~-]+@[A-Za-z0-9](?:[A-Za-z0-9.-]{0,251}[A-Za-z0-9])?\.[A-Za-z]{2,63}$/;

/** A text whose replaced names («‹archivo 3›») show in the accent color, as the Desktop's TokenText marks them. */
export function Tokens({ text }: { text: string }) {
  const parts: ReactNode[] = [];
  let rest = text;
  let key = 0;
  for (;;) {
    const open = rest.indexOf('‹');
    const close = open < 0 ? -1 : rest.indexOf('›', open);
    if (open < 0 || close < 0) { parts.push(rest); break; }
    if (open > 0) parts.push(rest.slice(0, open));
    parts.push(<span key={key++} className="token" data-testid="ReportToken">{rest.slice(open, close + 1)}</span>);
    rest = rest.slice(close + 1);
  }
  return <>{parts}</>;
}

const keepEscape = (e: KeyboardEvent) => { if (e.key === 'Escape') e.preventDefault(); };

export function ReportDialog({ onClose }: { onClose: () => void }) {
  useLanguage();
  const shell = useShell();
  const [type, setType] = useState<ReportType>(ReportCatalog.Technical);
  const [area, setArea] = useState('');
  const [text, setText] = useState('');
  const [contact, setContact] = useState('');
  const [preview, setPreview] = useState<ReportPreviewDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [selected, setSelected] = useState(0);
  const [sending, setSending] = useState(false);
  const [sent, setSent] = useState<ReportSentDto | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [sentCount, setSentCount] = useState(0);
  const [notice, setNotice] = useState(false);
  const [sentList, setSentList] = useState<ReportSentDto[] | null>(null);
  const [confirm, ask] = useConfirm();

  const areas = type === ReportCatalog.Technical ? ReportCatalogTechnicalAreas : ReportCatalogSuggestionAreas;
  const trimmedContact = contact.trim();
  const contactInvalid = trimmedContact.length > 0 && !EmailPattern.test(trimmedContact);
  const tooLong = text.length > ReportCatalog.MaxText;
  const hasText = text.trim().length > 0 || trimmedContact.length > 0;
  const canEdit = !sending && sent === null;
  const canReload = preview === null && !loading && !sending;
  const canSend = !sending && sent === null && preview !== null && !loading && text.trim().length > 0 && !tooLong && area !== '' && !contactInvalid;

  /** Gathers the draft: what the report will carry besides what the user writes. */
  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const words = Object.fromEntries(ReportCatalogTokenKinds.map(k => [k, t('Report.Token.' + k)]));
      const draft = await api.previewReport({ language: language(), words });
      setPreview(draft);
      setSelected(0);
      setSentCount((await api.sentReports()).length);
    } catch (failure) {
      setPreview(null);
      setError(failure instanceof ApiError ? failure : new ApiError(ErrorCodes.Unexpected, {}, String(failure), 0));
    } finally {
      setLoading(false);
    }
  }, []);
  useEffect(() => { void load(); }, [load]);

  // A change after a failed send starts over: the error belonged to what was sent. A draft that could not be gathered keeps its error.
  const changed = () => { if (error && preview) setError(null); };

  const send = async () => {
    if (!canSend || !preview) return;
    setSending(true);
    setError(null);
    try {
      // The reader of the report gets each event's text in English (D138 point 3).
      const texts = preview.events.map(e => ({ title: eventTitleIn(e.code, e.args, 'en'), help: eventHelpIn(e.code, e.args, 'en') }));
      const result = await api.sendReport({ draftId: preview.draftId, type, area, text, contact: trimmedContact.length === 0 ? null : trimmedContact, texts });
      setSent(result);
      setSentCount(c => c + 1);
    } catch (failure) {
      const apiError = failure instanceof ApiError ? failure : new ApiError(ErrorCodes.Unexpected, {}, String(failure), 0);
      // A draft the Host no longer has (a restarted Host) is gathered again, so «Reintentar» can send it; the message stays.
      if (apiError.code === ErrorCodes.ReportDraftExpired) await load();
      setError(apiError);
    } finally {
      setSending(false);
    }
  };

  // Closing with something written asks first; a sent report or an empty form closes at once; nothing closes while sending.
  const state = useRef({ sending, sent, hasText });
  state.current = { sending, sent, hasText };
  const askDiscard = useCallback(async () => {
    const now = state.current;
    if (now.sending) return false;
    if (now.sent || !now.hasText) return true;
    return ask({
      caption: t('Report.Discard.Caption'), question: t('Report.Discard.Question'), consequence: t('Report.Discard.Consequence'),
      action: t('Report.Discard.Action'), danger: true, run: async () => {}, keep: t('Report.Discard.Keep'),
    });
  }, [ask]);
  const close = useCallback(async () => { if (await askDiscard()) onClose(); }, [askDiscard, onClose]);
  // Another page of Clipper asks the same; closing or reloading the browser tab gets the browser's own warning (D164).
  useEffect(() => {
    shell.setLeaveGuard(askDiscard);
    return () => shell.setLeaveGuard(null);
  }, [shell, askDiscard]);
  const guarded = hasText && sent === null;
  useEffect(() => {
    if (!guarded && !sending) return;
    const warn = (e: BeforeUnloadEvent) => { e.preventDefault(); e.returnValue = ''; };
    window.addEventListener('beforeunload', warn);
    return () => window.removeEventListener('beforeunload', warn);
  }, [guarded, sending]);

  const system = preview?.system;
  const clipperText = system ? system.clipperVersion + ' · ' + t('Lang.' + system.language) : '';
  const gpuText = !system ? '' : system.gpuName === null ? t('Report.NoGpu')
    : [system.gpuName, system.gpuMemoryBytes !== null ? gpuMemory(system.gpuMemoryBytes) : null, system.gpuDriver ? tf('Report.Driver', { version: system.gpuDriver }) : null]
      .filter(Boolean).join(' · ');
  const eventsTitle = preview ? tf('Report.Events.Title', { count: number(preview.events.length) })
    : t(loading ? 'Report.Events.Title.Loading' : 'Report.Events.Title.Failed');
  const eventsNote = preview && preview.errors + preview.warnings > preview.events.length
    ? tf('Report.Events.Newest', { count: number(preview.events.length), total: number(preview.errors + preview.warnings) }) : null;
  // About how much the report weighs, as the mockup shows («≈ 6 KB»).
  const sizeText = useMemo(() => preview ? tf('Report.Size', { size: bytes(new TextEncoder().encode(JSON.stringify(preview)).length + new TextEncoder().encode(text).length) }) : '',
    [preview, text]);
  const event: ReportEventDto | null = preview?.events[selected] ?? null;
  const errorText = error ? errorTitle(error.code, error.args) + ' ' + errorHelp(error.code, error.args) : '';
  const errorStatus = error?.args.status ? tf('Report.ErrorStatus', { status: error.args.status }) : null;
  const isLimit = error?.code === ErrorCodes.ReportLimit;

  const moveEvent = (step: number) => {
    if (!preview || preview.events.length === 0) return;
    const next = Math.max(0, Math.min(preview.events.length - 1, selected + step));
    setSelected(next);
    document.getElementById('report-event-' + next)?.scrollIntoView({ block: 'nearest' });
  };

  const showSent = async () => {
    try { setSentList(await api.sentReports()); } catch { setSentList([]); }
  };

  return (
    <Dialog onClose={() => void close()} busy={sending} width={1200} label={t('Report.Title')} testId="ReportDialog">
      <div className="report-grid">
        {/* What the user writes */}
        <fieldset className="report-form" disabled={!canEdit}>
          <div className="spread" style={{ alignItems: 'flex-start' }}>
            <div>
              <div className="dialog-title">{t('Report.Title')}</div>
              <p className="secondary" style={{ margin: '4px 0 16px' }}>{t('Report.Intro')}</p>
            </div>
          </div>
          <div className="report-type-row">
            <div>
              <span className="label">{t('Report.Type')}</span>
              <div className="segment" role="radiogroup" aria-label={t('Report.Type')}>
                {([[ReportCatalog.Technical, 'wrench', 'ReportTechnical'], [ReportCatalog.Suggestion, 'bulb', 'ReportSuggestion']] as const).map(([value, icon, testId]) => (
                  <button key={value} type="button" role="radio" aria-checked={type === value} className={type === value ? 'on' : ''}
                    onClick={() => { if (type !== value) { setType(value); setArea(''); changed(); } }} data-testid={testId}>
                    <span className="row" style={{ gap: 7 }}><Icon name={icon} size={14} />{t('Report.Type.' + value)}</span>
                  </button>
                ))}
              </div>
            </div>
            <label style={{ minWidth: 0 }}>
              <span className="label">{t('Report.Area')}</span>
              <select className="field" value={area} onChange={e => { setArea(e.target.value); changed(); }} onKeyDown={keepEscape} data-testid="ReportArea">
                <option value="" disabled hidden />
                {areas.map(a => <option key={a} value={a}>{t('Report.Area.' + a)}</option>)}
              </select>
              {area === '' && <div className="small muted" style={{ marginTop: 4 }}>{t('Report.AreaHint')}</div>}
            </label>
          </div>
          <label style={{ display: 'block', marginTop: 14 }}>
            <span className="label">{t('Report.What')}</span>
            <textarea className="field report-text" value={text} onChange={e => { setText(e.target.value); changed(); }} onKeyDown={keepEscape} data-testid="ReportText" />
          </label>
          <div className={'small ' + (tooLong ? 'error-text' : 'muted')} style={{ textAlign: 'right', marginTop: 4 }} data-testid="ReportCounter">
            {tf('Report.Counter', { count: number(text.length), max: number(ReportCatalog.MaxText) })}
          </div>
          <label style={{ display: 'block', marginTop: 6 }}>
            <span className="label">{t('Report.Contact')}</span>
            <input className={'field' + (contactInvalid ? ' invalid' : '')} value={contact} placeholder={t('Report.ContactPlaceholder')}
              onChange={e => { setContact(e.target.value); changed(); }} onKeyDown={keepEscape} data-testid="ReportContact" />
          </label>
          {contactInvalid && <div className="error-text" style={{ marginTop: 5 }} data-testid="ReportContactInvalid">{t('Report.ContactInvalid')}</div>}
          <div className="small muted" style={{ marginTop: 5, lineHeight: 1.45 }}>{t('Report.ContactHint')}</div>
        </fieldset>

        {/* What the report carries */}
        <div className="panel report-goes" data-testid="ReportGoes">
          <div className="spread">
            <span className="subhead" style={{ fontSize: 17 }}>{t('Report.WhatGoes')}</span>
            <span className="small muted" data-testid="ReportSize">{sizeText}</span>
          </div>
          <div className="report-facts">
            <span className="small secondary">{t('Report.Clipper')}</span><span className="small" data-testid="ReportClipper">{clipperText}</span>
            <span className="small secondary">{t(shell.platform === 'linux' ? 'Report.Linux' : 'Report.Windows')}</span>
            <span className="small ellipsis" data-testid="ReportSystem">{system?.operatingSystem ?? ''}</span>
            <span className="small secondary">{t('Report.Gpu')}</span><span className="small ellipsis" data-testid="ReportGpu">{gpuText}</span>
          </div>
          <div style={{ margin: '12px 0 4px' }}>
            <span className="label" style={{ marginBottom: 0 }} data-testid="ReportEventsTitle">{eventsTitle}</span>
            {eventsNote && <div className="small muted">{eventsNote}</div>}
          </div>
          <div className="report-events" role="listbox" tabIndex={0} aria-label={eventsTitle} data-testid="ReportEvents"
            onKeyDown={e => {
              if (e.key === 'ArrowDown') { e.preventDefault(); moveEvent(1); }
              if (e.key === 'ArrowUp') { e.preventDefault(); moveEvent(-1); }
            }}>
            {loading && !preview && <div className="center-fill"><span className="spinner" /></div>}
            {preview && preview.events.length === 0 && <div className="center-fill secondary" data-testid="ReportNoEvents">{t('Report.Events.None')}</div>}
            {preview?.events.map((item, index) => (
              <div key={index} id={'report-event-' + index} role="option" aria-selected={index === selected} className={'issue-row report' + (index === selected ? ' on' : '')}
                onClick={() => setSelected(index)} data-testid="ReportEventRow" data-code={item.code}>
                <span className="small secondary">{reportTime(item.time)}</span>
                <Icon name="alert" size={15} color={item.level === DiagnosticLevels.Error ? 'var(--error)' : 'var(--warning)'} />
                <span className="strong ellipsis" style={{ fontSize: 13 }}><Tokens text={eventMessage(item.code, item.args)} /></span>
                <span className="mono muted" style={{ fontSize: 11 }}>{item.code}</span>
              </div>
            ))}
          </div>
          {event && <pre className="code-block report-details" data-testid="ReportEventDetails"><Tokens text={reportDetails(event)} /></pre>}
          <div className="row" style={{ marginTop: 10, alignItems: 'flex-start', gap: 8 }}>
            <Icon name="shield" size={15} color="var(--active)" />
            <span className="small secondary" style={{ lineHeight: 1.45 }}>{t('Report.Never')}</span>
          </div>
        </div>
      </div>

      {/* Consent, a failed send, or the sent report */}
      <div style={{ marginTop: 14 }}>
        {sent ? (
          <div className="banner info" role="status" data-testid="ReportSent">
            <Icon name="check" size={18} color="var(--active)" />
            <div className="grow">
              <div className="t" data-testid="ReportSentTitle">{sent.reference ? tf('Report.Sent.Title', { reference: sent.reference }) : t('Report.Sent.TitleNoReference')}</div>
              <div className="s">{t('Report.Sent.Text')}</div>
            </div>
          </div>
        ) : error ? (
          <div className={'banner ' + (isLimit ? 'warn' : 'err')} role="alert" data-testid="ReportError">
            <Icon name="alert" size={16} color={isLimit ? 'var(--warning)' : 'var(--error)'} />
            <div className="grow">
              <div style={{ fontSize: 13 }}>{errorText}</div>
              <div className="small secondary" style={{ marginTop: 3 }}>{t('Report.TextKept')}</div>
            </div>
            {errorStatus && <span className="mono small muted" style={{ alignSelf: 'flex-end' }} data-testid="ReportErrorStatus">{errorStatus}</span>}
          </div>
        ) : (
          <div className="report-consent">
            <Icon name="info" size={15} color="var(--secondary)" />
            <span className="secondary" style={{ fontSize: 13 }}>{t('Report.Consent')}</span>
            <button type="button" className="btn link" style={{ fontSize: 13 }} onClick={() => setNotice(true)} data-testid="ReportNotice">{t('Report.NoticeLink')}</button>
          </div>
        )}
      </div>

      {/* Footer */}
      <div className="spread" style={{ marginTop: 14 }}>
        <button type="button" className="btn link" onClick={() => void showSent()} data-testid="ReportSentList">
          <Icon name="layers" size={14} />{tf('Report.SentLink', { count: number(sentCount) })}
        </button>
        <div className="row">
          <Button onClick={() => void close()} disabled={sending} testId="ReportClose">{t(sent ? 'Common.Close' : 'Common.Cancel')}</Button>
          {!sent && (
            <Button kind="primary" icon={sending ? undefined : 'send'} onClick={() => void (preview === null ? load() : send())} disabled={!(canSend || canReload)} testId="ReportSend">
              {t(sending ? 'Report.Sending' : error ? 'Report.Retry' : 'Report.Send')}
            </Button>
          )}
        </div>
      </div>

      {notice && (
        <Dialog onClose={() => setNotice(false)} width={620} label={t('Report.Notice.Title')} testId="ReportNoticeDialog">
          <DialogHead title={t('Report.Notice.Title')} onClose={() => setNotice(false)} />
          <p className="secondary" style={{ marginTop: 10, lineHeight: 1.55 }} data-testid="ReportNoticeText">{t('Report.Notice.Text')}</p>
          <div className="dialog-actions"><Button onClick={() => setNotice(false)} autoFocus>{t('Common.Close')}</Button></div>
        </Dialog>
      )}
      {sentList && (
        <Dialog onClose={() => setSentList(null)} width={680} label={t('Report.SentList.Title')} testId="SentReportsDialog">
          <DialogHead title={t('Report.SentList.Title')} onClose={() => setSentList(null)} />
          {sentList.length === 0 ? (
            <p className="secondary" style={{ marginTop: 12 }} data-testid="SentReportsEmpty">{t('Report.SentList.Empty')}</p>
          ) : (
            <div className="panel sent-reports" data-testid="SentReportsList">
              {sentList.map((r, i) => (
                <div key={i} className="sent-report" data-testid="SentReportRow">
                  <span className="small secondary">{dateAndTime(r.sentUtc)}</span>
                  <div style={{ minWidth: 0 }}>
                    <div style={{ fontSize: 13 }}>{t('Report.Type.' + r.type) + ' · ' + t('Report.Area.' + r.area)}</div>
                    <div className="small muted ellipsis">«{r.excerpt}»</div>
                  </div>
                  <span className="mono small">{r.reference ?? '—'}</span>
                </div>
              ))}
            </div>
          )}
          <p className="small muted" style={{ marginTop: 10, lineHeight: 1.45 }}>{t('Report.SentList.Note')}</p>
          <div className="dialog-actions"><Button onClick={() => setSentList(null)} autoFocus>{t('Common.Close')}</Button></div>
        </Dialog>
      )}
      {confirm}
    </Dialog>
  );
}
