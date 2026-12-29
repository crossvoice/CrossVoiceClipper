// N2: the project's «Compositor» tab (157 C with the editor of 158 A, D212). On the left «Pedir frases al modelo local»: the character, what it
// should say, «Proponer», then the proposals (up to Ajustes' lines per category, scrolling under the request) with each piece underlined, the
// model's review, ▶, «Ajustar» and «A la Biblioteca», «Más», the footnote and
// «Escribir yo la frase»; the editor takes the proposals' place. On the right the character's inventory with its search and legend. The work
// is in model.ts.
import { useShell } from '../App';
import { useLayoutEffect, useRef } from 'react';
import { api } from '../api';
import { Banner, Bar, Button, ErrorText, Pill } from '../components';
import type { ComposedLineDto, InventoryRunDto } from '../generated/contracts';
import { number, plural, t, tf, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { seconds } from '../library/text';
import { PieceRow } from './parts';
import { inScene, joinsText, liveCounts, liveRows, liveShare, liveStage, runMs } from './text';
import type { ComposerModel } from './model';

/** While «Proponer» runs, the project banner is the request's, in the extraction's place and style: the GPU does one thing at a time,
 * so a running extraction waits paused until the request ends. */
export function ComposerHeroPill({ model }: { model: ComposerModel }) {
  useLanguage();
  if (!model.proposing) return null;
  const { paused, round, rounds } = model.banner;
  const text = rounds === 0 ? t('Composer.Banner.Starting')
    : tf(paused ? 'Composer.Banner.Paused' : 'Composer.Banner.Running', { round: number(Math.max(1, round)), rounds: number(rounds) });
  return <Pill kind={paused ? 'warn' : 'info'} testId="ComposerRequestPill">{text}</Pill>;
}

export function ComposerHeroButtons({ model }: { model: ComposerModel }) {
  useLanguage();
  if (!model.proposing) return null;
  const busy = model.bannerBusy;
  return (
    <>
      {!model.banner.paused && <Button icon="pause" onClick={() => void model.changeRequest(api.pauseComposer)} disabled={busy} testId="PauseComposerRequest">{t('Extraction.Pause')}</Button>}
      {model.banner.paused && <Button kind="primary" icon="play" onClick={() => void model.changeRequest(api.resumeComposer)} disabled={busy} testId="ResumeComposerRequest">{t('Extraction.Resume')}</Button>}
      <Button kind="danger" icon="close" onClick={() => void model.changeRequest(api.cancelComposer)} disabled={busy} testId="CancelComposerRequest">{t('Extraction.Cancel')}</Button>
    </>
  );
}

/** Firefox's own Escape could stop the page's live connection (L3.2): it is kept from the browser in the tab's fields. */
const keepEscape = (e: React.KeyboardEvent) => { if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); } };

/** The line's words, each piece's underlined in blue and teal by turns (157 C); the line keeps Clipper's capitals and stops. */
export function UnderlinedLine({ line, missing = [] }: { line: ComposedLineDto; missing?: string[] }) {
  const words = line.text.split(/\s+/).filter(w => w.length > 0);
  const counts = line.pieces.map(p => p.text.trim().split(/\s+/).filter(w => w.length > 0).length);
  const groups = counts.reduce((a, b) => a + b, 0) === words.length
    ? counts.map((n, i) => words.slice(counts.slice(0, i).reduce((a, b) => a + b, 0), counts.slice(0, i).reduce((a, b) => a + b, 0) + n).join(' '))
    : line.pieces.map(p => p.text.trim());
  return (
    <span className="composed-line" data-testid="ComposedLine">
      {groups.map((text, i) => <span key={i} className={'piece-u' + (i % 2 === 1 ? ' alt' : '')}>{text}</span>)}
      {missing.map((word, i) => <span key={'m' + i} className="piece-u missing">{word}</span>)}
    </span>
  );
}

