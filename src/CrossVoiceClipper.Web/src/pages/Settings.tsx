// L3.1: global settings, as the Desktop's SettingsView and SettingsViewModel (screen 15 B with S2's «Procesado» group, 35 B), with
// the groups D151 chose for the browser: General (language), Procesado (noise reduction, the five-step voice strictness scale with
// «Personalizar», the clip duration) and Biblioteca (the folder with «Cambiar…», the space with «Abrir en el Explorador»). L3.6 adds the
// export folder to Biblioteca (S8, D117, sheet 83 case 7, D166), chosen in Clipper's folder window. L3.7 (D170) adds S10's «Ayuda» group
// with «Diagnóstico», today's errors and «Ver diagnóstico», which shows «Incidencias»; the licenses come with S11 (D151). N2 (161 A, D212)
// adds «Composición automática» after noise reduction; turning it on the first time shows «Antes de componer frases» once (160, D213).
import { useCallback, useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { Button, ErrorText } from '../components';
import { bytes } from '../display';
import {
  ErrorCodes, HostEventKinds, ProcessingLimits, VoiceStrictnessSteps, type ExportFolderDto, type LibraryDto, type ProcessingSettingsDto,
} from '../generated/contracts';
import { FolderBrowser } from '../files/FolderBrowser';
import { errorHelp, errorTitle, plural, setLanguage, t, tf, useLanguage, type Language } from '../i18n';
import { Icon } from '../icons';
import { useModels } from '../models/state';
import { echoMissing } from '../models/view';
import { useConnection, useHostEvents } from '../live';
import { ChangeLibraryDialog } from './ChangeLibraryDialog';
import { LicensesDialog } from '../licenses/LicensesDialog';
import { todayStart } from '../issues/text';
import { LanguagePicker, TranslatedLine } from '../languages';
import { ComposerNoticeDialog } from '../composer/NoticeDialog';

type Step = (typeof VoiceStrictnessSteps)[number];

const StepKeys: Record<string, string> = {
  veryLenient: 'Settings.Voices.VeryLenient', lenient: 'Settings.Voices.Lenient', normal: 'Settings.Voices.Normal',
  strict: 'Settings.Voices.Strict', veryStrict: 'Settings.Voices.VeryStrict',
};

const defaults: ProcessingSettingsDto = {
  noiseReduction: ProcessingLimits.DefaultNoiseReduction, voiceMinSimilarity: ProcessingLimits.DefaultMinSimilarity,
  voiceMargin: ProcessingLimits.DefaultMargin, clipMaxSeconds: ProcessingLimits.DefaultClipMaxSeconds,
  composition: ProcessingLimits.DefaultComposition, composerNoticeSeen: false, compositionPerCategory: ProcessingLimits.DefaultCompositionPerCategory,
  levelVolume: ProcessingLimits.DefaultLevelVolume, evenTone: ProcessingLimits.DefaultEvenTone, removeEcho: ProcessingLimits.DefaultRemoveEcho,
};

/** The step whose two values match, or null for custom values (VoiceStrictness.Match). */
function match(p: ProcessingSettingsDto): Step | null {
  return VoiceStrictnessSteps.find(s => Math.abs(s.minSimilarity - p.voiceMinSimilarity) < 0.0005 && Math.abs(s.margin - p.voiceMargin) < 0.0005) ?? null;
}

/** An answer that started before the notice was dismissed never shows it as unseen again (N2, D213). */
const keepSeen = (value: ProcessingSettingsDto, shown: ProcessingSettingsDto): ProcessingSettingsDto =>
  shown.composerNoticeSeen && !value.composerNoticeSeen ? { ...value, composerNoticeSeen: true } : value;

const same = (a: ProcessingSettingsDto, b: ProcessingSettingsDto) =>
  a.noiseReduction === b.noiseReduction && a.levelVolume === b.levelVolume && a.evenTone === b.evenTone && a.removeEcho === b.removeEcho && a.composition === b.composition && a.compositionPerCategory === b.compositionPerCategory && a.voiceMinSimilarity === b.voiceMinSimilarity && a.voiceMargin === b.voiceMargin && a.clipMaxSeconds === b.clipMaxSeconds;

export function Settings() {
  const language = useLanguage();
  const shell = useShell();
  const { generation } = useConnection();
  const echoWaits = echoMissing(useModels().dto);
  const [library, setLibrary] = useState<LibraryDto | null>(null);
  const [processing, setProcessingState] = useState<ProcessingSettingsDto>(defaults);
  const [customize, setCustomize] = useState(false);
  // Until the stored values arrive, Procesado takes no change: one would save the defaults over them (review of L3.1).
  const [loaded, setLoaded] = useState(false);
  const [changingLibrary, setChangingLibrary] = useState(false);
  const [licenses, setLicenses] = useState(false);
  const closeLicenses = useCallback(() => setLicenses(false), []);
  const [exportFolder, setExportFolder] = useState<ExportFolderDto | null>(null);
  const [pickingExport, setPickingExport] = useState(false);
  const [exportError, setExportError] = useState<string | null>(null);
  const [errorsToday, setErrorsToday] = useState(0);
  const [notice, setNotice] = useState(false);
  // D219: «Frases por categoría» as typed; a whole number of at least 3 is saved, anything else is refused at the field.
  const [perCategoryText, setPerCategoryText] = useState<string | null>(null);
  const current = useRef(processing);
  const changes = useRef(0);
  const timer = useRef<number | null>(null);

  const refresh = useCallback(async () => {
    try {
      setLibrary(await api.library());
      setExportFolder(await api.exportFolder());
      const seen = changes.current;
      const value = await api.processing();
      // A slider moved during the round trip keeps its value; its own save follows.
      if (timer.current === null && seen === changes.current) { const next = keepSeen(value, current.current); current.current = next; setProcessingState(next); }
      setLoaded(true);
    } catch (failure) {
      shell.showError(failure);
    }
  }, [shell]);

  useEffect(() => { void refresh(); }, [refresh, generation]);
  // S10: «● N errores hoy» next to «Diagnóstico», read again when something is recorded.
  const refreshErrors = useCallback(async () => {
    try { setErrorsToday(await api.diagnosticErrors(todayStart())); } catch { /* the line waits for the next event */ }
  }, []);
  useEffect(() => { void refreshErrors(); }, [refreshErrors, generation]);
  useHostEvents([HostEventKinds.DiagnosticsAdded], () => { void refreshErrors(); });
  useHostEvents([HostEventKinds.SettingsChanged, HostEventKinds.LibraryChanged, HostEventKinds.ProjectsChanged, HostEventKinds.ExportsChanged], () => { void refresh(); });
  useEffect(() => () => { if (timer.current !== null) { window.clearTimeout(timer.current); void api.setProcessing(current.current).catch(() => {}); } }, []);

  const save = async () => {
    timer.current = null;
    const seen = changes.current;
    try {
      const saved = await api.setProcessing(current.current);
      if (seen === changes.current) { const next = keepSeen(saved, current.current); current.current = next; setProcessingState(next); }
    } catch (failure) {
      shell.showError(failure);
    }
  };

  /** Every change shows at once and is saved after a 400 ms pause, as the Desktop's. */
  const change = (next: ProcessingSettingsDto) => {
    if (!loaded || same(next, current.current)) return;
    current.current = next;
    setProcessingState(next);
    changes.current++;
    if (timer.current !== null) window.clearTimeout(timer.current);
    timer.current = window.setTimeout(() => void save(), 400);
  };

  /** N2 (D213): turning automatic composition on shows the notice once; the switch stays on whether it is read or just closed. */
  const changeComposition = (on: boolean) => {
    change({ ...current.current, composition: on });
    if (on && !current.current.composerNoticeSeen) setNotice(true);
  };

  // Closed, the notice counts as seen at once, before the Host answers: turning composition off and on again quickly never shows it twice.
  const closeNotice = async () => {
    setNotice(false);
    current.current = { ...current.current, composerNoticeSeen: true };
    setProcessingState(value => ({ ...value, composerNoticeSeen: true }));
    try {
      await api.dismissComposerNotice();
    } catch (failure) {
      shell.showError(failure);
    }
  };

  const changePerCategory = (text: string) => {
    setPerCategoryText(text);
    const value = Number(text);
    if (/^\d+$/.test(text.trim()) && Number.isInteger(value) && value >= ProcessingLimits.CompositionPerCategoryLow) change({ ...current.current, compositionPerCategory: value });
  };
  const perCategoryShown = perCategoryText ?? String(processing.compositionPerCategory);
  const perCategoryRefused = perCategoryText !== null && !(/^\d+$/.test(perCategoryText.trim()) && Number(perCategoryText) >= ProcessingLimits.CompositionPerCategoryLow);

  const chooseLanguage = async (code: Language) => {
    try {
      await api.setLanguage(code);
      await setLanguage(code);
    } catch (failure) {
      shell.showError(failure);
    }
  };

  const reveal = async () => {
    if (!library?.root) return;
    try { await api.reveal(library.root); } catch (failure) { shell.showError(failure); }
  };

  /** S8 (D117): the export folder, for every project; what was exported stays where it is. */
  const changeExportFolder = async (path: string) => {
    setPickingExport(false);
    try {
      setExportFolder(await api.setExportFolder(path));
      setExportError(null);
    } catch (failure) {
      if (failure instanceof ApiError) setExportError(errorTitle(failure.code, failure.args) + '. ' + errorHelp(failure.code, failure.args));
      else shell.showError(failure);
    }
  };

  /** A folder not created yet (the default one before the first export) opens nothing; the Desktop disables the button then, but the
   * browser does not know whether the folder exists until it asks. */
  const revealExport = async () => {
    if (!exportFolder) return;
    try { await api.reveal(exportFolder.folder); } catch (failure) {
      if (!(failure instanceof ApiError && failure.code === ErrorCodes.FilesNotFound)) shell.showError(failure);
    }
  };

  const similarity = Math.round(processing.voiceMinSimilarity * 100);
  const margin = Math.round(processing.voiceMargin * 100);
  const step = match(processing);
  const summary = tf('Settings.Voices.Summary', { step: step ? t(StepKeys[step.key]!) : t('Settings.Voices.Custom'), similarity, margin });
  const unavailable = library !== null && library.configured && !library.available;
  const spaceText = unavailable ? errorTitle(ErrorCodes.LibraryRootUnavailable) : tf('Settings.Space.Text', {
    projects: plural('Common.Projects', library?.projectCount ?? 0), used: bytes(library?.usedBytes ?? 0), drive: library?.driveName ?? '', free: bytes(library?.freeBytes),
  });
  return (
    <div className="page" style={{ overflow: 'auto' }} data-testid="SettingsPage">
      <div className="eyebrow">{t('Settings.Eyebrow')}</div>
      <h1 className="page-title">{t('Settings.Title')}</h1>
      <p className="subtitle">{t('Settings.Subtitle')}</p>
      <div style={{ width: 980, maxWidth: '100%', marginTop: 6 }}>
        <div className="group-title settings">{t('Settings.Group.General')}</div>
        <div className="panel settings-panel">
          <div className="setting-row">
            <Icon name="globe" size={20} color="var(--accent)" />
            <div><div className="strong">{t('Settings.Language.Title')}</div><div className="small secondary" style={{ marginTop: 3 }}>{t('Settings.Language.Text')}</div></div>
            {/* I1 (229 A): Overlay's list with a search, and the line of a language a model translated. */}
            <div style={{ width: 400 }}>
              <LanguagePicker value={language} onChange={code => void chooseLanguage(code)} testId="SettingsLanguage" />
              <TranslatedLine value={language} />
            </div>
          </div>
        </div>

        <div className="group-title settings">{t('Settings.Group.Processing')}</div>
        <fieldset className="panel settings-panel plain" disabled={!loaded} aria-busy={!loaded} data-testid="SettingsProcessing">
          <div className="setting-row">
            <Icon name="volume" size={20} color="var(--accent)" />
            <div><div className="strong">{t('Settings.Noise.Title')}</div><div className="small secondary" style={{ marginTop: 3 }}>{t('Settings.Noise.Text')}</div></div>
            <label className="toggle-row">
              <input type="checkbox" checked={processing.noiseReduction} onChange={e => change({ ...current.current, noiseReduction: e.target.checked })} data-testid="SettingsNoiseReduction" />
              <span className="track" aria-hidden="true" />
              <span>{t(processing.noiseReduction ? 'Settings.Noise.On' : 'Settings.Noise.Off')}</span>
            </label>
          </div>
          <div className="divider" style={{ margin: 0 }} />
          {/* D251 (180 A1): one loudness for the clips, next to noise reduction and on by default. */}
          <div className="setting-row">
            <Icon name="level" size={20} color="var(--accent)" />
            <div><div className="strong">{t('Settings.Level.Title')}</div><div className="small secondary" style={{ marginTop: 3 }}>{t('Settings.Level.Text')}</div></div>
            <label className="toggle-row">
              <input type="checkbox" checked={processing.levelVolume} onChange={e => change({ ...current.current, levelVolume: e.target.checked })} data-testid="SettingsLevelVolume" />
              <span className="track" aria-hidden="true" />
              <span>{t(processing.levelVolume ? 'Settings.Level.On' : 'Settings.Level.Off')}</span>
            </label>
          </div>
          <div className="divider" style={{ margin: 0 }} />
          {/* D316: one tone for a character's clips, next to their volume and off by default. */}
          <div className="setting-row">
            <Icon name="tone" size={20} color="var(--accent)" />
            <div><div className="strong">{t('Settings.Tone.Title')}</div><div className="small secondary" style={{ marginTop: 3 }}>{t('Settings.Tone.Text')}</div></div>
            <label className="toggle-row">
              <input type="checkbox" checked={processing.evenTone} onChange={e => change({ ...current.current, evenTone: e.target.checked })} data-testid="SettingsEvenTone" />
              <span className="track" aria-hidden="true" />
              <span>{t(processing.evenTone ? 'Settings.Level.On' : 'Settings.Level.Off')}</span>
            </label>
          </div>
          <div className="divider" style={{ margin: 0 }} />
          {/* D318: the room's echo, next to the tone and off by default; a note while its model is not on the PC. */}
          <div className="setting-row">
            <Icon name="echo" size={20} color="var(--accent)" />
            <div>
              <div className="strong">{t('Settings.Echo.Title')}</div>
              <div className="small secondary" style={{ marginTop: 3 }}>{t('Settings.Echo.Text')}</div>
              {echoWaits && <div className="small" style={{ marginTop: 3, color: 'var(--warning)' }} data-testid="SettingsEchoWaiting">{t('Settings.Echo.Waiting')}</div>}
            </div>
            <label className="toggle-row">
              <input type="checkbox" checked={processing.removeEcho} onChange={e => change({ ...current.current, removeEcho: e.target.checked })} data-testid="SettingsRemoveEcho" />
              <span className="track" aria-hidden="true" />
              <span>{t(processing.removeEcho ? 'Settings.Level.On' : 'Settings.Level.Off')}</span>
            </label>
          </div>
          <div className="divider" style={{ margin: 0 }} />
          <div className="setting-row">
            <Icon name="grid" size={20} color="var(--accent)" />
            <div><div className="strong">{t('Settings.Composition.Title')}</div><div className="small secondary" style={{ marginTop: 3 }}>{t('Settings.Composition.Text')}</div></div>
            <label className="toggle-row">
              <input type="checkbox" checked={processing.composition} onChange={e => changeComposition(e.target.checked)} data-testid="SettingsComposition" />
              <span className="track" aria-hidden="true" />
              <span>{t(processing.composition ? 'Settings.Composition.On' : 'Settings.Composition.Off')}</span>
            </label>
          </div>
          <div className="divider" style={{ margin: 0 }} />
          {/* N2: «Frases por categoría» only counts with automatic composition on; off, it is dimmed and says so. */}
          <div className={'setting-row' + (processing.composition ? '' : ' off')} data-testid="SettingsPerCategoryRow">
            <Icon name="tag" size={20} color={processing.composition ? 'var(--accent)' : 'var(--disabled)'} />
            <div><div className="strong">{t('Settings.CompositionPerCategory.Title')}</div>
              <div className="small secondary" style={{ marginTop: 3 }}>{t('Settings.CompositionPerCategory.Text')}</div>
              {!processing.composition && <div className="small setting-note" style={{ marginTop: 3 }} data-testid="SettingsPerCategoryOff">{t('Settings.CompositionPerCategory.Off')}</div>}
              <ErrorText message={perCategoryRefused ? errorTitle(ErrorCodes.SettingsOutOfRange) + '. ' + errorHelp(ErrorCodes.SettingsOutOfRange) : null} testId="SettingsPerCategoryError" /></div>
            <input type="number" className="field" style={{ width: 120 }} min={ProcessingLimits.CompositionPerCategoryLow} step={1} value={perCategoryShown}
              onChange={e => changePerCategory(e.target.value)} onBlur={() => { if (!perCategoryRefused) setPerCategoryText(null); }}
              aria-label={t('Settings.CompositionPerCategory.Title')} aria-invalid={perCategoryRefused} disabled={!processing.composition} data-testid="SettingsPerCategory" />
          </div>
          <div className="divider" style={{ margin: 0 }} />
          <div className="setting-row wide" style={{ alignItems: 'flex-start' }}>
            <Icon name="voice" size={20} color="var(--accent)" />
            <div style={{ paddingInlineEnd: 24 }}><div className="strong">{t('Settings.Voices.Title')}</div><div className="small secondary" style={{ marginTop: 3 }}>{t('Settings.Voices.Text')}</div></div>
            <div>
              <div className="scale" role="radiogroup" aria-label={t('Settings.Voices.Title')} data-testid="SettingsStrictness">
                {VoiceStrictnessSteps.map(s => (
                  <button type="button" key={s.key} role="radio" aria-checked={step === s} className={step === s ? 'on' : ''} data-testid={'Strictness_' + s.key}
                    onClick={() => change({ ...current.current, voiceMinSimilarity: s.minSimilarity, voiceMargin: s.margin })}>{t(StepKeys[s.key]!)}</button>
                ))}
              </div>
              <div className="small muted" style={{ textAlign: 'end', marginBlock: '6px 0', marginInline: '0 6px' }}>
                <span data-testid="StrictnessSummary">{summary}</span> · <button type="button" className="btn link" style={{ fontSize: 12 }} onClick={() => setCustomize(c => !c)} data-testid="SettingsCustomize">{t('Settings.Voices.Customize')}</button>
              </div>
              {customize && (
                <div className="slider-grid" data-testid="SettingsVoiceValues">
                  <span className="small secondary">{t('Settings.Voices.Similarity')}</span>
                  <input type="range" min={Math.round(ProcessingLimits.MinSimilarityLow * 100)} max={Math.round(ProcessingLimits.MinSimilarityHigh * 100)} step={1} value={similarity}
                    onChange={e => change({ ...current.current, voiceMinSimilarity: Number(e.target.value) / 100 })} aria-label={t('Settings.Voices.Similarity')} data-testid="SettingsSimilarity" />
                  <span style={{ textAlign: 'end', fontSize: 13 }}>{tf('Settings.Voices.Percent', { n: similarity })}</span>
                  <span className="small secondary">{t('Settings.Voices.Margin')}</span>
                  <input type="range" min={Math.round(ProcessingLimits.MarginLow * 100)} max={Math.round(ProcessingLimits.MarginHigh * 100)} step={1} value={margin}
                    onChange={e => change({ ...current.current, voiceMargin: Number(e.target.value) / 100 })} aria-label={t('Settings.Voices.Margin')} data-testid="SettingsMargin" />
                  <span style={{ textAlign: 'end', fontSize: 13 }}>{tf('Settings.Voices.Percent', { n: margin })}</span>
                </div>
              )}
            </div>
          </div>
          <div className="divider" style={{ margin: 0 }} />
          <div className="setting-row wide">
            <Icon name="clock" size={20} color="var(--accent)" />
            <div style={{ paddingInlineEnd: 24 }}><div className="strong">{t('Settings.Clips.Title')}</div><div className="small secondary" style={{ marginTop: 3 }}>{t('Settings.Clips.Text')}</div></div>
            <div style={{ paddingInlineEnd: 6 }}>
              <div className="spread small">
                <span className="secondary">{tf('Settings.Clips.Seconds', { n: ProcessingLimits.ClipSecondsLow })}</span>
                <span className="strong" style={{ fontSize: 14 }} data-testid="SettingsClipSecondsText">{tf('Settings.Clips.Seconds', { n: processing.clipMaxSeconds })}</span>
                <span className="secondary">{tf('Settings.Clips.Seconds', { n: ProcessingLimits.ClipSecondsHigh })}</span>
              </div>
              <input type="range" style={{ width: '100%', marginTop: 4 }} min={ProcessingLimits.ClipSecondsLow} max={ProcessingLimits.ClipSecondsHigh} step={1} value={processing.clipMaxSeconds}
                onChange={e => change({ ...current.current, clipMaxSeconds: Number(e.target.value) })} aria-label={t('Settings.Clips.Title')} data-testid="SettingsClipSeconds" />
            </div>
          </div>
        </fieldset>

        <div className="group-title settings">{t('Settings.Group.Library')}</div>
        <div className="panel settings-panel">
          <div className="setting-row">
            <Icon name="folder" size={20} color="var(--accent)" />
            <div style={{ minWidth: 0 }}><div className="strong">{t('Settings.Library.Title')}</div>
              <div className="small secondary" style={{ marginTop: 3, wordBreak: 'break-all' }} data-testid="SettingsLibraryPath">{library?.root ?? ''}</div></div>
            <Button icon="folder" onClick={() => setChangingLibrary(true)} testId="ChangeLibrary">{t('Settings.Library.Change')}</Button>
          </div>
          <div className="divider" style={{ margin: 0 }} />
          <div className="setting-row">
            <Icon name="drive" size={20} color="var(--accent)" />
            <div><div className="strong">{t('Settings.Space.Title')}</div><div className="small secondary" style={{ marginTop: 3 }} data-testid="SettingsSpace">{spaceText}</div></div>
            <Button icon="external" onClick={() => void reveal()} disabled={unavailable} testId="OpenLibraryFolder">{t(shell.platform === 'linux' ? 'Common.OpenInFileManager' : 'Common.OpenInExplorer')}</Button>
          </div>
          <div className="divider" style={{ margin: 0 }} />
          <div className="setting-row">
            <Icon name="export" size={20} color="var(--accent)" />
            <div style={{ minWidth: 0 }}><div className="strong">{t('Settings.Exports.Title')}</div>
              <div className="small secondary" style={{ marginTop: 3, wordBreak: 'break-all' }} data-testid="SettingsExportFolder">{exportFolder?.folder ?? ''}</div>
              <div className="small muted" style={{ marginTop: 2 }}>{t(exportFolder?.isDefault ? 'Settings.Exports.Default' : 'Settings.Exports.Text')}</div>
              <ErrorText message={exportError} testId="SettingsExportError" /></div>
            <div className="row">
              <Button icon="external" onClick={() => void revealExport()} disabled={!exportFolder} testId="OpenExportFolder">{t(shell.platform === 'linux' ? 'Common.OpenInFileManager' : 'Common.OpenInExplorer')}</Button>
              <Button icon="folder" onClick={() => setPickingExport(true)} disabled={!exportFolder} testId="ChangeExportFolder">{t('Settings.Exports.Change')}</Button>
            </div>
          </div>
        </div>

        <div className="group-title settings">{t('Settings.Group.Help')}</div>
        <div className="panel settings-panel">
          <div className="setting-row">
            <Icon name="report" size={20} color="var(--accent)" />
            <div><div className="strong">{t('Settings.Diagnostics.Title')}</div>
              <div className="small secondary" style={{ marginTop: 3 }}>{t('Settings.Diagnostics.Text')}
                {errorsToday > 0 && <span style={{ color: 'var(--warning)' }} data-testid="SettingsErrorsToday"> {plural('Settings.Diagnostics.Errors', errorsToday)}</span>}</div></div>
            <Button icon="arrow" onClick={shell.showIssues} testId="OpenDiagnostics">{t('Settings.Diagnostics.Open')}</Button>
          </div>
          {/* S11.1 (112 A, D176): the licenses, which D151 and D170 left for S11. */}
          <div className="setting-row">
            <Icon name="info" size={20} color="var(--accent)" />
            <div><div className="strong">{t('Settings.Licenses.Title')}</div>
              <div className="small secondary" style={{ marginTop: 3 }}>{t('Settings.Licenses.Text')}</div></div>
            <Button kind="link" onClick={() => setLicenses(true)} testId="OpenLicenses">{t('Settings.Licenses.Open')}</Button>
          </div>
        </div>
      </div>
      {pickingExport && exportFolder && (
        <FolderBrowser title={t('Export.Folder.Pick')} initial={exportFolder.folder} action={t('Web.Files.Choose')}
          onChoose={path => void changeExportFolder(path)} onClose={() => setPickingExport(false)} testId="ExportFolderBrowser" />
      )}
      {licenses && <LicensesDialog onClose={closeLicenses} />}
      {notice && <ComposerNoticeDialog onClose={() => void closeNotice()} />}
      {changingLibrary && <ChangeLibraryDialog onClose={() => setChangingLibrary(false)} onDone={() => { setChangingLibrary(false); void refresh(); }} />}
    </div>
  );
}

