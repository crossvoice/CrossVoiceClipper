using System.IO;
using System.Windows;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>A template card of the create dialog (32 B).</summary>
public sealed class TemplateCardItem(TemplateSummaryDto dto, IReadOnlyList<string> names) : ViewModels.ObservableObject
{
    bool _chosen;
    public TemplateSummaryDto Dto { get; } = dto;
    public string Id => Dto.Id;
    public string Name => Dto.Name;
    public string TagText => Loc.Text(Dto.BuiltIn ? "Templates.Tag.BuiltIn" : "Templates.Tag.Mine");
    public PillKind TagKind => Dto.BuiltIn ? PillKind.Neutral : PillKind.Info;
    public string Meta => Loc.Format("NameDialog.TemplateMeta", ("version", Dto.LatestVersion ?? 0), ("categories", Loc.Plural("Templates.CategoryCount", Dto.CategoryCount)));
    /// <summary>The first categories, to recognize the template, then «+N».</summary>
    public IReadOnlyList<string> Preview { get; } = names.Count <= 8 ? names : [.. names.Take(7), "+" + (names.Count - 7)];
    public bool IsChosen { get => _chosen; set => Set(ref _chosen, value); }
}

public partial class ProjectNameDialog : Window
{
    static readonly HashSet<string> NameCodes =
    [
        ErrorCodes.ProjectNameEmpty, ErrorCodes.ProjectNameTooLong, ErrorCodes.ProjectNameInvalid,
        ErrorCodes.ProjectNameTaken, ErrorCodes.ProjectFolderExists,
    ];

    readonly ShellViewModel _shell;
    readonly ProjectDto? _project;
    string _root = "";
    bool _busy;

    public ProjectNameDialog(ShellViewModel shell, ProjectDto? project)
    {
        _shell = shell;
        _project = project;
        InitializeComponent();
        var rename = project is not null;
        Eyebrow.Text = Loc.Text(rename ? "NameDialog.Rename.Eyebrow" : "NameDialog.Create.Eyebrow");
        Heading.Text = Title = Loc.Text(rename ? "NameDialog.Rename.Title" : "NameDialog.Create.Title");
        ConfirmText.Text = Loc.Text(rename ? "NameDialog.Rename.Action" : "NameDialog.Create.Action");
        HintText.Text = Loc.Text(rename ? "NameDialog.RenameHint" : "NameDialog.CoverHint");
        FolderLabel.Text = Loc.Text(rename ? "NameDialog.NewFolder" : "NameDialog.SavedIn");
        NameBox.MaxLength = ProjectNaming.MaxLength;
        NameBox.Text = project?.Name ?? "";
        Loaded += async (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
            try { _root = (await _shell.Client.LibraryAsync()).Root ?? ""; }
            catch (HostApiException) { }
            UpdatePreview();
            if (!rename)
            {
                // Create waits for the template cards (review finding 3).
                Confirm.IsEnabled = false;
                await LoadTemplatesAsync();
                Confirm.IsEnabled = true;
            }
        };
        MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        // A create or rename in progress finishes before the dialog can close.
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    public ProjectDto? Result { get; private set; }

    string? _suggested;

    async Task LoadTemplatesAsync()
    {
        try
        {
            var suggested = _suggested = await _shell.Client.SuggestedTemplateAsync();
            var cards = new List<TemplateCardItem>();
            foreach (var template in (await _shell.Client.TemplatesAsync()).Where(t => t.LatestVersion is not null))
            {
                var detail = await _shell.Client.TemplateAsync(template.Id);
                // The card shows the published categories, not a draft in progress.
                var names = detail.Summary.HasDraft
                    ? detail.Categories.Where(c => !detail.Changes.ContainsKey(c.Id) || detail.Changes[c.Id] != CategoryChanges.Added).Select(c => c.Name).Concat(detail.Removed.Select(c => c.Name)).ToList()
                    : detail.Categories.Select(c => c.Name).ToList();
                cards.Add(new TemplateCardItem(template, names));
            }
            var first = cards.FirstOrDefault(c => c.Id == suggested) ?? cards.FirstOrDefault();
            if (first is not null) first.IsChosen = true;
            TemplateCards.ItemsSource = cards;
            TemplatePanel.Visibility = cards.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (HostApiException ex)
        {
            ShowError(ex);
        }
    }

    /// <summary>The chosen card, or the suggested template when the cards could not load.</summary>
    string? ChosenTemplate => (TemplateCards.ItemsSource as IEnumerable<TemplateCardItem>)?.FirstOrDefault(c => c.IsChosen)?.Id ?? _suggested ?? "game-communication";

    void NameChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        ShowError(null);
        UpdatePreview();
    }

    void UpdatePreview()
    {
        var name = NameBox.Text.Trim();
        Preview.Initials = name.Length == 0 ? "?" : Display.Initials(name);
        Preview.Background = Display.CoverBrush(name);
        var folder = name.Length == 0 ? "…" : ProjectNaming.FolderName(name);
        FolderText.Text = Loc.Format("Common.LibraryFolder", ("folder", folder));
        FolderText.ToolTip = _root.Length == 0 ? null : Path.Combine(_root, folder);
    }

    async void ConfirmClick(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        Confirm.IsEnabled = false;
        try
        {
            Result = _project is null
                ? await _shell.Client.CreateProjectAsync(NameBox.Text, ChosenTemplate)
                : await _shell.Client.RenameProjectAsync(_project.Id, NameBox.Text);
            _busy = false;
            DialogResult = true;
            return;
        }
        catch (HostApiException ex)
        {
            ShowError(ex);
        }
        _busy = false;
        Confirm.IsEnabled = true;
    }

    void ShowError(HostApiException? ex)
    {
        Hint.SetInvalid(NameBox, ex is not null && NameCodes.Contains(ex.Code));
        if (ex is null)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            return;
        }
        // Name answers explain themselves; other failures also get their title.
        ErrorText.Text = NameCodes.Contains(ex.Code)
            ? Display.ErrorHelp(ex.Code, ex.Error.Args)
            : Display.ErrorTitle(ex.Code) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        ErrorText.Visibility = Visibility.Visible;
        NameBox.Focus();
    }

    void Cancel(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
