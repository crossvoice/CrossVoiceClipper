using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>A language a source can be set to (D18), named in the interface language.</summary>
public sealed class LanguageChoice(string code)
{
    public string Code { get; } = code;
    public string Name => Loc.Text("Lang." + Code);
    public override string ToString() => Name;
}

/// <summary>Durations, states and type names of sources, shared by the table and the panel.</summary>
public static class SourceText
{
    /// <summary>«39:12», «1:02:05» or, for totals, «5 h 41 min».</summary>
    public static string Clock(long? ms)
    {
        if (ms is not long value) return "—";
        var time = TimeSpan.FromMilliseconds(value);
        return time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}" : $"{time.Minutes}:{time.Seconds:00}";
    }

    public static string Total(long? ms)
    {
        if (ms is not long value) return "—";
        var time = TimeSpan.FromMilliseconds(value);
        return time.TotalHours >= 1
            ? Loc.Format("Sources.Duration.Hours", ("hours", (int)time.TotalHours), ("minutes", time.Minutes))
            : Loc.Format("Sources.Duration.Minutes", ("minutes", Math.Max(1, (int)Math.Round(time.TotalMinutes))));
    }

    /// <summary>«00:01:05» for the range fields.</summary>
    public static string Field(long ms)
    {
        var time = TimeSpan.FromMilliseconds(ms);
        return $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}";
    }

    /// <summary>«1:05», «01:05», «1:02:05» or a number of seconds.</summary>
    public static long? ParseField(string? text)
    {
        var parts = (text ?? "").Trim().Split(':');
        if (parts.Length is < 1 or > 3) return null;
        double total = 0;
        foreach (var part in parts)
        {
            if (!double.TryParse(part.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || value < 0) return null;
            total = total * 60 + value;
        }
        return (long)Math.Round(total * 1000);
    }

    public static string Kind(SourceKind kind) => kind switch
    {
        SourceKind.Folder => Loc.Text("Sources.Kind.Folder"),
        SourceKind.Link => Loc.Text("Sources.Kind.Link"),
        _ => Loc.Text("Sources.Kind.File"),
    };

    public static string LinkKind(string origin) =>
        origin.Contains("twitch.tv", StringComparison.OrdinalIgnoreCase) ? Loc.Text("Sources.Kind.Twitch") : Loc.Text("Sources.Kind.YouTube");

    public static Geometry Icon(SourceKind kind, string name) => kind switch
    {
        SourceKind.Folder => Icons.Folder,
        SourceKind.Link => Icons.Link,
        _ => Path.GetExtension(name).ToLowerInvariant() is ".mp3" or ".wav" or ".flac" or ".m4a" or ".aac" or ".ogg" or ".oga" or ".opus" or ".wma" or ".aif" or ".aiff" or ".mka"
            ? Icons.Music : Icons.Film,
    };

    public static string State(SourceItemDto item, bool toolsReady) => item.State switch
    {
        SourceItemState.Waiting => Loc.Text(toolsReady ? "Sources.State.Waiting" : "Sources.State.WaitingTools"),
        SourceItemState.Downloading => Loc.Text("Sources.State.Downloading"),
        SourceItemState.Copying => Loc.Text("Sources.State.Copying"),
        SourceItemState.DetectingLanguage => Loc.Text("Sources.State.Detecting"),
        SourceItemState.WaitingForModels => Loc.Text("Sources.State.WaitingModels"),
        SourceItemState.Ready => Loc.Text("Sources.State.Ready"),
        _ => item.ErrorCode is { } code ? Display.ErrorTitle(code, item.ErrorArgs) : Loc.Text("Sources.State.Failed"),
    };

    public static PillKind StateKind(SourceItemState state) => state switch
    {
        SourceItemState.Ready => PillKind.Ok,
        SourceItemState.Failed => PillKind.Err,
        SourceItemState.WaitingForModels => PillKind.Warn,
        _ => PillKind.Info,
    };
}

/// <summary>One file in the table: a folder's episode, or the single file of a file or link source.
/// A refresh updates it in place, so the controls in its row (an open language list) stay.</summary>
public sealed class SourceFileRow : ObservableObject
{
    readonly SourcesViewModel _owner;
    SourceItemDto _dto;
    bool _toolsReady;
    int? _progress;
    LanguageChoice? _language;

    public SourceFileRow(SourcesViewModel owner, SourceRow parent, SourceItemDto dto, bool toolsReady)
    {
        _owner = owner;
        Parent = parent;
        _dto = dto;
        _toolsReady = toolsReady;
        _progress = dto.ProgressPercent;
        _language = dto.Language.Code is { } code ? owner.Choice(code) : null;
        ConfirmCommand = new RelayCommand(async () => await ConfirmAsync());
    }

