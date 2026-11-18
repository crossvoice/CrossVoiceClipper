using System.Collections.ObjectModel;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>A category's switch in a project (33 B).</summary>
public sealed class CategorySwitchItem(ProjectSettingsViewModel owner, ProjectCategoryDto dto) : ObservableObject
{
    bool _enabled = dto.Enabled;
    public CategoryDto Category { get; } = dto.Category;
    public string Id => Category.Id;
    public string Name => Category.Name;
    public string Suffix => CategoryDisplay.KindSuffix(Category);
    public string Tooltip => CategoryDisplay.Tooltip(Category);

    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (_enabled == value) return;
            _enabled = value;
            Raise();
            _ = owner.SwitchAsync(this, value);
        }
    }

    /// <summary>Puts the switch back without calling the Host, after a refused change.</summary>
    public void Revert(bool value)
    {
        _enabled = value;
        Raise(nameof(Enabled));
    }
}

/// <summary>One choice of the project's noise reduction (D14): as in Settings, on or off.</summary>
public sealed class AudioOption(bool? value, string label)
{
    public bool? Value { get; } = value;
    public string Label { get; } = label;
    public override string ToString() => Label;
}

/// <summary>A template a project without one can choose (33, sheet case 1).</summary>
public sealed class TemplateChoice(TemplateSummaryDto dto)
{
    public TemplateSummaryDto Dto { get; } = dto;
    public string Name => Dto.Name;
    public override string ToString() => Name;
}

