using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>M5 (D253), in Spanish and English: «Duplicar…» in both «⋯» menus and its dialog (185 A) as it opens, with the clips, without
/// the settings, without the sources, with a taken name and without room; the copy being made on a drive that cannot share the audio and
/// its end (186 A). The numbers are the mockups'; one copy goes through the real Host. Problems go to problems.txt and make the run
/// fail.</summary>
sealed partial class Renderer
{
    public async Task<int> RunDuplicateAsync(IReadOnlyList<string> languages)
    {
        Directory.CreateDirectory(output);
        var bindings = new BindingErrors();
        PresentationTraceSources.DataBindingSource.Listeners.Add(bindings);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        var data = Path.Combine(_temp, "data");
        _data = data;
        _connection = new HostConnection(data);
        var fakes = new VoiceFakes();
        var host = HostApp.Build(new ClipperHostOptions { PipeName = _connection.PipeName, Engine = fakes.Options(data) });
        await host.StartAsync();
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });
            await Client.CreateProjectAsync("Mandalorian", "squire-boy");
            var futurama = (await Client.CreateProjectAsync("Futurama", "game-communication")).Id;
            foreach (var language in languages)
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                await Settle(800);
                await ShootDuplicateAsync(language, await Client.ProjectAsync(futurama));
            }
        }
        finally
        {
            _source?.Dispose();
            await host.StopAsync();
            await host.DisposeAsync();
            PresentationTraceSources.DataBindingSource.Listeners.Remove(bindings);
            try { Directory.Delete(_temp, recursive: true); } catch (IOException) { }
        }
        _problems.AddRange(bindings.Errors.Distinct().Select(e => "binding: " + e));
        File.WriteAllLines(Path.Combine(output, languages.Count == 1 ? $"problems-{languages[0]}.txt" : "problems.txt"), _problems);
        Console.WriteLine(_problems.Count == 0 ? "no problems" : "problems:\n" + string.Join("\n", _problems));
        return _problems.Count == 0 ? 0 : 1;
    }

    const long Megabyte = 1024 * 1024;

    async Task ShootDuplicateAsync(string language, ProjectDto project)
    {
        // The open project's «⋯» has it too.
        var page = await ProjectTabAsync(project.Id, p => p.IsSummaryTab = true);
        var more = Find<Button>(_host, b => AutomationProperties.GetAutomationId(b) == "ProjectMenu");
        var entry = more?.ContextMenu?.Items.OfType<MenuItem>().FirstOrDefault(m => AutomationProperties.GetAutomationId(m) == "ProjectMenuDuplicateOpen");
        if (entry is null || entry.Header as string != Loc.Text("Project.Menu.Duplicate")) _problems.Add($"185A1 ({language}): the open project's menu has no «Duplicar…»");
        if (!page.DuplicateCommand.CanExecute(null)) _problems.Add($"185A1 ({language}): «Duplicar…» cannot run");

        var name = Loc.Format("Duplicate.CopyName", ("name", project.Name));
        var held = new ProjectDuplicateInfoDto(project.Id, project.Name, 1, 1, 158, 64 * 3_600_000L, project.Template, 4, 115, 6_842, 1_640 * Megabyte, 138 * Megabyte,
            8_100 * Megabyte, true, "C:", 418_000 * Megabyte);
        ProjectDto? made = null;
        await DuplicateDialogAsync(project, open: false, async (dialog, holder) =>
        {
            T? Named<T>(string id) where T : DependencyObject => Find<T>(holder, e => AutomationProperties.GetAutomationId(e) == id);
            CheckBox Part(string id) => Named<CheckBox>(id) ?? throw new InvalidOperationException("no " + id);
            void Expect(string when, bool voices, bool clips, bool voicesOn, bool clipsOn)
            {
                if ((Part("DuplicateVoices").IsEnabled, Part("DuplicateClips").IsEnabled, Part("DuplicateVoices").IsChecked, Part("DuplicateClips").IsChecked)
                    != (voices, clips, (bool?)voicesOn, (bool?)clipsOn))
                    _problems.Add($"185A ({language}): {when}, the voices and clips do not follow their parts");
            }
            if (Named<TextBox>("DuplicateName")?.Text != name) _problems.Add($"185A ({language}): the name proposed is «{Named<TextBox>("DuplicateName")?.Text}»");
            if (dialog.Info is not { Sources: 0, Files: 0 }) _problems.Add($"185A ({language}): the Host does not say what the project holds");
            dialog.Info = held;
            await Settle(300);
            Expect("at first", true, true, true, false);
            Shot($"185A2-por-partes-{language}", holder);
            Part("DuplicateClips").IsChecked = true;
            await Settle(200);
            Expect("with the clips", true, true, true, true);
            Shot($"185A4-con-los-clips-{language}", holder);

            Part("DuplicateSettings").IsChecked = false;
            await Settle(300);
            Expect("without the settings", true, false, true, false);
            if (Named<ComboBox>("DuplicateTemplate") is not { IsVisible: true, SelectedItem: TemplateChoice { Dto.Id: "game-communication" } }) _problems.Add($"185A3 ({language}): the copy's template is not offered");
            Shot($"185A3-sin-los-ajustes-{language}", holder);
            Part("DuplicateSources").IsChecked = false;
            await Settle(200);
            Expect("with nothing", false, false, false, false);
            if (Named<Button>("DuplicateConfirm") is not { IsEnabled: false }) _problems.Add($"185A ({language}): a copy of nothing can be made");
            Part("DuplicateSettings").IsChecked = true;
            await Settle(200);
            Expect("without the sources", false, false, false, false);
            if (Named<Button>("DuplicateConfirm") is not { IsEnabled: true }) _problems.Add($"185A ({language}): a copy of the settings alone cannot be made");
            Shot($"185A5-sin-las-fuentes-{language}", holder);
            // What was chosen before comes back with the part it needs.
            Part("DuplicateSources").IsChecked = true;
            await Settle(200);
            Expect("with the sources again", true, true, true, true);

            dialog.Info = held with { AudioShared = false, FreeBytes = 3_000 * Megabyte, DriveName = "D:" };
            await Settle(200);
            if (Named<TextBlock>("DuplicateNoRoom") is not { IsVisible: true } || Named<Button>("DuplicateConfirm") is not { IsEnabled: false }) _problems.Add($"185A ({language}): a copy that does not fit can be made");
            Shot($"185A-no-cabe-{language}", holder);
            Part("DuplicateClips").IsChecked = false;
            dialog.Info = held with { AudioShared = false, DriveName = "D:" };
            dialog.ShowProgress(new DuplicateProgress(project.Id, "audio", 98, 158, 5_100 * Megabyte, 8_238 * Megabyte));
            await Settle(300);
            if (Named<ProgressBar>("DuplicateProgress") is not { IsVisible: true, Value: > 61 and < 62 }) _problems.Add($"186A1 ({language}): the bar does not show the copy");
            if (Named<TextBlock>("DuplicateStage")?.Text != Loc.Text("Duplicate.Running.audio")) _problems.Add($"186A1 ({language}): the stage reads «{Named<TextBlock>("DuplicateStage")?.Text}»");
            Shot($"186A1-copiando-{language}", holder);
            dialog.ShowDone(project with { Id = Guid.NewGuid(), Name = name, SourceCount = 1, VoiceCount = 4, ClipCount = 0 });
            await Settle(300);
            Shot($"186A2-lista-{language}", holder);
        });

        // Through the Host, as the dialog's button does, from the open project; a second one gets the next name.
        await DuplicateDialogAsync(project, open: true, async (dialog, holder) =>
        {
            var confirm = Find<Button>(holder, b => AutomationProperties.GetAutomationId(b) == "DuplicateConfirm");
            confirm?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            var until = Environment.TickCount64 + 15_000;
            while (dialog.Result is null && Environment.TickCount64 < until) await Settle(100);
            await Settle(300);
            made = dialog.Result;
            if (made?.Name != name) _problems.Add($"186A ({language}): the copy is «{made?.Name}»");
            Shot($"186A2-lista-proyecto-abierto-{language}", holder);
        });
        await DuplicateDialogAsync(project, open: false, (_, holder) =>
        {
            var proposed = Find<TextBox>(holder, b => AutomationProperties.GetAutomationId(b) == "DuplicateName")?.Text;
            if (proposed != Loc.Format("Duplicate.CopyNameNumbered", ("name", project.Name), ("n", 2))) _problems.Add($"185A ({language}): with that name taken, it proposes «{proposed}»");
            return Task.CompletedTask;
        });
        if (made is not null) await Client.DeleteProjectAsync(made.Id, permanent: true);
        _shell.ShowProjects();
        await Settle(400);
    }

    async Task DuplicateDialogAsync(ProjectDto project, bool open, Func<DuplicateProjectDialog, FrameworkElement, Task> shoot)
    {
        var dialog = new DuplicateProjectDialog(_shell, project, open);
        var content = (FrameworkElement)dialog.Content;
        // The parts' styles are the window's own.
        content.Resources.MergedDictionaries.Add(dialog.Resources);
        dialog.Content = null;
        var holder = new Border { Width = dialog.Width, Child = content, Background = new SolidColorBrush(Color.FromRgb(0x10, 0x10, 0x12)) };
        holder.SetResourceReference(TextElement.FontFamilyProperty, "Clipper.Font");
        using var source = new HwndSource(new HwndSourceParameters("clipper-ui-render-dialog") { Width = (int)dialog.Width, Height = 1000, PositionX = -30000, PositionY = -30000, WindowStyle = WsPopup })
        {
            RootVisual = holder,
            SizeToContent = SizeToContent.Height,
        };
        dialog.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent, dialog));
        await Settle(900);
        await shoot(dialog, holder);
        holder.Child = null;
    }
}
