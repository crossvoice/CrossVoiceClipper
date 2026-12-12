// L3.4: the Desktop's ExtractionText and ModelConsoleText (S5, screen 61 A) and the texts of ExtractionRow and StageCell for the web
// client: the names list, the time left and the estimate, the «Modelo local» box as text, a file's four stages and its right text.
import { ErrorCodes, type CompositionDto, type ExtractionConsoleDto, type ExtractionItemDto, type ModelActivity } from '../generated/contracts';
import { percent } from '../display';
import { plural, t, tf } from '../i18n';
import { total } from '../sources/text';

/** «Mando», «Mando y Cara Dune», «Mando, Greef Karga y Cara Dune» or «A, B, C y 3 más». */
export function names(list: string[], max = 4): string {
  if (list.length === 0) return '';
  if (list.length === 1) return list[0]!;
  if (list.length <= max) return tf('Extraction.Names.And', { first: list.slice(0, -1).join(', '), last: list[list.length - 1] });
  return plural('Extraction.Names.More', list.length - (max - 1), { names: list.slice(0, max - 1).join(', ') });
}

/** The time left as a tile shows it: «18 min», «1 h 5 min», «Menos de 1 min» or «—». */
export function timeLeft(seconds: number | null | undefined): string {
  if (seconds === null || seconds === undefined || seconds <= 0) return '—';
  return seconds < 60 ? t('Extraction.Tile.LessThanMinute') : total(seconds * 1000);
}

/** «Tiempo total»: what the queue spent working, without pauses, as the time left is written. */
export function timeWorked(seconds: number): string {
  return seconds < 60 ? t('Extraction.Tile.LessThanMinute') : total(seconds * 1000);
}

/** «Unos 25 min para 8 fuentes en esta tarjeta gráfica» (before «Extraer»). */
export function estimate(seconds: number | null | undefined, sources: number): string {
  if (seconds === null || seconds === undefined || seconds <= 0 || sources <= 0) return '';
  const count = plural('Project.Sources.Count', sources);
  if (seconds < 60) return tf('Extraction.EstimateShort', { sources: count });
  return tf(seconds >= 3600 ? 'Extraction.EstimateHours' : 'Extraction.Estimate', { time: total(seconds * 1000), sources: count });
}

const ActivityKeys: Partial<Record<ModelActivity, string>> = {
  Loading: 'ModelConsole.Activity.Loading', Classifying: 'ModelConsole.Activity.Classifying',
  Checking: 'ModelConsole.Activity.Checking', Translating: 'ModelConsole.Activity.Translating',
};

export function activity(value: ModelActivity, active: boolean): string {
  return t(ActivityKeys[value] ?? (active ? 'ModelConsole.Activity.Idle' : 'ModelConsole.Activity.Done'));
}

/** The «Modelo local» box: the model's finished responses, each line's fragment, category and literal reason, and for checks whether
 * it fits; the answers kept from before a restart end with a line that says so (S9). */
export function consoleText(console: ExtractionConsoleDto | null): string {
  if (!console || console.responses.length === 0) return t('ModelConsole.Empty');
  const text: string[] = [];
  if (console.trimmed) text.push(t('ModelConsole.Trimmed'), '');
  let shown = 0;
  for (const response of console.responses) {
    if (shown++ === console.restored && console.restored > 0) text.push(t('ModelConsole.Restored'), '');
    if (response.kind === 'Retry') {
      text.push(tf('ModelConsole.Retry', { attempt: response.attempt }), '');
      continue;
    }
    const header = [response.kind === 'Classification'
      ? tf('ModelConsole.Classification', { batch: response.batch, batches: response.batches })
      : tf('ModelConsole.Check', { number: response.batch })];
    if (response.attempt > 1) header.push(tf('ModelConsole.Attempt', { attempt: response.attempt }));
    if (response.oneByOne) header.push(t('ModelConsole.OneByOne'));
    text.push(header.join(t('ModelConsole.Separator')));
    for (const line of response.lines) {
      text.push(tf('ModelConsole.Fragment', { text: line.fragment }));
      // S9: a category that is no longer known is named as such, never by its internal id.
      text.push(tf('ModelConsole.Category', { name: line.categoryName ?? t(line.categoryId === null ? 'ModelConsole.NoCategory' : 'ModelConsole.UnknownCategory') }));
      if (line.fits !== null) text.push(tf('ModelConsole.Fits', { answer: t(line.fits ? 'ModelConsole.Yes' : 'ModelConsole.No') }));
      if (line.reason.length > 0) text.push(line.reason);
      text.push('');
    }
  }
  if (console.restored > 0 && console.restored === console.responses.length) text.push(t('ModelConsole.Restored'));
  return text.join('\n').trimEnd();
}

/** Waiting for its turn to be prepared: only one file is prepared at a time. */
export const waitingPreparation = (item: ExtractionItemDto) => item.stage === 'Preparing' && item.percent === null;

/** The file being extracted now: its row opens the «Modelo local» box. */
export const isActiveRow = (item: ExtractionItemDto) => item.stage === 'Classifying' || item.stage === 'Cleaning' || item.stage === 'Publishing';

