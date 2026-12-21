using System.IO;
using System.Windows;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>«Duplicar…» (M5, D253): the copy's name and the parts it takes (185 A), then its progress with «Cancelar» and what it has once
/// it is ready (186 A). The voices need the sources and the clips need the other three parts; a part chosen before one it needs was
/// taken off comes back with it.</summary>
public partial class DuplicateProjectDialog : Window
{
    static readonly HashSet<string> NameCodes =
    [
        ErrorCodes.ProjectNameEmpty, ErrorCodes.ProjectNameTooLong, ErrorCodes.ProjectNameInvalid,
        ErrorCodes.ProjectNameTaken, ErrorCodes.ProjectFolderExists,
    ];

    readonly ShellViewModel _shell;
    readonly ProjectDto _project;
    readonly bool _open;
    ProjectDuplicateInfoDto? _info;
    string _root = "";
    bool _wantsVoices = true;
    bool _wantsClips;
    bool _busy;
    /// <summary>The marks are being set by the dialog itself (also while it is built), not by the user.</summary>
    bool _setting = true;

    /// <param name="open">The project is the open one, so opening its copy stops its work.</param>
    public DuplicateProjectDialog(ShellViewModel shell, ProjectDto project, bool open)
    {
        _shell = shell;
        _project = project;
        _open = open;
        InitializeComponent();
        Heading.Text = Title = Loc.Format("Duplicate.Title", ("name", project.Name));
        HintText.Text = Loc.Format("Duplicate.NameHint", ("name", project.Name));
        NameBox.MaxLength = ProjectNaming.MaxLength;
        NameBox.Text = CopyName(project.Name, []);
        _setting = false;
        UpdateState();
        Loaded += async (_, _) => await LoadAsync();
        MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        Closed += (_, _) => _shell.DuplicateProgress -= ShowProgress;
        // A copy being made ends or is cancelled before the dialog can close.
        Closing += (_, e) => e.Cancel = _busy;
    }

    /// <summary>The copy, once it is made.</summary>
    public ProjectDto? Result { get; private set; }
    /// <summary>«Abrir la copia».</summary>
    public bool OpenResult { get; private set; }

    /// <summary>What each part holds, as the Host says when the dialog opens.</summary>
    public ProjectDuplicateInfoDto? Info
    {
        get => _info;
        set
        {
            _info = value;
            UpdateState();
        }
    }

    async Task LoadAsync()
    {
        NameBox.Focus();
        NameBox.SelectAll();
        try
        {
            var suggested = NameBox.Text;
            Info = await _shell.Client.DuplicateInfoAsync(_project.Id);
            _root = (await _shell.Client.LibraryAsync()).Root ?? "";
            var name = CopyName(_project.Name, (await _shell.Client.ProjectsAsync()).Select(p => p.Name).ToList());
            // Not over what was typed meanwhile.
            if (name != suggested && NameBox.Text == suggested)
            {
                NameBox.Text = name;
                NameBox.SelectAll();
            }
            var templates = (await _shell.Client.TemplatesAsync()).Where(t => t.CategoryCount > 0).Select(t => new TemplateChoice(t)).ToList();
            var first = await _shell.Client.SuggestedTemplateAsync();
            Templates.ItemsSource = templates;
            Templates.SelectedItem = templates.FirstOrDefault(t => t.Dto.Id == _project.Template?.TemplateId)
                ?? templates.FirstOrDefault(t => t.Dto.Id == first) ?? templates.FirstOrDefault();
        }
        catch (HostApiException ex)
        {
            ShowError(ex);
        }
        UpdateState();
    }

    /// <summary>«Futurama (copia)», or «Futurama (copia 2)» when that name is taken, within a name's length.</summary>
    internal static string CopyName(string name, IReadOnlyCollection<string> taken)
    {
        for (var n = 1; ; n++)
        {
            string Named(string original) => n == 1
                ? Loc.Format("Duplicate.CopyName", ("name", original))
                : Loc.Format("Duplicate.CopyNameNumbered", ("name", original), ("n", n));
            var copy = Named(name);
            if (copy.Length > ProjectNaming.MaxLength) copy = Named(name[..Math.Max(1, name.Length - (copy.Length - ProjectNaming.MaxLength))].TrimEnd());
            if (!taken.Contains(copy, StringComparer.CurrentCultureIgnoreCase)) return copy;
        }
    }

