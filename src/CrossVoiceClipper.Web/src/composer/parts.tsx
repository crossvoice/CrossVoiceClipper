// N2: the pieces of a composed line as 156 A and 158 A draw them, shared by the Library's composed detail and the Compositor's editor: a
// numbered row per piece (blue and teal by turns) with its words, where they come from, «‹ toma k de n ›» and ▶ that plays the piece
// alone, with how clean the take is (takes come cleanest first); in the Compositor's editor also «Recambios», the piece's takes to listen to
// and «Usar» («like Lego»); «Bordes» (162 C), the piece's edges dragged on its file's waveform as the Library's clip editor does; the
// «Compuesta» mark; and the master's waveform with the joins between pieces and each piece's words under it.
import { useEffect, useRef, useState } from 'react';
import { api } from '../api';
import { Button, ErrorText } from '../components';
import type { ComposedPieceDto } from '../generated/contracts';
import { t, tf, number } from '../i18n';
import { Icon } from '../icons';
import { ClipWave } from '../library/ClipWave';
import { peaksOf } from '../library/model';
import { voiceError } from '../voices/text';
import { cleanText, dragged, edgeTime, edgeWindow, joinText, MinPieceMs, pieceSource, removedTake, takeOf, takeSource, takeText, type Edge, type EdgePanelState, type Edges } from './text';

export function ComposedMark({ testId }: { testId?: string }) {
  return <span className="composed-mark" data-testid={testId}><Icon name="grid" size={11} />{t('Clips.Composed.Mark')}</span>;
}

/** «Recambios» (the editor only): playing one take and putting it in the line. */
export type Replacements = { playing: (take: number) => boolean; onPlay: (take: number) => void };

/** «Bordes» (D219, 162 C): the piece's edges now, and the edges a drag left when it ends; whether it shows and with «Con contexto» may be
 * kept by the caller (the Library, whose clip comes back under a new id after each montage). */
export type EdgeControls = {
  projectId: string; value: Edges; onCommit: (edges: Edges) => void; panel?: EdgePanelState; onPanel?: (state: EdgePanelState) => void;
  /** How far the piece has played while it plays (▶ or «Escuchar»), for the playhead. */
  playedMs?: () => number;
};

