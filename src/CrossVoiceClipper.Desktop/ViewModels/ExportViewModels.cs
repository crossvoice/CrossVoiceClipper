using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>How a profile reads in a card or a table: «.cvo · un personaje · Opus como Overlay», «Carpeta de audio ·
/// MP3 192 kbps · 44,1 kHz».</summary>
public static class ExportDisplay
{
    public static string Format(ExportProfileDto p) => p.Format switch
    {
        ExportFormats.Wav => "WAV",
        ExportFormats.Flac => "FLAC",
        ExportFormats.Opus => "Opus",
        ExportFormats.Mp3 => "MP3",
        ExportFormats.Vorbis => "OGG Vorbis",
        ExportFormats.Aac => "AAC (.m4a)",
        // S9: a format this version does not know (a profile written by a newer one) is named as such.
        _ => Localization.Loc.Text("Export.Format.Unknown"),
    };

    public static string Rate(int sampleRate) => (sampleRate / 1000.0).ToString("0.#", Loc.Instance.Culture) + " kHz";

    /// <summary>The quality: lossless, Overlay's Opus, or a bitrate.</summary>
    public static string Quality(ExportProfileDto p) =>
        ExportFormats.IsLossless(p.Format) ? Loc.Text("Export.Quality.Lossless")
        : p.Format == ExportFormats.Opus && p.BitrateKbps == ExportFormats.OverlayOpusKbps ? Loc.Text("Export.Quality.Overlay")
        : Loc.Format("Export.Quality.Kbps", ("n", p.BitrateKbps ?? 0));

    public static string Target(ExportProfileDto p) => Loc.Text(p.Target == ExportTarget.Cvo ? "Export.Target.Cvo" : "Export.Target.Folder");

    public static string Summary(ExportProfileDto p) => p.Target == ExportTarget.Cvo
        ? Loc.Text("Export.Profile.CvoSummary")
        : Loc.Format("Export.Profile.FolderSummary", ("format", Format(p)), ("quality", Quality(p)), ("rate", Rate(p.SampleRate)));

    public static string Name(ExportProfileDto p) => p.Name;

    /// <summary>A date for the middle of a sentence: «Reemplaza el Mando.cvo de ayer, 18:20».</summary>
    public static string InSentence(DateTimeOffset when)
    {
        var text = Display.DateAndTime(when);
        return text.Length > 0 && char.IsLetter(text[0]) ? char.ToLower(text[0], Loc.Instance.Culture) + text[1..] : text;
    }
}

/// <summary>A profile as a card in the Exportación tab (81 B).</summary>
public sealed class ExportProfileCard(ExportViewModel owner, ExportProfileDto dto) : ObservableObject
{
    bool _selected;
    public ExportProfileDto Dto { get; } = dto;
    public string Name => Dto.Name;
    public string Summary => ExportDisplay.Summary(Dto) + (Dto.BuiltIn ? "" : " · " + Loc.Text("Export.Profile.Yours"));

    public bool IsSelected
    {
        get => _selected;
        set
        {
            if (!Set(ref _selected, value) || !value) return;
            owner.OnProfileChosen(this);
        }
    }

    public void Show(bool selected)
    {
        _selected = selected;
        Raise(nameof(IsSelected));
    }
}

/// <summary>A character to export, or every character for an audio folder (null id).</summary>
public sealed class ExportCharacterOption(Guid? id, string label)
{
    public Guid? Id { get; } = id;
    public string Label { get; } = label;
    public override string ToString() => Label;
}

/// <summary>A Voiceline of the Overlay page a .cvo creates (81 B's preview).</summary>
public sealed class ExportVoicelineItem(ExportVoicelineDto dto)
{
    public string Name { get; } = dto.Name;
    public string Count { get; } = dto.Variants == 0 ? "—" : dto.Variants.ToString("N0", Loc.Instance.Culture);
    public bool Empty { get; } = dto.Variants == 0;
}

/// <summary>A line of «Quedan fuera» or of the synchronization summary.</summary>
public sealed class ExportLine(string sign, string count, string text, string kind = "")
{
    public string Sign { get; } = sign;
    public string Count { get; } = count;
    public string Text { get; } = text;
    /// <summary>add, chg, del, same or none: the sign's color.</summary>
    public string Kind { get; } = kind;
}

