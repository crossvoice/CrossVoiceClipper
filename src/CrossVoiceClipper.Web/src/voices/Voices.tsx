// L3.3: the project's «Voces» tab (S4, screen 51 A with 52 A and 56 A, D85–D94, D160), the Desktop's VoicesView and VoicesViewModel
// one to one: «Por confirmar» («Muestras por asignar» and the single-voice questions) and the characters on the left; on the right the
// selected entry, with the character's meter pinned at the foot outside what scrolls; the 51 sheet's banners. The samples play in the
// browser from pieces the Host decodes exactly (D89), from a little before to a little after the phrase with a short fade (D94).
// Rows are kept by key, so an open name field, a focus or a slider being moved stay when another tab answers.
import { useCallback, useEffect, useRef, useState, type PointerEvent as ReactPointerEvent } from 'react';
import { layoutFor, readSize, useArrangement, useRoom, VoicesBeside, writeSize } from '../arrange';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { PcmPlayer } from '../audio';
import { Button, Pill, type PillKind } from '../components';
import { useConfirm } from '../confirm';
import { initials, percent as percentText } from '../display';
import {
  ErrorCodes, ProcessingLimits, VoiceStrictnessSteps, type AnsweredItemDto, type MomentVideoDto, type PhraseDto, type PhraseLabelKind,
  type MomentPhrasesDto, type NameSaidDto, type NewVoiceDto, type ProjectVoicesDto, type SingleVoiceQuestionDto, type VoiceCountDto, type VoiceDetailDto, type VoiceDto, type VoiceNamedDto,
} from '../generated/contracts';
import { errorHelp, errorTitle, plural, t, tf, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { MoreMenu } from '../menu';
import { useModelsSummary } from '../models/summary';
import { clock, linkKind } from '../sources/text';
import type { ProjectVoices } from './model';
import { duration, hasEnough, matchStep, nameError, seconds, stepLabel, stepLower, voiceError, isNameError, type Step } from './text';
import { VoiceNameDialog } from './VoiceNameDialog';

type Kind = 'pool' | 'character' | 'question' | 'newVoice';
type Selection = { kind: Kind; id: string };

const PoolId = '';
const sameSelection = (a: Selection | null, b: Selection | null) => a?.kind === b?.kind && a?.id === b?.id;

/** What every panel needs from the tab: the data, playback and the label call. */
type Context = {
  projectId: string;
  /** Moves on when a phrase is played, so its row lets an earlier error go (the Desktop's PlayCommand). */
  played: { id: string; at: number } | null;
  data: ProjectVoicesDto;
  version: number;
  playing: string | null;
  playFailed: string | null;
  /** ▶ on a row: its audio, or ■ (in a card's moment, the video from that phrase instead). */
  toggle: (phrase: PhraseDto) => void;
  /** Stops the audio (the moment's video carries its own sound). */
  stopAudio: () => void;
  /** <saved> is called once the Host has stored the answer, before the tab reads it again. */
  label: (phraseId: string, kind: PhraseLabelKind | null, voiceId: string | null, newName: string | null, saved?: () => void) => Promise<unknown>;
  refresh: () => Promise<void>;
};

function exists(data: ProjectVoicesDto, selection: Selection): boolean {
  if (selection.kind === 'character') return data.voices.some(v => v.id === selection.id);
  if (selection.kind === 'question') return data.questions.some(q => q.itemId === selection.id);
  if (selection.kind === 'newVoice') return (data.newVoices ?? []).some(n => n.id === selection.id);
  return true;
}

/** «Muestras por asignar» when it has samples, else what asks first, else the first character. */
function defaultSelection(data: ProjectVoicesDto): Selection {
  if (data.pool.length > 0) return { kind: 'pool', id: PoolId };
  if (data.questions.length > 0) return { kind: 'question', id: data.questions[0]!.itemId };
  if (data.voices.length > 0) return { kind: 'character', id: data.voices[0]!.id };
  return { kind: 'pool', id: PoolId };
}

const ListHeightKey = 'clipper.voicesListHeight';
/** The characters' column, the gap, and what the samples need beside it: the phrases' 320, the video's least and the panel. */
const ListWidth = 330, Gap = 18, EntryWidth = 230;
/** The least the characters and the samples are given one above the other; under their sum the page scrolls. */
const ListLeast = 150, PanelLeast = 420;

/** D314 (264): a character's bar of steps, one per reference it needs at least; green once it needs no more. */
function Steps({ voice, total }: { voice: VoiceDto; total: number }) {
  const enough = hasEnough(voice);
  return (
    <span className="voice-steps" data-testid="VoiceSteps" data-done={enough ? total : Math.min(voice.references, total)}>
      {Array.from({ length: total }, (_, i) => <i key={i} className={enough ? 'enough' : i < voice.references ? 'on' : ''} />)}
    </span>
  );
}

export function VoicesTab({ projectId, voices, onShowSources, onShowExtraction }: {
  projectId: string; voices: ProjectVoices; onShowSources: () => void; onShowExtraction: () => void;
}) {
  useLanguage();
  const shell = useShell();
  const models = useModelsSummary();
  const { data, version, refresh, more } = voices;
  const [selection, setSelection] = useState<Selection | null>(null);
  // A character to select as soon as the data has it: one just added, or answered for by name.
  const wanted = useRef<Selection | null>(null);
  const wantedName = useRef<string | null>(null);
  const [dialog, setDialog] = useState<{ rename: VoiceDto | null } | null>(null);
  const [confirmDialog, ask] = useConfirm();
  const [origins, setOrigins] = useState<Record<string, string>>({});
  // D278 (226): a possible new character just named, with «Deshacer».
  const [notice, setNotice] = useState<{ voiceId: string; text: string } | null>(null);
  // The vertical window (244 B): the characters beside the samples while both fit, above them in a page taller than wide, or as «Colocación»
  // says; one above the other, the line between them is dragged up and down and kept.
  const box = useRef<HTMLDivElement>(null);
  const arrange = useArrangement('voices');
  const room = useRoom(box, [voices.data !== null]);
  const [listHeight, setListHeight] = useState(() => readSize(ListHeightKey, null, 100));
  const dragging = useRef<{ at: number; size: number; now: number } | null>(null);

  // ------------------------------------------------------------------ playback (D89, D94)
  const player = useRef<PcmPlayer | null>(null);
  const [audioPlaying, setPlaying] = useState<string | null>(null);
  const [playFailed, setPlayFailed] = useState<string | null>(null);
  const [played, setPlayed] = useState<{ id: string; at: number } | null>(null);
  const playingRef = useRef<string | null>(null);
  const stopAudio = useCallback(() => {
    player.current?.stop();
    playingRef.current = null;
    setPlaying(null);
  }, []);
  const playAudio = useCallback((phrase: PhraseDto) => {
    if (phrase.audioPath === null) { setPlayFailed(phrase.id); return; }
    const p = player.current ??= new PcmPlayer();
    p.onEnded = () => { playingRef.current = null; setPlaying(null); };
    p.onFailed = () => { playingRef.current = null; setPlaying(null); setPlayFailed(phrase.id); };
    playingRef.current = phrase.id;
    setPlaying(phrase.id);
    p.play((start, length, signal) => api.sourceAudio(projectId, phrase.itemId, start, length, signal),
      phrase.playStartMs ?? phrase.startMs, phrase.playEndMs ?? phrase.endMs, true);
  }, [projectId]);
  const toggle = useCallback((phrase: PhraseDto) => {
    setPlayFailed(null);
    setPlayed({ id: phrase.id, at: Date.now() });
    if (playingRef.current === phrase.id) { stopAudio(); return; }
    stopAudio();
    playAudio(phrase);
  }, [stopAudio, playAudio]);
  const playing = audioPlaying;
  // Leaving the tab or the page stops what plays and lets the copy go.
  useEffect(() => () => { player.current?.dispose(); player.current = null; }, []);

  /** A label for a phrase (D87 point 4); null when it worked. «+ Otro personaje» gives a name. */
  const label = useCallback(async (phraseId: string, kind: PhraseLabelKind | null, voiceId: string | null, newName: string | null, saved?: () => void) => {
    // A suggestion that leaves the list stops sounding.
    if (playingRef.current === phraseId) stopAudio();
    try {
      await api.setPhraseLabel(projectId, phraseId, kind, voiceId, newName);
      saved?.();
    } catch (failure) {
      if (!isNameError(failure)) await refresh();
      return failure;
    }
    await refresh();
    return null;
  }, [projectId, refresh, stopAudio]);

  // ------------------------------------------------------------------ selection
  useEffect(() => {
    if (!data) return;
    let next = selection;
    if (wantedName.current !== null) {
      const name = wantedName.current.toLowerCase();
      const named = data.voices.find(v => v.name.toLowerCase() === name);
      if (named) { wanted.current = { kind: 'character', id: named.id }; wantedName.current = null; }
    }
    if (wanted.current && exists(data, wanted.current)) { next = wanted.current; wanted.current = null; }
    if (!next || !exists(data, next)) next = defaultSelection(data);
    if (!sameSelection(next, selection)) setSelection(next);
  }, [data, selection]);
  const current = data && selection && exists(data, selection) ? selection : data ? defaultSelection(data) : null;
  const choose = (next: Selection) => {
    wanted.current = null;
    wantedName.current = null;
    setSelection(next);
  };
  // Another panel stops what plays.
  const panelKey = current ? current.kind + ':' + current.id : '';
  useEffect(() => { stopAudio(); }, [panelKey, stopAudio]);

  // A link's question says what kind of link it is, as Fuentes does.
  const linkSources = data?.questions.filter(q => q.sourceKind === 'Link').map(q => q.sourceId).join('|') ?? '';
  useEffect(() => {
    if (!linkSources) return;
    let cancelled = false;
    api.sources(projectId).then(s => {
      if (!cancelled) setOrigins(Object.fromEntries(s.sources.map(x => [x.id, x.origin])));
    }, () => {});
    return () => { cancelled = true; };
  }, [projectId, linkSources]);
  const kindText = (question: SingleVoiceQuestionDto) => question.sourceKind === 'Folder' ? t('Sources.Kind.Episode')
    : question.sourceKind === 'Link' ? (origins[question.sourceId] ? linkKind(origins[question.sourceId]!) : t('Sources.Kind.Link'))
    : t('Sources.Kind.File');

  if (!data || !current) return <div className="center-fill"><span className="spinner" /></div>;

  const ctx: Context = { projectId, played, data, version, playing, playFailed, toggle, stopAudio, label, refresh };

  // ------------------------------------------------------------------ actions
  const remove = async (voice: VoiceDto) => {
    let text = voice.references > 0 ? plural('Voices.Remove.Text', voice.references) : t('Voices.Remove.TextNone');
    if (voice.answeredSources > 0) text += ' ' + tf('Voices.Remove.Answers', { name: voice.name });
    const removed = await ask({
      caption: t('Voices.Remove.Caption'), question: tf('Voices.Remove.Question', { name: voice.name }), consequence: text,
      action: t('Voices.Remove.Action'), danger: true, run: () => api.removeVoice(projectId, voice.id),
    });
    if (!removed) return;
    setSelection(null);
    await refresh();
  };
  const answer = async (itemId: string, voiceId: string | null, newName: string | null) => {
    await api.answerSource(projectId, itemId, voiceId, newName);
    if (voiceId) wanted.current = { kind: 'character', id: voiceId };
    else wantedName.current = newName;
    await refresh();
  };
  const decline = async (itemId: string) => {
    await api.declineSingleVoice(projectId, itemId);
    setSelection(null);
    await refresh();
  };
  // D278 (225 A2): a voice I keep saying «No» to, named (its «No» become references), undone or set aside.
  const nameNewVoice = async (offer: NewVoiceDto, voiceId: string | null, newName: string | null) => {
    const named = await api.nameNewVoice(projectId, offer.phraseIds, voiceId, newName);
    setNotice({
      voiceId: named.id,
      text: voiceId === null ? plural('Voices.NewVoice.Created', offer.phraseIds.length, { name: named.name })
        : plural('Voices.NewVoice.Added', offer.phraseIds.length, { name: named.name }),
    });
    wanted.current = { kind: 'character', id: named.id };
    await refresh();
  };
  const undoNewVoice = async (voiceId: string) => {
    try { await api.undoNewVoice(projectId, voiceId); } catch (failure) { shell.showError(failure); }
    setNotice(null);
    setSelection(null);
    await refresh();
  };
  const setAsideNewVoice = async (offer: NewVoiceDto) => {
    await api.setAsideNewVoice(projectId, offer.phraseIds);
    setSelection(null);
    await refresh();
  };

  // ------------------------------------------------------------------ the left panel's entries
  const steps = data.enough?.references ?? 10;
  // The one more answers help most, told once the character shown needs no more (D314).
  const next = current.kind === 'character' && hasEnough(data.voices.find(v => v.id === current.id)) ? data.enough?.next ?? null : null;
  const entryLine = (s: Selection): string => {
    if (s.kind === 'character') {
      const voice = data.voices.find(v => v.id === s.id);
      if (!voice) return '';
      if (voice.references === 0) return t('Voices.Entry.None');
      const count = voice.references < steps && !hasEnough(voice) ? tf('Voices.Character.Progress', { count: voice.references, min: steps })
        : plural('Voices.Entry.References', voice.references);
      return voice.strictness.automatic ? count : tf('Voices.Join', { first: count, second: tf('Voices.Entry.Step', { step: stepLower(voice.strictness) }) });
    }
    if (s.kind === 'question') {
      const question = data.questions.find(q => q.itemId === s.id);
      return question ? tf('Voices.Question.Line', { kind: kindText(question) }) : '';
    }
    if (s.kind === 'newVoice') {
      const offer = (data.newVoices ?? []).find(n => n.id === s.id);
      return offer ? tf('Voices.NewVoice.Line', { answers: plural('Voices.NewVoice.Answers', offer.phraseIds.length), files: plural('Voices.NewVoice.Files', offer.items) }) : '';
    }
    const files = plural('Voices.Pool.Files', data.itemsPrepared);
    return data.pool.length === 0 ? files : tf('Voices.Pool.Entry', { assigned: data.poolAssigned, total: data.pool.length, files });
  };
  const entryState = (s: Selection): [string, string] => {
    if (s.kind === 'question') return [t('Voices.Question.State'), 'var(--warning)'];
    if (s.kind === 'newVoice') return [t('Voices.NewVoice.State'), 'var(--warning)'];
    if (s.kind === 'pool') return ['', 'var(--warning)'];
    const voice = data.voices.find(v => v.id === s.id);
    if (voice && voice.state !== 'AnsweredOnly' && hasEnough(voice)) return [t('Voices.State.Enough'), 'var(--active)'];
    if (voice && voice.id === next) return [t('Voices.State.Next'), 'var(--accent)'];
    switch (voice?.state) {
      case 'Recognized': return [t('Voices.State.RecognizedLearning'), 'var(--active)'];
      case 'NeedsMore': return [t('Voices.State.NeedsMore'), 'var(--warning)'];
      case 'AnsweredOnly': return [t('Voices.State.AnsweredOnly'), 'var(--active)'];
      case 'NoReferences': return voice.searchesName ? [t('Voices.Named.State'), 'var(--accent)'] : [t('Voices.State.NoReferences'), 'var(--muted)'];
      default: return ['', 'var(--muted)'];
    }
  };
  const entry = (s: Selection, title: string) => {
    const on = sameSelection(s, current);
    const [state, color] = entryState(s);
    const voice = s.kind === 'character' ? data.voices.find(v => v.id === s.id) : undefined;
    return (
      <button type="button" key={s.kind + s.id} className={'voice-entry' + (on ? ' on' : '')} aria-pressed={on} onClick={() => choose(s)}
        data-testid={s.kind === 'character' ? 'VoiceEntry' : s.kind === 'question' ? 'QuestionEntry' : s.kind === 'newVoice' ? 'NewVoiceEntry' : 'PoolEntry'}>
        {s.kind === 'character'
          ? <span className="voice-avatar">{initials(title)}</span>
          : <span className="voice-avatar dashed"><Icon name={s.kind === 'question' ? 'mic' : s.kind === 'newVoice' ? 'voiceQuestion' : 'wave'} size={16}
            color={s.kind === 'newVoice' ? 'var(--warning)' : 'var(--accent)'} /></span>}
        <span className="grow">
          <span className="strong ellipsis" style={{ display: 'block', fontSize: 15 }}>{title}</span>
          <span className="secondary" style={{ display: 'block', fontSize: 13, marginTop: 2 }}>{entryLine(s)}</span>
          {voice && voice.state !== 'AnsweredOnly' && <Steps voice={voice} total={steps} />}
          {state && <span style={{ display: 'block', fontSize: 13, marginTop: 3, color }} data-testid="VoiceEntryState">{state}</span>}
        </span>
      </button>
    );
  };

  const readyText = (): string => {
    if (data.voices.every(hasEnough)) return t('Voices.Ready.All');
    const missing = data.voices.filter(v => v.state === 'NoReferences' || v.state === 'NeedsMore');
    return missing.length === 0 ? t('Voices.Ready.Others') : missing.length === 1 ? tf('Voices.Ready.MissingName', { name: missing[0]!.name })
      : plural('Voices.Ready.Missing', missing.length);
  };

  const isQuestion = current.kind === 'question' || current.kind === 'newVoice';
  const layout = room.width === 0 ? 'beside' : layoutFor(arrange, room.width, room.height, room.width >= VoicesBeside);
  const swap = arrange.secondFirst;
  // What the characters need above the samples, at most 45 % of the page, unless the line was left elsewhere.
  const perRow = Math.min(Math.max(Math.floor((room.width - 16) / EntryWidth), 1), 4);
  const pending = 1 + (data.newVoices ?? []).length + data.questions.length;
  // A character's entry has its bar of steps too (D314), and a question's line may take two.
  const needed = 56 + 2 * 28 + 104 * (Math.ceil(data.voices.length / perRow) + Math.ceil(pending / perRow)) + 12;
  // A page too low for both scrolls: the characters at what they need up to 300, the samples at the least they are used at.
  const low = layout === 'stacked' && room.height < ListLeast + Gap + PanelLeast;
  const list = low ? Math.min(Math.max(listHeight ?? Math.min(needed, 300), ListLeast), 400)
    : Math.min(Math.max(listHeight ?? Math.min(needed, room.height * 0.45), ListLeast), Math.max(ListLeast, room.height - Gap - PanelLeast));
  const samples = low ? `${PanelLeast}px` : 'minmax(0, 1fr)';
  const style = layout === 'beside' ? { gridTemplateColumns: swap ? `minmax(0, 1fr) ${ListWidth}px` : `${ListWidth}px minmax(0, 1fr)` }
    : { gridTemplateColumns: 'minmax(0, 1fr)', gridTemplateRows: swap ? `${samples} ${Gap}px ${list}px` : `${list}px ${Gap}px ${samples}`, gap: 0, overflowY: low ? 'auto' as const : undefined };
  const down = (e: ReactPointerEvent<HTMLDivElement>) => {
    if (e.button !== 0) return;
    e.preventDefault();
    dragging.current = { at: e.clientY, size: list, now: list };
    e.currentTarget.setPointerCapture(e.pointerId);
  };
  const move = (e: ReactPointerEvent<HTMLDivElement>) => {
    const start = dragging.current;
    if (!start) return;
    start.now = Math.round(Math.min(Math.max(start.size + (e.clientY - start.at) * (swap ? -1 : 1), ListLeast), low ? 400 : Math.max(ListLeast, room.height - Gap - PanelLeast)));
    setListHeight(start.now);
  };
  const up = () => {
    const ended = dragging.current;
    if (!ended) return;
    dragging.current = null;
    writeSize(ListHeightKey, ended.now);
  };
  return (
    <div ref={box} className={'voices ' + layout} style={style} data-testid="VoicesTab" data-layout={layout} data-low={low}>
      <div className="library-divider rows" title={t('Voices.Divider')} aria-label={t('Voices.Divider')} role="separator" aria-orientation="horizontal" hidden={layout === 'beside'} style={{ order: 1 }}
        onPointerDown={down} onPointerMove={move} onPointerUp={up} onPointerCancel={up} data-testid="VoicesDivider"><i /></div>
      <div className="panel voices-list" style={{ order: swap ? 2 : 0 }} data-testid="VoicesList">
        <div className="spread" style={{ paddingBlock: '16px 4px', paddingInline: '20px 16px' }}>
          <div className="section-title">{t('Voices.Title')}</div>
          <Button kind="compact" icon="plus" onClick={() => setDialog({ rename: null })} testId="AddCharacter">{t('Voices.Add')}</Button>
        </div>
        {/* M2: the characters first; a project of many sources can ask dozens of single-voice questions, which buried them. */}
        <div className="voices-list-scroll">
          <div className="voices-eyebrow">{t('Voices.Characters')}</div>
          {data.voices.length === 0 && (
            <div className="small muted" style={{ margin: '0 12px 8px', fontSize: 13 }}>{t(data.questions.length > 0 ? 'Voices.NoCharactersQuestion' : 'Voices.NoCharacters')}</div>
          )}
          <div data-testid="VoicesCharacters">{data.voices.map(v => entry({ kind: 'character', id: v.id }, v.name))}</div>
          <div className="voices-eyebrow">{t('Voices.Pending')}</div>
          <div data-testid="VoicesPending">
            {entry({ kind: 'pool', id: PoolId }, t('Voices.Pool.Title'))}
            {(data.newVoices ?? []).map(n => entry({ kind: 'newVoice', id: n.id }, t('Voices.NewVoice.EntryTitle')))}
            {data.questions.map(q => entry({ kind: 'question', id: q.itemId }, q.itemName))}
          </div>
        </div>
        {/* D314 (264 C): how many need no more answers. Not above the samples, where the list has no room for it. */}
        {layout === 'beside' && (data.enough?.ready ?? 0) > 0 && (
          <div className="voices-ready" data-testid="VoicesReady">
            <div className="divider" style={{ margin: '0 0 12px' }} />
            <div className="strong" style={{ fontSize: 15 }}>{plural('Voices.Ready', data.voices.length, { ready: data.enough!.ready })}</div>
            <div className="secondary" style={{ fontSize: 13, margin: '3px 0 10px' }}>{readyText()}</div>
            <Button kind="compact" icon="chevronRight" onClick={onShowExtraction} testId="VoicesShowExtraction">{t('Clips.Empty.Show')}</Button>
          </div>
        )}
      </div>

      <div className={'panel voices-panel' + (isQuestion ? ' question' : '')} style={{ order: swap ? 0 : 2 }} data-testid="VoicesPanel">
        {(!data.modelsReady || data.restartedItem !== null || notice !== null) && (
          <div className="stack" style={{ gap: 4, paddingBlock: '18px 0', paddingInline: '22px 24px' }}>
            {notice !== null && (
              <div className="banner info" data-testid="NewVoiceNotice">
                <Icon name="check" size={16} color="var(--active)" />
                <div className="grow">
                  <span className="strong">{notice.text}</span>
                  {' · '}<Button kind="link" onClick={() => void undoNewVoice(notice.voiceId)} testId="NewVoiceUndo">{t('Voices.Deck.Undo')}</Button>
                </div>
              </div>
            )}
            {!data.modelsReady && (
              <div className="banner warn" data-testid="VoicesModelsMissing">
                <Icon name="alert" size={18} color="var(--warning)" />
                <div className="grow">
                  <div className="strong">{t('Voices.Models.Title')}</div>
                  <div className="secondary" style={{ fontSize: 13, marginTop: 2 }}>
                    {models.downloading ? tf('Voices.Models.Downloading', { percent: percentText(models.percent) }) : t('Voices.Models.Text')}
                  </div>
                </div>
                <Button kind="link" onClick={shell.showModels} testId="VoicesShowModels">{t('Voices.Models.Show')}</Button>
              </div>
            )}
            {data.restartedItem !== null && (
              <div className="banner warn" data-testid="VoicesRestarted">
                <Icon name="refresh" size={18} color="var(--warning)" />
                <div className="grow">
                  <div className="strong">{t('Voices.Restarted.Title')}</div>
                  <div className="secondary" style={{ fontSize: 13, marginTop: 2 }}>{tf('Voices.Restarted.Text', { file: data.restartedItem })}</div>
                </div>
              </div>
            )}
          </div>
        )}
        {current.kind === 'pool' && <PoolPanel ctx={ctx} onMore={more} onShowSources={onShowSources} />}
        {current.kind === 'character' && (
          <CharacterPanel key={current.id} ctx={ctx} voiceId={current.id} onShowSamples={() => choose({ kind: 'pool', id: PoolId })}
            onShowCharacter={id => choose({ kind: 'character', id })} onShowExtraction={onShowExtraction}
            onRename={voice => setDialog({ rename: voice })} onRemove={voice => void remove(voice)} />
        )}
        {current.kind === 'question' && (() => {
          const question = data.questions.find(q => q.itemId === current.id)!;
          return <QuestionPanel key={current.id} ctx={ctx} question={question} onAnswer={answer} onDecline={decline} />;
        })()}
        {current.kind === 'newVoice' && (() => {
          const offer = (data.newVoices ?? []).find(n => n.id === current.id)!;
          return <NewVoicePanel key={current.id} ctx={ctx} offer={offer} onName={nameNewVoice} onSetAside={setAsideNewVoice} />;
        })()}
      </div>
      {dialog && (
        <VoiceNameDialog projectId={projectId} rename={dialog.rename} onClose={() => setDialog(null)}
          onDone={voice => {
            const added = dialog.rename === null;
            setDialog(null);
            if (added) wanted.current = { kind: 'character', id: voice.id };
            void refresh();
          }} />
      )}
      {confirmDialog}
    </div>
  );
}

// ==================================================================== one card at a time (165 B2, D224)

/** The moment the card shows: its cut once the Host has it, or why there is no video. */
type Moment = {
  phrase: PhraseDto;
  info: MomentVideoDto | null;
  loading: boolean;
  failure: unknown;
  /** The browser could not play the cut (a browser without H.264). */
  playerFailed: boolean;
  /** Where the video is, from the window's start. */
  positionMs: number;
};

/** «8:03.7»: a phrase's time to the tenth of a second (164 A). */
function tenths(ms: number): string {
  const total = Math.max(0, Math.floor(ms / 100));
  const tenth = total % 10;
  const seconds = Math.floor(total / 10) % 60;
  const minutes = Math.floor(total / 600) % 60;
  const hours = Math.floor(total / 36000);
  const ss = String(seconds).padStart(2, '0');
  return hours > 0 ? `${hours}:${String(minutes).padStart(2, '0')}:${ss}.${tenth}` : `${minutes}:${ss}.${tenth}`;
}

/** One answer of the card: its text, the label it stores, and whether it is the card's answer now. */
type CardAnswer = { text: string; kind: PhraseLabelKind | 'add'; voiceId: string | null; on: boolean; testId: string };

/** The answers a card offers, numbered 1–n: a sample's «¿Quién habla?» (the characters, «+ Otro personaje», «No es de la lista», «Varias
 * voces»), or a suggestion's «Es X», «Es X, con ruido», «No está claro» and «No» (D90–D92). */
function cardAnswers(kind: 'pool' | 'suggestions', voice: VoiceDto | null, voices: VoiceDto[], label: PhraseLabelKind | null, labelVoice: string | null): CardAnswer[] {
  if (kind === 'suggestions' && voice) {
    return [
      { text: tf('Voices.Suggestion.Yes', { name: voice.name }), kind: 'Voice', voiceId: voice.id, on: label === 'Voice' && labelVoice === voice.id, testId: 'CardAnswerYes' },
      { text: tf('Voices.Suggestion.Noisy', { name: voice.name }), kind: 'Noisy', voiceId: voice.id, on: label === 'Noisy' && labelVoice === voice.id, testId: 'CardAnswerNoisy' },
      { text: t('Voices.Suggestion.Unclear'), kind: 'Mixed', voiceId: null, on: label === 'Mixed', testId: 'CardAnswerUnclear' },
      { text: t('Voices.Suggestion.No'), kind: 'Other', voiceId: voice.id, on: label === 'Other', testId: 'CardAnswerNo' },
      // Not the suggested character but another one: the same answer as on the moment's other rows.
      ...voices.filter(v => v.id !== voice.id).map(v => ({ text: v.name, kind: 'Voice' as const, voiceId: v.id, on: (label === 'Voice' || label === 'Noisy') && labelVoice === v.id, testId: 'CardAnswerCharacter' })),
      { text: t('Voices.Chip.Other'), kind: 'add', voiceId: null, on: false, testId: 'CardAnswerAdd' },
    ];
  }
  return [
    ...voices.map(v => ({ text: v.name, kind: 'Voice' as const, voiceId: v.id, on: (label === 'Voice' || label === 'Noisy') && labelVoice === v.id, testId: 'CardAnswerCharacter' })),
    { text: t('Voices.Chip.Other'), kind: 'add', voiceId: null, on: false, testId: 'CardAnswerAdd' },
    { text: t('Voices.Chip.NotListed'), kind: 'Other', voiceId: null, on: label === 'Other', testId: 'CardAnswerNotListed' },
    { text: t('Voices.Chip.Mixed'), kind: 'Mixed', voiceId: null, on: label === 'Mixed', testId: 'CardAnswerMixed' },
  ];
}

/** «Muestras por asignar» or a character's suggestions, one card at a time (165 B2, D224). On the left the card's moment in its video;
 * on the right «Este momento», one list of every phrase of those seconds in time order, the card's phrase highlighted with its answers
 * numbered 1–n (keys 1–n). Answers on any row are saved at once and never change the card: «Confirmar y siguiente» (Enter) waits for
 * the Engine's list after the answers and shows its first card not confirmed or skipped in this visit; «Saltar» (→) and «Anterior» (←)
 * move without answering; «Deshacer» takes back the last confirmed card. */
function Deck({ ctx, kind, cards, voice, reload, more, canMore, renewed = 0 }: {
  ctx: Context; kind: 'pool' | 'suggestions'; cards: PhraseDto[]; voice: VoiceDto | null;
  reload: () => Promise<void>; more: (() => Promise<void>) | null; canMore: boolean;
  /** D307: how many times the list was changed on purpose (the search near the name turned on or off, or for other names). */
  renewed?: number;
}) {
  const { projectId, data } = ctx;
  const [current, setCurrent] = useState<PhraseDto | null>(null);
  const done = useRef(new Set<string>());
  const history = useRef<PhraseDto[]>([]);
  const [last, setLast] = useState<{ phrase: PhraseDto; answer: string } | null>(null);
  const [locked, setLocked] = useState(false);
  const [advance, setAdvance] = useState(0);
  const triedMore = useRef(false);
  const cardsRef = useRef(cards);
  cardsRef.current = cards;
  const [error, setError] = useState<string | null>(null);
  const [naming, setNaming] = useState(false);
  const [newName, setNewName] = useState('');
  const [nameFailure, setNameFailure] = useState<string | null>(null);
  // An answer of the card shown at once, until the Host's list has it.
  const [local, setLocal] = useState<{ id: string; kind: PhraseLabelKind | null; voiceId: string | null } | null>(null);

  // The first card, and a new one when cards come after none were left.
  useEffect(() => {
    if (current !== null || locked) return;
    const first = cards.find(c => !done.current.has(c.id));
    if (first) setCurrent(first);
  }, [cards, current, locked]);
  // After «Confirmar y siguiente» and «Saltar»: the first card of the list as it is now that is not done; the samples bring 10 more
  // when none is left.
  useEffect(() => {
    if (advance === 0) return;
    const next = cardsRef.current.find(c => !done.current.has(c.id));
    if (!next && canMore && more && !triedMore.current) {
      triedMore.current = true;
      setLocked(true);
      void more().catch(() => {}).then(() => setAdvance(a => a + 1));
      return;
    }
    triedMore.current = false;
    // With no card left, what was asked for is not of one that comes later.
    if (!next) setWaits(null);
    setCurrent(next ?? null);
    setLocked(false);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [advance]);

  // ---------------------------------------------------------------- the moment: its video and its phrases
  const [moment, setMoment] = useState<Moment | null>(null);
  const [phrases, setPhrases] = useState<MomentPhrasesDto | null>(null);
  const [videoPlaying, setVideoPlaying] = useState(false);
  // D306: ▶ pressed before the video is there, or while the answer is saved: it plays as soon as it is, from this phrase or the start.
  const [waits, setWaits] = useState<PhraseDto | 'start' | null>(null);
  const [openError, setOpenError] = useState<string | null>(null);
  const videoRef = useRef<HTMLVideoElement | null>(null);
  // What plays started from this phrase of the moment; none, from the card's place.
  const from = useRef<PhraseDto | null>(null);
  // The next card's video, cut while this one is looked at.
  const ahead = useRef<{ id: string; stop: AbortController } | null>(null);
  const showRun = useRef(0);
  // n2.14: every load of the moment's phrases has a number, and an answer shown at once stays until a load started after the Host
  // saved it brings it back: a load already on its way never takes an answer back (I had to click several times).
  const loads = useRef(0);
  const [phrasesLoad, setPhrasesLoad] = useState(0);
  const cardPending = useRef(0);
  const cardSavedAt = useRef(-1);
  const cardId = current?.id ?? null;
  // Each card's moment is cut (or found) and shown at its start, paused: «Reproducir» plays it.
  useEffect(() => {
    videoRef.current?.pause();
    setNaming(false);
    setError(null);
    setOpenError(null);
    setLocal(null);
    const run = ++showRun.current;
    if (!current) return;
    if (ahead.current && ahead.current.id !== current.id) { ahead.current.stop.abort(); ahead.current = null; }
    // Passed while its video is on its way, it is not waited for, and the cut makes way for the next one.
    const stop = new AbortController();
    setMoment({ phrase: current, info: null, loading: true, failure: null, playerFailed: false, positionMs: 0 });
    setPhrases(null);
    api.momentVideo(projectId, current.itemId, current.startMs, current.endMs, stop.signal).then(info => {
      if (run === showRun.current) setMoment({ phrase: current, info, loading: false, failure: null, playerFailed: false, positionMs: 0 });
    }, failure => {
      if (run === showRun.current) setMoment({ phrase: current, info: null, loading: false, failure, playerFailed: false, positionMs: 0 });
    });
    return () => { showRun.current++; stop.abort(); };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [cardId, projectId]);
  // The phrases of these seconds with their answers, read again with every refresh of the tab.
  useEffect(() => {
    if (!current) return;
    let cancelled = false;
    const load = ++loads.current;
    api.momentPhrases(projectId, current.itemId, current.startMs, current.endMs).then(next => {
      if (cancelled) return;
      setPhrases(next);
      setPhrasesLoad(load);
    }, () => {});
    return () => { cancelled = true; };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [cardId, projectId, ctx.version]);
  useEffect(() => { if (cardPending.current === 0 && phrasesLoad > cardSavedAt.current) setLocal(null); }, [phrasesLoad]);
  // Leaving the panel stops the video.
  useEffect(() => () => { showRun.current++; videoRef.current?.pause(); }, []);

  const info = moment?.info ?? null;
  const showVideo = info !== null && !moment!.playerFailed;
  const src = info ? api.momentVideoUrl(projectId, info.itemId, info.phraseStartMs, info.phraseEndMs) : null;
  const windowMs = info ? Math.max(1, info.windowEndMs - info.windowStartMs) : 1;
  const pct = (ms: number) => `${Math.min(100, Math.max(0, (100 * ms) / windowMs))}%`;
  const playFrom = (ms: number, phrase: PhraseDto | null = null) => {
    const element = videoRef.current;
    if (!element) return;
    from.current = phrase;
    element.currentTime = Math.min(windowMs, Math.max(0, ms)) / 1000;
    void element.play().catch(() => {});
  };
  /** A phrase of the moment: the video from its start (the window's start when it began before), or its audio without a video. */
  const seek = (phrase: PhraseDto) => {
    // Between two cards it is the next one's, which has none of these phrases.
    if (locked) { setWaits('start'); return; }
    if (moment?.loading) { ctx.stopAudio(); setWaits(phrase); return; }
    if (showVideo && info) playFrom(phrase.startMs - info.windowStartMs, phrase);
    else ctx.toggle(phrase);
  };
  const playPause = () => {
    const element = videoRef.current;
    if (locked || moment?.loading) { ctx.stopAudio(); setWaits(waits === null ? 'start' : null); return; }
    if (!showVideo || !element) { if (current) ctx.toggle(current); return; }
    if (!element.paused) { element.pause(); return; }
    playFrom(element.ended || element.currentTime * 1000 >= windowMs - 50 ? 0 : element.currentTime * 1000);
  };
  useEffect(() => {
    if (waits === null || locked || !current || !moment || moment.loading || moment.phrase.id !== current.id) return;
    setWaits(null);
    if (waits === 'start' && showVideo) playFrom(0);
    else seek(waits === 'start' ? current : waits);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [waits, locked, moment]);
  // Another phrase of the panel is heard: the video does not play with it, or after it.
  useEffect(() => {
    if (ctx.playing === null) return;
    videoRef.current?.pause();
    setWaits(null);
  }, [ctx.playing]);
  // While a card is looked at, the next one's video is cut (or found) too, so passing to it shows it at once. An answer can change which
  // one is next: the one no longer needed is given up.
  const next = current && moment && !moment.loading && moment.phrase.id === current.id
    ? cards.find(c => c.id !== current.id && !done.current.has(c.id)) ?? null : null;
  const nextId = next?.id ?? null;
  useEffect(() => {
    if (!next || ahead.current?.id === next.id) return;
    ahead.current?.stop.abort();
    const stop = new AbortController();
    ahead.current = { id: next.id, stop };
    api.momentVideo(projectId, next.itemId, next.startMs, next.endMs, stop.signal).catch(() => {});
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [nextId, projectId]);
  useEffect(() => () => ahead.current?.stop.abort(), []);
  const failure = moment?.failure ?? null;
  const code = failure instanceof ApiError ? failure.code : ErrorCodes.Unexpected;
  const args = failure instanceof ApiError ? failure.args : {};
  const canOpen = info !== null || code === ErrorCodes.VoiceVideoNone && failure !== null;
  const open = async () => {
    if (!current) return;
    setOpenError(null);
    try { await api.openOriginal(projectId, current.itemId); } catch (problem) { setOpenError(voiceError(problem)); }
  };

  // ---------------------------------------------------------------- the card's answers
  const listed = current ? phrases?.phrases.find(p => p.id === current.id) ?? null : null;
  const shownCard = current ? { ...current, ...(cards.find(c => c.id === current.id) ?? {}) } : null;
  const label = local && local.id === cardId ? local.kind : listed ? listed.label : current?.label ?? null;
  const labelVoice = local && local.id === cardId ? local.voiceId : listed ? listed.voiceId : current?.voiceId ?? null;
  // Every row offers the characters in the card's order: on a character's page that character goes first (D308).
  const rowVoices = kind === 'suggestions' && voice ? [...data.voices.filter(v => v.id === voice.id), ...data.voices.filter(v => v.id !== voice.id)] : data.voices;
  const answers = cardAnswers(kind, voice, rowVoices, label, labelVoice);
  const answered = label !== null;
  const answerText = answers.find(a => a.on)?.text ?? '';
  // The list changed on purpose: its first card, unless the one shown has an answer to confirm.
  useEffect(() => {
    if (renewed === 0 || locked || answered) return;
    const first = cardsRef.current.find(c => !done.current.has(c.id)) ?? null;
    if (first?.id === cardId) return;
    setWaits(null);
    setCurrent(first);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [renewed]);
  const choose = async (answer: CardAnswer) => {
    if (!current || locked) return;
    if (answer.kind === 'add') { setNewName(''); setNameFailure(null); setNaming(true); return; }
    setError(null);
    const kindToSave: PhraseLabelKind | null = answer.on ? null : answer.kind;
    const voiceToSave = kindToSave === null || kindToSave === 'Mixed' ? null : answer.voiceId;
    setLocal({ id: current.id, kind: kindToSave, voiceId: voiceToSave });
    cardPending.current += 1;
    let problem: unknown = null;
    try { problem = await ctx.label(current.id, kindToSave, voiceToSave, null, () => { cardSavedAt.current = loads.current; }); }
    finally { cardPending.current -= 1; }
    if (problem !== null) { setLocal(null); setError(voiceError(problem)); }
  };
  const confirmName = async () => {
    if (!current) return;
    const name = newName.trim();
    if (name.length === 0) { setNaming(false); return; }
    const problem = await ctx.label(current.id, 'Voice', null, name);
    if (problem === null) setNaming(false);
    else setNameFailure(nameError(problem));
  };

  // ---------------------------------------------------------------- moving on
  const confirm = async () => {
    if (!current || !answered || locked) return;
    setWaits(null);
    setLocked(true);
    videoRef.current?.pause();
    done.current.add(current.id);
    history.current = [...history.current.slice(-19), current];
    setLast({ phrase: current, answer: answerText });
    // The Engine's list after the answers: each one teaches recognition, so the suggestions come back worked out again.
    try { await reload(); } catch { /* the list as it is */ }
    setAdvance(a => a + 1);
  };
  const skip = () => {
    if (!current || locked) return;
    setWaits(null);
    videoRef.current?.pause();
    done.current.add(current.id);
    history.current = [...history.current.slice(-19), current];
    setAdvance(a => a + 1);
  };
  const previous = () => {
    if (locked || history.current.length === 0) return;
    setWaits(null);
    const back = history.current[history.current.length - 1]!;
    history.current = history.current.slice(0, -1);
    done.current.delete(back.id);
    setCurrent(back);
  };
  const undo = async () => {
    if (!last || locked) return;
    const problem = await ctx.label(last.phrase.id, null, null, null);
    if (problem !== null) { setError(voiceError(problem)); return; }
    if (current) history.current = [...history.current.slice(-19), current];
    setWaits(null);
    done.current.delete(last.phrase.id);
    setCurrent(last.phrase);
    setLast(null);
  };

  // Keys 1–n answer the card, Enter confirms, → skips, ← goes back; never while a text field or a dialog has the keyboard.
  const keys = useRef({ answers, choose, confirm, skip, previous });
  keys.current = { answers, choose, confirm, skip, previous };
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => {
      const target = event.target as HTMLElement | null;
      if (target && (target.tagName === 'INPUT' && (target as HTMLInputElement).type !== 'checkbox' || target.tagName === 'TEXTAREA' || target.tagName === 'SELECT' || target.isContentEditable)) return;
      // Nor while a button of the search near the name has it: Enter there is that button's.
      if (target?.tagName === 'BUTTON' && target.closest('.name-search')) return;
      // D314: Enter on «Seguir con X» or «Ir a Extracción» is theirs, not the card's.
      if (event.key === 'Enter' && target?.tagName === 'BUTTON' && target.closest('.voice-count, .voices-ready')) return;
      if (document.querySelector('[role="dialog"]') || event.ctrlKey || event.metaKey || event.altKey) return;
      const k = keys.current;
      if (/^[1-9]$/.test(event.key)) {
        const answer = k.answers[Number(event.key) - 1];
        if (answer) { event.preventDefault(); void k.choose(answer); }
      } else if (event.key === 'Enter') { event.preventDefault(); void k.confirm(); }
      else if (event.key === 'ArrowRight') { event.preventDefault(); k.skip(); }
      else if (event.key === 'ArrowLeft') { event.preventDefault(); k.previous(); }
    };
    window.addEventListener('keydown', onKey, true);
    return () => window.removeEventListener('keydown', onKey, true);
  }, []);

  // ---------------------------------------------------------------- what it shows
  const remaining = cards.filter(c => !done.current.has(c.id) && c.id !== cardId).length;
  const position = done.current.size + 1;
  const total = done.current.size + (current ? 1 : 0) + remaining;
  const progress = kind === 'suggestions' && voice
    ? tf('Voices.Deck.Progress.Voice', { name: voice.name, position, total })
    : tf('Voices.Deck.Progress.Pool', { position, total });
  const inner: Context = { ...ctx, toggle: seek };
  const list = phrases && current && phrases.itemId === current.itemId ? phrases.phrases : [];
  const rows = current && !list.some(p => p.id === current.id) ? [current, ...list] : list;
  // D307: the phrase near the card that says the character's name: marked in its row, or told under the card when it is not among them.
  const named = kind === 'suggestions' ? shownCard?.named ?? null : null;
  const similarity = kind === 'suggestions' && voice && shownCard
    ? (named ? (named.items > 1 ? plural('Voices.Named.RepeatsFiles', named.items) : named.moments > 1 ? plural('Voices.Named.RepeatsMoments', named.moments) : t('Voices.Named.Near'))
      : shownCard.attributed ? tf('Voices.Suggestion.Attributed', { name: voice.name })
      : t(shownCard.similarity !== null && shownCard.similarity >= voice.strictness.minSimilarity ? 'Voices.Suggestion.VerySimilar' : 'Voices.Suggestion.Similar'))
    : null;

  return (
    <div className={'deck' + (locked ? ' locked' : '')} data-testid="Deck" aria-busy={locked}>
      <div className="spread" style={{ alignItems: 'center', marginTop: 14 }}>
        <span className="secondary" style={{ fontSize: 13 }} data-testid="DeckProgress">{current ? progress : ''}</span>
        <div className="row" style={{ gap: 8 }}>
          <Button kind="compact" onClick={skip} disabled={!current || locked} testId="DeckSkip">{t('Voices.Deck.Skip')}</Button>
          <Button kind="compact" icon="back" onClick={previous} disabled={locked || history.current.length === 0} testId="DeckPrevious">{t('Voices.Deck.Previous')}</Button>
        </div>
      </div>
      <div className="bar deck-bar"><i style={{ width: `${total > 0 ? (100 * Math.min(position, total)) / total : 0}%` }} /></div>
      {!current && (
        <div className="small muted" style={{ fontSize: 13, marginTop: 16 }} data-testid="DeckEmpty">
          {kind === 'suggestions' && voice ? tf('Voices.Deck.EmptySuggestions', { name: voice.name }) : t('Voices.Deck.EmptyPool')}
        </div>
      )}
      {current && (
        <div className="deck-body">
          <div className="deck-left">
            <div className="moment-frame">
              {src && (
                <video ref={videoRef} src={src} preload="auto" playsInline data-testid="MomentVideo" style={{ display: showVideo ? 'block' : 'none' }}
                  onPlay={() => { ctx.stopAudio(); setVideoPlaying(true); }} onPause={() => setVideoPlaying(false)} onEnded={() => setVideoPlaying(false)}
                  onTimeUpdate={e => { const ms = e.currentTarget.currentTime * 1000; setMoment(m => m ? { ...m, positionMs: ms } : m); }}
                  onError={() => { if (videoPlaying) ctx.toggle(from.current ?? current); setVideoPlaying(false); setMoment(m => m ? { ...m, playerFailed: true } : m); }} />
              )}
              {showVideo && <div className="moment-subtitle">{tf('Voices.Quote', { text: current.text.trim() })}</div>}
              {!showVideo && (
                <div className="moment-note">
                  <Icon name="film" size={28} color="var(--muted)" />
                  {moment?.loading && <div className="small secondary">{t('Voices.Moment.Loading')}</div>}
                  {moment?.playerFailed && <div className="strong" data-testid="MomentPlayerFailed">{t('Voices.Moment.PlayerFailed')}</div>}
                  {failure !== null && (
                    <div data-testid="MomentFailure">
                      <div className="strong">{errorTitle(code, args)}</div>
                      <div className="small secondary" style={{ marginTop: 4 }}>{errorHelp(code, args)}</div>
                    </div>
                  )}
                </div>
              )}
            </div>
            {info && (
              <div className="moment-bar" style={{ marginTop: 10 }} data-testid="MomentBar">
                <i className="moment-phrase" data-testid="MomentPhraseMark"
                  style={{ left: pct(info.phraseStartMs - info.windowStartMs), width: pct(info.phraseEndMs - info.phraseStartMs) }} />
                <i className="moment-played" style={{ width: pct(moment!.positionMs) }} />
              </div>
            )}
            <div className="row" style={{ gap: 10, marginTop: 12, flexWrap: 'wrap' }}>
              <Button kind="primary" icon={videoPlaying || waits !== null ? 'pause' : 'play'} onClick={playPause} testId="MomentPlayPause">
                {t(videoPlaying || waits !== null ? 'Voices.Moment.Pause' : 'Voices.Moment.Play')}
              </Button>
              <Button icon="undo" onClick={() => seek(current)} testId="MomentRepeat">
                {t(kind === 'suggestions' ? 'Voices.Deck.RepeatSuggestion' : 'Voices.Deck.RepeatSample')}
              </Button>
              <Button icon="external" disabled={!canOpen} title={tf('Voices.Moment.OpenHint', { time: clock(current.startMs) })} testId="MomentOpen"
                onClick={() => void open()}>{t('Voices.Moment.Open')}</Button>
            </div>
            <div className="secondary ellipsis" style={{ fontSize: 13, marginTop: 10 }} data-testid="MomentWhere">
              {tf('Voices.Moment.Where', { item: current.itemName, time: clock(current.startMs) })}
            </div>
            {openError && <div className="error-text" role="alert" style={{ marginTop: 6 }}>{openError}</div>}
            {last && (
              <div className="secondary" style={{ fontSize: 13, marginTop: 10 }} data-testid="DeckDone">
                {tf('Voices.Deck.Done', { quote: tf('Voices.Quote', { text: last.phrase.text.trim() }), answer: last.answer })}
                {' · '}<Button kind="link" onClick={() => void undo()} testId="DeckUndo">{t('Voices.Deck.Undo')}</Button>
              </div>
            )}
          </div>

          <div className="deck-right" data-testid="MomentPhrases" data-window-start={phrases?.windowStartMs}>
            <div className="spread" style={{ marginBottom: 10 }}>
              <span className="strong">{phrases ? tf('Voices.Deck.Moment', { start: clock(phrases.windowStartMs), end: clock(phrases.windowEndMs) }) : t('Voices.Deck.MomentLoading')}</span>
              {phrases && <span className="small secondary" data-testid="MomentPhrasesCount">{plural('Voices.Deck.MomentCount', phrases.phrases.length)}</span>}
            </div>
            {rows.map(phrase => phrase.id === current.id
              ? (
                <div key={'card:' + phrase.id} className="phrase-row deck-card" data-testid="DeckCard" data-phrase={phrase.id}>
                  <div className="phrase-head">
                    <button type="button" className="phrase-play" onClick={() => seek(current)} title={t(kind === 'suggestions' ? 'Voices.Deck.RepeatSuggestion' : 'Voices.Deck.RepeatSample')}
                      aria-label={t(kind === 'suggestions' ? 'Voices.Deck.RepeatSuggestion' : 'Voices.Deck.RepeatSample')} data-testid="PhrasePlay">
                      <Icon name="play" size={12} />
                    </button>
                    <div className="grow">
                      <div className="spread" style={{ alignItems: 'flex-start', gap: 10 }}>
                        <div className="strong deck-card-text" data-testid="DeckCardText">{tf('Voices.Quote', { text: phrase.text.trim() })}</div>
                        <div className="row" style={{ gap: 8, flex: 'none' }}>
                          {similarity && <Pill kind={shownCard?.attributed ? 'ok' : 'info'}>{similarity}</Pill>}
                          <span className="small" style={{ color: 'var(--accent)' }}>
                            {tf(kind === 'suggestions' ? 'Voices.Deck.Suggestion' : 'Voices.Deck.Sample', { time: tenths(phrase.startMs) })}
                          </span>
                        </div>
                      </div>
                      <div className="secondary" style={{ fontSize: 13, marginTop: 2 }}>
                        {tf('Voices.Meta', { item: current.itemName, time: clock(current.startMs), length: seconds(current.endMs - current.startMs) })}
                      </div>
                      {named && phrases && !list.some(p => p.id === named.phraseId) && (
                        <div className="small secondary" style={{ fontSize: 13, marginTop: 4 }} data-testid="DeckCardSaid">
                          {tf('Voices.Named.Said', { time: clock(named.startMs), quote: tf('Voices.Quote', { text: named.text.trim() }) })}
                        </div>
                      )}
                    </div>
                  </div>
                  <div className="deck-answers">
                    {answers.map((answer, i) => answer.kind === 'add' && naming
                      ? (
                        <input key="add" className={'field voice-name-field' + (nameFailure ? ' invalid' : '')} value={newName} maxLength={40} autoFocus
                          placeholder={t('Voices.Chip.NameHint')} aria-label={t('Voices.Chip.NameHint')} data-testid="NewCharacterName"
                          onChange={e => { setNewName(e.target.value); setNameFailure(null); }}
                          onKeyDown={e => {
                            if (e.key === 'Enter') { e.preventDefault(); void confirmName(); }
                            if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); setNaming(false); }
                          }} />
                      )
                      : (
                        <button type="button" key={answer.testId + (answer.voiceId ?? '')} className={'deck-answer' + (answer.on ? ' on' : '')}
                          aria-pressed={answer.on} disabled={locked} onClick={() => void choose(answer)} title={answer.on ? t('Voices.Chip.Clear') : undefined}
                          data-testid={answer.testId}>
                          <span className="deck-key">{i + 1}</span>{answer.text}
                        </button>
                      ))}
                  </div>
                  {nameFailure && <div className="error-text" role="alert" data-testid="NewCharacterError">{nameFailure}</div>}
                  {error && <div className="error-text" role="alert" data-testid="DeckError">{error}</div>}
                  <div className="row deck-confirm" style={{ gap: 12, flexWrap: 'wrap' }}>
                    <Button kind="primary" icon="check" onClick={() => void confirm()} disabled={!answered || locked} testId="DeckConfirm">{t('Voices.Deck.Confirm')}</Button>
                    <span className="small muted">{answered ? tf('Voices.Deck.Keys', { n: answers.length }) : t('Voices.Deck.NeedAnswer')}</span>
                  </div>
                </div>
              )
              : <SampleRow key={'p:' + phrase.id} ctx={inner} phrase={phrase} voices={rowVoices} inMoment name={named?.phraseId === phrase.id ? named : null} load={phrasesLoad} loadsStarted={() => loads.current} />)}
          </div>
        </div>
      )}
      {locked && <div className="deck-lock"><span className="spinner" /></div>}
    </div>
  );
}

// ==================================================================== a phrase

/** The round play button, the phrase in quotes and where it is: «S01E03 · 12:41 · 2,8 s». */
function PhraseHead({ ctx, phrase, meta, name = null }: { ctx: Context; phrase: PhraseDto; meta?: string; name?: NameSaidDto | null }) {
  const on = ctx.playing === phrase.id;
  const tip = t(on ? 'Voices.Stop' : 'Voices.Play');
  // D307: the name of the card's character, marked where this phrase says it.
  const quote = tf('Voices.Quote', { text: phrase.text.trim() });
  const at = name && name.start + name.length <= phrase.text.length
    ? quote.indexOf(phrase.text.trim()) + name.start - (phrase.text.length - phrase.text.trimStart().length) : -1;
  const where = tf('Voices.Meta', { item: phrase.itemName, time: clock(phrase.startMs), length: seconds(phrase.endMs - phrase.startMs) });
  return (
    <div className="phrase-head">
      <button type="button" className={'phrase-play' + (on ? ' on' : '')} onClick={() => ctx.toggle(phrase)} title={tip} aria-label={tip} data-testid="PhrasePlay">
        <Icon name={on ? 'stop' : 'play'} size={12} />
      </button>
      <div className="grow">
        <div className="strong" style={{ fontSize: 15 }} data-testid="PhraseText">
          {name && at >= 0 ? <>{quote.slice(0, at)}<span className="said-name" data-testid="SaidName">{quote.slice(at, at + name.length)}</span>{quote.slice(at + name.length)}</> : quote}
        </div>
        <div className="secondary" style={{ fontSize: 13, marginTop: 2 }}>{meta ?? where}</div>
      </div>
      {name && at >= 0 && <span className="small said-here">{t('Voices.Named.Here')}</span>}
    </div>
  );
}

function PlayError({ ctx, phrase }: { ctx: Context; phrase: PhraseDto }) {
  return ctx.playFailed === phrase.id ? <div className="error-text phrase-indent" role="alert" data-testid="PhrasePlayError">{t('Voices.PlayFailed')}</div> : null;
}

// ==================================================================== «Muestras por asignar» (51 A)

function PoolPanel({ ctx, onMore, onShowSources }: { ctx: Context; onMore: () => Promise<void>; onShowSources: () => void }) {
  const { data } = ctx;
  const rows = data.pool;
  const has = rows.length > 0;
  // The 51 sheet's empty states: no sources yet, preparing (case 1), waiting for the models, nothing left.
  const noSources = data.itemsTotal === 0 && !has;
  const preparing = !has && data.itemsTotal > 0 && data.modelsReady && data.itemsPrepared < data.itemsTotal;
  const waiting = !has && data.itemsTotal > 0 && !data.modelsReady && data.itemsPrepared < data.itemsTotal;
  const done = !has && !noSources && !preparing && !waiting;
  return (
    <div className="voices-scroll">
      <div className="spread" style={{ alignItems: 'flex-start' }}>
        <div style={{ marginInlineEnd: 20 }}>
          <div className="section-title" style={{ fontSize: 24 }} data-testid="VoicesPanelTitle">{t('Voices.Pool.Title')}</div>
          <div className="secondary" style={{ fontSize: 13, marginTop: 4 }}>{t('Voices.Pool.Subtitle')}</div>
        </div>
        <div className="row">
          {has && <Pill kind="info" testId="PoolAssigned">{tf('Voices.Pool.Assigned', { assigned: data.poolAssigned, total: rows.length })}</Pill>}
        </div>
      </div>
      {(noSources || preparing || waiting || done) && (
        <div className="panel tight voices-state" data-testid="VoicesPoolState">
          <div className="row" style={{ gap: 10 }}>
            {preparing && <span className="dotc" />}
            <span className="strong" style={{ fontSize: 15 }}>
              {t(noSources ? 'Voices.Empty.Title' : preparing ? 'Voices.Preparing.Title' : waiting ? 'Voices.Waiting.Title' : 'Voices.Done.Title')}
            </span>
          </div>
          <div className="secondary" style={{ fontSize: 13, marginTop: 6 }}>
            {noSources ? t('Voices.Empty.Text') : preparing ? tf('Voices.Preparing.Text', { prepared: data.itemsPrepared, total: data.itemsTotal })
              : waiting ? t('Voices.Waiting.Text') : t('Voices.Done.Text')}
          </div>
          {preparing && <div className="bar" style={{ marginTop: 12 }}><i style={{ width: `${(100 * data.itemsPrepared) / data.itemsTotal}%` }} /></div>}
          {noSources && <div style={{ marginTop: 12 }}><Button kind="compact" icon="arrow" onClick={onShowSources} testId="VoicesShowSources">{t('Project.Sources.Show')}</Button></div>}
        </div>
      )}
      {/* D224: one sample at a time; the samples nobody answered are its cards, ten more when they run out. */}
      {has && <Deck ctx={ctx} kind="pool" cards={rows.filter(p => p.label === null)} voice={null} reload={ctx.refresh} more={onMore} canMore={data.poolMore > 0} />}
    </div>
  );
}

type Chip = { kind: 'character' | 'add' | 'notListed' | 'mixed'; voiceId: string | null; name: string | null };

/** A sample with its «¿Quién habla?» chips. «+ Otro personaje» opens a name field in its place that creates the character with this
 * sample; a click on the assigned chip clears the answer. */
function SampleRow({ ctx, phrase, voices, inMoment = false, name = null, load = Number.MAX_SAFE_INTEGER, loadsStarted = () => 0 }: {
  ctx: Context; phrase: PhraseDto; voices: VoiceDto[]; inMoment?: boolean; name?: NameSaidDto | null;
  /** n2.14: the load of the moment's phrases this row's data comes from, and the number of the last one started. */
  load?: number; loadsStarted?: () => number;
}) {
  const [local, setLocal] = useState<{ kind: PhraseLabelKind | null; voiceId: string | null } | null>(null);
  const [naming, setNaming] = useState(false);
  const [newName, setNewName] = useState('');
  const [nameFailure, setNameFailure] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  // This sample's answers, sent one after another in the order of the clicks.
  const queue = useRef<Promise<unknown>>(Promise.resolve());
  // The answers of this sample still on their way. While there are any, a refresh started by something else (an earlier answer,
  // another sample) does not replace what was shown at once: it could carry an older answer, and the next click would act on it.
  const pending = useRef(0);
  // The last load started when the Host had saved the latest answer of this sample (n2.14).
  const savedAt = useRef(-1);
  // A load started after the latest answer was saved, with nothing of this sample on its way, confirms it: what was shown gives way
  // to what the Host has. A load already on its way when the answer was saved never takes it back.
  useEffect(() => { if (pending.current === 0 && load > savedAt.current) setLocal(null); }, [phrase, load]);
  useEffect(() => { if (ctx.played?.id === phrase.id) setError(null); }, [ctx.played, phrase.id]);

  const labelKind = local ? local.kind : phrase.label;
  const labelVoice = local ? local.voiceId : phrase.voiceId;
  const assigned = (chip: Chip) => chip.kind === 'character' ? (labelKind === 'Voice' || labelKind === 'Noisy') && labelVoice === chip.voiceId
    : chip.kind === 'notListed' ? labelKind === 'Other' : chip.kind === 'mixed' ? labelKind === 'Mixed' : false;
  const chips: Chip[] = [
    ...voices.map(v => ({ kind: 'character' as const, voiceId: v.id, name: v.name })),
    { kind: 'add', voiceId: null, name: null }, { kind: 'notListed', voiceId: null, name: null }, { kind: 'mixed', voiceId: null, name: null },
  ];
  const cancelName = () => { setNaming(false); setNewName(''); setNameFailure(null); };

  const choose = async (chip: Chip) => {
    if (chip.kind === 'add') { setNewName(''); setNaming(true); return; }
    setError(null);
    const kind: PhraseLabelKind | null = assigned(chip) ? null : chip.kind === 'notListed' ? 'Other' : chip.kind === 'mixed' ? 'Mixed' : 'Voice';
    const voice = kind === 'Voice' ? chip.voiceId : null;
    // The answer shows at once; the refresh that follows confirms it.
    setLocal({ kind, voiceId: voice });
    pending.current += 1;
    const sent = queue.current.then(() => ctx.label(phrase.id, kind, voice, null, () => { savedAt.current = loadsStarted(); }));
    queue.current = sent.catch(() => undefined);
    let failure: unknown = null;
    try { failure = await sent; } finally { pending.current -= 1; }
    if (failure !== null) { if (pending.current === 0) setLocal(null); setError(voiceError(failure)); }
  };
  const confirmName = async () => {
    const name = newName.trim();
    if (name.length === 0) { cancelName(); return; }
    const failure = await ctx.label(phrase.id, 'Voice', null, name, () => { savedAt.current = loadsStarted(); });
    if (failure === null) cancelName();
    else setNameFailure(nameError(failure));
  };

  return (
    <div className={'phrase-row' + (inMoment ? ' moment-phrase-row' : '')}
      data-testid={inMoment ? 'MomentPhrase' : 'SampleRow'} data-phrase={inMoment ? undefined : phrase.id} data-moment-phrase={inMoment ? phrase.id : undefined}
      data-start={inMoment ? phrase.startMs : undefined}>
      <PhraseHead ctx={ctx} phrase={phrase} meta={inMoment ? tenths(phrase.startMs) : undefined} name={name} />
      <div className="phrase-indent" style={{ display: 'grid', gridTemplateColumns: 'auto 1fr', marginTop: 9 }}>
        <span className="secondary nowrap" style={{ fontSize: 13, marginBlock: '5px 0', marginInline: '0 8px' }}>{t('Voices.Who')}</span>
        <div className="chips">
          {chips.map(chip => {
            if (chip.kind === 'add' && naming) {
              return (
                <input key="add" className={'field voice-name-field' + (nameFailure ? ' invalid' : '')} value={newName} maxLength={40} autoFocus
                  placeholder={t('Voices.Chip.NameHint')} aria-label={t('Voices.Chip.NameHint')} data-testid="NewCharacterName"
                  onChange={e => { setNewName(e.target.value); setNameFailure(null); }}
                  onKeyDown={e => {
                    if (e.key === 'Enter') { e.preventDefault(); void confirmName(); }
                    // Firefox's own Escape could stop the page's live connection (L3.2): it is kept from the browser.
                    if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); cancelName(); }
                  }} />
              );
            }
            const on = assigned(chip);
            const text = chip.kind === 'add' ? t('Voices.Chip.Other') : chip.kind === 'notListed' ? t('Voices.Chip.NotListed')
              : chip.kind === 'mixed' ? t('Voices.Chip.Mixed') : chip.name ?? '';
            const negative = chip.kind === 'notListed' || chip.kind === 'mixed';
            return (
              <button type="button" key={chip.kind + (chip.voiceId ?? '')} onClick={() => void choose(chip)} title={on ? t('Voices.Chip.Clear') : undefined}
                className={'voice-chip' + (on ? ' on' : '') + (on && negative ? ' negative' : '') + (chip.kind === 'add' ? ' add' : '') + (chip.kind === 'notListed' ? ' gap' : '')}
                aria-pressed={on} data-testid={chip.kind === 'character' ? 'SpeakerChip' : chip.kind === 'add' ? 'ChipOther' : chip.kind === 'notListed' ? 'ChipNotListed' : 'ChipMixed'}>
                {text}
              </button>
            );
          })}
        </div>
      </div>
      {nameFailure && <div className="error-text phrase-indent" role="alert" data-testid="NewCharacterError">{nameFailure}</div>}
      {error && <div className="error-text phrase-indent" role="alert" data-testid="SampleError">{error}</div>}
      <PlayError ctx={ctx} phrase={phrase} />
    </div>
  );
}

// ==================================================================== «Buscar donde dicen su nombre» (D307, 261 A, 262)

const MostNames = 5;

/** On a character's page: the switch, how often the name is said, and the names looked for, which can be changed. */
function NameSearch({ named, recognized, onSave, onShowSamples }: {
  named: VoiceNamedDto; recognized: boolean; onSave: (on: boolean | null, names: string[] | null) => Promise<void>; onShowSamples: () => void;
}) {
  const [names, setNames] = useState<string[] | null>(null);
  const [typed, setTyped] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  // Turned off elsewhere, or by itself with the third reference: nothing left to change.
  const editing = named.on ? names : null;
  useEffect(() => { if (!named.on) setNames(null); }, [named.on]);
  // While the names are changed the keyboard stays with them, also when what had it is gone (a name taken out, the field with the fifth one).
  const box = useRef<HTMLDivElement>(null);
  const count = editing?.length;
  useEffect(() => {
    if (count === undefined || saving || box.current?.contains(document.activeElement)) return;
    box.current?.querySelector<HTMLElement>('[data-testid="NameSearchNew"], [data-testid="NameSearchSave"]')?.focus();
  }, [count, saving]);
  const quoted = named.names.map(n => tf('Voices.Quote', { text: n })).join(', ');
  const text = !named.on ? t(recognized ? 'Voices.Named.OffRecognized' : 'Voices.Named.OffByHand')
    : named.mentions === 0 ? tf('Voices.Named.Nobody', { names: quoted })
    : tf('Voices.Named.Text', { names: quoted, times: plural('Voices.Named.Times', named.mentions), files: plural('Voices.Count.Files', named.items) });
  const save = async (on: boolean | null, wanted: string[] | null) => {
    if (saving) return;
    setSaving(true);
    setError(null);
    try { await onSave(on, wanted); setNames(null); setTyped(''); }
    catch (failure) { setError(nameError(failure)); }
    finally { setSaving(false); }
  };
  /** The names with what is written, once each. */
  const withTyped = (list: string[]) => {
    const name = typed.trim();
    return name.length === 0 || list.length >= MostNames || list.some(n => n.toLocaleLowerCase() === name.toLocaleLowerCase()) ? list : [...list, name];
  };
  const cancel = () => { setNames(null); setTyped(''); setError(null); };
  /** The character's own names as they were stay its own, so they follow it when it is renamed. */
  const saveNames = (list: string[]) => {
    const wanted = withTyped(list);
    if (named.ownNames && wanted.length === named.names.length && wanted.every((n, i) => n === named.names[i])) cancel();
    else void save(null, wanted);
  };
  return (
    <div className="phrase-row name-search" data-testid="NameSearch" ref={box}>
      <label className="toggle-row" style={{ marginTop: 3 }}>
        <input type="checkbox" role="switch" checked={named.on} disabled={saving} onChange={e => void save(e.target.checked, null)}
          aria-label={t('Voices.Named.Title')} data-testid="NameSearchSwitch" />
        <span className="track" />
      </label>
      <div className="name-search-body">
        <div className="strong" style={{ fontSize: 15 }}>{t('Voices.Named.Title')}</div>
        <div className="secondary" style={{ fontSize: 13, marginTop: 2 }} data-testid="NameSearchText">{text}</div>
        {editing && (
          <>
            <div className="name-search-edit" data-testid="NameSearchEdit">
              {editing.map(name => (
                <button type="button" key={name} className="voice-chip" onClick={() => setNames(editing.filter(n => n !== name))}
                  title={tf('Voices.Named.Remove', { name })} aria-label={tf('Voices.Named.Remove', { name })} data-testid="NameSearchRemove">
                  {name}<Icon name="close" size={10} />
                </button>
              ))}
              {editing.length < MostNames && (
                <input className={'field voice-name-field' + (error ? ' invalid' : '')} value={typed} maxLength={40} autoFocus
                  placeholder={t('Voices.Named.Add')} aria-label={t('Voices.Named.Add')} data-testid="NameSearchNew"
                  onChange={e => { setTyped(e.target.value); setError(null); }}
                  onKeyDown={e => {
                    if (e.key === 'Enter') { e.preventDefault(); setNames(withTyped(editing)); setTyped(''); }
                    // Firefox's own Escape could stop the page's live connection (L3.2): it is kept from the browser.
                    if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); cancel(); }
                  }} />
              )}
              <Button kind="compact" onClick={() => saveNames(editing)} disabled={saving} testId="NameSearchSave">{t('Export.Edit.Save')}</Button>
              <Button kind="compact" onClick={cancel} testId="NameSearchCancel">{t('Common.Cancel')}</Button>
            </div>
            <div className="small muted" style={{ fontSize: 12 }}>{t('Voices.Named.Hint')}</div>
          </>
        )}
        {error && <div className="error-text" role="alert" style={{ marginTop: 6 }} data-testid="NameSearchError">{error}</div>}
        {named.on && named.mentions === 0 && (
          <div style={{ marginTop: 10 }}><Button kind="compact" onClick={onShowSamples} testId="NameSearchSamples">{t('Voices.Named.ShowSamples')}</Button></div>
        )}
      </div>
      {named.on && !editing && (
        <div className="name-search-names" data-testid="NameSearchNames">
          <span className="secondary" style={{ fontSize: 13 }}>{t('Voices.Named.LookedFor')}</span>
          {named.names.map(name => <Pill key={name}>{name}</Pill>)}
          <Button kind="link" onClick={() => { setNames([...named.names]); setTyped(''); setError(null); }} testId="NameSearchChange">{t('Voices.Named.Change')}</Button>
        </div>
      )}
    </div>
  );
}

