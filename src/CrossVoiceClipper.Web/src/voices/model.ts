// L3.3: the project's voices as the Desktop's VoicesViewModel keeps them: read from the Host after a voice, source, model or
// preparation change (at most one refresh every 400 ms, and calls that arrive while one runs folded into one more), whatever tab
// shows, since they give the Voces tab its badge and the hero its «Voces por confirmar» (51 A). The tab itself (Voices.tsx) reads
// its data from here.
import { useCallback, useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { ErrorCodes, HostEventKinds, type PreparationState, type ProjectVoicesDto } from '../generated/contracts';
import { useConnection, useHostEvents } from '../live';

export const PoolSize = 24;

export type ProjectVoices = {
  data: ProjectVoicesDto | null;
  /** Moves on after every refresh, so a character's page loads its detail again (the Desktop's LoadPanelAsync). */
  version: number;
  refresh: () => Promise<void>;
  /** «Otras 10». */
  more: () => Promise<void>;
};

/** The voices need the user: a question, a character with fewer references than needed and no answered source, or prepared
 * files and no characters yet (the Desktop's NeedsAttention). */
export function needsAttention(data: ProjectVoicesDto | null): boolean {
  if (!data) return false;
  return data.questions.length > 0
    || data.voices.some(v => v.state === 'NoReferences' || (v.state === 'NeedsMore' && v.answeredSources === 0))
    || (data.itemsPrepared > 0 && data.voices.length === 0);
}

export function useProjectVoices(projectId: string, voicesTab: boolean): ProjectVoices {
  const shell = useShell();
  const { generation } = useConnection();
  const [data, setData] = useState<ProjectVoicesDto | null>(null);
  const [version, setVersion] = useState(0);
  const poolSize = useRef(PoolSize);
  const running = useRef(false);
  const again = useRef(false);
  const soon = useRef<number | null>(null);
  const stages = useRef(new Map<string, PreparationState>());
  const alive = useRef(true);
  useEffect(() => { alive.current = true; return () => { alive.current = false; if (soon.current !== null) window.clearTimeout(soon.current); }; }, []);

  const refresh = useCallback(async () => {
    if (running.current) { again.current = true; return; }
    running.current = true;
    try {
      do {
        again.current = false;
        const next = await api.voices(projectId, poolSize.current);
        if (!alive.current) return;
        setData(next);
        setVersion(v => v + 1);
      } while (again.current);
    } catch (failure) {
      if (!(failure instanceof ApiError && (failure.code === ErrorCodes.ProjectNotFound || failure.code === ErrorCodes.LibraryRootUnavailable))) shell.showError(failure);
    } finally {
      running.current = false;
    }
  }, [projectId, shell]);

  const refreshSoon = useCallback(() => {
    if (soon.current !== null) return;
    soon.current = window.setTimeout(() => { soon.current = null; void refresh(); }, 400);
  }, [refresh]);

  useEffect(() => { void refresh(); }, [refresh, generation]);
  // Showing the tab reads the voices again, as the Desktop's SetTab does.
  useEffect(() => { if (voicesTab) void refresh(); }, [voicesTab, refresh]);

  const mine = (event: { data: Record<string, string> }) => !event.data.project || event.data.project === projectId;
  useHostEvents([HostEventKinds.VoicesChanged, HostEventKinds.SourcesChanged], event => { if (mine(event)) refreshSoon(); });
  // The audio models decide whether the voices can be prepared (51 sheet, case 2).
  const voicesTabRef = useRef(voicesTab);
  voicesTabRef.current = voicesTab;
  useHostEvents([HostEventKinds.ModelsChanged], () => { if (voicesTabRef.current) refreshSoon(); });
  // «preparation.progress»: a file that changes stage refreshes the tab (the percentage alone changes nothing here).
  useHostEvents([HostEventKinds.PreparationProgress], event => {
    if (!mine(event) || !event.data.item) return;
    const stage = event.data.stage as PreparationState;
    if (stages.current.get(event.data.item) === stage) return;
    stages.current.set(event.data.item, stage);
    if (voicesTabRef.current) refreshSoon();
  });

  const more = useCallback(() => {
    poolSize.current += 10;
    return refresh();
  }, [refresh]);

  return { data, version, refresh, more };
}
