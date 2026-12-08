// L3.2: 42 A with S9's 91 A, the Desktop's AddSourceDialog one to one: «Archivos», «Carpeta» and «Enlace». Files and folders are
// chosen in Clipper's folder window, which gives their paths (D157); a link is checked 600 ms after typing stops and added only
// once accepted; files or a folder that bring several audio tracks stay in the dialog at «Pista de audio» (D129, D131), with
// «Escuchar» 10 s of a track. Files dropped on the page and uploaded open the dialog at that step.
import { useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../api';
import { PcmPlayer } from '../audio';
import { Button, Dialog, DialogHead } from '../components';
import { bytes } from '../display';
import { ErrorCodes, MediaExtensionsAudio, MediaExtensionsVideo, type LinkCheckDto, type SourceKind, type SourcesAddedDto, type SourceTrackChoice, type TrackProbeDto } from '../generated/contracts';
import { errorHelp, errorTitle, plural, t, tf } from '../i18n';
import { Icon } from '../icons';
import { FolderBrowser } from '../files/FolderBrowser';
import { clock, trackDetail, trackLanguage, trackTitle } from './text';

export const MediaExtensions: string[] = [...MediaExtensionsVideo, ...MediaExtensionsAudio];

export type PendingTracks = { kind: SourceKind; paths: string[]; probe: TrackProbeDto; uploaded: boolean };

type Props = {
  projectId: string;
  /** 42 C's buttons: the files or folder window opens at once. */
  start?: 'files' | 'folder' | null;
  link?: string | null;
  pending?: PendingTracks | null;
  onAdded: (added: SourcesAddedDto) => void;
  onClose: () => void;
};

type Row = { key: string; number: string | null; title: string; detail: string; choice: SourceTrackChoice; listen: number | null; main: boolean };

function nameOf(path: string): string {
  const trimmed = path.replace(/[\\/]+$/, '');
  return trimmed.slice(Math.max(trimmed.lastIndexOf('/'), trimmed.lastIndexOf('\\')) + 1) || trimmed;
}

function folderOf(path: string): string {
  const cut = Math.max(path.lastIndexOf('/'), path.lastIndexOf('\\'));
  return cut > 0 ? path.slice(0, cut) : path;
}

/** The track step's rows: one per track when every file brings the same ones, otherwise one per language; the main track (or the
 * most common language) is chosen to start with (D131 point 5). */
function rowsOf(probe: TrackProbeDto): Row[] {
  if (probe.tracks.length > 0)
    return probe.tracks.map(track => ({
      key: 't' + track.index, number: String(track.index + 1), title: trackTitle(track), detail: trackDetail(track),
      choice: { index: track.index, language: track.language }, listen: track.index, main: track.main,
    }));
  return probe.languages.map((language, i) => ({
    key: 'l' + language.language, number: null, title: trackLanguage(language.language) ?? language.language,
    detail: tf('Sources.Add.Track.Files', { count: language.files, total: probe.withTracks }),
    choice: { index: language.sampleIndex ?? 0, language: language.language }, listen: language.sampleIndex ?? null, main: i === 0,
  }));
}

export function AddSourceDialog({ projectId, start = null, link: initialLink = null, pending: initialPending = null, onAdded, onClose }: Props) {
  const [tile, setTile] = useState<'files' | 'folder' | 'link' | null>(initialLink !== null ? 'link' : initialPending ? (initialPending.kind === 'Folder' ? 'folder' : 'files') : start);
  const [picker, setPicker] = useState<'files' | 'folder' | null>(start);
  const [link, setLink] = useState(initialLink ?? '');
  const [checking, setChecking] = useState(false);
  const [checked, setChecked] = useState<LinkCheckDto | null>(null);
  const [pending, setPending] = useState<PendingTracks | null>(initialPending);
  const [reading, setReading] = useState<{ kind: SourceKind; paths: string[] } | null>(null);
  const [choice, setChoice] = useState<SourceTrackChoice | null>(null);
  const [playingTrack, setPlayingTrack] = useState<number | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);
  const check = useRef<AbortController | null>(null);
  const player = useRef<PcmPlayer | null>(null);
  const linkBox = useRef<HTMLInputElement>(null);

  const rows = pending ? rowsOf(pending.probe) : [];
  useEffect(() => {
    if (!pending) return;
    const first = rowsOf(pending.probe).find(r => r.main) ?? rowsOf(pending.probe)[0];
    setChoice(first?.choice ?? null);
  }, [pending]);

  useEffect(() => () => { check.current?.abort(); player.current?.dispose(); }, []);

  // The link is checked 600 ms after typing stops; only an accepted link can be added.
  useEffect(() => {
    if (tile !== 'link') return;
    check.current?.abort();
    setChecked(null);
    setError(null);
    const url = link.trim();
    if (url.length === 0) { setChecking(false); return; }
    const timer = window.setTimeout(async () => {
      const abort = new AbortController();
      check.current = abort;
      setChecking(true);
      try {
        const result = await api.checkLink(url, abort.signal);
        if (abort.signal.aborted) return;
        if (!result.accepted) setError(new ApiError(result.refusalCode ?? ErrorCodes.LinkCheckFailed, {}, null, 409));
        else setChecked(result);
      } catch (failure) {
        if (!abort.signal.aborted && failure instanceof ApiError) setError(failure);
      } finally {
        if (check.current === abort) setChecking(false);
      }
    }, 600);
    return () => window.clearTimeout(timer);
  }, [link, tile]);

  useEffect(() => { if (tile === 'link') linkBox.current?.focus(); }, [tile]);

  const add = async (request: Parameters<typeof api.addSources>[1]) => {
    if (busy) return;
    setBusy(true);
    setError(null);
    try {
      onAdded(await api.addSources(projectId, request));
    } catch (failure) {
      setBusy(false);
      if (failure instanceof ApiError) setError(failure);
    }
  };

  /** Reads the tracks of what was chosen: nothing to ask adds it at once, as before S9; several tracks stay in the dialog. */
  const probeThenAdd = async (kind: SourceKind, paths: string[]) => {
    setError(null);
    setPending(null);
    setReading({ kind, paths });
    let probe: TrackProbeDto | null = null;
    // Review of S9: tracks that cannot be read never stop an add that worked before S9.
    try { probe = await api.probeTracks(projectId, kind, paths); } catch { probe = null; }
    setReading(null);
    if (!probe || probe.withTracks === 0) { await add({ kind, paths, url: null, track: null }); return; }
    setPending({ kind, paths, probe, uploaded: false });
  };

  const listen = (track: number) => {
    const p = player.current ??= new PcmPlayer();
    if (playingTrack === track && p.playing) { p.stop(); setPlayingTrack(null); return; }
    const sample = pending?.probe.sample;
    if (!sample) return;
    const from = Math.max(0, (pending?.probe.sampleDurationMs ?? 0) / 2 - 5_000);
    p.onEnded = () => setPlayingTrack(null);
    p.onFailed = () => setPlayingTrack(null);
    p.play((s, l, signal) => api.trackAudio(sample, track, s, Math.min(l, 30_000), signal), from, from + 10_000);
    setPlayingTrack(track);
  };

  const confirm = () => {
    player.current?.stop();
    setPlayingTrack(null);
    if (pending) void add({ kind: pending.kind, paths: pending.paths, url: null, track: choice });
    else if (checked) void add({ kind: 'Link', paths: null, url: checked.url, track: null });
  };

  const showing = pending ?? (reading ? { kind: reading.kind, paths: reading.paths } : null);
  const chosenText = showing
    ? showing.paths.length === 1
      ? tf('Sources.Add.Track.Chosen', { name: nameOf(showing.paths[0]!), path: pending?.uploaded ? t('Web.Sources.Uploaded') : showing.paths[0]! })
      : tf('Sources.Add.Track.ChosenFiles', { count: showing.paths.length, path: pending?.uploaded ? t('Web.Sources.Uploaded') : folderOf(showing.paths[0]!) })
    : '';
  const canAdd = !busy && (pending ? choice !== null : tile === 'link' && checked !== null);
  const pickTile = (which: 'files' | 'folder') => { setTile(which); setChecked(null); setError(null); setPicker(which); };

  return (
    <>
      <Dialog onClose={onClose} busy={busy} width={760} label={t('Sources.Add.Title')} testId="AddSourceDialog">
        <DialogHead title={t('Sources.Add.Title')} onClose={onClose} busy={busy} />
        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr 1fr', gap: 12, marginTop: 16 }}>
          <button type="button" className={'addtile' + (tile === 'files' ? ' on' : '')} onClick={() => pickTile('files')} disabled={busy} data-testid="AddFiles">
            <Icon name="film" size={22} color={tile === 'files' ? 'var(--accent)' : 'var(--secondary)'} />
            <span className="t">{t('Sources.Add.FilesTitle')}</span><span className="s">{t('Sources.Add.FilesText')}</span>
          </button>
          <button type="button" className={'addtile' + (tile === 'folder' ? ' on' : '')} onClick={() => pickTile('folder')} disabled={busy} data-testid="AddFolder">
            <Icon name="folder" size={22} color={tile === 'folder' ? 'var(--accent)' : 'var(--secondary)'} />
            <span className="t">{t('Sources.Add.FolderTitle')}</span><span className="s">{t('Sources.Add.FolderText')}</span>
          </button>
          <button type="button" className={'addtile' + (tile === 'link' ? ' on' : '')} onClick={() => { setTile('link'); setPending(null); setError(null); }} disabled={busy} data-testid="AddLink">
            <Icon name="link" size={22} color={tile === 'link' ? 'var(--accent)' : 'var(--secondary)'} />
            <span className="t">{t('Sources.Add.LinkTitle')}</span><span className="s">{t('Sources.Add.LinkText')}</span>
          </button>
        </div>

        {tile === 'link' && !pending && (
          <div style={{ marginTop: 16 }}>
            <div className="label">{t('Sources.Add.LinkLabel')}</div>
            <input ref={linkBox} className="field" style={{ width: '100%' }} value={link} placeholder={t('Sources.Add.LinkHint')} aria-label={t('Sources.Add.LinkLabel')}
              onChange={e => setLink(e.target.value)} onKeyDown={e => { if (e.key === 'Enter' && canAdd) confirm(); }} data-testid="LinkBox" />
            {checking && <div className="row small secondary" style={{ marginTop: 10 }} data-testid="LinkChecking"><span className="spinner small" />{t('Sources.Add.Checking')}</div>}
            {checked && (
              <div className="linkcard" style={{ marginTop: 14 }} data-testid="LinkCard">
                <div className="thumb"><Icon name="play" size={24} /><span className="dur">{clock(checked.durationMs)}</span></div>
                <div className="grow" style={{ minWidth: 0 }}>
                  <div className="ellipsis" style={{ fontWeight: 600, fontSize: 15 }} data-testid="LinkTitle">{checked.title ?? checked.url}</div>
                  <div className="small secondary" style={{ marginTop: 3 }}>{tf('Sources.Add.CardMeta', {
                    site: t(checked.site === 'twitch' ? 'Sources.Kind.Twitch' : 'Sources.Kind.YouTube'), uploader: checked.uploader ?? t('Sources.Unknown'),
                  })}</div>
                  <div className="row small" style={{ gap: 7, marginTop: 10 }}>
                    <Icon name="check" size={14} color="var(--active)" />
                    <span>{checked.audioBytesEstimate !== null ? tf('Sources.Add.CardAudio', { size: bytes(checked.audioBytesEstimate) }) : t('Sources.Add.CardAudioUnknown')}</span>
                  </div>
                </div>
              </div>
            )}
          </div>
        )}

        {showing && (
          <div style={{ marginTop: 16 }} data-testid="TrackPanel">
            <div className="panel raised row" style={{ padding: '10px 14px' }}>
              <Icon name={showing.kind === 'Folder' ? 'folder' : 'film'} color="var(--accent)" />
              <span className="grow ellipsis small" data-testid="TrackChosen">{chosenText}</span>
              {pending && !pending.uploaded && <Button kind="compact" onClick={() => setPicker(pending.kind === 'Folder' ? 'folder' : 'files')} disabled={busy} testId="TrackChange">{t('Sources.Add.Track.Change')}</Button>}
            </div>
            {reading && <div className="row small secondary" style={{ marginTop: 12 }} data-testid="TrackReading"><span className="spinner small" />{t('Sources.Add.Track.Reading')}</div>}
            {pending && (
              <>
                <div className="label" style={{ marginTop: 14 }}>{t('Sources.Add.Track.Label')}</div>
                <div className="small secondary" style={{ marginBottom: 8 }} data-testid="TrackLead">
                  {pending.probe.tracks.length > 0
                    ? pending.probe.files === 1
                      ? tf('Sources.Add.Track.LeadOne', { tracks: pending.probe.tracks.length })
                      : tf('Sources.Add.Track.LeadSame', { files: pending.probe.withTracks, tracks: pending.probe.tracks.length })
                    : tf('Sources.Add.Track.LeadLanguages', { files: pending.probe.withTracks })}
                </div>
                <div className="stack" role="radiogroup" aria-label={t('Sources.Add.Track.Label')} style={{ gap: 6 }}>
                  {rows.map(row => {
                    const on = choice !== null && choice.index === row.choice.index && choice.language === row.choice.language;
                    return (
                      <div key={row.key} role="radio" aria-checked={on} tabIndex={0} className={'radio' + (on ? ' on' : '')} style={{ alignItems: 'center' }} onClick={() => setChoice(row.choice)}
                        onKeyDown={e => { if (e.key === ' ' || e.key === 'Enter') { e.preventDefault(); setChoice(row.choice); } }} data-testid="AddTrackRow">
                        <span className="dot" style={{ marginTop: 0 }} />
                        {row.number && <span className="muted small" style={{ width: 18 }}>{row.number}</span>}
                        <div className="grow" style={{ minWidth: 0 }}>
                          <div style={{ fontSize: 15, fontWeight: 600 }}>{row.title}</div>
                          {row.detail && <div className="small secondary ellipsis" style={{ marginTop: 2 }}>{row.detail}</div>}
                        </div>
                        {row.listen !== null && pending.probe.sample && (
                          <Button kind="compact" onClick={() => listen(row.listen!)} testId="AddTrackListen">
                            {t(playingTrack === row.listen ? 'Sources.Add.Track.Stop' : 'Sources.Add.Track.Listen')}
                          </Button>
                        )}
                      </div>
                    );
                  })}
                </div>
                {pending.kind === 'Folder' && <div className="small muted" style={{ marginTop: 10 }}>{t('Sources.Add.Track.Later')}</div>}
              </>
            )}
          </div>
        )}

        {error && (
          <div className="banner err" role="alert" style={{ marginTop: 14 }} data-testid="AddSourceError">
            <Icon name="alert" color="var(--error)" />
            <div className="grow"><div className="t" style={{ fontSize: 14 }}>{errorTitle(error.code, error.args)}</div><div className="s">{errorHelp(error.code, error.args)}</div></div>
          </div>
        )}

        <div className="spread" style={{ marginTop: 18 }}>
          <span className="small muted">{pending ? t('Sources.Add.Track.OneTrack') : t('Web.Sources.Add.DropHint')}</span>
          <div className="row">
            <Button onClick={onClose} disabled={busy} testId="AddSourceCancel">{t('Common.Cancel')}</Button>
            <Button kind="primary" onClick={confirm} disabled={!canAdd} testId="AddSourceConfirm">{t('Sources.Add.Confirm')}</Button>
          </div>
        </div>
      </Dialog>
      {picker === 'files' && (
        <FolderBrowser title={t('Sources.Add.PickFiles')} mode="file" multiple extensions={MediaExtensions} action={t('Web.Sources.AddChosen')}
          onChoose={path => { setPicker(null); void probeThenAdd('File', [path]); }}
          onChooseMany={paths => { setPicker(null); void probeThenAdd('File', paths); }}
          onClose={() => { setPicker(null); if (start && !pending && !reading) onClose(); else if (!pending) setTile(null); }} testId="SourceFilePicker" />
      )}
      {picker === 'folder' && (
        <FolderBrowser title={t('Sources.Add.PickFolder')} mode="folder" action={t('Web.Files.Choose')}
          onChoose={path => { setPicker(null); void probeThenAdd('Folder', [path]); }}
          onClose={() => { setPicker(null); if (start && !pending && !reading) onClose(); else if (!pending) setTile(null); }} testId="SourceFolderPicker" />
      )}
    </>
  );
}

export function skippedNotice(skipped: string[]): string | null {
  return skipped.length === 0 ? null : plural('Sources.Skipped', skipped.length, { name: nameOf(skipped[0]!) });
}
