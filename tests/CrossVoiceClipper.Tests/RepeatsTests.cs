using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using Line = CrossVoiceClipper.Tests.VoiceTests.Line;

namespace CrossVoiceClipper.Tests;

/// <summary>M7.4 (D270): the files that say what another says. The rule (<see cref="TextRepeats"/>) with right and wrong cases: the same episode, one inside
/// another, a recap, a different episode, a set phrase many files say, a file with too little said; Clipper's choice of which copy stays; and Fuentes with real
/// preparations: the comparison behind it, what it could not compare, and «Excluir del proyecto».</summary>
static class RepeatsTests
{
    /// <summary>Made-up lines: <paramref name="count"/> sentences of eight words from a large vocabulary, the same for the same seed.</summary>
    internal static List<string> Said(int seed, int count)
    {
        var random = new Random(seed);
        return [.. Enumerable.Range(0, count).Select(_ => string.Join(' ', Enumerable.Range(0, 8).Select(_ => "w" + random.Next(5000))) + ".")];
    }

    static ulong[] Runs(IEnumerable<string> lines) => TextRepeats.Runs(lines);

    static AssistantCardDto Run(ExtractionTests.Setup s, Guid conversation, AssistantCardDto card, AssistantRunRequest request)
    {
        s.Engine.RunAssistantCard(conversation, card.Id, request);
        AssistantCardDto? now = null;
        s.WaitUntil(() => (now = s.Engine.GetAssistantConversation(conversation).Turns.SelectMany(x => x.Blocks).Select(b => b.Card).First(c => c?.Id == card.Id)!).Steps
            .All(x => x.State is not (AssistantStepState.Running or AssistantStepState.Waiting)), "the card's steps");
        return now!;
    }

    static TextRepeats.Pair? PairOf(IReadOnlyList<TextRepeats.Pair> pairs, Guid a, Guid b) =>
        pairs.SingleOrDefault(p => p.Shorter == a && p.Longer == b || p.Shorter == b && p.Longer == a);

