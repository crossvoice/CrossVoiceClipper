// L3.1: how categories read in the interface, as the Desktop's CategoryDisplay: the text in the interface language (or the
// user's own), the kind suffix of the chips and the names of the special sounds.
import { CategoryKinds, CategoryTexts, SoundGroups, type CategoryDto, type CategoryTextDto, type TemplateSummaryDto } from '../generated/contracts';
import { language, plural, t } from '../i18n';

/** Lower case without accents, for searching names and labels. */
export function fold(text: string): string {
  return text.normalize('NFD').replace(/\p{Mn}/gu, '').toLowerCase();
}

export function categoryText(category: { texts: Record<string, CategoryTextDto> }): CategoryTextDto {
  // I1: a built-in category in a language it has no text in shows its English, as the Engine's TextFor.
  return category.texts[language()] ?? category.texts[CategoryTexts.Own] ?? category.texts['en'] ?? Object.values(category.texts)[0] ?? { definition: '', examples: [], exclude: '' };
}

/** « · sonido» or « · frase o sonido» after a chip's name (31 A, 33 B). */
export function kindSuffix(category: CategoryDto): string {
  return category.kind === CategoryKinds.Sound ? t('Category.Suffix.Sound')
    : category.kind === CategoryKinds.SpeechOrSound ? t('Category.Suffix.SpeechOrSound') : '';
}

export function soundName(group: string): string {
  return group === SoundGroups.Laughter ? t('Category.Sound.Laughter')
    : group === SoundGroups.Screams ? t('Category.Sound.Screams')
    : group === SoundGroups.CryingWhimpering ? t('Category.Sound.Crying')
    : t('Category.Sound.Sighs');
}

export function kindName(kind: string): string {
  return kind === CategoryKinds.Sound ? t('Category.Kind.Sound') : kind === CategoryKinds.SpeechOrSound ? t('Category.Kind.SpeechOrSound') : t('Category.Kind.Speech');
}

/** The tooltip of a category: its kind, then what it looks for. */
export function categoryTooltip(category: CategoryDto): string {
  return kindName(category.kind) + '\n' + categoryText(category).definition;
}

export const AllSoundGroups = [SoundGroups.Laughter, SoundGroups.Screams, SoundGroups.CryingWhimpering, SoundGroups.SighsEffort] as const;

/** A template card's line (32 B, 132 B): «18 categorías», and what a built-in template is for (N1), as the Desktop's TemplateCardItem. */
export function templateCardMeta(template: TemplateSummaryDto): string {
  const count = plural('Templates.CategoryCount', template.categoryCount);
  const about = !template.builtIn ? null
    : template.id === 'game-communication' ? t('Templates.About.GameCommunication')
    : template.id === 'squire-boy' ? t('Templates.About.SquireBoy')
    : null;
  return about === null ? count : count + ' · ' + about;
}
