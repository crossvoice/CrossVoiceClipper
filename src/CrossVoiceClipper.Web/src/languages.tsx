// I1 (229 A, 230 A, D2xx-languages-screens): Overlay's list with a search, as the Desktop's LanguagePicker. The field shows the flag and the
// language's own name; it opens the languages Clipper ships in Overlay's order, with a search box that takes the keys at once. Each row has
// its flag, its own name and, in grey, its name in the interface's language; the search finds it by any of those, by its English name or by
// its code, without case or accents. Only a click or Enter chooses: the highlight is the keyboard's cursor.
import { useEffect, useRef, useState, type KeyboardEvent } from 'react';
import { LanguagesRoster } from './generated/contracts';
import { Icon } from './icons';
import { supported, t, tfIn, useLanguage, type Language } from './i18n';

type Definition = (typeof LanguagesRoster)[number];

/** Lower case without accents: «Português» and «portugues» are the same search. */
function fold(text: string): string {
  return text.normalize('NFD').replace(/\p{Mn}/gu, '').toLowerCase().trim();
}

/** A language's name in the interface's language, empty when it reads as its own («Español» in Spanish). */
function here(l: Definition): string {
  const name = t(`Settings.Language.Name.${l.code}`);
  return fold(name) === fold(l.nativeName) ? '' : name;
}

function matches(l: Definition, query: string): boolean {
  const wanted = fold(query);
  return !wanted || [l.nativeName, t(`Settings.Language.Name.${l.code}`), tfIn(`Settings.Language.Name.${l.code}`, 'en'), l.code]
    .some(name => fold(name).includes(wanted));
}

export function LanguagePicker({ value, onChange, testId, width = 400 }: {
  value: Language; onChange: (code: Language) => void; testId: string; width?: number;
}) {
  useLanguage();
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState('');
  const [cursor, setCursor] = useState(-1);
  const box = useRef<HTMLDivElement>(null);
  const field = useRef<HTMLButtonElement>(null);
  const list = useRef<HTMLUListElement>(null);
  const options = LanguagesRoster.filter(l => supported(l.code));
  const shown = options.filter(l => matches(l, query));
  const current = options.find(l => l.code === value) ?? options[0]!;

  // A click outside closes it, and a search is the list's own state, never a choice.
  useEffect(() => {
    if (!open) return;
    const away = (e: MouseEvent) => { if (box.current && !box.current.contains(e.target as Node)) close(false); };
    document.addEventListener('mousedown', away);
    return () => document.removeEventListener('mousedown', away);
  }, [open]);
  useEffect(() => {
    if (open && cursor >= 0) list.current?.children[cursor]?.scrollIntoView({ block: 'nearest' });
  }, [open, cursor]);
  useEffect(() => {
    if (!open) return;
    const at = shown.findIndex(l => l.code === value);
    if (at >= 0) list.current?.children[at]?.scrollIntoView({ block: 'nearest' });
  }, [open]);

  const close = (focus: boolean) => {
    setOpen(false);
    setQuery('');
    setCursor(-1);
    if (focus) field.current?.focus();
  };
  const choose = (code: Language) => {
    close(true);
    if (code !== value) onChange(code);
  };
  const key = (e: KeyboardEvent) => {
    if (e.key === 'Escape') { e.preventDefault(); close(true); }
    else if (e.key === 'Enter') {
      e.preventDefault();
      const chosen = shown[cursor >= 0 ? cursor : 0];
      if (chosen) choose(chosen.code);
    } else if (e.key === 'ArrowDown' && shown.length) { e.preventDefault(); setCursor(c => Math.min(shown.length - 1, c + 1)); }
    else if (e.key === 'ArrowUp' && shown.length) { e.preventDefault(); setCursor(c => Math.max(0, c - 1)); }
  };

  return (
    <div className="langpick" ref={box} style={{ width, maxWidth: '100%' }}>
      <button type="button" ref={field} className="field select langpick-field" aria-haspopup="listbox" aria-expanded={open}
        aria-label={t('Settings.Language.Title')} data-testid={testId} data-value={value} onClick={() => (open ? close(false) : setOpen(true))}>
        <img src={`/flags/${current.flag}.png`} alt="" />
        <span>{current.nativeName}</span>
      </button>
      {open && (
        <div className="langpick-pop" data-testid={testId + 'List'}>
          <label className="langpick-search">
            <Icon name="search" size={14} />
            <input autoFocus value={query} placeholder={t('Settings.Language.Search')} aria-label={t('Settings.Language.Search')}
              onChange={e => { setQuery(e.target.value); setCursor(-1); }} onKeyDown={key} data-testid={testId + 'Search'} />
          </label>
          {shown.length > 0 ? (
            <ul role="listbox" ref={list} aria-label={t('Settings.Language.Title')}>
              {shown.map((l, i) => (
                <li key={l.code} role="option" aria-selected={l.code === value} lang={l.code}
                  className={(l.code === value ? 'current ' : '') + (i === cursor ? 'cursor' : '')}
                  onMouseDown={e => e.preventDefault()} onClick={() => choose(l.code)} data-testid={`${testId}-${l.code}`}>
                  <img src={`/flags/${l.flag}.png`} alt="" />
                  <span className="name">{l.nativeName}<span className="here">{here(l)}</span></span>
                  {l.code === value && <Icon name="check" size={14} />}
                </li>
              ))}
            </ul>
          ) : <div className="langpick-none small muted">{t('Settings.Language.NoResults')}</div>}
        </div>
      )}
    </div>
  );
}

/** The line under the selector of a language a model translated (D2xx-translations), in that language. */
export function TranslatedLine({ value }: { value: Language }) {
  useLanguage();
  const translated = LanguagesRoster.find(l => l.code === value)?.translated ?? false;
  if (!translated) return null;
  return (
    <div className="langpick-translated small secondary" data-testid="LanguageTranslated">
      <Icon name="spark" size={14} />
      <span>{t('Settings.Language.Translated')}</span>
    </div>
  );
}
