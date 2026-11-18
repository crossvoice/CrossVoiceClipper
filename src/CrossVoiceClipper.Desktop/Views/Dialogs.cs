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

    static Window Owner => Application.Current.MainWindow;

    public Task<ProjectDto?> CreateProjectAsync(ShellViewModel shell) => Task.FromResult(ShowName(shell, null));

    public Task<ProjectDto?> RenameProjectAsync(ShellViewModel shell, ProjectDto project) => Task.FromResult(ShowName(shell, project));

    public Task<bool> DeleteProjectAsync(ShellViewModel shell, ProjectDto project) =>
        Task.FromResult(Modal(shell, new DeleteProjectDialog(shell, project)) == true);

    public Task<bool> ChangeLibraryAsync(ShellViewModel shell) =>
        Task.FromResult(Modal(shell, new ChangeLibraryDialog(shell)) == true);

    public Task<bool> RemoveModelAsync(ShellViewModel shell, LlmDto model) =>
        Task.FromResult(Modal(shell, new RemoveModelDialog(shell, model)) == true);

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

    /// <summary>A confirmation that runs <paramref name="run"/> itself and shows a failure in place.</summary>
    public Task<bool> ConfirmAsync(ShellViewModel shell, string caption, string question, string consequence, string action, bool danger, Func<Task> run) =>
        Task.FromResult(Modal(shell, new ConfirmDialog(caption, question, consequence, action, danger, run)) == true);

    public void ShowDiagnostics(ShellViewModel shell)
    {
        if (_diagnostics is { IsLoaded: true })
        {
            if (_diagnostics.WindowState == WindowState.Minimized) _diagnostics.WindowState = WindowState.Normal;
            _diagnostics.Activate();
            return;
        }
        _diagnostics = new DiagnosticsWindow(shell) { Owner = Owner };
        _diagnostics.Closed += (_, _) => _diagnostics = null;
        _diagnostics.Show();
    }

    public string? PickFolder(string title, string? initial)
    {
        var dialog = new OpenFolderDialog { Title = title, Multiselect = false };
        var existing = initial;
        while (!string.IsNullOrEmpty(existing) && !Directory.Exists(existing)) existing = Path.GetDirectoryName(existing);
        if (!string.IsNullOrEmpty(existing)) dialog.InitialDirectory = existing;
        return dialog.ShowDialog(Owner) == true ? dialog.FolderName : null;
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
        shell.Dimmed = true;
        try { return dialog.ShowDialog(); }
        finally { shell.Dimmed = false; }
    }
}
