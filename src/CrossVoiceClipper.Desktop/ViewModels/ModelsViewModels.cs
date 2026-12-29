using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

public enum ModelRowKind { Engine, Tools, Transcription, Voices, Sounds, Denoise, Echo, Llm }

/// <summary>What a download row or a model tile says about its state (screens 22 B and 21 A).</summary>
public enum ModelRowState { Missing, Waiting, Downloading, Offline, Paused, Installing, Checking, Installed, Verified, Ready, Failed }

/// <summary>One line of the download (22 B) and one tile of «Incluido con esta versión» (21 A):
/// the models' engine as one row, an audio model, or the active language model.</summary>
public sealed class ModelRow : ObservableObject
{
    readonly ModelsState _owner;
    readonly IReadOnlyDictionary<string, string>? _errorArgs;
    long _done;

    internal ModelRow(ModelsState owner, ModelRowKind kind, LlmDto? llm, long size, long done, ModelRowState state,
        string? errorCode, IReadOnlyDictionary<string, string>? errorArgs)
    {
        _owner = owner;
        Kind = kind;
        Llm = llm;
        Size = size;
        BaseDone = done;
        _done = done;
        State = state;
        ErrorCode = errorCode;
        _errorArgs = errorArgs;
    }

    public ModelRowKind Kind { get; }
    public LlmDto? Llm { get; }
    public long Size { get; }
    /// <summary>The bytes the Host reported; progress events add to it while it downloads.</summary>
    public long BaseDone { get; }
    public ModelRowState State { get; }
    public string? ErrorCode { get; }

    public long Done
    {
        get => _done;
        internal set
        {
            if (!Set(ref _done, value)) return;
            Raise(nameof(Progress));
            Raise(nameof(StateText));
        }
    }

    public Geometry Icon => Kind switch
    {
        ModelRowKind.Engine => Icons.Engine,
        ModelRowKind.Tools => Icons.Tool,
        ModelRowKind.Transcription => Icons.Wave,
        ModelRowKind.Voices => Icons.Voice,
        ModelRowKind.Sounds => Icons.Spark,
        ModelRowKind.Denoise => Icons.Denoise,
        ModelRowKind.Echo => Icons.Echo,
        _ => Icons.Chip,
    };

    public string Title => Kind switch
    {
        ModelRowKind.Engine => Loc.Text("Models.Engine.Name"),
        ModelRowKind.Tools => Loc.Text("Models.Tools.Name"),
        ModelRowKind.Transcription => Loc.Text("Models.Transcription.Name"),
        ModelRowKind.Voices => Loc.Text("Models.Voices.Name"),
        ModelRowKind.Sounds => Loc.Text("Models.Sounds.Name"),
        ModelRowKind.Denoise => Loc.Text("Models.Denoise.Name"),
        ModelRowKind.Echo => Loc.Text("Models.Echo.Name"),
        _ => Llm is { Source: LlmSource.Imported }
            ? Loc.Format("Models.Llm.ImportedName", ("name", Llm.Name))
            // M1 (D244): only the recommended model says so; the optional one (the 4B) is its name.
            : Llm is { Recommended: true } ? Loc.Format("Models.Llm.RowName", ("name", Llm.Name)) : Llm?.Name ?? "",
    };

    /// <summary>M1 (174 B): the recommended model on a PC short of system memory, listed at the first start but not downloaded;
    /// <see cref="Note"/> says why, and <see cref="AnywayCommand"/> («Descargarlo igualmente») makes it the active model.</summary>
    public bool NotDownloaded { get; init; }
    public string? Note { get; init; }
    public ICommand? AnywayCommand { get; init; }
    /// <summary>M1 (173 A): the first start shows the model's note right under this row, which then has no line of its own.</summary>
    public bool HasNoteBelow { get; init; }

    /// <summary>M1 (174 B): «Sugerido para este PC» next to the language model's name.</summary>
    public bool IsSuggested => Kind == ModelRowKind.Llm && Llm?.SuggestedForThisPc == true;

    public string Description => Kind switch
    {
        ModelRowKind.Engine => Loc.Text("Models.Engine.Text"),
        ModelRowKind.Tools => Loc.Text("Models.Tools.Text"),
        ModelRowKind.Transcription => Loc.Text("Models.Transcription.Text"),
        ModelRowKind.Voices => Loc.Text("Models.Voices.Text"),
        ModelRowKind.Sounds => Loc.Text("Models.Sounds.Text"),
        ModelRowKind.Denoise => Loc.Text("Models.Denoise.Text"),
        ModelRowKind.Echo => Loc.Text("Models.Echo.Text"),
        // S9 (sheet 93 case 6): an imported model's figure measured at its last load, not the estimate from its files.
        _ => Llm?.GpuMemoryBytes is long memory
            ? Loc.Format(Llm.GpuMemoryMeasured ? "Models.Llm.RowTextMeasured" : "Models.Llm.RowText", ("memory", Display.Bytes(memory)))
            : Loc.Text("Models.Active.Text"),
    };

    /// <summary>The tiles have less room: the engine drops «se instala una vez».</summary>
    public string TileDescription => Kind switch
    {
        ModelRowKind.Engine => Loc.Text("Models.Engine.TileText"),
        ModelRowKind.Tools => Loc.Text("Models.Tools.TileText"),
        _ => Description,
    };

    public string SizeText => Display.Gigabytes(Size);

    public double Progress => State is ModelRowState.Verified or ModelRowState.Ready ? 100 : Size > 0 ? 100.0 * Done / Size : 0;

    public string StateText => NotDownloaded ? Loc.Text("FirstStart.Models.NotDownloaded") : State switch
    {
        ModelRowState.Verified => Loc.Text("Models.State.Verified"),
        ModelRowState.Ready => Loc.Text("Models.State.Ready"),
        ModelRowState.Downloading => Loc.Format("Models.State.Downloading", ("percent", Display.Percent(Progress))),
        ModelRowState.Offline => Loc.Text("Models.State.Offline"),
        ModelRowState.Paused => Loc.Text("Models.State.Paused"),
        ModelRowState.Installing => Loc.Text("Models.State.Installing"),
        ModelRowState.Checking => Loc.Text("Models.State.Checking"),
        ModelRowState.Installed => Loc.Text("Models.State.Installed"),
        ModelRowState.Waiting => Loc.Text("Models.State.Waiting"),
        ModelRowState.Failed => Loc.Text("Models.State.Failed"),
        // An imported model is never downloaded: a missing one lacks one of its files.
        _ => Llm is { Source: LlmSource.Imported } ? Loc.Text("Models.State.FilesMissing") : Loc.Text("Models.State.Missing"),
    };

    public PillKind StateKind => State switch
    {
        ModelRowState.Verified or ModelRowState.Ready => PillKind.Ok,
        ModelRowState.Downloading or ModelRowState.Installing or ModelRowState.Checking => PillKind.Info,
        ModelRowState.Offline or ModelRowState.Paused => PillKind.Warn,
        ModelRowState.Failed => PillKind.Err,
        _ => PillKind.Neutral,
    };

    /// <summary>Waiting and not downloaded read as plain text, as in the mockups; the rest as pills.</summary>
    public bool StateIsPill => State is not (ModelRowState.Missing or ModelRowState.Waiting);

    public Brush BarBrush => Display.KindBrush(StateKind is PillKind.Neutral ? PillKind.Info : StateKind);

