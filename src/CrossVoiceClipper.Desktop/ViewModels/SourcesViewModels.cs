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
    /// <summary>M7.4 (214 A): what a file says that another one says too, the same episode or inside it; parts in common are not marked in Fuentes.</summary>
    public static IReadOnlyList<SourceRepeatDto> Repeats(SourceItemDto item) => item.Repeats?.Where(r => r.Kind != SourceRepeatKind.Parts).ToList() ?? [];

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

    /// <summary>M2 (176 D): «70.412 archivos de audio y vídeo · 12,4 GB».</summary>
    public static string FolderCount(SourceFolderCheckDto check) =>
        Loc.Format("Sources.Add.FolderCount", ("count", check.Files.ToString("N0", Loc.Instance.Culture)), ("size", Display.Bytes(check.Bytes)));

    /// <summary>D299: what goes with a source besides its audio copy; nothing for one with no phrases yet, unless it is a folder. The composed
    /// lines that use its pieces stay when a whole source is removed, so they are not counted.</summary>
    public static string Lost(SourceDto source, SourceItemsImpactDto impact)
    {
        static string N(int n) => n.ToString("N0", Loc.Instance.Culture);
        var folder = source.Kind == SourceKind.Folder;
        var lost = !folder && impact is { Phrases: 0, Clips: 0 } ? "" : Loc.Format(folder ? "Sources.Remove.FolderLost" : "Sources.Remove.Lost", ("files", N(source.Items.Count)), ("phrases", N(impact.Phrases)),
            ("clips", N(impact.Clips)), ("published", N(impact.Published)));
        return impact.Samples == 0 ? lost : (lost + " " + Samples(impact)).Trim();
    }

    /// <summary>M9.6: the voice samples that are of these files, which go with them; nothing when none is.</summary>
    public static string Samples(SourceItemsImpactDto impact) => impact.Samples == 0 ? "" : Loc.Plural("Sources.Remove.Samples", impact.Samples);

    /// <summary>M2 (176 D, 177 A): why a folder is not added, as a title.</summary>
    public static string FolderProblemTitle(SourceFolderCheckDto check) => check.Problem is { } code ? Display.ErrorTitle(code) : "";

    /// <summary>M2 (176 D, 177 A): what to do instead; a folder of the library names the project whose clips it keeps.</summary>
    public static string FolderProblemText(SourceFolderCheckDto check) => check switch
    {
        { Problem: ErrorCodes.SourceFolderInLibrary, Project: { Length: > 0 } project } => Loc.Format("Sources.Add.InLibrary.Project", ("name", project)),
        { Problem: { } code } => Display.ErrorHelp(code, null),
        _ => "",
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
        RemoveCommand = new RelayCommand(async () => await owner.RemoveItemsAsync(Parent, [this]));
        ExcludeCommand = new RelayCommand(async () => await owner.ExcludeAsync(Parent, true, [this]));
        IncludeCommand = new RelayCommand(async () => await owner.ExcludeAsync(Parent, false, [this]));
        KeepCommand = new RelayCommand(async () => await owner.KeepAsync(Parent, [this]));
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
    /// <summary>D299: its bin, «⋯» and right click act on this file alone, whatever is selected.</summary>
    public ICommand RemoveCommand { get; }
    public ICommand ExcludeCommand { get; }
    public ICommand IncludeCommand { get; }
    public ICommand KeepCommand { get; }
    /// <summary>It left the folder and its notice still shows.</summary>
    public bool CanKeep => Dto is { Gone: true, GoneKept: false, Excluded: false };
    /// <summary>Its menu offers the selection too when this file is in it with others.</summary>
    public bool IsAmongSelected => IsSelected && Parent.SelectedCount > 1;
    public bool ShowExcludeSelected => IsAmongSelected && !Parent.AllExcluded;
    public bool ShowIncludeSelected => IsAmongSelected && Parent.AllExcluded;
    public bool ShowKeepSelected => IsAmongSelected && Parent.CanKeep;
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

    // ------------------------------------------------------------------ M7.4 (214 A)

    SourceRepeatDto? FirstRepeat => SourceText.Repeats(_dto) is [var first, ..] ? first : null;
    /// <summary>Under its name: what it repeats and how much.</summary>
    public bool HasRepeat => FirstRepeat is not null;
    (string Before, string After) RepeatText
    {
        get
        {
            if (FirstRepeat is not { } r) return ("", "");
            var key = r.Kind switch { SourceRepeatKind.Same => "Sources.Repeat.Same", SourceRepeatKind.Inside => "Sources.Repeat.Inside", _ => "Sources.Repeat.Holds" };
            var text = Loc.Format(key, ("name", "\u0000"), ("percent", r.Percent.ToString("N0", Loc.Instance.Culture))).Split('\u0000');
            return (text[0], text.Length > 1 ? text[1] : "");
        }
    }
    public string RepeatBefore => RepeatText.Before;
    public string RepeatName => FirstRepeat?.Name ?? "";
    public string RepeatAfter => RepeatText.After;
    /// <summary>The whole line, for its tooltip when the column cuts it.</summary>
    public string RepeatWhole => RepeatBefore + RepeatName + RepeatAfter;
    /// <summary>«Sobra»: the copy Clipper would leave out, with the file that stays in its place.</summary>
    public bool IsLeftOver => _dto.LeftOverFor is not null && !_dto.Excluded;
    public string LeftOverTooltip => _dto.LeftOverFor is { } kept ? Loc.Format("Sources.Repeat.LeftOver.Tooltip", ("name", _owner.NameOf(kept))) : "";
    /// <summary>«Se queda»: the copy Clipper would keep of the ones that repeat it.</summary>
    public bool IsKept => !_dto.Excluded && _owner.Stays(Id);
    /// <summary>D299: with «Repetidos», where the row goes in the frame of a file and its copies.</summary>
    public PairPlace Pair { get; private set; }
    public bool IsUnderKept => Pair is PairPlace.Copy or PairPlace.LastCopy;
    internal void PlaceInPair(bool underKept, bool joinsNext)
    {
        var place = underKept ? joinsNext ? PairPlace.Copy : PairPlace.LastCopy : joinsNext ? PairPlace.Kept : PairPlace.None;
        if (Pair == place) return;
        Pair = place;
        Raise(nameof(Pair));
        Raise(nameof(IsUnderKept));
    }
    /// <summary>Once its acquisition is done, the state column shows its preparation (S4, 53 A).</summary>
    bool InPreparation => _dto.State == SourceItemState.Ready && _preparation != PreparationState.NotReady;
    /// <summary>M2 (178 B): the project's work is paused and this file had not been copied yet, or its preparation was the one stopped:
    /// «● En pausa» in amber. A prepared or failed file keeps its pill, and a queued one «En cola para preparar».</summary>
    public bool IsPaused => _dto.Paused && !ShowOk && !ShowError;
    public string StateText => IsPaused ? Loc.Text("Sources.Item.Paused")
        : InPreparation ? SourceText.Preparation(_preparation) : SourceText.State(_dto, _toolsReady);
    /// <summary>S9 (sheet 92 case 4): a file that lacked the language its source chose, copied from its main track.</summary>
    public string? TrackNote => _dto.Track is { Fallback: true } ? SourceText.TrackUsed(_dto.Track) : null;
    public bool HasTrackNote => TrackNote is not null;
    public PillKind StateKind => IsPaused ? PillKind.Warn : InPreparation ? SourceText.PreparationKind(_preparation) : SourceText.StateKind(_dto.State);
    public bool IsReady => _dto.State == SourceItemState.Ready;
    public bool IsFailed => _dto.State == SourceItemState.Failed;
    /// <summary>A plain line with a dot, for the states that are on their way.</summary>
    public bool IsWorking => !IsReady && !IsFailed && !HasProgress;
    public bool HasProgress => _dto.State is SourceItemState.Downloading or SourceItemState.Copying && _progress is not null;
    // The state column (41 B with 53 A): a green pill when ready or prepared, a red one when it failed,
    // a bar while it downloads, copies, transcribes or analyzes, and a line with a dot otherwise.
    public bool ShowOk => InPreparation ? _preparation == PreparationState.Prepared : IsReady;
    public bool ShowError => InPreparation ? _preparation == PreparationState.Failed : IsFailed;
    public bool ShowProgress => !IsPaused && (InPreparation ? _preparation is PreparationState.Transcribing or PreparationState.AnalyzingVoices or PreparationState.DetectingSounds : HasProgress);
    public bool ShowDot => !ShowOk && !ShowError && !ShowProgress;
    public Brush DotBrush => VoiceText.BrushOf(IsPaused ? "Clipper.Warning" : !InPreparation ? "Clipper.Accent"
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
        foreach (var name in new[] { nameof(Progress), nameof(ProgressText), nameof(HasProgress), nameof(IsWorking), nameof(IsPaused), nameof(StateText), nameof(StateKind),
                     nameof(ShowOk), nameof(ShowError), nameof(ShowProgress), nameof(ShowDot), nameof(DotBrush), nameof(TrackNote), nameof(HasTrackNote) })
            Raise(name);
    }
}