    public SourceRow Parent { get; }
    public SourceItemDto Dto => _dto;
    public Guid Id => _dto.Id;
    public string Name => _dto.Name;
    public string DurationText => SourceText.Clock(_dto.DurationMs);
    public bool IsNew => _dto.AddedByWatch && _dto.State != SourceItemState.Ready;
    public string StateText => SourceText.State(_dto, _toolsReady);
    public PillKind StateKind => SourceText.StateKind(_dto.State);
    public bool IsReady => _dto.State == SourceItemState.Ready;
    public bool IsFailed => _dto.State == SourceItemState.Failed;
    /// <summary>A plain line with a dot, for the states that are on their way.</summary>
    public bool IsWorking => !IsReady && !IsFailed && !HasProgress;
    public bool HasProgress => _dto.State is SourceItemState.Downloading or SourceItemState.Copying && _progress is not null;
    public int Progress => _progress ?? 0;
    public string ProgressText => Display.Percent(Progress);
    public string? ErrorHelp => _dto.ErrorCode is { } code ? Display.ErrorHelp(code, _dto.ErrorArgs) : null;
    public bool Doubtful => _dto.Language.Doubtful;
    public string ConfirmTooltip => _dto.Language.Code is { } code ? Loc.Format("Sources.Confirm.Tooltip", ("language", Loc.Text("Lang." + code))) : "";
    public bool HasLanguage => _dto.AudioPath is not null || _dto.Language.Code is not null;
    public bool NoLanguage => !HasLanguage;
    public IReadOnlyList<LanguageChoice> Languages => _owner.Languages;
    public ICommand ConfirmCommand { get; }

    /// <summary>The file's language as the Host reports it; a choice is sent by <see cref="Choose"/>.</summary>
    public LanguageChoice? Language => _language;

    /// <summary>A language chosen in the list (when it closes): a hand choice for this file alone, or
    /// for the source when it is a single file (D80, point 5).</summary>
    public void Choose(LanguageChoice choice)
    {
        if (choice.Code == _dto.Language.Code) return;
        _language = choice;
        Raise(nameof(Language));
        _ = _owner.SetLanguageAsync(Parent, Parent.IsFolder ? Id : null, choice.Code);
    }

    /// <summary>A doubtful detection confirmed as it is.</summary>
    Task ConfirmAsync() => _dto.Language.Code is { } code ? _owner.SetLanguageAsync(Parent, Parent.IsFolder ? Id : null, code) : Task.CompletedTask;

    public void Update(SourceItemDto dto, bool toolsReady)
    {
        _dto = dto;
        _toolsReady = toolsReady;
        _progress = dto.ProgressPercent ?? (dto.State is SourceItemState.Downloading or SourceItemState.Copying ? _progress : null);
        _language = dto.Language.Code is { } code ? _owner.Choice(code) : null;
        Raise(string.Empty);
    }

    public void UpdateProgress(int percent)
    {
        if (_progress == percent) return;
        _progress = percent;
        Raise(nameof(Progress));
        Raise(nameof(ProgressText));
        Raise(nameof(HasProgress));
        Raise(nameof(IsWorking));
    }
}

/// <summary>One source in the table (41 B): a folder that unfolds into its episodes, or a file or
/// link with its single file. A refresh updates it in place when its files are the same.</summary>
public sealed class SourceRow : ObservableObject
{
    readonly SourcesViewModel _owner;
    SourceDto _dto;
    bool _expanded;
    LanguageChoice? _language;

    public SourceRow(SourcesViewModel owner, SourceDto dto, bool expanded, bool toolsReady)
    {
        _owner = owner;
        _dto = dto;
        _expanded = expanded;
        foreach (var item in dto.Items) Files.Add(new SourceFileRow(owner, this, item, toolsReady));
        _language = dto.Language is { } code ? owner.Choice(code) : null;
        ToggleCommand = new RelayCommand(() => IsExpanded = !IsExpanded);
        DetailCommand = new RelayCommand(() => owner.OpenDetail(this), () => CanPreview);
        RemoveCommand = new RelayCommand(async () => await owner.RemoveAsync(this));
        RetryCommand = new RelayCommand(async () => await owner.RetryAsync(this), () => HasFailures);
        OpenOriginCommand = new RelayCommand(() => owner.OpenOrigin(this), () => _dto.Kind != SourceKind.Link);
    }

