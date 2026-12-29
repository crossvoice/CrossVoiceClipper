using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Platform;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>Model provisioning and the LLM runtime (slice S1; D11, D38, D44, D61–D66).</summary>
public sealed class ModelsOptions
{
    /// <summary>The model store; by default «models» under the application data (D66).</summary>
    public string? StoreFolder { get; init; }
    /// <summary>The inference process script; by default «inference/clipper_inference.py» next to the Host.</summary>
    public string? InferenceScript { get; init; }
    /// <summary>Resume an unfinished download when the Engine starts (false in tests).</summary>
    public bool ResumeOnStart { get; init; } = true;
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(20);
    internal ModelCatalog? Catalog { get; init; }
    internal HttpMessageHandler? Http { get; init; }
    internal IGpuProbe? Gpu { get; init; }
    internal IEngineInstaller? Installer { get; init; }
    internal ILlmServerLauncher? LlmLauncher { get; init; }
    /// <summary>Free bytes on the store's drive (tests); by default the real drive.</summary>
    internal Func<long?>? FreeSpace { get; init; }
    /// <summary>How long a download may receive no data before it counts as a lost connection.</summary>
    internal TimeSpan ReadTimeout { get; init; } = TimeSpan.FromSeconds(60);
    /// <summary>D232: a fixed context for the language model in tokens (tests, live checks); 0 chooses the largest the card allows.</summary>
    internal int LlmContextSize { get; init; }
    /// <summary>D232: a process's GPU memory (tests); by default Windows' counters or nvidia-smi.</summary>
    internal Func<int, long?>? GpuMemoryOf { get; init; }
    /// <summary>M1 (D246): the PC's system memory (tests); by default what .NET reads from the system on Windows and Linux.</summary>
    internal Func<long?>? SystemMemory { get; init; }
}

public sealed partial class ClipperEngine
{
    const string EngineCheckId = "engine.check";
    /// <summary>Disk the installed engine needs beyond its downloads (measured in S1).</summary>
    static readonly IReadOnlyDictionary<string, long> InstallBytes = new Dictionary<string, long>
    {
        [ModelCatalog.PythonPackage] = 250_000_000,
        [ModelCatalog.LlamaPackage] = 120_000_000,
        [ModelCatalog.WheelsPackage] = 8_100_000_000,
        // S3 tools (D77): ffmpeg.exe and ffprobe.exe, deno.exe and yt-dlp.exe once extracted.
        [ModelCatalog.FfmpegPackage] = 200_000_000,
        [ModelCatalog.DenoPackage] = 115_000_000,
        [ModelCatalog.YtDlpPackage] = 24_000_000,
    };

    readonly object _modelsSync = new();
    ModelCatalog _catalog = null!;
    ModelStore _store = null!;
    Downloader _downloader = null!;
    IGpuProbe _gpuProbe = null!;
    IEngineInstaller _installer = null!;
    ILlmServerLauncher _llmLauncher = null!;
    TimeSpan _retryDelay;
    Func<long?>? _freeSpace;
    string _logsFolder = null!;
    /// <summary>A context fixed by a test or a check (D232); 0 chooses it from the card.</summary>
    int _llmContextOverride;
    /// <summary>The loaded server's context (D232), 0 when none is loaded.</summary>
    int _llmContext;
    Func<int, long?> _gpuMemoryOf = ProcessGpuMemory.Read;
    /// <summary>D232: the context that fitted a model on a card at its last load, «context|card name|card bytes».</summary>
    const string ContextPrefix = "llm_context:";

    GpuDto? _gpu;
    Task? _provisioning;
    CancellationTokenSource? _provisioningStop;
    /// <summary>D318: stops only an option's download, the last thing of a run; null while there is none.</summary>
    CancellationTokenSource? _optionalStop;
    bool _paused;
    readonly Dictionary<string, (PackageState State, string? Error)> _packageState = [];
    string? _provisioningError;
    IReadOnlyDictionary<string, string> _provisioningErrorArgs = new Dictionary<string, string>();
    DateTimeOffset? _retryAt;
    long _lastProgressTicks;
    long _usedBytes;
    long _usedBytesTicks = long.MinValue / 2;

    ILlmServer? _llm;
    string? _llmId;
    LlmRuntimeState _llmState = LlmRuntimeState.NotLoaded;
    string? _llmError;
    /// <summary>The «reason» of the last load failure (s8.1), so the Models page says the same as the Extraction tab.</summary>
    string? _llmErrorReason;
    long? _llmMemory;
    /// <summary>M1 (D244): the loaded model keeps part of itself in system memory, since it does not fit whole on the card.</summary>
    bool _llmPartial;
    /// <summary>M1 (D259): the extra memory of the load in progress or of the loaded model.</summary>
    volatile int _llmExtraMemory = LlmExtraMemory.DefaultMib;
    Func<long?> _systemMemory = () => null;

    /// <summary>M1: the recommended model before M1, which a PC without a saved active model used.</summary>
    internal const string PreviousRecommendedLlm = "qwen3.5-4b-q4_k_s";

    /// <summary>M1 (D244, D245): a PC that never saved its active model used the recommended one, the 4B before M1. When the 4B's
    /// files, or part of them, are there, it is saved as the active model, so the update neither switches the PC to a model it does
    /// not have nor skips D245's notice. A fresh install has none, and starts with the recommended model.</summary>
    void KeepPreviousDefaultLlm()
    {
        if (_app.Get(AppStore.KeyActiveLlm) is not null || _catalog.RecommendedLlm.Id == PreviousRecommendedLlm) return;
        if (_catalog.Llms.FirstOrDefault(l => l.Id == PreviousRecommendedLlm) is { } previous
            && previous.Files.Sum(f => Downloader.BytesPresent(_store.FilePath(f), f.Size)) > 0)
            _app.Set((AppStore.KeyActiveLlm, previous.Id));
    }
    readonly SemaphoreSlim _llmGate = new(1, 1);
    CancellationTokenSource? _llmLoading;
    /// <summary>Serializes the calls that change the LLMs (activate, import, remove), as the
    /// S0 calls are serialized (Technical Architecture §7).</summary>
    readonly object _llmChanges = new();
    /// <summary>A start asked for while a run is ending (a pause winding down, or a newly
    /// active LLM): run again once it ends.</summary>
    bool _restartRequested;