// ==================================================================== a character (51, shared; D90–D94, 56 A)

function CharacterPanel({ ctx, voiceId, onRename, onRemove, onShowSamples, onShowCharacter, onShowExtraction }: {
  ctx: Context; voiceId: string; onShowSamples: () => void; onShowCharacter: (id: string) => void; onShowExtraction: () => void; onRename: (voice: VoiceDto) => void; onRemove: (voice: VoiceDto) => void;
}) {
  const { data, projectId, refresh } = ctx;
  const [detail, setDetail] = useState<VoiceDetailDto | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [rowErrors, setRowErrors] = useState<Record<string, string>>({});
  const [referencesOpen, setReferencesOpen] = useState(false);
  const [renewed, setRenewed] = useState(0);
  const voice = data.voices.find(v => v.id === voiceId) ?? detail?.voice ?? null;
  const min = data.minReferences;
  useEffect(() => {
    const id = ctx.played?.id;
    if (id) setRowErrors(current => { if (!(id in current)) return current; const next = { ...current }; delete next[id]; return next; });
  }, [ctx.played]);

  // The references, suggestions and count, from the Host; asked again after every refresh.
  useEffect(() => {
    let cancelled = false;
    api.voice(projectId, voiceId).then(next => { if (!cancelled) setDetail(next); }, failure => {
      // Removed a moment ago: the tab chooses another entry.
      if (!cancelled && !(failure instanceof ApiError && failure.code === ErrorCodes.VoiceNotFound)) setError(voiceError(failure));
    });
    return () => { cancelled = true; };
  }, [projectId, voiceId, ctx.version]);

  // ---------------------------------------------------------------- the strictness (D15, D88, D91)
  const automatic = voice?.strictness.automatic ?? true;
  const [similarity, setSimilarity] = useState(() => Math.round((voice?.strictness.minSimilarity ?? ProcessingLimits.DefaultMinSimilarity) * 100));
  const [margin, setMargin] = useState(() => Math.round((voice?.strictness.margin ?? ProcessingLimits.DefaultMargin) * 100));
  const [manualOpenState, setManualOpen] = useState(false);
  const [customize, setCustomize] = useState(false);
  const timer = useRef<number | null>(null);
  const saving = useRef(false);
  const values = useRef({ similarity, margin });
  values.current = { similarity, margin };
  // A value being moved keeps what the user set until it is saved.
  const stored = voice ? `${voice.strictness.minSimilarity}|${voice.strictness.margin}` : '';
  useEffect(() => {
    if (!voice || timer.current !== null || saving.current) return;
    setSimilarity(Math.round(voice.strictness.minSimilarity * 100));
    setMargin(Math.round(voice.strictness.margin * 100));
    // Every refresh, as the Desktop's ReadStrictness: after a failed save the values never stored go (review of L3.3).
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [stored, ctx.version]);
  const leaving = useRef({ projectId, voiceId, refresh });
  leaving.current = { projectId, voiceId, refresh };
  useEffect(() => () => {
    if (timer.current === null) return;
    window.clearTimeout(timer.current);
    timer.current = null;
    // A slider moved less than 400 ms before leaving the character is still saved (review of L3.3).
    const { projectId: project, voiceId: id, refresh: again } = leaving.current;
    api.setVoiceStrictness(project, id, values.current.similarity / 100, values.current.margin / 100).then(() => again(), () => again());
  }, []);

  const save = async (min_: number | null, margin_: number | null) => {
    saving.current = true;
    setError(null);
    try {
      await api.setVoiceStrictness(projectId, voiceId, min_ === null ? null : Math.round(min_ * 100) / 100, margin_ === null ? null : Math.round(margin_ * 100) / 100);
    } catch (failure) {
      setError(voiceError(failure));
    } finally {
      saving.current = false;
    }
    await refresh();
  };
  const clearTimer = () => { if (timer.current !== null) { window.clearTimeout(timer.current); timer.current = null; } };
  const change = (nextSimilarity: number, nextMargin: number) => {
    if (nextSimilarity === similarity && nextMargin === margin) return;
    setSimilarity(nextSimilarity);
    setMargin(nextMargin);
    clearTimer();
    timer.current = window.setTimeout(() => { timer.current = null; void save(values.current.similarity / 100, values.current.margin / 100); }, 400);
  };
  /** While automatic no step is chosen, so any step, the current values' too, fixes them. */
  const isStep = (step: Step) => !automatic && matchStep(similarity / 100, margin / 100) === step;
  const applyStep = (step: Step) => {
    if (isStep(step)) return;
    setSimilarity(Math.round(step.minSimilarity * 100));
    setMargin(Math.round(step.margin * 100));
    clearTimer();
    void save(step.minSimilarity, step.margin);
  };
  const backToAutomatic = () => {
    // A slider moved a moment ago must not fix the values again after this.
    clearTimer();
    setManualOpen(false);
    setCustomize(false);
    void save(null, null);
  };
  const manualOpen = manualOpenState || !automatic;
  const showFix = automatic && !manualOpen;
  const showAutomatic = !automatic || manualOpenState;

  if (!voice) return <div className="voices-scroll"><div className="center-fill"><span className="spinner" /></div></div>;

  const name = voice.name;
  const recognized = voice.state === 'Recognized';
  const pillText = recognized ? plural('Voices.Character.Recognized', voice.references) : tf('Voices.Character.Progress', { count: voice.references, min });
  const pillKind: PillKind = recognized ? 'ok' : voice.state === 'AnsweredOnly' ? '' : 'warn';
  const subtitle = voice.state === 'Recognized' ? t('Voices.Character.Text.Recognized')
    : voice.state === 'NeedsMore' ? plural('Voices.Character.Text.NeedsMore', min - voice.references)
    : voice.state === 'AnsweredOnly' ? tf('Voices.Character.Text.Answered', { min }) : tf(voice.searchesName ? 'Voices.Character.Text.NoneNamed' : 'Voices.Character.Text.None', { min });
  const references = detail?.references ?? [];
  const suggestions = detail?.suggestions ?? [];
  const answered = data.answered.filter(a => a.voiceId === voiceId);
  const empty = detail !== null && references.length === 0 && suggestions.length === 0 && answered.length === 0;
  const count = detail?.count ?? null;

  const rowError = (id: string, message: string | null) => setRowErrors(current => {
    const next = { ...current };
    if (message === null) delete next[id]; else next[id] = message;
    return next;
  });
  const removeReference = async (phrase: PhraseDto) => {
    rowError(phrase.id, null);
    const failure = await ctx.label(phrase.id, null, null, null);
    if (failure !== null) rowError(phrase.id, voiceError(failure));
  };
  /** The tab and this character's suggestions read again, for «Confirmar y siguiente» (D224). */
  const reloadDetail = async () => {
    await refresh();
    const next = await api.voice(projectId, voiceId);
    setDetail(next);
  };
  /** D307: the search near the name turned on or off, or for other names: the suggestions start again with what it brings. */
  const saveNamed = async (on: boolean | null, names: string[] | null) => {
    await api.setVoiceNamed(projectId, voiceId, on, names);
    setDetail(await api.voice(projectId, voiceId));
    setRenewed(n => n + 1);
    void refresh();
  };
  const changeAnswer = async (item: AnsweredItemDto) => {
    rowError(item.itemId, null);
    try { await api.answerSource(projectId, item.itemId, null, null); }
    catch (failure) { rowError(item.itemId, voiceError(failure)); return; }
    await refresh();
  };

  // ---------------------------------------------------------------- the meter (D91, D93, D94)
  // D314: how far its answers are from enough. Answering never takes it down.
  const hasProgress = recognized && voice.progress !== null;
  const progressPercent = Math.round((voice.progress ?? 0) * 100);
  const meterText = !recognized
    ? (voice.state === 'AnsweredOnly' ? '' : plural('Voices.Meter.Missing', Math.max(1, min - voice.references)))
    : t(automatic ? 'Voices.Meter.Text' : 'Voices.Meter.TextManual');
  const showMeter = voice.state !== 'AnsweredOnly';

  return (
    <>
      <div className="voices-scroll">
        <div className="spread" style={{ alignItems: 'flex-start' }}>
          <div style={{ marginInlineEnd: 20, minWidth: 0 }}>
            <div className="row" style={{ gap: 12 }}>
              <div className="section-title ellipsis" style={{ fontSize: 24, maxWidth: 460 }} data-testid="VoicesPanelTitle">{name}</div>
              <Pill kind={pillKind} testId="VoicePill">{pillText}</Pill>
            </div>
            <div className="secondary" style={{ fontSize: 13, marginTop: 4 }}>{subtitle}</div>
          </div>
          <CharacterMenu voice={voice} onRename={onRename} onRemove={onRemove} />
        </div>
        {error && <div className="error-text" role="alert" style={{ marginTop: 10 }} data-testid="VoiceError">{error}</div>}

        {detail?.named && <NameSearch named={detail.named} recognized={recognized} onSave={saveNamed} onShowSamples={onShowSamples} />}

        <div style={{ marginTop: 16 }}>
          {/* D224: the suggestions one at a time, with the moment's video and every phrase of those seconds. */}
          <Deck ctx={ctx} kind="suggestions" cards={suggestions} voice={voice} reload={reloadDetail} more={null} canMore={false} renewed={renewed} />
          {/* D94: the references after the suggestions, folded to one line until opened, so nothing moves while answering. */}
          {references.length > 0 && (
            <div className="row" style={{ margin: '10px 0 6px', gap: 4 }}>
              <span className="strong" style={{ fontSize: 14 }} data-testid="ReferencesLine">{plural('Voices.References.Line', references.length)}</span>
              <span className="small secondary">·</span>
              <Button kind="link" onClick={() => setReferencesOpen(o => !o)} testId="ToggleReferences">{t(referencesOpen ? 'Voices.References.Hide' : 'Voices.References.Show')}</Button>
            </div>
          )}
          {referencesOpen && (
            <div data-testid="VoiceReferences">
              {references.map(phrase => (
                <div key={phrase.id} className="phrase-row" data-testid="ReferenceRow" data-phrase={phrase.id}>
                  <div className="spread" style={{ alignItems: 'center' }}>
                    <PhraseHead ctx={ctx} phrase={phrase}
                      meta={tf('Voices.Confirmed', { meta: tf('Voices.Meta', { item: phrase.itemName, time: clock(phrase.startMs), length: seconds(phrase.endMs - phrase.startMs) }) })} />
                    <div className="row" style={{ gap: 14, marginInlineStart: 14 }}>
                      <Pill kind="ok">{t('Voices.Reference')}</Pill>
                      <Button kind="link" onClick={() => void removeReference(phrase)} testId="RemoveReference">{t('Voices.Reference.Remove')}</Button>
                    </div>
                  </div>
                  {rowErrors[phrase.id] && <div className="error-text phrase-indent" role="alert">{rowErrors[phrase.id]}</div>}
                  <PlayError ctx={ctx} phrase={phrase} />
                </div>
              ))}
            </div>
          )}
          {/* Whole sources answered for this character (51 sheet, case 6). */}
          <div data-testid="VoiceAnswered">
            {answered.map(item => (
              <div key={item.itemId} className="phrase-row" data-testid="AnsweredRow">
                <div className="row" style={{ alignItems: 'flex-start', gap: 12 }}>
                  <span style={{ marginTop: 2 }}><Icon name="check" size={18} color="var(--active)" /></span>
                  <div className="grow">
                    <div className="strong" style={{ fontSize: 15 }}>{tf('Voices.Answered.Title', { name: item.itemName })}</div>
                    <div className="secondary" style={{ fontSize: 13, marginTop: 2 }}>{t('Voices.Answered.Text')}</div>
                  </div>
                  <Button kind="compact" icon="undo" onClick={() => void changeAnswer(item)} testId="ChangeAnswer">{t('Voices.Answered.Change')}</Button>
                </div>
                {rowErrors[item.itemId] && <div className="error-text" role="alert" style={{ marginInlineStart: 30, marginTop: 6 }}>{rowErrors[item.itemId]}</div>}
              </div>
            ))}
          </div>
          {empty && <div className="small muted" style={{ fontSize: 13, marginBottom: 10 }}>{t('Voices.Character.Empty')}</div>}
        </div>
      </div>

      {/* The meter and the strictness (D91, 56 A), at the foot outside what scrolls, with what it recognizes (D87 point 8). */}
      <div className="voice-meter" data-testid="VoiceMeter">
        <div className="divider" style={{ margin: '0 0 14px' }} />
        <div className="voice-meter-body">
          <div style={{ minWidth: 0 }}>
            <div className="subhead ellipsis">{tf('Voices.Meter.Title', { name })}</div>
            <div className="small secondary" style={{ marginTop: 3 }}>
              <span data-testid="VoiceValues">{tf(automatic ? 'Voices.Meter.Auto' : 'Voices.Meter.Manual', { similarity, margin })}</span>
              {showFix && <> · <Button kind="link" onClick={() => setManualOpen(true)} testId="VoiceFix">{t('Voices.Meter.Fix')}</Button></>}
              {showAutomatic && <> · <Button kind="link" onClick={backToAutomatic} testId="VoiceAutomatic">{t('Voices.Meter.AutoBack')}</Button></>}
            </div>
            {showMeter && (
              <div>
                {hasProgress && (
                  <div className="gauge-label-row">
                    <span className="gauge-label" style={{ left: `min(calc(${Math.max(progressPercent, 7)}% + 18px), 100%)` }} data-testid="VoiceLearningLabel">
                      {tf('Voices.Meter.Percent', { percent: progressPercent })}
                    </span>
                  </div>
                )}
                <div className="gauge" data-testid="VoiceGauge">
                  {hasProgress && <div className={'gauge-fill' + (progressPercent >= 100 ? ' full' : '')} style={{ width: `${Math.max(progressPercent, 0)}%` }}><span className="gauge-needle" /></div>}
                </div>
                <div className="spread gauge-ends" style={{ marginTop: 4, fontSize: 11 }}>
                  <span className="muted">{t('Voices.Meter.Learning')}</span><span className="muted">{t('Voices.Meter.Learned')}</span>
                </div>
              </div>
            )}
            {meterText && <div className="small secondary" style={{ fontSize: 13, marginTop: 8 }} data-testid="VoiceMeterText">{meterText}</div>}
            {manualOpen && (
              <div style={{ marginTop: 12 }} data-testid="VoiceManual">
                <div className="scale" role="radiogroup" aria-label={t('Settings.Voices.Title')} data-testid="VoiceStrictness">
                  {VoiceStrictnessSteps.map(step => (
                    <button type="button" key={step.key} role="radio" aria-checked={isStep(step)} className={isStep(step) ? 'on' : ''}
                      onClick={() => applyStep(step)} data-testid={'VoiceStep_' + step.key}>{stepLabel(step.key)}</button>
                  ))}
                </div>
                <div className="small muted" style={{ marginTop: 8, fontSize: 13 }}>
                  {t('Voices.Strictness.Hint')} · <Button kind="link" onClick={() => setCustomize(c => !c)} testId="VoiceCustomize">{t('Settings.Voices.Customize')}</Button>
                </div>
                {customize && (
                  <div className="slider-grid" data-testid="VoiceSliders">
                    <span className="small secondary">{t('Settings.Voices.Similarity')}</span>
                    <input type="range" min={Math.round(ProcessingLimits.MinSimilarityLow * 100)} max={Math.round(ProcessingLimits.MinSimilarityHigh * 100)} step={1} value={similarity}
                      onChange={e => change(Number(e.target.value), margin)} aria-label={t('Settings.Voices.Similarity')} data-testid="VoiceSimilarity" />
                    <span style={{ textAlign: 'end', fontSize: 13 }}>{tf('Settings.Voices.Percent', { n: similarity })}</span>
                    <span className="small secondary">{t('Settings.Voices.Margin')}</span>
                    <input type="range" min={Math.round(ProcessingLimits.MarginLow * 100)} max={Math.round(ProcessingLimits.MarginHigh * 100)} step={1} value={margin}
                      onChange={e => change(similarity, Number(e.target.value))} aria-label={t('Settings.Voices.Margin')} data-testid="VoiceMargin" />
                    <span style={{ textAlign: 'end', fontSize: 13 }}>{tf('Settings.Voices.Percent', { n: margin })}</span>
                  </div>
                )}
              </div>
            )}
          </div>
          <StopBox data={data} voice={voice} count={count} onShowSamples={onShowSamples} onShowCharacter={onShowCharacter} onShowExtraction={onShowExtraction} />
        </div>
      </div>
    </>
  );
}

/** D314 (264 A, 265): whether the character needs more answers, and under it what is recognized; green once it needs no more. One with only a whole
    source of theirs is asked for nothing, so it keeps the count alone. */
function StopBox({ data, voice, count: own, onShowSamples, onShowCharacter, onShowExtraction }: {
  data: ProjectVoicesDto; voice: VoiceDto; count: VoiceCountDto | null; onShowSamples: () => void; onShowCharacter: (id: string) => void; onShowExtraction: () => void;
}) {
  const name = voice.name;
  const characters = data.voices.length;
  const together = voice.state === 'AnsweredOnly' ? null : data.enough;
  const enough = together !== null && hasEnough(voice);
  const next = data.voices.find(v => v.id === together?.next) ?? null;
  const allReady = enough && characters > 1 && next === null;
  // Another character's phrases help now, and it has none of its own to show: they are among the samples.
  const fromSamples = characters === 1 || (next !== null && next.references === 0 && !next.searchesName);
  // With every character ready, what all of them recognize; nothing to count until the voice is recognized.
  const total = allReady ? together?.total ?? null : null;
  const count = total ?? own;
  const hasCount = count !== null && (voice.state === 'Recognized' || together === null);
  if (together === null && !hasCount) return null;

  const title = (): string => {
    if (allReady) return t('Voices.Enough.All');
    if (enough) return tf('Voices.Enough.Done', { name });
    switch (voice.enough) {
      case 'Missing': return plural('Voices.Enough.Missing', Math.max(1, data.minReferences - voice.references), { name });
      case 'More': return tf('Voices.Enough.More', { count: voice.references, total: together!.references });
      default: return t('Voices.Enough.Almost');
    }
  };
  const text = (): string => {
    if (allReady) return plural('Voices.Enough.AllText', characters);
    if (enough && characters === 1) return tf('Voices.Enough.AloneText', { count: together!.apart });
    // Once enough, always so: my last answers may be changing it more again.
    if (voice.enough === 'Settled' && voice.learning !== null && voice.learning >= together!.settled) return t('Voices.Enough.SettledText');
    switch (voice.enough) {
      case 'Missing': return tf('Voices.Enough.MissingText', { min: data.minReferences });
      case 'Settled':
      case 'Many': return tf('Voices.Enough.ManyText', { count: voice.references });
      case 'NothingLeft': return t('Voices.Enough.NothingText');
      case 'Almost': {
        if (voice.learning === null) return t('Voices.Enough.MoreText');
        return tf('Voices.Enough.AlmostText',
          { changed: Math.round((1 - voice.learning) * 100), limit: Math.round((1 - together!.settled) * 100), many: together!.many });
      }
      default: return t('Voices.Enough.MoreText');
    }
  };
  const go = () => {
    if (allReady) onShowExtraction();
    else if (fromSamples) onShowSamples();
    else if (next) onShowCharacter(next.id);
  };
  return (
    <div className={'panel raised voice-count' + (enough ? ' enough' : '')} data-testid="VoiceCount">
      {together !== null ? (
        <>
          <div className="voice-stop-title" style={{ color: enough ? 'var(--active)' : voice.enough === 'Missing' ? 'var(--warning)' : undefined }}>
            {enough && <Icon name="check" size={16} color="var(--active)" />}
            <span data-testid="VoiceStopTitle">{title()}</span>
          </div>
          <div className="secondary" style={{ fontSize: 13, marginTop: 4 }} data-testid="VoiceStopText">{text()}</div>
          {!enough && <Steps voice={voice} total={together.references} />}
          {hasCount && <div className="divider" style={{ margin: '10px 0 8px' }} />}
        </>
      ) : <div className="secondary" style={{ fontSize: 13, marginBottom: 6 }}>{t('Voices.Count.Title')}</div>}
      {hasCount && (
        <>
          {/* Whose the figures are: with every character ready they are everyone's, and were taken for this one's. */}
          {together !== null && <div className="ellipsis" style={{ fontSize: 13, marginBottom: 2 }} data-testid="VoiceCountOf">{total ? t('Clips.Filter.AllCharacters') : name}</div>}
          <div className="secondary" style={{ fontSize: 13 }}>
            <b style={{ color: 'var(--text)' }} data-testid="VoiceCountPhrases">{plural('Voices.Count.Phrases', count.phrases)}</b>
            {' · '}{tf('Voices.Join', { first: duration(count.speechMs), second: plural('Voices.Count.Files', count.items) })}
          </div>
          {count.doubtful > 0 && <div className="secondary" style={{ fontSize: 13, marginTop: 2 }}>{plural('Voices.Count.Doubtful', count.doubtful)}</div>}
        </>
      )}
      {enough && (
        <div style={{ marginTop: 12 }}>
          <Button kind="compact primary" icon="chevronRight" onClick={go} testId="VoiceStopGo">
            <span className="ellipsis">{allReady ? t('Clips.Empty.Show') : fromSamples ? t('Voices.Named.ShowSamples') : tf('Voices.Enough.Next', { name: next?.name ?? '' })}</span>
          </Button>
        </div>
      )}
    </div>
  );
}

function CharacterMenu({ voice, onRename, onRemove }: { voice: VoiceDto; onRename: (voice: VoiceDto) => void; onRemove: (voice: VoiceDto) => void }) {
  return (
    <MoreMenu title={t('Project.More')} testId="VoiceMenu" items={[
      { label: t('Detail.Rename'), icon: 'pencil', onClick: () => onRename(voice), testId: 'VoiceMenuRename' },
      'separator',
      { label: t('Voices.Character.Remove'), icon: 'trash', danger: true, onClick: () => onRemove(voice), testId: 'VoiceMenuRemove' },
    ]} />
  );
}

// ==================================================================== the single-voice question (52 A, D85)

function QuestionPanel({ ctx, question, onAnswer, onDecline }: {
  ctx: Context; question: SingleVoiceQuestionDto;
  onAnswer: (itemId: string, voiceId: string | null, newName: string | null) => Promise<void>; onDecline: (itemId: string) => Promise<void>;
}) {
  const { data } = ctx;
  const [name, setName] = useState('');
  const edited = useRef(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);
  // A character whose references resemble the voice is proposed by name, until the user types.
  useEffect(() => {
    if (edited.current || !question.suggestedVoiceId) return;
    const voice = data.voices.find(v => v.id === question.suggestedVoiceId);
    if (voice) setName(voice.name);
  }, [question, data.voices]);

  const trimmed = name.trim();
  const answer = async () => {
    if (busy || trimmed.length === 0) return;
    setBusy(true);
    setError(null);
    try {
      const match = data.voices.find(v => v.name.toLowerCase() === trimmed.toLowerCase());
      await onAnswer(question.itemId, match?.id ?? null, match ? null : trimmed);
    } catch (failure) {
      setError(failure);
    } finally {
      setBusy(false);
    }
  };
  const decline = async () => {
    if (busy) return;
    setBusy(true);
    setError(null);
    try { await onDecline(question.itemId); } catch (failure) { setError(failure); } finally { setBusy(false); }
  };
  const message = error === null ? null : isNameError(error) ? nameError(error) : voiceError(error);
  return (
    <div className="voices-scroll" data-testid="VoicesQuestion">
      <div className="row" style={{ gap: 10 }}>
        <Icon name="mic" size={18} color="var(--accent)" />
        <span className="eyebrow accent">{t('Voices.Question.Eyebrow')}</span>
      </div>
      <div className="section-title" style={{ fontSize: 26, marginTop: 14 }} data-testid="VoicesPanelTitle">{tf('Voices.Question.Title', { name: question.itemName })}</div>
      <div className="secondary" style={{ fontSize: 13, margin: '6px 0 16px' }}>{t('Voices.Question.Text')}</div>
      {question.samples.map(phrase => (
        <div key={phrase.id} className="phrase-row surface" data-testid="QuestionSample">
          <PhraseHead ctx={ctx} phrase={phrase} />
          <PlayError ctx={ctx} phrase={phrase} />
        </div>
      ))}
      <div className="section-title" style={{ margin: '12px 0' }}>{t('Voices.Question.Ask')}</div>
      <div className="row" style={{ gap: 12 }}>
        <input className={'field' + (isNameError(error) ? ' invalid' : '')} style={{ width: 300 }} value={name} maxLength={40}
          list={data.voices.length > 0 ? 'voice-names' : undefined} placeholder={t('Voices.NameDialog.Name')} aria-label={t('Voices.NameDialog.Name')}
          onChange={e => { edited.current = true; setName(e.target.value); setError(null); }}
          onKeyDown={e => { if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); } }} data-testid="QuestionName" />
        {data.voices.length > 0 && <datalist id="voice-names">{data.voices.map(v => <option key={v.id} value={v.name} />)}</datalist>}
        <Button kind="primary" icon="check" onClick={() => void answer()} disabled={busy || trimmed.length === 0} testId="QuestionYes">
          {trimmed.length > 0 ? tf('Voices.Question.Yes', { name: trimmed }) : t('Voices.Question.YesEmpty')}
        </Button>
        <Button onClick={() => void decline()} disabled={busy} testId="QuestionNo">{t('Voices.Question.No')}</Button>
      </div>
      {message && <div className="error-text" role="alert" style={{ marginTop: 8 }} data-testid="QuestionError">{message}</div>}
      <div className="small muted" style={{ fontSize: 13, marginTop: 14 }}>{t('Voices.Question.Hint')}</div>
    </div>
  );
}

