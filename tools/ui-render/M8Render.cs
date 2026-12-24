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
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>M8 with M7.2 (D255, D256), in Spanish and English: the assistant's tab and panel (194 A), its width and the narrow window (195), a
/// plan before and while it runs (196 B), the permission (198), the waits, no model and an empty conversation (199), the clips of a card
/// (203 A) and what single actions leave (204), over M4's Library with the sheets' illustrative conversations in the Host's contracts. A
/// question, a card, «Deshacer», the places it opens and «+» go through the real Host with a fake model. Problems go to problems.txt and make
/// the run fail.</summary>
sealed partial class Renderer
{
    /// <summary>What the fake model writes for the next question.</summary>
    string _reply = "ABOUT other\nHola.";
    TaskCompletionSource? _held, _half;

    static object Answered(string text) => EngineTypes.New("Infrastructure.Inference.AssistantAnswer", text, 1, 0, 1, true);

    public async Task<int> RunAssistantAsync(IReadOnlyList<string> languages, bool drafts = false, bool web = false, bool looks = false, bool images = false, bool itself = false)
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
        // D292: the model reads images, with the context that holds ten.
        if (images) EngineTypes.SetInternal(assistant, "Images", AssistantImageStates.Ready);
        var context = images ? 32_768 : 8192;
        EngineTypes.SetInternal(assistant, "Model", EngineFake.Create("Infrastructure.Inference.IAssistantModel", (method, args) => method.Name switch
        {
            "get_Context" => context,
            "EnterAsync" => Task.FromResult<IDisposable>(new MemoryStream()),
            // The first request decides, and the second writes the words under its topic, half of them before the rest when it is held.
            "AskAsync" => EngineTypes.Later(EngineTypes.Get("Infrastructure.Inference.AssistantAnswer"), Task.Run<object>(async () =>
            {
                if (_held is { } held) await held.Task.WaitAsync((CancellationToken)args[3]!);
                return Answered("ASKED: a check\n" + _reply);
            })),
            "FillAsync" => EngineTypes.Later(EngineTypes.Get("Infrastructure.Inference.AssistantAnswer"), Task.FromResult(Answered(DraftAnswer(args[0]!)))),
            "PickAsync" => EngineTypes.Later(EngineTypes.Get("Infrastructure.Inference.AssistantAnswer"), Task.FromResult(Answered("1"))),
            _ => EngineTypes.Later(EngineTypes.Get("Infrastructure.Inference.AssistantAnswer"), Task.Run<object>(async () =>
            {
                var words = _reply[(_reply.IndexOf('\n') + 1)..];
                var wrote = (Action<string>)args[1]!;
                wrote(words[..(words.Length / 2)]);
                if (_half is { } half) await half.Task.WaitAsync((CancellationToken)args[2]!);
                wrote(words[(words.Length / 2)..]);
                return Answered(words);
            })),
        }));
        var options = new VoiceFakes().Options(data);
        typeof(EngineOptions).GetProperty(nameof(EngineOptions.Assistant))!.SetValue(options, assistant);
        var host = HostApp.Build(new ClipperHostOptions { PipeName = _connection.PipeName, Engine = options });
        await host.StartAsync();
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            var window = new MainWindow { DataContext = _shell };
            await Settle(100);
            Check(window.InputBindings.OfType<System.Windows.Input.KeyBinding>().Any(k => k is { Key: System.Windows.Input.Key.J, Modifiers: System.Windows.Input.ModifierKeys.Control }
                && ReferenceEquals(k.Command, _shell.Assistant.ToggleCommand)), "Ctrl + J does not open the assistant: " + string.Join(", ", window.InputBindings.OfType<System.Windows.Input.KeyBinding>().Select(k => $"{k.Modifiers}+{k.Key} {k.Command?.GetType().Name ?? "no command"}")));
            Attach(window);
            _shell.ShowProjects();
            _ = FollowAssistantAsync();
            await Client.CreateProjectAsync("Escape from Tarkov", "squire-boy");
            var id = (await Client.CreateProjectAsync("Mandalorian", "game-communication")).Id;
            await Client.AddVoiceAsync(id, "Mando");
            foreach (var language in languages)
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                await Settle(800);
                if (web) await ShootWebAsync(language);
                else if (looks) await ShootLooksAsync(language, id);
                else if (itself) await ShootClipperItselfAsync(language, id);
                else if (images) await ShootImagesAsync(language, id);
                else if (drafts) await ShootDraftAsync(language);
                else await ShootAssistantAsync(language, id);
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

