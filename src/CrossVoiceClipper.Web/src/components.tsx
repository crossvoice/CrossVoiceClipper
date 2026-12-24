// The Desktop's S0 components (D56, D58) for the web client: buttons, pills, banners, covers, bars and the dialog frame.
import { useEffect, useRef, useState, type ReactNode } from 'react';
import { Icon, type IconName } from './icons';
import { coverClass, initials } from './display';
import { t } from './i18n';

type ButtonKind = '' | 'primary' | 'accent-outline' | 'compact' | 'compact primary' | 'danger' | 'compact danger' | 'danger-fill' | 'link' | 'ghost';

export function Button({ kind = '', icon, children, onClick, disabled, title, testId, type = 'button', autoFocus, expanded }: {
  kind?: ButtonKind; icon?: IconName; children?: ReactNode; onClick?: () => void; disabled?: boolean; title?: string; testId?: string;
  type?: 'button' | 'submit'; autoFocus?: boolean; expanded?: boolean;
}) {
  return (
    <button type={type} className={'btn ' + kind + (children ? '' : ' icon')} onClick={onClick} disabled={disabled} title={title} aria-label={children ? undefined : title}
      data-testid={testId} autoFocus={autoFocus} aria-expanded={expanded}>
      {icon && <Icon name={icon} size={kind.includes('compact') ? 14 : 16} />}
      {children}
    </button>
  );
}

export type PillKind = '' | 'ok' | 'warn' | 'err' | 'info';

export function Pill({ kind = '', children, testId }: { kind?: PillKind; children: ReactNode; testId?: string }) {
  return <span className={'pill ' + kind} data-testid={testId}>{children}</span>;
}

export function Banner({ kind = 'err', title, message, children, onDismiss, testId, icon }: {
  kind?: 'err' | 'warn' | 'info'; title: ReactNode; message?: ReactNode; children?: ReactNode; onDismiss?: () => void; testId?: string; icon?: IconName;
}) {
  const color = kind === 'info' ? 'var(--accent)' : kind === 'warn' ? 'var(--warning)' : 'var(--error)';
  return (
    <div className={'banner ' + kind} role={kind === 'info' ? 'status' : 'alert'} data-testid={testId}>
      <Icon name={icon ?? (kind === 'info' ? 'info' : 'alert')} size={22} color={color} />
      <div className="grow">
        <div className="t">{title}</div>
        {message && <div className="s">{message}</div>}
        {children && <div className="actions">{children}</div>}
      </div>
      {onDismiss && <button type="button" className="close-x" onClick={onDismiss} title={t('Common.Close')} aria-label={t('Common.Close')}><Icon name="close" size={14} /></button>}
    </div>
  );
}

/** A project's cover: its image (183 A, D254), read again when its key changes, or its initials while it has none or it cannot be read. */
export function Cover({ name, size = 'sm', project }: { name: string; size?: 'sm' | 'md' | 'lg'; project?: { id: string; cover: string | null } }) {
  const source = project?.cover ? `/api/projects/${project.id}/cover?v=${encodeURIComponent(project.cover)}` : null;
  const [failed, setFailed] = useState<string | null>(null);
  if (source !== null && failed !== source) return (
    <div className={`cover ${size} pictured`} aria-hidden="true"><img src={source} alt="" draggable={false} onError={() => setFailed(source)} data-testid="CoverImage" /></div>
  );
  return <div className={`cover ${size} ${coverClass(name)}`} aria-hidden="true">{initials(name)}</div>;
}

export function Bar({ value, kind = '' }: { value: number; kind?: '' | 'ok' | 'err' }) {
  return <div className={'bar ' + kind} role="progressbar" aria-valuemin={0} aria-valuemax={100} aria-valuenow={Math.round(value)}><i style={{ width: `${Math.max(0, Math.min(100, value))}%` }} /></div>;
}

export function ErrorText({ message, testId }: { message: string | null | undefined; testId?: string }) {
  if (!message) return null;
  return <div className="error-text" role="alert" data-testid={testId}>{message}</div>;
}

// The open dialogs, innermost last: only the innermost answers Escape (the folder browser opens over another dialog).
const openDialogs: object[] = [];

/** A dialog over the darkened page: Escape and the × close it (unless busy), and focus starts inside it. */
export function Dialog({ children, onClose, width = 760, busy = false, testId, label }: {
  children: ReactNode; onClose: () => void; width?: number; busy?: boolean; testId?: string; label: string;
}) {
  const box = useRef<HTMLDivElement>(null);
  const self = useRef({});
  useEffect(() => {
    const me = self.current;
    openDialogs.push(me);
    const previous = document.activeElement as HTMLElement | null;
    const first = box.current?.querySelector<HTMLElement>('[autofocus], input, select, button:not(.close-x)');
    first?.focus();
    return () => {
      openDialogs.splice(openDialogs.indexOf(me), 1);
      previous?.focus?.();
      // What was done may take away the button that opened it (the bar that deletes the rejected clips): the page's list, then, not the top of the page.
      setTimeout(() => { if (document.activeElement === document.body) document.querySelector<HTMLElement>('[data-focus-back]')?.focus({ preventScroll: true }); }, 0);
    };
  }, []);
  useEffect(() => {
    const key = (e: KeyboardEvent) => {
      if (e.key !== 'Escape' || openDialogs[openDialogs.length - 1] !== self.current) return;
      // Firefox's own Escape could stop the page's live connection (L3.2), also while the dialog is busy (review of L3.3).
      e.preventDefault();
      if (!busy) onClose();
    };
    window.addEventListener('keydown', key);
    return () => window.removeEventListener('keydown', key);
  }, [busy, onClose]);
  return (
    <div className="scrim" onMouseDown={e => { if (e.target === e.currentTarget && !busy) onClose(); }}>
      <div className="dialog" role="dialog" aria-modal="true" aria-label={label} ref={box} style={{ width }} data-testid={testId}>
        <div className="dialog-body">{children}</div>
      </div>
    </div>
  );
}

export function DialogHead({ eyebrow, title, onClose, busy }: { eyebrow?: string; title: string; onClose: () => void; busy?: boolean }) {
  return (
    <div className="dialog-head">
      <div>
        {eyebrow && <div className="eyebrow accent">{eyebrow}</div>}
        <div className="dialog-title">{title}</div>
      </div>
      <button type="button" className="close-x" onClick={onClose} disabled={busy} title={t('Common.Close')} aria-label={t('Common.Close')}><Icon name="close" size={18} /></button>
    </div>
  );
}
