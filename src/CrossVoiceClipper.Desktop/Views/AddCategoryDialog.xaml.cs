using System.Windows;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>Adds a category to a template's draft, in an existing group or a new one.</summary>
public partial class AddCategoryDialog : Window
{
    static readonly HashSet<string> NameCodes =
        [ErrorCodes.CategoryNameEmpty, ErrorCodes.CategoryNameTooLong, ErrorCodes.CategoryNameInvalid, ErrorCodes.CategoryNameTaken];

    readonly ShellViewModel _shell;
    readonly TemplateDetailDto _template;
    bool _busy;

    public AddCategoryDialog(ShellViewModel shell, TemplateDetailDto template)
    {
        _shell = shell;
        _template = template;
        InitializeComponent();
        Title = CaptionText.Text = Loc.Format("Category.AddDialog.Caption", ("name", template.Summary.Name));
        NameBox.MaxLength = 40;
        Loaded += (_, _) => NameBox.Focus();
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    public CategoryAddedDto? Result { get; private set; }

    void NameChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) => ShowError(null);

    async void ConfirmClick(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        Confirm.IsEnabled = false;
        try
        {
            Result = await _shell.Client.AddCategoryAsync(_template.Summary.Id, new CategoryAddRequest(NameBox.Text, null));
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
        ErrorPanel.Visibility = ex is null ? Visibility.Collapsed : Visibility.Visible;
        if (ex is null) return;
        ErrorTitle.Text = Display.ErrorTitle(ex.Code, ex.Error.Args);
        ErrorHelp.Text = Display.ErrorHelp(ex.Code, ex.Error.Args);
        NameBox.Focus();
    }

    void Drag(object sender, MouseButtonEventArgs e) => DragMove();

    void Cancel(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
