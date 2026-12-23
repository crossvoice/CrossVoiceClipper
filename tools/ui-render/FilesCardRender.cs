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

/// <summary>D298: the assistant's cards about files, in the languages asked for: files taken out by a rule on the deletion card (200, with 215 A's list), each with its clips and the
/// copy that stays; done; and files excluded and included. «Patrulla Galáctica» is made up, as in M7.4's renders. Problems go to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    public async Task<int> RunFilesCardAsync(IReadOnlyList<string> languages)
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
            _ => EngineTypes.Later(EngineTypes.Get("Infrastructure.Inference.AssistantAnswer"), Task.FromResult(Answered("ASKED: a check\n" + _reply))),
        }));
        var fakes = new VoiceFakes();
        var options = fakes.Options(data);
        typeof(EngineOptions).GetProperty(nameof(EngineOptions.Assistant))!.SetValue(options, assistant);
        var host = HostApp.Build(new ClipperHostOptions { PipeName = _connection.PipeName, Engine = options });
        await host.StartAsync();
        void Problem(bool good, string what) { if (!good) _problems.Add("D298: " + what); }
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });
            _shell.ShowProjects();
            _ = FollowAssistantAsync();
            foreach (var language in languages)
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                var projectId = (await Client.CreateProjectAsync("Patrulla Galáctica " + language, "game-communication")).Id;
                var season = Path.Combine(_temp, "Originales " + language, "Temporada 2");
                fakes.File(season, "OLD Patrulla.Galactica.S02E01.1080p.mkv", language + "1", Made(70, 114, change: (i, l) => i % 12 == 5 ? $"w{i} w{i + 1} w{i + 2} w{i + 3} w{i + 4} w{i + 5} w{i + 6} q." : l));
                fakes.File(season, "Patrulla.Galactica.S02E01.2160p.mkv", language + "1b", Made(70, 120));
                fakes.File(season, "OLD El hangar.mkv", language + "2s", Made(71, 65, skip: 40));
                fakes.File(season, "Patrulla.Galactica.S02E02.2160p.mkv", language + "2", Made(71, 120));
                fakes.File(season, "OLD Final alternativo.mkv", language + "3", Made(72, 120));
                fakes.File(season, "OLD Risas.mkv", language + "4", Made(73, 3));
                fakes.File(season, "Tomas falsas OLD.mkv", language + "5", Made(74, 120));
                await Client.AddSourcesAsync(projectId, new SourceAddRequest(SourceKind.Folder, [season], null));
                var project = await ProjectTabAsync(projectId, p => p.IsSourcesTab = true);
                for (var wait = 0; wait < 120 && (await Client.SourcesAsync(projectId)) is not { Repeats: { Comparing: false, LeftOver: 2, NotTranscribed: 0 } }; wait++) await Settle(250);
                await project.Sources.RefreshAsync();
                project.Sources.Rows.Single(r => r.IsFolder).IsExpanded = true;
                var chat = _shell.Assistant;
                chat.NewCommand.Execute(null);
                var (width, height) = (_host.Width, _host.Height);
                (_host.Width, _host.Height) = (2048, 1152);
                chat.ResetWidth();
                chat.IsOpen = true;
                await Settle(900);
                async Task<AssistantCard?> Ask(string question, string command)
                {
                    var before = chat.Turns.Count;
                    _reply = "DO\n" + command;
                    chat.Text = question;
                    chat.SendCommand.Execute(null);
                    await Until(() => chat.Turns.Count == before + 1 && !chat.IsBusy && chat.Turns[^1].Blocks.OfType<AssistantCard>().Any(), "the card of the files");
                    await Settle(400);
                    return chat.Turns[^1].Blocks.OfType<AssistantCard>().FirstOrDefault();
                }
                // The assistant answers, and writes its card, in the language it is asked in.
                var (remove, leave) = language switch
                {
                    "es" => ("Borra las fuentes que empiecen por OLD, con sus clips", "Excluye los que terminen en OLD"),
                    "de" => ("Lösche die Quellen, die mit OLD anfangen, samt ihren Clips", "Schließe die Dateien aus, die mit OLD enden"),
                    "ar" => ("احذف المصادر التي تبدأ بـ OLD مع مقاطعها", "استبعد الملفات التي تنتهي بـ OLD"),
                    "ja" => ("OLDで始まるソースをクリップごと削除してください", "OLDで終わるファイルを除外してください"),
                    _ => ("Delete the sources that start with OLD, with their clips", "Exclude the ones that end with OLD"),
                };
                var card = await Ask(remove, "remove files starting with \"OLD\"");
                Problem(card is { ShowDelete: true } && card.First.Files.Count == 4 && card.RunText.EndsWith(" 4", StringComparison.Ordinal), $"({language}) the card is «{card?.RunText}» with {card?.First.Files.Count} files");
                Problem(card?.First.Files.All(f => f.Full.StartsWith(f.Name + "\n", StringComparison.Ordinal) && f.Full.Length > f.Name.Length + 5) == true, $"({language}) a file's words are not whole when it is pointed at");
                Shot($"298-quitar-{language}");
                if (card is not null)
                {
                    card.First.Files.Single(f => f.Name.Contains("Final", StringComparison.Ordinal)).IsMarked = false;
                    card.RunCommand.Execute(null);
                    await Until(() => card.First.IsDone, "the card done");
                    await project.Sources.RefreshAsync();
                    await Settle(600);
                    Problem((await Client.SourcesAsync(projectId)).Sources.SelectMany(s => s.Items).Count() == 4, $"({language}) not three files taken out");
                    Shot($"298-quitados-{language}");
                }
                var exclude = await Ask(leave, "exclude files ending with \"OLD\"");
                Problem(exclude is { ShowAsk: true } && exclude.First.Files.Count == 1, $"({language}) the card to exclude has {exclude?.First.Files.Count} files");
                Shot($"298-excluir-{language}");
                // Files of two folders: each one with its own.
                var extras = Path.Combine(_temp, "Originales " + language, "Extras");
                fakes.File(extras, "OLD Final alternativo.mkv", language + "6", Made(75, 120));
                fakes.File(extras, "OLD El hangar.mkv", language + "7", Made(76, 120));
                await Client.AddSourcesAsync(projectId, new SourceAddRequest(SourceKind.Folder, [extras], null));
                for (var wait = 0; wait < 120 && ((await Client.SourcesAsync(projectId)) is not { Repeats: { Comparing: false, NotTranscribed: 0 } } now || now.Sources.Sum(s => s.Items.Count) != 6); wait++) await Settle(250);
                var both = await Ask(remove, "remove files starting with \"OLD\"");
                Problem(both?.First.Files.Count(f => f.Name.EndsWith(" · Temporada 2", StringComparison.Ordinal)) == 1 && both.First.Files.Count(f => f.Name.EndsWith(" · Extras", StringComparison.Ordinal)) == 2,
                    $"({language}) the files of two folders are «{string.Join("», «", both?.First.Files.Select(f => f.Name) ?? [])}»");
                Shot($"298-carpetas-{language}");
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
