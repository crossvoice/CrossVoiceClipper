// L3.1: how categories read in the interface, as the Desktop's CategoryDisplay: the text in the interface language (or the
// user's own), the kind suffix of the chips and the names of the special sounds.
import { CategoryKinds, CategoryTexts, SoundGroups, type CategoryDto, type CategoryTextDto } from '../generated/contracts';
import { language, t } from '../i18n';

/** Lower case without accents, for searching names and labels. */
export function fold(text: string): string {
  return text.normalize('NFD').replace(/\p{Mn}/gu, '').toLowerCase();
}

export function categoryText(category: { texts: Record<string, CategoryTextDto> }): CategoryTextDto {
  return category.texts[language()] ?? category.texts[CategoryTexts.Own] ?? Object.values(category.texts)[0] ?? { definition: '', examples: [], exclude: '' };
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
