// L2 (D144, D147 123 A, D148 point 6): the tab's live link with its Clipper. The Host's events come on a WebSocket
// (/api/events/socket), which browsers do not count in their six connections per host, so any number of tabs keeps working
// (review of L2); while it is open the tab counts as open for the Host's own stop. When it drops, the tab reconnects by itself
// while Clipper answers (and reloads what it shows: «generation» moves on); if Clipper does not answer within 10 s, the tab says
// Clipper closed. «Volver a intentar» checks again.
import { useEffect, useRef, useSyncExternalStore } from 'react';
import type { HostEventDto } from './generated/contracts';
import { onUnreachable, setTab } from './api';

export type Connection = 'connecting' | 'online' | 'reconnecting' | 'closed';

/** How long Clipper may not answer before the tab says it closed (D148 point 6). */
const ClosedAfter = 10_000;
const PollEvery = 1_000;
/** One check of /api/status gives up after this long, so a request that hangs still counts toward ClosedAfter. */
const PollTimeout = 3_000;

type Snapshot = { state: Connection; generation: number };
type Handler = (event: HostEventDto) => void;

let snapshot: Snapshot = { state: 'connecting', generation: 0 };
const listeners = new Set<() => void>();
const handlers = new Set<Handler>();
let socket: WebSocket | null = null;
let polling: number | null = null;
let lostAt = 0;
let started = false;

/** L3.2 (D156): this page load's own id, on its event stream and on its project calls, so the Host knows which project each tab
 * shows; a reload is a new tab. */
export const tabId: string = crypto.randomUUID();

function publish(next: Partial<Snapshot>) {
  snapshot = { ...snapshot, ...next };
  listeners.forEach(listener => listener());
}

function open() {
  socket?.close();
  const address = new URL('/api/events/socket', window.location.href);
  address.searchParams.set('tab', tabId);
  address.protocol = address.protocol === 'https:' ? 'wss:' : 'ws:';
  const events = new WebSocket(address);
  socket = events;
  events.onopen = () => {
    if (socket !== events) return;
    const back = snapshot.state === 'reconnecting' || snapshot.state === 'closed';
    stopPolling();
    publish({ state: 'online', generation: back ? snapshot.generation + 1 : snapshot.generation });
  };
  events.onmessage = message => {
    let event: HostEventDto;
    try { event = JSON.parse(String(message.data)) as HostEventDto; } catch { return; }
    handlers.forEach(handler => handler(event));
  };
  events.onclose = () => {
    if (socket !== events) return;
    socket = null;
    lost();
  };
}

function lost() {
  if (snapshot.state === 'closed') return;
  // A stream that closes again while reconnecting (before it opened) goes on asking; the 10 s count from the first loss.
  if (snapshot.state !== 'reconnecting') {
    lostAt = Date.now();
    publish({ state: 'reconnecting' });
  }
  startPolling();
}

function startPolling() {
  stopPolling();
  polling = window.setInterval(async () => {
    try {
      const response = await fetch('/api/status', { credentials: 'same-origin', cache: 'no-store', signal: AbortSignal.timeout(PollTimeout) });
      if (response.ok) {
        stopPolling();
        open();
        return;
      }
      // 401/403: this tab's session with this Clipper is gone; it will not come back by itself.
      if (response.status === 401 || response.status === 403) lostAt = 0;
    } catch {
      // Not answering yet.
    }
    if (polling !== null && Date.now() - lostAt >= ClosedAfter) {
      stopPolling();
      publish({ state: 'closed' });
    }
  }, PollEvery);
}

function stopPolling() {
  if (polling !== null) window.clearInterval(polling);
  polling = null;
}

/** Opens the live link once, at the start of the page. */
export function startLive() {
  if (started) return;
  started = true;
  setTab(tabId);
  onUnreachable(() => { if (snapshot.state === 'online') lost(); });
  open();
}

/** «Volver a intentar» on the closed screen: check again for 10 s. */
export function retryLive() {
  lostAt = Date.now();
  publish({ state: 'reconnecting' });
  startPolling();
}

export function useConnection(): Snapshot {
  return useSyncExternalStore(listener => { listeners.add(listener); return () => listeners.delete(listener); }, () => snapshot);
}

/** Calls <handler> for every Host event of one of <kinds> while the component is shown. */
export function useHostEvents(kinds: readonly string[], handler: Handler) {
  const latest = useRef(handler);
  latest.current = handler;
  const key = kinds.join('|');
  useEffect(() => {
    const wanted = new Set(key.split('|'));
    const listener: Handler = event => { if (wanted.has(event.kind)) latest.current(event); };
    handlers.add(listener);
    return () => { handlers.delete(listener); };
  }, [key]);
}
