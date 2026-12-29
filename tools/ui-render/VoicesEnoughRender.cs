using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;
using Line = CrossVoiceClipper.UiRender.VoiceFakes.Line;

namespace CrossVoiceClipper.UiRender;

/// <summary>D314 (264 A and C, 265): when a character has enough answers, at the foot of its page and in the list, with a made-up project and the real Host and Engine: each of the
/// states of the sheet, from «le falta 1 referencia» to «Ya puedes extraer», and where each button goes. «Sigue: aún está aprendiendo» comes from data given to the tab, since these
/// fake voices settle at once. Problems go to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    static readonly Dictionary<string, string[]> PatrolSays = new()
    {
        ["Vega"] = ["El rumbo está fijado.", "Quiero un informe en diez minutos.", "Nadie sale de esta nave.", "Mantened la posición."],
        ["Robot"] = ["Unidad K-9 lista para el servicio.", "Detecto movimiento en la bodega.", "Mis sensores no se equivocan."],
        ["Zorn"] = ["Mi obra maestra está casi terminada.", "Nadie entiende la ciencia.", "Traedme al siguiente voluntario."],
    };

    static List<Line> Patrol(int count, params string[] voices) => [.. Enumerable.Range(0, count).Select(i =>
        new Line(5 + i * 6, 7.2 + i * 6, PatrolSays[voices[i % voices.Length]][i / voices.Length % PatrolSays[voices[i % voices.Length]].Length], voices[i % voices.Length]))];

    public async Task<int> RunVoicesEnoughAsync(string[] languages)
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
            var folder = Path.Combine(_temp, "Originales");

            async Task<Guid> ProjectAsync(string name, int files, params string[] voices)
            {
                var id = (await Client.CreateProjectAsync(name, "game-communication")).Id;
                var paths = Enumerable.Range(1, files).Select(i => fakes.File(folder, $"{name}.S01E0{i}.mkv", $"en{voices.Length}{i}", Patrol(72, voices))).ToList();
                await Client.OpenProjectAsync(id);
                await Client.AddSourcesAsync(id, new SourceAddRequest(SourceKind.File, paths, null));
                await WaitItemsAsync(id, name, items => items.Any(i => i.Preparation == PreparationState.Failed) || items.Count(i => i.Preparation == PreparationState.Prepared) == files);
                if ((await Client.VoicesAsync(id, 1)).ItemsPrepared != files) 
                    throw new InvalidOperationException($"{name} was not prepared: " + string.Join("; ", (await Client.SourcesAsync(id)).Sources.SelectMany(x => x.Items).Select(i => $"{i.Name} {i.State} {i.ErrorCode} {i.PreparationErrorCode}")));
                return id;
            }
            // Read before any answer: the phrases of a voice already recognized are no samples any more.
            var samples = new Dictionary<(Guid Project, string Who), Queue<string>>();
            async Task ConfirmAsync(Guid project, Guid voice, string who, int count)
            {
                if (!samples.ContainsKey((project, who)))
                    foreach (var group in (await Client.VoicesAsync(project, 500)).Pool.GroupBy(p => PatrolSays.First(s => s.Value.Contains(p.Text.Trim())).Key))
                        samples[(project, group.Key)] = new Queue<string>(group.Select(p => p.Id));
                if (samples[(project, who)].Count < count) throw new InvalidOperationException($"only {samples[(project, who)].Count} samples of {who}");
                for (var i = 0; i < count; i++)
                    await Client.SetPhraseLabelAsync(project, samples[(project, who)].Dequeue(), new PhraseLabelRequest(PhraseLabelKind.Voice, voice, null));
            }
            void Check(bool holds, string what) { if (!holds) _problems.Add("D314: " + what); }
            async Task<bool> UntilAsync(Func<bool> done)
            {
                for (var watch = Stopwatch.StartNew(); watch.ElapsedMilliseconds < 6000 && !done();) await Settle(50);
                return done();
            }
            bool Shown(string id)
            {
                _host.UpdateLayout();
                return Find<FrameworkElement>(_host, e => AutomationProperties.GetAutomationId(e) == id && e.IsVisible) is not null;
            }
            // One character's page in every language, with what is checked in each.
            async Task ShootAsync(string name, Guid project, Guid voice, Action<VoicesViewModel, CharacterPanel> check, Func<VoicesViewModel, Task>? before = null)
            {
                foreach (var language in languages)
                {
                    Loc.Instance.SetLanguage(language);
                    await Client.SetLanguageAsync(language);
                    var view = (await VoicesTabAsync(project)).Voices;
                    view.Select(view.Characters.First(c => c.Id == voice));
                    await UntilAsync(() => view.Panel is CharacterPanel p && p.VoiceId == voice && (p.HasCount || !p.IsRecognized));
                    await Settle(900);
                    if (before is not null) await before(view);
                    var panel = (CharacterPanel)view.Panel!;
                    check(view, panel);
                    Console.WriteLine($"{name} ({language}): {panel.StopTitle} | {panel.StopText} | {(panel.HasCount ? $"{panel.CountPhrases} · {panel.CountMeta} | {panel.CountDoubtful}" : "-")} | {(panel.HasEnough ? panel.StopAction : "-")} || {view.ReadyTitle} | {view.ReadyText}");
                    Shot($"{name}-{language}");
                }
            }
            string State(VoicesViewModel view, Guid voice) => view.Characters.First(c => c.Id == voice).State;

            // Three characters, as the sheets.
            var patrol = await ProjectAsync("Patrulla Galáctica", 3, "Vega", "Robot", "Zorn");
            var vega = (await Client.AddVoiceAsync(patrol, "Capitana Vega")).Id;
            var robot = (await Client.AddVoiceAsync(patrol, "Robot K-9")).Id;
            var zorn = (await Client.AddVoiceAsync(patrol, "Doctor Zorn")).Id;
            await ConfirmAsync(patrol, zorn, "Zorn", 2);
            await ShootAsync("265-1-aun-no-se-reconoce", patrol, zorn, (view, panel) => Check(panel is { HasStop: true, HasEnough: false, HasStopSteps: true, HasCount: false }
                && panel.StepBrushes.Count == 10 && !view.HasReady && Shown("VoiceStopTitle") && !Shown("VoiceStopGo") && !Shown("VoicesShowExtraction"), "two references"));
            await ConfirmAsync(patrol, vega, "Vega", 24);
            await ConfirmAsync(patrol, robot, "Robot", 6);
            await ShootAsync("265-2-sigue", patrol, robot, (view, panel) => Check(panel is { HasStop: true, HasEnough: false, HasStopSteps: true, HasCount: true } && view.HasReady
                && State(view, vega) == Loc.Text("Voices.State.Enough") && State(view, zorn) != Loc.Text("Voices.State.Next"), "six references"));

            // Ten and more while the last answers still change much: these voices never are, so the tab is given it.
            await ShootAsync("265-3-aun-aprende", patrol, robot, (_, panel) => Check(panel is { HasEnough: false, HasStopSteps: true } && panel.StopText.Contains("16") && panel.StopText.Contains("40"), "still learning"),
                async view =>
                {
                    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                    var type = typeof(VoicesViewModel);
                    var now = view.Data!;
                    type.GetField("_data", Hidden)!.SetValue(view, now with { Voices = [.. now.Voices.Select(v => v.Id == robot ? v with { References = 13, Learning = 0.84, Enough = VoiceEnough.Almost, Progress = 0.92 } : v)] });
                    type.GetMethod("Rebuild", Hidden)!.Invoke(view, null);
                    type.GetMethod("RaisePage", Hidden)!.Invoke(view, null);
                    await Settle(300);
                });

            await ConfirmAsync(patrol, robot, "Robot", 8);
            await ShootAsync("264-ya-puedes-parar", patrol, robot, (view, panel) =>
            {
                Check(panel is { HasEnough: true, HasStopSteps: false, HasCount: true } && Shown("VoiceStopGo") && Shown("VoicesShowExtraction"), "fourteen references");
                Check(State(view, zorn) == Loc.Text("Voices.State.Next"), $"the list does not say where to go on: {State(view, zorn)}");
            }, async view =>
            {
                (_host.Width, _host.Height) = (1080, 1840);
                await Settle(600);
                Check(!Shown("VoicesShowExtraction") && Shown("VoiceStopGo"), "above the samples the list keeps its foot");
                Shot($"264-ventana-vertical-{Loc.Instance.Language}");
                (_host.Width, _host.Height) = (1280, 760);
                await Settle(600);
                Shot($"264-ventana-pequena-{Loc.Instance.Language}");
                (_host.Width, _host.Height) = (1600, 900);
                await Settle(400);
            });
            var tab = ((ProjectViewModel)_shell.Page!).Voices;
            ((CharacterPanel)tab.Panel!).StopCommand.Execute(null);
            Check(await UntilAsync(() => tab.Panel is CharacterPanel p && p.VoiceId == zorn), "«Seguir con X» does not show it");

            await ConfirmAsync(patrol, zorn, "Zorn", 12);
            await ShootAsync("265-6-todos-listos", patrol, zorn, (view, panel) => Check(panel is { HasEnough: true, HasCount: true } && panel.StopTitle == Loc.Text("Voices.Enough.All")
                && panel.CountPhrases == Loc.Plural("Voices.Count.Phrases", view.Data!.Enough!.Total!.Phrases) && view.ReadyText == Loc.Text("Voices.Ready.All"), "every character ready"));
            var page = (ProjectViewModel)_shell.Page!;
            ((CharacterPanel)page.Voices.Panel!).StopCommand.Execute(null);
            Check(page.IsExtractionTab, "«Ir a Extracción» does not show it");

            // One character alone.
            var alone = await ProjectAsync("Monólogo", 2, "Vega", "Robot");
            var only = (await Client.AddVoiceAsync(alone, "Capitana Vega")).Id;
            await ConfirmAsync(alone, only, "Vega", 14);
            await ShootAsync("265-5-solo-uno", alone, only, (_, panel) => Check(panel.HasEnough && panel.StopAction == Loc.Text("Voices.Named.ShowSamples"), "one character alone"));
            tab = ((ProjectViewModel)_shell.Page!).Voices;
            ((CharacterPanel)tab.Panel!).StopCommand.Execute(null);
            Check(tab.Panel is PoolPanel, "«Ver las muestras» does not show them");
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
