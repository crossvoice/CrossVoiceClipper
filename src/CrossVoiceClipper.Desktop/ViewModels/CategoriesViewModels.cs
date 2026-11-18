using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>How categories read in the interface: the text in the interface language (or the
/// user's own), the kind suffix of the chips and the names of the special sounds.</summary>
public static class CategoryDisplay
{
    /// <summary>Lower case without accents, for searching names and labels.</summary>
    public static string Fold(string text)
    {
        var decomposed = text.Normalize(System.Text.NormalizationForm.FormD);
        return new string(decomposed.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray())
            .ToLowerInvariant();
    }

    public static CategoryTextDto Text(CategoryDto category) =>
        category.Texts.TryGetValue(Loc.Instance.Language, out var text) ? text
        : category.Texts.TryGetValue(CategoryTexts.Own, out var own) ? own
        : category.Texts.Values.FirstOrDefault() ?? new CategoryTextDto("", [], "");

    /// <summary>« · sonido» or « · frase o sonido» after a chip's name (31 A, 33 B).</summary>
    public static string KindSuffix(CategoryDto category) => category.Kind switch
    {
        CategoryKinds.Sound => Loc.Text("Category.Suffix.Sound"),
        CategoryKinds.SpeechOrSound => Loc.Text("Category.Suffix.SpeechOrSound"),
        _ => "",
    };

    public static string SoundName(string group) => group switch
    {
        SoundGroups.Laughter => Loc.Text("Category.Sound.Laughter"),
        SoundGroups.Screams => Loc.Text("Category.Sound.Screams"),
        SoundGroups.CryingWhimpering => Loc.Text("Category.Sound.Crying"),
        _ => Loc.Text("Category.Sound.Sighs"),
    };

    public static string KindName(string kind) => kind switch
    {
        CategoryKinds.Sound => Loc.Text("Category.Kind.Sound"),
        CategoryKinds.SpeechOrSound => Loc.Text("Category.Kind.SpeechOrSound"),
        _ => Loc.Text("Category.Kind.Speech"),
    };

    /// <summary>The tooltip of a category: its kind, then what it looks for.</summary>
    public static string Tooltip(CategoryDto category) => KindName(category.Kind) + "\n" + Text(category).Definition;
}

/// <summary>One template in the list of the Categories page.</summary>
public sealed class TemplateListItem(TemplateSummaryDto dto)
{
    public TemplateSummaryDto Dto { get; } = dto;
    public string Id => Dto.Id;
    public string Name => Dto.Name;
    public bool IsBuiltIn => Dto.BuiltIn;
    public bool IsMine => !Dto.BuiltIn;
    public bool HasDraft => Dto.HasDraft;
    public string Meta
    {
        get
        {
            var categories = Loc.Plural("Templates.CategoryCount", Dto.CategoryCount);
            if (Dto.LatestVersion is not int version) return Loc.Format("Templates.Meta.Unpublished", ("categories", categories));
            var projects = Dto.ProjectCount == 0 ? Loc.Text("Templates.Meta.NoProjects")
                : Dto.ProjectsBehind == 0 ? Loc.Plural("Templates.Meta.Projects", Dto.ProjectCount)
                : Loc.Plural("Templates.Meta.ProjectsBehind", Dto.ProjectCount, ("behind", Dto.ProjectsBehind));
            return Loc.Format("Templates.Meta", ("version", version), ("categories", categories), ("projects", projects));
        }
    }
}

/// <summary>A category chip of the selected template, with its draft mark.</summary>
public sealed class CategoryChipItem(CategoryDto category, string? mark) : ObservableObject
{
    bool _selected;
    public CategoryDto Category { get; } = category;
    public string Id => Category.Id;
    public string Name => Category.Name;
    public string Suffix => CategoryDisplay.KindSuffix(Category);
    public bool HasSuffix => Suffix.Length > 0;
    /// <summary>«added», «changed» or «removed» in the draft, or null.</summary>
    public string? Mark { get; } = mark;
    public bool IsRemoved => Mark == CategoryChanges.Removed;
    public string Tooltip => CategoryDisplay.Tooltip(Category);
    public bool IsSelected { get => _selected; set => Set(ref _selected, value); }
}

/// <summary>The Categories page (screen 31 A): templates, the selected template's categories as
/// one list of chips with the draft's marks, and the selected category's editor (D73, D74). Every
/// template is edited; built-in ones are not renamed or deleted (D72).</summary>
public sealed class CategoriesPageViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    TemplateListItem? _selected;
    TemplateDetailDto? _detail;
    CategoryChipItem? _selectedChip;
    CategoryEditorViewModel? _editor;
    string? _error;
    bool _refreshing;

    public CategoriesPageViewModel(ShellViewModel shell) : base(followLanguage: true)
    {
        _shell = shell;
        NewTemplateCommand = new RelayCommand(async () => await NewTemplateAsync(null));
        DuplicateCommand = new RelayCommand(async () => { if (Selected is { } t) await NewTemplateAsync(t.Dto); }, () => Selected is { Dto.LatestVersion: not null });
        RenameCommand = new RelayCommand(async () => await RenameAsync(), () => CanManage);
        DeleteCommand = new RelayCommand(async () => await DeleteAsync(), () => CanManage);
        RemoveChipCommand = new RelayCommand(async p => { if (p is CategoryChipItem chip) await RemoveChipAsync(chip); }, _ => CanEdit);
        AcceptBuiltInCommand = new RelayCommand(async () => await BuiltInChoiceAsync(accept: true));
        KeepBuiltInCommand = new RelayCommand(async () => await BuiltInChoiceAsync(accept: false));
        AddCategoryCommand = new RelayCommand(async () => await AddCategoryAsync(), () => CanEdit);
        PublishCommand = new RelayCommand(async () => await PublishAsync(), () => CanEdit && ChangeCount > 0);
        DiscardCommand = new RelayCommand(async () => await DiscardAsync(), () => CanEdit && ChangeCount > 0);
        SelectChipCommand = new RelayCommand(p => { if (p is CategoryChipItem chip) SelectedChip = chip; });
        ClearCategoryQueryCommand = new RelayCommand(() => CategoryQuery = "");
    }

    public ShellViewModel Shell => _shell;
    public ObservableCollection<TemplateListItem> Templates { get; } = [];
    /// <summary>The template's categories in one list, in template order (D74).</summary>
    public ObservableCollection<CategoryChipItem> Chips { get; } = [];

    public ICommand NewTemplateCommand { get; }
    public ICommand DuplicateCommand { get; }
    public ICommand RenameCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand AddCategoryCommand { get; }
    public ICommand PublishCommand { get; }
    public ICommand DiscardCommand { get; }
    public ICommand SelectChipCommand { get; }
    /// <summary>The «x» of a chip: removes the category from the draft (D73).</summary>
    public ICommand RemoveChipCommand { get; }
    public ICommand AcceptBuiltInCommand { get; }
    public ICommand KeepBuiltInCommand { get; }
    public ICommand ClearCategoryQueryCommand { get; }

    // ------------------------------------------------------------------ category search (D73)

    List<CategoryChipItem> _chips = [];
    string _categoryQuery = "";

    /// <summary>Filters the chips by name, as the prototype's «Buscar categoría…».</summary>
    public string CategoryQuery
    {
        get => _categoryQuery;
        set
        {
            if (!Set(ref _categoryQuery, value ?? "")) return;
            RebuildChips();
            Raise(nameof(HasCategoryQuery));
            Raise(nameof(CategoryCountText));
            Raise(nameof(NoCategoryMatch));
        }
    }

    public bool HasCategoryQuery => CategoryQuery.Trim().Length > 0;
    int ShownCount => Chips.Count(c => !c.IsRemoved);
    public bool NoCategoryMatch => HasCategoryQuery && Chips.Count == 0;

    /// <summary>«24 categorías», or «3 de 24» while searching.</summary>
    public string CategoryCountText
    {
        get
        {
            var total = Detail?.Categories.Count ?? 0;
            return HasCategoryQuery ? Loc.Format("Templates.Categories.Filtered", ("shown", ShownCount), ("count", total))
                : Loc.Plural("Templates.Categories.Count", total);
        }
    }

    void RebuildChips()
    {
        Chips.Clear();
        var query = CategoryDisplay.Fold(CategoryQuery.Trim());
        foreach (var chip in _chips.Where(c => query.Length == 0 || CategoryDisplay.Fold(c.Name).Contains(query))) Chips.Add(chip);
    }

    /// <summary>The prototype's category suggestions (D73), loaded once.</summary>
    public CategorySuggestionsDto? Suggestions { get; private set; }

    public TemplateListItem? Selected
    {
        get => _selected;
        set
        {
            if (!Set(ref _selected, value) || _refreshing) return;
            _ = LoadDetailAsync(value?.Id, keepCategory: null);
        }
    }

    public TemplateDetailDto? Detail
    {
        get => _detail;
        private set { _detail = value; Raise(string.Empty); }
    }

    public CategoryChipItem? SelectedChip
    {
        get => _selectedChip;
        set
        {
            if (_selectedChip == value) return;
            if (_selectedChip is not null) _selectedChip.IsSelected = false;
            _selectedChip = value;
            if (value is not null) value.IsSelected = true;
            Raise();
            Editor = value is null || Detail is null ? null : new CategoryEditorViewModel(this, Detail, value);
        }
    }

    public CategoryEditorViewModel? Editor
    {
        get => _editor;
        private set
        {
            _editor?.Flush();
            Set(ref _editor, value);
            Raise(nameof(HasEditor));
        }
    }

    public bool HasEditor => Editor is not null;
    public bool HasTemplate => Detail is not null;
    public bool IsBuiltIn => Detail?.Summary.BuiltIn == true;
    /// <summary>Every template is edited, built-in ones included (D72).</summary>
    public bool CanEdit => Detail is not null;
    /// <summary>Only user templates are renamed or deleted (D72).</summary>
    public bool CanManage => Detail is { Summary.BuiltIn: false };
    public bool HasBuiltInUpdate => Detail?.Summary.BuiltInUpdate is not null;
    public string BuiltInUpdateTitle => Loc.Format("Templates.BuiltInUpdate.Title", ("name", Detail?.Summary.Name ?? ""));
    public int ChangeCount => Detail?.ChangeCount ?? 0;
    public bool HasChanges => CanEdit && ChangeCount > 0;
    public bool IsEmpty => Detail is { Categories.Count: 0, Removed.Count: 0 };
    public string TemplateName => Detail?.Summary.Name ?? "";

    /// <summary>«Versión 2», «Versión 3 · borrador» or «Borrador · sin publicar».</summary>
    public string VersionText => Detail?.Summary switch
    {
        null => "",
        { LatestVersion: null } => Loc.Text("Templates.Version.Unpublished"),
        { LatestVersion: int v } when HasChanges => Loc.Format("Templates.Version.Draft", ("version", v + 1)),
        { LatestVersion: int v } => Loc.Format("Templates.Version", ("version", v)),
    };

    public bool VersionIsDraft => HasChanges || Detail?.Summary.LatestVersion is null;
    public PillKind VersionKind => VersionIsDraft ? PillKind.Warn : PillKind.Neutral;

    public string SubtitleText
    {
        get
        {
            if (Detail?.Summary is not { } s) return "";
            if (s.BuiltIn && !HasChanges && s.LatestVersion == 1) return Loc.Text("Templates.Subtitle.BuiltIn");
            var parts = new List<string>();
            if (s.BuiltIn) parts.Add(Loc.Text("Templates.Subtitle.BuiltInShort"));
            if (s.BasedOn is { } source) parts.Add(Loc.Format("Templates.Subtitle.BasedOn", ("name", source)));
            parts.Add(s.ProjectCount == 0 ? Loc.Text("Templates.Subtitle.NoProjects")
                : s.ProjectsBehind > 0 ? Loc.Plural("Templates.Subtitle.Behind", s.ProjectsBehind)
                : Loc.Plural("Templates.Subtitle.UpToDate", s.ProjectCount));
            return string.Join(" · ", parts);
        }
    }

    public string DraftText => Loc.Plural("Templates.Draft.Changes", ChangeCount);
    public string PublishText => Loc.Format("Templates.Publish", ("version", (Detail?.Summary.LatestVersion ?? 0) + 1));

    public string? Error
    {
        get => _error;
        set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => Error is not null;

    protected override void OnLanguageChanged()
    {
        var list = Templates.Select(t => t.Dto).ToList();
        RebuildList(list, Selected?.Id);
        if (Detail is { } detail)
        {
            // A new editor shows the built-in texts in the new language.
            var keep = SelectedChip?.Id;
            Editor = null;
            _selectedChip = null;
            ShowDetail(detail, keep);
        }
        Raise(string.Empty);
    }

    public async Task RefreshAsync(string? select = null)
    {
        try
        {
            Suggestions ??= await _shell.Client.CategorySuggestionsAsync();
            var list = await _shell.Client.TemplatesAsync();
            var id = select ?? Selected?.Id ?? list.FirstOrDefault()?.Id;
            RebuildList(list, id);
            await LoadDetailAsync(Selected?.Id, keepCategory: SelectedChip?.Id);
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
        }
    }

    void RebuildList(IReadOnlyList<TemplateSummaryDto> list, string? select)
    {
        _refreshing = true;
        Templates.Clear();
        foreach (var item in list) Templates.Add(new TemplateListItem(item));
        Selected = Templates.FirstOrDefault(t => t.Id == select) ?? Templates.FirstOrDefault();
        _refreshing = false;
    }

    async Task LoadDetailAsync(string? id, string? keepCategory)
    {
        if (id is null)
        {
            Detail = null;
            _chips = [];
            Chips.Clear();
            SelectedChip = null;
            return;
        }
        try
        {
            ShowDetail(await _shell.Client.TemplateAsync(id), keepCategory);
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
        }
    }

    /// <summary>Shows a template's categories; the chip with <paramref name="keep"/> stays
    /// selected, and its editor keeps what the user is typing.</summary>
    public void ShowDetail(TemplateDetailDto detail, string? keep)
    {
        var sameTemplate = Detail?.Summary.Id == detail.Summary.Id;
        Detail = detail;
        Error = null;
        var removed = detail.Removed.Select(c => new CategoryChipItem(c, CategoryChanges.Removed)).ToList();
        var chips = detail.Categories.Select(c => new CategoryChipItem(c, detail.Changes.GetValueOrDefault(c.Id))).ToList();
        // A removed category shows after the others, struck through.
        var all = chips.Concat(removed).ToList();
        if (!sameTemplate) _categoryQuery = "";
        _chips = all;
        RebuildChips();
        Raise(nameof(CategoryQuery));
        Raise(nameof(HasCategoryQuery));
        Raise(nameof(CategoryCountText));
        Raise(nameof(NoCategoryMatch));
        var target = all.FirstOrDefault(c => c.Id == keep) ?? (sameTemplate ? null : all.FirstOrDefault());
        if (target is not null && Editor is { } editor && editor.CategoryId == target.Id && editor.IsRemoved == target.IsRemoved && sameTemplate)
        {
            // Keep the editor (and what is being typed); only its marks and lists follow.
            if (_selectedChip is not null) _selectedChip.IsSelected = false;
            _selectedChip = target;
            target.IsSelected = true;
            editor.Refresh(detail, target);
            Raise(nameof(SelectedChip));
        }
        else SelectedChip = target ?? all.FirstOrDefault();
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Called by the editor after it saved a change.</summary>
    public void OnSaved(TemplateDetailDto detail) => ShowDetail(detail, Editor?.CategoryId);

    async Task NewTemplateAsync(TemplateSummaryDto? source)
    {
        var created = await _shell.Dialogs.NewTemplateAsync(_shell, source);
        if (created is not null) await RefreshAsync(created.Summary.Id);
    }

    async Task RenameAsync()
    {
        if (Detail is null) return;
        var renamed = await _shell.Dialogs.RenameTemplateAsync(_shell, Detail.Summary);
        if (renamed is not null) await RefreshAsync(renamed.Summary.Id);
    }

    async Task DeleteAsync()
    {
        if (Detail?.Summary is not { } s) return;
        var text = s.ProjectCount == 0 ? Loc.Text("Templates.DeleteDialog.NoProjects") : Loc.Plural("Templates.DeleteDialog.Projects", s.ProjectCount);
        var done = await _shell.Dialogs.ConfirmAsync(_shell, Loc.Text("Templates.DeleteDialog.Caption"),
            Loc.Format("Templates.DeleteDialog.Question", ("name", s.Name)), text, Loc.Text("Templates.DeleteDialog.Action"), danger: true,
            () => _shell.Client.DeleteTemplateAsync(s.Id));
        if (done) await RefreshAsync(Templates.FirstOrDefault(t => t.Id != s.Id)?.Id);
    }

    async Task AddCategoryAsync()
    {
        if (Detail is null) return;
        var added = await _shell.Dialogs.AddCategoryAsync(_shell, Detail);
        if (added is null) return;
        ShowDetail(added.Template, added.CategoryId);
        await RefreshListAsync();
    }

    async Task PublishAsync()
    {
        // Everything typed is saved first, so the version holds what the editor shows.
        if (Editor is { } editor) await editor.FlushAsync();
        if (Detail is not { } detail) return;
        var version = (detail.Summary.LatestVersion ?? 0) + 1;
        var summary = Loc.Format("Templates.PublishDialog.Text",
            ("added", detail.Changes.Count(c => c.Value == CategoryChanges.Added)),
            ("changed", detail.Changes.Count(c => c.Value == CategoryChanges.Changed)),
            ("removed", detail.Removed.Count));
        var projects = detail.Summary.ProjectCount == 0 ? "" : "\n\n" + Loc.Plural("Templates.PublishDialog.Projects", detail.Summary.ProjectCount, ("version", detail.Summary.LatestVersion ?? 0));
        TemplateDetailDto? published = null;
        var done = await _shell.Dialogs.ConfirmAsync(_shell, Loc.Format("Templates.PublishDialog.Caption", ("name", detail.Summary.Name)),
            Loc.Format("Templates.PublishDialog.Question", ("version", version)), summary + projects,
            Loc.Format("Templates.Publish", ("version", version)), danger: false,
            async () => published = await _shell.Client.PublishTemplateAsync(detail.Summary.Id));
        if (done && published is not null)
        {
            ForgetSuggestions(detail.Summary.Id);
            ShowDetail(published, SelectedChip?.Id);
            await RefreshListAsync();
        }
    }

    async Task DiscardAsync()
    {
        // Pending saves land before the dialog, never after the discard (review finding 2).
        if (Editor is { } editor) await editor.FlushAsync();
        if (Detail is not { } detail) return;
        TemplateDetailDto? discarded = null;
        var text = detail.Summary.LatestVersion is not int v ? Loc.Text("Templates.DiscardDialog.Empty")
            : detail.Summary.BuiltInUpdate is not null ? Loc.Format("Templates.DiscardDialog.TextBuiltInUpdate", ("version", v))
            : Loc.Format("Templates.DiscardDialog.Text", ("version", v));
        var done = await _shell.Dialogs.ConfirmAsync(_shell, Loc.Text("Templates.DiscardDialog.Caption"),
            Loc.Plural("Templates.DiscardDialog.Question", detail.ChangeCount), text, Loc.Text("Templates.Discard"), danger: true,
            async () => discarded = await _shell.Client.DiscardDraftAsync(detail.Summary.Id));
        if (done && discarded is not null)
        {
            ForgetSuggestions(detail.Summary.Id);
            // A new editor: the discarded text must not stay in the fields.
            var keep = SelectedChip?.Id;
            Editor = null;
            _selectedChip = null;
            ShowDetail(discarded, keep);
            await RefreshListAsync();
        }
    }

    readonly HashSet<string> _removing = [];
    DateTime _lastRemovalUtc = DateTime.MinValue;

    /// <summary>Right after a removal the chips move, so a double click's second click would land on
    /// the next chip's «x»: clicks within half a second of a removal are ignored (validation of the
    /// review fixes, N5).</summary>
    public bool JustRemoved => DateTime.UtcNow - _lastRemovalUtc < TimeSpan.FromMilliseconds(500);
    public void NoteRemoval() => _lastRemovalUtc = DateTime.UtcNow;

    async Task RemoveChipAsync(CategoryChipItem chip)
    {
        if (Detail is not { } detail || chip.IsRemoved || JustRemoved) return;
        if (Editor is { } editor && editor.CategoryId == chip.Id)
        {
            editor.RemoveCommand.Execute(null);
            return;
        }
        // A second click while the first removal runs does nothing (review of D72–D74, finding 7).
        if (!_removing.Add(chip.Id)) return;
        try
        {
            if (Editor is { } other) await other.FlushAsync();
            var removed = await _shell.Client.RemoveCategoryAsync(detail.Summary.Id, chip.Id);
            NoteRemoval();
            ShowDetail(removed, SelectedChip?.Id);
            await RefreshListAsync();
        }
        catch (HostApiException ex) { _shell.ShowError(ex); }
        finally { _removing.Remove(chip.Id); }
    }

    async Task BuiltInChoiceAsync(bool accept)
    {
        if (Detail is not { } detail) return;
        var editor = Editor;
        if (!accept)
        {
            // «Mantener la mía» changes no content: the editor stays.
            if (editor is not null) await editor.FlushAsync();
            try
            {
                ShowDetail(await _shell.Client.KeepBuiltInEditsAsync(detail.Summary.Id), SelectedChip?.Id);
                await RefreshListAsync();
            }
            catch (HostApiException ex) { _shell.ShowError(ex); }
            return;
        }
        // Clipper's version replaces the content: nothing typed may land after it.
        if (editor is not null) await editor.FreezeAsync();
        TemplateDetailDto? updated = null;
        try
        {
            // The click was for this template: if another one is shown by now, nothing happens
            // (validation of the review fixes, N1).
            if (Detail is not { } latest || latest.Summary.Id != detail.Summary.Id) return;
            if (latest.Summary.HasDraft && latest.ChangeCount > 0)
            {
                // Like «Descartar cambios», losing the draft is confirmed (review of D72–D74, finding 4).
                await _shell.Dialogs.ConfirmAsync(_shell, Loc.Format("Templates.BuiltInUpdate.ConfirmCaption", ("name", latest.Summary.Name)),
                    Loc.Plural("Templates.BuiltInUpdate.ConfirmQuestion", latest.ChangeCount), Loc.Text("Templates.BuiltInUpdate.ConfirmText"),
                    Loc.Text("Templates.BuiltInUpdate.Accept"), danger: true,
                    async () => updated = await _shell.Client.AcceptBuiltInUpdateAsync(latest.Summary.Id));
            }
            else
            {
                try { updated = await _shell.Client.AcceptBuiltInUpdateAsync(latest.Summary.Id); }
                catch (HostApiException ex) { _shell.ShowError(ex); }
            }
            if (updated is null) return;
            ForgetSuggestions(latest.Summary.Id);
            ReplaceEditor(updated, SelectedChip?.Id);
        }
        finally
        {
            // Whatever happened, an editor that was not replaced saves again (N2).
            if (updated is null) editor?.Thaw();
        }
        await RefreshListAsync();
    }

    /// <summary>What a category had before «Usar», so «Deshacer» puts it back (D73).</summary>
    sealed record SuggestionUndo(string Name, string Kind, IReadOnlyList<string> Sounds, CategoryTextDto Text);

    // Keyed by template and category: copies keep category ids (review of D72–D74, finding 3).
    readonly Dictionary<(string Template, string Category), SuggestionUndo> _suggestionUndo = [];
    readonly HashSet<(string Template, string Category)> _suggestionsReopened = [];

    public bool HasSuggestionUndo(string templateId, string categoryId) => _suggestionUndo.ContainsKey((templateId, categoryId));

    /// <summary>A category whose suggestion was undone offers the suggestions again, even with
    /// the text it had.</summary>
    public bool SuggestionsReopened(string templateId, string categoryId) => _suggestionsReopened.Contains((templateId, categoryId));

    /// <summary>Publishing, discarding or taking Clipper's version ends every «Deshacer» of the template.</summary>
    void ForgetSuggestions(string templateId)
    {
        foreach (var key in _suggestionUndo.Keys.Where(k => k.Template == templateId).ToList()) _suggestionUndo.Remove(key);
        _suggestionsReopened.RemoveWhere(k => k.Template == templateId);
    }

    /// <summary>«Usar» (D73): fills a new category with a suggestion, remembering what it had,
    /// texts included, so «Deshacer» can put it back.</summary>
    public async Task ApplySuggestionAsync(CategoryEditorViewModel editor, CategorySuggestionDto suggestion)
    {
        if (Detail is not { } detail) return;
        await editor.FreezeAsync();
        var replaced = false;
        try
        {
            // What the category has now, the flush included, from the template the click was for.
            var shown = Detail is { } now && now.Summary.Id == detail.Summary.Id ? now : detail;
            var current = shown.Categories.FirstOrDefault(c => c.Id == editor.CategoryId);
            var updated = await _shell.Client.ApplySuggestionAsync(detail.Summary.Id, editor.CategoryId, suggestion.Id);
            if (current is not null)
                _suggestionUndo[(detail.Summary.Id, editor.CategoryId)] = new SuggestionUndo(current.Name, current.Kind, current.SoundGroups, CategoryDisplay.Text(current));
            replaced = true;
            if (Detail?.Summary.Id == detail.Summary.Id) ReplaceEditor(updated, editor.CategoryId);
            await RefreshListAsync();
        }
        catch (HostApiException ex)
        {
            Error = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        }
        finally
        {
            if (!replaced) editor.Thaw();
        }
    }

    public async Task UndoSuggestionAsync(CategoryEditorViewModel editor)
    {
        if (Detail is not { } detail || !_suggestionUndo.TryGetValue((detail.Summary.Id, editor.CategoryId), out var previous)) return;
        // Anything typed lands first; then nothing more until the category is replaced (finding 2).
        await editor.FreezeAsync();
        var replaced = false;
        try
        {
            var updated = await _shell.Client.UpdateCategoryAsync(detail.Summary.Id, editor.CategoryId, new CategoryUpdateRequest(
                Name: previous.Name, Kind: previous.Kind, SoundGroups: previous.Sounds,
                Definition: previous.Text.Definition, Examples: previous.Text.Examples, Exclude: previous.Text.Exclude, Language: Loc.Instance.Language));
            // Removed only once it worked, so a refused undo can be tried again.
            _suggestionUndo.Remove((detail.Summary.Id, editor.CategoryId));
            _suggestionsReopened.Add((detail.Summary.Id, editor.CategoryId));
            replaced = true;
            if (Detail?.Summary.Id == detail.Summary.Id) ReplaceEditor(updated, editor.CategoryId);
            await RefreshListAsync();
        }
        catch (HostApiException ex)
        {
            Error = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        }
        finally
        {
            if (!replaced) editor.Thaw();
        }
    }

    /// <summary>Shows a template with a new editor for <paramref name="categoryId"/>, so the
    /// fields show what the Engine stored.</summary>
    void ReplaceEditor(TemplateDetailDto detail, string? categoryId)
    {
        Editor = null;
        _selectedChip = null;
        ShowDetail(detail, categoryId);
    }

    /// <summary>The list's counts and draft marks, without reloading the selected template.</summary>
    public async Task RefreshListAsync()
    {
        try
        {
            var list = await _shell.Client.TemplatesAsync();
            RebuildList(list, Selected?.Id);
        }
        catch (HostApiException) { }
    }
}

/// <summary>A group choice of the suggestions' filter; null is every group.</summary>
public sealed record SuggestionGroupOption(string? Id, string Label)
{
    public override string ToString() => Label;
}

/// <summary>One suggestion in the editor's list, in the interface language.</summary>
public sealed class SuggestionRow(CategorySuggestionDto dto)
{
    public CategorySuggestionDto Dto { get; } = dto;
    public string Label => Dto.Label.TryGetValue(Loc.Instance.Language, out var label) ? label : Dto.Name;
    public string Definition => (Dto.Texts.TryGetValue(Loc.Instance.Language, out var text) ? text : Dto.Texts.Values.First()).Definition;
    public string Tooltip => Dto.Name;
}

public sealed class ExampleItem(CategoryEditorViewModel owner, string text) : ObservableObject
{
    string _text = text;
    public string Text
    {
        get => _text;
        set { if (Set(ref _text, value)) owner.ExamplesEdited(); }
    }
    public ICommand RemoveCommand { get; } = new RelayCommand(p => { if (p is ExampleItem item) owner.RemoveExample(item); });
}

public sealed class SoundOption(CategoryEditorViewModel owner, string group, bool on) : ObservableObject
{
    bool _on = on;
    public string Group { get; } = group;
    public string Name => CategoryDisplay.SoundName(Group);
    public bool IsOn
    {
        get => _on;
        set { if (Set(ref _on, value)) owner.SoundsEdited(); }
    }
}

/// <summary>The category editor (31 A). Every change saves itself after a short pause, sending
/// only the fields that changed, so a refused name never blocks the definition (D70). A removed
/// category is shown read-only.</summary>
public sealed class CategoryEditorViewModel : ObservableObject
{
    readonly CategoriesPageViewModel _page;
    readonly DispatcherTimer _save;
    readonly string _templateId;
    CategoryChipItem _chip;
    string _name;
    string _kind;
    string _definition;
    string _exclude;
    string? _nameError;
    bool _nameDirty, _kindDirty, _soundsDirty, _textDirty;
    bool _loading;

    public CategoryEditorViewModel(CategoriesPageViewModel page, TemplateDetailDto detail, CategoryChipItem chip) : base(followLanguage: true)
    {
        _page = page;
        _templateId = detail.Summary.Id;
        _chip = chip;
        _save = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _save.Tick += async (_, _) => { _save.Stop(); await SaveAsync(); };
        var category = chip.Category;
        _name = category.Name;
        _kind = category.Kind;
        var text = CategoryDisplay.Text(category);
        _definition = text.Definition;
        _exclude = text.Exclude;
        _loading = true;
        foreach (var e in text.Examples) Examples.Add(new ExampleItem(this, e));
        foreach (var g in SoundGroups.All) Sounds.Add(new SoundOption(this, g, category.SoundGroups.Contains(g)));
        _loading = false;
        IsReadOnly = chip.IsRemoved;
        SuggestionGroups = [new SuggestionGroupOption(null, Loc.Text("Category.Suggestions.AllGroups")),
            .. (page.Suggestions?.Groups ?? []).Select(g => new SuggestionGroupOption(g.Id, Pick(g.Label)))];
        _suggestionGroup = SuggestionGroups[0];
        UseSuggestionCommand = new RelayCommand(async p => { if (p is SuggestionRow row) await _page.ApplySuggestionAsync(this, row.Dto); });
        UndoSuggestionCommand = new RelayCommand(async () => await _page.UndoSuggestionAsync(this));
        _offersSuggestions = !chip.IsRemoved && chip.Mark == CategoryChanges.Added && page.Suggestions is not null
            && !page.HasSuggestionUndo(_templateId, chip.Id)
            && (_definition.Trim().Length == 0 || page.SuggestionsReopened(_templateId, chip.Id));
        RebuildSuggestions();
        AddExampleCommand = new RelayCommand(() => { Examples.Add(new ExampleItem(this, "")); ExamplesEdited(); }, () => !IsReadOnly);
        RemoveCommand = new RelayCommand(async () => await RemoveAsync(), () => !IsReadOnly);
        RestoreCommand = new RelayCommand(async () => await RestoreAsync());
    }

    public string CategoryId => _chip.Id;
    public bool IsReadOnly { get; }
    public bool IsEditable => !IsReadOnly;
    public bool IsRemoved => _chip.IsRemoved;
    public ObservableCollection<ExampleItem> Examples { get; } = [];
    public ObservableCollection<SoundOption> Sounds { get; } = [];
    public ICommand AddExampleCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand RestoreCommand { get; }

    // ------------------------------------------------------------------ suggestions (D73)

    string _suggestionQuery = "";
    SuggestionGroupOption _suggestionGroup;
    readonly bool _offersSuggestions;

    public IReadOnlyList<SuggestionGroupOption> SuggestionGroups { get; }
    public ObservableCollection<SuggestionRow> SuggestionRows { get; } = [];
    public ICommand UseSuggestionCommand { get; }
    public ICommand UndoSuggestionCommand { get; }

    /// <summary>A new category opened without a definition shows the suggestions, as in the
    /// prototype; they stay while it is edited, so the layout does not move while typing.</summary>
    public bool ShowsSuggestions => _offersSuggestions;
    /// <summary>«Deshacer» shows only while the category is still new in the draft.</summary>
    public bool HasSuggestionUndo => !IsReadOnly && _chip.Mark == CategoryChanges.Added && _page.HasSuggestionUndo(_templateId, CategoryId);

    /// <summary>The examples and exclusions show under the definition while the suggestions take
    /// the right, and on the right otherwise: one presenter each, never both (finding 9).</summary>
    public CategoryEditorViewModel? ExamplesLeft => ShowsSuggestions ? this : null;
    public CategoryEditorViewModel? ExamplesRight => ShowsSuggestions ? null : this;
    public string SuggestionsSubtitle => Loc.Format("Category.Suggestions.Subtitle", ("count", _page.Suggestions?.Suggestions.Count ?? 0));
    public string SuggestionStatus => SuggestionRows.Count == 0 ? Loc.Text("Category.Suggestions.None") : Loc.Plural("Category.Suggestions.Count", SuggestionRows.Count);

    public string SuggestionQuery
    {
        get => _suggestionQuery;
        set { if (Set(ref _suggestionQuery, value ?? "")) RebuildSuggestions(); }
    }

    public SuggestionGroupOption SelectedSuggestionGroup
    {
        get => _suggestionGroup;
        set { if (value is not null && Set(ref _suggestionGroup, value)) RebuildSuggestions(); }
    }

    static string Pick(IReadOnlyDictionary<string, string> label) =>
        label.TryGetValue(Loc.Instance.Language, out var text) ? text : label.Values.FirstOrDefault() ?? "";

    static string Fold(string text) => CategoryDisplay.Fold(text);

    /// <summary>The suggestions that match the search and the group, without the ones the
    /// template already has («sin duplicados»).</summary>
    void RebuildSuggestions()
    {
        SuggestionRows.Clear();
        if (_page.Suggestions is not { } all) return;
        var taken = _page.Detail?.Categories.Where(c => c.Id != CategoryId).Select(c => Fold(c.Name)).ToHashSet() ?? [];
        var query = Fold(SuggestionQuery.Trim());
        foreach (var s in all.Suggestions)
        {
            if (_suggestionGroup.Id is { } group && s.Group != group) continue;
            if (taken.Contains(Fold(s.Name)) || s.Aliases.Any(a => taken.Contains(Fold(a)))) continue;
            if (query.Length > 0 && !Fold(s.Name).Contains(query) && !s.Label.Values.Any(l => Fold(l).Contains(query)) && !s.Aliases.Any(a => Fold(a).Contains(query)))
                continue;
            SuggestionRows.Add(new SuggestionRow(s));
        }
        Raise(nameof(SuggestionStatus));
    }

    public string Eyebrow => _chip.Mark switch
    {
        CategoryChanges.Added => Loc.Text("Category.Editor.Added"),
        CategoryChanges.Changed => Loc.Text("Category.Editor.Changed"),
        CategoryChanges.Removed => Loc.Text("Category.Editor.Removed"),
        _ => Loc.Text("Category.Editor.Eyebrow"),
    };

    public string MarkText => _chip.Mark switch
    {
        CategoryChanges.Added => Loc.Text("Category.Mark.Added"),
        CategoryChanges.Changed => Loc.Text("Category.Mark.Changed"),
        _ => "",
    };

    public bool HasMark => MarkText.Length > 0;
    public bool MarkIsAdded => _chip.Mark == CategoryChanges.Added;

    public string Title => Name.Trim().Length > 0 ? Name : _chip.Name;

    public string Name
    {
        get => _name;
        set
        {
            if (!Set(ref _name, value)) return;
            NameError = null;
            Raise(nameof(Title));
            _nameDirty = true;
            Schedule();
        }
    }

    public bool IsSpeech { get => _kind == CategoryKinds.Speech; set { if (value) SetKind(CategoryKinds.Speech); } }
    public bool IsSound { get => _kind == CategoryKinds.Sound; set { if (value) SetKind(CategoryKinds.Sound); } }
    public bool IsSpeechOrSound { get => _kind == CategoryKinds.SpeechOrSound; set { if (value) SetKind(CategoryKinds.SpeechOrSound); } }
    public bool ShowsSounds => _kind != CategoryKinds.Speech;

    public string Definition
    {
        get => _definition;
        set { if (Set(ref _definition, value)) { _textDirty = true; Schedule(); } }
    }

    public string Exclude
    {
        get => _exclude;
        set { if (Set(ref _exclude, value)) { _textDirty = true; Schedule(); } }
    }

    public string? NameError
    {
        get => _nameError;
        private set { Set(ref _nameError, value); Raise(nameof(HasNameError)); }
    }

    public bool HasNameError => NameError is not null;
    public string SavedText => IsReadOnly ? "" : Loc.Text("Category.Editor.Autosave");

    void SetKind(string kind)
    {
        if (_kind == kind || IsReadOnly) return;
        _kind = kind;
        _kindDirty = true;
        Raise(nameof(IsSpeech));
        Raise(nameof(IsSound));
        Raise(nameof(IsSpeechOrSound));
        Raise(nameof(ShowsSounds));
        Schedule();
    }

    public void ExamplesEdited()
    {
        if (_loading) return;
        _textDirty = true;
        Schedule();
    }

    public void SoundsEdited()
    {
        if (_loading) return;
        _soundsDirty = true;
        Schedule();
    }

    public void RemoveExample(ExampleItem item)
    {
        if (IsReadOnly) return;
        Examples.Remove(item);
        ExamplesEdited();
    }

    bool _frozen;

    /// <summary>Saves what is pending, then saves nothing more: an action is about to replace
    /// this category's content, and a late save must not land after it (review of D72–D74,
    /// finding 2). <see cref="Thaw"/> undoes it when the action fails or is cancelled.</summary>
    public async Task FreezeAsync()
    {
        await FlushAsync();
        _frozen = true;
        _save.Stop();
    }

    public void Thaw()
    {
        _frozen = false;
        if (Dirty) Schedule();
    }

    void Schedule()
    {
        if (IsReadOnly || _loading || _frozen) return;
        _save.Stop();
        _save.Start();
    }

    /// <summary>Saves what is pending at once: before another category or template is shown.</summary>
    public void Flush()
    {
        if (!_save.IsEnabled) return;
        _save.Stop();
        _ = SaveAsync();
    }

    /// <summary>Saves what is pending and waits until every save has landed.</summary>
    public Task FlushAsync()
    {
        _save.Stop();
        return SaveAsync();
    }

    /// <summary>The page refreshed: keep what the user typed, follow the marks and lists.</summary>
    public void Refresh(TemplateDetailDto detail, CategoryChipItem chip)
    {
        _chip = chip;
        Raise(nameof(HasSuggestionUndo));
        Raise(nameof(Eyebrow));
        Raise(nameof(MarkText));
        Raise(nameof(HasMark));
        Raise(nameof(MarkIsAdded));
    }

    bool Dirty => _nameDirty || _kindDirty || _soundsDirty || _textDirty;

    /// <summary>Saves run one after another, each sending what is dirty when it starts, so an
    /// older text never lands after a newer one (review finding 5).</summary>
    Task SaveAsync() => _chain = RunAfterAsync(_chain);

    Task _chain = Task.CompletedTask;

    async Task RunAfterAsync(Task previous)
    {
        try { await previous; }
        catch (Exception) { /* each save reports its own failure */ }
        await SaveOnceAsync();
    }

    bool IsCurrent => _page.Editor == this && _page.Detail?.Summary.Id == _templateId;

    /// <summary>A saved draft reaches the page only while it still shows this template and this
    /// editor; otherwise only the list's marks follow (review finding 1).</summary>
    void Deliver(TemplateDetailDto detail)
    {
        if (IsCurrent) _page.OnSaved(detail);
        _ = _page.RefreshListAsync();
    }

    void Report(HostApiException ex)
    {
        if (ex.Code is ErrorCodes.HostUnreachable) _page.Shell.ShowError(ex);
        else _page.Error = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
    }

    async Task SaveOnceAsync()
    {
        if (!Dirty || _frozen) return;
        var request = new CategoryUpdateRequest(
            Name: _nameDirty ? Name : null,
            Kind: _kindDirty ? _kind : null,
            SoundGroups: _soundsDirty || (_kindDirty && _kind != CategoryKinds.Speech) ? Sounds.Where(s => s.IsOn).Select(s => s.Group).ToList() : null,
            Definition: _textDirty ? Definition : null,
            Examples: _textDirty ? Examples.Select(e => e.Text).Where(e => e.Trim().Length > 0).ToList() : null,
            Exclude: _textDirty ? Exclude : null,
            Language: Loc.Instance.Language);
        var (name, kind, sounds, text) = (_nameDirty, _kindDirty, _soundsDirty, _textDirty);
        _nameDirty = _kindDirty = _soundsDirty = _textDirty = false;
        try
        {
            Deliver(await _page.Shell.Client.UpdateCategoryAsync(_templateId, CategoryId, request));
        }
        catch (HostApiException ex) when (ex.Code is ErrorCodes.CategoryNameEmpty or ErrorCodes.CategoryNameTaken or ErrorCodes.CategoryNameInvalid or ErrorCodes.CategoryNameTooLong)
        {
            // The name stays as typed and is tried again with the next change; the rest is saved.
            if (IsCurrent)
            {
                NameError = Display.ErrorHelp(ex.Code, ex.Error.Args);
                _nameDirty = true;
            }
            else Report(ex);
            if (kind || sounds || text)
            {
                try
                {
                    Deliver(await _page.Shell.Client.UpdateCategoryAsync(_templateId, CategoryId, request with { Name = null }));
                }
                catch (HostApiException other)
                {
                    _kindDirty |= kind; _soundsDirty |= sounds; _textDirty |= text;
                    Report(other);
                }
            }
        }
        catch (HostApiException ex)
        {
            // Changes typed during the request stay dirty too.
            _nameDirty |= name; _kindDirty |= kind; _soundsDirty |= sounds; _textDirty |= text;
            Report(ex);
        }
    }

    bool _removing;

    async Task RemoveAsync()
    {
        // A second click while the removal runs does nothing (review of D72–D74, finding 7).
        if (_removing || _page.JustRemoved) return;
        _removing = true;
        // Edits of a category being removed are dropped; a save in flight lands first.
        _save.Stop();
        _nameDirty = _kindDirty = _soundsDirty = _textDirty = false;
        await _chain;
        try
        {
            var detail = await _page.Shell.Client.RemoveCategoryAsync(_templateId, CategoryId);
            _page.NoteRemoval();
            _page.ShowDetail(detail, CategoryId);
            _ = _page.RefreshListAsync();
        }
        catch (HostApiException ex)
        {
            _removing = false;
            _page.Shell.ShowError(ex);
        }
    }

    async Task RestoreAsync()
    {
        try
        {
            var detail = await _page.Shell.Client.RestoreCategoryAsync(_templateId, CategoryId);
            _page.ShowDetail(detail, null);
            _page.SelectedChip = _page.Chips.FirstOrDefault(c => c.Id == CategoryId);
            _ = _page.RefreshListAsync();
        }
        catch (HostApiException ex)
        {
            _page.Error = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        }
    }
}