    // ------------------------------------------------------------------ 185 A: the parts

    bool TakesSources => SourcesPart.IsChecked == true;
    bool TakesSettings => SettingsPart.IsChecked == true;
    bool TakesVoices => VoicesPart.IsChecked == true;
    bool TakesClips => ClipsPart.IsChecked == true;

    void PartsChanged(object sender, RoutedEventArgs e)
    {
        if (_setting) return;
        if (sender == VoicesPart) _wantsVoices = TakesVoices;
        if (sender == ClipsPart) _wantsClips = TakesClips;
        UpdateState();
    }

    void UpdateState()
    {
        _setting = true;
        VoicesPart.IsEnabled = TakesSources;
        VoicesPart.IsChecked = TakesSources && _wantsVoices;
        ClipsPart.IsEnabled = TakesSources && TakesSettings && TakesVoices;
        ClipsPart.IsChecked = ClipsPart.IsEnabled && _wantsClips;
        _setting = false;
        TemplateRow.Visibility = TakesSettings ? Visibility.Collapsed : Visibility.Visible;
        ShowCover();

        SourcesText.Text = Loc.Text(TakesSources ? "Duplicate.Sources.On" : "Duplicate.Sources.Off");
        SettingsText.Text = Loc.Text(TakesSettings ? "Duplicate.Settings.On" : "Duplicate.Settings.Off");
        VoicesText.Text = Loc.Text(!TakesSources ? "Duplicate.VoicesPart.Needs" : TakesVoices ? "Duplicate.VoicesPart.On" : "Duplicate.VoicesPart.Off");
        ClipsText.Text = Loc.Text(!ClipsPart.IsEnabled ? "Duplicate.ClipsPart.Needs" : TakesClips ? "Duplicate.ClipsPart.On" : "Duplicate.ClipsPart.Off");
        if (_info is { } info)
        {
            SourcesMeta.Text = info.Sources == 0 ? Loc.Text("Duplicate.Sources.None") : string.Join(" · ",
                info.Folders == info.Sources ? Loc.Plural("Duplicate.Folders", info.Folders) : Loc.Plural("Project.Sources.Count", info.Sources),
                Loc.Plural("Voices.Count.Files", info.Files), SourceText.Total(info.DurationMs));
            SettingsMeta.Text = TemplateLine("Duplicate.Settings.Meta", info.Template) ?? Loc.Text("Duplicate.Settings.NoTemplate");
            VoicesMeta.Text = info.Voices == 0 ? Loc.Text("Duplicate.VoicesPart.None")
                : Loc.Plural("Duplicate.Voices", info.Voices) + " · " + Loc.Plural("Voices.References.Line", info.References);
            ClipsMeta.Text = info.Clips == 0 ? Loc.Text("Duplicate.ClipsPart.None") : Loc.Plural("Duplicate.Clips", info.Clips) + " · " + Display.Bytes(info.ClipBytes);
        }
        UpdateSize();
        Confirm.IsEnabled = !_busy && _info is not null && (TakesSources || TakesSettings) && RoomText.Visibility != Visibility.Visible;
    }

    static string? TemplateLine(string key, ProjectTemplateDto? template) =>
        template is { TemplateDeleted: false } t ? Loc.Format(key, ("template", t.Name), ("on", t.EnabledCount), ("total", t.CategoryCount)) : null;

    void UpdateSize()
    {
        TakesText.Text = TakesNote.Text = "";
        RoomText.Visibility = Visibility.Collapsed;
        if (_info is not { } info) return;
        var bytes = CopyBytes(info);
        TakesText.Text = bytes < 1024 * 1024 ? Loc.Text("Duplicate.Takes.Little") : Loc.Format("Duplicate.Takes.Size", ("size", Display.Bytes(bytes)));
        if (TakesSources && info.AudioBytes > 0)
            TakesNote.Text = "  " + Loc.Format(info.AudioShared ? "Duplicate.Takes.Shared" : "Duplicate.Takes.Copied", ("size", Display.Bytes(info.AudioBytes)));
        if (info.FreeBytes is not { } free || free >= bytes) return;
        RoomText.Text = Loc.Format("Duplicate.NoRoom", ("drive", info.DriveName ?? _root), ("free", Display.Bytes(free)));
        RoomText.Visibility = Visibility.Visible;
    }

