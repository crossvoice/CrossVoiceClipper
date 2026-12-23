using System.Diagnostics;
using System.IO;
using System.Windows;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Contracts;
using Microsoft.Win32;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>Opens the dialogs and shell actions the view models need. Modal dialogs darken
/// the main window while they are open.</summary>
public sealed class Dialogs
{
    DiagnosticsWindow? _diagnostics;

    /// <summary>S10: whether the diagnostics window is open, so its new errors count as seen.</summary>
    public bool DiagnosticsOpen => _diagnostics is { IsLoaded: true, WindowState: not WindowState.Minimized };

    static Window Owner => Application.Current.MainWindow;

    /// <summary>V3 (247): a dialog is never wider or taller than the monitor its owner is on, less a margin (the licences' 1100 on a monitor
    /// turned upright).</summary>
    static void Fit(Window dialog)
    {
        if (dialog.Owner is not { } owner || Services.WindowPlacement.WorkArea(owner) is not { } area) return;
        dialog.MaxWidth = Math.Max(400, area.Width - 48);
        dialog.MaxHeight = Math.Max(300, area.Height - 48);
        if (!double.IsNaN(dialog.Width) && dialog.Width > dialog.MaxWidth) dialog.Width = dialog.MaxWidth;
        if (!double.IsNaN(dialog.Height) && dialog.Height > dialog.MaxHeight) dialog.Height = dialog.MaxHeight;
    }

    public Task<ProjectDto?> CreateProjectAsync(ShellViewModel shell) => Task.FromResult(ShowName(shell, null));

    public Task<ProjectDto?> RenameProjectAsync(ShellViewModel shell, ProjectDto project) => Task.FromResult(ShowName(shell, project));

    /// <summary>«Editar portada» (183 A, D254): the project with its new cover, or without it; null when nothing changed.</summary>
    public Task<ProjectDto?> EditCoverAsync(ShellViewModel shell, ProjectDto project)
    {
        var dialog = new ProjectCoverDialog(shell, project);
        return Task.FromResult(Modal(shell, dialog) == true ? dialog.Result : null);
    }

    /// <summary>«Duplicar…» (185 A and 186 A, D253): the copy, or null when none was made, and whether to open it;
    /// <paramref name="open"/> says the project is the open one.</summary>
    public Task<(ProjectDto? Copy, bool Open)> DuplicateProjectAsync(ShellViewModel shell, ProjectDto project, bool open)
    {
        var dialog = new DuplicateProjectDialog(shell, project, open);
        Modal(shell, dialog);
        return Task.FromResult((dialog.Result, dialog.OpenResult));
    }

    public Task<bool> DeleteProjectAsync(ShellViewModel shell, ProjectDto project) =>
        Task.FromResult(Modal(shell, new DeleteProjectDialog(shell, project)) == true);

    public Task<bool> ChangeLibraryAsync(ShellViewModel shell) =>
        Task.FromResult(Modal(shell, new ChangeLibraryDialog(shell)) == true);

    public Task<bool> RemoveModelAsync(ShellViewModel shell, LlmDto model) =>
        Task.FromResult(Modal(shell, new RemoveModelDialog(shell, model)) == true);

    /// <summary>S8 (82 B): a new, duplicated or edited export profile; true when the profiles changed.</summary>
    public Task<bool> EditExportProfileAsync(ShellViewModel shell, ExportProfileDto? edit, ExportProfileDto? copyFrom, IReadOnlyList<ExportProfileDto> existing)
    {
        var dialog = new ExportProfileDialog(shell, edit, copyFrom, existing);
        Modal(shell, dialog);
        return Task.FromResult(dialog.Changed);
    }

    /// <summary>A new template, empty or a copy (screen 31, sheet case 2); with
    /// <paramref name="copyFrom"/>, a duplicate of that template.</summary>
    public Task<TemplateDetailDto?> NewTemplateAsync(ShellViewModel shell, TemplateSummaryDto? copyFrom)
    {
        var dialog = new TemplateNameDialog(shell, copyFrom, null);
        return Task.FromResult(Modal(shell, dialog) == true ? dialog.Result : null);
    }

    public Task<TemplateDetailDto?> RenameTemplateAsync(ShellViewModel shell, TemplateSummaryDto template)
    {
        var dialog = new TemplateNameDialog(shell, null, template);
        return Task.FromResult(Modal(shell, dialog) == true ? dialog.Result : null);
    }

    public Task<CategoryAddedDto?> AddCategoryAsync(ShellViewModel shell, TemplateDetailDto template)
    {
        var dialog = new AddCategoryDialog(shell, template);
        return Task.FromResult(Modal(shell, dialog) == true ? dialog.Result : null);
    }

