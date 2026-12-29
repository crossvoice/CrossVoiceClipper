using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>A banner for a condition that blocks the page, or for an action that failed
/// outside a dialog (screen 16 A).</summary>
public sealed class BannerViewModel(string code, IReadOnlyDictionary<string, string>? args) : ObservableObject(true)
{
    public string Code { get; } = code;
    public string Title => Display.ErrorTitle(Code, args);
    public string Message => Display.ErrorHelp(Code, args);
    public ICommand? RetryCommand { get; init; }
    public ICommand? ChooseFolderCommand { get; init; }
    public ICommand? DiagnosticsCommand { get; init; }
    public ICommand? DismissCommand { get; init; }
}

/// <summary>The main window: navigation, the global banner, tips and the status line.</summary>
public sealed class ShellViewModel : ObservableObject
{
    // D153: «Tip.1» (double click to open) no longer applies: one click opens a project.
    static readonly string[] TipKeys = ["Tip.2", "Tip.3", "Tip.4", "Tip.5", "Tip.6", "Tip.7", "Tip.8", "Tip.9", "Tip.10", "Tip.11", "Tip.12", "Tip.13", "Tip.14", "Tip.15", "Tip.16", "Tip.Voices.Named", "Tip.Assistant.Open", "Tip.Assistant.Width", "Tip.Assistant.Template"];
    readonly DispatcherTimer _tips;
    readonly DispatcherTimer _diagnosticsRefresh;
    readonly TaskCompletionSource _firstView = new(TaskCreationOptions.RunContinuationsAsynchronously);
    object? _page;
    BannerViewModel? _banner;
    bool _navigationEnabled;
    bool _dimmed;
    int _tip;

    public ShellViewModel(HostConnection host, Dialogs dialogs) : base(followLanguage: true)
    {
        Host = host;
        Dialogs = dialogs;
        // Commands first: the page view models below take some of them.
        // S7 (D112 point 11): leaving a project with a clip's draft asks first.
        ShowProjectsCommand = new RelayCommand(() => _ = LeaveThenAsync(ShowProjects), () => NavigationEnabled);
        ShowSettingsCommand = new RelayCommand(() => _ = LeaveThenAsync(ShowSettings), () => NavigationEnabled);
        ShowModelsCommand = new RelayCommand(() => _ = LeaveThenAsync(ShowModels), () => NavigationEnabled);
        ShowCategoriesCommand = new RelayCommand(() => _ = LeaveThenAsync(ShowCategories), () => NavigationEnabled);
        ShowExportsCommand = new RelayCommand(() => _ = LeaveThenAsync(ShowExports), () => NavigationEnabled);
        ShowDiagnosticsCommand = new RelayCommand(() => Dialogs.ShowDiagnostics(this));
        // S10 (103 A): «Descargar» opens the release's page in the browser; Clipper never downloads anything itself.
        DownloadUpdateCommand = new RelayCommand(() => { if (_updatePage is { } page) Dialogs.OpenWebPage(page); }, () => _updatePage is not null);
        RetryHostCommand = new RelayCommand(async () => await RetryHostAsync());
        ExitCommand = new RelayCommand(() => _ = LeaveThenAsync(() =>
        {
            ExitConfirmed = true;
            Application.Current.Shutdown();
        }));
        Covers = new CoverImages(id => Client.ProjectCoverAsync(id));
        Models = new ModelsState(this);
        ModelsPage = new ModelsPageViewModel(this);
        Projects = new ProjectsViewModel(this);
        Settings = new SettingsViewModel(this);
        Categories = new CategoriesPageViewModel(this);
        ExportProfiles = new ExportProfilesPageViewModel(this);
        Assistant = new AssistantViewModel(this);
        _tips = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
        _tips.Tick += (_, _) => { _tip++; Raise(nameof(TipText)); };
        _tips.Start();
        _diagnosticsRefresh = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _diagnosticsRefresh.Tick += async (_, _) => { _diagnosticsRefresh.Stop(); await Settings.RefreshDiagnosticsAsync(); DiagnosticsChanged?.Invoke(); await RefreshIssuesAsync(); };
        host.EventReceived += item => Application.Current.Dispatcher.InvokeAsync(() => OnHostEvent(item));
        host.AvailabilityChanged += available => Application.Current.Dispatcher.InvokeAsync(() => OnAvailability(available));
        _ = CheckForUpdateLaterAsync();
    }

    public HostConnection Host { get; }
    public HostClient Client => Host.Client;
    /// <summary>D254: the projects' covers, read once each.</summary>
    public CoverImages Covers { get; }

