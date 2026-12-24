using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using Line = CrossVoiceClipper.Tests.VoiceTests.Line;

namespace CrossVoiceClipper.Tests;

/// <summary>D298, after its measurement: an order about files that the first request understood in its own line and then wrote wrong is read from that line, or asked again for the files alone; «exclúyelo»
/// is about the files found before it; «keep only these» never takes one of them; and no sentence denies what the assistant does.</summary>
static class AssistantFileWordsTests
{
    static readonly string[] Names = ["Faro 01.mkv", "Faro 02.mkv", "Faro 03.mkv", "[OLD] Faro 01.mkv", "[OLD] Faro 02.mkv", "Faro 04 [OLD].mkv", "Ensayo general.mkv", "TMP_ruido.mkv", "Entrevista Luis 720p.mkv", "Entrevista Nora 720p.mkv"];

    static string Read(string asked, string message) => AssistantFileWords.Read(asked, message, Names) is { } command ? AssistantLanguage.Write(command) : "";

    /// <summary>A project with a folder «Serie», another «Entrevistas», and the model answering what each question says.</summary>
    sealed class Files : IDisposable
    {
        public readonly AssistantTests.Talk A = new(extracted: false);
        /// <summary>The project that is open, when it is not the one with the files.</summary>
        public Guid? Elsewhere;

        public Files(string mode = AssistantModes.Ask)
        {
            foreach (var (folder, names) in new[] { ("Serie", Names[..^2]), ("Entrevistas", Names[^2..]) })
            {
                var path = Path.Combine(A.S.W.Originals, folder);
                Directory.CreateDirectory(path);
                foreach (var name in names)
                {
                    var id = name.Replace(' ', '_');
                    A.S.W.Preparer.Scripts[id] = [new Line(2, 5, "Hello there.", "Mando")];
                    File.WriteAllText(Path.Combine(path, name), AcquisitionTests.FakeMedia.Content(id, 600_000));
                }
                A.Engine.AddSources(A.Project, new SourceAddRequest(SourceKind.Folder, [path], null));
            }
            A.S.W.WaitPrepared(Names.Length);
            // The request for the files alone is not to be made unless a test says what it answers.
            A.Model.Fills = form => throw new InvalidOperationException("asked again: " + form.Kind);
            if (mode != AssistantModes.Ask) A.Engine.SetAssistantMode(mode);
        }

        public AssistantTurnDto Ask(string question, string asked, string reply)
        {
            A.Model.Answer = (_, _) => $"ASKED: {asked}\n{reply}";
            A.S.WaitUntil(() =>
            {
                try { A.Engine.AskAssistant(A.Id, new AssistantAskRequest(question, Elsewhere ?? A.Project, AssistantPages.Sources)); return true; }
                catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantNotReady && ex.Args.GetValueOrDefault("reason") == "busy") { return false; }
            }, "the question taken");
            return A.Wait();
        }

        /// <summary>The card of an order: what it does and with which files; or, with no card, the keys of what was said.</summary>
        public string Order(string question, string asked, string reply)
        {
            var turn = Ask(question, asked, reply);
            return turn.Blocks.SingleOrDefault(b => b.Card is not null)?.Card is { } card
                ? string.Join(" + ", card.Steps.Select(s => $"{s.Action}{(s.State == AssistantStepState.Waiting ? "" : " " + s.State)}: {string.Join(", ", (s.Files ?? []).Select(f => f.Name.Split(" · ")[0]).Order(StringComparer.Ordinal))}"))
                    + string.Concat(turn.Blocks.Where(b => b.Text is { Key: not "Assistant.Say.Delete" }).Select(b => " (" + b.Text!.Key + ")"))
                : turn.Blocks.FirstOrDefault(b => b.Text is not null)?.Text!.Key ?? "words";
        }

        /// <summary>What the request for the files alone answers, and how many times it was made.</summary>
        public int Again(string answer, Action order)
        {
            // Without the check of what the answer says of cards (M9.7), which every answer has.
            int Asked() => A.Model.Filled.Count(f => f.Kind != AssistantForm.Claims);
            var before = Asked();
            A.Model.Fills = _ => answer;
            try { order(); }
            finally { A.Model.Fills = form => throw new InvalidOperationException("asked again: " + form.Kind); }
            return Asked() - before;
        }

        public bool Excluded(string name) => A.S.W.Sources().Sources.SelectMany(x => x.Items).Single(i => i.Name == name).Excluded;