/// <summary>The «Ajustes del proyecto» tab (screen 33 B, D69): the template and its version,
/// the category switches and the audio override (D14, D21, D36).</summary>
public sealed class ProjectSettingsViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    readonly ProjectViewModel _project;
    ProjectCategoriesDto? _data;
    AudioOption? _audio;
    TemplateChoice? _choice;
    string? _switchError;
    bool _loading;

    public ProjectSettingsViewModel(ShellViewModel shell, ProjectViewModel project) : base(followLanguage: true)
    {
        _shell = shell;
        _project = project;
        EnableAllCommand = new RelayCommand(async () => await EnableAllAsync(), () => _data?.Template is not null && _data.Template.EnabledCount < _data.Template.CategoryCount);
        UpdateCommand = new RelayCommand(async () => await OpenUpdateAsync(), () => _data?.Template?.UpdateAvailable == true);
        ChooseTemplateCommand = new RelayCommand(async () => await ChooseAsync(), () => ChosenTemplate is not null);
    }

    /// <summary>The project's categories in one list, in template order (D74).</summary>
    public ObservableCollection<CategorySwitchItem> Switches { get; } = [];
    public ObservableCollection<TemplateChoice> TemplateChoices { get; } = [];
    public ObservableCollection<AudioOption> AudioOptions { get; } = [];
    public ICommand EnableAllCommand { get; }
    public ICommand UpdateCommand { get; }
    public ICommand ChooseTemplateCommand { get; }

    public bool Loaded => _data is not null;
    public bool HasTemplate => _data?.Template is not null;
    public bool NoTemplate => _data is not null && _data.Template is null;
    public bool UpdateAvailable => _data?.Template?.UpdateAvailable == true;
    public bool UpToDate => _data?.Template is { UpdateAvailable: false, TemplateDeleted: false };
    public bool TemplateDeleted => _data?.Template?.TemplateDeleted == true;

    public string TemplateTitle => _data?.Template is { } t ? Loc.Format("Project.Template.Title", ("name", t.Name), ("version", t.Version)) : "";
    public string TemplateNote => _data?.Template switch
    {
        { TemplateDeleted: true } t => Loc.Format("Project.Template.Deleted", ("count", t.CategoryCount), ("version", t.Version)),
        not null => Loc.Text("Project.Template.Note"),
        _ => "",
    };
    public string UpdateText => _data?.Template?.LatestVersion is int latest ? Loc.Format("Project.Template.UpdateAvailable", ("version", latest)) : "";
    public string EnabledText => _data?.Template is { } t ? Loc.Format("Project.Categories.Enabled", ("on", t.EnabledCount), ("total", t.CategoryCount)) : "";

    public string? SwitchError
    {
        get => _switchError;
        private set { Set(ref _switchError, value); Raise(nameof(HasSwitchError)); }
    }

    public bool HasSwitchError => SwitchError is not null;

    public TemplateChoice? ChosenTemplate
    {
        get => _choice;
        set { Set(ref _choice, value); CommandManager.InvalidateRequerySuggested(); }
    }

    public AudioOption? Audio
    {
        get => _audio;
        set
        {
            if (!Set(ref _audio, value) || value is null || _loading) return;
            _ = SetAudioAsync(value.Value);
        }
    }

    protected override void OnLanguageChanged()
    {
        if (_data is not null) Show(_data);
        Raise(string.Empty);
    }

    public async Task RefreshAsync()
    {
        try
        {
            Show(await _shell.Client.ProjectCategoriesAsync(_project.Item.Id));
            if (NoTemplate && TemplateChoices.Count == 0) await LoadChoicesAsync();
        }
        catch (HostApiException ex) when (ex.Code is ErrorCodes.ProjectNotFound or ErrorCodes.LibraryRootUnavailable) { }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }

    void Show(ProjectCategoriesDto data)
    {
        _loading = true;
        _data = data;
        Switches.Clear();
        foreach (var category in data.Categories) Switches.Add(new CategorySwitchItem(this, category));
        AudioOptions.Clear();
        var global = Loc.Text(data.NoiseReductionDefault ? "Project.Audio.On" : "Project.Audio.Off");
        AudioOptions.Add(new AudioOption(null, Loc.Format("Project.Audio.Global", ("state", global))));
        AudioOptions.Add(new AudioOption(true, Loc.Text("Project.Audio.ForceOn")));
        AudioOptions.Add(new AudioOption(false, Loc.Text("Project.Audio.ForceOff")));
        Audio = AudioOptions.First(o => o.Value == data.NoiseReductionOverride);
        _loading = false;
        Raise(string.Empty);
        CommandManager.InvalidateRequerySuggested();
    }

    async Task LoadChoicesAsync()
    {
        try
        {
            var templates = await _shell.Client.TemplatesAsync();
            var suggested = await _shell.Client.SuggestedTemplateAsync();
            TemplateChoices.Clear();
            foreach (var t in templates.Where(t => t.LatestVersion is not null)) TemplateChoices.Add(new TemplateChoice(t));
            ChosenTemplate = TemplateChoices.FirstOrDefault(c => c.Dto.Id == suggested) ?? TemplateChoices.FirstOrDefault();
        }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }

    public async Task SwitchAsync(CategorySwitchItem item, bool enabled)
    {
        SwitchError = null;
        try
        {
            Show(await _shell.Client.SetCategoryEnabledAsync(_project.Item.Id, item.Id, enabled));
        }
        catch (HostApiException ex) when (ex.Code == ErrorCodes.ProjectLastCategory)
        {
            item.Revert(!enabled);
            SwitchError = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        }
        catch (HostApiException ex)
        {
            item.Revert(!enabled);
            _shell.ShowError(ex);
        }
    }

    async Task EnableAllAsync()
    {
        SwitchError = null;
        try { Show(await _shell.Client.EnableAllCategoriesAsync(_project.Item.Id)); }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }

    async Task SetAudioAsync(bool? value)
    {
        try { Show(await _shell.Client.SetProjectAudioAsync(_project.Item.Id, value)); }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }

    async Task ChooseAsync()
    {
        if (ChosenTemplate is null) return;
        try
        {
            Show(await _shell.Client.ChooseProjectTemplateAsync(_project.Item.Id, ChosenTemplate.Dto.Id));
            await _project.RefreshAsync();
        }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }

    async Task OpenUpdateAsync()
    {
        try { _shell.ShowTemplateUpdate(_project, await _shell.Client.PreviewTemplateUpdateAsync(_project.Item.Id)); }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }
}

/// <summary>One row of the version comparison (34 B).</summary>
public sealed class UpdateRow : ObservableObject
{
    bool _enable = true;
    public required string Mark { get; init; }
    public required string BeforeTitle { get; init; }
    public string BeforeText { get; init; } = "";
    public required string AfterTitle { get; init; }
    public string AfterText { get; init; } = "";
    public string Effect { get; init; } = "";
    public string? AddedId { get; init; }
    public bool HasCheck => AddedId is not null;
    public bool HasEffect => !HasCheck;
    public bool BeforeMuted { get; init; }
    public bool AfterMuted { get; init; }
    public bool HasBeforeText => BeforeText.Length > 0;
    public bool HasAfterText => AfterText.Length > 0;
    public bool Enable { get => _enable; set => Set(ref _enable, value); }
}

