using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using Line = CrossVoiceClipper.Tests.VoiceTests.Line;

namespace CrossVoiceClipper.Tests;

/// <summary>D298: the assistant takes single files out of a project, or excludes them, by name or by a rule about their names. What a rule takes and what it does not; the
/// deletion card with each file's clips and the copy that stays; that it never goes by itself; and that a file taken out does not come back from its folder.</summary>
static class AssistantFilesTests
{
    static string[] Take(string rule, string words, params string[] names) => Take([(rule, words)], names);
    static string[] Take((string Rule, string Words)[] rules, params string[] names) => [.. AssistantFileRules.Of(rules, [.. names.Select(n => (n, n))]).Files];

    static void Same(string[] expected, string[] got, string what) => Assert.Equal(string.Join(" | ", expected), string.Join(" | ", got), what);

    public static void Register(TestRunner t)
    {
        t.Add("assistant files (D298): a rule takes the files it says and no other, and a turned one with a wrong word takes none", () =>
        {
            string[] names = ["[TMP] Uno.mkv", "[TMP] Dos.mkv", "Tres [TMP].mkv", "Cuatro.mp4", "Tmpanos.mkv", "Águila 1.mkv", "Águila 10.mkv"];
            string[] Of(string rule, string words) => Take(rule, words, names);
            Same(["[TMP] Uno.mkv", "[TMP] Dos.mkv"], Of("starting with", "[TMP]"), "with its signs, just so: not the one that ends with it, nor one that starts with its letters");
            Same(["[TMP] Uno.mkv", "[TMP] Dos.mkv", "Tmpanos.mkv"], Of("starting with", "tmp"), "without signs, capitals and signs do not count");
            Same(["Tres [TMP].mkv"], Of("ending with", "[tmp]"), "the end, before the extension");
            Same(["Cuatro.mp4"], Of("ending with", ".mp4"), "or the extension itself");
            Same(["[TMP] Uno.mkv", "[TMP] Dos.mkv", "Tres [TMP].mkv"], Of("containing", "[TMP]"), "anywhere");
            Same(["Águila 1.mkv", "Águila 10.mkv"], Of("starting with", "aguila"), "accents do not count");
            Same(["Tres [TMP].mkv", "Cuatro.mp4", "Tmpanos.mkv", "Águila 1.mkv", "Águila 10.mkv"], Of("not starting with", "[TMP]"), "all but those");
            Same([], Of("not starting with", "[TPM]"), "a word written wrong does not take every file");
            Same([], Of("starting with", "  "), "no words, no files");
            Same([], Of("containing", "Cinco"), "none");
            Same(["Cuatro.mp4"], Of("named", "cuatro"), "a name without its extension");
            Same(["Águila 1.mkv"], Of("named", "aguila 1"), "the whole name before one that starts like it");
            Assert.True(AssistantFileRules.Of([("named", "aguila")], [.. names.Select(n => (n, n))]) is { Files.Count: 0, Found: [AssistantFileRules.Outcome.Several] }, "a name that two could be is not chosen");
            Same(["ep.mkv", "ep.mkv"], Take("named", "ep", "ep.mkv", "ep.mkv", "ep 2.mkv"), "the same name in two folders is both");
            Same(["第1話.mkv"], Take("starting with", "第1", "第1話.mkv", "予告 第1.mkv"), "a script without spaces");
        });

        t.Add("assistant files (D298): the extension, a sign or a name that only looks like it never bring a file in, and «all but these and those» leaves both out", () =>
        {
            string[] names = ["Ep 1.mkv", "Ep 3.mkv", "Ep 4.mp4", "Ep 5.mkv", "Ep 10.mkv", "Mod v1.2 gameplay"];
            Same(["Ep 4.mp4"], Take("ending with", "4", names), "not every .mp4");
            Same([], Take("containing", "mk", names), "nor by a piece of the extension");
            Same(["Ep 4.mp4"], Take("ending with", "mp4", names), "but by the extension itself");
            Same(["Ep 4.mp4"], Take("containing", "4.mp4", names), "or with the end of its name");
            Same([], Take("ending with", "v1", names), "a link's title is not cut at its dot");
            Same([], Take("containing", "(1)", names), "a sign asked for is never left aside");
            Same([], Take("not containing", "(1)", names), "nor turned round");
            Same([], Take("starting with", "[E]", names), "nor at the start");
            Same(["C++ clases.mkv"], Take("starting with", "C++", "C++ clases.mkv", "C# clases.mkv"), "C++ is not C#");
            Same(["[Año] Uno.mkv"], Take("starting with", "[ano]", "[Año] Uno.mkv", "Ano.mkv"), "an accent or a capital beside a sign does not count");
            Same(["Ep 1.mkv", "Ep 4.mp4", "Ep 10.mkv"], Take([("not containing", "3"), ("not containing", "5"), ("not containing", "Mod")], names), "all but these and those");
            Same(["Ep 1.mkv"], Take([("starting with", "Ep 1"), ("not containing", "10")], names), "these but for those");
            Same([], Take([("not containing", "3"), ("not containing", "Cinco")], names), "one of them written wrong: none, not all but the other");
            Same(["Ep 3.mkv", "Ep 5.mkv"], Take([("named", "Ep 3"), ("named", "Ep 5")], names), "two names");
            Same([], Take("named", "Ep 1", "Ep 10.mkv", "Ep 3.mkv"), "«Ep 1» is not «Ep 10»");
            Same(["Ep 1.mkv"], Take("named", "Ep 1.mkv", "Ep 1.mkv", "Ep-1.mkv", "Ep_1.mkv"), "the very name before one that only differs in a sign");
            Same([], Take("named", "Ep+1", "Ep 1.mkv", "Ep-1.mkv"), "and between two that do, none");
        });

        t.Add("assistant files (D298): the model's lines are read back, several of the same order are one, and the table offers no list of files to write", () =>
        {
            foreach (var line in new[] { "remove files starting with \"[TMP]\"", "remove files named \"Uno.mkv\"", "exclude files not ending with \"720p\"", "include files containing \"extra\"" })
            {
                var command = AssistantLanguage.ReadCommand(line) ?? throw new Exception($"«{line}» was not read");
                Assert.Equal(line, AssistantLanguage.Write(command), "written back");
            }
            var also = AssistantLanguage.ReadCommand("remove files named \"a\"")! with { Also = [AssistantLanguage.ReadCommand("remove files named \"b\"")!] };
            Assert.Equal("remove files named \"a\"; remove files named \"b\"", AssistantLanguage.Write(also), "both told to the next question");
            Assert.True(AssistantVerbs.Deletes.Contains(AssistantVerbs.FilesRemove) && !AssistantVerbs.Undoable.Contains(AssistantVerbs.FilesRemove) && !AssistantVerbs.Undoable.Contains(AssistantVerbs.FilesExclude), "neither goes by itself");
        });

        t.Add("assistant files (D298): taking files out by a rule waits on its card, which says what is lost and which copy stays, and they do not come back from the folder", () =>
        {
            var model = new AssistantTests.FakeAssistant();
            using var s = new ExtractionTests.Setup(assistant: new AssistantOptions { Model = model, Ability = "alone", Converses = true });
            s.English();
            var w = s.W;
            List<Line> Lines(IEnumerable<string> said) => [.. said.Select((text, i) => new Line(2 + i * 4, 5 + i * 4, text, "Mando"))];
            // One file with clips, added on its own.
            w.Preparer.Scripts["suelto"] = ExtractionTests.MandoLines();
            var path = Path.Combine(w.Originals, "[TMP] Suelto.mkv");
            File.WriteAllText(path, AcquisitionTests.FakeMedia.Content("suelto", 600_000));
            s.Engine.AddSources(s.Project, new SourceAddRequest(SourceKind.File, [path], null));
            w.WaitPrepared(1);
            var alone = w.Sources().Sources.Single().Id;
            var mando = s.Engine.AddVoice(s.Project, new VoiceCreateRequest("Mando")).Id;
            s.Engine.AnswerSource(s.Project, w.Item(alone).Id, new SourceAnswerRequest(mando, null));
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var one = RepeatsTests.Said(70, 120);
            var season = Path.Combine(w.Originals, "Serie");
            Directory.CreateDirectory(season);
            void Put(string name, IEnumerable<string> said, string audio = "")
            {
                var id = name.Replace(' ', '_') + audio;
                w.Preparer.Scripts[id] = Lines(said);
                File.WriteAllText(Path.Combine(season, name + ".mkv"), AcquisitionTests.FakeMedia.Content(id, 600_000));
            }
            Put("[TMP] Uno", one);
            Put("[TMP] Dos", RepeatsTests.Said(71, 120));
            Put("[TMP] Cancion", RepeatsTests.Said(72, 3));
            Put("Uno bueno", one.Select((l, i) => i % 12 == 5 ? RepeatsTests.Said(700 + i, 1)[0] : l));
            Put("Tres [TMP]", RepeatsTests.Said(73, 120));
            s.Engine.AddSources(s.Project, new SourceAddRequest(SourceKind.Folder, [season], null));
            w.WaitPrepared(6);
            w.WaitFor(x => x.Repeats is { Comparing: false, Compared: >= 4 }, "the comparison");
            List<SourceItemDto> Items() => [.. w.Sources().Sources.SelectMany(x => x.Items)];
            Guid Id(string name) => Items().Single(i => i.Name == name + ".mkv").Id;
            bool There(string name) => Items().Any(i => i.Name == name + ".mkv");
            // Two composed phrases: one with a piece of a file of the folder, which goes with it, and one of the file added on its own, which stays (D235).
            var phrases = ProjectStore.ReadVoices(w.ProjectFolder).Phrases;
            void Compose(string id, string from)
            {
                var p = phrases.First(x => x.ItemId == Id(from));
                Directory.CreateDirectory(Path.Combine(w.ProjectFolder, "composed"));
                File.WriteAllText(Path.Combine(w.ProjectFolder, "composed", id + ".wav"), "RIFF");
                ProjectStore.SaveComposed(w.ProjectFolder, new ComposedRecord(id, mando, null, p.Text, id, null, null, ClipState.Published, ComposedOrigin.Typed, "", false, "composed/" + id + ".wav", "sha", 2000,
                    [new ComposedPieceRecord(p.ItemId, p.StartMs, p.EndMs, p.Text, p.Text.ToLowerInvariant(), p.Id, p.Text, from + ".mkv", "", "")], true, DateTimeOffset.UtcNow));
            }
            Compose("k0000000000000000001", "[TMP] Uno");
            Compose("k0000000000000000002", "[TMP] Suelto");
            var conversation = Guid.NewGuid();
            AssistantTurnDto Ask(string question, params string[] commands)
            {
                model.Answer = (_, _) => "ASKED: x\nDO\n" + string.Join("\n", commands);
                s.WaitUntil(() =>
                {
                    try { s.Engine.AskAssistant(conversation, new AssistantAskRequest(question, s.Project, AssistantPages.Sources)); return true; }
                    catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantNotReady && ex.Args.GetValueOrDefault("reason") == "busy") { return false; }
                }, "the question taken");
                AssistantTurnDto? turn = null;
                s.WaitUntil(() => (turn = s.Engine.GetAssistantConversation(conversation).Turns[^1]).State is AssistantTurnState.Done or AssistantTurnState.Failed, "the answer");
                return turn!;
            }
            AssistantCardDto Card(AssistantTurnDto turn) => turn.Blocks.SingleOrDefault(b => b.Card is not null)?.Card
                ?? throw new Exception("no card: " + string.Join(", ", turn.Blocks.Select(b => b.Text?.Key ?? "other")));
            string Refusal(AssistantTurnDto turn) => turn.Blocks.All(b => b.Card is null) ? turn.Blocks.First(b => b.Text is not null).Text!.Key : "a card";
            AssistantCardDto Run(AssistantCardDto card, params string[] left)
            {
                var step = card.Steps.Single();
                s.Engine.RunAssistantCard(conversation, card.Id, new AssistantRunRequest([new AssistantMarkDto(step.Id, Files: [.. left.Select(Id)])]));
                AssistantCardDto? now = null;
                s.WaitUntil(() => (now = s.Engine.GetAssistantConversation(conversation).Turns.SelectMany(x => x.Blocks).Select(b => b.Card).First(c => c?.Id == card.Id)!).Steps
                    .All(x => x.State is not (AssistantStepState.Running or AssistantStepState.Waiting)), "the card's steps");
                return now!;
            }

            // With «Revisión automática» too, taking out waits.
            s.Engine.SetAssistantMode(AssistantModes.Auto);
            var card = Card(Ask("borra las fuentes que empiecen por [TMP] y sus clips", "remove files starting with \"[TMP]\""));
            var step = card.Steps.Single();
            Assert.True(card is { Open: true, Deletes: true } && step.State == AssistantStepState.Waiting && step.Action == AssistantVerbs.FilesRemove, "a deletion card that waits");
            Assert.Equal("[TMP] Suelto.mkv, [TMP] Cancion.mkv, [TMP] Dos.mkv, [TMP] Uno.mkv", string.Join(", ", step.Files!.Select(f => f.Name).Order(StringComparer.Ordinal).OrderBy(n => n != "[TMP] Suelto.mkv")), "the files that start with it, and not the one that ends with it");
            AssistantTextDto Note(string name) => step.Files!.Single(f => f.Name == name + ".mkv").Note;
            Assert.True(Note("[TMP] Uno") is { Key: "Assistant.Do.FilesRemove.Same" } copy && copy.Values!["name"].Text == "Uno bueno.mkv" && int.Parse(copy.Values["percent"].Text) >= 80, "the copy that stays, by its name");
            Assert.True(Note("[TMP] Dos").Key == "Assistant.Do.FilesRemove.None", "one without another copy");
            Assert.True(Note("[TMP] Cancion").Key == "Assistant.Do.FilesRemove.Unknown", "one that could not be compared is not known, not the only one: " + Note("[TMP] Cancion").Key);
            var clips = s.Engine.GetItemsImpact(s.Project, Items().Any() ? w.Sources().Sources.Single(x => x.Kind == SourceKind.Folder).Id : alone, new SourceItemsRequest([Id("[TMP] Uno")]));
            Assert.True(int.Parse(Note("[TMP] Suelto").Values!["clips"].Text) > 0 && clips.Clips == 0 && Note("[TMP] Uno").Values!["clips"].Text == "0", "each with its own clips");
            var holds = step.Details.Single(d => d.Key == "Assistant.Do.SourceDelete.Holds").Values!;
            Assert.True(holds["files"].Text == "4" && holds["clips"].Text == Note("[TMP] Suelto").Values!["clips"].Text && holds["published"].Text == Note("[TMP] Suelto").Values!["published"].Text, "what goes with them, in all");
            Assert.True(step.Details.Any(d => d.Key == "Assistant.Files.Starts") && step.Details.Any(d => d.Key.StartsWith("Assistant.Do.FilesRemove.Alone", StringComparison.Ordinal))
                && step.Details.Any(d => d.Key.StartsWith("Assistant.Do.FilesRemove.NotKnown", StringComparison.Ordinal)) && step.Details[^1].Key == "Assistant.Can.Not", "the rule, how many have no copy, and that it cannot be undone");

            Assert.Equal("1", step.Details.Single(d => d.Key == "Assistant.Do.FilesRemove.Composed").Values!["count"].Text, "the composed phrase that goes, and not the one that stays");

            // One unmarked stays; the file added on its own goes with its source, the others with what they hold.
            var ended = Run(card, "[TMP] Uno", "[TMP] Cancion", "[TMP] Suelto").Steps.Single();
            Assert.True(ended is { State: AssistantStepState.Done, CanUndo: false } && ended.Title.Key == "Assistant.Do.FilesRemove.Done", $"done: {ended.State} {ended.Error} {ended.Title.Key}");
            Assert.True(!There("[TMP] Uno") && !There("[TMP] Cancion") && !There("[TMP] Suelto") && There("[TMP] Dos") && There("Uno bueno") && There("Tres [TMP]"), "only the marked ones went");
            Assert.True(w.Sources().Sources.All(x => x.Id != alone) && File.Exists(Path.Combine(season, "[TMP] Uno.mkv")), "its source too; the originals are not touched");

            Assert.Equal("k0000000000000000002", string.Join(", ", ProjectStore.ReadComposed(w.ProjectFolder).Select(c => c.Id)), "the composed phrases are as the card said");

            // The folder is looked at again (a new file comes in), and the ones taken out do not come back.
            Put("Nuevo", RepeatsTests.Said(74, 120));
            s.WaitUntil(() => There("Nuevo"), "the folder looked at again", 30);
            Assert.True(!There("[TMP] Uno") && !There("[TMP] Cancion"), "they do not come back from the folder");

            // Excluding by a rule waits on its card too with «Revisión automática»: the model says which, and can say others; and it can be included again in words.
            w.WaitPrepared(4);
            var excluded = Card(Ask("excluye los que acaben en [TMP]", "exclude files ending with \"[TMP]\""));
            Assert.True(excluded is { Open: true, Deletes: false } && excluded.Steps.Single().State == AssistantStepState.Waiting && Items().All(i => !i.Excluded), "it waits");
            Assert.True(Run(excluded, "Tres [TMP]").Steps.Single().CanUndo && Items().Single(i => i.Name == "Tres [TMP].mkv").Excluded, "excluded when it is pressed, and it can be undone");
            Assert.True(!Items().Single(i => i.Name == "[TMP] Dos.mkv").Excluded, "not the one that starts with it");
            Assert.Equal("Assistant.Refuse.Files.Excluded", Refusal(Ask("excluye los que acaben en [TMP]", "exclude files ending with \"[TMP]\"")), "already excluded");
            Run(Card(Ask("vuelve a incluirlos", "include files ending with \"[TMP]\"")), "Tres [TMP]");
            s.WaitUntil(() => Items().All(i => !i.Excluded), "included again");
            Assert.Equal("Assistant.Refuse.Files.Included", Refusal(Ask("inclúyelos", "include files ending with \"[TMP]\"")), "none of them is excluded");

            // What finds nothing says so, and takes nothing in its place.
            Assert.Equal("Assistant.Refuse.Files.Starts", Refusal(Ask("borra los que empiecen por [ZZZ]", "remove files starting with \"[ZZZ]\"")), "a rule that finds nothing");
            Assert.Equal("Assistant.Refuse.Files.Starts", Refusal(Ask("deja solo los que empiecen por [ZZZ]", "remove files not starting with \"[ZZZ]\"")), "nor every file, turned round");
            Assert.Equal("Assistant.Refuse.Files.All", Refusal(Ask("quita los que no lleven mkv", "remove files not containing \"mkv\"")), "all of them are so");
            Assert.Equal("Assistant.Refuse.NotFound.File", Refusal(Ask("quita Cinco", "remove files named \"Cinco\"")), "a name that is not there");

            // A whole folder is its own card, also said as a file, and a file said as a source is the file's.
            Assert.True(Card(Ask("quita la carpeta Serie", "remove files named \"Serie\"")).Steps.Single().Action == AssistantVerbs.SourceDelete, "the folder");
            Assert.True(Card(Ask("quita la fuente Uno bueno", "remove source ?\"Uno bueno.mkv\"")).Steps.Single() is { Action: AssistantVerbs.FilesRemove, Files: [{ Name: "Uno bueno.mkv" }] }, "a file of it");
            // Two lines are one card; the copy that goes too is said.
            Put("Uno otra vez", one);
            s.WaitUntil(() => There("Uno otra vez"), "another copy", 30);
            w.WaitPrepared(5);
            w.WaitFor(x => x.Repeats is { Comparing: false, NotTranscribed: 0, Compared: 5 }, "compared again", 30);
            var both = Card(Ask("quita los dos de Uno", "remove files named \"Uno bueno.mkv\"", "remove files named \"Uno otra vez.mkv\"")).Steps.Single();
            Assert.True(both.Files is { Count: 2 } && both.Files.All(f => f.Note.Key == "Assistant.Do.FilesRemove.Leaves"), "one card, and each one's copy goes with it: " + string.Join(", ", both.Files?.Select(f => f.Note.Key) ?? []));

            // The copy that was to stay is excluded meanwhile: the card is no longer so, and does nothing.
            var before = Card(Ask("quita Uno otra vez", "remove files named \"Uno otra vez\""));
            Assert.True(before.Steps.Single().Files!.Single().Note.Key == "Assistant.Do.FilesRemove.Same", "its copy stays");
            var folder = w.Sources().Sources.Single(x => x.Kind == SourceKind.Folder).Id;
            s.Engine.SetItemsExcluded(s.Project, folder, new SourceItemsExcludeRequest([Id("Uno bueno")], true));
            Assert.True(Run(before, "Uno otra vez").Steps.Single().State == AssistantStepState.Changed && There("Uno otra vez"), "nothing was done");
            Assert.True(Card(Ask("quita Uno otra vez", "remove files named \"Uno otra vez\"")).Steps.Single().Files!.Single().Note.Key == "Assistant.Do.FilesRemove.Excluded", "and now it says that its copy is excluded");

            // While a file is not transcribed, any other could have its copy there: it is not known, never that there is none.
            string One(string question, string command) => Card(Ask(question, command)).Steps.Single().Files!.Single() is var f ? f.Name + ": " + f.Note.Key : "";
            Assert.Equal("[TMP] Dos.mkv: Assistant.Do.FilesRemove.None", One("quita [TMP] Dos", "remove files named \"[TMP] Dos\""), "all transcribed: no copy");
            w.Preparer.Fail["Sin_voz"] = 1000;
            Put("Sin voz", RepeatsTests.Said(75, 120));
            s.WaitUntil(() => There("Sin voz"), "one that cannot be transcribed", 30);
            Assert.Equal("[TMP] Dos.mkv: Assistant.Do.FilesRemove.Unknown", One("quita [TMP] Dos", "remove files named \"[TMP] Dos\""), "one is not transcribed: not known");

            // Another folder with a file of the same name: each one with its folder.
            season = Path.Combine(w.Originals, "Otra");
            Directory.CreateDirectory(season);
            Put("[TMP] Dos", RepeatsTests.Said(76, 120), "_otra");
            s.Engine.AddSources(s.Project, new SourceAddRequest(SourceKind.Folder, [season], null));
            s.WaitUntil(() => Items().Count(i => i.Name == "[TMP] Dos.mkv") == 2, "the other folder", 30);
            var twice = Card(Ask("quita [TMP] Dos", "remove files named \"[TMP] Dos\"")).Steps.Single();
            Assert.Equal("[TMP] Dos.mkv · Serie, [TMP] Dos.mkv · Otra", string.Join(", ", twice.Files!.Select(f => f.Name)), "each one with its folder");
        });