    /// <summary>The state as colored text, for the tiles of the Models page.</summary>
    public Brush StateBrush => StateKind is PillKind.Neutral
        ? (Brush)Application.Current.FindResource("Clipper.Secondary")
        : Display.KindBrush(StateKind);

    /// <summary>A tile shows its bar while it is on its way: not before, after or when it failed.</summary>
    public bool ShowBar => State is ModelRowState.Downloading or ModelRowState.Offline or ModelRowState.Paused
        or ModelRowState.Installing or ModelRowState.Checking;

    public bool IsFailed => State == ModelRowState.Failed;
    public bool IsVerified => State is ModelRowState.Verified or ModelRowState.Ready;

    /// <summary>One line on why it failed, in place of its description (23 A, case 3).</summary>
    public string Reason => !IsFailed ? "" : ErrorCode switch
    {
        ErrorCodes.ModelsVerificationFailed => Loc.Text("Models.Reason.Verification"),
        ErrorCodes.ModelsDownloadFailed => Loc.Text("Models.Reason.Download"),
        ErrorCodes.ModelsInstallFailed => Loc.Text("Models.Reason.Install"),
        ErrorCodes.ModelsEngineCheckFailed => Loc.Text("Models.Reason.EngineCheck"),
        null => Display.ErrorTitle(ErrorCodes.Unexpected),
        var code => Display.ErrorTitle(code, _errorArgs),
    };

    public string ReasonHelp => IsFailed ? Display.ErrorHelp(ErrorCode ?? ErrorCodes.Unexpected, _errorArgs) : "";

    public ICommand RetryCommand => _owner.RetryCommand;
}

/// <summary>A language model card (21 A): the catalog's ones and the imported ones.</summary>
public sealed class LlmCard(ModelsState owner, LlmDto dto, ModelRow? download) : ObservableObject
{
    /// <summary>M1: each catalog model's own description, by its id; a model without one shows none.</summary>
    static readonly Dictionary<string, string> Descriptions = new()
    {
        ["qwen4-35b-a3b-ud-iq2_m"] = "Models.Llm.Qwen4.Text",
        ["qwen3.5-4b-q4_k_s"] = "Models.Llm.Qwen35.Text",
    };

    public ModelsState Owner => owner;
    public LlmDto Dto => dto;
    /// <summary>The «Recomendado» mark: the catalog's recommended model only (M1, D244).</summary>
    public bool IsRecommended => dto.Recommended;
    /// <summary>A model of CrossVoice's catalog: checked by its hash and downloaded again with «Descargar y usar».</summary>
    public bool IsCatalog => dto.Source == LlmSource.Recommended;
    public bool IsImported => dto.Source == LlmSource.Imported;
    public bool IsActive => dto.Active;
    public bool IsReady => dto.State == PackageState.Ready;
    public string Title => IsImported ? Loc.Format("Models.Llm.ImportedName", ("name", dto.Name)) : dto.Name;
    public string Description => IsCatalog && Descriptions.TryGetValue(dto.Id, out var key) ? Loc.Text(key) : "";
    public bool ShowDescription => Description.Length > 0;
    /// <summary>M1 (174 B): «Sugerido para este PC» in place of «Recomendado».</summary>
    public bool IsSuggested => dto.SuggestedForThisPc;
    /// <summary>M1 (174 B): this PC has less system memory than the model needs; this note takes the place of 172 A's.</summary>
    public bool ShowMemoryNote => dto.SystemMemoryShort;
    public string MemoryNote => owner.MemoryNote(dto);
    /// <summary>M1 (172 A): the model does not fit whole on the card shown, so it will be slower there.</summary>
    public bool ShowSlowNote => dto.SlowerOnThisCard && !dto.SystemMemoryShort;
    /// <summary>M1 (D247): downloading while the active model keeps working; it becomes active when its download ends.</summary>
    public bool ActivatesWhenReady => dto.ActivatesWhenReady;
    public string SizeText => Display.Gigabytes(dto.SizeBytes);
    /// <summary>250 A: the size of a model whose package brings its image reader says so.</summary>
    public string SizeLabel => Loc.Text(dto.ReadsImages ? "Models.Llm.File.Images" : "Models.Llm.File");
    public string MemoryText => dto.GpuMemoryBytes is long memory
        ? Loc.Format(dto.GpuMemoryMeasured ? "Models.Llm.MemoryMeasured" : "Models.Llm.MemoryValue", ("size", Display.Bytes(memory))) : "—";
    public Brush IconBrush => (Brush)Application.Current.FindResource(IsImported ? "Clipper.Secondary" : "Clipper.Accent");

    /// <summary>The active model's download while it is not there yet, shown as the rows show it.</summary>
    public ModelRow? Download => download;
    public bool ShowRetry => download?.IsFailed == true;
    public bool ShowDownloadPill => download?.StateIsPill == true;
    public bool ShowDownloadText => download is { StateIsPill: false };
    /// <summary>The download bar; an imported model is never downloaded, so it has none.</summary>
    public bool ShowDownloadBar => download is not null && !IsImported;
    public bool ShowVerified => IsActive && IsReady && IsCatalog;
    public bool ShowUse => !IsActive && IsReady;
    /// <summary>A model on the PC that is not active can be removed (D66); a recommended one
    /// comes back with «Descargar y usar». An imported model that lacks one of its files can be
    /// removed too, since it cannot be used.</summary>
    public bool ShowRemove => !IsActive && (IsReady || IsImported);
    /// <summary>A catalog model that is not on the PC: activating it starts its download. One already on its way to become active
    /// (M1) shows its download instead.</summary>
    public bool ShowDownload => !IsActive && !IsReady && IsCatalog && !ActivatesWhenReady;
}

/// <summary>The «Importar modelo…» tile, the last item of the language model grid.</summary>
public sealed class ImportTile(ModelsState owner) : ObservableObject
{
    public ModelsState Models => owner;
}

/// <summary>A banner for a problem of the whole download or of Clipper (23 A): red when it
/// blocks, yellow when Clipper keeps working.</summary>
public sealed class ModelsBanner(Func<string> message) : ObservableObject
{
    public bool IsWarning { get; init; }
    /// <summary>S11.1: the amber warning of a card below the floor, which leaves the first start's information in view.</summary>
    public bool IsGpuWarning { get; init; }
    public Geometry Icon { get; init; } = Icons.Alert;
    public string Title { get; init; } = "";
    public string Message => message();
    public string? RetryText { get; init; }
    public ICommand? RetryCommand { get; init; }
    public ICommand? DiagnosticsCommand { get; init; }

    public Brush IconBrush => (Brush)Application.Current.FindResource(IsWarning ? "Clipper.Warning" : "Clipper.Error");
    public Brush Background => (Brush)Application.Current.FindResource(IsWarning ? "Clipper.WarnBackground" : "Clipper.ErrBackground");
    public Brush BorderBrush => (Brush)Application.Current.FindResource(IsWarning ? "Clipper.WarnBorder" : "Clipper.ErrBorder");

    public void Tick() => Raise(nameof(Message));
}

/// <summary>The active language model strip and its four states (21 A and its states sheet).</summary>
public sealed class ActiveModelStrip(ModelsState owner, ModelsDto dto, LlmDto llm) : ObservableObject
{
    LlmRuntimeState Runtime => dto.Runtime.State;
    LlmDto? Recommended => dto.Llms.FirstOrDefault(l => l.Recommended);

