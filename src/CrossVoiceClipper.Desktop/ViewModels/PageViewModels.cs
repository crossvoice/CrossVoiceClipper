using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>A language choice as Overlay's selector shows it (229 A, D290): its flag, its own name and, in grey, its name in the
/// interface's language; the search finds it by any of those, by its English name or by its code, without case or accents.</summary>
public sealed class LanguageOption : System.ComponentModel.INotifyPropertyChanged
{
    /// <summary>The languages Clipper ships, in Overlay's order.</summary>
    public static readonly IReadOnlyList<LanguageOption> All =
        [.. Languages.Roster.Where(l => Languages.IsSupported(l.Code)).Select(l => new LanguageOption(l))];

    readonly Languages.Definition _definition;

    LanguageOption(Languages.Definition definition)
    {
        _definition = definition;
        // The grey name and the tick follow the interface's language.
        Loc.Instance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(Loc.Language)) return;
            PropertyChanged?.Invoke(this, new(nameof(Here)));
            PropertyChanged?.Invoke(this, new(nameof(IsCurrent)));
        };
    }

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public string Code => _definition.Code;
    public string Name => _definition.NativeName;
    public string Flag => _definition.Flag;
    /// <summary>A language a model translated says so under the selector (D287).</summary>
    public bool Translated => _definition.Translated;

    /// <summary>Its name in the interface's language, empty when it reads as its own name («Español» in Spanish).</summary>
    public string Here => Loc.Text("Settings.Language.Name." + Code) is var here && Fold(here) != Fold(Name) ? here : "";

    public bool IsCurrent => Code == Loc.Instance.Language;

    public ImageSource FlagImage => _image ??= LoadFlag(Flag);
    ImageSource? _image;

    public bool Matches(string query)
    {
        var wanted = Fold(query);
        return wanted.Length == 0 || new[] { Name, Loc.Text("Settings.Language.Name." + Code), Loc.TextIn("Settings.Language.Name." + Code, Languages.English), Code }
            .Any(n => Fold(n).Contains(wanted, StringComparison.Ordinal));
    }

    /// <summary>Lower case without accents: «Português» and «portugues» are the same search.</summary>
    static string Fold(string text)
    {
        var s = new System.Text.StringBuilder(text.Length);
        foreach (var c in text.Normalize(System.Text.NormalizationForm.FormD))
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) s.Append(char.ToLowerInvariant(c));
        return s.ToString().Normalize(System.Text.NormalizationForm.FormC).Trim();
    }

    static ImageSource LoadFlag(string flag)
    {
        var image = new BitmapImage(new Uri($"pack://application:,,,/CrossVoiceClipper.Desktop;component/Flags/{flag}.png"));
        image.Freeze();
        return image;
    }

    public override string ToString() => Name;
}

/// <summary>The application version shown in the window caption, as in Overlay.</summary>
public static class AppVersion
{
    public static string Current { get; } =
        typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";
}

public enum ProjectTab { Summary, Sources, Voices, Extraction, Library, Composer, Export, Settings }

