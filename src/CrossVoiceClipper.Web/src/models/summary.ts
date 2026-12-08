// The models' state the shell and Projects show (22 B2): whether the download runs, its percentage for the sidebar and the
// footer, and the Projects note's title, from the shared models store (the Desktop's ModelsState: Downloading, NavPercentText,
// NavTooltip, FooterStatus and ProjectsNoteTitle).
import { useLanguage } from '../i18n';
import { useModels } from './state';
import { buildRows, progress } from './view';

export type ModelsSummary = {
  downloading: boolean;
  percent: number;
  navPercentText: string;
  navTooltip: string | null;
  footerStatus: string | null;
  projectsNoteTitle: string;
};

export function useModelsSummary(): ModelsSummary {
  useLanguage();
  const snapshot = useModels();
  const shown = progress(snapshot, snapshot.dto ? buildRows(snapshot.dto, snapshot.done).rows : []);
  return {
    downloading: shown.downloading,
    percent: shown.percent,
    navPercentText: shown.navPercentText,
    navTooltip: shown.navTooltip,
    footerStatus: shown.footerStatus,
    projectsNoteTitle: shown.projectsNoteTitle,
  };
}
