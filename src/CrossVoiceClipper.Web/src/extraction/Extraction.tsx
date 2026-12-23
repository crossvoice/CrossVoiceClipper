// L3.4: the project's «Extracción» tab (S5, screen 61 A with the 61 sheet, D105, D162), the Desktop's ExtractionView and its view
// models one to one. Before «Extraer»: what will be extracted, why it cannot start yet and «Antes de empezar» with each recognized
// character's learning; once started: four totals and one row per file with its stages Preparar, Clasificar, Limpiar ruido and
// Publicar, «Reintentar» and «Volver a extraer», and the «Modelo local» box (the prototype's model console) on the file being
// extracted. The list follows the running file until the user scrolls it, and the box follows the newest response unless the user
// scrolled up (S7, my note on s5.1). Pausar, Reanudar, «Reintentar las N fuentes» and Cancelar live in the project's hero
// (ExtractionHeroButtons), shared by every tab. «Ver en la Biblioteca», held back in L3.4 (D162 point 3), came there
// with the Library in L3.5 (D164). N2 (155 A, D212): with automatic composition on, a «Compuestas» tile, the «Frases compuestas» row after
// the files with its four stages, and «Composición por personaje»; with it off the tab is as before.
import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import { layoutFor, useArrangement, useOffer, useRoom } from '../arrange';
import { api } from '../api';
import { useShell } from '../App';
import { Button, ErrorText, Pill } from '../components';
import { useConfirm } from '../confirm';
import { initials } from '../display';
import { HostEventKinds, type ComposerConsoleDto, type CompositionDto, type ExtractionDto, type ExtractionItemDto } from '../generated/contracts';
import { useHostEvents } from '../live';
import { errorHelp, number, plural, t, tf, useLanguage } from '../i18n';
import { Icon, type IconName } from '../icons';
import { voiceError } from '../voices/text';
import { cancelConsequence, derive, type ProjectExtraction } from './model';
import {
  activity, compositionStages, compositionText, compositionWorking, consoleText, estimate, failedCode, isActiveRow, names, rightText, stages, stageText, timeLeft, timeWorked,
} from './text';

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
  // V3 (246): «Antes de empezar» beside the sources while both fit, below them otherwise or as «Colocación» says.
  const split = useRef<HTMLDivElement>(null);
  const arrange = useArrangement('extraction');
  const room = useRoom(split);
  useOffer('extraction', true);
  const layout = room.width === 0 ? 'beside' : layoutFor(arrange, room.width, room.height, room.width >= 520 + 18 + 440);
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
    <div ref={split} className={'extraction-before ' + layout + (arrange.secondFirst ? ' swap' : '')} data-testid="ExtractionBefore" data-layout={layout}>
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

/** «Frases compuestas» after the files (155 A): the pass's four stages and what it does now; «Volver a componer» (D217) once it waits or is
 * done, asked first. */
