using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>Slice S4 (D85–D88): the Voices tab (51 A with its shared character and sheet states), the
/// single-voice question (52 A), preparation in the Sources tab (53 A), the graphics card list (54 B)
/// and the Settings strictness, in Spanish and English. The Host runs in this process with fake media,
/// language detection, preparation and GPU probe: no model, tool or network is used. Problems
/// (missing catalog keys, binding errors, failed checks) go to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    const string Season = "Temporada 1";

    public async Task<int> RunVoicesAsync()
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
            var originals = Path.Combine(_temp, "Originales");

            // Mandalorian (53 A, 51 A): a watched folder of six episodes and a single file. S01E03 fails
            // twice and stays «No se pudo preparar»; S01E05 holds while it transcribes, at 38 %.
            var mandalorian = (await Client.CreateProjectAsync("Mandalorian", "game-communication")).Id;
            var season = Path.Combine(originals, Season);
            fakes.File(season, "S01E01.mkv", "e01", VoiceFakes.Script(70, 8, ("Mando", 3), ("Greef Karga", 2), ("Kuiil", 1)));
            fakes.File(season, "S01E02.mkv", "e02", VoiceFakes.Script(70, 8, ("Mando", 4), ("Kuiil", 1)));
            fakes.File(season, "S01E03.mkv", "e03", VoiceFakes.Script(70, 8, ("Mando", 2), ("Greef Karga", 2), ("Cara Dune", 1)));
            fakes.File(season, "S01E04.mkv", "e04", VoiceFakes.Script(70, 8, ("Mando", 2), ("Cara Dune", 1), ("Stranger", 2)));
            fakes.File(season, "S01E05.mkv", "e05", VoiceFakes.Script(70, 8, ("Mando", 2), ("Cara Dune", 1)));
            fakes.File(season, "S01E06.mkv", "e06", VoiceFakes.Script(70, 8, ("Mando", 2), ("Greef Karga", 1)));
            var behind = fakes.File(originals, "Detrás de las cámaras.mkv", "behind", VoiceFakes.Script(40, 8, ("Mando", 1), ("Cara Dune", 1)));
            fakes.Fail["e03"] = 2;
            fakes.Hold["e05"] = 0.38;
            await Client.OpenProjectAsync(mandalorian);
            await Client.AddSourcesAsync(mandalorian, new SourceAddRequest(SourceKind.Folder, [season], null));
            await Client.AddSourcesAsync(mandalorian, new SourceAddRequest(SourceKind.File, [behind], null));
            await WaitItemsAsync(mandalorian, "Mandalorian", items => items.Count(i => i.Preparation == PreparationState.Prepared) >= 3
                && items.Any(i => i.Name == "S01E03.mkv" && i.Preparation == PreparationState.Failed)
                && items.Any(i => i.Name == "S01E05.mkv" && i.Preparation == PreparationState.Transcribing));
            await ConfirmMandalorianAsync(mandalorian);

            // Squire Boy (52 A): one file where a single voice speaks.
            var squire = (await Client.CreateProjectAsync("Squire Boy", "squire-boy")).Id;
            var battle = fakes.File(originals, "Every battle cry.mkv", "squire", VoiceFakes.Script(36, 8, ("Squire", 1)), 300_000);
            await PrepareAsync(squire, battle, "Squire Boy", items => items.All(i => i.Preparation == PreparationState.Prepared));

            // Escape from Tarkov (sheet case 3): the audio engine closes during «Raid 1», which is prepared again.
            var tarkov = (await Client.CreateProjectAsync("Escape from Tarkov", "game-communication")).Id;
            var raid = fakes.File(originals, "Raid 1.mkv", "raid", VoiceFakes.Script(36, 8, ("Mando", 1), ("Stranger", 1)), 300_000);
            fakes.Fail["raid"] = 1;
            fakes.Hold["raid"] = 0.2;
            await PrepareAsync(tarkov, raid, "Escape from Tarkov", _ => true);
            await WaitVoicesAsync(tarkov, "Tarkov restarted", v => v.RestartedItem is not null);
            await WaitHeldAsync(tarkov, "Raid 1.mkv");

            // The Expanse (sheet case 1): preparing, no samples yet.
            var expanse = (await Client.CreateProjectAsync("The Expanse", "game-communication")).Id;
            var first = fakes.File(originals, "Episodio 1.mkv", "exp1", VoiceFakes.Script(36, 8, ("Mando", 1), ("Cara Dune", 1)), 300_000);
            fakes.File(originals, "Episodio 2.mkv", "exp2", VoiceFakes.Script(36, 8, ("Mando", 1), ("Cara Dune", 1)), 300_000);
            fakes.Hold["exp1"] = 0.6;
            await Client.OpenProjectAsync(expanse);
            await Client.AddSourcesAsync(expanse, new SourceAddRequest(SourceKind.File, [first, Path.Combine(originals, "Episodio 2.mkv")], null));
            await WaitItemsAsync(expanse, "The Expanse", items => items.Any(i => i.Preparation == PreparationState.Transcribing));

            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                await ShootVoicesAsync(language, mandalorian, squire, tarkov, expanse);
            }

            // The checks that change what the screens show come after them.
            Loc.Instance.SetLanguage(Languages.Spanish);
            await Client.SetLanguageAsync(Languages.Spanish);
            await CheckActionsAsync(mandalorian, squire);
            await CheckMomentAnswersAsync(fakes, originals);
            await ShootNewVoiceAsync(fakes, originals);

            // Sheet case 2: no audio models. The preparer is not ready, so the files wait.
            fakes.Ready = false;
            var waiting = (await Client.CreateProjectAsync("Sin modelos", "game-communication")).Id;
            var clip = fakes.File(originals, "Clip.mkv", "clip", VoiceFakes.Script(20, 8, ("Mando", 1)), 200_000);
            await PrepareAsync(waiting, clip, "Sin modelos", items => items.All(i => i.Preparation == PreparationState.WaitingForModels));
            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                Loc.Instance.SetLanguage(language);
                var project = await VoicesTabAsync(waiting);
                if (!project.Voices.ModelsMissing) _problems.Add("sheet 2: the models banner does not show");
                Shot($"51-sin-modelos-{language}");
                project.IsSourcesTab = true;
                await project.Sources.RefreshAsync();
                await Settle();
                Shot($"53A-esperando-modelos-{language}");
            }

            // 54 B: two compatible cards and one below the floor.
            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                Loc.Instance.SetLanguage(language);
                _shell.ShowModels();
                await Settle(2000);
                if (!_shell.Models.CanChooseGpu) _problems.Add($"54B ({language}): no graphics card list with {_shell.Models.GpuChoices.Count} choices");
                Shot($"54B-tarjeta-{language}");
            }
            Loc.Instance.SetLanguage(Languages.Spanish);
            if (_shell.Models.GpuChoices.FirstOrDefault(c => c.Uuid == VoiceFakes.Rtx3070) is { } other)
            {
                _shell.Models.SelectedGpu = other;
                await Settle(1500);
                var chosen = (await Client.ModelsAsync()).ChosenGpu;
                if (chosen != VoiceFakes.Rtx3070) _problems.Add($"54B: choosing the RTX 3070 stored {chosen ?? "nothing"}");
                Shot("54B-elegida-es");
            }
            else _problems.Add("54B: the RTX 3070 is not offered");

            // Settings: the custom strictness follows D88 (10–70 %, margin 0–40 %).
            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                Loc.Instance.SetLanguage(language);
                _shell.ShowSettings();
                await Settle();
                _shell.Settings.Customize = true;
                await Settle(400);
                Shot($"35B-exigencia-{language}");
            }
            CheckSlider("SettingsSimilarity", 10, 70);
            CheckSlider("SettingsMargin", 0, 40);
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

    /// <summary>The characters of the mockups, confirmed through the API as the chips would: Mando and Greef
    /// Karga recognized, Cara Dune with two references, Kuiil just added, and two negative answers.</summary>
    async Task ConfirmMandalorianAsync(Guid project)
    {
        var ids = new Dictionary<string, Guid>();
        foreach (var name in new[] { "Mando", "Greef Karga", "Cara Dune", "Kuiil" }) ids[name] = (await Client.AddVoiceAsync(project, name)).Id;
        var wanted = new Dictionary<string, int> { ["Mando"] = 5, ["Greef Karga"] = 3, ["Cara Dune"] = 2 };
        var negative = new Queue<PhraseLabelKind>([PhraseLabelKind.Other, PhraseLabelKind.Mixed]);
        // Mando's references come from the end of the list, so the first samples shown mix every answer.
        var mando = (await Client.VoicesAsync(project, 200)).Pool.Where(p => VoiceFakes.Speaker(p.Text) == "Mando").Reverse().Take(wanted["Mando"]).ToList();
        foreach (var sample in mando) await Client.SetPhraseLabelAsync(project, sample.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, ids["Mando"], null));
        wanted["Mando"] -= mando.Count;
        foreach (var pool in new[] { 24, 200 })
            foreach (var sample in (await Client.VoicesAsync(project, pool)).Pool.Where(p => p.Label is null))
            {
                var voice = VoiceFakes.Speaker(sample.Text);
                if (voice is not null && wanted.TryGetValue(voice, out var left) && left > 0)
                {
                    await Client.SetPhraseLabelAsync(project, sample.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, ids[voice], null));
                    wanted[voice] = left - 1;
                }
                else if (voice == "Stranger" && negative.Count > 0)
                    await Client.SetPhraseLabelAsync(project, sample.Id, new PhraseLabelRequest(negative.Dequeue(), null, null));
            }
        if (wanted.Values.Any(v => v > 0)) _problems.Add("51A: not enough samples to confirm: " + string.Join(", ", wanted.Where(p => p.Value > 0).Select(p => $"{p.Key} {p.Value}")));
    }

    async Task ShootVoicesAsync(string language, Guid mandalorian, Guid squire, Guid tarkov, Guid expanse)
    {
        // 51 A: «Muestras por asignar».
        var project = await VoicesTabAsync(mandalorian);
        await WaitHeldAsync(mandalorian, "S01E05.mkv");
        var voices = project.Voices;
        if (voices.Characters.Count != 4) _problems.Add($"51A: {voices.Characters.Count} characters instead of 4");
        if (project.VoicesBadge != "4" || !project.VoicesAttention) _problems.Add($"51A: badge «{project.VoicesBadge}», attention {project.VoicesAttention}");
        if (voices.Panel is not PoolPanel { HasRows: true }) _problems.Add($"51A: the pool is not selected or empty ({voices.Panel?.GetType().Name})");
        if (voices.Pending.Any(e => e.Kind != VoiceEntryKind.Pool && e.Kind != VoiceEntryKind.Question))
            _problems.Add("51A: an entry other than the pool or a question under «Por confirmar» (D90)");
        Shot($"51A-muestras-{language}");
        await TallShotAsync($"51A-muestras-alta-{language}");

        // 51, shared: a character with two references, suggestions and its strictness.
        voices.Select(voices.Characters.First(e => e.Title == "Cara Dune"));
        await Settle(1200);
        // D314: nothing is counted until it is recognized; the box says how many references are missing.
        if (voices.Panel is not CharacterPanel { HasReferences: true, HasStop: true, HasCount: false } cara) _problems.Add("51: Cara Dune's detail did not load");
        else
        {
            if (cara.References.Count != 2) _problems.Add($"51: Cara Dune shows {cara.References.Count} references");
            if (cara.ReferencesOpen || !cara.HasReferences) _problems.Add("51: the references are not folded to one line (D94)");
            if (!cara.Deck.HasCard) _problems.Add("51: Cara Dune has no suggestion card (D224)");
        }
        Shot($"51-personaje-{language}");
        await TallShotAsync($"51-personaje-alta-{language}");
        if (voices.Panel is CharacterPanel folded)
        {
            folded.ToggleReferencesCommand.Execute(null);
            await Settle(300);
            if (!folded.ReferencesOpen) _problems.Add("51: «Ver» did not open the references (D94)");
            await TallShotAsync($"51-personaje-referencias-{language}");
            folded.ToggleReferencesCommand.Execute(null);
        }
        if (voices.Panel is CharacterPanel open)
        {
            open.Customize = true;
            await Settle(300);
            Shot($"51-personaje-personalizar-{language}");
            open.Customize = false;
        }
        voices.Select(voices.Characters.First(e => e.Title == "Mando"));
        await Settle(1200);
        Shot($"51-personaje-reconocido-{language}");

        // D224 with D90 and D92: on a suggestion card, «No» stores «No es de la lista» and keeps the card; «Confirmar y siguiente» moves on
        // and «Deshacer» brings it back without its answer; «Es Mando, con ruido» keeps the phrase his without a new reference.
        if (voices.Panel is CharacterPanel mando && language == "es" && mando.Deck.Card is { } card)
        {
            var id = card.Id;
            var item = mando.Deck.Current!.ItemId;
            card.Answers[3].Command.Execute(null);
            await Settle(1200);
            var label = (await Client.VoicesAsync(mandalorian, 500, item)).Pool.FirstOrDefault(p => p.Id == id)?.Label
                ?? (await Client.MomentPhrasesAsync(mandalorian, item, mando.Deck.Current.StartMs, mando.Deck.Current.EndMs)).Phrases.FirstOrDefault(p => p.Id == id)?.Label;
            if (label is not PhraseLabelKind.Other) _problems.Add($"51: «No» stored {label?.ToString() ?? "nothing"} instead of «No es de la lista» (D90)");
            if (mando.Deck.Current?.Id != id) _problems.Add("51: an answer changed the card (D224)");
            mando.Deck.ConfirmCommand.Execute(null);
            await Settle(1500);
            if (!mando.Deck.HasLast || mando.Deck.Current?.Id == id) _problems.Add("51: «Confirmar y siguiente» did not move on (D224)");
            Shot("51-personaje-deshacer-es");
            mando.Deck.UndoCommand.Execute(null);
            await Settle(1500);
            if (mando.Deck.Current?.Id != id || mando.Deck.Card?.IsAnswered == true) _problems.Add("51: «Deshacer» did not bring the card back without its answer (D224)");
            if (mando.Deck.Card is { } again)
            {
                var references = (await Client.VoiceAsync(mandalorian, mando.VoiceId)).References.Count;
                again.Answers[1].Command.Execute(null);
                await Settle(1200);
                if ((await Client.VoiceAsync(mandalorian, mando.VoiceId)).References.Count != references || mando.Deck.Card?.IsAnswered != true)
                    _problems.Add("51: «Es Mando, con ruido» did not keep the phrase his without a reference (D92)");
                Shot("51-personaje-con-ruido-es");
                again.Answers[1].Command.Execute(null);
                await Settle(1200);
            }
        }

        // 53 A: preparation per row, with the voices heard.
        project.IsSourcesTab = true;
        await project.Sources.RefreshAsync();
        await Settle();
        foreach (var row in project.Sources.Rows) row.IsExpanded = true;
        await Settle(400);
        Shot($"53A-preparacion-{language}");

        // 52 A: the single-voice question.
        project = await VoicesTabAsync(squire);
        if (project.Voices.Panel is not QuestionPanel) _problems.Add($"52A: the question is not shown ({project.Voices.Panel?.GetType().Name})");
        Shot($"52A-una-voz-{language}");

        // Sheet case 3: the audio engine closed and was opened again.
        project = await VoicesTabAsync(tarkov);
        await WaitHeldAsync(tarkov, "Raid 1.mkv");
        if (!project.Voices.Restarted) _problems.Add("sheet 3: no notice of the audio engine closing");
        Shot($"51-motor-reabierto-{language}");

        // Sheet case 1: preparing, no samples yet.
        project = await VoicesTabAsync(expanse);
        await WaitHeldAsync(expanse, "Episodio 1.mkv");
        if (project.Voices.Panel is not PoolPanel { ShowPreparing: true }) _problems.Add("sheet 1: the preparing state does not show");
        Shot($"51-preparando-{language}");
        project.IsSourcesTab = true;
        await project.Sources.RefreshAsync();
        await Settle();
        Shot($"53A-transcribiendo-{language}");
    }

    /// <summary>Drives the view models through the actions and checks what the Engine stored: a chip, a
    /// taken name at the inline field (sheet case 8), a strictness step and back to Settings, and «Sí, todo
    /// es de Squire Boy» (sheet case 6).</summary>
    async Task CheckActionsAsync(Guid mandalorian, Guid squire)
    {
        var project = await VoicesTabAsync(mandalorian);
        var voices = project.Voices;
        var pool = (PoolPanel)voices.Panel!;
        var row = pool.Deck.Card;
        if (row is null) _problems.Add("check: no sample card to assign (D224)");
        else
        {
            var kuiil = voices.Data!.Voices.First(v => v.Name == "Kuiil").Id;
            row.Answers.First(a => a.VoiceId == kuiil).Command.Execute(null);
            await Settle(1200);
            var stored = (await Client.VoicesAsync(mandalorian, 200)).Pool.FirstOrDefault(p => p.Id == row.Id);
            if (stored is not { Label: PhraseLabelKind.Voice } || stored.VoiceId != kuiil) _problems.Add($"check: the Kuiil answer stored {stored?.Label} {stored?.VoiceId}");
            if (!row.Answers.First(a => a.VoiceId == kuiil).IsOn) _problems.Add("check: the Kuiil answer is not highlighted after the refresh");
            if (pool.Deck.Card?.Id != row.Id) _problems.Add("check: the answer changed the card (D224)");
            await Client.SetPhraseLabelAsync(mandalorian, row.Id, new PhraseLabelRequest(null, null, null));
            await Settle(800);
        }
        // «+ Otro personaje» with a character's name means that character (review 16); a taken name is
        // refused only when a character is added or renamed (sheet case 8, the name dialog).
        var naming = pool.Deck.Card;
        if (naming is not null)
        {
            var count = voices.Data!.Voices.Count;
            naming.Answers.First(a => a.IsAdd).Command.Execute(null);
            naming.NewName = "mando";
            naming.ConfirmNameCommand.Execute(null);
            await Settle(1200);
            var after = await Client.VoicesAsync(mandalorian, 200);
            var mando = after.Voices.First(v => v.Name == "Mando").Id;
            if (after.Voices.Count != count || after.Pool.FirstOrDefault(p => p.Id == naming.Id)?.VoiceId != mando)
                _problems.Add("check: «+ Otro personaje» with a taken name did not assign the sample to that character");
            await Client.SetPhraseLabelAsync(mandalorian, naming.Id, new PhraseLabelRequest(null, null, null));
            await Settle(800);
        }
        try
        {
            await Client.AddVoiceAsync(mandalorian, "mando");
            _problems.Add("check: adding a character with a taken name was accepted");
        }
        catch (HostApiException ex) when (ex.Code == ErrorCodes.VoiceNameTaken) { }
        // D91: «Fijarla a mano» and a step, then «Volver a automática».
        voices.Select(voices.Characters.First(e => e.Title == "Cara Dune"));
        await Settle(1200);
        if (voices.Panel is CharacterPanel cara)
        {
            if (!voices.HasMeter || voices.MeterPanel != cara) _problems.Add("check: the meter is not at the foot of the character's page (D91)");
            cara.FixCommand.Execute(null);
            await Settle(300);
            if (!cara.ManualOpen || !cara.ShowAutomatic || cara.ShowFix) _problems.Add("check: «Fijarla a mano» did not show the steps and «Volver a automática» (D91)");
            if (cara.Steps.Any(s => s.IsChecked)) _problems.Add("check: a step looked chosen while automatic (review 5)");
            cara.Steps.First(s => s.Step.Key == "strict").IsChecked = true;
            await Settle(1200);
            var strict = (await Client.VoicesAsync(mandalorian)).Voices.First(v => v.Name == "Cara Dune").Strictness;
            if (strict is not { MinSimilarity: 0.40, Margin: 0.13, Automatic: false }) _problems.Add($"check: «Estricta» stored {strict}");
            Shot("56A-fijada-a-mano-es");
            cara.AutomaticCommand.Execute(null);
            await Settle(1200);
            var back = (await Client.VoicesAsync(mandalorian)).Voices.First(v => v.Name == "Cara Dune").Strictness;
            if (!back.Automatic) _problems.Add($"check: «Volver a automática» stored {back}");
        }
        // Sheet case 6: «Sí, todo es de Squire Boy», then the character with «Cambiar la respuesta».
        project = await VoicesTabAsync(squire);
        if (project.Voices.Panel is QuestionPanel question)
        {
            question.Name = "Squire Boy";
            question.YesCommand.Execute(null);
            await Settle(1500);
            var after = await Client.VoicesAsync(squire);
            if (after.Answered.Count != 1 || after.Voices.FirstOrDefault()?.State != VoiceState.AnsweredOnly) _problems.Add("check: the answer was not stored");
            if (project.Voices.Panel is not CharacterPanel { Answered.Count: 1 }) _problems.Add("check: the answered character is not shown");
            Shot("51-respondida-es");
        }
    }

    /// <summary>n2.14: in a project of one file where two voices speak every 3.5 s, so a card's moment holds other phrases, two of them
    /// answered one right after the other both show answered at once, stay answered through the refreshes that follow (a load of the
    /// phrases already on its way must not take an answer back), and are stored.</summary>
    async Task CheckMomentAnswersAsync(VoiceFakes fakes, string originals)
    {
        var project = (await Client.CreateProjectAsync("Momentos", "game-communication")).Id;
        var file = fakes.File(originals, "Momentos.mkv", "moments", VoiceFakes.Script(40, 3.5, ("Mando", 1), ("Cara Dune", 1)));
        await PrepareAsync(project, file, "Momentos", items => items.All(i => i.Preparation == PreparationState.Prepared));
        var view = await VoicesTabAsync(project);
        if (view.Voices.Panel is not PoolPanel pool) { _problems.Add("check n2.14: no samples to assign in «Momentos»"); return; }
        await Settle(1000);
        var neighbours = pool.Deck.Rows.OfType<MomentPhraseRow>().Where(r => r.Dto.Label is null).Take(2).ToList();
        // «Saltar» until a card whose moment holds two other phrases nobody answered.
        for (var skips = 0; neighbours.Count < 2 && skips < 60 && pool.Deck.HasCard; skips++)
        {
            pool.Deck.SkipCommand.Execute(null);
            await Settle(700);
            neighbours = pool.Deck.Rows.OfType<MomentPhraseRow>().Where(r => r.Dto.Label is null).Take(2).ToList();
        }
        if (neighbours.Count < 2) _problems.Add($"check: the card's moment has {neighbours.Count} other phrases to answer, 2 needed (n2.14)");
        else
        {
            foreach (var each in neighbours) each.ChipCommand.Execute(each.Chips.First(c => c.Kind == SpeakerChipKind.Mixed));
            if (!neighbours.All(n => n.Chips.First(c => c.Kind == SpeakerChipKind.Mixed).IsAssigned)) _problems.Add("check: an answer to another phrase of the moment did not show at once (n2.14)");
            for (var i = 0; i < 100; i++)
            {
                await Settle(20);
                var shown = pool.Deck.Rows.OfType<MomentPhraseRow>().Where(r => neighbours.Any(n => n.Id == r.Id)).ToList();
                if (shown.Count != 2 || !shown.All(r => r.Chips.First(c => c.Kind == SpeakerChipKind.Mixed).IsAssigned))
                {
                    _problems.Add($"check: an answer to another phrase of the moment went away during the refreshes, after {(i + 1) * 20} ms (n2.14)");
                    break;
                }
            }
            var card = pool.Deck.Current!;
            var stored = (await Client.MomentPhrasesAsync(project, card.ItemId, card.StartMs, card.EndMs)).Phrases;
            if (!neighbours.All(n => stored.FirstOrDefault(p => p.Id == n.Id)?.Label == PhraseLabelKind.Mixed)) _problems.Add("check: the two answers were not both stored (n2.14)");
            foreach (var each in neighbours) await Client.SetPhraseLabelAsync(project, each.Id, new PhraseLabelRequest(null, null, null));
            await Settle(800);
        }

        // A card's video that Windows refuses, passed before it is opened again: the next card does not get its failure.
        const BindingFlags Own = BindingFlags.Instance | BindingFlags.NonPublic;
        var player = (MomentPlayer)typeof(DeckPanel).GetField("_media", Own)!.GetValue(pool.Deck)!;
        var opening = typeof(MomentPlayer).GetField("_file", Own)!;
        player.Open(Path.Combine(originals, "missing.mp4"));
        var passed = pool.Deck.Current?.Id;
        pool.Deck.SkipCommand.Execute(null);
        if (pool.Deck.Current is null || pool.Deck.Current.Id == passed) _problems.Add("check: no card after the one whose video is refused");
        if (opening.GetValue(player) is not null) _problems.Add("check: the player still opens the video of the card that was passed");
        await Settle(1500);
        if (pool.Deck.FailureTitle == Loc.Text("Voices.Moment.PlayerFailed")) _problems.Add("check: the next card has the failure of the video before");
        await CheckOnePressAsync(view, pool, fakes);
    }

    /// <summary>D306: one press of ▶ is enough: while the card's video is cut, while an answer is saved (the next card's) and after showing another tab, which closes
    /// the video. And the next card's video is cut while one is looked at. Without CLIPPER_MOMENT_VIDEO there is no video, and the card's (silent) audio is what plays.</summary>
    async Task CheckOnePressAsync(ProjectViewModel view, PoolPanel pool, VoiceFakes fakes)
    {
        var (deck, audio) = (pool.Deck, view.Voices.Player);
        var media = (MomentPlayer)typeof(DeckPanel).GetField("_media", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(deck)!;
        string? heard = null;
        void Hear() => heard = audio.PlayingId ?? heard;
        audio.Changed += Hear;
        bool Plays() => fakes.Video is null ? heard == deck.Current?.Id : deck.IsPlaying && media.Position > TimeSpan.Zero;
        async Task<bool> UntilAsync(Func<bool> done)
        {
            for (var watch = Stopwatch.StartNew(); watch.ElapsedMilliseconds < 4000 && !done();) await Settle(20);
            return done();
        }
        void Quiet()
        {
            if (deck.IsPlaying) deck.PlayPauseCommand.Execute(null);
            audio.Stop();
            heard = null;
        }

        await UntilAsync(() => !deck.IsLoading);
        await Settle(500);
        List<(long Start, long Length)> cut;
        lock (fakes.Cuts) cut = [.. fakes.Cuts];
        deck.SkipCommand.Execute(null);
        if (deck.Current is not { } next || !cut.Any(c => c.Start <= next.StartMs && next.EndMs <= c.Start + c.Length)) _problems.Add("D306: the next card's video was not cut before passing to it");

        fakes.CutGate = new TaskCompletionSource();
        for (var i = 0; i < 4 && !deck.IsLoading; i++)
        {
            deck.SkipCommand.Execute(null);
            await Settle(400);
        }
        if (!deck.IsLoading) _problems.Add("D306: no card waits for its video");
        deck.PlayPauseCommand.Execute(null);
        if (!deck.IsPlaying) _problems.Add("D306: ▶ before the video is there shows nothing");
        deck.PlayPauseCommand.Execute(null);
        if (deck.IsPlaying) _problems.Add("D306: a second press does not take the first back");
        deck.PlayPhrase(deck.Current!);
        fakes.CutGate.SetResult();
        fakes.CutGate = null;
        if (!await UntilAsync(Plays)) _problems.Add("D306: ▶ pressed before the video is there does not play when it is");
        Quiet();

        var answered = deck.Current!.Id;
        deck.Card!.Answers.First(a => a.Kind == PhraseLabelKind.Mixed).Command.Execute(null);
        await Settle(800);
        deck.ConfirmCommand.Execute(null);
        if (!deck.IsLocked) _problems.Add("D306: the deck does not wait for the answer to be saved");
        _host.UpdateLayout();
        var button = Find<Button>(_host, b => AutomationProperties.GetAutomationId(b) == "MomentPlayPause")!;
        var hit = _host.InputHitTest(button.TranslatePoint(new Point(button.ActualWidth / 2, button.ActualHeight / 2), _host)) as DependencyObject;
        while (hit is not null && hit != button) hit = VisualTreeHelper.GetParent(hit);
        if (hit is null) _problems.Add("D306: while an answer is saved, a press does not reach ▶");
        deck.PlayPauseCommand.Execute(null);
        if (!await UntilAsync(() => deck.Current?.Id != answered && Plays())) _problems.Add("D306: ▶ pressed while an answer is saved does not play the next card");
        Quiet();

        view.IsLibraryTab = true;
        await Settle(300);
        view.IsVoicesTab = true;
        await UntilAsync(() => !deck.IsLoading);
        deck.PlayPauseCommand.Execute(null);
        if (!await UntilAsync(Plays)) _problems.Add("D306: after showing another tab, ▶ does not play the card's video");
        Quiet();

        // «Renombrar» and «Eliminar proyecto…» cancelled: the page let everything go, and stays.
        view.Leave();
        view.Return();
        await UntilAsync(() => !deck.IsLoading);
        deck.PlayPauseCommand.Execute(null);
        if (!await UntilAsync(Plays)) _problems.Add("D306: after «Renombrar», ▶ does not play the card's video");
        // Passed while it plays, nothing of it goes on.
        deck.SkipCommand.Execute(null);
        if (deck.IsPlaying || audio.PlayingId is not null) _problems.Add("D306: a card passed goes on playing");
        Quiet();

        // Cards passed quickly: the cut of the one passed makes way for the one shown.
        await UntilAsync(() => !deck.IsLoading);
        fakes.CutGate = new TaskCompletionSource();
        for (var i = 0; i < 4 && !deck.IsLoading; i++)
        {
            deck.SkipCommand.Execute(null);
            await Settle(400);
        }
        deck.SkipCommand.Execute(null);
        var shown = deck.Current!;
        bool Asked()
        {
            lock (fakes.Cuts) return fakes.Cuts.Count > 0 && fakes.Cuts[^1] is var last && last.Start <= shown.StartMs && shown.EndMs <= last.Start + last.Length;
        }
        if (!deck.IsLoading || !await UntilAsync(Asked)) _problems.Add("D306: the video of a card already passed holds up the next one's");
        // Another phrase of the tab is heard: what ▶ asked is forgotten.
        deck.PlayPauseCommand.Execute(null);
        view.Voices.TogglePhrase(shown);
        if (deck.IsPlaying) _problems.Add("D306: with another phrase heard, the card's video still waits to play");
        Quiet();

        // Another panel chosen while an answer is saved: the deck left behind opens nothing.
        fakes.CutGate.SetResult();
        fakes.CutGate = null;
        await UntilAsync(() => !deck.IsLoading);
        await Client.AddVoiceAsync(view.Item.Id, "Kuiil");
        await view.Voices.RefreshAsync();
        await UntilAsync(() => view.Voices.Characters.Count > 0);
        deck.Card!.Answers.First(a => a.Kind == PhraseLabelKind.Mixed).Command.Execute(null);
        await Settle(800);
        deck.ConfirmCommand.Execute(null);
        view.Voices.Select(view.Voices.Characters[0]);
        await UntilAsync(() => !deck.IsLocked);
        await Settle(500);
        if (deck.IsLocked || deck.IsLoading || deck.HasMoment || deck.HasFailure) _problems.Add("D306: a deck left behind opened its next card's video");
        audio.Changed -= Hear;
    }

    /// <summary>D278 (225 A2): three «No» to one voice in two files offer it as a possible new character, under «Muestras por asignar»;
    /// its page shows its phrases with the moment's video; named, its «No» become references with «Deshacer»; undone, it is offered
    /// again; «No me interesa» sets it aside. In both languages.</summary>
    async Task ShootNewVoiceAsync(VoiceFakes fakes, string originals)
    {
        var project = (await Client.CreateProjectAsync("Patrulla Galáctica", "game-communication")).Id;
        var first = fakes.File(originals, "Patrulla.S01E02.mkv", "pg1", VoiceFakes.Script(30, 6, ("Mando", 2), ("Brax", 1), ("Cara Dune", 1)));
        fakes.File(originals, "Patrulla.S01E05.mkv", "pg2", VoiceFakes.Script(30, 6, ("Mando", 2), ("Brax", 1), ("Cara Dune", 1)));
        await Client.OpenProjectAsync(project);
        await Client.AddSourcesAsync(project, new SourceAddRequest(SourceKind.File, [first, Path.Combine(originals, "Patrulla.S01E05.mkv")], null));
        await WaitItemsAsync(project, "Patrulla Galáctica", items => items.Count(i => i.Preparation == PreparationState.Prepared) == 2);
        var brax = (await Client.VoicesAsync(project, 200)).Pool.Where(p => VoiceFakes.Speaker(p.Text) == "Brax").ToList();
        foreach (var phrase in brax.GroupBy(p => p.ItemId).SelectMany(g => g.Take(4)))
            await Client.SetPhraseLabelAsync(project, phrase.Id, new PhraseLabelRequest(PhraseLabelKind.Other, null, null));
        foreach (var language in new[] { Languages.Spanish, Languages.English })
        {
            Loc.Instance.SetLanguage(language);
            await Client.SetLanguageAsync(language);
            var view = await VoicesTabAsync(project);
            var entry = view.Voices.Pending.FirstOrDefault(e => e.Kind == VoiceEntryKind.NewVoice);
            if (entry is null) { _problems.Add("225A2: no possible new character under «Por confirmar»"); return; }
            view.Voices.Select(entry);
            await Settle(1500);
            if (view.Voices.Panel is not NewVoicePanel panel) { _problems.Add($"225A2: the panel is {view.Voices.Panel?.GetType().Name}"); return; }
            // The renders' files are audio only, so the video shows why there is none, as the deck does.
            if (panel.Rows.Count < 3 || !(panel.Video.HasMoment || panel.Video.HasFailure) || !panel.Rows[0].IsInVideo)
                _problems.Add($"225A2: {panel.Rows.Count} phrases, moment {panel.Video.HasMoment}, failure {panel.Video.HasFailure}, the first in the video {panel.Rows.FirstOrDefault()?.IsInVideo}");
            Shot($"225A2-voz-nueva-{language}");
            if (language != Languages.Spanish) continue;
            panel.Rows[1].PlayCommand.Execute(null);
            await Settle(1200);
            if (!panel.Rows[1].IsInVideo) _problems.Add("225A2: ▶ on a phrase did not take the video to it");
            panel.Name = "Brax";
            panel.CreateCommand.Execute(null);
            await Settle(1500);
            if (view.Voices.Panel is not CharacterPanel { } named || view.Voices.Notice is null) { _problems.Add("225A2: naming did not show the character and «Deshacer»"); continue; }
            Shot("226-voz-nueva-creada-es");
            view.Voices.Notice.UndoCommand.Execute(null);
            await Settle(1500);
            if (view.Voices.Characters.Any(e => e.Title == "Brax") || !view.Voices.Pending.Any(e => e.Kind == VoiceEntryKind.NewVoice))
                _problems.Add("226: «Deshacer» did not give the «No» back");
        }
        Loc.Instance.SetLanguage(Languages.Spanish);
        await Client.SetLanguageAsync(Languages.Spanish);
        var again = await VoicesTabAsync(project);
        again.Voices.Select(again.Voices.Pending.First(e => e.Kind == VoiceEntryKind.NewVoice));
        await Settle(1200);
        if (again.Voices.Panel is NewVoicePanel aside)
        {
            aside.AsideCommand.Execute(null);
            await Settle(1500);
            if (again.Voices.Pending.Any(e => e.Kind == VoiceEntryKind.NewVoice)) _problems.Add("226: «No me interesa» did not set it aside");
        }
        await Client.CloseProjectAsync(project);
    }

    async Task<ProjectViewModel> VoicesTabAsync(Guid id)
    {
        await _shell.OpenProjectAsync(await Client.ProjectAsync(id));
        var project = (ProjectViewModel)_shell.Page!;
        project.IsVoicesTab = true;
        await project.Voices.RefreshAsync();
        await Settle(1200);
        return project;
    }

    async Task PrepareAsync(Guid project, string file, string what, Func<IReadOnlyList<SourceItemDto>, bool> done)
    {
        await Client.OpenProjectAsync(project);
        await Client.AddSourcesAsync(project, new SourceAddRequest(SourceKind.File, [file], null));
        await WaitItemsAsync(project, what, items => items.All(i => i.State == SourceItemState.Ready) && done(items));
    }

    async Task WaitItemsAsync(Guid project, string what, Func<IReadOnlyList<SourceItemDto>, bool> done)
    {
        var until = DateTime.UtcNow.AddSeconds(90);
        IReadOnlyList<SourceItemDto> items = [];
        while (DateTime.UtcNow < until)
        {
            items = (await Client.SourcesAsync(project)).Sources.SelectMany(s => s.Items).ToList();
            if (items.Count > 0 && done(items)) return;
            await Task.Delay(200);
        }
        _problems.Add($"{what}: timed out: " + string.Join("; ", items.Select(i => $"{i.Name} {i.State} {i.Preparation} {i.PreparationErrorCode}")));
    }

    /// <summary>A held file is being transcribed: only then is it safe to open another project, since a
    /// file picked for preparation a moment before the switch is not stopped by it (Engine finding).</summary>
    Task WaitHeldAsync(Guid project, string name) =>
        WaitItemsAsync(project, name, items => items.Any(i => i.Name == name && i.Preparation == PreparationState.Transcribing));

    async Task WaitVoicesAsync(Guid project, string what, Func<ProjectVoicesDto, bool> done)
    {
        var until = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < until)
        {
            if (done(await Client.VoicesAsync(project))) return;
            await Task.Delay(200);
        }
        _problems.Add($"{what}: timed out");
    }

    void CheckSlider(string automationId, double minimum, double maximum)
    {
        var slider = Find<Slider>(_host, s => AutomationProperties.GetAutomationId(s) == automationId);
        if (slider is null) _problems.Add($"settings: no slider {automationId}");
        else if (slider.Minimum != minimum || slider.Maximum != maximum) _problems.Add($"settings: {automationId} goes {slider.Minimum}–{slider.Maximum}");
    }

    static T? Find<T>(DependencyObject root, Func<T, bool> match) where T : DependencyObject
    {
        if (root is T found && match(found)) return found;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            if (Find(VisualTreeHelper.GetChild(root, i), match) is { } inner) return inner;
        return null;
    }
}