/// <summary>An open project (screen 17 B): banner, tabs in work order and a summary, the
/// «Fuentes» tab of S3 (screen 41 B), the «Voces» tab of S4 (screen 51 A), the «Extracción» and
/// «Biblioteca» tabs of S5 (screens 61 A and 62 A; no separate «Revisión» tab, D106) and the «Ajustes
/// del proyecto» tab of S2 (screen 33 B).</summary>
public sealed class ProjectViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    ProjectItem _item;
    ProjectTab _tab;

    public ProjectViewModel(ShellViewModel shell, ProjectDto project) : base(followLanguage: true)
    {
        _shell = shell;
        _item = new ProjectItem(project, shell.Covers);
        Sources = new SourcesViewModel(shell, this);
        Voices = new VoicesViewModel(shell, this);
        Extraction = new ExtractionViewModel(shell, this);
        Library = new LibraryViewModel(shell, this);
        Composer = new ComposerViewModel(shell, this);
        Export = new ExportViewModel(shell, this);
        BackCommand = shell.ShowProjectsCommand;
        // The preview holds an audio copy open: it closes before the project folder is renamed or
        // deleted, or Windows would block them (review M4).
        RenameCommand = new RelayCommand(async () =>
        {
            Leave();
            var renamed = await shell.Dialogs.RenameProjectAsync(shell, Item.Dto);
            if (renamed is not null) Item = new ProjectItem(renamed, shell.Covers);
            Return();
        });
        // D254 (183 A): the pencil on the banner's cover, and «Editar portada…» in «⋯».
        EditCoverCommand = new RelayCommand(async () =>
        {
            var changed = await shell.Dialogs.EditCoverAsync(shell, Item.Dto);
            if (changed is not null) Item = new ProjectItem(changed, shell.Covers);
        });
        // M5 (185 A, D253): the project goes on as it is, open and working, unless its copy is opened.
        DuplicateCommand = new RelayCommand(async () =>
        {
            var (copy, open) = await shell.Dialogs.DuplicateProjectAsync(shell, Item.Dto, open: true);
            if (copy is not null && open) await shell.OpenCopyAsync(copy);
        });
        // M2 (D248): while the delete is asked and done, the tabs read nothing more of the project; once it is gone they stop for good
        // and Proyectos shows, without an error for the project that is no longer there.
        DeleteCommand = new RelayCommand(async () =>
        {
            Leave();
            Closed = true;
            var deleted = false;
            try { deleted = await shell.Dialogs.DeleteProjectAsync(shell, Item.Dto); }
            finally
            {
                if (!deleted) Closed = false;
            }
            if (!deleted)
            {
                // What happened while the dialog was open is read now.
                Return();
                _ = RefreshAsync();
                return;
            }
            Close();
            shell.ShowProjects();
        });
        OpenFolderCommand = new RelayCommand(() => shell.Dialogs.OpenFolder(Item.Dto.FolderPath));
        Settings = new ProjectSettingsViewModel(shell, this);
        ShowSourcesCommand = new RelayCommand(() => IsSourcesTab = true);
        ShowVoicesCommand = new RelayCommand(() => IsVoicesTab = true);
        // A project without a template, or whose template was deleted, opens on its settings, where
        // it chooses one (33, case 1; D83);
        // the others on their sources, the first step of the work (S3).
        _tab = project.Template is not { TemplateDeleted: false } ? ProjectTab.Settings : ProjectTab.Sources;
        _ = Settings.RefreshAsync();
        _ = Sources.RefreshAsync();
        // The voices give the tab its badge and the banner its pill, whatever tab shows (S4); the
        // extraction gives the banner its pill and buttons, and the clips the Library's badge (S5).
        _ = Voices.RefreshAsync();
        _ = Extraction.RefreshAsync();
        _ = Library.RefreshAsync();
        _ = Composer.RefreshAsync();
    }

    /// <summary>The page or the project's folder goes away: previews and playback stop, so nothing of the
    /// project is held open.</summary>
    public void Leave()
    {
        Sources.Leave();
        Voices.Leave();
        Library.Leave();
        Composer.Leave();
    }

    /// <summary>After <see cref="Leave"/> the page stays, with the same tab: the video of Voces is opened again (D306).</summary>
    public void Return()
    {
        if (IsVoicesTab) Voices.Enter();
    }

    /// <summary>M2: the project is being deleted, or was: its tabs' timers and refreshes do nothing, and the Host's events for it
    /// are not followed.</summary>
    public bool Closed { get; private set; }

    /// <summary>The project was deleted from its own page: nothing of it is read, played or refreshed again.</summary>
    void Close()
    {
        Closed = true;
        Leave();
        Library.Close();
        _itemRefresh?.Stop();
    }

    protected override void OnLanguageChanged() => Item = new ProjectItem(Item.Dto, _shell.Covers);

    public ProjectSettingsViewModel Settings { get; }
    public SourcesViewModel Sources { get; }
    public VoicesViewModel Voices { get; }
    public ExtractionViewModel Extraction { get; }
    public LibraryViewModel Library { get; }
    /// <summary>N2: the «Compositor» tab (157 C, 158 A).</summary>
    public ComposerViewModel Composer { get; }
    /// <summary>S8: the «Exportación» tab (81 B).</summary>
    public ExportViewModel Export { get; }
    public ICommand ShowSourcesCommand { get; }
    public ICommand ShowVoicesCommand { get; }

    public bool IsSummaryTab
    {
        get => _tab == ProjectTab.Summary;
        set { if (value) SetTab(ProjectTab.Summary); }
    }

    public bool IsSourcesTab
    {
        get => _tab == ProjectTab.Sources;
        set { if (value) SetTab(ProjectTab.Sources); }
    }

    public bool IsVoicesTab
    {
        get => _tab == ProjectTab.Voices;
        set { if (value) SetTab(ProjectTab.Voices); }
    }

    public bool IsExtractionTab
    {
        get => _tab == ProjectTab.Extraction;
        set { if (value) SetTab(ProjectTab.Extraction); }
    }

    public bool IsLibraryTab
    {
        get => _tab == ProjectTab.Library;
        set { if (value) SetTab(ProjectTab.Library); }
    }

    public bool IsComposerTab
    {
        get => _tab == ProjectTab.Composer;
        set { if (value) SetTab(ProjectTab.Composer); }
    }

    public bool IsExportTab
    {
        get => _tab == ProjectTab.Export;
        set { if (value) SetTab(ProjectTab.Export); }
    }

    public bool IsSettingsTab
    {
        get => _tab == ProjectTab.Settings;
        set { if (value) SetTab(ProjectTab.Settings); }
    }

    void SetTab(ProjectTab tab)
    {
        if (_tab == tab) return;
        _tab = tab;
        Raise(nameof(IsSummaryTab));
        Raise(nameof(IsSourcesTab));
        Raise(nameof(IsVoicesTab));
        Raise(nameof(IsExtractionTab));
        Raise(nameof(IsLibraryTab));
        Raise(nameof(IsComposerTab));
        Raise(nameof(IsExportTab));
        Raise(nameof(IsSettingsTab));
        if (tab == ProjectTab.Settings) _ = Settings.RefreshAsync();
        if (tab == ProjectTab.Export) _ = Export.RefreshAsync();
        if (tab == ProjectTab.Sources) _ = Sources.RefreshAsync();
        else Sources.Leave();
        // Leaving the voices stops a sample that plays.
        if (tab == ProjectTab.Voices) Voices.Enter();
        else Voices.Leave();
        if (tab == ProjectTab.Extraction) _ = Extraction.RefreshAsync();
        // Leaving the Library stops a clip that plays.
        if (tab == ProjectTab.Library) _ = Library.RefreshAsync();
        else Library.Leave();
        if (tab == ProjectTab.Composer) _ = Composer.RefreshAsync();
        else Composer.Leave();
        _shell.RefreshTip();
        _shell.RefreshPageMinimum();
    }

    /// <summary>M8: the tab the assistant was asked for, with the Library's filters or «Añadir fuente».</summary>
    public async Task ShowAsync(AssistantPlaceDto place)
    {
        SetTab(place.Page switch
        {
            AssistantPages.Summary => ProjectTab.Summary,
            AssistantPages.Voices => ProjectTab.Voices,
            AssistantPages.Extraction => ProjectTab.Extraction,
            AssistantPages.Library => ProjectTab.Library,
            AssistantPages.Composer => ProjectTab.Composer,
            AssistantPages.Export => ProjectTab.Export,
            AssistantPages.ProjectSettings => ProjectTab.Settings,
            _ => ProjectTab.Sources,
        });
        if (place.Page == AssistantPages.Library) await Library.ShowAsync(place);
        if (place is { Page: AssistantPages.Sources, AddSource: true }) await Sources.AddAsync(null);
    }

    /// <summary>The tabs' counts (51 A): the sources, and the characters in the warning color when the
    /// voices need the user, who also sees «Voces por confirmar» in the banner.</summary>
    public string SourcesBadge => Item.Dto.SourceCount > 0 ? Item.Dto.SourceCount.ToString("N0", Loc.Instance.Culture) : "";
    public string VoicesBadge => Voices.CharacterCount > 0 ? Voices.CharacterCount.ToString("N0", Loc.Instance.Culture) : "";
    public bool VoicesAttention => Voices.NeedsAttention;
    /// <summary>The Library's count: every clip, published or pending (62 A).</summary>
    public string LibraryBadge => Library.Total > 0 ? Library.Total.ToString("N0", Loc.Instance.Culture) : "";
    /// <summary>N2: the characters with words to compose from.</summary>
    public string ComposerBadge => Composer.CharacterCount > 0 ? Composer.CharacterCount.ToString("N0", Loc.Instance.Culture) : "";

    /// <summary>Called by <see cref="ComposerViewModel"/> after each refresh.</summary>
    public void OnComposerChanged() => Raise(nameof(ComposerBadge));

    /// <summary>The project's open tab, for the footer's tips.</summary>
    public ProjectTab Tab => _tab;

    /// <summary>Called by <see cref="VoicesViewModel"/> after each refresh.</summary>
    public void OnVoicesChanged()
    {
        Raise(nameof(VoicesBadge));
        Raise(nameof(VoicesAttention));
    }

    /// <summary>Called by <see cref="ExtractionViewModel"/> after each refresh: the footer says «Extrayendo», and the folders of
    /// Fuentes say whether the work is paused (M2, 178 B).</summary>
    public void OnExtractionChanged()
    {
        _shell.RefreshStatus();
        Sources.OnWorkChanged(Extraction.WorkPaused);
    }

    /// <summary>Called by <see cref="LibraryViewModel"/> after each refresh.</summary>
    public void OnLibraryChanged() => Raise(nameof(LibraryBadge));

    /// <summary>Running and not finished: the footer status says the project is being extracted.</summary>
    public bool IsExtracting => Extraction.ShowPause;

    /// <summary>After the Host restarted, the project is opened again so its sources go on.</summary>
    public async Task ReopenAsync()
    {
        try { await _shell.Client.OpenProjectAsync(Item.Id); }
        catch (HostApiException) { }
        await RefreshAsync();
    }

    System.Windows.Threading.DispatcherTimer? _itemRefresh;

    /// <summary>The sources changed: the banner's count and size follow, at most once a second,
    /// since every file changes state several times while it is acquired.</summary>
    public void OnSourcesChanged()
    {
        if (_itemRefresh is null)
        {
            _itemRefresh = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _itemRefresh.Tick += (_, _) => { _itemRefresh.Stop(); _ = RefreshItemAsync(); };
        }
        if (!_itemRefresh.IsEnabled && !Closed) _itemRefresh.Start();
    }

    async Task RefreshItemAsync()
    {
        if (Closed) return;
        try { Item = new ProjectItem(await _shell.Client.ProjectAsync(Item.Id), _shell.Covers); }
        catch (HostApiException) { }
    }

    public bool HasSources => Item.Dto.SourceCount > 0;
    public string SourceCountText => Loc.Plural("Project.Sources.Count", Item.Dto.SourceCount);

    public ProjectItem Item
    {
        get => _item;
        private set
        {
            Set(ref _item, value);
            _shell.Assistant.OnPlaceChanged();
            Raise(nameof(Meta));
            Raise(nameof(HasSources));
            Raise(nameof(SourceCountText));
            Raise(nameof(SourcesBadge));
            Extraction.OnProjectChanged();
            Export.OnProjectChanged();
            _shell.RefreshStatus();
        }
    }

    public string Meta => Item.Dto.Template is { TemplateDeleted: false } template
        ? Loc.Format("Project.MetaTemplate", ("date", Display.Day(Item.Dto.CreatedUtc)), ("folder", Item.Folder), ("size", Item.Size),
            ("template", template.Name))
        : Loc.Format("Project.Meta", ("date", Display.Day(Item.Dto.CreatedUtc)), ("folder", Item.Folder), ("size", Item.Size));

    public ICommand BackCommand { get; }
    public ICommand RenameCommand { get; }
    public ICommand EditCoverCommand { get; }
    public ICommand DuplicateCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand OpenFolderCommand { get; }

    public async Task RefreshAsync()
    {
        if (Closed) return;
        try
        {
            Item = new ProjectItem(await _shell.Client.ProjectAsync(Item.Id), _shell.Covers);
            await Settings.RefreshAsync();
            if (IsSourcesTab) await Sources.RefreshAsync();
            await Voices.RefreshAsync();
            await Extraction.RefreshAsync();
            if (IsLibraryTab) await Library.RefreshAsync();
            await Composer.RefreshAsync();
            if (IsExportTab) await Export.RefreshAsync();
        }
        catch (HostApiException ex) when (ex.Code is ErrorCodes.ProjectNotFound or ErrorCodes.LibraryRootUnavailable)
        {
            _shell.ShowProjects();
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
        }
    }
}

