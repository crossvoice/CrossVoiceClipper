// M6.2 (D272–D274): a template's searches in the wikis. «Preguntar cada vez» asks once for the template (D273). 221 A: each search and page as the model asks for it, against
// Clipper's limit, a last row while the model thinks or the draft is written, and «Parar». 220: a wiki that does not let a program read it, with «Abrir en el navegador» and «Pegar
// el texto».
import type { ReactNode } from 'react';
import { Button } from '../components';
import type { AssistantDraftPageDto, AssistantWebDto, AssistantWebRequestDto } from '../generated/contracts';
import { has, number, plural, t, tf } from '../i18n';
import { Icon } from '../icons';
import type { AssistantModel } from './model';
import { spoken } from './spoken';
import { say } from './text';

/** The words of a request as they go out: a search's in quotes, a page's title. */
function words(request: AssistantWebRequestDto) {
  return request.kind === 'search' ? tf('Voices.Quote', { text: request.words }) : request.words;
}

function open(address: string | null) {
  if (address && address.startsWith('https://')) window.open(address, '_blank', 'noopener');
}

/** M9.2: what it searches for: a template's lines, something about the series of a project, or Clipper's own releases and issues on GitHub. The texts that are not the same say so. */
const forFacts = (web: AssistantWebDto, key: string) => web.purpose !== 'lines' && has(`${key}.Facts`) ? `${key}.Facts` : key;

const trouble = (state: string) => state === 'Refused' || state === 'Failed' || state === 'Missing';

