using System.Windows;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>Deletes a project after a confirmation (D58): its folder goes to the Recycle Bin.
/// When the folder cannot go there, the dialog says so and offers a permanent delete instead.</summary>
public partial class DeleteProjectDialog : Window
{
    readonly ShellViewModel _shell;
    readonly ProjectDto _project;
    bool _permanent;
    bool _busy;

    public DeleteProjectDialog(ShellViewModel shell, ProjectDto project)
    {
        _shell = shell;
        _project = project;
        InitializeComponent();
        Question.Text = Loc.Format("Delete.Question", ("name", project.Name));
        Consequence.Text = Loc.Text("Delete.Consequence");
        FolderText.Text = Loc.Format("Common.LibraryFolder", ("folder", project.FolderName));
        ActionText.Text = Loc.Text("Delete.Checking");
        Loaded += async (_, _) =>
        {
            CancelButton.Focus();
            await CheckAsync();
        };
        // Once the delete has started, it finishes; Esc, Cancel and close wait for it.
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    async Task CheckAsync()
    {
        try
        {
            var check = await _shell.Client.CheckDeleteAsync(_project.Id);
            SummaryText.Text = Loc.Plural("Delete.Summary", check.FileCount, ("size", Display.Bytes(check.SizeBytes)));
            _permanent = !check.FitsRecycleBin;
            if (_permanent)
            {
                Consequence.Text = Loc.Format(check.ReasonCode == ErrorCodes.RecycleBinTooLarge ? "Delete.Permanent.TooLarge" : "Delete.Permanent.Unavailable",
                    ("size", Display.Bytes(check.SizeBytes)));
                Consequence.Foreground = (System.Windows.Media.Brush)FindResource("Clipper.Warning");
            }
            ActionText.Text = Loc.Text(_permanent ? "Delete.Permanent.Action" : "Delete.Action");
            Action.IsEnabled = true;
        }
        catch (HostApiException ex)
        {
            ShowError(ex);
        }
    }

    async void ActionClick(object sender, RoutedEventArgs e)
    {
        _busy = true;
        Action.IsEnabled = CancelButton.IsEnabled = false;
        try
        {
            await _shell.Client.DeleteProjectAsync(_project.Id, _permanent);
            _busy = false;
            DialogResult = true;
            return;
        }
        catch (HostApiException ex)
        {
            ShowError(ex);
            _busy = false;
            CancelButton.IsEnabled = true;
            // The Recycle Bin capacity can change between the check and the delete.
            if (ex.Code is ErrorCodes.RecycleBinTooLarge or ErrorCodes.RecycleBinUnavailable) await CheckAsync();
            else Action.IsEnabled = true;
        }
    }

    void ShowError(HostApiException ex)
    {
        ErrorText.Message = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        ErrorText.Visibility = Visibility.Visible;
    }

    void Drag(object sender, MouseButtonEventArgs e) => DragMove();

    void Cancel(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
