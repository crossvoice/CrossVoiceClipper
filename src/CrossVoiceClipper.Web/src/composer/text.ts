// N2: the phrase composer's texts (D212), shared by the Compositor (157 C, 158 A) and the Library's composed detail (156 A): a piece's
// take as a reference the Host cuts again, where it comes from, «toma k de n», how a composed clip was made and its meta line.
import { api } from '../api';
import type { PieceSource } from '../audio';
import { ComposeOutcomes, ComposerStages, type ClipDto, type ComposedPieceDto, type ComposedPieceRef, type ComposedTakeDto, type ComposerMontageRequest, type ComposerProgressDto, type InventoryRunDto, type JoinPlaceDto } from '../generated/contracts';
import { number, plural, t, tf } from '../i18n';
import { clock } from '../sources/text';
import { seconds } from '../library/text';

/** The take a piece uses: its chosen one among its takes, or the piece itself. */
export function takeOf(piece: ComposedPieceDto, take: number): ComposedTakeDto {
  return piece.takes[take] ?? { itemId: piece.itemId, itemName: piece.itemName, startMs: piece.startMs, endMs: piece.endMs, context: piece.context, clean: 0 };
}

/** D220: a piece goes back with its words (`key`), so a dragged edge never resolves to another run of the same file. */
export const refOf = (take: ComposedTakeDto, key?: string): ComposedPieceRef => ({ itemId: take.itemId, startMs: take.startMs, endMs: take.endMs, key: key ?? null });

/** The chosen take is the stored piece whose file is gone: it cannot be cut or played again (another take can). */
export function removedTake(piece: ComposedPieceDto, take: number): boolean {
  const chosen = takeOf(piece, take);
  return piece.sourceRemoved && chosen.itemId === piece.itemId && chosen.startMs === piece.startMs && chosen.endMs === piece.endMs;
}

/** «S01E05 · 12:41 · de «Don't worry about it.»», or «fuente eliminada» while the chosen take's file is gone. */
export function pieceSource(piece: ComposedPieceDto, take: number): string {
  const chosen = takeOf(piece, take);
  if (removedTake(piece, take)) return [chosen.itemName, t('Clips.Composed.SourceRemoved')].filter(s => s.length > 0).join(' · ');
  return takeSource(chosen);
}

/** A take's own source line, as a piece row says it. */
export function takeSource(take: ComposedTakeDto): string {
  return tf('Clips.Composed.PieceSource', { item: take.itemName, time: clock(take.startMs), context: take.context.trim() });
}

/** «Limpieza 92 %»: how clean a take is (takes come cleanest first). */
export const cleanText = (take: ComposedTakeDto) => tf('Clips.Composed.Clean', { clean: number(take.clean) });

/** «toma 1 de 4», or «una sola toma». */
export function takeText(piece: ComposedPieceDto, take: number): string {
  return piece.takes.length > 1 ? tf('Clips.Composed.Take', { take: number(take + 1), takes: number(piece.takes.length) }) : t('Clips.Composed.OneTake');
}

/** D317, D319: a piece that is one of a line joined inside one scene, with a pause or inside a word both sentences have. They are
 * one piece of audio: they have no other takes and their edges are not moved. */
export const inScene = (pieces: readonly ComposedPieceDto[], index: number) => !!pieces[index]?.join || !!pieces[index + 1]?.join;

/** «unida con una pausa», «unida dentro de «money»»: how a part joins the one before; nothing for the first one. */
export function joinText(piece: ComposedPieceDto): string {
  if (!piece.join) return '';
  return joinLabel(piece.join, (piece.text.trim().split(/\s+/)[0] ?? '').replace(/[.,;:!?…]+$/, ''));
}

export const joinLabel = (kind: string, word: string | null) => (kind === 'pause' ? t('Clips.Composed.JoinPause') : tf('Clips.Composed.JoinWord', { word: word ?? '' }));

/** «unida dentro de «the» · unida con una pausa»: each join of a line in order, and one said once (D320). */
export const joinsText = (places: readonly JoinPlaceDto[]) => [...new Set(places.map(p => joinLabel(p.kind, p.word)))].join(' · ');

/** How long a row of the inventory lasts: a line joined inside a scene, whose edges are its first piece's, says it (D319). */
export const runMs = (run: InventoryRunDto) => run.join?.durationMs ?? run.endMs - run.startMs;

