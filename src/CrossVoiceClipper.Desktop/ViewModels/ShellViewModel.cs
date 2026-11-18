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
    public string Title => Display.ErrorTitle(Code);
    public string Message => Display.ErrorHelp(Code, args);
    public ICommand? RetryCommand { get; init; }
    public ICommand? ChooseFolderCommand { get; init; }
    public ICommand? DiagnosticsCommand { get; init; }
    public ICommand? DismissCommand { get; init; }
}

/// <summary>The main window: navigation, the global banner, tips and the status line.</summary>
public sealed class ShellViewModel : ObservableObject
{
    static readonly string[] TipKeys = ["Tip.1", "Tip.2", "Tip.3", "Tip.4", "Tip.5", "Tip.6"];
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
        ShowProjectsCommand = new RelayCommand(ShowProjects, () => NavigationEnabled);
        ShowSettingsCommand = new RelayCommand(ShowSettings, () => NavigationEnabled);
        ShowDiagnosticsCommand = new RelayCommand(() => Dialogs.ShowDiagnostics(this));
        RetryHostCommand = new RelayCommand(async () => await RetryHostAsync());
        ExitCommand = new RelayCommand(() => Application.Current.Shutdown());
        Projects = new ProjectsViewModel(this);
        Settings = new SettingsViewModel(this);
        _tips = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
        _tips.Tick += (_, _) => { _tip = (_tip + 1) % TipKeys.Length; Raise(nameof(TipText)); };
        _tips.Start();
        _diagnosticsRefresh = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _diagnosticsRefresh.Tick += async (_, _) => { _diagnosticsRefresh.Stop(); await Settings.RefreshDiagnosticsAsync(); DiagnosticsChanged?.Invoke(); };
        host.EventReceived += item => Application.Current.Dispatcher.InvokeAsync(() => OnHostEvent(item));
        host.AvailabilityChanged += available => Application.Current.Dispatcher.InvokeAsync(() => OnAvailability(available));
    }

    public HostConnection Host { get; }
    public HostClient Client => Host.Client;

    /// <summary>Completes once the first page has its data, or a banner says why it cannot:
    /// the moment the loading screen hands over to the main window.</summary>
    public Task FirstView => _firstView.Task;
    public Dialogs Dialogs { get; }
    public ProjectsViewModel Projects { get; }
    public SettingsViewModel Settings { get; }

    public ICommand ShowProjectsCommand { get; }
    public ICommand ShowSettingsCommand { get; }
    public ICommand ShowDiagnosticsCommand { get; }
    public ICommand RetryHostCommand { get; }
    public ICommand ExitCommand { get; }

    /// <summary>Library move progress (done, total, project) for the dialog that started it.</summary>
    public event Action<int, int, string?>? LibraryMoveProgress;
    public event Action? DiagnosticsChanged;

    public object? Page
    {
        get => _page;
        private set
        {
            if (!Set(ref _page, value)) return;
            Raise(nameof(IsProjectsSection));
            Raise(nameof(IsSettingsSection));
            Raise(nameof(StatusText));
        }
    }

    public bool IsProjectsSection => Page is ProjectsViewModel or ProjectViewModel;
    public bool IsSettingsSection => Page is SettingsViewModel;

    public bool NavigationEnabled
    {
        get => _navigationEnabled;
        private set
        {
            // The sidebar commands depend on this; WPF re-evaluates them only on input
            // unless told to.
            if (Set(ref _navigationEnabled, value)) CommandManager.InvalidateRequerySuggested();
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

    public string TipText => Loc.Text(TipKeys[_tip]);

    public string StatusText => Page switch
    {
        FirstStartViewModel => Loc.Text("Footer.Status.FirstStart"),
        SettingsViewModel => Loc.Text("Footer.Status.Global"),
        ProjectViewModel project => Loc.Format("Footer.Status.Project", ("name", project.Item.Name)),
        ProjectsViewModel { Unavailable: true } => Loc.Text("Footer.Status.Unavailable"),
        ProjectsViewModel projects => Loc.Plural("Footer.Status.Projects", projects.ProjectCount),
        _ => Loc.Text("App.Title"),
    };

    public void RefreshStatus() => Raise(nameof(StatusText));

    public async Task InitializeAsync()
    {
        if (!Host.Available) return;
        try
        {
            var settings = await Client.SettingsAsync();
            Loc.Instance.SetLanguage(settings.Language ?? Loc.WindowsLanguage());
            if (!settings.FirstStartCompleted) ShowFirstStart();
            else await ShowProjectsPageAsync();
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

    public void ShowFirstStart()
    {
        NavigationEnabled = false;
        Page = new FirstStartViewModel(this);
    }

    public void ShowProjects() => _ = ShowProjectsPageAsync();

    Task ShowProjectsPageAsync()
    {
        NavigationEnabled = true;
        Page = Projects;
        return Projects.RefreshAsync();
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
            var opened = await Client.OpenProjectAsync(project.Id);
            Page = new ProjectViewModel(this, opened);
        }
        catch (HostApiException ex)
        {
            ShowError(ex);
        }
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
            case ProjectViewModel project: await project.RefreshAsync(); break;
        }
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
    }

    void OnHostEvent(HostEventDto item)
    {
        switch (item.Kind)
        {
            case HostEventKinds.ProjectsChanged:
                if (Page is ProjectsViewModel) _ = Projects.RefreshAsync();
                if (Page is ProjectViewModel project) _ = project.RefreshAsync();
                break;
            case HostEventKinds.LibraryChanged:
            case HostEventKinds.SettingsChanged:
                if (Page is ProjectsViewModel) _ = Projects.RefreshAsync();
                if (Page is SettingsViewModel) _ = Settings.RefreshAsync();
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
        }
    }
}
