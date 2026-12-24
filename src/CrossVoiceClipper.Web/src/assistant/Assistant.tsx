// M8 with M7.2 (D255, D256): the assistant, a panel on the right of every page. 194 A: closed, a tab on the right edge; Ctrl + J opens and closes it.
// 195: it pushes the page, its left edge is dragged with the mouse, a double click goes back to 460 pixels, and in a narrow window it opens over the
// page. 196 B: several actions are a plan, one card with a mark for each. 203 A: the clips to decide are listed on their card. 198, 199, 204: the
// permission, the states and the single actions.
import { useCallback, useContext, useEffect, useLayoutEffect, useRef, useState, type ReactNode, type ClipboardEvent as ReactClipboardEvent, type DragEvent as ReactDragEvent, type KeyboardEvent as ReactKeyboardEvent,
  type PointerEvent as ReactPointerEvent } from 'react';
import { api } from '../api';
import { Bar, Button } from '../components';
import { AssistantModes, AssistantSpanStyles, HostEventKinds, type AssistantBlockDto, type AssistantCardDto, type AssistantClipDto, type AssistantFileDto, type AssistantFiguresDto, type AssistantGuideDto, type AssistantGuideLinkDto, type AssistantGuideSectionDto, type AssistantLinkDto, type AssistantStepDto,
  type AssistantTurnDto } from '../generated/contracts';
import { errorHelp, errorTitle, has, inLanguage, number, plural, prepare, supported, t, textDirection, tf } from '../i18n';
import { Icon, type IconName } from '../icons';
import { useConnection, useHostEvents } from '../live';
import { Code, Phrases, PlayMark, Rows, Words, followed, markOf, useListPlayer } from './Cards';
import { Draft } from './Draft';
import { BoxImages, DropImages, ImageButton, ImageProblem, ImageViewer, PrivateImages, QuestionImages, ReplacedImages } from './Images';
import { Looks, looking } from './Looks';
import { PasteText, SearchInBrowser, Sources, Web } from './Web';
import { MinWidth, RailWidth, UsualWidth, assistant, clipMark, imagesIn, linesOf, pageMinWidth, sideWidth, useAssistant, waiting, type AssistantModel } from './model';
import { Spoken, Stay, spoken } from './spoken';
import { Lines, buttonText, plainText, say, span } from './text';

const ModeIcons: Record<string, IconName> = { off: 'ban', ask: 'hand', auto: 'shield' };

/** The widest the panel can be while the page keeps its own minimum; under the panel's smallest width it opens over the page. */
function useRoom(page: string): number {
  const [window_, setWindow] = useState(window.innerWidth);
  useEffect(() => {
    const resized = () => setWindow(window.innerWidth);
    window.addEventListener('resize', resized);
    return () => window.removeEventListener('resize', resized);
  }, []);
  return window_ - sideWidth(window_) - pageMinWidth(page);
}

/** Files, not text, are being dragged. */
const draggingFiles = (e: ReactDragEvent) => [...(e.dataTransfer?.types ?? [])].includes('Files');

/** 248 A: an image pasted with Ctrl + V goes to the box, wherever the panel has the focus; a paste of text alone is left as it is. */
function pasteImages(e: ReactClipboardEvent, model: AssistantModel): boolean {
  if (e.defaultPrevented) return false;
  const files = imagesIn(e.clipboardData);
  if (files.length === 0) return false;
  e.preventDefault();
  void model.addImages(files);
  return true;
}

export function Assistant() {
  const model = useAssistant();
  const { state, generation } = useConnection();
  const room = useRoom(model.where.page);
  const [dropping, setDropping] = useState(false);
  useEffect(() => {
    if (state !== 'online' || !assistant.open) return;
    void assistant.tell();
    void assistant.refresh();
  }, [state, generation]);
  useHostEvents([HostEventKinds.AssistantChanged], event => assistant.moved(event.data.conversation || undefined));
  // The model in use, or that there is one, changes what the panel says at its foot.
  useHostEvents([HostEventKinds.ModelsChanged, HostEventKinds.SettingsChanged], () => { if (assistant.open) void assistant.refresh(); });
  useEffect(() => {
    const key = (e: KeyboardEvent) => {
      if (!(e.ctrlKey || e.metaKey) || e.altKey || e.shiftKey || e.key.toLowerCase() !== 'j') return;
      // The browser's own Ctrl + J opens its downloads.
      e.preventDefault();
      assistant.toggle();
    };
    window.addEventListener('keydown', key);
    return () => window.removeEventListener('keydown', key);
  }, []);
  if (!model.open) return (
    <aside className="assistant-rail" style={{ width: RailWidth }}>
      <button type="button" onClick={() => model.setOpen(true)} title={t('Assistant.Open')} aria-label={t('Assistant.Open')} aria-expanded={false} data-testid="AssistantTab">
        <span className="tab"><Icon name="chat" size={19} /></span>
        <span className="word">{t('Assistant.Title')}</span>
      </button>
    </aside>
  );
  const over = room < MinWidth;
  const widest = over ? Math.max(MinWidth, window.innerWidth - sideWidth(window.innerWidth) - RailWidth) : room;
  const width = Math.min(Math.max(MinWidth, model.width), widest);
  // 249, 251: files dragged over the panel show where they go; dropped, the images join the box.
  const dragOver = (e: ReactDragEvent) => {
    if (!draggingFiles(e)) return;
    e.preventDefault();
    e.stopPropagation();
    e.dataTransfer.dropEffect = 'copy';
    setDropping(true);
  };
  const drop = (e: ReactDragEvent) => {
    setDropping(false);
    if (!draggingFiles(e)) return;
    e.preventDefault();
    e.stopPropagation();
    void model.addImages([...e.dataTransfer.files]);
  };
  return (
    <aside className={'assistant' + (over ? ' over' : '') + (width < 420 ? ' slim' : '')} style={{ width }} aria-label={t('Assistant.Title')} data-testid="AssistantPanel" data-over={over}
      onDragEnter={dragOver} onDragOver={dragOver} onDragLeave={e => { if (!e.currentTarget.contains(e.relatedTarget as Node | null)) setDropping(false); }} onDrop={drop}
      onPaste={e => pasteImages(e, model)}>
      <Grip model={model} width={width} widest={widest} />
      <Head model={model} />
      <div className="assistant-middle">
        <Messages model={model} />
        <PrivateImages model={model} />
        <ImageViewer model={model} />
        {dropping && <DropImages model={model} />}
      </div>
      <Composer model={model} />
    </aside>
  );
}