    public ModelsState Owner => owner;

    public string Name => llm.Source == LlmSource.Imported
        ? Loc.Format("Models.Llm.ImportedName", ("name", llm.Name))
        : llm.Quantization is { } quantization ? Loc.Format("Models.Active.Name", ("name", llm.Name), ("quantization", quantization)) : llm.Name;

    public string Text => IsFailed
        ? Display.ErrorHelp(dto.Runtime.ErrorCode ?? ErrorCodes.ModelsLlmLoadFailed,
            dto.Runtime.ErrorReason is { } reason ? new Dictionary<string, string> { ["reason"] = reason } : null)
        : Loc.Text("Models.Active.Text");

    public bool IsFailed => Runtime == LlmRuntimeState.Failed;
    public bool IsLoading => Runtime == LlmRuntimeState.Loading;
    public Geometry Icon => IsFailed ? Icons.Alert : Icons.Gpu;
    public Brush IconBrush => (Brush)Application.Current.FindResource(IsFailed ? "Clipper.Error" : "Clipper.Accent");

    public string StatusText => Runtime switch
    {
        LlmRuntimeState.Loading => Loc.Text("Models.Runtime.Loading"),
        LlmRuntimeState.Loaded => Loc.Text("Models.Runtime.Loaded"),
        LlmRuntimeState.Failed => Loc.Text("Models.Runtime.Failed"),
        _ => Loc.Text("Models.Runtime.NotLoaded"),
    };

    public Brush StatusBrush => (Brush)Application.Current.FindResource(Runtime switch
    {
        LlmRuntimeState.Loading => "Clipper.Accent",
        LlmRuntimeState.Loaded => "Clipper.Active",
        LlmRuntimeState.Failed => "Clipper.Error",
        _ => "Clipper.Secondary",
    });

    long? UsedBytes => dto.Runtime.GpuMemoryBytes ?? llm.GpuMemoryBytes;

    public double MemoryPercent => Runtime == LlmRuntimeState.Loaded && UsedBytes is long used && dto.Gpu.MemoryBytes is > 0 and long total
        ? Math.Min(100, 100.0 * used / total) : 0;

    public Brush MemoryBrush => Display.KindBrush(IsFailed ? PillKind.Err : PillKind.Info);

    string Expected => llm.GpuMemoryBytes is long memory ? Display.Bytes(memory) : "—";

    public string MemoryText => Runtime switch
    {
        LlmRuntimeState.Loading => Loc.Format("Models.Runtime.LoadingText", ("size", Expected)),
        LlmRuntimeState.Loaded => Loc.Format("Models.Runtime.LoadedText",
            ("used", Display.Bytes(UsedBytes)), ("total", dto.Gpu.MemoryBytes is long total ? Display.GpuMemory(total) : "—")),
        LlmRuntimeState.Failed => Loc.Format("Models.Runtime.FailedText", ("size", Expected)),
        _ => Loc.Text(CanLoad ? "Models.Runtime.NotLoadedText" : "Models.Runtime.NotReadyText"),
    };

    /// <summary>«Cargar ahora» needs the model file, llama-server and a usable GPU (compatible, or below the floor: S11.1).</summary>
    public bool CanLoad => llm.State == PackageState.Ready && ModelsState.IsUsable(dto.Gpu.Status)
        && dto.Packages.Any(p => p.Id == ModelsState.LlamaPackage && p.State == PackageState.Ready);

    public bool ShowLoad => Runtime == LlmRuntimeState.NotLoaded;
    public bool ShowCancel => IsLoading;
    public bool ShowRelease => Runtime == LlmRuntimeState.Loaded;
    public bool ShowRetry => IsFailed;
    public bool ShowUseRecommended => IsFailed && Recommended is { State: PackageState.Ready } recommended && recommended.Id != llm.Id;
    public string UseRecommendedText => Loc.Format("Models.UseRecommended", ("name", Recommended?.Name));
    public string? RecommendedId => Recommended?.Id;
}

/// <summary>A compatible graphics card in the Models page's list (S4, screen 54 B): «name · 32 GB».</summary>
public sealed class GpuChoice(GpuDto dto)
{
    public GpuDto Dto { get; } = dto;
    public string? Uuid => Dto.Uuid;
    public string Name => Dto.MemoryBytes is long memory
        ? Loc.Format("Models.Gpu.Name", ("name", Dto.Name ?? Dto.Uuid ?? ""), ("memory", Display.GpuMemory(memory)))
        : Dto.Name ?? Dto.Uuid ?? "";
    public override string ToString() => Name;
}

/// <summary>One value of «Memoria extra» in the active model strip (M1, D259, 202 A).</summary>
public sealed class ExtraMemoryStep(ModelsState owner, int mib) : ObservableObject
{
    public int Mib => mib;
    public string Label => NameOf(mib);
    public static string NameOf(int mib) => mib == 0 ? Loc.Text("Models.ExtraMemory.None") : Loc.Format("Models.ExtraMemory.Gigabytes", ("n", mib / 1024));

    public bool IsChecked
    {
        get => owner.ExtraMemoryMib == mib;
        set { if (value) owner.ExtraMemoryMib = mib; }
    }

    public void Refresh() => Raise(string.Empty);
}

/// <summary>D283 (234 B): one value of «Peticiones a internet» in the active model strip, under its extra memory; 0 is no limit.</summary>
public sealed class WebRequestsStep(ModelsState owner, int requests) : ObservableObject
{
    public int Requests => requests;
    public string Label => requests == 0 ? Loc.Text("Models.WebRequests.NoLimit") : requests.ToString(System.Globalization.CultureInfo.CurrentCulture);

    public bool IsChecked
    {
        get => owner.WebRequests == requests;
        set { if (value) owner.WebRequests = requests; }
    }

    public void Refresh() => Raise(string.Empty);
}

/// <summary>The models as the Host reports them, shared by the first-start step (22 B), the
/// Models page (21 A), the navigation entry, the footer and the projects note (22 B2). It
/// refetches on «models.changed» and moves the progress bars on «models.progress».</summary>
public sealed class ModelsState : ObservableObject
{
    internal const string LlamaPackage = "engine.llama";
    const string EchoPackage = "audio.echo";
    static readonly (string Id, ModelRowKind Kind)[] AudioRows =
    [
        ("audio.transcription", ModelRowKind.Transcription),
        ("audio.voices", ModelRowKind.Voices),
        ("audio.sounds", ModelRowKind.Sounds),
        // S5: MossFormer2_SE_48K (D103).
        ("audio.denoise", ModelRowKind.Denoise),
        // D318: only while its option is on.
        (EchoPackage, ModelRowKind.Echo),
    ];

    readonly ShellViewModel _shell;
    readonly DispatcherTimer _clock;
    readonly Queue<(DateTime Time, long Done)> _samples = new();
    ModelsDto? _dto;
    long _done;
    long _total;
    int _version;
    bool _busy;
    bool _importing;
    string? _importError;
    GpuChoice? _selectedGpu;
    bool _choosingGpu;
    string? _gpuError;
    /// <summary>M1 (D259): the extra memory just chosen, shown before the Host answers.</summary>
    int? _chosenExtraMemory;
    /// <summary>D283: the request limit just chosen, shown before the Host answers.</summary>
    int? _chosenWebRequests;
    /// <summary>M1 (D247): the card of a model downloading to become active, whose bar the progress events move too.</summary>
    ModelRow? _pendingRow;