export function PieceRow({ index, piece, take, playing, busy, onTake, onPlay, replacements, edges, scene }: {
  index: number; piece: ComposedPieceDto; take: number; playing: boolean; busy?: boolean; onTake: (take: number) => void; onPlay: () => void;
  replacements?: Replacements; edges?: EdgeControls;
  /** D317: a part of a line joined inside one scene: how it joins the one before, instead of its takes. */
  scene?: boolean;
}) {
  const [open, setOpen] = useState(false);
  const [ownPanel, setOwnPanel] = useState<EdgePanelState>({ open: false, context: false });
  const panel = edges?.panel ?? ownPanel;
  const setPanel = (state: EdgePanelState) => { if (edges?.onPanel) edges.onPanel(state); else setOwnPanel(state); };
  const edgesOpen = panel.open;
  const many = piece.takes.length > 1;
  const removed = removedTake(piece, take);
  const playLabel = playing ? t('Voices.Stop') : t('Clips.Composed.PlayPiece');
  return (
    <>
    <div className="panel raised piece-row" data-testid="PieceRow" data-take={take}>
      <span className={'piece-number' + (index % 2 === 1 ? ' alt' : '')}>{number(index + 1)}</span>
      <div style={{ minWidth: 0 }}>
        <div className="strong piece-text">{tf('Voices.Quote', { text: piece.text.trim() })}</div>
        <div className="small secondary ellipsis" data-testid="PieceSource">{pieceSource(piece, take)}</div>
      </div>
      <div className="piece-takes">
        {many && (
          <button type="button" className="take-arrow" onClick={() => onTake(take - 1)} disabled={busy || take <= 0} title={t('Clips.Composed.PreviousTake')}
            aria-label={t('Clips.Composed.PreviousTake')} data-testid="PiecePreviousTake"><Icon name="chevronLeft" size={13} /></button>
        )}
        {scene
          ? piece.join && <span className="small secondary" data-testid="PieceJoin" data-join={piece.join}>{joinText(piece)}</span>
          : <span className="small secondary" data-testid="PieceTake">{takeText(piece, take)}</span>}
        {!scene && piece.takes.length !== 0 && !removed && <span className="small muted" data-testid="PieceClean">· {cleanText(takeOf(piece, take))}</span>}
        {many && (
          <button type="button" className="take-arrow" onClick={() => onTake(take + 1)} disabled={busy || take >= piece.takes.length - 1} title={t('Clips.Composed.NextTake')}
            aria-label={t('Clips.Composed.NextTake')} data-testid="PieceNextTake"><Icon name="chevronRight" size={13} /></button>
        )}
      </div>
      <button type="button" className={'phrase-play' + (playing ? ' on' : '')} onClick={onPlay} disabled={removed} title={playLabel} aria-label={playLabel}
        data-testid="PiecePlay">
        <Icon name={playing ? 'stop' : 'play'} size={12} color={playing ? 'var(--accent)' : 'var(--text)'} />
      </button>
      {(replacements || edges) && (
        <div className="piece-tools">
          {edges && (
            <button type="button" className={'btn compact replacements-toggle' + (edgesOpen ? ' on' : '')} onClick={() => setPanel({ open: !edgesOpen, context: false })} aria-expanded={edgesOpen}
              disabled={removed} data-testid="PieceEdges"><Icon name={edgesOpen ? 'chevronDown' : 'chevronRight'} size={13} />{t('Clips.Composed.Edges')}</button>
          )}
          {replacements && (
            <button type="button" className={'btn compact replacements-toggle' + (open ? ' on' : '')} onClick={() => setOpen(o => !o)} aria-expanded={open}
              data-testid="PieceReplacements"><Icon name={open ? 'chevronDown' : 'chevronRight'} size={13} />{t('Composer.Editor.Replacements')}</button>
          )}
        </div>
      )}
    </div>
    {edges && edgesOpen && !removed && <EdgePanel piece={piece} take={take} edges={edges} busy={busy} playing={playing} onPlay={onPlay}
      context={panel.context} onContext={context => setPanel({ open: true, context })} />}
    {replacements && open && (
      <div className="replacements" data-testid="PieceReplacementList">
        <div className="small secondary" style={{ marginBottom: 6 }}>{piece.takes.length > 1 ? t('Composer.Editor.ReplacementsHelp') : t('Composer.Editor.NoReplacements')}</div>
        {piece.takes.length > 1 && piece.takes.map((option, k) => {
          const inUse = k === take;
          const on = replacements.playing(k);
          return (
            <div key={k} className={'replacement-row' + (inUse ? ' on' : '')} data-testid="PieceReplacement" data-take={k}>
              <span className="small ellipsis">{takeSource(option)}</span>
              <span className="small muted">{cleanText(option)}</span>
              <button type="button" className={'phrase-play' + (on ? ' on' : '')} onClick={() => replacements.onPlay(k)} disabled={removedTake(piece, k)} title={on ? t('Voices.Stop') : t('Voices.Play')}
                aria-label={on ? t('Voices.Stop') : t('Voices.Play')} data-testid="PieceReplacementPlay">
                <Icon name={on ? 'stop' : 'play'} size={12} color={on ? 'var(--accent)' : 'var(--text)'} />
              </button>
              {inUse
                ? <span className="small" style={{ color: 'var(--active)' }} data-testid="PieceReplacementInUse">{t('Composer.Editor.InUse')}</span>
                : <button type="button" className="btn compact" onClick={() => onTake(k)} disabled={busy} data-testid="PieceReplacementUse">{t('Composer.Editor.Use')}</button>}
            </div>
          );
        })}
      </div>
    )}
    </>
  );
}

/** The loudness of a stretch of a source's audio copy, by file and stretch, and where a file was found to end. */
const edgePeaks = new Map<string, number[]>();
const fileEnds = new Map<string, number>();

