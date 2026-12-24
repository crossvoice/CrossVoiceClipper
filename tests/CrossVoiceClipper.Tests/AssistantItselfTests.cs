using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using static CrossVoiceClipper.Tests.AssistantTests;

namespace CrossVoiceClipper.Tests;

/// <summary>M9 (D300–D304): one limit for every look, what the model orders with its tools and the cards it leaves, no answer that speaks of a card that is not there, the actions that were only done by
/// hand, deleting rejected clips, and facts of the internet with their page. With a fake model that does what each test says.</summary>
static class AssistantItselfTests
{
    static AssistantToolAnswer Said(string text) => new(text, [], true, 100, 20);
    static AssistantToolAnswer Calls(params (string Name, object Arguments)[] calls) =>
        new("", [.. calls.Select((c, i) => new AssistantToolCall($"t{i}-{Guid.NewGuid():N}"[..12], c.Name, JsonSerializer.Serialize(c.Arguments)))], true, 100, 10);

    static bool Checking(AssistantToolsPrompt prompt) => prompt.Tools is null && ((string?)prompt.Messages[^1]["content"])?.StartsWith("(Before your answer is shown", StringComparison.Ordinal) == true;

    /// <summary>The model that looks: these steps in order, whatever it is told between them; its own check changes nothing.</summary>
    static void Steps(Talk a, params AssistantToolAnswer[] steps)
    {
        var next = 0;
        a.Model.Tools = prompt => Checking(prompt) ? Said("none") : steps[Math.Min(next++, steps.Length - 1)];
    }

    static Talk Looks(bool extracted = true, WikiTests.FakeWiki? wiki = null)
    {
        var a = new Talk(extracted, wiki: wiki);
        a.Model.Context = AssistantTables.LeastContext;
        return a;
    }

    const string Other = "ABOUT other\n.";
    static IReadOnlyList<string> Results(Talk a) => [.. a.Model.Tooled[^1].Messages.Where(m => (string?)m["role"] == "tool").Select(m => (string)m["content"]!)];
    static IReadOnlyList<ClipDto> Clips(Talk a) => a.Engine.GetClips(a.Project).Clips;
    static string Keys(AssistantTurnDto turn) => string.Join(", ", turn.Blocks.Select(b => b.Text?.Key ?? (b.Card is not null ? "card" : b.Looks is not null ? "looks" : b.Lines is not null ? "words" : b.Web is not null ? "web" : "?")));

    static void Fails(string code, Action action, string what)
    {
        try { action(); }
        catch (ClipperException ex) when (ex.Code == code) { return; }
        throw new Exception($"{what}: expected {code}");
    }

    static (string, object) Query(int n) => (AssistantTables.Query, new { sql = $"SELECT count(*) AS n{(char)('a' + n % 26)}{new string('z', n / 26)} FROM clips" });

    public static void Register(TestRunner t)
    {
        Limits(t);
        Orders(t);
        Claims(t);
        Hands(t);
        Deleting(t);
        Facts(t);
    }

    // ------------------------------------------------------------------ M9.3

    static void Limits(TestRunner t)
    {
        t.Add("itself (D300): at the limit of looks it asks, and either goes on with as many more or answers with what it saw; each question has its own count", () =>
        {
            using var a = Looks();
            Assert.Equal(30, a.Engine.GetModels().WebRequests, "thirty unless it is changed");
            Steps(a, Calls([.. Enumerable.Range(0, 30).Select(Query)]), Calls(Query(30)), Calls(Query(30)), Said("Hay cinco clips."));
            var turn = a.Ask(Other, "¿cuántos hay?");
            var looks = turn.Blocks.Single(b => b.Looks is not null).Looks!;
            Assert.True(looks is { More: true, Ended: false, Used: 30, MostLooks: 30, Next: 30 } && turn.State == AssistantTurnState.Done && Words(turn).Length == 0, $"it asks: {looks.Used} of {looks.MostLooks}, {Keys(turn)}");
            a.Engine.MoreLooks(a.Id, looks.Id!.Value, true);
            turn = a.Wait();
            Assert.True(Results(a).Contains(AssistantTables.NotNow), "the thirty-first was told to wait, and then asked for again");
            looks = turn.Blocks.Single(b => b.Looks is not null).Looks!;
            Assert.True(looks is { More: false, Ended: true, Used: 31 } && Words(turn) == "Hay cinco clips.", $"it goes on: {looks.Used}, {Words(turn)}");

            Steps(a, Calls([.. Enumerable.Range(0, 30).Select(Query)]), Calls(Query(30)), Said("Con lo visto, cinco."));
            turn = a.Ask(Other, "¿y ahora?");
            looks = turn.Blocks.Single(b => b.Looks is not null).Looks!;
            Assert.True(looks is { More: true, Used: 30 }, "the next question counts from none");
            a.Engine.MoreLooks(a.Id, looks.Id!.Value, false);
            turn = a.Wait();
            Assert.True(Words(turn) == "Con lo visto, cinco." && turn.Blocks.Single(b => b.Looks is not null).Looks! is { Used: 30, More: false }, "with what it saw");
            Assert.True(a.Model.Tooled.Last(p => !Checking(p)).Tools is null, "without its tools");
        });

        t.Add("itself (D300): without a limit it never asks, an earlier question it left waiting can still go on, once, and the choice that was made is kept", () =>
        {
            using var a = Looks();
            Steps(a, Calls([.. Enumerable.Range(0, 30).Select(Query)]), Calls(Query(30)), Said("x"));
            var waiting = a.Ask(Other, "¿cuántos hay?").Blocks.Single(b => b.Looks is not null).Looks!;
            Assert.True(waiting.More, "it asks");
            a.Engine.SetWebRequests(0);
            Steps(a, Calls([.. Enumerable.Range(0, 40).Select(Query)]), Calls([.. Enumerable.Range(40, 5).Select(Query)]), Said("Cinco."));
            var turn = a.Ask(Other, "¿y ahora?");
            Assert.True(turn.Blocks.Single(b => b.Looks is not null).Looks! is { Used: 45, MostLooks: 0, More: false } && Words(turn) == "Cinco.", "forty-five, and no question");
            Steps(a, Said("Eran cinco."));
            a.Engine.MoreLooks(a.Id, waiting.Id!.Value, true);
            a.S.WaitUntil(() => a.Engine.GetAssistantConversation(a.Id).Turns[0] is { State: AssistantTurnState.Done } first && Words(first) == "Eran cinco.", "the one before goes on");
            Fails(ErrorCodes.AssistantGone, () => a.Engine.MoreLooks(a.Id, waiting.Id!.Value, true), "twice");
            Assert.Equal(0, a.Engine.GetModels().WebRequests, "kept");
        });
    }

    // ------------------------------------------------------------------ M9.6