    public ModelsState(ShellViewModel shell) : base(followLanguage: true)
    {
        _shell = shell;
        RetryCommand = new RelayCommand(async () => await RunAsync(() => _shell.Client.StartModelsAsync()), () => !_busy);
        RetryNowCommand = new RelayCommand(async () => await RunAsync(RetryNowAsync), () => !_busy);
        LoadCommand = new RelayCommand(async () => await LoadAsync(), () => ActiveStrip?.CanLoad == true);
        ReleaseCommand = new RelayCommand(async () => await RunAsync(() => _shell.Client.ReleaseLlmAsync()), () => !_busy);
        UseCommand = new RelayCommand(async p =>
        {
            var id = p switch { LlmCard card => card.Dto.Id, string text => text, _ => null };
            if (id is not null) await RunAsync(() => _shell.Client.ActivateLlmAsync(id));
        }, _ => !_busy);
        DownloadCommand = new RelayCommand(async p =>
        {
            if (p is LlmCard card) await RunAsync(() => _shell.Client.ActivateLlmAsync(card.Dto.Id));
        }, _ => !_busy && GpuUsable);
        RemoveCommand = new RelayCommand(async p =>
        {
            if (p is LlmCard card && await _shell.Dialogs.RemoveModelAsync(_shell, card.Dto)) await RefreshAsync();
        }, _ => !_busy);
        ImportCommand = new RelayCommand(async () => await ImportAsync(), () => !_importing);
        OpenFolderCommand = new RelayCommand(() => _shell.Dialogs.OpenFolder(_dto?.Storage.Folder));
        _clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clock.Tick += (_, _) => OnClock();
    }

    public ICommand RetryCommand { get; }
    public ICommand RetryNowCommand { get; }
    public ICommand LoadCommand { get; }
    public ICommand ReleaseCommand { get; }
    public ICommand UseCommand { get; }
    public ICommand DownloadCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand ImportCommand { get; }
    public ICommand OpenFolderCommand { get; }
    public ICommand ShowDiagnosticsCommand => _shell.ShowDiagnosticsCommand;

    public ModelsDto? Dto => _dto;
    public bool Loaded => _dto is not null;
    public bool Ready => _dto?.Ready == true;
    /// <summary>D318: the option that takes out the room's echo is on, and its model is not on the PC yet.</summary>
    public bool EchoMissing => _dto?.Packages.Any(p => p.Id == EchoPackage && p.State != PackageState.Ready) == true;
    public bool Running => _dto?.Provisioning.Running == true;
    /// <summary>The connection dropped and the Host retries by itself (23 A, case 2).</summary>
    public bool Offline => Running && _dto!.Provisioning.RetryAtUtc is not null;
    public bool Paused => Offline || Running && _dto!.Provisioning.Paused;
    public bool Downloading => Running && !Ready;
    /// <summary>S11.1 (D174, 114 A): a compatible card, or one below the floor, which works with a warning.</summary>
    public bool GpuUsable => _dto is { } dto && IsUsable(dto.Gpu.Status);
    public static bool IsUsable(GpuStatus status) => status is GpuStatus.Compatible or GpuStatus.BelowFloor;
    /// <summary>The card's state shows next to its name unless it is compatible.</summary>
    public bool GpuShowState => _dto is not null && _dto.Gpu.Status != GpuStatus.Compatible;

    public IReadOnlyList<ModelRow> DownloadRows { get; private set; } = [];
    public IReadOnlyList<ModelRow> Tiles { get; private set; } = [];
    public ObservableCollection<object> LlmItems { get; } = [];
    public ActiveModelStrip? ActiveStrip { get; private set; }
    public ModelsBanner? Banner { get; private set; }

    bool AnyFailed => DownloadRows.Any(r => r.IsFailed);
    bool InstallingNow => DownloadRows.Any(r => r.State is ModelRowState.Installing or ModelRowState.Checking);

    // ------------------------------------------------------------------ GPU line and totals

    public string GpuName
    {
        get
        {
            var gpu = _dto?.Gpu;
            if (gpu?.Name is null) return Loc.Text("Models.Gpu.NotFound");
            return gpu.MemoryBytes is long memory ? Loc.Format("Models.Gpu.Name", ("name", gpu.Name), ("memory", Display.GpuMemory(memory))) : gpu.Name;
        }
    }

    // ------------------------------------------------------------------ the graphics card choice (S4, 54 B)

    /// <summary>Every compatible NVIDIA card; a list shows only when there is more than one (D87 point 10).</summary>
    public IReadOnlyList<GpuChoice> GpuChoices { get; private set; } = [];
    public bool CanChooseGpu => GpuChoices.Count > 1;

    /// <summary>The card Clipper uses; choosing another tells the Host at once.</summary>
    public GpuChoice? SelectedGpu
    {
        get => _selectedGpu;
        set
        {
            if (value is null || value == _selectedGpu) return;
            _selectedGpu = value;
            Raise();
            if (value.Uuid is { } uuid && uuid != (_dto?.ChosenGpu ?? _dto?.Gpu.Uuid)) _ = ChooseGpuAsync(uuid);
        }
    }

    /// <summary>The NVIDIA cards that are not offered, named in a muted note.</summary>
    public string IncompatibleGpusText
    {
        get
        {
            var others = (_dto?.Gpus ?? []).Where(g => !IsUsable(g.Status) && g.Name is not null).Select(g => g.Name!).ToList();
            return !CanChooseGpu || others.Count == 0 ? ""
                : Loc.Plural("Models.Gpu.Others", others.Count, ("names", string.Join(Loc.Text("Models.Gpu.NamesSeparator"), others)));
        }
    }

    /// <summary>A failed choice, shown under the list (S0: the error at the action).</summary>
    public string? GpuError
    {
        get => _gpuError;
        private set => Set(ref _gpuError, value);
    }

    async Task ChooseGpuAsync(string uuid)
    {
        if (_choosingGpu) return;
        _choosingGpu = true;
        GpuError = null;
        try
        {
            var version = ++_version;
            var result = await _shell.Client.ChooseGpuAsync(uuid);
            if (version == _version) Apply(result);
        }
        catch (HostApiException ex)
        {
            GpuError = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
            await RefreshAsync(refreshGpu: true);
        }
        finally
        {
            _choosingGpu = false;
        }
    }

    // ------------------------------------------------------------------ the language model's extra memory (M1, D259, 202 A)

    public IReadOnlyList<ExtraMemoryStep> ExtraMemorySteps { get; private set; } = [];

    /// <summary>The system memory for what the model has already read, in MiB; choosing another tells the Host at once.</summary>
    public int ExtraMemoryMib
    {
        get => _chosenExtraMemory ?? _dto?.ExtraMemoryMib ?? LlmExtraMemory.DefaultMib;
        set
        {
            if (value == ExtraMemoryMib) return;
            _chosenExtraMemory = value;
            RaiseExtraMemory();
            _ = ChooseExtraMemoryAsync(value);
        }
    }

    /// <summary>Under the steps: the recommended value, or that a loaded model keeps the memory it was loaded with.</summary>
    public string ExtraMemoryNote => _dto?.Runtime.ExtraMemoryMib is int loaded && loaded != ExtraMemoryMib
        ? Loc.Text("Models.ExtraMemory.Pending")
        : Loc.Format("Models.ExtraMemory.Recommended", ("size", ExtraMemoryStep.NameOf(LlmExtraMemory.DefaultMib)));

