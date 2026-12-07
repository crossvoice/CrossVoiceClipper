using System.Collections.ObjectModel;
using System.Text;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>Texts shared by the Extraction tab and the Library (S5, screens 61 A and 62 A).</summary>
public static class ExtractionText
{
    /// <summary>«Mando», «Mando y Cara Dune», «Mando, Greef Karga y Cara Dune» or «A, B, C y 3 más».</summary>
    public static string Names(IReadOnlyList<string> names, int max = 4)
    {
        if (names.Count == 0) return "";
        if (names.Count == 1) return names[0];
        if (names.Count <= max)
            return Loc.Format("Extraction.Names.And", ("first", string.Join(", ", names.Take(names.Count - 1))), ("last", names[^1]));
        return Loc.Plural("Extraction.Names.More", names.Count - (max - 1), ("names", string.Join(", ", names.Take(max - 1))));
    }

    /// <summary>The time left as a tile shows it: «18 min», «1 h 5 min», «Menos de 1 min» or «—».</summary>
    public static string TimeLeft(double? seconds) => seconds is not double value || value <= 0 ? "—"
        : value < 60 ? Loc.Text("Extraction.Tile.LessThanMinute")
        : SourceText.Total((long)(value * 1000));

    /// <summary>«Unos 25 min para 8 fuentes en esta tarjeta gráfica» (before «Extraer»).</summary>
    public static string Estimate(double? seconds, int sources)
    {
        if (seconds is not double value || value <= 0 || sources <= 0) return "";
        var count = Loc.Plural("Project.Sources.Count", sources);
        if (value < 60) return Loc.Format("Extraction.EstimateShort", ("sources", count));
        return Loc.Format(value >= 3600 ? "Extraction.EstimateHours" : "Extraction.Estimate", ("time", SourceText.Total((long)(value * 1000))), ("sources", count));
    }
}

/// <summary>The «Modelo local» box (the prototype's model console): the model's activity and its finished
/// responses as text, each line's fragment, category and literal reason, and for checks whether it fits.</summary>
public static class ModelConsoleText
{
    public static string Activity(ModelActivity activity, bool active) => Loc.Text(activity switch
    {
        ModelActivity.Loading => "ModelConsole.Activity.Loading",
        ModelActivity.Classifying => "ModelConsole.Activity.Classifying",
        ModelActivity.Checking => "ModelConsole.Activity.Checking",
        ModelActivity.Translating => "ModelConsole.Activity.Translating",
        _ => active ? "ModelConsole.Activity.Idle" : "ModelConsole.Activity.Done",
    });

    public static string Format(ExtractionConsoleDto? console)
    {
        if (console is null || console.Responses.Count == 0) return Loc.Text("ModelConsole.Empty");
        var text = new StringBuilder();
        if (console.Trimmed) text.AppendLine(Loc.Text("ModelConsole.Trimmed")).AppendLine();
        var shown = 0;
        foreach (var response in console.Responses)
        {
            // S9 (sheet 93 case 7): the answers kept from before a restart end with a line that says so.
            if (shown++ == console.Restored && console.Restored > 0) text.AppendLine(Loc.Text("ModelConsole.Restored")).AppendLine();
            if (response.Kind == ModelResponseKind.Retry)
            {
                text.AppendLine(Loc.Format("ModelConsole.Retry", ("attempt", response.Attempt))).AppendLine();
                continue;
            }
            var header = new List<string>
            {
                response.Kind == ModelResponseKind.Classification
                    ? Loc.Format("ModelConsole.Classification", ("batch", response.Batch), ("batches", response.Batches))
                    : Loc.Format("ModelConsole.Check", ("number", response.Batch)),
            };
            if (response.Attempt > 1) header.Add(Loc.Format("ModelConsole.Attempt", ("attempt", response.Attempt)));
            if (response.OneByOne) header.Add(Loc.Text("ModelConsole.OneByOne"));
            text.AppendLine(string.Join(Loc.Text("ModelConsole.Separator"), header));
            foreach (var line in response.Lines)
            {
                text.AppendLine(Loc.Format("ModelConsole.Fragment", ("text", line.Fragment)));
                // S9: a category that is no longer known is named as such, never by its internal id.
                text.AppendLine(Loc.Format("ModelConsole.Category", ("name", line.CategoryName
                    ?? Loc.Text(line.CategoryId is null ? "ModelConsole.NoCategory" : "ModelConsole.UnknownCategory"))));
                if (line.Fits is { } fits) text.AppendLine(Loc.Format("ModelConsole.Fits", ("answer", Loc.Text(fits ? "ModelConsole.Yes" : "ModelConsole.No"))));
                if (line.Reason.Length > 0) text.AppendLine(line.Reason);
                text.AppendLine();
            }
        }
        if (console.Restored > 0 && console.Restored == console.Responses.Count) text.AppendLine(Loc.Text("ModelConsole.Restored"));
        return text.ToString().TrimEnd();
    }
}