    static void Orders(TestRunner t)
    {
        t.Add("itself (D303): files told apart by their length get their red card, whatever the first request made of the order, and the message that goes on from it gets the same ones", () =>
        {
            using var a = Looks();
            var (_, second, _) = a.S.MandoFile("ep2", [new(5, 7, "Short one here", "Mando")]);
            a.Model.Answer = (_, _) => "ASKED: x\nABOUT other\n.";
            var sql = $"SELECT id FROM source_items WHERE id = '{second:D}'";
            // The first message: counted, and asked for more.
            Steps(a, Calls((AssistantTables.Query, new { sql = $"SELECT count(*) AS n FROM source_items WHERE id = '{second:D}'" })), Said("Hay 1. ¿Qué patrón tienen sus nombres?"));
            var first = a.Ask("DO\nremove files containing \"6 minutos\"", "¿Me puedes borrar de la serie todas las fuentes que duren menos de 6 minutos?");
            Assert.True(first.Blocks.All(b => b.Card is null) && Words(first).StartsWith("Hay 1.", StringComparison.Ordinal), "looked for in the project, not by its name: " + Keys(first));
            // The second goes on from it: the model is given what it looked for, and orders it.
            Steps(a, Calls((AssistantTables.Files, new { action = "remove", sql })), Said("Te he preparado la tarjeta roja: pulsa Quitar."));
            var turn = a.Ask(Other, "El patrón es que duran menos de 6 minutos, justo esos archivos, los quiero borrar.");
            Assert.True(a.Model.Tooled.First(p => ((string?)p.Messages[^1]["content"])?.Contains("El patrón es", StringComparison.Ordinal) == true).Messages
                .Any(m => ((string?)m["content"])?.Contains($"WHERE id = '{second:D}'", StringComparison.Ordinal) == true), "told what it looked for before");
            var card = a.Card(turn);
            Assert.True(card is { Deletes: true, Open: true, Steps: [{ Action: "sources.remove_files", State: AssistantStepState.Waiting, Files: [var file] }] } && file.Id == second, "its red card, with that file and no other");
            Assert.True(Words(turn).Length == 0, "the model's words do not show beside it: " + Words(turn));
            Assert.Equal(2, a.Engine.GetSources(a.Project).Sources.Sum(s => s.Items.Count), "nothing goes before it is pressed");
            Assert.True(a.Run(card).Steps[0].State == AssistantStepState.Done && a.Engine.GetSources(a.Project).Sources.SelectMany(s => s.Items).All(i => i.Id != second), "pressed, it goes");
        });

        t.Add("itself (D303): an order whose query is wrong, finds nothing or gives no file goes back to the model with why, and leaves no card", () =>
        {
            using var a = Looks();
            Steps(a, Calls((AssistantTables.Files, new { action = "remove", sql = "SELECT id FROM source_items WHERE 1 = 0" }), (AssistantTables.Files, new { action = "remove", sql = "SELECT nothing FROM source_items" }),
                    (AssistantTables.Files, new { action = "remove", sql = "DELETE FROM source_items" }), (AssistantTables.Files, new { action = "burn", sql = "SELECT id FROM source_items" }),
                    (AssistantTables.Files, new { action = "remove", sql = "SELECT id FROM clips" }), (AssistantTables.Clips, new { action = "approve", sql = "SELECT id FROM source_items" })), Said("No hay ninguno."));
            var turn = a.Ask(Other, "borra las que duren menos de 1 minuto");
            Assert.True(turn.Blocks.All(b => b.Card is null) && Words(turn) == "No hay ninguno.", "no card: " + Keys(turn));
            var told = Results(a);
            Assert.True(told.Count == 6 && told.All(r => r.StartsWith("Error: ", StringComparison.Ordinal)), "each told why: " + string.Join(" / ", told));
            Assert.Equal(1, a.Engine.GetSources(a.Project).Sources.Sum(s => s.Items.Count), "and nothing was deleted");
        });

        t.Add("itself (D303): the same order again puts the one before right, several are one plan, and an order in words is read by the first request", () =>
        {
            using var a = Looks();
            var two = Clips(a).Where(c => c.State != ClipState.Rejected).Take(2).ToList();
            Steps(a, Calls((AssistantTables.Clips, new { action = "reject", sql = "SELECT id FROM clips" })), Calls((AssistantTables.Clips, new { action = "reject", sql = $"SELECT id FROM clips WHERE id = '{two[0].Id}'" })),
                Calls((AssistantTables.Order, new { text = "turn off the category insult" })), Said("Hecho."));
            a.Model.Answer = (_, question) => question.StartsWith("turn off", StringComparison.Ordinal) ? "ASKED: x\nDO\ncategory \"insult\" off" : "ASKED: x\n" + Other;
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("rechaza ese y apaga insult", a.Project, AssistantPages.Library));
            var card = a.Card(a.Wait());
            Assert.True(card.Steps is [{ Clips: [var one] }, { Action: "categories.set" or "project.category" or _ }] && one.Id == two[0].Id, "one clip, not all, and the category: " + string.Join(", ", card.Steps.Select(s => s.Action)));
            card = a.Run(card);
            Assert.True(card.Steps.All(s => s.State == AssistantStepState.Done) && !a.On("insult") && Clips(a).Count(c => c.State == ClipState.Rejected) == 1, "both done");
        });

        t.Add("itself (D303): an order is taken back or put right: another for the same files takes its place, a wrong one after it leaves none, and ids of sources are not files", () =>
        {
            using var a = Looks();
            var (source, second, _) = a.S.MandoFile("ep2", [new(5, 7, "Short one here", "Mando")]);
            var it = $"SELECT id FROM source_items WHERE id = '{second:D}'";
            Steps(a, Calls((AssistantTables.Files, new { action = "remove", sql = it })), Calls((AssistantTables.Files, new { action = "exclude", sql = it })), Said("x"));
            var card = a.Card(a.Ask(Other, "deja fuera ese"));
            Assert.True(card is { Deletes: false, Steps: [{ Action: "sources.exclude_files" }] }, "only the last of the two: " + string.Join(", ", card.Steps.Select(s => s.Action)));

            Steps(a, Calls((AssistantTables.Files, new { action = "remove", sql = "SELECT id FROM source_items" })), Calls((AssistantTables.Files, new { action = "remove", sql = "SELECT nothing FROM source_items" })), Said("No lo sé."));
            Assert.True(a.Ask(Other, "borra el corto").Blocks.All(b => b.Card is null) && Results(a)[^1].Contains("is taken back too", StringComparison.Ordinal), "the first, that it was putting right, does not go to a card: " + Results(a)[^1]);

            Steps(a, Calls((AssistantTables.Files, new { action = "remove", sql = it })), Calls((AssistantTables.Order, new { text = "withdraw" })), Said("Solo preguntabas."));
            Assert.True(a.Ask(Other, "¿y si borrara ese?") is var none && none.Blocks.All(b => b.Card is null) && Words(none) == "Solo preguntabas.", "taken back, its answer is shown: " + Keys(none));

            Steps(a, Calls((AssistantTables.Files, new { action = "remove", sql = $"SELECT id FROM sources WHERE id = '{source:D}'" })), Said("x"));
            Assert.True(a.Ask(Other, "borra los cortos").Blocks.All(b => b.Card is null) && Results(a)[^1].Contains("ids of sources", StringComparison.Ordinal), "a source's id would be every file of it: " + Results(a)[^1]);
        });

        t.Add("itself (D303): files that I ask to take out of the project are removed though the model wants to exclude them, and stay excluded when that is what I ask", () =>
        {
            foreach (var removes in new[] { true, false })
            {
                using var a = Looks();
                var (_, item, _) = a.S.MandoFile("ep2", [new(5, 7, "Short one here", "Mando")]);
                a.Model.Checks = f => f.Kind == AssistantForm.FileAction ? removes ? AssistantFileWords.Remove : AssistantFileWords.Exclude : "none";
                Steps(a, Calls((AssistantTables.Files, new { action = "exclude", sql = $"SELECT id FROM source_items WHERE id = '{item:D}'" })), Said("x"));
                var card = a.Card(a.Ask(Other, removes ? "quítame ese del proyecto" : "ese no lo extraigas"));
                Assert.True(card.Deletes == removes && card.Steps is [var step] && step.Action == (removes ? "sources.remove_files" : "sources.exclude_files"), "the card is what I asked: " + card.Steps[0].Action);
                Assert.Equal(1, a.Model.Filled.Count(f => f.Kind == AssistantForm.FileAction), "asked once");
            }
        });

