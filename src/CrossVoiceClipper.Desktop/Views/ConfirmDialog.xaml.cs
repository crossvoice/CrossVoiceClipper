using System.Windows;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Engine.Client;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>A confirmation window that runs its action itself and shows a failure in place, so
/// the user can try again or cancel.</summary>
public partial class ConfirmDialog : Window
{
    readonly Func<Task> _action;
    bool _busy;

    public ConfirmDialog(string caption, string question, string consequence, string action, bool danger, Func<Task> run, string? cancel = null)
    {
        _action = run;
        InitializeComponent();
        if (cancel is not null) CancelButton.Content = cancel;
        Title = CaptionText.Text = caption;
        Question.Text = question;
        Consequence.Text = consequence;
        Consequence.Visibility = consequence.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        ActionText.Text = action;
        Action.Style = (Style)FindResource(danger ? "Clipper.DangerFill" : "Clipper.Primary");
        ActionText.Foreground = (System.Windows.Media.Brush)FindResource(danger ? "Clipper.Error" : "Clipper.OnAccent");
        Loaded += (_, _) => CancelButton.Focus();
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    async void ActionClick(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        Action.IsEnabled = CancelButton.IsEnabled = false;
        try
        {
            await _action();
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