public enum StageState { Pending, Current, Done }

/// <summary>One of a file's four stages in 61 A: Preparar, Clasificar, Limpiar ruido and Publicar. Done is
/// green with ✓, the current one blue with its progress line, a pending one grey.</summary>
public sealed class StageCell(string key) : ObservableObject
{
    StageState _state;
    int _percent;

    public StageState State => _state;
    public bool IsDone => _state == StageState.Done;
    public bool IsCurrent => _state == StageState.Current;
    public int Percent => _state switch { StageState.Done => 100, StageState.Current => _percent, _ => 0 };
    public string Text => (_state switch { StageState.Done => "✓ ", StageState.Current => "● ", _ => "○ " }) + Loc.Text(key);

    public void Set(StageState state, int percent)
    {
        if (_state == state && _percent == percent) return;
        _state = state;
        _percent = percent;
        Raise(string.Empty);
    }

    public void Relocalize() => Raise(nameof(Text));
}

/// <summary>One file of the extraction queue (61 A): its name, its four stages and what came out.</summary>
public sealed class ExtractionRow : ObservableObject
{
    readonly ExtractionViewModel _owner;
    ExtractionItemDto _dto;
    string? _error;
    bool _busy;
    bool _consoleOpen;
    ExtractionConsoleDto? _console;
    bool _consoleLoading;
    bool _consoleAgain;

    public ExtractionRow(ExtractionViewModel owner, ExtractionItemDto dto)
    {
        _owner = owner;
        _dto = dto;
        Stages = [new StageCell("Extraction.Stage.Prepare"), new StageCell("Extraction.Stage.Classify"), new StageCell("Extraction.Stage.Clean"), new StageCell("Extraction.Stage.Publish")];
        // «Reintentar» (a failed file) and «Volver a extraer» (a done one, README point 3) are the same call;
        // a second click while it runs does nothing.
        RetryCommand = new RelayCommand(async () => await RetryAsync(), () => !_busy);
        ToggleConsoleCommand = new RelayCommand(() => _owner.ToggleConsole(this));
        Apply();
        _owner.OnRowActivity(this, wasActive: false);
    }

    public Guid Id => _dto.ItemId;
    public ExtractionItemDto Dto => _dto;
    public string Name => _dto.Name;
    public bool IsNew => _dto.New;
    public IReadOnlyList<StageCell> Stages { get; }
    public bool IsFailed => _dto.Stage == ExtractionStage.Failed;
    public bool IsDone => _dto.Stage == ExtractionStage.Done;
    public ICommand RetryCommand { get; }

    /// <summary>Waiting for its turn to be prepared: only one file is prepared at a time.</summary>
    public bool IsWaitingPreparation => _dto.Stage == ExtractionStage.Preparing && _dto.Percent is null;

    // ------------------------------------------------------------------ the «Modelo local» box

    /// <summary>The file being extracted now: its row opens the «Modelo local» box.</summary>
    public bool IsActiveRow => _dto.Stage is ExtractionStage.Classifying or ExtractionStage.Cleaning or ExtractionStage.Publishing;
    /// <summary>The active file, or a finished one whose responses this session kept.</summary>
    public bool HasConsole => IsActiveRow || _dto.ModelResponses > 0;
    public bool IsConsoleOpen => _consoleOpen && HasConsole;
    public string ConsoleToggleText => Loc.Text(IsConsoleOpen ? "ModelConsole.Hide" : "ModelConsole.Show");
    public ICommand ToggleConsoleCommand { get; }
    public string ConsoleHeader => Loc.Format("ModelConsole.Header", ("activity", ModelConsoleText.Activity(_console?.Activity ?? ModelActivity.Idle, IsActiveRow)));
    public string ConsoleText => ModelConsoleText.Format(_console);

    public void OpenConsole(bool open)
    {
        if (_consoleOpen == open) return;
        _consoleOpen = open;
        Raise(nameof(IsConsoleOpen));
        Raise(nameof(ConsoleToggleText));
        if (open) _ = LoadConsoleAsync();
    }