        t.Add("itself (D303): an exclusion that became a removal goes when its correction fails, and is an exclusion again when the model orders a removal of others itself", () =>
        {
            using var a = Looks();
            var (_, second, _) = a.S.MandoFile("ep2", [new(5, 7, "Short one here", "Mando")]);
            var (_, third, _) = a.S.MandoFile("ep3", [new(5, 7, "Another one here", "Mando")]);
            string It(Guid id) => $"SELECT id FROM source_items WHERE id = '{id:D}'";
            a.Model.Checks = f => f.Kind == AssistantForm.FileAction ? AssistantFileWords.Remove : "none";
            Steps(a, Calls((AssistantTables.Files, new { action = "exclude", sql = "SELECT id FROM source_items" })), Calls((AssistantTables.Files, new { action = "exclude", sql = "SELECT nothing FROM source_items" })), Said("No lo sé."));
            Assert.True(a.Ask(Other, "quítame los cortos del proyecto").Blocks.All(b => b.Card is null) && Results(a)[^1].Contains("is taken back too", StringComparison.Ordinal), "every file is not on a red card: " + Results(a)[^1]);

            foreach (var first in new[] { true, false })
            {
                var orders = new[] { Calls((AssistantTables.Files, new { action = "exclude", sql = It(second) })), Calls((AssistantTables.Files, new { action = "remove", sql = It(third) })) };
                Steps(a, first ? orders[0] : orders[1], first ? orders[1] : orders[0], Said("x"));
                var cards = a.Ask(Other, "quita uno y el otro no lo extraigas, " + first).Blocks.Where(b => b.Card is not null).Select(b => b.Card!);
                Assert.Equal("sources.exclude_files:ep2 sources.remove_files:ep3", string.Join(' ', cards.SelectMany(c => c.Steps).Select(s => $"{s.Action}:{string.Join('+', s.Files!.Select(f => Path.GetFileNameWithoutExtension(f.Name)))}").Order(StringComparer.Ordinal)), "each file with its own, exclusion first: " + first);
            }
        });

