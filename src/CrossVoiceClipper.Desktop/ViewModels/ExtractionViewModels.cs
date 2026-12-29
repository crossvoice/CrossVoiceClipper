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

/// <summary>A recognized character in «Antes de empezar» (61, shared) with the bar of its page in Voces (D314): «Lista» once it has enough
/// answers, «Aún aprendiendo» until then.</summary>
public sealed class ExtractionVoiceRow(ExtractionVoiceDto dto) : ObservableObject
{
    public ExtractionVoiceDto Dto { get; private set; } = dto;
    public Guid Id => Dto.Id;
    public string Name => Dto.Name;
    public string Initials => Display.Initials(Dto.Name);
    public bool Ready => Dto.Progress is >= 1;
    public string LearningText => Loc.Format("Extraction.Voice.Learning", ("percent", Math.Round((Dto.Progress ?? 0) * 100)));
    public string StateText => Loc.Text(Ready ? "Extraction.Voice.Ready" : "Extraction.Voice.NotReady");
    public Brush StateBrush => VoiceText.BrushOf(Ready ? "Clipper.Active" : "Clipper.Warning");

    public void Update(ExtractionVoiceDto dto)
    {
        Dto = dto;
        Raise(string.Empty);
    }

    public void Relocalize() => Raise(string.Empty);
}

/// <summary>A character's row in «Composición por personaje» (N2, 155 A): its inventory and its composed lines, with no target. Its bar
/// moves while the pass composes, is full once it is done and empty otherwise.</summary>
public sealed class CompositionCharacterRow(CompositionCharacterDto dto, CompositionStage stage) : ObservableObject
{
    public CompositionCharacterDto Dto { get; private set; } = dto;
    public CompositionStage Stage { get; private set; } = stage;
    public Guid Id => Dto.VoiceId;
    public string Name => Dto.Name;
    public string InventoryText => Loc.Format("Extraction.Composition.Inventory", ("words", Dto.Words.ToString("N0", Loc.Instance.Culture)),
        ("runs", Dto.Runs.ToString("N0", Loc.Instance.Culture)));
    public string LinesText => Loc.Plural("Extraction.Composition.Count", Dto.Composed);
    public bool IsComposing => Stage is CompositionStage.Inventory or CompositionStage.Proposing or CompositionStage.Montaging or CompositionStage.Storing;
    /// <summary>The still bar: full when the pass is done, empty while it waits, is paused or is off.</summary>
    public double BarValue => Stage == CompositionStage.Done ? 1 : 0;

    public void Update(CompositionCharacterDto dto, CompositionStage stage)
    {
        if (dto == Dto && stage == Stage) return;
        Dto = dto;
        Stage = stage;
        Raise(string.Empty);
    }

    public void Relocalize() => Raise(string.Empty);
}

/// <summary>A character's published clips in the «Clips publicados» tile (166 A).</summary>
public sealed record PublishedByVoice(string Name, string Count);

/// <summary>A line the model wrote for the composer and what happened to it (D219): used in green, «no encaja» in amber, the rest muted.
/// The model's idea for the next line is not a line: its text is italic and secondary, its reason neutral. A reviewed Compositor line
/// (D220) shows the model's score and its reason (the model's own words, data like the line).</summary>
public sealed record ComposerConsoleLine(string Text, string Outcome, int? Score = null, string? Review = null)
{
    public bool IsIdea => Outcome == ComposeOutcomes.Idea;
    public bool HasScore => Score is not null;
    public string ScoreText => Score is { } score ? Loc.Format("Composer.Console.Score", ("score", score), ("review", Review ?? "")) : "";
    public string OutcomeText => Loc.Text("Composer.Outcome." + Outcome);
    public Brush OutcomeBrush => VoiceText.BrushOf(Outcome switch
    {
        ComposeOutcomes.Used or ComposeOutcomes.Inventory => "Clipper.Active",
        ComposeOutcomes.LowScore or ComposeOutcomes.Noisy or ComposeOutcomes.Join or ComposeOutcomes.Heard => "Clipper.Warning",
        ComposeOutcomes.Idea => "Clipper.Secondary",
        _ => "Clipper.Muted",
    });
}