function Proposal({ model, line }: { model: ComposerModel; line: ComposedLineDto }) {
  const sent = model.sent.get(line.key);
  const playing = model.isPlaying('line:' + line.key);
  return (
    <div className="panel raised proposal" data-testid="Proposal" data-key={line.key}>
      <div className="proposal-line"><UnderlinedLine line={line} /></div>
      {/* The model's review of the line: its score and its reason, as data. */}
      {line.score !== null && line.score !== undefined && (
        <div className="small secondary" style={{ marginTop: 6 }} data-testid="ProposalScore">
          {tf('Composer.Proposal.Score', { score: number(line.score), review: line.review ?? '' }).replace(/\s*·\s*$/, '')}
        </div>
      )}
      <div className="spread" style={{ marginTop: 10 }}>
        <span className="small secondary" data-testid="ProposalPieces">{plural('Composer.Pieces', line.pieces.length)}</span>
        <div className="row" style={{ gap: 8 }}>
          {sent?.saved && <span className="small" style={{ color: 'var(--active)' }} data-testid="ProposalSent">{t('Composer.Saved')}</span>}
          <button type="button" className={'phrase-play' + (playing ? ' on' : '')} onClick={() => model.playLine(line)} title={t('Composer.Play')} aria-label={t('Composer.Play')}
            data-testid="ProposalPlay"><Icon name={playing ? 'stop' : 'play'} size={12} color={playing ? 'var(--accent)' : 'var(--text)'} /></button>
          <Button kind="compact" icon="sliders" onClick={() => model.adjust(line)} testId="ProposalAdjust">{t('Composer.Adjust')}</Button>
          <Button kind="compact" icon="filePlus" onClick={() => void model.sendProposal(line)} disabled={sent?.saving || sent?.saved} testId="ProposalSave">{t('Composer.ToLibrary')}</Button>
        </div>
      </div>
      {sent?.error && <div style={{ marginTop: 6 }}><ErrorText message={sent.error} testId="ProposalError" /></div>}
    </div>
  );
}

function Ask({ model }: { model: ComposerModel }) {
  const shell = useShell();
  const data = model.data!;
  return (
    <>
      <div className="spread" style={{ alignItems: 'flex-start' }}>
        <div>
          <div className="subhead">{t('Composer.Ask.Title')}</div>
          <div className="small secondary" style={{ marginTop: 3 }}>{t('Composer.Ask.Text')}</div>
        </div>
        <span className="composed-mark big"><Icon name="grid" size={12} />{t('Composer.SavedAsComposed')}</span>
      </div>
      {model.noModel && (
        <div style={{ marginTop: 12 }}>
          <Banner kind="warn" title={t('Composer.NoModel')} testId="ComposerNoModel">
            <Button kind="compact" onClick={shell.showModels} testId="ComposerShowModels">{t('Extraction.Blocked.ShowModels')}</Button>
          </Banner>
        </div>
      )}
      <div className="composer-ask">
        <div>
          <label className="label" htmlFor="composer-character">{t('Composer.Character')}</label>
          <select id="composer-character" className="field" value={model.voiceId ?? ''} onChange={e => model.setVoice(e.target.value)} onKeyDown={keepEscape} data-testid="ComposerCharacter">
            {data.characters.map(c => <option key={c.voiceId} value={c.voiceId}>{c.name}</option>)}
          </select>
        </div>
        <div>
          <label className="label" htmlFor="composer-request">{t('Composer.Request')}</label>
          <input id="composer-request" className="field" value={model.request} placeholder={t('Composer.RequestPlaceholder')} onChange={e => model.setRequest(e.target.value)}
            onKeyDown={e => { keepEscape(e); if (e.key === 'Enter' && model.canPropose) void model.propose(false); }} data-testid="ComposerRequest" />
        </div>
        <Button kind="primary" icon="spark" onClick={() => void model.propose(false)} disabled={!model.canPropose} testId="ComposerPropose">{t('Composer.Propose')}</Button>
      </div>
    </>
  );
}

function Proposals({ model }: { model: ComposerModel }) {
  const proposals = model.proposals;
  const firstLow = proposals?.findIndex(p => p.lowScore) ?? -1;
  return (
    <>
      {(proposals !== null || model.proposing) && (
        <div className="spread" style={{ margin: '18px 0 10px' }}>
          <div className="subhead">{t('Composer.Proposals')}</div>
          {proposals !== null && (
            <div className="row" style={{ gap: 6 }}>
              <span className="small secondary">{model.proposalsModel} ·</span>
              <Button kind="compact" icon="refresh" onClick={() => void model.propose(true)} disabled={!model.canPropose} testId="ComposerMore">{t('Composer.OtherThree')}</Button>
            </div>
          )}
        </div>
      )}
      <ErrorText message={model.proposeError} testId="ComposerError" />
      {model.proposing && <LiveConsole model={model} />}
      {/* Any number of cards: they scroll, the request above them stays. */}
      <div className="composer-proposals" data-testid="ComposerProposals">
        {!model.proposing && proposals !== null && proposals.length === 0 && <div className="small muted" data-testid="ComposerNoProposals">{t('Composer.NoProposals')}</div>}
        {!model.proposing && proposals?.map((line, i) => (
          <div key={line.key}>
            {i === firstLow && <div className="small" style={{ color: 'var(--warning)', margin: '4px 0 8px' }} data-testid="ComposerLowScoreNote">{t('Composer.LowScoreNote')}</div>}
            <Proposal model={model} line={line} />
          </div>
        ))}
      </div>
    </>
  );
}