function CompositionRow({ projectId, composition, extraction }: { projectId: string; composition: CompositionDto; extraction: ProjectExtraction }) {
  const [confirm, ask] = useConfirm();
  const [modelOpen, setModelOpen] = useState(false);
  // While a file is still to extract (a long re-extraction), the row waits in line as the files do, and «Volver a componer» waits too.
  const filesDone = (extraction.data?.items ?? []).every(i => i.stage === 'Done' || i.stage === 'Failed');
  const canRecompose = filesDone && composition.enabled && (composition.stage === 'Done' || (composition.stage === 'Waiting' && composition.pendingPass > 0));
  // «De quién»: every character (the default) or one, each with its own pending lines; the text counts what the choice removes.
  const All = '';
  const pendingOf = (voice: string) => (voice === All ? composition.pendingPass : composition.characters.find(c => c.voiceId === voice)?.pendingPass ?? 0);
  const recompose = () => void ask({
    caption: t('Extraction.Composition.Row'), question: t('Composer.Recompose.Title'),
    consequence: plural('Composer.Recompose.Text', composition.pendingPass), action: t('Composer.Recompose.Confirm'), danger: true,
    choice: {
      label: t('Extraction.Composition.RecomposeWho'),
      options: [
        { value: All, label: tf('Extraction.Composition.RecomposeAll', { count: number(composition.pendingPass) }) },
        ...composition.characters.map(c => ({ value: c.voiceId, label: tf('Extraction.Composition.RecomposeOne', { name: c.name, count: number(c.pendingPass) }) })),
      ],
      consequence: voice => plural('Composer.Recompose.Text', pendingOf(voice)),
    },
    run: async voice => { extraction.applyCommand(await api.recompose(projectId, voice || undefined)); },
  });
  return (
    <div className="panel raised extraction-row composition-row" data-testid="CompositionRow" data-stage={composition.stage}>
      <div className="extraction-row-grid">
        <div className="row" style={{ gap: 8, minWidth: 0 }}>
          <Icon name="grid" size={15} color="var(--violet)" />
          <span className="strong ellipsis violet-text">{t('Extraction.Composition.Row')}</span>
        </div>
        <div className="extraction-stages">
          {compositionStages(composition).map(stage => (
            <div key={stage.key} className={'stage ' + stage.state} data-state={stage.state} data-testid="CompositionStage">
              <div className="stage-line"><i style={{ width: `${stage.percent}%` }} /></div>
              <div className="stage-text ellipsis">{stageText(stage)}</div>
            </div>
          ))}
        </div>
        <div className="extraction-right">
          <span className="secondary" style={{ fontSize: 13 }} data-testid="CompositionState">{filesDone ? compositionText(composition) : t('Extraction.Row.Queued')}</span>
          {canRecompose && <Button kind="link" onClick={recompose} testId="Recompose">{t('Extraction.Composition.Recompose')}</Button>}
          <Button kind="link" onClick={() => setModelOpen(o => !o)} expanded={modelOpen} testId="ShowComposerModel">{t('Extraction.Composition.ShowModel')}</Button>
        </div>
      </div>
      {modelOpen && <ComposerConsoleBox projectId={projectId} />}
      {confirm}
    </div>
  );
}

/** D219: «Modelo local · frases compuestas»: each request of this session, newest first, with every line the model gave and what became of
 * it; read again while it shows whenever the extraction changes. */
function ComposerConsoleBox({ projectId }: { projectId: string }) {
  const [data, setData] = useState<ComposerConsoleDto | null>(null);
  const [error, setError] = useState<string | null>(null);
  const read = useCallback(() => {
    api.composerConsole(projectId).then(next => { setData(next); setError(null); }, failure => setError(voiceError(failure)));
  }, [projectId]);
  useEffect(() => { read(); }, [read]);
  useHostEvents([HostEventKinds.ExtractionChanged], event => { if (event.data.project === projectId) read(); });
  const entries = [...(data?.entries ?? [])].sort((a, b) => b.sequence - a.sequence);
  const color = (outcome: string) => (outcome === 'used' ? 'var(--active)' : outcome === 'notFit' || outcome === 'lowScore' ? 'var(--warning)' : outcome === 'idea' ? 'var(--secondary)' : 'var(--muted)');
  return (
    <div className="model-console" data-testid="ComposerConsole">
      <div className="spread"><span className="strong small">{t('Composer.Console.Title')}</span></div>
      <ErrorText message={error} testId="ComposerConsoleError" />
      <div className="model-console-text composer-console" tabIndex={0}>
        {data && entries.length === 0 && <div className="muted" data-testid="ComposerConsoleEmpty">{t('Composer.Console.Empty')}</div>}
        {entries.map(entry => (
          <div key={entry.sequence} className="composer-console-entry" data-testid="ComposerConsoleEntry">
            <div className="strong">{entry.request !== null
              ? tf('Composer.Console.ForRequest', { voice: entry.voiceName, request: entry.request, model: entry.model })
              : tf('Composer.Console.ForCategory', { voice: entry.voiceName, category: entry.categoryName ?? '', model: entry.model })}</div>
            {entry.lines.map((line, i) => (
              <div key={i} className={'composer-console-line' + (line.outcome === 'idea' ? ' idea' : '')} data-testid="ComposerConsoleLine" data-outcome={line.outcome}>
                {/* An «idea» is the model's free thought about the next line, not a line: it reads as an aside. */}
                <span>
                  {line.line}
                  {/* The model's review of a Compositor line: its score and its reason, as data. */}
                  {line.score !== null && line.score !== undefined && (
                    <span className="small secondary composer-console-score" data-testid="ComposerConsoleScore">
                      {tf('Composer.Console.Score', { score: number(line.score), review: line.review ?? '' }).replace(/\s*·\s*$/, '')}
                    </span>
                  )}
                </span>
                <span style={{ color: color(line.outcome) }}>{t('Composer.Outcome.' + line.outcome)}</span>
              </div>
            ))}
          </div>
        ))}
        {data?.trimmed && <div className="muted" data-testid="ComposerConsoleTrimmed">{t('Composer.Console.Trimmed')}</div>}
      </div>
    </div>
  );
}

