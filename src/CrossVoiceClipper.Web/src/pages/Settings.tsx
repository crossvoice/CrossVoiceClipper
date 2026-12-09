// L3.1: global settings, as the Desktop's SettingsView and SettingsViewModel (screen 15 B with S2's «Procesado» group, 35 B), with
// the groups D151 chose for the browser: General (language), Procesado (noise reduction, the five-step voice strictness scale with
// «Personalizar», the clip duration) and Biblioteca (the folder with «Cambiar…», the space with «Abrir en el Explorador»). L3.6 adds the
// export folder to Biblioteca (S8, D117, sheet 83 case 7, D166), chosen in Clipper's folder window. L3.7 (D170) adds S10's «Ayuda» group
// with «Diagnóstico», today's errors and «Ver diagnóstico», which shows «Incidencias»; the licenses come with S11 (D151).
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
import { useConnection, useHostEvents } from '../live';
import { ChangeLibraryDialog } from './ChangeLibraryDialog';
import { LicensesDialog } from '../licenses/LicensesDialog';
import { todayStart } from '../issues/text';
import { Languages } from './FirstStart';

type Step = (typeof VoiceStrictnessSteps)[number];

const StepKeys: Record<string, string> = {
  veryLenient: 'Settings.Voices.VeryLenient', lenient: 'Settings.Voices.Lenient', normal: 'Settings.Voices.Normal',
  strict: 'Settings.Voices.Strict', veryStrict: 'Settings.Voices.VeryStrict',
};

const defaults: ProcessingSettingsDto = {
  noiseReduction: ProcessingLimits.DefaultNoiseReduction, voiceMinSimilarity: ProcessingLimits.DefaultMinSimilarity,
  voiceMargin: ProcessingLimits.DefaultMargin, clipMaxSeconds: ProcessingLimits.DefaultClipMaxSeconds,
};

/** The step whose two values match, or null for custom values (VoiceStrictness.Match). */
function match(p: ProcessingSettingsDto): Step | null {
  return VoiceStrictnessSteps.find(s => Math.abs(s.minSimilarity - p.voiceMinSimilarity) < 0.0005 && Math.abs(s.margin - p.voiceMargin) < 0.0005) ?? null;
}

const same = (a: ProcessingSettingsDto, b: ProcessingSettingsDto) =>
  a.noiseReduction === b.noiseReduction && a.voiceMinSimilarity === b.voiceMinSimilarity && a.voiceMargin === b.voiceMargin && a.clipMaxSeconds === b.clipMaxSeconds;

export function Settings() {
  const language = useLanguage();
  const shell = useShell();
  const { generation } = useConnection();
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
      if (timer.current === null && seen === changes.current) { current.current = value; setProcessingState(value); }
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
      if (seen === changes.current) { current.current = saved; setProcessingState(saved); }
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

  const chooseLanguage = async (code: Language) => {
    try {
      await api.setLanguage(code);
      setLanguage(code);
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
  const flag = Languages.find(l => l.code === language)?.flag ?? 'gb';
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
            <div className="lang" style={{ width: 240 }}>
              <img src={`/flags/${flag}.png`} alt="" />
              <select className="field" value={language} onChange={e => void chooseLanguage(e.target.value as Language)} aria-label={t('Settings.Language.Title')} data-testid="SettingsLanguage">
                {Languages.map(l => <option key={l.code} value={l.code}>{l.name}</option>)}
              </select>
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
          <div className="setting-row wide" style={{ alignItems: 'flex-start' }}>
            <Icon name="voice" size={20} color="var(--accent)" />
            <div style={{ paddingRight: 24 }}><div className="strong">{t('Settings.Voices.Title')}</div><div className="small secondary" style={{ marginTop: 3 }}>{t('Settings.Voices.Text')}</div></div>
            <div>
              <div className="scale" role="radiogroup" aria-label={t('Settings.Voices.Title')} data-testid="SettingsStrictness">
                {VoiceStrictnessSteps.map(s => (
                  <button type="button" key={s.key} role="radio" aria-checked={step === s} className={step === s ? 'on' : ''} data-testid={'Strictness_' + s.key}
                    onClick={() => change({ ...current.current, voiceMinSimilarity: s.minSimilarity, voiceMargin: s.margin })}>{t(StepKeys[s.key]!)}</button>
                ))}
              </div>
              <div className="small muted" style={{ textAlign: 'right', margin: '6px 6px 0 0' }}>
                <span data-testid="StrictnessSummary">{summary}</span> · <button type="button" className="btn link" style={{ fontSize: 12 }} onClick={() => setCustomize(c => !c)} data-testid="SettingsCustomize">{t('Settings.Voices.Customize')}</button>
              </div>
              {customize && (
                <div className="slider-grid" data-testid="SettingsVoiceValues">
                  <span className="small secondary">{t('Settings.Voices.Similarity')}</span>
                  <input type="range" min={Math.round(ProcessingLimits.MinSimilarityLow * 100)} max={Math.round(ProcessingLimits.MinSimilarityHigh * 100)} step={1} value={similarity}
                    onChange={e => change({ ...current.current, voiceMinSimilarity: Number(e.target.value) / 100 })} aria-label={t('Settings.Voices.Similarity')} data-testid="SettingsSimilarity" />
                  <span style={{ textAlign: 'right', fontSize: 13 }}>{tf('Settings.Voices.Percent', { n: similarity })}</span>
                  <span className="small secondary">{t('Settings.Voices.Margin')}</span>
                  <input type="range" min={Math.round(ProcessingLimits.MarginLow * 100)} max={Math.round(ProcessingLimits.MarginHigh * 100)} step={1} value={margin}
                    onChange={e => change({ ...current.current, voiceMargin: Number(e.target.value) / 100 })} aria-label={t('Settings.Voices.Margin')} data-testid="SettingsMargin" />
                  <span style={{ textAlign: 'right', fontSize: 13 }}>{tf('Settings.Voices.Percent', { n: margin })}</span>
                </div>
              )}
            </div>
          </div>
          <div className="divider" style={{ margin: 0 }} />
          <div className="setting-row wide">
            <Icon name="clock" size={20} color="var(--accent)" />
            <div style={{ paddingRight: 24 }}><div className="strong">{t('Settings.Clips.Title')}</div><div className="small secondary" style={{ marginTop: 3 }}>{t('Settings.Clips.Text')}</div></div>
            <div style={{ paddingRight: 6 }}>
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
      {changingLibrary && <ChangeLibraryDialog onClose={() => setChangingLibrary(false)} onDone={() => { setChangingLibrary(false); void refresh(); }} />}
    </div>
  );
}