/** The stretch of the copy in pieces of at most 30 s, as the Library's «Con contexto» reads it; a shorter answer means the file ends there. */
async function readPeaks(projectId: string, itemId: string, start: number, end: number): Promise<number[]> {
  const key = `${itemId}:${start}:${end}`;
  const known = edgePeaks.get(key);
  if (known) return known;
  const pieces: Uint8Array[] = [];
  for (let at = start; at < end; at += 30_000) {
    const length = Math.min(30_000, end - at);
    const piece = await api.sourceAudio(projectId, itemId, at, length);
    pieces.push(new Uint8Array(piece));
    if (piece.byteLength < length * 96 - 96) { fileEnds.set(itemId, at + Math.floor(piece.byteLength / 96)); break; }
  }
  const all = new Uint8Array(pieces.reduce((n, p) => n + p.byteLength, 0));
  let offset = 0;
  for (const p of pieces) { all.set(p, offset); offset += p.byteLength; }
  const peaks = peaksOf(all.buffer, Math.min(Math.max(Math.floor((end - start) / 10), 160), 4000));
  if (edgePeaks.size > 200) edgePeaks.clear();
  edgePeaks.set(key, peaks);
  return peaks;
}

/** «Bordes» (162 C, as the Library's clip editor): the piece's file around its take with the edges to drag (within 0.5 s of the take's own,
 * the take's edges as dashed marks), «Clip» or «Con contexto», the times, «Escuchar» and «Restablecer». The line is montaged again only
 * when a drag ends. */
function EdgePanel({ piece, take, edges, busy, playing, onPlay, context, onContext }: {
  piece: ComposedPieceDto; take: number; edges: EdgeControls; busy?: boolean; playing: boolean; onPlay: () => void;
  context: boolean; onContext: (context: boolean) => void;
}) {
  const own = takeOf(piece, take);
  const [live, setLive] = useState<Edges | null>(null);
  const [peaks, setPeaks] = useState<{ key: string; peaks: number[] } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [fileEnd, setFileEnd] = useState<number | null>(fileEnds.get(own.itemId) ?? null);
  const shown = live ?? edges.value;
  // The window follows the edges as they are, not a drag on its way, so it holds still under the pointer.
  const view = edgeWindow(own, edges.value, context, fileEnd);
  const key = `${own.itemId}:${view.startMs}:${view.endMs}`;
  // Another take: the edges dragged for the one shown go.
  useEffect(() => { setLive(null); setFileEnd(fileEnds.get(own.itemId) ?? null); }, [own.itemId, own.startMs, own.endMs]);
  useEffect(() => {
    let current = true;
    setError(null);
    readPeaks(edges.projectId, own.itemId, view.startMs, view.endMs).then(
      next => { if (!current) return; setPeaks({ key, peaks: next }); setFileEnd(fileEnds.get(own.itemId) ?? null); },
      failure => { if (current) setError(voiceError(failure)); });
    return () => { current = false; };
  }, [edges.projectId, own.itemId, view.startMs, view.endMs, key]);
  const moved = edges.value.startMs !== own.startMs || edges.value.endMs !== own.endMs;
  // While the piece plays (it plays with its edges as they are), the playhead goes over it as the line's waveform's does; hidden otherwise.
  const [played, setPlayed] = useState<number | null>(null);
  const playedMs = useRef(edges.playedMs);
  playedMs.current = edges.playedMs;
  useEffect(() => {
    if (!playing || !playedMs.current) { setPlayed(null); return; }
    const read = () => setPlayed(playedMs.current?.() ?? null);
    read();
    const timer = window.setInterval(read, 40);
    return () => window.clearInterval(timer);
  }, [playing]);
  const position = played === null ? -1
    : Math.min(edges.value.startMs + played, edges.value.endMs) - view.startMs;
  const drag = (edge: Edge, ms: number) => { if (!busy) setLive(dragged(own, live ?? edges.value, edge, view.startMs + ms)); };
  const commit = () => {
    const next = live;
    setLive(null);
    if (next && (next.startMs !== edges.value.startMs || next.endMs !== edges.value.endMs)) edges.onCommit(next);
  };
  return (
    <div className="replacements edge-panel" data-testid="PieceEdgePanel">
      <div className="small secondary" style={{ marginBottom: 8 }}>{t('Clips.Composed.EdgesHelp')}</div>
      <div className="spread" style={{ marginBottom: 8 }}>
        <div className="segment" role="radiogroup">
          <button type="button" role="radio" aria-checked={!context} className={!context ? 'on' : ''} onClick={() => onContext(false)}
            data-testid="PieceEdgesClipView">{t('Clips.Edit.ClipView')}</button>
          <button type="button" role="radio" aria-checked={context} className={context ? 'on' : ''} onClick={() => onContext(true)}
            data-testid="PieceEdgesContextView">{t('Clips.Edit.ContextView')}</button>
        </div>
        <span className="small secondary">
          <span data-testid="PieceEdgeStart" data-ms={shown.startMs}>{tf('Clips.Composed.EdgeStart', { ms: edgeTime(shown.startMs) })}</span>
          {' · '}
          <span data-testid="PieceEdgeEnd" data-ms={shown.endMs}>{tf('Clips.Composed.EdgeEnd', { ms: edgeTime(shown.endMs) })}</span>
        </span>
      </div>
      <div data-view-start={view.startMs} data-view-end={view.endMs} data-testid="PieceEdgesView">
        <ClipWave peaks={peaks?.key === key ? peaks.peaks : null} duration={view.endMs - view.startMs} showRange rangeStart={shown.startMs - view.startMs}
          rangeEnd={shown.endMs - view.startMs} position={position} originalStart={own.startMs - view.startMs} originalEnd={own.endMs - view.startMs} cuts={[]}
          minRange={MinPieceMs} maxRange={Number.MAX_SAFE_INTEGER} origin={own.startMs - view.startMs} label={piece.text.trim()}
          onRangeStart={ms => drag('start', ms)} onRangeEnd={ms => drag('end', ms)} onCuts={() => {}} onSeek={() => {}} onDragEnd={commit}
          testId="PieceEdgesWaveform" />
      </div>
      <ErrorText message={error} testId="PieceEdgesError" />
      <div className="row" style={{ gap: 8, marginTop: 8 }}>
        <Button kind="compact primary" icon={playing ? 'stop' : 'play'} onClick={onPlay} disabled={busy} testId="PieceEdgesListen">{t('Clips.Edit.Listen')}</Button>
        <Button kind="compact" icon="undo" onClick={() => edges.onCommit({ startMs: own.startMs, endMs: own.endMs })} disabled={busy || !moved}
          testId="PieceEdgesReset">{t('Clips.Composed.ResetEdges')}</Button>
      </div>
    </div>
  );
}