/// <summary>One source in the table (41 B): a folder that unfolds into its episodes, or a file or
/// link with its single file. A refresh updates it in place when its files are the same.
/// M2: a folder with very many files opens folded, and its file rows are built only once it unfolds; what the folder's row shows
/// of its files is counted once per refresh.</summary>
public sealed class SourceRow : ObservableObject
{
    /// <summary>M2: a folder with more files than this opens folded the first time it shows.</summary>
    public const int FoldAbove = 200;

    readonly SourcesViewModel _owner;
    SourceDto _dto;
    bool _expanded;
    bool _toolsReady;
    // Whether Files holds a row for each of the folder's files (a file or link source always does).
    bool _built;
    FolderCounts _counts;
    LanguageChoice? _language;

    public SourceRow(SourcesViewModel owner, SourceDto dto, bool expanded, bool toolsReady, SourceItemFilter filter = SourceItemFilter.All)
    {
        _owner = owner;
        _dto = dto;
        _expanded = expanded;
        _toolsReady = toolsReady;
        _filter = filter;
        _counts = FolderCounts.Of(dto.Items);
        _kept = KeptOf(dto);
        if (!IsFolder || expanded) Build();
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
        ExcludeFileCommand = new RelayCommand(async () => await owner.ExcludeFileAsync(this, true), () => CanExcludeFile);
        IncludeFileCommand = new RelayCommand(async () => await owner.ExcludeFileAsync(this, false), () => CanIncludeFile);
    }