/** 195: the left edge, dragged with the mouse or moved with the arrows, with the width beside the pointer. */
function Grip({ model, width, widest }: { model: AssistantModel; width: number; widest: number }) {
  const [at, setAt] = useState<number | null>(null);
  const from = useRef({ x: 0, width: 0 });
  const down = (e: ReactPointerEvent<HTMLDivElement>) => {
    if (e.button !== 0) return;
    e.preventDefault();
    e.currentTarget.setPointerCapture(e.pointerId);
    from.current = { x: e.clientX, width };
    setAt(e.clientY);
  };
  const move = (e: ReactPointerEvent<HTMLDivElement>) => {
    if (at === null) return;
    model.setWidth(Math.min(widest, Math.max(MinWidth, from.current.width + from.current.x - e.clientX)));
    setAt(e.clientY);
  };
  const up = () => { if (at !== null) { setAt(null); model.setWidth(model.width, true); } };
  const key = (e: ReactKeyboardEvent) => {
    const step = e.key === 'ArrowLeft' ? 20 : e.key === 'ArrowRight' ? -20 : 0;
    if (step === 0) return;
    e.preventDefault();
    model.setWidth(Math.min(widest, Math.max(MinWidth, width + step)), true);
  };
  return (
    <div className={'assistant-grip' + (at !== null ? ' on' : '')} role="separator" aria-orientation="vertical" aria-label={t('Assistant.Width')} aria-valuenow={width} aria-valuemin={MinWidth}
      aria-valuemax={widest} tabIndex={0} title={at === null ? t('Assistant.Width') : undefined} onPointerDown={down} onPointerMove={move} onPointerUp={up} onLostPointerCapture={up}
      onDoubleClick={() => model.setWidth(UsualWidth, true)} onKeyDown={key} data-testid="AssistantGrip">
      <i />
      {at !== null && <span className="width" style={{ top: at }} data-testid="AssistantWidth"><Icon name="resize" size={18} />{tf('Assistant.Width.Pixels', { width: number(width) })}</span>}
    </div>
  );
}

function Head({ model }: { model: AssistantModel }) {
  const project = model.where.projectId !== null;
  return (
    <header className="assistant-head">
      <Icon name="chat" size={19} color="var(--accent)" />
      <h2>{t('Assistant.Title')}</h2>
      <span className="scope ellipsis" title={t('Assistant.Scope.Tooltip')} data-testid="AssistantScope">
        <Icon name={project ? 'folder' : 'grid'} size={13} /><span className="ellipsis">{project ? model.where.projectName : t('Assistant.Scope.All')}</span>
      </span>
      <span className="grow" />
      <button type="button" className="ib" onClick={() => model.startNew()} title={t('Assistant.New')} aria-label={t('Assistant.New')} data-testid="AssistantNew"><Icon name="plus" size={17} /></button>
      <button type="button" className="ib" onClick={() => model.setOpen(false)} title={t('Assistant.Close')} aria-label={t('Assistant.Close')} aria-expanded data-testid="AssistantClose">
        <Icon name="close" size={16} />
      </button>
    </header>
  );
}

// ------------------------------------------------------------------ the conversation

function Messages({ model }: { model: AssistantModel }) {
  const box = useRef<HTMLDivElement>(null);
  const atEnd = useRef(true);
  const last = model.last;
  const count = model.turns.length;
  // A new question goes to the end; what grows below follows while I am there.
  useLayoutEffect(() => { atEnd.current = true; }, [count]);
  useLayoutEffect(() => { if (atEnd.current && box.current) box.current.scrollTop = box.current.scrollHeight; });
  const stay = useCallback(() => { atEnd.current = false; }, []);
  // I4: an answer in another language than the screen's says its cards in it, once its catalog is here; one Clipper has no catalog for, in the screen's.
  const [, redraw] = useState(0);
  const spokenIn = [...new Set(model.turns.map(turn => turn.language))].join(' ');
  useEffect(() => {
    for (const code of spokenIn.split(' ')) void prepare(code).then(loaded => { if (loaded) redraw(n => n + 1); });
  }, [spokenIn]);
  return (
    <Stay.Provider value={stay}>
    <div className="assistant-messages" ref={box} aria-live="polite" data-testid="AssistantMessages"
      onScroll={e => { const el = e.currentTarget; atEnd.current = el.scrollHeight - el.scrollTop - el.clientHeight < 40; }}>
      {count === 0 && <Empty model={model} />}
      {model.turns.map(turn => <Spoken.Provider key={turn.id} value={supported(turn.language) ? turn.language : null}><Turn model={model} turn={turn} last={turn === last} /></Spoken.Provider>)}
    </div>
    </Stay.Provider>
  );
}

