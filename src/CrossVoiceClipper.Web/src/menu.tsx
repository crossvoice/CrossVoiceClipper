// L3.1: the Desktop's «⋯» context menus (a template's rename and delete, an open project's actions): a button that opens a small
// list under it; Escape, a click outside or a choice closes it.
import { useEffect, useRef, useState } from 'react';
import { Icon, type IconName } from './icons';

export type MenuItem = { label: string; icon: IconName; onClick: () => void; danger?: boolean; hint?: string; testId?: string; disabled?: boolean } | 'separator';

export function MoreMenu({ title, items, testId }: { title: string; items: MenuItem[]; testId?: string }) {
  const [open, setOpen] = useState(false);
  const box = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (!open) return;
    const down = (e: MouseEvent) => { if (!box.current?.contains(e.target as Node)) setOpen(false); };
    // L3.2: Escape is also kept from the browser (Firefox's own Escape could stop the page's live connection).
    const key = (e: KeyboardEvent) => { if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); setOpen(false); } };
    window.addEventListener('mousedown', down);
    window.addEventListener('keydown', key, true);
    return () => { window.removeEventListener('mousedown', down); window.removeEventListener('keydown', key, true); };
  }, [open]);
  return (
    <div className="menu-anchor" ref={box}>
      <button type="button" className="btn icon" title={title} aria-label={title} aria-haspopup="menu" aria-expanded={open} onClick={() => setOpen(o => !o)} data-testid={testId}>
        <Icon name="dots" />
      </button>
      {open && (
        <div className="menu" role="menu">
          {items.map((item, i) => item === 'separator' ? <div key={i} className="menu-sep" /> : (
            <button key={i} type="button" role="menuitem" className={'menu-item' + (item.danger ? ' danger' : '')} data-testid={item.testId} disabled={item.disabled}
              onClick={() => { setOpen(false); item.onClick(); }}>
              <Icon name={item.icon} size={15} color={item.danger ? 'var(--error)' : undefined} /><span className="grow">{item.label}</span>
              {item.hint && <span className="muted small">{item.hint}</span>}
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