    // ------------------------------------------------------------------ the sheets' conversations, in the Host's contracts

    static AssistantValueDto Named(string text) => new(AssistantValueKinds.Text, text);
    static AssistantValueDto Category(string name) => new(AssistantValueKinds.Code, name);
    static AssistantValueDto Counted(string unit, int count) => new(AssistantValueKinds.Count, count.ToString(System.Globalization.CultureInfo.InvariantCulture), unit);
    static AssistantValueDto Amount(int number) => new(AssistantValueKinds.Number, number.ToString(System.Globalization.CultureInfo.InvariantCulture));
    static AssistantTextDto Say(string key, params (string Name, AssistantValueDto Value)[] values) => new(key, values.ToDictionary(v => v.Name, v => v.Value));
    static AssistantTextDto SayCount(string key, int count, params (string Name, AssistantValueDto Value)[] values) => new(key, values.ToDictionary(v => v.Name, v => v.Value), count);
    /// <summary>A line of an answer, with its names between «|» as code.</summary>
    static AssistantLineDto Line(string text, string kind = AssistantLineKinds.Text, string? mark = null) =>
        new(kind, [.. text.Split('|').Select((part, i) => new AssistantSpanDto(part.Trim('*'), i % 2 == 0 ? AssistantSpanStyles.Plain : part.StartsWith('*') ? AssistantSpanStyles.Bold : AssistantSpanStyles.Code)).Where(s => s.Text.Length > 0)], mark);
    static AssistantTextDto Only(AssistantValueDto value) => new("Assistant.Value", new Dictionary<string, AssistantValueDto> { ["value"] = value });

    static AssistantStepDto Step(string action, AssistantStepState state, AssistantTextDto title, IReadOnlyList<AssistantTextDto> details, string button, IReadOnlyList<AssistantClipDto>? clips = null,
        bool undo = false, bool stop = false, AssistantTextDto? progress = null, int? percent = null, AssistantTextDto? note = null, string? error = null, AssistantLinkDto? link = null) =>
        new(Guid.NewGuid(), action, state, title, details, Say("Assistant.Button." + button), clips, undo, stop, progress, percent, note, error, null, link);

    AssistantTurnDto Turn(Guid project, string question, AssistantTurnState state, params AssistantBlockDto[] blocks) =>
        new(Guid.NewGuid(), project, "Mandalorian", question, state, DateTimeOffset.UtcNow, blocks, Language: Loc.Instance.Language);

    void Talk(params AssistantTurnDto[] turns) => _shell.Assistant.Apply(new AssistantConversationDto(_shell.Assistant.ConversationId, turns));

    T? InPanel<T>(string id) where T : FrameworkElement => Find<T>(_host, e => e.IsVisible && AutomationProperties.GetAutomationId(e) == id);

    void Check(bool good, string what)
    {
        if (!good) _problems.Add("M8: " + what);
    }