    /// <summary>Reads the box from the Host; calls that arrive while one runs are folded into one more.</summary>
    public async Task LoadConsoleAsync()
    {
        if (_consoleLoading)
        {
            _consoleAgain = true;
            return;
        }
        _consoleLoading = true;
        try
        {
            do
            {
                _consoleAgain = false;
                if (await _owner.ConsoleAsync(Id) is { } console) ShowConsole(console);
            } while (_consoleAgain);
        }
        finally
        {
            _consoleLoading = false;
        }
    }

    public void ShowConsole(ExtractionConsoleDto console)
    {
        _console = console;
        Raise(nameof(ConsoleText));
        Raise(nameof(ConsoleHeader));
    }

    /// <summary>What the right of the row says: «En cola», «Clasificando · 62 %», «14 publicados · 5 pendientes».</summary>
    public string RightText
    {
        get
        {
            var percent = Display.Percent(_dto.Percent ?? 0);
            return _dto.Stage switch
            {
                // Only one file is prepared at a time; the others wait for their turn (my check of s5).
                ExtractionStage.Preparing when IsWaitingPreparation => Loc.Text("Extraction.Row.WaitingPreparation"),
                ExtractionStage.Preparing when _dto.New => Loc.Text("Extraction.Row.PreparingNew"),
                ExtractionStage.Preparing => Loc.Format("Extraction.Row.PreparingPercent", ("percent", percent)),
                ExtractionStage.Queued => Loc.Text("Extraction.Row.Queued"),
                ExtractionStage.Classifying => Loc.Format("Extraction.Row.Classifying", ("percent", percent)),
                ExtractionStage.Cleaning => Loc.Format("Extraction.Row.Cleaning", ("percent", percent)),
                ExtractionStage.Publishing => Loc.Format("Extraction.Row.Publishing", ("percent", percent)),
                ExtractionStage.Done when _dto.Published + _dto.Pending == 0 => Loc.Text("Extraction.Row.NoClips"),
                ExtractionStage.Done => Loc.Format("Extraction.Row.Done", ("published", Loc.Plural("Extraction.Row.Published", _dto.Published)),
                    ("pending", Loc.Plural("Extraction.Row.Pending", _dto.Pending))),
                _ => Loc.Text("Extraction.Row.Failed"),
            };
        }
    }

    public Brush RightBrush => VoiceText.BrushOf(IsFailed ? "Clipper.Error" : "Clipper.Secondary");
    public string? FailedTooltip => IsFailed ? Display.ErrorHelp(_dto.Error ?? ErrorCodes.ExtractionFailed, null) : null;

    /// <summary>«Reintentar» failed (S0: the error at the action).</summary>
    public string? Error
    {
        get => _error;
        private set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => Error is not null;

    public void Update(ExtractionItemDto dto)
    {
        var wasActive = IsActiveRow;
        _dto = dto;
        Apply();
        Raise(string.Empty);
        _owner.OnRowActivity(this, wasActive);
    }

    /// <summary>«extraction.progress»: the running stage and its line move without a refresh.</summary>
    public void UpdateProgress(ExtractionStage stage, int percent)
    {
        if (_dto.Stage == stage && _dto.Percent == percent) return;
        var wasActive = IsActiveRow;
        _dto = _dto with { Stage = stage, Percent = percent };
        Apply();
        Raise(nameof(RightText));
        Raise(nameof(IsFailed));
        Raise(nameof(IsDone));
        if (wasActive != IsActiveRow)
        {
            Raise(nameof(HasConsole));
            Raise(nameof(IsConsoleOpen));
            Raise(nameof(ConsoleHeader));
            _owner.OnRowActivity(this, wasActive);
        }
    }

    public void Relocalize()
    {
        foreach (var stage in Stages) stage.Relocalize();
        Raise(string.Empty);
    }

    /// <summary>The stages as 61 A draws them for each state of the file.</summary>
    void Apply()
    {
        var (done, current) = _dto.Stage switch
        {
            // Waiting for its turn: Preparar is still grey.
            ExtractionStage.Preparing when IsWaitingPreparation => (0, -1),
            ExtractionStage.Preparing => (0, 0),
            ExtractionStage.Queued => (1, -1),
            ExtractionStage.Classifying => (1, 1),
            ExtractionStage.Cleaning => (2, 2),
            ExtractionStage.Publishing => (3, 3),
            ExtractionStage.Done => (4, -1),
            // 61 sheet, case 5: prepared, stopped at the next stage.
            _ => (1, 1),
        };
        var percent = _dto.Stage == ExtractionStage.Failed ? 0 : _dto.Percent ?? 0;
        for (var i = 0; i < Stages.Count; i++)
            Stages[i].Set(i < done ? StageState.Done : i == current ? StageState.Current : StageState.Pending, i == current ? percent : 0);
    }

    async Task RetryAsync()
    {
        if (_busy) return;
        _busy = true;
        CommandManager.InvalidateRequerySuggested();
        Error = null;
        HostApiException? failure;
        try { failure = await _owner.RetryAsync(Id); }
        finally
        {
            _busy = false;
            CommandManager.InvalidateRequerySuggested();
        }
        if (failure is not null) Error = VoiceText.Error(failure);
    }
}

/// <summary>A recognized character in «Antes de empezar» (61, shared) with its learning meter (D93):
/// from 80 % it reads «Lista», under it «Aún aprendiendo».</summary>
public sealed class ExtractionVoiceRow(ExtractionVoiceDto dto) : ObservableObject
{
    public const double ReadyLearning = 0.8;

