using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;
using Line = CrossVoiceClipper.UiRender.VoiceFakes.Line;

namespace CrossVoiceClipper.UiRender;

/// <summary>D307 (261 A, 262): «Buscar donde dicen su nombre» on a character's page, with a made-up project and the real Host and Engine: on in a new character, its first card with
/// the voice that comes back near the name and the phrase that says it marked, the names being changed, nobody says it, turned off by hand, and off by itself with the third reference
/// confirmed on the cards. Problems go to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    /// <summary>In each file Vega calls Brax twice, whose voice answers («Zed» in the script); K-9 and Vega talk the rest of the time.</summary>
    static List<Line> Calls(int file)
    {
        string[] vega = ["El rumbo está fijado.", "Quiero un informe en diez minutos.", "Nadie sale de esta nave.", "Eso dijiste ayer.", "Mantened la posición."];
        string[] robot = ["Unidad K-9 a la espera.", "Detecto movimiento en la bodega.", "Mis sensores no se equivocan.", "Afirmativo, capitana."];
        string[] brax = ["Ya voy, ya voy, el motor no aguanta.", "Le digo que no hay piezas de repuesto.", "Déjeme cinco minutos más con él."];
        var lines = Enumerable.Range(0, 24).Select(i => new Line(5 + i * 9, 7.2 + i * 9, i % 3 == 2 ? robot[i % robot.Length] : vega[i % vega.Length], i % 3 == 2 ? "Robot" : "Vega")).ToList();
        for (var call = 0; call < 2; call++)
        {
            var at = 249 + call * 120;
            lines.Add(new Line(at, at + 1.7, call == 0 ? "¡Brax, ven aquí ahora mismo!" : "¿Dónde se ha metido Brax?", "Vega"));
            lines.Add(new Line(at + 2.6, at + 4.4, brax[(file + call) % brax.Length], "Zed"));
            lines.Add(new Line(at + 5.2, at + 7, call == 0 ? "Eso dijiste ayer." : "Está en la sala de máquinas.", call == 0 ? "Vega" : "Robot"));
        }
        return lines;
    }

    public async Task<int> RunVoicesNamedAsync(string[] languages)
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
            var project = (await Client.CreateProjectAsync("Patrulla Galáctica", "game-communication")).Id;
            var files = Enumerable.Range(1, 3).Select(i => fakes.File(folder, $"Patrulla.S01E0{i}.mkv", "nm" + i, Calls(i))).ToList();
            await Client.OpenProjectAsync(project);
            await Client.AddSourcesAsync(project, new SourceAddRequest(SourceKind.File, files, null));
            await WaitItemsAsync(project, "Patrulla Galáctica", items => items.Count(i => i.Preparation == PreparationState.Prepared) == 3);
            var vega = await Client.AddVoiceAsync(project, "Capitana Vega");
            foreach (var phrase in (await Client.VoicesAsync(project, 200)).Pool.Where(p => p.Text.Contains("informe") || p.Text.Contains("Nadie") || p.Text.Contains("rumbo")).Take(4))
                await Client.SetPhraseLabelAsync(project, phrase.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, vega.Id, null));
            var brax = await Client.AddVoiceAsync(project, "Ingeniero Brax");
            var zorn = await Client.AddVoiceAsync(project, "Zorn");

            void Check(bool holds, string what) { if (!holds) _problems.Add("D307: " + what); }
            async Task<bool> UntilAsync(Func<bool> done)
            {
                for (var watch = Stopwatch.StartNew(); watch.ElapsedMilliseconds < 6000 && !done();) await Settle(50);
                return done();
            }
            T? In<T>(string id) where T : FrameworkElement
            {
                _host.UpdateLayout();
                return Find<T>(_host, e => AutomationProperties.GetAutomationId(e) == id && e.IsVisible);
            }
            async Task<CharacterPanel> OpenAsync(ProjectViewModel view, Guid voice)
            {
                view.Voices.Select(view.Voices.Characters.First(c => c.Id == voice));
                await UntilAsync(() => view.Voices.Panel is CharacterPanel { Named.IsShown: true } p && p.VoiceId == voice);
                await Settle(1200);
                return (CharacterPanel)view.Voices.Panel!;
            }

            // A key as the page gets it, from what has the keyboard; whether the page kept it for the deck.
            bool Press(Key key)
            {
                if (Keyboard.FocusedElement is not UIElement focused || PresentationSource.FromVisual(_host) is not { } screen) return false;
                var press = new KeyEventArgs(Keyboard.PrimaryDevice, screen, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
                focused.RaiseEvent(press);
                return press.Handled;
            }
            string Focused() => Keyboard.FocusedElement is DependencyObject d ? $"{d.GetType().Name} {AutomationProperties.GetAutomationId(d)}" : "nothing";

            // D308: every row offers the characters in the card's order, the page's own first.
            void Order(DeckPanel deck, string mine, params string[] others)
            {
                var card = deck.Card!.Answers.Where(a => a.AutomationId == "CardAnswerCharacter").Select(a => a.Text).ToList();
                var rows = deck.Rows.OfType<MomentPhraseRow>().Select(r => r.Chips.Where(c => c.Kind == SpeakerChipKind.Character).Select(c => c.Name!).ToList()).ToList();
                Check(card.SequenceEqual(others) && rows.Count > 0 && rows.All(r => r.SequenceEqual([mine, .. others])),
                    $"the characters are not in one order: the card's {string.Join("|", card)}; the rows' {string.Join(" / ", rows.Select(r => string.Join("|", r)))}");
            }

            // Without a keyboard at all, another window of the PC took it: nothing to check.
            void Keys(string after, CharacterPanel panel)
            {
                if (Keyboard.FocusedElement is null) Console.WriteLine($"note: {after}, no window here has the keyboard; its keys are not checked");
                else
                {
                    var before = $"the keyboard is on {Focused()}, {Keyboard.Modifiers}, a card {panel.Deck.HasCard}, locked {panel.Deck.IsLocked}";
                    var (right, left) = (Press(Key.Right), Press(Key.Left));
                    Check(right && left, $"{after}, the deck has no keys: right {right}, left {left}; {before}; then {Focused()}, a card {panel.Deck.HasCard}");
                }
            }

            foreach (var language in languages)
            {
                Loc.Instance.SetLanguage(language);
                await Client.SetLanguageAsync(language);
                var view = await VoicesTabAsync(project);
                Check(view.Voices.Characters.First(c => c.Id == brax.Id).State == Loc.Text("Voices.Named.State"), "the list does not say it is looked for");
                var panel = await OpenAsync(view, brax.Id);
                var (named, deck) = (panel.Named, panel.Deck);
                Check(named.IsOn && named.Names.SequenceEqual(["Brax"]) && named.Text.Contains("6"), $"the search of a new character: {named.IsOn}, {string.Join("|", named.Names)}, {named.Text}");
                Check(deck.Card?.SimilarityText == Loc.Plural("Voices.Named.RepeatsFiles", 3), $"the first card is «{deck.Card?.Quote}», {deck.Card?.SimilarityText}");
                Check(await UntilAsync(() => deck.Rows.OfType<MomentPhraseRow>().Any(r => r is { SaysName: true, QuoteName: "Brax" })), "no phrase of the moment is marked with the name");
                Check(In<TextBlock>("PhraseSaysName") is not null && In<CheckBox>("NameSearchSwitch") is { IsChecked: true }, "the switch and the marked phrase are on the page");
                Check(deck.Card is { HasSaid: false }, "the phrase that says the name is in the moment and is told again under the card");
                Order(deck, "Ingeniero Brax", "Capitana Vega", "Zorn");
                Shot($"261A-en-sus-sugerencias-{language}");
                (_host.Width, _host.Height) = (1080, 1840);
                await Settle(600);
                Shot($"261A-ventana-vertical-{language}");
                (_host.Width, _host.Height) = (1600, 900);
                await Settle(300);

                // The names changed: one more, the first out, and back to its own.
                named.EditCommand.Execute(null);
                named.NewName = "Ingeniero";
                named.AddCommand.Execute(null);
                await Settle(400);
                Check(In<WrapPanel>("NameSearchEdit") is not null && named.Edited.Count == 2, "the names cannot be changed");
                Shot($"262-cambiar-el-nombre-{language}");
                named.Edited[0].RemoveCommand.Execute(null);
                named.SaveCommand.Execute(null);
                Check(await UntilAsync(() => !named.IsEditing && named.Names.SequenceEqual(["Ingeniero"]) && named.IsNobody), $"another name was not saved: {string.Join("|", named.Names)}, {named.Error}");
                Check(await UntilAsync(() => deck.IsEmpty), "the cards of the name before stay");
                named.EditCommand.Execute(null);
                named.Edited[0].RemoveCommand.Execute(null);
                named.SaveCommand.Execute(null);
                Check(await UntilAsync(() => named.Names.SequenceEqual(["Brax"]) && deck.HasCard), "without names its own does not come back");
                named.EditCommand.Execute(null);
                named.NewName = new string('x', 41);
                named.SaveCommand.Execute(null);
                Check(await UntilAsync(() => named.HasError) && named.IsEditing, "a name too long is not refused at its field");
                named.CancelCommand.Execute(null);

                // Other words of the same phrases as the name: the cards are the same, and the word marked is the new one.
                Check(await UntilAsync(() => deck.Rows.OfType<MomentPhraseRow>().Any(r => r.SaysName)), "no phrase marked before the other words");
                var shown = deck.Current?.Id;
                named.EditCommand.Execute(null);
                named.Edited[0].RemoveCommand.Execute(null);
                foreach (var word in new[] { "ven", "metido" }) { named.NewName = word; named.AddCommand.Execute(null); }
                named.SaveCommand.Execute(null);
                Check(await UntilAsync(() => named.Names.SequenceEqual(["ven", "metido"])), $"two names were not saved: {string.Join("|", named.Names)}");
                await Settle(400);
                Check(deck.Current?.Id == shown, "the same phrases say the other words, and the card is not the same");
                Check(deck.Rows.OfType<MomentPhraseRow>().Where(r => r.SaysName).Select(r => r.QuoteName).ToList() is ["ven" or "metido"], $"what is marked is {string.Join("|", deck.Rows.OfType<MomentPhraseRow>().Select(r => r.QuoteName))}");
                named.EditCommand.Execute(null);
                while (named.Edited.Count > 0) named.Edited[0].RemoveCommand.Execute(null);
                named.SaveCommand.Execute(null);
                Check(await UntilAsync(() => named.Names.SequenceEqual(["Brax"]) && deck.HasCard), "its own name is not back");

                // The keyboard: with the names while they are changed, and with the deck once they are, or the switch has been used.
                named.EditCommand.Execute(null);
                await Settle(300);
                Check(Focused() == "TextBox NameSearchNew", $"changing the names, the keyboard is on {Focused()}");
                foreach (var name in new[] { "uno", "dos", "tres", "cuatro" }) { named.NewName = name; named.AddCommand.Execute(null); }
                await Settle(300);
                Check(Focused() == "Button NameSearchSave" && !Press(Key.Enter) && !Press(Key.D1), $"with the fifth name, the keyboard is on {Focused()}");
                while (named.Edited.Count > 1) named.Edited[^1].RemoveCommand.Execute(null);
                await Settle(300);
                Check(Focused() == "TextBox NameSearchNew", $"with a name taken out, the keyboard is on {Focused()}");
                named.SaveCommand.Execute(null);
                await Settle(300);
                Check(!named.IsEditing && (await Client.VoiceAsync(project, brax.Id)).Named is { OwnNames: true }, "its own name, left as it was, is saved as mine");
                Keys("the names changed", panel);
                In<CheckBox>("NameSearchSwitch")!.Focus();

                // Off by hand, and on again.
                In<CheckBox>("NameSearchSwitch")!.IsChecked = false;
                Check(await UntilAsync(() => !named.IsOn && deck.IsEmpty && named.Text == Loc.Text("Voices.Named.OffByHand")), $"turned off: {named.IsOn}, {named.Text}");
                await Settle(900);
                Check(view.Voices.Characters.First(c => c.Id == brax.Id).State == Loc.Text("Voices.State.NoReferences"), "off, the list still says it is looked for");
                Shot($"262-apagado-{language}");
                In<CheckBox>("NameSearchSwitch")!.IsChecked = true;
                Check(await UntilAsync(() => named.IsOn && deck.HasCard), "on again brings no cards");
                await Settle(300);
                Keys("the switch used", panel);

                panel = await OpenAsync(view, zorn.Id);
                Check(panel.Named.IsNobody && In<Button>("NameSearchSamples") is not null, $"nobody says Zorn: {panel.Named.Text}");
                Shot($"262-nadie-lo-dice-{language}");
                panel.Named.ShowSamplesCommand.Execute(null);
                Check(view.Voices.Panel is PoolPanel, "«Ver las muestras» does not show them");
            }

            // Its phrases confirmed on the cards: with the third the search turns itself off, and the suggestions come from the voice.
            var last = await OpenAsync(await VoicesTabAsync(project), brax.Id);
            // A character created on another phrase is offered at once on the card too, not only on the other rows.
            await UntilAsync(() => last.Deck is { HasCard: true, HasPhrases: true });
            var next = last.Deck.Rows.OfType<MomentPhraseRow>().Last();
            next.ChipCommand.Execute(next.Chips.First(c => c.IsAdd));
            next.NewName = "Alférez Lin";
            next.ConfirmNameCommand.Execute(null);
            await UntilAsync(() => last.Deck.Card!.Answers.Any(a => a.Text == "Alférez Lin"));
            Order(last.Deck, "Ingeniero Brax", "Capitana Vega", "Zorn", "Alférez Lin");
            for (var i = 0; i < 12 && last.Named.IsOn; i++)
            {
                await UntilAsync(() => last.Deck is { HasCard: true, IsLocked: false, HasPhrases: true });
                if (last.Deck.Current is not { } card) break;
                var theirs = card.Text.Contains("voy") || card.Text.Contains("piezas") || card.Text.Contains("minutos más");
                last.Deck.Card!.Answers.First(a => a.Kind == (theirs ? PhraseLabelKind.Voice : PhraseLabelKind.Other)).Command.Execute(null);
                await Settle(300);
                last.Deck.ConfirmCommand.Execute(null);
                await UntilAsync(() => !last.Deck.IsLocked && last.Deck.Current?.Id != card.Id);
                await Settle(500);
            }
            Check(await UntilAsync(() => !last.Named.IsOn) && last.IsRecognized && last.Named.Text == Loc.Text("Voices.Named.OffRecognized"), $"with three references: {last.Named.IsOn}, {last.PillText}, {last.Named.Text}");
            Shot("262-se-apaga-solo");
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