    async Task ChooseExtraMemoryAsync(int mib)
    {
        try
        {
            var version = ++_version;
            var result = await _shell.Client.SetLlmExtraMemoryAsync(mib);
            // A later choice is still on its way: its own answer follows.
            if (_chosenExtraMemory == mib) _chosenExtraMemory = null;
            if (version == _version) Apply(result);
            else await RefreshAsync();
        }
        catch (HostApiException ex)
        {
            if (_chosenExtraMemory == mib) _chosenExtraMemory = null;
            _shell.ShowError(ex);
            await RefreshAsync();
            RaiseExtraMemory();
        }
    }

    // ------------------------------------------------------------------ the assistant's requests to the internet (D283, 234 B)

    public IReadOnlyList<WebRequestsStep> WebRequestsSteps { get; private set; } = [];

    public int WebRequests
    {
        get => _chosenWebRequests ?? _dto?.WebRequests ?? LlmWebRequests.Default;
        set
        {
            if (value == WebRequests) return;
            _chosenWebRequests = value;
            RaiseWebRequests();
            _ = ChooseWebRequestsAsync(value);
        }
    }

    public string WebRequestsNote => Loc.Text(WebRequests == 0 ? "Models.WebRequests.Note.NoLimit" : "Models.WebRequests.Note");

    async Task ChooseWebRequestsAsync(int requests)
    {
        try
        {
            var version = ++_version;
            var result = await _shell.Client.SetWebRequestsAsync(requests);
            if (_chosenWebRequests == requests) _chosenWebRequests = null;
            if (version == _version) Apply(result);
            else await RefreshAsync();
        }
        catch (HostApiException ex)
        {
            if (_chosenWebRequests == requests) _chosenWebRequests = null;
            _shell.ShowError(ex);
            await RefreshAsync();
            RaiseWebRequests();
        }
    }

    void RaiseWebRequests()
    {
        Raise(nameof(WebRequests));
        Raise(nameof(WebRequestsNote));
        foreach (var step in WebRequestsSteps) step.Refresh();
    }

    void RaiseExtraMemory()
    {
        Raise(nameof(ExtraMemoryMib));
        Raise(nameof(ExtraMemoryNote));
        foreach (var step in ExtraMemorySteps) step.Refresh();
    }

    void BuildGpuChoices(ModelsDto dto)
    {
        var compatible = (dto.Gpus ?? []).Where(g => IsUsable(g.Status) && g.Uuid is not null).ToList();
        // The same cards keep their entries, so the open list and its selection stay.
        if (!compatible.Select(g => g.Uuid).SequenceEqual(GpuChoices.Select(c => c.Uuid))
            || compatible.Zip(GpuChoices).Any(p => p.First != p.Second.Dto))
            GpuChoices = compatible.Select(g => new GpuChoice(g)).ToList();
        var chosen = dto.ChosenGpu ?? dto.Gpu.Uuid;
        _selectedGpu = GpuChoices.FirstOrDefault(c => c.Uuid == chosen) ?? GpuChoices.FirstOrDefault();
    }

    public string GpuStateText => _dto?.Gpu.Status switch
    {
        GpuStatus.Compatible => Loc.Text("Models.Gpu.Compatible"),
        GpuStatus.DriverTooOld => Loc.Text("Models.Gpu.OldDriver"),
        GpuStatus.BelowFloor => Loc.Text("Models.Gpu.BelowFloor"),
        _ => Loc.Text("Models.Gpu.Incompatible"),
    };

    public Brush GpuStateBrush => (Brush)Application.Current.FindResource(_dto?.Gpu.Status switch
    {
        GpuStatus.Compatible => "Clipper.Active", GpuStatus.BelowFloor => "Clipper.Warning", _ => "Clipper.Error",
    });
    public Brush GpuIconBrush => (Brush)Application.Current.FindResource(_dto?.Gpu.Status switch
    {
        GpuStatus.Compatible => "Clipper.Accent", GpuStatus.BelowFloor => "Clipper.Warning", _ => "Clipper.Error",
    });

    /// <summary>«Descarga 7,8 GB · ocupa ≈ 12,2 GB»: what is downloaded, and what the engine
    /// and the models take once installed.</summary>
    public string TotalsText => _dto is not { } dto ? "" : Loc.Format("Models.Totals",
        ("download", Display.Gigabytes(dto.Provisioning.TotalBytes)),
        ("disk", Display.Bytes(dto.Storage.InstalledBytes)));

    public string DriveText => Loc.Format("Common.DriveFree", ("drive", _dto?.Storage.DriveName ?? ""), ("free", Display.Bytes(_dto?.Storage.FreeBytes)));

    // ------------------------------------------------------------------ progress

    public double Percent => _total > 0 ? Math.Min(100.0 * _done / _total, Ready ? 100 : 99) : 0;
    public string PercentText => Display.Percent(Percent);

    string? TimeLeft
    {
        get
        {
            if (_samples.Count < 2) return null;
            var (firstTime, firstDone) = _samples.Peek();
            var (lastTime, lastDone) = _samples.Last();
            var seconds = (lastTime - firstTime).TotalSeconds;
            if (seconds < 3 || lastDone <= firstDone) return null;
            var remaining = (_total - _done) / ((lastDone - firstDone) / seconds);
            return remaining < 60 ? Loc.Text("Models.Progress.UnderMinute") : Loc.Plural("Models.Progress.Minutes", (int)Math.Ceiling(remaining / 60));
        }
    }

    string Left => InstallingNow || _done >= _total ? Loc.Text("Models.Progress.Installing") : TimeLeft ?? Loc.Text("Models.Progress.Estimating");

    string? Tail => Running ? (Paused ? Loc.Text("Models.Progress.Paused") : Left)
        : _dto?.Provisioning.ErrorCode is not null || AnyFailed ? Loc.Text("Models.Progress.Stopped") : null;

    /// <summary>«Descargado 4,1 de 8,4 GB · 49 % · quedan unos 6 min».</summary>
    public string ProgressLine
    {
        get
        {
            if (Ready) return Loc.Format("Models.Progress.Done", ("total", Display.Gigabytes(_total)));
            var line = Loc.Format("Models.Progress.Line", ("done", Display.Gigabytes(_done)), ("total", Display.Gigabytes(_total)), ("percent", PercentText));
            return Tail is { } tail ? Loc.Format("Models.Join", ("first", line), ("second", tail)) : line;
        }
    }

    /// <summary>The «Modelos» entry's tooltip while the models download (22 B2).</summary>
    public string? NavTooltip => !Downloading ? null : Paused
        ? Loc.Format("Nav.Models.TooltipPaused", ("done", Display.Gigabytes(_done)), ("total", Display.Gigabytes(_total)))
        : Loc.Format("Nav.Models.Tooltip", ("done", Display.Gigabytes(_done)), ("total", Display.Gigabytes(_total)), ("left", Left));

    public string NavPercentText => Loc.Format("Nav.Models.Progress", ("percent", PercentText));

    /// <summary>The footer status while the models download, on every page but the first start.</summary>
    public string? FooterStatus => !Downloading ? null
        : Loc.Format(Paused ? "Footer.Status.DownloadPaused" : "Footer.Status.Downloading", ("percent", PercentText));

