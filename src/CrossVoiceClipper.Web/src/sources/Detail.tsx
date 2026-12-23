// L3.2: 43 A, the preview, range and language of a single file or link (the Desktop's SourceDetailViewModel one to one): the copy's
// waveform with blue edges to drag, «Todo el contenido» or «Solo un tramo», the two time fields, the range saved 450 ms after the
// last change, the language with the doubt's explanation, the track used, and the audio played from exact pieces the Host decodes.
import { useCallback, useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../api';
import { PcmPlayer } from '../audio';
import { Button, ErrorText, Pill } from '../components';
import { bytes } from '../display';
import type { ProjectSourcesDto, SourceDto } from '../generated/contracts';
import { errorHelp, errorTitle, t, tf } from '../i18n';
import { Icon } from '../icons';
import { clock, field, inPreparation, itemState, kind, languageName, linkKind, long, parseField, preparationKind, stateKind, trackUsed } from './text';
import { LanguageSelect } from './LanguageSelect';
import { Waveform } from './Waveform';

const MinRangeMs = 2000;

type Props = {
  projectId: string;
  source: SourceDto;
  onClose: () => void;
  onRemove: () => void;
  onLanguage: (code: string) => void;
  onReplace: (data: ProjectSourcesDto) => void;
};

function failure(error: unknown): string {
  const code = error instanceof ApiError ? error.code : 'unexpected';
  const args = error instanceof ApiError ? error.args : {};
  return errorTitle(code, args) + '. ' + errorHelp(code, args);
}

export function SourceDetail({ projectId, source, onClose, onRemove, onLanguage, onReplace }: Props) {
  const item = source.items[0]!;
  const duration = item.durationMs ?? 0;
  const [peaks, setPeaks] = useState<number[]>([]);
  const [ranged, setRanged] = useState(source.range !== null);
  const [start, setStart] = useState(source.range?.startMs ?? 0);
  const [end, setEnd] = useState(source.range?.endMs ?? duration);
  const [startText, setStartText] = useState(field(source.range?.startMs ?? 0));
  const [endText, setEndText] = useState(field(source.range?.endMs ?? duration));
  const [position, setPosition] = useState(0);
  const [playing, setPlaying] = useState(false);
  const [playError, setPlayError] = useState<string | null>(null);
  const [rangeError, setRangeError] = useState<string | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const player = useRef<PcmPlayer | null>(null);
  const saveTimer = useRef<number | null>(null);
  const pending = useRef<{ ranged: boolean; start: number; end: number } | null>(null);
  const state = useRef({ ranged, start, end, position, playing });
  state.current = { ranged, start, end, position, playing };

  // The copy's loudness, once.
  useEffect(() => {
    let cancelled = false;
    api.waveform(projectId, item.id, 1400).then(wave => { if (!cancelled) setPeaks(wave.peaks); }, error => { if (!cancelled) setLoadError(failure(error)); });
    return () => { cancelled = true; };
  }, [projectId, item.id]);

  const save = useCallback(async () => {
    const value = pending.current;
    pending.current = null;
    if (!value) return;
    const whole = !value.ranged || (value.start <= 0 && value.end >= duration);
    try {
      onReplace(await api.setSourceRange(projectId, source.id, whole ? null : value.start, whole ? null : value.end));
    } catch (error) {
      setRangeError(failure(error));
    }
  }, [projectId, source.id, duration, onReplace]);

  const schedule = (next: { ranged: boolean; start: number; end: number }) => {
    pending.current = next;
    setRangeError(null);
    if (saveTimer.current !== null) window.clearTimeout(saveTimer.current);
    saveTimer.current = window.setTimeout(() => { saveTimer.current = null; void save(); }, 450);
  };

  // A refresh of the sources: the range follows the Host unless a change is waiting to be saved.
  const stored = source.range;
  useEffect(() => {
    if (pending.current) return;
    setRanged(stored !== null);
    setStart(stored?.startMs ?? 0);
    setEnd(stored?.endMs ?? duration);
    setStartText(field(stored?.startMs ?? 0));
    setEndText(field(stored?.endMs ?? duration));
  }, [stored?.startMs, stored?.endMs, stored === null, duration]);

  const apply = (nextRanged: boolean, nextStart: number, nextEnd: number) => {
    setRanged(nextRanged);
    setStart(nextStart);
    setEnd(nextEnd);
    setStartText(field(nextStart));
    setEndText(field(nextEnd));
    schedule({ ranged: nextRanged, start: nextStart, end: nextEnd });
  };

  const chooseWhole = () => { if (ranged) apply(false, 0, duration); };
  const choosePart = () => {
    if (ranged) return;
    let a = start, b = end;
    if (a === 0 && b === duration) {
      a = Math.min(Math.floor(duration / 20), duration - MinRangeMs);
      b = duration - Math.min(Math.floor(duration / 20), duration - MinRangeMs - a);
    }
    apply(true, Math.max(0, a), Math.min(duration, b));
  };
  const moveRange = (a: number, b: number) => {
    const s = state.current;
    const nextStart = a !== s.start ? Math.min(Math.max(0, a), Math.max(0, s.end - MinRangeMs)) : s.start;
    const nextEnd = b !== s.end ? Math.max(Math.min(duration, b), Math.min(duration, s.start + MinRangeMs)) : s.end;
    if (nextStart === s.start && nextEnd === s.end && s.ranged) return;
    apply(true, nextStart, nextEnd);
  };
  const commitStart = () => {
    const ms = parseField(startText);
    if (ms !== null && ms < end) moveRange(ms, end);
    else setStartText(field(start));
  };
  const commitEnd = () => {
    const ms = parseField(endText);
    if (ms !== null && ms > start) moveRange(start, ms);
    else setEndText(field(end));
  };

  // Playback: pieces of the copy to the end of the file; the clock stops at the range's end as it is when reached (review 1).
  const startPlayer = useCallback((from: number) => {
    const p = player.current ??= new PcmPlayer();
    p.onEnded = () => { setPlaying(false); setPosition(p.positionMs); };
    p.onFailed = () => { setPlaying(false); setPlayError(t('Sources.Detail.PlayFailed')); };
    p.play((s, l, signal) => api.sourceAudio(projectId, item.id, s, l, signal), from, duration);
  }, [projectId, item.id, duration]);

  const togglePlay = useCallback(() => {
    const s = state.current;
    if (s.playing) {
      const at = player.current?.positionMs ?? s.position;
      player.current?.stop();
      setPlaying(false);
      setPosition(at);
      return;
    }
    if (item.audioPath === null) return;
    setPlayError(null);
    let from = s.position;
    if (s.ranged && (from < s.start || from >= s.end)) from = s.start;
    else if (from >= duration) from = 0;
    setPosition(from);
    setPlaying(true);
    startPlayer(from);
  }, [item.audioPath, duration, startPlayer]);

  const seek = (ms: number) => {
    const at = Math.min(Math.max(0, ms), duration);
    setPosition(at);
    if (state.current.playing) startPlayer(at);
  };

  useEffect(() => {
    if (!playing) return;
    const timer = window.setInterval(() => {
      const p = player.current;
      if (!p || !p.playing) return;
      const at = p.positionMs;
      const s = state.current;
      if (s.ranged && at >= s.end) {
        p.stop();
        setPlaying(false);
        setPosition(s.end);
        return;
      }
      setPosition(at);
    }, 80);
    return () => window.clearInterval(timer);
  }, [playing]);

  // The space bar plays and pauses, as the hint says (not while typing in a field).
  useEffect(() => {
    const key = (e: KeyboardEvent) => {
      const target = e.target as HTMLElement;
      if (e.key !== ' ' || target.tagName === 'INPUT' || target.tagName === 'SELECT' || target.tagName === 'TEXTAREA' || target.tagName === 'BUTTON' || document.querySelector('.scrim')) return;
      e.preventDefault();
      togglePlay();
    };
    window.addEventListener('keydown', key);
    return () => window.removeEventListener('keydown', key);
  }, [togglePlay]);

  // Closing the panel stops the audio, and a range still waiting is saved.
  useEffect(() => () => {
    player.current?.dispose();
    if (saveTimer.current !== null) {
      window.clearTimeout(saveTimer.current);
      void save();
    }
  }, [save]);

  const subtitle = tf(source.kind === 'Link' ? 'Sources.Detail.SubtitleLink' : 'Sources.Detail.SubtitleFile', {
    kind: source.kind === 'Link' ? linkKind(source.origin) : kind(source.kind),
    origin: source.uploaded ? t('Web.Sources.Uploaded') : source.origin,
    duration: clock(item.durationMs), size: bytes(item.audioBytes),
  });
  const track = trackUsed(item.track);
  const doubtful = item.language.doubtful;
  const code = item.language.code;
  const prep = inPreparation(item);
  return (
    <div className="panel source-detail" data-testid="SourceDetail">
      <div className="spread" style={{ alignItems: 'flex-start' }}>
        <div style={{ minWidth: 0 }}>
          <div className="section-title ellipsis" style={{ fontSize: 22 }} data-testid="SourceDetailTitle">{source.name}</div>
          <div className="small secondary" style={{ marginTop: 3 }}>{subtitle}</div>
          {track && <div className="small secondary" style={{ marginTop: 4 }} data-testid="SourceDetailTrack">{track}</div>}
        </div>
        <button type="button" className="close-x" onClick={onClose} title={t('Common.Close')} aria-label={t('Common.Close')} data-testid="SourceDetailClose"><Icon name="close" size={16} /></button>
      </div>
      <div className="row" style={{ marginTop: 12 }}>
        <Pill kind={prep ? preparationKind(item.preparation) : stateKind(item.state)}>{itemState(item, true)}</Pill>
        <Button kind="compact danger" onClick={onRemove} testId="SourceDetailRemove">{t('Sources.Menu.Remove')}</Button>
      </div>
      <div className="label" style={{ margin: '18px 0 6px' }}>{t('Sources.Detail.Language')}</div>
      <div className="row" style={{ alignItems: 'stretch', gap: 14 }}>
        <div style={{ width: 220 }}><LanguageSelect value={code} onChange={onLanguage} testId="SourceDetailLanguage" /></div>
        {doubtful && (
          <div className="banner warn grow" style={{ padding: '8px 12px' }} data-testid="SourceDetailDoubt">
            <Icon name="alert" color="var(--warning)" />
            <div className="grow">
              <div className="t" style={{ fontSize: 13 }}>{t('Sources.Detail.DoubtTitle')}</div>
              <div className="s small">{item.language.counted > 0
                ? tf('Sources.Detail.DoubtText', { agree: item.language.agreeing, total: item.language.counted, language: code ? languageName(code) : '—' })
                : t('Sources.Detail.DoubtNoSpeech')}</div>
            </div>
            {code && <Button kind="accent-outline" icon="check" onClick={() => onLanguage(code)} testId="SourceDetailConfirm">{tf('Sources.Detail.Confirm', { language: languageName(code) })}</Button>}
          </div>
        )}
      </div>
      <div className="spread" style={{ marginTop: 18 }}>
        <div className="row">
          <span className="label" style={{ marginBlock: '0 0', marginInline: '0 12px' }}>{t('Sources.Detail.Range')}</span>
          <div className="segment" role="radiogroup">
            <button type="button" role="radio" aria-checked={!ranged} className={!ranged ? 'on' : ''} onClick={chooseWhole} data-testid="RangeWhole">{t('Sources.Detail.Whole')}</button>
            <button type="button" role="radio" aria-checked={ranged} className={ranged ? 'on' : ''} onClick={choosePart} data-testid="RangePart">{t('Sources.Detail.Part')}</button>
          </div>
        </div>
        <span className="small secondary" data-testid="RangeUse">{tf('Sources.Detail.Use', { part: long(end - start), whole: long(duration) })}</span>
      </div>
      <div style={{ marginTop: 12 }}>
        <Waveform peaks={peaks} durationMs={duration} start={start} end={end} ranged={ranged} position={position} onRange={moveRange} onSeek={seek} />
        <div className="spread small muted" style={{ marginTop: 4 }}><span>{t('Sources.Detail.Zero')}</span><span>{clock(duration)}</span></div>
      </div>
      <div className="spread" style={{ marginTop: 12 }}>
        <div className="row">
          <button type="button" className="play-button" onClick={togglePlay} disabled={item.audioPath === null} title={t('Sources.Detail.Play')} aria-label={t('Sources.Detail.Play')}
            data-testid="SourcePlay" data-playing={playing ? 'true' : 'false'}>
            <Icon name={playing ? 'pause' : 'play'} size={18} />
          </button>
          <span style={{ fontWeight: 600, marginBlock: '0 0', marginInline: '12px 6px' }} data-testid="SourcePosition">{clock(position)}</span>
          <span className="secondary">{'/ ' + clock(duration)}</span>
        </div>
        <div className="row">
          <span className="small secondary">{t('Sources.Detail.From')}</span>
          <input className="field" style={{ width: 104 }} value={startText} onChange={e => setStartText(e.target.value)} onBlur={commitStart}
            onKeyDown={e => { if (e.key === 'Enter') commitStart(); }} aria-label={t('Sources.Detail.From')} data-testid="RangeStart" />
          <span className="small secondary">{t('Sources.Detail.To')}</span>
          <input className="field" style={{ width: 104 }} value={endText} onChange={e => setEndText(e.target.value)} onBlur={commitEnd}
            onKeyDown={e => { if (e.key === 'Enter') commitEnd(); }} aria-label={t('Sources.Detail.To')} data-testid="RangeEnd" />
        </div>
      </div>
      <div className="small muted" style={{ marginTop: 12 }}>{t('Sources.Detail.Hint')}</div>
      <ErrorText message={rangeError} testId="RangeError" />
      <ErrorText message={playError} testId="PlayError" />
      <ErrorText message={loadError} />
    </div>
  );
}
