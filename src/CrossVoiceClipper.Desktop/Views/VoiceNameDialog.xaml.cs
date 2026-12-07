using System.Windows;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>Adds a character to a project, or renames one (S4). Names are unique in the project and
/// name the exported files, so a taken or invalid name shows its reason at the field.</summary>
public partial class VoiceNameDialog : Window
{
    readonly ShellViewModel _shell;
    readonly Guid _project;
    readonly VoiceDto? _rename;
    bool _busy;

    public VoiceNameDialog(ShellViewModel shell, Guid project, VoiceDto? rename)
    {
        _shell = shell;
        _project = project;
        _rename = rename;
        InitializeComponent();
        var key = rename is null ? "Add" : "Rename";
        Title = CaptionText.Text = Loc.Text("Voices.NameDialog." + key + ".Caption");
        ConfirmText.Text = Loc.Text("Voices.NameDialog." + key + ".Action");
        NameBox.Text = rename?.Name ?? "";
        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    public VoiceDto? Result { get; private set; }

    void NameChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) => ShowError(null);

    async void ConfirmClick(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        Confirm.IsEnabled = false;
        try
        {
            Result = _rename is null
                ? await _shell.Client.AddVoiceAsync(_project, NameBox.Text)
                : await _shell.Client.RenameVoiceAsync(_project, _rename.Id, NameBox.Text);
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
        Hint.SetInvalid(NameBox, ex is not null && VoiceText.NameCodes.Contains(ex.Code));
        if (ex is null)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            return;
        }
        ErrorText.Message = VoiceText.NameError(ex);
        ErrorText.Visibility = Visibility.Visible;
        NameBox.Focus();
    }

    void Drag(object sender, MouseButtonEventArgs e) => DragMove();

    void Cancel(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