    /// <summary>«Cambiar plantilla» (D82): the project's categories after the change, or null.</summary>
    public Task<ProjectCategoriesDto?> ChangeTemplateAsync(ShellViewModel shell, Guid project, string projectName, ProjectTemplateDto current)
    {
        var dialog = new ChangeTemplateDialog(shell, project, projectName, current);
        return Task.FromResult(Modal(shell, dialog) == true ? dialog.Result : null);
    }

    /// <summary>«+ Añadir personaje» in the Voices tab (51 A); the new character, or null.</summary>
    public Task<VoiceDto?> AddVoiceAsync(ShellViewModel shell, Guid project)
    {
        var dialog = new VoiceNameDialog(shell, project, null);
        return Task.FromResult(Modal(shell, dialog) == true ? dialog.Result : null);
    }

    public Task<VoiceDto?> RenameVoiceAsync(ShellViewModel shell, Guid project, VoiceDto voice)
    {
        var dialog = new VoiceNameDialog(shell, project, voice);
        return Task.FromResult(Modal(shell, dialog) == true ? dialog.Result : null);
    }

    /// <summary>A confirmation that runs <paramref name="run"/> itself and shows a failure in place;
    /// <paramref name="cancel"/> names the default button when «Cancelar» would be ambiguous (S5:
    /// «Seguir extrayendo»).</summary>
    public Task<bool> ConfirmAsync(ShellViewModel shell, string caption, string question, string consequence, string action, bool danger, Func<Task> run,
        string? cancel = null) =>
        Task.FromResult(Modal(shell, new ConfirmDialog(caption, question, consequence, action, danger, run, cancel)) == true);

    /// <summary>A confirmation with a choice its action depends on; the action gets the chosen option's index.</summary>
    public Task<bool> ConfirmChoiceAsync(ShellViewModel shell, string caption, string question, string action, bool danger, string choiceLabel,
        IReadOnlyList<string> choices, Func<int, string> consequenceFor, Func<int, Task> run) =>
        Task.FromResult(Modal(shell, new ConfirmDialog(caption, question, action, danger, choiceLabel, choices, consequenceFor, run)) == true);

    /// <summary>M1 (175 A): «Hay un modelo recomendado nuevo»; the models after «Descargar y usar», or null for «Ahora no».</summary>
    public Task<ModelsDto?> OfferRecommendedAsync(ShellViewModel shell, ModelsDto models)
    {
        var dialog = new OfferRecommendedDialog(shell, models);
        return Task.FromResult(Modal(shell, dialog) == true ? dialog.Result : null);
    }

    /// <summary>N2 (160, D213): «Antes de componer frases», when automatic composition is turned on for the first time.</summary>
    public void ShowComposerNotice(ShellViewModel shell) => Modal(shell, new ComposerNoticeDialog());

    /// <summary>«Volver a extraer toda la Biblioteca» (D109): the Library after the reset, or null when cancelled.</summary>
    public Task<ClipLibraryDto?> ReextractLibraryAsync(ShellViewModel shell, Guid project, string projectName, ClipLibraryDto library)
    {
        var dialog = new ReextractLibraryDialog(shell, project, projectName, library);
        return Task.FromResult(Modal(shell, dialog) == true ? dialog.Result : null);
    }

    /// <summary>D235 «Quitar del proyecto…»: the sources after keeping or removing the files, or null when nothing changed.</summary>
    public Task<ProjectSourcesDto?> RemoveSourceItemsAsync(ShellViewModel shell, Guid project, SourceDto source, IReadOnlyList<SourceItemDto> files)
    {
        var dialog = new RemoveSourceItemsDialog(shell, project, source, files);
        return Task.FromResult(Modal(shell, dialog) == true ? dialog.Result : null);
    }

    /// <summary>The add dialog (42 A); <paramref name="link"/> opens it on the link, filled in.</summary>
    public Task<SourcesAddedDto?> AddSourceAsync(ShellViewModel shell, Guid project, string? link)
    {
        var dialog = new AddSourceDialog(shell, this, project, link);
        return Task.FromResult(Modal(shell, dialog) == true ? dialog.Result : null);
    }

    /// <summary>S9 (91 A): files or a folder that bring several audio tracks, dropped, pasted or picked on the page, open
    /// «Añadir fuente» at its track step.</summary>
    public Task<SourcesAddedDto?> AddSourceTracksAsync(ShellViewModel shell, Guid project, SourceKind kind, IReadOnlyList<string> paths, TrackProbeDto probe)
    {
        var dialog = new AddSourceDialog(shell, this, project, kind, paths, probe);
        return Task.FromResult(Modal(shell, dialog) == true ? dialog.Result : null);
    }