/// <summary>One step of the voice strictness scale (35 B).</summary>
public sealed class StrictnessStep(SettingsViewModel owner, VoiceStrictness.Step step) : ObservableObject
{
    public VoiceStrictness.Step Step { get; } = step;
    public string Label => Loc.Text(Step.Key switch
    {
        "veryLenient" => "Settings.Voices.VeryLenient",
        "lenient" => "Settings.Voices.Lenient",
        "strict" => "Settings.Voices.Strict",
        "veryStrict" => "Settings.Voices.VeryStrict",
        _ => "Settings.Voices.Normal",
    });

    public bool IsChecked
    {
        get => owner.IsStep(Step);
        set { if (value) owner.ApplyStep(Step); }
    }

    public void Refresh() => Raise(nameof(IsChecked));
}

/// <summary>Global settings (screen 15 B with S2's «Procesado» group, screen 35 B): language,
/// processing defaults, library and help.</summary>
public sealed class SettingsViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    readonly DispatcherTimer _saveProcessing;
    LibraryDto? _library;
    LanguageOption? _language;
    ProcessingSettingsDto _processing = ProcessingLimits.Defaults;
    int _processingChanges;
    bool _customize;
    int _errorsToday;
    bool _applying;

    public SettingsViewModel(ShellViewModel shell) : base(followLanguage: true)
    {
        _shell = shell;
        ChangeLibraryCommand = new RelayCommand(async () => { await shell.Dialogs.ChangeLibraryAsync(shell); await RefreshAsync(); });
        OpenLibraryCommand = new RelayCommand(() => shell.Dialogs.OpenFolder(Library?.Root));
        ChangeExportFolderCommand = new RelayCommand(async () => await ChangeExportFolderAsync());
        OpenExportFolderCommand = new RelayCommand(() => shell.Dialogs.OpenFolder(ExportFolder?.Folder), () => ExportFolder is { } f && System.IO.Directory.Exists(f.Folder));
        OpenDiagnosticsCommand = shell.ShowDiagnosticsCommand;
        // S11.1 (112 A, D176): the licenses' window, from the Host's list (the same data as THIRD-PARTY-NOTICES.txt).
        OpenLicensesCommand = new RelayCommand(async () =>
        {
            try { shell.Dialogs.ShowLicenses(shell, await shell.Client.LicensesAsync()); }
            catch (HostApiException ex) { shell.ShowError(ex); }
        });
        CustomizeCommand = new RelayCommand(() => Customize = !Customize);
        foreach (var step in VoiceStrictness.Steps) Steps.Add(new StrictnessStep(this, step));
        _saveProcessing = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _saveProcessing.Tick += async (_, _) => { _saveProcessing.Stop(); await SaveProcessingAsync(); };
    }

    // ------------------------------------------------------------------ processing (S2)

    public System.Collections.ObjectModel.ObservableCollection<StrictnessStep> Steps { get; } = [];
    public ICommand CustomizeCommand { get; }

    public bool NoiseReduction
    {
        get => _processing.NoiseReduction;
        set => ChangeProcessing(_processing with { NoiseReduction = value });
    }

    public string NoiseReductionState => Loc.Text(NoiseReduction ? "Settings.Noise.On" : "Settings.Noise.Off");

    /// <summary>D251 (180 A1): one loudness for the clips when they are played and exported, on by default.</summary>
    public bool LevelVolume
    {
        get => _processing.LevelVolume;
        set => ChangeProcessing(_processing with { LevelVolume = value });
    }

    public string LevelVolumeState => Loc.Text(LevelVolume ? "Settings.Level.On" : "Settings.Level.Off");

    /// <summary>D316: one tone for a character's clips when they are played and exported, off by default.</summary>
    public bool EvenTone
    {
        get => _processing.EvenTone;
        set => ChangeProcessing(_processing with { EvenTone = value });
    }

    public string EvenToneState => Loc.Text(EvenTone ? "Settings.Level.On" : "Settings.Level.Off");

    /// <summary>D318: the room's echo taken out of the clips as they are cut, off by default.</summary>
    public bool RemoveEcho
    {
        get => _processing.RemoveEcho;
        set => ChangeProcessing(_processing with { RemoveEcho = value });
    }

    public string RemoveEchoState => Loc.Text(RemoveEcho ? "Settings.Level.On" : "Settings.Level.Off");

    /// <summary>The models, for the note that the echo's is not on the PC yet.</summary>
    public ModelsState Models => _shell.Models;

    /// <summary>N2 (161 A, D212): automatic composition after extraction, off by default. Turning it on the first time shows
    /// «Antes de componer frases» (160, D213); it stays on however the notice is closed.</summary>
    public bool Composition
    {
        get => _processing.Composition;
        set
        {
            var first = value && !_processing.Composition && !_processing.ComposerNoticeSeen && !_applying;
            ChangeProcessing(_processing with { Composition = value });
            if (first) System.Windows.Application.Current?.Dispatcher.BeginInvoke(() => _ = ShowComposerNoticeAsync());
        }
    }

    public string CompositionState => Loc.Text(Composition ? "Settings.Composition.On" : "Settings.Composition.Off");

    string? _perCategoryText;
    string? _perCategoryError;

    /// <summary>D219: how many composed lines at most per character and category; a whole number, at least 3, no maximum. A value
    /// out of range stays in the box with «settings.out_of_range» and is not saved.</summary>
    public string PerCategoryText
    {
        get => _perCategoryText ?? _processing.CompositionPerCategory.ToString(Loc.Instance.Culture);
        set
        {
            _perCategoryText = value ?? "";
            Raise();
            if (int.TryParse(_perCategoryText.Trim(), System.Globalization.NumberStyles.Integer, Loc.Instance.Culture, out var n) && n >= ProcessingLimits.CompositionPerCategoryLow)
            {
                PerCategoryError = null;
                ChangeProcessing(_processing with { CompositionPerCategory = n });
            }
            else PerCategoryError = Display.ErrorTitle(ErrorCodes.SettingsOutOfRange) + ". " + Display.ErrorHelp(ErrorCodes.SettingsOutOfRange, null);
        }
    }

    public string? PerCategoryError
    {
        get => _perCategoryError;
        private set { Set(ref _perCategoryError, value); Raise(nameof(HasPerCategoryError)); }
    }

    public bool HasPerCategoryError => _perCategoryError is not null;

    async Task ShowComposerNoticeAsync()
    {
        if (_processing.ComposerNoticeSeen) return;
        _processing = _processing with { ComposerNoticeSeen = true };
        _shell.Dialogs.ShowComposerNotice(_shell);
        try
        {
            var dismissed = await _shell.Client.DismissComposerNoticeAsync();
            // The Host's answer, unless a change is still on its way (its own save follows); the notice stays seen either way.
            if (!_saveProcessing.IsEnabled)
            {
                _processing = dismissed with { ComposerNoticeSeen = true };
                RaiseProcessing();
            }
        }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }

    /// <summary>Minimum similarity as a whole percentage, within D88's range (10–70).</summary>
    public double SimilarityPercent
    {
        get => Math.Round(_processing.VoiceMinSimilarity * 100);
        set => ChangeProcessing(_processing with { VoiceMinSimilarity = Math.Round(value) / 100 });
    }

    /// <summary>Margin over the other voices as a whole percentage (0–40).</summary>
    public double MarginPercent
    {
        get => Math.Round(_processing.VoiceMargin * 100);
        set => ChangeProcessing(_processing with { VoiceMargin = Math.Round(value) / 100 });
    }

    public double ClipSeconds
    {
        get => _processing.ClipMaxSeconds;
        set => ChangeProcessing(_processing with { ClipMaxSeconds = (int)Math.Round(value) });
    }

    public string ClipSecondsText => Loc.Format("Settings.Clips.Seconds", ("n", _processing.ClipMaxSeconds));
    public string ClipMinText => Loc.Format("Settings.Clips.Seconds", ("n", ProcessingLimits.ClipSecondsLow));
    public string ClipMaxText => Loc.Format("Settings.Clips.Seconds", ("n", ProcessingLimits.ClipSecondsHigh));
    public string SimilarityText => Loc.Format("Settings.Voices.Percent", ("n", SimilarityPercent));
    public string MarginText => Loc.Format("Settings.Voices.Percent", ("n", MarginPercent));

    public bool Customize
    {
        get => _customize;
        set => Set(ref _customize, value);
    }

    public string StrictnessSummary
    {
        get
        {
            var step = VoiceStrictness.Match(_processing.VoiceMinSimilarity, _processing.VoiceMargin);
            var name = step is null ? Loc.Text("Settings.Voices.Custom") : Steps.First(s => s.Step == step).Label;
            return Loc.Format("Settings.Voices.Summary", ("step", name), ("similarity", SimilarityPercent), ("margin", MarginPercent));
        }
    }

    public bool IsStep(VoiceStrictness.Step step) => VoiceStrictness.Match(_processing.VoiceMinSimilarity, _processing.VoiceMargin) == step;

    public void ApplyStep(VoiceStrictness.Step step) =>
        ChangeProcessing(_processing with { VoiceMinSimilarity = step.MinSimilarity, VoiceMargin = step.Margin });

    void ChangeProcessing(ProcessingSettingsDto value)
    {
        if (value == _processing) return;
        _processing = value;
        RaiseProcessing();
        if (_applying) return;
        _processingChanges++;
        _saveProcessing.Stop();
        _saveProcessing.Start();
    }

    void RaiseProcessing()
    {
        foreach (var name in new[] { nameof(NoiseReduction), nameof(NoiseReductionState), nameof(LevelVolume), nameof(LevelVolumeState), nameof(EvenTone), nameof(EvenToneState), nameof(RemoveEcho), nameof(RemoveEchoState), nameof(Composition), nameof(CompositionState), nameof(PerCategoryText), nameof(SimilarityPercent), nameof(MarginPercent),
                     nameof(ClipSeconds), nameof(ClipSecondsText), nameof(SimilarityText), nameof(MarginText), nameof(StrictnessSummary) })
            Raise(name);
        foreach (var step in Steps) step.Refresh();
    }

    async Task SaveProcessingAsync()
    {
        try
        {
            var changes = _processingChanges;
            var saved = await _shell.Client.SetProcessingSettingsAsync(_processing);
            // A slider moved during the round trip keeps its value; its own save follows.
            if (changes == _processingChanges)
            {
                // A save that left before the notice was dismissed never makes it unseen again.
                _processing = saved with { ComposerNoticeSeen = saved.ComposerNoticeSeen || _processing.ComposerNoticeSeen };
                if (_perCategoryError is null) _perCategoryText = null;
                RaiseProcessing();
            }
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
        }
    }

    public IReadOnlyList<LanguageOption> Languages => LanguageOption.All;

    public LanguageOption? Language
    {
        get => _language;
        set
        {
            if (!Set(ref _language, value) || value is null || _applying) return;
            _ = ApplyLanguageAsync(value.Code);
        }
    }

    public LibraryDto? Library
    {
        get => _library;
        private set { Set(ref _library, value); Raise(string.Empty); }
    }

    public string LibraryPath => Library?.Root ?? "";
    public string SpaceText => Library is { Configured: true, Available: false }
        ? Display.ErrorTitle(ErrorCodes.LibraryRootUnavailable)
        : Loc.Format("Settings.Space.Text",
        ("projects", Loc.Plural("Common.Projects", Library?.ProjectCount ?? 0)),
        ("used", Display.Bytes(Library?.UsedBytes ?? 0)),
        ("drive", Library?.DriveName ?? ""),
        ("free", Display.Bytes(Library?.FreeBytes)));
    public string ErrorsTodayText => _errorsToday == 0 ? "" : Loc.Plural("Settings.Diagnostics.Errors", _errorsToday);
    public ICommand ChangeLibraryCommand { get; }
    public ICommand OpenLibraryCommand { get; }

    // ------------------------------------------------------------------ the export folder (S8, D117)

    ExportFolderDto? _exportFolder;
    public ExportFolderDto? ExportFolder
    {
        get => _exportFolder;
        private set { Set(ref _exportFolder, value); Raise(nameof(ExportFolderPath)); Raise(nameof(ExportFolderNote)); }
    }

    public string ExportFolderPath => ExportFolder?.Folder ?? "";
    public string ExportFolderNote => Loc.Text(ExportFolder?.IsDefault == true ? "Settings.Exports.Default" : "Settings.Exports.Text");
    public ICommand ChangeExportFolderCommand { get; }
    public ICommand OpenExportFolderCommand { get; }

    async Task ChangeExportFolderAsync()
    {
        var chosen = _shell.Dialogs.PickFolder(Loc.Text("Export.Folder.Pick"), ExportFolder?.Folder);
        if (chosen is null) return;
        try { ExportFolder = await _shell.Client.SetExportFolderAsync(chosen); }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }
    public ICommand OpenDiagnosticsCommand { get; }
    public ICommand OpenLicensesCommand { get; }

    public async Task RefreshAsync()
    {
        try
        {
            var settings = await _shell.Client.SettingsAsync();
            _applying = true;
            Language = LanguageOption.All.FirstOrDefault(l => l.Code == (settings.Language ?? Loc.Instance.Language));
            _applying = false;
            Library = await _shell.Client.LibraryAsync();
            ExportFolder = await _shell.Client.ExportFolderAsync();
            var changes = _processingChanges;
            var processing = await _shell.Client.ProcessingSettingsAsync();
            if (!_saveProcessing.IsEnabled && changes == _processingChanges)
            {
                _applying = true;
                _processing = processing with { ComposerNoticeSeen = processing.ComposerNoticeSeen || _processing.ComposerNoticeSeen };
                if (_perCategoryError is null) _perCategoryText = null;
                RaiseProcessing();
                _applying = false;
            }
            await RefreshDiagnosticsAsync();
        }
        catch (HostApiException ex)
        {
            _applying = false;
            _shell.ShowError(ex);
        }
    }

    public async Task RefreshDiagnosticsAsync()
    {
        try
        {
            var today = DateTime.Today;
            var items = await _shell.Client.DiagnosticsAsync();
            _errorsToday = items.Count(i => i.Level == DiagnosticLevels.Error && i.Time.ToLocalTime().Date == today);
            Raise(nameof(ErrorsTodayText));
        }
        catch (HostApiException) { }
    }

    async Task ApplyLanguageAsync(string code)
    {
        try
        {
            await _shell.Client.SetLanguageAsync(code);
            Loc.Instance.SetLanguage(code);
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
        }
    }
}