/** «Composición por personaje» (155 A): each character's words and cuttable runs, and how many lines it has composed, with no target: the
 * bar moves while the pass composes and is full once it is done. */
function CompositionBox({ composition }: { composition: CompositionDto }) {
  const bar = compositionWorking(composition) ? 'working' : composition.stage === 'Done' ? 'full' : 'empty';
  return (
    <>
      <div className="panel composition-box" data-testid="CompositionBox">
        <div className="spread">
          <span className="strong">{t('Extraction.Composition.Box')}</span>
          <span className="small secondary">{tf('Extraction.Composition.BoxNote', { count: number(composition.perCategory), model: composition.model ?? '' })}</span>
        </div>
        {composition.characters.map(c => (
          <div key={c.voiceId} className="composition-character" data-testid="CompositionCharacter" data-voice={c.voiceId}>
            <span className="strong ellipsis">{c.name}</span>
            <span className="small secondary">{tf('Extraction.Composition.Inventory', { words: number(c.words), runs: number(c.runs) })}</span>
            <div className={'stage-line composition-bar ' + bar} data-state={bar} data-testid="CompositionBar"><i /></div>
            <span className="small secondary" style={{ textAlign: 'end' }} data-testid="CompositionLines">{plural('Extraction.Composition.Count', c.composed)}</span>
          </div>
        ))}
      </div>
      <div className="small secondary" style={{ margin: '8px 4px 0' }}>{t('Extraction.Composition.Footnote')}</div>
    </>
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

  // N2 (155 A): with composition on, «Compuestas» joins the tiles and «Pendientes» counts the real clips. The time tile always shows:
  // the time left while the queue has work, and once every file is done (and the composition too) the time it spent working.
  const composition = data.composition?.enabled ? data.composition : null;
  const ended = data.items.length > 0 && data.items.every(i => i.stage === 'Done' || i.stage === 'Failed')
    && (composition === null || composition.stage === 'Done');
  // 166 A (D228): «Clips publicados» lists each character's published clips on its right, the four with most and «+N» for the rest.
  const publishers = [...data.voices].filter(v => v.published > 0).sort((a, b) => b.published - a.published);
  const byCharacter = publishers.slice(0, 4);
  const morePublishers = publishers.length - byCharacter.length;
  const tiles: { label: string; value: string; note?: string; color?: string; testId: string; violet?: boolean; side?: boolean }[] = [
    { label: t('Extraction.Tile.Sources'), value: tf('Extraction.Tile.SourcesValue', { done: data.extracted, total: data.items.length }), testId: 'ExtractionSources' },
    { label: t('Extraction.Tile.Published'), value: number(data.published), note: t('Extraction.Tile.PublishedNote'), color: 'var(--active)', testId: 'ExtractionPublished',
      side: publishers.length > 0 },
    { label: t('Extraction.Tile.Pending'), value: number(data.pending), note: t(composition ? 'Extraction.Tile.PendingRealNote' : 'Extraction.Tile.PendingNote'), color: 'var(--warning)', testId: 'ExtractionPending' },
    ...(composition
      ? [{ label: t('Extraction.Tile.Composed'), value: number(composition.composed), note: t('Extraction.Tile.ComposedNote'), color: 'var(--violet)', testId: 'ExtractionComposed', violet: true }]
      : []),
    ended
      ? { label: t('Extraction.Tile.Total'), value: timeWorked(data.secondsWorked), note: t('Extraction.Tile.TotalNote'), testId: 'ExtractionTotalTime' }
      // While it works, the label also says the time worked so far, from the first minute.
      : { label: data.secondsWorked >= 60 ? tf('Extraction.Tile.LeftWorked', { time: timeWorked(data.secondsWorked) }) : t('Extraction.Tile.Left'),
        value: timeLeft(data.secondsLeft), testId: 'ExtractionTimeLeft' },
  ];
  return (
    <div className="extraction-queue" data-testid="ExtractionQueue">
      {data.blocked !== null && <div style={{ marginBottom: 14 }}><BlockedBanner data={data} nav={nav} /></div>}
      <div className="extraction-tiles" style={{ gridTemplateColumns: tiles.map(tile => (tile.side ? 'minmax(0, 1.6fr)' : 'minmax(0, 1fr)')).join(' ') }}>
        {tiles.map(tile => (
          <div key={tile.testId} className={'panel extraction-tile' + (tile.violet ? ' violet' : '') + (tile.side ? ' with-side' : '')}>
            <div style={{ minWidth: 0 }}>
              <div className={'small ' + (tile.violet ? 'violet-text' : 'secondary')}>{tile.label}</div>
              <div className="tile-value" style={tile.color ? { color: tile.color } : undefined} data-testid={tile.testId}>{tile.value}</div>
              {tile.note && <div className="small secondary" style={{ marginTop: 2 }}>{tile.note}</div>}
            </div>
            {tile.side && (
              <div className="tile-side" data-testid="ExtractionPublishedByCharacter">
                {byCharacter.map(v => (
                  <div key={v.id} className="tile-side-row" data-testid="PublishedCharacter" data-voice={v.id}>
                    <span className="secondary ellipsis">{v.name}</span><span className="tile-side-count" data-testid="PublishedCharacterCount">{number(v.published)}</span>
                  </div>
                ))}
                {morePublishers > 0 && <div className="small muted" data-testid="PublishedCharacterMore">+{number(morePublishers)}</div>}
              </div>
            )}
          </div>
        ))}
      </div>
      <div className="extraction-rows" ref={list} onScroll={scrolled} data-testid="ExtractionRows">
        {data.items.length === 0 && <div className="small muted" style={{ marginInlineStart: 4 }}>{t('Extraction.Empty')}</div>}
        {data.items.map(item => <Row key={item.itemId} projectId={projectId} item={item} extraction={extraction} />)}
        {composition && <CompositionRow projectId={projectId} composition={composition} extraction={extraction} />}
        {composition && composition.characters.length > 0 && <CompositionBox composition={composition} />}
        {/* Translation (D32) has no stage of its own; D296: said only when the active model translates into Clipper's language. */}
        {data.translates && <div className="small secondary" style={{ marginInlineStart: 4 }} data-testid="ExtractionTranslation">{t('Extraction.Translation')}</div>}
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
 * Reanudar, «Reintentar las N fuentes» (s8.3) and Cancelar, which asks first with «Seguir extrayendo» as the default. M2 (178 B): Pausar
 * and Reanudar hold and free the project's whole work (its sources' copying and preparation with the extraction); with no extraction
 * running, the sources' work under way or paused has its own Pausar or Reanudar here. */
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
      {state.showPause && <Button icon="pause" title={t('Project.Work.PauseTip')} onClick={() => void change(api.pauseWork)} disabled={busy} testId="PauseExtraction">{t('Extraction.Pause')}</Button>}
      {state.showResume && <Button kind="primary" icon="play" title={t('Project.Work.ResumeTip')} onClick={() => void change(api.resumeWork)} disabled={busy} testId="ResumeExtraction">{t('Extraction.Resume')}</Button>}
      {state.work && !state.workPaused && <Button icon="pauseLine" title={t('Project.Work.PauseTip')} onClick={() => void change(api.pauseWork)} disabled={busy} testId="PauseWork">{t('Project.Work.Pause')}</Button>}
      {state.work && state.workPaused && <Button kind="primary" icon="play" title={t('Project.Work.ResumeTip')} onClick={() => void change(api.resumeWork)} disabled={busy} testId="ResumeWork">{t('Project.Work.Resume')}</Button>}
      {state.showRetryFailed && (
        <Button icon="refresh" onClick={() => void change(api.retryFailedExtraction)} disabled={busy} testId="RetryFailedExtraction">{plural('Extraction.RetryFailed', state.failed)}</Button>
      )}
      {/* L3.5 (D164): a finished extraction with clips leads to the Library. */}
      {state.showLibrary && <Button kind="primary" icon="arrow" onClick={onShowLibrary} testId="ExtractionShowLibrary">{t('Extraction.ShowLibrary')}</Button>}
      {state.showCancel && <Button kind="danger" icon="close" onClick={() => void cancel()} disabled={busy} testId="CancelExtraction">{t('Extraction.Cancel')}</Button>}
      {confirm}
    </>
  );
}