/// <summary>The template update of a project (screen 34 B, D69): the two versions side by side
/// with the effect of each change, and which new categories to switch on. Nothing changes until
/// the user updates (D21).</summary>
public sealed class TemplateUpdateViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    readonly ProjectViewModel _project;
    readonly TemplateUpdatePreviewDto _preview;
    string? _error;
    bool _busy;

    public TemplateUpdateViewModel(ShellViewModel shell, ProjectViewModel project, TemplateUpdatePreviewDto preview) : base(followLanguage: true)
    {
        _shell = shell;
        _project = project;
        _preview = preview;
        BackCommand = new RelayCommand(() => shell.ReturnToProject(project));
        ApplyCommand = new RelayCommand(async () => await ApplyAsync(), () => !_busy);
        Build();
    }

    public ObservableCollection<UpdateRow> Rows { get; } = [];
    public ICommand BackCommand { get; }
    public ICommand ApplyCommand { get; }
    public string ProjectName => _project.Item.Name;
    public string BackText => Loc.Format("Update.Back", ("name", ProjectName));
    public string Title => Loc.Format("Update.Title", ("name", _preview.TemplateName), ("from", _preview.FromVersion), ("to", _preview.ToVersion));
    public string ApplyText => Loc.Format("Update.Apply", ("version", _preview.ToVersion));
    public string FromHeader => Loc.Format("Update.Column.From", ("version", _preview.FromVersion));
    public string ToHeader => Loc.Format("Update.Column.To", ("version", _preview.ToVersion));
    public string EffectHeader => Loc.Format("Update.Column.Effect", ("name", ProjectName));
    public string UnchangedText => Loc.Plural("Update.Unchanged", _preview.UnchangedCount);

    public string? Error
    {
        get => _error;
        private set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => Error is not null;

    protected override void OnLanguageChanged()
    {
        var enabled = Rows.Where(r => r.AddedId is not null).ToDictionary(r => r.AddedId!, r => r.Enable);
        Build(enabled);
        Raise(string.Empty);
    }

    void Build(IReadOnlyDictionary<string, bool>? enabled = null)
    {
        Rows.Clear();
        foreach (var change in _preview.Changes) Rows.Add(Row(change, enabled));
    }

    static string Head(CategoryDto category) => category.Name;

    static UpdateRow Row(CategoryChangeDto change, IReadOnlyDictionary<string, bool>? enabled)
    {
        switch (change.Change)
        {
            case CategoryChanges.Added:
                return new UpdateRow
                {
                    Mark = "add", BeforeTitle = "—", BeforeMuted = true, AfterTitle = Head(change.After!), AfterText = CategoryDisplay.Text(change.After!).Definition,
                    AddedId = change.CategoryId, Enable = enabled?.GetValueOrDefault(change.CategoryId, true) ?? true,
                };
            case CategoryChanges.Removed:
                return new UpdateRow
                {
                    Mark = "del", BeforeTitle = Head(change.Before!),
                    BeforeText = Loc.Text(change.EnabledBefore == false ? "Update.WasOff" : "Update.WasOn"),
                    AfterTitle = Loc.Text("Update.Removed"), AfterMuted = true, Effect = Loc.Text("Update.Effect.Removed"),
                };
            default:
                var before = change.Before!;
                var after = change.After!;
                var effects = new List<string>();
                if (change.NameChanged) effects.Add(Loc.Text("Update.Effect.Renamed"));
                if (change.TextChanged) effects.Add(Loc.Text("Update.Effect.Redefined"));
                if (change.KindChanged) effects.Add(Loc.Format("Update.Effect.Kind", ("from", CategoryDisplay.KindName(before.Kind)), ("to", CategoryDisplay.KindName(after.Kind))));
                return new UpdateRow
                {
                    Mark = change.NameChanged ? "ren" : "mod",
                    BeforeTitle = before.Name, BeforeText = change.TextChanged ? CategoryDisplay.Text(before).Definition : "",
                    AfterTitle = after.Name, AfterText = change.TextChanged ? CategoryDisplay.Text(after).Definition : "",
                    Effect = string.Join(" ", effects),
                };
        }
    }

    async Task ApplyAsync()
    {
        _busy = true;
        Error = null;
        try
        {
            var enable = Rows.Where(r => r.AddedId is not null && r.Enable).Select(r => r.AddedId!).ToList();
            await _shell.Client.ApplyTemplateUpdateAsync(_project.Item.Id, new TemplateUpdateRequest(_preview.ToVersion, enable));
            _shell.ReturnToProject(_project);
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
