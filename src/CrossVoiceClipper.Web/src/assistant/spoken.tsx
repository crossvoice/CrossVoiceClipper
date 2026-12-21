// What the parts of an answer share: the language it is said in, and leaving the conversation where it is.
import { createContext, useContext, type ReactNode } from 'react';
import { inLanguage, type Language } from '../i18n';

/** D262: a question is answered in the language it was written in, cards included; the panel around it stays in the interface's. */
export const Spoken = createContext<Language | null>(null);

export function spoken<P extends object>(part: (props: P) => ReactNode): (props: P) => ReactNode {
  return function SpokenPart(props: P) {
    const language = useContext(Spoken);
    return language === null ? part(props) : inLanguage(language, () => part(props));
  };
}

/** Unfolding something (a section of the guide, a row of a draft) is to read it from its start: the conversation stays where it is. */
export const Stay = createContext<() => void>(() => {});