public sealed class ExportHistoryItem(ExportHistoryDto dto)
{
    public string When { get; } = Display.DateAndTime(dto.Utc);
    public string What { get; } = dto.Target == ExportTarget.Cvo && dto.VoiceName is { } voice
        ? Loc.Format("Export.History.Cvo", ("profile", dto.ProfileName), ("name", voice))
        : Loc.Format("Export.History.Folder", ("profile", dto.ProfileName), ("who", dto.VoiceName ?? Loc.Text("Export.AllCharacters")));
    public string Result { get; } = dto.Target == ExportTarget.Cvo
        ? Loc.Format("Export.History.CvoResult", ("voicelines", dto.Voicelines), ("variants", dto.Files))
        : Loc.Plural("Export.Files", dto.Files);
    public string Path { get; } = dto.Path;
}

/// <summary>The project's «Exportación» tab (screen 81 B, D120): the profiles as cards, the character, the destination
/// in the export folder (D117), a preview of what an export writes, what stays out and what changes against the
/// previous export (D118), the export with its progress and result, and the previous exports.</summary>
public sealed class ExportViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    readonly ProjectViewModel _project;
    readonly DispatcherTimer _refresh;
    readonly DispatcherTimer _preview;
    ExportStateDto? _state;
    ExportPreviewDto? _data;
    ExportProfileCard? _profile;
    ExportCharacterOption? _character;
    /// <summary>S11.1: characters the Host refused as gone (removed in Voces while remembered as the last one), skipped as the
    /// browser does, so the preview is not asked again for them every 120 ms (review of L3.6).</summary>
    readonly HashSet<Guid> _refused = [];
    bool _loading;
    string? _error;
    int _previewVersion;

    public ExportViewModel(ShellViewModel shell, ProjectViewModel project) : base(followLanguage: true)
    {
        _shell = shell;
        _project = project;
        _refresh = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _refresh.Tick += async (_, _) => { _refresh.Stop(); if (!_project.Closed) await RefreshAsync(); };
        _preview = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        _preview.Tick += async (_, _) => { _preview.Stop(); if (!_project.Closed) await PreviewAsync(); };
        ExportCommand = new RelayCommand(async () => await ExportAsync(), () => CanExport);
        CancelCommand = new RelayCommand(async () => await CancelAsync(), () => IsRunning);
        OpenFolderCommand = new RelayCommand(() => _shell.Dialogs.OpenFolder(OpenablePath()), () => _data is not null);
        ChangeFolderCommand = new RelayCommand(async () => await ChangeFolderAsync());
        CopyPathCommand = new RelayCommand(() => { if (Run?.Path is { } path) Clipboard.SetText(path); }, () => Run is not null);
        DismissCommand = new RelayCommand(() => { _dismissed = Run?.StartedUtc; Raise(string.Empty); });
    }

    DateTimeOffset? _dismissed;

    public ObservableCollection<ExportProfileCard> Profiles { get; } = [];
    public ObservableCollection<ExportCharacterOption> Characters { get; } = [];
    public ObservableCollection<ExportVoicelineItem> Voicelines { get; } = [];
    public ObservableCollection<ExportLine> LeftOut { get; } = [];
    public ObservableCollection<ExportLine> Sync { get; } = [];
    public ObservableCollection<ExportHistoryItem> History { get; } = [];
    public ICommand ExportCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand OpenFolderCommand { get; }
    public ICommand ChangeFolderCommand { get; }
    public ICommand CopyPathCommand { get; }
    public ICommand DismissCommand { get; }

    public bool Loaded => _state is not null;
    public bool IsCvo => _profile?.Dto.Target == ExportTarget.Cvo;
    public bool IsFolder => _profile is not null && !IsCvo;

    public ExportCharacterOption? Character
    {
        get => _character;
        set
        {
            if (!Set(ref _character, value) || _loading) return;
            PreviewSoon();
        }
    }

    public string CharacterLabel => Loc.Text(IsCvo ? "Export.Character" : "Export.Characters");
    public string Destination => _data?.Destination ?? "";

    /// <summary>The destination from the export folder's name down («Exportaciones\Mandalorian\WAV 48 kHz»); the full path is
    /// the tooltip.</summary>
    public string DestinationShort
    {
        get
        {
            var root = _state?.Folder.Folder;
            if (string.IsNullOrEmpty(root) || !Destination.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return Destination;
            return System.IO.Path.Combine(System.IO.Path.GetFileName(root.TrimEnd('\\')), Destination[root.Length..].TrimStart('\\'));
        }
    }
    public string FolderNote => Loc.Text("Export.FolderNote");

    public string GeneratedTitle => _data is null ? "" : IsCvo
        ? Loc.Format("Export.Generated.Cvo", ("file", _data.FileName ?? ""), ("voicelines", _data.Voicelines.Count), ("variants", _data.Files))
        : Loc.Format("Export.Generated.Folder", ("files", Loc.Plural("Export.Files", _data.Files)), ("format", _profile is null ? "" : ExportDisplay.Format(_profile.Dto)));
    public string GeneratedText => _profile is null ? "" : IsCvo ? Loc.Text("Export.Generated.CvoText")
        : Loc.Format("Export.Generated.FolderText", ("quality", ExportDisplay.Quality(_profile.Dto)), ("rate", ExportDisplay.Rate(_profile.Dto.SampleRate)));
    public string PageName => _data?.FileName is { } file ? System.IO.Path.GetFileNameWithoutExtension(file) : "";
    // D254 (184 A): a .cvo takes the project's cover as the Profile's.
    public ProjectItem Project => _project.Item;
    public bool ShowsCover => IsCvo && _project.Item.Dto.Cover is not null;
    public string ProfileName => _data?.ProfileName ?? "";
    /// <summary>The project's cover changed, or its image arrived.</summary>
    public void OnProjectChanged()
    {
        Raise(nameof(Project));
        Raise(nameof(ShowsCover));
    }
    public bool HasLeftOut => LeftOut.Count > 0;
    public bool HasSync => Sync.Count > 0;
    public string SyncTitle => _data?.PreviousUtc is { } when ? Loc.Format("Export.Sync.Title", ("when", ExportDisplay.InSentence(when))) : "";
    public bool HasHistory => History.Count > 0;

    public string ExportText => _data is null ? Loc.Text("Export.Action") : IsCvo
        ? Loc.Format("Export.Action.Cvo", ("file", _data.FileName ?? ""))
        : Loc.Format("Export.Action.Folder", ("files", Loc.Plural("Export.Files", _data.Files)));
    public string ReplaceNote => _data?.PreviousUtc is { } when
        ? Loc.Format(IsCvo ? "Export.Replaces.Cvo" : "Export.Replaces.Folder", ("file", _data.FileName ?? ""), ("when", ExportDisplay.InSentence(when)))
        : "";

    /// <summary>Why «Exportar» cannot run, in the user's words (83 case 5).</summary>
    public string? BlockedText => _data?.Blocked switch
    {
        null => null,
        "noClips" => _character?.Id is { } id && _data.Characters.FirstOrDefault(c => c.Id == id) is { } c
            ? Loc.Format("Export.Blocked.NoClipsOf", ("name", c.Name), ("pending", c.Pending))
            : Loc.Text("Export.Blocked.NoClips"),
        "noCharacter" => Loc.Text("Export.Blocked.NoCharacter"),
        "names" => Loc.Text("Export.Blocked.Names"),
        "exporting" => IsRunning ? null : Loc.Text("Export.Blocked.Exporting"),
        _ => Loc.Text("Export.Blocked.Profile"),
    };
    public bool IsBlocked => BlockedText is not null;
    public bool CanExport => _data is { Blocked: null } && !IsRunning;

    public string? Error
    {
        get => _error;
        private set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => Error is not null;

    // ------------------------------------------------------------------ the export running or just ended (83)

    ExportRunDto? Run => _state?.Run;
    public bool IsRunning => Run?.Outcome == ExportOutcome.Running;
    public double ProgressPercent => Run is { Total: > 0 } r ? 100.0 * r.Done / r.Total : 0;
    public string ProgressTitle => Run is null ? "" : Loc.Format("Export.Running.Title", ("name", RunName(Run)));
    public string ProgressCount => Run is null ? "" : Loc.Format("Export.Running.Count", ("done", Run.Done), ("total", Run.Total));
    public string ProgressText => Run is null ? "" : Loc.Text(Run.Target == ExportTarget.Cvo || Run.ProfileId == "opus-ogg" ? "Export.Running.Opus" : "Export.Running.Files");
    bool Visible(ExportOutcome outcome) => Run?.Outcome == outcome && _dismissed != Run.StartedUtc;
    public bool IsDone => Visible(ExportOutcome.Done);
    public bool IsFailed => Visible(ExportOutcome.Failed);
    public bool IsCancelled => Visible(ExportOutcome.Cancelled);
    public string DoneTitle => Run is null ? "" : Loc.Format("Export.Done.Title", ("name", RunName(Run)));
    public string DoneText => Run is null ? "" : Run.Target == ExportTarget.Cvo
        ? Loc.Format("Export.Done.Cvo", ("voicelines", Run.Voicelines), ("variants", Run.Variants), ("size", Display.Bytes(Run.Bytes)))
        : Run.Sync is { } s ? Loc.Format("Export.Done.Sync", ("added", s.Added), ("changed", s.Changed), ("removed", s.Removed), ("same", s.Same))
        : Loc.Format("Export.Done.Folder", ("files", Loc.Plural("Export.Files", Run.Variants)), ("size", Display.Bytes(Run.Bytes)));
    public string DoneHint => Run?.Target == ExportTarget.Cvo ? Loc.Text("Export.Done.CvoHint") : "";
    public string FailedText => Run?.Error is { } code ? Display.ErrorTitle(code, Run.ErrorArgs) + ". " + Display.ErrorHelp(code, Run.ErrorArgs) : "";

    static string RunName(ExportRunDto run) => run.Target == ExportTarget.Cvo ? System.IO.Path.GetFileName(run.Path) : run.ProfileName;

    string? OpenablePath() => Run is { Outcome: ExportOutcome.Done } r && _dismissed != r.StartedUtc
        ? (r.Target == ExportTarget.Cvo ? System.IO.Path.GetDirectoryName(r.Path) : r.Path)
        : System.IO.Directory.Exists(Destination) ? Destination : null;

    // ------------------------------------------------------------------ loading

    public void RefreshSoon()
    {
        _refresh.Stop();
        _refresh.Start();
    }

    void PreviewSoon()
    {
        // One still on its way answers for what was chosen before: it must not put that back.
        _previewVersion++;
        _preview.Stop();
        _preview.Start();
    }

    protected override void OnLanguageChanged()
    {
        if (_state is not null) Show(_state);
        if (_data is not null) ShowPreview(_data);
        Raise(string.Empty);
    }

    public async Task RefreshAsync()
    {
        try
        {
            Show(await _shell.Client.ExportStateAsync(_project.Item.Id));
            await PreviewAsync();
        }
        catch (HostApiException ex) when (ex.Code is ErrorCodes.ProjectNotFound or ErrorCodes.LibraryRootUnavailable) { }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }

    void Show(ExportStateDto state)
    {
        _loading = true;
        var keep = _profile?.Dto.Id ?? state.LastProfileId;
        _state = state;
        Profiles.Clear();
        foreach (var profile in state.Profiles) Profiles.Add(new ExportProfileCard(this, profile));
        _profile = Profiles.FirstOrDefault(p => p.Dto.Id == keep) ?? Profiles.FirstOrDefault();
        foreach (var card in Profiles) card.Show(card == _profile);
        History.Clear();
        foreach (var item in state.History) History.Add(new ExportHistoryItem(item));
        _loading = false;
        Raise(string.Empty);
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Shows a state and a preview without calling the Host (tools/ui-render's off-screen shots).</summary>
    public void Apply(ExportStateDto state, ExportPreviewDto preview)
    {
        _profile = null;
        Show(state);
        ShowPreview(preview);
    }

    public void OnProfileChosen(ExportProfileCard card)
    {
        if (_loading || card == _profile) return;
        _profile = card;
        foreach (var other in Profiles.Where(p => p != card)) other.Show(false);
        Raise(nameof(IsCvo));
        Raise(nameof(IsFolder));
        Raise(nameof(ShowsCover));
        Raise(nameof(CharacterLabel));
        PreviewSoon();
    }

    async Task PreviewAsync()
    {
        if (_profile is null || _state is null) return;
        var version = ++_previewVersion;
        Guid? Known(Guid? id) => id is { } known && !_refused.Contains(known) ? known : null;
        Guid? MostPublished(ExportPreviewDto? data) =>
            data?.Characters.Where(c => !_refused.Contains(c.Id)).OrderByDescending(c => c.Published).Select(c => (Guid?)c.Id).FirstOrDefault();
        var voice = Known(_character?.Id);
        Guid? asked = null;
        // A .cvo needs a character: the one chosen, the last one, or the one with the most published clips.
        if (IsCvo && voice is null) voice = Known(_state.LastVoiceId) ?? MostPublished(_data);
        if (!IsCvo && _character is null && !_state.LastAllCharacters) voice = Known(_state.LastVoiceId);
        try
        {
            asked = voice;
            var data = await _shell.Client.PreviewExportAsync(_project.Item.Id, new ExportRequest(_profile.Dto.Id, voice));
            if (IsCvo && voice is null && MostPublished(data) is { } most)
            {
                asked = most;
                data = await _shell.Client.PreviewExportAsync(_project.Item.Id, new ExportRequest(_profile.Dto.Id, most));
            }
            if (version == _previewVersion) ShowPreview(data);
        }
        catch (HostApiException ex) when (ex.Code == ErrorCodes.VoiceNotFound)
        {
            _character = null;
            // Asked again without it; a refusal with no character asked for is not retried, so nothing can loop.
            if (asked is { } refused && _refused.Add(refused) && version == _previewVersion) PreviewSoon();
        }
        catch (HostApiException ex) when (ex.Code is ErrorCodes.ProjectNotFound or ErrorCodes.LibraryRootUnavailable) { }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }

    void ShowPreview(ExportPreviewDto data)
    {
        _loading = true;
        _data = data;
        Characters.Clear();
        if (data.Target == ExportTarget.AudioFolder)
            Characters.Add(new ExportCharacterOption(null, Loc.Format("Export.AllCharacters.Count", ("n", data.Characters.Sum(c => c.Published)))));
        foreach (var c in data.Characters) Characters.Add(new ExportCharacterOption(c.Id, Loc.Format("Export.CharacterOption", ("name", c.Name), ("n", c.Published))));
        _character = Characters.FirstOrDefault(c => c.Id == data.VoiceId) ?? Characters.FirstOrDefault();
        Voicelines.Clear();
        foreach (var line in data.Voicelines) Voicelines.Add(new ExportVoicelineItem(line));
        LeftOut.Clear();
        var empty = data.Voicelines.Count(v => v.Variants == 0);
        if (empty > 0) LeftOut.Add(new ExportLine("", "", Loc.Format("Export.Out.Empty", ("n", empty), ("names", string.Join(", ", data.Voicelines.Where(v => v.Variants == 0).Select(v => v.Name).Take(6))))));
        if (data.LongClips > 0) LeftOut.Add(new ExportLine("", "", Loc.Format("Export.Out.Long", ("n", data.LongClips))));
        if (data.Pending > 0) LeftOut.Add(new ExportLine("", "", Loc.Format("Export.Out.Pending", ("n", data.Pending))));
        if (data.OtherCategories > 0) LeftOut.Add(new ExportLine("", "", Loc.Format("Export.Out.Categories", ("n", data.OtherCategories))));
        Sync.Clear();
        if (data.Sync is { } s)
        {
            Sync.Add(new ExportLine("+", N(s.Added), Loc.Text("Export.Sync.Added"), "add"));
            Sync.Add(new ExportLine("↻", N(s.Changed), Loc.Text("Export.Sync.Changed"), "chg"));
            Sync.Add(new ExportLine("−", N(s.Removed), Loc.Text("Export.Sync.Removed"), "del"));
            Sync.Add(new ExportLine("=", N(s.Same), Loc.Text("Export.Sync.Same"), "same"));
            if (s.Untouched > 0) Sync.Add(new ExportLine("!", N(s.Untouched), Loc.Text("Export.Sync.Untouched"), "del"));
        }
        _loading = false;
        Raise(string.Empty);
        CommandManager.InvalidateRequerySuggested();
    }

    static string N(int n) => n.ToString("N0", Loc.Instance.Culture);

    // ------------------------------------------------------------------ actions

    async Task ExportAsync()
    {
        if (_profile is null || _data is null) return;
        Error = null;
        _dismissed = null;
        try
        {
            await _shell.Client.StartExportAsync(_project.Item.Id, new ExportRequest(_profile.Dto.Id, _data.VoiceId));
            await RefreshAsync();
        }
        catch (HostApiException ex) when (ex.Code is ErrorCodes.ExportBlocked or ErrorCodes.ExportFolderUnavailable or ErrorCodes.ExportFolderInLibrary)
        {
            Error = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
            await RefreshAsync();
        }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }

    async Task CancelAsync()
    {
        try { await _shell.Client.CancelExportAsync(_project.Item.Id); }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }

    /// <summary>«Cambiar»: the export folder is global (D117), so this changes the same setting as Ajustes.</summary>
    async Task ChangeFolderAsync()
    {
        var current = _state?.Folder.Folder;
        var chosen = _shell.Dialogs.PickFolder(Loc.Text("Export.Folder.Pick"), current is not null && System.IO.Directory.Exists(current) ? current : null);
        if (chosen is null) return;
        try
        {
            await _shell.Client.SetExportFolderAsync(chosen);
            await RefreshAsync();
        }
        catch (HostApiException ex)
        {
            Error = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        }
    }

    /// <summary>A running export's progress, without a refresh of the whole tab.</summary>
    public void OnProgress(int done, int total)
    {
        if (_state?.Run is not { Outcome: ExportOutcome.Running } run) { RefreshSoon(); return; }
        _state = _state with { Run = run with { Done = done, Total = total } };
        Raise(nameof(ProgressPercent));
        Raise(nameof(ProgressCount));
    }
}

/// <summary>A row of the export profiles table (82 B).</summary>
public sealed class ExportProfileRow(ExportProfileDto dto)
{
    public ExportProfileDto Dto { get; } = dto;
    public string Name => Dto.Name;
    public bool BuiltIn => Dto.BuiltIn;
    public string Kind => Loc.Text(Dto.BuiltIn ? "Export.Profile.BuiltIn" : "Export.Profile.Yours");
    public string Target => ExportDisplay.Target(Dto);
    public string FormatText => Dto.Target == ExportTarget.Cvo
        ? Loc.Text("Export.Profile.CvoFormat")
        : $"{ExportDisplay.Format(Dto)} · {ExportDisplay.Quality(Dto)} · {ExportDisplay.Rate(Dto.SampleRate)} " + Loc.Text("Export.Mono");
    public string LastUse => Dto.LastUsedUtc is { } used ? Display.DateAndTime(used) : "—";
}

/// <summary>The global «Exportación» page (screen 82 B, D120): every export profile in a table, with «Nuevo perfil»,
/// «Editar» for the user's own (a dialog with «Guardar») and «Duplicar» for any.</summary>
public sealed class ExportProfilesPageViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    ExportFolderDto? _folder;

    public ExportProfilesPageViewModel(ShellViewModel shell) : base(followLanguage: true)
    {
        _shell = shell;
        NewCommand = new RelayCommand(async () => await EditAsync(null, null));
        EditCommand = new RelayCommand(async row => { if (row is ExportProfileRow r) await EditAsync(r.Dto, null); });
        DuplicateCommand = new RelayCommand(async row => { if (row is ExportProfileRow r) await EditAsync(null, r.Dto); });
        ChangeFolderCommand = shell.ShowSettingsCommand;
    }

    public ObservableCollection<ExportProfileRow> Rows { get; } = [];
    public ICommand NewCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand DuplicateCommand { get; }
    public ICommand ChangeFolderCommand { get; }
    public string Subtitle => Loc.Format("Export.Profiles.Subtitle", ("folder", _folder?.Folder ?? ""));

    protected override void OnLanguageChanged() => _ = RefreshAsync();

    public async Task RefreshAsync()
    {
        try
        {
            var profiles = await _shell.Client.ExportProfilesAsync();
            _folder = await _shell.Client.ExportFolderAsync();
            Rows.Clear();
            foreach (var p in profiles) Rows.Add(new ExportProfileRow(p));
            Raise(string.Empty);
        }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }

    async Task EditAsync(ExportProfileDto? edit, ExportProfileDto? copyFrom)
    {
        if (await _shell.Dialogs.EditExportProfileAsync(_shell, edit, copyFrom, Rows.Select(r => r.Dto).ToList())) await RefreshAsync();
    }
}