    public string ProjectsNoteTitle => Loc.Format("Projects.Downloading.Title", ("percent", PercentText));

    // ------------------------------------------------------------------ first-start step texts

    public string FirstStartHint => Loaded && !GpuUsable ? Loc.Text("FirstStart.Models.NoGpuHint")
        : Offline ? Loc.Text("FirstStart.Models.OfflineHint")
        : Loc.Text("FirstStart.Models.LaterHint");

    string[] InfoParts => Loc.Text("FirstStart.Models.Info").Split("{models}");
    public string InfoBefore => InfoParts[0];
    public string InfoAfter => InfoParts.Length > 1 ? InfoParts[1] : "";
    public bool ShowFirstStartInfo => Banner is null || Banner.IsGpuWarning;

    /// <summary>M1 (173 A, 174 B): under the active language model's row, why it will be slower on this card, or that this PC has
    /// too little system memory for it (that note takes the slowness note's place).</summary>
    public string? LlmNote { get; private set; }
    public bool LlmNoteIsMemory { get; private set; }
    public Geometry LlmNoteIcon => LlmNoteIsMemory ? Icons.Memory : Icons.Alert;

    /// <summary>M1 (173 A): while the recommended model is not downloaded yet, the catalog model that fits whole on this card, to
    /// download in its place.</summary>
    public LlmDto? Instead { get; private set; }
    public string PreferSpeedText => Instead is { } other
        ? Loc.Format("FirstStart.Models.PreferSpeed", ("name", other.Name), ("size", Display.Gigabytes(other.SizeBytes))) : "";
    public string InsteadText => Instead is { } other ? Loc.Format("FirstStart.Models.DownloadInstead", ("name", other.Name)) : "";

    /// <summary>M1 (174 B): «Necesita 32 GB de memoria del sistema y este PC tiene 16 GB.»</summary>
    public string MemoryNote(LlmDto llm) => Loc.Format("Models.Llm.SystemMemoryShort",
        ("need", Display.SystemMemory(llm.MinSystemMemoryBytes)), ("have", Display.SystemMemory(_dto?.SystemMemoryBytes)));

    // ------------------------------------------------------------------ Models page texts

    public string IncludedText
    {
        get
        {
            var verified = Tiles.Count(t => t.IsVerified);
            return verified == Tiles.Count
                ? Loc.Format("Models.Included.AllVerified", ("count", verified))
                : Loc.Format("Models.Included.SomeVerified", ("count", verified), ("total", Tiles.Count));
        }
    }

    public bool IncludedAllVerified => Tiles.Count > 0 && Tiles.All(t => t.IsVerified);

    /// <summary>The Models page shows the overall progress until everything is verified.</summary>
    public bool ShowProgressLine => Loaded && !Ready;

    public string StorageFolder => _dto?.Storage.Folder ?? "";
    public string StorageText => Loc.Format("Models.Storage.Text",
        ("used", Display.Bytes(_dto?.Storage.UsedBytes ?? 0)), ("drive", _dto?.Storage.DriveName ?? ""), ("free", Display.Bytes(_dto?.Storage.FreeBytes)));

    public bool Importing
    {
        get => _importing;
        private set { if (Set(ref _importing, value)) CommandManager.InvalidateRequerySuggested(); }
    }

    public string? ImportError
    {
        get => _importError;
        private set => Set(ref _importError, value);
    }

    // ------------------------------------------------------------------ refresh and events

    public async Task RefreshAsync(bool refreshGpu = false)
    {
        var version = ++_version;
        try
        {
            var dto = await _shell.Client.ModelsAsync(refreshGpu);
            // A later refresh or command result is newer: let it win.
            if (version == _version) Apply(dto);
        }
        catch (HostApiException)
        {
            // An unreachable Host has its own banner; the next availability refreshes again.
        }
    }

    /// <summary>Starts or resumes the download when something is missing and the GPU can run
    /// it (D61). After a problem, only the first-start step retries by itself; the Models page
    /// leaves that to the banner's or the row's «Reintentar».</summary>
    public async Task StartIfNeededAsync(bool retryProblems)
    {
        await RefreshAsync(refreshGpu: true);
        if (_dto is not { } dto || dto.Ready || !GpuUsable) return;
        if (dto.Provisioning.Running && !dto.Provisioning.Paused) return;
        if (!retryProblems && (dto.Provisioning.ErrorCode is not null || AnyFailed)) return;
        await RunAsync(() => _shell.Client.StartModelsAsync());
    }

    /// <summary>«models.progress»: moves the bars without asking the Host. Downloads run one at
    /// a time, so the bytes since the last report belong to the row that is downloading.</summary>
    public void OnProgress(long done, long total)
    {
        if (_dto is null) return;
        _done = done;
        _total = total;
        var now = DateTime.UtcNow;
        // A gap (an installation, a lost connection) would make the speed look slower than it is.
        if (_samples.Count > 0 && (done < _samples.Last().Done || now - _samples.Last().Time > TimeSpan.FromSeconds(10))) _samples.Clear();
        _samples.Enqueue((now, done));
        while (_samples.Count > 2 && now - _samples.Peek().Time > TimeSpan.FromSeconds(30)) _samples.Dequeue();
        var delta = done - _dto.Provisioning.DoneBytes;
        if ((DownloadRows.FirstOrDefault(r => r.State == ModelRowState.Downloading) ?? (_pendingRow is { State: ModelRowState.Downloading } pending ? pending : null)) is { } live)
            live.Done = Math.Clamp(live.BaseDone + delta, live.BaseDone, Math.Max(live.BaseDone, live.Size));
        RaiseProgress();
    }

    void RaiseProgress()
    {
        Raise(nameof(Percent));
        Raise(nameof(PercentText));
        Raise(nameof(ProgressLine));
        Raise(nameof(NavTooltip));
        Raise(nameof(NavPercentText));
        Raise(nameof(FooterStatus));
        Raise(nameof(ProjectsNoteTitle));
        _shell.OnModelsChanged();
    }

    /// <summary>The retry countdown; the Host raises «models.changed» when the download resumes.</summary>
    void OnClock() => Banner?.Tick();

    protected override void OnLanguageChanged()
    {
        if (_dto is not null) Rebuild();
        base.OnLanguageChanged();
    }

    void Apply(ModelsDto dto)
    {
        _dto = dto;
        _done = dto.Provisioning.DoneBytes;
        _total = dto.Provisioning.TotalBytes;
        if (!Running || Paused) _samples.Clear();
        Rebuild();
        if (Offline) _clock.Start();
        else _clock.Stop();
        Raise(string.Empty);
        _shell.OnModelsChanged();
        CommandManager.InvalidateRequerySuggested();
    }