    public ExtractionVoiceDto Dto { get; private set; } = dto;
    public Guid Id => Dto.Id;
    public string Name => Dto.Name;
    public string Initials => Display.Initials(Dto.Name);
    public bool Ready => Dto.Learning is >= ReadyLearning;
    public string LearningText => Dto.Learning is { } learning
        ? Loc.Format("Extraction.Voice.Learning", ("percent", Math.Round(learning * 100)))
        : Loc.Text("Extraction.Voice.StillLearning");
    public string StateText => Loc.Text(Ready ? "Extraction.Voice.Ready" : "Extraction.Voice.NotReady");
    public Brush StateBrush => VoiceText.BrushOf(Ready ? "Clipper.Active" : "Clipper.Warning");

    public void Update(ExtractionVoiceDto dto)
    {
        Dto = dto;
        Raise(string.Empty);
    }

    public void Relocalize() => Raise(string.Empty);
}

/// <summary>The project's Extraction tab (S5, screen 61 A, D105): before «Extraer», what will be extracted
/// and whether it can start; once started, four totals and one row per file with its stages. It also feeds
/// the project banner: its pill («Extrayendo 4 de 9», «En pausa · 3 de 9») and its buttons (Pausar,
/// Reanudar, Cancelar), shown on every tab.</summary>
public sealed class ExtractionViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    readonly ProjectViewModel _project;
    readonly DispatcherTimer _refreshSoon;
    ExtractionDto? _data;
    bool _refreshing;
    bool _refreshAgain;
    bool _busy;
    string? _error;
    // Every command result (Extraer, Pausar, Reanudar, Cancelar, Reintentar) moves this on: a fetch that
    // started before it returned is stale and is dropped (review 4).
    int _commandStamp;
    // Fetches started, and the last one the «Extraer» error has seen: a later one clears it (review 6).
    int _fetches;
    int _errorFetch = int.MaxValue;
    // The user closed the active file's «Modelo local» box: the next active files keep it closed until the user
    // opens one again.
    bool _consoleClosedByUser;

    public ExtractionViewModel(ShellViewModel shell, ProjectViewModel project) : base(followLanguage: true)
    {
        _shell = shell;
        _project = project;
        StartCommand = new RelayCommand(async () => await StartAsync(), () => !_busy && CanStart);
        PauseCommand = new RelayCommand(async () => await ChangeAsync(id => shell.Client.PauseExtractionAsync(id)), () => !_busy);
        ResumeCommand = new RelayCommand(async () => await ChangeAsync(id => shell.Client.ResumeExtractionAsync(id)), () => !_busy);
        CancelCommand = new RelayCommand(async () => await CancelAsync(), () => !_busy);
        RetryFailedCommand = new RelayCommand(async () => await ChangeAsync(id => shell.Client.RetryFailedExtractionAsync(id)), () => !_busy);
        ShowSourcesCommand = new RelayCommand(() => project.IsSourcesTab = true);
        ShowVoicesCommand = new RelayCommand(() => project.IsVoicesTab = true);
        ShowLibraryCommand = new RelayCommand(() => project.IsLibraryTab = true);
        ShowModelsCommand = shell.ShowModelsCommand;
        BlockedCommand = new RelayCommand(() =>
        {
            switch (_data?.Blocked)
            {
                case "noPrepared": project.IsSourcesTab = true; break;
                case "noVoices": project.IsVoicesTab = true; break;
                default: shell.ShowModelsCommand.Execute(null); break;
            }
        });
        _refreshSoon = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _refreshSoon.Tick += async (_, _) => { _refreshSoon.Stop(); await RefreshAsync(); };
    }

