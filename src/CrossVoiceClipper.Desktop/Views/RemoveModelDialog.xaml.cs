using System.Windows;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>Removes a language model that is not active (D66) after a confirmation. An imported
/// model loses only Clipper's copy, never the original file; a recommended one can be downloaded
/// again with «Descargar y usar».</summary>
public partial class RemoveModelDialog : Window
{
    readonly ShellViewModel _shell;
    readonly LlmDto _model;
    bool _busy;

    public RemoveModelDialog(ShellViewModel shell, LlmDto model)
    {
        _shell = shell;
        _model = model;
        InitializeComponent();
        var name = model.Source == LlmSource.Imported ? Loc.Format("Models.Llm.ImportedName", ("name", model.Name)) : model.Name;
        Question.Text = Loc.Format("Models.RemoveDialog.Question", ("name", name));
        Consequence.Text = Loc.Text(model.Source == LlmSource.Imported ? "Models.RemoveDialog.Text" : "Models.RemoveDialog.RecommendedText");
        NameText.Text = name;
        SizeText.Text = Display.Gigabytes(model.SizeBytes);
        Loaded += (_, _) => CancelButton.Focus();
        // Once the removal has started, it finishes; Esc, Cancel and close wait for it.
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    async void ActionClick(object sender, RoutedEventArgs e)
    {
        _busy = true;
        Action.IsEnabled = CancelButton.IsEnabled = false;
        try
        {
            await _shell.Client.RemoveLlmAsync(_model.Id);
            _busy = false;
            DialogResult = true;
        }
        catch (HostApiException ex)
        {
            ErrorText.Message = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
            ErrorText.Visibility = Visibility.Visible;
            _busy = false;
            Action.IsEnabled = CancelButton.IsEnabled = true;
        }
    }

    void Drag(object sender, MouseButtonEventArgs e) => DragMove();

    void Cancel(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
