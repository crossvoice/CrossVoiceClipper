// Screen 21 A: the global Models page, as the Desktop's ModelsView. The active model strip in its four states (21 states sheet),
// the language model cards with «Importar modelo…», the engine and the audio models included with this version, and the model
// folder; problems follow 23 A. S4 (54 B): the strip's graphics card becomes a list on a PC with more than one compatible card.
// Showing the page starts or resumes a download that is missing (D61), but leaves a problem to its «Reintentar». M1 (D247): a card's amber
// note when the model does not fit whole on the card (172 A) or this PC has too little system memory for it (174 B, which takes the
// other's place), «Sugerido para este PC», each catalog model's own description, and a model downloading to become active.
import { useEffect, useState } from 'react';
import { api, ApiError } from '../api';
import { useShell } from '../App';
import { Button, ErrorText, Pill } from '../components';
import { FolderBrowser } from '../files/FolderBrowser';
import { ErrorCodes, type LlmDto } from '../generated/contracts';
import { t, tf, useLanguage } from '../i18n';
import { Icon } from '../icons';
import { BusyBar, ModelNote, ModelsBanner, RemoveModelDialog, ToneBar, toneColor } from '../models/parts';
import {
  activateLlm, chooseExtraMemory, chooseGpu, chooseWebRequests, importLlm, loadLlm, refreshModels, releaseLlm, retryModels, startModelsIfNeeded, useModels, type Report,
} from '../models/state';
import { modelsView, type CardView, type ModelsView, type RowView, type StripView } from '../models/view';

const GgufOnly = ['gguf'];

export function ModelsPage() {
  useLanguage();
  const shell = useShell();
  const view = modelsView(useModels());
  const [removing, setRemoving] = useState(null as LlmDto | null);
  const [picking, setPicking] = useState(false);
  const report: Report = shell.showError;

  useEffect(() => { void startModelsIfNeeded(false, report); }, [report]);

  const reveal = async () => {
    if (!view.storageFolder) return;
    try {
      await api.reveal(view.storageFolder);
    } catch (error) {
      // A folder that is not there yet opens nothing, as on the desktop.
      if (!(error instanceof ApiError && error.code === ErrorCodes.FilesNotFound)) report(error);
    }
  };

  return (
    <div className="md-page" data-testid="ModelsPage">
      <div className="eyebrow">{t('Models.Eyebrow')}</div>
      <h1 className="page-title">{t('Models.Title')}</h1>
      <p className="subtitle">{t('Models.Subtitle')}</p>

      {view.banner && <div style={{ marginTop: 20 }}><ModelsBanner banner={view.banner} busy={view.busy} /></div>}

      {view.strip && <ActiveStrip view={view} strip={view.strip} report={report} />}

      <div className="spread md-section-head">
        <h2 className="section-title">{t('Models.Llm.Title')}</h2>
        <span className="small secondary">{t('Models.Llm.Hint')}</span>
      </div>
      <div className="md-cards" data-testid="LlmCards">
        {view.cards.map(card => <LlmCard key={card.id} card={card} view={view} report={report} onRemove={setRemoving} />)}
        {/* The «Importar modelo…» tile closes the grid once the models are known, as on the desktop. */}
        {view.loaded && (
          <div className="md-import" data-testid="ImportTile">
            <div className="row">
              <Icon name="filePlus" size={22} color="var(--secondary)" />
              <span className="subhead md-17">{t('Models.Import.Title')}</span>
            </div>
            <div className="small secondary" style={{ marginTop: 9 }}>{t('Models.Import.Text')}</div>
            <div style={{ marginTop: 12 }}>
              <Button kind="compact" icon="filePlus" onClick={() => setPicking(true)} disabled={view.importing} testId="ImportModel">
                {view.importing ? t('Models.Import.Busy') : t('Models.Import.Action')}
              </Button>
            </div>
            {view.importing && (
              <div style={{ marginTop: 10 }}>
                <BusyBar width={260} />
                <div className="small muted" style={{ marginTop: 6 }}>{t('Models.Import.BusyText')}</div>
              </div>
            )}
            {view.importError && <div style={{ marginTop: 10 }}><ErrorText message={view.importError} testId="ImportModelError" /></div>}
          </div>
        )}
      </div>

      <div className="panel md-included">
        <div className="spread" style={{ alignItems: 'flex-start' }}>
          <div className="grow" style={{ marginInlineEnd: 4 }}>
            <div className="subhead md-17">{t('Models.Included.Title')}</div>
            <div className="small secondary" style={{ marginTop: 2 }}>{t('Models.Included.Text')}</div>
          </div>
          <Pill kind={view.includedAllVerified ? 'ok' : ''} testId="IncludedState">{view.includedText}</Pill>
        </div>
        <div className="md-tiles" data-testid="IncludedModels">
          {view.tiles.map(tile => <Tile key={tile.key} tile={tile} busy={view.busy} report={report} />)}
        </div>
        {view.showProgressLine && <div className="small secondary" style={{ marginTop: 12 }} data-testid="ModelsProgress">{view.progressLine}</div>}
      </div>

      <div className="panel tight md-storage">
        <Icon name="folder" color="var(--accent)" />
        <span className="small secondary nowrap">{t('Models.Storage.Label')}</span>
        <span className="ellipsis" style={{ fontSize: 13 }} title={view.storageFolder} data-testid="ModelsFolder">{view.storageFolder}</span>
        <span className="small secondary nowrap md-storage-text">{view.storageText}</span>
        <Button kind="compact" icon="external" onClick={reveal} testId="OpenModelsFolder">
          {shell.platform === 'linux' ? t('Common.OpenInFileManager') : t('Common.OpenInExplorer')}
        </Button>
      </div>

      {picking && (
        <FolderBrowser mode="file" extensions={GgufOnly} title={t('Models.Import.DialogTitle')} action={t('Models.Import.Choose')}
          onChoose={path => { setPicking(false); void importLlm(path, report); }} onClose={() => setPicking(false)} />
      )}
      {removing && (
        <RemoveModelDialog model={removing} onClose={() => setRemoving(null)} onDone={() => { setRemoving(null); void refreshModels(); }} />
      )}
    </div>
  );
}

