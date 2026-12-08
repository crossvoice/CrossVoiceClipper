// L3.2: the Desktop's PcmPlayer in the browser. The Host decodes exact pieces of a copy or a track as 48 kHz mono 16-bit samples
// (S4, D89); the player asks for them a few seconds ahead and plays them back to back with Web Audio, so a click on the waveform
// starts exactly where it was asked. 43 A's preview and 91 A's «Escuchar» use it; L3.3 reuses it for voices, with the Desktop's
// optional 30 ms fade in and out (D94).

export type PieceSource = (startMs: number, lengthMs: number, signal: AbortSignal) => Promise<ArrayBuffer>;

const Rate = 48_000;
/** Each request asks for this much audio. */
const PieceMs = 4_000;
/** A new piece is asked for once less than this is left scheduled. */
const AheadSeconds = 2.5;
/** D94: a phrase fades in and out over this many samples (30 ms). */
const FadeSamples = Rate * 30 / 1000;
/** A last piece shorter than this joins the one before, so the fade-out has room (the Desktop's rule). */
const ShortTailMs = 1_000;

let shared: AudioContext | null = null;

function context(): AudioContext {
  shared ??= new AudioContext({ sampleRate: Rate });
  return shared;
}

export class PcmPlayer {
  private abort: AbortController | null = null;
  private nodes: AudioBufferSourceNode[] = [];
  /** The context's time at which <fromMs> plays, and the end of what is scheduled. */
  private startedAt = 0;
  private fromMs = 0;
  private scheduledUntil = 0;
  private endMs = 0;
  private run = 0;
  private fade = false;
  playing = false;
  onEnded: (() => void) | null = null;
  onFailed: ((error: unknown) => void) | null = null;

  /** Plays from <fromMs> to <toMs> (or until stopped); a play while playing starts again from there. <fade> fades the start and
   * the end in and out (D94). */
  play(source: PieceSource, fromMs: number, toMs: number, fade = false): void {
    this.halt();
    this.fade = fade;
    const ctx = context();
    const run = ++this.run;
    const abort = new AbortController();
    this.abort = abort;
    this.playing = true;
    this.fromMs = Math.max(0, fromMs);
    this.endMs = Math.max(this.fromMs, toMs);
    void ctx.resume().catch(() => {});
    void this.feed(ctx, source, run, abort.signal);
  }

  private async feed(ctx: AudioContext, source: PieceSource, run: number, signal: AbortSignal) {
    let next = this.fromMs;
    let at = 0;
    try {
      while (next < this.endMs && run === this.run) {
        if (at > 0) {
          // Wait until the scheduled audio runs short before asking for the next piece.
          while (run === this.run && at - ctx.currentTime > AheadSeconds) await new Promise(r => setTimeout(r, 100));
          if (run !== this.run) return;
        }
        const left = this.endMs - next;
        const length = this.fade && left - PieceMs < ShortTailMs ? left : Math.min(PieceMs, left);
        const data = await source(next, length, signal);
        if (run !== this.run) return;
        const samples = Math.floor(data.byteLength / 2);
        if (samples === 0) break;
        const view = new DataView(data);
        const buffer = ctx.createBuffer(1, samples, Rate);
        const channel = buffer.getChannelData(0);
        for (let i = 0; i < samples; i++) channel[i] = view.getInt16(i * 2, true) / 32768;
        if (this.fade) {
          // A linear fade over the first samples of the first piece and the last ones of the last piece.
          const n = Math.min(FadeSamples, samples);
          if (at === 0) for (let i = 0; i < n; i++) channel[i]! *= i / n;
          // The end of the phrase, or the end of the file before it (review of L3.3).
          if (next + (samples / Rate) * 1000 >= this.endMs - 1 || (samples / Rate) * 1000 < length - 1) for (let i = 0; i < n; i++) channel[samples - 1 - i]! *= i / n;
        }
        const node = ctx.createBufferSource();
        node.buffer = buffer;
        node.connect(ctx.destination);
        if (at === 0) {
          at = ctx.currentTime + 0.05;
          this.startedAt = at;
        }
        node.start(at);
        this.nodes.push(node);
        // A played piece is let go (review of L3.2: an hour of playback kept about 690 MB); the last one keeps its end handler.
        node.addEventListener('ended', () => {
          const index = this.nodes.indexOf(node);
          if (index >= 0 && index < this.nodes.length - 1) { this.nodes.splice(index, 1); node.disconnect(); }
        });
        at += samples / Rate;
        this.scheduledUntil = at;
        next += (samples / Rate) * 1000;
        if (samples / Rate * 1000 < length - 1) break;
      }
      if (run !== this.run || at === 0) {
        if (run === this.run) this.finish();
        return;
      }
      const last = this.nodes[this.nodes.length - 1];
      if (last) last.onended = () => { if (run === this.run) this.finish(); };
    } catch (error) {
      if (run !== this.run || signal.aborted) return;
      this.halt();
      this.onFailed?.(error);
    }
  }

  private finish() {
    // Where it ended stays the position, so the next play starts from there (review of L3.2).
    const at = this.positionMs;
    this.halt();
    this.fromMs = at;
    this.onEnded?.();
  }

  /** Where playback is now, in the source's milliseconds. */
  get positionMs(): number {
    if (!this.playing || !shared || this.startedAt === 0) return this.fromMs;
    const now = Math.min(shared.currentTime, this.scheduledUntil || shared.currentTime);
    return this.fromMs + Math.max(0, now - this.startedAt) * 1000;
  }

  private halt() {
    this.run++;
    this.abort?.abort();
    this.abort = null;
    for (const node of this.nodes) {
      node.onended = null;
      try { node.stop(); } catch { /* not started yet */ }
      node.disconnect();
    }
    this.nodes = [];
    this.startedAt = 0;
    this.scheduledUntil = 0;
    this.playing = false;
  }

  stop(): void {
    const position = this.positionMs;
    this.halt();
    this.fromMs = position;
  }

  dispose(): void {
    this.onEnded = null;
    this.onFailed = null;
    this.halt();
  }
}