    public SourceDto Dto => _dto;
    public Guid Id => _dto.Id;
    public string Name => _dto.Name;
    public bool IsFolder => _dto.Kind == SourceKind.Folder;
    public Geometry Icon => SourceText.Icon(_dto.Kind, _dto.Origin);
    public string TypeText => _dto.Kind == SourceKind.Link ? SourceText.LinkKind(_dto.Origin) : SourceText.Kind(_dto.Kind);
    public bool Watched => IsFolder && !_dto.OriginUnavailable;
    public bool Unavailable => IsFolder && _dto.OriginUnavailable;
    public ObservableCollection<SourceFileRow> Files { get; } = [];
    /// <summary>The file of a file or link source, whose state and progress the row shows.</summary>
    public SourceFileRow? Single => IsFolder ? null : Files.FirstOrDefault();
    public string DurationText => IsFolder
        ? SourceText.Total(_dto.Items.Any(i => i.DurationMs is not null) ? _dto.Items.Sum(i => i.DurationMs ?? 0) : null)
        : SourceText.Total(Single?.Dto.DurationMs);
    public int ReadyCount => _dto.Items.Count(i => i.State == SourceItemState.Ready);
    public bool HasFailures => _dto.Items.Any(i => i.State == SourceItemState.Failed);
    public string FolderStateText => Loc.Format("Sources.Folder.Ready", ("ready", ReadyCount), ("total", _dto.Items.Count));
    public PillKind FolderStateKind => ReadyCount == _dto.Items.Count ? PillKind.Ok : HasFailures ? PillKind.Warn : PillKind.Info;
    public bool CanPreview => !IsFolder && Single?.Dto.AudioPath is not null;
    public bool Mixed => _dto.LanguageMixed;
    public bool HasLanguage => _dto.Items.Any(i => i.AudioPath is not null) || _dto.Language is not null;
    public bool NoLanguage => !HasLanguage;
    /// <summary>A single file's doubtful detection, confirmed from the row; a folder's episodes have their own.</summary>
    public bool Doubtful => !IsFolder && Single?.Doubtful == true;
    public bool AnyDoubtful => IsFolder && _dto.Items.Any(i => i.Language.Doubtful);
    public string ConfirmTooltip => Single?.ConfirmTooltip ?? "";
    public ICommand? ConfirmCommand => Single?.ConfirmCommand;
    public IReadOnlyList<LanguageChoice> Languages => _owner.Languages;
    public string Tooltip => _dto.Origin;

    public bool IsExpanded
    {
        get => _expanded;
        set
        {
            if (!Set(ref _expanded, value)) return;
            _owner.RememberExpanded(Id, value);
        }
    }

    /// <summary>The source's language as the Host reports it; a choice is sent by <see cref="Choose"/>.</summary>
    public LanguageChoice? Language => _language;

    /// <summary>A language chosen in the list (when it closes): for a folder it sets every file (D80, point 5).</summary>
    public void Choose(LanguageChoice choice)
    {
        if (choice.Code == _dto.Language && (_dto.LanguageManual || !IsFolder)) return;
        _language = choice;
        Raise(nameof(Language));
        _ = _owner.SetLanguageAsync(this, null, choice.Code);
    }

    /// <summary>The same source with the same files, in the same order: it can be updated in place.</summary>
    public bool SameShape(SourceDto dto) =>
        dto.Id == _dto.Id && dto.Items.Count == Files.Count && dto.Items.Select(i => i.Id).SequenceEqual(Files.Select(f => f.Id));

    public void Update(SourceDto dto, bool toolsReady)
    {
        _dto = dto;
        for (var i = 0; i < dto.Items.Count; i++) Files[i].Update(dto.Items[i], toolsReady);
        _language = dto.Language is { } code ? _owner.Choice(code) : null;
        Raise(string.Empty);
    }

    public ICommand ToggleCommand { get; }
    public ICommand DetailCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand RetryCommand { get; }
    public ICommand OpenOriginCommand { get; }
}