    void InitializeModels(EngineOptions options)
    {
        var models = options.Models;
        _catalog = models.Catalog ?? ModelCatalog.LoadEmbedded();
        _store = new ModelStore(models.StoreFolder ?? Path.Combine(options.DataDirectory, "models"));
        var http = models.Http is null
            ? new HttpClient { Timeout = TimeSpan.FromMinutes(2) }
            : new HttpClient(models.Http, disposeHandler: false) { Timeout = TimeSpan.FromMinutes(2) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("CrossVoiceClipper/1.0");
        _downloader = new Downloader(http, models.ReadTimeout);
        _gpuProbe = models.Gpu ?? new NvidiaSmiProbe();
        _installer = models.Installer ?? new EngineInstaller(models.InferenceScript
            ?? Path.Combine(AppContext.BaseDirectory, "inference", "clipper_inference.py"));
        _llmLauncher = models.LlmLauncher ?? new LlamaServerLauncher(ChosenCardForLlm, () => _llmExtraMemory);
        _retryDelay = models.RetryDelay;
        _freeSpace = models.FreeSpace;
        _llmContextOverride = models.LlmContextSize;
        _gpuMemoryOf = models.GpuMemoryOf ?? ProcessGpuMemory.Read;
        _systemMemory = models.SystemMemory ?? (() => GC.GetGCMemoryInfo().TotalAvailableMemoryBytes is > 0 and var bytes ? bytes : null);
        _logsFolder = Path.Combine(_diagnostics.FolderPath, "models");
        KeepPreviousDefaultLlm();
        // Resume off the constructor: a GPU check that fails or hangs must never stop the Host
        // from starting (projects work without models). S9: the store's leftovers go first, off the
        // constructor too (an old Python folder can take seconds), before anything is installed.
        var resume = models.ResumeOnStart && _app.Get(AppStore.KeyModelsWanted) == "true";
        _modelsTidied = Task.Run(() =>
        {
            lock (_llmChanges) TidyModelStore();
            if (resume && (!AllReady() || OptionalMissing())) StartModelsSafely();
        });
    }

    /// <summary>S9: the start's model store sweep; provisioning started by the user waits for it.</summary>
    Task _modelsTidied = Task.CompletedTask;

    /// <summary>Starts provisioning in the background, recording a refusal (no compatible GPU)
    /// as the provisioning error instead of throwing.</summary>
    void StartModelsSafely()
    {
        try { StartModels(); }
        catch (ClipperException ex)
        {
            lock (_modelsSync)
            {
                _provisioningError = ex.Code;
                _provisioningErrorArgs = ex.Args;
            }
            Log(DiagnosticLevels.Warning, ex.Code, ex.Args, ex.Detail);
            RaiseModelsChanged();
        }
    }

    // ------------------------------------------------------------------ overview

    public ModelsDto GetModels(bool refreshGpu = false)
    {
        GpuDto? gpu;
        lock (_modelsSync) gpu = refreshGpu ? null : _gpu;
        if (gpu is null)
        {
            gpu = ShownGpu(Gpus(refreshGpu)); // outside the lock: nvidia-smi can be slow
            lock (_modelsSync) _gpu = gpu;
        }
        var gpus = Gpus(false);
        var chosenGpu = ChosenGpu();
        // The run's state is read before the packages, so a run reported as ended never comes
        // with package states from before it ended.
        bool running, paused;
        DateTimeOffset? retryAt;
        string? error;
        IReadOnlyDictionary<string, string> errorArgs;
        lock (_modelsSync)
        {
            running = _provisioning is { IsCompleted: false };
            paused = _paused;
            retryAt = _retryAt;
            error = _provisioningError;
            errorArgs = _provisioningErrorArgs;
        }
        var packages = PackageOrder().Select(PackageDto).ToList();
        packages.Add(EngineCheckDto());
        var llms = ListLlms(gpu.MemoryBytes);
        long done = packages.Sum(p => p.DoneBytes) + llms.Where(l => l.Source == LlmSource.Recommended && (l.Active || l.ActivatesWhenReady)).Sum(l => l.DoneBytes);
        long total = packages.Sum(p => p.DownloadBytes) + llms.Where(l => l.Source == LlmSource.Recommended && (l.Active || l.ActivatesWhenReady)).Sum(l => l.SizeBytes);
        if (ImportedProjector() is { } reader) (done, total) = (done + ProjectorDone(reader), total + reader.Size);
        var storage = Storage(total - done);
        var ready = AllReady();
        // M1 (D245, D246): read outside the lock, as the settings are.
        var systemMemory = _systemMemory();
        var offer = OfferRecommended();
        var extraMemory = ExtraMemoryMib();
        var webRequests = WebRequestsLimit();
        lock (_modelsSync)
        {
            if (_llmState == LlmRuntimeState.Loaded && _llm is { HasExited: true })
            {
                _llmState = LlmRuntimeState.Failed;
                _llmError = ErrorCodes.ModelsLlmLoadFailed;
                _llmMemory = null;
            }
            var provisioning = new ProvisioningDto(running, paused, done, total, retryAt, error, errorArgs);
            var runtime = new LlmRuntimeDto(_llmState, _llmId, _llmMemory, _llmError, _llmError is null ? null : _llmErrorReason,
                _llmState == LlmRuntimeState.Loaded && _llmPartial,
                _llmState is LlmRuntimeState.Loaded or LlmRuntimeState.Loading ? _llmExtraMemory : null);
            return new ModelsDto(gpu, storage, provisioning, packages, llms, runtime, ready, gpus, chosenGpu, systemMemory, offer,
                extraMemory, LlmExtraMemory.ChoicesMib, webRequests, LlmWebRequests.Choices);
        }
    }

    /// <summary>M1 (D259): the extra memory chosen for the language model; a value that is no longer offered counts as none saved.</summary>
    int ExtraMemoryMib() => int.TryParse(_app.Get(AppStore.KeyLlmExtraMemory), System.Globalization.CultureInfo.InvariantCulture, out var mib)
        && LlmExtraMemory.ChoicesMib.Contains(mib) ? mib : LlmExtraMemory.DefaultMib;

    /// <summary>M1 (D259, 202 A): chooses the language model's extra memory. A loaded model keeps its own until its next load, so
    /// choosing never stops an extraction.</summary>
    public ModelsDto SetLlmExtraMemory(int mib)
    {
        if (!LlmExtraMemory.ChoicesMib.Contains(mib)) throw new ClipperException(ErrorCodes.InvalidRequest, $"no extra memory of {mib} MiB");
        lock (_sync) _app.Set((AppStore.KeyLlmExtraMemory, mib.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        RaiseModelsChanged();
        return GetModels();
    }

    /// <summary>D283 (234 B): the assistant's requests to the internet for a search; a value that is not offered counts as none saved.</summary>
    internal int WebRequestsLimit() => int.TryParse(_app.Get(AppStore.KeyWebRequests), System.Globalization.CultureInfo.InvariantCulture, out var n)
        && LlmWebRequests.Choices.Contains(n) ? n : LlmWebRequests.Default;

    /// <summary>D283 (234 B): chooses the assistant's requests to the internet for a search; a search under way keeps the limit it started with.</summary>
    public ModelsDto SetWebRequests(int requests)
    {
        if (!LlmWebRequests.Choices.Contains(requests)) throw new ClipperException(ErrorCodes.InvalidRequest, $"no limit of {requests} requests");
        lock (_sync) _app.Set((AppStore.KeyWebRequests, requests.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        RaiseModelsChanged();
        return GetModels();
    }

    /// <summary>The tools come first (S3): they are small, and with them sources can be copied while
    /// the rest downloads.</summary>
    IEnumerable<CatalogPackage> PackageOrder() =>
    [
        .. _catalog.Packages.Where(p => p.Group == ModelGroups.Tools),
        _catalog.Package(ModelCatalog.PythonPackage), _catalog.Package(ModelCatalog.LlamaPackage),
        _catalog.Package(ModelCatalog.WheelsPackage),
        .. AudioPackages(),
    ];

    /// <summary>The audio models of this PC: an optional one only while its option is on (D318).</summary>
    IEnumerable<CatalogPackage> AudioPackages() =>
        _catalog.Packages.Where(p => p.Group == ModelGroups.Audio && (!p.Optional || p.Id == ModelCatalog.EchoPackage && RemoveEchoOn()));

    /// <summary>What the engine and the queues wait for; an optional model is used once it is there.</summary>
    IEnumerable<CatalogPackage> RequiredPackages() => PackageOrder().Where(p => !p.Optional);

    bool OptionalMissing() => PackageOrder().Any(p => p.Optional && !PackageReady(p));

    // ------------------------------------------------------------------ the room echo model (D318)

    bool RemoveEchoOn() => _app.Get(AppStore.KeyRemoveEcho) is { } value ? value == "true" : ProcessingLimits.DefaultRemoveEcho;

    bool EchoModelReady() => _catalog.Packages.FirstOrDefault(p => p.Id == ModelCatalog.EchoPackage) is { } package && PackageReady(package);

    /// <summary>Whether what is cut now loses the room's echo: the option is on and its model is on the PC.</summary>
    bool EchoNow() => RemoveEchoOn() && _clipAudio.EchoReady;

    /// <summary>The option was turned on: its model is downloaded now, unless it is there, or the PC has not finished with the models it needs, which
    /// it then comes with. A model waiting to be used (D247) and paused stays paused.</summary>
    void FetchEchoModel()
    {
        if (EchoModelReady()) return;
        bool running;
        lock (_modelsSync) running = _provisioning is { IsCompleted: false } && !_paused;
        if (running || AllReady() && PendingLlm() is null) _ = Task.Run(StartModelsSafely);
    }

    /// <summary>The option was turned off: its download stops where it is, and its failure or its pause is not the models' any more.</summary>
    void LeaveEchoModel()
    {
        CancellationTokenSource? stop;
        var alone = AllReady() && PendingLlm() is null;
        lock (_modelsSync)
        {
            stop = _optionalStop;
            if (_packageState.Remove(ModelCatalog.EchoPackage, out var was) && was.State == PackageState.Failed)
            {
                _provisioningError = null;
                _provisioningErrorArgs = new Dictionary<string, string>();
            }
            if (_paused && alone)
            {
                _paused = false;
                _app.Set((AppStore.KeyModelsWanted, "true"));
            }
        }
        stop?.Cancel();
    }

    /// <summary>The wheels are installed into Python's own folder, so a new Python means
    /// installing them again: their marker includes Python's fingerprint.</summary>
    string Fingerprint(CatalogPackage package) => package.Id == ModelCatalog.WheelsPackage
        ? package.Fingerprint + _catalog.Package(ModelCatalog.PythonPackage).Fingerprint
        : package.Fingerprint;

    bool PackageReady(CatalogPackage package) => _store.IsInstalled(package.Id, Fingerprint(package)) && package.Id switch
    {
        ModelCatalog.PythonPackage => File.Exists(_store.PythonExe),
        ModelCatalog.LlamaPackage => File.Exists(_store.LlamaServerExe),
        ModelCatalog.WheelsPackage => true,
        ModelCatalog.FfmpegPackage => File.Exists(_store.FfmpegExe) && File.Exists(_store.FfprobeExe),
        ModelCatalog.DenoPackage => File.Exists(_store.DenoExe),
        ModelCatalog.YtDlpPackage => File.Exists(_store.YtDlpExe),
        _ => package.Files.All(f => File.Exists(_store.FilePath(f))),
    };

    /// <summary>The tools are not part of the engine check, so adding them (S3) never checks the
    /// engine again.</summary>
    string EngineFingerprint() => string.Concat(RequiredPackages().Where(p => p.Group != ModelGroups.Tools).Select(p => p.Fingerprint));

    bool EngineChecked() => _store.IsInstalled(EngineCheckId, EngineFingerprint());

    bool LlmReady(CatalogLlm llm) => _store.IsInstalled(llm.Id, LlmFingerprint(llm)) && llm.Files.All(f => File.Exists(_store.FilePath(f)));

    static string LlmFingerprint(CatalogLlm llm) => string.Join("", llm.Files.Select(f => f.Sha256));

    bool AllReady() => RequiredPackages().All(PackageReady) && EngineChecked() && ActiveLlmReady() && ProjectorReady(ProjectorOf(ActiveLlmId()));

    /// <summary>D295 (250 A): a model's image reader is on the PC whole, or it has none.</summary>
    bool ProjectorReady(CatalogFile? projector) => projector is null || ProjectorPath(projector) is not null;

    long ProjectorDone(CatalogFile? projector) => projector is null ? 0 : ProjectorReady(projector) ? projector.Size : Downloader.BytesPresent(_store.FilePath(projector), projector.Size);

    /// <summary>The image reader of an active model imported by hand that is the catalog's own file (§36.5): it is fetched as the catalog's model's is, and counted apart, since the
    /// model's size is its file's.</summary>
    CatalogFile? ImportedProjector() => _catalog.Llms.Any(l => l.Id == ActiveLlmId()) ? null : ProjectorOf(ActiveLlmId());

    /// <summary>What of a model's package is on the PC: its files, counted whole once it is ready, and its image reader.</summary>
    long PackageDone(CatalogLlm llm, bool ready) => (ready ? llm.Files.Sum(f => f.Size) : llm.Files.Sum(f => Downloader.BytesPresent(_store.FilePath(f), f.Size)))
        + ProjectorDone(llm.Projector);

    bool ActiveLlmReady()
    {
        var id = ActiveLlmId();
        var catalog = _catalog.Llms.FirstOrDefault(l => l.Id == id);
        return catalog is not null ? LlmReady(catalog) : ActiveLlmPath(id) is not null;
    }

    ModelPackageDto PackageDto(CatalogPackage package)
    {
        var ready = PackageReady(package);
        var done = ready ? package.DownloadBytes : package.Files.Sum(f => Downloader.BytesPresent(_store.FilePath(f), f.Size));
        (PackageState State, string? Error) state;
        lock (_modelsSync) state = _packageState.GetValueOrDefault(package.Id, (PackageState.Missing, null));
        var current = ready ? PackageState.Ready
            : state.State is PackageState.Missing or PackageState.Ready ? (_provisioning is { IsCompleted: false } ? PackageState.Waiting : PackageState.Missing)
            : state.State;
        if (current == PackageState.Waiting && _paused) current = PackageState.Paused;
        return new ModelPackageDto(package.Id, package.Group, current, package.DownloadBytes, done, ready ? null : state.Error);
    }

    ModelPackageDto EngineCheckDto()
    {
        if (EngineChecked()) return new ModelPackageDto(EngineCheckId, ModelGroups.Engine, PackageState.Ready, 0, 0, null);
        lock (_modelsSync)
        {
            var state = _packageState.GetValueOrDefault(EngineCheckId, (PackageState.Missing, null));
            return new ModelPackageDto(EngineCheckId, ModelGroups.Engine, state.State == PackageState.Ready ? PackageState.Missing : state.State, 0, 0, state.Error);
        }
    }

    ModelStorageDto Storage(long remainingDownload)
    {
        var installPending = PackageOrder().Where(p => !PackageReady(p)).Sum(p => InstallBytes.GetValueOrDefault(p.Id));
        string? drive = null;
        long? free = null;
        if (!OperatingSystem.IsWindows())
        {
            // L1: on Linux every root is «/»; the store's own mount point and its free space.
            drive = Folders.VolumeLabel(_store.Root);
            free = Folders.Space(_store.Root).Free;
        }
        else
        {
            try
            {
                var info = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(_store.Root))!);
                drive = info.Name.TrimEnd('\\');
                free = info.AvailableFreeSpace;
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException) { }
        }
        if (_freeSpace is not null) free = _freeSpace();
        long used;
        lock (_modelsSync)
        {
            if (Environment.TickCount64 - _usedBytesTicks > 10_000) { _usedBytes = _store.UsedBytes(); _usedBytesTicks = Environment.TickCount64; }
            used = _usedBytes;
        }
        var installed = InstallBytes.Values.Sum()
            + AudioPackages().Sum(p => p.DownloadBytes)
            + (_catalog.Llms.FirstOrDefault(l => l.Id == ActiveLlmId())?.Package.Sum(f => f.Size) ?? 0);
        return new ModelStorageDto(_store.Root, used, drive, free, Math.Max(0, remainingDownload) + installPending, installed);
    }

    // ------------------------------------------------------------------ provisioning (22 B)

    /// <summary>Starts or resumes the download and installation in the background. It needs a
    /// compatible GPU (D61), or one below the floor (S11.1, D174), and enough free space.</summary>
    public ModelsDto StartModels()
    {
        var gpu = GetModels(refreshGpu: true).Gpu;
        if (!GpuRequirement.IsUsable(gpu.Status))
            throw new ClipperException(ErrorCodes.ModelsGpuUnavailable, $"{gpu.Name ?? "no NVIDIA GPU"}: {gpu.Status}",
                ClipperException.Arg("reason", gpu.Status.ToString()));
        CancellationTokenSource? optional = null;
        lock (_modelsSync)
        {
            _app.Set((AppStore.KeyModelsWanted, "true"));
            _paused = false;
            if (_provisioning is { IsCompleted: false })
            {
                // A pause winding down, or something the running pass may already have passed
                // (a newly active LLM): run again as soon as this run ends.
                _restartRequested = true;
                optional = _optionalStop;
            }
            else BeginProvisioning();
        }
        // An option's download, the last thing of a run, does not hold up what was asked for: it goes on after it (D318).
        optional?.Cancel();
        RaiseModelsChanged();
        return GetModels();
    }

    /// <summary>Called inside <see cref="_modelsSync"/>, with no run going on.</summary>
    void BeginProvisioning()
    {
        _provisioningError = null;
        _provisioningErrorArgs = new Dictionary<string, string>();
        _retryAt = null;
        foreach (var key in _packageState.Where(p => p.Value.State == PackageState.Failed).Select(p => p.Key).ToList())
            _packageState[key] = (PackageState.Missing, null);
        _provisioningStop = new CancellationTokenSource();
        var stop = _provisioningStop.Token;
        // S9: the start's store sweep finishes first, so it never meets a download or an install.
        var tidied = _modelsTidied;
        _provisioning = Task.Run(async () =>
        {
            // The sweep may be what started this run: it ends as soon as StartModels returns.
            await tidied.ConfigureAwait(false);
            await ProvisionAsync(stop).ConfigureAwait(false);
        }, CancellationToken.None);
    }

    public ModelsDto PauseModels()
    {
        CancellationTokenSource? stop = null;
        lock (_modelsSync)
        {
            if (_provisioning is { IsCompleted: false })
            {
                _paused = true;
                _restartRequested = false;
                stop = _provisioningStop;
                // A pause holds until the user resumes, also across restarts (for example on a
                // metered connection).
                _app.Set((AppStore.KeyModelsWanted, "paused"));
            }
        }
        stop?.Cancel();
        RaiseModelsChanged();
        return GetModels();
    }

    async Task ProvisionAsync(CancellationToken stop)
    {
        Log(DiagnosticLevels.Info, EventCodes.ModelsProvisioningStarted);
        string? current = null;
        try
        {
            // An option's model is not what keeps the PC from what it needs (D318): it is counted when its turn comes.
            RequireSpace(PackageOrder().Where(p => p.Optional).Select(PackageDto).Sum(p => p.DownloadBytes - p.DoneBytes));
            foreach (var package in RequiredPackages())
            {
                if (PackageReady(package)) continue;
                current = package.Id;
                await DownloadFilesAsync(package.Id, package.Files, stop).ConfigureAwait(false);
                SetPackageState(package.Id, package.Group == ModelGroups.Engine ? PackageState.Installing : PackageState.Checking);
                await Task.Run(() => InstallPackage(package, stop), stop).ConfigureAwait(false);
                _store.MarkInstalled(package.Id, Fingerprint(package));
                SetPackageState(package.Id, PackageState.Ready);
                Log(DiagnosticLevels.Info, EventCodes.ModelsPackageReady, ClipperException.Arg("package", package.Id));
                if (package.Group == ModelGroups.Tools)
                {
                    // Retention: a tool's download is not needed once it is in place, and sources
                    // waiting for the tools can start (S3).
                    foreach (var file in package.Files)
                    {
                        try { File.Delete(_store.FilePath(file)); }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                    }
                    KickWaiting();
                }
            }
            var llm = _catalog.Llms.FirstOrDefault(l => l.Id == ActiveLlmId());
            if (llm is not null && !LlmReady(llm))
            {
                current = llm.Id;
                await DownloadFilesAsync(llm.Id, llm.Files, stop).ConfigureAwait(false);
                _store.MarkInstalled(llm.Id, LlmFingerprint(llm));
                SetPackageState(llm.Id, PackageState.Ready);
                Log(DiagnosticLevels.Info, EventCodes.ModelsPackageReady, ClipperException.Arg("package", llm.Id));
            }
            // D295 (250 A): the image reader comes with its model; a PC that already has the model fetches it while the model works.
            var active = ActiveLlmId();
            if (ProjectorOf(active) is { } projector && !ProjectorReady(projector))
            {
                current = active;
                await DownloadFilesAsync(active, [projector], stop).ConfigureAwait(false);
                SetPackageState(active, PackageState.Ready);
                Log(DiagnosticLevels.Info, EventCodes.ModelsPackageReady, new Dictionary<string, string> { ["package"] = active, ["part"] = "projector" });
            }
            // M1 (D247): a model to use once downloaded comes after the active one, which keeps working, and becomes active.
            if (PendingLlm() is { } pending)
            {
                if (!LlmReady(pending))
                {
                    current = pending.Id;
                    await DownloadFilesAsync(pending.Id, pending.Files, stop).ConfigureAwait(false);
                    _store.MarkInstalled(pending.Id, LlmFingerprint(pending));
                    SetPackageState(pending.Id, PackageState.Ready);
                    Log(DiagnosticLevels.Info, EventCodes.ModelsPackageReady, ClipperException.Arg("package", pending.Id));
                }
                if (pending.Projector is { } reader && !ProjectorReady(reader))
                {
                    current = pending.Id;
                    await DownloadFilesAsync(pending.Id, [reader], stop).ConfigureAwait(false);
                    SetPackageState(pending.Id, PackageState.Ready);
                }
                ActivateLlm(pending.Id);
            }
            if (!EngineChecked())
            {
                current = EngineCheckId;
                SetPackageState(EngineCheckId, PackageState.Checking);
                var detail = await _installer.CheckAsync(_store, Path.Combine(_logsFolder, "engine-check.log"), stop).ConfigureAwait(false);
                _store.MarkInstalled(EngineCheckId, EngineFingerprint(), detail);
                SetPackageState(EngineCheckId, PackageState.Ready);
                Log(DiagnosticLevels.Info, EventCodes.ModelsEngineVerified, detail: detail);
                RemoveInstalledArchives();
            }
            // D318: an option's model comes last, so nothing the PC needs waits for it or stops at its failure, and neither do the waiting files.
            var optional = PackageOrder().Where(p => p.Optional && !PackageReady(p)).ToList();
            if (optional.Count > 0) KickWaiting();
            foreach (var package in optional)
            {
                var own = CancellationTokenSource.CreateLinkedTokenSource(stop);
                lock (_modelsSync)
                {
                    if (_restartRequested) break;
                    _optionalStop = own;
                }
                current = package.Id;
                try
                {
                    RequireSpace();
                    await DownloadFilesAsync(package.Id, package.Files, own.Token).ConfigureAwait(false);
                }
                catch (Exception) when (own.IsCancellationRequested && !stop.IsCancellationRequested)
                {
                    // Turned off, or something else was asked for: the next run takes it up where it stopped, if it is still wanted.
                    SetPackageState(package.Id, PackageState.Missing);
                    break;
                }
                finally
                {
                    lock (_modelsSync) _optionalStop = null;
                }
                _store.MarkInstalled(package.Id, Fingerprint(package));
                SetPackageState(package.Id, PackageState.Ready);
                Log(DiagnosticLevels.Info, EventCodes.ModelsPackageReady, ClipperException.Arg("package", package.Id));
            }
            Log(DiagnosticLevels.Info, EventCodes.ModelsProvisioningCompleted);
        }
        catch (Exception) when (stop.IsCancellationRequested)
        {
            // Whatever the pause interrupted (a download, pip, the check), it is a pause.
            if (current is not null) SetPackageState(current, PackageState.Paused);
        }
        catch (ClipperException ex)
        {
            lock (_modelsSync)
            {
                _provisioningError = ex.Code;
                _provisioningErrorArgs = ex.Args;
                if (current is not null) _packageState[current] = (PackageState.Failed, ex.Code);
            }
            Log(DiagnosticLevels.Error, ex.Code, ex.Args, ex.Detail);
        }
        catch (Exception ex)
        {
            lock (_modelsSync)
            {
                _provisioningError = ErrorCodes.Unexpected;
                if (current is not null) _packageState[current] = (PackageState.Failed, ErrorCodes.Unexpected);
            }
            Log(DiagnosticLevels.Error, ErrorCodes.Unexpected, null, ex.ToString());
        }
        finally
        {
            lock (_modelsSync) _retryAt = null;
            RaiseModelsChanged();
            KickWaiting();
            // Read last, so what is asked for while this run ends is not lost.
            bool again;
            Task? self;
            lock (_modelsSync)
            {
                again = _restartRequested && !_paused;
                _restartRequested = false;
                self = _provisioning;
            }
            if (again && self is not null)
                _ = self.ContinueWith(_ => StartModelsSafely(), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }
    }

    /// <summary>What waited for the tools or the models goes on: sources (S3), files to prepare (S4) and prepared files to extract (S5).</summary>
    void KickWaiting()
    {
        KickAcquisition();
        KickPreparation();
        KickStyle();
        KickExtraction();
    }

    /// <summary>Fails when the disk has no room for what is left to download, but for <paramref name="later"/> bytes of it.</summary>
    void RequireSpace(long later = 0)
    {
        var storage = GetModels().Storage;
        var needed = Math.Max(0, storage.RequiredBytes - later);
        if (storage.FreeBytes is { } free && free < needed)
            throw new ClipperException(ErrorCodes.ModelsDiskSpaceInsufficient, $"{storage.DriveName}: {free} free, {needed} needed",
                new Dictionary<string, string> { ["drive"] = storage.DriveName ?? "", ["free"] = free.ToString(), ["needed"] = needed.ToString() });
    }

    const string VerifiedSuffix = ".verified";

    /// <summary>S9: whether a downloaded file was verified against <paramref name="file"/>'s SHA-256 and has not changed
    /// since (same size and time).</summary>
    internal static bool Verified(string target, CatalogFile file)
    {
        try
        {
            var note = target + VerifiedSuffix;
            if (!File.Exists(note)) return false;
            var info = new FileInfo(target);
            return File.ReadAllText(note) == VerifiedNote(info, file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    internal static void MarkVerified(string target, CatalogFile file)
    {
        try { File.WriteAllText(target + VerifiedSuffix, VerifiedNote(new FileInfo(target), file)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    static string VerifiedNote(FileInfo info, CatalogFile file) =>
        $"{info.Length}|{info.LastWriteTimeUtc.Ticks}|{file.Sha256.ToLowerInvariant()}";

    /// <summary>Downloads every missing file; a lost connection waits and resumes where it
    /// stopped, as many times as needed, until paused.</summary>
    async Task DownloadFilesAsync(string id, IReadOnlyList<CatalogFile> files, CancellationToken stop)
    {
        foreach (var file in files)
        {
            var target = _store.FilePath(file);
            if (File.Exists(target))
            {
                // S9: a file already verified, unchanged since, is not read again on every run (up to 8 GB of wheels while
                // the engine check fails).
                if (Verified(target, file)) continue;
                if (new FileInfo(target).Length == file.Size
                    && string.Equals(await Downloader.HashAsync(target, stop).ConfigureAwait(false), file.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    MarkVerified(target, file);
                    continue;
                }
                File.Delete(target);
            }
            SetPackageState(id, PackageState.Downloading);
            while (true)
            {
                try
                {
                    await _downloader.DownloadAsync(file, target, _ => ReportProgress(), stop).ConfigureAwait(false);
                    MarkVerified(target, file);
                    lock (_modelsSync) _retryAt = null;
                    break;
                }
                catch (ClipperException ex) when (ex.Code == ErrorCodes.ModelsDownloadInterrupted)
                {
                    lock (_modelsSync) _retryAt = _time.GetUtcNow() + _retryDelay;
                    Log(DiagnosticLevels.Warning, ex.Code, ex.Args, ex.Detail);
                    RaiseModelsChanged();
                    await Task.Delay(_retryDelay, stop).ConfigureAwait(false);
                    lock (_modelsSync) _retryAt = null;
                    RaiseModelsChanged();
                }
            }
        }
    }

    void InstallPackage(CatalogPackage package, CancellationToken stop)
    {
        switch (package.Id)
        {
            case ModelCatalog.PythonPackage:
                _installer.InstallPython(_store, _store.FilePath(package.Files[0]));
                break;
            case ModelCatalog.LlamaPackage:
                _installer.InstallLlama(_store, _store.FilePath(package.Files[0]));
                break;
            case ModelCatalog.WheelsPackage:
                var folder = Path.GetDirectoryName(_store.FilePath(package.Files[0]))!;
                _installer.InstallPackages(_store, package, folder, Path.Combine(_logsFolder, "engine-packages.log"), stop);
                break;
            case ModelCatalog.FfmpegPackage or ModelCatalog.DenoPackage or ModelCatalog.YtDlpPackage:
                _installer.InstallTool(_store, package, _store.FilePath(package.Files[0]));
                break;
        }
    }

    /// <summary>Retention: once the engine works, its download archives are not needed.</summary>
    void RemoveInstalledArchives()
    {
        foreach (var id in new[] { ModelCatalog.PythonPackage, ModelCatalog.LlamaPackage, ModelCatalog.WheelsPackage })
        foreach (var file in _catalog.Package(id).Files)
        {
            try { File.Delete(_store.FilePath(file)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    void SetPackageState(string id, PackageState state)
    {
        lock (_modelsSync) _packageState[id] = (state, null);
        RaiseModelsChanged();
    }

    void ReportProgress()
    {
        var now = Environment.TickCount64;
        if (now - Interlocked.Read(ref _lastProgressTicks) < 250) return;
        Interlocked.Exchange(ref _lastProgressTicks, now);
        var (done, total) = ProgressTotals();
        Raise(HostEventKinds.ModelsProgress, new Dictionary<string, string> { ["done"] = done.ToString(), ["total"] = total.ToString() });
    }

    /// <summary>Downloaded and total bytes, from file sizes only, cheap enough for progress events.</summary>
    (long Done, long Total) ProgressTotals()
    {
        long done = 0, total = 0;
        foreach (var package in PackageOrder())
        {
            total += package.DownloadBytes;
            done += PackageReady(package) ? package.DownloadBytes : package.Files.Sum(f => Downloader.BytesPresent(_store.FilePath(f), f.Size));
        }
        // M1 (D247): the model to use once downloaded counts with the active one.
        foreach (var llm in new[] { _catalog.Llms.FirstOrDefault(l => l.Id == ActiveLlmId()), PendingLlm() }.OfType<CatalogLlm>())
        {
            total += llm.Package.Sum(f => f.Size);
            done += PackageDone(llm, LlmReady(llm));
        }
        if (ImportedProjector() is { } reader) (done, total) = (done + ProjectorDone(reader), total + reader.Size);
        return (done, total);
    }

    void RaiseModelsChanged() => Raise(HostEventKinds.ModelsChanged);

    // ------------------------------------------------------------------ LLMs (21 A, D66)

    /// <summary>The active LLM; the recommended one when none was chosen or the chosen one no
    /// longer exists (for example after a catalog update). M1 (D246): on a PC without the system memory the recommended one needs,
    /// the model suggested for it.</summary>
    string ActiveLlmId()
    {
        var id = _app.Get(AppStore.KeyActiveLlm);
        if (id is not null && (_catalog.Llms.Any(l => l.Id == id) || _app.ListImportedLlms().Any(l => l.Id == id))) return id;
        return SuggestedLlm()?.Id ?? _catalog.RecommendedLlm.Id;
    }

    /// <summary>M1 (D247): a model to make active once its download ends, while the active one keeps working.</summary>
    const string PendingLlmKey = "llm_pending_active";
    /// <summary>M1 (D245): the recommended model whose offer after an update was answered or no longer applies.</summary>
    const string OfferDismissedKey = "llm_offer_dismissed";

    /// <summary>M1 (D246): this PC has less system memory than the model needs; an unknown amount is not short.</summary>
    bool SystemMemoryShort(CatalogLlm llm) => llm.MinSystemMemoryBytes is long need && _systemMemory() is long have && have < need;

    /// <summary>M1 (D246, 174 B): the catalog model suggested in place of the recommended one on a PC without the memory it needs: the
    /// first other catalog model this PC has the memory for; null when the recommended one is fine.</summary>
    CatalogLlm? SuggestedLlm() =>
        SystemMemoryShort(_catalog.RecommendedLlm) ? _catalog.Llms.FirstOrDefault(l => !l.Recommended && !SystemMemoryShort(l)) : null;

    /// <summary>M1 (D247): the catalog model waiting to become active when its download ends; null when none is, or it is active.</summary>
    CatalogLlm? PendingLlm() =>
        _app.Get(PendingLlmKey) is { } id && id != ActiveLlmId() ? _catalog.Llms.FirstOrDefault(l => l.Id == id) : null;

    /// <summary>M1 (D245, 175 A): the recommended model is offered once to a PC that has the 4B active after an update, has the memory
    /// for it, and is not already downloading it.</summary>
    bool OfferRecommended()
    {
        var recommended = _catalog.RecommendedLlm;
        return recommended.Id != PreviousRecommendedLlm && ActiveLlmId() == PreviousRecommendedLlm && !SystemMemoryShort(recommended)
            && PendingLlm() is null && _app.Get(OfferDismissedKey) != recommended.Id;
    }

    /// <summary>M1 (D245, 175 A): «Ahora no»: the offer is not shown again for this recommended model.</summary>
    public ModelsDto DismissRecommendedOffer()
    {
        _app.Set((OfferDismissedKey, _catalog.RecommendedLlm.Id));
        RaiseModelsChanged();
        return GetModels();
    }

    /// <summary>M1 (D247, 175 A): «Descargar y usar»: a catalog model already on the PC becomes active now; one that is not is
    /// downloaded while the active one keeps working, and becomes active when its download ends.</summary>
    public ModelsDto DownloadAndUseLlm(string id)
    {
        var llm = _catalog.Llms.FirstOrDefault(l => l.Id == id) ?? throw new ClipperException(ErrorCodes.ModelsLlmNotFound, id, ClipperException.Arg("id", id));
        _app.Set((OfferDismissedKey, _catalog.RecommendedLlm.Id));
        if (LlmReady(llm) || id == ActiveLlmId()) return ActivateLlm(id);
        var gpu = GetModels(refreshGpu: true).Gpu;
        if (!GpuRequirement.IsUsable(gpu.Status))
            throw new ClipperException(ErrorCodes.ModelsGpuUnavailable, $"{gpu.Name ?? "no NVIDIA GPU"}: {gpu.Status}",
                ClipperException.Arg("reason", gpu.Status.ToString()));
        _app.Set((PendingLlmKey, id));
        Log(DiagnosticLevels.Info, EventCodes.ModelsLlmActivated, new Dictionary<string, string> { ["name"] = llm.Name, ["when"] = "downloaded" });
        return StartModels();
    }

    /// <param name="cardBytes">M1: the shown card's memory, for <see cref="LlmDto.SlowerOnThisCard"/>; null leaves it false.</param>
    IReadOnlyList<LlmDto> ListLlms(long? cardBytes = null)
    {
        var active = ActiveLlmId();
        var pending = PendingLlm()?.Id;
        var suggested = SuggestedLlm()?.Id;
        var result = new List<LlmDto>();
        foreach (var llm in _catalog.Llms)
        {
            var ready = LlmReady(llm);
            // D295 (250 A): its size and what is here count its image reader; the model is ready, and used, without it.
            var size = llm.Package.Sum(f => f.Size);
            var done = PackageDone(llm, ready);
            (PackageState State, string? Error) state;
            lock (_modelsSync) state = _packageState.GetValueOrDefault(llm.Id, (PackageState.Missing, null));
            var current = ready ? PackageState.Ready : state.State == PackageState.Ready ? PackageState.Missing : state.State;
            if (current == PackageState.Missing && (llm.Id == active || llm.Id == pending) && _provisioning is { IsCompleted: false })
                current = _paused ? PackageState.Paused : PackageState.Waiting;
            result.Add(new LlmDto(llm.Id, llm.Name, llm.Quantization, LlmSource.Recommended, size, llm.GpuMemoryBytes,
                current, done, llm.Id == active, ready ? null : state.Error, SlowerOnThisCard: !LlmContext.FitsWhole(cardBytes, llm.GpuMemoryBytes),
                MinSystemMemoryBytes: llm.MinSystemMemoryBytes, SystemMemoryShort: SystemMemoryShort(llm), SuggestedForThisPc: llm.Id == suggested,
                ActivatesWhenReady: llm.Id == pending, Recommended: llm.Recommended, ReadsImages: llm.Projector is not null));
        }
        foreach (var llm in _app.ListImportedLlms())
        {
            var present = ImportedPresent(llm);
            // S9: the figure measured after its first load replaces the estimate from its files.
            var measured = MeasuredGpuMemory(llm.Id);
            var need = measured ?? EstimateGpuMemory(llm.SizeBytes);
            result.Add(new LlmDto(llm.Id, llm.Name, Quantization(llm.FileName), LlmSource.Imported, llm.SizeBytes,
                need, present ? PackageState.Ready : PackageState.Missing, present ? llm.SizeBytes : 0,
                llm.Id == active, null, measured is not null, !LlmContext.FitsWhole(cardBytes, need)));
        }
        return result;
    }

    const string MeasuredPrefix = "llm_gpu_measured:";

    /// <summary>S9: the GPU memory an imported model used after its last load, kept across restarts: the estimate
    /// overstates a model whose large token table stays in system memory (my Qwen4: ≈ 28.9 GB, used 13.7 GB).</summary>
    long? MeasuredGpuMemory(string id) =>
        long.TryParse(_app.Get(MeasuredPrefix + id), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var bytes)
            ? bytes : null;

    /// <summary>An imported model's GPU memory is estimated from its file: the weights plus
    /// a margin for the context. Recommended models carry a measured figure.</summary>
    static long EstimateGpuMemory(long fileBytes) => (long)(fileBytes * 1.15) + 400_000_000;

    /// <summary>M1: what a model needs on the card to load whole: the catalog's figure, or an imported model's measured or estimated
    /// one, as the Models page shows it.</summary>
    long? LlmGpuNeed(string id)
    {
        if (_catalog.Llms.FirstOrDefault(l => l.Id == id) is { } catalog) return catalog.GpuMemoryBytes;
        return _app.ListImportedLlms().FirstOrDefault(l => l.Id == id) is { } imported
            ? MeasuredGpuMemory(id) ?? EstimateGpuMemory(imported.SizeBytes) : null;
    }

    /// <summary>M1: the margin llama.cpp's fit keeps free now, counting what the inference process already holds on the card.</summary>
    long FitMarginNow() => LlmContext.FitMargin(_inference?.ProcessId is int pid ? _gpuMemoryOf(pid) : null);

    static string? Quantization(string fileName)
    {
        var match = Regex.Match(fileName, @"(?i)(IQ\d_[A-Z0-9_]+|Q\d_[A-Z0-9_]+|Q\d_\d|BF16|F16|F32)");
        return match.Success ? match.Value.ToUpperInvariant() : null;
    }

    public ModelsDto ActivateLlm(string id)
    {
        bool download;
        lock (_llmChanges)
        {
            var llm = ListLlms().FirstOrDefault(l => l.Id == id) ?? throw new ClipperException(ErrorCodes.ModelsLlmNotFound, id, ClipperException.Arg("id", id));
            // A recommended model that is not on the PC is downloaded once it is active.
            download = llm.State != PackageState.Ready && llm.Source == LlmSource.Recommended;
            if (llm.State != PackageState.Ready && !download) throw new ClipperException(ErrorCodes.ModelsNotReady, id, ClipperException.Arg("id", id));
            if (download)
            {
                var gpu = GetModels(refreshGpu: true).Gpu;
                if (!GpuRequirement.IsUsable(gpu.Status))
                    throw new ClipperException(ErrorCodes.ModelsGpuUnavailable, $"{gpu.Name ?? "no NVIDIA GPU"}: {gpu.Status}",
                        ClipperException.Arg("reason", gpu.Status.ToString()));
            }
            _app.Set((AppStore.KeyActiveLlm, id));
            // M1 (D247): a model chosen now replaces one waiting for its download; choosing another than the recommended one answers
            // the offer after an update (D245), as «Descargar Qwen 3.5 4B en su lugar» does at the first start.
            _app.Delete(PendingLlmKey);
            if (id != _catalog.RecommendedLlm.Id) _app.Set((OfferDismissedKey, _catalog.RecommendedLlm.Id));
            _llmFailure = null;
            Log(DiagnosticLevels.Info, EventCodes.ModelsLlmActivated, ClipperException.Arg("name", llm.Name));
        }
        if (_llmId is not null && _llmId != id)
        {
            // The running file starts again with the new model (review 4).
            CancelExtraction();
            ReleaseLlmCoreAsync().GetAwaiter().GetResult();
        }
        // D296: the clips the model before left without a translation are translated with this one, once nothing else waits.
        if (!download) KickExtraction();
        RaiseModelsChanged();
        return download ? StartModels() : GetModels();
    }

    /// <summary>Uses an LLM file already on the PC (D66). It is hard-linked into the store when
    /// it is on the same drive, so it takes no extra space, and copied otherwise. Its identity
    /// is its content hash, never its path. A model split into several files is imported whole
    /// from any of its parts: every part goes into the store with its own name, the identity
    /// hashes the parts in order (a model in one file keeps the hash of that file) and a missing
    /// part refuses the import.</summary>
    public ModelsDto ImportLlm(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path) || !path.EndsWith(".gguf", StringComparison.OrdinalIgnoreCase))
            throw new ClipperException(ErrorCodes.ModelsImportInvalid, path, ClipperException.Arg("path", path ?? ""));
        var directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        var parts = GgufParts.Names(Path.GetFileName(path)).Select(name => new FileInfo(Path.Combine(directory, name))).ToList();
        if (parts.FirstOrDefault(p => !p.Exists) is { } missing)
            throw new ClipperException(ErrorCodes.ModelsImportPartMissing, $"{missing.FullName} is missing",
                new Dictionary<string, string> { ["file"] = missing.Name, ["count"] = parts.Count.ToString(CultureInfo.InvariantCulture) });
        // Reading and hashing take minutes for a large model, so they run before the lock that
        // «Usar» and «Quitar» also take; only the store and the registration are serialized.
        string sha;
        try
        {
            var magic = new byte[4];
            foreach (var part in parts)
                using (var probe = File.OpenRead(part.FullName))
                    if (probe.Read(magic) != 4 || magic[0] != 'G' || magic[1] != 'G' || magic[2] != 'U' || magic[3] != 'F')
                        throw new ClipperException(ErrorCodes.ModelsImportInvalid, $"{part.FullName} is not a GGUF file", ClipperException.Arg("path", part.FullName));
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[1 << 20];
            foreach (var part in parts)
            {
                using var stream = new FileStream(part.FullName, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20);
                int read;
                while ((read = stream.Read(buffer)) > 0) hash.AppendData(buffer, 0, read);
            }
            sha = Convert.ToHexStringLower(hash.GetHashAndReset());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ClipperException(ErrorCodes.ModelsImportFailed, $"{path}: {ex.Message}", ClipperException.Arg("path", path), ex);
        }
        var id = "imported-" + sha[..12];
        var folder = _store.ImportedFolder(id);
        lock (_llmChanges)
        {
            try
            {
                foreach (var part in parts)
                {
                    var target = Path.Combine(folder, part.Name);
                    // A copy cut short by a closed Clipper is redone, never registered.
                    if (File.Exists(target) && new FileInfo(target).Length != part.Length) File.Delete(target);
                    if (File.Exists(target)) continue;
                    Directory.CreateDirectory(folder);
                    if (!HardLink(target, part.FullName))
                    {
                        var temporary = target + ".tmp";
                        File.Copy(part.FullName, temporary, overwrite: true);
                        File.Move(temporary, target, overwrite: true);
                    }
                }
                if (_app.ListImportedLlms().All(l => l.Id != id))
                {
                    var name = GgufParts.ModelName(parts[0].Name);
                    _app.AddImportedLlm(new ImportedLlm(id, name, parts[0].Name, parts.Sum(p => p.Length), sha, _time.GetUtcNow()));
                    Log(DiagnosticLevels.Info, EventCodes.ModelsLlmImported, ClipperException.Arg("name", name));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Copies of other parts can be many gigabytes: an import that failed leaves nothing an
                // unregistered folder would hide from «Quitar»; a registered one loses only its temporary copies.
                try
                {
                    if (_app.ListImportedLlms().All(l => l.Id != id)) DeleteFolder(folder);
                    else foreach (var part in parts) File.Delete(Path.Combine(folder, part.Name + ".tmp"));
                }
                catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException or ClipperException) { }
                throw new ClipperException(ErrorCodes.ModelsImportFailed, $"{path}: {ex.Message}", ClipperException.Arg("path", path), ex);
            }
        }
        RaiseModelsChanged();
        return GetModels();
    }

    public ModelsDto RemoveLlm(string id)
    {
        lock (_llmChanges) RemoveLlmCore(id);
        RaiseModelsChanged();
        return GetModels();
    }

    void RemoveLlmCore(string id)
    {
        var llm = ListLlms().FirstOrDefault(l => l.Id == id) ?? throw new ClipperException(ErrorCodes.ModelsLlmNotFound, id, ClipperException.Arg("id", id));
        if (llm.Active || _llmId == id) throw new ClipperException(ErrorCodes.ModelsLlmInUse, id, ClipperException.Arg("name", llm.Name));
        bool provisioning;
        // An option's download, the last thing of a run, has nothing to do with the language models (D318).
        lock (_modelsSync) provisioning = _provisioning is { IsCompleted: false } && _optionalStop is null;
        if (provisioning && llm.Source == LlmSource.Recommended)
            throw new ClipperException(ErrorCodes.ModelsLlmInUse, $"{id}: the download is running", ClipperException.Arg("name", llm.Name));
        if (llm.Source == LlmSource.Imported)
        {
            var reader = ProjectorOf(id);
            DeleteFolder(_store.ImportedFolder(id));
            _app.RemoveImportedLlm(id);
            // Its image reader goes with it, unless another copy of the model on this PC uses it.
            if (reader is not null && !_catalog.Llms.Any(l => l.Projector == reader && LlmReady(l)) && !_app.ListImportedLlms().Any(l => ProjectorOf(l.Id) == reader))
                foreach (var file in new[] { _store.FilePath(reader), _store.FilePath(reader) + Downloader.PartSuffix, _store.FilePath(reader) + VerifiedSuffix })
                    try { File.Delete(file); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            _app.Delete(MeasuredPrefix + id);
        }
        else
        {
            var catalog = _catalog.Llms.First(l => l.Id == id);
            _store.ClearMarker(id);
            try
            {
                // Its image reader stays while a copy of the model imported by hand uses it.
                foreach (var file in catalog.Projector is { } kept && _app.ListImportedLlms().Any(l => ProjectorOf(l.Id) == kept) ? catalog.Files : catalog.Package)
                {
                    var target = _store.FilePath(file);
                    if (File.Exists(target)) File.Delete(target);
                    if (File.Exists(target + Downloader.PartSuffix)) File.Delete(target + Downloader.PartSuffix);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new ClipperException(ErrorCodes.ModelsLlmInUse, ex.Message, ClipperException.Arg("name", llm.Name), ex);
            }
        }
        Log(DiagnosticLevels.Info, EventCodes.ModelsLlmRemoved, ClipperException.Arg("name", llm.Name));
    }

    static void DeleteFolder(string folder)
    {
        if (!Directory.Exists(folder)) return;
        try { Directory.Delete(folder, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ClipperException(ErrorCodes.ModelsLlmInUse, $"{folder}: {ex.Message}", inner: ex);
        }
    }

    /// <summary>«Cargar ahora» (D66): starts llama-server with the active LLM.</summary>
    public async Task<ModelsDto> LoadLlmAsync(CancellationToken cancellation = default)
    {
        await _llmGate.WaitAsync(cancellation).ConfigureAwait(false);
        try
        {
            var id = ActiveLlmId();
            // D295: a question with images wants the image reader, and the model keeps it until it is released.
            if (_vision.Value) _wantVision = true;
            if (_llm is { HasExited: false } && _llmId == id && (_llmVision || !_wantVision)) return GetModels();
            // A model the queue or the Compositor had, started again for an image, stays theirs.
            var (restarted, questions) = (_llm is { HasExited: false } && _llmId == id, _questionLoadedLlm);
            if (_llm is not null) await StopLlmAsync().ConfigureAwait(false);
            var model = ActiveLlmPath(id);
            var projector = _wantVision ? ProjectorPathNow(id) : null;
            if (!PackageReady(_catalog.Package(ModelCatalog.LlamaPackage)) || model is null)
                throw new ClipperException(ErrorCodes.ModelsNotReady, id, ClipperException.Arg("id", id));
            var modelContext = _catalog.Llms.FirstOrDefault(l => l.Id == id)?.ContextSize ?? 4096;
            // D232: the largest context the card allows, from 32,768 down to the model's own; a test or a check may fix one.
            GpuDto? card;
            lock (_modelsSync) card = _gpu;
            if (card?.MemoryBytes is null && _llmContextOverride <= 0)
                try { card = _gpuProbe.Probe(); }
                // A card it cannot read only means the larger context is not checked against it.
                catch (Exception ex) when (ex is not OperationCanceledException) { }
            var remembered = LlmContext.Remembered(_app.Get(ContextPrefix + id), card?.Name, card?.MemoryBytes);
            var contexts = _llmContextOverride > 0 ? [_llmContextOverride] : LlmContext.Candidates(modelContext, remembered);
            var tried = new List<string>();
            var context = contexts[0];
            // M1 (D244): a model that does not fit whole on the card with the reserve left keeps part of itself in system memory.
            long? margin = LlmContext.FitsWhole(card?.MemoryBytes, LlmGpuNeed(id) + (projector is null ? 0 : ProjectorGpuBytes)) ? null : FitMarginNow();
            if (margin is not null) contexts = LlmContext.FitContexts(contexts);
            // Not tied to the request: «Liberar memoria» and shutdown cancel a load in progress.
            using var loading = new CancellationTokenSource();
            _llmExtraMemory = ExtraMemoryMib();
            lock (_modelsSync) { _llmState = LlmRuntimeState.Loading; _llmId = id; _llmError = null; _llmErrorReason = null; _llmMemory = null; _llmPartial = false; _llmLoading = loading; }
            RaiseModelsChanged();
            try
            {
                for (var i = 0; ; i++)
                {
                    context = contexts[i];
                    var last = i == contexts.Count - 1;
                    try
                    {
                        _llm = await _llmLauncher.StartAsync(_store.LlamaServerExe, model, context, margin, Path.Combine(_logsFolder, "llama-server.log"), loading.Token, projector)
                            .ConfigureAwait(false);
                    }
                    catch (ClipperException error) when (error.Args.GetValueOrDefault("reason") == "memory" && (!last || margin is null))
                    {
                        tried.Add($"{context}:memory");
                        if (!last) continue;
                        // M1: the whole model did not load even at its own context, against the estimate: from the largest context
                        // again, with part of it in system memory.
                        margin = FitMarginNow();
                        contexts = LlmContext.FitContexts(contexts);
                        tried.Add("fit");
                        i = -1;
                        continue;
                    }
                    // A larger context that leaves the card too little for the inference process steps down too.
                    if (!last && !LlmContext.Fits(card?.MemoryBytes, _gpuMemoryOf(_llm.ProcessId)))
                    {
                        tried.Add($"{context}:reserve");
                        await StopLlmAsync().ConfigureAwait(false);
                        continue;
                    }
                    break;
                }
            }
            catch (OperationCanceledException)
            {
                lock (_modelsSync) { _llmState = LlmRuntimeState.NotLoaded; _llmId = null; }
                RaiseModelsChanged();
                return GetModels();
            }
            catch (Exception ex)
            {
                var error = ex as ClipperException ?? new ClipperException(ErrorCodes.ModelsLlmLoadFailed, ex.Message, ClipperException.Arg("reason", "start"), ex);
                lock (_modelsSync) { _llmState = LlmRuntimeState.Failed; _llmError = error.Code; _llmErrorReason = error.Args.GetValueOrDefault("reason"); }
                Log(DiagnosticLevels.Error, error.Code, error.Args, error.Detail);
                RaiseModelsChanged();
                throw error;
            }
            finally
            {
                lock (_modelsSync) _llmLoading = null;
            }
            var memory = _gpuMemoryOf(_llm.ProcessId);
            _llmFailure = null;
            // A model partly in system memory holds less of the card than it needs whole, so that figure is not kept as its own.
            if (margin is null && memory is long used && used > 0 && _app.ListImportedLlms().Any(l => l.Id == id))
                try { _app.Set((MeasuredPrefix + id, used.ToString(System.Globalization.CultureInfo.InvariantCulture))); }
                catch (ClipperException) { }
            if (_llmContextOverride <= 0)
                try { _app.Set((ContextPrefix + id, LlmContext.Store(context, card?.Name, card?.MemoryBytes))); }
                catch (ClipperException) { }
            // M8: only the load a question caused is the assistant's to release (one asked for in Modelos meanwhile is not).
            _questionLoadedLlm = restarted ? questions : _question.Value;
            _llmVision = projector is not null;
            _llmTurn.Together = LlmContext.Together(context, margin);
            lock (_modelsSync) { _llmState = LlmRuntimeState.Loaded; _llmMemory = memory; _llmContext = context; _llmPartial = margin is not null; }
            // D232: the context chosen and the larger ones that did not fit go to the diagnostics; M1: and the fit margin, when part of
            // the model stays in system memory.
            Log(DiagnosticLevels.Info, EventCodes.ModelsLlmLoaded, new Dictionary<string, string>
            {
                ["id"] = id, ["context"] = context.ToString(System.Globalization.CultureInfo.InvariantCulture), ["tried"] = string.Join(',', tried),
                ["fit_margin"] = margin?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
                ["extra_memory"] = _llmExtraMemory.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["images"] = projector is null ? "0" : "1",
                ["together"] = _llmTurn.Together.ToString(System.Globalization.CultureInfo.InvariantCulture),
            });
            RaiseModelsChanged();
            return GetModels();
        }
        finally
        {
            _llmGate.Release();
        }
    }

    /// <summary>«Liberar memoria» (D66). An extraction using the model is paused first, so it neither fails nor
    /// loads the model again by itself (review 4).</summary>
    public async Task<ModelsDto> ReleaseLlmAsync()
    {
        PauseExtractionUsingLlm();
        StopDraftForRelease();
        return await ReleaseLlmCoreAsync().ConfigureAwait(false);
    }

    async Task<ModelsDto> ReleaseLlmCoreAsync()
    {
        CancelLoad();
        await _llmGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_llm is not null)
            {
                await StopLlmAsync().ConfigureAwait(false);
                Log(DiagnosticLevels.Info, EventCodes.ModelsLlmReleased);
            }
            lock (_modelsSync) { _llmState = LlmRuntimeState.NotLoaded; _llmId = null; _llmError = null; _llmMemory = null; }
            lock (_extractSync) _extractLoadedLlm = false;
            _questionLoadedLlm = false;
            // D295: the image reader goes with the model; the next load is without it until an image comes.
            _wantVision = false;
            RaiseModelsChanged();
            return GetModels();
        }
        finally
        {
            _llmGate.Release();
        }
    }

    /// <summary>L1: the loaded llama-server, for the live check that it refuses a request without its key.</summary>
    internal ILlmServer? LoadedLlm => _llm;
    /// <summary>How many classification requests the loaded model answers at the same time, for a test.</summary>
    internal int LlmTogether { get => _llmTurn.Together; set => _llmTurn.Together = value; }

    /// <summary>D232: the context the loaded server was started with (0 before the first load).</summary>
    internal int LlmContextTokens => _llmContext;

    async Task StopLlmAsync()
    {
        var server = _llm;
        _llm = null;
        _llmVision = false;
        _llmTurn.Together = 1;
        if (server is not null) await server.DisposeAsync().ConfigureAwait(false);
    }

    string? ActiveLlmPath(string id)
    {
        var catalog = _catalog.Llms.FirstOrDefault(l => l.Id == id);
        if (catalog is not null) return LlmReady(catalog) ? _store.FilePath(catalog.Files[0]) : null;
        var imported = _app.ListImportedLlms().FirstOrDefault(l => l.Id == id);
        // llama.cpp is given the first part and finds the others next to it.
        return imported is not null && ImportedPresent(imported) ? Path.Combine(_store.ImportedFolder(id), GgufParts.Names(imported.FileName)[0]) : null;
    }

    /// <summary>An imported model is on the PC when every one of its parts is in the store. A
    /// split model imported before its parts were imported together has only its first part.</summary>
    bool ImportedPresent(ImportedLlm llm)
    {
        var folder = _store.ImportedFolder(llm.Id);
        return GgufParts.Names(llm.FileName).All(name => File.Exists(Path.Combine(folder, name)));
    }

    /// <summary>Stops background work and child processes when the Host shuts down.</summary>
    public async Task ShutdownAsync()
    {
        CancellationTokenSource? stop;
        Task? provisioning;
        lock (_modelsSync)
        {
            _restartRequested = false;
            stop = _provisioningStop;
            provisioning = _provisioning;
        }
        stop?.Cancel();
        StopDuplicate(null);
        StopAssistant();
        await LetDraftEndAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        if (provisioning is not null)
        {
            try { await provisioning.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false); }
            catch (Exception ex) when (ex is TimeoutException or OperationCanceledException) { }
        }
        CancelLoad();
        await _llmGate.WaitAsync().ConfigureAwait(false);
        try { await StopLlmAsync().ConfigureAwait(false); }
        finally { _llmGate.Release(); }
        await StopSourcesAsync().ConfigureAwait(false);
        await StopExportsAsync().ConfigureAwait(false);
    }

    void CancelLoad()
    {
        CancellationTokenSource? loading;
        lock (_modelsSync) loading = _llmLoading;
        try { loading?.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    /// <summary>A second name for the user's model file in the store (D66); false when the system refuses (another drive or
    /// file system), and the caller copies. L1: <c>link(2)</c> on Linux.</summary>
    static bool HardLink(string newFile, string existingFile) =>
        OperatingSystem.IsWindows() ? CreateHardLink(newFile, existingFile, IntPtr.Zero) : Posix.Link(existingFile, newFile);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateHardLink(string newFile, string existingFile, IntPtr securityAttributes);
}
