using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using Setup = CrossVoiceClipper.Tests.ExtractionTests.Setup;

namespace CrossVoiceClipper.Tests;

/// <summary>M8 with M7.2 (D255, D256): the assistant. The turn in front of the model; the grammar, its reader and the answer's text; the summary without
/// figures and the figures Clipper counts; every action's check, its card, what it does and its «Deshacer»; the permission modes; deletion on a
/// card of its own; and how long a model loaded for a question stays. The language model is a fake that writes what the grammar allows.</summary>
static partial class AssistantTests
{
    /// <summary>A model that answers what a test tells it: the first request in the grammar's text, and the second one freely. A test that only cares about the first
    /// writes its words under the topic, as M8's did, and the second request says them.</summary>
    internal sealed class FakeAssistant : IAssistantModel
    {
        public Func<AssistantScene, string, string> Answer { get; set; } = (_, _) => "ASKED: hello\nABOUT other\nHola.";
        /// <summary>What the second request writes, or null for the words under the first one's topic.</summary>
        public Func<AssistantChatPrompt, string?>? Says { get; set; }
        public readonly List<(AssistantScene Scene, string Question)> Asked = [];
        public readonly List<AssistantChatPrompt> Talked = [];
        public TaskCompletionSource? Gate { get; set; }
        /// <summary>Holds the second request once it has written half of its answer.</summary>
        public TaskCompletionSource? Half { get; set; }
        /// <summary>The turn both requests go under, as the real one's.</summary>
        public LlmTurn? Turn { get; set; }
        /// <summary>What the real one does before it asks: the model loaded, through the Engine.</summary>
        public Func<CancellationToken, Task>? Load { get; set; }
        public int Context { get; set; }
        string _words = "";

        sealed class Free : IDisposable
        {
            public void Dispose() { }
        }

        public async Task<IDisposable> EnterAsync(CancellationToken cancellation)
        {
            var held = Turn is null ? new Free() : await Turn.EnterAsync(LlmTurn.Person, cancellation);
            if (Load is { } load) await load(cancellation);
            return held;
        }

        public async Task<AssistantAnswer> AskAsync(AssistantScene scene, string question, bool whole, CancellationToken cancellation)
        {
            lock (Asked) Asked.Add((scene, question));
            if (Gate is { } gate) await gate.Task.WaitAsync(cancellation);
            var answer = Answer(scene, question);
            var words = answer.Split('\n').SkipWhile(l => !l.StartsWith("ABOUT ", StringComparison.Ordinal) && !l.StartsWith("CANNOT ", StringComparison.Ordinal)).Skip(1);
            _words = string.Join('\n', words);
            return new AssistantAnswer(answer, 100, 0, 20);
        }

        /// <summary>What it answers to a request of a template's draft, and the ones it was asked.</summary>
        public Func<AssistantForm, string> Fills { get; set; } = AssistantDraftTests.Written;
        /// <summary>M9: what it answers to Clipper's own short questions: whether an answer speaks of a card that is not there, what a search is for, which facts their page does not show, and
        /// which characters one actor plays.</summary>
        public Func<AssistantForm, string>? Checks { get; set; }
        public readonly List<AssistantForm> Filled = [];
        /// <summary>The answers that end at the limit of what can be written.</summary>
        public Func<AssistantForm, bool> Cut { get; set; } = _ => false;

        /// <summary>A list has no more categories than its schema lets the real model write.</summary>
        static string Within(AssistantForm form, string answer)
        {
            if (form.Kind != AssistantForm.List || (int?)form.Schema?["properties"]?["categories"]?["maxItems"] is not { } most) return answer;
            try
            {
                if (JsonNode.Parse(answer) is not JsonObject list || list["categories"] is not JsonArray items || items.Count <= most) return answer;
                while (items.Count > most) items.RemoveAt(items.Count - 1);
                return list.ToJsonString();
            }
            catch (JsonException) { return answer; }
        }

        /// <summary>Holds each request of a draft of this kind until it is let go.</summary>
        public Func<AssistantForm, Task?>? FillGate { get; set; }

        public async Task<AssistantAnswer> FillAsync(AssistantForm form, CancellationToken cancellation)
        {
            lock (Filled) Filled.Add(form);
            if (FillGate?.Invoke(form) is { } gate) await gate.WaitAsync(cancellation);
            var said = form.Kind switch
            {
                AssistantForm.Claims or AssistantForm.WebFacts or AssistantForm.WebTie => Checks?.Invoke(form) ?? "none",
                AssistantForm.Where => Checks?.Invoke(form) is WebFacts.InFiles ? WebFacts.InFiles : WebFacts.OutThere,
                AssistantForm.FileAction => Checks?.Invoke(form) is AssistantFileWords.Remove ? AssistantFileWords.Remove : AssistantFileWords.Unclear,
                AssistantForm.WebPurpose => Checks?.Invoke(form) ?? "lines",
                _ => Within(form, Fills(form)),
            };
            return new AssistantAnswer(said, 100, 0, 20, !Cut(form));
        }

        /// <summary>M6.2 (D274): what it does with its tools in each step, the steps it was asked (with the conversation as it was then), and what holds a step until it is let go.</summary>
        public Func<AssistantToolsPrompt, AssistantToolAnswer> Tools { get; set; } = _ => new AssistantToolAnswer("{\"nothing\": \"No page.\"}", [], true);
        public readonly List<AssistantToolsPrompt> Tooled = [];
        public Func<AssistantToolsPrompt, Task?>? ToolsGate { get; set; }

        public async Task<AssistantToolAnswer> ToolsAsync(AssistantToolsPrompt prompt, CancellationToken cancellation)
        {
            lock (Tooled) Tooled.Add(prompt with { Messages = [.. prompt.Messages.Select(m => (System.Text.Json.Nodes.JsonObject)m.DeepClone())] });
            if (ToolsGate?.Invoke(prompt) is { } gate) await gate.WaitAsync(cancellation);
            cancellation.ThrowIfCancellationRequested();
            return Tools(prompt);
        }

        /// <summary>The sections it picks for a question, by their numbers.</summary>
        public Func<string, string> Picks { get; set; } = _ => "0";

        public Task<AssistantAnswer> PickAsync(IReadOnlyList<AssistantMessage> messages, CancellationToken cancellation) => Task.FromResult(new AssistantAnswer(Picks(messages[^1].Content), 100, 0, 3));

        public async Task<AssistantAnswer> TalkAsync(AssistantChatPrompt prompt, Action<string> wrote, CancellationToken cancellation)
        {
            lock (Talked) Talked.Add(prompt);
            var text = Says?.Invoke(prompt) ?? (_words == "-" ? "" : _words.StartsWith('[') ? _words : "[0]\n" + _words);
            for (var i = 0; i < text.Length; i += 7)
            {
                if (i >= text.Length / 2 && Half is { } half) await half.Task.WaitAsync(cancellation);
                cancellation.ThrowIfCancellationRequested();
                wrote(text[i..Math.Min(text.Length, i + 7)]);
            }
            return new AssistantAnswer(text, 100, 0, 20);
        }
    }

    internal sealed class Talk : IDisposable
    {
        public readonly FakeAssistant Model = new();
        public readonly Setup S;
        public readonly Guid Id = Guid.NewGuid();
        public Guid Mando;
        public Guid Item;

        /// <param name="wiki">M6.2: the fake wiki on this PC, the only one Clipper may read.</param>
        /// <param name="images">D292: whether the model reads images (<see cref="AssistantImageStates"/>), in place of its reader on disk.</param>
        /// <param name="ability">Null for what the active model may do, by its file, as in Clipper (D296's tests choose the model with <see cref="Use"/>).</param>
        public Talk(bool extracted = true, string? ability = "alone", string mode = AssistantModes.Ask, bool? converses = true, WikiTests.FakeWiki? wiki = null, string? images = null,
            IPhraseComposer? composer = null)
        {
            S = new Setup(composer: composer, assistant: new AssistantOptions
            {
                Model = Model, Ability = ability, Converses = converses, Wikis = wiki?.Sites, WikiLoopback = wiki is not null, WikiTimeout = wiki is null ? null : TimeSpan.FromSeconds(3), Images = images,
                // D283: Wikidata, Steam and any wiki by its host, on the same fake server.
                AnyWiki = wiki is not null,
                WikidataApi = wiki is null ? "https://www.wikidata.org/w/api.php" : $"http://127.0.0.1:{wiki.Port}/wikidata/w/api.php",
                SteamStore = wiki is null ? "https://store.steampowered.com" : $"http://127.0.0.1:{wiki.Port}/steamstore",
                SteamCommunity = wiki is null ? "https://steamcommunity.com" : $"http://127.0.0.1:{wiki.Port}/steamcommunity",
                GitHubApi = $"http://127.0.0.1:{wiki?.Port ?? 9}/github",
            });
            S.English();
            if (extracted)
            {
                (_, Item, Mando) = S.MandoFile("ep1", ExtractionTests.MandoLines());
                S.Engine.StartExtraction(S.Project);
                S.WaitDone();
            }
            if (mode != AssistantModes.Ask) S.Engine.SetAssistantMode(mode);
        }

        public ClipperEngine Engine => S.Engine;
        public Guid Project => S.Project;

        /// <summary>Another language model of the catalog is the active one, whether its file is on this PC or not.</summary>
        public void Use(string llm) => new CrossVoiceClipper.Engine.Infrastructure.Storage.AppStore(S.W.Data)
            .Set((CrossVoiceClipper.Engine.Infrastructure.Storage.AppStore.KeyActiveLlm, llm));

        public AssistantTurnDto Wait(int seconds = 10)
        {
            AssistantTurnDto? turn = null;
            S.WaitUntil(() => (turn = Engine.GetAssistantConversation(Id).Turns[^1]).State is AssistantTurnState.Done or AssistantTurnState.Failed or AssistantTurnState.Cancelled, "the answer", seconds);
            return turn!;
        }

