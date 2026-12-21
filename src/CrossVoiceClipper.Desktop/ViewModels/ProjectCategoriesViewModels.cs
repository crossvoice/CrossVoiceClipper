using System.Collections.ObjectModel;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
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

/// <summary>A template a project without one, or whose template was deleted, can choose (33,
/// sheet case 1; D83).</summary>
/// <summary>A template card of the create dialog (32 B), of «Cambiar plantilla» (D82) and of the first start's step 3 (132 B).</summary>
public sealed class TemplateCardItem(TemplateSummaryDto dto, IReadOnlyList<string> names) : ObservableObject
{
    bool _chosen;
    public TemplateSummaryDto Dto { get; } = dto;
    public string Id => Dto.Id;
    public string Name => Dto.Name;
    public string TagText => Loc.Text(Dto.BuiltIn ? "Templates.Tag.BuiltIn" : "Templates.Tag.Mine");
    public PillKind TagKind => Dto.BuiltIn ? PillKind.Neutral : PillKind.Info;
    /// <summary>«18 categorías», and what a built-in template is for (N1).</summary>
    public string Meta => About(Dto) is { } about ? Loc.Plural("Templates.CategoryCount", Dto.CategoryCount) + " · " + about
        : Loc.Plural("Templates.CategoryCount", Dto.CategoryCount);
    /// <summary>The first categories, to recognize the template, then «+N».</summary>
    public IReadOnlyList<string> Preview { get; } = names.Count <= 8 ? names : [.. names.Take(7), "+" + (names.Count - 7)];
    public bool IsChosen { get => _chosen; set => Set(ref _chosen, value); }

    static string? About(TemplateSummaryDto t) => !t.BuiltIn ? null : t.Id switch
    {
        "game-communication" => Loc.Text("Templates.About.GameCommunication"),
        "squire-boy" => Loc.Text("Templates.About.SquireBoy"),
        _ => null,
    };
}

public sealed class TemplateChoice(TemplateSummaryDto dto)
{
    public TemplateSummaryDto Dto { get; } = dto;
    public string Name => Dto.Name;
    public override string ToString() => Name;
}

