using System.IO;
using System.Windows;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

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
        };
        MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        // A create or rename in progress finishes before the dialog can close.
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    public ProjectDto? Result { get; private set; }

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
                ? await _shell.Client.CreateProjectAsync(NameBox.Text)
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