    /// <summary>A row per file, built the first time the folder unfolds.</summary>
    void Build()
    {
        if (_built) return;
        _built = true;
        var files = new List<SourceFileRow>(_dto.Items.Count);
        foreach (var item in _dto.Items) files.Add(new SourceFileRow(_owner, this, item, _toolsReady));
        Files.ReplaceAll(files);
        _owner.Register(files);
        ShowFiltered();
    }

    public SourceDto Dto => _dto;
    public Guid Id => _dto.Id;
    public string Name => _dto.Name;
    public bool IsFolder => _dto.Kind == SourceKind.Folder;
    public Geometry Icon => SourceText.Icon(_dto.Kind, _dto.Origin);
    public string TypeText => _dto.Kind == SourceKind.Link ? SourceText.LinkKind(_dto.Origin) : SourceText.Kind(_dto.Kind);
    public bool Watched => IsFolder && !_dto.OriginUnavailable;
    public bool Unavailable => IsFolder && _dto.OriginUnavailable;
    /// <summary>Every file of the source, once built (a folder's when it first unfolds).</summary>
    public ResettableCollection<SourceFileRow> Files { get; } = [];
    /// <summary>M2: the files the folder's filter shows, which its list lays out (virtualized).</summary>
    public ResettableCollection<SourceFileRow> ShownFiles { get; } = [];
    /// <summary>The file of a file or link source, whose state and progress the row shows.</summary>
    public SourceFileRow? Single => IsFolder ? null : Files.FirstOrDefault();
    public string DurationText => IsFolder
        ? SourceText.Total(_counts.AnyDuration ? _counts.DurationMs : null)
        : SourceText.Total(Single?.Dto.DurationMs);
    public int ReadyCount => _counts.Ready;
    /// <summary>A failed copy or a failed preparation: «Reintentar» queues it again.</summary>
    public bool HasFailures => _counts.Failures > 0;
    /// <summary>Once some file is being prepared, a folder counts its prepared files (53 A).</summary>
    bool AnyPreparation => _counts.AnyPreparation;
    public int PreparedCount => _counts.Prepared;
    /// <summary>M2 (178 B): the project's work is paused while this folder still has files to copy or prepare: «En pausa · N de M».</summary>
    public bool FolderPaused => IsFolder && (_counts.Paused > 0 || _owner.WorkPaused && (AnyPreparation ? PreparedCount : ReadyCount) < _counts.Total);
    public string FolderStateText => FolderPaused
        // The 178 mockups mark the paused pill with a dot, as the extraction's own.
        ? "● " + Loc.Format("Sources.Folder.Paused", ("prepared", N(PreparedCount)), ("total", N(_counts.Total)))
        : AnyPreparation
            ? Loc.Format("Sources.Folder.Prepared", ("prepared", N(PreparedCount)), ("total", N(_counts.Total)))
            : Loc.Format("Sources.Folder.Ready", ("ready", N(ReadyCount)), ("total", N(_counts.Total)));
    public PillKind FolderStateKind => FolderPaused ? PillKind.Warn
        : (AnyPreparation ? PreparedCount : ReadyCount) == _counts.Total ? PillKind.Ok : HasFailures ? PillKind.Warn : PillKind.Info;
    // «Voces que se oyen» (53 A): a folder gathers its files' characters.
    (string Names, long UnrecognizedMs) Heard => _counts.Heard;
    public string VoicesText => Heard.Names;
    public string? VoicesTooltip => VoicesText.Length > 0 ? VoicesText : null;
    public string UnrecognizedText => SourceText.Unrecognized(Heard);
    public string NoVoicesText => Heard is { Names.Length: 0, UnrecognizedMs: <= 0 } ? "—" : "";
    public bool CanPreview => !IsFolder && Single?.Dto.AudioPath is not null;
    public bool Mixed => _dto.LanguageMixed;
    public bool HasLanguage => _counts.AnyAudio || _dto.Language is not null;
    public bool NoLanguage => !HasLanguage;
    /// <summary>A single file's doubtful detection, confirmed from the row; a folder's episodes have their own.</summary>
    public bool Doubtful => !IsFolder && Single?.Doubtful == true;
    public bool AnyDoubtful => IsFolder && _counts.AnyDoubtful;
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
            if (value) Build();
            _owner.RememberExpanded(Id, value);
            foreach (var name in new[] { nameof(ShowTools), nameof(NothingShown), nameof(HasSelection), nameof(AllSelected), nameof(RemoveSelectedText), nameof(ExcludeSelectedText), nameof(IncludeSelectedText), nameof(KeepSelectedText) }) Raise(name);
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
    public bool SameShape(SourceDto dto)
    {
        if (dto.Id != _dto.Id || dto.Items.Count != _dto.Items.Count) return false;
        for (var i = 0; i < dto.Items.Count; i++)
            if (dto.Items[i].Id != _dto.Items[i].Id) return false;
        return true;
    }