/// <summary>Collects WPF binding errors.</summary>
sealed class BindingErrors : TraceListener
{
    readonly StringBuilder _line = new();
    public List<string> Errors { get; } = [];
    public override void Write(string? message) => _line.Append(message);

    public override void WriteLine(string? message)
    {
        _line.Append(message);
        lock (Errors) Errors.Add(_line.ToString());
        _line.Clear();
    }
}

/// <summary>Implements one of the Engine's internal interfaces with a function: DispatchProxy may
/// implement interfaces it cannot see, so the Engine needs no access granted to this tool.</summary>
public class EngineFake : DispatchProxy
{
    Func<MethodInfo, object?[], object?> _handler = (_, _) => null;

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => _handler(targetMethod!, args ?? []);

    public static object Create(string interfaceName, Func<MethodInfo, object?[], object?> handler)
    {
        var proxy = (EngineFake)DispatchProxy.Create(EngineTypes.Get(interfaceName), typeof(EngineFake));
        proxy._handler = handler;
        return proxy;
    }
}

/// <summary>The Engine's internal types, reached by reflection.</summary>
static class EngineTypes
{
    static readonly Assembly Engine = typeof(ClipperEngine).Assembly;
    static readonly MethodInfo Cast = typeof(EngineTypes).GetMethod(nameof(CastAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    public static Type Get(string name) => Engine.GetType("CrossVoiceClipper.Engine." + name, throwOnError: true)!;

    public static object New(string name, params object?[] args) =>
        Activator.CreateInstance(Get(name), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, args, null)!;

    public static object ListOf(Type type, IEnumerable<object> items)
    {
        var list = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(type))!;
        foreach (var item in items) list.Add(item);
        return list;
    }

    /// <summary>A Task of <paramref name="type"/> that ends with <paramref name="work"/>.</summary>
    public static object Later(Type type, Task<object> work) => Cast.MakeGenericMethod(type).Invoke(null, [work])!;

    static async Task<T> CastAsync<T>(Task<object> work) => (T)await work;

    public static void SetInternal(object target, string property, object? value) =>
        target.GetType().GetProperty(property, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(target, value);
}

/// <summary>The fake media, language detection, preparation and GPU probe of the S4 renders. Media files
/// hold «AUDIO id durationMs»; the copy writes «FLAC id» and a piece «FLAC id start», as the tests' fakes
/// do. Preparation answers from a script per id: realistic lines, each said by one voice, with a voice
/// fingerprint per voice plus a little noise per phrase.</summary>
sealed class VoiceFakes
{
    public const string Rtx5090 = "GPU-5090-0000-render";
    public const string Rtx3070 = "GPU-3070-0000-render";

    public sealed record Line(double Start, double End, string Text, string Voice);

    static readonly Dictionary<string, string[]> Says = new()
    {
        ["Mando"] = ["Stay close and keep your head down.", "This is the way.", "I can bring you in warm, or I can bring you in cold.", "Weapons are part of my religion.",
            "Put the blaster down.", "We leave at first light.", "Don't touch that.", "I have a job to finish.", "Get behind me.", "That wasn't part of the deal.",
            "Where is the asset?", "I'll take it from here."],
        ["Greef Karga"] = ["The guild pays on delivery, my friend.", "Come, sit, have a drink.", "This one pays well, but it's not easy.", "You look like you could use a job.",
            "The client is waiting for you.", "Bring it in alive and the bonus is yours.", "Business is business."],
        ["Cara Dune"] = ["We need to move before nightfall.", "Stay behind me.", "That was too close.", "I can handle myself.", "They're coming from the ridge.",
            "Cover the left side.", "I've seen worse."],
        ["Kuiil"] = ["I have spoken.", "Help is coming, be patient.", "The blurrgs will carry us.", "I will not join you.", "It is a long way to the village."],
        ["Stranger"] = ["Hold the line! Hold it!", "Who goes there?", "You're not welcome here.", "Move along, nothing to see.", "Pay the toll or turn back.", "This road is closed."],
        // D278 (225 A2): a voice turned down in two files.
        ["Brax"] = ["The engine won't hold, I told you.", "Nobody touches my tools.", "Red light again?", "I'll fix it in a minute.", "Back to your posts, now.",
            "Something is wrong with the hull."],
        ["Squire"] = ["For the king!", "To arms, to arms!", "Victory is ours!", "Charge!", "Hold your ground!", "Onward, brave knights!", "For glory!"],
    };

    // How different one voice's phrases are from each other: Greef Karga's vary more, so some are doubtful.
    static readonly Dictionary<string, double> Noise = new() { ["Greef Karga"] = 0.95, ["Cara Dune"] = 0.55 };

    readonly Dictionary<string, List<Line>> _scripts = [];
    readonly Dictionary<string, TaskCompletionSource> _gates = [];
    public readonly Dictionary<string, int> Fail = [];
    /// <summary>Files that stop at this share of their transcription until the run ends.</summary>
    public readonly Dictionary<string, double> Hold = [];
    public volatile bool Ready = true;

    public static string? Speaker(string text) => Says.FirstOrDefault(p => p.Value.Contains(text.Trim())).Key;

    /// <summary>Phrases every <paramref name="every"/> seconds, each voice taking its turn by weight.</summary>
    public static List<Line> Script(int count, double every, params (string Voice, int Weight)[] voices)
    {
        var turns = voices.SelectMany(v => Enumerable.Repeat(v.Voice, v.Weight)).ToList();
        return Enumerable.Range(0, count).Select(i =>
        {
            var voice = turns[i % turns.Count];
            var start = 5 + i * every;
            var lines = Says[voice];
            return new Line(start, start + 1.3 + i % 4 * 0.5, lines[i / turns.Count % lines.Length], voice);
        }).ToList();
    }

    /// <summary>Writes a fake media file and its script; returns its path.</summary>
    public string File(string folder, string name, string id, List<Line> lines, long durationMs = 600_000)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        System.IO.File.WriteAllText(path, $"AUDIO {id} {durationMs}");
        lock (_scripts) _scripts[id] = lines;
        return path;
    }

    public EngineOptions Options(string data)
    {
        var sources = new SourcesOptions { DiskRetry = TimeSpan.FromMilliseconds(500) };
        EngineTypes.SetInternal(sources, "Media", EngineFake.Create("Infrastructure.Media.IMediaTools", Media));
        EngineTypes.SetInternal(sources, "Language", EngineFake.Create("Infrastructure.Inference.ILanguageDetector", Language));
        // Ready, so the Sources tab has its tools; no link is added in these renders.
        EngineTypes.SetInternal(sources, "Links", EngineFake.Create("Infrastructure.Media.ILinkTool", (method, _) => method.Name switch
        {
            "get_Ready" => true,
            "UpdateAsync" => Task.FromResult<bool?>(false),
            _ => throw new NotSupportedException(method.Name),
        }));
        var voices = new VoicesOptions { RetryDelay = TimeSpan.FromMilliseconds(250) };
        EngineTypes.SetInternal(voices, "Preparer", EngineFake.Create("Infrastructure.Inference.IVoicePreparer", Preparer));
        var models = new ModelsOptions { ResumeOnStart = false };
        EngineTypes.SetInternal(models, "Gpu", EngineFake.Create("Infrastructure.Models.IGpuProbe", Gpu));
        // The Models page starts the download when something is missing: it never leaves this process.
        EngineTypes.SetInternal(models, "Http", new OfflineHandler());
        return new EngineOptions { DataDirectory = data, Sources = sources, Voices = voices, Models = models };
    }

    // ------------------------------------------------------------------ media

    object? Media(MethodInfo method, object?[] args)
    {
        switch (method.Name)
        {
            case "get_Ready": return true;
            case "CopyAudioAsync":
                var (input, output, progress) = ((string)args[0]!, (string)args[1]!, (Action<double>?)args[2]);
                var track = args.Length > 4 && args[4] is int chosen ? chosen : 0;
                return EngineTypes.Later(EngineTypes.Get("Infrastructure.Media.AudioCopy"), Task.Run<object>(() =>
                {
                    var parts = System.IO.File.ReadAllText(input).Split(' ');
                    if (track > 0) parts[1] += "#" + track;
                    progress?.Invoke(0.5);
                    System.IO.File.WriteAllText(output, "FLAC " + parts[1]);
                    var duration = long.Parse(parts[2]);
                    var random = new Random(parts[1].GetHashCode());
                    var peaks = Enumerable.Range(0, (int)(duration / 10))
                        .Select(i => (byte)(20 + 200 * Math.Abs(Math.Sin(i / 23.0)) * (0.35 + 0.65 * random.NextDouble()))).ToArray();
                    return EngineTypes.New("Infrastructure.Media.AudioCopy",
                        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(parts[1]))), duration, new FileInfo(output).Length, peaks);
                }));
            case "ExtractPieceAsync":
                var (flac, start, wav) = ((string)args[0]!, (double)args[1]!, (string)args[3]!);
                return System.IO.File.WriteAllTextAsync(wav, $"{System.IO.File.ReadAllText(flac)} {start.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            case "DecodeAsync":
                // Silence: the renders never listen.
                return Task.FromResult(new byte[(long)args[2]! * 48 * 2]);
            // S9 (D129): a file named «… (eng+,spa~Castellano).mkv» brings those tracks («+» the default, «~» a title); any other, one.
            case "ProbeTracksAsync":
                return Task.FromResult<IReadOnlyList<AudioTrackDto>>(Tracks((string)args[0]!));
            case "DurationMsAsync":
                return Task.FromResult(long.Parse(System.IO.File.ReadAllText((string)args[0]!).Split(' ')[2]));
            case "DecodeTrackAsync":
                return Task.FromResult(new byte[(long)args[3]! * 48 * 2]);
            // N2 (163 A): the renders have no video to cut; the card says the source has none.
            case "CutVideoAsync":
                return CutAsync((long)args[2]!, (long)args[3]!, (string)args[4]!, (CancellationToken)args[5]!);
            default: throw new NotSupportedException(method.Name);
        }
    }

