using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>«Cambiar plantilla» (D82): the project chooses another template from the cards of the
/// create dialog (32 B). The dialog says what the change does; once made, all the new template's
/// categories are on.</summary>
public partial class ChangeTemplateDialog : Window
{
    readonly ShellViewModel _shell;
    readonly Guid _project;
    readonly string _projectName;
    readonly ProjectTemplateDto _current;
    List<TemplateCardItem> _cards = [];
    bool _busy;

    public ChangeTemplateDialog(ShellViewModel shell, Guid project, string projectName, ProjectTemplateDto current)
    {
        _shell = shell;
        _project = project;
        _projectName = projectName;
        _current = current;
        InitializeComponent();
        Heading.Text = Loc.Format("ChangeTemplate.Heading", ("name", projectName));
        CurrentText.Text = Loc.Format("ChangeTemplate.Current", ("template", current.Name),
            ("categories", Loc.Plural("Templates.CategoryCount", current.CategoryCount)));
        Loaded += async (_, _) => await LoadAsync();
        MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        // A change in progress finishes before the dialog can close.
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    public ProjectCategoriesDto? Result { get; private set; }

    TemplateCardItem? Chosen => _cards.FirstOrDefault(c => c.IsChosen);

    async Task LoadAsync()
    {
        try
        {
            var cards = new List<TemplateCardItem>();
            foreach (var template in (await _shell.Client.TemplatesAsync()).Where(t => t.CategoryCount > 0 && t.Id != _current.TemplateId))
            {
                var detail = await _shell.Client.TemplateAsync(template.Id);
                var card = new TemplateCardItem(template, detail.Categories.Select(c => c.Name).ToList());
                card.PropertyChanged += CardChanged;
                cards.Add(card);
            }
            _cards = cards;
            TemplateCards.ItemsSource = cards;
            NoneText.Visibility = cards.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (cards.FirstOrDefault() is { } first) first.IsChosen = true;
        }
        catch (HostApiException ex)
        {
            ShowError(ex);
        }
    }

    void CardChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(TemplateCardItem.IsChosen)) return;
        if (Chosen is not { } chosen)
        {
            EffectPanel.Visibility = Visibility.Collapsed;
            Confirm.IsEnabled = false;
            return;
        }
        EffectText.Text = Loc.Format("ChangeTemplate.Effect", ("project", _projectName), ("template", chosen.Name),
            ("categories", Loc.Plural("Templates.CategoryCount", chosen.Dto.CategoryCount)), ("current", _current.Name));
        EffectPanel.Visibility = Visibility.Visible;
        Confirm.IsEnabled = !_busy;
    }

    async void ConfirmClick(object sender, RoutedEventArgs e)
    {
        if (_busy || Chosen is not { } chosen) return;
        _busy = true;
        Confirm.IsEnabled = false;
        ShowError(null);
        try
        {
            Result = await _shell.Client.SetProjectTemplateAsync(_project, chosen.Id);
            _busy = false;
            DialogResult = true;
            return;
        }
        catch (HostApiException ex)
        {
            ShowError(ex);
        }
        _busy = false;
        Confirm.IsEnabled = Chosen is not null;
    }

    void ShowError(HostApiException? ex)
    {
        if (ex is null)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            return;
        }
        ErrorText.Message = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        ErrorText.Visibility = Visibility.Visible;
    }

    void Cancel(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