    public void Update(SourceDto dto, bool toolsReady)
    {
        // D299: with «Repetidos», a selected copy that now stays (the one that stayed was excluded) leaves the selection, or removing it would leave none.
        var over = _built && _filter == SourceItemFilter.Repeats ? Files.Where(f => f.IsSelected && f.IsLeftOver).ToHashSet() : [];
        _dto = dto;
        _toolsReady = toolsReady;
        _counts = FolderCounts.Of(dto.Items);
        _kept = KeptOf(dto);
        var dropped = false;
        if (_built)
        {
            for (var i = 0; i < dto.Items.Count; i++) Files[i].Update(dto.Items[i], toolsReady);
            // D235: a file the filter no longer shows (kept, excluded, back in the folder) leaves the selection.
            foreach (var file in Files)
                if (file.IsSelected && (!Shows(file) || over.Contains(file) && !file.IsLeftOver)) { file.IsSelected = false; dropped = true; }
            ShowFiltered();
        }
        _language = dto.Language is { } code ? _owner.Choice(code) : null;
        Raise(string.Empty);
        if (dropped) SelectionChanged();
    }

    /// <summary>M2 (178 B): the project's work was paused or resumed.</summary>
    internal void RaiseWork()
    {
        Raise(nameof(FolderPaused));
        Raise(nameof(FolderStateText));
        Raise(nameof(FolderStateKind));
    }

    public ICommand ToggleCommand { get; }
    public ICommand DetailCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand RetryCommand { get; }
    public ICommand OpenOriginCommand { get; }

    // ------------------------------------------------------------------ D235 (170 C): the filter, the selection and its bar

