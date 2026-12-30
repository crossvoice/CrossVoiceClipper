using System.Windows;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>A template to start from in the «Copia de otra plantilla» list.</summary>
public sealed class TemplateSource(TemplateSummaryDto dto)
{
    public TemplateSummaryDto Dto { get; } = dto;
    public string Label => Loc.Format("Templates.Source", ("name", Dto.Name),
        ("categories", Loc.Plural("Templates.CategoryCount", Dto.CategoryCount)));
}

/// <summary>Creates a template (empty or a copy), duplicates one, or renames one.</summary>
public partial class TemplateNameDialog : Window
{
    static readonly HashSet<string> NameCodes = [ErrorCodes.TemplateNameEmpty, ErrorCodes.TemplateNameTooLong, ErrorCodes.TemplateNameTaken];

    readonly ShellViewModel _shell;
    readonly TemplateSummaryDto? _copyFrom;
    readonly TemplateSummaryDto? _rename;
    bool _busy;

    public TemplateNameDialog(ShellViewModel shell, TemplateSummaryDto? copyFrom, TemplateSummaryDto? rename)
    {
        _shell = shell;
        _copyFrom = copyFrom;
        _rename = rename;
        InitializeComponent();
        var key = rename is not null ? "Rename" : copyFrom is not null ? "Duplicate" : "New";
        Title = CaptionText.Text = Loc.Text("Templates.NameDialog." + key + ".Caption");
        ConfirmText.Text = Loc.Text("Templates.NameDialog." + key + ".Action");
        StartPanel.Visibility = rename is null ? Visibility.Visible : Visibility.Collapsed;
        NameBox.MaxLength = 60;
        NameBox.Text = rename?.Name ?? (copyFrom is not null ? Loc.Format("Templates.NameDialog.CopyName", ("name", copyFrom.Name)) : "");
        Loaded += async (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
            if (rename is not null) return;
            try
            {
                var sources = (await _shell.Client.TemplatesAsync()).Where(t => t.CategoryCount > 0).Select(t => new TemplateSource(t)).ToList();
                SourceBox.ItemsSource = sources;
                SourceBox.SelectedItem = sources.FirstOrDefault(s => s.Dto.Id == copyFrom?.Id) ?? sources.FirstOrDefault(s => s.Dto.Id == "squire-boy") ?? sources.FirstOrDefault();
            }
            catch (HostApiException ex) { ShowError(ex); }
        };
        SourceBox.SelectionChanged += (_, _) => UpdateConfirm();
        CopyOption.Checked += (_, _) => UpdateConfirm();
        CopyOption.Unchecked += (_, _) => UpdateConfirm();
        UpdateConfirm();
        SourceBox.SelectionChanged += (_, _) => { if (SourceBox.IsDropDownOpen || SourceBox.IsKeyboardFocusWithin) CopyOption.IsChecked = true; };
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    public TemplateDetailDto? Result { get; private set; }

    /// <summary>The template to copy: the one to duplicate is known before the list arrives.</summary>
    string? Source => (SourceBox.SelectedItem as TemplateSource)?.Dto.Id ?? _copyFrom?.Id;

    /// <summary>A copy waits until there is one to copy: without it the Host would make an empty template.</summary>
    void UpdateConfirm() => Confirm.IsEnabled = !_busy && (_rename is not null || CopyOption.IsChecked != true || Source is not null);

    void NameChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) => ShowError(null);

    async void ConfirmClick(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        UpdateConfirm();
        try
        {
            if (_rename is not null) Result = await _shell.Client.RenameTemplateAsync(_rename.Id, NameBox.Text);
            else
            {
                var source = CopyOption.IsChecked == true ? Source : null;
                Result = await _shell.Client.CreateTemplateAsync(new TemplateCreateRequest(NameBox.Text, source));
            }
            _busy = false;
            DialogResult = true;
            return;
        }
        catch (HostApiException ex)
        {
            ShowError(ex);
        }
        _busy = false;
        UpdateConfirm();
    }

    void ShowError(HostApiException? ex)
    {
        Hint.SetInvalid(NameBox, ex is not null && NameCodes.Contains(ex.Code));
        if (ex is null)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            return;
        }
        ErrorText.Message = NameCodes.Contains(ex.Code)
            ? Display.ErrorHelp(ex.Code, ex.Error.Args)
            : Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        ErrorText.Visibility = Visibility.Visible;
        NameBox.Focus();
    }

    void Drag(object sender, MouseButtonEventArgs e) => DragMove();

    void Cancel(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
