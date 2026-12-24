// M7.3 (D276, D277): the assistant looks at my projects by itself. 222 A: each look a row as it goes, in Clipper's words (never the query itself), with what it found by Clipper's
// count, how many it has used of the limit I chose (M9.3), «Parar», and a last row while it thinks or checks its answer; once it has answered, the list stays under the answer. With images
// (D292, 251 A) the same list says where it zoomed in and what it read in the guide.
import type { ReactNode } from 'react';
import type { AssistantLookDto, AssistantLooksDto } from '../generated/contracts';
import { Button } from '../components';
import { has, number, plural, t, tf } from '../i18n';
import { Icon } from '../icons';
import type { AssistantModel } from './model';
import { spoken } from './spoken';

/** The tables a query read, as one phrase: «Clips, personajes y archivos». */
export function tablesSaid(tables: readonly string[]) {
  const names = tables.map(name => has(`Assistant.Looks.Table.${name}`) ? t(`Assistant.Looks.Table.${name}`) : name);
  const said = names.length === 0 ? t('Assistant.Looks.Table.none')
    : names.length === 1 ? names[0]! : `${names.slice(0, -1).join(', ')} ${t('Assistant.Looks.And')} ${names[names.length - 1]!}`;
  return said.charAt(0).toUpperCase() + said.slice(1);
}

/** What a look is about: the tables it read, the file, the comparison or the guide's words. */
function about(look: AssistantLookDto) {
  switch (look.kind) {
    case 'query': return tablesSaid(look.tables);
    case 'compare': return look.words ?? t('Assistant.Looks.Compare.Text');
    case 'guide':
    case 'code': return tf('Voices.Quote', { text: look.words ?? '' });
    case 'clipper': return t('Assistant.Looks.Clipper.Text');
    case 'zoom': return tf('Assistant.Looks.Zoom.Text', { number: look.words ? number(Number(look.words)) : '' });
    default: return look.words ?? '';
  }
}

/** What it found, by Clipper's count. */
function found(look: AssistantLookDto) {
  if (look.state === 'Going') return t('Assistant.Looks.Going');
  if (look.state === 'Failed') return t('Assistant.Looks.Failed');
  if (look.found === null) return '';
  const counted = { query: 'Assistant.Looks.Rows', read: 'Assistant.Looks.Phrases', compare: 'Assistant.Looks.Matches', guide: 'Assistant.Looks.Sections', code: 'Assistant.Unit.Files', file: 'Assistant.Looks.Lines' }[look.kind];
  return counted ? plural(counted, look.found) : '';
}

/** M9.1: every look so far is at Clipper itself, not at a project. */
const Inside = ['clipper', 'code', 'file'];
const atClipper = (looks: AssistantLooksDto) => looks.looks.some(l => Inside.includes(l.kind)) && looks.looks.every(l => Inside.includes(l.kind) || l.kind === 'guide');