        /// <summary>Asks with the model answering <paramref name="reply"/>, and gives the finished turn.</summary>
        public AssistantTurnDto Ask(string reply, string question = "hazlo", bool global = false, string? clip = null, string? page = AssistantPages.Library)
        {
            Model.Answer = (_, _) => "ASKED: x\n" + reply;
            // The turn before is done a moment before the conversation takes another question.
            S.WaitUntil(() =>
            {
                try { Engine.AskAssistant(Id, new AssistantAskRequest(question, global ? null : Project, page, clip)); }
                catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantNotReady && ex.Args.GetValueOrDefault("reason") == "busy") { return false; }
                return true;
            }, "the question taken");
            return Wait();
        }

        public AssistantTurnDto Do(params string[] commands) => Ask("DO\n" + string.Join("\n", commands));

        public AssistantCardDto Card(AssistantTurnDto turn) => turn.Blocks.Single(b => b.Card is not null).Card!;

        /// <summary>The card as it is now, after its steps ended.</summary>
        public AssistantCardDto Run(AssistantCardDto card, AssistantRunRequest? request = null)
        {
            Engine.RunAssistantCard(Id, card.Id, request ?? new AssistantRunRequest());
            return Ended(card.Id);
        }

        public AssistantCardDto Ended(Guid card)
        {
            AssistantCardDto? now = null;
            S.WaitUntil(() => (now = Now(card)).Steps.All(s => s.State is not (AssistantStepState.Running or AssistantStepState.Waiting)), "the card's steps", 20);
            return now!;
        }

        public AssistantCardDto Now(Guid card) => Engine.GetAssistantConversation(Id).Turns.SelectMany(t => t.Blocks).Select(b => b.Card).First(c => c?.Id == card)!;

        public AssistantStepDto Undo(AssistantCardDto card, int step = 0)
        {
            Engine.UndoAssistantStepAsync(Id, card.Steps[step].Id).GetAwaiter().GetResult();
            return Now(card.Id).Steps[step];
        }

        /// <summary>The one refusal of an answer: its text's key.</summary>
        public string Refusal(params string[] commands)
        {
            var turn = Do(commands);
            Assert.True(turn.Blocks.All(b => b.Card is null), "no card: " + string.Join(", ", turn.Blocks.Select(b => b.Text?.Key)));
            return turn.Blocks.First(b => b.Text is not null).Text!.Key;
        }

        public ProjectCategoriesDto Settings => Engine.GetProjectCategories(Project);
        public bool On(string category) => Settings.Categories.Single(c => c.Category.Id == category).Enabled;