function Empty({ model }: { model: AssistantModel }) {
  const project = model.where.projectId !== null;
  const examples = (project ? [1, 2, 3, 6] : [7, 8, 4]).map(n => `Assistant.Empty.Example${n}`);
  return (
    <div className="assistant-empty" data-testid="AssistantEmpty">
      <div className="subhead">{t('Assistant.Empty.Title')}</div>
      <div className="secondary">{project ? tf('Assistant.Empty.Project', { project: model.where.projectName }) : t('Assistant.Empty.All')}</div>
      <div className="examples">
        {examples.map(key => <button key={key} type="button" onClick={() => void model.example(t(key))} disabled={model.busy} data-testid="AssistantExample">{t(key)}</button>)}
      </div>
    </div>
  );
}

const Turn = spoken(({ model, turn, last }: { model: AssistantModel; turn: AssistantTurnDto; last: boolean }): ReactNode => {
  const images = (turn.images?.length ?? 0) > 0;
  return (
    <div className="assistant-turn" data-testid="AssistantTurn" data-state={turn.state}>
      {(turn.question.length > 0 || turn.pastedLines > 0 || images) && (
        <div className="me" data-testid="AssistantQuestion" dir={textDirection(turn.question)}>
          {images && <QuestionImages model={model} turn={turn} />}
          {turn.question}
          {turn.pastedLines > 0 && <Pasted lines={turn.pastedLines} read={() => model.pastedOf(turn.id)} />}
        </div>
      )}
      {turn.blocks.map((block, i) => <Block key={i} model={model} block={block} project={turn.projectId !== null} images={images} />)}
      {waiting(turn) && !looking(turn.blocks) && <Waiting model={model} turn={turn} />}
      {turn.state === 'Cancelled' && <div className="muted small" data-testid="AssistantCancelled">{t(turn.blocks.some(b => b.lines) ? 'Assistant.State.Stopped' : turn.blocks.some(b => b.looks) ? 'Assistant.Looks.Stopped' : 'Assistant.State.Cancelled')}</div>}
      {turn.state === 'Failed' && (
        <div className="assistant-card failed" role="alert" data-testid="AssistantFailed">
          <div className="ct"><Icon name="alert" size={17} color="var(--error)" /><b>{t('Assistant.Failed.Title')}</b></div>
          <div className="cs">{t(has(`Assistant.Failed.${turn.errorReason}`) ? `Assistant.Failed.${turn.errorReason}` : 'Assistant.Failed.other')}</div>
          <div className="buttons">
            {turn.errorReason === 'load' && <Button kind="compact" onClick={() => model.go({ ...Nowhere, page: 'models' })}>{t('Assistant.NoModel.Go')}</Button>}
            {last && turn.errorReason !== 'project' && <Button kind="compact" onClick={() => void model.send(turn.question, turn)} disabled={model.busy} testId="AssistantRetry">{t('Assistant.Retry')}</Button>}
          </div>
        </div>
      )}
    </div>
  );
});

/** 197 A: a longer text pasted, with its lines counted; «Ver» unfolds it. */
const Pasted = spoken(({ lines, read, onRemove }: { lines: number; read: () => Promise<string> | string; onRemove?: () => void }): ReactNode => {
  const stay = useContext(Stay);
  const [text, setText] = useState<string | null>(null);
  const toggle = async () => {
    if (text !== null) { setText(null); return; }
    stay();
    try { setText(await read()); } catch { /* the live connection says it */ }
  };
  // What was pasted changed while it was unfolded.
  useEffect(() => { if (text !== null && onRemove) setText(read() as string); }, [lines]);
  return (
    <div className="pasted" data-testid="AssistantPasted" data-lines={lines}>
      <div className="row">
        <Icon name="list" size={14} /><span>{plural('Assistant.Pasted', lines)}</span>
        <button type="button" className="link-button" onClick={() => void toggle()} aria-expanded={text !== null} data-testid="AssistantPastedShow">{t(text === null ? 'Assistant.Pasted.Show' : 'Assistant.Pasted.Hide')}</button>
        {onRemove && <><span className="grow" /><button type="button" className="ib" onClick={onRemove} title={t('Assistant.Pasted.Remove')} aria-label={t('Assistant.Pasted.Remove')} data-testid="AssistantPastedRemove"><Icon name="close" size={13} /></button></>}
      </div>
      {text !== null && <pre data-testid="AssistantPastedText">{text}</pre>}
    </div>
  );
});

const Nowhere = { projectId: null, state: null, voiceId: null, categoryId: null, search: null, coverage: false, addSource: false, templateId: null };

/** 199, 206: loading the model with its seconds, waiting for the extraction, thinking, or writing. */
const Waiting = spoken(({ model, turn }: { model: AssistantModel; turn: AssistantTurnDto }): ReactNode => {
  const [, tick] = useState(0);
  useEffect(() => {
    const timer = window.setInterval(() => tick(n => n + 1), 500);
    return () => window.clearInterval(timer);
  }, []);
  const seconds = Math.floor((Date.now() - (model.loadingSince.get(turn.id) ?? Date.now())) / 1000);
  // 249: a question with images loads the model with its image reader, once.
  const images = turn.state === 'Loading' && (turn.images?.length ?? 0) > 0;
  return (
    <>
      <div className="assistant-wait" role="status" data-testid="AssistantWaiting">
        <span className="spinner" />
        <span className="grow">{turn.state === 'Loading' ? tf(images ? 'Assistant.State.Loading.Images' : 'Assistant.State.Loading', { seconds: number(seconds) }) : t(`Assistant.State.${turn.state}`)}</span>
        <button type="button" className="link-button" onClick={() => void model.cancel()} data-testid="AssistantCancelQuestion">{t(turn.state === 'Writing' ? 'Assistant.State.Stop' : 'Assistant.Cancel')}</button>
      </div>
      {images && <div className="cs" data-testid="AssistantWaitingNote">{t('Assistant.State.Loading.Images.Note')}</div>}
    </>
  );
});