        t.Add("itself (D303): files taken by a name that two of them have go back once with which they are; ordered just the same again, they are meant", () =>
        {
            using var a = Looks();
            foreach (var at in new[] { "uno", "dos" }) File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(a.S.W.Data, "in", at)).FullName, "Toma 1.mkv"), AcquisitionTests.FakeMedia.Content(at));
            foreach (var at in new[] { "uno", "dos" }) a.Engine.AddSources(a.Project, new SourceAddRequest(SourceKind.Folder, [Path.Combine(a.S.W.Data, "in", at)], null));
            a.S.WaitUntil(() => a.Engine.GetSources(a.Project).Sources.SelectMany(s => s.Items).Count(i => i.Name == "Toma 1.mkv") == 2, "both files");
            var order = Calls((AssistantTables.Files, new { action = "exclude", sql = "SELECT id FROM source_items WHERE name = 'Toma 1.mkv'" }));
            Steps(a, order, order, Said("x"));
            var card = a.Card(a.Ask(Other, "deja fuera las dos primeras"));
            Assert.True(Results(a) is [var first, var then] && first.Contains("Toma 1.mkv · uno, Toma 1.mkv · dos", StringComparison.Ordinal) && then.Contains("Ready.", StringComparison.Ordinal) && card.Steps[0].Files!.Count == 2, "told once: " + Results(a)[0]);
        });

        t.Add("itself (D303): what the first request understood of an order about files goes to no card when it is a rule that I did not say, a language, or files out of the folder I named", () =>
        {
            using var a = Looks();
            foreach (var at in new[] { "Interviews", "Takes" })
            {
                var folder = Directory.CreateDirectory(Path.Combine(a.S.W.Data, "in", at)).FullName;
                foreach (var name in new[] { "Nora one.mkv", "Boat.mkv" }) File.WriteAllText(Path.Combine(folder, at[0] + " " + name), AcquisitionTests.FakeMedia.Content(at[0] + name[..4]));
                a.Engine.AddSources(a.Project, new SourceAddRequest(SourceKind.Folder, [folder], null));
            }
            a.S.WaitUntil(() => a.Engine.GetSources(a.Project).Sources.SelectMany(s => s.Items).Count() == 5, "the files");
            var looked = 0;
            a.Model.Tools = prompt => { if (!Checking(prompt)) looked++; return Said("Lo miro."); };
            void Looked(string reply, string question, bool looks, string what)
            {
                var before = looked;
                var turn = a.Ask("DO\n" + reply, question);
                Assert.True(looked > before == looks && turn.Blocks.All(b => b.Card is null) == looks, $"{what}: {Keys(turn)}");
            }
            Looked("remove files not containing \"Nora\"", "Remove everything from the Interviews folder that is short.", true, "words I did not say");
            Looked("remove files containing \"Boat\"", "Remove the Boat ones from the Interviews folder.", true, "one of them is in the other folder");
            Looked("remove files containing \"Boat\"", "Remove the files with Boat in their name.", false, "just what I said");
        });

        t.Add("itself (D303): with the actions switched off it orders nothing and is told so", () =>
        {
            using var a = Looks();
            a.Engine.SetAssistantMode(AssistantModes.Off);
            Steps(a, Calls((AssistantTables.Files, new { action = "remove", sql = "SELECT id FROM source_items" })), Said("No puedo."));
            var turn = a.Ask(Other, "borra todo");
            Assert.True(turn.Blocks.All(b => b.Card is null), "no card");
        });
    }

    // ------------------------------------------------------------------ M9.7

    static void Claims(TestRunner t)
    {
        t.Add("itself (D303): an answer that speaks of a card that is not there is told so once and can order it; said again, those sentences go", () =>
        {
            using var a = Looks();
            a.Model.Checks = f => f.Kind == AssistantForm.Claims && f.Messages[^1].Content.Contains("tarjeta", StringComparison.Ordinal) ? "2" : "none";
            var clip = Clips(a)[0].Id;
            Steps(a, Said("Hay un clip así. Te he preparado la tarjeta: pulsa Rechazar."), Calls((AssistantTables.Clips, new { action = "reject", sql = $"SELECT id FROM clips WHERE id = '{clip}'" })), Said("Ya."));
            var turn = a.Ask(Other, "rechaza el primero");
            Assert.True(a.Card(turn).Steps is [{ Clips: [var one] }] && one.Id == clip, "told, it orders it");
            Assert.True(a.Model.Tooled[1].Messages.Any(m => (string?)m["content"] == AssistantTables.NothingThere), "told that nothing is there");

            Steps(a, Said("Hay un clip así. Te he preparado la tarjeta: pulsa Rechazar."), Said("Hay un clip así. La tarjeta está abajo."));
            turn = a.Ask(Other, "rechaza el segundo");
            Assert.True(turn.Blocks.All(b => b.Card is null) && Words(turn) == "Hay un clip así.", "without what is not so: " + Words(turn));

            a.Model.Checks = f => f.Kind == AssistantForm.Claims ? "1" : "none";
            Steps(a, Said("La tarjeta está lista."), Said("La tarjeta está lista."));
            turn = a.Ask(Other, "rechaza el tercero");
            Assert.True(Keys(turn).StartsWith("Assistant.Say.NothingReady", StringComparison.Ordinal), "with nothing left of it, Clipper says that nothing is prepared: " + Keys(turn));
        });

        t.Add("itself (D303): what is left after taking a sentence out is read once more, so that none that leaned on it stays", () =>
        {
            using var a = Looks();
            a.Model.Checks = f => f.Kind != AssistantForm.Claims ? "none" : f.Messages[^1].Content.Contains("abajo", StringComparison.Ordinal) || f.Messages[^1].Content.Contains("botón", StringComparison.Ordinal) ? "2" : "none";
            const string said = "Se revisan de uno en uno. Los tienes abajo. No pasa nada hasta que pulses su botón.";
            Steps(a, Said(said), Said(said));
            var turn = a.Ask(Other, "¿cómo los apruebo a la vez?");
            Assert.Equal("Se revisan de uno en uno.", Words(turn), "both go");
        });

        t.Add("itself (D303): the same with a small model or little memory, whose answer has no tools to order with", () =>
        {
            using var a = new Talk();
            a.Model.Checks = f => f.Kind == AssistantForm.Claims ? "2" : "none";
            var turn = a.Ask("ABOUT other\nSe hace en la Biblioteca. Pulsa Quitar en la tarjeta de abajo.", "¿cómo lo quito?");
            Assert.Equal("Se hace en la Biblioteca.", Words(turn), "the sentence goes");
        });
    }

    // ------------------------------------------------------------------ M9.5: what was only done by hand

    static void Hands(TestRunner t)
    {
        t.Add("itself (D302): an export profile is created, changed and deleted on its card, and what can be undone is", () =>
        {
            using var a = Looks();
            ExportProfileDto? Radio(string name = "Radio") => a.Engine.ListExportProfiles().FirstOrDefault(p => p.Name == name);
            Steps(a, Calls((AssistantTables.Profile, new { action = "create", name = "Radio", target = "folder", format = "mp3", bitrate_kbps = 192 })), Said("x"));
            var made = a.Card(a.Ask(Other, "crea un perfil Radio en MP3 a 192"));
            Assert.True(Radio() is null && made.Steps[0].Rows is { Count: >= 2 }, "nothing before it is pressed, and what it writes in rows");
            made = a.Run(made);
            Assert.True(Radio() is { BitrateKbps: 192 }, "created");
            Steps(a, Calls((AssistantTables.Profile, new { action = "change", name = "Radio", bitrate_kbps = 256, new_name = "Radio 2" })), Said("x"));
            var changed = a.Run(a.Card(a.Ask(Other, "súbelo a 256 y llámalo Radio 2")));
            Assert.True(Radio() is null && Radio("Radio 2") is { BitrateKbps: 256 }, $"changed: {changed.Steps[0].State} {changed.Steps[0].Error} {string.Join(", ", a.Engine.ListExportProfiles().Select(p => p.Name + " " + p.BitrateKbps))}");
            Assert.True(a.Undo(changed).State == AssistantStepState.Undone && Radio() is { BitrateKbps: 192 }, "and back");
            Steps(a, Calls((AssistantTables.Profile, new { action = "delete", name = "Radio" })), Said("x"));
            var gone = a.Card(a.Ask(Other, "borra el perfil Radio"));
            Assert.True(gone.Deletes, "a red card");
            a.Run(gone);
            Assert.True(Radio() is null, "deleted");
            Steps(a, Calls((AssistantTables.Profile, new { action = "delete", name = "Radio" })), Said("No existe."));
            Assert.True(a.Ask(Other, "bórralo otra vez").Blocks.All(b => b.Card is null) && Results(a)[^1].StartsWith("Error: ", StringComparison.Ordinal), "one that is not there");
        });

        t.Add("itself (D302): a category's text is written, put right in the card's boxes, saved as it was left and undone; «insultar» finds «Insultar o burlarse»", () =>
        {
            using var a = Looks();
            var template = a.Engine.CreateTemplate(new TemplateCreateRequest("Radio", null)).Summary.Id;
            a.Engine.AddCategory(template, new CategoryAddRequest("Insultar o burlarse", null));
            CategoryTextDto Now() => a.Engine.GetTemplate(template).Categories.Single(c => c.Name == "Insultar o burlarse").Texts.Values.FirstOrDefault(x => x.Definition.Length > 0) ?? new CategoryTextDto("", [], "");
            Steps(a, Calls((AssistantTables.Define, new { category = "insultar", template = "Radio" })), Said("x"));
            var before = Now().Definition;
            var card = a.Card(a.Ask(Other, "escribe la definición de insultar en Radio"));
            var step = card.Steps[0];
            Assert.True(step.Words is { Text.Definition.Length: > 0 } && Now().Definition == before, "written on the card, and not saved");
            Fails(ErrorCodes.InvalidRequest, () => a.Engine.RunAssistantCard(a.Id, card.Id, new AssistantRunRequest([new AssistantMarkDto(step.Id, Text: new CategoryTextDto(" ", [], ""))])), "with nothing in it");
            card = a.Run(card, new AssistantRunRequest([new AssistantMarkDto(step.Id, Text: new CategoryTextDto("Frases que insultan.", ["Payaso.", "Inútil."], "Amenazas."))]));
            Assert.True(card.Steps[0].State == AssistantStepState.Done && Now() is { Definition: "Frases que insultan.", Exclude: "Amenazas." } now && now.Examples.SequenceEqual(["Payaso.", "Inútil."]), "saved as it was left: " + Now().Definition);
            Assert.True(a.Undo(card).State == AssistantStepState.Undone && Now().Definition == before, "and back");
        });

        t.Add("itself (D302): asked for a definition for the categories that have none, one that has it stays as it is", () =>
        {
            using var a = Looks();
            var template = a.Engine.CreateTemplate(new TemplateCreateRequest("Radio", null)).Summary.Id;
            var has = a.Engine.AddCategory(template, new CategoryAddRequest("Saludar", null)).CategoryId;
            a.Engine.UpdateCategory(template, has, new CategoryUpdateRequest(Definition: "Frases que saludan.", Examples: ["Hola."], Exclude: "", Language: "es"));
            a.Engine.AddCategory(template, new CategoryAddRequest("Contar un chiste malo", null));
            Steps(a, Calls((AssistantTables.Define, new { category = "Saludar", template = "Radio" }), (AssistantTables.Define, new { category = "Contar un chiste malo", template = "Radio" })), Said("x"));
            var card = a.Card(a.Ask(Other, "escribe la definición de las que no tienen"));
            Assert.True(card.Steps.Count == 1 && card.Steps[0].Title.Values!.Any(v => v.Value.Text == "Contar un chiste malo"), "only the one without a text: " + string.Join(" / ", card.Steps.Select(s => s.Title.Key)));
        });

        t.Add("itself (D302): the Library's folder always waits on its card, whatever the mode, and its second button only changes the folder", () =>
        {
            using var a = Looks();
            a.Engine.SetAssistantMode(AssistantModes.Auto);
            var before = a.Engine.GetSettings().LibraryRoot;
            var to = Path.Combine(a.S.W.Data, "another");
            Steps(a, Calls((AssistantTables.Folder, new { path = to })), Said("x"));
            var card = a.Card(a.Ask(Other, "mueve la Biblioteca"));
            Assert.True(card is { Open: true, Steps: [{ State: AssistantStepState.Waiting, Other: not null, Rows.Count: 4 }] } && a.Engine.GetSettings().LibraryRoot == before, "it waits");
            card = a.Run(card, new AssistantRunRequest(Other: true));
            Assert.True(card.Steps[0].State == AssistantStepState.Done && a.Engine.GetSettings().LibraryRoot == to && Directory.Exists(before!) && a.Engine.ListProjects().Count == 0, "only the folder: " + card.Steps[0].Error);
        });

        t.Add("itself (D302): a project is duplicated under the name that was given, with its clips or without them", () =>
        {
            using var a = Looks();
            Steps(a, Calls((AssistantTables.CopyProject, new { name = "Otra" })), Said("x"));
            var card = a.Run(a.Card(a.Ask(Other, "duplica este proyecto y llámalo Otra")));
            Assert.True(card.Steps[0].State == AssistantStepState.Done && a.Engine.ListProjects().SingleOrDefault(p => p.Name == "Otra") is { } made && a.Engine.GetClips(made.Id).Total == a.Engine.GetClips(a.Project).Total, "copied: " + card.Steps[0].Error);
            Steps(a, Calls((AssistantTables.CopyProject, new { name = "Vacía", with_clips = false })), Said("x"));
            a.Run(a.Card(a.Ask(Other, "ahora otra sin los clips")));
            Assert.Equal(0, a.Engine.GetClips(a.Engine.ListProjects().Single(p => p.Name == "Vacía").Id).Total, "without its clips");
            // A project with nothing but rejected clips has decisions to copy, though its summary counts no clip.
            foreach (var clip in Clips(a)) a.Engine.RejectClip(a.Project, clip.Id);
            Steps(a, Calls((AssistantTables.CopyProject, new { name = "Rechazados" })), Said("x"));
            a.Run(a.Card(a.Ask(Other, "y otra, Rechazados")));
            var there = a.Engine.GetClips(a.Engine.ListProjects().Single(p => p.Name == "Rechazados").Id).Clips;
            Assert.True(there.Count == Clips(a).Count && there.All(c => c.State == ClipState.Rejected), $"the rejected ones too: {there.Count}");
        });

        t.Add("itself (D302): one category asked for in a line is for the project's template, not a template of its own; several are a draft", () =>
        {
            using var a = Looks();
            var steps = 0;
            a.Model.Tools = prompt => { if (!Checking(prompt)) steps++; return Said("La pongo en tu plantilla."); };
            var turn = a.Ask("CANNOT pasted list\n.", "Añade una categoría para cuando se ríen de alguien.");
            Assert.True(steps > 0 && turn.Blocks.All(b => b.Draft is null), "the model that looks has it: " + Keys(turn));
            turn = a.Ask("CANNOT pasted list\n.", "Una plantilla con estas:\nSaludar\nInsultar");
            Assert.True(turn.Blocks.Any(b => b.Draft is not null), "several, a draft: " + Keys(turn));
        });

        t.Add("itself (D302): a change asked of a category's text goes to the model after the text it has, with my own words, and wins over what it left out", () =>
        {
            using var a = Looks();
            var template = a.Engine.CreateTemplate(new TemplateCreateRequest("Radio", null)).Summary.Id;
            var id = a.Engine.AddCategory(template, new CategoryAddRequest("Saludar", null)).CategoryId;
            a.Engine.UpdateCategory(template, id, new CategoryUpdateRequest(Definition: "Frases que saludan.", Examples: ["Hola."], Exclude: "Las despedidas.", Language: "es"));
            var order = Calls((AssistantTables.Define, new { category = "Saludar", template = "Radio", about = "Saludos y despedidas" }));
            Steps(a, order, order, Said("x"));
            a.Ask(Other, "que incluya las despedidas");
            Assert.True(Results(a).Any(r => r.StartsWith("Error: nothing is ordered yet, since «Saludar» has a text already: Frases que saludan. Examples: Hola. It leaves out: Las despedidas.", StringComparison.Ordinal)), "first it is told what it says now: " + string.Join(" / ", Results(a)));
            var asked = a.Model.Filled.Last(f => f.Kind == AssistantForm.Texts).Messages[^1].Content;
            int At(string words) => asked.IndexOf(words, StringComparison.Ordinal);
            Assert.True(At("It leaves out: Las despedidas.") is > 0 and var had && At("Saludos y despedidas") > had && At("que incluya las despedidas") > had && At("never in exclude") > had, "the text it has first, and what I ask after it: " + asked);
        });

        t.Add("itself (D302): the Compositor's phrases are asked for without holding the conversation, wait on a card of their own, and what was stopped is told as stopped", () =>
        {
            var composer = new ComposerTests.FakeComposer { Lines = _ => ["follow me now thanks for the help friend", "stay down womp rat"] };
            using var a = new Talk(extracted: false, composer: composer);
            a.S.MandoFile("ep1", ComposerTests.MandoLines);
            ComposerTests.QuietBetweenWords(a.S, ComposerTests.MandoLines, 600_000);
            a.Model.Context = AssistantTables.LeastContext;
            var hold = new TaskCompletionSource();
            composer.BeforeRequestRound = _ => hold.Task;
            Steps(a, Calls((AssistantTables.Compose, new { character = "Mando", what = "thanks" })), Said("x"));
            var going = a.Card(a.Ask(Other, "compón una frase de Mando dando las gracias"));
            Assert.True(going is { Open: false, Steps: [{ State: AssistantStepState.Running }] }, "it goes by itself: " + going.Steps[0].State);
            Steps(a, Said("Hay cinco."));
            Assert.Equal("Hay cinco.", Words(a.Ask(Other, "¿cuántas hay?")), "and another question is answered meanwhile");
            hold.SetResult();
            Assert.True(a.Ended(going.Id).Steps[0].State == AssistantStepState.Done, "done");
            AssistantCardDto? phrases = null;
            a.S.WaitUntil(() => (phrases = a.Engine.GetAssistantConversation(a.Id).Turns[0].Blocks.Select(b => b.Card).LastOrDefault(c => c is { Open: true })) is not null, "the card with the phrases");
            Assert.True(phrases!.Steps[0].Phrases is { Count: > 0 }, "to hear and send");

            hold = new TaskCompletionSource();
            Steps(a, Calls((AssistantTables.Compose, new { character = "Mando", what = "help" })), Said("x"));
            going = a.Card(a.Ask(Other, "y otra pidiendo ayuda"));
            a.S.WaitUntil(() => a.Now(going.Id).Steps[0].CanStop, "it can be stopped");
            a.Engine.StopAssistantStep(a.Id, going.Steps[0].Id);
            Assert.True(a.Ended(going.Id).Steps[0] is { State: AssistantStepState.Done, Title.Key: "Assistant.Progress.Stopped" }, "stopped, and said so");
        });
    }

    // ------------------------------------------------------------------ deleting clips (252 C)

    static void Deleting(TestRunner t)
    {
        t.Add("itself (D302): only rejected clips are deleted; their audio goes to the Recycle Bin, the extraction does not bring them back, and the rest stay", () =>
        {
            using var a = Looks();
            var clips = Clips(a);
            var folder = a.Engine.GetProject(a.Project).FolderPath;
            var (gone, kept) = (clips[0], clips[1]);
            Fails(ErrorCodes.ClipChanged, () => a.Engine.DeleteClips(a.Project, new ClipIdsRequest([gone.Id])), "one that is not rejected");
            a.Engine.RejectClip(a.Project, gone.Id);
            Fails(ErrorCodes.ClipChanged, () => a.Engine.DeleteClips(a.Project, new ClipIdsRequest([gone.Id, kept.Id])), "one of them is not");
            Assert.Equal(clips.Count, Clips(a).Count, "all there");
            var masters = Directory.GetFiles(folder, "*.wav", SearchOption.AllDirectories).Length;
            Assert.True(a.Engine.CheckDeleteClips(a.Project, new ClipIdsRequest([gone.Id])) is { Clips: 1, Exported: 0, SizeBytes: > 0 }, "what it takes");
            a.Engine.DeleteClips(a.Project, new ClipIdsRequest([gone.Id]));
            Assert.True(Clips(a).Count == clips.Count - 1 && Clips(a).All(c => c.Id != gone.Id) && Directory.GetFiles(folder, "*.wav", SearchOption.AllDirectories).Length == masters - 1, "gone, with its audio");
            Assert.True(!Directory.EnumerateDirectories(folder, ".removed-clips-*").Any(), "nothing left aside");
            Fails(ErrorCodes.ClipNotFound, () => a.Engine.DeleteClips(a.Project, new ClipIdsRequest([gone.Id])), "twice");
            a.Engine.Reextract(a.Project, a.Item);
            a.S.WaitDone();
            Assert.True(Clips(a).All(c => c.Text != gone.Text) && Clips(a).Any(c => c.Text == kept.Text), "extracted again, it does not come back: " + string.Join(" / ", Clips(a).Select(c => c.Text)));
        });

        t.Add("itself (D302): asked to delete, the assistant rejects first what is not rejected, and deletes on a red card of its own what is, with no undo", () =>
        {
            using var a = Looks();
            var clips = Clips(a);
            Steps(a, Calls((AssistantTables.Clips, new { action = "delete", sql = $"SELECT id FROM clips WHERE id = '{clips[0].Id}'" })), Said("x"));
            var card = a.Card(a.Ask(Other, "borra ese clip"));
            Assert.True(card is { Deletes: false, Steps: [{ Action: "clips.reject", Clips: [{ State: null, Bytes: null }] }] }, "rejected first, on a card like any other's: " + card.Steps[0].Action);
            a.Run(card);
            Steps(a, Calls((AssistantTables.Clips, new { action = "delete", sql = $"SELECT id FROM clips WHERE id = '{clips[0].Id}'" })), Said("x"));
            card = a.Card(a.Ask(Other, "ahora bórralo"));
            Assert.True(JsonSerializer.Serialize(a.Model.Asked[^1].Scene.Earlier) is var told && told.Contains("reject 1 clip (done)", StringComparison.Ordinal) && !told.Contains("delete 1 clip", StringComparison.Ordinal), "and the next question is told that it was rejected, not deleted");
            Assert.True(card is { Deletes: true, Steps: [{ Action: "clips.delete", Clips: [{ State: ClipState.Rejected, Bytes: > 0, Exported: false }] }] }, "then the red card: " + card.Steps[0].Action);
            card = a.Run(card);
            Assert.True(card.Steps[0] is { State: AssistantStepState.Done, CanUndo: false } && Clips(a).Count == clips.Count - 1, "deleted, for good");
        });
    }

    // ------------------------------------------------------------------ M9.2

    static void Facts(TestRunner t)
    {
        static string Json(params (string Fact, string Page, string Quote)[] facts) =>
            JsonSerializer.Serialize(new { facts = facts.Select(f => new { fact = f.Fact, sources = new[] { new { page = f.Page, quote = f.Quote } } }), missing = Array.Empty<string>() });

        static AssistantTurnDto Let(Talk a, AssistantTurnDto turn)
        {
            var web = turn.Blocks.Single(b => b.Web is not null).Web!;
            a.Engine.GoWeb(a.Id, web.Id);
            AssistantTurnDto? done = null;
            a.S.WaitUntil(() => (done = a.Engine.GetAssistantConversation(a.Id).Turns[^1]).Blocks.Any(b => b.Web is { Ended: true }) && done.State == AssistantTurnState.Done, "the search", 15);
            return done!;
        }

        t.Add("itself (D304): a question about a series asks first, sends only words of mine, and shows only the facts whose words are on their page", () =>
        {
            using var wiki = WikiTests.Wiki();
            wiki.Pages["fake"]["Mando"] = "Mando is a hunter. In Spanish he is voiced by Invented Actor since the first season.";
            using var a = Looks(wiki: wiki);
            a.Engine.AddVoice(a.Project, new VoiceCreateRequest("Nombre Secreto"));
            var asked = 0;
            a.Model.Tools = prompt =>
            {
                if (Checking(prompt)) return Said("none");
                if (!((string)prompt.Messages[0]["content"]!).StartsWith("You answer a question about a series", StringComparison.Ordinal)) return Calls((AssistantTables.Internet, new { about = "series", names = new[] { "Mando" } }));
                return asked++ == 0 ? Calls((WebTools.Read, new { wiki = "fake", title = "Mando" }))
                    : Said(Json(("Lo dobla **Invented Actor**.", "Mando", "he is voiced by Invented Actor"), ("Tiene 41 años.", "Mando", "he is 41 years old")));
            };
            var turn = a.Ask(Other, "¿quién dobla a Mando en español?");
            Assert.True(turn.Blocks.Any(b => b.Web is { Asks: true, Purpose: "series" }) && wiki.Taken().Count == 0, "it asks before anything goes out: " + Keys(turn));
            Assert.Equal(1, a.Model.Filled.Count(f => f.Kind == AssistantForm.Where), "and it was asked apart, once, whether the files already say it");
            turn = Let(a, turn);
            var lines = turn.Blocks.Where(b => b.Lines is not null).SelectMany(b => b.Lines!).ToList();
            Assert.True(lines.Count == 1 && lines[0].Spans.Any(s => s is { Style: AssistantSpanStyles.Source, Text: "Mando" }), "one fact, with its page: " + RichLines.Plain(lines));
            Assert.True(turn.Blocks.Any(b => b.Text?.Key.StartsWith("Assistant.Web.Facts.Dropped", StringComparison.Ordinal) == true), "the other is told as left out: " + Keys(turn));
            Assert.True(a.Model.Tooled.Where(p => ((string)p.Messages[0]["content"]!).StartsWith("You answer a question about a series", StringComparison.Ordinal))
                .All(p => p.Messages.All(m => ((string?)m["content"])?.Contains("Nombre Secreto", StringComparison.Ordinal) != true)), "a name only the project has is never told to the search");
            Assert.True(wiki.Taken().All(r => !Uri.UnescapeDataString(r.Raw).Contains("Secreto", StringComparison.Ordinal)), "nor goes out");
        });

        t.Add("itself (D304): it says that two characters have one actor when a fact names that actor for both, and not for a title that holds a character's name", () =>
        {
            foreach (var (fact, actors, tied) in new[] { ("Invented Actor voices Mando and Grumio.", "[\"Invented Actor\", \"Invented Actor\"]", true), ("Invented Actor voices Mando, and worked on Lands of Grumio.", "[\"Invented Actor\", \"\"]", false) })
            {
                using var wiki = WikiTests.Wiki();
                wiki.Pages["fake"]["Mando"] = fact;
                using var a = Looks(wiki: wiki);
                a.Engine.AddVoice(a.Project, new VoiceCreateRequest("Grumio"));
                a.Model.Checks = f => f.Kind == AssistantForm.WebTie ? actors : "none";
                var asked = 0;
                a.Model.Tools = prompt => Checking(prompt) ? Said("none")
                    : !((string)prompt.Messages[0]["content"]!).StartsWith("You answer a question about a series", StringComparison.Ordinal) ? Calls((AssistantTables.Internet, new { about = "series", names = new[] { "Mando" } }))
                    : asked++ == 0 ? Calls((WebTools.Read, new { wiki = "fake", title = "Mando" })) : Said(Json((fact, "Mando", fact)));
                var turn = Let(a, a.Ask(Other, "¿quién dobla a Mando y a Grumio?"));
                Assert.Equal(1, a.Model.Filled.Count(f => f.Kind == AssistantForm.WebTie), "asked once: " + Keys(turn));
                Assert.Equal(tied, turn.Blocks.Any(b => b.Text?.Key == "Assistant.Web.Facts.SameActor"), "said only when it is so: " + Keys(turn));
            }
        });

        t.Add("itself (D304): what is in the project's own files is not looked for on the internet, and it answers from them", () =>
        {
            using var wiki = WikiTests.Wiki();
            using var a = Looks(wiki: wiki);
            a.Model.Checks = f => f.Kind == AssistantForm.Where ? WebFacts.InFiles : "none";
            var told = 0;
            a.Model.Tools = prompt =>
            {
                if (Checking(prompt)) return Said("none");
                // It insists once with other words, and is told the same without being asked apart again.
                told = prompt.Messages.Count(m => (string?)m["content"] == AssistantTables.OnFiles);
                return told < 2 ? Calls((AssistantTables.Internet, new { about = "series", names = new[] { "Mando", told == 0 ? "animatics" : "scenes" } })) : Said("La que más se parece es la primera.");
            };
            var turn = a.Ask(Other, "de las animatics de Mando, ¿cuál se parece más a su capítulo?");
            Assert.True(turn.Blocks.All(b => b.Web is null) && told == 2 && wiki.Taken().Count == 0, "no search is asked for: " + Keys(turn));
            Assert.Equal(1, a.Model.Filled.Count(f => f.Kind == AssistantForm.Where), "asked apart once");
            Assert.True(turn.Blocks.Any(b => b.Lines is not null), "and it answers: " + Keys(turn));
            a.Ask(Other, "de Mando, la serie");
            var again = a.Model.Filled.Last(f => f.Kind == AssistantForm.Where).Messages[^1].Content;
            Assert.True(again.Contains("se parece más a su capítulo", StringComparison.Ordinal) && again.Contains("de Mando, la serie", StringComparison.Ordinal), "a message that goes on is read with the one before: " + again);
        });

        t.Add("itself (D304): a character that I did not write is told as not looked for, unless the search wrote it by itself", () =>
        {
            using var wiki = WikiTests.Wiki();
            wiki.Pages["fake"]["Mando"] = "Mando is a hunter. In Spanish he is voiced by Invented Actor since the first season.";
            foreach (var its in new[] { false, true })
            {
                using var a = Looks(wiki: wiki);
                a.Engine.AddVoice(a.Project, new VoiceCreateRequest("Grumio"));
                var asked = 0;
                a.Model.Tools = prompt => Checking(prompt) ? Said("none")
                    : !((string)prompt.Messages[0]["content"]!).StartsWith("You answer a question about a series", StringComparison.Ordinal) ? Calls((AssistantTables.Internet, new { about = "series", names = new[] { "Mando", "Grumio" } }))
                    : asked++ == 0 ? Calls((WebTools.Search, new { wiki = "fake", words = its ? "Mando Grumio" : "Mando" }), (WebTools.Read, new { wiki = "fake", title = "Mando" }))
                    : Said(Json(("Lo dobla Invented Actor.", "Mando", "he is voiced by Invented Actor")));
                var turn = Let(a, a.Ask(Other, "¿quién dobla a Mando y a los demás?"));
                var said = turn.Blocks.FirstOrDefault(b => b.Text?.Key == "Assistant.Web.Facts.Unsent")?.Text;
                Assert.True(its ? said is null : said?.Values!["names"].Text == "Grumio", (its ? "it wrote it: " : "it did not: ") + Keys(turn));
            }
        });

        t.Add("itself (D304): when the words copied do not say the fact, the search is told once and copies others of the page; the second time it is told as not found and left out", () =>
        {
            using var wiki = WikiTests.Wiki();
            wiki.Pages["fake"]["Mando"] = "The Helmet is the third episode. It was filmed in the desert. Mando appears for the first time in it.";
            using var a = Looks(wiki: wiki);
            var (asked, again) = (0, 0);
            var better = "Mando appears for the first time in it";
            // The last check: only the words of the first quote are not enough.
            a.Model.Checks = form => form.Kind == AssistantForm.WebFacts && form.Messages[^1].Content.Split('\n')[0].Contains("Primera", StringComparison.Ordinal) && again == 0 ? "1" : "none";
            a.Model.Tools = prompt =>
            {
                if (Checking(prompt)) return Said("none");
                if (!((string)prompt.Messages[0]["content"]!).StartsWith("You answer a question about a series", StringComparison.Ordinal)) return Calls((AssistantTables.Internet, new { about = "series", names = new[] { "Mando" } }));
                if (((string?)prompt.Messages[^1]["content"])?.StartsWith("(The words you copied do not say these facts by themselves: «Primera vez: The Helmet.»", StringComparison.Ordinal) == true) again++;
                return asked++ == 0 ? Calls((WebTools.Read, new { wiki = "fake", title = "Mando" })) : Said(Json(("Primera vez: The Helmet.", "Mando", again > 0 ? better : "The Helmet is the third episode")));
            };
            var turn = Let(a, a.Ask(Other, "¿en qué episodio sale Mando por primera vez?"));
            Assert.True(again == 1 && turn.Blocks.Any(b => b.Lines is not null) && turn.Blocks.All(b => b.Text?.Key != "Assistant.Web.Facts.Nothing"), $"told once, and shown with its other words: {again}, {Keys(turn)}");

            a.Model.Checks = form => form.Kind == AssistantForm.WebFacts ? "1" : "none";
            (asked, again) = (0, 0);
            turn = Let(a, a.Ask(Other, "¿y en qué episodio sale Mando por última vez?"));
            Assert.True(again == 1 && turn.Blocks.All(b => b.Lines is null) && turn.Blocks.Any(b => b.Text?.Key == "Assistant.Web.Facts.Nothing") && turn.Blocks.Any(b => b.Text?.Key.StartsWith("Assistant.Web.Facts.Dropped", StringComparison.Ordinal) == true),
                $"told once and no more: {again}, {Keys(turn)}");
        });

        t.Add("itself (D304): a question whose names only the project has starts no search and gives me the question to send; when the search does not know the series, it says the project's name is not told to it", () =>
        {
            using var wiki = WikiTests.Wiki();
            using var a = Looks(wiki: wiki);
            a.Engine.AddVoice(a.Project, new VoiceCreateRequest("Nombre Secreto"));
            bool Searching(AssistantToolsPrompt p) => ((string)p.Messages[0]["content"]!).StartsWith("You answer a question about a series", StringComparison.Ordinal);
            a.Model.Tools = prompt => Checking(prompt) ? Said("none") : Results(a).Any(r => r.Contains("they have not written any of these names: Nombre Secreto", StringComparison.Ordinal)) ? Said("Escríbeme: «¿quién dobla a Nombre Secreto?»")
                : Calls((AssistantTables.Internet, new { about = "series", names = new[] { "Nombre Secreto" } }));
            var turn = a.Ask(Other, "¿quién dobla a cada personaje?");
            Assert.True(turn.Blocks.All(b => b.Web is null) && wiki.Taken().Count == 0 && !a.Model.Tooled.Any(Searching), "nothing is asked for nor goes out: " + Keys(turn));
            Assert.True(RichLines.Plain([.. turn.Blocks.Where(b => b.Lines is not null).SelectMany(b => b.Lines!)]).Contains("Nombre Secreto", StringComparison.Ordinal), "the question with its name, for me to send");

            // Written by me, it goes; and the search, which is not told the project, asks which series it is.
            a.Model.Tools = prompt => Checking(prompt) ? Said("none") : Searching(prompt) ? Said("""{"ask":"¿De qué serie?"}""") : Calls((AssistantTables.Internet, new { about = "series", names = new[] { "Nombre Secreto", "Otra" } }));
            turn = Let(a, a.Ask(Other, "¿quién dobla a Nombre Secreto?"));
            Assert.True(turn.Blocks.Any(b => b.Text?.Key == "Assistant.Web.Facts.Ask.Project" && b.Text.Values!["project"].Text == a.Engine.GetProject(a.Project).Name), "it says that the search does not know the project's name: " + Keys(turn));
        });

        t.Add("itself (D304): Clipper's releases and issues are read on GitHub once it is let, without a word of mine going out, and pull requests are not issues", () =>
        {
            using var wiki = WikiTests.Wiki();
            wiki.Other["/github/repos/CrossVoice/CrossVoiceClipper/releases"] = (200, """[{"tag_name":"v9.1.0","name":"9.1","published_at":"2026-12-01T00:00:00Z","body":"It adds a Linux package.","html_url":"https://github.com/CrossVoice/CrossVoiceClipper/releases/tag/v9.1.0"}]""");
            wiki.Other["/github/repos/CrossVoice/CrossVoiceClipper/issues"] = (200, """[{"number":12,"state":"open","title":"Crash","body":"It closes by itself.","created_at":"2026-12-02T00:00:00Z","updated_at":"2026-12-02T00:00:00Z","html_url":"https://github.com/CrossVoice/CrossVoiceClipper/issues/12"},{"number":13,"pull_request":{},"title":"A change","body":"x"}]""");
            using var a = Looks(wiki: wiki);
            var asked = 0;
            a.Model.Tools = prompt =>
            {
                if (Checking(prompt)) return Said("none");
                if (!((string)prompt.Messages[0]["content"]!).StartsWith("You answer a question about CrossVoice Clipper", StringComparison.Ordinal)) return Calls((AssistantTables.Internet, new { about = "clipper", names = Array.Empty<string>() }));
                return asked++ == 0 ? Calls((WebFacts.Releases, new { }), (WebFacts.Issues, new { })) : Said(Json(("La 9.1 trae un paquete para Linux.", "v9.1.0", "It adds a Linux package")));
            };
            var turn = Let(a, a.Ask(Other, "¿qué trae la última versión, secreto?"));
            Assert.True(turn.Blocks.Where(b => b.Lines is not null).SelectMany(b => b.Lines!).Any(l => l.Spans.Any(s => s is { Style: AssistantSpanStyles.Source, Address: "https://github.com/CrossVoice/CrossVoiceClipper/releases/tag/v9.1.0" })), "with its release: " + Keys(turn));
            Assert.True(wiki.Taken() is { Count: 2 } taken && taken.All(r => r.Path.StartsWith("/github/repos/CrossVoice/CrossVoiceClipper/", StringComparison.Ordinal) && !r.Raw.Contains("secreto", StringComparison.Ordinal)), "two requests, with nothing of mine");
            Assert.True(Results(a).All(r => !r.Contains("#13", StringComparison.Ordinal)) && Results(a).Any(r => r.Contains("#12", StringComparison.Ordinal)), "a pull request is not an issue");
        });

        t.Add("itself (D303): what the model's own format leaves inside an argument is not part of it", () =>
        {
            var args = ToolConversation.Arguments(JsonSerializer.Serialize(new { category = "Saludar", about = "Los saludos.\n</parameter>\n</function>\n</tool_call><tool_call>\n<function=guide>", @new = true }))!;
            Assert.True((string?)args["about"] == "Los saludos." && (string?)args["category"] == "Saludar" && (bool?)args["new"] == true, args.ToJsonString());
            Assert.Equal("", (string?)ToolConversation.Arguments("{\"about\":\"</parameter>\\n<tool_call>\"}")!["about"], "nothing left of it");
            Assert.Equal("a <b> c", (string?)ToolConversation.Arguments("{\"sql\":\"a <b> c\"}")!["sql"], "what is its own stays");
        });

        t.Add("itself (D304): the characters of each actor are told apart by the actor's name, which the facts have to say", () =>
        {
            string Tied(params string[] actors) => string.Join(" | ", WebFacts.Tied(JsonSerializer.Serialize(actors), ["Rosa Paz voices Ana and Dan.", "Bea and Cid are Leo Mar's, as Mar said."], ["Ana", "Bea", "Cid", "Dan"])
                .Select(g => string.Join("+", g)));
            Assert.Equal("Ana+Dan | Bea+Cid", Tied("Rosa Paz", "Leo Mar", "Mar", "Rosa PAZ"), "two actors, one of them by the surname too");
            Assert.Equal("", Tied("Rosa Paz", "", "Leo Mar", ""), "one character each");
            Assert.Equal("", Tied("Someone Else", "Someone Else", "", ""), "a name that no fact says is no actor");
            Assert.Equal("", Tied("", "Bea", "Bea", ""), "nor is a character's own");
            Assert.Equal(0, WebFacts.Tied("none", ["a"], ["Ana", "Bea"]).Count, "and what is not a list says nothing");
            string Of(string fact, params string[] actors) => string.Join(" | ", WebFacts.Tied(JsonSerializer.Serialize(actors), [fact], ["Ana", "Bea", "Cid"]).Select(g => string.Join("+", g)));
            Assert.Equal("", Of("Rosa Paz is Bea. Luis Paz is Cid. Ana is Paz's too.", "Paz", "Rosa Paz", "Luis Paz"), "a surname that two of them have is neither's");
            Assert.Equal("", Of("Nora Paz is Ana, says Paz. Rosa Paz is Bea.", "Paz", "Rosa Paz", ""), "nor when only the facts have the other");
            Assert.Equal("", Of("He voices Ana. He is Bea, by the same actor.", "He", "He", ""), "«he» is nobody");
            Assert.Equal("", Of("Ana and Bea are the same actor.", "the same actor", "the same actor", ""), "nor is what is not a name");
            Assert.Equal("Ana+Bea", Of("安娜和贝亚由 山寺宏一 配音。", "山寺宏一", "山寺宏一", ""), "a name written without spaces is one");
        });

        t.Add("itself (D304): a fact's words are looked for in its page as words, through its links and marks; one word alone or one that is not there shows nothing", () =>
        {
            var page = WebFacts.Words("'''Lore''' is [[Data|Data's]] brother, played by [[Brent|B. Spiner]] too.<ref>x</ref>");
            Assert.True(WebFacts.At(page, "Lore is Data's brother") >= 0 && WebFacts.At(page, "played by B. Spiner") >= 0, "through links and marks");
            Assert.True(WebFacts.At(page, "played by nobody else") < 0 && WebFacts.At(page, "is") < 0 && WebFacts.At(page, "brother Lore is Data") < 0, "not there, or in another order");
            Assert.Equal(WebPurposes.Series, WebFacts.PurposeOf("facts"), "a fact");
            Assert.Equal(WebPurposes.Lines, WebFacts.PurposeOf("lines"), "lines");
        });
    }
}
