// L3.3: the Desktop's VoiceText (S4, screens 51 A and 52 A) for the web client: seconds, minutes, the strictness steps' names and the
// errors shown at an action or a name field.
import { ApiError } from '../api';
import { ErrorCodes, VoiceStrictnessSteps, type VoiceDto, type VoiceStrictnessDto } from '../generated/contracts';
import { errorHelp, errorTitle, number, t, tf } from '../i18n';
import { total } from '../sources/text';

export type Step = (typeof VoiceStrictnessSteps)[number];

/** The name codes a name field shows at the field (51 sheet, case 8). */
export const NameCodes = new Set<string>([ErrorCodes.VoiceNameEmpty, ErrorCodes.VoiceNameTooLong, ErrorCodes.VoiceNameInvalid, ErrorCodes.VoiceNameTaken]);

/** D314: a character that needs no more answers; one with a whole source of theirs counts. */
export function hasEnough(voice: VoiceDto | null | undefined): boolean {
  return !!voice && (voice.state === 'AnsweredOnly' || voice.enough === 'Settled' || voice.enough === 'Many' || voice.enough === 'NothingLeft');
}

/** «2,8 s». */
export function seconds(ms: number): string {
  return tf('Voices.Seconds', { n: number(ms / 1000, 1) });
}

/** «11 min», «1 h 05 min», or «0 min» for nothing. */
export function duration(ms: number): string {
  return ms <= 0 ? tf('Sources.Duration.Minutes', { minutes: 0 }) : total(ms);
}

/** The step whose two values match, or null for custom values (VoiceStrictness.Match). */
export function matchStep(minSimilarity: number, margin: number): Step | null {
  return VoiceStrictnessSteps.find(s => Math.abs(s.minSimilarity - minSimilarity) < 0.0005 && Math.abs(s.margin - margin) < 0.0005) ?? null;
}

const LabelKeys: Record<string, string> = {
  veryLenient: 'Settings.Voices.VeryLenient', lenient: 'Settings.Voices.Lenient', normal: 'Settings.Voices.Normal',
  strict: 'Settings.Voices.Strict', veryStrict: 'Settings.Voices.VeryStrict',
};

const LowerKeys: Record<string, string> = {
  veryLenient: 'Voices.Step.VeryLenient', lenient: 'Voices.Step.Lenient', normal: 'Voices.Step.Normal',
  strict: 'Voices.Step.Strict', veryStrict: 'Voices.Step.VeryStrict',
};

/** A step of the strictness scale (D88), as Settings names it. */
export function stepLabel(key: string): string {
  return t(LabelKeys[key] ?? 'Settings.Voices.Normal');
}

/** A character's strictness inside a line: «exigencia normal», «exigencia personalizada». */
export function stepLower(strictness: VoiceStrictnessDto): string {
  const step = matchStep(strictness.minSimilarity, strictness.margin);
  return t(step ? LowerKeys[step.key]! : 'Voices.Step.Custom');
}

/** A failed action, as the Desktop's VoiceText.Error: the title and the help. */
export function voiceError(failure: unknown): string {
  const code = failure instanceof ApiError ? failure.code : ErrorCodes.Unexpected;
  const args = failure instanceof ApiError ? failure.args : {};
  return errorTitle(code, args) + '. ' + errorHelp(code, args);
}

/** A name error at its field: the help sentence alone for the name codes. */
export function nameError(failure: unknown): string {
  return failure instanceof ApiError && NameCodes.has(failure.code) ? errorHelp(failure.code, failure.args) : voiceError(failure);
}

export function isNameError(failure: unknown): boolean {
  return failure instanceof ApiError && NameCodes.has(failure.code);
}
