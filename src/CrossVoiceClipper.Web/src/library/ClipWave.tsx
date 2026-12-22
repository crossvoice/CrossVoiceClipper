// L3.5: the Desktop's Waveform with S7's marks (71 A, 72) for the clip editor: the loudness as bars, the range with its blue edges to
// drag, the original edges as dashed lines, amber cut marks to drag (a right click removes one), the shortest piece and the longest
// range (D19), the playhead, a click that moves it, and a ruler in seconds from the clip's start. Times are milliseconds relative to what
// is shown. Drawn on one canvas, as the Desktop's control, with the pointer captured while dragging; the values are also on the element
// (data-*) so the checks can find where to drag. A composed piece's edges (162 C) use it too: no playhead there (a negative position), and
// the edges a drag left are kept when it ends.
import { useEffect, useRef, useState } from 'react';
import { locale, number } from '../i18n';

type Props = {
  peaks: number[] | null;
  duration: number;
  showRange: boolean;
  rangeStart: number;
  rangeEnd: number;
  position: number;
  originalStart: number;
  originalEnd: number;
  cuts: number[];
  minRange: number;
  maxRange: number;
  origin: number;
  onRangeStart: (ms: number) => void;
  onRangeEnd: (ms: number) => void;
  onCuts: (cuts: number[]) => void;
  onSeek: (ms: number) => void;
  /** A drag of an edge or a mark ended (the pointer let go). */
  onDragEnd?: () => void;
  label: string;
  testId?: string;
  /** Its height, 132 unless the room is low (D254). */
  height?: number;
};

const RulerHeight = 18;
const HandleGrab = 9;
/** How far the pointer moves, pressed on an edge or a mark, before that is a drag; less is a click that puts the playhead on it (the
 * Desktop's, which is Windows' own drag distance). */
const DragStart = 4;

type Drag = 'start' | 'end' | 'cut' | null;

/** A value kept between two limits; when they cross (a mark against the limit) it stays as asked. */
const fit = (value: number, low: number, high: number) => (low > high ? value : Math.min(Math.max(value, low), high));