    public Guid ProjectId => _project.Item.Id;
    public ExtractionDto? Data => _data;
    public ObservableCollection<ExtractionRow> Rows { get; } = [];
    public ObservableCollection<ExtractionVoiceRow> Voices { get; } = [];

    public ICommand StartCommand { get; }
    public ICommand PauseCommand { get; }
    public ICommand ResumeCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand RetryFailedCommand { get; }
    public ICommand ShowSourcesCommand { get; }
    public ICommand ShowVoicesCommand { get; }
    public ICommand ShowLibraryCommand { get; }
    public ICommand ShowModelsCommand { get; }
    public ICommand BlockedCommand { get; }

    // ------------------------------------------------------------------ state

    public bool Loaded => _data is not null;
    public bool IsStopped => _data is { Run: ExtractionRun.Stopped };
    public bool IsRunning => _data is { Run: ExtractionRun.Running };
    public bool IsPaused => _data is { Run: ExtractionRun.Paused };
    /// <summary>Started (running or paused): the totals and the rows show.</summary>
    public bool IsActive => IsRunning || IsPaused;
    /// <summary>61 sheet, case 7: running with every file extracted or failed; a file prepared later still joins.</summary>
    public bool IsFinished => IsRunning && _data!.Items.Count > 0 && _data.Items.All(i => i.Stage is ExtractionStage.Done or ExtractionStage.Failed);
    int DoneCount => _data?.Items.Count(i => i.Stage == ExtractionStage.Done) ?? 0;
    int FailedCount => _data?.Items.Count(i => i.Stage == ExtractionStage.Failed) ?? 0;
    /// <summary>Files the queue is through with, extracted or failed (review 5).</summary>
    int EndedCount => DoneCount + FailedCount;
    public bool CanStart => _data is { CanStart: true, Run: ExtractionRun.Stopped };
    public bool HasItems => _data is { Items.Count: > 0 };
    public bool NoItems => IsActive && !HasItems;

    // ------------------------------------------------------------------ project banner

    public bool ShowPause => IsRunning && !IsFinished;
    public bool ShowResume => IsPaused;
    public bool ShowCancel => IsPaused || IsRunning && !IsFinished;
    public bool ShowLibrary => IsFinished && DoneCount > 0;
    /// <summary>s8.3: a finished extraction with failed files offers to try them all again, not only row by row.</summary>
    public bool ShowRetryFailed => IsFinished && FailedCount > 0;
    public string RetryFailedText => Loc.Plural("Extraction.RetryFailed", FailedCount);
    /// <summary>«Renombrar» gives its place to the extraction's buttons (61 A); the «⋯» menu keeps it.</summary>
    public bool ShowRename => !IsActive;

    public bool HasPill => IsActive;
    public string PillText
    {
        get
        {
            if (_data is not { } data || !IsActive) return "";
            if (IsFinished)
                return DoneCount == 0 ? Loc.Plural("Extraction.Pill.AllFailed", FailedCount)
                    : FailedCount > 0 ? Loc.Plural("Extraction.Pill.FinishedFailed", FailedCount)
                    : Loc.Plural("Extraction.Pill.Finished", data.Items.Count);
            if (IsPaused) return Loc.Format("Extraction.Pill.Paused", ("done", EndedCount), ("total", data.Items.Count));
            return Loc.Format("Extraction.Pill.Running", ("current", Math.Min(EndedCount + 1, data.Items.Count)), ("total", data.Items.Count));
        }
    }

    /// <summary>Green when every file was extracted; amber when some failed or it is paused; red when every
    /// file failed.</summary>
    public PillKind PillKind => IsFinished ? (DoneCount == 0 ? PillKind.Err : FailedCount > 0 ? PillKind.Warn : PillKind.Ok)
        : IsPaused ? PillKind.Warn : PillKind.Info;

    // ------------------------------------------------------------------ before «Extraer» (61, shared)

    public string Title => Loc.Format("Extraction.Title", ("name", _project.Item.Name));

    /// <summary>The project was renamed or changed its template.</summary>
    public void OnProjectChanged()
    {
        Raise(nameof(Title));
        Raise(nameof(CategoriesText));
        Raise(nameof(HasCategoriesText));
    }