/// <summary>First start, step 1 of 2 (screen 11 A): language and library folder. Step 2 is
/// the model download (<see cref="FirstStartModelsViewModel"/>, 22 B).</summary>
public sealed class FirstStartViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    readonly DispatcherTimer _check;
    LanguageOption _language;
    string _libraryPath;
    bool _pathEdited;
    LibraryCheckDto? _result;
    string? _error;
    bool _busy;

    public FirstStartViewModel(ShellViewModel shell) : base(followLanguage: true)
    {
        _shell = shell;
        _language = LanguageOption.All.First(l => l.Code == Loc.Instance.Language);
        _libraryPath = DefaultPath();
        _check = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _check.Tick += async (_, _) => { _check.Stop(); await CheckAsync(); };
        PickFolderCommand = new RelayCommand(() =>
        {
            var picked = shell.Dialogs.PickFolder(Loc.Text("FirstStart.PickFolder"), LibraryPath);
            if (picked is not null) { _pathEdited = true; LibraryPath = picked; }
        });
        ContinueCommand = new RelayCommand(async () => await ContinueAsync(), () => !_busy && LibraryPath.Trim().Length > 0);
        _ = CheckAsync();
    }

    public IReadOnlyList<LanguageOption> Languages => LanguageOption.All;

    public LanguageOption Language
    {
        get => _language;
        set
        {
            if (value is null || !Set(ref _language, value)) return;
            Loc.Instance.SetLanguage(value.Code);
            if (!_pathEdited) LibraryPath = DefaultPath();
        }
    }

    public string LibraryPath
    {
        get => _libraryPath;
        set
        {
            if (!Set(ref _libraryPath, value)) return;
            Error = null;
            _check.Stop();
            _check.Start();
        }
    }

    /// <summary>Called when the user types in the field, so the default no longer follows the language.</summary>
    public void MarkEdited() => _pathEdited = true;

    public bool Checked => _result is not null;
    public bool Writable => _result is { ProblemCode: null };
    public string DriveText => Loc.Format("Common.DriveFree", ("drive", _result?.DriveName ?? ""), ("free", Display.Bytes(_result?.FreeBytes)));
    public string WritableText => Writable ? Loc.Text("Common.Writable") : _result?.ProblemCode is { } code ? Display.ErrorTitle(code) : "";

    public string? Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    public ICommand PickFolderCommand { get; }
    public ICommand ContinueCommand { get; }

    static string DefaultPath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "CrossVoice Clipper", Loc.Text("FirstStart.DefaultFolder"));

    async Task CheckAsync()
    {
        try
        {
            _result = await _shell.Client.CheckLibraryAsync(LibraryPath);
        }
        catch (HostApiException)
        {
            _result = null;
        }
        Raise(nameof(Checked));
        Raise(nameof(Writable));
        Raise(nameof(DriveText));
        Raise(nameof(WritableText));
    }

    async Task ContinueAsync()
    {
        _busy = true;
        try
        {
            await _shell.Client.CompleteFirstStartAsync(new FirstStartRequest(Language.Code, LibraryPath));
            _shell.ShowFirstStartModels(this);
        }
        catch (HostApiException ex)
        {
            Error = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        }
        finally
        {
            _busy = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }
}

