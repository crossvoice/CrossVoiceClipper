// «Editar portada» (183 A2, D254), the Desktop's ProjectCoverDialog: the square on the left takes a PNG or JPEG image chosen, dropped or
// pasted and frames it (drag, wheel, slider, arrows and + −); the right side shows how it will look, where it comes from and what went
// wrong. «Guardar portada» keeps what is inside the square; «Quitar portada» goes back to the initials. The image itself is only read.
import { useCallback, useEffect, useLayoutEffect, useRef, useState, type KeyboardEvent, type PointerEvent } from 'react';
import { api, ApiError } from '../api';
import { Button, Cover, Dialog, DialogHead, ErrorText } from '../components';
import type { ProjectDto } from '../generated/contracts';
import { errorHelp, errorTitle, plural, t, tf } from '../i18n';
import { Icon } from '../icons';
import { CoverError, draw, encode, Framing, readImage, type CoverProblem } from './image';

/** The frame's side inside the stage's border, and the preview's. */
const Frame = 248;
const Look = 96;

type Chosen = { image: ImageBitmap; framing: Framing; name: string };

export function ProjectCoverDialog({ project, onDone, onClose }: { project: ProjectDto; onDone: (project: ProjectDto) => void; onClose: () => void }) {
  const [chosen, setChosen] = useState<Chosen | null>(null);
  const [current, setCurrent] = useState<ImageBitmap | null>(null);
  const [problem, setProblem] = useState<CoverProblem | null>(null);
  const [failure, setFailure] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [dropping, setDropping] = useState(false);
  const file = useRef<HTMLInputElement>(null);
  const stage = useRef<HTMLDivElement>(null);
  const canvas = useRef<HTMLCanvasElement>(null);
  const look = useRef<HTMLCanvasElement>(null);
  const reading = useRef(0);
  const pan = useRef<{ x: number; y: number; framing: Framing } | null>(null);
  const latest = useRef({ chosen, busy });
  latest.current = { chosen, busy };
  const alive = useRef(true);
  useEffect(() => { alive.current = true; return () => { alive.current = false; }; }, []);

  // The current cover; if it cannot be shown it can still be removed or replaced.
  useEffect(() => {
    if (project.cover === null) return;
    let gone = false;
    api.projectCover(project.id).then(bytes => readImage(new Blob([bytes]))).then(image => { if (!gone) setCurrent(image); }, () => {});
    return () => { gone = true; };
  }, [project.id, project.cover]);

  // What went wrong last is what shows.
  const refuse = useCallback((what: CoverProblem) => {
    setFailure(null);
    setProblem(what);
  }, []);

  const take = useCallback(async (blob: Blob, name: string) => {
    // A newer choice wins.
    const turn = ++reading.current;
    try {
      const image = await readImage(blob);
      if (turn !== reading.current || !alive.current || latest.current.busy) return;
      setChosen({ image, framing: Framing.filled(image.width, image.height), name });
      setProblem(null);
      setFailure(null);
      stage.current?.focus();
    } catch (error) {
      if (turn === reading.current && alive.current) refuse(error instanceof CoverError ? error.problem : 'Unreadable');
    }
  }, [refuse]);

  // Dropped or pasted anywhere on the page while the dialog is open; the page behind does not get it.
  useEffect(() => {
    const over = (e: DragEvent) => {
      e.preventDefault();
      e.stopPropagation();
      const takes = !latest.current.busy && (e.dataTransfer?.types.includes('Files') ?? false);
      if (e.dataTransfer) e.dataTransfer.dropEffect = takes ? 'copy' : 'none';
      setDropping(takes);
    };
    const leave = (e: DragEvent) => { e.stopPropagation(); if (e.relatedTarget === null) setDropping(false); };
    const drop = (e: DragEvent) => {
      e.preventDefault();
      e.stopPropagation();
      setDropping(false);
      if (latest.current.busy) return;
      const files = [...(e.dataTransfer?.files ?? [])];
      if (files.length > 1) refuse('DropOne');
      else if (files.length === 0) refuse('NotImage');
      else void take(files[0]!, files[0]!.name);
    };
    const paste = (e: ClipboardEvent) => {
      e.preventDefault();
      e.stopPropagation();
      if (latest.current.busy) return;
      const files = [...(e.clipboardData?.files ?? [])];
      const image = files.find(f => f.type.startsWith('image/')) ?? files[0];
      if (image) void take(image, t('Cover.Pasted'));
      else refuse('ClipboardEmpty');
    };
    window.addEventListener('dragenter', over, true);
    window.addEventListener('dragover', over, true);
    window.addEventListener('dragleave', leave, true);
    window.addEventListener('drop', drop, true);
    window.addEventListener('paste', paste, true);
    return () => {
      window.removeEventListener('dragenter', over, true);
      window.removeEventListener('dragover', over, true);
      window.removeEventListener('dragleave', leave, true);
      window.removeEventListener('drop', drop, true);
      window.removeEventListener('paste', paste, true);
    };
  }, [take, refuse]);

  const shown = chosen?.image ?? current;
  // The current cover shows whole in the frame, as Proyectos draws it.
  const framing = chosen?.framing ?? (current ? Framing.whole(current.width, current.height) : null);
  useLayoutEffect(() => {
    if (!shown || !framing) return;
    if (canvas.current) draw(canvas.current, shown, framing, Frame);
    if (look.current) draw(look.current, shown, framing, Look);
  });

  const frame = useCallback((change: (framing: Framing) => Framing) => {
    setChosen(now => (now && !latest.current.busy ? { ...now, framing: change(now.framing) } : now));
  }, []);

  const inFrame = (e: { clientX: number; clientY: number }) => {
    const box = canvas.current!.getBoundingClientRect();
    return { x: e.clientX - box.left, y: e.clientY - box.top };
  };

  // The wheel zooms around the pointer; React's own wheel listeners cannot keep the page from scrolling.
  useEffect(() => {
    const element = stage.current;
    if (!element) return;
    const wheel = (e: WheelEvent) => {
      if (!latest.current.chosen) return;
      e.preventDefault();
      const at = inFrame(e);
      // A mouse's notch is 100 pixels or 3 lines; a touchpad sends many smaller moves, each for its part.
      const notches = Math.max(-1, Math.min(1, e.deltaY / (e.deltaMode === WheelEvent.DOM_DELTA_PIXEL ? 100 : 3)));
      if (notches !== 0) frame(f => f.zoomedTo(f.zoom * 1.15 ** -notches, f.pointAt(at.x, at.y, Frame)));
    };
    element.addEventListener('wheel', wheel, { passive: false });
    return () => element.removeEventListener('wheel', wheel);
  }, [frame]);

  const choose = () => { if (!busy) file.current?.click(); };
  const down = (e: PointerEvent<HTMLDivElement>) => {
    if (e.button !== 0 || busy) return;
    if (!chosen) return;
    e.preventDefault();
    stage.current?.focus();
    e.currentTarget.setPointerCapture(e.pointerId);
    pan.current = { x: e.clientX, y: e.clientY, framing: chosen.framing };
  };
  const move = (e: PointerEvent<HTMLDivElement>) => {
    const from = pan.current;
    if (!from) return;
    const pixels = from.framing.side / Frame;
    frame(f => f.movedTo(from.framing.centerX - (e.clientX - from.x) * pixels, from.framing.centerY - (e.clientY - from.y) * pixels));
  };
  const up = () => { pan.current = null; };
  const key = (e: KeyboardEvent<HTMLDivElement>) => {
    if (!chosen) {
      if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); choose(); }
      return;
    }
    const step = (e.shiftKey ? 48 : 12) * chosen.framing.side / Frame;
    const moves: Record<string, [number, number]> = { ArrowLeft: [-step, 0], ArrowRight: [step, 0], ArrowUp: [0, -step], ArrowDown: [0, step] };
    const by = moves[e.key];
    if (by) frame(f => f.movedTo(f.centerX + by[0], f.centerY + by[1]));
    else if (e.key === '+') frame(f => f.zoomedTo(f.zoom * 1.15));
    else if (e.key === '-') frame(f => f.zoomedTo(f.zoom / 1.15));
    else return;
    e.preventDefault();
  };

  const run = async (work: () => Promise<ProjectDto>) => {
    if (busy) return;
    setBusy(true);
    setFailure(null);
    try { onDone(await work()); } catch (error) {
      if (error instanceof ApiError) setFailure(errorTitle(error.code, error.args) + '. ' + errorHelp(error.code, error.args));
      else setProblem(error instanceof CoverError ? error.problem : 'Damaged');
      setBusy(false);
    }
  };
  const save = () => { if (chosen) void run(async () => api.setProjectCover(project.id, await encode(chosen.image, chosen.framing.region))); };
  const region = chosen?.framing.region;
  // Each step of the slider multiplies the zoom by the same, from «whole» to the closest one.
  const closest = chosen ? Math.log(chosen.framing.maxZoom) : 0;
  return (
    <Dialog onClose={onClose} busy={busy} width={780} label={t('Project.Cover.Edit')} testId="ProjectCoverDialog">
      <DialogHead title={t('Project.Cover.Edit')} onClose={onClose} busy={busy} />
      <div className="secondary ellipsis">{project.name}</div>
      <div className="panel cover-edit">
        <div>
          <div ref={stage} className={'cover-stage' + (chosen ? ' framing' : '')} tabIndex={0} role={chosen ? 'img' : 'button'} aria-label={t(chosen ? 'Cover.Frame' : 'Cover.Drop')}
            onPointerDown={down} onPointerMove={move} onPointerUp={up} onPointerCancel={up} onClick={() => { if (!chosen) choose(); }} onKeyDown={key} data-testid="CoverStage"
            data-region={region ? [region.x, region.y, region.width, region.height].join(',') : undefined}>
            {shown ? <canvas ref={canvas} /> : (
              <div className="cover-drop">
                <Icon name="image" size={38} color="var(--accent)" />
                <div className="strong">{t('Cover.Drop')}</div>
                <div className="small secondary">{t('Cover.Formats')}</div>
              </div>
            )}
            {dropping && <div className="cover-dropping" />}
          </div>
          {chosen && (
            <div style={{ marginTop: 10 }}>
              <label className="row" style={{ gap: 12 }}>
                <span className="small secondary">{t('Cover.Zoom')}</span>
                <input type="range" className="grow" min={0} max={1} step={0.005} value={closest > 0 ? Math.log(chosen.framing.zoom) / closest : 0} disabled={closest === 0 || busy}
                  onChange={e => { const to = Number(e.target.value); frame(f => f.zoomedTo(Math.exp(to * closest))); }} data-testid="CoverZoom" />
              </label>
              <div style={{ marginTop: 8 }}>
                <Button kind="compact" onClick={() => frame(f => Framing.whole(f.width, f.height))} disabled={chosen.framing.zoom <= 1 || busy} testId="CoverWhole">{t('Cover.Whole')}</Button>
              </div>
            </div>
          )}
        </div>
        <div style={{ minWidth: 0 }}>
          <div className="small secondary strong" style={{ marginBottom: 8 }}>{t('Cover.LooksLike')}</div>
          <div className="cover-look" data-testid="CoverPreview">
            {shown ? <div className="cover lg pictured"><canvas ref={look} /></div> : <Cover name={project.name} size="lg" />}
            <div style={{ minWidth: 0 }}>
              <div className="cover-look-name">{project.name}</div>
              <div className="small secondary" style={{ marginTop: 3 }}>{project.sourceCount > 0 ? plural('Project.Sources.Count', project.sourceCount) : t('Projects.EmptyProject')}</div>
            </div>
          </div>
          {chosen && <div className="secondary ellipsis" style={{ marginTop: 12 }} data-testid="CoverSource">{tf('Cover.Source', { name: chosen.name, width: chosen.image.width, height: chosen.image.height })}</div>}
          <div className="small secondary" style={{ marginTop: chosen ? 4 : 12 }} data-testid="CoverState">{t(chosen ? 'Cover.Hint' : project.cover !== null ? 'Cover.Current' : 'Cover.None')}</div>
          <div style={{ marginTop: problem || failure ? 8 : 0 }}><ErrorText message={failure ?? (problem ? t(`Cover.Problem.${problem}`) : null)} testId="CoverError" /></div>
          <div className="small muted" style={{ marginTop: 10 }}>{t('Cover.Help')}</div>
          <div style={{ marginTop: 14 }}><Button kind="compact" icon="image" onClick={choose} disabled={busy} testId="CoverChoose">{t(shown ? 'Cover.ChooseOther' : 'Cover.Choose')}</Button></div>
        </div>
      </div>
      <div className="spread" style={{ marginTop: 18 }}>
        <span>{project.cover !== null && <Button kind="danger" icon="close" onClick={() => void run(() => api.removeProjectCover(project.id))} disabled={busy} testId="CoverRemove">{t('Cover.Remove')}</Button>}</span>
        <div className="row">
          <Button onClick={onClose} disabled={busy}>{t('Common.Cancel')}</Button>
          <Button kind="primary" icon="check" onClick={save} disabled={busy || !chosen} testId="CoverSave">{t('Cover.Save')}</Button>
        </div>
      </div>
      <input ref={file} type="file" accept="image/png,image/jpeg" hidden data-testid="CoverFile"
        onChange={e => { const picked = e.target.files?.[0]; e.target.value = ''; if (picked) void take(picked, picked.name); }} />
    </Dialog>
  );
}