/// <summary>The «Fuentes» tab (screen 41 B, D80): the project's sources in one table, the add dialog
/// (42 A), the empty project (42 C), the preview panel (43 A) and the page conditions of the 41 sheet.</summary>
public sealed class SourcesViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    readonly ProjectViewModel _project;
    readonly HashSet<Guid> _expanded = [];
    readonly Dictionary<Guid, SourceFileRow> _files = [];
    ProjectSourcesDto? _data;
    bool _refreshing;
    bool _refreshAgain;
    string? _notice;
    string? _error;
    SourceDetailViewModel? _detail;
    IReadOnlyList<LanguageChoice> _languages = [];

    public SourcesViewModel(ShellViewModel shell, ProjectViewModel project) : base(followLanguage: true)
    {
        _shell = shell;
        _project = project;
        BuildLanguages();
        AddCommand = new RelayCommand(async () => await AddAsync(null));
        AddFilesCommand = new RelayCommand(async () => await AddFilesAsync());
        AddFolderCommand = new RelayCommand(async () => await AddFolderAsync());
        PasteLinkCommand = new RelayCommand(async () => await AddAsync(""));
        ShowModelsCommand = shell.ShowModelsCommand;
        DismissNoticeCommand = new RelayCommand(() => Notice = null);
        DismissErrorCommand = new RelayCommand(() => Error = null);
    }

    public Guid ProjectId => _project.Item.Id;
    public ObservableCollection<SourceRow> Rows { get; } = [];
    public IReadOnlyList<LanguageChoice> Languages => _languages;
    public ICommand AddCommand { get; }
    public ICommand AddFilesCommand { get; }
    public ICommand AddFolderCommand { get; }
    public ICommand PasteLinkCommand { get; }
    public ICommand ShowModelsCommand { get; }
    public ICommand DismissNoticeCommand { get; }
    public ICommand DismissErrorCommand { get; }

    public bool Loaded => _data is not null;
    public bool IsEmpty => _data is { Sources.Count: 0 };
    public bool HasSources => _data is { Sources.Count: > 0 };
    public string HeaderTitle => Loc.Plural("Sources.Header.Count", _data?.Sources.Count ?? 0);
    public string HeaderMeta => _data?.DurationMs is null ? "" : Loc.Format("Sources.Header.Meta", ("duration", SourceText.Total(_data.DurationMs)), ("size", Display.Bytes(_data.AudioBytes)));
    /// <summary>FFmpeg, Deno and yt-dlp are not installed yet: they come with the models (D77).</summary>
    public bool ToolsMissing => _data is { ToolsReady: false };
    public bool HasBlocking => _data?.BlockingCode is not null;
    public string BlockingTitle => _data?.BlockingCode is { } code ? Display.ErrorTitle(code, _data.BlockingArgs) : "";
    public string BlockingText => _data?.BlockingCode is { } code ? Display.ErrorHelp(code, _data.BlockingArgs) : "";
    public bool ModelsMissing => _data is { LanguageModelsReady: false, Sources.Count: > 0 };

    /// <summary>An information line, such as a file not added because its audio is already there.</summary>
    public string? Notice
    {
        get => _notice;
        private set { Set(ref _notice, value); Raise(nameof(HasNotice)); }
    }

    public bool HasNotice => Notice is not null;

    /// <summary>A failed action on the page, shown above the table.</summary>
    public string? Error
    {
        get => _error;
        private set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => Error is not null;

    public SourceDetailViewModel? Detail
    {
        get => _detail;
        private set
        {
            var old = _detail;
            if (!Set(ref _detail, value)) return;
            old?.Dispose();
            Raise(nameof(HasDetail));
        }
    }

    public bool HasDetail => Detail is not null;

    protected override void OnLanguageChanged()
    {
        BuildLanguages();
        // The language lists are new objects: build the rows again.
        Rows.Clear();
        Rebuild();
        Raise(string.Empty);
    }

    /// <summary>The page's own texts and conditions, without touching the rows.</summary>
    void RaisePage()
    {
        foreach (var name in new[] { nameof(Loaded), nameof(IsEmpty), nameof(HasSources), nameof(HeaderTitle), nameof(HeaderMeta), nameof(ToolsMissing),
                     nameof(HasBlocking), nameof(BlockingTitle), nameof(BlockingText), nameof(ModelsMissing) })
            Raise(name);
    }

    void BuildLanguages() =>
        _languages = SourceLanguages.Codes.Select(c => new LanguageChoice(c)).OrderBy(c => c.Name, StringComparer.Create(Loc.Instance.Culture, true)).ToList();

    public LanguageChoice? Choice(string code) => _languages.FirstOrDefault(l => l.Code == code);

    public void RememberExpanded(Guid id, bool expanded)
    {
        if (expanded) _expanded.Add(id);
        else _expanded.Remove(id);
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
                var data = await _shell.Client.SourcesAsync(ProjectId);
                // A new folder opens unfolded the first time it shows.
                if (_data is not null)
                    foreach (var added in data.Sources.Where(s => s.Kind == SourceKind.Folder && _data.Sources.All(o => o.Id != s.Id)))
                        _expanded.Add(added.Id);
                _data = data;
                Rebuild();
                RaisePage();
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

    /// <summary>Updates the rows in place when the sources and their files are the same, so open
    /// lists and focus stay; otherwise builds them again (a source or a file added or removed).</summary>
    void Rebuild()
    {
        if (_data is null) return;
        var same = Rows.Count == _data.Sources.Count && Rows.Zip(_data.Sources).All(p => p.First.SameShape(p.Second));
        if (same)
        {
            for (var i = 0; i < Rows.Count; i++) Rows[i].Update(_data.Sources[i], _data.ToolsReady);
        }
        else
        {
            Rows.Clear();
            _files.Clear();
            foreach (var source in _data.Sources)
            {
                var row = new SourceRow(this, source, _expanded.Contains(source.Id), _data.ToolsReady);
                foreach (var file in row.Files) _files[file.Id] = file;
                Rows.Add(row);
            }
        }
        if (Detail is { } detail)
        {
            var source = _data.Sources.FirstOrDefault(s => s.Id == detail.SourceId);
            if (source is null || source.Items.FirstOrDefault()?.AudioPath is null) Detail = null;
            else detail.Update(source);
        }
    }

    /// <summary>«sources.progress»: moves one file's bar without a refresh.</summary>
    public void OnProgress(Guid item, int percent)
    {
        if (_files.TryGetValue(item, out var file)) file.UpdateProgress(percent);
    }

    /// <summary>«sources.duplicate» (41 sheet, case 3).</summary>
    public void OnDuplicate(IReadOnlyDictionary<string, string> data) =>
        Notice = Loc.Format("Sources.Duplicate", ("name", data.GetValueOrDefault("name")), ("item", data.GetValueOrDefault("item")),
            ("source", data.GetValueOrDefault("source")));

    // ------------------------------------------------------------------ adding

    /// <summary>The add dialog (42 A); with <paramref name="link"/>, it opens on the link, filled in.</summary>
    public async Task AddAsync(string? link)
    {
        var added = await _shell.Dialogs.AddSourceAsync(_shell, ProjectId, link);
        if (added is not null) Accept(added);
    }

    async Task AddFilesAsync()
    {
        var files = _shell.Dialogs.PickMediaFiles(Loc.Text("Sources.Add.PickFiles"));
        if (files.Count > 0) await RunAddAsync(new SourceAddRequest(SourceKind.File, files, null));
    }

    async Task AddFolderAsync()
    {
        var folder = _shell.Dialogs.PickFolder(Loc.Text("Sources.Add.PickFolder"), null);
        if (folder is not null) await RunAddAsync(new SourceAddRequest(SourceKind.Folder, [folder], null));
    }

    /// <summary>Files and folders dropped on the tab: each folder is a source, the files one each.</summary>
    public async Task DropAsync(IReadOnlyList<string> paths)
    {
        foreach (var folder in paths.Where(Directory.Exists)) await RunAddAsync(new SourceAddRequest(SourceKind.Folder, [folder], null));
        var files = paths.Where(File.Exists).ToList();
        if (files.Count > 0) await RunAddAsync(new SourceAddRequest(SourceKind.File, files, null));
    }

    async Task RunAddAsync(SourceAddRequest request)
    {
        try
        {
            Accept(await _shell.Client.AddSourcesAsync(ProjectId, request));
        }
        catch (HostApiException ex)
        {
            Error = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        }
    }

    void Accept(SourcesAddedDto added)
    {
        Error = null;
        foreach (var id in added.Added) _expanded.Add(id);
        Notice = added.Skipped.Count == 0 ? null
            : Loc.Plural("Sources.Skipped", added.Skipped.Count, ("name", Path.GetFileName(added.Skipped[0])));
        _data = added.Sources;
        Rebuild();
        RaisePage();
        _project.OnSourcesChanged();
    }

    // ------------------------------------------------------------------ changing

    public async Task SetLanguageAsync(SourceRow row, Guid? item, string code)
    {
        try
        {
            _data = await _shell.Client.SetSourceLanguageAsync(ProjectId, row.Id, new SourceLanguageRequest(code, item));
            Rebuild();
            RaisePage();
        }
        catch (HostApiException ex)
        {
            Error = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
            await RefreshAsync();
        }
    }

    /// <summary>Asks first, with «Cancelar» as the default (41 sheet, case 8).</summary>
    public async Task RemoveAsync(SourceRow row)
    {
        var size = row.Dto.AudioBytes;
        var removed = await _shell.Dialogs.ConfirmAsync(_shell, Loc.Text("Sources.Remove.Caption"), Loc.Format("Sources.Remove.Question", ("name", row.Name)),
            size > 0 ? Loc.Format("Sources.Remove.Text", ("size", Display.Bytes(size))) : Loc.Text("Sources.Remove.TextNothing"),
            Loc.Text("Sources.Remove.Action"), danger: true, async () =>
            {
                // The preview holds the audio copy open: close it first, or the copy could not move.
                if (Detail?.SourceId == row.Id) Detail = null;
                _data = await _shell.Client.RemoveSourceAsync(ProjectId, row.Id);
            });
        if (!removed) return;
        if (Detail?.SourceId == row.Id) Detail = null;
        Rebuild();
        RaisePage();
        _project.OnSourcesChanged();
    }

    public async Task RetryAsync(SourceRow row)
    {
        try
        {
            _data = await _shell.Client.RetrySourceAsync(ProjectId, row.Id);
            Rebuild();
            RaisePage();
        }
        catch (HostApiException ex)
        {
            Error = Display.ErrorTitle(ex.Code, ex.Error.Args);
        }
    }

    public void OpenOrigin(SourceRow row) =>
        _shell.Dialogs.OpenFolder(row.IsFolder ? row.Dto.Origin : Path.GetDirectoryName(row.Dto.Origin));

    public void OpenDetail(SourceRow row)
    {
        if (!row.CanPreview) return;
        if (Detail?.SourceId == row.Id) return;
        Detail = new SourceDetailViewModel(_shell, this, row.Dto);
        _ = Detail.LoadAsync();
    }

    public void CloseDetail() => Detail = null;

    internal void Replace(ProjectSourcesDto data)
    {
        _data = data;
        Rebuild();
        RaisePage();
    }

    internal void ShowError(HostApiException ex) =>
        Error = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);

    /// <summary>Stops the preview when the project page goes away.</summary>
    public void Leave() => Detail = null;
}