/** «propuesta por Qwen 3.5 4B», «pedida en el Compositor» or «escrita en el Compositor». */
export function originText(clip: ClipDto): string {
  if (clip.origin === 'Typed') return t('Clips.Composed.Typed');
  if (clip.origin === 'Request') return t('Clips.Composed.Requested');
  return tf('Clips.Composed.ByModel', { model: clip.model });
}

/** «Mando · friendl · 2,8 s · propuesta por Qwen 3.5 4B» (156 A); «sin categoría» for a line sent from the Compositor (159 B). */
export function composedMeta(clip: ClipDto): string {
  return [clip.voiceName ?? '', clip.categoryName ?? t('Clips.Composed.NoCategory'), seconds(clip.durationMs), originText(clip)].filter(s => s.length > 0).join(' · ');
}

/** «Frase compuesta · 4 piezas». */
export const piecesChip = (count: number) => plural('Clips.Composed.Pieces', count);

/** A montage the Host makes in one answer (at most 30 s), played by the PcmPlayer in pieces of what was read: ▶ of a line or of one
 * piece. */
export function montageSource(projectId: string, request: ComposerMontageRequest): PieceSource {
  let all: Promise<ArrayBuffer> | null = null;
  return async (start, length, signal) => {
    all ??= api.composedAudio(projectId, request, signal);
    const bytes = await all;
    const from = Math.min(bytes.byteLength, Math.round(start * 48) * 2);
    const to = Math.min(bytes.byteLength, Math.round((start + length) * 48) * 2);
    return bytes.slice(from, to);
  };
}

/** What ▶ asks for at most: a composed line lasts up to Overlay's 10 minutes (D167). */
export const MontageMaxMs = 600_000;

// ------------------------------------------------------------------ D219, 162 C: a piece's edges by hand

/** An edge moves out at most this from its take's own edge (in, as far as the piece keeps MinPieceMs, D239). «Con contexto» shows this much
 * around the take. */
export const EdgeReachMs = 500;
export const MinPieceMs = 80;

export type Edges = { startMs: number; endMs: number };
export type Edge = 'start' | 'end';
/** Whether a piece shows «Bordes», and with «Con contexto». */
export type EdgePanelState = { open: boolean; context: boolean };

/** The edges with one of them dragged to <ms>: out at most 0.5 s past the take's own edge, at or after 0, and in as far as the piece keeps
 * 80 ms (D239). */
export function dragged(take: ComposedTakeDto, edges: Edges, edge: Edge, ms: number): Edges {
  const fit = (value: number, low: number, high: number) => (low > high ? value : Math.min(Math.max(value, low), high));
  return edge === 'start'
    ? { ...edges, startMs: fit(Math.round(ms), Math.max(0, take.startMs - EdgeReachMs), edges.endMs - MinPieceMs) }
    : { ...edges, endMs: fit(Math.round(ms), edges.startMs + MinPieceMs, take.endMs + EdgeReachMs) };
}

/** Edges a hand can give this take: at or after 0, out at most 0.5 s past its own edges, and the piece at least 80 ms long. */
export function withinReach(take: ComposedTakeDto, edges: Edges): boolean {
  return edges.startMs >= 0 && edges.endMs - edges.startMs >= MinPieceMs
    && edges.startMs >= take.startMs - EdgeReachMs && edges.endMs <= take.endMs + EdgeReachMs;
}

/** What the edges panel shows of the piece's file: «Clip», the take and the edges; «Con contexto», 0.5 s around the take. */
export function edgeWindow(take: ComposedTakeDto, edges: Edges, context: boolean, fileEnd: number | null): Edges {
  const startMs = context ? Math.max(0, take.startMs - EdgeReachMs) : Math.min(take.startMs, edges.startMs);
  let endMs = context ? take.endMs + EdgeReachMs : Math.max(take.endMs, edges.endMs);
  if (fileEnd !== null) endMs = Math.min(endMs, Math.max(fileEnd, edges.endMs));
  return { startMs, endMs };
}

/** «0:09.420»: a piece's time with its milliseconds, so a small move shows. */
export function edgeTime(ms: number): string {
  return `${clock(ms)}.${String(Math.max(0, Math.round(ms)) % 1000).padStart(3, '0')}`;
}

