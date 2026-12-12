// L3.5: the Desktop's ClipText and DecisionLine (S5's Library, 62 A; S7's editor, 71 A) for the web client: a clip's title, translation,
// character, category, where it comes from, its state with the first reason, the plain text the search looks in, and «Cómo se decidió»
// built from its reasons and data (D24, D102, D112 point 9).
import { ClipReasons, SoundGroups, type ClipDto } from '../generated/contracts';
import { number, t, tf } from '../i18n';
import { clock } from '../sources/text';

/** A special sound's group, as a title: «Risa», «Grito», «Llanto o quejido», «Suspiro o esfuerzo». */
export function soundName(group: string | null): string {
  switch (group) {
    case SoundGroups.Laughter: return t('Clips.Sound.Laughter');
    case SoundGroups.Screams: return t('Clips.Sound.Screams');
    case SoundGroups.CryingWhimpering: return t('Clips.Sound.Crying');
    case SoundGroups.SighsEffort: return t('Clips.Sound.Sighs');
    default: return t('Clips.Sound.Unknown');
  }
}

/** The words in quotes, or a sound's group when it has none. */
export function title(clip: ClipDto): string {
  const text = clip.text.trim();
  return text.length > 0 ? tf('Voices.Quote', { text }) : soundName(clip.soundGroup);
}

/** A sound without words: «Sin palabras» is muted under its title. */
export const underMuted = (clip: ClipDto) => clip.kind === 'Sound' && clip.text.trim().length === 0;

/** Under the title: the translation, or «Sin palabras» for a sound without words. */
export function under(clip: ClipDto): string {
  return underMuted(clip) ? t('Clips.NoWords') : clip.translation?.trim() ?? '';
}

/** Its category was removed from the project's template: it has an id and no name (the Desktop's review 2). */
export const retired = (clip: ClipDto) => clip.categoryId !== null && clip.categoryName === null;

/** The category's name, «Categoría retirada», or null without a category («Sin categoría»). */
export function category(clip: ClipDto): string | null {
  return clip.categoryName ?? (clip.categoryId !== null ? t('Clips.RetiredCategory') : null);
}

/** «Sin categoría» or «Categoría retirada», the muted text of a clip without a chip. */
export function plainCategory(clip: ClipDto): string {
  return retired(clip) ? t('Clips.RetiredCategory') : t('Clips.Filter.NoCategory');
}

export function character(clip: ClipDto): string {
  if (clip.voiceName === null) return '';
  return clip.voiceProposed ? tf('Clips.Proposed', { name: clip.voiceName }) : clip.voiceName;
}

/** «S01E01 · 04:18–04:21». */
export function range(clip: ClipDto): string {
  return tf('Clips.Range', { item: clip.itemName, start: clock(clip.startMs), end: clock(clip.endMs) });
}

/** «2,9 s». */
export function seconds(ms: number): string {
  return tf('Voices.Seconds', { n: number(ms / 1000, 1) });
}

/** Why a clip is pending, in a few words (the table's state column and the editor's pill). */
export function reason(code: string): string {
  switch (code) {
    case ClipReasons.Voice: return t('Clips.Reason.Voice');
    case ClipReasons.Category: return t('Clips.Reason.Category');
    case ClipReasons.Uncategorized: return t('Clips.Reason.Uncategorized');
    case ClipReasons.Edges: return t('Clips.Reason.Edges');
    case ClipReasons.Transcription: return t('Clips.Reason.Transcription');
    case ClipReasons.Background: return t('Clips.Reason.Background');
    case ClipReasons.TooLong: return t('Clips.Reason.TooLong');
    case ClipReasons.SoundWho: return t('Clips.Reason.SoundWho');
    case ClipReasons.SoundGroup: return t('Clips.Reason.SoundGroup');
    case ClipReasons.Composed: return t('Clips.Reason.Composed');
    default: return t('Clips.Reason.Other');
  }
}

export function mainReason(clip: ClipDto): string {
  if (clip.state !== 'Pending') return '';
  // N2 (156 A, 159 B): a composed line is listened to before publishing it, and one sent from the Compositor needs its category.
  if (clip.composed) return t(clip.categoryId === null ? 'Clips.Reason.ComposedNoCategory' : 'Clips.Reason.Composed');
  return clip.reasons.length > 0 ? reason(clip.reasons[0]!) : t('Clips.Reason.Other');
}

export function stateText(clip: ClipDto): string {
  return clip.state === 'Published' ? t('Clips.State.Published') : clip.state === 'Rejected' ? t('Clips.State.Rejected') : t('Clips.State.Pending');
}