const Block = spoken(({ model, block, project = true, images = false }: { model: AssistantModel; block: AssistantBlockDto; project?: boolean; images?: boolean }): ReactNode => {
  if (block.noModel) return (
    <>
      <div data-testid="AssistantText">{t('Assistant.NoModel.Say')}</div>
      <div className="assistant-card" data-testid="AssistantNoModel">
        <div className="ct"><Icon name="download" size={17} color="var(--warning)" /><b>{t('Assistant.NoModel.Title')}</b></div>
        <div className="cs">{t('Assistant.NoModel.Text')}</div>
        <div className="buttons"><Button kind="compact" onClick={() => model.go({ ...Nowhere, page: 'models' })} testId="AssistantGoModels">{t('Assistant.NoModel.Go')}</Button></div>
      </div>
    </>
  );
  if (block.lines) return <div data-testid="AssistantWords" dir={textDirection(block.lines.flatMap((l) => l.spans.filter((s) => s.style !== AssistantSpanStyles.Code).map((s) => s.text)).join(' '))}><Lines lines={block.lines} /></div>;
  if (block.guide) return <Guide guide={block.guide} />;
  if (block.note) return <div className="cn" data-testid="AssistantLeftOut">{say(block.note)}</div>;
  if (block.text) return <div data-testid="AssistantText" dir={textDirection(plainText(block.text))}>{say(block.text)}</div>;
  if (block.figures) return <Figures model={model} figures={block.figures} />;
  if (block.link) return <PlaceLink model={model} link={block.link} />;
  if (block.card) return <Card model={model} card={block.card} />;
  if (block.draft) return <Draft model={model} draft={block.draft} />;
  if (block.web) return <Web model={model} web={block.web} />;
  if (block.looks) return <Looks model={model} looks={block.looks} project={project} images={images} />;
  if (block.paste) return <PasteText model={model} address={block.open ?? null} search={block.search ?? null} />;
  if (block.sources && block.sources.length > 0) return <Sources pages={block.sources} />;
  if (block.code) return <Code code={block.code} />;
  if (block.search) return <SearchInBrowser search={block.search} />;
  return null;
});

const PlaceLink = spoken(({ model, link, icon = true }: { model: AssistantModel; link: AssistantLinkDto; icon?: boolean }): ReactNode => {
  return (
    <button type="button" className="link-button" onClick={() => model.go(link.place)} data-testid="AssistantLink" data-page={link.place.page}>
      {icon && <Icon name="chevronRight" size={13} />}{say(link.text)}
    </button>
  );
});

/** 199, 206: the guide's sections the search found, on a card, or the ones the answer used, under it. */
const Guide = spoken(({ guide }: { guide: AssistantGuideDto }): ReactNode => {
  return (
    <div className={guide.found ? 'assistant-card guide' : 'assistant-guide'} data-testid="AssistantGuide" data-found={guide.found}>
      <div className={guide.found ? 'ct' : 'cap'}><Icon name="book" size={guide.found ? 17 : 13} color={guide.found ? 'var(--accent)' : undefined} />{guide.found ? <b>{t('Assistant.Guide.Title')}</b> : t('Assistant.Guide.Title')}</div>
      {guide.links.map(link => <GuideLink key={link.id} link={link} />)}
    </div>
  );
});

/** The sections already read, by language. */
const sections = new Map<string, AssistantGuideSectionDto>();

/** 205 B: a section unfolds where its link is, and folds again. */
function GuideLink({ link }: { link: AssistantGuideLinkDto }) {
  const language = useContext(Spoken) ?? 'en';
  const stay = useContext(Stay);
  // The buttons in it are named as on the screen, so another interface language reads it again.
  const key = `${language}/${document.documentElement.lang}/${link.id}`;
  const [open, setOpen] = useState(false);
  const [failed, setFailed] = useState(false);
  const [, read] = useState(0);
  useEffect(() => {
    if (!open || sections.has(key)) return;
    let here = true;
    setFailed(false);
    api.guideSection(link.id, language).then(section => { sections.set(key, section); if (here) read(n => n + 1); }, () => { if (here) setFailed(true); });
    return () => { here = false; };
  }, [open, key]);
  const section = sections.get(key);
  return (
    <div className="guide-link">
      <button type="button" className="link-button" aria-expanded={open} onClick={() => { if (!open) stay(); setOpen(!open); }} data-testid="AssistantGuideLink" data-section={link.id}>
        <Icon name={open ? 'chevronDown' : 'chevronRight'} size={12} />{link.page}{link.heading && ` › ${link.heading}`}
      </button>
      {open && section && <div className="guide-section" data-testid="AssistantGuideSection"><Lines lines={section.lines} /></div>}
      {open && failed && !section && <div className="cs error-text" role="alert">{inLanguage(language, () => t('Assistant.Guide.Failed'))}</div>}
    </div>
  );
}