    SourceItemFilter _filter;
    SourceFileRow? _anchor;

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
            ShowFiltered();
            Raise(string.Empty);
            SelectionChanged();
        }
    }

    public bool Shows(SourceFileRow file) => Shows(file.Dto);

    bool Shows(SourceItemDto item) => _filter switch
    {
        SourceItemFilter.InFolder => !item.Gone && !item.Excluded,
        SourceItemFilter.Repeats => !item.Excluded && (item.LeftOverFor is not null || _kept.Contains(item.Id)),
        SourceItemFilter.Gone => item.Gone && !item.Excluded,
        SourceItemFilter.Excluded => item.Excluded,
        _ => true,
    };

    /// <summary>The files of this folder that stay in place of another one of it.</summary>
    HashSet<Guid> _kept = [];

    static HashSet<Guid> KeptOf(SourceDto dto) =>
        [.. dto.Items.Where(i => i.LeftOverFor is not null && !i.Excluded).Select(i => i.LeftOverFor!.Value).Intersect(dto.Items.Select(i => i.Id))];

    /// <summary>The list shows the files of the filter, in the folder's order; rows that stay keep their place and their state. D299: «Repetidos»
    /// shows each file that stays with its copies under it, so what goes with what is in sight.</summary>
    void ShowFiltered()
    {
        if (!_built) return;
        var shown = new List<SourceFileRow>(Files.Count);
        if (_filter == SourceItemFilter.Repeats)
        {
            var copies = Files.Where(f => f.IsLeftOver).ToLookup(f => f.Dto.LeftOverFor!.Value);
            foreach (var file in Files)
            {
                if (file.IsLeftOver ? _kept.Contains(file.Dto.LeftOverFor!.Value) : !_kept.Contains(file.Id)) continue;
                shown.Add(file);
                foreach (var copy in file.IsLeftOver ? [] : copies[file.Id]) shown.Add(copy);
            }
        }
        else
            foreach (var file in Files)
                if (Shows(file)) shown.Add(file);
        for (var i = 0; i < shown.Count; i++)
            shown[i].PlaceInPair(UnderKept(shown[i]), i + 1 < shown.Count && UnderKept(shown[i + 1]));
        ListSync.Sync(ShownFiles, shown, f => f.Id, f => f.Id, f => f, (_, _) => { });
    }

    bool UnderKept(SourceFileRow file) => _filter == SourceItemFilter.Repeats && file.IsLeftOver && _kept.Contains(file.Dto.LeftOverFor!.Value);

    public ICommand FilterCommand { get; }
    public bool FilterAll => _filter == SourceItemFilter.All;
    public bool FilterInFolder => _filter == SourceItemFilter.InFolder;
    public bool FilterRepeats => _filter == SourceItemFilter.Repeats;
    public string FilterRepeatsText => Loc.Format("Sources.Filter.Repeats", ("count", N(_counts.LeftOver)));
    /// <summary>M7.4: «Repetidos» shows while some file repeats another, or while it is chosen.</summary>
    public bool ShowRepeatsFilter => _counts.LeftOver > 0 || _filter == SourceItemFilter.Repeats;
    /// <summary>«● N sobran: repiten lo que se dice en otro archivo» on the folder's row.</summary>
    public bool HasRepeatsNotice => IsFolder && _counts.LeftOver > 0;
    public string RepeatsNoticeText => _counts.LeftOver > 0 ? Loc.Plural("Sources.Repeats.Notice", _counts.LeftOver) : "";
    /// <summary>With «Repetidos», the select-all takes the copies left over, so the one that stays of each is never taken by it.</summary>
    IEnumerable<SourceFileRow> Pickable => _filter == SourceItemFilter.Repeats ? ShownFiles.Where(f => f.IsLeftOver) : ShownFiles;
    public string SelectAllText => Loc.Text(_filter == SourceItemFilter.Repeats ? "Sources.Select.LeftOver" : "Sources.Select.All");
    public string SelectHint => Loc.Text(_filter == SourceItemFilter.Repeats ? "Sources.Select.LeftOver.Hint" : "Sources.Select.Hint");
    // D271: a file or a link added on its own is excluded, or included again, from its «⋯».
    public bool CanExcludeFile => !IsFolder && Single is { IsExcluded: false };
    public bool CanIncludeFile => !IsFolder && Single is { IsExcluded: true };
    public bool ShowSingleState => !IsFolder && Single is { IsExcluded: false };
    public bool SingleExcluded => !IsFolder && Single is { IsExcluded: true };
    public ICommand ExcludeFileCommand { get; }
    public ICommand IncludeFileCommand { get; }
    public bool FilterGone => _filter == SourceItemFilter.Gone;
    public bool FilterExcluded => _filter == SourceItemFilter.Excluded;
    public string FilterAllText => Loc.Format("Sources.Filter.All", ("count", N(_counts.Total)));
    public string FilterInFolderText => Loc.Format("Sources.Filter.InFolder", ("count", N(_counts.InFolder)));
    public string FilterGoneText => Loc.Format("Sources.Filter.Gone", ("count", N(_counts.Gone)));
    public string FilterExcludedText => Loc.Format("Sources.Filter.Excluded", ("count", N(_counts.Excluded)));
    /// <summary>The folder's toolbar (filter and select-all) shows while it is unfolded.</summary>
    public bool ShowTools => IsFolder && IsExpanded;
    public bool NothingShown => ShowTools && _built && ShownFiles.Count == 0;
    /// <summary>«● N ya no están en la carpeta» on the folder's row.</summary>
    public bool HasGoneNotice => IsFolder && _dto.GoneNotice > 0;
    public string GoneNoticeText => _dto.GoneNotice > 0 ? Loc.Plural("Sources.Gone.Notice", _dto.GoneNotice) : "";

    static string N(int n) => n.ToString("N0", Loc.Instance.Culture);

    List<SourceFileRow> Selected => Files.Where(f => f.IsSelected).ToList();
    public IReadOnlyList<SourceFileRow> SelectedFiles => Selected;
    public int SelectedCount => Files.Count(f => f.IsSelected);
    public bool HasSelection => IsFolder && IsExpanded && SelectedCount > 0;
    public string SelectedText => Loc.Plural("Sources.Bulk.Selected", SelectedCount);
    // A folded folder acts on none: its selection is out of sight.
    public bool CanKeep => HasSelection && Files.Any(f => f.IsSelected && f.CanKeep);
    /// <summary>Every selected file is excluded: the menus offer to include them again instead of excluding them.</summary>
    public bool AllExcluded => HasSelection && Files.Where(f => f.IsSelected).All(f => f.Dto.Excluded);
    /// <summary>The select-all box: checked when every file shown is selected, empty when none is, mixed otherwise.</summary>
    public bool? AllSelected
    {
        get
        {
            if (!ShownFiles.Any(f => f.IsSelected)) return false;
            return Pickable.All(f => f.IsSelected) ? true : null;
        }
    }

    /// <summary>D299: the selection's actions, in the folder's «⋯» and in the menu of a selected file.</summary>
    string OfSelected(string key) => Loc.Format(key, ("count", N(HasSelection ? SelectedCount : 0)));
    public string RemoveSelectedText => OfSelected("Sources.Menu.RemoveSelected");
    public string ExcludeSelectedText => OfSelected("Sources.Menu.ExcludeSelected");
    public string IncludeSelectedText => OfSelected("Sources.Menu.IncludeSelected");
    public string KeepSelectedText => Loc.Format("Sources.Menu.KeepSelected", ("count", N(HasSelection ? Files.Count(f => f.IsSelected && f.CanKeep) : 0)));
    public bool ShowExcludeSelected => IsFolder && !AllExcluded;
    /// <summary>A folder's removal says that it is the whole folder.</summary>
    public string RemoveMenuText => Loc.Text(IsFolder ? "Sources.Menu.RemoveFolder" : "Sources.Menu.Remove");

    public ICommand SelectAllCommand { get; }
    public ICommand KeepCommand { get; }
    public ICommand ExcludeCommand { get; }
    public ICommand IncludeCommand { get; }
    public ICommand RemoveItemsCommand { get; }

    void SelectAll()
    {
        var pickable = Pickable.ToHashSet();
        var select = pickable.Any(f => !f.IsSelected);
        foreach (var file in ShownFiles) file.IsSelected = select && pickable.Contains(file);
        _anchor = null;
        SelectionChanged();
    }

    /// <summary>A file's check box was clicked; with Shift, every file shown between it and the one clicked before takes its value.</summary>
    public void Toggle(SourceFileRow file, bool range)
    {
        var value = !file.IsSelected;
        var from = _anchor is null ? -1 : ShownFiles.IndexOf(_anchor);
        var to = range && from >= 0 ? ShownFiles.IndexOf(file) : -1;
        if (range && from >= 0 && to >= 0)
            for (var i = Math.Min(from, to); i <= Math.Max(from, to); i++) ShownFiles[i].IsSelected = value;
        else file.IsSelected = value;
        _anchor = file;
        SelectionChanged();
    }

    /// <summary>The selection changed: its count and what the folder's «⋯» offers for it.</summary>
    internal void SelectionChanged()
    {
        foreach (var name in new[] { nameof(SelectedCount), nameof(HasSelection), nameof(SelectedText), nameof(CanKeep), nameof(AllExcluded), nameof(AllSelected),
                     nameof(RemoveSelectedText), nameof(ExcludeSelectedText), nameof(IncludeSelectedText), nameof(KeepSelectedText), nameof(ShowExcludeSelected) })
            Raise(name);
        CommandManager.InvalidateRequerySuggested();
    }

    internal void ClearSelection()
    {
        foreach (var file in Files) file.IsSelected = false;
        _anchor = null;
        SelectionChanged();
    }
}