        public void Dispose() => S.Dispose();
    }

    static AssistantScene Scene(string language = "es", IReadOnlyList<string>? clip = null) => LiveAssistant.Scene("project", language) with { Clip = clip ?? LiveAssistant.Scene("project", language).Clip };

    /// <summary>The model's words of an answer as plain text; empty when it has none.</summary>
    internal static string Words(AssistantTurnDto turn) => turn.Blocks.FirstOrDefault(b => b.Lines is not null)?.Lines is { } lines ? RichLines.Plain(lines) : "";

    static void Gone(Action action, string what)
    {
        try { action(); }
        catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantGone) { return; }
        throw new Exception($"{what}: expected {ErrorCodes.AssistantGone}");
    }

    [GeneratedRegex("\"(Assistant\\.[A-Za-z]+(?:\\.[A-Za-z]+)*)\"")]
    private static partial Regex KeyLiteral();

    public static void Register(TestRunner t)
    {
        // ------------------------------------------------------------------ the turn

        t.Add("assistant: one request at a time, a person's before the queue's next one, and each in the order it came", async () =>
        {
            var turn = new LlmTurn();
            var order = new List<string>();
            var first = await turn.EnterAsync(LlmTurn.Queue, CancellationToken.None);
            Assert.True(turn.QueueWorking && turn.Busy, "the queue's request is going on");
            async Task Take(string name, bool person)
            {
                using var mine = await turn.EnterAsync(person, CancellationToken.None);
                lock (order) order.Add(name);
                await Task.Delay(5);
            }
            var tasks = new List<Task> { Take("queue 1", LlmTurn.Queue), Take("queue 2", LlmTurn.Queue), Take("question 1", LlmTurn.Person), Take("question 2", LlmTurn.Person) };
            Assert.Equal(4, turn.Count, "all four wait");
            first.Dispose();
            first.Dispose();
            await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal("question 1, question 2, queue 1, queue 2", string.Join(", ", order), "the order");
            Assert.True(!turn.Busy && !turn.QueueWorking && turn.Count == 0, "free at the end");
        });

        t.Add("assistant: a cancelled question leaves the line at once and nobody waits for it", async () =>
        {
            var turn = new LlmTurn();
            var going = await turn.EnterAsync(LlmTurn.Queue, CancellationToken.None);
            using var stop = new CancellationTokenSource();
            var question = turn.EnterAsync(LlmTurn.Person, stop.Token);
            var next = turn.EnterAsync(LlmTurn.Queue, CancellationToken.None);
            stop.Cancel();
            try { await question.WaitAsync(TimeSpan.FromSeconds(5)); throw new Exception("the question went on"); }
            catch (OperationCanceledException) { }
            Assert.Equal(1, turn.Count, "only the queue's next one waits");
            going.Dispose();
            using var mine = await next.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(turn.QueueWorking, "the queue goes on");
        });

        t.Add("assistant: the queue's classifications go together up to what the model answers; a question goes alone, before the next ones, and nobody passes the first", async () =>
        {
            var turn = new LlmTurn();
            Task<IDisposable> Batch() => turn.EnterAsync(LlmTurn.Queue, CancellationToken.None, together: true);
            var first = await Batch();
            var second = Batch();
            Assert.True(!second.IsCompleted, "one at a time until a model is loaded");
            turn.Together = 3;
            await second.WaitAsync(TimeSpan.FromSeconds(5));
            var third = await Batch().WaitAsync(TimeSpan.FromSeconds(5));
            var fourth = Batch();
            var question = turn.EnterAsync(LlmTurn.Person, CancellationToken.None);
            Assert.True(turn.QueueWorking && turn.Count == 2, "three at the same time; the fourth and the question wait");
            first.Dispose();
            third.Dispose();
            Assert.True(turn.Count == 2 && !question.IsCompleted && !fourth.IsCompleted, "the question waits for the ones being answered, and the fourth for the question");
            (await second).Dispose();
            var mine = await question.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(turn.Busy && !turn.QueueWorking && !fourth.IsCompleted, "the question goes alone");
            // A request of the queue's that goes alone keeps its place: the batch behind it does not pass.
            var alone = turn.EnterAsync(LlmTurn.Queue, CancellationToken.None);
            mine.Dispose();
            var going = await fourth.WaitAsync(TimeSpan.FromSeconds(5));
            var fifth = Batch();
            Assert.True(!alone.IsCompleted && !fifth.IsCompleted, "neither beside the fourth");
            going.Dispose();
            (await alone.WaitAsync(TimeSpan.FromSeconds(5))).Dispose();
            var last = await fifth.WaitAsync(TimeSpan.FromSeconds(5));
            // A question given up lets through the batches it was holding.
            using var stop = new CancellationTokenSource();
            var given = turn.EnterAsync(LlmTurn.Person, stop.Token);
            var held = Batch();
            Assert.True(!held.IsCompleted, "behind the question");
            stop.Cancel();
            using var through = await held.WaitAsync(TimeSpan.FromSeconds(5));
            last.Dispose();
            try { await given.WaitAsync(TimeSpan.FromSeconds(5)); throw new Exception("the question went on"); }
            catch (OperationCanceledException) { }
            Assert.Equal(0, turn.Count, "nobody is left waiting");
        });

        // ------------------------------------------------------------------ the language

        t.Add("assistant: the grammar offers the project's names, «?» for the rest, and no figure in the answer's words", () =>
        {
            var scene = Scene();
            var grammar = AssistantLanguage.Grammar(scene);
            Assert.True(grammar.StartsWith("root ::= asked ( about | do | cannot )\n", StringComparison.Ordinal), "the three ways to answer");
            Assert.True(grammar.Contains("s-category ::= \"\\\"yes\\\"\" | ", StringComparison.Ordinal) && grammar.Contains("s-voice ::= \"\\\"Mando\\\"\" | \"\\\"Cara Dune\\\"\"", StringComparison.Ordinal)
                && grammar.Contains("| \"?\" s-text", StringComparison.Ordinal), "names and the way out");
            var words = grammar.Split('\n').Single(l => l.StartsWith("words ::= ", StringComparison.Ordinal));
            Assert.True(!words.Contains("0-9") && words.Contains("\"S01E01.mkv\"") && words.Contains("\"WAV 48 kHz\""), "digits only inside names: " + words);
            Assert.True(grammar.Split('\n').All(l => l.Length == 0 || l.Contains(" ::= ")), "one rule per line, which llama.cpp needs");
            var outside = AssistantLanguage.Grammar(LiveAssistant.Scene("global", "es"));
            Assert.True(!outside.Contains("\"extract\"") && !outside.Contains("s-voice") && outside.Contains("\"create project \"") && outside.Contains("\"no project\""), "outside a project, only what needs none");
            var quoted = AssistantLanguage.Grammar(scene with { Voices = ["El \"Jefe\"", "Línea\nrota"] });
            Assert.True(quoted.Contains("\"\\\"El 'Jefe'\\\"\"") && quoted.Contains("Línea rota"), "a name cannot close its quotes or its line");
        });

        t.Add("assistant: every command is read back as it was written, unknown names apart", () =>
        {
            string[] lines =
            [
                "category \"insult\" off", "all categories on", "noise reduction as in Settings", "even volume on", "automatic composition off", "use template \"Squire Boy\"", "pause", "resume",
                "extract", "cancel extraction", "retry failed files", "extract again file \"S01E04.mkv\"", "reclassify", "approve the doubtful clips of \"Mando\" in \"follow\" saying \"come\"",
                "reject this clip", "recover the rejected clips of \"Grogu\"", "change this clip to character \"Grogu\" category \"laugh\"", "phrase \"I can bring you in warm\" is said by \"Mando\"",
                "file \"S01E02.mkv\" is all \"Mando\"", "export \"FLAC\" of \"Mando\"", "add link \"https://youtu.be/x\"", "add files or folder", "retry source \"Tráiler\"", "source \"Tráiler\" language es",
                "add character \"Kuiil\"", "rename character \"Mando\" to \"Din\"", "strictness of \"Grogu\" very lenient", "create project \"Dune\" with template \"Squire Boy\"", "rename project \"Futurama\" to \"F\"",
                "open project \"Futurama\"", "create template \"T\" copying \"Squire Boy\"", "rename template \"Tarkov PMC\" to \"T\"", "add category \"Medic\" to template \"Squire Boy\"", "default noise reduction off",
                "default even volume on", "default automatic composition on", "longest clip 15 seconds", "use model \"Qwen 3.5 4B\"", "free the model's memory", "extra memory 4 GB", "interface in English",
                "show the doubtful clips of \"Mando\"", "go to project settings", "delete project \"Futurama\"", "remove source \"Tráiler\"", "delete character \"Grogu\"", "delete template \"Tarkov PMC\"",
                "remove files starting with \"[TMP]\"", "exclude files not ending with \"720p\"", "remove category \"cry\" from template \"Squire Boy\"", "delete model \"Llama 3 8B\"", "redo the library keeping what I reviewed of \"Mando\"", "redo the composed phrases",
            ];
            var seen = new HashSet<string>();
            foreach (var line in lines)
            {
                var command = AssistantLanguage.ReadCommand(line) ?? throw new Exception($"«{line}» was not read");
                seen.Add(command.Verb);
                Assert.Equal(line, AssistantLanguage.Write(command), "written back");
                Assert.True(command.Unknown.Count == 0, line);
            }
            var untried = AssistantVerbs.All.Select(v => v.Id).Except(seen).ToList();
            Assert.True(untried.Count == 0, "every verb tried: " + string.Join(", ", untried));
            var unknown = AssistantLanguage.ReadCommand("category ?\"recargar\" off")!;
            Assert.True(unknown.Unknown.SetEquals(["category"]) && unknown["category"] == "recargar", "a name that is not there, in my words");
            Assert.True(AssistantLanguage.ReadCommand("delete everything") is null && AssistantLanguage.ReadCommand("approve the doubtful clips of \"Man") is null, "nothing else is a command");
            Assert.True(AssistantVerbs.Deletes.All(d => !AssistantVerbs.Undoable.Contains(d) && !AssistantVerbs.Opens.Contains(d)), "what deletes never goes by itself");
        });

        t.Add("assistant: an answer cut at the token limit loses only its last line, and one that is not an answer is none", () =>
        {
            var cut = AssistantLanguage.Read("ASKED: two things\nDO\ncategory \"insult\" off\nremove source \"Trá", "es")!;
            Assert.True(cut.Kind == AssistantReplyKind.Do && cut.Commands.Count == 1, "the whole command stays");
            Assert.True(AssistantLanguage.Read("ASKED: x\nDO\nremove", "es") is null && AssistantLanguage.Read("Hola", "es") is null, "nothing to read");
            var hand = AssistantLanguage.Read("ASKED: cover\nCANNOT by hand in summary", "es")!;
            Assert.True(hand is { Kind: AssistantReplyKind.Cannot, Reason: AssistantReasons.ByHand, Page: "summary" }, "a reason with its page");
            var about = AssistantLanguage.Read("ASKED: x\nABOUT coverage of \"Mando\"\nLe falta «cry».", "es")!;
            Assert.True(about is { Topic: "coverage", Voice: "Mando", Text: "Le falta «cry»." }, "a topic with its character");
        });

        t.Add("assistant: a sentence with a quantity in words, a hole where a figure was meant or its own instructions is left out", () =>
        {
            Assert.Equal("Mando va bien.", AssistantLanguage.Clean("Mando va bien. Tiene tres clips dudosos.", "es"), "a number in words");
            Assert.Equal("You can review them once you finish.", AssistantLanguage.Clean("You can review them once you finish. Two files failed.", "en"), "«once» is not a number in English");
            Assert.Equal("Está en pausa.", AssistantLanguage.Clean("Está en pausa. Quedan ? archivos. Usa GB de memoria.", "es"), "holes");
            Assert.Equal("", AssistantLanguage.Clean("DATA does not say how many clips there are.", "en"), "its instructions");
            Assert.Equal("", AssistantLanguage.Clean("-", "es"), "nothing to say");
            Assert.Equal("Uno está claro.", AssistantLanguage.Clean("Uno está claro. Y el otro no tie", "es"), "cut at the limit");
        });

        t.Add("assistant: a name is found as people write it, and never when two could be meant", () =>
        {
            string[] names = ["Cara Dune", "Mando", "Tráiler", "Temporada 1", "Temporada 2"];
            Assert.Equal("Tráiler", AssistantLanguage.Resolve("trailer", names), "accents and case");
            Assert.Equal("Cara Dune", AssistantLanguage.Resolve("cara", names), "part of it");
            Assert.True(AssistantLanguage.Resolve("temporada", names) is null && AssistantLanguage.Resolve("Grogu", names) is null && AssistantLanguage.Resolve("", names) is null, "two, none or nothing");
        });

        t.Add("assistant: the prompt holds long lists in 4,096 tokens, and keeps the names the question says", () =>
        {
            var many = Enumerable.Range(1, 900).Select(i => $"Episode {i:000} of the very long season.mkv").ToList();
            var scene = Scene() with { Files = many, Sources = many, Projects = [.. Enumerable.Range(1, 200).Select(i => $"Project number {i}")],
                Earlier = [new(new string('a', 900), new string('b', 900)), new("¿y Mando?", "Le falta cry.")] };
            var user = AssistantLanguage.User(scene, "vuelve a extraer el episode 777");
            Assert.True(user.Length <= AssistantLanguage.SmallData && user.Contains("Episode 777") && user.Contains("and more"), $"short, with the one asked ({user.Length})");
            // The measurement read the instructions at 3.85 characters a token; lists of names run at about 3.
            Assert.True(AssistantLanguage.System(scene).Length / 3.85 + AssistantLanguage.SmallData / 3.0 + AssistantLanguage.AnswerTokens < 4096, $"within 4,096 tokens ({AssistantLanguage.System(scene).Length})");
            var huge = AssistantLanguage.User(scene with { Summary = [.. Enumerable.Repeat(new string('x', 900), 40)], Clip = [new string('y', 3000)] }, new string('q', 1200));
            Assert.True(huge.Length <= AssistantLanguage.SmallData + 20 && huge.EndsWith(new string('q', 1200) + "»", StringComparison.Ordinal) && huge.Contains("END OF DATA"), $"whatever the project ({huge.Length}), the question whole");
            Assert.True(AssistantLanguage.User(scene, "hola", AssistantLanguage.LargeData).Length > AssistantLanguage.SmallData, "a larger context gets more of it");
        });

        t.AddWindows("assistant: every text the Engine chooses is in both catalogs", () =>
        {
            var root = new DirectoryInfo(AppContext.BaseDirectory);
            while (root is not null && !File.Exists(Path.Combine(root.FullName, "CrossVoiceClipper.slnx"))) root = root.Parent;
            var catalogs = new[] { "Strings.resx", "Strings.es.resx" }.Select(f => XDocument.Load(Path.Combine(root!.FullName, "src", "CrossVoiceClipper.Desktop", "Localization", f)).Root!.Elements("data")
                .Select(d => (string)d.Attribute("name")!).ToHashSet()).ToList();
            var source = string.Concat(Directory.GetFiles(Path.Combine(root!.FullName, "src", "CrossVoiceClipper.Engine", "Application"), "ClipperEngine.Assistant*.cs").Select(File.ReadAllText));
            var used = KeyLiteral().Matches(source).Select(m => m.Groups[1].Value).ToHashSet();
            foreach (Match m in Regex.Matches(source, @"Refuse\(""([A-Za-z.]+[a-z])""")) used.Add("Assistant.Refuse." + m.Groups[1].Value);
            foreach (Match m in Regex.Matches(source, @"Button\(""([A-Za-z]+)""\)")) used.Add("Assistant.Button." + m.Groups[1].Value);
            // The ones built at run time.
            foreach (var kind in new[] { "Category", "CategoryIn", "Voice", "Template", "Source", "File", "Model", "Project", "Profile" }) used.UnionWith(["Assistant.Refuse.Which." + kind, "Assistant.Refuse.NotFound." + kind]);
            foreach (var what in new[] { "Approve", "Reject", "Recover", "Change" }) used.UnionWith([$"Assistant.Do.{what}.Title", $"Assistant.Do.{what}.Done", "Assistant.Button." + what]);
            foreach (var step in VoiceStrictness.Steps) used.Add("Assistant.Strict." + char.ToUpperInvariant(step.Key[0]) + step.Key[1..]);
            foreach (var reason in ClipReasons.All) used.Add("Clips.Reason." + char.ToUpperInvariant(reason[0]) + reason[1..]);
            foreach (var mode in new[] { AssistantModes.Off, AssistantModes.Ask, AssistantModes.Auto }) used.UnionWith(["Assistant.Mode." + mode, $"Assistant.Mode.{mode}.Text"]);
            // M9.2: what a search says before it goes, asking or by itself.
            foreach (var search in new[] { "Assistant.Web.Search", "Assistant.Web.Facts.Search", "Assistant.Web.GitHub.Search" })
                if (used.Remove(search)) used.UnionWith([search + ".Ask", search + ".Auto"]);
            Assert.True(used.Count > 200, $"keys found ({used.Count})");
            foreach (var catalog in catalogs)
            {
                var missing = used.Where(k => !catalog.Contains(k) && !catalog.Contains(k + ".One") && !catalog.Contains(k + ".Title")).ToList();
                Assert.True(missing.Count == 0, "missing: " + string.Join(", ", missing));
            }
        });

        // ------------------------------------------------------------------ questions

        t.Add("assistant: the model is told of the project without a figure, and Clipper counts them", () =>
        {
            using var a = new Talk();
            var turn = a.Ask("ABOUT coverage of \"Mando\"\nA Mando le faltan casi todas.", "¿qué le falta a Mando?");
            var (scene, question) = a.Model.Asked.Single();
            Assert.Equal("¿qué le falta a Mando?", question, "the question");
            Assert.True(scene.Voices.SequenceEqual(["Mando"]) && scene.Categories.Contains("follow") && scene.Files.SequenceEqual(["ep1.mkv"]) && scene.Project == "Mandalorian" && scene.Page == "library", "what it can name");
            var names = scene.Files.Concat(scene.Models).Concat(scene.Templates).Concat(scene.Profiles).ToList();
            foreach (var line in scene.Summary)
            {
                var without = names.Aggregate(line, (text, name) => text.Replace(name, ""));
                Assert.True(!without.Any(char.IsDigit), "no figure for the model: " + line);
            }
            Assert.True(scene.Summary.Any(l => l.StartsWith("\"Mando\": ", StringComparison.Ordinal) && l.Contains("clips only of \"")) && scene.Summary.Any(l => l == "Extraction: finished, nothing left"), string.Join(" | ", scene.Summary));
            Assert.Equal("A Mando le faltan casi todas.", Words(turn), "the model's words first");
            var library = a.Engine.GetClips(a.Project);
            var published = library.Clips.Count(c => c.State == ClipState.Published && c.VoiceId == a.Mando && c.CategoryId is not null);
            var figures = turn.Blocks[1].Figures!;
            Assert.Equal(published.ToString(), figures.Heading!.Values!["clips"].Text, "the same count as the Library's grid");
            Assert.True(figures.Cells.Count == 6 && figures.Cells.All(c => c.Empty && c.Value.Values!["value"].Text == "0"), "the ones with the fewest first");
            var doubtful = library.Clips.Count(c => c.State == ClipState.Pending);
            var see = figures.Links.First();
            Assert.True(see.Place is { Page: AssistantPages.Library, State: ClipState.Pending } && see.Place.VoiceId == a.Mando && see.Text.Values!["count"].Text == doubtful.ToString(), "the doubtful ones, one click away");
            // A category the question names is shown even when it is not among the scarce ones.
            var help = a.Ask("ABOUT coverage\n-", "¿cuántos tiene Mando en follow?");
            Assert.True(help.Blocks.Single().Figures!.Cells[0].Name.Values!["value"].Text == "follow" && !help.Blocks.Single().Figures!.Cells[0].Empty, "the one asked first, with no words");
        });

        t.Add("assistant: every topic has its figures, inside a project and outside", () =>
        {
            using var a = new Talk();
            foreach (var topic in AssistantTopics.All.Select(x => x.Id).Where(x => x is not (AssistantTopics.Clip or AssistantTopics.Other)))
            {
                var turn = a.Ask($"ABOUT {topic}\n-");
                var figures = turn.Blocks.Single().Figures ?? throw new Exception(topic + " has no figures");
                Assert.True(figures.Heading is not null || figures.Rows.Count > 0, topic);
                Assert.True(figures.Links.Count > 0 || topic == AssistantTopics.Failures, topic + " leads somewhere");
            }
            foreach (var topic in new[] { AssistantTopics.Projects, AssistantTopics.Settings, AssistantTopics.Models })
                Assert.True(a.Ask($"ABOUT {topic}\n-", global: true).Blocks.Single().Figures is not null, topic + " outside a project");
            Assert.Equal("Assistant.Say.Unknown", a.Ask("ABOUT other\n-").Blocks.Single().Text!.Key, "nothing to say and nothing to count");
        });

        t.Add("assistant: the open clip goes as data, with its reasons in words, and only while it is there", () =>
        {
            using var a = new Talk();
            var maybe = a.Engine.GetClips(a.Project).Clips.Single(c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            a.Ask("ABOUT clip\nLa comprobación no confirmó la categoría.", clip: maybe.Id);
            var clip = a.Model.Asked[^1].Scene.Clip!;
            Assert.True(clip[0].Contains("Maybe follow the river") && clip[1].Contains("\"Mando\"") && clip[1].EndsWith("doubtful", StringComparison.Ordinal) && clip.Any(l => l.Contains("the category is not clear")), string.Join(" | ", clip));
            a.Ask("ABOUT other\nHola.", clip: "gone");
            Assert.True(a.Model.Asked[^1].Scene.Clip is null, "a clip that is gone is no clip");
        });

        t.Add("assistant: the earlier questions go with the next one, those of another project with its name (D297)", () =>
        {
            using var a = new Talk();
            a.Ask("ABOUT coverage\nLe falta «cry».", "¿qué falta?");
            var card = a.Card(a.Do("category \"insult\" off"));
            a.Run(card);
            a.Ask("ABOUT other\nHola.", global: true);
            var name = a.Engine.ListProjects().Single(p => p.Id == a.Project).Name;
            Assert.True(a.Model.Asked[^1].Scene.Earlier is { Count: 2 } there && there.All(e => e.Elsewhere == name), "outside the project, as that project's");
            a.Ask("ABOUT other\nHola.");
            var earlier = a.Model.Asked[^1].Scene.Earlier!;
            Assert.True(earlier.Count == 3 && earlier[0] is { Answer: "Le falta «cry».", Elsewhere: null } && earlier[1] is { Answer: "category \"insult\" off (done)", Elsewhere: null }
                && earlier[2] is { Answer: "Hola.", Elsewhere: "" }, string.Join(" | ", earlier.Select(e => $"{e.Elsewhere} {e.Answer}")));
            a.Undo(card);
            a.Ask("ABOUT other\nHola.");
            Assert.True(a.Model.Asked[^1].Scene.Earlier!.Any(e => e.Answer.EndsWith("(done, then undone)", StringComparison.Ordinal)), "as it is now");
            a.Engine.ForgetAssistantConversation(a.Id);
            Assert.Equal(0, a.Engine.GetAssistantConversation(a.Id).Turns.Count, "«+» forgets it");
        });

        t.Add("assistant: one question at a time, cancelled at once, and an answer that cannot be read says so", () =>
        {
            using var a = new Talk(extracted: false);
            a.Model.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("hola", a.Project));
            Assert.Fails(ErrorCodes.AssistantNotReady, () => a.Engine.AskAssistant(a.Id, new AssistantAskRequest("otra", a.Project)));
            Assert.Fails(ErrorCodes.AssistantNotReady, () => a.Engine.AskAssistant(Guid.NewGuid(), new AssistantAskRequest("  ", a.Project)));
            Assert.Fails(ErrorCodes.AssistantNotReady, () => a.Engine.AskAssistant(Guid.NewGuid(), new AssistantAskRequest(new string('a', 5000), a.Project)));
            Assert.True(a.Engine.IsWorking, "a question counts as work");
            a.Engine.CancelAssistant(a.Id);
            Assert.True(a.Wait().State == AssistantTurnState.Cancelled, "cancelled");
            a.Model.Gate = null;
            var bad = a.Ask("nothing the grammar writes");
            Assert.True(bad.State == AssistantTurnState.Failed && bad.ErrorReason == "unreadable", "unreadable");
            a.Model.Answer = (_, _) => throw new ClipperException(ErrorCodes.AssistantFailed, "slow", ClipperException.Arg("reason", "time"));
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("hola", a.Project));
            Assert.True(a.Wait().ErrorReason == "time", "out of time");
            Assert.True(a.Ask("ABOUT other\nHola.").State == AssistantTurnState.Done, "and the next one is answered");
        });

        t.Add("assistant: what it cannot do yet is said plainly, with no door to it", () =>
        {
            using var a = new Talk(extracted: false);
            foreach (var (reason, key, page) in new[] { ("how-to", "Assistant.Cannot.HowTo", (string?)null), ("internet", "Assistant.Cannot.Internet", null), ("not Clipper", "Assistant.Cannot.Other", null),
                ("by hand in summary", "Assistant.Cannot.ByHand", AssistantPages.Summary) })
            {
                var turn = a.Ask("CANNOT " + reason);
                Assert.True(turn.Blocks[0].Text!.Key == key && turn.Blocks.Skip(1).SingleOrDefault()?.Link?.Place.Page == page, reason);
            }
            Assert.Equal("Assistant.Cannot.Project", a.Ask("CANNOT no project", global: true).Blocks[0].Text!.Key, "outside a project");
        });

        // ------------------------------------------------------------------ actions

        t.Add("assistant: an action waits on its card, works once, and «Deshacer» puts back the earlier value", () =>
        {
            using var a = new Talk();
            var turn = a.Do("category \"follow\" off");
            var card = a.Card(turn);
            Assert.True(card is { Open: true, Deletes: false } && card.Steps.Single() is { State: AssistantStepState.Waiting, Action: AssistantVerbs.CategorySwitch }, "one step, waiting");
            Assert.True(card.Steps[0].Details[0] is { Key: "Assistant.Do.CategoryOff.Clips", Count: 1 }, "its published clip counted");
            Assert.True(a.On("follow"), "nothing done yet");
            var ran = a.Run(card);
            Assert.True(!ran.Open && ran.Steps[0] is { State: AssistantStepState.Done, CanUndo: true, Title.Key: "Assistant.Do.CategoryOff.Done" } && !a.On("follow"), "done, with its way back");
            Gone(() => a.Engine.RunAssistantCard(a.Id, card.Id, new AssistantRunRequest()), "a second press");
            Assert.True(a.Undo(card) is { State: AssistantStepState.Undone, CanUndo: false } && a.On("follow"), "undone");
            Gone(() => a.Engine.UndoAssistantStepAsync(a.Id, card.Steps[0].Id).GetAwaiter().GetResult(), "undone twice");
            var other = a.Card(a.Do("category \"follow\" off"));
            a.Engine.DismissAssistantCard(a.Id, other.Id);
            Assert.True(a.Now(other.Id) is { Open: false } off && off.Steps[0].State == AssistantStepState.Skipped && a.On("follow"), "cancelled: nothing done");
            Gone(() => a.Engine.RunAssistantCard(a.Id, other.Id, new AssistantRunRequest()), "a cancelled card");
        });

        t.Add("assistant: a card whose project changed meanwhile does nothing, and «Deshacer» does not touch what someone else changed", () =>
        {
            using var a = new Talk();
            var card = a.Card(a.Do("category \"follow\" off"));
            a.Engine.SetCategoryEnabled(a.Project, "follow", false);
            var ran = a.Run(card);
            Assert.True(ran.Steps[0].State == AssistantStepState.Changed && !a.On("follow"), "changed: nothing done");
            a.Engine.SetCategoryEnabled(a.Project, "follow", true);
            var again = a.Run(a.Card(a.Do("noise reduction off")));
            Assert.True(a.Settings.NoiseReductionOverride == false, "off");
            a.Engine.SetProjectAudio(a.Project, true);
            var kept = a.Undo(again);
            Assert.True(kept is { State: AssistantStepState.Done, CanUndo: false, Note.Key: "Assistant.Note.CannotUndo" } && a.Settings.NoiseReductionOverride == true, "my later choice stays");
            var gone = a.Card(a.Do("rename character \"Mando\" to \"Din\""));
            a.Engine.RemoveVoice(a.Project, a.Mando);
            Assert.True(a.Run(gone).Steps[0].State == AssistantStepState.Changed, "about a character that is gone");
        });

        t.Add("assistant: several actions make a plan with a mark for each, done in order, and a failure stops the ones after it", () =>
        {
            using var a = new Talk();
            var turn = a.Do("noise reduction off", "category \"insult\" off", "even volume off");
            Assert.Equal("Assistant.Say.Plan", turn.Blocks[0].Text!.Key, "said first");
            var card = a.Card(turn);
            Assert.Equal(3, card.Steps.Count, "three steps on one card");
            var ran = a.Run(card, new AssistantRunRequest([new(card.Steps[0].Id), new(card.Steps[2].Id)]));
            Assert.True(ran.Steps.Select(s => s.State).SequenceEqual([AssistantStepState.Done, AssistantStepState.Skipped, AssistantStepState.Done]), "the unmarked one is left out");
            Assert.True(a.Settings is { NoiseReductionOverride: false, LevelVolumeOverride: false } && a.On("insult"), "as marked");
            a.Undo(ran, 2);
            Assert.True(a.Settings is { NoiseReductionOverride: false, LevelVolumeOverride: null }, "each step is undone alone, back to «as in Settings»");
            var plan = a.Card(a.Do("category \"yes\" off", "category \"no\" off", "category \"help\" off"));
            a.Engine.SetCategoryEnabled(a.Project, "no", false);
            Assert.True(a.Run(plan).Steps.Select(s => s.State).SequenceEqual([AssistantStepState.Done, AssistantStepState.Changed, AssistantStepState.Skipped]), "what follows may count on it");
            Assert.True(a.On("help"), "so it is not done");
        });

        t.Add("assistant: a name that is not there, one already done and one Clipper refuses are said, and the rest still has its card", () =>
        {
            using var a = new Talk();
            var turn = a.Do("category ?\"recargar\" off", "category \"insult\" off");
            Assert.True(turn.Blocks[0].Text is { Key: "Assistant.Refuse.NotFound.Category" } text && text.Values!["name"].Text == "recargar" && a.Card(turn).Steps.Count == 1, "said, and the other one goes on");
            Assert.Equal("Assistant.Refuse.NotFound.Voice", a.Refusal("delete character ?\"Darth Vader\""), "never another one");
            Assert.True(a.Card(a.Do("category ?\"Follow\" off")).Steps.Single().Title.Values!["name"].Text == "follow", "the one it can only mean is found");
            Assert.Equal("Assistant.Refuse.Already.CategoryOn", a.Refusal("category \"follow\" on"), "already on");
            Assert.Equal("Assistant.Refuse.Already.On", a.Refusal("noise reduction on"), "already on, from Settings");
            Assert.Equal("Assistant.Refuse.Already.Default", a.Refusal("noise reduction as in Settings"), "already follows Settings");
            Assert.Equal("Error.project.name_taken.Title", a.Refusal("create project \"Mandalorian\""), "Clipper's own check, in its words");
            Assert.Equal("Error.template.read_only.Title", a.Refusal("delete template \"Squire Boy\""), "a built-in template");
            Assert.Equal("Assistant.Refuse.NothingLeft", a.Refusal("extract"), "nothing left");
            Assert.Equal("Assistant.Refuse.NothingFailed", a.Refusal("retry failed files"), "nothing failed");
            Assert.Equal("Assistant.Refuse.NothingDue", a.Refusal("reclassify"), "nothing due");
            Assert.Equal("Assistant.Refuse.NothingRunning", a.Refusal("pause"), "nothing to pause");
            Assert.Equal("Assistant.Refuse.NotPaused", a.Refusal("resume"), "nothing paused");
            Assert.Equal("Assistant.Refuse.NoClipOpen", a.Refusal("approve this clip"), "no clip open");
            Assert.Equal("Assistant.Refuse.Which.Link", a.Refusal("add link \"https://www.youtube.com/watch?v=madeup\""), "an address I did not write");
        });

        t.Add("assistant: the project's settings, its template, the defaults and the model's memory, each done and undone", () =>
        {
            using var a = new Talk();
            (string Command, Func<string> Now)[] tried =
            [
                ("all categories on", () => string.Join(",", a.Settings.Categories.Where(c => !c.Enabled).Select(c => c.Category.Id))),
                ("noise reduction off", () => a.Settings.NoiseReductionOverride + ""), ("even volume off", () => a.Settings.LevelVolumeOverride + ""), ("automatic composition on", () => a.Settings.CompositionOverride + ""),
                ("use template \"Squire Boy\"", () => a.Settings.Template!.Name + string.Join(",", a.Settings.Categories.Where(c => !c.Enabled).Select(c => c.Category.Id))),
                ("add character \"Kuiil\"", () => string.Join(",", a.Engine.GetVoices(a.Project).Voices.Select(v => v.Name))),
                ("rename character \"Mando\" to \"Din Djarin\"", () => a.Engine.GetVoice(a.Project, a.Mando).Voice.Name),
                ("strictness of \"Mando\" very strict", () => ProjectStore.ReadVoiceList(a.S.W.ProjectFolder).Single().MinSimilarity + ""),
                ("default noise reduction off", () => a.Engine.GetProcessingSettings().NoiseReduction + ""), ("default even volume off", () => a.Engine.GetProcessingSettings().LevelVolume + ""),
                ("default automatic composition on", () => a.Engine.GetProcessingSettings().Composition + ""), ("longest clip 15 seconds", () => a.Engine.GetProcessingSettings().ClipMaxSeconds + ""),
                ("extra memory 4 GB", () => a.Engine.GetModels().ExtraMemoryMib + ""), ("interface in English", () => a.Engine.GetSettings().Language + ""),
                ("rename project \"Mandalorian\" to \"Mando S1\"", () => a.Engine.GetProject(a.Project).Name),
                ("create template \"Westerns\" copying \"Squire Boy\"", () => string.Join(",", a.Engine.ListTemplates().Select(x => x.Name))),
                ("add category \"Medic\" to template \"Squire Boy\"", () => string.Join(",", a.Engine.GetTemplate("squire-boy").Categories.Select(c => c.Name + c.Texts.Count))),
                ("create project \"Andor\" with template \"Squire Boy\"", () => string.Join(",", a.Engine.ListProjects().Select(p => p.Name))),
                ("source \"ep1\" language es", () => a.Engine.GetSources(a.Project).Sources.Single().LanguageManual + ""),
            ];
            a.Engine.SetCategoryEnabled(a.Project, "cry", false);
            foreach (var (command, now) in tried)
            {
                var before = now();
                var card = a.Card(a.Do(command));
                Assert.Equal(before, now(), command + ": nothing before the button");
                var ran = a.Run(card);
                Assert.True(ran.Steps[0] is { State: AssistantStepState.Done, CanUndo: true }, $"{command}: {ran.Steps[0].State} {ran.Steps[0].Error}");
                Assert.True(now() != before, command + ": changed");
                Assert.True(a.Undo(ran).State == AssistantStepState.Undone, command + ": undone");
                Assert.Equal(before, now(), command + ": as it was");
            }
        });

        t.Add("assistant: clips are approved, rejected, recovered and changed from their card, only the marked ones, through the Library's own save", () =>
        {
            using var a = new Talk();
            ClipDto Clip(string starts) => a.Engine.GetClips(a.Project).Clips.Single(c => c.Text.StartsWith(starts, StringComparison.Ordinal));
            var card = a.Card(a.Do("approve the doubtful clips of \"Mando\""));
            var step = card.Steps[0];
            Assert.True(step.Clips!.Count == 1 && step.Clips[0].Text.StartsWith("Maybe") && step.Clips[0].VoiceName == "Mando" && step.Details.Any(d => d.Key == "Assistant.Do.Clips.Without"), "the one that can be approved; the one without a category is counted apart");
            var ran = a.Run(card);
            Assert.True(ran.Steps[0] is { State: AssistantStepState.Done, CanUndo: true } && Clip("Maybe") is { State: ClipState.Published, Reviewed: true }, "approved, as reviewed by me");
            Assert.True(a.Undo(ran).State == AssistantStepState.Undone && Clip("Maybe") is { State: ClipState.Pending, Reviewed: false }, "and back");
            var published = a.Card(a.Do("reject the published clips"));
            Assert.Equal(2, published.Steps[0].Clips!.Count, "both published ones listed");
            var one = published.Steps[0].Clips!.Single(c => c.Text.StartsWith("Thanks")).Id;
            var rejected = a.Run(published, new AssistantRunRequest([new(published.Steps[0].Id, [one])]));
            Assert.True(rejected.Steps[0].Title.Count == 1 && Clip("Thanks").State == ClipState.Rejected && Clip("Follow me").State == ClipState.Published, "only the marked one");
            a.Run(a.Card(a.Do("recover the rejected clips")));
            Assert.True(Clip("Thanks").State == ClipState.Pending, "recovered");
            var changed = a.Ask("DO\nchange this clip to category \"help\"", clip: Clip("Thanks").Id);
            var ranChange = a.Run(a.Card(changed));
            Assert.True(Clip("Thanks") is { CategoryId: "help", State: ClipState.Published }, "another category, and approved as in the editor");
            // Someone edits it later: its undo is theirs now.
            a.Engine.RejectClip(a.Project, Clip("Thanks").Id);
            Assert.True(a.Undo(ranChange).Note?.Key == "Assistant.Note.CannotUndo" && Clip("Thanks").State == ClipState.Rejected, "not undone over a later decision");
            Assert.Equal("Assistant.Refuse.NoClips", a.Refusal("approve the doubtful clips saying \"nobody says this\""), "none like that");
            Assert.Equal("Assistant.Refuse.Already.Rejected", a.Ask("DO\nchange this clip to category \"help\"", clip: Clip("Thanks").Id).Blocks[0].Text!.Key, "a rejected clip is recovered first");
        });

        t.Add("assistant: who speaks is said from its card and taken back", () =>
        {
            using var a = new Talk(extracted: false);
            var (source, mando) = a.S.MandoWithReferences("ep1", [new(5, 7, "I can bring you in warm", "Mando")]);
            a.Engine.AddVoice(a.Project, new VoiceCreateRequest("Grogu"));
            PhraseLabelKind? Label() => ProjectStore.ReadVoices(a.S.W.ProjectFolder).Labels.FirstOrDefault(l => l.Text.StartsWith("I can", StringComparison.Ordinal))?.Kind;
            var card = a.Card(a.Do("phrase \"i can bring you in warm\" is said by \"Mando\""));
            var ran = a.Run(card);
            Assert.True(ran.Steps[0].State == AssistantStepState.Done && Label() == PhraseLabelKind.Voice, "a sample of his voice, because I confirmed it");
            Assert.True(a.Undo(ran).State == AssistantStepState.Undone && Label() is null, "and back");
            a.Run(a.Card(a.Do("phrase \"bring you in\" is said by \"nobody\"")));
            Assert.True(Label() == PhraseLabelKind.Other, "nobody on the list");
            Assert.Equal("Assistant.Refuse.SeveralPhrases", a.Refusal("phrase \"reference line\" is said by \"Mando\""), "several phrases say that");
            Assert.Equal("Assistant.Refuse.NotFound.Phrase", a.Refusal("phrase \"beskar\" is said by \"Mando\""), "none says it");
            var file = a.Run(a.Card(a.Do("file \"ep1.mkv\" is all \"Mando\"")));
            Assert.True(a.Engine.GetVoices(a.Project).Answered.Count == 1, "the whole file his");
            Assert.True(a.Undo(file).State == AssistantStepState.Undone && a.Engine.GetVoices(a.Project).Answered.Count == 0, "and back");
        });

        t.Add("assistant: an extraction goes on after its button, shows how it goes, stops, and the plan's next step waits for it", () =>
        {
            using var a = new Talk(extracted: false);
            a.S.MandoFile("ep1", ExtractionTests.MandoLines());
            a.S.Classifier.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var card = a.Card(a.Do("extract"));
            Assert.True(card.Steps[0].Details[0] is { Key: "Assistant.Do.Extract.Time", Count: 1 }, "one file and its time");
            a.Engine.RunAssistantCard(a.Id, card.Id, new AssistantRunRequest());
            a.S.WaitUntil(() => a.Now(card.Id).Steps[0] is { State: AssistantStepState.Running, CanStop: true, Progress: not null }, "it runs");
            // The step runs a moment before the queue takes the file.
            a.S.WaitUntil(() => a.Now(card.Id).Steps[0].Progress?.Values?.GetValueOrDefault("file")?.Text == "ep1.mkv", "which file");
            a.Engine.StopAssistantStep(a.Id, card.Steps[0].Id);
            a.S.WaitUntil(() => a.Now(card.Id).Steps[0].Progress?.Key == "Assistant.Progress.Paused", "stopped, as «Pausar»");
            Assert.True(a.Engine.GetExtraction(a.Project).Run == ExtractionRun.Paused, "nothing is lost");
            a.S.Classifier.Gate.SetResult();
            a.Engine.ResumeWork(a.Project);
            Assert.True(a.Ended(card.Id).Steps[0] is { State: AssistantStepState.Done, Title.Key: "Assistant.Do.Extract.Done" }, "finished");
            // «Extract and then export»: the export has something to take only afterwards, so it is refused when asked.
            a.S.Classifier.Gate = null;
            var again = a.Card(a.Do("extract again file \"ep1.mkv\"", "export \"FLAC\""));
            var both = a.Run(again);
            Assert.True(both.Steps.All(s => s.State == AssistantStepState.Done), "one after the other: " + string.Join(", ", both.Steps.Select(s => $"{s.State} {s.Error}")));
            Assert.True(a.Engine.GetExportState(a.Project).Run?.Outcome == ExportOutcome.Done, "exported once the file was extracted");
        });

        t.Add("assistant: each step of a plan has its own marks, and a step that changes what a later one takes does not stop it", () =>
        {
            using var a = new Talk();
            ClipDto Clip(string starts) => a.Engine.GetClips(a.Project).Clips.Single(c => c.Text.StartsWith(starts, StringComparison.Ordinal));
            var (thanks, follow) = (Clip("Thanks").Id, Clip("Follow me").Id);
            var card = a.Card(a.Do("reject the published clips", "change the published clips to category \"help\""));
            Assert.True(card.Steps.All(s => s.Clips!.Count == 2), "both clips on both steps");
            a.Run(card, new AssistantRunRequest([new(card.Steps[0].Id, [thanks]), new(card.Steps[1].Id, [follow])]));
            Assert.True(Clip("Thanks").State == ClipState.Rejected && Clip("Follow me") is { State: ClipState.Published, CategoryId: "help" }, "each clip only what its own mark said");
            // The export takes what is published when its turn comes.
            var plan = a.Card(a.Do("approve the doubtful clips of \"Mando\"", "export \"FLAC\""));
            var ran = a.Run(plan);
            Assert.True(ran.Steps.All(s => s.State == AssistantStepState.Done), "approved and exported: " + string.Join(", ", ran.Steps.Select(s => $"{s.State} {s.Error}")));
            // But not when somebody else changed it before the first step.
            var late = a.Card(a.Do("noise reduction off", "export \"FLAC\""));
            a.Engine.RejectClip(a.Project, follow);
            Assert.True(a.Run(late).Steps.Select(s => s.State).SequenceEqual([AssistantStepState.Done, AssistantStepState.Changed]), "changed before the card was pressed");
        });

        t.Add("assistant: an extraction cancelled on its page stops the plan, and one asked for while it is stopped says what goes with it", () =>
        {
            using var a = new Talk();
            a.Engine.CancelExtraction(a.Project);
            a.S.MandoFile("ep2", [new VoiceTests.Line(5, 7, "Follow the light", "Mando")]);
            var again = a.Card(a.Do("extract again file \"ep1.mkv\""));
            Assert.True(again.Steps[0].Details.Any(d => d is { Key: "Assistant.Do.Retry.Others", Count: 1 }), "the file that waits goes too, and the card says it");
            a.S.Classifier.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var plan = a.Card(a.Do("extract", "noise reduction off"));
            // Paused and cancelled on its page since the card: pressed, it still goes.
            a.Engine.StartExtraction(a.Project);
            a.Engine.PauseWork(a.Project);
            a.Engine.CancelExtraction(a.Project);
            a.Engine.RunAssistantCard(a.Id, plan.Id, new AssistantRunRequest());
            a.S.WaitUntil(() => a.Now(plan.Id).Steps[0] is { State: AssistantStepState.Running, Progress: not null } && a.Engine.GetExtraction(a.Project) is { Run: ExtractionRun.Running, WorkPaused: false }, "it runs");
            a.Engine.CancelExtraction(a.Project);
            a.S.WaitUntil(() => a.Now(plan.Id).Steps.All(s => s.State != AssistantStepState.Running), "ended");
            var ended = a.Now(plan.Id);
            Assert.True(ended.Steps[0].Title.Key == "Assistant.Progress.Cancelled" && ended.Steps[1].State == AssistantStepState.Skipped && a.Settings.NoiseReductionOverride is null, "what came after it is not done");
            a.S.Classifier.Gate.SetResult();
        });

        t.Add("assistant: «Deshacer» keeps the pause I had, a project somebody touched and a category that has clips", () =>
        {
            using var a = new Talk();
            a.S.Classifier.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            a.S.MandoFile("ep2", [new VoiceTests.Line(5, 7, "Follow the light", "Mando")]);
            a.Engine.PauseExtraction(a.Project);
            var resumed = a.Run(a.Card(a.Do("resume")));
            Assert.True(a.Engine.GetExtraction(a.Project) is { Run: ExtractionRun.Running, WorkPaused: false }, "it goes on");
            Assert.True(a.Undo(resumed).State == AssistantStepState.Undone && a.Engine.GetExtraction(a.Project) is { Run: ExtractionRun.Paused, WorkPaused: false }, "only the extraction is paused again, as it was");
            a.S.Classifier.Gate.SetResult();
            var created = a.Run(a.Card(a.Do("create project \"Andor\"")));
            var andor = a.Engine.ListProjects().Single(p => p.Name == "Andor").Id;
            a.Engine.SetProjectAudio(andor, false);
            Assert.True(a.Undo(created).Note is not null && a.Engine.ListProjects().Any(p => p.Id == andor), "a project with a setting of its own stays");
            var template = a.Settings.Template!;
            var added = a.Run(a.Card(a.Do($"add category \"Loot\" to template \"{template.Name}\"")));
            Assert.True(added.Steps[0].State == AssistantStepState.Done, "added: " + added.Steps[0].Error);
            var beskar = a.Settings.Categories.Single(c => c.Category.Name == "loot" || c.Category.Name == "Loot").Category.Id;
            a.Engine.SetCategoryEnabled(a.Project, beskar, true);
            var clip = a.Engine.GetClips(a.Project).Clips.First(c => c is { State: ClipState.Published, Kind: ClipKind.Speech, VoiceId: not null });
            a.Engine.SaveClipAsync(a.Project, clip.Id, new ClipSaveRequest(clip.StartMs, clip.EndMs, null, [new ClipFragmentRequest(clip.VoiceId, beskar)], null), CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(a.Undo(added).Note is not null && a.Settings.Categories.Any(c => c.Category.Id == beskar), "a category with clips stays");
        });

        t.Add("assistant: «Revisión automática» asks for a template there is no way back from", () =>
        {
            using var a = new Talk(mode: AssistantModes.Auto);
            var mine = a.Engine.CreateTemplate(new TemplateCreateRequest("Mine", CrossVoiceClipper.Engine.Infrastructure.Categories.BuiltInTemplates.SquireBoy)).Summary.Id;
            a.Engine.SetProjectTemplate(a.Project, mine);
            a.Engine.DeleteTemplate(mine);
            var card = a.Card(a.Do("use template \"Squire Boy\""));
            Assert.True(card is { Open: true } && card.Steps[0].Details.Any(d => d.Key == "Assistant.Can.Not"), "it waits, and says it cannot be undone");
            Assert.True(a.Run(card).Steps[0] is { State: AssistantStepState.Done, CanUndo: false }, "done, without «Deshacer»");
            Assert.True(a.Card(a.Do("use template \"Game communication\"")) is { Open: false }, "with one to go back to, it goes by itself");
        });

        t.Add("assistant: what only opens a page or filters the Library opens it, with no card", () =>
        {
            using var a = new Talk();
            var turn = a.Do("show the doubtful clips of \"Mando\"");
            Assert.True(turn.Go is { Page: AssistantPages.Library, State: ClipState.Pending } && turn.Go.VoiceId == a.Mando && turn.Blocks.Single().Link is not null, "the Library with its filters, and a link to it again");
            Assert.True(a.Do("go to project settings").Go is { Page: AssistantPages.ProjectSettings } && a.Do("add files or folder").Go is { AddSource: true }, "pages and the window to add sources");
            Assert.True(a.Do("open project \"Mandalorian\"").Go is { Page: AssistantPages.Summary } open && open.ProjectId == a.Project, "a project");
            Assert.True(a.Do("show the clips of ?\"Yoda\"").Blocks[0].Text!.Key == "Assistant.Refuse.NotFound.Voice", "never the whole Library instead");
        });

        // ------------------------------------------------------------------ the permission

        t.Add("assistant: «Desactivado» only answers, and says where the thing is done", () =>
        {
            using var a = new Talk(mode: AssistantModes.Off);
            var turn = a.Do("category \"insult\" off");
            Assert.True(turn.Blocks.All(b => b.Card is null) && turn.Blocks[0].Text!.Key == "Assistant.Say.OnlyAnswers" && turn.Blocks[1].Link!.Place.Page == AssistantPages.ProjectSettings && a.On("insult"), "no card");
            Assert.True(a.Do("show the doubtful clips").Go is not null, "opening a page changes nothing");
            a.Engine.SetAssistantMode(AssistantModes.Ask);
            var card = a.Card(a.Do("category \"insult\" off"));
            a.Engine.SetAssistantMode(AssistantModes.Off);
            Gone(() => a.Engine.RunAssistantCard(a.Id, card.Id, new AssistantRunRequest()), "a card from before it was switched off");
            Assert.True(a.On("insult"), "nothing done");
        });

        t.Add("assistant: «Revisión automática» does by itself only what can be undone, and never overtakes what asks", () =>
        {
            using var a = new Talk(mode: AssistantModes.Auto);
            a.Engine.SetCategoryEnabled(a.Project, "thanks", true);
            var turn = a.Do("noise reduction off", "category \"insult\" off", "reject the published clips", "even volume off", "delete character \"Mando\"");
            var cards = turn.Blocks.Where(b => b.Card is not null).Select(b => b.Card!).ToList();
            Assert.Equal(3, cards.Count, "what went alone, what asks, and the deletion apart");
            var alone = a.Ended(cards[0].Id);
            Assert.True(!alone.Open && alone.Steps.Count == 2 && alone.Steps.All(s => s is { State: AssistantStepState.Done, CanUndo: true }), "the first two went by themselves, with their way back");
            Assert.True(cards[1] is { Open: true } asks && asks.Steps.Select(s => s.Action).SequenceEqual([AssistantVerbs.Reject, AssistantVerbs.Level]), "the one that asks, and the one after it");
            Assert.True(cards[2] is { Open: true, Deletes: true } && cards[2].Steps.Count == 1, "a deletion always asks");
            Assert.True(a.Settings is { NoiseReductionOverride: false, LevelVolumeOverride: null } && !a.On("insult"), "as said");
            Assert.True(a.Engine.GetVoices(a.Project).Voices.Count == 1 && a.Engine.GetClips(a.Project).Published == 2, "nothing else done");
        });

        t.Add("assistant: a model that misses the bars only answers, and one that was not measured always asks", () =>
        {
            using (var a = new Talk(ability: "answers"))
            {
                Assert.True(a.Engine.GetAssistant() is { Mode: AssistantModes.Off } state && state.Modes.SequenceEqual([AssistantModes.Off]), "only «Desactivado»");
                Assert.True(a.Do("extract again file \"ep1.mkv\"").Blocks[0].Text!.Key == "Assistant.Say.OnlyAnswers.Model", "and it says why");
                Assert.Fails(ErrorCodes.InvalidRequest, () => a.Engine.SetAssistantMode(AssistantModes.Ask));
            }
            using (var a = new Talk(extracted: false, ability: "asks"))
            {
                Assert.True(a.Engine.GetAssistant().Modes.SequenceEqual([AssistantModes.Off, AssistantModes.Ask]) && a.Engine.GetAssistant().Mode == AssistantModes.Ask, "no automatic review");
                Assert.Fails(ErrorCodes.InvalidRequest, () => a.Engine.SetAssistantMode(AssistantModes.Auto));
            }
        });

        // ------------------------------------------------------------------ deleting

        t.Add("assistant: what deletes is on a card of its own that says what is lost, never a step of a plan", () =>
        {
            using var a = new Talk();
            var turn = a.Do("noise reduction off", "category \"insult\" off", "remove source \"ep1\"", "delete character \"Mando\"");
            var cards = turn.Blocks.Where(b => b.Card is not null).Select(b => b.Card!).ToList();
            Assert.True(cards.Select(c => (c.Deletes, c.Steps.Count)).SequenceEqual([(false, 2), (true, 1), (true, 1)]), "the plan, and each deletion apart");
            var source = cards[1].Steps[0];
            var holds = source.Details[0].Values!;
            Assert.True(holds["files"].Text == "1" && holds["clips"].Text == a.Engine.GetClips(a.Project).Clips.Count.ToString() && holds["published"].Text == "2" && source.Details[1].Key == "Assistant.Do.SourceDelete.Lost", "what it holds and what is lost");
            Assert.True(cards[2].Steps[0].Details.Any(d => d is { Key: "Assistant.Do.VoiceDelete.Clips" }), "its clips");
            var gone = a.Run(cards[1]);
            Assert.True(gone.Steps[0] is { State: AssistantStepState.Done, CanUndo: false } && a.Engine.GetSources(a.Project).Sources.Count == 0, "removed, with no way back");
            Assert.True(a.Run(cards[2]).Steps[0].State == AssistantStepState.Changed && a.Engine.GetVoices(a.Project).Voices.Count == 1, "the other card was written with clips that are gone, so it does nothing");
        });

        t.Add("assistant: a project goes to the Recycle Bin, or says it would be deleted for good when it does not fit", () =>
        {
            using var a = new Talk();
            var spare = a.Engine.CreateProject("Andor", "squire-boy").Id;
            var fits = a.Card(a.Do("delete project \"Andor\""));
            Assert.True(fits.Deletes && fits.Steps[0].Details[1].Key == "Assistant.Do.ProjectDelete.Recycled", "to the Recycle Bin");
            Assert.True(a.Run(fits).Steps[0].Title.Key == "Assistant.Do.ProjectDelete.DoneRecycled" && a.S.W.Bin.Recycled.Count == 1 && a.Engine.ListProjects().All(p => p.Id != spare), "there");
            a.Engine.CreateProject("Andor", "squire-boy");
            a.S.W.Bin.Capacity = new(false, ErrorCodes.RecycleBinTooLarge, 10);
            var large = a.Card(a.Do("delete project \"Andor\""));
            Assert.True(large.Steps[0].Details[1].Key == "Assistant.Do.ProjectDelete.Forever", "said before");
            a.S.W.Bin.Capacity = new(true, null, null);
            Assert.True(a.Run(large).Steps[0].State == AssistantStepState.Changed && a.Engine.ListProjects().Any(p => p.Name == "Andor"), "it fits now, so that card is no longer true and does nothing");
        });

        t.Add("assistant: templates, their categories and the whole Library are deleted with what they reach counted", () =>
        {
            using var a = new Talk();
            var mine = a.Engine.CreateTemplate(new TemplateCreateRequest("Tarkov PMC", "game-communication")).Summary.Id;
            a.Engine.SetProjectTemplate(a.Project, mine);
            var category = a.Card(a.Do("remove category \"cry\" from template \"Tarkov PMC\""));
            Assert.True(category.Deletes && category.Steps[0].Details[0] is { Key: "Assistant.Do.Template.Projects", Count: 1 }, "one project reached");
            a.Run(category);
            Assert.True(a.Engine.GetTemplate(mine).Categories.All(c => c.Id != "cry"), "removed");
            var template = a.Card(a.Do("delete template \"Tarkov PMC\""));
            Assert.True(template.Steps[0].Details[1] is { Key: "Assistant.Do.TemplateDelete.Projects", Count: 1 }, "the project left without one");
            a.Run(template);
            Assert.True(a.Settings.Template!.TemplateDeleted, "deleted");
            a.Engine.SetProjectTemplate(a.Project, "game-communication");
            var maybe = a.Engine.GetClips(a.Project).Clips.Single(c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            a.Engine.SaveClipAsync(a.Project, maybe.Id, new ClipSaveRequest(maybe.StartMs, maybe.EndMs, null, [new ClipFragmentRequest(a.Mando, "follow")], null), CancellationToken.None).GetAwaiter().GetResult();
            var redo = a.Card(a.Do("redo the library keeping what I reviewed"));
            var all = a.Engine.GetClips(a.Project).Clips;
            Assert.True(redo.Deletes && redo.Steps[0].Details[0].Count == all.Count(c => !c.Reviewed) && redo.Steps[0].Details[1] is { Key: "Assistant.Do.Redo.Kept", Count: 1 }, "discarded and kept, counted");
            Assert.True(a.Run(redo).Steps[0].State == AssistantStepState.Done && a.Engine.GetClips(a.Project).Clips.Any(c => c.Id == maybe.Id), "made again, my clip kept");
        });

        t.Add("assistant: the diagnostics keep the action and its outcome, never the words", () =>
        {
            using var a = new Talk();
            a.Ask("DO\ncategory \"insult\" off", "quita la palabra secreta");
            a.Run(a.Card(a.Engine.GetAssistantConversation(a.Id).Turns[^1]));
            var events = a.Engine.ReadDiagnostics();
            Assert.True(events.Any(e => e.Code == EventCodes.AssistantActed && e.Args["action"] == AssistantVerbs.CategorySwitch && e.Args["outcome"] == "done"), "the action");
            Assert.True(events.Any(e => e.Code == EventCodes.AssistantAnswered), "the answer");
            Assert.True(events.All(e => !(e.Detail + string.Concat(e.Args.Values)).Contains("secreta")), "not what I wrote");
        });

        // ------------------------------------------------------------------ the language (D262)

        t.Add("assistant: a message is answered in the language it is written in, whatever the interface's", () =>
        {
            using var a = new Talk();
            string Of(string question) { a.Model.Answer = (scene, _) => "ASKED: x\nABOUT other\n" + (scene.Language == "es" ? "Hola." : "Hello."); a.Engine.AskAssistant(a.Id, new AssistantAskRequest(question, a.Project)); var turn = a.Wait(); return turn.Language + " " + Words(turn); }
            a.Engine.SetLanguage("en");
            Assert.Equal("es Hola.", Of("Hola"), "a greeting in Spanish");
            Assert.Equal("es Hola.", Of("ok"), "one that does not tell follows the conversation");
            Assert.Equal("en Hello.", Of("what is missing?"), "and the next one its own");
            // Asked for a language, Clipper answers by itself and keeps it.
            a.Model.Asked.Clear();
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("me hablas en español?", a.Project));
            var asked = a.Wait();
            Assert.True(asked.Language == "es" && asked.Blocks[0].Text!.Key == "Assistant.Say.Language" && asked.Blocks[1].Text!.Values!["page"].Kind == AssistantValueKinds.Page
                && asked.Blocks[2].Link!.Place.Page == AssistantPages.Settings && a.Model.Asked.Count == 0, "said by Clipper, with where the interface's own is changed");
            Assert.Equal("es Hola.", Of("what is missing?"), "from now on, also to a question in English");
            Assert.Equal("en Hello.", Of("answer in English: what is missing?"), "until another one is asked for, and the rest of the message is answered");
            a.Engine.ForgetAssistantConversation(a.Id);
            Assert.Equal("es Hola.", Of("¿qué falta?"), "a new conversation starts again");
        });

        t.Add("assistant: the language of a message is told by its words, and asking for one is told from naming it", () =>
        {
            var requests = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "m8-assistant", "requests.json")))!["requests"]!.AsArray()
                .Concat(System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "m8-assistant", "requests-dev.json")))!["requests"]!.AsArray()).ToList();
            var wrong = requests.Where(r => AssistantTongue.Of((string)r!["text"]!) != (string)r["lang"]!).Select(r => $"{r!["lang"]} «{r["text"]}» {AssistantTongue.Of((string)r["text"]!) ?? "?"}").ToList();
            Assert.True(wrong.Count(w => !w.EndsWith('?')) == 0 && wrong.Count <= 3, "the measurement's requests: " + string.Join(" | ", wrong));
            foreach (var (text, language, only) in new[]
                     {
                         ("me hablas en español?", "es", true), ("¿Puedes hablarme en español, por favor?", "es", true), ("háblame en castellano", "es", true), ("en español", "es", true), ("Hola, contéstame en inglés", "en", true),
                         ("in English please", "en", true), ("can you speak Spanish?", "es", true), ("answer in English", "en", true), ("no te entiendo, responde en español", "es", true), ("dime en español qué le falta a Mando", "es", false), ("habla en español", "es", true), ("¿qué le falta a Mando? contéstame en inglés", "en", false),
                     })
                Assert.True(AssistantTongue.Asked(text, out var alone) == language && alone == only, $"«{text}»: {AssistantTongue.Asked(text, out _)} {alone}");
            foreach (var text in new[] { "pon la fuente Tráiler en inglés", "¿Mando habla en inglés?", "does Mando speak English?", "pon Clipper en español", "cambia el idioma de la fuente a español", "the source Trailer is in Spanish", "what is missing?" })
                Assert.True(AssistantTongue.Asked(text, out _) is null, $"«{text}» asks for something else");
        });

        // ------------------------------------------------------------------ the model's memory

        t.Add("assistant: a model loaded for a question goes with the panel or after the idle time, and stays when something else uses it", async () =>
        {
            var model = new FakeAssistant();
            using var fixture = new ModelTests.Fixture(assistant: new AssistantOptions { Model = model, IdleRelease = TimeSpan.FromMilliseconds(700) });
            var engine = fixture.Engine;
            engine.StartModels();
            await fixture.WaitAsync(m => m.Ready);
            engine.CompleteFirstStart(new FirstStartRequest("es", fixture.Temp.Sub("Biblioteca")));
            model.Load = engine.LoadLlmForQuestionTests;
            var talk = Guid.NewGuid();
            LlmRuntimeState State() => engine.GetModels().Runtime.State;
            async Task Until(Func<bool> done, string what)
            {
                for (var i = 0; i < 400 && !done(); i++) await Task.Delay(10);
                Assert.True(done(), what);
            }
            engine.OpenAssistant("desktop");
            engine.AskAssistant(talk, new AssistantAskRequest("hola"));
            await Until(() => engine.GetAssistantConversation(talk).Turns[^1].State == AssistantTurnState.Done, "answered");
            Assert.True(State() == LlmRuntimeState.Loaded, "loaded, and kept while the panel is open");
            await Until(() => State() == LlmRuntimeState.NotLoaded, "released after the idle time");
            engine.AskAssistant(talk, new AssistantAskRequest("hola"));
            await Until(() => State() == LlmRuntimeState.Loaded, "loaded again");
            await Until(() => engine.GetAssistantConversation(talk).Turns[^1].State == AssistantTurnState.Done, "answered");
            engine.CloseAssistant("desktop");
            await Until(() => State() == LlmRuntimeState.NotLoaded, "released as soon as the panel closes");
            // «Cargar ahora» is mine: no question releases it.
            await engine.LoadLlmAsync();
            engine.OpenAssistant("desktop");
            engine.AskAssistant(talk, new AssistantAskRequest("hola"));
            await Until(() => engine.GetAssistantConversation(talk).Turns[^1].State == AssistantTurnState.Done, "answered");
            engine.CloseAssistant("desktop");
            await Task.Delay(1000);
            Assert.True(State() == LlmRuntimeState.Loaded, "a model I loaded stays");
            // Also when the question comes while mine is still loading.
            await engine.ReleaseLlmAsync();
            fixture.Launcher.Delay = TimeSpan.FromMilliseconds(300);
            var mine = engine.LoadLlmAsync();
            await Until(() => State() == LlmRuntimeState.Loading, "loading for me");
            engine.OpenAssistant("desktop");
            engine.AskAssistant(talk, new AssistantAskRequest("hola"));
            await mine;
            await Until(() => engine.GetAssistantConversation(talk).Turns[^1].State == AssistantTurnState.Done, "answered with it");
            engine.CloseAssistant("desktop");
            await Task.Delay(1000);
            Assert.True(State() == LlmRuntimeState.Loaded, "still mine");
        });

        t.Add("assistant: the API asks, runs a card and undoes it, and a used card is a typed refusal", async () =>
        {
            var model = new FakeAssistant { Answer = (_, _) => "ASKED: x\nDO\ndefault noise reduction off" };
            using var temp = new TempDir();
            await using var app = TestHost.Build(new EngineOptions
            {
                DataDirectory = temp.Sub("data"), RecycleBin = new FakeRecycleBin(temp.Sub("bin")), Models = TestPc.Models(),
                Assistant = new AssistantOptions { Model = model, Ability = "alone" },
            });
            await app.StartAsync();
            using var client = TestHost.Client(app);
            await client.CompleteFirstStartAsync(new FirstStartRequest("es", temp.Sub("Biblioteca")));
            var state = await client.GetAssistantAsync();
            Assert.True(state.Mode == AssistantModes.Ask && state.Modes.Count == 3, "«Preguntar cada vez» by default");
            await client.OpenAssistantAsync();
            var id = Guid.NewGuid();
            await client.AskAssistantAsync(id, new AssistantAskRequest("sin ruido por defecto"));
            async Task<AssistantTurnDto> Until(Func<AssistantTurnDto, bool> done)
            {
                for (var i = 0; i < 400; i++)
                {
                    var turn = (await client.GetAssistantConversationAsync(id)).Turns[^1];
                    if (done(turn)) return turn;
                    await Task.Delay(20);
                }
                throw new Exception("timed out");
            }
            var card = (await Until(x => x.State == AssistantTurnState.Done)).Blocks.Single().Card!;
            await client.RunAssistantCardAsync(id, card.Id, new AssistantRunRequest());
            var step = (await Until(x => x.Blocks.Single().Card!.Steps[0].State == AssistantStepState.Done)).Blocks.Single().Card!.Steps[0];
            Assert.True(!(await client.ProcessingSettingsAsync()).NoiseReduction && step.CanUndo, "done through the Host");
            await Assert.FailsAsync(ErrorCodes.AssistantGone, () => client.RunAssistantCardAsync(id, card.Id, new AssistantRunRequest()));
            await client.UndoAssistantStepAsync(id, step.Id);
            Assert.True((await client.ProcessingSettingsAsync()).NoiseReduction, "undone");
            Assert.True((await client.SetAssistantModeAsync(AssistantModes.Auto)).Mode == AssistantModes.Auto, "the permission");
            await client.ForgetAssistantConversationAsync(id);
            Assert.Equal(0, (await client.GetAssistantConversationAsync(id)).Turns.Count, "«+»");
            await client.CloseAssistantAsync();
        });
    }
}
