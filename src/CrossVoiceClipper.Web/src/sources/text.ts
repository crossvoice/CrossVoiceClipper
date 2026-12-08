// L3.2: the Desktop's SourceText (SourcesViewModels.cs) one to one: durations, states, kinds, tracks and the voices heard, shared by
// the table, the add dialog and the preview.
import type { PillKind } from '../components';
import { percent } from '../display';
import type { AudioTrackDto, AudioTrackUsedDto, PreparationState, SourceItemDto, SourceItemState, SourceKind } from '../generated/contracts';
import { MediaExtensionsAudio, SourceLanguagesCodes } from '../generated/contracts';
import { errorHelp, errorTitle, has, language, t, tf } from '../i18n';

// ISO 639-2 bibliographic codes that differ from the terminology ones (S9, D129).
const bibliographic: Record<string, string> = {
  fre: 'fr', ger: 'de', chi: 'zh', dut: 'nl', cze: 'cs', gre: 'el', per: 'fa', rum: 'ro', slo: 'sk', ice: 'is', alb: 'sq', arm: 'hy', baq: 'eu',
  bur: 'my', geo: 'ka', mac: 'mk', mao: 'mi', may: 'ms', tib: 'bo', wel: 'cy',
};

/** A few three-letter tags the browser's language names cannot map back to two letters. */
const terminology: Record<string, string> = {
  eng: 'en', spa: 'es', fra: 'fr', deu: 'de', ita: 'it', por: 'pt', rus: 'ru', jpn: 'ja', kor: 'ko', zho: 'zh', ara: 'ar', hin: 'hi', pol: 'pl',
  nld: 'nl', swe: 'sv', nor: 'no', dan: 'da', fin: 'fi', tur: 'tr', ukr: 'uk', ces: 'cs', ell: 'el', heb: 'he', hun: 'hu', ron: 'ro', tha: 'th',
  vie: 'vi', ind: 'id', cat: 'ca', fas: 'fa', slk: 'sk', bul: 'bg', hrv: 'hr', srp: 'sr', slv: 'sl', lit: 'lt', lav: 'lv', est: 'et', isl: 'is',
  msa: 'ms', tam: 'ta', tel: 'te', ben: 'bn', urd: 'ur', eus: 'eu', glg: 'gl', kat: 'ka', hye: 'hy', mkd: 'mk', sqi: 'sq', mri: 'mi', cym: 'cy',
};

export function languageName(code: string): string {
  return t('Lang.' + code);
}

/** The languages a source can be set to (D18), sorted by their name in the interface language. */
export function languageChoices(): { code: string; name: string }[] {
  const lang = language();
  return SourceLanguagesCodes.map(code => ({ code, name: languageName(code) }))
    .sort((a, b) => a.name.localeCompare(b.name, lang, { sensitivity: 'base' }));
}

/** S9: the name of a track's language tag (ISO 639-2 such as «spa», or a two-letter code): Clipper's own names first, then the
 * browser's; null for a track that names none. */
export function trackLanguage(tag: string | null | undefined): string | null {
  if (!tag || tag.trim().length === 0) return null;
  const lower = tag.toLowerCase();
  const two = lower.length === 2 ? lower : bibliographic[lower] ?? terminology[lower] ?? null;
  if (two && has('Lang.' + two)) return t('Lang.' + two);
  try {
    const name = new Intl.DisplayNames([language()], { type: 'language' }).of(two ?? lower);
    if (name && name.toLowerCase() !== (two ?? lower)) return name.charAt(0).toUpperCase() + name.slice(1);
  } catch { /* an unknown tag */ }
  return tag.toUpperCase();
}

export function channels(count: number): string {
  if (count === 1) return t('Sources.Track.Mono');
  if (count === 2) return t('Sources.Track.Stereo');
  if (count === 6) return '5.1';
  if (count === 8) return '7.1';
  return tf('Sources.Track.Channels', { count });
}