    async Task ShootAssistantAsync(string language, Guid id)
    {
        var es = language == "es";
        var assistant = _shell.Assistant;
        assistant.IsOpen = false;
        assistant.ResetWidth();
        (_host.Width, _host.Height) = (2048, 1152);
        var project = await ProjectTabAsync(id, p => p.IsLibraryTab = true);
        var library = project.Library;
        library.AudioSource = S5Data.AudioOrFailure;
        library.CopyAudio = (item, start, length, stop) => S5Data.Audio(item.ToString("N"), start, length, stop);
        library.LevelSource = (_, _) => Task.FromResult(new ClipLevelDto(true, 21.3));
        library.Apply(await GridLibraryAsync(id, language));
        await Settle(400);
        library.Selected = library.Rows.First(r => r.Dto is { State: ClipState.Published, Kind: ClipKind.Speech });
        await Settle(500);

        // 194 A: closed, a tab on the right edge.
        Check(InPanel<Button>("AssistantTab") is not null && InPanel<Grid>("AssistantPanel") is null, "the closed tab does not show");
        Shot($"194A1-cerrado-{language}");
        assistant.IsOpen = true;
        await Settle(900);
        Check(assistant.ReservedWidth == 460 && InPanel<Grid>("AssistantPanel") is { ActualWidth: 460 }, $"the panel is {assistant.ReservedWidth} wide");
        Check(InPanel<TextBlock>("AssistantScope")?.Text == "Mandalorian", "the tag does not say the project");
        Shot($"199-vacio-{language}");

        // 194 A, open: a question answered with Clipper's figures.
        string[] low = ["cry", "sorry", "scream", "laugh", "insult", "effort"];
        int[] counts = [0, 2, 2, 3, 3, 3];
        var place = new AssistantPlaceDto(AssistantPages.Library, id, ClipState.Pending);
        var coverage = Turn(id, es ? "¿Qué le falta a Mando?" : "What is Mando missing?", AssistantTurnState.Done,
            new AssistantBlockDto(Lines: [Line(es ? "Mando tiene 96 clips publicados en 17 de las 18 categorías. No tiene ninguno de |cry|, y van justos |sorry| y |scream|." : "Mando has 96 published clips in 17 of the 18 categories. He has none of |cry|, and |sorry| and |scream| are short.")]),
            new AssistantBlockDto(Figures: new AssistantFiguresDto(Say("Assistant.Figure.Coverage", ("name", Named("Mando")), ("clips", Counted("Assistant.Unit.PublishedClips", 96)), ("covered", Amount(17)), ("categories", Amount(18))),
                [.. low.Select((name, i) => new AssistantFigureDto(Only(Category(name)), Only(Amount(counts[i])), counts[i] == 0))], [],
                [new AssistantLinkDto(SayCount("Assistant.See.DoubtfulOf", 23, ("name", Named("Mando"))), place), new AssistantLinkDto(Say("Clips.View.Coverage"), place with { State = null, Coverage = true })])));
        Talk(coverage);
        await Settle(500);
        Shot($"194A2-abierto-{language}");

        // 195: the width, remembered, never past what the page needs; a narrow window has it over the page.
        assistant.SetWidth(618, keep: true);
        await Settle(400);
        Check(assistant.ReservedWidth == 618 && DesktopPreferences.ReadNumber("assistantWidth") == 618, "the width is not kept");
        Shot($"195-ancho-{language}");
        assistant.SetWidth(5000, keep: false);
        // Beside the Library, which keeps 1190 since the vertical window's V1 (D284): 2048 - 180 - 1190.
        Check(assistant.PanelWidth is > 670 and < 690, $"the widest panel is {assistant.PanelWidth}");
        assistant.SetWidth(10, keep: false);
        Check(assistant.PanelWidth == 360, $"the narrowest panel is {assistant.PanelWidth}");
        assistant.ResetWidth();
        await SizeShotAsync($"195-ventana-estrecha-{language}", 1180, 720);
        (_host.Width, _host.Height) = (1180, 720);
        await Settle(300);
        Check(assistant is { IsOver: true, ReservedWidth: 0 }, "a narrow window does not open it over the page");
        (_host.Width, _host.Height) = (2048, 1152);
        await Settle(400);

        // 196 B: a plan, and the same one while it runs.
        AssistantStepDto Noise(bool done) => Step("project.noise", done ? AssistantStepState.Done : AssistantStepState.Waiting, Say(done ? "Assistant.Do.SettingOn.Done" : "Assistant.Do.SettingOn.Title", ("setting", new AssistantValueDto(AssistantValueKinds.Key, "Assistant.Setting.Noise"))),
            [Say("Assistant.Do.CategoryOff.Detail"), Say("Assistant.Can.Undo")], "On", undo: done);
        AssistantStepDto Insult(bool done) => Step("category.switch", done ? AssistantStepState.Done : AssistantStepState.Waiting, Say(done ? "Assistant.Do.CategoryOff.Done" : "Assistant.Do.CategoryOff.Title", ("name", Category("insult"))),
            [SayCount("Assistant.Do.CategoryOff.Clips", 3), Say("Assistant.Can.Undo")], "Off", undo: done);
        AssistantStepDto Extract(bool going) => Step("extraction.start", going ? AssistantStepState.Running : AssistantStepState.Waiting, Say("Assistant.Do.Extract.Title"),
            [SayCount("Assistant.Do.Extract.Time", 2, ("time", new AssistantValueDto(AssistantValueKinds.Seconds, "840"))), Say("Assistant.Can.Stop")], "Extract", stop: going, percent: going ? 22 : null,
            progress: going ? Say("Assistant.Progress.Extracting", ("file", Named("S01E02.mkv")), ("at", Amount(1)), ("total", Amount(2)), ("time", new AssistantValueDto(AssistantValueKinds.Seconds, "660"))) : null);
        var several = es ? "Activa la reducción de ruido, quita «insult» de este proyecto y extrae lo que falta" : "Turn noise reduction on, take “insult” out of this project and extract what is left";
        Talk(Turn(id, several, AssistantTurnState.Done, new AssistantBlockDto(Text: Say("Assistant.Say.Plan")), new AssistantBlockDto(Card: new AssistantCardDto(Guid.NewGuid(), false, true, id, [Noise(false), Insult(false), Extract(false)]))));
        await Settle(500);
        var card = assistant.Turns[^1].Blocks.OfType<AssistantCard>().Single();
        Check(card.IsPlan && card.RunText == Loc.Format("Assistant.Card.DoAll", ("count", 3)) && card.CanRun, $"the plan's button reads «{card.RunText}»");
        Shot($"196B1-plan-{language}");
        card.Steps[2].IsMarked = false;
        Check(card.RunText == Loc.Format("Assistant.Card.DoAll", ("count", 2)), "a mark taken off is not counted");
        Talk(Turn(id, several, AssistantTurnState.Done, new AssistantBlockDto(Text: Say("Assistant.Say.Plan")), new AssistantBlockDto(Card: new AssistantCardDto(Guid.NewGuid(), false, false, id, [Noise(true), Insult(true), Extract(true)]))));
        await Settle(500);
        Shot($"196B2-plan-en-marcha-{language}");

        // 198: the permission.
        assistant.MenuCommand.Execute(null);
        await Settle(400);
        Check(assistant.IsMenuOpen && assistant.Modes.Count == 3 && InPanel<Border>("AssistantModeMenu") is not null, "the permission menu does not open");
        Shot($"198-permiso-{language}");
        await assistant.SetModeAsync(AssistantModes.Auto);
        Check(!assistant.IsMenuOpen && assistant.ModeText == Loc.Text("Assistant.Mode.auto"), "the permission does not change");
        await assistant.SetModeAsync(AssistantModes.Ask);
        // What the Host says of the change comes first.
        await Settle(600);
        assistant.SetInfo(new AssistantDto(AssistantModes.Off, [AssistantModes.Off], "Qwen3.5 4B", null, 1200, 12_000));
        assistant.IsMenuOpen = true;
        await Settle(300);
        Check(assistant.Modes.Count(m => m.CanChoose) == 1, "a model that only answers can act");
        Shot($"198-solo-responde-{language}");
        assistant.IsMenuOpen = false;
        await assistant.RefreshAsync();

        // 199: the waits, a failure and no model.
        var question = es ? "¿Qué falta?" : "What is missing?";
        await ShootGuideAsync(language, id);
        Talk(Turn(id, question, AssistantTurnState.Cancelled), Turn(id, question, AssistantTurnState.Failed) with { ErrorReason = "time" }, Turn(id, question, AssistantTurnState.Loading));
        await Settle(1300);
        Check(assistant.IsBusy && InPanel<Button>("AssistantStopAsking") is not null && InPanel<Button>("AssistantSend") is null, "a question that waits cannot be cancelled in the box");
        Shot($"199-cargando-{language}");
        Talk(Turn(id, question, AssistantTurnState.Waiting));
        await Settle(400);
        Shot($"199-esperando-{language}");
        assistant.SetInfo(new AssistantDto(AssistantModes.Ask, [AssistantModes.Off, AssistantModes.Ask], null, "noModels", 1200, 12_000));
        Talk(Turn(id, es ? "Confunde a dos personajes, ¿qué hago?" : "It mixes up two characters, what do I do?", AssistantTurnState.Done, new AssistantBlockDto(Guide: new AssistantGuideDto(true, GuideLinks(es))), new AssistantBlockDto(NoModel: true)));
        await Settle(400);
        Shot($"199-sin-modelo-{language}");
        await assistant.RefreshAsync();

        // 203 A and 204: the clips of a card, what an action leaves, one that changed and one that deletes.
        AssistantClipDto Clip(string text, string under, long ms) => new(Guid.NewGuid().ToString("N"), text, under, ms, "Mando", "follow");
        var clips = new[] { Clip("Come with me if you want to live here.", es ? "Ven conmigo si quieres vivir aquí." : "Mando · follow", 2400), Clip("Follow the river to the camp.", es ? "Sigue el río hasta el campamento." : "Mando · follow", 1900),
            Clip("Stay close.", es ? "Quédate cerca." : "Mando · follow", 900) };
        Talk(Turn(id, es ? "Aprueba los dudosos de Mando en follow" : "Approve Mando's doubtful clips in follow", AssistantTurnState.Done, new AssistantBlockDto(Text: Say("Assistant.Say.Clips")),
            new AssistantBlockDto(Card: new AssistantCardDto(Guid.NewGuid(), false, true, id, [Step("clips.approve", AssistantStepState.Waiting, SayCount("Assistant.Do.Approve.Title", 3), [Say("Assistant.Can.Undo")], "Approve", clips)]))));
        await Settle(400);
        card = assistant.Turns[^1].Blocks.OfType<AssistantCard>().Single();
        card.First.Clips[1].IsMarked = false;
        Check(card.RunText.EndsWith(" 2", StringComparison.Ordinal), $"the button counts «{card.RunText}»");
        await Settle(200);
        Shot($"203A-clips-{language}");
        foreach (var clip in card.First.Clips) clip.IsMarked = false;
        Check(!card.CanRun, "a card with no clip marked can be pressed");
        AssistantBlockDto Alone(bool deletes, bool open, AssistantStepDto step) => new(Card: new AssistantCardDto(Guid.NewGuid(), deletes, open, id, [step]));
        Talk(
            Turn(id, es ? "Aprueba los dudosos de Mando" : "Approve Mando's doubtful clips", AssistantTurnState.Done, Alone(false, false, Step("clips.approve", AssistantStepState.Done, SayCount("Assistant.Do.Approve.Done", 2), [], "Approve", undo: true))),
            Turn(id, es ? "Extrae lo que falta" : "Extract what is left", AssistantTurnState.Done, Alone(false, false, Extract(true))),
            Turn(id, es ? "Recházalos" : "Reject them", AssistantTurnState.Done, Alone(false, false, Step("clips.reject", AssistantStepState.Changed, SayCount("Assistant.Do.Approve.Title", 2), [], "Approve"))),
            Turn(id, es ? "Borra a Mando" : "Delete Mando", AssistantTurnState.Done, new AssistantBlockDto(Text: Say("Assistant.Say.Delete")),
                Alone(true, true, Step("voices.delete", AssistantStepState.Waiting, Say("Assistant.Do.VoiceDelete.Title", ("name", Named("Mando"))),
                    [Say("Assistant.Do.VoiceDelete.Holds", ("samples", Counted("Assistant.Unit.Samples", 12))), SayCount("Assistant.Do.VoiceDelete.Clips", 96), Say("Assistant.Can.Not")], "DeleteVoice"))));
        await Settle(500);
        Check(InPanel<Button>("AssistantCardDelete") is not null, "the card that deletes has no button of its own");
        Shot($"204-acciones-{language}");

        await UseAssistantAsync(language, id);
        assistant.IsOpen = false;
        (_host.Width, _host.Height) = (1600, 900);
        await Settle(300);
    }