    /// <summary>Video and audio files; several at once make one source each.</summary>
    public IReadOnlyList<string> PickMediaFiles(string title, Window? owner = null)
    {
        var dialog = new OpenFileDialog
        {
            Title = title, Multiselect = true, CheckFileExists = true,
            Filter = Localization.Loc.Text("Sources.Add.Filter") + "|" + MediaPattern + "|" + Localization.Loc.Text("Sources.Add.FilterAll") + "|*.*",
        };
        return dialog.ShowDialog(owner ?? Owner) == true ? dialog.FileNames : [];
    }

    // The extensions the Engine accepts (Domain.MediaFiles).
    const string MediaPattern = "*.mp4;*.mkv;*.avi;*.mov;*.webm;*.m4v;*.wmv;*.flv;*.ts;*.mts;*.m2ts;*.mpg;*.mpeg;*.3gp;*.ogv;"
        + "*.mp3;*.wav;*.flac;*.m4a;*.aac;*.ogg;*.oga;*.opus;*.wma;*.aif;*.aiff;*.mka;*.ac3;*.eac3";

    /// <summary>S11.4b (121 B): «Informar en GitHub», one at a time, over the window that opened it (the diagnostics window).</summary>
    public void ShowReport(ShellViewModel shell, Window? owner = null)
    {
        if (_report is { IsLoaded: true })
        {
            _report.Activate();
            return;
        }
        _report = new ReportWindow(shell) { Owner = owner ?? Owner };
        Fit(_report);
        shell.Dimmed = true;
        try { _report.ShowDialog(); }
        finally
        {
            shell.Dimmed = false;
            _report = null;
        }
    }

    ReportWindow? _report;

    /// <summary>S10 (103 A): opens a release's page in the browser; only an https address.</summary>
    public void OpenWebPage(Uri page)
    {
        if (page.Scheme != Uri.UriSchemeHttps) return;
        try { Process.Start(new ProcessStartInfo(page.AbsoluteUri) { UseShellExecute = true })?.Dispose(); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }
    }

    /// <summary>S11.1 (112 A, D176): Ajustes' «Ver licencias», modal over the main window.</summary>
    public void ShowLicenses(ShellViewModel shell, LicensesDto licenses) => Modal(shell, new LicensesWindow(licenses));

    public void ShowDiagnostics(ShellViewModel shell)
    {
        // S10 (101 A): opening the diagnostics clears the count of new errors next to «Incidencias».
        shell.MarkIssuesSeen();
        if (_diagnostics is { IsLoaded: true })
        {
            if (_diagnostics.WindowState == WindowState.Minimized) _diagnostics.WindowState = WindowState.Normal;
            _diagnostics.Activate();
            return;
        }
        _diagnostics = new DiagnosticsWindow(shell) { Owner = Owner };
        Fit(_diagnostics);
        _diagnostics.Closed += (_, _) =>
        {
            _diagnostics = null;
            shell.MarkIssuesSeen();
        };
        _diagnostics.Show();
    }

    public string? PickFolder(string title, string? initial, Window? owner = null)
    {
        var dialog = new OpenFolderDialog { Title = title, Multiselect = false };
        var existing = initial;
        while (!string.IsNullOrEmpty(existing) && !Directory.Exists(existing)) existing = Path.GetDirectoryName(existing);
        if (!string.IsNullOrEmpty(existing)) dialog.InitialDirectory = existing;
        return dialog.ShowDialog(owner ?? Owner) == true ? dialog.FolderName : null;
    }

    public string? PickFile(string title, string filter)
    {
        var dialog = new OpenFileDialog { Title = title, Filter = filter, Multiselect = false, CheckFileExists = true };
        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }

    public void OpenFolder(string? path)
    {
        if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return;
        Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { path }, UseShellExecute = false });
    }

    public void OpenFile(string path)
    {
        if (File.Exists(path)) Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }

    ProjectDto? ShowName(ShellViewModel shell, ProjectDto? project)
    {
        var dialog = new ProjectNameDialog(shell, project);
        return Modal(shell, dialog) == true ? dialog.Result : null;
    }

    static bool? Modal(ShellViewModel shell, Window dialog)
    {
        dialog.Owner = Owner;
        Fit(dialog);
        shell.Dimmed = true;
        try { return dialog.ShowDialog(); }
        finally { shell.Dimmed = false; }
    }
}