export function trackTitle(track: AudioTrackDto): string {
  return trackLanguage(track.language) ?? tf('Sources.Add.Track.Number', { number: track.index + 1 });
}

export function trackDetail(track: AudioTrackDto): string {
  const parts: string[] = [];
  if (track.language === null) parts.push(t('Sources.Add.Track.NoLanguage'));
  if (track.channels > 0) parts.push(channels(track.channels));
  if (track.title) parts.push('«' + track.title + '»');
  if (track.main) parts.push(t('Sources.Add.Track.Main'));
  return parts.join(' · ');
}

export function trackUsed(track: AudioTrackUsedDto | null): string | null {
  if (!track) return null;
  if (track.fallback && track.wanted) return tf('Sources.Track.Fallback', { language: trackLanguage(track.wanted) ?? track.wanted });
  if (track.fallback && track.wantedIndex !== null && track.wantedIndex !== undefined) return tf('Sources.Track.FallbackNumber', { number: track.wantedIndex + 1 });
  return tf('Sources.Track.Used', {
    language: trackLanguage(track.language) ?? tf('Sources.Track.Unknown', { number: track.index + 1 }), number: track.index + 1, count: track.count,
  });
}

const two = (n: number) => String(n).padStart(2, '0');

/** «39:12», «1:02:05». */
export function clock(ms: number | null | undefined): string {
  if (ms === null || ms === undefined) return '—';
  const total = Math.floor(ms / 1000);
  const hours = Math.floor(total / 3600);
  const minutes = Math.floor((total % 3600) / 60);
  const seconds = total % 60;
  return hours >= 1 ? `${hours}:${two(minutes)}:${two(seconds)}` : `${minutes}:${two(seconds)}`;
}

/** «5 h 41 min» or «24 min», for totals. */
export function total(ms: number | null | undefined): string {
  if (ms === null || ms === undefined) return '—';
  const hours = Math.floor(ms / 3_600_000);
  if (hours >= 1) return tf('Sources.Duration.Hours', { hours, minutes: Math.floor((ms % 3_600_000) / 60_000) });
  return tf('Sources.Duration.Minutes', { minutes: Math.max(1, Math.round(ms / 60_000)) });
}

/** «00:01:05» for the range fields. */
export function field(ms: number): string {
  const s = Math.floor(ms / 1000);
  return `${two(Math.floor(s / 3600))}:${two(Math.floor((s % 3600) / 60))}:${two(s % 60)}`;
}

/** «1:05», «01:05», «1:02:05» or a number of seconds; null when it does not read as a time. */
export function parseField(text: string): number | null {
  const parts = text.trim().split(':');
  if (parts.length < 1 || parts.length > 3) return null;
  let seconds = 0;
  for (const part of parts) {
    const value = Number(part.replace(',', '.'));
    if (part.trim().length === 0 || !Number.isFinite(value) || value < 0) return null;
    seconds = seconds * 60 + value;
  }
  return Math.round(seconds * 1000);
}

/** «38 min 12 s», «1 h 2 min 5 s», for «Se usarán … de …». */
export function long(ms: number): string {
  const s = Math.floor(ms / 1000);
  const hours = Math.floor(s / 3600);
  if (hours >= 1) return tf('Sources.Duration.HoursSeconds', { hours, minutes: Math.floor((s % 3600) / 60), seconds: s % 60 });
  return tf('Sources.Duration.MinutesSeconds', { minutes: Math.floor(s / 60), seconds: s % 60 });
}

export function kind(value: SourceKind): string {
  return t(value === 'Folder' ? 'Sources.Kind.Folder' : value === 'Link' ? 'Sources.Kind.Link' : 'Sources.Kind.File');
}

export function linkKind(origin: string): string {
  return t(origin.toLowerCase().includes('twitch.tv') ? 'Sources.Kind.Twitch' : 'Sources.Kind.YouTube');
}