/// <summary>One request to the model in the «Frases compuestas» box (D219): for the pass its character and category, for the
/// Compositor its request.</summary>
public sealed class ComposerConsoleEntry(ComposerLogEntryDto dto) : ObservableObject
{
    public int Sequence => dto.Sequence;
    public string Header => dto.CategoryName is { } category
        ? Loc.Format("Composer.Console.ForCategory", ("voice", dto.VoiceName), ("category", category), ("model", dto.Model))
        : Loc.Format("Composer.Console.ForRequest", ("voice", dto.VoiceName), ("request", dto.Request ?? ""), ("model", dto.Model));
    public string Time => dto.Utc.ToLocalTime().ToString("T", Loc.Instance.Culture);
    public IReadOnlyList<ComposerConsoleLine> Lines { get; } = dto.Lines.Select(l => new ComposerConsoleLine(l.Line, l.Outcome, l.Score, l.Review)).ToList();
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
        ComposerConsoleSource = () => shell.Client.ComposerConsoleAsync(project.Item.Id);
        StartCommand = new RelayCommand(async () => await StartAsync(), () => !_busy && CanStart);
        // M2 (178 B): the banner's «Pausar» and «Reanudar» hold and release the project's whole work, its sources and the extraction.
        PauseCommand = new RelayCommand(async () => await ChangeAsync(id => shell.Client.PauseWorkAsync(id)), () => !_busy);
        ResumeCommand = new RelayCommand(async () => await ChangeAsync(id => shell.Client.ResumeWorkAsync(id)), () => !_busy);
        CancelCommand = new RelayCommand(async () => await CancelAsync(), () => !_busy);
        RetryFailedCommand = new RelayCommand(async () => await ChangeAsync(id => shell.Client.RetryFailedExtractionAsync(id)), () => !_busy);
        ShowSourcesCommand = new RelayCommand(() => project.IsSourcesTab = true);
        ShowVoicesCommand = new RelayCommand(() => project.IsVoicesTab = true);
        ShowLibraryCommand = new RelayCommand(() => project.IsLibraryTab = true);
        ToggleComposerConsoleCommand = new RelayCommand(() => { ComposerConsoleOpen = !ComposerConsoleOpen; if (ComposerConsoleOpen) _ = LoadComposerConsoleAsync(); });
        RecomposeCommand = new RelayCommand(async () => await RecomposeAsync(), () => !_busy && ShowRecompose);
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
        _refreshSoon.Tick += async (_, _) => { _refreshSoon.Stop(); if (!_project.Closed) await RefreshAsync(); };
    }

    public Guid ProjectId => _project.Item.Id;
    public ExtractionDto? Data => _data;
    public ObservableCollection<ExtractionRow> Rows { get; } = [];
    public ObservableCollection<ExtractionVoiceRow> Voices { get; } = [];
    /// <summary>N2 (155 A): the automatic composition's row after the files: Inventario, Proponer, Montar, A la Biblioteca.</summary>
    public IReadOnlyList<StageCell> CompositionStages { get; } = [new StageCell("Extraction.Composition.Stage.Inventory"),
        new StageCell("Extraction.Composition.Stage.Propose"), new StageCell("Extraction.Composition.Stage.Montage"), new StageCell("Extraction.Composition.Stage.Library")];
    public ObservableCollection<CompositionCharacterRow> CompositionCharacters { get; } = [];

    public ICommand StartCommand { get; }
    public ICommand PauseCommand { get; }
    public ICommand ResumeCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand RetryFailedCommand { get; }
    public ICommand ShowSourcesCommand { get; }
    public ICommand ShowVoicesCommand { get; }
    public ICommand ShowLibraryCommand { get; }
    public ICommand RecomposeCommand { get; }
    public ICommand ToggleComposerConsoleCommand { get; }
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

    /// <summary>The GPU does one thing at a time: while the Compositor's request runs, the banner is the request's, and the extraction
    /// waits paused.</summary>
    bool Held => _project.Composer?.IsProposing == true;
    public bool ShowPause => !Held && IsRunning && (!IsFinished || IsComposing);
    public bool ShowResume => !Held && IsPaused;
    public bool ShowCancel => !Held && (IsPaused || IsRunning && (!IsFinished || IsComposing));
    public bool ShowLibrary => !Held && IsFinished && DoneCount > 0 && !IsComposing;
    /// <summary>s8.3: a finished extraction with failed files offers to try them all again, not only row by row.</summary>
    public bool ShowRetryFailed => !Held && IsFinished && FailedCount > 0;
    public string RetryFailedText => Loc.Plural("Extraction.RetryFailed", FailedCount);
    /// <summary>«Renombrar» gives its place to the extraction's buttons (61 A), and to the sources' work (178 B); the «⋯» menu keeps it.</summary>
    public bool ShowRename => !IsActive && !Held && !ShowsWork;

    public bool HasPill => IsActive && !Held;

    // ------------------------------------------------------------------ the sources' work in the banner (M2, 178 B)

    /// <summary>«Pausar» in the banner holds the project's work (its sources and the extraction) until «Reanudar».</summary>
    public bool WorkPaused => _data is { WorkPaused: true };

    /// <summary>D296: the line that says that the clips are translated afterwards, only when the active model translates into Clipper's language.</summary>
    public bool ShowTranslation => _data is not { Translates: false };

    /// <summary>Before «Extraer», while some file is still to be copied or prepared, or the work is paused: the banner shows
    /// «● Preparando 1.234 de 70.412» or «● En pausa · 1.234 de 70.412» and one «Pausar» or «Reanudar», on every tab.</summary>
    public bool ShowsWork => !Held && !IsActive && _data is { } data && (data.SourcesBusy || data.WorkPaused);
    public bool ShowWorkPause => ShowsWork && !WorkPaused;
    public bool ShowWorkResume => ShowsWork && WorkPaused;
    public string WorkPillText => _data is { } data && ShowsWork
        ? Loc.Format(data.WorkPaused ? "Project.Work.Pill.Paused" : "Project.Work.Pill.Preparing",
            ("done", data.Prepared.ToString("N0", Loc.Instance.Culture)), ("total", data.Files.ToString("N0", Loc.Instance.Culture)))
        : "";
    public PillKind WorkPillKind => WorkPaused ? PillKind.Warn : PillKind.Info;

    /// <summary>The Compositor's request started or ended: the banner changes hands.</summary>
    public void OnComposerChanged() => Raise(string.Empty);
    public string PillText
    {
        get
        {
            if (_data is not { } data || !IsActive) return "";
            // N2 (155 A): the pass after the files.
            if (IsComposing) return Loc.Text("Extraction.Composition.Badge");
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
    public PillKind PillKind => IsComposing ? PillKind.Info : IsFinished ? (DoneCount == 0 ? PillKind.Err : FailedCount > 0 ? PillKind.Warn : PillKind.Ok)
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

    // D228 (166 A): the published clips of each character, in a column inside the «Clips publicados» tile; the first four, then «+N».
    const int PublishedShown = 4;
    IReadOnlyList<ExtractionVoiceDto> PublishedVoices => _data?.Voices.Where(v => v.Published > 0).ToList() ?? [];
    public IReadOnlyList<PublishedByVoice> PublishedByVoice => PublishedVoices.Take(PublishedShown)
        .Select(v => new PublishedByVoice(v.Name, v.Published.ToString("N0", Loc.Instance.Culture))).ToList();
    public bool HasPublishedByVoice => PublishedVoices.Count > 0;
    public string PublishedMoreText => "+" + Math.Max(0, PublishedVoices.Count - PublishedShown).ToString("N0", Loc.Instance.Culture);
    public bool HasPublishedMore => PublishedVoices.Count > PublishedShown;
    /// <summary>The tile with its column is wider than the others (166 A: 1.6 times); «Compuestas» takes no room while composition is off.</summary>
    public System.Windows.GridLength PublishedTileWidth => new(HasPublishedByVoice ? 1.6 : 1, System.Windows.GridUnitType.Star);
    public System.Windows.GridLength ComposedTileWidth => new(HasComposition ? 1 : 0, System.Windows.GridUnitType.Star);
    public string PendingValue => (_data?.Pending ?? 0).ToString("N0", Loc.Instance.Culture);
    public string TimeLeftValue => ExtractionText.TimeLeft(_data?.SecondsLeft);

    /// <summary>The queue has nothing left: every file extracted or failed, and composition off or done. The time tile then says how long
    /// the queue worked, without its pauses, in place of the time left.</summary>
    public bool QueueDone => HasItems && _data!.Items.All(i => i.Stage is ExtractionStage.Done or ExtractionStage.Failed)
        && Composition is null or { Stage: CompositionStage.Done };
    /// <summary>The tiles' labels are capitals, as the others' catalog texts.</summary>
    /// <summary>While the queue works, the time worked so far joins the label once it reaches a minute.</summary>
    public string TimeLabel => (QueueDone ? Loc.Text("Extraction.Tile.Total")
        : _data?.SecondsWorked is >= 60 and var worked ? Loc.Format("Extraction.Tile.LeftWorked", ("time", ExtractionText.TimeLeft(worked)))
        : Loc.Text("Extraction.Tile.Left")).ToUpper(Loc.Instance.Culture);
    public string TimeValue => QueueDone ? ExtractionText.TimeLeft(_data?.SecondsWorked) : TimeLeftValue;

    // ------------------------------------------------------------------ automatic composition (N2, 155 A)

    CompositionDto? Composition => _data?.Composition is { Enabled: true } composition ? composition : null;

    /// <summary>The project composes lines: the fourth tile, the row after the files and the box per character show. Off, the
    /// tab looks as before N2.</summary>
    public bool HasComposition => Composition is not null;
    public bool IsComposing => Composition?.Stage is CompositionStage.Proposing or CompositionStage.Montaging or CompositionStage.Storing;
    /// <summary>The tiles' labels are capitals, as the others' catalog texts.</summary>
    public string ComposedLabel => Loc.Text("Extraction.Tile.Composed").ToUpper(Loc.Instance.Culture);
    /// <summary>The composed lines alone: the pass has no goal to show (D219).</summary>
    public string ComposedValue => (Composition?.Composed ?? 0).ToString("N0", Loc.Instance.Culture);
    public string PendingNote => Loc.Text(HasComposition ? "Extraction.Tile.PendingRealNote" : "Extraction.Tile.PendingNote");

    /// <summary>A file of the queue is still waiting or being extracted: the composed lines wait in the queue too.</summary>
    bool FilesPending => _data is { Items: { Count: > 0 } items } && items.Any(i => i.Stage is not (ExtractionStage.Done or ExtractionStage.Failed));

    public string CompositionText => Composition is not { } c ? ""
        // A running pass keeps saying what it does; otherwise it waits behind the files, as a queued file row says.
        : FilesPending && c.Stage is CompositionStage.Waiting or CompositionStage.Done or CompositionStage.Paused ? Loc.Text("Extraction.Row.Queued")
        : c.Stage switch
    {
        CompositionStage.Proposing => Loc.Format("Extraction.Composition.Proposing", ("voice", c.VoiceName ?? "")),
        CompositionStage.Montaging => Loc.Format("Extraction.Composition.Montaging", ("voice", c.VoiceName ?? "")),
        CompositionStage.Storing => Loc.Format("Extraction.Composition.Storing", ("voice", c.VoiceName ?? "")),
        CompositionStage.Done => Loc.Text("Extraction.Composition.Done"),
        CompositionStage.Paused => Loc.Text("Extraction.Composition.Paused"),
        _ => Loc.Text("Extraction.Composition.Waiting"),
    };

    public Brush CompositionBrush => VoiceText.BrushOf(Composition?.Stage == CompositionStage.Done ? "Clipper.Active" : "Clipper.Secondary");
    public string CompositionNote => Loc.Format("Extraction.Composition.BoxNote", ("count", Composition?.PerCategory ?? ProcessingLimits.DefaultCompositionPerCategory),
        ("model", Composition?.Model ?? ""));
    public bool HasCompositionCharacters => CompositionCharacters.Count > 0;

    // ------------------------------------------------------------------ the composer's «Modelo local» box (D219)

    bool _composerConsoleOpen;
    bool _consoleTrimmed;
    bool _consoleLoaded;
    bool _consoleLoading;
    bool _consoleAgain;

    /// <summary>«Ver el modelo» on the «Frases compuestas» row: what the model was asked and what came of each line, newest first.</summary>
    public bool ComposerConsoleOpen
    {
        get => _composerConsoleOpen;
        private set { if (Set(ref _composerConsoleOpen, value)) Raise(nameof(ComposerConsoleToggleText)); }
    }

    public string ComposerConsoleToggleText => Loc.Text(_composerConsoleOpen ? "ModelConsole.Hide" : "Extraction.Composition.ShowModel");
    public ObservableCollection<ComposerConsoleEntry> ComposerConsole { get; } = [];
    public bool ComposerConsoleEmpty => _consoleLoaded && ComposerConsole.Count == 0;
    public bool ComposerConsoleTrimmed => _consoleTrimmed;

    /// <summary>Reads the box again; calls while one runs are folded into one more.</summary>
    public async Task LoadComposerConsoleAsync()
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
                ShowComposerConsole(await ComposerConsoleSource());
            } while (_consoleAgain);
        }
        catch (HostApiException ex)
        {
            Error = VoiceText.Error(ex);
        }
        finally
        {
            _consoleLoading = false;
        }
    }

    /// <summary>Where the box's requests come from; the off-screen renders give illustrative ones.</summary>
    public Func<Task<ComposerConsoleDto>> ComposerConsoleSource { get; set; } = null!;

    public void ShowComposerConsole(ComposerConsoleDto console)
    {
        var entries = console.Entries.OrderByDescending(e => e.Sequence).ToList();
        ListSync.Sync(ComposerConsole, entries, e => e.Sequence, e => e.Sequence, e => new ComposerConsoleEntry(e), (_, _) => { });
        _consoleTrimmed = console.Trimmed;
        _consoleLoaded = true;
        Raise(nameof(ComposerConsoleEmpty));
        Raise(nameof(ComposerConsoleTrimmed));
    }

    /// <summary>D217: «Volver a componer» once every file is done and the pass has lines of its own pending or is done; also while it composes or is
    /// paused, or the lines of an earlier Clipper could only be replaced after composing beside them.</summary>
    public bool ShowRecompose => !FilesPending && Composition is { Enabled: true } c && (c.PendingPass > 0 || c.Stage == CompositionStage.Done);

    /// <summary>Asks first, for every character or one («De quién»); the dialog runs the call and shows its failure in place.</summary>
    async Task RecomposeAsync()
    {
        if (_busy || Composition is not { } composition) return;
        ExtractionDto? after = null;
        // The first choice is every character (null), then each character with its own pending pass lines.
        var voices = new List<Guid?> { null };
        var counts = new List<int> { composition.PendingPass };
        var choices = new List<string> { Loc.Format("Extraction.Composition.RecomposeAll", ("count", composition.PendingPass.ToString("N0", Loc.Instance.Culture))) };
        foreach (var character in composition.Characters)
        {
            voices.Add(character.VoiceId);
            counts.Add(character.PendingPass);
            choices.Add(Loc.Format("Extraction.Composition.RecomposeOne", ("name", character.Name), ("count", character.PendingPass.ToString("N0", Loc.Instance.Culture))));
        }
        var done = await _shell.Dialogs.ConfirmChoiceAsync(_shell, Loc.Text("Composer.Recompose.Title"), Loc.Text("Composer.Recompose.Title"),
            Loc.Text("Composer.Recompose.Confirm"), danger: true, Loc.Text("Extraction.Composition.RecomposeWho"), choices,
            i => Loc.Plural("Composer.Recompose.Text", counts[i]), async i =>
            {
                after = await _shell.Client.RecomposeAsync(ProjectId, voices[i]);
                _commandStamp++;
            });
        if (done && after is not null) Apply(after);
    }

    void ApplyComposition()
    {
        var (done, current) = Composition?.Stage switch
        {
            CompositionStage.Inventory => (0, 0),
            CompositionStage.Proposing => (1, 1),
            CompositionStage.Montaging => (2, 2),
            CompositionStage.Storing => (3, 3),
            CompositionStage.Done => (4, -1),
            _ => (0, -1),
        };
        var percent = Composition?.Percent ?? 0;
        for (var i = 0; i < CompositionStages.Count; i++)
            CompositionStages[i].Set(i < done ? StageState.Done : i == current ? StageState.Current : StageState.Pending, i == current ? percent : 0);
        var stage = Composition?.Stage ?? CompositionStage.Waiting;
        ListSync.Sync(CompositionCharacters, Composition?.Characters ?? [], r => r.Id, c => c.VoiceId, c => new CompositionCharacterRow(c, stage), (r, c) => r.Update(c, stage));
    }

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
        var had = HasComposition;
        _data = data;
        ListSync.Sync(Rows, data.Items, r => r.Id, i => i.ItemId, i => new ExtractionRow(this, i), (r, i) => r.Update(i));
        var recognized = data.Voices.Where(v => v.Recognized).ToList();
        ListSync.Sync(Voices, recognized, r => r.Id, v => v.Id, v => new ExtractionVoiceRow(v), (r, v) => r.Update(v));
        ApplyComposition();
        Raise(string.Empty);
        CommandManager.InvalidateRequerySuggested();
        _project.OnExtractionChanged();
        // «extraction.changed» while the composer's box is open reads it again.
        if (_composerConsoleOpen) _ = LoadComposerConsoleAsync();
        // The tab's tip is about composition only while it is on.
        if (had != HasComposition) _shell.RefreshTip();
    }

    protected override void OnLanguageChanged()
    {
        foreach (var row in Rows) row.Relocalize();
        foreach (var voice in Voices) voice.Relocalize();
        foreach (var stage in CompositionStages) stage.Relocalize();
        foreach (var row in CompositionCharacters) row.Relocalize();
        foreach (var entry in ComposerConsole) entry.Relocalize();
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
