// L2 (D10, D141): the web client's text. The catalogs are generated from the Desktop's .resx files with the same keys
// (src/generated, «CrossVoiceClipper.Tests --generate-web»); the rules follow the Desktop's Loc: named placeholders such as
// «{name}», «.One»/«.Other» plurals with {count}, and a placeholder nobody fills is dropped with its quotes.
import { useSyncExternalStore } from 'react';
import en from './generated/strings.en.json';
import es from './generated/strings.es.json';

export type Language = 'en' | 'es';

const catalogs: Record<Language, Record<string, string>> = { en, es };
let current: Language = browserLanguage();
/** The interface's own, also while something is said in another one (inLanguage). */
let chosen: Language = current;
const listeners = new Set<() => void>();
document.documentElement.lang = current;

/** The browser's language, as the desktop starts from Windows' (D148 point 10). */
export function browserLanguage(): Language {
  return (navigator.language || 'en').toLowerCase().startsWith('es') ? 'es' : 'en';
}

export function language(): Language {
  return current;
}

export function setLanguage(next: string | null | undefined): void {
  const value: Language = next === 'es' ? 'es' : 'en';
  if (value === chosen) return;
  current = chosen = value;
  document.documentElement.lang = value;
  listeners.forEach(listener => listener());
}

/** Re-renders a component when the language changes. */
export function useLanguage(): Language {
  return useSyncExternalStore(listener => { listeners.add(listener); return () => listeners.delete(listener); }, () => chosen);
}

/** D262: says something in a language of its own, as the assistant answers in the question's; everything it asks for on the way (texts,
 * numbers, dates) comes in it. */
export function inLanguage<T>(of: Language, say: () => T): T {
  const before = current;
  current = of;
  try { return say(); } finally { current = before; }
}

/** What a thing of the screen is called there, whatever is being said. */
export function onScreen(key: string): string {
  return catalogs[chosen][key] ?? catalogs.en[key] ?? `[${key}]`;
}

let platform: 'windows' | 'linux' = 'windows';

/** The Host's OS (from the folder browser's separator): a few texts have a Linux form (the Trash, folder paths). */
export function setPlatform(value: 'windows' | 'linux'): void {
  platform = value;
}

export function locale(): string {
  return current === 'es' ? 'es-ES' : 'en-US';
}

export function has(key: string): boolean {
  return key in catalogs[current];
}

export function t(key: string): string {
  return catalogs[current][key] ?? catalogs.en[key] ?? `[${key}]`;
}

type Args = Record<string, string | number | null | undefined>;

function fill(text: string, args?: Args): string {
  if (text.includes('{')) {
    const unfilled = (name: string) => !args || args[name] === undefined || args[name] === null;
    text = text.replace(/\s?«\{([A-Za-z]+)\}»/g, (m, name: string) => (unfilled(name) ? '' : m));
    text = text.replace(/\s?\{([A-Za-z]+)\}/g, (m, name: string) => (unfilled(name) ? '' : m));
  }
  if (args) for (const [name, value] of Object.entries(args)) if (value !== undefined && value !== null) text = text.split(`{${name}}`).join(String(value));
  return text;
}

/** A text with its named placeholders filled. */
export function tf(key: string, args?: Args): string {
  return fill(t(key), args);
}

/** «key.One» for one, «key.Other» otherwise, with {count}. */
export function plural(key: string, count: number, args?: Args): string {
  return fill(t(key + (count === 1 ? '.One' : '.Other')), { count: number(count), ...args });
}

export function number(value: number, digits = 0): string {
  return value.toLocaleString(locale(), { minimumFractionDigits: digits, maximumFractionDigits: digits });
}

/** «Biblioteca\{folder}»: a project's folder in the library, with Linux's «/» there. */
export function libraryFolder(folder: string): string {
  return tf(platform === 'linux' ? 'Common.LibraryFolder.Linux' : 'Common.LibraryFolder', { folder });
}

/** The key of a text's Linux form («….Linux») there, when it has one. */
export function forPlatform(key: string): string {
  return platform === 'linux' && has(key + '.Linux') ? key + '.Linux' : key;
}

/** A text without the placeholders nobody fills, each with the quotes around it; the ones named stay in their place. */
export function onlyFilled(text: string, names: readonly string[]): string {
  return fill(text, Object.fromEntries(names.map(name => [name, `{${name}}`])));
}

/** L3.7: whether a key exists in one language's catalog, and its text there (a report's events go in English, D138 point 3). */
export function hasIn(key: string, lang: Language): boolean {
  return key in catalogs[lang];
}

export function tfIn(key: string, lang: Language, args?: Args): string {
  return fill(catalogs[lang][key] ?? catalogs.en[key] ?? `[${key}]`, args);
}

/** A typed error's title, as the Desktop's Display.ErrorTitle. */
export function errorTitle(code: string, args?: Record<string, string>): string {
  const key = `Error.${code}.Title`;
  return has(key) ? fill(t(key), args) : t('Error.unexpected.Title');
}

/** A typed error's help; a code whose «reason» has its own help uses it. */
export function errorHelp(code: string, args?: Record<string, string>): string {
  const reason = args?.reason;
  if (reason && has(`Error.${code}.${reason}.Help`)) return fill(t(`Error.${code}.${reason}.Help`), args);
  if (platform === 'linux' && has(`Error.${code}.Linux.Help`)) return fill(t(`Error.${code}.Linux.Help`), args);
  const key = `Error.${code}.Help`;
  return has(key) ? fill(t(key), args) : t('Error.unexpected.Help');
}