export type StageState = 'pending' | 'current' | 'done';
export type Stage = { key: string; state: StageState; percent: number };

const StageKeys = ['Extraction.Stage.Prepare', 'Extraction.Stage.Classify', 'Extraction.Stage.Clean', 'Extraction.Stage.Publish'];

/** The four stages as 61 A draws them for each state of the file: done green with ✓, the current one blue with its line, a pending
 * one grey. */
export function stages(item: ExtractionItemDto): Stage[] {
  const [done, current] = waitingPreparation(item) ? [0, -1]
    : item.stage === 'Preparing' ? [0, 0]
    : item.stage === 'Queued' ? [1, -1]
    : item.stage === 'Classifying' ? [1, 1]
    : item.stage === 'Cleaning' ? [2, 2]
    : item.stage === 'Publishing' ? [3, 3]
    : item.stage === 'Done' ? [4, -1]
    // 61 sheet, case 5: prepared, stopped at the next stage.
    : [1, 1];
  const value = item.stage === 'Failed' ? 0 : item.percent ?? 0;
  return StageKeys.map((key, i) => {
    const state: StageState = i < done ? 'done' : i === current ? 'current' : 'pending';
    return { key, state, percent: state === 'done' ? 100 : state === 'current' ? value : 0 };
  });
}

export function stageText(stage: Stage): string {
  return (stage.state === 'done' ? '✓ ' : stage.state === 'current' ? '● ' : '○ ') + t(stage.key);
}

/** What the right of the row says: «En cola», «Clasificando · 62 %», «14 publicados · 5 pendientes». */
export function rightText(item: ExtractionItemDto): string {
  const value = percent(item.percent ?? 0);
  switch (item.stage) {
    case 'Preparing':
      if (waitingPreparation(item)) return t('Extraction.Row.WaitingPreparation');
      return item.new ? t('Extraction.Row.PreparingNew') : tf('Extraction.Row.PreparingPercent', { percent: value });
    case 'Queued': return t('Extraction.Row.Queued');
    case 'Classifying': return tf('Extraction.Row.Classifying', { percent: value });
    case 'Cleaning': return tf('Extraction.Row.Cleaning', { percent: value });
    case 'Publishing': return tf('Extraction.Row.Publishing', { percent: value });
    case 'Done':
      if (item.published + item.pending === 0) return t('Extraction.Row.NoClips');
      return tf('Extraction.Row.Done', { published: plural('Extraction.Row.Published', item.published), pending: plural('Extraction.Row.Pending', item.pending) });
    default: return t('Extraction.Row.Failed');
  }
}

/** The error code of a failed file, for its tooltip. */
export const failedCode = (item: ExtractionItemDto) => item.error ?? ErrorCodes.ExtractionFailed;

// ------------------------------------------------------------------ N2: the automatic composition (155 A, D212)

const CompositionKeys = ['Extraction.Composition.Stage.Inventory', 'Extraction.Composition.Stage.Propose', 'Extraction.Composition.Stage.Montage',
  'Extraction.Composition.Stage.Library'];

/** The four stages of «Frases compuestas»: Inventario, Proponer, Montar, A la Biblioteca, as the pass moves through them. */
export function compositionStages(c: CompositionDto): Stage[] {
  const [done, current] = c.stage === 'Inventory' ? [0, 0]
    : c.stage === 'Proposing' ? [1, 1]
    : c.stage === 'Montaging' ? [2, 2]
    : c.stage === 'Storing' ? [3, 3]
    : c.stage === 'Done' ? [4, -1]
    : [0, -1];
  return CompositionKeys.map((key, i) => {
    const state: StageState = i < done ? 'done' : i === current ? 'current' : 'pending';
    return { key, state, percent: state === 'done' ? 100 : state === 'current' ? c.percent ?? 50 : 0 };
  });
}

/** What the right of the row says: «Después de los archivos» (also while the inventory is read, as the Desktop), «Montando · Mando», «Terminada»,
 * or «En pausa» while the queue is paused with lines still to compose. */
export function compositionText(c: CompositionDto): string {
  const voice = c.voiceName ?? '';
  switch (c.stage) {
    case 'Proposing': return tf('Extraction.Composition.Proposing', { voice });
    case 'Montaging': return tf('Extraction.Composition.Montaging', { voice });
    case 'Storing': return tf('Extraction.Composition.Storing', { voice });
    case 'Done': return t('Extraction.Composition.Done');
    case 'Paused': return t('Extraction.Composition.Paused');
    default: return t('Extraction.Composition.Waiting');
  }
}

/** The pass is working now: the hero says «Componiendo frases». */
export const composing = (c: CompositionDto | null | undefined) => c?.stage === 'Proposing' || c?.stage === 'Montaging' || c?.stage === 'Storing';

/** The pass is at work, inventory included: the characters' bars move with no target to measure against. */
export const compositionWorking = (c: CompositionDto) => c.stage === 'Inventory' || composing(c);
