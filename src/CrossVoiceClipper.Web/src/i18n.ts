// L2 (D10, D141): the web client's text. The catalogs are generated from the Desktop's .resx files with the same keys
// (src/generated, «CrossVoiceClipper.Tests --generate-web»); the rules follow the Desktop's Loc: named placeholders such as
// «{name}», «.One»/«.Other» plurals with {count}, and a placeholder nobody fills is dropped with its quotes.
import { useSyncExternalStore } from 'react';
import en from './generated/strings.en.json';
import es from './generated/strings.es.json';
import { LanguagesRoster, LanguagesSupported } from './generated/contracts';

/** I1 (D2xx-languages): a code of the languages Clipper ships («en», «es», «de»…), Overlay's codes. */
export type Language = string;

/** English and Spanish come with the page; the others are loaded the first time they are chosen (I1). */
const english: Record<string, string> = en;
const catalogs: Record<Language, Record<string, string>> = { en, es };
const loaders = import.meta.glob<Record<string, string>>(['./generated/strings.*.json', '!./generated/strings.en.json', '!./generated/strings.es.json'], { import: 'default' });
let current: Language = browserLanguage();
/** The interface's own, also while something is said in another one (inLanguage). */
let chosen: Language = current;
const listeners = new Set<() => void>();
document.documentElement.lang = current;
document.documentElement.dir = direction(current);
void load(current).then(loaded => { if (loaded && chosen === current) listeners.forEach(listener => listener()); });

/** I4: a language's catalog loaded for an answer in it, without changing the screen's; whether it had to. */
export function prepare(code: Language): Promise<boolean> {
  return supported(code) ? load(code) : Promise.resolve(false);
}

/** I3: the direction a language is written in; Arabic reads right to left. */
export function direction(code: Language): 'rtl' | 'ltr' {
  return code === 'ar' ? 'rtl' : 'ltr';
}

/** I3: the direction of a text a person or a model wrote (a question, an answer, a clip's words): the one most of its letters are written in,
 * as the Desktop's ContentDirection; none for a text without letters, which keeps the page's. */
export function textDirection(text: string): 'rtl' | 'ltr' | undefined {
  let right = 0;
  let left = 0;
  for (const c of text) {
    if (/[\u0590-\u08FF\uFB1D-\uFDFF\uFE70-\uFEFF]/.test(c)) right++;
    else if (/\p{L}/u.test(c)) left++;
  }
  return right + left === 0 ? undefined : right > left ? 'rtl' : 'ltr';
}

/** Whether Clipper ships a language. */
export function supported(code: string | null | undefined): code is Language {
  return code !== null && code !== undefined && (LanguagesSupported as readonly string[]).includes(code);
}

/** The roster's entry of a language: its own name, its flag, its culture, its plural forms, whether a model translated it. */
export function definition(code: Language) {
  return LanguagesRoster.find(l => l.code === code) ?? LanguagesRoster[0]!;
}

/** Loads a language's catalog once; whether it had to. */
async function load(code: Language): Promise<boolean> {
  if (catalogs[code]) return false;
  const loader = loaders[`./generated/strings.${code}.json`];
  if (!loader) return false;
  catalogs[code] = await loader();
  return true;
}

/** I1 (sheet 231): the first of the browser's languages, in its order, that Clipper speaks, as Overlay resolves them (the script or the
 * region for Chinese and Portuguese, «no» and «nb» for Norwegian Bokmål); none, English. The desktop starts from Windows' (D148 point 10). */
export function browserLanguage(): Language {
  return resolve(navigator.languages?.length ? navigator.languages : [navigator.language || 'en']);
}

export function resolve(preferred: readonly string[]): Language {
  for (const wanted of preferred) {
    const found = match(wanted);
    if (found && supported(found)) return found;
  }
  return 'en';
}

