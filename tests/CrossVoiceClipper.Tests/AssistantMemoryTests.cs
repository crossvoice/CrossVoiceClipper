using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Guide;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Tests;

/// <summary>D297: the assistant remembers its whole conversation until «+», also when the project changes and when it searches the internet. What each request is told of it and
/// within what room; that another project's answers say so and never act on this one by themselves; that a search reads what I wrote and what the earlier searches found, never
/// what was said about a project; and the search that asks me which game it is, and goes on with my reply.</summary>
static partial class AssistantTests
{
    /// <summary>My messages' and the assistant's words of a prompt with tools, without its instructions.</summary>
    static List<string> Told(AssistantToolsPrompt prompt) => [.. prompt.Messages.Skip(1).Select(m => ToolConversation.Text(m["content"]) ?? "")];

    /// <summary>The reply «yes» or «no» to whether a message goes on with a search, and what a draft's writing needs for the rest.</summary>
    static Func<AssistantForm, string> Goes(Func<string, bool> yes) => form => form.Kind == AssistantForm.GoesOn ? yes(form.Messages[^1].Content) ? "yes" : "no" : AssistantDraftTests.Written(form);

    /// <summary>«Revisión automática» ends with its search, a moment after the search shows as ended: switched on again before that, it would be switched off.</summary>
    static void AsksAgain(Talk a) => a.S.WaitUntil(() => a.Engine.GetAssistant().Internet == AssistantModes.Ask, "the permission to ask again", 10);

    static int GoesAsked(Talk a)
    {
        lock (a.Model.Filled) return a.Model.Filled.Count(f => f.Kind == AssistantForm.GoesOn);
    }

    const string AskGame = "{\"ask\": \"¿De qué juego?\"}";

