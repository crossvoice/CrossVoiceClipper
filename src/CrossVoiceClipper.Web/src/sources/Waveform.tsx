// L3.2: the Desktop's Waveform control for 43 A: the copy's loudness (the Host's peaks), blue range edges to drag, a playhead, and a
// click that moves the playhead. Edges and playhead are elements over a canvas, so they follow the pointer without redrawing it.
import { useEffect, useRef, useState } from 'react';

type Props = {
  peaks: number[];
  durationMs: number;
  start: number;
  end: number;
  ranged: boolean;
  position: number;
  onRange: (start: number, end: number) => void;
  onSeek: (ms: number) => void;
};

const Height = 150;

export function Waveform({ peaks, durationMs, start, end, ranged, position, onRange, onSeek }: Props) {
  const box = useRef<HTMLDivElement>(null);
  const canvas = useRef<HTMLCanvasElement>(null);
  const [width, setWidth] = useState(0);
  const drag = useRef<'start' | 'end' | null>(null);

  useEffect(() => {
    const element = box.current;
    if (!element) return;
    const observer = new ResizeObserver(() => setWidth(element.clientWidth));
    observer.observe(element);
    setWidth(element.clientWidth);
    return () => observer.disconnect();
  }, []);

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
    const accent = styles.getPropertyValue('--accent').trim() || '#58A6FF';
    const dim = '#3C4B5E';
    const bars = Math.max(1, Math.floor(width / 3));
    const a = durationMs > 0 ? (ranged ? start / durationMs : 0) : 0;
    const b = durationMs > 0 ? (ranged ? end / durationMs : 1) : 1;
    for (let i = 0; i < bars; i++) {
      const from = Math.floor((i / bars) * peaks.length);
      const to = Math.max(from + 1, Math.floor(((i + 1) / bars) * peaks.length));
      let peak = 0;
      for (let j = from; j < to && j < peaks.length; j++) peak = Math.max(peak, peaks[j] ?? 0);
      const h = Math.max(1.5, peak * (Height / 2 - 6));
      const x = i * 3;
      const at = (i + 0.5) / bars;
      ctx.fillStyle = at >= a && at <= b ? accent : dim;
      ctx.fillRect(x, Height / 2 - h, 2, h * 2);
    }
  }, [peaks, width, start, end, ranged, durationMs]);

  const toMs = (clientX: number) => {
    const rect = box.current!.getBoundingClientRect();
    return Math.round(Math.min(1, Math.max(0, (clientX - rect.left) / rect.width)) * durationMs);
  };

  const down = (which: 'start' | 'end') => (e: React.PointerEvent) => {
    e.stopPropagation();
    e.preventDefault();
    drag.current = which;
    (e.target as HTMLElement).setPointerCapture(e.pointerId);
  };
  const move = (e: React.PointerEvent) => {
    if (!drag.current) return;
    const ms = toMs(e.clientX);
    if (drag.current === 'start') onRange(ms, end);
    else onRange(start, ms);
  };
  const up = () => { drag.current = null; };

  const x = (ms: number) => (durationMs > 0 ? (ms / durationMs) * 100 : 0);
  return (
    <div ref={box} className="waveform" style={{ height: Height }} onPointerDown={e => { if (!drag.current && e.button === 0) onSeek(toMs(e.clientX)); }}
      onPointerMove={move} onPointerUp={up} onPointerCancel={up} data-testid="SourceWave">
      <canvas ref={canvas} style={{ width: '100%', height: Height, display: 'block' }} />
      {ranged && (
        <>
          <div className="wave-sel" style={{ left: `${x(start)}%`, width: `${x(end) - x(start)}%` }} />
          <div className="wave-edge" style={{ left: `${x(start)}%` }} onPointerDown={down('start')} data-testid="RangeEdgeStart"><i /></div>
          <div className="wave-edge" style={{ left: `${x(end)}%` }} onPointerDown={down('end')} data-testid="RangeEdgeEnd"><i /></div>
        </>
      )}
      <div className="wave-head" style={{ left: `${x(position)}%` }} data-testid="SourcePlayhead" />
    </div>
  );
}
