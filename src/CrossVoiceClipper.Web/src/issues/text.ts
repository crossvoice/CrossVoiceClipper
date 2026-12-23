// L3.7 (D170): how the diagnostics read, as the Desktop's Display.EventMessage and EventTitleIn and the DiagnosticsWindow's rows and
// details; the text «Informar en GitHub» copies (S11.4b, D199), as the Engine's ReportIssue writes it; and the moment «Incidencias»
// last showed, kept per browser (the Desktop keeps it in desktop.json).
import { DiagnosticLevels, LanguagesRoster, ReportCatalog, type DiagnosticEventDto, type ReportEventDto, type ReportPreviewDto } from '../generated/contracts';
import { has, hasIn, locale, t, tf, tfIn, type Language } from '../i18n';

/** The text of a diagnostics event: its event message, or its error title, or its code. */
export function eventMessage(code: string, args: Record<string, string>): string {
  if (has('Event.' + code)) return tf('Event.' + code, args);
  if (has('Error.' + code + '.Title')) return tf('Error.' + code + '.Title', args);
  return code;
}

/** An event's title in <lang>, for the reader of the copied diagnostics (D138 point 3). */
export function eventTitleIn(code: string, args: Record<string, string>, lang: Language): string {
  if (hasIn('Event.' + code, lang)) return tfIn('Event.' + code, lang, args);
  if (hasIn('Error.' + code + '.Title', lang)) return tfIn('Error.' + code + '.Title', lang, args);
  return code;
}

const two = (n: number) => String(n).padStart(2, '0');

/** «dd/MM/yyyy HH:mm:ss» in local time, as the Desktop's details write it whatever the language. */
export function fullTime(iso: string): string {
  const d = new Date(iso);
  return `${two(d.getDate())}/${two(d.getMonth() + 1)}/${d.getFullYear()} ${two(d.getHours())}:${two(d.getMinutes())}:${two(d.getSeconds())}`;
}

/** The short time of a diagnostics row. */
export function shortTime(iso: string): string {
  return new Date(iso).toLocaleTimeString(locale(), { hour: '2-digit', minute: '2-digit' });
}

/** The selected event's technical details, as the DiagnosticsWindow writes them (labels padded to 13 characters). */
export function diagnosticDetails(item: DiagnosticEventDto): string {
  const lines: string[] = [];
  const line = (key: string, value: string | null | undefined) => {
    if (!value) return;
    const parts = value.replace(/\r/g, '').split('\n');
    lines.push(t(key).padEnd(13) + parts[0]);
    for (const more of parts.slice(1)) lines.push(' '.repeat(13) + more);
  };
  line('Diagnostics.Field.Code', item.code);
  line('Diagnostics.Field.Time', fullTime(item.time));
  line('Diagnostics.Field.Level', item.level);
  line('Diagnostics.Field.Source', item.source);
  for (const [name, value] of Object.entries(item.args)) line('Diagnostics.Field.Data', name + ' = ' + value);
  line('Diagnostics.Field.Detail', item.detail);
  return lines.join('\n');
}

// ------------------------------------------------------------------ the text «Informar en GitHub» copies (D199 121 B)

/** What a detail a tool wrote reads as. */
export const DetailRemoved = '‹a tool\'s text, left out›';

/** Control characters other than tab and line ends, direction marks and half characters are left out, as ReportRedactor.Sanitize does. */
function clean(text: string): string {
  let out = '';
  for (let i = 0; i < text.length; i++) {
    const c = text.charCodeAt(i);
    if (c === 9 || c === 10 || c === 13) { out += text.charAt(i); continue; }
    if (c >= 0xd800 && c <= 0xdbff) {
      const next = text.charCodeAt(i + 1);
      if (next >= 0xdc00 && next <= 0xdfff) { out += text.slice(i, i + 2); i++; }
      continue;
    }
    if (c >= 0xdc00 && c <= 0xdfff) continue;
    if (c < 32 || (c >= 0x7f && c <= 0x9f) || (c >= 0x202a && c <= 0x202e) || (c >= 0x2066 && c <= 0x2069)) continue;
    out += text.charAt(i);
  }
  return out;
}