// ==================================================================== a voice I keep saying «No» to (D278, 225 A2)

/** «Posible personaje nuevo»: a voice I said «No» to at least three times in two files. Its phrases with the moment's video, as the deck
 * shows a card (163 A, D224): ▶ on one shows it in the video. Then a name for it («Crear personaje con estas N frases», or a character's
 * name to add them to it) or «No me interesa». The Desktop's NewVoicePanel one to one. */
function NewVoicePanel({ ctx, offer, onName, onSetAside }: {
  ctx: Context; offer: NewVoiceDto;
  onName: (offer: NewVoiceDto, voiceId: string | null, newName: string | null) => Promise<void>; onSetAside: (offer: NewVoiceDto) => Promise<void>;
}) {
  const { projectId, data } = ctx;
  const [name, setName] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const [shown, setShown] = useState<PhraseDto | null>(offer.phrases[0] ?? null);
  const [moment, setMoment] = useState<Moment | null>(null);
  const [videoPlaying, setVideoPlaying] = useState(false);
  const [openError, setOpenError] = useState<string | null>(null);
  const videoRef = useRef<HTMLVideoElement | null>(null);
  // ▶ pressed before the video is there: it plays as soon as it is, from this phrase or the start (D306).
  const [waits, setWaits] = useState<PhraseDto | 'start' | null>(null);
  const run = useRef(0);

  // The shown phrase's moment, cut (or found) and paused at its start.
  const shownId = shown?.id ?? null;
  useEffect(() => {
    videoRef.current?.pause();
    setOpenError(null);
    const at = ++run.current;
    if (!shown) return;
    // Passed while its video is on its way, it is not waited for, and the cut makes way for the next one.
    const stop = new AbortController();
    setMoment({ phrase: shown, info: null, loading: true, failure: null, playerFailed: false, positionMs: 0 });
    api.momentVideo(projectId, shown.itemId, shown.startMs, shown.endMs, stop.signal).then(info => {
      if (at === run.current) setMoment({ phrase: shown, info, loading: false, failure: null, playerFailed: false, positionMs: 0 });
    }, failure => {
      if (at === run.current) setMoment({ phrase: shown, info: null, loading: false, failure, playerFailed: false, positionMs: 0 });
    });
    return () => { run.current++; stop.abort(); };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [shownId, projectId]);
  useEffect(() => () => { run.current++; videoRef.current?.pause(); }, []);

  const info = moment?.info ?? null;
  const showVideo = info !== null && !moment!.playerFailed;
  const src = info ? api.momentVideoUrl(projectId, info.itemId, info.phraseStartMs, info.phraseEndMs) : null;
  const windowMs = info ? Math.max(1, info.windowEndMs - info.windowStartMs) : 1;
  const pct = (ms: number) => `${Math.min(100, Math.max(0, (100 * ms) / windowMs))}%`;
  const playFrom = (ms: number) => {
    const element = videoRef.current;
    if (!element) return;
    element.currentTime = Math.min(windowMs, Math.max(0, ms)) / 1000;
    void element.play().catch(() => {});
  };
  // ▶ on a phrase: it goes to the video and plays from its start (its audio when there is no video).
  const playPhrase = (phrase: PhraseDto) => {
    if (phrase.id !== shownId || moment?.loading) { ctx.stopAudio(); setWaits(phrase); setShown(phrase); return; }
    if (showVideo && info) playFrom(phrase.startMs - info.windowStartMs);
    else ctx.toggle(phrase);
  };
  useEffect(() => {
    if (waits === null || !moment || moment.loading || !shown || moment.phrase.id !== shown.id) return;
    setWaits(null);
    if (waits === 'start' && showVideo) playFrom(0);
    else playPhrase(shown);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [waits, moment]);
  const playPause = () => {
    const element = videoRef.current;
    if (moment?.loading) { ctx.stopAudio(); setWaits(waits === null ? 'start' : null); return; }
    if (!showVideo || !element) { if (shown) ctx.toggle(shown); return; }
    if (!element.paused) { element.pause(); return; }
    playFrom(element.ended || element.currentTime * 1000 >= windowMs - 50 ? 0 : element.currentTime * 1000);
  };
  const failure = moment?.failure ?? null;
  const code = failure instanceof ApiError ? failure.code : ErrorCodes.Unexpected;
  const args = failure instanceof ApiError ? failure.args : {};
  const canOpen = info !== null || code === ErrorCodes.VoiceVideoNone && failure !== null;
  const open = async () => {
    if (!shown) return;
    setOpenError(null);
    try { await api.openOriginal(projectId, shown.itemId); } catch (problem) { setOpenError(voiceError(problem)); }
  };

  // Every «No» was said on one character's suggestions: the title names that character.
  const notOf = offer.listed === 0 && offer.notOf.length === 1 ? data.voices.find(v => v.id === offer.notOf[0]) ?? null : null;
  const count = offer.phraseIds.length;
  const files = plural('Voices.NewVoice.Files', offer.items);
  const more = Math.max(0, count - offer.phrases.length);
  const trimmed = name.trim();
  const existing = data.voices.find(v => v.name.toLowerCase() === trimmed.toLowerCase()) ?? null;
  const create = async () => {
    if (busy || trimmed.length === 0) return;
    setBusy(true);
    setError(null);
    try { await onName(offer, existing?.id ?? null, existing ? null : trimmed); } catch (problem) { setError(problem); } finally { setBusy(false); }
  };
  const aside = async () => {
    if (busy) return;
    setBusy(true);
    setError(null);
    try { await onSetAside(offer); } catch (problem) { setError(problem); } finally { setBusy(false); }
  };
  const message = error === null ? null : isNameError(error) ? nameError(error) : voiceError(error);
  return (
    <div className="voices-scroll" data-testid="VoicesNewVoice">
      <div className="row" style={{ gap: 10 }}>
        <Icon name="voiceQuestion" size={18} color="var(--accent)" />
        <span className="eyebrow accent">{t('Voices.NewVoice.Eyebrow')}</span>
      </div>
      <div className="section-title" style={{ fontSize: 26, marginTop: 14 }} data-testid="VoicesPanelTitle">
        {notOf ? plural('Voices.NewVoice.TitleNotOf', count, { name: notOf.name }) : plural('Voices.NewVoice.Title', count)}
      </div>
      <div className="secondary" style={{ fontSize: 13, margin: '6px 0 16px' }}>
        {notOf ? tf('Voices.NewVoice.TextNotOf', { files, name: notOf.name }) : tf('Voices.NewVoice.Text', { files })}
      </div>
      <div className="deck-body" style={{ marginTop: 0 }}>
        <div className="deck-left">
          <div className="moment-frame">
            {src && (
              <video ref={videoRef} src={src} preload="auto" playsInline data-testid="NewVoiceVideo" style={{ display: showVideo ? 'block' : 'none' }}
                onPlay={() => { ctx.stopAudio(); setVideoPlaying(true); }} onPause={() => setVideoPlaying(false)} onEnded={() => setVideoPlaying(false)}
                onTimeUpdate={e => { const ms = e.currentTarget.currentTime * 1000; setMoment(m => m ? { ...m, positionMs: ms } : m); }}
                onError={() => { if (videoPlaying && shown) ctx.toggle(shown); setVideoPlaying(false); setMoment(m => m ? { ...m, playerFailed: true } : m); }} />
            )}
            {showVideo && shown && <div className="moment-subtitle">{tf('Voices.Quote', { text: shown.text.trim() })}</div>}
            {!showVideo && (
              <div className="moment-note">
                <Icon name="film" size={28} color="var(--muted)" />
                {moment?.loading && <div className="small secondary">{t('Voices.Moment.Loading')}</div>}
                {moment?.playerFailed && <div className="strong">{t('Voices.Moment.PlayerFailed')}</div>}
                {failure !== null && (
                  <div>
                    <div className="strong">{errorTitle(code, args)}</div>
                    <div className="small secondary" style={{ marginTop: 4 }}>{errorHelp(code, args)}</div>
                  </div>
                )}
              </div>
            )}
          </div>
          {info && (
            <div className="moment-bar" style={{ marginTop: 10 }}>
              <i className="moment-phrase" style={{ left: pct(info.phraseStartMs - info.windowStartMs), width: pct(info.phraseEndMs - info.phraseStartMs) }} />
              <i className="moment-played" style={{ width: pct(moment!.positionMs) }} />
            </div>
          )}
          <div className="row" style={{ gap: 10, marginTop: 12, flexWrap: 'wrap' }}>
            <Button kind="primary" icon={videoPlaying || waits !== null ? 'pause' : 'play'} onClick={playPause} disabled={!shown} testId="NewVoicePlayPause">
              {t(videoPlaying || waits !== null ? 'Voices.Moment.Pause' : 'Voices.Moment.Play')}
            </Button>
            <Button icon="undo" onClick={() => shown && playPhrase(shown)} disabled={!shown} testId="NewVoiceRepeat">{t('Voices.NewVoice.Repeat')}</Button>
            <Button icon="external" disabled={!canOpen} title={shown ? tf('Voices.Moment.OpenHint', { time: clock(shown.startMs) }) : undefined} testId="NewVoiceOpen"
              onClick={() => void open()}>{t('Voices.Moment.Open')}</Button>
          </div>
          {shown && (
            <div className="secondary ellipsis" style={{ fontSize: 13, marginTop: 10 }}>{tf('Voices.Moment.Where', { item: shown.itemName, time: clock(shown.startMs) })}</div>
          )}
          {openError && <div className="error-text" role="alert" style={{ marginTop: 6 }}>{openError}</div>}
        </div>
        <div className="deck-right" data-testid="NewVoicePhrases">
          <div className="spread" style={{ marginBottom: 10 }}>
            <span className="strong">{t('Voices.NewVoice.Phrases')}</span>
            <span className="small secondary">{t('Voices.NewVoice.PhrasesHint')}</span>
          </div>
          {offer.phrases.map(phrase => {
            const on = phrase.id === shownId;
            return (
              <div key={phrase.id} className={'phrase-row' + (on ? ' deck-card' : ' surface')} data-testid="NewVoicePhrase" data-phrase={phrase.id}>
                <div className="phrase-head">
                  <button type="button" className="phrase-play" onClick={() => playPhrase(phrase)} title={t('Voices.Moment.Phrases.Play')}
                    aria-label={t('Voices.Moment.Phrases.Play')} data-testid="PhrasePlay">
                    <Icon name="play" size={12} />
                  </button>
                  <div className="grow">
                    <div className="spread" style={{ alignItems: 'flex-start', gap: 10 }}>
                      <div className="strong" style={{ fontSize: 15 }} data-testid="PhraseText">{tf('Voices.Quote', { text: phrase.text.trim() })}</div>
                      {on && <span className="small" style={{ color: 'var(--accent)', flex: 'none' }}>{t('Voices.NewVoice.InVideo')}</span>}
                    </div>
                    <div className="secondary" style={{ fontSize: 13, marginTop: 2 }}>
                      {tf('Voices.Meta', { item: phrase.itemName, time: clock(phrase.startMs), length: seconds(phrase.endMs - phrase.startMs) })}
                    </div>
                  </div>
                </div>
                <PlayError ctx={ctx} phrase={phrase} />
              </div>
            );
          })}
          {more > 0 && <div className="small secondary" style={{ fontSize: 13, margin: '0 4px' }}>{plural('Voices.NewVoice.More', more)}</div>}
          <div className="section-title" style={{ margin: '16px 0 10px' }}>{t('Voices.NewVoice.Ask')}</div>
          <input className={'field' + (isNameError(error) ? ' invalid' : '')} style={{ width: '100%' }} value={name} maxLength={40}
            list={data.voices.length > 0 ? 'new-voice-names' : undefined} placeholder={t('Voices.NameDialog.Name')} aria-label={t('Voices.NameDialog.Name')}
            onChange={e => { setName(e.target.value); setError(null); }}
            onKeyDown={e => {
              if (e.key === 'Enter') { e.preventDefault(); void create(); }
              if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); }
            }} data-testid="NewVoiceName" />
          {data.voices.length > 0 && <datalist id="new-voice-names">{data.voices.map(v => <option key={v.id} value={v.name} />)}</datalist>}
          <div className="row" style={{ gap: 10, marginTop: 10, flexWrap: 'wrap' }}>
            <Button kind="primary" icon="check" onClick={() => void create()} disabled={busy || trimmed.length === 0} testId="NewVoiceCreate">
              {existing ? plural('Voices.NewVoice.AddTo', count, { name: existing.name }) : plural('Voices.NewVoice.Create', count)}
            </Button>
            <Button onClick={() => void aside()} disabled={busy} testId="NewVoiceAside">{t('Voices.NewVoice.Aside')}</Button>
          </div>
          {message && <div className="error-text" role="alert" style={{ marginTop: 8 }} data-testid="NewVoiceError">{message}</div>}
          <div className="small muted" style={{ fontSize: 13, marginTop: 10 }}>{t('Voices.NewVoice.Hint')}</div>
        </div>
      </div>
    </div>
  );
}