/** D229 (168 A): while a request runs, the model's live console in the proposals' place: the stage, the round, the time and the good lines
 * so far over a bar, then each round, idea and line with its outcome or review; the newest stays in sight unless the user scrolled up. */
function LiveConsole({ model }: { model: ComposerModel }) {
  const live = model.live;
  const rows = liveRows(live);
  const box = useRef<HTMLDivElement>(null);
  const extent = useRef<number | null>(null);
  useLayoutEffect(() => {
    const el = box.current;
    if (!el) return;
    const previous = extent.current;
    const wasAtEnd = previous === null || el.scrollTop + el.clientHeight >= previous - 24;
    if (wasAtEnd) el.scrollTop = el.scrollHeight;
    extent.current = el.scrollHeight;
  }, [rows.length, rows[rows.length - 1]?.text]);
  return (
    <div className="composer-live" data-testid="ComposerProposing">
      <div className="spread small">
        <span className="composer-live-stage" data-testid="ComposerLiveStage">● {liveStage(live)}</span>
        {live && <span className="secondary" data-testid="ComposerLiveCounts">{liveCounts(live, Date.now() - model.liveStarted)}</span>}
      </div>
      <Bar value={live ? liveShare(live) : 0} />
      <div className="model-console composer-live-console" data-testid="ComposerLive">
        <div className="spread">
          <span className="strong small">{t('Composer.Live.Title')}</span>
          <span className="small muted">{t('Composer.Live.Note')}</span>
        </div>
        <div ref={box} className="model-console-text composer-live-text" tabIndex={0} data-testid="ComposerLiveText">
          {rows.map((row, i) => (
            <div key={i} className={'composer-live-row ' + row.tone} data-testid="ComposerLiveRow" data-kind={row.kind} data-outcome={row.outcome}>{row.text}</div>
          ))}
          <span className="composer-live-cursor" aria-hidden="true">▌</span>
        </div>
      </div>
    </div>
  );
}

