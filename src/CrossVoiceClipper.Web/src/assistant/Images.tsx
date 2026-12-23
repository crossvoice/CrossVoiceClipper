// D292 (248 A, 249, 251 A): images with a question. In the box, a numbered thumbnail for each, with its «×», how many against what a question takes, and
// why one is not there; in my question the same thumbnails in a row above the words, and a click opens the one clicked over the conversation, with «‹ ›».
import { useEffect, useRef, type ReactNode } from 'react';
import { AssistantImageStates, type AssistantTurnDto } from '../generated/contracts';
import { number, plural, t, tf } from '../i18n';
import { Icon } from '../icons';
import { MostImages, type AssistantModel } from './model';
import { spoken } from './spoken';

/** 251 A: the thumbnails at the top of the box, what they count, and what keeps them from going. */
export function BoxImages({ model }: { model: AssistantModel }) {
  const count = model.images.length;
  if (count === 0 && model.adding === 0 && model.left === 0 && model.replacedText === null) return null;
  const rules = model.info?.images;
  const most = model.mostImages;
  const state = rules?.state ?? AssistantImageStates.Ready;
  const dim = count > 0 && state !== AssistantImageStates.Ready;
  const note = dim ? tf(state === AssistantImageStates.Missing ? 'Assistant.Image.Missing' : 'Assistant.Image.Model', { model: model.info?.model ?? '' })
    : model.left > 0 ? plural('Assistant.Image.Left', model.left, { most: number(most) })
    : count > 0 && count >= most ? tf('Assistant.Image.Full', { most: number(most) }) : null;
  return (
    <div className="assistant-images" data-testid="AssistantImagesBox">
      {(count > 0 || model.adding > 0) && (
        <div className={'tiles' + (dim ? ' dim' : '')} data-testid="AssistantImages" data-dim={dim}>
          {model.images.map((image, i) => (
            <div key={image.id} className="img-tile" role="group" aria-label={tf('Assistant.Image.Number', { number: number(i + 1) })} data-testid="AssistantImageTile" data-number={i + 1}
              data-size={`${image.width}x${image.height}`}>
              <img src={image.thumbnail} alt="" />
              <span className="n">{number(i + 1)}</span>
              <button type="button" className="x" onClick={() => model.removeImage(image.id)} title={t('Assistant.Image.Remove')} aria-label={t('Assistant.Image.Remove')} data-testid="AssistantImageRemove">
                <Icon name="close" size={11} />
              </button>
            </div>
          ))}
          {model.adding > 0 && <div className="img-tile adding" data-testid="AssistantImageAdding"><span className="spinner small" /></div>}
        </div>
      )}
      {count > 0 && (
        <div className="count" data-testid="AssistantImagesCount">
          <span>{plural('Assistant.Image.Count', count)}</span>
          <span className="secondary">{tf(most < MostImages ? 'Assistant.Image.Most.Here' : 'Assistant.Image.Most', { most: number(most) })}</span>
        </div>
      )}
      {note && <div className={'cn note' + (dim ? ' warn-text' : '')} role={dim ? 'alert' : undefined} data-testid="AssistantImagesNote"><Icon name={dim ? 'alert' : 'info'} size={13} /><span>{note}</span></div>}
      {model.replacedText !== null && (
        <div className="cn note" data-testid="AssistantImagesReplaced"><Icon name="info" size={13} />
          <span>{t('Assistant.Image.Replaced')}{' '}
            <button type="button" className="link-button" onClick={() => model.restoreText()} data-testid="AssistantImagesRestore">{t('Assistant.Image.Replaced.Restore')}</button></span>
        </div>
      )}
    </div>
  );
}

/** 249: what a pasted text did to the images in the box, under it. */
export function ReplacedImages({ model }: { model: AssistantModel }) {
  if (model.replacedImages === null) return null;
  return (
    <div className="cn assistant-replaced" data-testid="AssistantImagesReplaced"><Icon name="info" size={13} />
      <span>{t('Assistant.Image.ReplacedBy')}{' '}
        <button type="button" className="link-button" onClick={() => model.restoreImages()} data-testid="AssistantImagesRestore">{t('Assistant.Image.ReplacedBy.Restore')}</button></span>
    </div>
  );
}

/** 249: an image that cannot be used stays out, with its reason over the box. */
export function ImageProblem({ model }: { model: AssistantModel }) {
  if (model.imageProblem === null) return null;
  return <div className="assistant-replaced warn-text" role="alert" data-testid="AssistantImageProblem"><Icon name="alert" size={13} /><span>{t(model.imageProblem)}</span></div>;
}

/** 248 A: the image button beside the permission's, which opens the PC's own file chooser; with the box full it is dimmed and the box says why. */
export function ImageButton({ model }: { model: AssistantModel }) {
  const input = useRef<HTMLInputElement>(null);
  const full = model.images.length + model.adding >= model.mostImages;
  return (
    <>
      <button type="button" className="mode img" onClick={() => input.current?.click()} disabled={full} title={t('Assistant.Image.Add')} aria-label={t('Assistant.Image.Add')} data-testid="AssistantImageButton">
        <Icon name="image" size={15} />
      </button>
      <input ref={input} type="file" accept="image/png,image/jpeg" multiple hidden tabIndex={-1}
        onChange={e => { const files = [...(e.currentTarget.files ?? [])]; e.currentTarget.value = ''; void model.addImages(files); }} data-testid="AssistantImageFile" />
    </>
  );
}