/// <summary>The preview, range and language of a single file or link (screen 43 A, D80): the copy's
/// waveform with blue edges to drag, the range's times in two fields, and the language check.</summary>
public sealed class SourceDetailViewModel : ObservableObject, IDisposable
{
    const long MinRangeMs = 2000;
    readonly ShellViewModel _shell;
    readonly SourcesViewModel _owner;
    readonly MediaPlayer _player = new();
    readonly DispatcherTimer _clock;
    readonly DispatcherTimer _save;
    SourceDto _dto;
    IReadOnlyList<float> _peaks = [];
    long _start;
    long _end;
    long _position;
    bool _playing;
    bool _ranged;
    string _startText = "";
    string _endText = "";
    string? _rangeError;
    bool _disposed;

    public SourceDetailViewModel(ShellViewModel shell, SourcesViewModel owner, SourceDto dto) : base(followLanguage: true)
    {
        _shell = shell;
        _owner = owner;
        _dto = dto;
        _clock = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        _clock.Tick += (_, _) => Tick();
        _save = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        _save.Tick += async (_, _) => { _save.Stop(); await SaveRangeAsync(); };
        _player.MediaEnded += (_, _) => Stop();
        _player.MediaFailed += (_, e) => PlayError = Loc.Text("Sources.Detail.PlayFailed");
        _player.MediaOpened += (_, _) => { AudioReady = true; System.Windows.Input.CommandManager.InvalidateRequerySuggested(); };
        PlayCommand = new RelayCommand(TogglePlay, () => AudioReady);
        CloseCommand = new RelayCommand(owner.CloseDetail);
        RemoveCommand = new RelayCommand(async () => { if (Row is { } row) await owner.RemoveAsync(row); });
        ConfirmLanguageCommand = new RelayCommand(async () => await ConfirmLanguageAsync(), () => Item.Language is { Doubtful: true, Code: not null });
        WholeCommand = new RelayCommand(() => IsRanged = false);
        PartCommand = new RelayCommand(() => IsRanged = true);
        ApplyRange(dto);
        _language = Item.Language.Code is { } code ? owner.Choice(code) : null;
    }