function match(language: string): string | null {
  const tag = language.trim().replace(/_/g, '-');
  if (!tag) return null;
  const exact = LanguagesRoster.find(l => l.code.toLowerCase() === tag.toLowerCase());
  if (exact) return exact.code;
  const parts = tag.split('-').map(p => p.toLowerCase());
  const has = (part: string) => parts.includes(part.toLowerCase());
  switch (parts[0]) {
    case 'zh': return has('Hant') ? 'zh-Hant' : has('Hans') ? 'zh-Hans' : has('TW') || has('HK') || has('MO') || has('CHT') ? 'zh-Hant' : 'zh-Hans';
    case 'pt': return has('BR') ? 'pt-BR' : 'pt-PT';
    case 'nb': case 'no': case 'nn': return 'nb-NO';
    default: return LanguagesRoster.find(l => l.code.toLowerCase() === parts[0])?.code ?? null;
  }
}

export function language(): Language {
  return current;
}

/** Changes the interface's language: at once when its catalog is here (English, Spanish, one already chosen), once it is loaded otherwise;
 * a language Clipper does not ship is English. */
export function setLanguage(next: string | null | undefined): Promise<void> {
  const value: Language = supported(next) ? next : 'en';
  if (catalogs[value]) {
    apply(value);
    return Promise.resolve();
  }
  return load(value).then(() => apply(value));
}

function apply(value: Language): void {
  if (value === chosen) return;
  current = chosen = value;
  document.documentElement.lang = value;
  document.documentElement.dir = direction(value);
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
  return catalogs[chosen]?.[key] ?? english[key] ?? `[${key}]`;
}

let platform: 'windows' | 'linux' = 'windows';

/** The Host's OS (from the folder browser's separator): a few texts have a Linux form (the Trash, folder paths). */
export function setPlatform(value: 'windows' | 'linux'): void {
  platform = value;
}

/** The locale numbers and dates are written with (I1): the language's culture, always on the Gregorian calendar (Thai's and Arabic's would
 * bring another year). */
export function locale(): string {
  const culture = definition(current).culture;
  return culture.startsWith('th') || culture.startsWith('ar') ? culture + '-u-ca-gregory' : culture;
}

export function has(key: string): boolean {
  return key in (catalogs[current] ?? {});
}

export function t(key: string): string {
  return catalogs[current]?.[key] ?? english[key] ?? `[${key}]`;
}

type Args = Record<string, string | number | null | undefined>;

function fill(text: string, args?: Args): string {
  if (text.includes('{')) {
    const unfilled = (name: string) => !args || args[name] === undefined || args[name] === null;
    // I1: with any language's quotation marks («…», „…“, “…”).
    text = text.replace(/\s?[«„“‚]\{([A-Za-z]+)\}[»“”‘]/g, (m, name: string) => (unfilled(name) ? '' : m));
    text = text.replace(/\s?\{([A-Za-z]+)\}/g, (m, name: string) => (unfilled(name) ? '' : m));
  }
  if (args) for (const [name, value] of Object.entries(args)) if (value !== undefined && value !== null) text = text.split(`{${name}}`).join(String(value));
  return text;
}

/** A text with its named placeholders filled. */
export function tf(key: string, args?: Args): string {
  return fill(t(key), args);
}

/** The key of a count's form (I1): the language's CLDR form («key.Few» for a Polish 3), or «key.One» / «key.Other» when its catalog has no
 * key of that form. */
export function pluralKey(key: string, count: number): string {
  const category = new Intl.PluralRules(definition(current).culture).select(count);
  const form = `${key}.${category[0]!.toUpperCase()}${category.slice(1)}`;
  return has(form) || form in english ? form : key + (count === 1 ? '.One' : '.Other');
}

/** A count's form of a key, with {count}. */
export function plural(key: string, count: number, args?: Args): string {
  return fill(t(pluralKey(key, count)), { count: number(count), ...args });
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
  return key in (catalogs[lang] ?? {});
}

export function tfIn(key: string, lang: Language, args?: Args): string {
  return fill(catalogs[lang]?.[key] ?? english[key] ?? `[${key}]`, args);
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