const oneLine = (text: string) => clean(text).replace(/\r/g, '').replace(/[\n\t]/g, ' ');
const pad = (n: number) => String(n).padStart(2, '0');
const utc = (iso: string) => {
  const d = new Date(iso);
  return `${d.getUTCFullYear()}-${pad(d.getUTCMonth() + 1)}-${pad(d.getUTCDate())} ${pad(d.getUTCHours())}:${pad(d.getUTCMinutes())}:${pad(d.getUTCSeconds())}`;
};

function issueBlock(item: ReportEventDto, title: string): string {
  let text = `${utc(item.time)} UTC · ${item.level} · ${item.code}\n  ${oneLine(title)}\n`;
  const args = Object.entries(item.args);
  if (args.length > 0) text += '  Data: ' + oneLine(args.map(([k, v]) => k + ' = ' + v).join(' · ')) + '\n';
  if (item.detailRemoved) text += '  Detail: ' + DetailRemoved + '\n';
  else if (item.detail) text += '  Detail: ' + clean(item.detail).replace(/\r/g, '').replace(/[ \t\n]+$/, '').split('\n').join('\n          ') + '\n';
  return text;
}

/** The text for <preview>, exactly as the Engine's ReportIssue.Text writes it: the diagnostics in one fenced block, in English, with the
 * newest events that fit in ReportCatalog.MaxIssueText. */
export function issueText(preview: ReportPreviewDto, title: (item: ReportEventDto) => string): string {
  const blocks: string[] = [];
  let used = 1000;
  for (const item of preview.events) {
    const block = issueBlock(item, title(item));
    // The line before each block counts too.
    if (used + block.length + 1 > ReportCatalog.MaxIssueText) break;
    used += block.length + 1;
    blocks.push(block);
  }
  const s = preview.system;
  const total = preview.errors + preview.warnings;
  const plural = (n: number, word: string) => (n === 1 ? word : word + 's');
  let events = `${total} in the last 7 days (${preview.errors} ${plural(preview.errors, 'error')}, ${preview.warnings} ${plural(preview.warnings, 'warning')})`;
  if (blocks.length < total) events += ` · the newest ${blocks.length} go`;
  const gpu = s.gpuName === null ? 'no NVIDIA card was found'
    : [clean(s.gpuName), s.gpuMemoryBytes !== null ? Math.round(s.gpuMemoryBytes / 2 ** 30) + ' GB' : null, s.gpuDriver ? 'driver ' + clean(s.gpuDriver) : null]
      .filter(Boolean).join(' · ');
  const languageName = LanguagesRoster.find(l => l.code === s.language)?.englishName ?? clean(s.language);
  let inner = `Clipper  ${clean(s.clipperVersion)} · ${languageName}\nOS       ${clean(s.operatingSystem)}\nGPU      ${gpu}\nEvents   ${events}\n`;
  for (const block of blocks) inner += '\n' + block;
  const longest = Math.max(0, ...(inner.match(/`+/g) ?? []).map(run => run.length));
  const fence = '`'.repeat(Math.max(3, longest + 1));
  return '### Diagnostics\n\nCopied by CrossVoice Clipper\'s «Report on GitHub». The names and paths of the PC are replaced.\n\n'
    + fence + 'text\n' + inner + fence + '\n';
}

/** Records with dictionaries are told apart by their time, code, source and detail, as the Desktop keeps a selection. */
export function eventKey(item: { time: string; code: string; detail: string | null; source?: string }): string {
  return [item.time, item.code, item.source ?? '', item.detail ?? ''].join('\u0001');
}

export const isError = (level: string) => level === DiagnosticLevels.Error;

// ------------------------------------------------------------------ «Incidencias» since when (D170, D138 point 1)

export const IssuesSeenKey = 'clipper.issuesSeenUtc';
const Never = '0001-01-01T00:00:00Z';

/** The moment this browser last showed the diagnostics, or the beginning of time. */
export function issuesSeen(): string {
  try {
    const value = window.localStorage.getItem(IssuesSeenKey);
    if (value && !Number.isNaN(Date.parse(value))) return value;
  } catch { /* storage unavailable: every error in the last 7 days counts */ }
  return Never;
}

export function markIssuesSeen(): void {
  try { window.localStorage.setItem(IssuesSeenKey, new Date().toISOString()); } catch { /* a convenience only */ }
}

/** Local midnight, for Ajustes' «N errores hoy». */
export function todayStart(): string {
  const d = new Date();
  d.setHours(0, 0, 0, 0);
  return d.toISOString();
}
