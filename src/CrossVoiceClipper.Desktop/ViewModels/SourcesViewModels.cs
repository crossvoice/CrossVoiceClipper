using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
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
    // ISO 639-2 bibliographic codes that differ from the terminology ones .NET knows (S9, D129).
    static readonly Dictionary<string, string> Bibliographic = new(StringComparer.OrdinalIgnoreCase)
    {
        ["fre"] = "fr", ["ger"] = "de", ["chi"] = "zh", ["dut"] = "nl", ["cze"] = "cs", ["gre"] = "el", ["per"] = "fa", ["rum"] = "ro",
        ["slo"] = "sk", ["ice"] = "is", ["alb"] = "sq", ["arm"] = "hy", ["baq"] = "eu", ["bur"] = "my", ["geo"] = "ka", ["mac"] = "mk",
        ["mao"] = "mi", ["may"] = "ms", ["tib"] = "bo", ["wel"] = "cy",
    };

    /// <summary>S9: the name of a track's language tag (ISO 639-2 such as «spa», or a two-letter code) in the interface
    /// language: Clipper's own language names first, then Windows'; null for a track that names none.</summary>
    public static string? TrackLanguage(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;
        var two = tag.Length == 2 ? tag.ToLowerInvariant() : Bibliographic.GetValueOrDefault(tag);
        if (two is null)
        {
            var culture = System.Globalization.CultureInfo.GetCultures(System.Globalization.CultureTypes.NeutralCultures)
                .FirstOrDefault(c => string.Equals(c.ThreeLetterISOLanguageName, tag, StringComparison.OrdinalIgnoreCase));
            two = culture?.TwoLetterISOLanguageName;
        }
        if (two is null) return tag.ToUpperInvariant();
        if (Loc.Has("Lang." + two)) return Loc.Text("Lang." + two);
        try { return System.Globalization.CultureInfo.GetCultureInfo(two).DisplayName; }
        catch (System.Globalization.CultureNotFoundException) { return tag.ToUpperInvariant(); }
    }

    /// <summary>S9: a track's channels: mono, stereo, 5.1, 7.1 or a count.</summary>
    public static string Channels(int channels) => channels switch
    {
        1 => Loc.Text("Sources.Track.Mono"),
        2 => Loc.Text("Sources.Track.Stereo"),
        6 => "5.1",
        8 => "7.1",
        _ => Loc.Format("Sources.Track.Channels", ("count", channels)),
    };

    /// <summary>S9 (91 A): a track's name in the dialog: its language, or «Pista n» when it names none.</summary>
    public static string TrackTitle(AudioTrackDto track) =>
        TrackLanguage(track.Language) ?? Loc.Format("Sources.Add.Track.Number", ("number", track.Index + 1));

    /// <summary>S9 (91 A): what else is known of a track: no language, channels, its own title, the main one.</summary>
    public static string TrackDetail(AudioTrackDto track)
    {
        var parts = new List<string>();
        if (track.Language is null) parts.Add(Loc.Text("Sources.Add.Track.NoLanguage"));
        if (track.Channels > 0) parts.Add(Channels(track.Channels));
        if (track.Title is { Length: > 0 } title) parts.Add("«" + title + "»");
        if (track.Main) parts.Add(Loc.Text("Sources.Add.Track.Main"));
        return string.Join(" · ", parts);
    }

    /// <summary>S9 (sheet 92 cases 4 and 5): which track a file was copied from, or its fallback to the main track.</summary>
    public static string? TrackUsed(AudioTrackUsedDto? track) => track switch
    {
        null => null,
        { Fallback: true, Wanted: { } wanted } => Loc.Format("Sources.Track.Fallback", ("language", TrackLanguage(wanted) ?? wanted)),
        { Fallback: true, WantedIndex: { } index } => Loc.Format("Sources.Track.FallbackNumber", ("number", index + 1)),
        _ => Loc.Format("Sources.Track.Used", ("language", TrackLanguage(track.Language) ?? Loc.Format("Sources.Track.Unknown", ("number", track.Index + 1))),
            ("number", track.Index + 1), ("count", track.Count)),
    };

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

    /// <summary>A file whose acquisition is done shows its preparation instead (S4, 53 A).</summary>
    public static bool InPreparation(SourceItemDto item) => item.State == SourceItemState.Ready && item.Preparation != PreparationState.NotReady;

    public static string Preparation(PreparationState state) => Loc.Text(state switch
    {
        PreparationState.WaitingForModels => "Sources.Prep.WaitingModels",
        PreparationState.Queued => "Sources.Prep.Queued",
        PreparationState.Transcribing => "Sources.Prep.Transcribing",
        PreparationState.AnalyzingVoices => "Sources.Prep.Analyzing",
        PreparationState.DetectingSounds => "Sources.Prep.DetectingSounds",
        PreparationState.Prepared => "Sources.Prep.Prepared",
        PreparationState.Failed => "Sources.Prep.Failed",
        _ => "Sources.State.Ready",
    });

    public static PillKind PreparationKind(PreparationState state) => state switch
    {
        PreparationState.Prepared => PillKind.Ok,
        PreparationState.Failed => PillKind.Err,
        PreparationState.WaitingForModels => PillKind.Warn,
        _ => PillKind.Info,
    };

    /// <summary>The characters heard in some files, most heard first, and the speech nobody recognizes
    /// in those that ask for it (D86).</summary>
    public static (string Names, long UnrecognizedMs) Heard(IEnumerable<SourceItemDto> items)
    {
        var order = new Dictionary<string, (int Count, int First)>();
        long unrecognized = 0;
        foreach (var voices in items.Select(i => i.Voices).OfType<ItemVoicesDto>())
        {
            foreach (var name in voices.Characters)
                order[name] = order.TryGetValue(name, out var seen) ? (seen.Count + 1, seen.First) : (1, order.Count);
            if (voices.AskForVoices) unrecognized += voices.UnrecognizedMs;
        }
        var names = string.Join(Loc.Text("Sources.Voices.Separator"), order.OrderByDescending(p => p.Value.Count).ThenBy(p => p.Value.First).Select(p => p.Key));
        return (names, unrecognized);
    }

    /// <summary>«3 min sin reconocer», after the names (« · 3 min sin reconocer») when there are some.</summary>
    public static string Unrecognized((string Names, long UnrecognizedMs) heard) => heard.UnrecognizedMs <= 0 ? ""
        : Loc.Format(heard.Names.Length > 0 ? "Sources.Voices.UnrecognizedAfter" : "Sources.Voices.Unrecognized", ("minutes", VoiceText.Minutes(heard.UnrecognizedMs)));

    public static string State(SourceItemDto item, bool toolsReady) => InPreparation(item) ? Preparation(item.Preparation) : item.State switch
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

    public static PillKind StateKind(SourceItemDto item) => InPreparation(item) ? PreparationKind(item.Preparation) : StateKind(item.State);
}

