using System.Windows;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>«Volver a extraer toda la Biblioteca» (D109): keep what the user reviewed or delete everything, then the
/// queue extracts every file again with the active model. The call runs here, so a failure shows in place.</summary>
public partial class ReextractLibraryDialog : Window
{
    readonly ShellViewModel _shell;
    readonly Guid _project;
    bool _busy;

    public ReextractLibraryDialog(ShellViewModel shell, Guid project, string projectName, ClipLibraryDto library)
    {
        _shell = shell;
        _project = project;
        InitializeComponent();
        Title = Loc.Text("Clips.Reextract.Caption");
        var culture = Loc.Instance.Culture;
        string N(int n) => n.ToString("N0", culture);
        var clips = library.Clips;
        var approved = clips.Count(c => c.Reviewed && c.State == ClipState.Published);
        var rejected = clips.Count(c => c.State == ClipState.Rejected);
        var kept = approved + rejected;
        var published = clips.Count(c => !c.Reviewed && c.State == ClipState.Published);
        var pending = clips.Count(c => c.State == ClipState.Pending);
        Question.Text = Loc.Format("Clips.Reextract.Question", ("project", projectName));
        Model.Text = Loc.Format("Clips.Reextract.Model", ("model", library.ActiveModel ?? ""));
        KeepText.Text = kept == 0
            ? Loc.Format("Clips.Reextract.KeepNone", ("total", N(clips.Count)))
            : Loc.Format("Clips.Reextract.KeepText", ("kept", N(kept)), ("approved", N(approved)), ("rejected", N(rejected)),
                ("auto", N(published + pending)), ("published", N(published)), ("pending", N(pending)));
        WipeText.Text = kept == 0
            ? Loc.Format("Clips.Reextract.WipeNone", ("total", N(clips.Count)))
            : Loc.Format("Clips.Reextract.WipeText", ("total", N(clips.Count)), ("kept", N(kept)));
        Loaded += (_, _) => CancelButton.Focus();
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    /// <summary>The Library after the reset, or null when cancelled.</summary>
    public ClipLibraryDto? Result { get; private set; }

    async void ActionClick(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        Action.IsEnabled = CancelButton.IsEnabled = KeepOption.IsEnabled = WipeOption.IsEnabled = false;
        ErrorText.Visibility = Visibility.Collapsed;
        LoadingText.Visibility = Visibility.Visible;
        try
        {
            Result = await _shell.Client.ReextractLibraryAsync(_project, KeepOption.IsChecked == true);
            _busy = false;
            DialogResult = true;
        }
        catch (HostApiException ex)
        {
            LoadingText.Visibility = Visibility.Collapsed;
            ErrorText.Message = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
            ErrorText.Visibility = Visibility.Visible;
            _busy = false;
            Action.IsEnabled = CancelButton.IsEnabled = KeepOption.IsEnabled = WipeOption.IsEnabled = true;
        }
    }

    void Drag(object sender, MouseButtonEventArgs e) => DragMove();

    void Cancel(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