/// <summary>M2: what a folder's row shows of its files, counted in one pass when its data arrives (a folder may hold thousands of
/// files, and its row reads these on every refresh).</summary>
readonly record struct FolderCounts(int Total, int Ready, int Prepared, bool AnyPreparation, int Failures, long DurationMs, bool AnyDuration,
    int InFolder, int Gone, int Excluded, bool AnyDoubtful, bool AnyAudio, int Paused, (string Names, long UnrecognizedMs) Heard, int LeftOver = 0)
{
    public static FolderCounts Of(IReadOnlyList<SourceItemDto> items)
    {
        int ready = 0, prepared = 0, failures = 0, inFolder = 0, gone = 0, excluded = 0, paused = 0, leftOver = 0;
        bool anyPreparation = false, anyDuration = false, anyDoubtful = false, anyAudio = false;
        long duration = 0;
        foreach (var item in items)
        {
            var preparing = SourceText.InPreparation(item);
            if (item.State == SourceItemState.Ready) ready++;
            if (preparing) anyPreparation = true;
            if (preparing && item.Preparation == PreparationState.Prepared) prepared++;
            // An excluded file is not retried, so its failure asks for nothing.
            if (!item.Excluded && (item.State == SourceItemState.Failed || preparing && item.Preparation == PreparationState.Failed)) failures++;
            if (item.DurationMs is { } ms) { duration += ms; anyDuration = true; }
            if (item.Excluded) excluded++;
            else if (item.Gone) gone++;
            else inFolder++;
            if (item.Language.Doubtful) anyDoubtful = true;
            if (item.AudioPath is not null) anyAudio = true;
            if (item.Paused) paused++;
            // M7.4 (214 A).
            if (!item.Excluded && item.LeftOverFor is not null) leftOver++;
        }
        return new FolderCounts(items.Count, ready, prepared, anyPreparation, failures, duration, anyDuration, inFolder, gone, excluded, anyDoubtful,
            anyAudio, paused, SourceText.Heard(items), leftOver);
    }
}