/// <summary>One file in the table: a folder's episode, or the single file of a file or link source.
/// A refresh updates it in place, so the controls in its row (an open language list) stay.</summary>
public sealed class SourceFileRow : ObservableObject
{
    readonly SourcesViewModel _owner;
    SourceItemDto _dto;
    bool _toolsReady;
    int? _progress;
    PreparationState _preparation;
    int? _preparationPercent;
    LanguageChoice? _language;

    public SourceFileRow(SourcesViewModel owner, SourceRow parent, SourceItemDto dto, bool toolsReady)
    {
        _owner = owner;
        Parent = parent;
        _dto = dto;
        _toolsReady = toolsReady;
        _progress = dto.ProgressPercent;
        _preparation = dto.Preparation;
        _preparationPercent = dto.PreparationPercent;
        _language = dto.Language.Code is { } code ? owner.Choice(code) : null;
        ConfirmCommand = new RelayCommand(async () => await ConfirmAsync());
        SelectCommand = new RelayCommand(() => Parent.Toggle(this, (Keyboard.Modifiers & ModifierKeys.Shift) != 0));
    }

    public SourceRow Parent { get; }

    // ------------------------------------------------------------------ D235 (170 C)

    bool _selected;

    /// <summary>Checked in the folder's selection; set through <see cref="SourceRow.Toggle"/> and the folder's select-all.</summary>
    public bool IsSelected
    {
        get => _selected;
        internal set => Set(ref _selected, value);
    }