export function ClipWave(props: Props) {
  const { peaks, duration, showRange, rangeStart, rangeEnd, position, originalStart, originalEnd, cuts, origin, height: Height = 132 } = props;
  const box = useRef<HTMLDivElement>(null);
  const canvas = useRef<HTMLCanvasElement>(null);
  const [width, setWidth] = useState(0);
  const [cursor, setCursor] = useState('pointer');
  // What the press holds, where it was pressed, and whether it has moved enough to be a drag.
  const drag = useRef<{ kind: Drag; cut: number; x: number; moving: boolean }>({ kind: null, cut: -1, x: 0, moving: false });
  const latest = useRef(props);
  latest.current = props;

  useEffect(() => {
    const element = box.current;
    if (!element) return;
    const observer = new ResizeObserver(() => setWidth(element.clientWidth));
    observer.observe(element);
    setWidth(element.clientWidth);
    return () => observer.disconnect();
  }, []);

  const x = (ms: number) => (duration <= 0 ? 0 : width * Math.min(Math.max(ms / duration, 0), 1));

  useEffect(() => {
    const element = canvas.current;
    if (!element || width === 0) return;
    const scale = window.devicePixelRatio || 1;
    element.width = Math.round(width * scale);
    element.height = Math.round(Height * scale);
    const ctx = element.getContext('2d');
    if (!ctx) return;
    ctx.setTransform(scale, 0, 0, scale, 0, 0);
    ctx.clearRect(0, 0, width, Height);
    const styles = getComputedStyle(element);
    const color = (name: string, fallback: string) => styles.getPropertyValue(name).trim() || fallback;
    const accent = color('--accent', '#58A6FF');
    const secondary = color('--secondary', '#B6B4BD');
    const warning = color('--warning', '#E7BF70');
    const text = color('--text', '#F4F1EB');
    const ruler = origin >= 0;
    const height = Math.max(10, Height - (ruler ? RulerHeight : 0));
    const a = showRange ? x(rangeStart) : 0;
    const b = showRange ? x(rangeEnd) : width;
    if (peaks && peaks.length > 0) {
      const bars = Math.max(40, Math.floor(width / 4));
      const step = width / bars;
      const mid = height / 2;
      for (let i = 0; i < bars; i++) {
        const from = Math.floor((i * peaks.length) / bars);
        const to = Math.max(from + 1, Math.floor(((i + 1) * peaks.length) / bars));
        let top = 0;
        for (let j = from; j < to && j < peaks.length; j++) top = Math.max(top, peaks[j] ?? 0);
        const h = Math.max(1.5, height * 0.42 * top);
        const left = i * step;
        const inside = left + step / 2 >= a && left + step / 2 <= b;
        ctx.fillStyle = inside ? accent : '#3C4B5E';
        ctx.fillRect(left + step * 0.2, mid - h, Math.max(1.2, step * 0.55), 2 * h);
      }
    }
    if (originalStart >= 0 && originalEnd >= 0 && (originalStart !== rangeStart || originalEnd !== rangeEnd)) {
      ctx.strokeStyle = secondary;
      ctx.lineWidth = 1;
      ctx.setLineDash([3, 4]);
      for (const at of [x(originalStart), x(originalEnd)]) { ctx.beginPath(); ctx.moveTo(at + 0.5, 0); ctx.lineTo(at + 0.5, height); ctx.stroke(); }
      ctx.setLineDash([]);
    }
    if (showRange) {
      ctx.fillStyle = 'rgba(88,166,255,.10)';
      ctx.fillRect(a, 0, Math.max(0, b - a), height);
      ctx.fillStyle = accent;
      for (const at of [a, b]) {
        ctx.fillRect(at - 2, 0, 4, height);
        ctx.fillRect(at - 5, height / 2 - 11, 10, 22);
      }
    }
    if (cuts.length > 0) {
      ctx.strokeStyle = warning;
      ctx.fillStyle = warning;
      ctx.lineWidth = 2;
      ctx.setLineDash([2.5, 2]);
      for (const cut of cuts) {
        const at = x(cut);
        ctx.beginPath(); ctx.moveTo(at, 0); ctx.lineTo(at, height); ctx.stroke();
        ctx.beginPath(); ctx.arc(at, 9, 7, 0, Math.PI * 2); ctx.fill();
      }
      ctx.setLineDash([]);
    }
    if (duration > 0 && position >= 0) {
      ctx.fillStyle = text;
      ctx.fillRect(x(position) - 1, 0, 2, height);
    }
    if (ruler && duration > 0) {
      // Seconds from the original start, every 0,5, 1, 2 or 5 s depending on how much is shown.
      const step = duration <= 5000 ? 500 : duration <= 9000 ? 1000 : duration <= 30_000 ? 2000 : 5000;
      ctx.fillStyle = secondary;
      ctx.font = '11px "Noto Sans", system-ui, sans-serif';
      ctx.textBaseline = 'top';
      for (let rel = Math.ceil(-origin / step) * step; rel + origin <= duration; rel += step) {
        const label = rel === 0 ? '0' : (rel > 0 ? '+' : '-') + number(Math.abs(rel) / 1000, 1);
        const w = ctx.measureText(label).width;
        const left = Math.min(Math.max(x(rel + origin) - w / 2, 2), Math.max(2, width - w - 2));
        ctx.fillText(label, left, height + 3);
      }
    }
  }, [peaks, width, duration, showRange, rangeStart, rangeEnd, position, originalStart, originalEnd, cuts, origin, Height]);

  const msAt = (clientX: number) => {
    const rect = box.current!.getBoundingClientRect();
    return duration <= 0 ? 0 : Math.round(Math.min(Math.max((clientX - rect.left) / Math.max(1, rect.width), 0), 1) * duration);
  };
  const localX = (clientX: number) => clientX - box.current!.getBoundingClientRect().left;
  const cutAt = (px: number) => cuts.findIndex(c => Math.abs(px - x(c)) <= HandleGrab);
  const nearEdge = (px: number): Drag => (showRange && Math.abs(px - x(rangeStart)) <= HandleGrab ? 'start'
    : showRange && Math.abs(px - x(rangeEnd)) <= HandleGrab ? 'end' : null);

  const down = (e: React.PointerEvent<HTMLDivElement>) => {
    if (e.button !== 0) return;
    const px = localX(e.clientX);
    const cut = cutAt(px);
    const kind: Drag = nearEdge(px) ?? (cut >= 0 ? 'cut' : null);
    drag.current = { kind, cut, x: px, moving: false };
    box.current?.focus();
    if (kind === null) props.onSeek(msAt(e.clientX));
    else { e.preventDefault(); e.currentTarget.setPointerCapture(e.pointerId); }
  };

  const move = (e: React.PointerEvent<HTMLDivElement>) => {
    const p = latest.current;
    const { kind, cut } = drag.current;
    if (kind === null) {
      const px = localX(e.clientX);
      setCursor(nearEdge(px) !== null || cutAt(px) >= 0 ? 'ew-resize' : 'pointer');
      return;
    }
    if (!drag.current.moving) {
      if (Math.abs(localX(e.clientX) - drag.current.x) < DragStart) return;
      drag.current.moving = true;
    }
    const ms = msAt(e.clientX);
    const gap = Math.max(0, p.minRange);
    const unlimited = p.maxRange >= Number.MAX_SAFE_INTEGER;
    if (kind === 'start') {
      const limit = (p.cuts.length > 0 ? Math.min(...p.cuts) : p.rangeEnd) - gap;
      const low = unlimited ? 0 : Math.max(0, p.rangeEnd - p.maxRange);
      p.onRangeStart(fit(ms, low, Math.max(0, limit)));
    } else if (kind === 'end') {
      const limit = (p.cuts.length > 0 ? Math.max(...p.cuts) : p.rangeStart) + gap;
      const high = unlimited ? p.duration : Math.min(p.duration, p.rangeStart + p.maxRange);
      p.onRangeEnd(fit(ms, Math.min(p.duration, limit), high));
    } else if (kind === 'cut' && cut < p.cuts.length) {
      const sorted = [...p.cuts];
      const low = (cut > 0 ? sorted[cut - 1]! : p.rangeStart) + gap;
      const high = (cut < sorted.length - 1 ? sorted[cut + 1]! : p.rangeEnd) - gap;
      if (high < low) return;
      sorted[cut] = Math.min(Math.max(ms, low), high);
      p.onCuts(sorted);
    }
  };

  // Let go: a press on an edge or a mark that was not dragged puts the playhead on it (2026-12-22: a click by the trim's start took the
  // edge, and the playhead could hardly be put there). A cancelled pointer only ends the drag.
  const up = (click: boolean) => {
    const { kind, cut, moving } = drag.current;
    drag.current = { kind: null, cut: -1, x: 0, moving: false };
    const p = latest.current;
    if (moving) p.onDragEnd?.();
    else if (click && kind !== null) p.onSeek(kind === 'start' ? p.rangeStart : kind === 'end' ? p.rangeEnd : p.cuts[cut] ?? p.position);
  };

  // A right click on a cut mark removes it; the browser's own menu is kept from that spot only.
  const context = (e: React.MouseEvent<HTMLDivElement>) => {
    const index = cutAt(localX(e.clientX));
    if (index < 0) return;
    e.preventDefault();
    props.onCuts(cuts.filter((_, i) => i !== index));
  };

  return (
    <div ref={box} className="waveform clip-wave" style={{ height: Height, cursor }} tabIndex={0} role="img" aria-label={props.label}
      onPointerDown={down} onPointerMove={move} onPointerUp={() => up(true)} onPointerCancel={() => up(false)} onLostPointerCapture={() => up(false)}
      onContextMenu={context}
      onKeyDown={e => { if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); } }}
      data-testid={props.testId ?? 'EditorWaveform'} data-duration={duration} data-start={rangeStart} data-end={rangeEnd} data-position={Math.round(position)}
      data-cuts={cuts.join(',')} data-peaks={peaks ? peaks.length : 0} lang={locale()}>
      <canvas ref={canvas} style={{ width: '100%', height: Height, display: 'block' }} />
    </div>
  );
}