// ------------------------------------------------------------------ D229, 168 A: the live console of a running request

/** One row of the live console: a round as it starts, the model's idea, or a line with its outcome as far as it is known. */
export type LiveRow = { kind: 'round' | 'idea' | 'line'; text: string; tone: '' | 'secondary' | 'muted' | 'warn'; outcome?: string };

/** The stage over the console: «Escribiendo la ronda 2», «Revisando la ronda 2», or «Pidiendo frases al modelo local…» before the first
 * round. D232: «Preparando el material de Bender…» once per character, «Escribiendo las ideas · ronda 2», «Montando las frases · ronda 2». */
export function liveStage(progress: ComposerProgressDto | null): string {
  if (progress?.running && progress.paused) return t('Composer.Live.Paused');
  if (!progress?.running || progress.round === 0) return t('Composer.Proposing');
  const round = { round: number(progress.round) };
  switch (progress.stage) {
    case ComposerStages.Preparing: return tf('Composer.Live.Preparing', { voice: progress.voiceName ?? '' });
    case ComposerStages.Ideas: return tf('Composer.Live.Ideas', round);
    case ComposerStages.Lines: return tf('Composer.Live.Lines', round);
    case ComposerStages.Reviewing: return tf('Composer.Live.Reviewing', round);
    default: return tf('Composer.Live.Writing', round);
  }
}

/** D232: the part a review says fails («falla el giro»), or null when it names none. */
function failingPart(part: string | null | undefined): string | null {
  return part && part !== 'none' ? t('Composer.Live.Part.' + part) : null;
}

/** «Ronda 2 de 6 · 0:41 · 4 de 50 buenas». */
export function liveCounts(progress: ComposerProgressDto, elapsedMs: number): string {
  return tf('Composer.Live.Counts', {
    round: number(progress.round), rounds: number(progress.rounds), time: clock(Math.max(0, elapsedMs)), good: number(progress.good), wanted: number(progress.wanted),
  });
}

/** How far the request is, 0 to 100: by the good lines found or the rounds done, whichever is further. */
export function liveShare(progress: ComposerProgressDto): number {
  const rounds = progress.rounds > 0 ? (progress.round - 1 + (progress.stage === ComposerStages.Reviewing ? 0.5 : 0)) / progress.rounds : 0;
  const good = progress.wanted > 0 ? progress.good / progress.wanted : 0;
  return 100 * Math.min(1, Math.max(rounds, good, 0));
}

const lower = (text: string) => text.charAt(0).toLocaleLowerCase() + text.slice(1);

/** Each round and its lines, oldest first: a reviewed line with its score (low ones in the warning colour), one waiting for its review,
 * or one left out and why (muted). */
export function liveRows(progress: ComposerProgressDto | null): LiveRow[] {
  const rows: LiveRow[] = [];
  for (const round of progress?.roundLog ?? []) {
    rows.push({ kind: 'round', tone: 'secondary', text: tf('Composer.Live.Round', { round: number(round.round), count: number(round.asked) }) });
    for (const line of round.lines) {
      if (line.outcome === ComposeOutcomes.Idea) { rows.push({ kind: 'idea', tone: '', outcome: line.outcome, text: tf('Composer.Live.Idea', { text: line.line }) }); continue; }
      const reviewed = line.score !== null && line.score !== undefined;
      const part = failingPart(line.part);
      const outcome = reviewed
        ? (line.review
          ? (part ? tf('Composer.Live.ScorePart', { score: number(line.score!), part, review: line.review }) : tf('Composer.Live.Score', { score: number(line.score!), review: line.review }))
          : tf('Composer.Live.ScoreOnly', { score: number(line.score!) }))
        : line.outcome === ComposeOutcomes.Used ? t('Composer.Live.InReview')
          : tf('Composer.Live.Out', { reason: lower(t('Composer.Outcome.' + line.outcome)) });
      const tone = reviewed ? (line.score! < progress!.reviewMin ? 'warn' : '') : line.outcome === ComposeOutcomes.Used ? 'secondary' : 'muted';
      rows.push({ kind: 'line', tone, outcome: line.outcome, text: '  ' + tf('Composer.Live.Line', { line: line.line, outcome }) });
    }
  }
  return rows;
}