    /// <summary>A click on its check box; Shift+click selects the range from the last one clicked.</summary>
    public ICommand SelectCommand { get; }
    public string SelectName => Loc.Format("Sources.Select.Item", ("name", Name));
    /// <summary>Its original is no longer at its place in the folder (and it is not excluded).</summary>
    public bool IsGone => _dto.Gone && !_dto.Excluded;
    public bool IsExcluded => _dto.Excluded;
    /// <summary>The state column shows its acquisition or preparation unless it left the folder or is excluded.</summary>
    public bool ShowFileState => !IsGone && !IsExcluded;
    /// <summary>The folder's filter shows it.</summary>
    public bool IsShown => Parent.Shows(this);
    internal void RaiseShown() => Raise(nameof(IsShown));
    public SourceItemDto Dto => _dto;
    public Guid Id => _dto.Id;
    public string Name => _dto.Name;
    public string DurationText => SourceText.Clock(_dto.DurationMs);
    public bool IsNew => _dto.AddedByWatch && _dto.State != SourceItemState.Ready;
    /// <summary>Once its acquisition is done, the state column shows its preparation (S4, 53 A).</summary>
    bool InPreparation => _dto.State == SourceItemState.Ready && _preparation != PreparationState.NotReady;
    public string StateText => InPreparation ? SourceText.Preparation(_preparation) : SourceText.State(_dto, _toolsReady);
    /// <summary>S9 (sheet 92 case 4): a file that lacked the language its source chose, copied from its main track.</summary>
    public string? TrackNote => _dto.Track is { Fallback: true } ? SourceText.TrackUsed(_dto.Track) : null;
    public bool HasTrackNote => TrackNote is not null;
    public PillKind StateKind => InPreparation ? SourceText.PreparationKind(_preparation) : SourceText.StateKind(_dto.State);
    public bool IsReady => _dto.State == SourceItemState.Ready;
    public bool IsFailed => _dto.State == SourceItemState.Failed;
    /// <summary>A plain line with a dot, for the states that are on their way.</summary>
    public bool IsWorking => !IsReady && !IsFailed && !HasProgress;
    public bool HasProgress => _dto.State is SourceItemState.Downloading or SourceItemState.Copying && _progress is not null;
    // The state column (41 B with 53 A): a green pill when ready or prepared, a red one when it failed,
    // a bar while it downloads, copies, transcribes or analyzes, and a line with a dot otherwise.
    public bool ShowOk => InPreparation ? _preparation == PreparationState.Prepared : IsReady;
    public bool ShowError => InPreparation ? _preparation == PreparationState.Failed : IsFailed;
    public bool ShowProgress => InPreparation ? _preparation is PreparationState.Transcribing or PreparationState.AnalyzingVoices or PreparationState.DetectingSounds : HasProgress;
    public bool ShowDot => !ShowOk && !ShowError && !ShowProgress;
    public Brush DotBrush => VoiceText.BrushOf(!InPreparation ? "Clipper.Accent"
        : _preparation == PreparationState.WaitingForModels ? "Clipper.Warning" : "Clipper.Muted");
    public int Progress => InPreparation ? _preparationPercent ?? 0 : _progress ?? 0;
    /// <summary>«38 %», as in 53 A.</summary>
    public string ProgressText => Loc.Format("Settings.Voices.Percent", ("n", Display.Percent(Progress)));
    public string? ErrorHelp => InPreparation
        ? _dto.PreparationErrorCode is { } failed ? Display.ErrorHelp(failed, null) : null
        : _dto.ErrorCode is { } code ? Display.ErrorHelp(code, _dto.ErrorArgs) : null;
    // «Voces que se oyen» (53 A).
    (string Names, long UnrecognizedMs) Heard => SourceText.Heard([_dto]);
    public string VoicesText => Heard.Names;
    public string? VoicesTooltip => VoicesText.Length > 0 ? VoicesText : null;
    public string UnrecognizedText => SourceText.Unrecognized(Heard);
    public string NoVoicesText => Heard is { Names.Length: 0, UnrecognizedMs: <= 0 } ? "—" : "";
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
        _preparation = dto.Preparation;
        _preparationPercent = dto.PreparationPercent;
        _language = dto.Language.Code is { } code ? _owner.Choice(code) : null;
        Raise(string.Empty);
    }

    public void UpdateProgress(int percent)
    {
        if (_progress == percent) return;
        _progress = percent;
        RaiseState();
    }

    /// <summary>«preparation.progress» (S4): the stage and percentage move without a refresh.</summary>
    public void UpdatePreparation(PreparationState stage, int percent)
    {
        if (_preparation == stage && _preparationPercent == percent) return;
        _preparation = stage;
        _preparationPercent = percent;
        RaiseState();
    }

    void RaiseState()
    {
        foreach (var name in new[] { nameof(Progress), nameof(ProgressText), nameof(HasProgress), nameof(IsWorking), nameof(StateText), nameof(StateKind),
                     nameof(ShowOk), nameof(ShowError), nameof(ShowProgress), nameof(ShowDot), nameof(DotBrush), nameof(TrackNote), nameof(HasTrackNote) })
            Raise(name);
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

    public SourceRow(SourcesViewModel owner, SourceDto dto, bool expanded, bool toolsReady, SourceItemFilter filter = SourceItemFilter.All)
    {
        _owner = owner;
        _dto = dto;
        _expanded = expanded;
        _filter = filter;
        foreach (var item in dto.Items) Files.Add(new SourceFileRow(owner, this, item, toolsReady));
        _language = dto.Language is { } code ? owner.Choice(code) : null;
        ToggleCommand = new RelayCommand(() => IsExpanded = !IsExpanded);
        DetailCommand = new RelayCommand(() => owner.OpenDetail(this), () => CanPreview);
        RemoveCommand = new RelayCommand(async () => await owner.RemoveAsync(this));
        RetryCommand = new RelayCommand(async () => await owner.RetryAsync(this), () => HasFailures);
        OpenOriginCommand = new RelayCommand(() => owner.OpenOrigin(this), () => _dto.Kind != SourceKind.Link);
        FilterCommand = new RelayCommand(p => { if (Enum.TryParse<SourceItemFilter>(p as string, out var f)) Filter = f; });
        SelectAllCommand = new RelayCommand(SelectAll);
        KeepCommand = new RelayCommand(async () => await owner.KeepAsync(this), () => CanKeep);
        ExcludeCommand = new RelayCommand(async () => await owner.ExcludeAsync(this, true));
        IncludeCommand = new RelayCommand(async () => await owner.ExcludeAsync(this, false));
        RemoveItemsCommand = new RelayCommand(async () => await owner.RemoveItemsAsync(this));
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
    /// <summary>A failed copy or a failed preparation: «Reintentar» queues it again.</summary>
    public bool HasFailures => _dto.Items.Any(i => i.State == SourceItemState.Failed || SourceText.InPreparation(i) && i.Preparation == PreparationState.Failed);
    /// <summary>Once some file is being prepared, a folder counts its prepared files (53 A).</summary>
    bool AnyPreparation => _dto.Items.Any(SourceText.InPreparation);
    public int PreparedCount => _dto.Items.Count(i => SourceText.InPreparation(i) && i.Preparation == PreparationState.Prepared);
    public string FolderStateText => AnyPreparation
        ? Loc.Format("Sources.Folder.Prepared", ("prepared", PreparedCount), ("total", _dto.Items.Count))
        : Loc.Format("Sources.Folder.Ready", ("ready", ReadyCount), ("total", _dto.Items.Count));
    public PillKind FolderStateKind => (AnyPreparation ? PreparedCount : ReadyCount) == _dto.Items.Count ? PillKind.Ok : HasFailures ? PillKind.Warn : PillKind.Info;
    // «Voces que se oyen» (53 A): a folder gathers its files' characters.
    (string Names, long UnrecognizedMs) Heard => SourceText.Heard(_dto.Items);
    public string VoicesText => Heard.Names;
    public string? VoicesTooltip => VoicesText.Length > 0 ? VoicesText : null;
    public string UnrecognizedText => SourceText.Unrecognized(Heard);
    public string NoVoicesText => Heard is { Names.Length: 0, UnrecognizedMs: <= 0 } ? "—" : "";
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
    /// <summary>The kind of source and where it comes from; the kind left the table for the voices (53 A).</summary>
    public string Tooltip => Loc.Format("Sources.Tooltip", ("kind", TypeText), ("origin", _dto.Origin));

    public bool IsExpanded
    {
        get => _expanded;
        set
        {
            if (!Set(ref _expanded, value)) return;
            _owner.RememberExpanded(Id, value);
            foreach (var name in new[] { nameof(ShowTools), nameof(NothingShown), nameof(HasSelection) }) Raise(name);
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
        // D235: a file the filter no longer shows (kept, excluded, back in the folder) leaves the selection.
        var dropped = false;
        foreach (var file in Files.Where(f => f.IsSelected && !Shows(f))) { file.IsSelected = false; dropped = true; }
        Raise(string.Empty);
        if (dropped) SelectionChanged();
    }

    public ICommand ToggleCommand { get; }
    public ICommand DetailCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand RetryCommand { get; }
    public ICommand OpenOriginCommand { get; }

    // ------------------------------------------------------------------ D235 (170 C): the filter, the selection and its bar

    SourceItemFilter _filter;
    SourceFileRow? _anchor;
    SourceItemsImpactDto? _impact;
    int _selectionVersion;

    public SourceItemFilter Filter
    {
        get => _filter;
        set
        {
            if (_filter == value) return;
            _filter = value;
            _owner.RememberFilter(Id, value);
            foreach (var file in Files) file.IsSelected = false;
            _anchor = null;
            foreach (var file in Files) file.RaiseShown();
            Raise(string.Empty);
            SelectionChanged();
        }
    }

    public bool Shows(SourceFileRow file) => _filter switch
    {
        SourceItemFilter.InFolder => !file.Dto.Gone && !file.Dto.Excluded,
        SourceItemFilter.Gone => file.Dto.Gone && !file.Dto.Excluded,
        SourceItemFilter.Excluded => file.Dto.Excluded,
        _ => true,
    };

    public ICommand FilterCommand { get; }
    public bool FilterAll => _filter == SourceItemFilter.All;
    public bool FilterInFolder => _filter == SourceItemFilter.InFolder;
    public bool FilterGone => _filter == SourceItemFilter.Gone;
    public bool FilterExcluded => _filter == SourceItemFilter.Excluded;
    public string FilterAllText => Loc.Format("Sources.Filter.All", ("count", N(_dto.Items.Count)));
    public string FilterInFolderText => Loc.Format("Sources.Filter.InFolder", ("count", N(_dto.Items.Count(i => !i.Gone && !i.Excluded))));
    public string FilterGoneText => Loc.Format("Sources.Filter.Gone", ("count", N(_dto.Items.Count(i => i.Gone && !i.Excluded))));
    public string FilterExcludedText => Loc.Format("Sources.Filter.Excluded", ("count", N(_dto.Items.Count(i => i.Excluded))));
    /// <summary>The folder's toolbar (filter and select-all) shows while it is unfolded.</summary>
    public bool ShowTools => IsFolder && IsExpanded;
    public bool NothingShown => ShowTools && !Files.Any(Shows);
    /// <summary>«● N ya no están en la carpeta» on the folder's row.</summary>
    public bool HasGoneNotice => IsFolder && _dto.GoneNotice > 0;
    public string GoneNoticeText => _dto.GoneNotice > 0 ? Loc.Plural("Sources.Gone.Notice", _dto.GoneNotice) : "";

    static string N(int n) => n.ToString("N0", Loc.Instance.Culture);

    List<SourceFileRow> Selected => Files.Where(f => f.IsSelected).ToList();
    public IReadOnlyList<SourceFileRow> SelectedFiles => Selected;
    public int SelectedCount => Files.Count(f => f.IsSelected);
    public bool HasSelection => IsFolder && IsExpanded && SelectedCount > 0;
    public string SelectedText => Loc.Plural("Sources.Bulk.Selected", SelectedCount);
    /// <summary>« · 11.840 frases · 612 clips · 14 compuestas», once the Host counted them.</summary>
    public string CountsText => _impact is { } i && i.Items == SelectedCount
        ? " · " + Loc.Format("Sources.Bulk.Counts", ("phrases", N(i.Phrases)), ("clips", N(i.Clips)), ("composed", N(i.Composed))) : "";
    public bool CanKeep => Files.Any(f => f.IsSelected && f.Dto.Gone && !f.Dto.GoneKept && !f.Dto.Excluded);
    /// <summary>Every selected file is excluded: the bar offers «Incluir de nuevo» instead of «Excluir del proyecto…».</summary>
    public bool AllExcluded => SelectedCount > 0 && Files.Where(f => f.IsSelected).All(f => f.Dto.Excluded);
    public bool ShowExclude => !AllExcluded;
    /// <summary>The select-all box: checked when every file shown is selected, empty when none is, mixed otherwise.</summary>
    public bool? AllSelected
    {
        get
        {
            var shown = Files.Where(Shows).ToList();
            var selected = shown.Count(f => f.IsSelected);
            return selected == 0 ? false : selected == shown.Count ? true : null;
        }
    }

    public ICommand SelectAllCommand { get; }
    public ICommand KeepCommand { get; }
    public ICommand ExcludeCommand { get; }
    public ICommand IncludeCommand { get; }
    public ICommand RemoveItemsCommand { get; }

    void SelectAll()
    {
        var shown = Files.Where(Shows).ToList();
        var select = shown.Any(f => !f.IsSelected);
        foreach (var file in shown) file.IsSelected = select;
        _anchor = null;
        SelectionChanged();
    }

    /// <summary>A file's check box was clicked; with Shift, every file shown between it and the one clicked before takes its value.</summary>
    public void Toggle(SourceFileRow file, bool range)
    {
        var value = !file.IsSelected;
        var shown = Files.Where(Shows).ToList();
        var from = _anchor is null ? -1 : shown.IndexOf(_anchor);
        var to = shown.IndexOf(file);
        if (range && from >= 0 && to >= 0)
            for (var i = Math.Min(from, to); i <= Math.Max(from, to); i++) shown[i].IsSelected = value;
        else file.IsSelected = value;
        _anchor = file;
        SelectionChanged();
    }

    /// <summary>The selection changed: its texts, and its counts asked again of the Host.</summary>
    internal void SelectionChanged()
    {
        _selectionVersion++;
        _impact = null;
        foreach (var name in new[] { nameof(SelectedCount), nameof(HasSelection), nameof(SelectedText), nameof(CountsText), nameof(CanKeep),
                     nameof(AllExcluded), nameof(ShowExclude), nameof(AllSelected) })
            Raise(name);
        if (SelectedCount > 0) _owner.RequestImpact(this, _selectionVersion);
        // The bar's buttons depend on the selection.
        CommandManager.InvalidateRequerySuggested();
    }

    internal void SetImpact(int version, SourceItemsImpactDto impact)
    {
        if (version != _selectionVersion) return;
        _impact = impact;
        Raise(nameof(CountsText));
    }

    internal void ClearSelection()
    {
        foreach (var file in Files) file.IsSelected = false;
        _anchor = null;
        SelectionChanged();
    }
}

/// <summary>D235 (170 C): what a folder's episode list shows.</summary>
public enum SourceItemFilter { All, InFolder, Gone, Excluded }

/// <summary>The «Fuentes» tab (screen 41 B, D80): the project's sources in one table, the add dialog
/// (42 A), the empty project (42 C), the preview panel (43 A) and the page conditions of the 41 sheet.</summary>
public sealed class SourcesViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    readonly ProjectViewModel _project;
    readonly HashSet<Guid> _expanded = [];
    readonly Dictionary<Guid, SourceItemFilter> _filters = [];
    bool _goneTip;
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
                     nameof(HasBlocking), nameof(BlockingTitle), nameof(BlockingText), nameof(ModelsMissing), nameof(HasGoneNotice) })
            Raise(name);
        // D235: the footer's tip follows the folder's notice.
        if (HasGoneNotice != _goneTip)
        {
            _goneTip = HasGoneNotice;
            _shell.RefreshTip();
        }
    }

    void BuildLanguages() =>
        _languages = SourceLanguages.Codes.Select(c => new LanguageChoice(c)).OrderBy(c => c.Name, StringComparer.Create(Loc.Instance.Culture, true)).ToList();

    public LanguageChoice? Choice(string code) => _languages.FirstOrDefault(l => l.Code == code);

    public void RememberExpanded(Guid id, bool expanded)
    {
        if (expanded) _expanded.Add(id);
        else _expanded.Remove(id);
    }

    public void RememberFilter(Guid id, SourceItemFilter filter) => _filters[id] = filter;

    /// <summary>D235: some folder's files left it and nobody chose what to do with them (the tab's tip says how).</summary>
    public bool HasGoneNotice => _data?.Sources.Any(s => s.GoneNotice > 0) == true;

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
                var row = new SourceRow(this, source, _expanded.Contains(source.Id), _data.ToolsReady, _filters.GetValueOrDefault(source.Id));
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

    /// <summary>«preparation.progress» (S4, 53 A): one file's stage and bar, without a refresh.</summary>
    public void OnPreparation(Guid item, PreparationState stage, int percent)
    {
        if (_files.TryGetValue(item, out var file)) file.UpdatePreparation(stage, percent);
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
            // S9 (91 A, D131): files or a folder that bring several audio tracks ask which one, in «Añadir fuente».
            if (request.Kind is SourceKind.File or SourceKind.Folder && request.Track is null && request.Paths is { Count: > 0 } paths)
            {
                TrackProbeDto? probe;
                // Review of S9: tracks that cannot be read never stop an add that worked before S9.
                try { probe = await _shell.Client.ProbeTracksAsync(ProjectId, new TrackProbeRequest(request.Kind, paths)); }
                catch (HostApiException) { probe = null; }
                if (probe is { WithTracks: > 0 })
                {
                    if (await _shell.Dialogs.AddSourceTracksAsync(_shell, ProjectId, request.Kind, paths, probe) is { } chosen) Accept(chosen);
                    return;
                }
            }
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

    // ------------------------------------------------------------------ D235 (170 C): several files of a folder

    /// <summary>The selection's counts, asked a moment after it stops changing; an answer for an older selection is dropped.</summary>
    public async void RequestImpact(SourceRow row, int version)
    {
        await Task.Delay(150);
        var ids = row.SelectedFiles.Select(f => f.Id).ToList();
        if (ids.Count == 0) return;
        try { row.SetImpact(version, await _shell.Client.ItemsImpactAsync(ProjectId, row.Id, new SourceItemsRequest(ids))); }
        catch (HostApiException) { }
    }

    /// <summary>«Mantener y no avisar más».</summary>
    public async Task KeepAsync(SourceRow row)
    {
        try
        {
            _data = await _shell.Client.KeepGoneItemsAsync(ProjectId, row.Id, new SourceItemsRequest(row.SelectedFiles.Select(f => f.Id).ToList()));
            Rebuild();
            RaisePage();
        }
        catch (HostApiException ex) { ShowError(ex); }
    }

    /// <summary>«Excluir del proyecto…» asks first; «Incluir de nuevo» does not.</summary>
    public async Task ExcludeAsync(SourceRow row, bool exclude)
    {
        var ids = row.SelectedFiles.Select(f => f.Id).ToList();
        if (ids.Count == 0) return;
        if (!exclude)
        {
            try
            {
                _data = await _shell.Client.SetItemsExcludedAsync(ProjectId, row.Id, new SourceItemsExcludeRequest(ids, false));
                Rebuild();
                RaisePage();
            }
            catch (HostApiException ex) { ShowError(ex); }
            return;
        }
        var done = await _shell.Dialogs.ConfirmAsync(_shell, Loc.Text("Sources.Exclude.Caption"), Loc.Plural("Sources.Exclude.Question", ids.Count),
            Loc.Text("Sources.Exclude.Text"), Loc.Text("Sources.Exclude.Action"), danger: false, async () =>
            {
                _data = await _shell.Client.SetItemsExcludedAsync(ProjectId, row.Id, new SourceItemsExcludeRequest(ids, true));
            });
        if (!done) return;
        Rebuild();
        RaisePage();
    }

    /// <summary>«Quitar del proyecto…»: the shared dialog, «Mantenerlos en el proyecto» chosen by default.</summary>
    public async Task RemoveItemsAsync(SourceRow row)
    {
        var files = row.SelectedFiles.Select(f => f.Dto).ToList();
        if (files.Count == 0) return;
        var result = await _shell.Dialogs.RemoveSourceItemsAsync(_shell, ProjectId, row.Dto, files);
        if (result is null) return;
        _data = result;
        Rebuild();
        RaisePage();
        _project.OnSourcesChanged();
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
    readonly PcmPlayer _player = new();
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
        // Pieces decoded exactly by the Host: Windows' own FLAC decoder lands far from the time asked.
        _player.Ended += () =>
        {
            Stop();
            _position = _player.PositionMs;
            Raise(nameof(Position));
            Raise(nameof(PositionText));
        };
        _player.Failed += _ =>
        {
            Stop();
            PlayError = Loc.Text("Sources.Detail.PlayFailed");
        };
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
    public PillKind StateKind => SourceText.StateKind(Item);
    /// <summary>S9 (sheet 92 case 5): which audio track the file was copied from, when it brought several.</summary>
    public string? TrackText => SourceText.TrackUsed(Item.Track);
    public bool HasTrackText => TrackText is not null;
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
    /// <summary>The file has its audio copy in the project, so it can be played.</summary>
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
            // A click on the waveform while playing goes on playing from there.
            if (Playing) StartPlayer();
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
        if (!_disposed && Item.AudioPath is not null)
        {
            AudioReady = true;
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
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
        foreach (var name in new[] { nameof(Title), nameof(Subtitle), nameof(StateText), nameof(StateKind), nameof(TrackText), nameof(HasTrackText), nameof(Doubtful), nameof(DoubtText),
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
            Stop();
            _position = _player.PositionMs;
            Raise(nameof(Position));
            Raise(nameof(PositionText));
            return;
        }
        PlayError = null;
        if (_ranged && (_position < _start || _position >= _end)) _position = _start;
        else if (_position >= DurationMs) _position = 0;
        Playing = true;
        StartPlayer();
        _clock.Start();
        Raise(nameof(Position));
        Raise(nameof(PositionText));
    }

    void StartPlayer()
    {
        var item = Item.Id;
        var project = _owner.ProjectId;
        // To the end of the file: the clock stops at the range's end as it is when reached, so editing
        // the range or switching to the whole file while playing takes effect (review 1).
        _player.Play((start, length, stop) => _shell.Client.AudioAsync(project, item, start, length, stop), _position, DurationMs);
    }

    void Stop()
    {
        _player.Stop();
        Playing = false;
        _clock.Stop();
    }

    void Tick()
    {
        if (!_player.Playing) return;
        _position = _player.PositionMs;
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
        Stop();
        if (_save.IsEnabled)
        {
            _save.Stop();
            _ = SaveRangeAsync();
        }
        _player.Dispose();
    }
}