/** The active model strip: its name, the graphics card (a list when there is more than one compatible card), the memory it
 * uses and the action of its state. */
function ActiveStrip({ view, strip, report }: { view: ModelsView; strip: StripView; report: Report }) {
  const load = () => { void loadLlm(report); };
  const release = () => { void releaseLlm(report); };
  const useRecommended = () => { if (strip.recommendedId) void activateLlm(strip.recommendedId, report); };
  return (
    <div className={strip.failed ? 'md-strip err' : 'md-strip'} data-testid="ActiveModelStrip">
      <Icon name={strip.icon} size={28} color={strip.failed ? 'var(--error)' : 'var(--accent)'} />
      <div className="md-strip-model">
        <div className="small secondary">{t('Models.Active.Label')}</div>
        <div className="subhead md-17 ellipsis" data-testid="ActiveModelName">{strip.name}</div>
        <div className="small secondary" style={{ marginTop: 2 }}>{strip.text}</div>
      </div>
      <div className="md-strip-gpu">
        <div className="small secondary">{t('Models.Active.Gpu')}</div>
        {view.canChooseGpu ? (
          <select className="field md-gpu-select" value={view.selectedGpu ?? ''} onChange={e => { void chooseGpu(e.target.value); }}
            aria-label={t('Models.Active.Gpu')} data-testid="GpuChoice">
            {view.gpuChoices.map(choice => <option key={choice.uuid} value={choice.uuid}>{choice.name}</option>)}
          </select>
        ) : (
          <div className="nowrap">
            {view.gpuName}
            {view.gpuShowState && <>{' · '}<span style={{ color: view.gpuStateColor }}>{view.gpuStateText}</span></>}
          </div>
        )}
        {view.incompatibleGpusText && <div className="small muted md-gpu-note">{view.incompatibleGpusText}</div>}
        {view.gpuError && <div className="md-gpu-note"><ErrorText message={view.gpuError} testId="GpuChoiceError" /></div>}
      </div>
      <div className="md-strip-memory">
        <div className="spread" style={{ gap: 8 }}>
          <span className="small secondary">{t('Models.Active.Memory')}</span>
          <span className="small nowrap" style={{ color: toneColor(strip.statusTone) }} data-testid="ActiveModelState">{strip.statusText}</span>
        </div>
        <div className="md-strip-bar">{strip.loading ? <BusyBar /> : <ToneBar value={strip.memoryPercent} tone={strip.failed ? 'err' : 'info'} />}</div>
        <div className="small secondary">{strip.memoryText}</div>
      </div>
      <div className="row md-strip-actions">
        {strip.showLoad && <Button onClick={load} disabled={!strip.canLoad} testId="LoadLlm">{t('Models.Load')}</Button>}
        {strip.showCancel && <Button onClick={release} disabled={view.busy} testId="CancelLoadLlm">{t('Common.Cancel')}</Button>}
        {strip.showRelease && <Button onClick={release} disabled={view.busy} testId="ReleaseLlm">{t('Models.Release')}</Button>}
        {strip.showUseRecommended && (
          <Button kind="accent-outline" onClick={useRecommended} disabled={view.busy} testId="UseRecommendedLlm">{strip.useRecommendedText}</Button>
        )}
        {strip.showRetry && <Button icon="refresh" onClick={load} disabled={!strip.canLoad} testId="RetryLoadLlm">{t('Banner.Retry')}</Button>}
      </div>
      {/* M1 (202 A, D259): the system memory for what the model has already read, used from its next load. */}
      {view.extraMemory && (
        <div className="md-strip-extra" data-testid="ExtraMemory">
          <Icon name="memory" size={20} color="var(--accent)" />
          <div className="md-strip-extra-text">
            <div className="strong">{t('Models.ExtraMemory.Title')}</div>
            <div className="small secondary" style={{ marginTop: 3 }}>{t('Models.ExtraMemory.Text')}</div>
          </div>
          <div>
            <div className="scale" role="radiogroup" aria-label={t('Models.ExtraMemory.Title')} data-testid="ExtraMemorySteps">
              {view.extraMemory.steps.map(s => (
                <button type="button" key={s.mib} role="radio" aria-checked={s.chosen} className={s.chosen ? 'on' : ''} data-testid={'ExtraMemory_' + s.mib}
                  onClick={() => { void chooseExtraMemory(s.mib, report); }}>{s.label}</button>
              ))}
            </div>
            <div className="small muted" style={{ textAlign: 'end', marginTop: 6 }} data-testid="ExtraMemoryNote">{view.extraMemory.note}</div>
          </div>
        </div>
      )}
      {/* D283 (234 B): the assistant's requests to the internet for a search, with the model's other options. */}
      {view.webRequests && (
        <div className="md-strip-extra" data-testid="WebRequests">
          <Icon name="globe" size={20} color="var(--accent)" />
          <div className="md-strip-extra-text">
            <div className="strong">{t('Models.WebRequests.Title')}</div>
            <div className="small secondary" style={{ marginTop: 3 }}>{t('Models.WebRequests.Text')}</div>
          </div>
          <div>
            <div className="scale" role="radiogroup" aria-label={t('Models.WebRequests.Title')} data-testid="WebRequestsSteps">
              {view.webRequests.steps.map(s => (
                <button type="button" key={s.requests} role="radio" aria-checked={s.chosen} className={s.chosen ? 'on' : ''} data-testid={'WebRequests_' + s.requests}
                  onClick={() => { void chooseWebRequests(s.requests, report); }}>{s.label}</button>
              ))}
            </div>
            <div className="small muted" style={{ textAlign: 'end', marginTop: 6 }} data-testid="WebRequestsNote">{view.webRequests.note}</div>
          </div>
        </div>
      )}
    </div>
  );
}

