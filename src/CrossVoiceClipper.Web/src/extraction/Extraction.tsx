// L3.4: the project's «Extracción» tab (S5, screen 61 A with the 61 sheet, D105, D162), the Desktop's ExtractionView and its view
// models one to one. Before «Extraer»: what will be extracted, why it cannot start yet and «Antes de empezar» with each recognized
// character's learning; once started: four totals and one row per file with its stages Preparar, Clasificar, Limpiar ruido and
// Publicar, «Reintentar» and «Volver a extraer», and the «Modelo local» box (the prototype's model console) on the file being
// extracted. The list follows the running file until the user scrolls it, and the box follows the newest response unless the user
// scrolled up (S7, my note on s5.1). Pausar, Reanudar, «Reintentar las N fuentes» and Cancelar live in the project's hero
// (ExtractionHeroButtons), shared by every tab. «Ver en la Biblioteca», held back in L3.4 (D162 point 3), came there
// with the Library in L3.5 (D164).
import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import { api } from '../api';
import { useShell } from '../App';
import { Button, ErrorText, Pill } from '../components';
import { useConfirm } from '../confirm';
import { initials } from '../display';
import type { ExtractionDto, ExtractionItemDto } from '../generated/contracts';
import { errorHelp, number, plural, t, tf, useLanguage } from '../i18n';
import { Icon, type IconName } from '../icons';
import { voiceError } from '../voices/text';
import { cancelConsequence, derive, type ProjectExtraction } from './model';
import { activity, consoleText, estimate, failedCode, isActiveRow, names, rightText, stages, stageText, timeLeft } from './text';

/** From 80 % a character reads «Lista», under it «Aún aprendiendo» (D93). */
const ReadyLearning = 0.8;

type Blocked = 'noPrepared' | 'noVoices' | string;

function blockedKeys(blocked: Blocked): { title: string; text: string; action: string; error: boolean } {
  const name = blocked === 'noPrepared' ? 'NoPrepared' : blocked === 'noVoices' ? 'NoVoices' : blocked === 'noGpu' ? 'NoGpu'
    : blocked === 'llmUnsupported' ? 'LlmUnsupported' : blocked === 'llmMemory' ? 'LlmMemory' : blocked === 'llmFailed' ? 'LlmFailed' : 'NoModels';
  return {
    title: `Extraction.Blocked.${name}.Title`,
    text: `Extraction.Blocked.${name}.Text`,
    action: blocked === 'noPrepared' ? 'Extraction.Blocked.ShowSources' : blocked === 'noVoices' ? 'Extraction.Blocked.ShowVoices' : 'Extraction.Blocked.ShowModels',
    // Case 9: no compatible graphics card is an error, and so is a language model that did not load (s8.1).
    error: blocked === 'noGpu' || blocked === 'llmUnsupported' || blocked === 'llmMemory' || blocked === 'llmFailed',
  };
}

type Navigation = { onShowSources: () => void; onShowVoices: () => void };

function BlockedBanner({ data, nav }: { data: ExtractionDto; nav: Navigation }) {
  const shell = useShell();
  if (data.blocked === null) return null;
  const keys = blockedKeys(data.blocked);
  const go = () => {
    if (data.blocked === 'noPrepared') nav.onShowSources();
    else if (data.blocked === 'noVoices') nav.onShowVoices();
    else shell.showModels();
  };
  return (
    <div className={'banner ' + (keys.error ? 'err' : 'warn') + ' extraction-blocked'} role={keys.error ? 'alert' : 'status'} data-testid="ExtractionBlocked" data-reason={data.blocked}>
      <Icon name="alert" size={18} color={keys.error ? 'var(--error)' : 'var(--warning)'} />
      <div className="grow">
        <div className="t">{t(keys.title)}</div>
        <div className="s">{t(keys.text)}</div>
      </div>
      <Button kind="compact" onClick={go} testId="ExtractionBlockedAction">{t(keys.action)}</Button>
    </div>
  );
}

function Line({ icon, color, title, text, testId }: { icon: IconName; color: string; title: string; text: string; testId?: string }) {
  return (
    <div className="extraction-line">
      <Icon name={icon} size={18} color={color} />
      <div className="grow">
        <div className="strong" data-testid={testId}>{title}</div>
        {text && <div className="small secondary" style={{ marginTop: 2 }}>{text}</div>}
      </div>
    </div>
  );
}