    void Rebuild()
    {
        var dto = _dto!;
        var offline = Offline;
        var rows = new List<ModelRow> { GroupRow(dto, offline, ModelGroups.Engine, ModelRowKind.Engine) };
        // S3: FFmpeg, Deno and yt-dlp as one row, after the engine (sheet 41, case 9).
        if (dto.Packages.Any(p => p.Group == ModelGroups.Tools)) rows.Add(GroupRow(dto, offline, ModelGroups.Tools, ModelRowKind.Tools));
        foreach (var (id, kind) in AudioRows)
            if (dto.Packages.FirstOrDefault(p => p.Id == id) is { } package)
                rows.Add(new ModelRow(this, kind, null, package.DownloadBytes, package.DoneBytes, Map(package.State, offline, false),
                    package.ErrorCode, ArgsFor(dto, package.ErrorCode)));
        Tiles = rows.ToList();
        // The same values keep their steps, so the focus stays on them.
        var extraMemory = dto.ExtraMemoryChoicesMib ?? LlmExtraMemory.ChoicesMib;
        if (!extraMemory.SequenceEqual(ExtraMemorySteps.Select(s => s.Mib))) ExtraMemorySteps = extraMemory.Select(mib => new ExtraMemoryStep(this, mib)).ToList();
        foreach (var step in ExtraMemorySteps) step.Refresh();
        var webRequests = dto.WebRequestsChoices ?? LlmWebRequests.Choices;
        if (!webRequests.SequenceEqual(WebRequestsSteps.Select(s => s.Requests))) WebRequestsSteps = webRequests.Select(n => new WebRequestsStep(this, n)).ToList();
        RaiseWebRequests();

        var active = dto.Llms.FirstOrDefault(l => l.Active);
        var recommended = dto.Llms.FirstOrDefault(l => l.Recommended);
        // M1 (173 A): the active model's note under its row, and the model that fits whole on this card while the recommended one
        // is not downloaded yet.
        LlmNoteIsMemory = active is { SystemMemoryShort: true };
        LlmNote = active is null ? null : LlmNoteIsMemory ? MemoryNote(active) : active.SlowerOnThisCard ? Loc.Text("Models.Llm.SlowerOnThisCard") : null;
        Instead = active is { Recommended: true } && active.State != PackageState.Ready && (active.SlowerOnThisCard || active.SystemMemoryShort)
            ? dto.Llms.Where(l => l.Source == LlmSource.Recommended && !l.Active && !l.SlowerOnThisCard && !l.SystemMemoryShort)
                .OrderByDescending(l => l.SuggestedForThisPc).FirstOrDefault()
            : null;
        ModelRow? llmRow = active is null ? null
            : new ModelRow(this, ModelRowKind.Llm, active, active.SizeBytes, active.DoneBytes,
                Map(active.State, offline, active.Source == LlmSource.Imported), active.ErrorCode, ArgsFor(dto, active.ErrorCode)) { HasNoteBelow = LlmNote is not null };
        // M1 (174 B): on a PC short of system memory the suggested model is the one downloaded; the recommended one is listed above
        // it, greyed, with the reason and «Descargarlo igualmente».
        if (active is { SuggestedForThisPc: true } && recommended is { SystemMemoryShort: true, Active: false, ActivatesWhenReady: false }
            && recommended.State != PackageState.Ready)
            rows.Add(new ModelRow(this, ModelRowKind.Llm, recommended, recommended.SizeBytes, 0, ModelRowState.Missing, null, null)
            {
                NotDownloaded = true, Note = MemoryNote(recommended), AnywayCommand = UseCommand,
            });
        if (llmRow is not null) rows.Add(llmRow);
        DownloadRows = rows;

        LlmItems.Clear();
        _pendingRow = null;
        // The recommended model first, then the rest of the catalog, then the imported ones.
        foreach (var llm in dto.Llms.OrderByDescending(l => l.Recommended).ThenByDescending(l => l.Source == LlmSource.Recommended))
        {
            // An imported model that lacks one of its files says so on its card, active or not. M1 (D247): a model downloading to
            // become active shows its download as the active one does.
            var row = llm.State == PackageState.Ready ? null
                : llm.Active ? llmRow
                : llm.ActivatesWhenReady ? _pendingRow = new ModelRow(this, ModelRowKind.Llm, llm, llm.SizeBytes, llm.DoneBytes,
                    Map(llm.State, offline, false), llm.ErrorCode, ArgsFor(dto, llm.ErrorCode))
                : llm.Source == LlmSource.Imported ? new ModelRow(this, ModelRowKind.Llm, llm, llm.SizeBytes, llm.DoneBytes, ModelRowState.Missing, null, null)
                : null;
            LlmItems.Add(new LlmCard(this, llm, row));
        }
        LlmItems.Add(new ImportTile(this));

        ActiveStrip = active is null ? null : new ActiveModelStrip(this, dto, active);
        Banner = BuildBanner(dto);
        BuildGpuChoices(dto);
    }

    static IReadOnlyDictionary<string, string>? ArgsFor(ModelsDto dto, string? code) =>
        code is not null && dto.Provisioning.ErrorCode == code ? dto.Provisioning.ErrorArgs : null;

    static ModelRowState Map(PackageState state, bool offline, bool imported) => state switch
    {
        PackageState.Ready => imported ? ModelRowState.Ready : ModelRowState.Verified,
        PackageState.Downloading => offline ? ModelRowState.Offline : ModelRowState.Downloading,
        PackageState.Installing => ModelRowState.Installing,
        PackageState.Checking => ModelRowState.Checking,
        PackageState.Paused => ModelRowState.Paused,
        PackageState.Failed => ModelRowState.Failed,
        PackageState.Waiting => ModelRowState.Waiting,
        _ => ModelRowState.Missing,
    };

    /// <summary>The engine's four parts (Python, llama-server, the packages and their check on
    /// the GPU) as one row: its size is their downloads, and it is verified only when all four are.
    /// The acquisition tools (S3) are one row the same way.</summary>
    ModelRow GroupRow(ModelsDto dto, bool offline, string group, ModelRowKind kind)
    {
        var parts = dto.Packages.Where(p => p.Group == group).ToList();
        var failed = parts.FirstOrDefault(p => p.State == PackageState.Failed);
        bool Any(PackageState state) => parts.Any(p => p.State == state);
        var state =
            parts.Count > 0 && parts.All(p => p.State == PackageState.Ready) ? ModelRowState.Verified
            : failed is not null ? ModelRowState.Failed
            : Any(PackageState.Downloading) ? (offline ? ModelRowState.Offline : ModelRowState.Downloading)
            : Any(PackageState.Installing) ? ModelRowState.Installing
            : Any(PackageState.Checking) ? ModelRowState.Checking
            : Any(PackageState.Paused) ? ModelRowState.Paused
            // Downloaded and installed; the check on the GPU runs once everything else is there.
            : parts.Where(p => p.DownloadBytes > 0).All(p => p.State == PackageState.Ready) ? ModelRowState.Installed
            : Any(PackageState.Waiting) ? ModelRowState.Waiting
            : ModelRowState.Missing;
        return new ModelRow(this, kind, null, parts.Sum(p => p.DownloadBytes), parts.Sum(p => p.DoneBytes), state,
            failed?.ErrorCode, ArgsFor(dto, failed?.ErrorCode));
    }