/** 248 A: only the model on this PC reads them, and they go with the conversation. */
export function PrivateImages({ model }: { model: AssistantModel }) {
  if (model.images.length === 0) return null;
  return <div className="assistant-private" data-testid="AssistantImagesPrivate"><Icon name="shield" size={13} /><span>{t('Assistant.Image.Private')}</span></div>;
}

/** 249, 251: files dragged over the panel: where they go, and the limits. */
export function DropImages({ model }: { model: AssistantModel }) {
  return (
    <div className="assistant-drop" data-testid="AssistantImagesDrop">
      <Icon name="download" size={30} color="var(--accent)" />
      <b>{t('Assistant.Image.Drop')}</b>
      <span className="cs">{tf('Assistant.Image.Drop.Rules', { most: number(model.mostImages || MostImages) })}</span>
    </div>
  );
}

/** 251 A: my question's images, small and numbered in a row above its words; a click opens the one clicked. */
export const QuestionImages = spoken(({ model, turn }: { model: AssistantModel; turn: AssistantTurnDto }): ReactNode => {
  const images = turn.images ?? [];
  if (images.length === 0) return null;
  return (
    <div className="q-images" data-testid="AssistantQuestionImages">
      {images.map((image, i) => (
        <button key={image.id} type="button" className="img-tile" onClick={() => model.view({ turn: turn.id, index: i })} title={tf('Assistant.Image.Number', { number: number(i + 1) })}
          aria-label={tf('Assistant.Image.Number', { number: number(i + 1) })} data-testid="AssistantQuestionImage" data-number={i + 1}>
          <img src={model.imageAddress(image.id)} alt="" />
          <span className="n">{number(i + 1)}</span>
        </button>
      ))}
    </div>
  );
});

/** Keys a field of text or the panel's edge use for themselves. */
const ownKeys = (target: EventTarget | null) => target instanceof HTMLInputElement || target instanceof HTMLTextAreaElement || target instanceof HTMLSelectElement
  || (target instanceof HTMLElement && (target.isContentEditable || target.getAttribute('role') === 'separator'));

/** 251 A: the image clicked, at the panel's width over the conversation, with its number and size, «‹ ›» between the question's images, ← and →, and Escape or «Cerrar». */
export function ImageViewer({ model }: { model: AssistantModel }) {
  const box = useRef<HTMLDivElement>(null);
  const at = model.viewing;
  const turn = at ? model.turns.find(t => t.id === at.turn) : undefined;
  const images = turn?.images ?? [];
  const index = Math.max(0, Math.min(at?.index ?? 0, images.length - 1));
  const go = (to: number) => { if (at && to >= 0 && to < images.length) model.view({ turn: at.turn, index: to }); };
  const latest = useRef(go);
  latest.current = go;
  const open = at !== null && images.length > 0;
  useEffect(() => {
    if (!open) return;
    box.current?.focus();
    const key = (e: KeyboardEvent) => {
      if (e.key === 'Escape') { e.preventDefault(); model.view(null); return; }
      if ((e.key !== 'ArrowLeft' && e.key !== 'ArrowRight') || e.altKey || e.ctrlKey || e.metaKey || ownKeys(e.target)) return;
      e.preventDefault();
      // In Arabic the next one is on the left, as «‹ ›» are drawn.
      const next = document.documentElement.dir === 'rtl' ? 'ArrowLeft' : 'ArrowRight';
      latest.current((model.viewing?.index ?? 0) + (e.key === next ? 1 : -1));
    };
    window.addEventListener('keydown', key);
    return () => window.removeEventListener('keydown', key);
  }, [open, model]);
  if (!open) return null;
  const image = images[index]!;
  const total = images.length;
  const title = tf('Assistant.Image.Viewer', { number: number(index + 1), total: number(total) });
  return (
    <div className="assistant-viewer" role="dialog" aria-label={title} tabIndex={-1} ref={box} data-testid="AssistantImageViewer" data-number={index + 1}>
      <div className="vh">
        <Icon name="image" size={16} color="var(--accent)" />
        <b data-testid="AssistantImageViewerTitle">{title}</b>
        <span className="secondary small" data-testid="AssistantImageViewerSize">{number(image.width)} × {number(image.height)}</span>
        <span className="grow" />
        <button type="button" className="link-button" onClick={() => model.view(null)} data-testid="AssistantImageViewerClose"><Icon name="close" size={13} />{t('Common.Close')}</button>
      </div>
      <img src={model.imageAddress(image.id)} alt={tf('Assistant.Image.Number', { number: number(index + 1) })} data-testid="AssistantImageViewerImage" />
      {total > 1 && (
        <div className="viewer-nav">
          <button type="button" onClick={() => go(index - 1)} disabled={index === 0} title={t('Assistant.Image.Viewer.Previous')} aria-label={t('Assistant.Image.Viewer.Previous')}
            data-testid="AssistantImageViewerPrevious"><Icon name="chevronLeft" size={15} /></button>
          <span data-testid="AssistantImageViewerAt">{tf('Assistant.Figure.Of', { done: number(index + 1), total: number(total) })}</span>
          <button type="button" onClick={() => go(index + 1)} disabled={index === total - 1} title={t('Assistant.Image.Viewer.Next')} aria-label={t('Assistant.Image.Viewer.Next')}
            data-testid="AssistantImageViewerNext"><Icon name="chevronRight" size={15} /></button>
        </div>
      )}
      <div className="cn note"><Icon name="info" size={13} /><span>{t('Assistant.Image.Viewer.Note')}</span></div>
    </div>
  );
}
