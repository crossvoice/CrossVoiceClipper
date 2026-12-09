// L3.6: how a profile and an export read, as the Desktop's ExportDisplay and ExportHistoryItem (S8, 81 B, 82 B): «.cvo · un
// personaje · Opus como Overlay», «Carpeta de audio · MP3 · 192 kbps · 44,1 kHz».
import { dateAndTime } from '../display';
import { ExportFormats, type ExportHistoryDto, type ExportProfileDto } from '../generated/contracts';
import { number, plural, t, tf } from '../i18n';

/** The six formats of a profile of the user's own, in the Desktop's order (D121 point 15). */
export const Formats: readonly string[] = [ExportFormats.Wav, ExportFormats.Flac, ExportFormats.Opus, ExportFormats.Mp3, ExportFormats.Vorbis, ExportFormats.Aac];
export const SampleRates: readonly number[] = [48000, 44100];
export const Bitrates: readonly number[] = [64, 96, 128, 160, 192, 256, 320];

const FormatNames: Record<string, string> = {
  [ExportFormats.Wav]: 'WAV', [ExportFormats.Flac]: 'FLAC', [ExportFormats.Opus]: 'Opus', [ExportFormats.Mp3]: 'MP3',
  [ExportFormats.Vorbis]: 'OGG Vorbis', [ExportFormats.Aac]: 'AAC (.m4a)',
};

const Extensions: Record<string, string> = {
  [ExportFormats.Wav]: '.wav', [ExportFormats.Flac]: '.flac', [ExportFormats.Opus]: '.opus', [ExportFormats.Mp3]: '.mp3',
  [ExportFormats.Vorbis]: '.ogg', [ExportFormats.Aac]: '.m4a',
};

export const isLossless = (format: string) => format === ExportFormats.Wav || format === ExportFormats.Flac;
export const extension = (format: string) => Extensions[format] ?? '';

/** S9: a format this version does not know (a profile written by a newer one) is named as such. */
export const formatName = (p: { format: string }) => FormatNames[p.format] ?? t('Export.Format.Unknown');

export const rate = (sampleRate: number) => number(sampleRate / 1000, sampleRate % 1000 === 0 ? 0 : 1) + ' kHz';

/** The quality: lossless, Overlay's Opus, or a bitrate. */
export function quality(p: ExportProfileDto): string {
  if (isLossless(p.format)) return t('Export.Quality.Lossless');
  if (p.format === ExportFormats.Opus && p.bitrateKbps === ExportFormats.OverlayOpusKbps) return t('Export.Quality.Overlay');
  return tf('Export.Quality.Kbps', { n: p.bitrateKbps ?? 0 });
}

export const target = (p: ExportProfileDto) => t(p.target === 'Cvo' ? 'Export.Target.Cvo' : 'Export.Target.Folder');

export function summary(p: ExportProfileDto): string {
  return p.target === 'Cvo' ? t('Export.Profile.CvoSummary')
    : tf('Export.Profile.FolderSummary', { format: formatName(p), quality: quality(p), rate: rate(p.sampleRate) });
}

/** 82 B's «Formato y calidad» column. */
export function formatText(p: ExportProfileDto): string {
  return p.target === 'Cvo' ? t('Export.Profile.CvoFormat') : `${formatName(p)} · ${quality(p)} · ${rate(p.sampleRate)} ` + t('Export.Mono');
}

/** A date for the middle of a sentence: «Reemplaza el Mando.cvo de hoy, 18:20». */
export function inSentence(iso: string): string {
  const text = dateAndTime(iso);
  return text.length > 0 && /\p{L}/u.test(text[0]!) ? text[0]!.toLocaleLowerCase() + text.slice(1) : text;
}

export const files = (n: number) => plural('Export.Files', n);

/** A line of «Exportaciones anteriores». */
export function historyWhat(h: ExportHistoryDto): string {
  return h.target === 'Cvo' && h.voiceName !== null
    ? tf('Export.History.Cvo', { profile: h.profileName, name: h.voiceName })
    : tf('Export.History.Folder', { profile: h.profileName, who: h.voiceName ?? t('Export.AllCharacters') });
}

export function historyResult(h: ExportHistoryDto): string {
  return h.target === 'Cvo' ? tf('Export.History.CvoResult', { voicelines: number(h.voicelines), variants: number(h.files) }) : files(h.files);
}

/** The last part of a path, on either separator. */
export function fileName(path: string): string {
  const cut = Math.max(path.lastIndexOf('/'), path.lastIndexOf('\\'));
  return cut < 0 ? path : path.slice(cut + 1);
}

/** The folder that holds a file's path. */
export function folderOf(path: string): string {
  const cut = Math.max(path.lastIndexOf('/'), path.lastIndexOf('\\'));
  return cut <= 0 ? path : path.slice(0, cut);
}

export function withoutExtension(name: string): string {
  const dot = name.lastIndexOf('.');
  return dot > 0 ? name.slice(0, dot) : name;
}
