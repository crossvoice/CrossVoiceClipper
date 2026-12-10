// Screen 132 B (N1, D208): the first start, step 3 of 3, what to look for, as the Desktop's FirstStartTemplatesView. A project starts
// from a template, so the first start shows the templates as the create dialog's cards (32 B) and «Continuar» opens Categories with the
// chosen one selected; the first project comes after.
import { useEffect, useState } from 'react';
import { api } from '../api';
import { useShell } from '../App';
import { templateCardMeta } from '../categories/display';
import { Button, Pill } from '../components';
import type { TemplateSummaryDto } from '../generated/contracts';
import { t, useLanguage } from '../i18n';
import { Icon } from '../icons';

type Card = { template: TemplateSummaryDto; names: string[] };

export function FirstStartTemplates() {
  useLanguage();
  const shell = useShell();
  const [cards, setCards] = useState<Card[]>([]);
  const [chosen, setChosen] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    (async () => {
      try {
        const [first, templates] = await Promise.all([api.suggestedTemplate(), api.templates()]);
        const loaded: Card[] = [];
        for (const template of templates.filter(x => x.categoryCount > 0)) {
          const detail = await api.template(template.id);
          loaded.push({ template, names: detail.categories.map(c => c.name) });
        }
        if (cancelled) return;
        setCards(loaded);
        setChosen(current => current ?? (loaded.find(c => c.template.id === first) ?? loaded[0])?.template.id ?? null);
      } catch (failure) {
        if (!cancelled) shell.showError(failure);
      }
    })();
    return () => { cancelled = true; };
  }, [shell]);

  const preview = (list: string[]) => list.length <= 8 ? list : [...list.slice(0, 7), '+' + (list.length - 7)];
  const [infoBefore, infoAfter = ''] = t('FirstStart.Templates.Info').split('{categories}');
  return (
    <div className="md-fs-wrap">
      <div className="panel md-fs" data-testid="FirstStartTemplates">
        <div className="spread">
          <div className="eyebrow accent">{t('FirstStart.Templates.Eyebrow')}</div>
          <div className="progress-steps"><i className="on" /><i className="on" /><i className="on" /></div>
        </div>
        <h1 className="welcome-title">{t('FirstStart.Templates.Title')}</h1>
        <p className="subtitle">{t('FirstStart.Templates.Subtitle')}</p>

        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 12, marginTop: 20 }} data-testid="TemplateCards">
          {cards.map(card => (
            <button type="button" key={card.template.id} className={'radio' + (chosen === card.template.id ? ' on' : '')} onClick={() => setChosen(card.template.id)}
              aria-pressed={chosen === card.template.id} data-testid={'TemplateCard_' + card.template.id}>
              <span className="dot" />
              <span className="grow">
                <span className="spread"><span className="strong" style={{ fontSize: 15 }}>{card.template.name}</span>
                  <Pill kind={card.template.builtIn ? '' : 'info'}>{t(card.template.builtIn ? 'Templates.Tag.BuiltIn' : 'Templates.Tag.Mine')}</Pill></span>
                <span className="small secondary" style={{ display: 'block', margin: '2px 0 6px' }}>{templateCardMeta(card.template)}</span>
                <span className="chips">{preview(card.names).map(n => <span key={n} className="mini-chip">{n}</span>)}</span>
              </span>
            </button>
          ))}
        </div>

        <div className="panel raised row md-fs-info">
          <Icon name="info" size={18} color="var(--accent)" />
          <div className="small secondary">{infoBefore}<b>{t('Nav.Categories')}</b>{infoAfter}</div>
        </div>

        <div className="spread" style={{ marginTop: 20 }}>
          <span className="small muted">{t('FirstStart.Templates.NextStep')}</span>
          <div className="row">
            <Button onClick={shell.showFirstStartModels} testId="FirstStartTemplatesBack">{t('FirstStart.Back')}</Button>
            <Button kind="primary" icon="arrow" onClick={() => shell.showCategoriesWith(chosen)} autoFocus testId="FirstStartTemplatesContinue">{t('FirstStart.Continue')}</Button>
          </div>
        </div>
      </div>
    </div>
  );
}