/** The table's state color: published green, rejected muted, pending amber. */
export function stateColor(clip: ClipDto): string {
  return clip.state === 'Published' ? 'var(--active)' : clip.state === 'Rejected' ? 'var(--muted)' : 'var(--warning)';
}

/** «· revisado» after a published clip the user approved or edited (D112 point 9). */
export const showReviewed = (clip: ClipDto) => clip.reviewed && clip.state === 'Published';

/** A text without case or accents, for the search (71 A). */
export function plain(text: string): string {
  return text.toLowerCase().normalize('NFD').replace(/\p{Mn}/gu, '');
}

/** The editor's line under the state pill. */
export function editorReason(clip: ClipDto): string {
  if (clip.state === 'Published') return clip.reviewed ? t('Clips.Edit.ReviewedByYou') : t('Clips.Reason.None');
  if (clip.state === 'Rejected') return t('Clips.Edit.RejectedByYou');
  return mainReason(clip);
}

/** «S01E01 · 04:18–04:21 · 2,9 s · Clasificado por Qwen 3.5 4B». */
export function meta(clip: ClipDto): string {
  const by = clip.kind === 'Sound' ? t('Clips.Edit.DetectedBySounds') : tf('Clips.Edit.ClassifiedBy', { model: clip.model });
  return [range(clip), seconds(clip.durationMs), by].join(' · ');
}

export type Decision = { kind: 'ok' | 'doubt' | 'fact'; text: string };

const ok = (text: string): Decision => ({ kind: 'ok', text });
const doubt = (text: string): Decision => ({ kind: 'doubt', text });
const fact = (text: string): Decision => ({ kind: 'fact', text });

/** «Cómo se decidió», built from its reasons and its data (D24, D102); a clip the user approved or edited says so instead (D112
 * point 9). */
export function decisions(clip: ClipDto, locale: string): Decision[] {
  if (clip.reviewed && clip.state === 'Published') return [ok(t('Clips.Edit.ReviewedByYou'))];
  const reasons = new Set(clip.reasons);
  const lines: Decision[] = [];
  if (clip.state === 'Rejected') lines.push(fact(t('Clips.Edit.RejectedByYou')));
  if (clip.due) lines.push(doubt(tf('Clips.Edit.OtherModel', { model: clip.model })));
  if (clip.kind === 'Speech') {
    if (!reasons.has(ClipReasons.Voice) && clip.voiceName !== null) lines.push(ok(tf('Clips.How.VoiceOk', { name: clip.voiceName })));
    else if (clip.voiceName !== null) lines.push(doubt(tf('Clips.How.VoiceDoubtful', { name: clip.voiceName })));
    else lines.push(doubt(t('Clips.How.VoiceUnknown')));
    if (reasons.has(ClipReasons.Uncategorized) || clip.categoryId === null) lines.push(doubt(t('Clips.How.Uncategorized')));
    else if (clip.categoryName === null) lines.push(doubt(t('Clips.How.CategoryRetired')));
    else if (reasons.has(ClipReasons.Category)) lines.push(doubt(tf('Clips.How.CategoryDoubtful', { category: clip.categoryName })));
    else lines.push(ok(tf('Clips.How.CategoryOk', { category: clip.categoryName })));
  } else {
    const group = soundName(clip.soundGroup).toLocaleLowerCase(locale);
    lines.push(reasons.has(ClipReasons.SoundGroup) ? doubt(tf('Clips.How.SoundGroup', { group })) : ok(tf('Clips.How.Sound', { group })));
    if (clip.voiceName === null) lines.push(doubt(t('Clips.How.WhoUnknown')));
    else if (clip.voiceProposed || reasons.has(ClipReasons.SoundWho)) lines.push(doubt(tf('Clips.How.WhoProposed', { name: clip.voiceName })));
    else lines.push(ok(tf('Clips.How.WhoCertain', { name: clip.voiceName })));
  }
  lines.push(reasons.has(ClipReasons.Edges) ? doubt(t('Clips.How.EdgesDoubtful')) : ok(t('Clips.How.EdgesOk')));
  if (clip.kind === 'Speech') lines.push(reasons.has(ClipReasons.Transcription) ? doubt(t('Clips.How.TranscriptionDoubtful')) : ok(t('Clips.How.TranscriptionOk')));
  const background = reasons.has(ClipReasons.Background);
  lines.push(clip.cleaned && background ? doubt(t('Clips.How.CleanedVoiceChanged'))
    : clip.cleaned ? ok(t('Clips.How.Cleaned'))
    : background ? doubt(t('Clips.How.Background'))
    : fact(t('Clips.How.NoBackground')));
  if (reasons.has(ClipReasons.TooLong)) lines.push(doubt(t('Clips.How.TooLong')));
  return lines;
}
