// The vertical window's «Colocación» button and menu (D285, 244 B), at the end of the project's tabs and on a global page
// with two panels.
import { useRef, useState } from 'react';
import { OrderKeys, setArrangement, useArrangement, type ArrangedPage, type PanelPlace } from './arrange';
import { t } from './i18n';
import { Icon } from './icons';
import { useDismiss } from './menu';

/** 244 B: «Colocación» of the page shown: by the window, side by side or one above the other, and which goes first, kept in this browser. */
export function ArrangeMenu({ page }: { page: ArrangedPage }) {
  const value = useArrangement(page);
  const [open, setOpen] = useState(false);
  const box = useRef<HTMLDivElement>(null);
  useDismiss(open, node => box.current?.contains(node) === true, () => setOpen(false));
  const places: [PanelPlace, string][] = [['window', 'Arrange.Window'], ['beside', 'Arrange.Beside'], ['stacked', 'Arrange.Stacked']];
  const item = (on: boolean, label: string, testId: string, onClick: () => void) => (
    <button key={testId} type="button" role="menuitemradio" aria-checked={on} className="menu-item" onClick={() => { setOpen(false); onClick(); }} data-testid={testId}>
      <span className="menu-check">{on && <Icon name="check" size={14} color="var(--accent)" />}</span><span className="grow">{label}</span>
    </button>
  );
  return (
    <div className="tab-arrange menu-anchor" ref={box}>
      <button type="button" className="btn compact" title={t('Arrange.Title')} aria-label={t('Arrange.Title')} aria-haspopup="menu" aria-expanded={open}
        onClick={() => setOpen(o => !o)} data-testid="ProjectArrange">
        <Icon name="panels" size={15} /><span className="tab-arrange-text">{t('Arrange.Button')}</span>
      </button>
      {open && (
        <div className="menu" role="menu">
          <div className="menu-caption">{t('Arrange.Title')}</div>
          {places.map(([place, label]) => item(value.place === place, t(label), 'Arrange' + place[0]!.toUpperCase() + place.slice(1), () => setArrangement(page, { place })))}
          <div className="menu-sep" />
          {item(!value.secondFirst, t(OrderKeys[page][0]), 'ArrangeFirstFirst', () => setArrangement(page, { secondFirst: false }))}
          {item(value.secondFirst, t(OrderKeys[page][1]), 'ArrangeSecondFirst', () => setArrangement(page, { secondFirst: true }))}
        </div>
      )}
    </div>
  );
}