    /// <summary>S0's rule (16 A, D65): the whole download or Clipper gets a banner; one model,
    /// its row. The GPU comes first, since nothing else can start without it (D61).</summary>
    ModelsBanner? BuildBanner(ModelsDto dto)
    {
        var provisioning = dto.Provisioning;
        if (!IsUsable(dto.Gpu.Status))
        {
            var help = Display.ErrorHelp(ErrorCodes.ModelsGpuUnavailable, null);
            return new ModelsBanner(() => help) { Icon = Icons.Gpu, Title = Display.ErrorTitle(ErrorCodes.ModelsGpuUnavailable) };
        }
        if (provisioning.ErrorCode == ErrorCodes.ModelsDiskSpaceInsufficient && !provisioning.Running)
        {
            var (title, message) = DiskTexts(provisioning.ErrorArgs);
            return new ModelsBanner(() => message)
            {
                Title = title, RetryText = Loc.Text("Banner.Retry"), RetryCommand = RetryCommand, DiagnosticsCommand = ShowDiagnosticsCommand,
            };
        }
        if (Offline)
        {
            var help = Display.ErrorHelp(ErrorCodes.ModelsDownloadInterrupted, null);
            return new ModelsBanner(() => help + " " + RetryCountdown())
            {
                IsWarning = true, Icon = Icons.WifiOff, Title = Display.ErrorTitle(ErrorCodes.ModelsDownloadInterrupted),
                RetryText = Loc.Text("Models.Banner.RetryNow"), RetryCommand = RetryNowCommand, DiagnosticsCommand = ShowDiagnosticsCommand,
            };
        }
        // A failure no row can show, such as an unexpected one before any model started.
        if (provisioning.ErrorCode is { } code && !provisioning.Running && !AnyFailed)
        {
            var help = Display.ErrorHelp(code, provisioning.ErrorArgs);
            return new ModelsBanner(() => help)
            {
                Title = Display.ErrorTitle(code, provisioning.ErrorArgs), RetryText = Loc.Text("Banner.Retry"),
                RetryCommand = RetryCommand, DiagnosticsCommand = ShowDiagnosticsCommand,
            };
        }
        // S11.1 (D174, 114 A): a card below the floor works, with an amber warning that stays while nothing more urgent shows.
        if (dto.Gpu.Status == GpuStatus.BelowFloor)
        {
            var text = Loc.Text("Models.Gpu.BelowFloorBanner.Text");
            return new ModelsBanner(() => text)
            {
                IsWarning = true, IsGpuWarning = true, Icon = Icons.Alert, Title = Loc.Text("Models.Gpu.BelowFloorBanner.Title"),
            };
        }
        return null;
    }

    string RetryCountdown()
    {
        var retry = _dto?.Provisioning.RetryAtUtc;
        var seconds = retry is { } at ? (int)Math.Ceiling((at - DateTimeOffset.UtcNow).TotalSeconds) : 0;
        return seconds > 0 ? Loc.Format("Models.Banner.Retrying", ("seconds", seconds)) : Loc.Text("Models.Banner.RetryingNow");
    }

    /// <summary>The disk-space banner with sizes, from the Host's byte counts (23 A, case 1).</summary>
    static (string Title, string Message) DiskTexts(IReadOnlyDictionary<string, string> args)
    {
        if (!long.TryParse(args.GetValueOrDefault("free"), out var free) || !long.TryParse(args.GetValueOrDefault("needed"), out var needed))
            return (Display.ErrorTitle(ErrorCodes.ModelsDiskSpaceInsufficient, args), Display.ErrorHelp(ErrorCodes.ModelsDiskSpaceInsufficient, args));
        // Rounded up to a tenth of a GB, so freeing what it says is always enough.
        const double Tenth = 1024.0 * 1024 * 1024 / 10;
        var missing = (long)(Math.Ceiling(Math.Max(0, needed - free) / Tenth) * Tenth);
        return (Loc.Format("Models.Banner.Disk.Title", ("drive", args.GetValueOrDefault("drive") ?? "")),
            Loc.Format("Models.Banner.Disk.Text", ("needed", Display.Bytes(needed)), ("free", Display.Bytes(free)), ("missing", Display.Bytes(missing))));
    }

    // ------------------------------------------------------------------ commands

    /// <summary>A command's answer obtained elsewhere (175 A's «Descargar y usar»): it is newer than any read in flight.</summary>
    public void ApplyResult(ModelsDto dto)
    {
        ++_version;
        Apply(dto);
    }

    /// <summary>M1 (D245, 175 A): «Ahora no», or closing the notice: the recommended model is not offered again.</summary>
    public Task DismissOfferAsync() => RunAsync(() => _shell.Client.DismissRecommendedOfferAsync());

    async Task RunAsync(Func<Task<ModelsDto>> action)
    {
        if (_busy) return;
        _busy = true;
        CommandManager.InvalidateRequerySuggested();
        try
        {
            var version = ++_version;
            var result = await action();
            if (version == _version) Apply(result);
        }
        catch (HostApiException ex) when (ex.Code is ErrorCodes.ModelsGpuUnavailable or ErrorCodes.ModelsLlmLoadFailed)
        {
            // The page shows these itself: the GPU banner, or the strip's failed state.
            await RefreshAsync(refreshGpu: ex.Code == ErrorCodes.ModelsGpuUnavailable);
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
            await RefreshAsync();
        }
        finally
        {
            _busy = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>«Reintentar ahora» skips the wait: pausing ends it, and starting resumes
    /// where the download stopped.</summary>
    async Task<ModelsDto> RetryNowAsync()
    {
        await _shell.Client.PauseModelsAsync();
        return await _shell.Client.StartModelsAsync();
    }

    /// <summary>«Cargar ahora» (D66). It can take a while, so it does not block the other
    /// actions: «Cancelar» releases the model, which stops the load at once.</summary>
    async Task LoadAsync()
    {
        try
        {
            var version = ++_version;
            var result = await _shell.Client.LoadLlmAsync();
            if (version == _version) Apply(result);
        }
        catch (HostApiException ex) when (ex.Code == ErrorCodes.ModelsLlmLoadFailed)
        {
            await RefreshAsync();
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
            await RefreshAsync();
        }
    }

    async Task ImportAsync()
    {
        var path = _shell.Dialogs.PickFile(Loc.Text("Models.Import.DialogTitle"), Loc.Text("Models.Import.Filter"));
        if (path is null) return;
        Importing = true;
        ImportError = null;
        try
        {
            var version = ++_version;
            var result = await _shell.Client.ImportLlmAsync(path);
            if (version == _version) Apply(result);
        }
        catch (HostApiException ex) when (ex.Code is ErrorCodes.ModelsImportInvalid or ErrorCodes.ModelsImportPartMissing)
        {
            // The error at the action (S0, D58): under the tile that started it.
            ImportError = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
        }
        finally
        {
            Importing = false;
        }
    }
}

/// <summary>First start, step 2 of 3 (screen 22 B): the download starts when the step appears, and
/// «Continuar» works at once while it goes on in the background (D65); step 3 is the templates (N1).</summary>
public sealed class FirstStartModelsViewModel : ObservableObject
{
    public FirstStartModelsViewModel(ShellViewModel shell, FirstStartViewModel step1) : base(followLanguage: true)
    {
        Models = shell.Models;
        BackCommand = new RelayCommand(() => shell.ShowFirstStart(step1));
        ContinueCommand = new RelayCommand(() => shell.ShowFirstStartTemplates(step1));
        _ = Models.StartIfNeededAsync(retryProblems: true);
    }

    public ModelsState Models { get; }
    public ICommand BackCommand { get; }
    public ICommand ContinueCommand { get; }
}

/// <summary>The global Models page (screen 21 A).</summary>
public sealed class ModelsPageViewModel(ShellViewModel shell) : ObservableObject
{
    public ModelsState Models => shell.Models;

    public Task ShowAsync() => Models.StartIfNeededAsync(retryProblems: false);
}