    public Guid SourceId => _dto.Id;
    SourceItemDto Item => _dto.Items[0];
    SourceRow? Row => _owner.Rows.FirstOrDefault(r => r.Id == SourceId);
    public IReadOnlyList<LanguageChoice> Languages => _owner.Languages;
    public ICommand PlayCommand { get; }
    public ICommand CloseCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand ConfirmLanguageCommand { get; }
    public ICommand WholeCommand { get; }
    public ICommand PartCommand { get; }

    public string Title => _dto.Name;
    public string Subtitle => Loc.Format(_dto.Kind == SourceKind.Link ? "Sources.Detail.SubtitleLink" : "Sources.Detail.SubtitleFile",
        ("kind", _dto.Kind == SourceKind.Link ? SourceText.LinkKind(_dto.Origin) : SourceText.Kind(_dto.Kind)), ("origin", _dto.Origin),
        ("duration", SourceText.Clock(Item.DurationMs)), ("size", Display.Bytes(Item.AudioBytes)));
    public string StateText => SourceText.State(Item, true);
    public PillKind StateKind => SourceText.StateKind(Item.State);
    public IReadOnlyList<float> Peaks => _peaks;
    public long DurationMs => Item.DurationMs ?? 0;
    public bool Doubtful => Item.Language.Doubtful;
    public string DoubtText => Item.Language.Counted > 0
        ? Loc.Format("Sources.Detail.DoubtText", ("agree", Item.Language.Agreeing), ("total", Item.Language.Counted),
            ("language", Item.Language.Code is { } c ? Loc.Text("Lang." + c) : "—"))
        : Loc.Text("Sources.Detail.DoubtNoSpeech");
    public string ConfirmText => Item.Language.Code is { } code ? Loc.Format("Sources.Detail.Confirm", ("language", Loc.Text("Lang." + code))) : "";
    public bool NoLanguage => Item.Language.Code is null;
    public string? PlayError { get; private set { field = value; Raise(); Raise(nameof(HasPlayError)); } }
    public bool HasPlayError => PlayError is not null;
    /// <summary>Windows opened the project's audio copy, so it can be played.</summary>
    public bool AudioReady { get; private set { field = value; Raise(); } }

