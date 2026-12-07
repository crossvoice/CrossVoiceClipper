using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

public partial class ChangeLibraryDialog : Window
{
    readonly ShellViewModel _shell;
    readonly DispatcherTimer _check;
    LibraryDto? _current;
    LibraryCheckDto? _result;
    bool _busy;

    public ChangeLibraryDialog(ShellViewModel shell)
    {
        _shell = shell;
        InitializeComponent();
        _check = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _check.Tick += async (_, _) => { _check.Stop(); await CheckAsync(); };
        Loaded += async (_, _) =>
        {
            PathBox.Focus();
            try { _current = await _shell.Client.LibraryAsync(); }
            catch (HostApiException ex) { ShowError(ex); }
            UpdateTexts();
        };
        MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed && !_busy) DragMove(); };
        Closed += (_, _) => _shell.LibraryMoveProgress -= OnProgress;
        // A move in progress finishes or undoes itself; the dialog stays until then.
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    bool CanMove => _current is { Available: true };
    LibraryChangeMode Mode => MoveOption.IsChecked == true ? LibraryChangeMode.Move : LibraryChangeMode.Switch;

    void UpdateTexts()
    {
        var count = _current?.ProjectCount ?? 0;
        Question.Text = Loc.Plural("ChangeLibrary.Question", count);
        MoveText.Text = Loc.Format("ChangeLibrary.Move.Text", ("size", Display.Bytes(_current?.UsedBytes ?? 0)));
        SwitchText.Text = Loc.Format("ChangeLibrary.Switch.Text", ("path", _current?.Root ?? ""));
        if (!CanMove)
        {
            MoveOption.IsEnabled = false;
            SwitchOption.IsChecked = true;
        }
        UpdateState();
    }

    void PathChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        _result = null;
        ErrorText.Visibility = Visibility.Collapsed;
        UpdateState();
        _check.Stop();
        _check.Start();
    }

    void Pick(object sender, RoutedEventArgs e)
    {
        var picked = _shell.Dialogs.PickFolder(Loc.Text("ChangeLibrary.Title"), PathBox.Text.Length > 0 ? PathBox.Text : _current?.Root);
        if (picked is not null) PathBox.Text = picked;
    }

    void ModeChanged(object sender, RoutedEventArgs e) => UpdateState();

    async Task CheckAsync()
    {
        if (PathBox.Text.Trim().Length == 0) { _result = null; UpdateState(); return; }
        try { _result = await _shell.Client.CheckLibraryAsync(PathBox.Text); }
        catch (HostApiException ex) { _result = null; ShowError(ex); }
        UpdateState();
    }

    void UpdateState()
    {
        if (!IsLoaded) return;
        ConfirmText.Text = Loc.Text(Mode == LibraryChangeMode.Move ? "ChangeLibrary.Move.Action" : "ChangeLibrary.Switch.Action");
        string? note = null;
        if (!CanMove) note = Loc.Text("ChangeLibrary.MoveUnavailable");
        if (_result is null)
        {
            CheckRow.Visibility = Visibility.Collapsed;
            Confirm.IsEnabled = false;
        }
        else
        {
            CheckRow.Visibility = Visibility.Visible;
            var problem = _result.ProblemCode;
            WritablePill.Kind = problem is null ? PillKind.Ok : PillKind.Err;
            WritablePill.Text = problem is null ? Loc.Text("Common.Writable") : Display.ErrorTitle(problem);
            var contents = _result.IsEmpty ? Loc.Text("ChangeLibrary.Empty") : Loc.Plural("ChangeLibrary.Found", _result.ProjectsFound);
            CheckText.Text = Loc.Format("Common.DriveFree", ("drive", _result.DriveName ?? ""), ("free", Display.Bytes(_result.FreeBytes))) + " · " + contents;
            if (_result.SameAsCurrent) note = Loc.Text("ChangeLibrary.Same");
            else if (Mode == LibraryChangeMode.Move && _result.MoveConflicts.Count > 0)
                note = Loc.Format("ChangeLibrary.Conflicts", ("names", string.Join(", ", _result.MoveConflicts)));
            Confirm.IsEnabled = !_busy && problem is null && !_result.SameAsCurrent
                && (Mode == LibraryChangeMode.Switch || (CanMove && _result.MoveConflicts.Count == 0));
        }
        NoteText.Text = note ?? "";
        NoteText.Visibility = note is null ? Visibility.Collapsed : Visibility.Visible;
    }

    async void ConfirmClick(object sender, RoutedEventArgs e)
    {
        _busy = true;
        Confirm.IsEnabled = CancelButton.IsEnabled = CloseButton.IsEnabled = PathBox.IsEnabled = false;
        MoveOption.IsEnabled = SwitchOption.IsEnabled = false;
        if (Mode == LibraryChangeMode.Move)
        {
            _shell.LibraryMoveProgress -= OnProgress;
            _shell.LibraryMoveProgress += OnProgress;
            ProgressPanel.Visibility = Visibility.Visible;
        }
        try
        {
            await _shell.Client.ChangeLibraryAsync(new LibraryChangeRequest(PathBox.Text, Mode));
            DialogResult = true;
        }
        catch (HostApiException ex)
        {
            ShowError(ex);
            _busy = false;
            CancelButton.IsEnabled = CloseButton.IsEnabled = PathBox.IsEnabled = true;
            MoveOption.IsEnabled = CanMove;
            SwitchOption.IsEnabled = true;
            ProgressPanel.Visibility = Visibility.Collapsed;
            UpdateState();
        }
    }

    void OnProgress(int done, int total, string? project)
    {
        Progress.Value = total == 0 ? 1 : (double)done / total;
        ProgressText.Text = project is null
            ? Loc.Text("ChangeLibrary.Finishing")
            : Loc.Format("ChangeLibrary.Progress", ("project", project), ("done", done + 1), ("total", total));
    }

    void ShowError(HostApiException ex)
    {
        ErrorText.Message = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        ErrorText.Visibility = Visibility.Visible;
    }

    void Cancel(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