        t.Add("assistant files (D298): an id of what it looked at is never shown in an answer", () =>
        {
            const string id = "9a8bc3de-1111-4222-8333-444455556666";
            var seen = AssistantTables.Ids("id | name\n" + id + " | Uno.mkv").ToHashSet();
            string Of(string answer) => AssistantTables.WithoutIds(answer, seen);
            Assert.Equal("Está en la fuente Uno.mkv.", Of("Está en la fuente Uno.mkv (con id 9a8bc3de…)."), "in brackets");
            Assert.Equal("La fuente Uno.mkv tiene 3 clips.", Of("La fuente Uno.mkv con id `" + id + "` tiene 3 clips."), "in the middle, whole");
            Assert.Equal("The file Uno.mkv is there.", Of("The file Uno.mkv (id: 9a8bc3de) is there."), "in English");
            Assert.Equal("El archivo deadbeef01.mkv y el 12345678.", Of("El archivo deadbeef01.mkv y el 12345678."), "a name or a figure is not an id");
            Assert.Equal("Son dos (Uno.mkv) y Dos.mkv.", Of("Son dos (Uno.mkv, id 9a8bc3de…) y Dos.mkv."), "a name in the same brackets stays");
            Assert.Equal("Uno:\nUno.mkv", Of("Uno:\n9a8bc3de Uno.mkv").Replace("\n ", "\n", StringComparison.Ordinal), "a line stays a line");
            Assert.Equal("Die Datei Uno.mkv ist da.", Of("Die Datei Uno.mkv mit der ID 9a8bc3de ist da."), "in another language");
            Assert.True(!AssistantTables.Ids("name\n" + id + ".mkv | 3").Any() && Of("El archivo " + id + ".mkv.") == "El archivo " + id + ".mkv.", "a file named with one keeps its name");
        });
    }
}