/// <summary>The «Ajustes del proyecto» tab (screen 33 B, D69): the template, which the project
/// follows as it is now and can change (D82, D83), the category switches and the audio override
/// (D14, D36).</summary>
public sealed class ProjectSettingsViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    readonly ProjectViewModel _project;
    ProjectCategoriesDto? _data;
    AudioOption? _audio;
    AudioOption? _composition;
    AudioOption? _level;
    TemplateChoice? _choice;
    string? _switchError;
    bool _loading;

    public ProjectSettingsViewModel(ShellViewModel shell, ProjectViewModel project) : base(followLanguage: true)
    {
        _shell = shell;
        _project = project;
        EnableAllCommand = new RelayCommand(async () => await EnableAllAsync(), () => HasTemplate && _data!.Template!.EnabledCount < _data.Template.CategoryCount);
        ChangeTemplateCommand = new RelayCommand(async () => await ChangeTemplateAsync(), () => HasTemplate);
        ChooseTemplateCommand = new RelayCommand(async () => await ChooseAsync(), () => ChosenTemplate is not null);
    }

    /// <summary>The project's categories in one list, in template order (D74).</summary>
    public ObservableCollection<CategorySwitchItem> Switches { get; } = [];
    public ObservableCollection<TemplateChoice> TemplateChoices { get; } = [];
    public ObservableCollection<AudioOption> AudioOptions { get; } = [];
    /// <summary>N2 (161 B): automatic composition follows Ajustes or is fixed for the project, like noise reduction.</summary>
    public ObservableCollection<AudioOption> CompositionOptions { get; } = [];
    /// <summary>D251 (180 A2): «Igualar el volumen de los clips» follows Ajustes or is fixed for the project, like noise reduction.</summary>
    public ObservableCollection<AudioOption> LevelOptions { get; } = [];
    public ICommand EnableAllCommand { get; }
    public ICommand ChangeTemplateCommand { get; }
    public ICommand ChooseTemplateCommand { get; }

    public bool Loaded => _data is not null;
    public bool HasTemplate => _data?.Template is { TemplateDeleted: false };
    /// <summary>No template yet (a project from before S2), or its template was deleted (D83).</summary>
    public bool NoTemplate => _data is not null && _data.Template is not { TemplateDeleted: false };
    public bool TemplateDeleted => _data?.Template?.TemplateDeleted == true;

    public string NoTemplateTitle => _data?.Template is { TemplateDeleted: true } t
        ? Loc.Format("Project.TemplateDeleted.Title", ("name", t.Name)) : Loc.Text("Project.NoTemplate.Title");
    public string NoTemplateText => TemplateDeleted ? Loc.Text("Project.TemplateDeleted.Text") : Loc.Text("Project.NoTemplate.Text");
    public string TemplateTitle => _data?.Template?.Name ?? "";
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

    public AudioOption? Composition
    {
        get => _composition;
        set
        {
            if (!Set(ref _composition, value) || value is null || _loading) return;
            _ = SetCompositionAsync(value.Value);
        }
    }

    public AudioOption? Level
    {
        get => _level;
        set
        {
            if (!Set(ref _level, value) || value is null || _loading) return;
            _ = SetLevelAsync(value.Value);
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
            if (NoTemplate) await LoadChoicesAsync();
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
        CompositionOptions.Clear();
        var composition = Loc.Text(data.CompositionDefault ? "Project.Composition.On" : "Project.Composition.Off");
        CompositionOptions.Add(new AudioOption(null, Loc.Format("Project.Composition.Global", ("state", composition))));
        CompositionOptions.Add(new AudioOption(true, Loc.Text("Project.Composition.ForceOn")));
        CompositionOptions.Add(new AudioOption(false, Loc.Text("Project.Composition.ForceOff")));
        Composition = CompositionOptions.First(o => o.Value == data.CompositionOverride);
        LevelOptions.Clear();
        var level = Loc.Text(data.LevelVolumeDefault ? "Project.Level.On" : "Project.Level.Off");
        LevelOptions.Add(new AudioOption(null, Loc.Format("Project.Level.Global", ("state", level))));
        LevelOptions.Add(new AudioOption(true, Loc.Text("Project.Level.ForceOn")));
        LevelOptions.Add(new AudioOption(false, Loc.Text("Project.Level.ForceOff")));
        Level = LevelOptions.First(o => o.Value == data.LevelVolumeOverride);
        _loading = false;
        Raise(string.Empty);
        CommandManager.InvalidateRequerySuggested();
    }

    async Task LoadChoicesAsync()
    {
        try
        {
            var templates = await _shell.Client.TemplatesAsync();
            var keep = ChosenTemplate?.Dto.Id ?? await _shell.Client.SuggestedTemplateAsync();
            TemplateChoices.Clear();
            foreach (var t in templates.Where(t => t.CategoryCount > 0)) TemplateChoices.Add(new TemplateChoice(t));
            ChosenTemplate = TemplateChoices.FirstOrDefault(c => c.Dto.Id == keep) ?? TemplateChoices.FirstOrDefault();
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

    async Task SetLevelAsync(bool? value)
    {
        try { Show(await _shell.Client.SetProjectLevelAsync(_project.Item.Id, value)); }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }

    async Task SetCompositionAsync(bool? value)
    {
        try
        {
            Show(await _shell.Client.SetProjectCompositionAsync(_project.Item.Id, value));
            // The Extracción tab shows the pass, or not, at once.
            _project.Extraction.RefreshSoon();
        }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }

    async Task ChooseAsync()
    {
        if (ChosenTemplate is null) return;
        try
        {
            Show(await _shell.Client.SetProjectTemplateAsync(_project.Item.Id, ChosenTemplate.Dto.Id));
            TemplateChoices.Clear();
            await _project.RefreshAsync();
        }
        catch (HostApiException ex) { _shell.ShowError(ex); }
    }

    /// <summary>«Cambiar plantilla» (D82): the template cards, then all the new template's
    /// categories on.</summary>
    async Task ChangeTemplateAsync()
    {
        if (_data?.Template is not { TemplateDeleted: false } current) return;
        var changed = await _shell.Dialogs.ChangeTemplateAsync(_shell, _project.Item.Id, _project.Item.Name, current);
        if (changed is null) return;
        Show(changed);
        await _project.RefreshAsync();
    }
}
