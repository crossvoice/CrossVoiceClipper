using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>One project row and its side detail (screen 01 B with S0's empty projects).</summary>
public sealed class ProjectItem(ProjectDto dto, CoverImages? covers = null) : ObservableObject
{
    public ProjectDto Dto { get; } = dto;
    public Guid Id => Dto.Id;
    public string Name => Dto.Name;
    public string Initials => Display.Initials(Dto.Name);
    // From the name, like the preview in the create dialog, so the color never jumps.
    public Brush CoverBrush => Display.CoverBrush(Dto.Name);
    /// <summary>D254 (183 A): the project's image, in place of its initials once it is read.</summary>
    public ImageSource? CoverImage => covers?.Of(Dto, () => Raise(nameof(CoverImage)));
    public bool IsProblem => Dto.ProblemCode is not null;
    public string Subtitle => IsProblem ? Display.ErrorTitle(Dto.ProblemCode!)
        : Dto.SourceCount > 0 ? Loc.Plural("Project.Sources.Count", Dto.SourceCount) : Loc.Text("Projects.EmptyProject");
    public string StateText => IsProblem ? Loc.Text("Projects.State.Problem")
        : Dto.SourceCount > 0 ? Loc.Plural("Project.Sources.Count", Dto.SourceCount) : Loc.Text("Projects.State.Empty");
    public PillKind StateKind => IsProblem ? PillKind.Err : Dto.SourceCount > 0 ? PillKind.Info : PillKind.Neutral;
    public string Sources => Dto.SourceCount.ToString("N0", Loc.Instance.Culture);
    // S7: the project's characters.
    public string Voices => Dto.VoiceCount.ToString("N0", Loc.Instance.Culture);
    public string Clips => Dto.ClipCount.ToString("N0", Loc.Instance.Culture);
    // S5: pending clips wait in the Library, where they are reviewed (D106).
    public string Review => Dto.PendingCount > 0 ? Dto.PendingCount.ToString("N0", Loc.Instance.Culture) : "—";
    /// <summary>V3 (243): the figures in words, under the name and its sources when the table is a list of rows.</summary>
    public string Figures => string.Join(" · ", new[]
    {
        Loc.Plural("Projects.Row.Voices", Dto.VoiceCount), Loc.Plural("Projects.Row.Clips", Dto.ClipCount),
        Dto.PendingCount > 0 ? Loc.Plural("Projects.Row.Review", Dto.PendingCount) : null,
    }.OfType<string>());
    public string Activity => Display.Relative(Dto.OpenedUtc ?? Dto.CreatedUtc);
    public string Created => Display.DateAndTime(Dto.CreatedUtc);
    public string Opened => Dto.OpenedUtc is { } opened ? Display.DateAndTime(opened) : Loc.Text("Detail.NeverOpened");
    public string Size => Display.Bytes(Dto.SizeBytes);
    public string Folder => Loc.Format("Common.LibraryFolder", ("folder", Dto.FolderName));
    public bool HasTemplate => Dto.Template is { TemplateDeleted: false };
    public string TemplateText => Dto.Template is { TemplateDeleted: false } t ? t.Name : Loc.Text("Detail.NoTemplate");
    public string CategoriesText => Dto.Template is { TemplateDeleted: false } t ? Loc.Format("Project.Categories.Enabled", ("on", t.EnabledCount), ("total", t.CategoryCount)) : "—";
    public string ProblemHelp => IsProblem ? Display.ErrorHelp(Dto.ProblemCode!, new Dictionary<string, string> { ["name"] = Dto.FolderName }) : "";
    /// <summary>D153: without the side panel, a project that cannot be read says why on its row.</summary>
    public string? ProblemTooltip => IsProblem ? ProblemHelp : null;
}

public sealed class ProjectsViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    IReadOnlyList<ProjectDto> _all = [];
    LibraryDto? _library;
    ProjectItem? _selected;
    string _search = "";
    string _newName = "";
    TemplateChoice? _newTemplate;
    string? _inlineError;
    bool _loaded;

    public ProjectsViewModel(ShellViewModel shell) : base(followLanguage: true)
    {
        _shell = shell;
        CreateCommand = new RelayCommand(async () => await CreateAsync());
        CreateInlineCommand = new RelayCommand(async () => await CreateInlineAsync());
        // M2 (179 A with B): the row's menu shows «Abrir» and «Renombrar» greyed for a project that cannot be read.
        OpenCommand = new RelayCommand(async p => { if (Target(p) is { IsProblem: false } item) await _shell.OpenProjectAsync(item.Dto); }, p => Target(p) is { IsProblem: false });
        RenameCommand = new RelayCommand(async p => { if (Target(p) is { IsProblem: false } item) await RenameAsync(item); }, p => Target(p) is { IsProblem: false });
        EditCoverCommand = new RelayCommand(async p => { if (Target(p) is { IsProblem: false } item) await EditCoverAsync(item); }, p => Target(p) is { IsProblem: false });
        DuplicateCommand = new RelayCommand(async p => { if (Target(p) is { IsProblem: false } item) await DuplicateAsync(item); }, p => Target(p) is { IsProblem: false });
        DeleteCommand = new RelayCommand(async p => { if (Target(p) is { } item) await DeleteAsync(item); });
        OpenFolderCommand = new RelayCommand(p => _shell.Dialogs.OpenFolder(p as string ?? Library?.Root));
        RetryCommand = new RelayCommand(async () => await RefreshAsync());
        DismissRecoveryCommand = new RelayCommand(async () =>
        {
            try { Library = await _shell.Client.DismissLibraryRecoveryAsync(); }
            catch (HostApiException ex) { _shell.ShowError(ex); }
        });
        ChooseOtherFolderCommand = new RelayCommand(async () => { await _shell.Dialogs.ChangeLibraryAsync(_shell); await RefreshAsync(); });
    }

    public ObservableCollection<ProjectItem> Items { get; } = [];
    /// <summary>The templates the first project can start from (32 C).</summary>
    public ObservableCollection<TemplateChoice> TemplateChoices { get; } = [];

    public TemplateChoice? NewTemplate
    {
        get => _newTemplate;
        set => Set(ref _newTemplate, value);
    }

    string? _preferredTemplate;

    /// <summary>The template the first project's list chooses at its next load (131 A, N1).</summary>
    public void PreferTemplate(string? id) => _preferredTemplate = id;

    /// <summary>«Ver las plantillas en Categorías» (133 A, N1): Categories with the chosen template.</summary>
    public ICommand ShowTemplatesCommand => new RelayCommand(() => _shell.ShowCategories(NewTemplate?.Dto.Id));

    public ICommand CreateCommand { get; }
    public ICommand CreateInlineCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand RenameCommand { get; }
    /// <summary>«Editar portada…» (183 A, D254).</summary>
    public ICommand EditCoverCommand { get; }
    /// <summary>«Duplicar…» (185 A, D253).</summary>
    public ICommand DuplicateCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand OpenFolderCommand { get; }
    public ICommand RetryCommand { get; }
    public ICommand ChooseOtherFolderCommand { get; }
    public ICommand ShowDiagnosticsCommand => _shell.ShowDiagnosticsCommand;
    public ICommand DismissRecoveryCommand { get; }

    /// <summary>S9 (sheet 93 cases 1 and 2): a library move a closed Clipper interrupted, put right at this start.</summary>
    public bool HasRecovery => Library?.Recovery is not null;
    public bool RecoveryUndone => Library?.Recovery?.Kind == LibraryRecoveryDto.Undone;
    public string RecoveryTitle => Loc.Text(RecoveryUndone ? "Projects.Recovery.Undone.Title" : "Projects.Recovery.Finished.Title");
    public string RecoveryMessage => Library?.Recovery is not { } r ? "" : !RecoveryUndone
        ? Loc.Format("Projects.Recovery.Finished.Text", ("from", r.From), ("to", r.To))
        : r.Projects == 0
            ? Loc.Format("Projects.Recovery.Undone.None", ("from", r.From), ("to", r.To))
            : Loc.Plural("Projects.Recovery.Undone.Text", r.Projects, ("from", r.From), ("to", r.To));
    /// <summary>The models' download, for the note that projects can be created meanwhile (22 B2).</summary>
    public ModelsState Models => _shell.Models;

    public LibraryDto? Library
    {
        get => _library;
        private set
        {
            Set(ref _library, value);
            Raise(string.Empty);
        }
    }

    public ProjectItem? Selected
    {
        get => _selected;
        set => Set(ref _selected, value);
    }

    public string Search
    {
        get => _search;
        set { if (Set(ref _search, value)) Rebuild(); }
    }

    public string NewName
    {
        get => _newName;
        set { if (Set(ref _newName, value)) InlineError = null; }
    }

    public string? InlineError
    {
        get => _inlineError;
        private set { Set(ref _inlineError, value); Raise(nameof(InlineInvalid)); }
    }

    public bool InlineInvalid => InlineError is not null;

    public int ProjectCount => _all.Count;
    public bool Unavailable => _loaded && Library is { Configured: true, Available: false };
    public bool Empty => _loaded && !Unavailable && _all.Count == 0;
    public bool HasProjects => _loaded && !Unavailable && _all.Count > 0;
    public bool NoMatches => HasProjects && Items.Count == 0;
    public string CountText => Loc.Plural("Projects.Count", _all.Count);
    public string NoMatchesText => Loc.Format("Projects.NoMatches", ("text", Search));

    public string UnavailableTitle => Display.ErrorTitle(ErrorCodes.LibraryRootUnavailable);
    public string UnavailableMessage => Display.ErrorHelp(ErrorCodes.LibraryRootUnavailable, new Dictionary<string, string> { ["path"] = Library?.Root ?? "" });

    public string LibraryPath => Library?.Root ?? "";
    public string LibraryProjects => (Library?.ProjectCount ?? 0).ToString("N0", Loc.Instance.Culture);
    public string LibraryUsed => Display.Bytes(Library?.UsedBytes ?? 0);
    public string DriveLabel => Loc.Format("Projects.Library.Drive", ("drive", Library?.DriveName ?? ""));
    public string DriveFree => Loc.Format("Common.Free", ("size", Display.Bytes(Library?.FreeBytes)));
    public double DiskUsedPercent => Library is { TotalBytes: > 0 } l && l.FreeBytes is long free ? 100.0 * (l.TotalBytes.Value - free) / l.TotalBytes.Value : 0;
    public string DiskUsedText => Loc.Format("Projects.Library.DiskUsed", ("percent", Math.Round(DiskUsedPercent).ToString("N0", Loc.Instance.Culture)));

    ProjectItem? Target(object? parameter) => parameter as ProjectItem ?? Selected;

    public async Task RefreshAsync(Guid? select = null)
    {
        try
        {
            var library = await _shell.Client.LibraryAsync();
            _all = library.Available ? await _shell.Client.ProjectsAsync() : [];
            _loaded = true;
            Library = library;
            Rebuild(select ?? Selected?.Id);
            if (_all.Count == 0 && library.Available) await LoadTemplateChoicesAsync();
        }
        catch (HostApiException ex)
        {
            if (ex.Code == ErrorCodes.LibraryRootUnavailable)
            {
                _all = [];
                _loaded = true;
                Library = await SafeLibraryAsync();
                Rebuild();
            }
            else _shell.ShowError(ex);
        }
        _shell.RefreshStatus();
    }

    async Task LoadTemplateChoicesAsync()
    {
        try
        {
            var templates = await _shell.Client.TemplatesAsync();
            var suggested = await _shell.Client.SuggestedTemplateAsync();
            var keep = _preferredTemplate ?? NewTemplate?.Dto.Id ?? suggested;
            _preferredTemplate = null;
            TemplateChoices.Clear();
            foreach (var t in templates.Where(t => t.CategoryCount > 0)) TemplateChoices.Add(new TemplateChoice(t));
            NewTemplate = TemplateChoices.FirstOrDefault(c => c.Dto.Id == keep) ?? TemplateChoices.FirstOrDefault();
        }
        catch (HostApiException) { }
    }

    async Task<LibraryDto?> SafeLibraryAsync()
    {
        try { return await _shell.Client.LibraryAsync(); }
        catch (HostApiException) { return Library; }
    }

    protected override void OnLanguageChanged() => Rebuild();

    void Rebuild() => Rebuild(Selected?.Id);

    void Rebuild(Guid? select)
    {
        Items.Clear();
        // Most recent activity first, as the «Activity» column reads.
        foreach (var project in _all
                     .Where(p => Search.Length == 0 || p.Name.Contains(Search.Trim(), StringComparison.CurrentCultureIgnoreCase))
                     .OrderByDescending(p => p.OpenedUtc ?? p.CreatedUtc))
            Items.Add(new ProjectItem(project, _shell.Covers));
        Selected = Items.FirstOrDefault(i => i.Id == select) ?? Items.FirstOrDefault();
        Raise(string.Empty);
    }

    async Task CreateAsync()
    {
        var created = await _shell.Dialogs.CreateProjectAsync(_shell);
        if (created is not null) await RefreshAsync(created.Id);
    }

    async Task CreateInlineAsync()
    {
        try
        {
            var created = await _shell.Client.CreateProjectAsync(NewName, NewTemplate?.Dto.Id);
            NewName = "";
            await RefreshAsync(created.Id);
        }
        catch (HostApiException ex) when (ex.Code is not ErrorCodes.HostUnreachable)
        {
            InlineError = Display.ErrorHelp(ex.Code, ex.Error.Args);
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
        }
    }

    async Task RenameAsync(ProjectItem item)
    {
        var renamed = await _shell.Dialogs.RenameProjectAsync(_shell, item.Dto);
        if (renamed is not null) await RefreshAsync(renamed.Id);
    }

    async Task EditCoverAsync(ProjectItem item)
    {
        var changed = await _shell.Dialogs.EditCoverAsync(_shell, item.Dto);
        if (changed is not null) await RefreshAsync(changed.Id);
    }

    async Task DuplicateAsync(ProjectItem item)
    {
        var (copy, open) = await _shell.Dialogs.DuplicateProjectAsync(_shell, item.Dto, open: false);
        if (copy is null) return;
        await RefreshAsync(copy.Id);
        if (open) await _shell.OpenCopyAsync(copy);
    }

    async Task DeleteAsync(ProjectItem item)
    {
        if (await _shell.Dialogs.DeleteProjectAsync(_shell, item.Dto)) await RefreshAsync();
    }
}
