using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Engine.Client;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>A confirmation window that runs its action itself and shows a failure in place, so
/// the user can try again or cancel.</summary>
public partial class ConfirmDialog : Window
{
    readonly Func<Task> _action;
    Func<int, string>? _consequenceFor;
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

    /// <summary>A choice under the question, the first option chosen; <paramref name="consequenceFor"/> gives the text for each.</summary>
    public ConfirmDialog(string caption, string question, string action, bool danger, string choiceLabel, IReadOnlyList<string> choices,
        Func<int, string> consequenceFor, Func<int, Task> run) : this(caption, question, consequenceFor(0), action, danger, () => Task.CompletedTask)
    {
        _consequenceFor = consequenceFor;
        _action = () => run(Math.Max(0, Choice.SelectedIndex));
        ChoiceLabel.Text = choiceLabel;
        Choice.ItemsSource = choices;
        Choice.SelectedIndex = 0;
        AutomationProperties.SetName(Choice, choiceLabel);
        ChoicePanel.Visibility = Visibility.Visible;
    }

    void ChoiceChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_consequenceFor is null || Choice.SelectedIndex < 0) return;
        Consequence.Text = _consequenceFor(Choice.SelectedIndex);
        Consequence.Visibility = Consequence.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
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