/** The figures, only Clipper's (D255). */
const Figures = spoken(({ model, figures }: { model: AssistantModel; figures: AssistantFiguresDto }): ReactNode => {
  return (
    <div className="assistant-card" data-testid="AssistantFigures">
      {figures.heading && <div className="heading" data-testid="AssistantFiguresHeading">{say(figures.heading)}</div>}
      {figures.cells.length > 0 && (
        <div className="cells">
          {figures.cells.map((cell, i) => <div key={i} className={cell.empty ? 'empty' : ''} data-testid="AssistantCell"><span className="ellipsis">{say(cell.name)}</span><b>{cell.empty ? '—' : say(cell.value)}</b></div>)}
        </div>
      )}
      {figures.rows.length > 0 && (
        <div className="rows">
          {figures.rows.map((row, i) => <div key={i} data-testid="AssistantRow"><span className="ellipsis">{say(row.name)}</span><span className={row.empty ? 'muted' : ''}>{say(row.value)}</span></div>)}
        </div>
      )}
      <div className="cn">{t('Assistant.Figures.Note')}</div>
      {figures.links.length > 0 && <div className="links">{figures.links.map((link, i) => <PlaceLink key={i} model={model} link={link} icon={false} />)}</div>}
    </div>
  );
});

// ------------------------------------------------------------------ cards

const Card = spoken(({ model, card }: { model: AssistantModel; card: AssistantCardDto }): ReactNode => {
  const single = card.steps.length === 1 ? followed(model, card, card.steps[0]!) : null;
  // A card is used in the project it was made for.
  const elsewhere = card.open && card.projectId !== null && card.projectId.toLowerCase() !== model.project?.toLowerCase();
  if (single && !card.open) return <DoneStep model={model} step={single} />;
  const marked = model.marked(card);
  const ready = marked.length > 0 && !elsewhere;
  const listed = single?.clips ?? single?.phrases ?? single?.files ?? null;
  if (single) return (
    <div className={'assistant-card ' + (card.deletes ? 'delete' : 'ask')} data-testid="AssistantCard" data-action={single.action} data-deletes={card.deletes}>
      <div className="ct"><Icon name={card.deletes ? 'trash' : markOf(single.action)} size={17} color={card.deletes ? 'var(--error)' : 'var(--accent)'} /><b data-testid="AssistantStepTitle">{say(single.title)}</b>
        {single.files && single.files.length > 1 && <span className="grow small secondary" style={{ textAlign: 'end' }} data-testid="AssistantFilesMarked">
          {tf('Assistant.Card.Marked', { marked: number(marked[0]?.files?.length ?? 0), total: number(single.files.length) })}</span>}</div>
      <Details step={single} />
      {single.words && <Words model={model} step={single} />}
      {single.phrases && <Phrases model={model} card={card} step={single} phrases={single.phrases} />}
      {single.clips && <Clips model={model} card={card} step={single.id} clips={single.clips} />}
      {single.files && <Files model={model} card={card} step={single.id} files={single.files} />}
      <Elsewhere show={elsewhere} />
      <div className="buttons">
        <Button kind="compact" onClick={() => void model.dismiss(card)} testId="AssistantCardCancel">{t('Assistant.Card.Cancel')}</Button>
        {/* 257 A: other phrases like these; 258: the same another way. */}
        {single.phrases && <Button kind="compact" disabled={elsewhere} onClick={() => void model.more(card)} testId="AssistantCardMore">{t('Assistant.Card.Phrases.More')}</Button>}
        {single.other && <Button kind="compact" disabled={!ready} onClick={() => void model.run(card, true)} testId="AssistantCardOther">{say(single.other)}</Button>}
        <Button kind={card.deletes ? 'compact danger' : 'compact primary'} icon={card.deletes ? 'trash' : single.words ? 'check' : undefined} disabled={!ready} onClick={() => void model.run(card)} testId="AssistantCardRun">
          {buttonText(single.button, listed !== null && listed.length > 1 ? (marked[0]?.clips ?? marked[0]?.files ?? []).length : null)}
        </Button>
      </div>
    </div>
  );
  const done = card.steps.filter(s => s.state === 'Done' || s.state === 'Undone').length;
  return (<>
    <div className={'assistant-card' + (card.open ? ' ask' : '')} data-testid="AssistantCard" data-plan="true">
      <div className="ct"><Icon name="list" size={17} color="var(--accent)" /><b data-testid="AssistantPlanTitle">{card.open ? plural('Assistant.Card.Steps', card.steps.length)
        : tf('Assistant.Card.StepsDone', { done: number(done), total: number(card.steps.length) })}</b></div>
      {card.steps.map(step => <PlanStep key={step.id} model={model} card={card} step={step} />)}
      <Elsewhere show={elsewhere} />
      {card.open && (
        <div className="buttons">
          <Button kind="compact" onClick={() => void model.dismiss(card)} testId="AssistantCardCancel">{t('Assistant.Card.Cancel')}</Button>
          <Button kind="compact primary" disabled={!ready} onClick={() => void model.run(card)} testId="AssistantCardRun">
            {marked.length > 1 ? tf('Assistant.Card.DoAll', { count: number(marked.length) }) : t('Assistant.Card.Do')}
          </Button>
        </div>
      )}
    </div>
    <GoesOn steps={card.steps} />
  </>);
});

const Elsewhere = spoken(({ show }: { show: boolean }): ReactNode => {
  return show ? <div className="cs warn-text" data-testid="AssistantElsewhere">{t('Assistant.Cannot.Project')}</div> : null;
});

/** What an action would do: what changes in one text, and whether it can be taken back under it. */
const Details = spoken(({ step }: { step: AssistantStepDto }): ReactNode => {
  const notes = step.details.filter(d => d.key.startsWith('Assistant.Can.'));
  const details = step.details.filter(d => !d.key.startsWith('Assistant.Can.'));
  return (
    <>
      {step.rows && <Rows rows={step.rows} />}
      {details.length > 0 && <div className="cs" data-testid="AssistantDetails">{details.map((d, i) => <span key={i}>{i > 0 && ' '}{say(d)}</span>)}</div>}
      {notes.length > 0 && <div className="cn" data-testid="AssistantNote">{notes.map((d, i) => <span key={i}>{i > 0 && ' '}{say(d)}</span>)}</div>}
    </>
  );
});