/** Before «Extraer» (61, shared, with the 61 sheet's cases 1 and 9). */
function Before({ projectId, projectName, templateName, extraction, nav }: {
  projectId: string; projectName: string; templateName: string | null; extraction: ProjectExtraction; nav: Navigation;
}) {
  const data = extraction.data!;
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<{ message: string; at: ExtractionDto | null } | null>(null);
  // A read after the error clears it (the Desktop's review 6).
  useEffect(() => { if (error && error.at !== data) setError(null); }, [data, error]);
  const canStart = data.canStart && data.run === 'Stopped';

  const prepared = data.items.filter(i => i.stage !== 'Preparing').map(i => i.name);
  const preparing = data.items.filter(i => i.stage === 'Preparing').map(i => i.name);
  const preparedParts: string[] = [];
  if (prepared.length > 0) preparedParts.push(tf('Extraction.Prepared.List', { names: names(prepared) }));
  if (preparing.length > 0) preparedParts.push(plural('Extraction.Preparing', preparing.length, { names: names(preparing) }));
  // The banner of the 61 sheet already says it when nothing is prepared.
  if (preparedParts.length === 0 && data.blocked !== 'noPrepared') preparedParts.push(t('Extraction.Prepared.NoneText'));

  const recognized = data.voices.filter(v => v.recognized);
  const missing = data.voices.filter(v => !v.recognized).map(v => v.name);
  const voiceParts: string[] = [];
  if (recognized.length > 0) voiceParts.push(tf('Extraction.Prepared.List', { names: names(recognized.map(v => v.name)) }));
  if (missing.length > 0) voiceParts.push(plural('Extraction.Voices.Missing', missing.length, { names: names(missing) }));
  if (recognized.length === 0 && data.blocked !== 'noVoices') voiceParts.push(t('Extraction.Voices.NoneText'));

  const start = async () => {
    if (busy) return;
    setBusy(true);
    setError(null);
    try {
      extraction.applyCommand(await api.startExtraction(projectId));
    } catch (failure) {
      // The state that refused it shows first; a read after this one clears the error (review of L3.4: when that read fails too, the
      // data already shown is the one the error belongs to).
      let at: ExtractionDto | null = extraction.data;
      try { at = await api.extraction(projectId); extraction.applyCommand(at); } catch { /* the error says enough */ }
      setError({ message: voiceError(failure), at });
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="extraction-before" data-testid="ExtractionBefore">
      <div className="panel extraction-before-main">
        <div className="eyebrow muted">{t('Extraction.Eyebrow')}</div>
        <div className="section-title" style={{ fontSize: 26, margin: '4px 0 6px' }} data-testid="ExtractionTitle">{tf('Extraction.Title', { name: projectName })}</div>
        <div className="small secondary">{t('Extraction.Subtitle')}</div>
        {data.blocked !== null && <div style={{ margin: '14px 0 4px' }}><BlockedBanner data={data} nav={nav} /></div>}
        <div style={{ marginTop: 8 }}>
          <Line icon="check" color={data.prepared > 0 ? 'var(--active)' : 'var(--muted)'} testId="ExtractionPrepared"
            title={data.prepared > 0 ? plural('Extraction.Prepared', data.prepared) : t('Extraction.Prepared.None')} text={preparedParts.join(' ')} />
          <Line icon="users" color={recognized.length > 0 ? 'var(--active)' : 'var(--warning)'} testId="ExtractionVoices"
            title={recognized.length > 0 ? plural('Extraction.Voices', recognized.length) : t('Extraction.Voices.None')} text={voiceParts.join(' ')} />
          <Line icon="tag" color="var(--accent)" testId="ExtractionCategories" title={plural('Extraction.Categories', data.activeCategories)}
            text={templateName ? tf('Extraction.Categories.Template', { template: templateName }) : ''} />
          <Line icon="volume" color={data.noiseReduction ? 'var(--accent)' : 'var(--muted)'} testId="ExtractionNoise"
            title={t(data.noiseReduction ? 'Extraction.Noise.On' : 'Extraction.Noise.Off')} text={t(data.noiseReduction ? 'Extraction.Noise.OnText' : 'Extraction.Noise.OffText')} />
        </div>
        <div className="panel raised small secondary" style={{ marginTop: 16, padding: '12px 16px', lineHeight: 1.55 }}>
          <span>{t('Extraction.Explain.Before')}</span><b style={{ color: 'var(--text)' }}>{t('Extraction.Explain.Safe')}</b><span>{t('Extraction.Explain.Middle')}</span>
          <b style={{ color: 'var(--warning)' }}>{t('Extraction.Explain.Pending')}</b><span>{t('Extraction.Explain.After')}</span>
        </div>
        <div className="row" style={{ marginTop: 18, gap: 16 }}>
          <Button kind="primary" icon="play" onClick={() => void start()} disabled={busy || !canStart} testId="StartExtraction">{t('Extraction.Start')}</Button>
          <span className="small secondary" data-testid="ExtractionEstimate">{canStart ? estimate(data.secondsLeft, data.prepared) : ''}</span>
        </div>
        <div style={{ marginTop: 10 }}><ErrorText message={error?.message} testId="ExtractionError" /></div>
      </div>
      <div className="panel extraction-before-side">
        <div className="subhead" style={{ fontSize: 18 }}>{t('Extraction.Before.Title')}</div>
        <div className="small secondary" style={{ marginTop: 8, lineHeight: 1.55 }}>{t('Extraction.Before.Text')}</div>
        <div className="extraction-voices" data-testid="ExtractionVoiceList">
          {recognized.length === 0 && <div className="small muted">{t('Extraction.Before.None')}</div>}
          {recognized.map(v => {
            const ready = v.learning !== null && v.learning >= ReadyLearning;
            return (
              <div key={v.id} className="extraction-voice" data-voice={v.id}>
                <div className="voice-avatar" style={{ width: 40, height: 40 }}>{initials(v.name)}</div>
                <div className="grow">
                  <div className="strong ellipsis">{v.name}</div>
                  <div className="small secondary" style={{ marginTop: 2 }}>
                    {v.learning !== null ? tf('Extraction.Voice.Learning', { percent: Math.round(v.learning * 100) }) : t('Extraction.Voice.StillLearning')}
                  </div>
                  <div className="small" style={{ marginTop: 4, color: ready ? 'var(--active)' : 'var(--warning)' }}>{t(ready ? 'Extraction.Voice.Ready' : 'Extraction.Voice.NotReady')}</div>
                </div>
              </div>
            );
          })}
        </div>
        <div className="small muted" style={{ marginTop: 12 }}>{t('Extraction.Before.Note')}</div>
      </div>
    </div>
  );
}

/** The «Modelo local» box: the newest response stays in sight unless the user scrolled up to read. */
function ConsoleBox({ item, extraction }: { item: ExtractionItemDto; extraction: ProjectExtraction }) {
  const dto = extraction.consoles.get(item.itemId) ?? null;
  const text = consoleText(dto);
  const box = useRef<HTMLPreElement>(null);
  const extent = useRef<number | null>(null);
  useLayoutEffect(() => {
    const el = box.current;
    if (!el) return;
    const previous = extent.current;
    const wasAtEnd = previous === null || el.scrollTop + el.clientHeight >= previous - 24;
    if (wasAtEnd) el.scrollTop = el.scrollHeight;
    extent.current = el.scrollHeight;
  }, [text]);
  return (
    <div className="model-console" data-testid="ModelConsole">
      <div className="spread">
        <span className="strong small" data-testid="ModelConsoleHeader">{tf('ModelConsole.Header', { activity: activity(dto?.activity ?? 'Idle', isActiveRow(item)) })}</span>
        <span className="small muted">{t('ModelConsole.Note')}</span>
      </div>
      <pre ref={box} className="model-console-text" tabIndex={0} data-testid="ModelConsoleText">{text}</pre>
    </div>
  );
}

function Row({ projectId, item, extraction }: { projectId: string; item: ExtractionItemDto; extraction: ProjectExtraction }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const failed = item.stage === 'Failed';
  const done = item.stage === 'Done';
  const hasConsole = isActiveRow(item) || item.modelResponses > 0;
  const consoleOpen = hasConsole && extraction.open.has(item.itemId);
  // «Reintentar» (a failed file) and «Volver a extraer» (a done one, README point 3) are the same call; a second click while it runs
  // does nothing.
  const retry = async () => {
    if (busy) return;
    setBusy(true);
    setError(null);
    try { extraction.applyCommand(await api.reextract(projectId, item.itemId)); } catch (failure) { setError(voiceError(failure)); } finally { setBusy(false); }
  };
  return (
    <div className="panel raised extraction-row" data-item={item.itemId} data-stage={item.stage} data-testid="ExtractionRow" data-active={isActiveRow(item) ? 'true' : undefined}>
      <div className="extraction-row-grid">
        <div className="row" style={{ gap: 8, minWidth: 0 }}>
          {/* My check of s5: files of one series differ late in their names («S01E03»), so the name gets room; the whole
              name shows on hover. */}
          <span className="strong ellipsis" title={item.name} data-testid="ExtractionRowName">{item.name}</span>
          {item.new && <Pill kind="info">{t('Extraction.Row.New')}</Pill>}
        </div>
        <div className="extraction-stages">
          {stages(item).map(stage => (
            <div key={stage.key} className={'stage ' + stage.state} data-state={stage.state}>
              <div className="stage-line"><i style={{ width: `${stage.percent}%` }} /></div>
              <div className="stage-text ellipsis">{stageText(stage)}</div>
            </div>
          ))}
        </div>
        <div className="extraction-right">
          <span className={failed ? 'error-text' : 'secondary'} style={{ fontSize: 13 }} title={failed ? errorHelp(failedCode(item)) : undefined} data-testid="ExtractionRowState">
            {rightText(item)}
          </span>
          {failed && <Button kind="link" onClick={() => void retry()} disabled={busy} testId="RetryExtraction">{t('Extraction.Row.Retry')}</Button>}
          {/* README point 3: a done file is extracted again; its pending clips are replaced. */}
          {done && <Button kind="link" onClick={() => void retry()} disabled={busy} title={t('Extraction.Row.ReextractTooltip')} testId="ReextractSource">{t('Extraction.Row.Reextract')}</Button>}
          <ErrorText message={error} testId="ExtractionRowError" />
          {/* My check of s5: the «Modelo local» box opens and closes with a click. */}
          {hasConsole && (
            <Button kind="link" onClick={() => extraction.toggleConsole(item.itemId)} expanded={consoleOpen} testId="ToggleModelConsole">
              {t(consoleOpen ? 'ModelConsole.Hide' : 'ModelConsole.Show')}
            </Button>
          )}
        </div>
      </div>
      {consoleOpen && <ConsoleBox item={item} extraction={extraction} />}
    </div>
  );
}

/** Running or paused (61 A). */
function Queue({ projectId, extraction, nav }: { projectId: string; extraction: ProjectExtraction; nav: Navigation }) {
  const data = extraction.data!;
  const list = useRef<HTMLDivElement>(null);
  const following = useRef(true);
  const ourScroll = useRef(false);
  const extent = useRef(0);

  const activeRow = useCallback(() => list.current?.querySelector<HTMLElement>('[data-active="true"]') ?? null, []);
  const inView = useCallback((row: HTMLElement) => {
    const box = list.current;
    if (!box || box.clientHeight <= 0) return false;
    const top = row.getBoundingClientRect().top - box.getBoundingClientRect().top;
    const bottom = top + Math.min(row.offsetHeight, box.clientHeight);
    return top >= -1 && bottom <= box.clientHeight + 1;
  }, []);
  // S7 (my note on s5.1): the list follows the running file until the user scrolls it, and again once it is back in view.
  useEffect(() => {
    const timer = window.setInterval(() => {
      const row = activeRow();
      if (!row) return;
      if (inView(row)) { following.current = true; return; }
      if (!following.current) return;
      ourScroll.current = true;
      row.scrollIntoView({ block: 'nearest' });
    }, 400);
    return () => window.clearInterval(timer);
  }, [activeRow, inView]);
  const scrolled = () => {
    if (ourScroll.current) { ourScroll.current = false; return; }
    // A scroll the content's own change of height caused (a box closing, the next one opening) is not the user's (the Desktop's
    // RowsScrolled; review of L3.4).
    const height = list.current?.scrollHeight ?? 0;
    if (height !== extent.current) { extent.current = height; return; }
    const row = activeRow();
    following.current = row !== null && inView(row);
  };

  const tiles: { label: string; value: string; note?: string; color?: string; testId: string }[] = [
    { label: t('Extraction.Tile.Sources'), value: tf('Extraction.Tile.SourcesValue', { done: data.extracted, total: data.items.length }), testId: 'ExtractionSources' },
    { label: t('Extraction.Tile.Published'), value: number(data.published), note: t('Extraction.Tile.PublishedNote'), color: 'var(--active)', testId: 'ExtractionPublished' },
    { label: t('Extraction.Tile.Pending'), value: number(data.pending), note: t('Extraction.Tile.PendingNote'), color: 'var(--warning)', testId: 'ExtractionPending' },
    { label: t('Extraction.Tile.Left'), value: timeLeft(data.secondsLeft), testId: 'ExtractionTimeLeft' },
  ];
  return (
    <div className="extraction-queue" data-testid="ExtractionQueue">
      {data.blocked !== null && <div style={{ marginBottom: 14 }}><BlockedBanner data={data} nav={nav} /></div>}
      <div className="extraction-tiles">
        {tiles.map(tile => (
          <div key={tile.testId} className="panel extraction-tile">
            <div className="small secondary">{tile.label}</div>
            <div className="tile-value" style={tile.color ? { color: tile.color } : undefined} data-testid={tile.testId}>{tile.value}</div>
            {tile.note && <div className="small secondary" style={{ marginTop: 2 }}>{tile.note}</div>}
          </div>
        ))}
      </div>
      <div className="extraction-rows" ref={list} onScroll={scrolled} data-testid="ExtractionRows">
        {data.items.length === 0 && <div className="small muted" style={{ marginLeft: 4 }}>{t('Extraction.Empty')}</div>}
        {data.items.map(item => <Row key={item.itemId} projectId={projectId} item={item} extraction={extraction} />)}
        {/* Translation (D32) has no stage of its own. */}
        <div className="small secondary" style={{ marginLeft: 4 }}>{t('Extraction.Translation')}</div>
      </div>
    </div>
  );
}

export function ExtractionTab({ projectId, projectName, templateName, extraction, onShowSources, onShowVoices }: {
  projectId: string; projectName: string; templateName: string | null; extraction: ProjectExtraction; onShowSources: () => void; onShowVoices: () => void;
}) {
  useLanguage();
  const nav = { onShowSources, onShowVoices };
  const data = extraction.data;
  if (!data) return <div className="center-fill"><span className="spinner" /></div>;
  return data.run === 'Stopped'
    ? <Before projectId={projectId} projectName={projectName} templateName={templateName} extraction={extraction} nav={nav} />
    : <Queue projectId={projectId} extraction={extraction} nav={nav} />;
}

/** The hero's extraction buttons (61 A, 61 sheet cases 2, 3 and 7), shown on every tab in «Renombrar»'s place while it runs: Pausar,
 * Reanudar, «Reintentar las N fuentes» (s8.3) and Cancelar, which asks first with «Seguir extrayendo» as the default. */
export function ExtractionHeroButtons({ projectId, extraction, onShowLibrary }: { projectId: string; extraction: ProjectExtraction; onShowLibrary: () => void }) {
  const shell = useShell();
  const [busy, setBusy] = useState(false);
  const [confirm, ask] = useConfirm();
  const state = derive(extraction.data, extraction.waiting);
  const change = async (call: (id: string) => Promise<ExtractionDto>) => {
    if (busy) return;
    setBusy(true);
    try { extraction.applyCommand(await call(projectId)); } catch (failure) { shell.showError(failure); void extraction.refresh(); } finally { setBusy(false); }
  };
  const cancel = async () => {
    if (busy) return;
    await ask({
      caption: t('Extraction.Cancel.Caption'), question: t('Extraction.Cancel.Question'), consequence: cancelConsequence(extraction.data),
      action: t('Extraction.Cancel.Action'), danger: true, keep: t('Extraction.Cancel.Keep'),
      // Applied inside the action, as the Desktop does, so a read that started before it never shows the queue running again.
      run: async () => { extraction.applyCommand(await api.cancelExtraction(projectId)); },
    });
  };
  return (
    <>
      {state.showPause && <Button icon="pause" onClick={() => void change(api.pauseExtraction)} disabled={busy} testId="PauseExtraction">{t('Extraction.Pause')}</Button>}
      {state.showResume && <Button kind="primary" icon="play" onClick={() => void change(api.resumeExtraction)} disabled={busy} testId="ResumeExtraction">{t('Extraction.Resume')}</Button>}
      {state.showRetryFailed && (
        <Button icon="refresh" onClick={() => void change(api.retryFailedExtraction)} disabled={busy} testId="RetryFailedExtraction">{plural('Extraction.RetryFailed', state.failed)}</Button>
      )}
      {/* L3.5 (D164): a finished extraction with clips leads to the Library. */}
      {state.finished && state.done > 0 && <Button kind="primary" icon="arrow" onClick={onShowLibrary} testId="ExtractionShowLibrary">{t('Extraction.ShowLibrary')}</Button>}
      {state.showCancel && <Button kind="danger" icon="close" onClick={() => void cancel()} disabled={busy} testId="CancelExtraction">{t('Extraction.Cancel')}</Button>}
      {confirm}
    </>
  );
}