    IEnumerable<ExtractionItemDto> PreparedItems => _data?.Items.Where(i => i.Stage != ExtractionStage.Preparing) ?? [];
    IEnumerable<ExtractionItemDto> PreparingItems => _data?.Items.Where(i => i.Stage == ExtractionStage.Preparing) ?? [];

    public bool PreparedOk => _data is { Prepared: > 0 };
    public string PreparedTitle => PreparedOk ? Loc.Plural("Extraction.Prepared", _data!.Prepared) : Loc.Text("Extraction.Prepared.None");

    public string PreparedText
    {
        get
        {
            var parts = new List<string>();
            var prepared = PreparedItems.Select(i => i.Name).ToList();
            if (prepared.Count > 0) parts.Add(Loc.Format("Extraction.Prepared.List", ("names", ExtractionText.Names(prepared))));
            var preparing = PreparingItems.Select(i => i.Name).ToList();
            if (preparing.Count > 0) parts.Add(Loc.Plural("Extraction.Preparing", preparing.Count, ("names", ExtractionText.Names(preparing))));
            // The banner of the 61 sheet already says it when nothing is prepared.
            if (parts.Count == 0 && _data?.Blocked != "noPrepared") parts.Add(Loc.Text("Extraction.Prepared.NoneText"));
            return string.Join(" ", parts);
        }
    }

    IReadOnlyList<ExtractionVoiceDto> Recognized => _data?.Voices.Where(v => v.Recognized).ToList() ?? [];

    public bool VoicesOk => Recognized.Count > 0;
    public string VoicesTitle => VoicesOk ? Loc.Plural("Extraction.Voices", Recognized.Count) : Loc.Text("Extraction.Voices.None");

    public string VoicesText
    {
        get
        {
            var parts = new List<string>();
            if (VoicesOk) parts.Add(Loc.Format("Extraction.Prepared.List", ("names", ExtractionText.Names(Recognized.Select(v => v.Name).ToList()))));
            var missing = _data?.Voices.Where(v => !v.Recognized).Select(v => v.Name).ToList() ?? [];
            if (missing.Count > 0) parts.Add(Loc.Plural("Extraction.Voices.Missing", missing.Count, ("names", ExtractionText.Names(missing))));
            if (!VoicesOk && _data?.Blocked != "noVoices") parts.Add(Loc.Text("Extraction.Voices.NoneText"));
            return string.Join(" ", parts);
        }
    }

    public string CategoriesTitle => Loc.Plural("Extraction.Categories", _data?.ActiveCategories ?? 0);
    public string CategoriesText => _project.Item.Dto.Template is { TemplateDeleted: false } template
        ? Loc.Format("Extraction.Categories.Template", ("template", template.Name)) : "";
    public bool HasCategoriesText => CategoriesText.Length > 0;

    public Brush PreparedBrush => VoiceText.BrushOf(PreparedOk ? "Clipper.Active" : "Clipper.Muted");
    public Brush VoicesBrush => VoiceText.BrushOf(VoicesOk ? "Clipper.Active" : "Clipper.Warning");
    public Brush NoiseBrush => VoiceText.BrushOf(NoiseOn ? "Clipper.Accent" : "Clipper.Muted");

    public bool NoiseOn => _data is { NoiseReduction: true };
    public string NoiseTitle => Loc.Text(NoiseOn ? "Extraction.Noise.On" : "Extraction.Noise.Off");
    public string NoiseText => Loc.Text(NoiseOn ? "Extraction.Noise.OnText" : "Extraction.Noise.OffText");

    public string EstimateText => CanStart ? ExtractionText.Estimate(_data!.SecondsLeft, _data.Prepared) : "";
    public bool HasVoiceRows => Voices.Count > 0;

