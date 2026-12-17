// L2: how numbers, sizes and times read, as the Desktop's Display (sizes in 1024 units, «N1» below 100).
import { locale, number, t, tf } from './i18n';
import { systemMemoryGigabytes } from './memory';

export function bytes(value: number | null | undefined): string {
  if (value === null || value === undefined) return '—';
  const units = ['B', 'KB', 'MB', 'GB', 'TB'];
  let amount = value;
  let unit = 0;
  while (amount >= 1024 && unit < units.length - 1) { amount /= 1024; unit++; }
  return number(amount, unit === 0 || amount >= 100 ? 0 : 1) + ' ' + units[unit];
}

/** A model or download size, always in GB with one decimal, so the sizes of a list line up. */
export function gigabytes(value: number): string {
  return number(value / (1024 * 1024 * 1024), 1) + ' GB';
}

/** A graphics card's total memory in whole GB, as cards are sold. */
export function gpuMemory(value: number): string {
  return number(Math.max(1, Math.round(value / (1024 * 1024 * 1024)))) + ' GB';
}

/** M1 (174 B): the PC's system memory as PCs are sold («32 GB»; see memory.ts). */
export function systemMemory(value: number | null | undefined): string {
  return value === null || value === undefined ? '—' : number(systemMemoryGigabytes(value)) + ' GB';
}

/** A whole percentage without its sign, rounded down so a task never reads 100 before it ends. */
export function percent(value: number): string {
  return number(Math.min(100, Math.max(0, Math.floor(value))));
}

function sameDay(a: Date, b: Date): boolean {
  return a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate();
}

function yesterday(): Date {
  const d = new Date();
  d.setDate(d.getDate() - 1);
  return d;
}

export function relative(iso: string): string {
  const when = new Date(iso);
  const now = new Date();
  const minutes = (now.getTime() - when.getTime()) / 60000;
  if (minutes < 1) return t('Time.JustNow');
  if (minutes < 60) return tf('Time.Minutes', { n: Math.floor(minutes) });
  if (sameDay(when, now)) return tf('Time.Hours', { n: Math.max(1, Math.floor(minutes / 60)) });
  if (sameDay(when, yesterday())) return t('Time.Yesterday');
  if (minutes < 7 * 24 * 60) return tf('Time.Days', { n: Math.ceil(minutes / (24 * 60)) });
  return when.toLocaleDateString(locale());
}

/** «Hoy, 10:05», «Ayer, 18:30» or a date with its time. */
export function dateAndTime(iso: string): string {
  const when = new Date(iso);
  const time = when.toLocaleTimeString(locale(), { hour: '2-digit', minute: '2-digit' });
  if (sameDay(when, new Date())) return tf('Time.TodayAt', { time });
  if (sameDay(when, yesterday())) return tf('Time.YesterdayAt', { time });
  return when.toLocaleDateString(locale()) + ' ' + time;
}

export function initials(name: string): string {
  const words = name.split(/[ \-_·.:]+/).filter(w => w.length > 0 && /[\p{L}\p{N}]/u.test(w[0]!));
  if (words.length === 0) return '?';
  if (words.length === 1) return [...words[0]!].filter(c => /[\p{L}\p{N}]/u.test(c)).slice(0, 2).join('').toUpperCase();
  return (words[0]![0]! + words[words.length - 1]![0]!).toUpperCase();
}

/** One of the four cover gradients, from the name, as the Desktop: the color never jumps between the dialog and the list. */
export function coverClass(name: string): string {
  let hash = 17;
  for (const c of name.toUpperCase()) hash = (Math.imul(hash, 31) + c.charCodeAt(0)) | 0;
  if (hash === -2147483648) hash = 0;
  return ['c-blue', 'c-teal', 'c-amber', 'c-violet'][Math.abs(hash) % 4]!;
}

/** «hoy», «ayer» or a date, inside a sentence (the project's meta line), as the Desktop's Display.Day. */
export function day(iso: string): string {
  const when = new Date(iso);
  if (sameDay(when, new Date())) return t('Time.TodayLower');
  if (sameDay(when, yesterday())) return t('Time.YesterdayLower');
  return when.toLocaleDateString(locale());
}