    /// <summary>Completes once the first page has its data, or a banner says why it cannot:
    /// the moment the loading screen hands over to the main window.</summary>
    public Task FirstView => _firstView.Task;
    public Dialogs Dialogs { get; }
    public ProjectsViewModel Projects { get; }
    public SettingsViewModel Settings { get; }
    /// <summary>The models and their download (S1), shared by every page that shows them.</summary>
    public ModelsState Models { get; }
    public ModelsPageViewModel ModelsPage { get; }
    /// <summary>The global categories and templates (S2, screen 31 A).</summary>
    public CategoriesPageViewModel Categories { get; }
    /// <summary>The global export profiles (S8, screen 82 B).</summary>
    public ExportProfilesPageViewModel ExportProfiles { get; }
    /// <summary>M8: the assistant, a panel on the right of every page.</summary>
    public AssistantViewModel Assistant { get; }

    public ICommand ShowProjectsCommand { get; }
    public ICommand ShowSettingsCommand { get; }
    public ICommand ShowModelsCommand { get; }
    public ICommand ShowCategoriesCommand { get; }
    public ICommand ShowExportsCommand { get; }
    public ICommand ShowDiagnosticsCommand { get; }
    public ICommand DownloadUpdateCommand { get; }
    public ICommand RetryHostCommand { get; }
    public ICommand ExitCommand { get; }

    /// <summary>Library move progress (done, total, project) for the dialog that started it.</summary>
    public event Action<int, int, string?>? LibraryMoveProgress;
    /// <summary>M5: how a project being duplicated goes, for the dialog that started it.</summary>
    public event Action<DuplicateProgress>? DuplicateProgress;
    public event Action? DiagnosticsChanged;

    Guid? _openProject;

    public object? Page
    {
        get => _page;
        private set
        {
            var old = _page;
            if (!Set(ref _page, value)) return;
            // Leaving a project page stops its preview and its samples. Back to the projects list or
            // into another project, the project is no longer open, so its sources are no longer
            // acquired, watched or prepared (D40, D78); other pages keep it open.
            if (old is ProjectViewModel left && !(value is ProjectViewModel same && same.Item.Id == left.Item.Id))
            {
                left.Leave();
                if (value is ProjectsViewModel) _closing = CloseProjectAsync(left.Item.Id);
            }
            // S9: which project the Host has open, also while another page shows, so a restarted Host opens it again.
            if (value is ProjectViewModel entered) _openProject = entered.Item.Id;
            else if (value is ProjectsViewModel or FirstStartViewModel) _openProject = null;
            Raise(nameof(IsProjectsSection));
            Raise(nameof(IsSettingsSection));
            Raise(nameof(IsModelsSection));
            Raise(nameof(IsCategoriesSection));
            Raise(nameof(IsExportsSection));
            Raise(nameof(StatusText));
            Raise(nameof(TipText));
            Assistant.OnPlaceChanged();
            RefreshPageMinimum();
        }
    }

    public bool IsProjectsSection => Page is ProjectsViewModel or ProjectViewModel;
    public bool IsCategoriesSection => Page is CategoriesPageViewModel;
    public bool IsExportsSection => Page is ExportProfilesPageViewModel;
    public bool IsSettingsSection => Page is SettingsViewModel;
    public bool IsModelsSection => Page is ModelsPageViewModel;
    bool IsFirstStart => Page is FirstStartViewModel or FirstStartModelsViewModel or FirstStartTemplatesViewModel;

    /// <summary>The «Modelos» entry shows the download's percentage and bar (22 B2), but not
    /// during the first start, whose navigation is grey.</summary>
    public bool ShowModelsProgress => NavigationEnabled && Models.Downloading;
    /// <summary>In the bar of icons the percentage gives its place to the icon; the bar under it stays.</summary>
    public bool ShowModelsPercent => ShowModelsProgress && !_compactNav;
    /// <summary>The section's name, as in the bar of icons, or the download's progress.</summary>
    public string ModelsNavTooltip => ShowModelsProgress && Models.NavTooltip is { } progress ? progress : Loc.Text("Nav.Models");

    bool _compactNav;
    /// <summary>The vertical window (242): under 1150 the sidebar is a bar of icons, each name in its tooltip.</summary>
    public bool IsCompactNav
    {
        get => _compactNav;
        set
        {
            if (!Set(ref _compactNav, value)) return;
            Raise(nameof(ShowModelsPercent));
        }
    }

    /// <summary>The vertical window: how wide the page shown has to stay for the assistant to sit beside it. The Library's table and
    /// editor need 1190 until they can go one above the other (V2); every other page keeps the assistant's own 1000.</summary>
    public void RefreshPageMinimum() =>
        Assistant.SetPageMinimum(Page is ProjectViewModel { IsLibraryTab: true } ? LibraryPageMinimum : AssistantViewModel.PageMinWidth);