function EditorView({ model }: { model: ComposerModel }) {
  const editor = model.editor!;
  const line = editor.line;
  const voice = model.character?.name ?? '';
  const missing = line?.missing ?? [];
  const playing = model.isPlaying('editor');
  return (
    <div className="composer-editor" data-testid="ComposerEditor" data-kind={editor.kind}>
      <div className="spread" style={{ alignItems: 'flex-start' }}>
        <div>
          <div className="subhead" data-testid="ComposerEditorTitle">{t(editor.kind === 'write' ? 'Composer.Editor.WriteTitle' : 'Composer.Editor.Title')}</div>
          <div className="small secondary" style={{ marginTop: 3 }}>
            {editor.kind === 'write' || editor.model === null ? tf('Composer.Editor.FromTyped', { voice }) : tf('Composer.Editor.FromModel', { model: editor.model, voice })}
          </div>
        </div>
        <span className="composed-mark big"><Icon name="grid" size={12} />{t('Composer.SavedAsComposed')}</span>
      </div>
      <label className="label" htmlFor="composer-line" style={{ marginTop: 14 }}>{t('Composer.Editor.Line')}</label>
      <div className="row" style={{ gap: 10 }}>
        <input id="composer-line" className="field grow" value={editor.text} onChange={e => model.setText(e.target.value)} autoFocus={editor.kind === 'write'}
          onSelect={e => { model.caret = e.currentTarget.selectionStart; }}
          disabled={editor.montaging} onKeyDown={e => { keepEscape(e); if (e.key === 'Enter') void model.montage(); }} data-testid="ComposerEditorLine" />
        <Button icon="grid" onClick={() => void model.montage()} disabled={editor.montaging || editor.text.trim().length === 0} testId="ComposerMontage">{t('Composer.Editor.Montage')}</Button>
      </div>
      {line && line.pieces.length + missing.length > 0 && <div className="composer-preview"><UnderlinedLine line={line} missing={missing} /></div>}
      {line && (
        <div className="small" style={{ marginTop: 8 }} data-testid="ComposerEditorSummary">
          <span className="secondary">{tf('Composer.Editor.Summary', { pieces: number(line.pieces.length) })}</span>
          {missing.length > 0 && <span className="error-text"> · {plural('Composer.Editor.Missing', missing.length)}</span>}
        </div>
      )}
      <div className="composer-editor-scroll">
        {!line && <div className="small muted" style={{ marginTop: 16 }}>{t('Composer.Editor.Empty')}</div>}
        {line && (
          <>
            <div className="spread" style={{ margin: '16px 0 8px' }}>
              <div className="subhead">{t('Composer.Editor.Pieces')}</div>
              <span className="small secondary">{t('Composer.Editor.PiecesHelp')}</span>
            </div>
            {line.pieces.map((piece, i) => (
              <PieceRow key={i} index={i} piece={piece} take={editor.takes[i] ?? piece.take} playing={model.isPlaying(`piece:${i}`)}
                busy={editor.saving || editor.montaging} onTake={take => model.setTake(i, take)} onPlay={() => model.playPiece(i)}
                scene={inScene(line.pieces, i)}
                replacements={inScene(line.pieces, i) ? undefined : { playing: take => model.isPlaying(`take:${i}:${take}`), onPlay: take => model.playTake(i, take) }}
                edges={inScene(line.pieces, i) ? undefined : { projectId: model.projectId, value: model.edgesOf(i), onCommit: next => model.setEdges(i, next), playedMs: () => model.playedMs }} />
            ))}
            {missing.map((word, i) => {
              // D233 (169 A): the runs that hold the word, each with ▶ and «Usar»; the help as before when none does.
              const swaps = missing.indexOf(word) === i ? (line.swaps ?? []).filter(s => s.missing === word) : [];
              return (
                <div key={'m' + i} className="panel missing-row" data-testid="MissingWord">
                  <span className="piece-number missing">!</span>
                  <div>
                    <div className="strong error-text">{tf('Composer.Editor.MissingWord', { word, voice })}</div>
                    {swaps.length === 0
                      ? <div className="small secondary" style={{ marginTop: 2 }}>{t('Composer.Editor.MissingHelp')}</div>
                      : (
                        <>
                          <div className="small secondary" style={{ margin: '4px 0 6px' }} data-testid="MissingSwapsHelp">{tf('Composer.Editor.SwapsHelp', { words: swaps[0]!.replaces })}</div>
                          <div className="missing-swaps">
                            {swaps.map(swap => {
                              const on = model.isPlaying('swap:' + swap.missing + ':' + swap.key);
                              return (
                                <span key={swap.key} className="missing-swap" data-testid="MissingSwap" data-key={swap.key}>
                                  <span>{tf('Voices.Quote', { text: swap.text })}</span>
                                  <button type="button" className={'phrase-play small-play' + (on ? ' on' : '')} onClick={() => model.playSwap(swap)} title={on ? t('Voices.Stop') : t('Voices.Play')}
                                    aria-label={on ? t('Voices.Stop') : t('Voices.Play')} data-testid="MissingSwapPlay">
                                    <Icon name={on ? 'stop' : 'play'} size={10} color={on ? 'var(--accent)' : 'var(--text)'} />
                                  </button>
                                  <Button kind="link" onClick={() => model.useSwap(swap)} disabled={editor.montaging} testId="MissingSwapUse">{t('Composer.Editor.Use')}</Button>
                                </span>
                              );
                            })}
                          </div>
                        </>
                      )}
                  </div>
                </div>
              );
            })}
          </>
        )}
        <div style={{ marginTop: 8 }}><ErrorText message={editor.error} testId="ComposerEditorError" /></div>
      </div>
      <div className="composer-foot">
        <Button kind="ghost" icon="chevronLeft" onClick={() => model.back()} testId="ComposerBack">{t('Composer.Editor.Back')}</Button>
        <span className="grow" />
        {editor.saved
          ? <span className="small" style={{ color: 'var(--active)' }} data-testid="ComposerEditorSaved">{t('Composer.Saved')}</span>
          : <span className="small secondary">{t('Composer.Editor.SavedPending')}</span>}
        <Button icon={playing ? 'stop' : 'play'} onClick={() => model.playEditor()} disabled={!line || line.pieces.length === 0 || missing.length !== 0 || editor.montaging} testId="ComposerListen">{t('Composer.Play')}</Button>
        <Button kind="primary" icon="filePlus" onClick={() => void model.saveEditor()} disabled={!model.canSave} testId="ComposerSave">{t('Composer.ToLibrary')}</Button>
      </div>
    </div>
  );
}

