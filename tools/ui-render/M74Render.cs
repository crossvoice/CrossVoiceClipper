using System.Diagnostics;
using System.IO;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>M7.4 (D270, D271), in Spanish and English: Fuentes marks the files that repeat another (214 A) and its «Repetidos» filter picks the ones left
/// over; a file of its own excluded; and the assistant's answer with the card of the files left over (215 A), pressed with one unmarked and undone (216).
/// «Patrulla Galáctica» is made up: its files are prepared from made-up lines by the fake preparer and compared by the real Engine. Problems go to
/// problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    /// <summary>Made-up lines of eight words, the same for the same seed.</summary>
    static List<VoiceFakes.Line> Made(int seed, int count, int skip = 0, Func<int, string, string>? change = null)
    {
        var random = new Random(seed);
        var lines = Enumerable.Range(0, count).Select(_ => string.Join(' ', Enumerable.Range(0, 8).Select(_ => "w" + random.Next(5000))) + ".").ToList();
        return [.. lines.Skip(skip).Select((text, i) => new VoiceFakes.Line(2 + i * 4, 5 + i * 4, change?.Invoke(i, text) ?? text, "Mando"))];
    }

    public async Task<int> RunRepeatsAsync(IReadOnlyList<string> languages)
    {
        Directory.CreateDirectory(output);
        var bindings = new BindingErrors();
        PresentationTraceSources.DataBindingSource.Listeners.Add(bindings);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        var data = Path.Combine(_temp, "data");
        _data = data;
        _connection = new HostConnection(data);
        var assistant = new AssistantOptions();
        EngineTypes.SetInternal(assistant, "Ability", "alone");
        EngineTypes.SetInternal(assistant, "Model", EngineFake.Create("Infrastructure.Inference.IAssistantModel", (method, args) => method.Name switch
        {
            "get_Context" => 8192,
            "EnterAsync" => Task.FromResult<IDisposable>(new MemoryStream()),
            "AskAsync" => EngineTypes.Later(EngineTypes.Get("Infrastructure.Inference.AssistantAnswer"), Task.FromResult(Answered("ASKED: a check\n" + _reply))),
            "PickAsync" => EngineTypes.Later(EngineTypes.Get("Infrastructure.Inference.AssistantAnswer"), Task.FromResult(Answered("1"))),
            _ => EngineTypes.Later(EngineTypes.Get("Infrastructure.Inference.AssistantAnswer"), Task.Run<object>(() =>
            {
                var words = _reply[(_reply.IndexOf('\n') + 1)..];
                ((Action<string>)args[1]!)(words);
                return Answered(words);
            })),
        }));
        var fakes = new VoiceFakes();
        var options = fakes.Options(data);
        typeof(EngineOptions).GetProperty(nameof(EngineOptions.Assistant))!.SetValue(options, assistant);
        var host = HostApp.Build(new ClipperHostOptions { PipeName = _connection.PipeName, Engine = options });
        await host.StartAsync();
        void Problem(bool good, string what) { if (!good) _problems.Add("M7.4: " + what); }
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });
            // Navigation on, as after the first start, so the assistant's tab and panel are there.
            _shell.ShowProjects();
            _ = FollowAssistantAsync();
            var projectId = (await Client.CreateProjectAsync("Patrulla Galáctica", "game-communication")).Id;
            var season = Path.Combine(_temp, "Originales", "Temporada 2");
            fakes.File(season, "Patrulla.Galactica.S02E01.1080p.mkv", "rep1", Made(70, 120));
            fakes.File(season, "Patrulla Galáctica T2x01 720p.mp4", "rep1b", Made(70, 114, change: (i, l) => i % 12 == 5 ? $"w{i} w{i + 1} w{i + 2} w{i + 3} w{i + 4} w{i + 5} w{i + 6} q." : l));
            fakes.File(season, "Patrulla.Galactica.S02E02.1080p.mkv", "rep2", Made(71, 120));
            fakes.File(season, "Escena eliminada - El hangar.mkv", "rep2s", Made(71, 65, skip: 40));
            fakes.File(season, "Patrulla.Galactica.S02E03.1080p.mkv", "rep3", Made(72, 120));
            var special = fakes.File(Path.Combine(_temp, "Originales"), "Especial de Navidad.mkv", "rep3x", Made(72, 120));
            await Client.AddSourcesAsync(projectId, new SourceAddRequest(SourceKind.Folder, [season], null));
            await Client.AddSourcesAsync(projectId, new SourceAddRequest(SourceKind.File, [special], null));
            await ProjectTabAsync(projectId, p => p.IsSourcesTab = true);
            for (var wait = 0; wait < 120 && (await Client.SourcesAsync(projectId)) is not { Repeats: { Comparing: false, LeftOver: 3 } } sources; wait++) await Settle(250);
            Problem((await Client.SourcesAsync(projectId)).Repeats is { LeftOver: 3 }, "the comparison did not leave three files over");
            foreach (var language in languages)
            {
                var es = language == Languages.Spanish;
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                var project = await ProjectTabAsync(projectId, p => p.IsSourcesTab = true);
                await project.Sources.RefreshAsync();
                await project.Extraction.RefreshAsync();
                await Settle(500);
                var folder = project.Sources.Rows.Single(r => r.IsFolder);
                var single = project.Sources.Rows.Single(r => !r.IsFolder);
                Problem(folder.HasRepeatsNotice && folder.RepeatsNoticeText == Loc.Plural("Sources.Repeats.Notice", 2), $"214A ({language}): the folder says «{folder.RepeatsNoticeText}»");
                Problem(single.Single is { IsLeftOver: true, HasRepeat: true } && single.CanExcludeFile, $"214A ({language}): the file of its own is not left over, or cannot be excluded");
                folder.IsExpanded = true;
                await Settle(600);
                Problem(folder.Files.Count(f => f.IsLeftOver) == 2 && folder.ShowRepeatsFilter && folder.FilterRepeatsText == Loc.Format("Sources.Filter.Repeats", ("count", "2")),
                    $"214A ({language}): {folder.Files.Count(f => f.IsLeftOver)} left over, «{folder.FilterRepeatsText}»");
                var copy = folder.Files.Single(f => f.Name.Contains("720p", StringComparison.Ordinal));
                Problem(copy.RepeatName == "Patrulla.Galactica.S02E01.1080p.mkv" && copy.RepeatBefore == (es ? "Lo mismo que «" : "The same as “"), $"214A ({language}): the copy says «{copy.RepeatBefore}{copy.RepeatName}{copy.RepeatAfter}»");
                Problem(folder.Files.Single(f => f.Name == "Patrulla.Galactica.S02E01.1080p.mkv").IsKept, $"214A ({language}): the copy that stays does not say so");
                Shot($"214A-en-su-fila-{language}");
                folder.Filter = SourceItemFilter.Repeats;
                folder.SelectAllCommand.Execute(null);
                await Settle(900);
                Problem(folder.SelectedCount == 2 && folder.SelectedFiles.All(f => f.IsLeftOver) && folder.SelectAllText == Loc.Text("Sources.Select.LeftOver"), $"214A ({language}): the select-all took {folder.SelectedCount}");
                // D299: each file that stays with its copies under it.
                Problem(folder.ShownFiles.Select(f => f.Pair).SequenceEqual([PairPlace.Kept, PairPlace.LastCopy, PairPlace.Kept, PairPlace.LastCopy])
                    && folder.ShownFiles.Where(f => f.IsUnderKept).All(f => f.IsLeftOver), $"299 ({language}): the groups are {string.Join(", ", folder.ShownFiles.Select(f => f.Name + " " + f.Pair))}");
                Shot($"214A2-filtro-repetidos-{language}");
                // D299: with three copies, the one that takes the place of the excluded one leaves the selection, or removing it would leave none.
                var dto = folder.Dto;
                SourceDto With(int excluded, params int?[] leftOver) => dto with { Items = [.. dto.Items.Select((item, i) => item with { Excluded = i == excluded, LeftOverFor = i < leftOver.Length && leftOver[i] is { } kept ? dto.Items[kept].Id : null })] };
                folder.Update(With(-1, null, 0, 0), true);
                foreach (var file in folder.Files) if (file.IsSelected != file.IsLeftOver) folder.Toggle(file, range: false);
                Problem(folder.SelectedCount == 2, $"299 ({language}): {folder.SelectedCount} of two copies selected");
                folder.Update(With(0, null, null, 1), true);
                Problem(folder.SelectedFiles.Select(f => f.Id).SequenceEqual([dto.Items[2].Id]), $"299 ({language}): the copy that now stays is still selected, with {folder.SelectedCount} in all");
                // A folded folder's menu acts on nothing.
                folder.IsExpanded = false;
                Problem(!folder.CanKeep && !folder.AllExcluded && !folder.HasSelection, $"299 ({language}): a folded folder's menu still acts on its selection");
                folder.IsExpanded = true;
                folder.Update(dto, true);

                foreach (var file in folder.Files) if (file.IsSelected) folder.Toggle(file, range: false);
                folder.Filter = SourceItemFilter.All;

                // A file of its own, excluded (D271): «Excluido» in its row, no longer left over.
                await Client.SetItemsExcludedAsync(projectId, single.Id, new SourceItemsExcludeRequest([single.Single!.Id], true));
                await project.Sources.RefreshAsync();
                await Settle(500);
                single = project.Sources.Rows.Single(r => !r.IsFolder);
                Problem(single is { SingleExcluded: true, CanIncludeFile: true, Single.IsLeftOver: false }, $"216 ({language}): the file of its own is not shown excluded");
                Shot($"216-archivo-suelto-excluido-{language}");
                await Client.SetItemsExcludedAsync(projectId, single.Id, new SourceItemsExcludeRequest([single.Single!.Id], false));
                await project.Sources.RefreshAsync();
                await Settle(400);

                // 215 A: the answer with Clipper's card; pressed with the scene unmarked, then undone.
                var chat = _shell.Assistant;
                chat.NewCommand.Execute(null);
                // As M8's renders: a window wide enough for the panel beside the page.
                var (width, height) = (_host.Width, _host.Height);
                (_host.Width, _host.Height) = (2048, 1152);
                chat.ResetWidth();
                chat.IsOpen = true;
                await Settle(900);
                _reply = es ? "ABOUT sources\nHay archivos que se repiten: dos capítulos en dos calidades y una escena que ya está en un capítulo." : "ABOUT sources\nSome files repeat others: two episodes in two qualities and a scene already inside an episode.";
                chat.Text = es ? "Mírame las fuentes y dime cuáles están repetidas" : "Look at my sources and tell me which are repeated";
                chat.SendCommand.Execute(null);
                await Until(() => chat.Turns.Count == 1 && !chat.IsBusy && chat.Turns[0].Blocks.OfType<AssistantCard>().Any(), "the card of the files left over");
                var card = chat.Turns[0].Blocks.OfType<AssistantCard>().FirstOrDefault();
                Problem(chat.ShowPanel, $"215A ({language}): the panel is not open");
                Problem(card is { ShowAsk: true } && card.First.Files.Count == 3 && card.RunText == Loc.Text("Assistant.Button.Exclude") + " 3", $"215A ({language}): the card is «{card?.RunText}» with {card?.First.Files.Count} files");
                await Settle(400);
                Shot($"215A-tarjeta-{language}");
                if (card is not null)
                {
                    card.First.Files.Single(f => f.Name.Contains("hangar", StringComparison.Ordinal)).IsMarked = false;
                    Problem(card.RunText == Loc.Text("Assistant.Button.Exclude") + " 2" && card.First.FilesMarked == Loc.Format("Assistant.Card.Marked", ("marked", "2"), ("total", "3")), $"215A ({language}): unmarked, it says «{card.RunText}»");
                    card.RunCommand.Execute(null);
                    await Until(() => card.First.IsDone, "the card done");
                    await project.Sources.RefreshAsync();
                    await Settle(600);
                    Problem((await Client.SourcesAsync(projectId)).Sources.SelectMany(s => s.Items).Count(i => i.Excluded) == 2, $"216 ({language}): not two files excluded");
                    Shot($"216-hecho-{language}");
                    card.First.UndoCommand.Execute(null);
                    await Until(() => card.First.Dto.State == AssistantStepState.Undone, "the card undone");
                }
                chat.IsOpen = false;
                (_host.Width, _host.Height) = (width, height);
                await Settle(300);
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
}