    const double LibraryPageMinimum = 1190;

    public bool NavigationEnabled
    {
        get => _navigationEnabled;
        private set
        {
            // The sidebar commands depend on this; WPF re-evaluates them only on input
            // unless told to.
            if (!Set(ref _navigationEnabled, value)) return;
            CommandManager.InvalidateRequerySuggested();
            Raise(nameof(ShowModelsProgress));
            Raise(nameof(ShowModelsPercent));
            Raise(nameof(ModelsNavTooltip));
            Assistant.OnNavigationChanged();
        }
    }

    public BannerViewModel? Banner
    {
        get => _banner;
        private set
        {
            Set(ref _banner, value);
            if (value is not null) _firstView.TrySetResult();
        }
    }

    /// <summary>Darkens the window while a dialog is open.</summary>
    public bool Dimmed
    {
        get => _dimmed;
        set => Set(ref _dimmed, value);
    }

    public string TipText
    {
        get
        {
            var tips = Tips();
            return Loc.Text(tips[_tip % tips.Count]);
        }
    }

    /// <summary>N2: the composer's pages have their own tips (the footer of 155 A to 159 B); the others go through the general ones.</summary>
    IReadOnlyList<string> Tips() => Page switch
    {
        ProjectViewModel { Tab: ProjectTab.Extraction, Extraction.HasComposition: true } => ["Tip.Composer.Extraction"],
        ProjectViewModel { Tab: ProjectTab.Library, Library.IsCoverage: true } => ["Tip.Composer.Coverage"],
        ProjectViewModel { Tab: ProjectTab.Library, Library.Detail.NeedsCategory: true } => ["Tip.Composer.NoCategory"],
        ProjectViewModel { Tab: ProjectTab.Library, Library.Detail.IsComposed: true } => ["Tip.Composer.Library", "Tip.Composer.Coverage"],
        ProjectViewModel { Tab: ProjectTab.Composer, Composer.IsEditing: true } => ["Tip.Composer.Editor", "Tip.Composer.Inventory"],
        ProjectViewModel { Tab: ProjectTab.Composer } => ["Tip.Composer.Tab", "Tip.Composer.Editor", "Tip.Composer.Inventory"],
        // D235 (170 C): a folder's files left it.
        ProjectViewModel { Tab: ProjectTab.Sources, Sources.HasGoneNotice: true } => ["Tip.Sources.Gone"],
        _ => TipKeys,
    };

    /// <summary>The page or what it shows changed: its first tip shows at once.</summary>
    public void RefreshTip()
    {
        _tip = 0;
        Raise(nameof(TipText));
    }

    public string StatusText => !IsFirstStart && Models.FooterStatus is { } download ? download : Page switch
    {
        FirstStartViewModel or FirstStartModelsViewModel or FirstStartTemplatesViewModel => Loc.Text("Footer.Status.FirstStart"),
        SettingsViewModel or ModelsPageViewModel or CategoriesPageViewModel => Loc.Text("Footer.Status.Global"),
        ProjectViewModel { IsExtracting: true } extracting => Loc.Format("Footer.Status.Extracting", ("name", extracting.Item.Name)),
        ProjectViewModel project => Loc.Format("Footer.Status.Project", ("name", project.Item.Name)),
        ProjectsViewModel { Unavailable: true } => Loc.Text("Footer.Status.Unavailable"),
        ProjectsViewModel projects => Loc.Plural("Footer.Status.Projects", projects.ProjectCount),
        _ => Loc.Text("App.Title"),
    };

    public void RefreshStatus() => Raise(nameof(StatusText));

    // ------------------------------------------------------------------ S10: «Incidencias» (101 A)

    int _issues;
    const string IssuesSeenKey = "issuesSeenUtc";

    /// <summary>The errors recorded since the diagnostics window was last opened (D138 point 1).</summary>
    public int IssuesCount
    {
        get => _issues;
        private set
        {
            if (!Set(ref _issues, value)) return;
            Raise(nameof(IssuesCountText));
            Raise(nameof(IssuesTooltip));
        }
    }

    public string IssuesCountText => _issues > 99 ? "99+" : _issues.ToString(Loc.Instance.Culture);
    public string IssuesTooltip => _issues == 0 ? Loc.Text("Nav.Issues.Tooltip") : Loc.Plural("Nav.Issues.TooltipNew", _issues);

    static DateTimeOffset IssuesSeen() =>
        DesktopPreferences.ReadNumber(IssuesSeenKey) is double ms ? DateTimeOffset.FromUnixTimeMilliseconds((long)ms) : DateTimeOffset.MinValue;