        public void Dispose() => A.Dispose();
    }

    const string Remove = AssistantVerbs.FilesRemove + ": ", Exclude = AssistantVerbs.FilesExclude + ": ";
    const string Faro = "Faro 01.mkv, Faro 02.mkv, Faro 03.mkv, Faro 04 [OLD].mkv", NotStarting = "Ensayo general.mkv, Entrevista Luis 720p.mkv, Entrevista Nora 720p.mkv, TMP_ruido.mkv, [OLD] Faro 01.mkv, [OLD] Faro 02.mkv";
    const string NotHaving = "Ensayo general.mkv, Entrevista Luis 720p.mkv, Entrevista Nora 720p.mkv, TMP_ruido.mkv";

    public static void Register(TestRunner t)
    {
        t.Add("assistant file words (D298): an order is read from the line it was understood by, with the message's own signs, or not at all", () =>
        {
            foreach (var (asked, message, read) in new[]
                     {
                         ("remove sources ending in [OLD]", "puedes borrar las fuentes que terminan en [OLD]", "remove files ending with \"[OLD]\""),
                         ("delete sources ending with [OLD]", "could you delete the sources that end with [OLD]?", "remove files ending with \"[OLD]\""),
                         ("remove source Faro 03", "elimina la fuente Faro 03", "remove files named \"Faro 03\""),
                         ("remove sources starting with OLD and their clips", "borra las que empiecen por [OLD] con sus clips", "remove files starting with \"[OLD]\""),
                         ("remove sources with \"ensayo\" in the name", "quítame los que lleven ensayo en el nombre", "remove files containing \"ensayo\""),
                         ("exclude all files except those with Faro in the name", "excluye todos los archivos menos los que lleven Faro", "exclude files not containing \"Faro\""),
                         ("keep only files starting with Faro and remove the rest", "deja solo los que empiecen por Faro y borra los demás", "remove files not starting with \"Faro\""),
                         ("remove files not starting with Faro", "remove every file that doesn't start with Faro", "remove files not starting with \"Faro\""),
                         ("include files starting with [OLD] back in", "put the files starting with [OLD] back in", "include files starting with \"[OLD]\""),
                         ("remove source Faro 03 from the project, not from disk", "quita la fuente Faro 03 del proyecto, no del disco", "remove files named \"Faro 03\""),
                         ("remove source Faro 03 and keep the rest", "quita la fuente Faro 03 y deja el resto", "remove files named \"Faro 03\""),
                         ("remove source Temporada 3", "quita la fuente Temporada 3", "remove files named \"Temporada 3\""),
                         ("remove files ending with [OLD]", "delete the old ones, the files ending with [OLD]", "remove files ending with \"[OLD]\""),
                         ("remove files starting with the word Faro", "delete the files starting with the word Faro", "remove files starting with \"Faro\""),
                         ("remove files without Faro in the name", "remove the files without Faro in the name", "remove files not containing \"Faro\""),
                         ("remove files ending with [NEW]", "borra los que terminen en [NEW]", "remove files ending with \"[NEW]\""),
                         // What the line does not say for sure.
                         ("remove files starting with a number", "delete the files starting with a number", ""),
                         ("keep Faro sources and delete the rest", "quédate con las fuentes de Faro y borra el resto", ""),
                         ("keep only files starting with Faro", "quiero solo los que empiecen por Faro", ""),
                         ("remove old episode sources", "take the episodes ending with [OLD] out", ""),
                         ("remove files starting with [OLD] and ending with 720p", "borra los que empiecen por [OLD] y los que acaben en 720p", ""),
                         ("remove files ending with [OLD]", "deja fuera los que terminen en [OLD]", ""),
                         ("remove files containing [OLD]", "borra los que terminen en [OLD]", ""),
                         ("remove files starting with NEW", "borra los que empiecen por [OLD]", ""),
                         ("remove the Nora interview from the sources", "remove the Nora interview from the sources", ""),
                         ("delete clips from files starting with [OLD]", "borra los clips de los que empiecen por [OLD]", ""),
                         ("how many files start with [OLD]", "¿cuántos archivos empiezan por [OLD]?", ""),
                     })
                Assert.Equal(read, Read(asked, message), asked + " «" + message + "»");
            foreach (var said in new[] { "keep Faro sources and delete the rest", "remove all but Faro", "delete the other files", "remove files not starting with Faro", "only keep Faro sources", "leave only the Faro files", "remove all non-Faro sources",
                         "remove files that are not from Faro", "remove all files but the Faro ones", "remove files without Faro in the name", "remove folder Serie except Faro 01", "remove Faro 01 but not Faro 02", "exclude everything else" })
                Assert.True(AssistantFileWords.Keeps(said), said);
            foreach (var said in new[] { "remove Faro 01 and keep the rest", "remove Faro 01 but leave the others alone", "remove files starting with Faro", "remove files ending with [OLD] and extract the rest", "delete the other one, TMP_ruido",
                         "remove Faro 01 but keep its clips", "remove Faro 01 from the project but not from disk", "remove Faro 01, don't delete it from my computer" })
                Assert.True(!AssistantFileWords.Keeps(said), said);
            foreach (var (wrote, says, there, means) in new[] { ("Tráiler.mp4", "Trailer", true, true), ("Faro 03.mkv", "Faro 3", true, true), ("Temporada 1", "Temporada 3", false, false), ("S01E02.mkv", "2", true, true), ("Snow White.mkv", "Blancanieves", false, true),
                         ("Serie", "Faro 03", true, false), ("Entrevistas", "Ensayo", true, false) })
                Assert.True(AssistantFileWords.Means(wrote, says, there) == means, $"{wrote} for {says}");
        });

        t.Add("assistant file words (D298): what stays is found among the files, and what is not a file's is not sure", () =>
        {
            List<(string, string?)> files = [.. Names.Select((n, i) => (n, (string?)(i < 8 ? "Serie" : "Entrevistas")))];
            string Stay(string asked, params FileRule[] found)
            {
                asked = AssistantFileWords.OfNames(asked, files);
                if (!AssistantFileWords.Keeps(asked)) return "-";
                var stays = AssistantFileWords.Stays(asked, files, found);
                return (stays.Unsure ? "? " : "") + (stays.Some ? "some " : "") + (stays.Within is { } within ? $"of {within.Count} " : "") + string.Join(" ", stays.Files.Order());
            }
            foreach (var (asked, stays) in new[]
                     {
                         ("keep only the files that start with Faro, delete all others", "0 1 2 5"), ("keep Faro 01, Faro 02 and Faro 03 and remove everything else", "0 1 2"), ("remove all the files of the project other than Faro 01 and 02", "0 1"),
                         ("delete everything except the interviews", "? "), ("delete everything except the interview files and Faro 01", "? 0"), ("delete everything apart from Faro 01, please", "0"), ("remove everything but Faro", "0 1 2 3 4 5"),
                         ("remove files from Serie except those starting with Faro", "some of 8 0 1 2 5"), ("remove files starting with Faro but not Faro 03", "some 2"), ("remove sources not from the Entrevistas folder", "8 9"),
                         ("remove sources that aren't Faro", "0 1 2 3 4 5"), ("exclude everything that is not Faro", "0 1 2 3 4 5"), ("keep the Entrevistas folder only and remove the rest", "8 9"), ("remove all sources without Faro", "0 1 2 3 4 5"),
                         ("remove all sources without clips", "-"), ("get rid of everything other than Entrevista Luis", "8"), ("leave only Faro 01", "0"),
                     })
                Assert.Equal(stays, Stay(asked), asked);
            Assert.Equal("5", Stay("delete the others", new FileRule(AssistantFileRules.Ends, "[OLD]")), "the ones found before");
        });

        t.Add("assistant file words (D298): what the model wrote right is not changed by its line", () =>
        {
            bool Corrects(string asked, string message, params string[] wrote) => AssistantFileWords.Read(asked, message, Names) is { } read
                && AssistantFileWords.Corrects(read, [.. wrote.Select(w => AssistantLanguage.ReadCommand(w)!).SelectMany(AssistantFileWords.Rules)], message, Names);
            Assert.True(Corrects("remove files ending with [OLD]", "borra los que terminan en [OLD]", "remove files containing \"[OLD]\""), "another rule");
            Assert.True(!Corrects("remove files ending with [OLD]", "borra los que terminan en [OLD]", "remove files ending with \"[OLD]\""), "the same one");
            Assert.True(!Corrects("remove files ending with [OLD]", "borra los que terminan en [OLD] y TMP_ruido", "remove files ending with \"[OLD]\"", "remove files named \"TMP_ruido.mkv\""), "and one more that I said and the line left out");
            Assert.True(Corrects("remove files ending with [OLD]", "borra los que terminan en [OLD]", "remove files ending with \"[OLD]\"", "remove files named \"Faro 01.mkv\""), "one that I did not say");
            Assert.True(!Corrects("remove files starting with a number", "delete the files that start with a number", "remove files named \"Faro 01.mkv\""), "a kind of words is no word of a name");
            Assert.True(!Corrects("remove episode 2", "quita el capítulo 2", "remove files named \"Faro 02.mkv\"") && !Corrects("remove video Blancanieves", "quita el vídeo Blancanieves", "remove files named \"Ensayo general.mkv\""), "a file in other words");
        });

        t.Add("assistant file words (D298): a message that asks is told from one that orders", () =>
        {
            foreach (var said in new[] { "¿cómo borro las fuentes que terminan en [OLD]?", "cómo quito un archivo", "como borro un archivo", "Oye, ¿cómo quito los archivos que empiezan por TMP?", "oye como borro los de TMP", "como borrar los archivos que terminan en [OLD]", "hi, how do I delete files?", "¿que archivos acaban en [OLD]?", "¿puedo borrar los que empiezan por TMP?", "¿pierdo los clips si los borro?",
                         "how do I remove files?", "which files end with [OLD]", "is it safe to delete them?", "wie lösche ich Dateien?" })
                Assert.True(AssistantRepeatWords.AsksAbout(said), said);
            foreach (var said in new[] { "¿puedes borrar las que terminan en [OLD]?", "que borres las que terminan en [OLD]", "quiero que quites los de TMP", "could you delete the ones that end with [OLD]?", "como te dije, borra los de TMP", "oye, borra los de TMP", "hey, delete the TMP ones", "como ayer, borra los de TMP",
                         "borra los que empiecen por Cómo", "delete the files that start with How" })
                Assert.True(!AssistantRepeatWords.AsksAbout(said), said);
        });

        t.Add("assistant file words (D298): a question's rule is found with its own words, and the answer is told Clipper's look at the names", () =>
        {
            FileRule? Of(string asked, string message) => AssistantFileWords.Asked(asked, message, Names);
            Assert.True(Of("which files end with [OLD]", "which files end with [OLD]?") == new FileRule(AssistantFileRules.Ends, "[OLD]"), "which");
            Assert.True(Of("whether deleting files starting with [OLD] loses their clips", "¿pierdo los clips si borro los que empiezan por [OLD]?") == new FileRule(AssistantFileRules.Starts, "[OLD]"), "without what comes after it");
            Assert.True(Of("how many sources have Faro in their name", "how many sources have Faro in their name?") == new FileRule(AssistantFileRules.Holds, "Faro"), "in the name");
            Assert.True(AssistantFileWords.Asked("which files start with a number", "which files start with a number?", ["01 Intro.mkv", "Arena.mkv", "Avance.mkv"]) is null, "«a number» is not «a»");
            Assert.True(Of("which files start with the word Faro", "which files start with the word Faro?") == new FileRule(AssistantFileRules.Starts, "Faro"), "the word itself");
            Assert.True(Of("how many files have clips", "how many files have clips?") is null && Of("which files contain Faro lines", "which files contain Faro's lines?") is null, "what is in the file is not its name");
            var told = AssistantFileWords.Told(new(AssistantFileRules.Ends, "[OLD]"), ["Faro 04 [OLD].mkv"]);
            Assert.True(told.Contains("ending with «[OLD]» are 1: «Faro 04 [OLD].mkv».", StringComparison.Ordinal) && AssistantFileWords.Told(new(AssistantFileRules.Ends, "[NEW]"), []) == "", "told, and nothing when none is so: " + told);
        });

        t.Add("assistant file words (D298): the request for the files alone has them by folder, and what it writes has to be somebody's words", () =>
        {
            var form = AssistantFileWords.Form("quédate con las de Faro y borra el resto", "keep Faro sources and delete the rest", "¿cuántas hay?", [("Uno.mkv", "Serie"), ("Dos.mkv", null), ("Tres.mkv", "Serie")]);
            Assert.True(form.Kind == AssistantForm.Files && form.Grammar!.StartsWith("root ::= \"none\" | line", StringComparison.Ordinal), "held by its grammar");
            Assert.Equal("FILES\nFolder «Serie»:\nUno.mkv\nTres.mkv\nOn their own:\nDos.mkv\nEND\n\nTheir message before: «¿cuántas hay?»\nIn short: keep Faro sources and delete the rest\nTheir message: «quédate con las de Faro y borra el resto»", form.Messages[1].Content, "what it is given");
            List<(string, string?)> many = [.. Enumerable.Range(1, 400).Select(i => ($"Un nombre bastante largo {i:000}.mkv", (string?)"Serie")), ("Faro 01.mkv", "Serie")];
            var cut = AssistantFileWords.Form("quita Faro 01", "remove Faro 01", null, many).Messages[1].Content;
            Assert.True(cut.Length < 6_500 && cut.StartsWith("FILES (some of 401)\n", StringComparison.Ordinal) && cut.Contains("\nFaro 01.mkv\n", StringComparison.Ordinal), "the one it names is among the ones that fit");
            var wide = AssistantFileWords.Form("最初のを消して", "remove the first one", null, [.. Enumerable.Range(1, 400).Select(i => ($"灯台の物語 第{i:000}話.mkv", (string?)"物語"))]).Messages[1].Content;
            Assert.True(wide.StartsWith("FILES (some of 400)\n", StringComparison.Ordinal) && wide.Count(c => c > '\u02ff') < 1_600, "names that take more room are fewer");
            string Written(string content, string said) => string.Join("; ", AssistantFileWords.Written(content, said, [.. Names.Select((n, i) => (n, (string?)(i < 8 ? "Serie" : "Entrevistas")))]).Select(AssistantLanguage.Write));
            Assert.Equal("remove files not containing \"Faro\"", Written("remove files not containing \"Faro\"", "quédate con las de Faro y borra el resto"), "read");
            Assert.Equal("", Written("none", "¿se pueden borrar?"), "none");
            Assert.Equal("", Written("remove files starting with \"Baker\"", "borra los de siempre"), "an example's words are nobody's");
            Assert.Equal("", Written("remove files named \"Faro 02.mkv\"", "borra el más largo"), "nor does it choose one");
            Assert.Equal("remove files named \"Entrevista Luis 720p.mkv\"", Written("remove files named \"Entrevista Luis 720p.mkv\"", "borra lo primero de Entrevistas"), "of a folder that is named");
            Assert.Equal("", Written("remove files named \"Faro 02.mkv\"\nremove files named \"Ensayo general.mkv\"", "borra Faro 2"), "one that was not said spoils the others");
        });

        t.Add("assistant file words (D298): no sentence denies what it does when it is asked, and what is done by hand for true stays", () =>
        {
            foreach (var said in new[]
                     {
                         "I can't delete files or free disk space myself — those are done by hand in Explorer.", "No puedo borrar archivos del proyecto.", "No puedo renombrar el proyecto por ti.",
                         "Renombrar un proyecto se hace a mano en Resumen.", "Deleting sources is done by hand.",
                         "I haven't exported anything — I can't do that.", "I haven't exported anything — I can't run exports myself.", "No he exportado nada: no puedo hacerlo.", "No puedo exportar clips por ti.",
                     })
                Assert.True(AssistantDenials.In(said), said);
            foreach (var said in new[]
                     {
                         "No puedo borrar los archivos originales.", "I can't delete the original files.", "No puedo quitar un archivo sin que lo confirmes.", "I can't remove files on my own: ask me and I show a card.",
                         "Unir dos clips se hace a mano en Clips.", "No puedo renombrar archivos.", "No puedo borrar archivos de tu disco, solo los quito del proyecto.", "No puedo borrar el archivo Faro 09 porque no existe.",
                         "I can't export to TikTok.", "I can't export anything until it is published.", "No puedo exportar vídeo.", "I haven't exported anything.", "I haven't heard them, so I can't do that.",
                         "I can't exclude characters.", "I can remove files for you, or you can do it by hand in Sources.", "I can't delete files from your computer.", "La portada se cambia a mano.", "Puedes borrar archivos desde Fuentes.", "No puedo cortar un clip.", "Duplicar un proyecto se hace a mano en Proyectos.",
                     })
                Assert.True(!AssistantDenials.In(said), said);
            Assert.True(AssistantDenials.Without("Puedo quitar fuentes.\n\nLo demás (renombrar el proyecto, elegir idioma, etc.) se hace a mano en la propia app. ¿Sigo?") == ("Puedo quitar fuentes.\n\n¿Sigo?", true), "whole, over the dot in its brackets");
            Assert.True(AssistantDenials.Without("Hay 3 fuentes.") == ("Hay 3 fuentes.", false), "nothing to take out");
            var check = new AssistantCheck("", [], "¿puedes?", "", Languages.Spanish, _ => false) { Acts = true };
            Assert.True(check.Wrong("No puedo borrar archivos del proyecto.") == AssistantWrong.Denial && new AssistantCheck("", [], "¿puedes?", "", Languages.Spanish, _ => false).Wrong("No puedo borrar archivos del proyecto.") is null,
                "in its free answer too, and only while it can");
        });

        t.Add("assistant file words (D298): the orders that were understood and then taken for something else get their card", () =>
        {
            using var f = new Files();
            Assert.Equal(Remove + "Faro 04 [OLD].mkv", f.Order("puedes borrar las fuentes que terminan en [OLD]", "remove sources ending in [OLD]", "CANNOT how-to"), "taken for «how is it done»");
            Assert.Equal(Remove + "Faro 04 [OLD].mkv", f.Order("could you delete the sources that end with [OLD]?", "delete sources ending with [OLD]", "CANNOT by hand in sources"), "for something done by hand");
            Assert.Equal(Remove + "Faro 03.mkv", f.Order("elimina la fuente Faro 03", "remove source Faro 03", "CANNOT not Clipper"), "for something that is not Clipper's");
            Assert.Equal(1, f.Again("exclude files ending with \"[OLD]\"", () =>
                Assert.Equal(Exclude + "Faro 04 [OLD].mkv", f.Order("deja fuera las que acaban en [OLD]", "remove sources ending in [OLD]", "CANNOT how-to"), "the line says remove, the message does not")), "asked once");
            // A question stays a question, and what the second request does not take for an order too.
            Assert.True(!f.Order("¿cómo borro las fuentes que terminan en [OLD]?", "remove sources ending in [OLD]", "CANNOT how-to\nEn Fuentes.").Contains(Remove, StringComparison.Ordinal), "how it is done");
            Assert.Equal(1, f.Again("none", () => Assert.True(!f.Order("borrar archivos sueltos de una carpeta", "delete loose files from a folder", "CANNOT how-to\nEn Fuentes.").Contains(Remove, StringComparison.Ordinal), "no files said")), "none");
            // A source that is not there is said, and no other is offered in its place.
            Assert.Equal("Assistant.Refuse.NotFound.File", f.Order("quita la fuente Temporada 3", "remove source Temporada 3", "DO\nremove source \"Serie\""), "another source in its place");
            // Said in other words, a right file stays; and a word that a file has too is not an order about it until the second request says so.
            Assert.Equal(Remove + "Faro 02.mkv", f.Order("quita el capítulo 2", "remove episode 2", "DO\nremove files named \"Faro 02.mkv\""), "by its number");
            Assert.Equal(1, f.Again("none", () => Assert.True(!f.Order("quita el ensayo general", "remove ensayo general", "CANNOT not Clipper").Contains(Remove, StringComparison.Ordinal), "not said that it is a file")), "asked");
            Assert.Equal(0, f.Again("none", () => Assert.True(!f.Order("Oye, ¿cómo quito las fuentes que terminan en [OLD]?", "remove sources ending in [OLD]", "CANNOT how-to\nEn Fuentes.").Contains(Remove, StringComparison.Ordinal), "after a greeting")), "a question");
            Assert.Equal(1, f.Again("none", () => Assert.True(!f.Order("Comment supprimer les fichiers qui finissent par [OLD] ?", "remove files ending with [OLD]", "CANNOT how-to\nEn Fuentes.").Contains(Remove, StringComparison.Ordinal), "in another language")),
                "the second request tells it");
            // The second request does not answer: the first one's answer stays.
            var before = f.A.Model.Filled.Count;
            f.A.Model.Fills = _ => throw new ClipperException(ErrorCodes.AssistantFailed, "slow", ClipperException.Arg("reason", "time"));
            var kept = f.Ask("borra el más largo", "remove the longest file", "CANNOT by hand in sources");
            Assert.True(f.A.Model.Filled.Count == before + 1 && kept.State == AssistantTurnState.Done && kept.Blocks.All(b => b.Card is null), "answered as it was: " + kept.State);
            f.A.Model.Fills = form => throw new InvalidOperationException("asked again: " + form.Kind);
            // Another project's or no project's question is as it was.
            Assert.True(f.A.Ask("CANNOT how-to\nEn Fuentes.", "borra las que terminan en [OLD]", global: true).Blocks.All(b => b.Card is null), "without a project");
        });

        t.Add("assistant file words (D298): «exclúyelo» takes the files Clipper found for the question before it, whatever the model writes", () =>
        {
            using var f = new Files();
            f.Ask("which files end with [OLD]?", "which files end with [OLD]", "ABOUT sources\nOne.");
            Assert.Equal(Exclude + "Faro 04 [OLD].mkv", f.Order("exclude it", "exclude it", "DO\nexclude files containing \"[OLD]\""), "not the rule it wrote again");
            f.Ask("which files end with [OLD]?", "which files end with [OLD]", "ABOUT sources\nOne.");
            Assert.Equal(Remove + "Faro 04 [OLD].mkv", f.Order("bórralos", "remove them", "CANNOT not Clipper"), "nor nothing at all");
            f.Ask("¿cuáles empiezan por [OLD]?", "which files start with [OLD]", "ABOUT sources\nDos.");
            Assert.Equal(Remove + "[OLD] Faro 01.mkv, [OLD] Faro 02.mkv", f.Order("bórralos", "delete the [OLD] files", "DO\nremove files named \"[OLD] Faro 01.mkv\"\nremove files named \"Faro 04 [OLD].mkv\""), "nor one of another rule");
            Assert.Equal(Exclude + "[OLD] Faro 01.mkv, [OLD] Faro 02.mkv", f.Order("mejor exclúyelos", "exclude them instead", "DO\nexclude files containing \"[OLD]\""), "after an order, its files");
            f.Ask("¿cuáles empiezan por [OLD]?", "which files start with [OLD]", "ABOUT sources\nDos.");
            Assert.Equal(Remove + "[OLD] Faro 02.mkv", f.Order("borra el segundo", "delete the second file", "DO\nremove files named \"[OLD] Faro 02.mkv\""), "one of them is that one");
            f.Ask("¿cuáles empiezan por [OLD]?", "which files start with [OLD]", "ABOUT sources\nDos.");
            Assert.Equal(Remove + "TMP_ruido.mkv", f.Order("borra TMP_ruido", "remove TMP_ruido", "DO\nremove files named \"TMP_ruido.mkv\""), "a file it names is that file");
            f.Ask("¿cuáles empiezan por Faro?", "which files start with Faro", "ABOUT sources\nCuatro.");
            Assert.Equal(Remove + NotStarting, f.Order("borra los demás", "delete the other files", "DO\nremove source \"Entrevistas\"\nremove files named \"TMP_ruido.mkv\""), "the others are the rule turned round");
            f.Ask("¿cuáles terminan en [OLD]?", "which files end with [OLD]", "ABOUT sources\nUno.");
            Assert.Equal(Remove + "Faro 04 [OLD].mkv", f.Order("borra los que me acabas de decir", "delete the files you just told me", "DO\nremove files containing \"[OLD]\""), "«acabas» is no rule");
            f.Ask("¿cuáles terminan en [OLD]?", "which files end with [OLD]", "ABOUT sources\nUno.");
            Assert.Equal(Exclude + "Faro 04 [OLD].mkv", f.Order("exclude those [OLD] files", "exclude those [OLD] files", "DO\nexclude files containing \"[OLD]\""), "those, with a word of theirs");
            // Another order after it, about a file in other words than its name's, is that file; and «keep those» is no order.
            f.Order("quita Faro 01", "remove Faro 01", "DO\nremove files named \"Faro 01.mkv\"");
            Assert.Equal(Remove + "TMP_ruido.mkv", f.Order("y la prueba de sonido", "remove the sound test too", "DO\nremove files named \"TMP_ruido.mkv\""), "not Faro 01 again");
            f.Ask("¿cuáles empiezan por Faro?", "which files start with Faro", "ABOUT sources\nCuatro.");
            Assert.True(!f.Order("vale, déjalos", "keep those files", "CANNOT not Clipper").Contains(Exclude, StringComparison.Ordinal), "they stay, and nothing is said of the others");
            // Nothing found: there is nothing to exclude, and it says so.
            f.Ask("which files end with 4K?", "which files end with 4K", "ABOUT sources\nNone.");
            Assert.Equal("Assistant.Refuse.Files.Ends", f.Order("exclude them", "exclude them", "DO\nexclude files containing \"[OLD]\""), "none ends so");
            // Asked in another project, they are not this one's.
            f.Ask("which files end with [OLD]?", "which files end with [OLD]", "ABOUT sources\nOne.");
            f.Elsewhere = f.A.Engine.CreateProject("Otro", null).Id;
            Assert.True(!f.Order("exclude them", "exclude them", "DO\nexclude files containing \"[OLD]\"").Contains(Exclude, StringComparison.Ordinal), "none here");
            f.Elsewhere = null;
        });

        t.Add("assistant file words (D298): «keep only these and delete the rest» never shows a card that takes one of them, or a source that holds one", () =>
        {
            using var f = new Files();
            Assert.Equal(Remove + NotStarting, f.Order("borra todas menos las que empiecen por Faro", "remove all sources except those starting with Faro", "DO\nremove source \"Serie\"\nremove source \"Entrevistas\""), "read in the line, not whole sources");
            Assert.Equal(1, f.Again("remove files not containing \"Faro\"", () => Assert.Equal(Remove + NotHaving,
                f.Order("quédate con las fuentes de Faro y borra el resto", "keep Faro sources and delete the rest", "DO\nremove source \"Serie\"\nremove source \"Entrevistas\"\nremove files named \"Faro 01.mkv\""), "asked again")), "once");
            Assert.Equal(1, f.Again("remove files containing \"Ensayo\"", () => Assert.Equal("Assistant.Refuse.Files.Keep",
                f.Order("quédate con las fuentes de Faro y borra el resto", "keep Faro sources and delete the rest", "DO\nremove source \"Serie\""), "which stay is not known: no card")), "once more");
            Assert.Equal(1, f.Again("none", () => Assert.Equal("Assistant.Refuse.Files.Keep",
                f.Order("quédate con las buenas y borra el resto", "keep the good ones and delete the rest", "DO\nremove files named \"TMP_ruido.mkv\""), "nor when it does not say which")), "and again");
            Assert.Equal(0, f.Again("none", () => Assert.Equal(Remove + "Faro 01.mkv", f.Order("quita Faro 01 y deja el resto", "remove Faro 01 and keep the rest", "DO\nremove files named \"Faro 01.mkv\""), "the rest that stays is no rule")), "no need to");
            Assert.Equal(0, f.Again("none", () => Assert.Equal(Remove + "Faro 01.mkv, Faro 02.mkv, Faro 04 [OLD].mkv",
                f.Order("borra las que empiecen por Faro menos la 03", "remove files starting with Faro except Faro 03", "DO\nremove files starting with \"Faro\"\nremove files not containing \"03\""), "these but for that one")), "as it was written");
            // «The rest» that something else is done with, and a file named beside «the other».
            Assert.Equal(0, f.Again("none", () => Assert.Equal(Remove + "Faro 04 [OLD].mkv", f.Order("borra los que terminan en [OLD] y extrae el resto", "remove files ending with [OLD] and extract the rest", "DO\nremove files ending with \"[OLD]\""), "no file is said to stay")), "nor asked");
            Assert.Equal(0, f.Again("none", () => Assert.Equal(Remove + "TMP_ruido.mkv", f.Order("borra el otro, TMP_ruido", "delete the other one, TMP_ruido", "DO\nremove files named \"TMP_ruido.mkv\""), "one file")), "by its name");
            Assert.Equal(0, f.Again("none", () => Assert.Equal(Remove + "Faro 01.mkv, Faro 02.mkv",
                f.Order("quita Faro 01 y Faro 02 pero no la 03", "remove Faro 01 and Faro 02 but not 03", "DO\nremove files named \"Faro 01.mkv\"\nremove files named \"Faro 02.mkv\""), "some, and not that one")), "it needs no rule turned round");
            // Two that stay, and a rule that only says one.
            Assert.Equal(1, f.Again("remove files not containing \"Faro 01\"", () => Assert.Equal("Assistant.Refuse.Files.Keep",
                f.Order("quédate con Faro 01 y Faro 03 y borra el resto", "keep Faro 01 and Faro 03 and delete the rest", "DO\nremove files not containing \"Faro 01\""), "it would take Faro 03")), "asked again, and no better");
            Assert.Equal(1, f.Again("remove files not containing \"Faro 01\"\nremove files not containing \"Faro 03\"", () => Assert.Equal(Remove + "Ensayo general.mkv, Entrevista Luis 720p.mkv, Entrevista Nora 720p.mkv, Faro 02.mkv, Faro 04 [OLD].mkv, TMP_ruido.mkv, [OLD] Faro 02.mkv",
                f.Order("quédate con Faro 01 y Faro 03 y borra el resto", "keep Faro 01 and Faro 03 and delete the rest", "DO\nremove files not containing \"Faro 01\""), "both stay")), "asked again");
            foreach (var (question, asked) in new[] { ("quiero solo las de Faro", "only keep Faro sources"), ("fuera todo lo que no sea de Faro", "remove files that are not from Faro"), ("quita todo lo que no es de Faro", "remove all non-Faro sources") })
                Assert.Equal(1, f.Again("none", () => Assert.Equal("Assistant.Refuse.Files.Keep", f.Order(question, asked, "DO\nremove source \"Serie\""), asked)), "asked again: " + asked);
            // A folder but for one file: only of that folder, and one by one.
            const string OfSerie = "Ensayo general.mkv, Faro 02.mkv, Faro 03.mkv, Faro 04 [OLD].mkv, TMP_ruido.mkv, [OLD] Faro 01.mkv, [OLD] Faro 02.mkv";
            Assert.Equal(1, f.Again(string.Join('\n', OfSerie.Split(", ").Select(n => $"remove files named \"{n}\"")), () => Assert.Equal(Remove + OfSerie,
                f.Order("borra la carpeta Serie menos Faro 01", "remove folder Serie except Faro 01", "DO\nremove source \"Serie\""), "its files")), "not the whole folder");
            Assert.Equal(1, f.Again("remove files not containing \"Faro 01\"", () => Assert.Equal("Assistant.Refuse.Files.Keep",
                f.Order("borra la carpeta Serie menos Faro 01", "remove folder Serie except Faro 01", "DO\nremove source \"Serie\""), "it would take the other folder's")), "nor those of another one");
            // A whole folder that stays: what is written is just all the others.
            Assert.Equal(0, f.Again("none", () => Assert.True(f.Order("quédate con la carpeta Serie y borra el resto", "keep the Serie folder and delete the rest", "DO\nremove source \"Entrevistas\"").StartsWith(AssistantVerbs.SourceDelete, StringComparison.Ordinal), "the other one")), "sure of it");
            Assert.Equal(1, f.Again("none", () => Assert.Equal("Assistant.Refuse.Files.Keep", f.Order("quédate con la carpeta Serie y borra el resto", "keep the Serie folder and delete the rest", "DO\nremove source \"Serie\""), "never the one that stays")), "asked");
        });

        t.Add("assistant file words (D298): with «Revisión automática», excluding and including again wait too, in any language", () =>
        {
            using var f = new Files(AssistantModes.Auto);
            Assert.Equal(Exclude + "Faro 04 [OLD].mkv", f.Order("excluye los que acaben en [OLD]", "exclude files ending with [OLD]", "DO\nexclude files ending with \"[OLD]\""), "waits");
            Thread.Sleep(300);
            Assert.True(!f.Excluded("Faro 04 [OLD].mkv"), "and nothing was done");
            var card = f.A.Engine.GetAssistantConversation(f.A.Id).Turns[^1].Blocks.Single(b => b.Card is not null).Card!;
            Assert.True(f.A.Run(card).Steps.Single() is { State: AssistantStepState.Done, CanUndo: true } && f.Excluded("Faro 04 [OLD].mkv"), "pressed, it is, and can be undone");
            Assert.Equal(Exclude + "Faro 04 [OLD].mkv", f.Order("vuelve a incluir los que acaben en [OLD]", "include files ending with [OLD]", "DO\ninclude files ending with \"[OLD]\""), "to include again too");
            var mixed = f.Ask("quita la reducción de ruido y excluye TMP_ruido", "turn off noise reduction and exclude TMP_ruido", "DO\nnoise reduction off\nexclude files named \"TMP_ruido.mkv\"");
            Assert.True(mixed.Blocks.Where(b => b.Card is not null).SelectMany(b => b.Card!.Steps).Single(x => x.Action == AssistantVerbs.FilesExclude).State == AssistantStepState.Waiting && !f.Excluded("TMP_ruido.mkv"), "beside another that goes by itself");
            Assert.True(f.Excluded("Faro 04 [OLD].mkv") && AssistantVerbs.Undoable.Contains(AssistantVerbs.ExcludeRepeats), "still excluded; the repeated ones, which Clipper compares, are as they were");
        });

        t.Add("assistant file words (D298): the model that looks is told which files are so, and later what goes with a removed file", () =>
        {
            using var f = new Files();
            f.A.Model.Context = AssistantTables.LeastContext;
            List<string> asked = [];
            f.A.Model.Tools = prompt =>
            {
                asked.Add(string.Join("\n", prompt.Messages.Select(m => m["content"] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "")));
                return new AssistantToolAnswer("Faro 04 [OLD].mkv.", [], true, 100, 10);
            };
            f.Ask("which files end with [OLD]?", "which files end with [OLD]", "ABOUT other\n.");
            Assert.True(asked.Count > 0 && asked[0].Contains("ending with «[OLD]» are 1: «Faro 04 [OLD].mkv»", StringComparison.Ordinal), "told: " + asked.FirstOrDefault()?[^Math.Min(300, asked[0].Length)..]);
            f.Order("bórralo", "remove it", "DO\nremove files ending with \"[OLD]\"");
            asked.Clear();
            var first = "";
            f.A.Model.Answer = (scene, _) => { first = string.Join('\n', scene.Earlier!.Select(e => e.Answer)); return "ASKED: x\nABOUT other\n."; };
            f.A.Engine.AskAssistant(f.A.Id, new AssistantAskRequest("¿y ahora?", f.A.Project));
            f.A.Wait();
            Assert.True(first.Length > 0 && !first.Contains("none of them stays", StringComparison.Ordinal), "the first request is as it was measured: " + first);
            asked.Clear();
            f.Ask("¿dónde quedan sus clips?", "where are their clips", "ABOUT other\n.");
            Assert.True(asked.Count > 0 && asked[0].Contains("none of them stays in the Library", StringComparison.Ordinal), "their clips go too");
            asked.Clear();
            f.Ask("¿cuántos hay?", "how many files are there", "ABOUT other\n.");
            Assert.True(asked.Count > 0 && !asked[0].Contains("Clipper has looked at the names", StringComparison.Ordinal), "only when it is about their names");
            f.A.Model.Tools = _ => new AssistantToolAnswer("No puedo borrar archivos del proyecto.", [], true, 100, 10);
            Assert.Equal("Assistant.Say.CanAsk", f.Ask("¿sabes borrar?", "can it delete", "ABOUT other\n.").Blocks[0].Text?.Key, "an answer that only denied it");
        });
    }
}
