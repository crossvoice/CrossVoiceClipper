using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.UiRender;

/// <summary>Slice S9: the audio track step of «Añadir fuente» (91 A) with the same tracks and with languages, the track a file
/// used and its fallback to the main track (sheet 92), and the notices of sheet 93 — an interrupted library move undone, a
/// failure outside any action, an error at its action with «Ver diagnóstico», the «Modelo local» box after a restart and the
/// measured memory of an imported model — in Spanish and English, with fake media whose files name their tracks. Problems go
/// to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    public async Task<int> RunRobustnessAsync()
    {
        Directory.CreateDirectory(output);
        var bindings = new BindingErrors();
        PresentationTraceSources.DataBindingSource.Listeners.Add(bindings);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        var data = Path.Combine(_temp, "data");
        _data = data;
        var library = Path.Combine(_temp, "Biblioteca");
        var moved = Path.Combine(_temp, "Nueva");
        _connection = new HostConnection(data);
        var fakes = new VoiceFakes();
        var host = HostApp.Build(new ClipperHostOptions { PipeName = _connection.PipeName, Engine = fakes.Options(data) });
        await host.StartAsync();
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, library));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });
            var projectId = (await Client.CreateProjectAsync("Mandalorian", "game-communication")).Id;
            await Client.CreateProjectAsync("Escape from Tarkov", "game-communication");
            var originals = Path.Combine(_temp, "Originales");
            var season = Path.Combine(originals, "Temporada 2");
            var line = new List<VoiceFakes.Line> { new(5, 7, "Follow me, kid.", "Mando") };
            var e1 = fakes.File(season, "S02E01 (eng+,spa,eng~Commentary).mkv", "e1", line);
            var e2 = fakes.File(season, "S02E02 (eng+,spa,eng~Commentary).mkv", "e2", line);
            fakes.File(season, "S02E03 (eng+,jpn).mkv", "e3", line);
            var interview = fakes.File(originals, "Entrevista (eng+,spa~Castellano).mkv", "interview", line);

            // A model imported once, with the GPU memory measured at its load (sheet 93 case 6).
            var downloads = Path.Combine(_temp, "downloads");
            Directory.CreateDirectory(downloads);
            var model = Path.Combine(downloads, "Qwen4-35B-A3B-UD-IQ2_M.gguf");
            File.WriteAllBytes(model, [.. "GGUF"u8.ToArray(), .. new byte[3_000]]);
            var imported = (await Client.ImportLlmAsync(model)).Llms.Single(l => l.Source == LlmSource.Imported);
            using (var connection = new SqliteConnection($"Data Source={Path.Combine(data, "clipper.db")};Pooling=False"))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "INSERT INTO settings (key, value) VALUES ($k, '14738923520') ON CONFLICT(key) DO UPDATE SET value = excluded.value;";
                command.Parameters.AddWithValue("$k", "llm_gpu_measured:" + imported.Id);
                command.ExecuteNonQuery();
            }

            var added = false;
            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);

                // 91 A: the same tracks, by number; a folder whose files differ, by language.
                var same = await Client.ProbeTracksAsync(projectId, new TrackProbeRequest(SourceKind.File, [e1, e2]));
                if (same.Tracks.Count != 3 || same.WithTracks != 2) _problems.Add($"91A ({language}): probe of the same tracks: {same.Tracks.Count} tracks, {same.WithTracks} files");
                var dialog = new AddSourceDialog(_shell, new Dialogs(), projectId, SourceKind.File, [e1, e2], same);
                await ShotDialogAsync($"91A-pista-mismas-{language}", dialog);
                var rows = ((StackPanel)dialog.FindName("TrackRows")).Children.OfType<RadioButton>().ToList();
                if (rows.Count != 3 || rows.Count(r => r.IsChecked == true) != 1 || rows[0].IsChecked != true) _problems.Add($"91A ({language}): {rows.Count} rows, the main one not chosen");
                var folder = await Client.ProbeTracksAsync(projectId, new TrackProbeRequest(SourceKind.Folder, [season]));
                if (folder.Languages.Count != 3 || folder.Tracks.Count != 0) _problems.Add($"91A ({language}): folder by language: {folder.Languages.Count} languages");
                await ShotDialogAsync($"91A-pista-idiomas-{language}", new AddSourceDialog(_shell, new Dialogs(), projectId, SourceKind.Folder, [season], folder));

                // Sheet 92: the folder with Spanish chosen (one file lacks it) and a file with its Castilian track.
                if (!added)
                {
                    await Client.AddSourcesAsync(projectId, new SourceAddRequest(SourceKind.Folder, [season], null, new SourceTrackChoice(1, "spa")));
                    await Client.AddSourcesAsync(projectId, new SourceAddRequest(SourceKind.File, [interview], null, new SourceTrackChoice(1, "spa")));
                    added = true;
                }
                var project = await ProjectTabAsync(projectId, p => p.IsSourcesTab = true);
                for (var wait = 0; wait < 40 && (await Client.SourcesAsync(projectId)).Sources.SelectMany(s => s.Items).Any(i => i.State != SourceItemState.Ready); wait++)
                    await Settle(250);
                await project.Sources.RefreshAsync();
                // M2 (178 B): the banner shows the sources' work; this run follows no Host events, so it reads it now.
                await project.Extraction.RefreshAsync();
                await Settle(600);
                var seasonRow = project.Sources.Rows.Single(r => r.Name == "Temporada 2");
                seasonRow.IsExpanded = true;
                await Settle(400);
                var fallback = seasonRow.Files.SingleOrDefault(f => f.Name.StartsWith("S02E03", StringComparison.Ordinal));
                if (fallback?.TrackNote is not { } note || !note.Contains(SourceText.TrackLanguage("spa")!, StringComparison.Ordinal))
                    _problems.Add($"92 ({language}): the file without Spanish says «{fallback?.TrackNote}»");
                if (seasonRow.Files.Count(f => f.HasTrackNote) != 1) _problems.Add($"92 ({language}): {seasonRow.Files.Count(f => f.HasTrackNote)} notes");
                Shot($"92-pista-principal-{language}");
                project.Sources.OpenDetail(project.Sources.Rows.Single(r => r.Name.StartsWith("Entrevista", StringComparison.Ordinal)));
                await Settle(800);
                if (project.Sources.Detail?.TrackText is not { } used || !used.Contains("2", StringComparison.Ordinal))
                    _problems.Add($"92 ({language}): the preview says «{project.Sources.Detail?.TrackText}»");
                Shot($"92-pista-usada-{language}");
                project.Sources.CloseDetail();

                // Sheet 93 case 7: the «Modelo local» box of a file paused before a restart.
                var extraction = (await ProjectTabAsync(projectId, p => p.IsExtractionTab = true)).Extraction;
                extraction.Apply(S5Data.RealNames(projectId));
                await Settle(600);
                var active = extraction.Rows.Single(r => r.IsActiveRow);
                var restored = S5Data.Console(projectId, active.Id, language);
                active.ShowConsole(restored with { Restored = restored.Responses.Count - 1 });
                await Settle(300);
                if (!active.ConsoleText.Contains(Loc.Text("ModelConsole.Restored"), StringComparison.Ordinal)) _problems.Add($"93-7 ({language}): no line after the restored answers");
                Shot($"93-modelo-local-reiniciado-{language}");

                // Sheet 93 case 6: the measured memory of an imported model.
                _shell.ShowModels();
                await _shell.Models.RefreshAsync();
                await Settle(1200);
                var card = _shell.Models.LlmItems.OfType<LlmCard>().SingleOrDefault(c => c.Dto.Id == imported.Id);
                if (card is null || !card.Dto.GpuMemoryMeasured || !card.MemoryText.Contains(Display.Bytes(14738923520), StringComparison.Ordinal))
                    _problems.Add($"93-6 ({language}): the card says «{card?.MemoryText}»");
                await TallShotAsync($"93-memoria-medida-{language}");

                // Sheet 93 case 5: a failure outside any action.
                _shell.ShowProjects();
                await Settle(800);
                _shell.Banner?.DismissCommand?.Execute(null);
                _shell.ShowBackgroundFailure();
                await Settle(300);
                if (_shell.Banner?.Title != Loc.Text("Error.desktop.background_failed.Title")) _problems.Add($"93-5 ({language}): banner «{_shell.Banner?.Title}»");
                Shot($"93-fallo-segundo-plano-{language}");
                _shell.Banner?.DismissCommand?.Execute(null);

                // Sheet 93 case 3: an error at its action with «Ver diagnóstico»; one that does not point there has no link.
                var error = new ErrorTextBlock { Message = Display.ErrorTitle(ErrorCodes.Unexpected) + ". " + Display.ErrorHelp(ErrorCodes.Unexpected, null), Width = 620, TextWrapping = TextWrapping.Wrap };
                error.SetResourceReference(FrameworkElement.StyleProperty, "Clipper.ErrorText");
                var plain = new ErrorTextBlock { Message = Display.ErrorTitle(ErrorCodes.ClipDiskFull, new Dictionary<string, string> { ["drive"] = "D:" }) + ". "
                    + Display.ErrorHelp(ErrorCodes.ClipDiskFull, null), Width = 620, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };
                plain.SetResourceReference(FrameworkElement.StyleProperty, "Clipper.ErrorText");
                var panel = new StackPanel { Margin = new Thickness(16), Children = { error, plain } };
                var frame = new Border { Child = panel, Background = new SolidColorBrush(Color.FromRgb(0x10, 0x10, 0x12)), Width = 660 };
                frame.SetResourceReference(TextElement.FontFamilyProperty, "Clipper.Font");
                using (var source = new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("clipper-ui-render-error")
                    { Width = 660, Height = 300, PositionX = -30000, PositionY = -30000, WindowStyle = WsPopup }) { RootVisual = frame, SizeToContent = SizeToContent.Height })
                {
                    await Settle(300);
                    if (!error.Inlines.OfType<Hyperlink>().Any()) _problems.Add($"93-3 ({language}): no «Ver diagnóstico» after an unexpected error");
                    if (plain.Inlines.OfType<Hyperlink>().Any()) _problems.Add($"93-3 ({language}): a link after an error that does not point to the diagnostics");
                    Shot($"93-ver-diagnostico-{language}", frame);
                }
            }

            // Sheet 93 case 1: the Host closed in the middle of a library move; the next start puts it back.
            var mandalorian = await Client.ProjectAsync(projectId);
            _shell.ShowProjects();
            await Settle(500);
            await host.StopAsync();
            await host.DisposeAsync();
            Directory.CreateDirectory(moved);
            Directory.Move(mandalorian.FolderPath, Path.Combine(moved, Path.GetFileName(mandalorian.FolderPath)));
            File.WriteAllText(Path.Combine(data, "library-move.json"), System.Text.Json.JsonSerializer.Serialize(new
            {
                From = library, To = moved, Copy = false, Projects = new[] { Path.GetFileName(mandalorian.FolderPath), "Escape from Tarkov" },
            }));
            host = HostApp.Build(new ClipperHostOptions { PipeName = _connection.PipeName, Engine = fakes.Options(data) });
            await host.StartAsync();
            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                await _shell.Projects.RefreshAsync();
                await Settle(800);
                if (!_shell.Projects.HasRecovery || _shell.Projects.RecoveryTitle != Loc.Text("Projects.Recovery.Undone.Title"))
                    _problems.Add($"93-1 ({language}): no notice of the interrupted move");
                if (_shell.Projects.ProjectCount != 2) _problems.Add($"93-1 ({language}): {_shell.Projects.ProjectCount} projects after the move was undone");
                Shot($"93-traslado-interrumpido-{language}");
            }
            _shell.Projects.DismissRecoveryCommand.Execute(null);
            await Settle(800);
            if (_shell.Projects.HasRecovery) _problems.Add("93-1: «Entendido» did not dismiss the notice");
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
}
