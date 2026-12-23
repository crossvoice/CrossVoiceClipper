using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>D235 (170 C): a watched folder of four episodes, two moved out of it: the folder's notice, the «Ya no están» filter with
/// both selected, the folder's and a file's «⋯» with what they do to the selected ones (D299), and the shared «Quitar del proyecto…» dialog, in Spanish and English, with fake media and
/// preparation. Problems go to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    public async Task<int> RunSourcesGoneAsync()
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
            var projectId = (await Client.CreateProjectAsync("Rick and Morty", "game-communication")).Id;
            var season = Path.Combine(_temp, "Originales", "Rick and Morty");
            for (var i = 1; i <= 4; i++)
                fakes.File(season, $"S07E0{i}.mkv", $"rm{i}", [new(5, 7, "Wubba lubba dub dub", "Rick"), new(10, 12, "Aw jeez Rick", "Morty")]);
            await Client.AddSourcesAsync(projectId, new SourceAddRequest(SourceKind.Folder, [season], null));
            var project = await ProjectTabAsync(projectId, p => p.IsSourcesTab = true);
            for (var wait = 0; wait < 60 && (await Client.SourcesAsync(projectId)).Sources.SelectMany(s => s.Items).Any(i => i.Preparation != PreparationState.Prepared); wait++)
                await Settle(250);
            var outside = Path.Combine(_temp, "Originales", "Fuera");
            Directory.CreateDirectory(outside);
            foreach (var n in new[] { 3, 4 }) File.Move(Path.Combine(season, $"S07E0{n}.mkv"), Path.Combine(outside, $"S07E0{n}.mkv"));
            for (var wait = 0; wait < 60 && (await Client.SourcesAsync(projectId)).Sources.Single().GoneNotice != 2; wait++) await Settle(250);
            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                project = await ProjectTabAsync(projectId, p => p.IsSourcesTab = true);
                await project.Sources.RefreshAsync();
                // M2 (178 B): the banner shows the sources' work; this run follows no Host events, so it reads it now.
                await project.Extraction.RefreshAsync();
                await Settle(500);
                var row = project.Sources.Rows.Single();
                if (!row.HasGoneNotice || row.GoneNoticeText != Loc.Plural("Sources.Gone.Notice", 2)) _problems.Add($"170C ({language}): the notice says «{row.GoneNoticeText}»");
                row.IsExpanded = true;
                row.Filter = SourceItemFilter.Gone;
                row.SelectAllCommand.Execute(null);
                await Settle(1200);
                if (row.SelectedCount != 2 || row.Files.Count(f => f.IsShown) != 2) _problems.Add($"170C ({language}): {row.SelectedCount} selected, {row.Files.Count(f => f.IsShown)} shown");
                if (!row.CanKeep || row.RemoveSelectedText != Loc.Format("Sources.Menu.RemoveSelected", ("count", "2")))
                    _problems.Add($"299 ({language}): the folder's menu says «{row.RemoveSelectedText}», and keeping is {row.CanKeep}");
                Shot($"170C-filtro-y-seleccion-{language}");
                await ShootSourceMenusAsync(language, row);
                var dialog = new RemoveSourceItemsDialog(_shell, projectId, row.Dto, row.SelectedFiles.Select(f => f.Dto).ToList());
                await ShotDialogAsync($"170-dialogo-mantener-o-quitar-{language}", dialog);
                row.Filter = SourceItemFilter.All;
                await Settle(300);
                Shot($"170C-todos-{language}");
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
        File.WriteAllLines(Path.Combine(output, "problems.txt"), _problems);
        Console.WriteLine(_problems.Count == 0 ? "no problems" : "problems:\n" + string.Join("\n", _problems));
        return _problems.Count == 0 ? 0 : 1;
    }

    /// <summary>D299: the folder's «⋯» with its two files selected, and the menu of one of them, which acts on it alone and on the
    /// selected ones; each reads and runs what it says.</summary>
    async Task ShootSourceMenusAsync(string language, SourceRow row)
    {
        var view = Find<SourcesView>(_host, _ => true);
        var more = view is null ? null : Find<Button>(view, b => AutomationProperties.GetAutomationId(b) == "SourceMenu");
        if (view is null || more?.ContextMenu is not { } folder) { _problems.Add($"299 ({language}): no «⋯» on the folder"); return; }
        string Of(string key) => Loc.Format(key, ("count", "2"));
        await MenuAsync("carpeta", folder, row, [Loc.Text("Sources.Menu.Retry"), Loc.Text("Sources.Menu.OpenOrigin"), Of("Sources.Menu.KeepSelected"), Of("Sources.Menu.ExcludeSelected"),
            Of("Sources.Menu.RemoveSelected"), Loc.Text("Sources.Menu.RemoveFolder")]);
        await MenuAsync("archivo", (ContextMenu)view.FindResource("FileMenu"), row.ShownFiles[0], [Loc.Text("Sources.Bulk.Keep"), Loc.Text("Sources.Menu.Exclude"), Loc.Text("Sources.Bulk.Remove"),
            Of("Sources.Menu.KeepSelected"), Of("Sources.Menu.ExcludeSelected"), Of("Sources.Menu.RemoveSelected")]);

        // Laid out on its own: a context menu's popup is not drawn off screen, and opening it would put a window on the desktop.
        async Task MenuAsync(string name, ContextMenu menu, object of, string[] expected)
        {
            menu.DataContext = of;
            menu.SetResourceReference(TextElement.FontFamilyProperty, "Clipper.Font");
            for (var pass = 0; pass < 3; pass++)
            {
                menu.ApplyTemplate();
                menu.Measure(new Size(460, double.PositiveInfinity));
                menu.Arrange(new Rect(menu.DesiredSize));
                await Settle(250);
            }
            var items = menu.Items.OfType<MenuItem>().Where(m => m.Visibility == Visibility.Visible).ToList();
            var headers = items.Select(m => m.Header as string ?? "").ToList();
            if (!headers.SequenceEqual(expected)) _problems.Add($"299 ({language}): the menu of the {name} reads «{string.Join(" | ", headers)}»");
            foreach (var item in items.Where(m => m.Header as string != Loc.Text("Sources.Menu.Retry") && m.Command?.CanExecute(m.CommandParameter) != true))
                _problems.Add($"299 ({language}): «{item.Header}» of the {name} cannot run");
            if (menu.ActualWidth > 0) Shot($"299-menu-{name}-{language}", menu);
            else _problems.Add($"299 ({language}): the menu of the {name} was not laid out");
        }
    }
}
