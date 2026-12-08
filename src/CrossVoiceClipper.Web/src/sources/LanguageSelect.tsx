// L3.2: a source's or file's language list (D18, D80 point 5), the languages sorted by their name in the interface language. A file
// with no language yet shows «—» until one is chosen; a choice is sent at once, as the Desktop's list commits when it closes.
import { useMemo } from 'react';
import { t, useLanguage } from '../i18n';
import { languageChoices } from './text';

export function LanguageSelect({ value, onChange, compact = false, testId }: {
  value: string | null; onChange: (code: string) => void; compact?: boolean; testId?: string;
}) {
  const lang = useLanguage();
  const choices = useMemo(() => languageChoices(), [lang]);
  return (
    <select className={'field select' + (compact ? ' cell-select' : '')} value={value ?? ''} aria-label={t('Sources.Column.Language')}
      onChange={e => { if (e.target.value) onChange(e.target.value); }} onClick={e => e.stopPropagation()} data-testid={testId}>
      {value === null && <option value="">{t('Sources.Unknown')}</option>}
      {choices.map(choice => <option key={choice.code} value={choice.code}>{choice.name}</option>)}
    </select>
  );
}