export const Looks = spoken(({ model, looks, project, images = false }: { model: AssistantModel; looks: AssistantLooksDto; project: boolean; images?: boolean }): ReactNode => {
  if (looks.ended && looks.looks.length === 0) return null;
  const going = !looks.ended;
  // The last row: while it checks its answer, or while it thinks what to look at next.
  const working = going && !looks.more && (looks.checking || !looks.looks.some(l => l.state === 'Going'));
  return (
    <div className={'assistant-card looks' + (going ? ' ask' : ' ended')} data-testid="AssistantLooks" data-ended={looks.ended} data-checking={looks.checking}>
      <div className="ct">
        <Icon name="search" size={going ? 17 : 15} color={going ? 'var(--accent)' : 'var(--secondary)'} />
        {going
          ? <b className="grow" data-testid="AssistantLooksTitle">{t(images ? 'Assistant.Looks.Title.Images' : atClipper(looks) ? 'Assistant.Looks.Title.Clipper' : project ? 'Assistant.Looks.Title' : 'Assistant.Looks.Title.All')}</b>
          : <span className="grow secondary" data-testid="AssistantLooksTitle">{plural('Assistant.Looks.Done', looks.used)}</span>}
        {/* While it asks whether to go on nothing is under way: «Responde con lo visto» is what ends it. */}
        {going && !looks.more && <button type="button" className="link-button" onClick={() => void model.cancel()} data-testid="AssistantLooksStop"><Icon name="stop" size={12} />{t('Assistant.State.Stop')}</button>}
      </div>
      {going && (
        <div className="wk-meter" data-testid="AssistantLooksMeter">
          {/* M9.3: with no limit, how many, and no bar. */}
          <span>{looks.mostLooks === 0 ? plural('Assistant.Looks.Count.NoLimit', looks.used) : tf('Assistant.Looks.Count', { used: number(looks.used), most: number(looks.mostLooks) })}</span>
          {looks.mostLooks > 0 && <span className="bar"><i style={{ width: `${Math.min(100, 100 * looks.used / looks.mostLooks)}%` }} /></span>}
        </div>
      )}
      {(looks.looks.length > 0 || working) && (
        <div className="wk-list" data-testid="AssistantLooksList">
          {looks.looks.map((look, i) => <Look key={i} look={look} />)}
          {working && (
            <div className="wk-req" role="status" data-testid="AssistantLooksWorking" data-checking={looks.checking}>
              <div className="wk-row">
                <span className="spinner" />
                <span className="k">{t(looks.checking ? 'Assistant.Looks.Row.Check' : 'Assistant.Looks.Row.Think')}</span>
                <span className="w ellipsis">{t(looks.checking ? 'Assistant.Looks.Row.Check.Text' : 'Assistant.Looks.Row.Think.Text')}</span>
                <span className="r">{t('Assistant.Looks.Thinking')}</span>
              </div>
            </div>
          )}
        </div>
      )}
      {/* 255 A: at the limit it asks whether to go on, as the internet's list does. */}
      {going && looks.more && looks.id && (
        <div className="wk-q" data-testid="AssistantLooksMore">
          <b>{tf('Assistant.Looks.More.Ask', { count: number(looks.used) })}</b>
          <div className="cn">{looks.next === 0 ? t('Assistant.Looks.More.Text.NoLimit') : tf('Assistant.Looks.More.Text', { more: number(looks.next) })}</div>
          <div className="buttons">
            <Button kind="compact" onClick={() => void model.moreLooks(looks.id!, false)} testId="AssistantLooksEnough">{t('Assistant.Looks.Button.Enough')}</Button>
            <Button kind="compact primary" icon="arrow" onClick={() => void model.moreLooks(looks.id!, true)} testId="AssistantLooksMoreGo">
              {looks.next === 0 ? t('Assistant.Web.Button.More.NoLimit') : tf('Assistant.Web.Button.More', { more: number(looks.next) })}
            </Button>
          </div>
        </div>
      )}
      {going && !looks.more && <div className="cn" data-testid="AssistantLooksRules">{t(images ? 'Assistant.Looks.Rules.Images' : 'Assistant.Looks.Rules')}</div>}
    </div>
  );
});

/** 222 A: one look, its mark, kind, what it was about and what it found. */
const Look = spoken(({ look }: { look: AssistantLookDto }): ReactNode => {
  const mark = look.state === 'Going' ? <span className="spinner" />
    : look.state === 'Done' ? <Icon name="check" size={15} color="var(--active)" />
    : <Icon name="alert" size={15} color="var(--warning)" />;
  const said = about(look);
  // A query of another project names it, as a request names its wiki.
  const other = look.kind === 'query' ? look.words : null;
  return (
    <div className="wk-req" data-testid="AssistantLook" data-kind={look.kind} data-state={look.state}>
      <div className="wk-row">
        {mark}
        <span className="k">{t(`Assistant.Looks.Kind.${look.kind}`)}</span>
        <span className="w ellipsis" title={said}>{said}{other && <em>{other}</em>}</span>
        <span className="r" data-testid="AssistantLookFound">{found(look)}</span>
      </div>
    </div>
  );
});

/** While it looks or checks, the list has its own «Parar»: the turn's waiting line is not shown. */
export const looking = (blocks: readonly { looks?: AssistantLooksDto | null }[]) => blocks.some(b => b.looks && !b.looks.ended);
