// L3.1: the Desktop's «⋯» context menus (a template's rename and delete, an open project's actions): a button that opens a small
// list under it; Escape, a click outside or a choice closes it. M2 (179 A with B): the same list at a point of the window (PointMenu), for a
// row's «⋯» inside a scrolling list and for a right click, kept inside the window.
import { useEffect, useLayoutEffect, useRef, useState } from 'react';
import { Icon, type IconName } from './icons';

export type MenuItem = { label: string; icon: IconName; onClick: () => void; danger?: boolean; hint?: string; testId?: string; disabled?: boolean } | 'separator';

/** Closes a menu on Escape (kept from the browser: Firefox's own Escape could stop the page's live connection, L3.2) and on a press
 * outside it (<inside> says what counts as inside). */
export function useDismiss(open: boolean, inside: (node: Node) => boolean, close: () => void) {
  const latest = useRef({ inside, close });
  latest.current = { inside, close };
  useEffect(() => {
    if (!open) return;
    const down = (e: MouseEvent) => { if (!latest.current.inside(e.target as Node)) latest.current.close(); };
    const key = (e: KeyboardEvent) => { if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); latest.current.close(); } };
    window.addEventListener('mousedown', down);
    window.addEventListener('keydown', key, true);
    return () => { window.removeEventListener('mousedown', down); window.removeEventListener('keydown', key, true); };
  }, [open]);
}

function MenuItems({ items, close }: { items: MenuItem[]; close: () => void }) {
  return (
    <>
      {items.map((item, i) => item === 'separator' ? <div key={i} className="menu-sep" /> : (
        <button key={i} type="button" role="menuitem" className={'menu-item' + (item.danger ? ' danger' : '')} data-testid={item.testId} disabled={item.disabled}
          onClick={() => { close(); item.onClick(); }}>
          <Icon name={item.icon} size={15} color={item.danger ? 'var(--error)' : undefined} /><span className="grow">{item.label}</span>
          {item.hint && <span className={'small menu-hint' + (item.danger ? ' danger' : ' muted')}>{item.hint}</span>}
        </button>
      ))}
    </>
  );
}

export function MoreMenu({ title, items, testId }: { title: string; items: MenuItem[]; testId?: string }) {
  const [open, setOpen] = useState(false);
  const box = useRef<HTMLDivElement>(null);
  useDismiss(open, node => box.current?.contains(node) === true, () => setOpen(false));
  return (
    <div className="menu-anchor" ref={box}>
      <button type="button" className="btn icon" title={title} aria-label={title} aria-haspopup="menu" aria-expanded={open} onClick={() => setOpen(o => !o)} data-testid={testId}>
        <Icon name="dots" />
      </button>
      {open && <div className="menu" role="menu"><MenuItems items={items} close={() => setOpen(false)} /></div>}
    </div>
  );
}

/** Where a PointMenu opens: at a point (a right click), or under an element with their right edges lined up (a «⋯» button). */
export type MenuPlace = { x: number; y: number; align: 'left' | 'right' };

/** M2: a menu at a place in the window, over everything and kept inside it (above its place when there is no room below). <keep> is an
 * element whose presses do not close it (the «⋯» that opened it toggles it instead). */
export function PointMenu({ place, items, onClose, testId, keep }: {
  place: MenuPlace; items: MenuItem[]; onClose: () => void; testId?: string; keep?: HTMLElement | null;
}) {
  const box = useRef<HTMLDivElement>(null);
  const [at, setAt] = useState<{ left: number; top: number } | null>(null);
  useDismiss(true, node => box.current?.contains(node) === true || keep?.contains(node) === true, onClose);
  useLayoutEffect(() => {
    const menu = box.current;
    if (!menu) return;
    const width = menu.offsetWidth;
    const height = menu.offsetHeight;
    let left = place.align === 'right' ? place.x - width : place.x;
    let top = place.y;
    if (top + height > window.innerHeight - 8) top = Math.max(8, place.y - height - (place.align === 'right' ? 40 : 0));
    left = Math.min(Math.max(8, left), window.innerWidth - width - 8);
    setAt({ left, top });
  }, [place]);
  // The page scrolling or the window changing leaves the menu where it no longer belongs: it closes.
  useEffect(() => {
    const scroll = (e: Event) => { if (!box.current?.contains(e.target as Node)) onClose(); };
    window.addEventListener('resize', onClose);
    window.addEventListener('blur', onClose);
    window.addEventListener('scroll', scroll, true);
    return () => { window.removeEventListener('resize', onClose); window.removeEventListener('blur', onClose); window.removeEventListener('scroll', scroll, true); };
  }, [onClose]);
  return (
    <div ref={box} className="menu point-menu" role="menu" data-testid={testId}
      style={{ left: at?.left ?? place.x, top: at?.top ?? place.y, visibility: at ? 'visible' : 'hidden' }}
      onContextMenu={e => e.preventDefault()}>
      <MenuItems items={items} close={onClose} />
    </div>
  );
}