/** D233 (169 A): the orders of the «Frases» tab. */
const Sorts = [['shortest', 'Composer.Inventory.Sort.Shortest'], ['longest', 'Composer.Inventory.Sort.Longest'], ['az', 'Composer.Inventory.Sort.Alphabetical'],
  ['joined', 'Composer.Inventory.Sort.Joined']] as const;

/** One run of the «Frases» tab: its words as said and how long it lasts, ▶ and + (into the line); under a line joined inside a scene, how it is
 * joined (D319). */
function RunRow({ model, run }: { model: ComposerModel; run: InventoryRunDto }) {
  const on = model.isPlaying('run:' + run.key);
  return (
    <div className="inventory-run" data-testid="ComposerRun" data-key={run.key} data-ms={runMs(run)} data-join={run.join?.places.map(p => p.kind).join(' ')}>
      <span className="ellipsis" title={run.text}>{tf('Voices.Quote', { text: run.text })}<span className="small muted"> · {seconds(runMs(run))}</span>
        {run.join && <span className="small violet-text inventory-join" data-testid="ComposerRunJoin">{joinsText(run.join.places)}</span>}</span>
      <button type="button" className={'phrase-play' + (on ? ' on' : '')} onClick={() => model.playRun(run)} title={on ? t('Voices.Stop') : t('Voices.Play')}
        aria-label={on ? t('Voices.Stop') : t('Voices.Play')} data-testid="ComposerRunPlay">
        <Icon name={on ? 'stop' : 'play'} size={12} color={on ? 'var(--accent)' : 'var(--text)'} />
      </button>
      <button type="button" className="phrase-play add" onClick={() => model.insert(run.text)} title={t('Composer.Inventory.Insert')} aria-label={t('Composer.Inventory.Insert')}
        data-testid="ComposerRunInsert"><Icon name="plus" size={12} color="var(--accent)" /></button>
    </div>
  );
}

/** D233 (169 A): the character's inventory, only what the montage can cut: «Frases» (its runs, with ▶ and +, in an order) or «Palabras»
 * (the words cut between pauses; a click puts one in the line), the search over the tab shown, and at the foot the switch that also shows
 * the words said only in fluent speech, dim and not insertable. */