    /// <summary>Opening the diagnostics window clears the count, and so does closing it and every refresh while it shows:
    /// what arrived meanwhile was seen there (review of S10).</summary>
    public void MarkIssuesSeen()
    {
        DesktopPreferences.WriteNumber(IssuesSeenKey, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        IssuesCount = 0;
    }

    async Task RefreshIssuesAsync()
    {
        // Errors that arrive while the diagnostics window is open are seen there.
        if (Dialogs.DiagnosticsOpen)
        {
            MarkIssuesSeen();
            return;
        }
        try { IssuesCount = await Client.DiagnosticErrorsAsync(IssuesSeen()); }
        catch (HostApiException) { }
    }

    // ------------------------------------------------------------------ S10: the version notice (103 A, D136)

    string? _updateVersion;
    Uri? _updatePage;

    /// <summary>How long after the first page the latest release is read (point 11).</summary>
    public static TimeSpan UpdateDelay { get; set; } = TimeSpan.FromSeconds(4);

    public bool UpdateAvailable => _updateVersion is not null;
    public string UpdateText => _updateVersion is null ? "" : Loc.Format("Update.Available", ("version", _updateVersion));

    /// <summary>Shows the notice for <paramref name="version"/>; «Descargar» opens <paramref name="page"/>.</summary>
    public void ShowUpdate(string version, Uri? page)
    {
        _updateVersion = version;
        _updatePage = page;
        Raise(nameof(UpdateAvailable));
        Raise(nameof(UpdateText));
        CommandManager.InvalidateRequerySuggested();
    }

    async Task CheckForUpdateLaterAsync()
    {
        try
        {
            await FirstView;
            await Task.Delay(UpdateDelay);
            // Nothing to read until the repository exists (S11), except a test address.
            if (UpdateCheck.Source() is not { } source) return;
            var result = await UpdateCheck.CheckAsync(AppVersion.Current, source);
            if (result.Newer)
            {
                ShowUpdate(result.Latest!, result.Page);
                Host.Record(DiagnosticLevels.Info, EventCodes.UpdateAvailable, null, new Dictionary<string, string> { ["version"] = result.Latest! });
            }
            else if (result.Outcome == "Current")
                Host.Record(DiagnosticLevels.Info, EventCodes.UpdateCurrent, null, new Dictionary<string, string> { ["version"] = result.Latest ?? "" });
            else
                Host.Record(DiagnosticLevels.Info, EventCodes.UpdateCheckFailed, result.Detail, new Dictionary<string, string> { ["reason"] = result.Outcome });
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Host.Record(DiagnosticLevels.Info, EventCodes.UpdateCheckFailed, ex.GetType().Name, new Dictionary<string, string> { ["reason"] = "Unexpected" });
        }
    }

    // ------------------------------------------------------------------ M1: the recommended model's notice (175 A, D245)

    bool _offered;

    /// <summary>How long after the first page the notice is shown, once the main window is on screen.</summary>
    public static TimeSpan OfferDelay { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>Once per start, over the first page: when the Host offers the recommended model (a PC updated with the 4B active),
    /// «Hay un modelo recomendado nuevo». «Descargar y usar» answers it in the dialog; «Ahora no» and closing it answer here.</summary>
    async Task OfferRecommendedLaterAsync()
    {
        try
        {
            await FirstView;
            await Task.Delay(OfferDelay);
            // The loading screen hands over to the main window after the first page; a dialog needs its owner on screen.
            for (var i = 0; i < 100 && Application.Current.MainWindow is { IsVisible: false }; i++) await Task.Delay(200);
            if (_offered || Application.Current.MainWindow is not { IsVisible: true }) return;
            await Models.RefreshAsync();
            if (_offered || IsFirstStart || !NavigationEnabled || Models.Dto is not { OfferRecommended: true } models
                || !models.Llms.Any(l => l.Recommended) || !models.Llms.Any(l => l.Active)) return;
            _offered = true;
            if (await Dialogs.OfferRecommendedAsync(this, models) is { } result) Models.ApplyResult(result);
            else await Models.DismissOfferAsync();
        }
        catch (HostApiException ex)
        {
            ShowError(ex);
        }
    }

    /// <summary>Called by <see cref="ModelsState"/> when the models or their progress change.</summary>
    public void OnModelsChanged()
    {
        Raise(nameof(ShowModelsProgress));
        Raise(nameof(ShowModelsPercent));
        Raise(nameof(ModelsNavTooltip));
        Raise(nameof(StatusText));
        if (Page is ProjectViewModel project) project.Voices.OnModelsProgress();
    }

    readonly HashSet<string> _noted = [];

    /// <summary>I1 (D287): a language whose catalog lacks texts shows them in English, and Diagnostics says how many, once per
    /// language while Clipper is open.</summary>
    void NoteUntranslated()
    {
        var language = Loc.Instance.Language;
        if (!_noted.Add(language) || Loc.Untranslated(language) is not (> 0 and var count)) return;
        Host.Record(DiagnosticLevels.Info, EventCodes.TextsUntranslated, args: new Dictionary<string, string>
        {
            ["language"] = Languages.Find(language)?.NativeName ?? language,
            ["count"] = count.ToString(System.Globalization.CultureInfo.InvariantCulture),
        });
    }

    public async Task InitializeAsync()
    {
        if (!Host.Available) return;
        try
        {
            var settings = await Client.SettingsAsync();
            Loc.Instance.SetLanguage(settings.Language ?? Loc.WindowsLanguage());
            NoteUntranslated();
            Loc.Instance.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(Loc.Language)) NoteUntranslated(); };
            // A download that resumed with the Host shows in the navigation at once.
            _ = Models.RefreshAsync();
            if (!settings.FirstStartCompleted) ShowFirstStart();
            else
            {
                await ShowProjectsPageAsync();
                // M1 (175 A): a PC updated with the 4B active is offered the recommended model once.
                if (!_offered) _ = OfferRecommendedLaterAsync();
            }
            _ = RefreshIssuesAsync();
        }
        catch (HostApiException ex)
        {
            ShowError(ex);
        }
        finally
        {
            _firstView.TrySetResult();
        }
    }