    LanguageChoice? _language;

    /// <summary>The file's language as the Host reports it; a choice is sent by <see cref="Choose"/>.</summary>
    public LanguageChoice? Language => _language;

    /// <summary>A language chosen in the list, when it closes.</summary>
    public void Choose(LanguageChoice choice)
    {
        if (choice.Code == Item.Language.Code || Row is not { } row) return;
        _language = choice;
        Raise(nameof(Language));
        _ = _owner.SetLanguageAsync(row, null, choice.Code);
    }

    public bool IsRanged
    {
        get => _ranged;
        set
        {
            if (!Set(ref _ranged, value)) return;
            Raise(nameof(IsWhole));
            if (!value) { _start = 0; _end = DurationMs; }
            else if (_start == 0 && _end == DurationMs) { _start = Math.Min(DurationMs / 20, DurationMs - MinRangeMs); _end = DurationMs - Math.Min(DurationMs / 20, DurationMs - MinRangeMs - _start); }
            RangeChanged();
            ScheduleSave();
        }
    }

    public bool IsWhole => !_ranged;

    public long RangeStart
    {
        get => _start;
        set
        {
            var clamped = Math.Clamp(value, 0, Math.Max(0, _end - MinRangeMs));
            if (clamped == _start) return;
            _start = clamped;
            _ranged = true;
            RangeChanged();
            ScheduleSave();
        }
    }

    public long RangeEnd
    {
        get => _end;
        set
        {
            var clamped = Math.Clamp(value, Math.Min(DurationMs, _start + MinRangeMs), DurationMs);
            if (clamped == _end) return;
            _end = clamped;
            _ranged = true;
            RangeChanged();
            ScheduleSave();
        }
    }

    public string StartText
    {
        get => _startText;
        set
        {
            _startText = value;
            if (SourceText.ParseField(value) is { } ms && ms < _end) RangeStart = ms;
        }
    }

    public string EndText
    {
        get => _endText;
        set
        {
            _endText = value;
            if (SourceText.ParseField(value) is { } ms && ms > _start) RangeEnd = ms;
        }
    }

    public string UseText => Loc.Format("Sources.Detail.Use", ("part", Long(_end - _start)), ("whole", Long(DurationMs)));
    public string? RangeError { get => _rangeError; private set { Set(ref _rangeError, value); Raise(nameof(HasRangeError)); } }
    public bool HasRangeError => RangeError is not null;

    public long Position
    {
        get => _position;
        set
        {
            _position = Math.Clamp(value, 0, DurationMs);
            _player.Position = TimeSpan.FromMilliseconds(_position);
            Raise();
            Raise(nameof(PositionText));
        }
    }

