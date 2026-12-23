// The vertical window's «Colocación» (D285, 244 B), the Desktop's PanelArrangement: how a page with two panels places them.
// By the window they sit side by side while both keep their minimum and go one above the other in a page taller than wide; I can also choose
// side by side or one above the other, and which goes first. Each page keeps its choice in this browser.
import { useEffect, useLayoutEffect, useState, useSyncExternalStore, type RefObject } from 'react';

export type PanelPlace = 'window' | 'beside' | 'stacked';
/** What a page actually shows. */
export type PanelLayout = 'beside' | 'stacked' | 'turns';
export type ArrangedPage = 'library' | 'voices' | 'export' | 'summary' | 'sources' | 'extraction' | 'composer' | 'categories';

/** Catalog keys of «La lista primero» and «El clip primero», and the like, by page. */
export const OrderKeys: Record<ArrangedPage, [string, string]> = {
  library: ['Arrange.Library.ListFirst', 'Arrange.Library.ClipFirst'],
  voices: ['Arrange.Voices.VoicesFirst', 'Arrange.Voices.SamplesFirst'],
  export: ['Arrange.Export.ChoicesFirst', 'Arrange.Export.PageFirst'],
  // V3 (246, 243): the other pages with two panels.
  summary: ['Arrange.Summary.ProjectFirst', 'Arrange.Summary.DetailsFirst'],
  sources: ['Arrange.Sources.ListFirst', 'Arrange.Sources.FileFirst'],
  extraction: ['Arrange.Extraction.SourcesFirst', 'Arrange.Extraction.StartFirst'],
  composer: ['Arrange.Composer.ProposalsFirst', 'Arrange.Composer.InventoryFirst'],
  categories: ['Arrange.Categories.TemplatesFirst', 'Arrange.Categories.CategoryFirst'],
};

/** Pages that have two panels only now and then (Fuentes with a file open, Extracción before it starts) say so here, for «Colocación». */
const offered = new Set<ArrangedPage>();
const offerListeners = new Set<() => void>();

export function useOffer(page: ArrangedPage, on: boolean) {
  useEffect(() => {
    if (!on) return;
    offered.add(page);
    offerListeners.forEach(l => l());
    return () => { offered.delete(page); offerListeners.forEach(l => l()); };
  }, [page, on]);
}

export function useOffered(page: ArrangedPage | null): boolean {
  return useSyncExternalStore(l => { offerListeners.add(l); return () => { offerListeners.delete(l); }; }, () => page !== null && offered.has(page));
}

type Arrangement = { place: PanelPlace; secondFirst: boolean };

const key = (page: ArrangedPage) => `clipper.arrange.${page}`;

function read(page: ArrangedPage): Arrangement {
  try {
    const value = JSON.parse(window.localStorage.getItem(key(page)) ?? 'null') as Partial<Arrangement> | null;
    const place = value?.place === 'beside' || value?.place === 'stacked' ? value.place : 'window';
    return { place, secondFirst: value?.secondFirst === true };
  } catch {
    return { place: 'window', secondFirst: false };
  }
}

const current = new Map<ArrangedPage, Arrangement>();
const listeners = new Set<() => void>();

export function arrangement(page: ArrangedPage): Arrangement {
  let value = current.get(page);
  if (!value) { value = read(page); current.set(page, value); }
  return value;
}

export function setArrangement(page: ArrangedPage, change: Partial<Arrangement>) {
  const next = { ...arrangement(page), ...change };
  current.set(page, next);
  try { window.localStorage.setItem(key(page), JSON.stringify(next)); } catch { /* a convenience only */ }
  listeners.forEach(l => l());
}

export function useArrangement(page: ArrangedPage): Arrangement {
  return useSyncExternalStore(l => { listeners.add(l); return () => { listeners.delete(l); }; }, () => arrangement(page));
}

/** Side by side when chosen or by the window when both fit; one above the other when chosen, when side by side does not fit, or by the
 * window in a page taller than wide; else, where the page allows it (the Library), one at a time. */
export function layoutFor(value: Arrangement, width: number, height: number, fitsBeside: boolean, canTakeTurns = false): PanelLayout {
  if (value.place === 'beside') return fitsBeside ? 'beside' : 'stacked';
  if (value.place === 'stacked') return 'stacked';
  if (fitsBeside) return 'beside';
  return height >= width || !canTakeTurns ? 'stacked' : 'turns';
}

/** Voces side by side needs the characters' 330, the gap and the samples' 640. */
export const VoicesBeside = 330 + 18 + 640;

/** The least height a project's page is used at under the tabs; in a lower window the project's page scrolls as a whole, its header going up
 * out of sight. The Library's filters take two rows in a narrow page; Voces one above the other has its characters and their samples. */
export function pageLeast(tab: string, width: number, voices: Arrangement): number {
  if (tab === 'library' && width < 1000) return 480;
  if (tab === 'voices' && (voices.place === 'stacked' || width < VoicesBeside)) return 600;
  return 380;
}

/** The room an element is given, as it changes. */
export function useRoom(ref: RefObject<HTMLElement | null>, deps: unknown[] = []): { width: number; height: number } {
  const [room, setRoom] = useState({ width: 0, height: 0 });
  useLayoutEffect(() => {
    const element = ref.current;
    if (!element) return;
    const read = () => setRoom(r => (r.width === element.clientWidth && r.height === element.clientHeight ? r : { width: element.clientWidth, height: element.clientHeight }));
    read();
    const observer = new ResizeObserver(read);
    observer.observe(element);
    return () => observer.disconnect();
  }, deps);
  return room;
}

/** A size kept in this browser (a divider's place). */
export function readSize(name: string, fallback: number | null, min: number): number | null {
  try {
    const value = Number(window.localStorage.getItem(name));
    return Number.isFinite(value) && value >= min && value < 8000 ? value : fallback;
  } catch {
    return fallback;
  }
}

export function writeSize(name: string, value: number) {
  try { window.localStorage.setItem(name, String(Math.round(value))); } catch { /* a convenience only */ }
}
