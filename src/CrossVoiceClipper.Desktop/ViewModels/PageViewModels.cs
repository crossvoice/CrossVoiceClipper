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

/// <summary>A language choice with its native name and flag, as in Overlay's selector.</summary>
public sealed class LanguageOption(string code, string name, string flag)
{
    public static readonly IReadOnlyList<LanguageOption> All = [new("es", "Español", "es"), new("en", "English", "gb")];

    public string Code { get; } = code;
    public string Name { get; } = name;
    public string Flag { get; } = flag;
    public ImageSource FlagImage => _image ??= LoadFlag(Flag);
    ImageSource? _image;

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

/// <summary>An open project (screen 17 B): banner, tabs in work order and an empty summary.</summary>
public sealed class ProjectViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    ProjectItem _item;

    public ProjectViewModel(ShellViewModel shell, ProjectDto project) : base(followLanguage: true)
    {
        _shell = shell;
        _item = new ProjectItem(project);
        BackCommand = new RelayCommand(shell.ShowProjects);
        RenameCommand = new RelayCommand(async () =>
        {
            var renamed = await shell.Dialogs.RenameProjectAsync(shell, Item.Dto);
            if (renamed is not null) Item = new ProjectItem(renamed);
        });
        DeleteCommand = new RelayCommand(async () =>
        {
            if (await shell.Dialogs.DeleteProjectAsync(shell, Item.Dto)) shell.ShowProjects();
        });
        OpenFolderCommand = new RelayCommand(() => shell.Dialogs.OpenFolder(Item.Dto.FolderPath));
    }

    protected override void OnLanguageChanged() => Item = new ProjectItem(Item.Dto);

    public ProjectItem Item
    {
        get => _item;
        private set
        {
            Set(ref _item, value);
            Raise(nameof(Meta));
            _shell.RefreshStatus();
        }
    }

    public string Meta => Loc.Format("Project.Meta", ("date", Display.Day(Item.Dto.CreatedUtc)), ("folder", Item.Folder), ("size", Item.Size));

    public ICommand BackCommand { get; }
    public ICommand RenameCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand OpenFolderCommand { get; }

    public async Task RefreshAsync()
    {
        try
        {
            Item = new ProjectItem(await _shell.Client.ProjectAsync(Item.Id));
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

/// <summary>Global settings (screen 15 B): language, library and help.</summary>
public sealed class SettingsViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    LibraryDto? _library;
    LanguageOption? _language;
    int _errorsToday;
    bool _applying;

    public SettingsViewModel(ShellViewModel shell) : base(followLanguage: true)
    {
        _shell = shell;
        ChangeLibraryCommand = new RelayCommand(async () => { await shell.Dialogs.ChangeLibraryAsync(shell); await RefreshAsync(); });
        OpenLibraryCommand = new RelayCommand(() => shell.Dialogs.OpenFolder(Library?.Root));
        OpenDiagnosticsCommand = shell.ShowDiagnosticsCommand;
        OpenLicensesCommand = new RelayCommand(() => shell.Dialogs.OpenFile(Path.Combine(AppContext.BaseDirectory, "THIRD-PARTY-NOTICES.txt")));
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
            Error = Display.ErrorTitle(ex.Code) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        }
        finally
        {
            _busy = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }
}