export const Web = spoken(({ model, web }: { model: AssistantModel; web: AssistantWebDto }): ReactNode => {
  const first = web.requests[0];
  // 220: the address of a site that is not on Clipper's list is never asked.
  if (first && web.requests.length === 1 && web.ended && web.used === 0 && first.note?.key === 'Assistant.Web.NotListed') return (
    <div className="assistant-card warn" data-testid="AssistantWeb" data-refused="true">
      <div className="ct"><Icon name="alert" size={17} color="var(--warning)" /><b>{t('Assistant.Web.Refused.Title')}</b></div>
      <div className="cs" data-testid="AssistantWebNote">{say(first.note)}</div>
      <div className="buttons">
        {first.address && <Button kind="compact" icon="external" onClick={() => open(first.address)} testId="AssistantWebOpen">{t('Assistant.Web.Button.Open')}</Button>}
        <Button kind="compact primary" icon="doc" onClick={() => model.pasteHere()} testId="AssistantWebPaste">{t('Assistant.Web.Button.Paste')}</Button>
      </div>
    </div>
  );
  const github = web.purpose === 'clipper';
  // D273: one question for the template; then it goes as in «Revisión automática».
  if (web.asks) return (
    <div className="assistant-card ask" data-testid="AssistantWeb" data-asks="true">
      <div className="ct"><Icon name="globe" size={17} color="var(--accent)" /><b data-testid="AssistantWebQuestion">{t(github ? 'Assistant.Web.GitHub.Ask' : 'Assistant.Web.Ask.Search')}</b></div>
      <div className="cn" data-testid="AssistantWebOut">{t(github ? 'Assistant.Web.GitHub.Out' : 'Assistant.Web.Ask.Out')}</div>
      <div className="buttons">
        <Button kind="compact" onClick={() => void model.skipWeb(web.id)} testId="AssistantWebSkip">{t(github ? 'Assistant.Web.GitHub.Button.Skip' : 'Assistant.Web.Button.Skip')}</Button>
        <Button kind="compact primary" icon="search" onClick={() => void model.goWeb(web.id)} testId="AssistantWebGo">{t(github ? 'Assistant.Web.GitHub.Button' : 'Assistant.Web.Button.Search')}</Button>
      </div>
    </div>
  );
  // Nothing at all for one that ended with no request (not searched, or switched off while it asked).
  if (web.ended && web.requests.length === 0) return null;
  const working = !web.ended && (web.thinking || web.writing);
  const beyond = web.level >= 2;
  return (
    <div className={'assistant-card' + (web.ended ? '' : ' ask')} data-testid="AssistantWeb" data-ended={web.ended} data-thinking={web.thinking} data-level={web.level}>
      <div className="ct"><Icon name={web.auto ? 'shield' : 'globe'} size={17} color="var(--accent)" />
        <b className="grow">{t(github ? (web.ended ? 'Assistant.Web.GitHub.Done' : 'Assistant.Web.GitHub.Title') : beyond ? (web.ended ? 'Assistant.Web.Beyond.Done' : 'Assistant.Web.Beyond.Title') : web.ended ? 'Assistant.Web.Auto.Done' : 'Assistant.Web.Auto.Title')}</b>
        {!web.ended && <button type="button" className="link-button" onClick={() => void model.stopWeb(web.id)} data-testid="AssistantWebStop"><Icon name="stop" size={12} />{t('Assistant.Web.Button.Stop')}</button>}
      </div>
      <div className="wk-meter" data-testid="AssistantWebMeter">
        <span>{web.mostRequests === 0 ? plural('Assistant.Looks.Count.NoLimit', web.used) : tf('Assistant.Looks.Count', { used: number(web.used), most: number(web.mostRequests) })}</span>
        {web.mostRequests > 0 && <span className="bar"><i style={{ width: `${Math.min(100, 100 * web.used / web.mostRequests)}%` }} /></span>}
      </div>
      {(web.requests.length > 0 || working) && (
        <div className="wk-list" data-testid="AssistantWebRequests">
          {web.requests.map(request => <Request key={request.id} request={request} />)}
          {working && (
            <div className="wk-req" role="status" data-testid="AssistantWebWorking">
              <div className="wk-row">
                <span className="spinner" />
                <span className="k">{t(web.writing ? 'Assistant.Web.Row.Write' : 'Assistant.Web.Row.Think')}</span>
                <span className="w ellipsis">{t(web.writing ? forFacts(web, 'Assistant.Web.Row.Write.Text') : 'Assistant.Web.Row.Think.Text')}</span>
                <span className="r">{t(web.writing ? 'Assistant.Web.Going.write' : 'Assistant.Web.Going.think')}</span>
              </div>
            </div>
          )}
        </div>
      )}
      {!web.ended && !web.widen && !web.more && <div className="cn">{t(github ? 'Assistant.Web.GitHub.Rules' : forFacts(web, 'Assistant.Web.Auto.Rules'))}</div>}
      {/* D283 (233 A): the list stops on the question to go beyond the wikis; nothing goes until I answer. */}
      {web.widen && !web.ended && (
        <div className="wk-q" data-testid="AssistantWebWiden">
          <b>{t(forFacts(web, 'Assistant.Web.Widen.Ask'))}</b>
          <div className="cn">{t(forFacts(web, 'Assistant.Web.Widen.Out'))}</div>
          <div className="buttons">
            <Button kind="compact" onClick={() => void model.widenWeb(web.id, false)} testId="AssistantWebKeep">{t(forFacts(web, 'Assistant.Web.Button.Keep'))}</Button>
            <Button kind="compact primary" icon="globe" onClick={() => void model.widenWeb(web.id, true)} testId="AssistantWebWidenGo">{t('Assistant.Web.Button.Widen')}</Button>
          </div>
        </div>
      )}
      {/* D283 (233 A): at the limit it asks whether to go on, in every mode. */}
      {web.more && !web.ended && (
        <div className="wk-q" data-testid="AssistantWebMore">
          <b>{tf('Assistant.Web.More.Ask', { count: number(web.used) })}</b>
          <div className="cn">{web.next === 0 ? t(web.purpose === 'lines' ? 'Assistant.Web.More.Text.NoLimit' : 'Assistant.Web.More.Text.Facts.NoLimit') : tf(forFacts(web, 'Assistant.Web.More.Text'), { more: number(web.next) })}</div>
          <div className="buttons">
            <Button kind="compact" onClick={() => void model.moreWeb(web.id, false)} testId="AssistantWebEnough">{t(forFacts(web, 'Assistant.Web.Button.Enough'))}</Button>
            <Button kind="compact primary" icon="arrow" onClick={() => void model.moreWeb(web.id, true)} testId="AssistantWebMoreGo">
              {web.next === 0 ? t('Assistant.Web.Button.More.NoLimit') : tf('Assistant.Web.Button.More', { more: number(web.next) })}
            </Button>
          </div>
        </div>
      )}
    </div>
  );
});