const PlanStep = spoken(({ model, card, step: whole }: { model: AssistantModel; card: AssistantCardDto; step: AssistantStepDto }): ReactNode => {
  const step = followed(model, card, whole);
  return (
    <div className="step" data-testid="AssistantStep" data-state={step.state} data-action={step.action}>
      {step.state === 'Waiting' ? (
        <input type="checkbox" checked={model.isMarked(card, step.id)} onChange={e => model.mark(card, step.id, e.currentTarget.checked)} aria-label={step.action} data-testid="AssistantStepMark" />
      ) : <StepMark step={step} />}
      <div className="grow">
        <b data-testid="AssistantStepTitle">{say(step.title)}</b>
        {step.state === 'Waiting' && step.rows && <Rows rows={step.rows} />}
        {step.state === 'Waiting' && <div className="cs">{step.details.map((d, i) => <span key={i}>{i > 0 && ' '}{say(d)}</span>)}</div>}
        {step.state === 'Waiting' && step.words && <Words model={model} step={step} />}
        {step.state === 'Waiting' && step.phrases && <Phrases model={model} card={card} step={step} phrases={step.phrases} />}
        {step.state === 'Waiting' && step.clips && <Clips model={model} card={card} step={step.id} clips={step.clips} />}
        {step.state === 'Waiting' && step.files && <Files model={model} card={card} step={step.id} files={step.files} />}
        <Outcome step={step} />
      </div>
      <StepButtons model={model} step={step} />
      {step.state === 'Running' && step.percent !== null && <div className="step-bar"><Bar value={step.percent} /></div>}
    </div>
  );
});

function StepMark({ step }: { step: AssistantStepDto }) {
  if (step.state === 'Running') return <span className="spinner" />;
  if (step.state === 'Done') return <Icon name="check" size={17} color="var(--active)" />;
  if (step.state === 'Failed') return <Icon name="alert" size={16} color="var(--error)" />;
  if (step.state === 'Changed') return <Icon name="alert" size={16} color="var(--warning)" />;
  return <Icon name={step.state === 'Undone' ? 'undo' : 'close'} size={15} color="var(--muted)" />;
}

/** What became of a step that is not simply done. */
const Outcome = spoken(({ step }: { step: AssistantStepDto }): ReactNode => {
  const args = step.errorArgs ?? undefined;
  return (
    <>
      {step.state === 'Running' && step.progress && <div className="cs" data-testid="AssistantProgress">{say(step.progress)}</div>}
      {step.state === 'Undone' && <div className="cs">{t('Assistant.Card.Undone')}</div>}
      {step.state === 'Skipped' && <div className="cs">{t('Assistant.Card.Skipped')}</div>}
      {step.state === 'Changed' && <div className="cs warn-text">{t('Assistant.Card.Changed.Text')}</div>}
      {step.state === 'Failed' && <div className="cs error-text" role="alert">{errorTitle(step.error ?? '', args)} {errorHelp(step.error ?? '', args)}</div>}
      {step.note && <div className="cs warn-text" data-testid="AssistantStepNote">{say(step.note)}</div>}
    </>
  );
});

const StepButtons = spoken(({ model, step }: { model: AssistantModel; step: AssistantStepDto }): ReactNode => {
  if (step.canUndo) return <button type="button" className="link-button" onClick={() => void model.undo(step.id)} data-testid="AssistantUndo"><Icon name="undo" size={13} />{t('Assistant.Card.Undo')}</button>;
  if (step.canStop) return <button type="button" className="link-button" onClick={() => void model.stop(step.id)} data-testid="AssistantStop">{t('Assistant.Card.Stop')}</button>;
  if (step.state === 'Done' && step.link) return <PlaceLink model={model} link={step.link} icon={false} />;
  return null;
});

/** The work goes on without the panel, in its own banner. */
const GoesOn = spoken(({ steps }: { steps: readonly AssistantStepDto[] }): ReactNode => {
  return steps.some(s => s.state === 'Running' && s.canStop) ? <div className="small secondary" data-testid="AssistantBanner">{t('Assistant.Card.Banner')}</div> : null;
});

/** 204: what a single action leaves in its card's place. */
const DoneStep = spoken(({ model, step }: { model: AssistantModel; step: AssistantStepDto }): ReactNode => {
  if (step.state === 'Changed') return (
    <div className="assistant-card changed" data-testid="AssistantResult" data-state={step.state}>
      <div className="ct"><Icon name="alert" size={17} color="var(--warning)" /><b>{t('Assistant.Card.Changed.Title')}</b></div>
      <div className="cs">{say(step.title)}. {t('Assistant.Card.Changed.Text')}</div>
    </div>
  );
  if (step.state === 'Skipped') return <div className="muted small" data-testid="AssistantResult" data-state={step.state}>{say(step.title)}. {t('Assistant.Card.Dismissed')}</div>;
  return (
    <>
      <div className={'assistant-done ' + step.state.toLowerCase()} data-testid="AssistantResult" data-state={step.state} data-action={step.action}>
        <StepMark step={step} />
        <div className="grow"><span data-testid="AssistantStepTitle">{say(step.title)}</span><Outcome step={step} /></div>
        <StepButtons model={model} step={step} />
        {step.state === 'Running' && step.percent !== null && <div className="step-bar"><Bar value={step.percent} /></div>}
      </div>
      <GoesOn steps={[step]} />
    </>
  );
});

