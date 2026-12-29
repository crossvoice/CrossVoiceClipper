// L3.6: the project's «Exportación» tab (S8, screen 81 B with sheet 83, D120, D121, D166), the Desktop's ExportView and ExportViewModel
// one to one. On the left the profiles as cards, the character and the destination in the export folder (D117) with «Cambiar», which
// opens Clipper's folder window (121 A) instead of Windows' own; on the right what an export writes (the Overlay page of a .cvo, or the
// files of a folder and what changes against the previous export, D118), what stays out, the running or finished export with its
// progress, «Cancelar», «Abrir la carpeta» (the PC's file manager, through the Host) and «Copiar ruta», and the previous exports. An
// export runs in the Host, so every tab of the project shows the same one and leaving the tab does not stop it (D166 point 5). It needs
// no working project: a tab whose project waits for another tab (D156) exports as usual.
import { useCallback, useEffect, useRef, useState, type KeyboardEvent } from 'react';
import { layoutFor, useArrangement, useRoom } from '../arrange';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { Bar, Button, Cover, ErrorText } from '../components';
import { bytes, dateAndTime } from '../display';
import { FolderBrowser } from '../files/FolderBrowser';
import { ErrorCodes, HostEventKinds, type ExportPreviewDto, type ExportProfileDto, type ExportRunDto, type ExportStateDto, type ProjectDto } from '../generated/contracts';
import { errorHelp, errorTitle, number, t, tf, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { useConnection, useHostEvents } from '../live';
import { fileName, files, folderOf, formatName, historyResult, historyWhat, inSentence, quality, rate, summary, withoutExtension } from './text';

/** «exports.changed» and «clips.changed» read the tab again 300 ms after the last one, as the Desktop's refresh timer. */
const RefreshAfterMs = 300;
/** A change of profile or character asks for the preview 120 ms later, as the Desktop's preview timer. */
const PreviewAfterMs = 120;

/** The character chosen in the list: a voice, or every character of a folder (id null). Null before the first preview. */
type Chosen = { id: string | null } | null;

const errorLine = (code: string, args?: Record<string, string> | null) => errorTitle(code, args ?? undefined) + '. ' + errorHelp(code, args ?? undefined);

/** The choices' column, the gap, what the preview needs beside it, and the one column's width from which profiles go two by two. */
const ChoicesWidth = 400, Gap = 16, PreviewNeed = 720, TwoByTwo = 640;

export function ExportTab({ project }: { project: ProjectDto }) {
  const projectId = project.id;
  useLanguage();
  const shell = useShell();
  const { generation } = useConnection();
  const [state, setState] = useState<ExportStateDto | null>(null);
  const [data, setData] = useState<ExportPreviewDto | null>(null);
  const [profileId, setProfileId] = useState<string | null>(null);
  const [chosen, setChosen] = useState<Chosen>(null);
  const [error, setError] = useState<string | null>(null);
  const [dismissed, setDismissed] = useState<string | null>(null);
  const [picking, setPicking] = useState(false);
  const [starting, setStarting] = useState(false);
  // The vertical window (245 B): one column in the order things are chosen (profile, character, destination, what will be generated, the
  // action), then what will be generated, each panel as tall as what it holds; side by side while both fit, or as «Colocación» says.
  const box = useRef<HTMLDivElement>(null);
  const arrange = useArrangement('export');
  const room = useRoom(box, [state !== null]);
  // The latest values for the timers' callbacks.
  const current = useRef({ state, data, profileId, chosen });
  current.current = { state, data, profileId, chosen };
  const previewTicket = useRef(0);
  const refreshTimer = useRef<number | null>(null);
  const previewTimer = useRef<number | null>(null);
  // Characters the Host no longer knows (removed in Voces): the project's remembered character may be one of them, and asking for it again
  // would never end (review of L3.6).
  const refused = useRef(new Set<string>());

  const profile: ExportProfileDto | null = state?.profiles.find(p => p.id === profileId) ?? null;
  const isCvo = profile?.target === 'Cvo';

  const preview = useCallback(async () => {
    const { state: s, data: d, profileId: id, chosen: c } = current.current;
    const p = s?.profiles.find(x => x.id === id);
    if (!s || !p) return;
    const ticket = ++previewTicket.current;
    const cvo = p.target === 'Cvo';
    const known = (id: string | null | undefined) => (id && !refused.current.has(id) ? id : null);
    let voice = known(c?.id);
    // A .cvo needs a character: the one chosen, the last one, or the one with the most published clips.
    if (cvo && voice === null) voice = known(s.lastVoiceId) ?? known(mostPublished(d, refused.current)?.id);
    if (!cvo && c === null && !s.lastAllCharacters) voice = known(s.lastVoiceId);
    try {
      let next = await api.previewExport(projectId, { profileId: p.id, voiceId: voice });
      if (cvo && voice === null && next.characters.length > 0)
        next = await api.previewExport(projectId, { profileId: p.id, voiceId: mostPublished(next, refused.current)!.id });
      if (ticket !== previewTicket.current) return;
      setData(next);
      // The list shows the character the preview used, or its first entry.
      // (a folder's list starts with «Todos los personajes»).
      const matched = next.voiceId !== null && next.characters.some(x => x.id === next.voiceId);
      const shown: Chosen = matched ? { id: next.voiceId } : next.target === 'AudioFolder' ? { id: null } : next.characters[0] ? { id: next.characters[0].id } : null;
      current.current.chosen = shown;
      setChosen(shown);
    } catch (failure) {
      if (failure instanceof ApiError && failure.code === ErrorCodes.VoiceNotFound) {
        if (voice) refused.current.add(voice);
        if (ticket === previewTicket.current) { current.current.chosen = null; setChosen(null); previewSoon(); }
        return;
      }
      if (failure instanceof ApiError && (failure.code === ErrorCodes.ProjectNotFound || failure.code === ErrorCodes.LibraryRootUnavailable)) return;
      shell.showError(failure);
    }
    // previewSoon is stable (declared below with refs only).
  }, [projectId, shell]);

  const previewSoon = useCallback(() => {
    // One still on its way answers for what was chosen before: it must not put that back.
    previewTicket.current++;
    if (previewTimer.current !== null) window.clearTimeout(previewTimer.current);
    previewTimer.current = window.setTimeout(() => { previewTimer.current = null; void preview(); }, PreviewAfterMs);
  }, [preview]);

  const refresh = useCallback(async () => {
    try {
      const next = await api.exportState(projectId);
      const keep = current.current.profileId ?? next.lastProfileId;
      const id = next.profiles.find(p => p.id === keep)?.id ?? next.profiles[0]?.id ?? null;
      current.current = { ...current.current, state: next, profileId: id };
      setState(next);
      setProfileId(id);
      await preview();
    } catch (failure) {
      if (failure instanceof ApiError && (failure.code === ErrorCodes.ProjectNotFound || failure.code === ErrorCodes.LibraryRootUnavailable)) return;
      shell.showError(failure);
    }
  }, [projectId, preview, shell]);

  const refreshSoon = useCallback(() => {
    if (refreshTimer.current !== null) window.clearTimeout(refreshTimer.current);
    refreshTimer.current = window.setTimeout(() => { refreshTimer.current = null; void refresh(); }, RefreshAfterMs);
  }, [refresh]);

  useEffect(() => { void refresh(); }, [refresh, generation]);
  useEffect(() => () => {
    if (refreshTimer.current !== null) window.clearTimeout(refreshTimer.current);
    if (previewTimer.current !== null) window.clearTimeout(previewTimer.current);
  }, []);

  // S8: the profiles, the export folder or an export changed; what an export would write follows the Library. Another project's export
  // counts too: one export runs at a time, so this tab's «Exportar» waits for it and comes back when it ends (review of L3.6).
  useHostEvents([HostEventKinds.ExportsChanged], () => refreshSoon());
  useHostEvents([HostEventKinds.ClipsChanged, HostEventKinds.VoicesChanged], event => { if (event.data.project === projectId) refreshSoon(); });
  // A running export's progress, without a read of the whole tab.
  useHostEvents([HostEventKinds.ExportProgress], event => {
    if (event.data.project !== projectId) return;
    const done = Number.parseInt(event.data.done ?? '', 10);
    const total = Number.parseInt(event.data.total ?? '', 10);
    if (Number.isNaN(done) || Number.isNaN(total)) return;
    const run = current.current.state?.run;
    if (!run || run.outcome !== 'Running') { refreshSoon(); return; }
    setState(s => s && s.run ? { ...s, run: { ...s.run, done, total } } : s);
  });

  const chooseProfile = (id: string) => {
    if (id === profileId) return;
    current.current.profileId = id;
    setProfileId(id);
    previewSoon();
  };

  const chooseCharacter = (value: string) => {
    const next: Chosen = { id: value === '' ? null : value };
    current.current.chosen = next;
    setChosen(next);
    previewSoon();
  };

  const run: ExportRunDto | null = state?.run ?? null;
  const running = run?.outcome === 'Running';
  const visible = (outcome: ExportRunDto['outcome']) => run?.outcome === outcome && dismissed !== run.startedUtc;
  // The preview shown is the one of the profile and character chosen (none is on its way), as the export sends both.
  const previewFresh = data !== null && data.profileId === profileId && (chosen === null || chosen.id === data.voiceId);
  // «Abrir la carpeta» only where something was exported (my check of L3.6: a destination not written yet opened nothing).
  const openable = (run !== null && visible('Done')) || (data?.previousUtc ?? null) !== null;
  const canExport = data !== null && previewFresh && data.blocked === null && !running && !starting;

  const startExport = async () => {
    if (!profile || !data || !canExport) return;
    setError(null);
    setDismissed(null);
    setStarting(true);
    try {
      await api.startExport(projectId, { profileId: profile.id, voiceId: data.voiceId });
      await refresh();
    } catch (failure) {
      if (failure instanceof ApiError && (failure.code === ErrorCodes.ExportBlocked || failure.code === ErrorCodes.ExportFolderUnavailable || failure.code === ErrorCodes.ExportFolderInLibrary)) {
        setError(errorLine(failure.code, failure.args));
        await refresh();
      } else shell.showError(failure);
    } finally {
      setStarting(false);
    }
  };

  const cancelExport = async () => {
    try { await api.cancelExport(projectId); } catch (failure) { shell.showError(failure); }
  };

  /** «Cambiar»: the export folder is global (D117), so this changes the same setting as Ajustes. */
  const changeFolder = async (path: string) => {
    setPicking(false);
    try {
      await api.setExportFolder(path);
      setError(null);
      await refresh();
    } catch (failure) {
      if (failure instanceof ApiError) setError(errorLine(failure.code, failure.args));
      else shell.showError(failure);
    }
  };

  /** The finished export's folder, or the destination; the button waits until something was exported there. */
  const openFolder = async () => {
    const path = run && visible('Done') ? (run.target === 'Cvo' ? folderOf(run.path) : run.path) : data?.destination;
    if (!path) return;
    try { await api.reveal(path); } catch (failure) {
      if (!(failure instanceof ApiError && failure.code === ErrorCodes.FilesNotFound)) shell.showError(failure);
    }
  };

  const copyPath = async () => {
    if (!run) return;
    try { await navigator.clipboard.writeText(run.path); } catch (failure) { shell.showError(failure); }
  };

  if (!state) return <div className="panel center-fill" data-testid="ExportTab"><span className="spinner" /></div>;

  // The destination from the export folder's name down («Exportaciones\Mandalorian\WAV 48 kHz»); the full path is the tooltip.
  const destination = data?.destination ?? '';
  const root = state.folder.folder;
  const destinationShort = root && destination.toLowerCase().startsWith(root.toLowerCase())
    ? fileName(root.replace(/[\\/]+$/, '')) + destination.slice(root.replace(/[\\/]+$/, '').length)
    : destination;

  const characters = data?.characters ?? [];
  const empty = data?.voicelines.filter(v => v.variants === 0) ?? [];
  const leftOut: string[] = [];
  if (data) {
    if (empty.length > 0) leftOut.push(tf('Export.Out.Empty', { n: number(empty.length), names: empty.slice(0, 6).map(v => v.name).join(', ') }));
    if (data.longClips > 0) leftOut.push(tf('Export.Out.Long', { n: number(data.longClips) }));
    if (data.pending > 0) leftOut.push(tf('Export.Out.Pending', { n: number(data.pending) }));
    if (data.otherCategories > 0) leftOut.push(tf('Export.Out.Categories', { n: number(data.otherCategories) }));
  }

  const generatedTitle = !data || !profile ? '' : isCvo
    ? tf('Export.Generated.Cvo', { file: data.fileName ?? '', voicelines: number(data.voicelines.length), variants: number(data.files) })
    : tf('Export.Generated.Folder', { files: files(data.files), format: formatName(profile) });
  const generatedText = !profile ? '' : isCvo ? t('Export.Generated.CvoText')
    : tf('Export.Generated.FolderText', { quality: quality(profile), rate: rate(profile.sampleRate) });
  const exportText = !data ? t('Export.Action') : isCvo
    ? tf('Export.Action.Cvo', { file: data.fileName ?? '' }) : tf('Export.Action.Folder', { files: files(data.files) });
  const replaceNote = data?.previousUtc
    ? tf(isCvo ? 'Export.Replaces.Cvo' : 'Export.Replaces.Folder', { file: data.fileName ?? '', when: inSentence(data.previousUtc) }) : '';

  /** Why «Exportar» cannot run, in the user's words (83 case 5). */
  let blocked: string | null = null;
  if (data?.blocked) {
    const of = chosen?.id ? characters.find(c => c.id === chosen.id) : undefined;
    blocked = data.blocked === 'noClips' ? (of ? tf('Export.Blocked.NoClipsOf', { name: of.name, pending: number(of.pending) }) : t('Export.Blocked.NoClips'))
      : data.blocked === 'noCharacter' ? t('Export.Blocked.NoCharacter')
      : data.blocked === 'names' ? t('Export.Blocked.Names')
      : data.blocked === 'exporting' ? (running ? null : t('Export.Blocked.Exporting'))
      : t('Export.Blocked.Profile');
  }

  const runName = run ? (run.target === 'Cvo' ? fileName(run.path) : run.profileName) : '';
  const doneText = !run ? '' : run.target === 'Cvo'
    ? tf('Export.Done.Cvo', { voicelines: number(run.voicelines), variants: number(run.variants), size: bytes(run.bytes) })
    : run.sync ? tf('Export.Done.Sync', { added: number(run.sync.added), changed: number(run.sync.changed), removed: number(run.sync.removed), same: number(run.sync.same) })
    : tf('Export.Done.Folder', { files: files(run.variants), size: bytes(run.bytes) });
  const progress = run && run.total > 0 ? (100 * run.done) / run.total : 0;
  const sync = data?.sync ?? null;

  const layout = room.width === 0 ? 'beside' : layoutFor(arrange, room.width, room.height, room.width >= ChoicesWidth + Gap + PreviewNeed);
  const beside = layout === 'beside';
  const wide = !beside && room.width >= TwoByTwo;
  const swap = arrange.secondFirst;
  const summaryBlock = (
            <div className="export-summary" data-testid="ExportSummary">
              <div className="panel raised">
                <div className="small secondary">{t('Export.Generated')}</div>
                <div className="export-generated" data-testid="ExportGenerated">{generatedTitle}</div>
                <div className="small secondary" style={{ marginTop: 4 }}>{generatedText}</div>
              </div>
              {/* D254 (184 A): the project's cover goes in the .cvo, and how the Profile's card will look in Overlay. */}
              {isCvo && project.cover !== null && (
                <div style={{ marginTop: 12 }} data-testid="ExportCover">
                  <div className="row small secondary" style={{ gap: 8, alignItems: 'flex-start' }}><Icon name="image" size={15} color="var(--accent)" /><span>{t('Export.Cover.Note')}</span></div>
                  <div className="small secondary" style={{ margin: '12px 0 6px' }}>{t('Export.Cover.Looks')}</div>
                  <div className="export-cover-card">
                    <Cover name={project.name} size="lg" project={project} />
                    <span className="export-cover-name" data-testid="ExportProfileName">{data?.profileName ?? ''}</span>
                  </div>
                </div>
              )}
              {leftOut.length > 0 && (
                <div style={{ marginTop: 14 }}>
                  <div className="label">{t('Export.Out.Title')}</div>
                  <div data-testid="ExportLeftOut">
                    {leftOut.map(line => (
                      <div key={line} className="row small secondary" style={{ gap: 7, alignItems: 'flex-start', marginBottom: 6 }}>
                        <span style={{ marginTop: 2 }}><Icon name="info" size={13} color="var(--muted)" /></span><span>{line}</span>
                      </div>
                    ))}
                  </div>
                </div>
              )}
            </div>
  );
  // The action, with why it cannot run or what it replaces.
  const actionsBlock = (
        <div className="export-actions" data-testid="ExportActions">
          <Button kind="primary" icon="export" onClick={() => void startExport()} disabled={!canExport} testId="ExportStart">{exportText}</Button>
          <Button icon="folder" onClick={() => void openFolder()} disabled={!openable} testId="ExportOpenFolder">{t('Export.OpenFolder')}</Button>
          {blocked !== null
            ? <span className="warn-text export-note" data-testid="ExportBlocked">{blocked}</span>
            : <span className="small secondary export-note" data-testid="ExportReplaces">{replaceNote}</span>}
        </div>
  );

  return (
    <div ref={box} className={'export ' + layout + (wide ? ' wide' : '') + (swap ? ' swap' : '')} data-testid="ExportTab" data-layout={layout}>
      <div className="panel export-left" data-testid="ExportChoices">
        <div className="label">{t('Export.Profile')}</div>
        <div className="export-profiles" role="radiogroup" aria-label={t('Export.Profile')} data-testid="ExportProfiles">
          {state.profiles.map(p => (
            <button type="button" key={p.id} role="radio" aria-checked={p.id === profileId} className={'radio' + (p.id === profileId ? ' on' : '')}
              onClick={() => chooseProfile(p.id)} data-testid={'ExportProfile_' + p.id}>
              <span className="dot" />
              <span style={{ minWidth: 0 }}>
                <span className="strong" style={{ display: 'block' }}>{p.name}</span>
                <span className="small secondary ellipsis" style={{ display: 'block', marginTop: 2 }} title={summary(p) + (p.builtIn ? '' : ' · ' + t('Export.Profile.Yours'))}>
                  {summary(p) + (p.builtIn ? '' : ' · ' + t('Export.Profile.Yours'))}
                </span>
              </span>
            </button>
          ))}
        </div>
        <div className="export-fields">
          <div>
          <div className="label" style={{ marginTop: 10 }}>{t(isCvo ? 'Export.Character' : 'Export.Characters')}</div>
          <select className="field" value={chosen?.id ?? ''} onChange={e => chooseCharacter(e.target.value)} disabled={!data} onKeyDown={keepEscape}
            aria-label={t(isCvo ? 'Export.Character' : 'Export.Characters')} data-testid="ExportCharacter">
            {data?.target === 'AudioFolder' && <option value="">{tf('Export.AllCharacters.Count', { n: number(characters.reduce((a, c) => a + c.published, 0)) })}</option>}
            {characters.map(c => <option key={c.id} value={c.id}>{tf('Export.CharacterOption', { name: c.name, n: number(c.published) })}</option>)}
          </select>
          </div>
          <div data-testid="ExportDestinationField">
          <div className="label export-destination-label">{t('Export.Destination')}</div>
          <div className="row" style={{ gap: 8 }}>
            <div className="export-destination grow" title={destination}>
              <Icon name="folder" color="var(--secondary)" />
              <span className="ellipsis" data-testid="ExportDestination">{destinationShort}</span>
            </div>
            <Button onClick={() => setPicking(true)} testId="ExportChangeFolder">{t('Export.Folder.Change')}</Button>
          </div>
          <div className="small muted" style={{ marginTop: 6 }}>{t('Export.FolderNote')}</div>
          </div>
        </div>
        {!beside && summaryBlock}
        {!beside && actionsBlock}
      </div>

      <div className="panel export-right" data-testid="ExportPreview">
        <div className="subhead" style={{ marginBottom: 12 }}>{t('Export.Preview.Title')}</div>
        <div className="export-scroll">
          <div className="export-preview">
            <div>
              {isCvo && data && (
                <>
                  {/* Overlay's Classic look for the page a .cvo creates (D116); the colors are Overlay's preset. */}
                  <div className="overlay-page" data-testid="ExportOverlayPage">
                    <div className="spread" style={{ marginBottom: 8 }}>
                      <span className="overlay-page-name">{data.fileName ? withoutExtension(data.fileName) : ''}</span>
                      <span className="overlay-page-meta">{t('Export.Page.Meta')}</span>
                    </div>
                    <div className="overlay-lines">
                      {data.voicelines.map(v => (
                        <div key={v.categoryId} className={'overlay-line' + (v.variants === 0 ? ' empty' : '')} data-testid={'ExportVoiceline_' + v.categoryId}>
                          <span className="ellipsis">{v.name}</span><b>{v.variants === 0 ? '—' : number(v.variants)}</b>
                        </div>
                      ))}
                    </div>
                  </div>
                  <div className="small secondary" style={{ marginTop: 8 }}>{t('Export.Page.Note')}</div>
                </>
              )}
              {!isCvo && profile && (sync ? (
                <div>
                  <div className="small secondary" style={{ marginBottom: 6 }}>{data?.previousUtc ? tf('Export.Sync.Title', { when: inSentence(data.previousUtc) }) : ''}</div>
                  <div data-testid="ExportSync">
                    <SyncLine sign="+" kind="add" count={sync.added} text={t('Export.Sync.Added')} />
                    <SyncLine sign="↻" kind="chg" count={sync.changed} text={t('Export.Sync.Changed')} />
                    <SyncLine sign="−" kind="del" count={sync.removed} text={t('Export.Sync.Removed')} />
                    <SyncLine sign="=" kind="same" count={sync.same} text={t('Export.Sync.Same')} />
                    {sync.untouched > 0 && <SyncLine sign="!" kind="del" count={sync.untouched} text={t('Export.Sync.Untouched')} />}
                  </div>
                  <div className="small muted" style={{ marginTop: 4 }}>{t('Export.Sync.Note')}</div>
                </div>
              ) : <div className="small secondary" data-testid="ExportFirst">{t('Export.Folder.First')}</div>)}
            </div>
            {beside && summaryBlock}
          </div>

          {/* The export running or just ended (sheet 83). */}
          {run && running && (
            <div className="panel raised" style={{ marginTop: 16 }} data-testid="ExportRunning">
              <div className="spread">
                <span className="strong">{tf('Export.Running.Title', { name: runName })}</span>
                <span className="small secondary" data-testid="ExportProgressCount">{tf('Export.Running.Count', { done: number(run.done), total: number(run.total) })}</span>
              </div>
              <div style={{ margin: '8px 0' }}><Bar value={progress} /></div>
              <div className="spread">
                <span className="small secondary">{t(run.target === 'Cvo' || run.profileId === 'opus-ogg' ? 'Export.Running.Opus' : 'Export.Running.Files')}</span>
                <Button kind="compact" onClick={() => void cancelExport()} testId="ExportCancel">{t('Common.Cancel')}</Button>
              </div>
              <div className="small muted" style={{ marginTop: 6 }}>{t('Export.Running.Cancel')}</div>
            </div>
          )}
          {run && visible('Done') && (
            <div className="inline-info export-done" style={{ marginTop: 16 }} data-testid="ExportDone">
              <Icon name="check" size={18} color="var(--active)" />
              <div className="grow">
                <div className="strong">{tf('Export.Done.Title', { name: runName })}</div>
                <div className="small secondary" style={{ marginTop: 2 }} data-testid="ExportDoneText">{doneText}</div>
                {run.target === 'Cvo' && <div className="small secondary" style={{ marginTop: 6 }}>{t('Export.Done.CvoHint')}</div>}
                <div className="row" style={{ marginTop: 8 }}>
                  <Button kind="compact" icon="folder" onClick={() => void openFolder()} testId="ExportDoneOpenFolder">{t('Export.OpenFolder')}</Button>
                  <Button kind="compact" icon="copy" onClick={() => void copyPath()} testId="ExportCopyPath">{t('Export.CopyPath')}</Button>
                </div>
              </div>
              <button type="button" className="close-x" onClick={() => setDismissed(run.startedUtc)} title={t('Common.Close')} aria-label={t('Common.Close')} data-testid="ExportDoneClose"><Icon name="close" size={13} /></button>
            </div>
          )}
          {run && visible('Failed') && (
            <div className="banner err" role="alert" style={{ marginTop: 16 }} data-testid="ExportFailed">
              <Icon name="alert" size={20} color="var(--error)" />
              <div className="grow">
                <div className="s" style={{ marginTop: 0 }}>{run.error ? errorLine(run.error, run.errorArgs) : ''}</div>
                <div className="actions">
                  <Button kind="compact" onClick={() => void startExport()} disabled={!canExport} testId="ExportRetry">{t('Export.Retry')}</Button>
                  <Button kind="compact" onClick={() => setPicking(true)} testId="ExportFailedChangeFolder">{t('Export.Folder.Change')}</Button>
                </div>
              </div>
            </div>
          )}
          {run && visible('Cancelled') && <div className="small secondary" style={{ marginTop: 16 }} data-testid="ExportCancelled">{t('Export.Cancelled')}</div>}
          {error && <div style={{ marginTop: 16 }}><ErrorText message={error} testId="ExportError" /></div>}

          {state.history.length > 0 && (
            <div style={{ marginTop: 18 }}>
              <div className="label">{t('Export.History.Title')}</div>
              <div data-testid="ExportHistory">
                {state.history.map(h => (
                  <div key={h.id} className="export-history-row" title={h.path} data-testid="ExportHistoryRow">
                    <span className="small secondary">{dateAndTime(h.utc)}</span>
                    <span className="ellipsis" style={{ fontSize: 12.5 }}>{historyWhat(h)}</span>
                    <span className="small secondary">{historyResult(h)}</span>
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>

        {beside && actionsBlock}
      </div>
      {picking && (
        <FolderBrowser title={t('Export.Folder.Pick')} initial={state.folder.folder} action={t('Web.Files.Choose')}
          onChoose={path => void changeFolder(path)} onClose={() => setPicking(false)} testId="ExportFolderBrowser" />
      )}
    </div>
  );
}

function mostPublished(data: ExportPreviewDto | null, refused: Set<string>): { id: string } | undefined {
  const characters = data?.characters.filter(c => !refused.has(c.id)) ?? [];
  return [...characters].sort((a, b) => b.published - a.published)[0];
}

/** Firefox's Escape in a list can close the live connection (L3.2); the list keeps it. */
function keepEscape(e: KeyboardEvent<HTMLSelectElement>) {
  if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); }
}

function SyncLine({ sign, kind, count, text }: { sign: string; kind: 'add' | 'chg' | 'del' | 'same'; count: number; text: string }) {
  return (
    <div className="export-sync-row" data-testid={'ExportSync_' + kind}>
      <b className={'export-sign ' + kind}>{sign}</b>
      <b className="export-count">{number(count)}</b>
      <span>{text}</span>
    </div>
  );
}