export function isAudio(name: string): boolean {
  const dot = name.lastIndexOf('.');
  return dot >= 0 && (MediaExtensionsAudio as readonly string[]).includes(name.slice(dot + 1).toLowerCase());
}

/** A file whose acquisition is done shows its preparation instead (S4, 53 A). */
export function inPreparation(item: SourceItemDto): boolean {
  return item.state === 'Ready' && item.preparation !== 'NotReady';
}

export function preparation(state: PreparationState): string {
  switch (state) {
    case 'WaitingForModels': return t('Sources.Prep.WaitingModels');
    case 'Queued': return t('Sources.Prep.Queued');
    case 'Transcribing': return t('Sources.Prep.Transcribing');
    case 'AnalyzingVoices': return t('Sources.Prep.Analyzing');
    case 'DetectingSounds': return t('Sources.Prep.DetectingSounds');
    case 'Prepared': return t('Sources.Prep.Prepared');
    case 'Failed': return t('Sources.Prep.Failed');
    default: return t('Sources.State.Ready');
  }
}

export function preparationKind(state: PreparationState): PillKind {
  return state === 'Prepared' ? 'ok' : state === 'Failed' ? 'err' : state === 'WaitingForModels' ? 'warn' : 'info';
}

export function itemState(item: SourceItemDto, toolsReady: boolean, stage?: PreparationState): string {
  const prep = stage ?? item.preparation;
  if (item.state === 'Ready' && prep !== 'NotReady') return preparation(prep);
  switch (item.state) {
    case 'Waiting': return t(toolsReady ? 'Sources.State.Waiting' : 'Sources.State.WaitingTools');
    case 'Downloading': return t('Sources.State.Downloading');
    case 'Copying': return t('Sources.State.Copying');
    case 'DetectingLanguage': return t('Sources.State.Detecting');
    case 'WaitingForModels': return t('Sources.State.WaitingModels');
    case 'Ready': return t('Sources.State.Ready');
    default: return item.errorCode ? errorTitle(item.errorCode, item.errorArgs) : t('Sources.State.Failed');
  }
}

export function stateKind(state: SourceItemState): PillKind {
  return state === 'Ready' ? 'ok' : state === 'Failed' ? 'err' : state === 'WaitingForModels' ? 'warn' : 'info';
}

export function itemError(item: SourceItemDto): string | null {
  if (inPreparation(item)) return item.preparationErrorCode ? errorHelp(item.preparationErrorCode) : null;
  return item.errorCode ? errorHelp(item.errorCode, item.errorArgs) : null;
}

/** The characters heard in some files, most heard first, and the speech nobody recognizes in those that ask for it (D86). */
export function heard(items: SourceItemDto[]): { names: string; unrecognizedMs: number } {
  const order = new Map<string, { count: number; first: number }>();
  let unrecognizedMs = 0;
  for (const voices of items.map(i => i.voices)) {
    if (!voices) continue;
    for (const name of voices.characters) {
      const seen = order.get(name);
      order.set(name, seen ? { count: seen.count + 1, first: seen.first } : { count: 1, first: order.size });
    }
    if (voices.askForVoices) unrecognizedMs += voices.unrecognizedMs;
  }
  const names = [...order.entries()].sort((a, b) => b[1].count - a[1].count || a[1].first - b[1].first).map(([name]) => name).join(t('Sources.Voices.Separator'));
  return { names, unrecognizedMs };
}

export function unrecognized(value: { names: string; unrecognizedMs: number }): string {
  if (value.unrecognizedMs <= 0) return '';
  const minutes = Math.max(1, Math.round(value.unrecognizedMs / 60_000));
  return tf(value.names.length > 0 ? 'Sources.Voices.UnrecognizedAfter' : 'Sources.Voices.Unrecognized', { minutes });
}

/** «38 %», as in 53 A. */
export function progressText(value: number): string {
  return tf('Settings.Voices.Percent', { n: percent(value) });
}