// ------------------------------------------------------------------ the files of a card (M7.4, 215 A)

const Files = spoken(({ model, card, step, files }: { model: AssistantModel; card: AssistantCardDto; step: string; files: AssistantFileDto[] }): ReactNode => {
  return (
    <div className="clips files" data-testid="AssistantFiles">
      {files.map(file => (
        <div key={file.id} className="clip" data-testid="AssistantFile">
          {files.length > 1 ? <input type="checkbox" checked={model.isMarked(card, clipMark(step, file.id))} onChange={e => model.mark(card, clipMark(step, file.id), e.currentTarget.checked)}
            aria-label={file.name} data-testid="AssistantFileMark" /> : <span />}
          {/* D298: on a card that deletes, what stays of a file and what is lost is never cut. */}
          <span className="t" title={`${file.name}\n${plainText(file.note)}`}><span className="ellipsis">{file.name}</span><em className={card.deletes ? 'wraps' : 'ellipsis'}>{say(file.note)}</em></span>
          {/* M9.6: how long it is. */}
          <span className="s">{file.durationMs === null ? '' : span(Math.round(file.durationMs / 1000))}</span>
        </div>
      ))}
    </div>
  );
});

// ------------------------------------------------------------------ the clips of a card (203 A)

const Clips = spoken(({ model, card, step, clips }: { model: AssistantModel; card: AssistantCardDto; step: string; clips: AssistantClipDto[] }): ReactNode => {
  const { playing, play } = useListPlayer();
  const project = card.projectId;
  // 258: on a card that deletes them, whose it is, its category and its state.
  const under = (clip: AssistantClipDto) => clip.state !== null ? [clip.voiceName, clip.categoryName, t(`Clips.State.${clip.state}`)].filter(Boolean).join(' · ')
    : clip.translation ?? (clip.voiceName ? [clip.voiceName, clip.categoryName].filter(Boolean).join(' · ') : null);
  return (
    <div className="clips" data-testid="AssistantClips">
      {clips.map(clip => (
        <div key={clip.id} className="clip" data-testid="AssistantClip">
          {clips.length > 1 ? <input type="checkbox" checked={model.isMarked(card, clipMark(step, clip.id))} onChange={e => model.mark(card, clipMark(step, clip.id), e.currentTarget.checked)} aria-label={clip.text} data-testid="AssistantClipMark" />
            : <span />}
          <PlayMark playing={playing === clip.id} testId="AssistantClipPlay"
            onClick={() => { if (project) play(clip.id, (start, length, signal) => api.clipAudio(project, clip.id, start, length, signal), clip.durationMs); }} />
          <span className="t">
            <span className="ellipsis">{clip.text.length > 0 ? tf('Voices.Quote', { text: clip.text }) : clip.categoryName ?? ''}</span>
            {under(clip) && <em className="ellipsis">{under(clip)}</em>}
          </span>
          <span className="s">{number(clip.durationMs / 1000, 1)} s</span>
        </div>
      ))}
    </div>
  );
});

// ------------------------------------------------------------------ the box where I write

function Composer({ model }: { model: AssistantModel }) {
  const area = useRef<HTMLTextAreaElement>(null);
  const [menu, setMenu] = useState(false);
  const mode = model.info?.mode ?? AssistantModes.Ask;
  const internet = model.info?.internet ?? AssistantModes.Off;
  useEffect(() => { area.current?.focus(); }, [model.focusRequests]);
  useLayoutEffect(() => {
    const el = area.current;
    if (!el) return;
    el.style.height = 'auto';
    el.style.height = `${Math.min(160, Math.max(38, el.scrollHeight))}px`;
  }, [model.text]);
  const key = (e: ReactKeyboardEvent) => {
    if (e.key !== 'Enter' || e.shiftKey || e.nativeEvent.isComposing) return;
    e.preventDefault();
    if (model.canSend) void model.send();
  };
  const info = model.info;
  return (
    <div className="assistant-composer">
      {menu && info && <ModeMenu model={model} onClose={() => setMenu(false)} />}
      {model.error && <div className="error-text" role="alert" data-testid="AssistantError">{errorTitle(model.error.code, model.error.args)}. {errorHelp(model.error.code, model.error.args)}</div>}
      {model.pasted !== null && (
        <>
          <Pasted lines={linesOf(model.pasted)} read={() => model.pasted ?? ''} onRemove={() => model.setPasted(null)} />
          <div className="cn" data-testid="AssistantPastedHint">{model.overPasted > 0 ? <span className="warn-text">{tf('Assistant.Pasted.TooLong', { count: number(model.overPasted) })}</span> : t('Assistant.Pasted.Hint')}</div>
        </>
      )}
      <ReplacedImages model={model} />
      {model.pasteHint && model.pasted === null && <div className="cn" data-testid="AssistantPasteHint">{t('Assistant.Web.Paste.Hint')}</div>}
      <ImageProblem model={model} />
      <div className="box" onClick={e => { if (e.target === e.currentTarget) area.current?.focus(); }}>
        <BoxImages model={model} />
        <textarea ref={area} rows={1} value={model.text} placeholder={t('Assistant.Placeholder')} aria-label={t('Assistant.Placeholder')} onChange={e => model.setText(e.currentTarget.value)} onKeyDown={key}
          onPaste={e => { if (!pasteImages(e, model) && model.paste(e.clipboardData.getData('text/plain'))) e.preventDefault(); }} data-testid="AssistantInput" />
        <div className="row" style={{ gap: 8 }}>
          <button type="button" className="mode kind" onClick={() => setMenu(!menu)} title={t('Assistant.Mode.Tooltip')} aria-haspopup="menu" aria-expanded={menu} data-testid="AssistantMode" data-mode={mode}>
            <Icon name={ModeIcons[mode] ?? 'hand'} size={14} color="var(--accent)" /><span>{t(`Assistant.Mode.${mode}`)}</span><Icon name="chevronDown" size={12} />
          </button>
          <ImageButton model={model} />
          {internet === AssistantModes.Auto && (
            <button type="button" className={'mode web' + (model.over > 0 ? ' alone' : '')} onClick={() => setMenu(!menu)} title={t('Assistant.Internet.Chip.Tooltip')} aria-haspopup="menu" aria-expanded={menu} data-testid="AssistantInternetChip">
              <Icon name="globe" size={13} color="var(--accent)" /><span>{t('Assistant.Internet.Chip')}</span>
            </button>
          )}
          <span className="grow small warn-text" data-testid="AssistantOver">{model.over > 0 ? tf('Assistant.TooLong', { count: number(model.over) }) : ''}</span>
          {model.busy
            ? <button type="button" className="send stop" onClick={() => void model.cancel()} title={t('Assistant.Cancel')} aria-label={t('Assistant.Cancel')} data-testid="AssistantStopAsking"><Icon name="close" size={14} /></button>
            : <button type="button" className="send" disabled={!model.canSend} onClick={() => void model.send()} title={t('Assistant.Send')} aria-label={t('Assistant.Send')} data-testid="AssistantSend"><Icon name="up" size={16} /></button>}
        </div>
      </div>
      <div className="foot" data-testid="AssistantFoot"><Icon name="chip" size={12} />
        {!info ? '' : info.blocked === 'noModels' || info.model === null ? t('Assistant.Model.None') : tf(info.modes.includes(AssistantModes.Ask) ? 'Assistant.Model' : 'Assistant.Model.OnlyAnswers', { model: info.model })}
      </div>
    </div>
  );
}

