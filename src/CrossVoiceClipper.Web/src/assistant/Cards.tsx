// M9.5 and M9.6: what the new cards hold. 258: what an action would do as rows with their names. 256 C: a category's text in boxes, to correct by hand before it is saved, with what it
// says now under it. 257 A: the Compositor's phrases, each with ▶, its pieces and its mark. 259 A: the files of Clipper's own code an answer comes from. And a card that takes files out of
// the project says what goes with the ones left marked.
import { Fragment, useEffect, useState, type ReactNode } from 'react';
import { PcmPlayer, type PieceSource } from '../audio';
import { MontageMaxMs, montageSource } from '../composer/text';
import type { AssistantCardDto, AssistantClipDto, AssistantCodeDto, AssistantFileDto, AssistantPhraseDto, AssistantRowDto, AssistantStepDto, AssistantTextDto, AssistantValueDto, CategoryTextDto } from '../generated/contracts';
import { number, plural, t, tf } from '../i18n';
import { Icon, type IconName } from '../icons';
import { clipMark, type AssistantModel } from './model';
import { spoken } from './spoken';
import { say } from './text';

/** The mark of a card by what it does; a hand for the rest, since it waits for mine. */
const Marks: Record<string, IconName> = {
  'projects.copy': 'copy', 'profiles.create': 'export', 'profiles.change': 'export', 'settings.library': 'folder', 'templates.define': 'pencil', 'templates.add_category': 'plus',
  'composer.phrase': 'grid', 'composer.save': 'grid',
};
export const markOf = (action: string): IconName => Marks[action] ?? 'hand';

// ------------------------------------------------------------------ one player for every list of a card

const player = new PcmPlayer();
let playingList: ((id: string | null) => void) | null = null;

/** What plays of a list: one thing at a time in the whole conversation, and the same ▶ stops it. */
export function useListPlayer(): { playing: string | null; failed: boolean; play: (id: string, source: PieceSource, lengthMs: number) => void } {
  const [playing, setPlaying] = useState<string | null>(null);
  const [failed, setFailed] = useState(false);
  useEffect(() => () => { if (playingList === setPlaying) { player.stop(); playingList = null; } }, []);
  const play = (id: string, source: PieceSource, lengthMs: number) => {
    const again = playing === id;
    player.stop();
    playingList?.(null);
    playingList = null;
    setFailed(false);
    if (again) return;
    player.onEnded = () => setPlaying(null);
    player.onFailed = () => { setPlaying(null); setFailed(true); };
    playingList = setPlaying;
    setPlaying(id);
    player.play(source, 0, lengthMs);
  };
  return { playing, failed, play };
}

export function PlayMark({ playing, onClick, testId }: { playing: boolean; onClick: () => void; testId: string }) {
  return (
    <button type="button" className={'play' + (playing ? ' on' : '')} onClick={onClick} title={t(playing ? 'Voices.Stop' : 'Assistant.Card.Clips.Play')} aria-label={t(playing ? 'Voices.Stop' : 'Assistant.Card.Clips.Play')} data-testid={testId}>
      <Icon name={playing ? 'stop' : 'play'} size={11} /></button>
  );
}

// ------------------------------------------------------------------ 258

export const Rows = spoken(({ rows }: { rows: AssistantRowDto[] }): ReactNode => (
  <div className="kv" data-testid="AssistantRows">
    {rows.map((row, i) => (
      <Fragment key={i}>
        <span className="k">{say(row.name)}</span>
        <div data-testid="AssistantRow" data-name={row.name.key}>
          {row.values.map((value, j) => <div key={j} className={row.checked ? 'ok' : undefined}>{row.checked && <Icon name="check" size={13} color="var(--active)" />}<span>{say(value)}</span></div>)}
        </div>
      </Fragment>
    ))}
  </div>
));

// ------------------------------------------------------------------ 256 C

const Now = spoken(({ text }: { text: CategoryTextDto }): ReactNode => (
  <div className="words now" data-testid="AssistantWordsNow">
    <div><span className="k">{t('Assistant.Words.Definition')}</span><div>{text.definition || '—'}</div></div>
    {text.examples.length > 0 && <div><span className="k">{t('Assistant.Words.Examples')}</span><ul>{text.examples.map((e, i) => <li key={i}>{e}</li>)}</ul></div>}
    {text.exclude.length > 0 && <div><span className="k">{t('Assistant.Words.Exclude')}</span><div>{text.exclude}</div></div>}
  </div>
));