/** 221 A: one request, as it goes: how many pages a search found, how much of a page was read, or why nothing went. */
const Request = spoken(({ request }: { request: AssistantWebRequestDto }): ReactNode => {
  const mark = request.state === 'Going' ? <span className="spinner" />
    : request.state === 'Read' ? <Icon name="check" size={15} color="var(--active)" />
    : trouble(request.state) ? <Icon name="alert" size={15} color="var(--warning)" />
    : <span className="muted">·</span>;
  const result = request.state === 'Going' ? t(`Assistant.Web.Going.${request.kind}`)
    : request.state === 'Stopped' ? t('Assistant.Web.State.Stopped')
    : request.state === 'Read' && request.note ? say(request.note) : '';
  return (
    <div className="wk-req" data-testid="AssistantWebRequest" data-kind={request.kind} data-state={request.state}>
      <div className="wk-row">
        {mark}
        <span className="k"><span className={'wk-badge ' + request.source} data-testid="AssistantWebSource">{t(`Assistant.Web.Source.${request.source}`)}</span>{t(`Assistant.Web.Kind.${request.kind}`)}</span>
        <span className="w ellipsis" title={request.words}>{words(request)}<em>{request.site}</em></span>
        <span className="r" data-testid="AssistantWebResult">{result}</span>
      </div>
      {trouble(request.state) && request.note && <div className="cs warn-text" data-testid="AssistantWebNote">{say(request.note)}</div>}
    </div>
  );
});

/** 220: «Pegar el texto», where a page could not be read or nothing could go; with where the lines are, on a site Clipper does not read, «Abrir en el navegador»
 *  beside it, as in 220's card (D283). */
export const PasteText = spoken(({ model, address, search }: { model: AssistantModel; address: string | null; search: string | null }): ReactNode => {
  return (
    <div className="buttons" style={{ display: 'flex', justifyContent: 'flex-end', gap: 8, flexWrap: 'wrap' }}>
      {address?.startsWith('https://') && <Button kind="compact" icon="external" onClick={() => open(address)} title={address} testId="AssistantWebOpen">{t('Assistant.Web.Button.Open')}</Button>}
      {/* D283: my browser with the search written; Clipper never reads a search engine. */}
      {search?.startsWith('https://') && <Button kind="compact" icon="search" onClick={() => open(search)} title={search} testId="AssistantWebBrowser">{t('Assistant.Web.Button.Browser')}</Button>}
      <Button kind="compact primary" icon="doc" onClick={() => model.pasteHere()} testId="AssistantWebPaste">{t('Assistant.Web.Button.Paste')}</Button>
    </div>
  );
});

/** M9.2: my browser with the search written, where nothing was found: Clipper never reads a search engine. */
export const SearchInBrowser = spoken(({ search }: { search: string }): ReactNode => (
  <div className="buttons" style={{ display: 'flex', justifyContent: 'flex-end' }}>
    <Button kind="compact" icon="search" onClick={() => open(search)} title={search} testId="AssistantWebBrowser">{t('Assistant.Web.Button.Browser')}</Button>
  </div>
));

/** D283 (236 B): the pages a question's answer comes from, each a link to open in my browser. */
export const Sources = spoken(({ pages }: { pages: AssistantDraftPageDto[] }): ReactNode => (
  <div className="wk-from" data-testid="AssistantSources">
    <span>{t('Assistant.Web.Sources')}</span>
    {pages.map((p, i) => (
      <span key={p.address}>{i > 0 && ', '}<a href={p.address.startsWith('https://') ? p.address : undefined} target="_blank" rel="noopener noreferrer" title={p.address} data-testid="AssistantSource">{p.title}</a><em> · {p.wiki}</em></span>
    ))}
  </div>
));
