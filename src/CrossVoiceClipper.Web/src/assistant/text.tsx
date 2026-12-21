// M8: the assistant's sentences as they are read. The Engine sends a key of the catalogs with typed values (a category's name, a count, a size, a
// time); the words are the catalogs' and each value is written as the rest of the client writes it.
import { Fragment, type ReactNode } from 'react';
import { bytes, day } from '../display';
import type { AssistantLineDto, AssistantTextDto, AssistantValueDto } from '../generated/contracts';
import { forPlatform, has, number, onScreen, onlyFilled, plural, t, tf } from '../i18n';

/** A time in the two units that matter: «45 s», «14 min», «2 h 5 min». */
export function span(seconds: number): string {
  if (seconds < 60) return `${number(Math.round(seconds))} s`;
  const minutes = Math.round(seconds / 60);
  if (minutes < 60) return tf('Sources.Duration.Minutes', { minutes: number(minutes) });
  return tf('Sources.Duration.Hours', { hours: number(Math.floor(minutes / 60)), minutes: number(minutes % 60) });
}

function value(v: AssistantValueDto): ReactNode {
  switch (v.kind) {
    case 'code': return <code>{v.text}</code>;
    case 'number': return number(Number(v.text));
    case 'count': return plural(v.unit ?? '', Number(v.text));
    case 'bytes': return bytes(Number(v.text));
    case 'seconds': return span(Number(v.text));
    case 'date': return day(v.text);
    case 'key': return t(v.text);
    case 'page': return onScreen(v.text);
    default: return v.text;
  }
}

/** A sentence with its values in place; a category's name keeps its own type. */
export function say(text: AssistantTextDto): ReactNode {
  const count = text.count;
  const key = count === null || count === undefined ? text.key : text.key + (count === 1 ? '.One' : '.Other');
  // An error's title may name something the Engine did not give: those texts drop it with its quotes, as everywhere.
  const counted = count !== null && count !== undefined;
  const words = onlyFilled(t(forPlatform(has(key) ? key : text.key)), [...Object.keys(text.values ?? {}), ...(counted ? ['count'] : [])]);
  const parts = words.split(/(\{[A-Za-z]+\})/);
  return parts.map((part, i) => {
    const name = /^\{([A-Za-z]+)\}$/.exec(part)?.[1];
    if (name === undefined) return <Fragment key={i}>{part}</Fragment>;
    if (name === 'count' && counted && !text.values?.count) return <Fragment key={i}>{number(count)}</Fragment>;
    const found = text.values?.[name];
    return <Fragment key={i}>{found ? value(found) : ''}</Fragment>;
  });
}

/** The same sentence as plain text, for a label or a test. */
export function plainText(text: AssistantTextDto): string {
  const flat = (node: ReactNode): string => Array.isArray(node) ? node.map(flat).join('')
    : node === null || node === undefined || typeof node === 'boolean' ? ''
    : typeof node === 'object' && 'props' in node ? flat((node.props as { children?: ReactNode }).children) : String(node);
  return flat(say(text));
}

/** M7.1: a text of the guide or of the model's, in the lines the Engine made of it: paragraphs, lists, numbered steps, headings and code. */
export function Lines({ lines }: { lines: readonly AssistantLineDto[] }) {
  return (
    <div className="assistant-lines">
      {lines.map((line, i) => (
        <div key={i} className={'line ' + line.kind} data-level={line.level || undefined}>
          {(line.kind === 'item' || line.kind === 'step') && <span className="mark">{line.kind === 'step' ? `${line.mark}.` : '•'}</span>}
          <span>{line.spans.map((span, j) => span.style === 'bold' ? <b key={j}>{span.text}</b> : span.style === 'code' ? <code key={j}>{span.text}</code> : <Fragment key={j}>{span.text}</Fragment>)}</span>
        </div>
      ))}
    </div>
  );
}