    /// <summary>First start, step 1; «Atrás» in step 2 returns to the same step 1.</summary>
    public void ShowFirstStart(FirstStartViewModel? step1 = null)
    {
        NavigationEnabled = false;
        Page = step1 ?? new FirstStartViewModel(this);
    }

    /// <summary>First start, step 2: the model download (22 B).</summary>
    public void ShowFirstStartModels(FirstStartViewModel step1)
    {
        NavigationEnabled = false;
        Page = new FirstStartModelsViewModel(this, step1);
    }

    /// <summary>First start, step 3: what to look for, the templates (132 B, N1).</summary>
    public void ShowFirstStartTemplates(FirstStartViewModel step1)
    {
        NavigationEnabled = false;
        Page = new FirstStartTemplatesViewModel(this, step1);
    }

    /// <summary>A clip's draft in the open project's Library would be lost (D112 point 11).</summary>
    public bool HasDraft => Page is ProjectViewModel { Library.HasDraft: true };

    /// <summary>Set once the user chose to leave, so closing the window does not ask twice.</summary>
    public bool ExitConfirmed { get; private set; }

    /// <summary>Runs <paramref name="next"/> after asking whether to discard a clip's draft, when there is one.</summary>
    async Task LeaveThenAsync(Action next)
    {
        if (HasDraft && !await Dialogs.ConfirmAsync(this, Loc.Text("Clips.Discard.Caption"), Loc.Text("Clips.Discard.Question"),
                Loc.Text("Clips.Discard.Consequence"), Loc.Text("Clips.Discard.Action"), true, () => Task.CompletedTask, Loc.Text("Clips.Discard.Keep")))
            return;
        next();
    }

    public void ShowProjects() => _ = ShowProjectsPageAsync();

    /// <summary>Projects with <paramref name="template"/> chosen for the first project (131 A, N1).</summary>
    public void ShowProjects(string? template)
    {
        Projects.PreferTemplate(template);
        ShowProjects();
    }

    Task ShowProjectsPageAsync()
    {
        NavigationEnabled = true;
        Page = Projects;
        return Projects.RefreshAsync();
    }

    public void ShowModels()
    {
        NavigationEnabled = true;
        Page = ModelsPage;
        _ = ModelsPage.ShowAsync();
    }

    public void ShowCategories() => ShowCategories(null);

    /// <summary>Categories with <paramref name="template"/> selected (the end of the first start, 133 A).</summary>
    public void ShowCategories(string? template)
    {
        NavigationEnabled = true;
        Page = Categories;
        _ = Categories.RefreshAsync(template);
    }


    public void ShowExports()
    {
        NavigationEnabled = true;
        Page = ExportProfiles;
        _ = ExportProfiles.RefreshAsync();
    }

    public void ShowSettings()
    {
        NavigationEnabled = true;
        Page = Settings;
        _ = Settings.RefreshAsync();
    }

    public async Task OpenProjectAsync(ProjectDto project)
    {
        try
        {
            if (_closing is { } closing) await closing;
            var opened = await Client.OpenProjectAsync(project.Id);
            Page = new ProjectViewModel(this, opened);
        }
        catch (HostApiException ex)
        {
            ShowError(ex);
        }
    }