    public string PositionText => SourceText.Clock(_position);
    public string DurationText => "/ " + SourceText.Clock(DurationMs);
    public string TotalText => SourceText.Clock(DurationMs);
    public bool Playing { get => _playing; private set { Set(ref _playing, value); Raise(nameof(PlayIcon)); } }
    public Geometry PlayIcon => Playing ? Icons.Pause : Icons.Play;

    static string Long(long ms)
    {
        var time = TimeSpan.FromMilliseconds(ms);
        return time.TotalHours >= 1
            ? Loc.Format("Sources.Duration.HoursSeconds", ("hours", (int)time.TotalHours), ("minutes", time.Minutes), ("seconds", time.Seconds))
            : Loc.Format("Sources.Duration.MinutesSeconds", ("minutes", (int)time.TotalMinutes), ("seconds", time.Seconds));
    }

    public async Task LoadAsync()
    {
        try
        {
            var wave = await _shell.Client.WaveformAsync(_owner.ProjectId, Item.Id, 1400);
            _peaks = wave.Peaks;
            Raise(nameof(Peaks));
        }
        catch (HostApiException ex)
        {
            _owner.ShowError(ex);
        }
        // The panel may have been closed while the waveform loaded: never reopen the file then.
        if (!_disposed && Item.AudioPath is { } path && File.Exists(path)) _player.Open(new Uri(path));
    }

    /// <summary>A refresh of the sources while the panel is open.</summary>
    /// <summary>A refresh of the sources while the panel is open. Only what the Host changed is
    /// raised: the range's fields keep what is being typed unless the stored range changed.</summary>
    public void Update(SourceDto dto)
    {
        var rangeChanged = dto.Range != _dto.Range;
        _dto = dto;
        if (rangeChanged && !_save.IsEnabled)
        {
            ApplyRange(dto);
            RangeChanged();
        }
        // Follow the Host's language without sending it back as a new choice.
        _language = Item.Language.Code is { } code ? _owner.Choice(code) : null;
        foreach (var name in new[] { nameof(Title), nameof(Subtitle), nameof(StateText), nameof(StateKind), nameof(Doubtful), nameof(DoubtText),
                     nameof(ConfirmText), nameof(NoLanguage), nameof(Language), nameof(DurationMs), nameof(TotalText), nameof(DurationText) })
            Raise(name);
    }

    void ApplyRange(SourceDto dto)
    {
        _ranged = dto.Range is not null;
        _start = dto.Range?.StartMs ?? 0;
        _end = dto.Range?.EndMs ?? (dto.Items.FirstOrDefault()?.DurationMs ?? 0);
        _startText = SourceText.Field(_start);
        _endText = SourceText.Field(_end);
    }

    void RangeChanged()
    {
        _startText = SourceText.Field(_start);
        _endText = SourceText.Field(_end);
        RangeError = null;
        Raise(nameof(RangeStart));
        Raise(nameof(RangeEnd));
        Raise(nameof(StartText));
        Raise(nameof(EndText));
        Raise(nameof(UseText));
        Raise(nameof(IsRanged));
        Raise(nameof(IsWhole));
    }

    void ScheduleSave()
    {
        _save.Stop();
        _save.Start();
    }

    async Task SaveRangeAsync()
    {
        try
        {
            var whole = !_ranged || (_start <= 0 && _end >= DurationMs);
            var data = await _shell.Client.SetSourceRangeAsync(_owner.ProjectId, SourceId,
                whole ? new SourceRangeRequest(null, null) : new SourceRangeRequest(_start, _end));
            _owner.Replace(data);
        }
        catch (HostApiException ex)
        {
            RangeError = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        }
    }

    async Task ConfirmLanguageAsync()
    {
        if (Item.Language.Code is { } code && Row is { } row) await _owner.SetLanguageAsync(row, null, code);
    }

    void TogglePlay()
    {
        if (Playing)
        {
            _player.Pause();
            Playing = false;
            _clock.Stop();
            return;
        }
        PlayError = null;
        if (_ranged && (_position < _start || _position >= _end)) Position = _start;
        _player.Play();
        Playing = true;
        _clock.Start();
    }

    void Stop()
    {
        _player.Pause();
        Playing = false;
        _clock.Stop();
    }

    void Tick()
    {
        _position = (long)_player.Position.TotalMilliseconds;
        if (_ranged && _position >= _end)
        {
            Stop();
            _position = _end;
        }
        Raise(nameof(Position));
        Raise(nameof(PositionText));
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _clock.Stop();
        if (_save.IsEnabled)
        {
            _save.Stop();
            _ = SaveRangeAsync();
        }
        _player.Close();
    }
}