function Inventory({ model }: { model: ComposerModel }) {
  const inventory = model.inventory;
  const character = model.character;
  const phrasesTab = model.inventoryTab === 'phrases';
  const phrases = phrasesTab ? model.phrases : [];
  const words = phrasesTab ? [] : model.words;
  const search = t(phrasesTab ? 'Composer.Inventory.SearchPhrases' : 'Composer.Inventory.SearchWords');
  const empty = inventory !== null && (phrasesTab ? phrases.length === 0 : words.length === 0) && model.search.trim().length > 0;
  return (
    <div className="panel composer-inventory" data-testid="ComposerInventory" data-tab={model.inventoryTab}>
      <div className="subhead" data-testid="ComposerInventoryTitle">{tf('Composer.Inventory.Title', { voice: character?.name ?? '' })}</div>
      {inventory && (
        <div className="small secondary" style={{ marginTop: 3 }} data-testid="ComposerInventorySummary">
          {inventory.joined > 0
            ? tf('Composer.Inventory.UsableJoined', { whole: number(inventory.whole), runs: number(inventory.runs), joined: number(inventory.joined) })
            : tf('Composer.Inventory.Usable', { whole: number(inventory.whole), runs: number(inventory.runs) })}
        </div>
      )}
      <div className="segment" role="radiogroup" style={{ alignSelf: 'flex-start', marginTop: 12 }}>
        <button type="button" role="radio" aria-checked={phrasesTab} className={phrasesTab ? 'on' : ''} onClick={() => model.setInventoryTab('phrases')}
          data-testid="ComposerInventoryPhrases">{tf('Composer.Inventory.PhrasesTab', { count: number((inventory?.runs ?? 0) + (inventory?.joined ?? 0)) })}</button>
        <button type="button" role="radio" aria-checked={!phrasesTab} className={!phrasesTab ? 'on' : ''} onClick={() => model.setInventoryTab('words')}
          data-testid="ComposerInventoryWords">{tf('Composer.Inventory.WordsTab', { count: number(model.cuttableCount) })}</button>
      </div>
      <div className="search" style={{ marginTop: 10 }}>
        <span className="ico"><Icon name="search" size={15} /></span>
        <input className="field" value={model.search} onChange={e => model.setSearch(e.target.value)} onKeyDown={keepEscape} placeholder={search}
          aria-label={search} data-testid="ComposerInventorySearch" />
      </div>
      {phrasesTab && (
        <div className="small secondary inventory-sort" data-testid="ComposerInventorySort">
          {t('Composer.Inventory.Sort')}{' '}
          {Sorts.filter(([sort]) => sort !== 'joined' || (inventory?.joined ?? 0) > 0).map(([sort, key], i) => (
            <span key={sort}>
              {i > 0 && ' · '}
              <button type="button" className={'inventory-sort-option' + (model.sort === sort ? ' on' : '')} aria-pressed={model.sort === sort} onClick={() => model.setSort(sort)}
                data-testid="ComposerInventorySortOption" data-sort={sort}>{t(key)}</button>
            </span>
          ))}
        </div>
      )}
      {!inventory && <span className="spinner small" style={{ marginTop: 12 }} />}
      {empty && <div className="small muted" style={{ marginTop: 10 }} data-testid="ComposerInventoryNoMatch">{t('Composer.Inventory.NoMatch')}</div>}
      {phrasesTab
        ? <div className="inventory-runs" data-testid="ComposerRuns">{phrases.map(run => <RunRow key={run.key} model={model} run={run} />)}</div>
        : (
          <div className="word-groups" style={{ marginTop: 12 }} data-testid="ComposerWords">
            {/* D242: «Ordenando las palabras por tipo…», or why they are not sorted yet. */}
            {model.kindsNote && <div className="small secondary" style={{ marginBottom: 8 }} data-testid="ComposerKindsNote">{model.kindsNote}</div>}
            {/* D242 (171 A with colours): a section per kind, each word in its kind's colour. */}
            {model.wordGroups.map(group => (
              <div key={group.kind ?? 'all'} className="word-group" data-kind={group.kind ?? ''} data-testid="ComposerKindGroup">
                {group.kind && (
                  <div className="spread word-group-head">
                    <span className={'kind-' + group.kind} data-testid="ComposerKindTitle">{t('Composer.Kinds.' + group.kind)}</span>
                    <span className="small muted">{number(group.words.length)}</span>
                  </div>
                )}
                <div className="word-chips">
                  {group.words.map(w => (
                    <button type="button" key={w.text} className={'word-chip' + (w.cuttable ? '' : ' dim') + (group.kind ? ' kind-' + group.kind : '')} disabled={!w.cuttable}
                      onClick={() => model.insert(w.text)} title={tf('Composer.Inventory.Count', { word: w.text, count: number(w.count) })}
                      data-testid="ComposerWord" data-cuttable={w.cuttable ? 'true' : 'false'} data-kind={group.kind ?? ''}>{w.text}</button>
                  ))}
                </div>
              </div>
            ))}
          </div>
        )}
      <div className="inventory-foot">
        <label className="toggle-row small secondary">
          <input type="checkbox" checked={model.showFluent} onChange={e => model.setShowFluent(e.target.checked)} data-testid="ComposerShowFluent" />
          <span className="track" aria-hidden="true" />
          <span>{plural('Composer.Inventory.ShowFluent', model.fluentCount)}</span>
        </label>
      </div>
    </div>
  );
}

export function ComposerTab({ model }: { model: ComposerModel }) {
  useLanguage();
  const data = model.data;
  if (!data) return <div className="center-fill"><span className="spinner" /></div>;
  if (data.characters.length === 0) return (
    <div className="panel center-fill" data-testid="ComposerEmpty">
      <div className="stack" style={{ width: 620, textAlign: 'center' }}>
        <div className="empty-ico" style={{ alignSelf: 'center' }}><Icon name="grid" size={30} color="var(--violet)" /></div>
        <div className="subtitle" style={{ marginTop: 16 }}>{t('Composer.NoCharacters')}</div>
      </div>
    </div>
  );
  return (
    <div className="composer" data-testid="Composer">
      <div className="panel composer-left">
        {model.editor ? <EditorView model={model} /> : (
          <>
            <Ask model={model} />
            <Proposals model={model} />
            <div className="composer-foot">
              <span className="small secondary grow">{t('Composer.Footnote')}</span>
              <Button kind="link" icon="pencil" onClick={() => model.write()} testId="ComposerWrite">{t('Composer.WriteMyself')}</Button>
            </div>
          </>
        )}
      </div>
      <Inventory model={model} />
    </div>
  );
}