    static IReadOnlyList<AssistantGuideLinkDto> GuideLinks(bool es) => es
        ? [new("Voices/10", "Voces", "Qué puede fallar"), new("Voices/7", "Voces", "La exigencia y el medidor"), new("The-Library/10", "La Biblioteca", "Cambiar el personaje o la categoría")]
        : [new("Voices/10", "Voices", "What can go wrong"), new("Voices/7", "Voices", "Strictness and the meter"), new("The-Library/10", "The Library", "Change the character or category")];

    /// <summary>M7.1 (199, 205 B, 206; D265): the guide's sections found while the model loads, an answer with its steps and the sections it used, one of them unfolded, one being written,
    /// one stopped halfway and one with something left out.</summary>
    async Task ShootGuideAsync(string language, Guid id)
    {
        var es = language == "es";
        var assistant = _shell.Assistant;
        var question = es ? "Confunde a dos personajes, ¿qué hago?" : "It mixes up two characters, what do I do?";
        Talk(Turn(id, question, AssistantTurnState.Loading, new AssistantBlockDto(Guide: new AssistantGuideDto(true, GuideLinks(es)))));
        await Settle(400);
        Check(assistant.Turns[^1].Blocks.Single() is AssistantGuide { Found: true, Links.Count: 3 } && InPanel<Border>("AssistantGuide") is not null, "the guide's sections do not show while the model loads");
        Shot($"199-guia-cargando-{language}");
        IReadOnlyList<AssistantLineDto> lines = es
            ? [Line("Suele pasar cuando dos voces se parecen y a una le faltan muestras. Yo haría esto, por orden:"), Line("En |*Voces*|, abre el personaje al que le llegan frases ajenas y responde |*No*| a las sugerencias que no sean suyas.", AssistantLineKinds.Step, "1"),
                Line("Confírmale frases variadas, fuertes y suaves: con 5 o más se le distingue mejor.", AssistantLineKinds.Step, "2"), Line("Si aun así se cuelan, pulsa |*Fijarla a mano*| y ponle una exigencia más estricta.", AssistantLineKinds.Step, "3"),
                Line("Si el error está en clips ya hechos, también puedes cambiarles el personaje en la Biblioteca.")]
            : [Line("It happens when two voices are alike and one of them lacks samples. I would do this, in order:"), Line("In |*Voices*|, open the character that gets other people's phrases and answer |*No*| to the suggestions that are not theirs.", AssistantLineKinds.Step, "1"),
                Line("Confirm varied phrases, loud and soft: with 5 or more it is told apart better.", AssistantLineKinds.Step, "2"), Line("If some still slip in, select |*Set it by hand*| and make it stricter.", AssistantLineKinds.Step, "3"),
                Line("If the mistake is in clips already made, you can also change their character in the Library.")];
        var writing = Turn(id, question, AssistantTurnState.Writing, new AssistantBlockDto(Lines: [.. lines.Take(2)]));
        Talk(writing);
        await Settle(400);
        var turn = assistant.Turns[^1];
        Check(turn is { IsWaiting: true, WaitingText: { } waiting } && waiting == Loc.Text("Assistant.State.Writing") && turn.CancelText == Loc.Text("Assistant.State.Stop"), "an answer being written does not say so");
        Shot($"206-escribiendo-{language}");
        var first = ((AssistantLines)turn.Blocks[0]).Lines[0];
        Talk(writing with { State = AssistantTurnState.Done, Blocks = [new AssistantBlockDto(Lines: lines), new AssistantBlockDto(Guide: new AssistantGuideDto(false, GuideLinks(es)))] });
        await Settle(400);
        Check(((AssistantLines)turn.Blocks[0]).Lines is { Count: 5 } grown && ReferenceEquals(grown[0], first), "the answer does not grow in its place");
        Shot($"206-terminada-{language}");
        // 205 B: read from the real Host, in the language of the answer.
        var guide = (AssistantGuide)turn.Blocks[1];
        guide.Links[1].ToggleCommand.Execute(null);
        await Until(() => guide.Links[1].HasLines, "a section of the guide");
        Check(guide.Links[1].Lines.Count >= 5 && guide.Links[1].Lines.Any(l => l.HasMark) && guide.Links[1].Lines.SelectMany(l => l.Pieces).Any(p => p.Bold && p.Text == Loc.TextIn("Voices.Meter.Fix", language)) , "the section is not the guide's: " + string.Join(" / ", guide.Links[1].Lines.SelectMany(l => l.Pieces).Where(p => p.Bold).Select(p => p.Text)));
        await Settle(400);
        Shot($"205B-seccion-{language}");
        guide.Links[1].ToggleCommand.Execute(null);
        Check(!guide.Links[1].HasLines, "a section does not fold again");
        // A screen reader is told whether it is open.
        var fold = InPanel<CrossVoiceClipper.Desktop.Ui.FoldButton>("AssistantGuideLink");
        var section = fold?.DataContext as AssistantSection;
        string? State() => fold is null ? null : ((System.Windows.Automation.Provider.IExpandCollapseProvider)System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(fold).GetPattern(System.Windows.Automation.Peers.PatternInterface.ExpandCollapse)).ExpandCollapseState.ToString();
        var closed = State();
        section?.ToggleCommand.Execute(null);
        await Settle(200);
        Check(closed == "Collapsed" && State() == "Expanded", $"the section's button says {closed}, then {State()}");
        section?.ToggleCommand.Execute(null);
        Talk(Turn(id, es ? "¿Cuántos vídeos puedo meter en un proyecto?" : "How many videos can I put in a project?", AssistantTurnState.Done,
                new AssistantBlockDto(Lines: [Line(es ? "Los que quieras: puedes añadir archivos, carpetas enteras y enlaces." : "As many as you want: you can add files, whole folders and links.")]), new AssistantBlockDto(Note: SayCount("Assistant.Note.Left", 1)),
                new AssistantBlockDto(Guide: new AssistantGuideDto(false, [es ? new("Your-first-project/2", "Tu primer proyecto", "Añade fuentes") : new("Your-first-project/2", "Your first project", "Add sources")]))),
            Turn(id, es ? "Explícame todo lo de exportar" : "Explain all about exporting", AssistantTurnState.Cancelled, new AssistantBlockDto(Lines: [Line(es ? "Desde |*Exportación*| eliges un perfil y a quién exportas." : "From |*Export*| you choose a profile and who to export.")])));
        await Settle(400);
        Check(assistant.Turns[^1].CancelledText == Loc.Text("Assistant.State.Stopped"), "one stopped halfway does not say so");
        Shot($"206-quitada-y-parada-{language}");
    }