    /// <summary>«Extraer» failed (S0: the error at the action).</summary>
    public string? Error
    {
        get => _error;
        private set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => Error is not null;

    // ------------------------------------------------------------------ why «Extraer» is not possible (61 sheet)

    public bool IsBlocked => _data?.Blocked is not null;
    /// <summary>Case 9: no compatible graphics card is an error, and so is a language model that did not load
    /// (s8.1); the others are warnings.</summary>
    public bool BlockedIsError => _data?.Blocked is "noGpu" or "llmUnsupported" or "llmMemory" or "llmFailed";
    public bool BlockedIsWarning => IsBlocked && !BlockedIsError;

    public string BlockedTitle => Loc.Text(_data?.Blocked switch
    {
        "noPrepared" => "Extraction.Blocked.NoPrepared.Title",
        "noVoices" => "Extraction.Blocked.NoVoices.Title",
        "noGpu" => "Extraction.Blocked.NoGpu.Title",
        "llmUnsupported" => "Extraction.Blocked.LlmUnsupported.Title",
        "llmMemory" => "Extraction.Blocked.LlmMemory.Title",
        "llmFailed" => "Extraction.Blocked.LlmFailed.Title",
        _ => "Extraction.Blocked.NoModels.Title",
    });

    public string BlockedText => Loc.Text(_data?.Blocked switch
    {
        "noPrepared" => "Extraction.Blocked.NoPrepared.Text",
        "noVoices" => "Extraction.Blocked.NoVoices.Text",
        "noGpu" => "Extraction.Blocked.NoGpu.Text",
        "llmUnsupported" => "Extraction.Blocked.LlmUnsupported.Text",
        "llmMemory" => "Extraction.Blocked.LlmMemory.Text",
        "llmFailed" => "Extraction.Blocked.LlmFailed.Text",
        _ => "Extraction.Blocked.NoModels.Text",
    });

    public string BlockedAction => Loc.Text(_data?.Blocked switch
    {
        "noPrepared" => "Extraction.Blocked.ShowSources",
        "noVoices" => "Extraction.Blocked.ShowVoices",
        _ => "Extraction.Blocked.ShowModels",
    });

    // ------------------------------------------------------------------ totals (61 A)

    public string SourcesValue => Loc.Format("Extraction.Tile.SourcesValue", ("done", _data?.Extracted ?? 0), ("total", _data?.Items.Count ?? 0));
    public string PublishedValue => (_data?.Published ?? 0).ToString("N0", Loc.Instance.Culture);
    public string PendingValue => (_data?.Pending ?? 0).ToString("N0", Loc.Instance.Culture);
    public string TimeLeftValue => ExtractionText.TimeLeft(_data?.SecondsLeft);

    // ------------------------------------------------------------------ refresh

    /// <summary>A Host event asks for a refresh: at most one every 400 ms.</summary>
    public void RefreshSoon()
    {
        if (!_refreshSoon.IsEnabled) _refreshSoon.Start();
    }

    /// <summary>«extraction.progress»: one file's stage and percentage, without a refresh; a stage the row
    /// does not know yet asks for one, since the totals change with it.</summary>
    public void OnProgress(Guid item, ExtractionStage stage, int percent)
    {
        var row = Rows.FirstOrDefault(r => r.Id == item);
        if (row is null || row.Dto.Stage != stage) RefreshSoon();
        row?.UpdateProgress(stage, percent);
    }

    // ------------------------------------------------------------------ the «Modelo local» box

    /// <summary>The active file's box opens by itself (unless the user closed it) and closes when the file
    /// is done; a finished file's box opens with a click.</summary>
    public void OnRowActivity(ExtractionRow row, bool wasActive)
    {
        if (row.IsActiveRow && !wasActive && !_consoleClosedByUser) row.OpenConsole(true);
        else if (!row.IsActiveRow && wasActive) row.OpenConsole(false);
    }

    /// <summary>«Ver el modelo» / «Ocultar el modelo»: closing the active file's box keeps the next ones
    /// closed; opening any box lets them open again.</summary>
    public void ToggleConsole(ExtractionRow row)
    {
        var open = !row.IsConsoleOpen;
        if (open) _consoleClosedByUser = false;
        else if (row.IsActiveRow) _consoleClosedByUser = true;
        row.OpenConsole(open);
    }

    public async Task<ExtractionConsoleDto?> ConsoleAsync(Guid item)
    {
        try { return await _shell.Client.ExtractionConsoleAsync(ProjectId, item); }
        catch (HostApiException) { return null; }
    }

    /// <summary>«extraction.console»: an open box reads its file's responses again.</summary>
    public void OnConsole(Guid item)
    {
        if (Rows.FirstOrDefault(r => r.Id == item) is { IsConsoleOpen: true } row) _ = row.LoadConsoleAsync();
    }

    /// <summary>Refreshes from the Host; calls that arrive while one runs are folded into one more.</summary>
    public async Task RefreshAsync()
    {
        if (_refreshing)
        {
            _refreshAgain = true;
            return;
        }
        _refreshing = true;
        try
        {
            do
            {
                _refreshAgain = false;
                var stamp = _commandStamp;
                var fetch = ++_fetches;
                var data = await _shell.Client.ExtractionAsync(ProjectId);
                if (stamp != _commandStamp) continue;
                Apply(data);
                if (fetch > _errorFetch) Error = null;
            } while (_refreshAgain);
        }
        catch (HostApiException ex) when (ex.Code is ErrorCodes.ProjectNotFound or ErrorCodes.LibraryRootUnavailable)
        {
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
        }
        finally
        {
            _refreshing = false;
        }
    }

    /// <summary>Shows the Host's data: rows and voices are updated in place.</summary>
    public void Apply(ExtractionDto data)
    {
        _data = data;
        ListSync.Sync(Rows, data.Items, r => r.Id, i => i.ItemId, i => new ExtractionRow(this, i), (r, i) => r.Update(i));
        var recognized = data.Voices.Where(v => v.Recognized).ToList();
        ListSync.Sync(Voices, recognized, r => r.Id, v => v.Id, v => new ExtractionVoiceRow(v), (r, v) => r.Update(v));
        Raise(string.Empty);
        CommandManager.InvalidateRequerySuggested();
        _project.OnExtractionChanged();
    }

    protected override void OnLanguageChanged()
    {
        foreach (var row in Rows) row.Relocalize();
        foreach (var voice in Voices) voice.Relocalize();
        base.OnLanguageChanged();
    }

    // ------------------------------------------------------------------ actions

    async Task StartAsync()
    {
        if (_busy) return;
        _busy = true;
        Error = null;
        try
        {
            var started = await _shell.Client.StartExtractionAsync(ProjectId);
            _commandStamp++;
            Apply(started);
        }
        catch (HostApiException ex)
        {
            // The state that refused it shows first; a fetch started after this one clears the error.
            await RefreshAsync();
            Error = VoiceText.Error(ex);
            _errorFetch = _fetches + (_refreshAgain ? 1 : 0);
        }
        finally
        {
            _busy = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>Pausar or Reanudar from the banner: a failure shows as the page banner (screen 16 A).</summary>
    async Task ChangeAsync(Func<Guid, Task<ExtractionDto>> change)
    {
        if (_busy) return;
        _busy = true;
        try
        {
            var changed = await change(ProjectId);
            _commandStamp++;
            Error = null;
            Apply(changed);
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

    /// <summary>The question of the 61 sheet, case 3: what is kept and what stops.</summary>
    public string CancelConsequence
    {
        get
        {
            var data = _data;
            var parts = new List<string>
            {
                data is { Extracted: > 0 } ? Loc.Plural("Extraction.Cancel.Kept", data.Extracted) : Loc.Text("Extraction.Cancel.KeptNone"),
            };
            if (data?.Items.FirstOrDefault(i => i.Stage is ExtractionStage.Classifying or ExtractionStage.Cleaning or ExtractionStage.Publishing) is { } running)
                parts.Add(Loc.Format("Extraction.Cancel.Running", ("name", running.Name)));
            parts.Add(Loc.Text("Extraction.Cancel.New"));
            return string.Join(" ", parts);
        }
    }

    /// <summary>«Cancelar» asks first, with «Seguir extrayendo» as the default (61 sheet, case 3).</summary>
    async Task CancelAsync()
    {
        if (_busy) return;
        ExtractionDto? after = null;
        var cancelled = await _shell.Dialogs.ConfirmAsync(_shell, Loc.Text("Extraction.Cancel.Caption"), Loc.Text("Extraction.Cancel.Question"), CancelConsequence,
            Loc.Text("Extraction.Cancel.Action"), danger: true, async () =>
            {
                after = await _shell.Client.CancelExtractionAsync(ProjectId);
                _commandStamp++;
            },
            Loc.Text("Extraction.Cancel.Keep"));
        if (cancelled && after is not null)
        {
            Error = null;
            Apply(after);
        }
    }

    /// <summary>«Reintentar» on a file that failed, or «Volver a extraer» on a done one (README point 3: its
    /// pending clips are replaced and its published ones kept); the failure, or null when it worked.</summary>
    public async Task<HostApiException?> RetryAsync(Guid itemId)
    {
        try
        {
            var data = await _shell.Client.ReextractAsync(ProjectId, itemId);
            _commandStamp++;
            Apply(data);
            return null;
        }
        catch (HostApiException ex)
        {
            return ex;
        }
    }
}