/** The master's loudness with dashed lines where the pieces join and each piece's words under its stretch (156 A). The joins are
 * placed by the pieces' lengths, as the montage lays them one after another. While it plays, a playhead at positionMs out of durationMs
 * (negative: none). */
export function ComposedWave({ peaks, pieces, testId, positionMs = -1, durationMs = 0 }: {
  peaks: number[] | null; pieces: ComposedPieceDto[]; testId?: string; positionMs?: number; durationMs?: number;
}) {
  const lengths = pieces.map(p => Math.max(1, p.endMs - p.startMs));
  const total = lengths.reduce((a, b) => a + b, 0) || 1;
  const bars = peaks ?? [];
  let at = 0;
  const spans = lengths.map((length, i) => {
    const span = { from: at / total, to: (at + length) / total, piece: pieces[i]!, alt: i % 2 === 1 };
    at += length;
    return span;
  });
  const color = (fraction: number) => (spans.find(s => fraction < s.to)?.alt ?? false) ? 'var(--teal)' : 'var(--accent)';
  return (
    <div className="composed-wave" data-testid={testId} data-peaks={bars.length} data-joins={Math.max(0, pieces.length - 1)} data-position={Math.round(positionMs)}>
      <div className="composed-wave-bars">
        {positionMs >= 0 && durationMs > 0 && (
          <span className="composed-playhead" style={{ left: `${Math.min(100, (positionMs * 100) / durationMs)}%` }} data-testid="ComposedPlayhead" />
        )}
        {bars.map((p, i) => <i key={i} style={{ height: `${Math.max(4, p * 100)}%`, background: color((i + 0.5) / bars.length) }} />)}
        {spans.slice(1).map((s, i) => <span key={i} className="composed-join" style={{ left: `${s.from * 100}%` }} />)}
      </div>
      <div className="composed-wave-words">
        {spans.map((s, i) => <span key={i} className="ellipsis" style={{ left: `${s.from * 100}%`, width: `${(s.to - s.from) * 100}%` }}>{s.piece.text.trim()}</span>)}
      </div>
    </div>
  );
}