    /// <summary>The moments cut, as (start, length).</summary>
    public readonly List<(long Start, long Length)> Cuts = [];
    /// <summary>When set, a cut waits for it, as with a slow original.</summary>
    public volatile TaskCompletionSource? CutGate;
    /// <summary>A silent MP4 of some seconds every cut copies instead, from CLIPPER_MOMENT_VIDEO: with it the check of ▶ sees Windows' player play.</summary>
    public readonly string? Video = Environment.GetEnvironmentVariable("CLIPPER_MOMENT_VIDEO") is { Length: > 0 } video ? video : null;

    async Task<bool> CutAsync(long start, long length, string output, CancellationToken stop)
    {
        lock (Cuts) Cuts.Add((start, length));
        if (CutGate is { } gate) await gate.Task.WaitAsync(stop);
        if (Video is null) return false;
        System.IO.File.Copy(Video, output, overwrite: true);
        return true;
    }

    static List<AudioTrackDto> Tracks(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        var open = name.LastIndexOf('(');
        if (open < 0 || !name.EndsWith(')')) return [new AudioTrackDto(0, null, null, 2, true)];
        var tracks = name[(open + 1)..^1].Split(',').Select((spec, i) =>
        {
            var main = spec.EndsWith('+');
            var clean = spec.TrimEnd('+');
            var title = clean.Contains('~') ? clean[(clean.IndexOf('~') + 1)..] : null;
            var language = clean.Split('~')[0];
            return new AudioTrackDto(i, language == "-" ? null : language, title, i == 0 ? 6 : 2, main);
        }).ToList();
        var first = tracks.FindIndex(t => t.Main);
        return tracks.Select((t, i) => t with { Main = i == (first < 0 ? 0 : first) }).ToList();
    }