    public static void Register(TestRunner t)
    {
        t.Add("repeats (D270): words are compared without case, accents or punctuation, and a run goes on from one phrase into the next", () =>
        {
            Assert.True(TextRepeats.Words("¡Sí, señor! It's Mando's ship.").SequenceEqual(["si", "senor", "it", "s", "mando", "s", "ship"]), "words");
            Assert.Equal(0, TextRepeats.Runs(["one two three four"]).Length, "four words make no run");
            Assert.Equal(1, TextRepeats.Runs(["one two three", "four five"]).Length, "five words across two phrases make one");
            Assert.True(TextRepeats.Runs(["Uno, dos: tres cuatro cinco."]).SequenceEqual(TextRepeats.Runs(["uno dos TRES", "cuatro cinco"])), "the same run");
            Assert.Equal(5, TextRepeats.Runs(["a b c d e a b c d e"]).Length, "a run said twice counts once");
        });

        t.Add("repeats (D270): the same episode, one inside another, a recap and a different episode are told apart", () =>
        {
            var episode = Said(1, 300);
            var (a, copy, cut, shortFile, recap, other) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            // Another copy: one line in ten heard otherwise; one cut at both ends; a short with a sixth of it; a recap that repeats a fifth and goes on with its own.
            var heard = episode.Select((l, i) => i % 10 == 3 ? string.Join(' ', Said(100 + i, 1)) : l).ToList();
            var files = new List<(Guid, ulong[])>
            {
                (a, Runs(episode)), (copy, Runs(heard)), (cut, Runs(episode.Skip(30).Take(220))), (shortFile, Runs(episode.Skip(120).Take(50))),
                (recap, Runs(episode.Take(60).Concat(Said(2, 240)))), (other, Runs(Said(3, 300))),
            };
            var pairs = TextRepeats.Compare(files);
            Assert.True(PairOf(pairs, a, copy) is { Kind: TextRepeats.Kind.Same, Percent: >= 80 and < 100 }, $"another copy is the same: {PairOf(pairs, a, copy)}");
            Assert.True(PairOf(pairs, a, cut) is { Kind: TextRepeats.Kind.Same, Percent: 100 }, $"a copy cut at both ends is the same: {PairOf(pairs, a, cut)}");
            Assert.True(PairOf(pairs, shortFile, a) is { Kind: TextRepeats.Kind.Inside, Shorter: var s } && s == shortFile, "the short is inside the episode");
            Assert.True(PairOf(pairs, recap, a) is { Kind: TextRepeats.Kind.Parts, Percent: >= 15 and <= 25 }, $"a recap shares parts: {PairOf(pairs, recap, a)}");
            Assert.True(pairs.All(p => p.Shorter != other && p.Longer != other), "a different episode shares nothing worth saying");
            Assert.True(pairs.Zip(pairs.Skip(1)).All(p => p.First.Share >= p.Second.Share), "the most first");
            // The result does not depend on the order the files come in.
            var again = TextRepeats.Compare([.. Enumerable.Reverse(files)]);
            Assert.True(again.Select(p => (p.Shorter, p.Longer, p.Shared)).SequenceEqual(pairs.Select(p => (p.Shorter, p.Longer, p.Shared))), "the same pairs in any order");
        });

        t.Add("repeats (D270): what many files say counts for none, a file with too little said is not compared, and below a tenth nothing is listed", () =>
        {
            // Ten episodes that share an opening song of 60 words: the song counts for none.
            var song = Said(9, 8);
            var episodes = Enumerable.Range(0, 10).Select(i => (Guid.NewGuid(), Runs(song.Concat(Said(20 + i, 60))))).ToList();
            Assert.Equal(0, TextRepeats.Compare(episodes).Count, "an opening ten files say makes no pair");
            // The same song in only two of them makes them share a little: a tenth or more is listed as parts, less is not.
            var two = episodes.Take(2).ToList();
            Assert.True(TextRepeats.Compare(two).Single() is { Kind: TextRepeats.Kind.Parts }, "two files with a long song in common");
            var little = new List<(Guid, ulong[])> { (Guid.NewGuid(), Runs(Said(30, 100).Concat(Said(31, 5)))), (Guid.NewGuid(), Runs(Said(32, 100).Concat(Said(31, 5)))) };
            Assert.Equal(0, TextRepeats.Compare(little).Count, "five lines in common of a hundred are not listed");
            // A clip of four lines says too little to compare, whatever it shares.
            var episode = Said(40, 100);
            var clip = (Guid.NewGuid(), Runs(episode.Take(4)));
            Assert.True(clip.Item2.Length is > 0 and < TextRepeats.FewestRuns, "fewer runs than the least");
            Assert.Equal(0, TextRepeats.Compare([(Guid.NewGuid(), Runs(episode)), clip]).Count, "not compared");
            Assert.Equal(0, TextRepeats.Compare([]).Count, "no files, no pairs");
        });

        t.Add("repeats (D270): Clipper keeps one copy of an episode by my clips, then what is said, then Fuentes' order; a file inside another is left over", () =>
        {
            var (a, b, c, s, e, x) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            TextRepeats.Pair Same(Guid one, Guid two) => new(one, two, 900, 0.9, TextRepeats.Kind.Same);
            TextRepeats.Standing At(int order, int published = 0, int clips = 0, int runs = 2000, bool excluded = false) => new(excluded, published, clips, runs, order);
            // More published clips stays, whatever the rest.
            var d = TextRepeats.Decide([Same(a, b)], new Dictionary<Guid, TextRepeats.Standing> { [a] = At(0, published: 3, runs: 1000), [b] = At(1, published: 5) });
            Assert.True(d.LeftOver.Count == 1 && d.LeftOver[a] == b, "the one with more published clips stays");
            d = TextRepeats.Decide([Same(a, b)], new Dictionary<Guid, TextRepeats.Standing> { [a] = At(0, clips: 2), [b] = At(1, runs: 2500) });
            Assert.True(d.LeftOver[b] == a, "then the one with clips");
            d = TextRepeats.Decide([Same(a, b)], new Dictionary<Guid, TextRepeats.Standing> { [a] = At(0, runs: 1800), [b] = At(1, runs: 2000) });
            Assert.True(d.LeftOver[a] == b, "then the one that says more");
            d = TextRepeats.Decide([Same(a, b)], new Dictionary<Guid, TextRepeats.Standing> { [a] = At(1), [b] = At(0) });
            Assert.True(d.LeftOver[a] == b, "then the first in Fuentes");
            // Three copies: one stays, the other two point to it.
            d = TextRepeats.Decide([Same(a, b), Same(b, c)], new Dictionary<Guid, TextRepeats.Standing> { [a] = At(2), [b] = At(1), [c] = At(0, published: 1) });
            Assert.True(d.LeftOver.Count == 2 && d.LeftOver[a] == c && d.LeftOver[b] == c, "three copies, one kept");
            // Already excluded: never proposed, never kept in place of one that is not.
            d = TextRepeats.Decide([Same(a, b)], new Dictionary<Guid, TextRepeats.Standing> { [a] = At(0, published: 9, excluded: true), [b] = At(1) });
            Assert.Equal(0, d.LeftOver.Count, "a pair with one copy excluded is done");
            // A short inside an episode is left over while the episode stays; not when the episode is excluded; parts leave nothing.
            var inside = new TextRepeats.Pair(s, e, 300, 0.95, TextRepeats.Kind.Inside);
            var parts = new TextRepeats.Pair(x, e, 100, 0.3, TextRepeats.Kind.Parts);
            d = TextRepeats.Decide([inside, parts], new Dictionary<Guid, TextRepeats.Standing> { [s] = At(0, published: 10), [e] = At(1), [x] = At(2) });
            Assert.True(d.LeftOver.Count == 1 && d.LeftOver[s] == e, "the short is left over, the recap is not");
            d = TextRepeats.Decide([inside], new Dictionary<Guid, TextRepeats.Standing> { [s] = At(0), [e] = At(1, excluded: true) });
            Assert.Equal(0, d.LeftOver.Count, "nothing when the episode is excluded");
            // A short inside both copies of an episode goes with the copy that stays.
            d = TextRepeats.Decide([Same(a, b), new TextRepeats.Pair(s, a, 300, 0.9, TextRepeats.Kind.Inside), new TextRepeats.Pair(s, b, 300, 0.9, TextRepeats.Kind.Inside)],
                new Dictionary<Guid, TextRepeats.Standing> { [a] = At(0), [b] = At(1, published: 1), [s] = At(2) });
            Assert.True(d.LeftOver[a] == b && d.LeftOver[s] == b, "the copy and the short point to the copy kept");
            // Two copies of a short that is inside an episode: both go with the episode, never with a file that is itself left over.
            d = TextRepeats.Decide([Same(a, b), new TextRepeats.Pair(b, e, 300, 0.9, TextRepeats.Kind.Inside)],
                new Dictionary<Guid, TextRepeats.Standing> { [a] = At(0), [b] = At(1, published: 1), [e] = At(2, runs: 6000) });
            Assert.True(d.LeftOver.Count == 2 && d.LeftOver[a] == e && d.LeftOver[b] == e, "a chain ends at the file that stays");
        });

        t.Add("repeats (D270): Fuentes shows which files repeat another and how much, what could not be compared, and excluding the one left over", () =>
        {
            using var w = new VoiceTests.World();
            List<Line> Lines(IEnumerable<string> said) => [.. said.Select((text, i) => new Line(2 + i * 4, 5 + i * 4, text, "Mando"))];
            var episode = Said(50, 120);
            var scripts = new (string Name, List<string> Said)[]
            {
                ("S01E01", episode),
                // Another copy, one line in twelve heard otherwise.
                ("S01E01_copia", [.. episode.Select((l, i) => i % 12 == 5 ? string.Join(' ', Said(500 + i, 1)) : l)]),
                ("Escena", [.. episode.Skip(40).Take(25)]),
                // A recap of the first, then its own.
                ("S01E02", [.. episode.Take(20).Concat(Said(51, 100))]),
                ("S01E03", Said(52, 120)),
                ("Cancion", Said(53, 3)),
            };
            var season = Path.Combine(w.Originals, "Serie");
            Directory.CreateDirectory(season);
            foreach (var (name, said) in scripts)
            {
                w.Preparer.Scripts[name] = Lines(said);
                File.WriteAllText(Path.Combine(season, name + ".mkv"), AcquisitionTests.FakeMedia.Content(name, 600_000));
            }
            var source = w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [season], null)).Added.Single();
            w.WaitPrepared(6);
            var sources = w.WaitFor(s => s.Repeats is { Comparing: false, Compared: 5 }, "the comparison behind Fuentes");
            SourceItemDto Of(ProjectSourcesDto dto, string name) => dto.Sources.Single(x => x.Id == source).Items.Single(i => i.Name == name + ".mkv");
            var (ia, ib, iScene, iRecap, iOther, iSong) = (Of(sources, "S01E01"), Of(sources, "S01E01_copia"), Of(sources, "Escena"), Of(sources, "S01E02"), Of(sources, "S01E03"), Of(sources, "Cancion"));
            Assert.True(ia.Repeats is { } ra && ra[0] is { Kind: SourceRepeatKind.Same, Percent: >= 80 } && ra[0].ItemId == ib.Id && ra[0].SourceId == source, $"the copy: {ia.Repeats?.FirstOrDefault()}");
            Assert.True(iScene.Repeats is { } rs && rs.Any(r => r.Kind == SourceRepeatKind.Inside && r.ItemId == ia.Id), "the scene is inside the episode");
            Assert.True(ia.Repeats!.Any(r => r.Kind == SourceRepeatKind.Holds && r.ItemId == iScene.Id), "and the episode holds it");
            Assert.True(iRecap.Repeats is { } rr && rr.All(r => r.Kind == SourceRepeatKind.Parts), "the recap only shares parts");
            Assert.True(iOther.Repeats is null && iSong.Repeats is null, "a different episode and a song repeat nothing");
            // Clipper's choice: both copies have no clips and say as much, so the first in Fuentes stays; the scene goes with it.
            Assert.True(ia.LeftOverFor is null && ib.LeftOverFor == ia.Id && iScene.LeftOverFor == ia.Id && iRecap.LeftOverFor is null,
                $"left over: {ia.LeftOverFor} {ib.LeftOverFor} {iScene.LeftOverFor} {iRecap.LeftOverFor}");
            Assert.True(sources.Repeats is { Compared: 5, NotTranscribed: 0, LittleSaid: 1, Repeated: 3, LeftOver: 2, Languages.Count: 0 }, $"the summary: {sources.Repeats}");

            // «Excluir del proyecto» of the copy left over: still listed with what it repeats, no longer proposed.
            w.Engine.SetItemsExcluded(w.Project, source, new SourceItemsExcludeRequest([ib.Id], true));
            var after = w.WaitFor(s => s.Repeats is { Comparing: false, LeftOver: 1 }, "the copy no longer left over");
            Assert.True(Of(after, "S01E01_copia") is { Excluded: true, LeftOverFor: null, Repeats.Count: > 0 }, "the excluded copy still says what it repeats");
            Assert.True(Of(after, "S01E01").LeftOverFor is null && Of(after, "Escena").LeftOverFor == ia.Id, "the scene goes with the copy that stays");
            w.Engine.SetItemsExcluded(w.Project, source, new SourceItemsExcludeRequest([ib.Id], false));
            w.WaitFor(s => s.Repeats is { Comparing: false, LeftOver: 2 }, "included again, it is left over again");

            // A file not transcribed yet is said, and compared once it is.
            w.Preparer.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            w.Preparer.Scripts["Nuevo"] = Lines(episode);
            File.WriteAllText(Path.Combine(season, "Nuevo.mkv"), AcquisitionTests.FakeMedia.Content("Nuevo", 600_000));
            var waiting = w.WaitFor(s => s.Repeats is { NotTranscribed: 1 } && s.Sources.Single().Items.Count == 7, "a file not transcribed yet");
            Assert.True(Of(waiting, "Nuevo").Repeats is null, "nothing said of it yet");
            w.Preparer.Gate.SetResult();
            var compared = w.WaitFor(s => s.Repeats is { Comparing: false, NotTranscribed: 0, Compared: 6 }, "compared once transcribed", 30);
            Assert.True(Of(compared, "Nuevo").Repeats is { } rn && rn.Any(r => r.Kind == SourceRepeatKind.Same && r.ItemId == ia.Id), "the new file is the same as the episode");
        });

        t.Add("repeats (D270): a question or an order about repeated files is told by its words, and none of M8's requests is one", () =>
        {
            // Written before the first run, with the requests of the measurement that the first request's own topic and commands did not reach.
            string[] questions =
            [
                "mírame las fuentes y dime cuáles están repetidas", "¿tengo algún capítulo repetido?", "¿hay vídeos que sean el mismo episodio con otro nombre?", "¿alguna fuente está dos veces?",
                "¿qué archivos están duplicados?", "¿por qué S01E03 720p sale como repetido?", "¿hay episodios repetidos en la carpeta?", "¿tengo la misma película dos veces?",
                "¿cuántos archivos están repetidos?", "¿qué pasa si excluyo un archivo repetido?", "are any of my sources duplicates of each other?", "which files are the same episode twice?",
                "why is S01E03 720p marked as repeated?", "how many files are repeated?", "do I have the same episode in two qualities?", "are there duplicate episodes in this project?",
                "is any video repeated?",
            ];
            string[] orders =
            [
                "excluye los repetidos", "excluye los archivos repetidos", "deja fuera del proyecto los archivos que están repetidos, sin borrarlos", "excluye los capítulos duplicados",
                "excluye lo que sobra", "¿puedes excluir los repetidos?", "exclude the repeated files", "leave out the duplicate episodes", "exclude the duplicates",
                "take the repeated files out of the project",
            ];
            string[] after = ["exclúyelos", "exclude them", "vale, déjalos fuera", "sí, exclúyelos todos", "leave them out"];
            // Asking what excluding does is a question, and its card waits.
            string[] askExcluding =
            [
                "what happens if I exclude the repeated files?", "should I exclude the duplicates?", "how do I exclude duplicate episodes?", "¿puedo excluir los repetidos sin perder clips?",
                "¿debería excluir los capítulos repetidos?",
            ];
            string[] none =
            [
                "repite la extracción", "¿hay clips repetidos en la Biblioteca?", "duplica el proyecto", "duplicate this project", "¿cuánto espacio sobra en el disco?", "excluye el archivo S02E05",
                "excluye la categoría insult", "¿qué fuentes tengo?", "I pressed Extract twice and nothing happened", "pulsé Extraer dos veces y no pasa nada",
                "I duplicated the project, why has the copy no clips?", "¿por qué en el mismo capítulo hay frases sin personaje?", "¿hay personajes, voces o categorías repetidos?",
                "why are there repeated phrases in the Library?", "he duplicado el proyecto y la copia está vacía",
            ];
            // After the list, a few words that name something else, or say not to, are not the order.
            string[] notAfter = ["don't exclude them", "no, no los excluyas", "excluye la categoría insult", "exclude S02E05", "deja fuera la categoría insult"];
            foreach (var q in questions.Concat(askExcluding)) Assert.Equal(AssistantRepeatWords.Ask.Question, AssistantRepeatWords.Of(q), q);
            foreach (var o in orders) Assert.Equal(AssistantRepeatWords.Ask.Order, AssistantRepeatWords.Of(o), o);
            foreach (var a in after)
            {
                Assert.Equal(AssistantRepeatWords.Ask.Order, AssistantRepeatWords.Of(a, afterRepeats: true), a + ", after the list");
                Assert.Equal(AssistantRepeatWords.Ask.None, AssistantRepeatWords.Of(a), a + ", with nothing before");
            }
            foreach (var n in none) Assert.Equal(AssistantRepeatWords.Ask.None, AssistantRepeatWords.Of(n), n);
            foreach (var n in notAfter) Assert.Equal(AssistantRepeatWords.Ask.None, AssistantRepeatWords.Of(n, afterRepeats: true), n + ", after the list");
            // M8's requests, the measured and the ones used to write the instructions, are about other things.
            var requests = new[] { "requests.json", "requests-dev.json" }.SelectMany(f => System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "m8-assistant", f)))!["requests"]!.AsArray())
                .Select(r => (string)r!["text"]!).ToList();
            Assert.True(requests.Count >= 244, "M8's requests read");
            var taken = requests.Where(r => AssistantRepeatWords.Of(r) != AssistantRepeatWords.Ask.None).ToList();
            Assert.True(taken.Count == 0, "taken for repeated files: " + string.Join(" | ", taken));
        });

        t.Add("repeats (D270): the assistant answers with Clipper's list and a card of the files left over, which waits; an order excludes them, and «Deshacer» includes them again", () =>
        {
            var model = new AssistantTests.FakeAssistant();
            using var s = new ExtractionTests.Setup(assistant: new AssistantOptions { Model = model, Ability = "alone", Converses = true });
            s.English();
            var w = s.W;
            List<Line> Lines(IEnumerable<string> said) => [.. said.Select((text, i) => new Line(2 + i * 4, 5 + i * 4, text, "Mando"))];
            var episode = Said(60, 120);
            var other = Said(61, 120);
            var season = Path.Combine(w.Originals, "Serie");
            Directory.CreateDirectory(season);
            foreach (var (name, said) in new (string, List<string>)[] { ("S01E01", episode), ("S01E01_copia", [.. episode.Select((l, i) => i % 12 == 5 ? string.Join(' ', Said(600 + i, 1)) : l)]),
                         ("Escena", [.. episode.Skip(40).Take(25)]), ("S01E03", other) })
            {
                w.Preparer.Scripts[name] = Lines(said);
                File.WriteAllText(Path.Combine(season, name + ".mkv"), AcquisitionTests.FakeMedia.Content(name, 600_000));
            }
            var folder = s.Engine.AddSources(s.Project, new SourceAddRequest(SourceKind.Folder, [season], null)).Added.Single();
            // D271: a file added on its own, the same as S01E03, is the one left over, and it can be excluded too.
            var single = w.AddFile("Especial", Lines(other));
            w.WaitPrepared(5);
            w.WaitFor(x => x.Repeats is { Comparing: false, LeftOver: 3 }, "the comparison");
            Guid Id(string name) => w.Sources().Sources.SelectMany(x => x.Items).Single(i => i.Name == name + ".mkv").Id;
            bool Excluded(string name) => w.Sources().Sources.SelectMany(x => x.Items).Single(i => i.Name == name + ".mkv").Excluded;
            var conversation = Guid.NewGuid();
            AssistantTurnDto Ask(string question)
            {
                s.Engine.AskAssistant(conversation, new AssistantAskRequest(question, s.Project, AssistantPages.Sources));
                AssistantTurnDto? turn = null;
                s.WaitUntil(() => (turn = s.Engine.GetAssistantConversation(conversation).Turns[^1]).State is AssistantTurnState.Done or AssistantTurnState.Failed, "the answer");
                return turn!;
            }

            // A question, with «Revisión automática»: the first request chose «sources», Clipper answers from its comparison and its card waits.
            s.Engine.SetAssistantMode(AssistantModes.Auto);
            model.Answer = (_, _) => "ASKED: repeated sources\nABOUT sources\nThere are repeated files.";
            var asked = Ask("look at my sources and tell me which are repeated");
            Assert.True(asked.State == AssistantTurnState.Done && asked.Blocks.All(b => b.Figures is null),
                $"the card lists the files, so no figures: {asked.State} {asked.ErrorReason}, {string.Join(", ", asked.Blocks.Select(b => b.Figures is not null ? "figures" : b.Card is not null ? "card" : b.Text?.Key ?? b.Note?.Key ?? "words"))}");
            var card = asked.Blocks.Single(b => b.Card is not null).Card!;
            var step = card.Steps.Single();
            Assert.True(card.Open && step.State == AssistantStepState.Waiting && step.Action == AssistantVerbs.ExcludeRepeats, "the card waits for my press, whatever the permission");
            Assert.True(step.Files is { Count: 3 } files && files.Select(f => f.Name).SequenceEqual(["Escena.mkv", "S01E01_copia.mkv", "Especial.mkv"])
                && files[0].Note.Key == "Assistant.Do.ExcludeRepeats.Inside" && files[1].Note.Key == "Assistant.Do.ExcludeRepeats.Same", $"the files left over, in Fuentes' order: {string.Join(", ", step.Files?.Select(f => f.Name) ?? [])}");
            Assert.True(asked.Blocks.Any(b => b.Note?.Key == "Assistant.Repeats.Dubbing"), "and that another dubbing is not found");
            var told = string.Join("\n", model.Talked[^1].Messages.Select(m => m.Content));
            Assert.True(told.Contains("is the same episode as", StringComparison.Ordinal) && told.Contains("Clipper would leave out", StringComparison.Ordinal), "the answer is told Clipper's list");

            // Pressed with the scene unmarked: the other two are excluded, the file of its own among them; «Deshacer» includes them again.
            var ended = Run(s, conversation, card, new AssistantRunRequest([new AssistantMarkDto(step.Id, Files: [Id("S01E01_copia"), Id("Especial")])]));
            Assert.True(ended.Steps.Single().State == AssistantStepState.Done && Excluded("S01E01_copia") && Excluded("Especial") && !Excluded("Escena"), "the marked ones excluded");
            s.Engine.UndoAssistantStepAsync(conversation, step.Id).GetAwaiter().GetResult();
            Assert.True(!Excluded("S01E01_copia") && !Excluded("Especial"), "«Deshacer» includes them again");

            // An order, with «Revisión automática»: Clipper's card goes by itself, without the model.
            var calls = model.Asked.Count;
            var ordered = Ask("excluye los repetidos");
            var alone = ordered.Blocks.Single(b => b.Card is not null).Card!;
            s.WaitUntil(() => s.Engine.GetAssistantConversation(conversation).Turns[^1].Blocks.Single(b => b.Card is not null).Card!.Steps.Single().State == AssistantStepState.Done, "done by itself");
            Assert.True(model.Asked.Count == calls && Excluded("S01E01_copia") && Excluded("Escena") && Excluded("Especial"), "excluded by Clipper, the model not asked");
            Assert.True(ordered.Language == Languages.Spanish, "answered in the order's language");
            s.Engine.UndoAssistantStepAsync(conversation, alone.Steps.Single().Id).GetAwaiter().GetResult();

            // «Preguntar cada vez»: «exclúyelos» after the list means them, and waits on its card.
            s.Engine.SetAssistantMode(AssistantModes.Ask);
            Ask("which files are repeated?");
            var after = Ask("exclúyelos");
            Assert.True(after.Blocks.Single(b => b.Card is not null).Card!.Steps.Single() is { State: AssistantStepState.Waiting, Files.Count: 3 }, "after the list, «exclúyelos» is the card");
            // With every copy left over excluded, there is nothing left to exclude, and Clipper says so.
            foreach (var name in new[] { "S01E01_copia", "Escena" }) s.Engine.SetItemsExcluded(s.Project, folder, new SourceItemsExcludeRequest([Id(name)], true));
            s.Engine.SetItemsExcluded(s.Project, single, new SourceItemsExcludeRequest([Id("Especial")], true));
            w.WaitFor(x => x.Repeats is { Comparing: false, LeftOver: 0 }, "nothing left over");
            var nothing = Ask("exclude the repeated files");
            Assert.True(nothing.Blocks.Any(b => b.Text?.Key == "Assistant.Refuse.NoRepeats") && nothing.Blocks.All(b => b.Card is null), "nothing left over is said");
        });
    }
}