/// <summary>First start, step 3 of 3 (screen 132 B, N1): what to look for. A project starts from a template, so the first start
/// shows the templates and ends on Categories with the chosen one selected; the first project comes after.</summary>
public sealed class FirstStartTemplatesViewModel : ObservableObject
{
    readonly ShellViewModel _shell;

    public FirstStartTemplatesViewModel(ShellViewModel shell, FirstStartViewModel step1) : base(followLanguage: true)
    {
        _shell = shell;
        BackCommand = new RelayCommand(() => shell.ShowFirstStartModels(step1));
        ContinueCommand = new RelayCommand(() => shell.ShowCategories(Cards.FirstOrDefault(c => c.IsChosen)?.Id));
        _ = LoadAsync();
    }

    public ObservableCollection<TemplateCardItem> Cards { get; } = [];
    public ICommand BackCommand { get; }
    public ICommand ContinueCommand { get; }
    public string InfoBefore => InfoParts[0];
    public string InfoAfter => InfoParts.Length > 1 ? InfoParts[1] : "";
    string[] InfoParts => Loc.Text("FirstStart.Templates.Info").Split("{categories}");

    protected override void OnLanguageChanged()
    {
        Raise(nameof(InfoBefore));
        Raise(nameof(InfoAfter));
        _ = LoadAsync();
    }

    async Task LoadAsync()
    {
        try
        {
            var suggested = await _shell.Client.SuggestedTemplateAsync();
            var keep = Cards.FirstOrDefault(c => c.IsChosen)?.Id ?? suggested;
            var cards = new List<TemplateCardItem>();
            foreach (var template in (await _shell.Client.TemplatesAsync()).Where(t => t.CategoryCount > 0))
            {
                var detail = await _shell.Client.TemplateAsync(template.Id);
                cards.Add(new TemplateCardItem(template, detail.Categories.Select(c => c.Name).ToList()));
            }
            if ((cards.FirstOrDefault(c => c.Id == keep) ?? cards.FirstOrDefault()) is { } chosen) chosen.IsChosen = true;
            Cards.Clear();
            foreach (var card in cards) Cards.Add(card);
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
        }
    }
}
