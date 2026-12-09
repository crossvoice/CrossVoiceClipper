// L3.7 (D170): how the diagnostics and the report form read, as the Desktop's Display.EventMessage, EventTitleIn and EventHelpIn, the
// DiagnosticsWindow's rows and details and the ReportViewModel's lines; and the moment «Incidencias» last showed, kept per browser
// (the Desktop keeps it in desktop.json).
import { DiagnosticLevels, type DiagnosticEventDto, type ReportEventDto } from '../generated/contracts';
import { has, hasIn, locale, t, tf, tfIn, type Language } from '../i18n';

/** The text of a diagnostics event: its event message, or its error title, or its code. */
export function eventMessage(code: string, args: Record<string, string>): string {
  if (has('Event.' + code)) return tf('Event.' + code, args);
  if (has('Error.' + code + '.Title')) return tf('Error.' + code + '.Title', args);
  return code;
}

/** An event's title in <lang>, for the reader of a report (D138 point 3). */
export function eventTitleIn(code: string, args: Record<string, string>, lang: Language): string {
  if (hasIn('Event.' + code, lang)) return tfIn('Event.' + code, lang, args);
  if (hasIn('Error.' + code + '.Title', lang)) return tfIn('Error.' + code + '.Title', lang, args);
  return code;
}

/** An error's help in <lang>; an event without help gives an empty text. */
export function eventHelpIn(code: string, args: Record<string, string>, lang: Language): string {
  const reason = args.reason;
  if (reason && hasIn('Error.' + code + '.' + reason + '.Help', lang)) return tfIn('Error.' + code + '.' + reason + '.Help', lang, args);
  return hasIn('Error.' + code + '.Help', lang) ? tfIn('Error.' + code + '.Help', lang, args) : '';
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

/** A report row's time: the time today, else the day and month («9 dic»). */
export function reportTime(iso: string): string {
  const d = new Date(iso);
  const now = new Date();
  if (d.getFullYear() === now.getFullYear() && d.getMonth() === now.getMonth() && d.getDate() === now.getDate()) return shortTime(iso);
  return d.toLocaleDateString(locale(), { day: 'numeric', month: 'short' }).replace('.', '');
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

/** A report event exactly as it goes: its time, its data with the replaced names, and its detail or that a tool's text was left out. */
export function reportDetails(item: ReportEventDto): string {
  const lines: string[] = [];
  const line = (key: string, value: string) => lines.push(t(key).padEnd(10) + value);
  line('Report.Field.Time', fullTime(item.time));
  const args = Object.entries(item.args);
  if (args.length > 0) line('Report.Field.Data', args.map(([k, v]) => k + ' = ' + v).join(' · '));
  if (item.detailRemoved) line('Report.Field.Detail', '‹' + t('Report.DetailRemoved') + '›');
  else if (item.detail) line('Report.Field.Detail', item.detail.replace(/\r/g, '').split('\n').join('\n' + ' '.repeat(10)));
  return lines.join('\n');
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