    /// <summary>«Abrir la copia» (M5): the copy, once a draft of the open project's Library is let go or kept.</summary>
    public Task OpenCopyAsync(ProjectDto copy) => LeaveThenAsync(() => _ = OpenProjectAsync(copy));

    /// <summary>M8: a place the assistant was asked for: a page, or a project's tab with what it shows there. Leaving a clip's draft asks first.</summary>
    public async Task GoToAsync(AssistantPlaceDto place)
    {
        Action? page = place.Page switch
        {
            AssistantPages.Projects => ShowProjects,
            // A template just created is shown there.
            AssistantPages.Categories => () => ShowCategories(place.TemplateId),
            AssistantPages.Models => ShowModels,
            AssistantPages.ExportProfiles => ShowExports,
            AssistantPages.Settings => ShowSettings,
            _ => null,
        };
        if (place.Page == AssistantPages.Issues) Dialogs.ShowDiagnostics(this);
        else if (page is not null) await LeaveThenAsync(page);
        else if (place.ProjectId is { } id)
        {
            if (Page is ProjectViewModel open && open.Item.Id == id)
            {
                await open.ShowAsync(place);
                return;
            }
            await LeaveThenAsync(() => _ = OpenAtAsync(id, place));
        }
    }

    async Task OpenAtAsync(Guid id, AssistantPlaceDto place)
    {
        try { await OpenProjectAsync(await Client.ProjectAsync(id)); }
        catch (HostApiException ex)
        {
            ShowError(ex);
            return;
        }
        if (Page is ProjectViewModel opened && opened.Item.Id == id) await opened.ShowAsync(place);
    }

    /// <summary>The last close sent to the Host: an open waits for it, so a quick reopen of the same
    /// project is never closed by a late close (review M6).</summary>
    Task? _closing;

    async Task CloseProjectAsync(Guid id)
    {
        try { await Client.CloseProjectAsync(id); }
        catch (HostApiException) { }
    }

    /// <summary>Shows a failed action as a dismissible banner, or the Host banner.</summary>
    public void ShowError(HostApiException ex)
    {
        if (ex.Code is ErrorCodes.HostUnreachable or ErrorCodes.HostIncompatible)
        {
            Banner = HostBanner(ex.Code);
            return;
        }
        Banner = new BannerViewModel(ex.Code, ex.Error.Args)
        {
            DiagnosticsCommand = ShowDiagnosticsCommand,
            DismissCommand = new RelayCommand(() => Banner = null),
        };
    }

    /// <summary>S9: the general banner's code for a failure outside any action (Desktop only).</summary>
    public const string BackgroundFailedCode = "desktop.background_failed";

    /// <summary>S9 (sheet 93 case 5): a failure outside any action, unless a banner already says more.</summary>
    public void ShowBackgroundFailure()
    {
        if (Banner is not null) return;
        Banner = new BannerViewModel(BackgroundFailedCode, null)
        {
            DiagnosticsCommand = ShowDiagnosticsCommand,
            DismissCommand = new RelayCommand(() => Banner = null),
        };
    }

    BannerViewModel HostBanner(string code, IReadOnlyDictionary<string, string>? args = null) => new(code, args)
    {
        RetryCommand = RetryHostCommand,
        DiagnosticsCommand = ShowDiagnosticsCommand,
    };

    // The Host's own reason when it gave one (for example a newer database), otherwise
    // «the engine does not answer».
    static readonly HashSet<string> HostCodes = [ErrorCodes.HostUnreachable, ErrorCodes.HostIncompatible];

    // Availability events start the page refresh; Retry only reconnects.
    async Task RetryHostAsync()
    {
        Banner = null;
        await Host.StartAsync();
    }

    async Task InitializeOrRefreshAsync()
    {
        if (Page is null || Page is FirstStartViewModel) await InitializeAsync();
        else await RefreshPageAsync();
    }

    async Task RefreshPageAsync()
    {
        switch (Page)
        {
            case ProjectsViewModel: await Projects.RefreshAsync(); break;
            case SettingsViewModel: await Settings.RefreshAsync(); break;
            // A restarted Host does not know which project is open: open it again (review M6).
            case ProjectViewModel project: await project.ReopenAsync(); break;
            case CategoriesPageViewModel: await Categories.RefreshAsync(); break;
            case ExportProfilesPageViewModel: await ExportProfiles.RefreshAsync(); break;
        }
        // S9: Models, Settings, Categories and Exportación keep the project open; a restarted Host opens it again too
        // (the audit: its queue stayed idle until the user went back to it).
        if (Page is not ProjectViewModel && _openProject is Guid open)
        {
            try { await Client.OpenProjectAsync(open); }
            catch (HostApiException) { _openProject = null; }
        }
        await Models.RefreshAsync();
    }