    public static void RegisterMemory(TestRunner t)
    {
        t.Add("memory: the newest exchanges that fit, each cut to its most, with the project of the ones asked with another one open; what a search reads has no project in it", () =>
        {
            var earlier = Enumerable.Range(1, 6).Select(i => new AssistantExchange($"pregunta {i}", new string('r', 100))).ToList();
            var (kept, cut) = AssistantMemory.Within(earlier, 330);
            Assert.True(cut && kept.Select(e => e.Question).SequenceEqual(["pregunta 4", "pregunta 5", "pregunta 6"]), "the newest three, in order: " + string.Join(", ", kept.Select(e => e.Question)));
            Assert.True(AssistantMemory.Within(earlier, 10_000) is { Cut: false, Kept.Count: 6 }, "all of them when they fit");
            var (long_, _) = AssistantMemory.Within([new(new string('q', 5_000), new string('a', 9_000))], 100_000);
            Assert.True(long_[0].Question.Length <= AssistantMemory.Question + 1 && long_[0].Answer.Length <= AssistantMemory.Answer + 1, "each cut to its most");

            var (two, _) = AssistantMemory.Within([new("a", new string('a', 9_000)), new("b", new string('b', 9_000))], 100_000, last: 8_000);
            Assert.True(two[0].Answer.Length <= AssistantMemory.Answer + 1 && two[1].Answer.Length is > 7_900 and <= 8_001, "the last answer keeps more, as the next question is usually about it");

            var (tight, some) = AssistantMemory.Within([new("a", "b"), new(new string('q', 900), new string('r', 5_000), "Otro")], AssistantMemory.Least);
            Assert.True(some && tight is [{ Answer.Length: > 1_000, Question.Length: > 700 and <= 801 } only] && AssistantMemory.Asked(only).Length + only.Answer.Length <= AssistantMemory.Least,
                "the last one always goes, cut to the room there is");
            Assert.True(AssistantMemory.Before([new("[texto] ¿y Mando?", "a", Words: "¿y Mando?"), new("¿y Grogu?", "(It was not answered: something failed.)", Answered: false)]) == "¿y Mando?"
                && AssistantMemory.Before([]) is null, "the question before is the last one answered, without a pasted text");

            var messages = AssistantMemory.Messages(earlier, 420).ToList();
            Assert.True(messages.Count == 6 && ((string)messages[0]["content"]!).StartsWith("[The start of this conversation is not here any more", StringComparison.Ordinal)
                && messages.Select(m => (string)m["role"]!).SequenceEqual(["user", "assistant", "user", "assistant", "user", "assistant"]), "as a conversation, which says its start is missing");
            Assert.True(!((string)AssistantMemory.Messages(earlier, 10_000).First()["content"]!).Contains("not here", StringComparison.Ordinal), "whole, it says nothing");
            // What I wrote in the ones left out stays, without the answers, a pasted text or more than its room; the oldest go first.
            List<AssistantExchange> many = [new("[texto] me interesa Zoiberg", "Anotado: secreto.", "Otro", Words: "me interesa\nZoiberg"), .. Enumerable.Range(1, 6).Select(i => new AssistantExchange($"pregunta {i}", new string('r', 900)))];
            var began = (string)AssistantMemory.Messages(many, 3_000).First()["content"]!;
            Assert.True(began.Contains("oldest first, without what you answered:\n«me interesa Zoiberg» (with another project open, «Otro»)\n«pregunta 1»\n", StringComparison.Ordinal) && !began.Contains("secreto", StringComparison.Ordinal), began);
            var full = AssistantMemory.Messages([.. Enumerable.Range(1, 200).Select(i => new AssistantExchange($"{i} " + new string('q', 400), new string('r', 900)))], 12_000).ToList();
            Assert.True(full.Sum(m => ((string)m["content"]!).Length) < 12_200 && !((string)full[0]["content"]!).Contains("«1 q", StringComparison.Ordinal), "within its room: " + full.Sum(m => ((string)m["content"]!).Length));

            var other = new AssistantExchange("¿qué falta?", "Le falta «cry».", "El Mandaloriano");
            Assert.True(AssistantMemory.Asked(other) == "[Asked with another project open, «El Mandaloriano»]\n¿qué falta?" && AssistantMemory.Asked(other with { Elsewhere = "" }) == "[Asked with no project open]\n¿qué falta?"
                && AssistantMemory.Asked(other with { Elsewhere = null }) == "¿qué falta?", "marked only when it is another one");
            Assert.True(AssistantMemory.Now(earlier, "Otro") == "" && AssistantMemory.Now([other], "Otro").Contains("The project open now is «Otro»", StringComparison.Ordinal)
                && AssistantMemory.Now([other], null).Contains("No project is open now", StringComparison.Ordinal), "the question says which one is open now, only after a change");

            Assert.True(AssistantMemory.ForSearch([], 1_000) is null, "nothing before");
            var search = AssistantMemory.ForSearch([new("hazme una plantilla de Mordhau", "wrote a draft with 3 categories, from «Voces» (Steam, https://steamcommunity.com/x)"), new("gracias", null)], 1_000)!;
            Assert.True(search.Contains("They wrote: «hazme una plantilla de Mordhau»\nYour search then wrote a draft with 3 categories, from «Voces»", StringComparison.Ordinal) && search.Contains("They wrote: «gracias»", StringComparison.Ordinal)
                && search.EndsWith("Their message now: ", StringComparison.Ordinal) && !search.Contains("did not fit", StringComparison.Ordinal), "what I wrote and how the search ended: " + search);
            var shorter = AssistantMemory.ForSearch([.. Enumerable.Range(1, 50).Select(i => new AssistantSearched($"mensaje {i}", null))], 200)!;
            Assert.True(shorter.Contains("«mensaje 50»", StringComparison.Ordinal) && !shorter.Contains("«mensaje 1»", StringComparison.Ordinal) && shorter.Contains("The start of the conversation did not fit", StringComparison.Ordinal), "the newest");

            Assert.True(AssistantChat.For(4096) == AssistantChat.Small && AssistantChat.For(8192) == AssistantChat.Large && AssistantChat.For(16384) is { Tokens: 16384 } more && more.Earlier > AssistantChat.Large.Earlier
                && more.Guide == AssistantChat.Large.Guide, "the measured rooms, and more of the conversation with more context");
            Assert.True(AssistantImages.EarlierChars(8_192, 4) >= AssistantMemory.Least && AssistantMemory.Messages([new(new string('q', 900), new string('r', 5_000))], AssistantImages.EarlierChars(8_192, 4)).Count() == 2,
                "images on a small card, after a long answer: it is still told");
            foreach (var context in new[] { 32_768, 65_536 })
                Assert.True(Enumerable.Range(0, AssistantImages.Most + 1).All(n => AssistantImages.EarlierChars(context, n) >= AssistantMemory.Least)
                    && AssistantImages.EarlierChars(context, AssistantImages.Most) / 3 + (AssistantImages.Most + AssistantImages.MostZooms) * AssistantImages.Tokens + AssistantImages.StepTokens < context, "ten images, six zooms and the answer fit with it");
            Assert.True(WebTools.ReadResult(AskGame) is { Ask: "¿De qué juego?", Nothing: null, Answer: null } && WebTools.ReadResult("{\"ask\": \"  \"}") is null, "a question of its own");
            Assert.True(new[] { "", "?", "test", "Test", "«el juego»", "the game" }.All(WebTools.IsNoGame) && !new[] { "Mordhau", "The Game of Life", "Test Drive", "Unknown Worlds" }.Any(WebTools.IsNoGame), "names that are none");
            Assert.True(WebTools.ReadResult("{\"name\": \"Octane\", \"categories\": [{\"name\": \"Hello\", \"definition\": \"A greeting.\"}], \"ask\": \"¿Otra?\"}") is { Ask: null, Categories.Count: 1 }, "a template that asks is a template");
            Assert.True(AssistantMemory.GoesOn("yes") && !AssistantMemory.GoesOn("no") && !AssistantMemory.GoesOn(""), "yes or no");
        });

        t.Add("memory: with another project's answer before it, a figure of that one is said only in a sentence that names it", () =>
        {
            AssistantCheck With(params (string, string)[] elsewhere) => new("Mando has 12 clips.", ["Mando", "Grogu"], "", "", "es", ScreenNames.Current.Knows, null, elsewhere);
            var check = With(("El Mandaloriano", "Grogu tiene 47 clips que duran 95 s."));
            Assert.Equal("En El Mandaloriano, Grogu tiene 47 clips. Mando tiene 12 clips.", Written(check, "En El Mandaloriano, Grogu tiene 47 clips. Mando tiene 12 clips. Aquí Grogu tiene 47 clips.", 9).Text, "the last one says it of this one");
            Assert.Equal("Mando tiene 12 clips.", Written(With(), "En El Mandaloriano, Grogu tiene 47 clips. Mando tiene 12 clips.", 9).Text, "nothing was said of it");
            var named = new AssistantCheck("Mando has 12 clips.", ["Mando", "Grogu"], "¿cuántos clips tenía Grogu en El Mandaloriano?", "", "es", ScreenNames.Current.Knows, null, [("El Mandaloriano", "Grogu tiene 47 clips.")]);
            Assert.Equal("Tenía 47 clips.", Written(named, "Tenía 47 clips.", 9).Text, "my question names it");
            var called = new AssistantCheck("Mando has 12 clips.\nGrogu has 3 clips.", ["Mando", "Grogu"], "", "", "es", ScreenNames.Current.Knows, ["Mando", "Grogu"], [("Mando", "Tiene 47 clips.")]);
            Assert.Equal("", Written(called, "Mando tiene 47 clips.", 9).Text, "a project called as a character here does not lend him its figures");
        });

        t.Add("memory: a conversation keeps every question, the first one's words too, and what does not fit leaves first; the first request keeps its three", () =>
        {
            using var a = new Talk(extracted: false);
            a.Model.Context = AssistantTables.LeastContext;
            a.Model.Tools = _ => new AssistantToolAnswer("Vale.", [], true, 100, 5);
            for (var i = 1; i <= 70; i++) a.Ask("ABOUT other\n.", $"mensaje número {i}.");
            Assert.True(a.Engine.GetAssistantConversation(a.Id).Turns.Count == 70, "seventy questions, none left out");
            Assert.True(a.Model.Asked[^1].Scene.Earlier is { Count: 3 } three && three.Select(e => e.Question).SequenceEqual(["mensaje número 67.", "mensaje número 68.", "mensaje número 69."]), "the first request, as measured");
            List<string> Last() => Told(a.Model.Tooled.Last(p => Told(p).Any(m => m.StartsWith("mensaje número 70.", StringComparison.Ordinal))));
            Assert.True(Last().Contains("mensaje número 1."), "the first one is still there");
            a.Model.Context = AssistantTables.LeastContext;
            a.Model.Tools = _ => new AssistantToolAnswer(string.Join(' ', Enumerable.Repeat("Una frase bastante larga para llenar.", 60)), [], true, 100, 5);
            for (var i = 1; i <= 12; i++) a.Ask("ABOUT other\n.", $"larga {i}.");
            var told = Told(a.Model.Tooled.Last(p => p.Tools is not null));
            Assert.True(told[0].StartsWith("[The start of this conversation is not here any more", StringComparison.Ordinal) && told.Contains("larga 11.") && !told.Contains("mensaje número 1.")
                && told.Sum(m => m.Length) < (AssistantTables.LeastContext - AssistantTables.StepTokens) * 3, "past the room, the oldest left out: " + told.Sum(m => m.Length));
        });

        t.Add("memory: a figure of an old answer that the model was not told any more is not said again", () =>
        {
            using var a = new Talk(extracted: false);
            a.Model.Context = 8_192;
            a.Model.Says = _ => "[0]\nTe apunto 4321 cosas.";
            a.Ask("ABOUT other\n.", "apunta 4321 cosas");
            a.Model.Says = _ => "[0]\nVale. " + string.Join(' ', Enumerable.Repeat("Una frase bastante larga para llenar.", 30));
            string Said() => Words(a.Engine.GetAssistantConversation(a.Id).Turns[^1]);
            a.Model.Says = _ => "[0]\nEran 4321.";
            a.Ask("ABOUT other\n.", "¿cuántas eran?");
            Assert.True(Said().Contains("4321", StringComparison.Ordinal), "told just before, it is: " + Said());
            a.Model.Says = _ => "[0]\n" + string.Join(' ', Enumerable.Repeat("Una frase bastante larga para llenar.", 30));
            for (var i = 0; i < 8; i++) a.Ask("ABOUT other\n.", "sigue");
            a.Model.Says = _ => "[0]\nClaro. Eran 4321.";
            a.Ask("ABOUT other\n.", "¿cuántas eran?");
            Assert.True(!Said().Contains("4321", StringComparison.Ordinal) && Said().Contains("Claro", StringComparison.Ordinal), "left out of what it was told: " + Said());
        });

        t.Add("memory: after a change of project, the earlier answers say which one they were about; an action goes to the open one, and never by itself", () =>
        {
            using var a = new Talk(mode: AssistantModes.Auto);
            a.Model.Context = AssistantTables.LeastContext;
            a.Model.Tools = _ => new AssistantToolAnswer("Le falta «cry».", [], true, 100, 5);
            var name = a.Engine.ListProjects().Single(p => p.Id == a.Project).Name;
            a.Ask("ABOUT coverage\n.", "¿qué le falta a Mando?");
            var second = a.Engine.CreateProject("Segundo");
            a.Model.Answer = (_, _) => "ASKED: x\nABOUT other\n.";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("¿y en este?", second.Id, AssistantPages.Library));
            a.Wait();
            Assert.True(a.Model.Asked[^1].Scene.Earlier is [{ Question: "¿qué le falta a Mando?", Elsewhere: var where }] && where == name, "the first request is told of it, with its project");
            var told = Told(a.Model.Tooled.Last(p => p.Tools is not null));
            Assert.True(told[0] == $"[Asked with another project open, «{name}»]\n¿qué le falta a Mando?" && told[1] == "Le falta «cry»."
                && told[2].StartsWith("¿y en este?", StringComparison.Ordinal) && told[2].Contains("The project open now is «Segundo»", StringComparison.Ordinal), "and so is the answer: " + string.Join(" / ", told));
            // Back in the first one, with the second's answer among the last three: the card asks, though the mode is «Revisión automática».
            var card = a.Card(a.Do("category \"insult\" off"));
            Assert.True(card.Steps.All(s => s.State == AssistantStepState.Waiting) && a.On("insult"), "nothing went by itself");
            for (var i = 0; i < 3; i++) a.Ask("ABOUT other\n.", "hola");
            var gone = a.Card(a.Do("category \"insult\" off"));
            a.Ended(gone.Id);
            Assert.True(!a.On("insult"), "with only this project in what it was told, it goes by itself as before");
        });