/** How many lines a box shows: what is written in it, with a little room for what wraps. */
const linesFor = (text: string, least: number) => Math.min(9, Math.max(least, text.split('\n').reduce((n, line) => n + Math.max(1, Math.ceil(line.length / 62)), 0)));

export const Words = spoken(({ model, step }: { model: AssistantModel; step: AssistantStepDto }): ReactNode => {
  const [open, setOpen] = useState(false);
  const written = model.writtenIn(step);
  const now = step.words!.now;
  return (
    <>
      <div className="words" data-testid="AssistantWordsBoxes">
        <label><span className="k">{t('Assistant.Words.Definition')}</span>
          <textarea className="field textarea" rows={linesFor(written.definition, 2)} value={written.definition} onChange={e => model.write(step, { definition: e.currentTarget.value })} data-testid="AssistantWordsDefinition" /></label>
        <label><span className="k">{t('Assistant.Words.Examples')}</span>
          <textarea className="field textarea" rows={linesFor(written.examples, 3)} value={written.examples} onChange={e => model.write(step, { examples: e.currentTarget.value })} data-testid="AssistantWordsExamples" /></label>
        <label><span className="k">{t('Assistant.Words.Exclude')}</span>
          <textarea className="field textarea" rows={linesFor(written.exclude, 1)} value={written.exclude} onChange={e => model.write(step, { exclude: e.currentTarget.value })} data-testid="AssistantWordsExclude" /></label>
      </div>
      {written.definition.trim().length === 0 && <div className="cs warn-text" data-testid="AssistantWordsEmpty">{t('Assistant.Words.Empty')}</div>}
      {now && (
        <>
          <button type="button" className="link-button" onClick={() => setOpen(!open)} aria-expanded={open} data-testid="AssistantWordsShowNow"><Icon name={open ? 'chevronDown' : 'chevronRight'} size={13} />{t('Assistant.Words.Now')}</button>
          {open && <Now text={now} />}
        </>
      )}
    </>
  );
});

// ------------------------------------------------------------------ 257 A

export const Phrases = spoken(({ model, card, step, phrases }: { model: AssistantModel; card: AssistantCardDto; step: AssistantStepDto; phrases: AssistantPhraseDto[] }): ReactNode => {
  const { playing, failed, play } = useListPlayer();
  const project = card.projectId;
  const voice = step.title.values?.name?.text;
  return (
    <>
    <div className="clips" data-testid="AssistantPhrases">
      {phrases.map(phrase => {
        const pieces = plural('Assistant.Card.Phrases.Pieces', phrase.pieces.length);
        return (
          <div key={phrase.id} className="clip" data-testid="AssistantPhrase">
            {phrases.length > 1 ? <input type="checkbox" checked={model.isMarked(card, clipMark(step.id, phrase.id))} onChange={e => model.mark(card, clipMark(step.id, phrase.id), e.currentTarget.checked)} aria-label={phrase.text} data-testid="AssistantPhraseMark" />
              : <span />}
            <PlayMark playing={playing === phrase.id} testId="AssistantPhrasePlay"
              onClick={() => { if (project) play(phrase.id, montageSource(project, { voiceId: phrase.voiceId, pieces: phrase.pieces, origin: 'Request', model: null }), MontageMaxMs); }} />
            <span className="t" title={phrase.review ?? undefined}>
              {/* It is read whole before it is sent. */}
              <span className="wraps">{tf('Voices.Quote', { text: phrase.text })}</span>
              <em className="ellipsis">{voice ? `${voice} · ${pieces}` : pieces}</em>
            </span>
            <span className="s">{phrase.score === null ? '' : `${number(phrase.score)}/${number(10)}`}</span>
          </div>
        );
      })}
    </div>
    {failed && <div className="cs warn-text" role="alert" data-testid="AssistantPhrasesFailed">{t('Voices.PlayFailed')}</div>}
    </>
  );
});

// ------------------------------------------------------------------ 259 A