/** 198: what the assistant may do; a mode the model in use was not measured for says so. Below, the internet's own (M6.2, D272). */
function ModeMenu({ model, onClose }: { model: AssistantModel; onClose: () => void }) {
  const box = useRef<HTMLDivElement>(null);
  const info = model.info!;
  useEffect(() => {
    box.current?.querySelector<HTMLElement>('[aria-checked=true]')?.focus();
    const out = (e: MouseEvent) => { if (!box.current?.contains(e.target as Node) && !(e.target as HTMLElement).closest('[data-testid=AssistantMode],[data-testid=AssistantInternetChip]')) onClose(); };
    const key = (e: KeyboardEvent) => {
      if (e.key === 'Escape') { e.preventDefault(); onClose(); return; }
      if (e.key !== 'ArrowDown' && e.key !== 'ArrowUp') return;
      e.preventDefault();
      const items = [...(box.current?.querySelectorAll<HTMLElement>('[role=menuitemradio]:not(:disabled)') ?? [])];
      const at = items.indexOf(document.activeElement as HTMLElement);
      items[(at + (e.key === 'ArrowDown' ? 1 : items.length - 1)) % items.length]?.focus();
    };
    document.addEventListener('mousedown', out);
    window.addEventListener('keydown', key);
    return () => { document.removeEventListener('mousedown', out); window.removeEventListener('keydown', key); };
  }, [onClose]);
  return (
    <div className="assistant-menu" role="menu" aria-label={t('Assistant.Mode.Title')} ref={box} data-testid="AssistantModeMenu">
      <div className="cap">{t('Assistant.Mode.Title')}</div>
      {[AssistantModes.Off, AssistantModes.Ask, AssistantModes.Auto].map(mode => {
        const can = info.modes.includes(mode);
        return (
          <button key={mode} type="button" role="menuitemradio" aria-checked={info.mode === mode} disabled={!can} className={info.mode === mode ? 'on' : ''}
            onClick={() => { void model.setMode(mode); onClose(); }} data-testid={`AssistantMode-${mode}`}>
            <Icon name={ModeIcons[mode]!} size={17} color={info.mode === mode ? 'var(--accent)' : undefined} />
            <span><b>{t(`Assistant.Mode.${mode}`)}</b>
              <span className="cs">{can ? t(`Assistant.Mode.${mode}.Text`) : tf(info.modes.includes(AssistantModes.Ask) ? 'Assistant.Mode.NotAuto' : 'Assistant.Mode.NotAsk', { model: info.model ?? '' })}</span></span>
            {info.mode === mode ? <Icon name="check" size={15} color="var(--accent)" /> : <span />}
          </button>
        );
      })}
      <div className="sep" />
      <div className="cap">{t('Assistant.Internet.Title')}</div>
      {[AssistantModes.Off, AssistantModes.Ask, AssistantModes.Auto].map(mode => {
        const modes = info.internetModes ?? [];
        const can = modes.includes(mode);
        const on = info.internet === mode;
        return (
          <button key={mode} type="button" role="menuitemradio" aria-checked={on} disabled={!can} className={on ? 'on' : ''}
            onClick={() => { void model.setInternet(mode); onClose(); }} data-testid={`AssistantInternet-${mode}`}>
            <Icon name={ModeIcons[mode]!} size={17} color={on ? 'var(--accent)' : undefined} />
            <span><b>{t(`Assistant.Internet.${mode}`)}</b>
              <span className="cs">{can ? t(`Assistant.Internet.${mode}.Text`) : tf('Assistant.Mode.NotAuto', { model: info.model ?? '' })}</span></span>
            {on ? <Icon name="check" size={15} color="var(--accent)" /> : <span />}
          </button>
        );
      })}
    </div>
  );
}

export { span };