/** A language model card: the recommended model first, then the rest of the catalog, then the imported ones. */
function LlmCard({ card, view, report, onRemove }: { card: CardView; view: ModelsView; report: Report; onRemove: (model: LlmDto) => void }) {
  const download = card.download;
  const activate = () => { void activateLlm(card.id, report); };
  const retry = () => { void retryModels(report); };
  return (
    <div className={card.active ? 'md-card on' : 'md-card'} data-testid="LlmCard">
      <div className="md-card-head">
        <Icon name="chip" size={22} color={card.imported ? 'var(--secondary)' : 'var(--accent)'} />
        <span className="subhead md-17 ellipsis grow">{card.title}</span>
        {card.recommended && <Pill kind="info">{t('Models.Llm.Recommended')}</Pill>}
        {card.suggested && <Pill kind="ok" testId="LlmSuggested">{t('Models.Llm.Suggested')}</Pill>}
      </div>
      {card.description && <div className="small secondary" style={{ marginTop: 9 }}>{card.description}</div>}
      {card.imported && <div style={{ marginTop: 9 }}><Pill kind="warn">{t('Models.Llm.Untested')}</Pill></div>}
      <div className="md-kv">
        <span className="secondary">{t(card.readsImages ? 'Models.Llm.File.Images' : 'Models.Llm.File')}</span>
        <span className="nowrap">{card.sizeText}</span>
        <span className="secondary">{t('Models.Llm.Memory')}</span>
        <span className="nowrap">{card.memoryText}</span>
      </div>
      {card.showSlowNote && <ModelNote icon="alert" text={t('Models.Llm.SlowerOnThisCard')} testId="LlmSlowNote" />}
      {card.memoryNote && <ModelNote icon="memory" text={card.memoryNote} testId="LlmMemoryNote" />}
      {card.activatesWhenReady && <div className="small secondary" style={{ marginTop: 10 }} data-testid="LlmActivatesWhenReady">{t('Models.Llm.ActivatesWhenReady')}</div>}
      {card.showDownloadBar && download && <div style={{ marginTop: 10 }}><ToneBar value={download.progress} tone={download.barTone} /></div>}
      <div className="md-card-actions">
        {card.active && <Pill kind="ok">{t('Models.Llm.Active')}</Pill>}
        {card.showVerified && <span className="small secondary">{t('Models.Llm.Verified')}</span>}
        {card.showDownloadPill && download && <Pill kind={download.tone}>{download.stateText}</Pill>}
        {card.showDownloadText && download && <span className="small secondary">{download.stateText}</span>}
        {card.showRetry && <Button kind="compact" icon="refresh" onClick={retry} disabled={view.busy}>{t('Banner.Retry')}</Button>}
        {card.showDownload && (
          <span className="md-accent">
            <Button kind="compact" icon="download" onClick={activate} disabled={view.busy || !view.gpuUsable} testId="DownloadLlm">{t('Models.Llm.DownloadAndUse')}</Button>
          </span>
        )}
        {card.showUse && (
          <span className="md-accent">
            <Button kind="compact" icon="check" onClick={activate} disabled={view.busy} testId="UseLlm">{t('Models.Llm.Use')}</Button>
          </span>
        )}
        {card.showRemove && (
          <Button kind="compact danger" icon="trash" onClick={() => onRemove(card.llm)} disabled={view.busy} testId="RemoveLlm">{t('Models.Llm.Remove')}</Button>
        )}
      </div>
    </div>
  );
}