    long CopyBytes(ProjectDuplicateInfoDto info) =>
        (TakesSources ? info.DataBytes + (info.AudioShared ? 0 : info.AudioBytes) : 0) + (TakesClips ? info.ClipBytes : 0);

    void NameChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        ShowError(null);
        ShowCover();
        var name = NameBox.Text.Trim();
        var folder = name.Length == 0 ? "…" : ProjectNaming.FolderName(name);
        FolderText.Text = Loc.Format("Common.LibraryFolder", ("folder", folder));
        FolderText.ToolTip = _root.Length == 0 ? null : Path.Combine(_root, folder);
    }

    /// <summary>The copy's cover: the project's own goes with the settings; otherwise the name's initials.</summary>
    void ShowCover()
    {
        var name = NameBox.Text.Trim();
        foreach (var cover in new[] { Preview, RunningCover })
        {
            cover.Initials = name.Length == 0 ? "?" : Display.Initials(name);
            cover.Background = Display.CoverBrush(name);
            cover.Image = SettingsPart.IsChecked == true ? _shell.Covers.Of(_project, ShowCover) : null;
        }
    }

    void ShowError(HostApiException? ex)
    {
        Hint.SetInvalid(NameBox, ex is not null && NameCodes.Contains(ex.Code));
        ErrorText.Visibility = ex is null ? Visibility.Collapsed : Visibility.Visible;
        if (ex is null) return;
        ErrorText.Message = NameCodes.Contains(ex.Code)
            ? Display.ErrorHelp(ex.Code, ex.Error.Args)
            : Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
    }

    // ------------------------------------------------------------------ 186 A: the copy

    async void ConfirmClick(object sender, RoutedEventArgs e)
    {
        if (_busy || _info is not { } info) return;
        _busy = true;
        ShowError(null);
        var name = NameBox.Text;
        var request = new ProjectDuplicateRequest(name, TakesSources, TakesSettings, TakesVoices, TakesClips,
            TakesSettings ? null : (Templates.SelectedItem as TemplateChoice)?.Dto.Id);
        ShowRunning(info);
        _shell.DuplicateProgress += ShowProgress;
        try
        {
            Result = await _shell.Client.DuplicateProjectAsync(_project.Id, request);
            _busy = false;
            ShowDone(Result);
        }
        catch (HostApiException ex)
        {
            _busy = false;
            // A progress event that arrives late must not bring its panel back.
            _shell.DuplicateProgress -= ShowProgress;
            if (ex.Code == ErrorCodes.ProjectCopyCancelled)
            {
                DialogResult = false;
                return;
            }
            ShowPanel(ChoosePanel, Loc.Format("Duplicate.Title", ("name", _project.Name)));
            ShowError(ex);
            // The disk may be another now, and the parts as they are.
            try { _info = await _shell.Client.DuplicateInfoAsync(_project.Id); }
            catch (HostApiException) { }
            UpdateState();
            NameBox.Focus();
        }
        finally
        {
            _shell.DuplicateProgress -= ShowProgress;
        }
    }

    void ShowRunning(ProjectDuplicateInfoDto info)
    {
        ShowPanel(RunningPanel, Loc.Format("Duplicate.Running.Title", ("name", _project.Name)));
        ShowCover();
        RunningName.Text = NameBox.Text.Trim();
        RunningParts.Text = string.Join(" · ", new[]
        {
            TakesSources ? "Duplicate.Sources.Title" : null, TakesSettings ? "Duplicate.Settings.Title" : null,
            TakesVoices ? "Duplicate.VoicesPart.Title" : null, TakesClips ? "Duplicate.ClipsPart.Title" : null,
        }.OfType<string>().Select(Loc.Text));
        RunningStage.Text = Loc.Text("Duplicate.Running.data");
        RunningPercent.Text = RunningFiles.Text = "";
        Progress.Value = 0;
        var note = Loc.Format("Duplicate.Running.Note", ("name", _project.Name));
        if (TakesSources && !info.AudioShared && info.AudioBytes > 0)
            note = Loc.Format("Duplicate.Running.NotShared", ("drive", info.DriveName ?? _root)) + " " + note;
        RunningNote.Text = note;
        CancelCopy.IsEnabled = true;
        CancelCopy.Focus();
    }

    /// <summary>186 A1: the copy being made, as the Host tells it.</summary>
    public void ShowProgress(DuplicateProgress progress)
    {
        if (progress.Project != _project.Id || _info is not { } info || DonePanel.Visibility == Visibility.Visible) return;
        if (RunningPanel.Visibility != Visibility.Visible) ShowRunning(info);
        var percent = progress.TotalBytes > 0 ? 100.0 * progress.DoneBytes / progress.TotalBytes : 0;
        // The last steps have no measure of their own: the bar waits just before its end.
        Progress.Value = Math.Clamp(percent, 0, 99);
        RunningPercent.Text = Loc.Format("Voices.Meter.Percent", ("percent", Display.Percent(Progress.Value)));
        if (CancelCopy.IsEnabled) RunningStage.Text = Loc.Text("Duplicate.Running." + progress.Stage);
        RunningFiles.Text = progress.TotalFiles == 0 ? "" : Loc.Format("Duplicate.Running.Files",
            ("done", progress.DoneFiles.ToString("N0", Loc.Instance.Culture)), ("total", progress.TotalFiles.ToString("N0", Loc.Instance.Culture)),
            ("doneSize", Display.Bytes(progress.DoneBytes)), ("totalSize", Display.Bytes(progress.TotalBytes)));
    }

    async void CancelCopyClick(object sender, RoutedEventArgs e)
    {
        CancelCopy.IsEnabled = false;
        RunningStage.Text = Loc.Text("Duplicate.Running.Cancelling");
        try { await _shell.Client.CancelDuplicateAsync(_project.Id); }
        catch (HostApiException) { CancelCopy.IsEnabled = true; }
    }

    /// <summary>186 A2: what the copy has.</summary>
    public void ShowDone(ProjectDto copy)
    {
        ShowPanel(DonePanel, Loc.Format("Duplicate.Done.Title", ("name", copy.Name)));
        var lines = new List<string>();
        if (TakesSources && _info is { Files: > 0 } info) lines.Add(Loc.Plural("Duplicate.Done.Files", info.Files));
        if (TemplateLine("Duplicate.Done.Settings", copy.Template) is { } template) lines.Add(template);
        if (copy.VoiceCount > 0) lines.Add(Loc.Plural("Duplicate.Done.Voices", copy.VoiceCount));
        if (copy.ClipCount > 0) lines.Add(Loc.Plural("Duplicate.Done.Clips", copy.ClipCount));
        DoneLines.ItemsSource = lines;
        var notes = new List<string>();
        if (copy.SourceCount == 0) notes.Add(Loc.Text("Duplicate.Done.NoSources"));
        else if (copy.ClipCount == 0) notes.Add(Loc.Text("Duplicate.Done.NoClips"));
        if (_open) notes.Add(Loc.Format("Duplicate.Done.Switch", ("name", _project.Name)));
        DoneNote.Text = string.Join(" ", notes);
        DoneNote.Visibility = notes.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        OpenButton.IsDefault = true;
        OpenButton.Focus();
    }

    void ShowPanel(FrameworkElement panel, string heading)
    {
        var height = ActualHeight;
        Heading.Text = heading;
        foreach (var one in new FrameworkElement[] { ChoosePanel, RunningPanel, DonePanel })
            one.Visibility = one == panel ? Visibility.Visible : Visibility.Collapsed;
        CloseButton.Visibility = panel == RunningPanel ? Visibility.Collapsed : Visibility.Visible;
        // The window takes the new height from its middle, where it opened.
        if (IsVisible)
        {
            UpdateLayout();
            Top += (height - ActualHeight) / 2;
        }
        // Enter confirms only what is shown.
        Confirm.IsDefault = panel == ChoosePanel;
    }

    void OpenClick(object sender, RoutedEventArgs e)
    {
        OpenResult = true;
        DialogResult = true;
    }

    void CloseClick(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = Result is not null;
    }
}