        t.Add("memory: «exclúyelos» is about the repeated files listed just before in this project, not in another", () =>
        {
            using var a = new Talk();
            a.Ask("ABOUT other\n.", "¿hay archivos repetidos?");
            var second = a.Engine.CreateProject("Segundo");
            var asked = a.Model.Asked.Count;
            a.Model.Answer = (_, _) => "ASKED: x\nABOUT other\nNo sé cuáles.";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("exclúyelos", second.Id, AssistantPages.Library));
            a.Wait();
            Assert.Equal(asked + 1, a.Model.Asked.Count, "the model reads it: no order to exclude in the second project");
        });

        t.Add("memory: a search is told what I wrote and what the earlier ones found, never what the assistant said of my project, a pasted text or its names", () =>
        {
            using var wiki = WikiTests.Wiki();
            using var a = new Talk(wiki: wiki);
            a.Engine.SetAssistantInternet(AssistantModes.Auto);
            var project = a.Engine.ListProjects().Single(p => p.Id == a.Project);
            a.Ask("ABOUT coverage\nA Mando le faltan 77 cosas secretas.", "¿qué me falta?");
            a.Model.Answer = (_, _) => "ASKED: x\nABOUT other\nLeído.";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("mira esto", a.Project, AssistantPages.Library, Pasted: "línea privada uno\nlínea privada dos"));
            a.Wait();
            a.Model.Tools = WikiTests.Model("search fake Conduit voice lines", "read fake Conduit/Voice lines");
            AskWeb(a);
            a.S.WaitUntil(() => WebDraftIn(a) is { Writing: false }, "the draft", 15);
            WaitWeb(a, w => w.Ended, "ended");
            AsksAgain(a);
            a.Engine.DiscardDraft(a.Id, WebDraftIn(a)!.Id);
            a.Engine.SetAssistantInternet(AssistantModes.Auto);
            a.Model.Tools = Script("{\"answer\": \"En la wiki de Conduit.\", \"pages\": [\"fake: Conduit/Voice lines\"]}");
            AskWeb(a, "¿de dónde podría sacar las líneas de voz del juego?");
            var web = WaitWeb(a, w => w.Ended, "ended");
            var told = Told(a.Model.Tooled[^1])[0];
            Assert.True(told.Contains("They wrote: «¿qué me falta?»", StringComparison.Ordinal) && told.Contains("«Hazme una plantilla con las frases de Conduit, de la wiki»\nYour search then ", StringComparison.Ordinal)
                && told.Contains("«Conduit/Voice lines» (Wiki fake, ", StringComparison.Ordinal) && told.Contains("[with a pasted text of 2 lines, not shown to you]", StringComparison.Ordinal)
                && told.Contains("Their message now: ¿de dónde podría sacar las líneas de voz del juego?", StringComparison.Ordinal), "my words, and the page it found: " + told);
            foreach (var prompt in a.Model.Tooled)
                foreach (var secret in new[] { project.Name, project.FolderName, "77 cosas secretas", "línea privada" }.Where(s => s.Length > 2))
                    Assert.True(prompt.Messages.All(m => !(ToolConversation.Text(m["content"]) ?? "").Contains(secret, StringComparison.OrdinalIgnoreCase)), $"«{secret}» told to the search");
            // The page an earlier search read is a source of this answer.
            var pages = a.Engine.GetAssistantConversation(a.Id).Turns[^1].Blocks.Select(b => b.Sources).FirstOrDefault(p => p is not null);
            Assert.True(web.Used == 0 && pages is [{ Title: "Conduit/Voice lines" }], "answered from the earlier search, with its page");
            // A question about the project afterwards is told what the search answered.
            a.Model.Context = AssistantTables.LeastContext;
            a.Model.Tools = _ => new AssistantToolAnswer("Vale.", [], true, 100, 5);
            a.Ask("ABOUT other\n.", "¿y en qué página era?");
            Assert.True(Told(a.Model.Tooled.Last(p => p.Tools is not null)).Any(m => m.StartsWith("(Searched the internet and answered from what it read: «En la wiki de Conduit.»", StringComparison.Ordinal)), "what the search answered");
        });

        t.Add("memory: a search that does not know the game asks me; my reply goes on with it, with the permission it had", () =>
        {
            using var wiki = WikiTests.Wiki();
            foreach (var mode in new[] { AssistantModes.Ask, AssistantModes.Auto })
            {
                using var a = new Talk(extracted: false, wiki: wiki);
                a.Engine.SetAssistantInternet(mode);
                var before = wiki.Taken().Count;
                a.Model.Fills = Goes(m => m.Contains("Their next message: «Conduit", StringComparison.Ordinal));
                a.Model.Tools = prompt => prompt.Messages.Count(m => (string?)m["role"] == "assistant") switch
                {
                    // It tries a game that is not one before it asks, as the real model once did: nothing goes out for it.
                    0 => new AssistantToolAnswer("", [new AssistantToolCall("s0", WebTools.Wikis, "{\"game\": \"test\"}")], true, 100, 5),
                    1 => new AssistantToolAnswer(AskGame, [], true, 100, 5),
                    2 => new AssistantToolAnswer("", [new AssistantToolCall("s1", WebTools.Read, "{\"wiki\": \"fake\", \"title\": \"Conduit/Voice lines\"}")], true, 100, 5),
                    _ => new AssistantToolAnswer(WikiTests.Final(prompt.Messages), [], true, 100, 20),
                };
                AskWeb(a, "hazme una plantilla con las voces del juego, de la wiki");
                if (mode == AssistantModes.Ask) a.Engine.GoWeb(a.Id, WebIn(a)!.Id);
                var question = "";
                a.S.WaitUntil(() => (question = Words(a.Engine.GetAssistantConversation(a.Id).Turns[^1])).Length > 0 && WebIn(a) is { Ended: true }, "its question");
                Assert.True(question == "¿De qué juego?" && WebIn(a) is { Requests.Count: 0, Widen: false, More: false } && wiki.Taken().Count == before, "it asks, and nothing went out");
                var asked = a.Model.Asked.Count;
                a.Engine.AskAssistant(a.Id, new AssistantAskRequest("Conduit", null, AssistantPages.Categories));
                var turn = a.Wait();
                a.S.WaitUntil(() => WebDraftIn(a) is { Writing: false }, "the draft", 15);
                var web = WaitWeb(a, w => w.Ended, "ended");
                Assert.True(turn.State == AssistantTurnState.Done && a.Model.Asked.Count == asked && web is { Asks: false, Used: 1 } && Rows(web) == "page Conduit/Voice lines Read", "the same search, with no other question: " + Rows(web));
                var turns = a.Engine.GetAssistantConversation(a.Id).Turns;
                Assert.True(turns[^2].Blocks.All(b => b.Web is null) && turns[^1].Blocks.Any(b => b.Web is not null) && turns[^1].Blocks.Any(b => b.Draft is not null), "shown in the reply's answer");
                Assert.True(Told(a.Model.Tooled[^1]) is [_, _, WebTools.NoGameText, AskGame, "Conduit", ..], "its own conversation goes on: " + string.Join(" | ", Told(a.Model.Tooled[^1])));
                AsksAgain(a);
            }
        });

        t.Add("memory: another subject ends the search that waited, one that failed or stopped does not; with the internet off my reply starts nothing", () =>
        {
            using var wiki = WikiTests.Wiki();
            using var a = new Talk(extracted: false, wiki: wiki);
            void Waits()
            {
                a.Engine.SetAssistantInternet(AssistantModes.Auto);
                a.Model.Tools = _ => new AssistantToolAnswer(AskGame, [], true, 100, 5);
                AskWeb(a, "hazme una plantilla con las voces del juego, de la wiki");
                a.S.WaitUntil(() => Words(a.Engine.GetAssistantConversation(a.Id).Turns[^1]).Length > 0 && WebIn(a) is { Ended: true }, "its question");
                // «Revisión automática» does not stay on for a search that shows nothing.
                AsksAgain(a);
            }
            a.Model.Fills = Goes(m => m.Contains("Their next message: «Conduit", StringComparison.Ordinal));
            Waits();
            // A question stopped halfway leaves it waiting.
            a.Model.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            a.Model.Answer = (_, _) => "ASKED: x\nABOUT other\nHola.";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("¿cómo exporto?", null, AssistantPages.Categories));
            a.S.WaitUntil(() => a.Model.Asked.Count > 0 && a.Model.Asked[^1].Question == "¿cómo exporto?", "the first request");
            a.Engine.CancelAssistant(a.Id);
            Assert.True(a.Wait().State == AssistantTurnState.Cancelled, "stopped");
            a.Model.Gate = null;
            var goes = GoesAsked(a);
            a.Ask("ABOUT other\nHola.", "¿cómo exporto?", global: true);
            Assert.True(GoesAsked(a) == goes + 1, "it still waited; another subject ends it");
            // Its name afterwards is a message as any other: nothing waits for it.
            var steps = a.Model.Tooled.Count;
            a.Ask("ABOUT other\nHola.", "Conduit", global: true);
            Assert.True(a.Model.Tooled.Count == steps && GoesAsked(a) == goes + 1, "nothing goes on");
            Waits();
            steps = a.Model.Tooled.Count;
            a.Engine.SetAssistantInternet(AssistantModes.Off);
            a.Ask("ABOUT other\nHola.", "Conduit", global: true);
            Assert.True(a.Model.Tooled.Count == steps && wiki.Taken().Count == 0, "switched off, it ended");
            Waits();
            a.Engine.ForgetAssistantConversation(a.Id);
            Assert.True(a.Engine.GetAssistantConversation(a.Id).Turns.Count == 0, "«+» ends it");
            a.Ask("ABOUT other\nHola.", "Conduit", global: true);
            Assert.True(a.Model.Tooled.Count == steps + 1, "only the search that asked, nothing since");
            // While one waits for my reply, a new template in «Revisión automática» does not ask first.
            Waits();
            a.Engine.SetAssistantInternet(AssistantModes.Auto);
            AskWeb(a, "hazme una plantilla con las frases de otro juego, de la wiki");
            Assert.True(WebIn(a) is { Asks: false, Auto: true }, "it goes by itself");
        });

        t.Add("memory: a message written while the search was still about to ask me is its reply when it goes on with it, and leaves it waiting when it does not", () =>
        {
            using var wiki = WikiTests.Wiki();
            foreach (var goes in new[] { true, false })
            {
                using var a = new Talk(extracted: false, wiki: wiki);
                a.Engine.SetAssistantInternet(AssistantModes.Auto);
                a.Model.Fills = Goes(m => m.Contains("Their next message: «de Conduit", StringComparison.Ordinal));
                var thinking = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                a.Model.ToolsGate = p => p.Messages.Any(m => (string?)m["role"] == "assistant") ? null : thinking.Task;
                a.Model.Tools = prompt => prompt.Messages.Any(m => (string?)m["role"] == "assistant") ? new AssistantToolAnswer("{\"answer\": \"En su página.\", \"pages\": []}", [], true, 100, 5)
                    : new AssistantToolAnswer(AskGame, [], true, 100, 5);
                AskWeb(a, "hazme una plantilla con las voces del juego, de la wiki");
                a.S.WaitUntil(() => a.Model.Tooled.Count == 1, "it thinks");
                a.Model.Answer = (_, _) => "ASKED: x\nABOUT other\nHola.";
                a.Engine.AskAssistant(a.Id, new AssistantAskRequest(goes ? "de Conduit" : "¿cómo exporto?", null, AssistantPages.Categories));
                thinking.SetResult();
                a.Wait();
                if (goes)
                {
                    a.S.WaitUntil(() => Words(a.Engine.GetAssistantConversation(a.Id).Turns[^1]).Contains("En su página", StringComparison.Ordinal), "the search went on with it");
                    Assert.True(Told(a.Model.Tooled[^1]) is [_, AskGame, "de Conduit"], "in its own conversation");
                    continue;
                }
                a.S.WaitUntil(() => Words(a.Engine.GetAssistantConversation(a.Id).Turns[0]).Contains("¿De qué juego?", StringComparison.Ordinal), "its question");
                a.Engine.AskAssistant(a.Id, new AssistantAskRequest("de Conduit", null, AssistantPages.Categories));
                a.Wait();
                a.S.WaitUntil(() => Words(a.Engine.GetAssistantConversation(a.Id).Turns[^1]).Contains("En su página", StringComparison.Ordinal), "I had not seen its question when I wrote: it still waited");
            }
        });

        t.Add("memory: a search that goes on with my reply does not keep «Revisión automática» from the next template", () =>
        {
            using var wiki = WikiTests.Wiki();
            using var a = new Talk(extracted: false, wiki: wiki);
            a.Engine.SetAssistantInternet(AssistantModes.Auto);
            a.Model.Fills = Goes(m => m.Contains("Their next message: «Conduit", StringComparison.Ordinal));
            a.Model.Tools = prompt => prompt.Messages.Count(m => (string?)m["role"] == "assistant") == 0 ? new AssistantToolAnswer(AskGame, [], true, 100, 5)
                : new AssistantToolAnswer("", [new AssistantToolCall("s1", WebTools.Read, "{\"wiki\": \"fake\", \"title\": \"Conduit/Voice lines\"}")], true, 100, 5);
            AskWeb(a, "hazme una plantilla con las voces del juego, de la wiki");
            a.S.WaitUntil(() => Words(a.Engine.GetAssistantConversation(a.Id).Turns[^1]).Contains("¿De qué juego?", StringComparison.Ordinal), "its question");
            Assert.Equal(AssistantModes.Ask, a.Engine.GetAssistant().Internet, "the setting is back as the question shows");
            var hold = new TaskCompletionSource();
            wiki.Gate = s => s.Query.GetValueOrDefault("titles") == "Conduit/Voice lines" ? hold.Task : null;
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("Conduit", null, AssistantPages.Categories));
            a.Wait();
            var first = WaitWeb(a, w => w.Requests.Any(r => r.State == AssistantWebState.Going), "the page under way");
            a.Engine.SetAssistantInternet(AssistantModes.Auto);
            AskWeb(a, "hazme otra plantilla con las voces del juego, de la wiki");
            Assert.True(WebIn(a) is { Auto: true, Asks: false } next && next.Id != first.Id, "the next one goes by itself");
            a.S.WaitUntil(() => Words(a.Engine.GetAssistantConversation(a.Id).Turns[^1]).Contains("¿De qué juego?", StringComparison.Ordinal), "and asks too");
            Assert.Equal(AssistantModes.Ask, a.Engine.GetAssistant().Internet, "and gives the setting back");
            a.Engine.SetAssistantInternet(AssistantModes.Off);
            hold.SetResult();
        });

        t.Add("memory: with two searches that asked me, my reply is for the one of the later message", () =>
        {
            using var wiki = WikiTests.Wiki();
            using var a = new Talk(extracted: false, wiki: wiki);
            a.Engine.SetAssistantInternet(AssistantModes.Ask);
            a.Model.Fills = Goes(m => m.Contains("Their next message: «de Conduit", StringComparison.Ordinal));
            var thinking = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            a.Model.ToolsGate = _ => thinking.Task;
            a.Model.Tools = prompt => prompt.Messages.Any(m => (string?)m["role"] == "assistant") ? new AssistantToolAnswer("{\"answer\": \"En su página.\", \"pages\": []}", [], true, 100, 5)
                : new AssistantToolAnswer(AskGame, [], true, 100, 5);
            AskWeb(a, "hazme una plantilla con las voces del juego, de la wiki");
            var first = WebIn(a)!.Id;
            a.Engine.GoWeb(a.Id, first);
            a.S.WaitUntil(() => a.Model.Tooled.Count == 1, "it thinks");
            // Written before the first one asks, so that one stays waiting.
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("hazme otra plantilla con los gritos del juego, de la wiki", null, AssistantPages.Categories));
            thinking.SetResult();
            a.Wait();
            var second = WebIn(a)!.Id;
            Assert.True(second != first, "a search of its own");
            a.Engine.GoWeb(a.Id, second);
            a.S.WaitUntil(() => a.Engine.GetAssistantConversation(a.Id).Turns.All(turn => Words(turn).Contains("¿De qué juego?", StringComparison.Ordinal)), "both asked");
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("de Conduit", null, AssistantPages.Categories));
            a.Wait();
            a.S.WaitUntil(() => Words(a.Engine.GetAssistantConversation(a.Id).Turns[^1]).Contains("En su página", StringComparison.Ordinal), "one goes on");
            Assert.Equal(second, a.Engine.GetAssistantConversation(a.Id).Turns[^1].Blocks.Select(b => b.Web).Single(w => w is not null)!.Id, "the later one");
        });

        t.Add("memory: right after a search, a message that goes on with it searches, with a question of its own; one about anything else, or later, does not", () =>
        {
            using var wiki = WikiTests.Wiki();
            using var a = new Talk(extracted: false, wiki: wiki);
            a.Engine.SetAssistantInternet(AssistantModes.Ask);
            a.Model.Fills = Goes(m => m.Contains("Their next message: «¿y las de Lifeline?»", StringComparison.Ordinal));
            a.Model.Tools = Script("{\"answer\": \"Hay una página.\", \"pages\": []}");
            AskWeb(a, "¿qué frases de Conduit hay en la wiki?");
            a.Engine.GoWeb(a.Id, WebIn(a)!.Id);
            WaitWeb(a, w => w.Ended, "ended");
            a.Ask("ABOUT other\nHola.", "¿y las de Lifeline?", global: true);
            Assert.True(GoesAsked(a) == 1 && WebIn(a) is { Asks: true }, "it asks whether to search again");
            a.Engine.GoWeb(a.Id, WebIn(a)!.Id);
            WaitWeb(a, w => w.Ended, "ended");
            Assert.True(Told(a.Model.Tooled[^1])[0].Contains("«¿qué frases de Conduit hay en la wiki?»", StringComparison.Ordinal), "with what came before");
            a.Ask("ABOUT other\nHola.", "gracias", global: true);
            Assert.True(GoesAsked(a) == 2 && a.Engine.GetAssistantConversation(a.Id).Turns[^1].Blocks.All(b => b.Web is null), "no");
            a.Ask("ABOUT other\nHola.", "¿y las de Lifeline?", global: true);
            Assert.True(GoesAsked(a) == 2, "the search is not the question before it any more: not asked");
            AskWeb(a, "¿qué frases de Conduit hay en la wiki?");
            a.Engine.GoWeb(a.Id, WebIn(a)!.Id);
            WaitWeb(a, w => w.Ended, "ended");
            a.Do("language es");
            Assert.True(GoesAsked(a) == 2, "an action is never taken for it");
            AskWeb(a, "¿qué frases de Conduit hay en la wiki?");
            a.Engine.SkipWeb(a.Id, WebIn(a)!.Id);
            a.Ask("ABOUT other\nHola.", "¿y las de Lifeline?", global: true);
            Assert.True(GoesAsked(a) == 2, "«No buscar»: there was no search to go on with");
        });
    }
}