/// <summary>D299: a row's place in the frame of a file and its copies, with «Repetidos».</summary>
public enum PairPlace { None, Kept, Copy, LastCopy }

/// <summary>D235 (170 C): what a folder's episode list shows. M7.4 (214 A): «Repetidos», each file that stays with its copies under it (D299).</summary>
public enum SourceItemFilter { All, InFolder, Repeats, Gone, Excluded }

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
        foreach (var name in new[] { nameof(Loaded), nameof(IsEmpty), nameof(HasSources), nameof(HeaderTitle), nameof(HeaderMeta), nameof(Comparing), nameof(ToolsMissing),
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
                if (_project.Closed) return;
                var data = await _shell.Client.SourcesAsync(ProjectId);
                // A new folder opens unfolded the first time it shows, unless it has very many files (M2).
                if (_data is not null)
                {
                    var known = _data.Sources.Select(s => s.Id).ToHashSet();
                    foreach (var added in data.Sources.Where(s => s.Kind == SourceKind.Folder && !known.Contains(s.Id) && s.Items.Count <= SourceRow.FoldAbove))
                        _expanded.Add(added.Id);
                }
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
        // M7.4: every file's name, and the files that stay in place of one left over, for the rows' lines.
        _names = _data.Sources.SelectMany(s => s.Items).ToDictionary(i => i.Id, i => i.Name);
        _stays = [.. _data.Sources.SelectMany(s => s.Items).Where(i => i.LeftOverFor is not null && !i.Excluded).Select(i => i.LeftOverFor!.Value)];
        var same = Rows.Count == _data.Sources.Count && Rows.Zip(_data.Sources).All(p => p.First.SameShape(p.Second));
        if (same)
        {
            for (var i = 0; i < Rows.Count; i++) Rows[i].Update(_data.Sources[i], _data.ToolsReady);
        }
        else
        {
            Rows.Clear();
            _files.Clear();
            // A folder's file rows register themselves when they are built (M2: a folded big folder builds none).
            foreach (var source in _data.Sources)
                Rows.Add(new SourceRow(this, source, _expanded.Contains(source.Id), _data.ToolsReady, _filters.GetValueOrDefault(source.Id)));
        }
        if (Detail is { } detail)
        {
            var source = _data.Sources.FirstOrDefault(s => s.Id == detail.SourceId);
            if (source is null || source.Items.FirstOrDefault()?.AudioPath is null) Detail = null;
            else detail.Update(source);
        }
    }

    Dictionary<Guid, string> _names = [];
    HashSet<Guid> _stays = [];
    internal string NameOf(Guid id) => _names.GetValueOrDefault(id) ?? "";
    internal bool Stays(Guid id) => _stays.Contains(id);
    /// <summary>M7.4: the project's first comparison of what is said in its files is being worked out.</summary>
    public bool Comparing => _data?.Repeats is { Comparing: true, Compared: 0 };

    /// <summary>D271: «Excluir del proyecto…» of a file or a link added on its own asks first; «Incluir de nuevo» does not.</summary>
    public async Task ExcludeFileAsync(SourceRow row, bool exclude)
    {
        if (row.Single is not { } file) return;
        var ids = new List<Guid> { file.Id };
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
        var done = await _shell.Dialogs.ConfirmAsync(_shell, Loc.Text("Sources.Exclude.Caption"), Loc.Format("Sources.ExcludeFile.Question", ("name", file.Name)),
            Loc.Text("Sources.ExcludeFile.Text"), Loc.Text("Sources.Exclude.Action"), danger: false, async () =>
            {
                _data = await _shell.Client.SetItemsExcludedAsync(ProjectId, row.Id, new SourceItemsExcludeRequest(ids, true));
            });
        if (!done) return;
        Rebuild();
        RaisePage();
    }

    /// <summary>A source's file rows, once built, so progress events find them.</summary>
    internal void Register(IEnumerable<SourceFileRow> files)
    {
        foreach (var file in files) _files[file.Id] = file;
    }

    bool _workPaused;

    /// <summary>M2 (178 B): «Pausar» in the banner holds the project's work; a folder with files still to do says «En pausa».</summary>
    public bool WorkPaused => _workPaused;

    /// <summary>Called by the project when its extraction data arrives.</summary>
    public void OnWorkChanged(bool paused)
    {
        if (_workPaused == paused) return;
        _workPaused = paused;
        foreach (var row in Rows) row.RaiseWork();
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
            // M2 (176 D, 177 A): a folder dropped or chosen here is counted first; a refused one says why at once, before its tracks are read.
            if (request.Kind == SourceKind.Folder && request.Paths is [var folder])
            {
                SourceFolderCheckDto? check;
                try { check = await _shell.Client.CheckSourceFolderAsync(ProjectId, folder); }
                catch (HostApiException) { check = null; }
                if (check is { Problem: not null })
                {
                    Error = SourceText.FolderProblemTitle(check) + ". " + SourceText.FolderProblemText(check);
                    return;
                }
            }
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
        // A new source opens unfolded, unless it is a folder with very many files (M2).
        foreach (var id in added.Added)
            if (added.Sources.Sources.FirstOrDefault(s => s.Id == id) is not { Kind: SourceKind.Folder, Items.Count: > SourceRow.FoldAbove }) _expanded.Add(id);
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

    /// <summary>Asks first, with «Cancelar» as the default (41 sheet, case 8). D299: it says when it is a whole folder, and the phrases and clips that go with it.</summary>
    public async Task RemoveAsync(SourceRow row)
    {
        var lost = "";
        try
        {
            if (row.Dto.Items.Count > 0) lost = SourceText.Lost(row.Dto, await _shell.Client.ItemsImpactAsync(ProjectId, row.Id, new SourceItemsRequest([.. row.Dto.Items.Select(i => i.Id)])));
        }
        catch (HostApiException ex)
        {
            ShowError(ex);
            return;
        }
        var size = row.Dto.AudioBytes;
        var audio = size > 0 ? Loc.Format("Sources.Remove.Text", ("size", Display.Bytes(size))) : Loc.Text("Sources.Remove.TextNothing");
        var removed = await _shell.Dialogs.ConfirmAsync(_shell, Loc.Text("Sources.Remove.Caption"),
            Loc.Format(row.IsFolder ? "Sources.Remove.FolderQuestion" : "Sources.Remove.Question", ("name", row.Name)), lost.Length > 0 ? lost + "\n\n" + audio : audio,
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

    /// <summary>«Mantener y no avisar más».</summary>
    public Task KeepAsync(SourceRow row) => KeepAsync(row, row.SelectedFiles.Where(f => f.CanKeep).ToList());

    public async Task KeepAsync(SourceRow row, IReadOnlyList<SourceFileRow> chosen)
    {
        try
        {
            _data = await _shell.Client.KeepGoneItemsAsync(ProjectId, row.Id, new SourceItemsRequest(chosen.Select(f => f.Id).ToList()));
            Rebuild();
            RaisePage();
        }
        catch (HostApiException ex) { ShowError(ex); }
    }

    /// <summary>«Excluir del proyecto…» asks first; «Incluir de nuevo» does not.</summary>
    public Task ExcludeAsync(SourceRow row, bool exclude) => ExcludeAsync(row, exclude, row.SelectedFiles);

    public async Task ExcludeAsync(SourceRow row, bool exclude, IReadOnlyList<SourceFileRow> chosen)
    {
        var ids = chosen.Select(f => f.Id).ToList();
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
    public Task RemoveItemsAsync(SourceRow row) => RemoveItemsAsync(row, row.SelectedFiles);

    public async Task RemoveItemsAsync(SourceRow row, IReadOnlyList<SourceFileRow> chosen)
    {
        var files = chosen.Select(f => f.Dto).ToList();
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