export const Code = spoken(({ code }: { code: AssistantCodeDto }): ReactNode => (
  <div className="assistant-code" data-testid="AssistantCode">
    <div className="h"><Icon name="code" size={14} />{tf('Assistant.Code.From', { version: code.version })}</div>
    {code.files.map((file, i) => (
      <div key={i} className="f" data-testid="AssistantCodeFile">
        {file.address?.startsWith('https://')
          ? <a href={file.address} target="_blank" rel="noopener noreferrer" title={tf('Assistant.Code.Open', { from: number(file.fromLine), to: number(file.toLine) })}>{file.name}</a> : <b>{file.name}</b>}
        <em>{file.folder}</em>
      </div>
    ))}
  </div>
));

// ------------------------------------------------------------------ what a card that takes files out, or deletes clips, says of the ones left marked

const Remove = 'Assistant.Do.FilesRemove.';
const counted = (key: string, count: number): AssistantTextDto => ({ key, values: null, count });
const withCount = (value: AssistantValueDto | undefined, count: number): AssistantValueDto => ({ ...value!, text: String(count) });

const Delete = 'Assistant.Do.ClipsDelete.';

/** The card that deletes clips: how many, how much their audio takes up and how many are exported, of the ones left marked. */
function deleting(model: AssistantModel, card: AssistantCardDto, step: AssistantStepDto, clips: AssistantClipDto[]): AssistantStepDto {
  const left = clips.filter(c => model.isMarked(card, clipMark(step.id, c.id)));
  if (left.length === clips.length || left.length === 0) return step;
  const exported = left.filter(c => c.exported).length;
  const size = left.reduce((n, c) => n + (c.bytes ?? 0), 0);
  const details = step.details.flatMap((detail): AssistantTextDto[] => detail.key === Delete + 'Exported' ? (exported > 0 ? [counted(detail.key, exported)] : [])
    : (detail.key === Delete + 'Recycled' || detail.key === Delete + 'Forever') && detail.values?.size ? [{ ...detail, values: { ...detail.values, size: withCount(detail.values.size, size) } }] : [detail]);
  return { ...step, title: { ...step.title, count: left.length }, details };
}

/** The title, the details and the files' notes of a step for the files left marked: the Engine's words for all of them, with the totals of these. */
export function followed(model: AssistantModel, card: AssistantCardDto, step: AssistantStepDto): AssistantStepDto {
  if (step.clips && step.clips.every(c => c.bytes !== null)) return deleting(model, card, step, step.clips);
  const files = step.files;
  if (!files || files.some(f => !f.takes)) return step;
  const left = files.filter(f => model.isMarked(card, clipMark(step.id, f.id)));
  if (left.length === files.length || left.length === 0) return step;
  const total = (what: 'phrases' | 'clips' | 'published' | 'samples') => left.reduce((n, f) => n + f.takes![what], 0);
  const going = new Set(left.map(f => f.name));
  // A copy that was going too and is not marked any more stays.
  const stays = (file: AssistantFileDto) => file.note.key === Remove + 'Leaves' && !going.has(file.note.values?.name?.text ?? '');
  const alone = left.filter(f => f.note.key === Remove + 'None' || f.note.key === Remove + 'Leaves' && !stays(f)).length;
  const unknown = left.filter(f => f.note.key === Remove + 'Unknown').length;
  const samples = total('samples');
  const details = step.details.flatMap((detail): AssistantTextDto[] => {
    switch (detail.key) {
      case 'Assistant.Do.SourceDelete.Holds': {
        const v = detail.values!;
        return [{ ...detail, values: { ...v, files: withCount(v.files, left.length), phrases: withCount(v.phrases, total('phrases')), clips: withCount(v.clips, total('clips')), published: withCount(v.published, total('published')) } }];
      }
      case Remove + 'Samples': return samples > 0 ? [counted(detail.key, samples)] : [];
      case Remove + 'Alone': return alone > 0 ? [counted(detail.key, alone)] : [];
      case Remove + 'NotKnown': return unknown > 0 ? [counted(detail.key, unknown)] : [];
      // A line with pieces of two files counts once: of fewer files, only how many at most is known.
      case Remove + 'Composed': return [{ ...detail, key: Remove + 'ComposedAtMost' }];
      default: return [detail];
    }
  });
  return { ...step, title: { ...step.title, count: left.length }, details, files: files.map(f => stays(f) ? { ...f, note: { ...f.note, key: Remove + 'Stays' } } : f) };
}