    /// <summary>The real Host: a question with the page it was asked from, a card pressed and undone, a filter of the Library, a page, a
    /// question cancelled and another conversation.</summary>
    async Task UseAssistantAsync(string language, Guid id)
    {
        var assistant = _shell.Assistant;
        assistant.NewCommand.Execute(null);
        await Settle(200);
        await ((ProjectViewModel)_shell.Page!).Library.RefreshAsync();
        Check(!assistant.HasTurns && assistant.Examples.Count == 4 && InPanel<StackPanel>("AssistantEmpty") is not null, "«+» does not leave the conversation empty");
        async Task<AssistantTurn> AskAsync(string reply, string question)
        {
            _reply = reply;
            assistant.Text = question;
            var before = assistant.Turns.Count;
            assistant.SendCommand.Execute(null);
            await Until(() => assistant.Turns.Count == before + 1 && !assistant.IsBusy, "an answer to «" + question + "»");
            var last = assistant.Turns[^1];
            if (last.IsFailed) _problems.Add("M8: no answer to «" + question + "»: " + last.FailedText + " " + assistant.ErrorText);
            return last;
        }
        // D262: answered in the language of the question, with a page by its name on the screen.
        var spoken = await AskAsync("", language == "es" ? "can you speak English?" : "¿me hablas en español?");
        var said = spoken.Blocks.OfType<AssistantSaid>().Select(b => string.Concat(b.Pieces.Select(p => p.Text))).ToList();
        Check(said.Count == 2 && said[0] == Loc.TextIn("Assistant.Say.Language", language == "es" ? "en" : "es") && said[1].Contains(Loc.Text("Nav.Settings"), StringComparison.Ordinal), "asked for another language, it says «" + string.Join(" ", said) + "»");
        assistant.NewCommand.Execute(null);
        await Settle(200);
        var turn = await AskAsync("DO\nnoise reduction off", "quita la reducción de ruido");
        Check(assistant.Text == "", "the box keeps what was sent");
        if (turn.Blocks.OfType<AssistantCard>().SingleOrDefault() is not { } card)
        {
            _problems.Add("M8: no card for «quita la reducción de ruido»: " + string.Concat(turn.Blocks.OfType<AssistantSaid>().SelectMany(b => b.Pieces).Select(p => p.Text)));
            return;
        }
        Check(card is { ShowAsk: true, CanRun: true }, "the action has no card");
        Check(card.First.PlainTitle.StartsWith("Desactivar", StringComparison.Ordinal), $"asked in Spanish, the card reads «{card.First.PlainTitle}»");
        await Settle(300);
        Shot($"204-real-tarjeta-{language}");
        card.RunCommand.Execute(null);
        await Until(() => card.First.IsDone, "the action done");
        Check(await NoiseAsync(id) == false, "the project's noise reduction did not change");
        card.First.UndoCommand.Execute(null);
        await Until(() => card.First.Dto.State == AssistantStepState.Undone, "the action undone");
        Check(await NoiseAsync(id) is null, "«Deshacer» did not take it back");
        await Settle(300);
        Shot($"204-real-deshecho-{language}");

        await AskAsync("DO\nshow the published clips of \"Mando\"", "enséñame los publicados de Mando");
        await Until(() => _shell.Page is ProjectViewModel { IsLibraryTab: true, Library.IsPublished: true } p && p.Library.Character?.Name == "Mando", "the Library with its filters");
        await AskAsync("DO\ngo to settings", "ve a los ajustes");
        await Until(() => _shell.IsSettingsSection, "Ajustes");
        Check(assistant.Turns.Count == 3 && assistant.ScopeText == Loc.Text("Assistant.Scope.All"), "the conversation is not kept from page to page");
        Shot($"194A-ajustes-{language}");
        await AskAsync("DO\nopen project \"Mandalorian\"", "abre Mandalorian");
        await Until(() => _shell.Page is ProjectViewModel p && p.Item.Id == id, "the project opened");

        // M7.1: an answer stopped while it is written keeps what it had written.
        _half = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _reply = "CANNOT how-to\n[1]\nPrimero mira la Biblioteca. Luego revisa los dudosos. Esto ya no se ve. Ni esto tampoco. Ni lo de más allá.";
        assistant.Text = "¿por dónde empiezo a revisar?";
        assistant.SendCommand.Execute(null);
        await Until(() => assistant.Turns[^1].Blocks.OfType<AssistantLines>().Any(), "the first sentences of an answer");
        assistant.CancelCommand.Execute(null);
        await Until(() => assistant.Turns[^1].IsCancelled, "an answer stopped");
        _half = null;
        Check(assistant.Turns[^1].Blocks.OfType<AssistantLines>().Single().Lines.SelectMany(l => l.Pieces).First().Text.StartsWith("Primero mira la Biblioteca.", StringComparison.Ordinal)
            && assistant.Turns[^1].CancelledText == Loc.TextIn("Assistant.State.Stopped", "es") && assistant.Turns[^1].Blocks.OfType<AssistantGuide>().Any(), "«Parar» does not keep what was written");
        assistant.NewCommand.Execute(null);
        await Settle(200);
        _held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        assistant.Text = "una más";
        assistant.SendCommand.Execute(null);
        await Until(() => assistant.Turns.Count == 1 && assistant.IsBusy, "a question that waits");
        assistant.CancelCommand.Execute(null);
        await Until(() => assistant.Turns[^1].IsCancelled && !assistant.IsBusy, "a question cancelled");
        _held = null;
        assistant.Text = new string('a', 1300);
        Check(!assistant.CanSend && assistant.OverText.Length > 0, "a question too long can be sent");
        assistant.Text = "";
        assistant.NewCommand.Execute(null);
        await Settle(200);
    }

    /// <summary>The renders' Host has no process to follow, so its events are read here.</summary>
    async Task FollowAssistantAsync()
    {
        try
        {
            await foreach (var item in Client.EventsAsync())
                if (item.Kind == HostEventKinds.AssistantChanged) _shell.Assistant.OnChanged(item.Data.GetValueOrDefault("conversation"));
        }
        catch (Exception ex) when (ex is HostApiException or IOException or System.Net.Http.HttpRequestException or OperationCanceledException) { }
    }

    async Task<bool?> NoiseAsync(Guid id) => (await Client.ProjectCategoriesAsync(id)).NoiseReductionOverride;

    async Task Until(Func<bool> done, string what)
    {
        var until = Environment.TickCount64 + 15_000;
        while (!done() && Environment.TickCount64 < until) await Settle(50);
        if (!done()) _problems.Add("M8: never came: " + what);
    }
}