/** A tile of «Incluido con esta versión»: the engine, the tools or an audio model. */
function Tile({ tile, busy, report }: { tile: RowView; busy: boolean; report: Report }) {
  const retry = () => { void retryModels(report); };
  return (
    <div className="panel raised md-tile">
      <div className="md-tile-head">
        <Icon name={tile.icon} color="var(--accent)" />
        <span className="strong ellipsis grow" style={{ marginInlineStart: 10 }}>{tile.title}</span>
        <span className="small nowrap" style={{ marginInlineStart: 8 }}>{tile.sizeText}</span>
      </div>
      <div className="small secondary" style={{ marginTop: 4 }}>{tile.tileDescription}</div>
      {tile.showBar && <div style={{ marginTop: 8 }}><ToneBar value={tile.progress} tone={tile.barTone} /></div>}
      {tile.failed ? (
        <div style={{ marginTop: 8 }}>
          <div className="error-text" title={tile.reasonHelp}>{tf('Models.Join', { first: tile.stateText, second: tile.reason })}</div>
          <div style={{ marginTop: 8 }}><Button kind="compact" icon="refresh" onClick={retry} disabled={busy}>{t('Banner.Retry')}</Button></div>
        </div>
      ) : (
        <div className="small" style={{ marginTop: 8, color: toneColor(tile.tone) }}>{tile.stateText}</div>
      )}
    </div>
  );
}