    object? Language(MethodInfo method, object?[] args)
    {
        var piece = EngineTypes.Get("Domain.LanguagePiece");
        switch (method.Name)
        {
            case "get_Ready": return true;
            case "DetectAsync":
                var count = ((System.Collections.ICollection)args[0]!).Count;
                var pieces = EngineTypes.ListOf(piece, Enumerable.Range(0, count).Select(_ => EngineTypes.New("Domain.LanguagePiece", "en", 0.98)));
                return EngineTypes.Later(typeof(IReadOnlyList<>).MakeGenericType(piece), Task.FromResult(pieces));
            case "StopAsync": return Task.CompletedTask;
            default: throw new NotSupportedException(method.Name);
        }
    }

    // ------------------------------------------------------------------ preparation

    static (string Id, double Offset) Read(string wav)
    {
        var parts = System.IO.File.ReadAllText(wav).Split(' ');
        return (parts[1], double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture));
    }

    object? Preparer(MethodInfo method, object?[] args)
    {
        switch (method.Name)
        {
            case "get_Ready": return Ready;
            case "TranscribeAsync":
                var (wav, language, seconds, progress, stop) = ((string)args[0]!, (string?)args[1], (double)args[2]!, (Action<double>)args[3]!, (CancellationToken)args[4]!);
                return EngineTypes.Later(EngineTypes.Get("Domain.Transcript"), TranscribeAsync(wav, language, seconds, progress, stop));
            // D312: the second pass over what was left without words finds nothing more.
            case "TranscribeWindowsAsync":
                return EngineTypes.Later(EngineTypes.Get("Domain.Transcript"), Task.FromResult(EngineTypes.New("Domain.Transcript", (string?)args[1] ?? "en", (double)args[2]!,
                    EngineTypes.ListOf(EngineTypes.Get("Domain.TranscriptSegment"), []))));
            case "EmbedAsync":
                var (file, spans) = ((string)args[0]!, (IReadOnlyList<(double Start, double End)>)args[1]!);
                return Task.FromResult(Embed(file, spans));
            default: throw new NotSupportedException(method.Name);
        }
    }

    async Task<object> TranscribeAsync(string wav, string? language, double seconds, Action<double> progress, CancellationToken stop)
    {
        var (id, offset) = Read(wav);
        await Task.Delay(400, stop);
        lock (Fail)
            if (Fail.TryGetValue(id, out var left) && left > 0)
            {
                Fail[id] = left - 1;
                throw new IOException("fake: the inference process exited");
            }
        if (Hold.TryGetValue(id, out var share))
        {
            progress(share);
            TaskCompletionSource gate;
            lock (_gates) gate = _gates.TryGetValue(id, out var known) ? known : _gates[id] = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            await gate.Task.WaitAsync(stop);
        }
        progress(1);
        List<Line> lines;
        lock (_scripts) lines = _scripts.GetValueOrDefault(id) ?? [];
        var word = EngineTypes.Get("Domain.TranscriptWord");
        var segment = EngineTypes.Get("Domain.TranscriptSegment");
        var segments = lines.Where(l => l.Start >= offset && l.End <= offset + seconds).Select(l =>
        {
            var words = l.Text.Split(' ');
            var step = (l.End - l.Start) / words.Length;
            var items = words.Select((w, i) => EngineTypes.New("Domain.TranscriptWord", l.Start - offset + i * step, l.Start - offset + (i + 1) * step - 0.01, " " + w, 0.9));
            return EngineTypes.New("Domain.TranscriptSegment", l.Start - offset, l.End - offset, l.Text, -0.2, EngineTypes.ListOf(word, items));
        });
        return EngineTypes.New("Domain.Transcript", language ?? "en", seconds, EngineTypes.ListOf(segment, segments));
    }

    IReadOnlyList<float[]?> Embed(string wav, IReadOnlyList<(double Start, double End)> spans)
    {
        var (id, offset) = Read(wav);
        List<Line> lines;
        lock (_scripts) lines = _scripts.GetValueOrDefault(id) ?? [];
        return spans.Select(span =>
        {
            var middle = offset + (span.Start + span.End) / 2;
            var line = lines.First(l => middle >= l.Start - 0.05 && middle <= l.End + 0.05);
            return (float[]?)Voice(line.Voice, id.GetHashCode() ^ (int)(line.Start * 10), Noise.GetValueOrDefault(line.Voice, 0.45));
        }).ToList();
    }

    /// <summary>A voice's fingerprint: a fixed direction per voice plus some noise per phrase.</summary>
    static float[] Voice(string voice, int seed, double noise)
    {
        var baseRandom = new Random(voice.Aggregate(17, (h, c) => h * 31 + c));
        var phraseRandom = new Random(seed * 7919 + voice.Length);
        var vector = new double[192];
        for (var i = 0; i < vector.Length; i++) vector[i] = Gaussian(baseRandom) + noise * Gaussian(phraseRandom);
        var length = Math.Sqrt(vector.Sum(v => v * v));
        return vector.Select(v => (float)(v / length)).ToArray();
    }

    static double Gaussian(Random random) => Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());

    // ------------------------------------------------------------------ graphics cards (54 B)

    static readonly GpuDto[] Cards =
    [
        new("NVIDIA GeForce RTX 5090", 32L * 1024 * 1024 * 1024, "581.42", "12.0", GpuStatus.Compatible, Rtx5090),
        new("NVIDIA GeForce RTX 3070", 8L * 1024 * 1024 * 1024, "581.42", "8.6", GpuStatus.Compatible, Rtx3070),
        new("NVIDIA GeForce GTX 1050 Ti", 4L * 1024 * 1024 * 1024, "581.42", "6.1", GpuStatus.BelowFloor, "GPU-1050-0000-render"),
    ];

    static object? Gpu(MethodInfo method, object?[] args) => method.Name switch
    {
        "Probe" => Cards[0],
        "ProbeAll" => (IReadOnlyList<GpuDto>)Cards,
        _ => throw new NotSupportedException(method.Name),
    };

    /// <summary>Downloads that never answer: nothing leaves this process.</summary>
    sealed class OfflineHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new OperationCanceledException(cancellationToken);
        }
    }
}