    void OnAvailability(bool available)
    {
        if (!available)
        {
            var error = Host.LastError;
            Banner = HostBanner(error?.Code ?? ErrorCodes.HostUnreachable, error?.Args);
            return;
        }
        if (Banner is not null && (HostCodes.Contains(Banner.Code) || Banner.RetryCommand == RetryHostCommand)) Banner = null;
        _ = InitializeOrRefreshAsync();
        Assistant.OnHostBack();
    }

    void OnHostEvent(HostEventDto item)
    {
        // M2 (D248): a project being deleted from its own page follows no event of its own.
        if (Page is ProjectViewModel { Closed: true } closed && item.Data.GetValueOrDefault("project") == closed.Item.Id.ToString("D")) return;
        switch (item.Kind)
        {
            case HostEventKinds.ProjectsChanged:
                if (Page is ProjectsViewModel) _ = Projects.RefreshAsync();
                if (Page is ProjectViewModel project) _ = project.RefreshAsync();
                break;
            case HostEventKinds.TemplatesChanged:
                // The Categories page refreshes after its own calls; other pages follow the change.
                if (Page is ProjectViewModel open) _ = open.RefreshAsync();
                break;
            case HostEventKinds.LibraryChanged:
            case HostEventKinds.SettingsChanged:
                if (Page is ProjectsViewModel) _ = Projects.RefreshAsync();
                if (Page is SettingsViewModel) _ = Settings.RefreshAsync();
                if (Page is ProjectViewModel withAudio) _ = withAudio.RefreshAsync();
                break;
            case HostEventKinds.AssistantChanged:
                Assistant.OnChanged(item.Data.GetValueOrDefault("conversation"));
                break;
            case HostEventKinds.DiagnosticsAdded:
                _diagnosticsRefresh.Stop();
                _diagnosticsRefresh.Start();
                break;
            case HostEventKinds.LibraryMoveProgress:
                int.TryParse(item.Data.GetValueOrDefault("done"), out var done);
                int.TryParse(item.Data.GetValueOrDefault("total"), out var total);
                LibraryMoveProgress?.Invoke(done, total, item.Data.GetValueOrDefault("project"));
                break;
            case HostEventKinds.ProjectDuplicateProgress:
                if (ViewModels.DuplicateProgress.Of(item) is { } copying) DuplicateProgress?.Invoke(copying);
                break;
            case HostEventKinds.ModelsChanged:
                _ = Models.RefreshAsync();
                Assistant.OnModelsChanged();
                if (Page is ProjectViewModel { IsSourcesTab: true } waiting) _ = waiting.Sources.RefreshAsync();
                // S4: the audio models decide whether the voices can be prepared (51 sheet, case 2).
                if (Page is ProjectViewModel { IsVoicesTab: true } voices) voices.Voices.RefreshSoon();
                // S5: and whether «Extraer» is possible (61 sheet, cases 9 and «faltan modelos»).
                if (Page is ProjectViewModel extractable) extractable.Extraction.RefreshSoon();
                // N2: and whether the Compositor can ask the local model.
                if (Page is ProjectViewModel composing) composing.Composer.RefreshSoon();
                // D318: and whether what the Library's editor plays loses the room's echo, once its model is there.
                if (Page is ProjectViewModel { IsLibraryTab: true } listening) listening.Library.RefreshSoon();
                break;
            case HostEventKinds.SourcesChanged:
                if (Page is ProjectViewModel changed && item.Data.GetValueOrDefault("project") == changed.Item.Id.ToString("D"))
                {
                    _ = changed.Sources.RefreshAsync();
                    changed.OnSourcesChanged();
                    changed.Voices.RefreshSoon();
                    changed.Extraction.RefreshSoon();
                }
                break;
            case HostEventKinds.VoicesChanged:
                if (Page is ProjectViewModel heard && item.Data.GetValueOrDefault("project") == heard.Item.Id.ToString("D"))
                {
                    heard.Voices.RefreshSoon();
                    // S5: the recognized characters and the prepared files decide whether «Extraer» is possible.
                    heard.Extraction.RefreshSoon();
                }
                break;
            case HostEventKinds.ExtractionChanged:
                if (Page is ProjectViewModel extracting && item.Data.GetValueOrDefault("project") == extracting.Item.Id.ToString("D")) extracting.Extraction.RefreshSoon();
                break;
            case HostEventKinds.ExtractionProgress:
                // S5 (61 A): one file's stage and percentage, without a refresh of the whole tab.
                if (Page is ProjectViewModel progressing && item.Data.GetValueOrDefault("project") == progressing.Item.Id.ToString("D")
                    && Guid.TryParse(item.Data.GetValueOrDefault("item"), out var extracted)
                    && Enum.TryParse<ExtractionStage>(item.Data.GetValueOrDefault("stage"), out var extractionStage))
                {
                    int.TryParse(item.Data.GetValueOrDefault("percent"), out var extractionShare);
                    progressing.Extraction.OnProgress(extracted, extractionStage, extractionShare);
                }
                break;
            case HostEventKinds.ExtractionConsole:
                // My check of s5: the «Modelo local» box of the file being extracted.
                if (Page is ProjectViewModel consoled && item.Data.GetValueOrDefault("project") == consoled.Item.Id.ToString("D")
                    && Guid.TryParse(item.Data.GetValueOrDefault("item"), out var consoleItem))
                    consoled.Extraction.OnConsole(consoleItem);
                break;
            case HostEventKinds.ComposerProgress:
                // D229: the Compositor's running request moved; its live console reads it again.
                if (Page is ProjectViewModel asking && item.Data.GetValueOrDefault("project") == asking.Item.Id.ToString("D")) _ = asking.Composer.OnProgressAsync();
                break;
            case HostEventKinds.ClipsChanged:
                // The Library's table and badge, and the extraction's totals.
                if (Page is ProjectViewModel clipped && item.Data.GetValueOrDefault("project") == clipped.Item.Id.ToString("D"))
                {
                    clipped.Library.OnClipsChanged(long.TryParse(item.Data.GetValueOrDefault("revision"), out var revision) ? revision : null);
                    clipped.Extraction.RefreshSoon();
                    // S8: what an export would write follows the Library.
                    if (clipped.IsExportTab) clipped.Export.RefreshSoon();
                    // N2: the composer's characters and inventories follow the clips.
                    clipped.Composer.RefreshSoon();
                }
                break;
            case HostEventKinds.PreparationProgress:
                // S4 (53 A): one file's stage and percentage, without a refresh of the whole table.
                if (Page is ProjectViewModel preparing && item.Data.GetValueOrDefault("project") == preparing.Item.Id.ToString("D")
                    && Guid.TryParse(item.Data.GetValueOrDefault("item"), out var prepared)
                    && Enum.TryParse<PreparationState>(item.Data.GetValueOrDefault("stage"), out var stage))
                {
                    int.TryParse(item.Data.GetValueOrDefault("percent"), out var share);
                    preparing.Sources.OnPreparation(prepared, stage, share);
                    preparing.Voices.OnPreparation(prepared, stage);
                    // S5 (61 A): the Engine gives a preparing file its percentage; the Preparar line follows. M2 (178 B): so does the banner's
                    // «Preparando N de M», on every tab.
                    if (preparing.IsExtractionTab || preparing.Extraction.ShowsWork) preparing.Extraction.RefreshSoon();
                }
                break;
            case HostEventKinds.SourcesProgress:
                if (Page is ProjectViewModel moving && item.Data.GetValueOrDefault("project") == moving.Item.Id.ToString("D")
                    && Guid.TryParse(item.Data.GetValueOrDefault("item"), out var file) && int.TryParse(item.Data.GetValueOrDefault("percent"), out var percent))
                    moving.Sources.OnProgress(file, percent);
                break;
            case HostEventKinds.SourcesDuplicate:
                if (Page is ProjectViewModel told && item.Data.GetValueOrDefault("project") == told.Item.Id.ToString("D"))
                    told.Sources.OnDuplicate(item.Data);
                break;
            case HostEventKinds.ExportsChanged:
                // S8: the profiles, the export folder or a project's export.
                if (Page is ExportProfilesPageViewModel) _ = ExportProfiles.RefreshAsync();
                if (Page is SettingsViewModel) _ = Settings.RefreshAsync();
                if (Page is ProjectViewModel exporting && (!item.Data.TryGetValue("project", out var exported) || exported == exporting.Item.Id.ToString("D")))
                    exporting.Export.RefreshSoon();
                break;
            case HostEventKinds.ExportProgress:
                if (Page is ProjectViewModel exportProgress && item.Data.GetValueOrDefault("project") == exportProgress.Item.Id.ToString("D")
                    && int.TryParse(item.Data.GetValueOrDefault("done"), out var exportDone) && int.TryParse(item.Data.GetValueOrDefault("total"), out var exportTotal))
                    exportProgress.Export.OnProgress(exportDone, exportTotal);
                break;
            case HostEventKinds.ModelsProgress:
                if (long.TryParse(item.Data.GetValueOrDefault("done"), out var bytesDone) && long.TryParse(item.Data.GetValueOrDefault("total"), out var bytesTotal))
                    Models.OnProgress(bytesDone, bytesTotal);
                break;
        }
    }
}
