using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Tests;

/// <summary>Live measurement, never part of the normal run (M6.1): a template from a pasted list with a real language model, through the Engine itself, over the texts of
/// research/m61-templates: whether a pasted text is taken for what it is, what comes out of each list, what is written of each category, and whether a change asked for in words is the one that is
/// made. It counts what needs no reading and writes the texts to be read.</summary>
static class LiveDraft
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The real model, with what each request of the draft was asked and answered.</summary>
    sealed class Recorded(IAssistantModel model) : IAssistantModel
    {
        public readonly List<(AssistantForm Form, AssistantAnswer Answer, long Ms)> Fills = [];
        public int Context => model.Context;
        public Task<IDisposable> EnterAsync(CancellationToken cancellation) => model.EnterAsync(cancellation);
        public Task<AssistantAnswer> AskAsync(AssistantScene scene, string question, bool whole, CancellationToken cancellation) => model.AskAsync(scene, question, whole, cancellation);
        public Task<AssistantAnswer> PickAsync(IReadOnlyList<AssistantMessage> messages, CancellationToken cancellation) => model.PickAsync(messages, cancellation);
        public Task<AssistantAnswer> TalkAsync(AssistantChatPrompt prompt, Action<string> wrote, CancellationToken cancellation) => model.TalkAsync(prompt, wrote, cancellation);
        public Task<AssistantToolAnswer> ToolsAsync(AssistantToolsPrompt prompt, CancellationToken cancellation) => model.ToolsAsync(prompt, cancellation);
        public async Task<AssistantAnswer> FillAsync(AssistantForm form, CancellationToken cancellation)
        {
            var watch = Stopwatch.StartNew();
            var answer = await model.FillAsync(form, cancellation);
            lock (Fills) Fills.Add((form, answer, watch.ElapsedMilliseconds));
            return answer;
        }
    }

    public static async Task<int> RunAsync(string serverExe, string card, string modelFile, string folder, string evidence, IReadOnlyList<string> options)
    {
        Directory.CreateDirectory(evidence);
        string? Option(string name) => options.FirstOrDefault(o => o.StartsWith(name + "=", StringComparison.Ordinal)) is { } o ? o[(name.Length + 1)..] : null;
        var context = int.Parse(Option("context") ?? "8192");
        long? fit = Option("fit") is { } mib ? long.Parse(mib) * 1024 * 1024 : null;
        LlmAssistant.Seed = Option("seed") is { } seed ? int.Parse(seed) : null;
        var launcher = new LlamaServerLauncher(() => new ChosenCard(card, 0)) { ExtraArguments = ["--cache-ram", Option("memory") ?? "2048"] };
        var watch = Stopwatch.StartNew();
        await using var server = await launcher.StartAsync(serverExe, modelFile, context, fit, Path.Combine(evidence, "llama-server.log"), CancellationToken.None);
        var summary = new Dictionary<string, object?> { ["model"] = Path.GetFileName(modelFile), ["context"] = context, ["seed"] = LlmAssistant.Seed, ["load_seconds"] = Math.Round(watch.Elapsed.TotalSeconds, 1) };
        var model = new Recorded(new LlmAssistant(_ => Task.FromResult((server.BaseAddress, server.ApiKey)), context: () => context));
        if (Option("requests") is { } requests) await RequestsAsync(model, Path.Combine(folder, requests), evidence, summary);
        if (Option("changes") is { } changes) await ChangesAsync(model, Path.Combine(folder, changes), evidence, summary);
        if (Option("own") is { } own) Own(model, own, evidence);
        if (Option("lines") is { } lines) await LinesAsync(server, lines, Option("templates")!.Split(','), evidence, summary);
        if (Option("lists") is { } lists) Lists(model, Path.Combine(folder, lists), evidence, summary, Option("only")?.Split(','), Option("freely") is { } freely ? freely == "1" : null);
        File.WriteAllText(Path.Combine(evidence, "summary.json"), JsonSerializer.Serialize(summary, Json));
        Console.WriteLine(JsonSerializer.Serialize(summary, Json));
        return 0;
    }

    /// <summary>What the first request, untouched since M8, makes of a message that comes with a pasted text.</summary>
    static async Task RequestsAsync(IAssistantModel model, string file, string evidence, Dictionary<string, object?> summary)
    {
        var rows = new List<object>();
        var (right, taken, missed, all) = (0, 0, 0, 0);
        foreach (var r in JsonNode.Parse(File.ReadAllText(file))!["requests"]!.AsArray())
        {
            var (lang, message, text, accept) = ((string)r!["lang"]!, (string)r["message"]!, ((string)r["text"]!).Trim(), (bool)r["accept"]!);
            foreach (var kind in new[] { "project", "global" })
            {
                var asked = ClipperEngine.AskedWith(message.Trim(), text);
                var answer = await model.AskAsync(LiveAssistant.Scene(kind, lang), asked, false, CancellationToken.None);
                var reply = AssistantLanguage.Read(answer.Content, lang);
                var list = reply?.Reason == AssistantReasons.PastedList;
                all++;
                if (list == accept) right++; else if (list) taken++; else missed++;
                rows.Add(new { id = (string)r["id"]!, kind, lang, message, accept, list, answer = answer.Content });
            }
        }
        File.WriteAllText(Path.Combine(evidence, "requests.json"), JsonSerializer.Serialize(rows, Json));
        summary["requests"] = new { right = $"{right}/{all}", taken_for_a_list = taken, list_not_seen = missed };
    }

    /// <summary>The 14 speech categories of «Game communication» as a pasted list, every one of them written by the model even where Clipper has a suggestion, kept under the built-in ids to classify with.</summary>
    static void Own(Recorded model, string file, string evidence)
    {
        using var s = new ExtractionTests.Setup(assistant: new AssistantOptions { Model = model, Ability = "alone" });
        s.Engine.SetLanguage(Languages.English);
        var talk = Guid.NewGuid();
        var watch = Stopwatch.StartNew();
        s.Engine.AskAssistant(talk, new AssistantAskRequest("Make me a template with this list", null, AssistantPages.Categories, Pasted: File.ReadAllText(file).Trim()));
        AssistantTurnDto Last() => s.Engine.GetAssistantConversation(talk).Turns[^1];
        s.WaitUntil(() => Last().State is AssistantTurnState.Done or AssistantTurnState.Failed, "the list", 400);
        AssistantDraftDto Draft() => Last().Blocks.First(b => b.Draft is not null).Draft!;
        foreach (var row in Draft().Categories.Where(c => c.From?.Key == "Assistant.Draft.From.Suggestion")) s.Engine.WriteDraft(talk, Draft().Id, new AssistantDraftWriteRequest(row.Id));
        s.WaitUntil(() => !Draft().Writing, "the texts", 600);
        var ids = BuiltInTemplates.All.Single(t => t.Id == BuiltInTemplates.GameCommunication).Categories.Where(c => c.Kind is CategoryKinds.Speech or CategoryKinds.SpeechOrSound).Select(c => c.Id).ToList();
        var stored = JsonSerializer.Deserialize<TemplateDraft>(s.Engine.DraftForTests()!, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        if (stored.Categories.Count != ids.Count || stored.Categories.Any(c => c.From != DraftFrom.Model)) throw new InvalidOperationException($"{stored.Categories.Count} categories: " + string.Join(", ", stored.Categories.Select(c => $"{c.Name} {c.From}")));
        File.WriteAllText(Path.Combine(evidence, "own.json"), ContentJson.Write([.. stored.Categories.Select((c, i) => c.Category with { Id = ids[i] })]));
        Console.WriteLine($"own: {ids.Count} written in {watch.Elapsed.TotalSeconds:0} s: " + string.Join(", ", stored.Categories.Select((c, i) => $"{ids[i]}={c.Name}")));
    }

    /// <summary>Lines of other characters classified with each template: the built-in one as «hand», or a stored list of the same categories. There are no labels: it is how many each publishes, and how
    /// often two of them give a line the same category.</summary>
    static async Task LinesAsync(ILlmServer server, string file, IReadOnlyList<string> templates, string evidence, Dictionary<string, object?> summary)
    {
        var lines = JsonNode.Parse(File.ReadAllText(file))!.AsArray();
        var units = lines.Select(l => new ClassifyUnit((string)l!["id"]!, ((string)l["text"]!).Split(' ', StringSplitOptions.RemoveEmptyEntries), (string?)l["previous"], (string?)l["next"])).ToList();
        var builtIn = BuiltInTemplates.All.Single(t => t.Id == BuiltInTemplates.GameCommunication).Categories.Where(c => c.Kind is CategoryKinds.Speech or CategoryKinds.SpeechOrSound).ToList();
        var given = new Dictionary<string, Dictionary<string, string?>>();
        var counts = new Dictionary<string, object>();
        foreach (var template in templates)
        {
            var name = Path.GetFileNameWithoutExtension(template);
            var stored = template == "hand" ? builtIn : ContentJson.Read(File.ReadAllText(template));
            var categories = builtIn.Select(c => new ClassifyCategory(c.Id, ExtractionRules.ClassificationText(stored.Single(s => s.Id == c.Id))!)).ToList();
            var watch = Stopwatch.StartNew();
            var classifier = new LlmClipClassifier(_ => Task.FromResult((server.BaseAddress, server.ApiKey)), _ => { }) { Format = ClassifyLineFormat.Sentences };
            var answers = new Dictionary<string, string?>();
            for (var i = 0; i < units.Count; i += 20)
                foreach (var m in await classifier.ClassifyAsync([.. units.Skip(i).Take(20)], categories, _ => { }, _ => { }, CancellationToken.None))
                    answers[m.UnitId] = m is { Verified: true, Failed: false } ? m.CategoryId : null;
            given[name] = answers;
            counts[name] = new { published = answers.Values.Count(a => a is not null), seconds = Math.Round(watch.Elapsed.TotalSeconds), by_category = answers.Values.OfType<string>().GroupBy(a => a).OrderByDescending(g => g.Count()).ToDictionary(g => g.Key, g => g.Count()) };
            Console.WriteLine($"{name}: {answers.Values.Count(a => a is not null)} of {units.Count} in {watch.Elapsed.TotalSeconds:0} s");
        }
        var agree = new Dictionary<string, string>();
        foreach (var (a, x) in given)
            foreach (var (b, y) in given.Where(g => string.CompareOrdinal(g.Key, a) > 0))
            {
                var both = units.Where(u => x.GetValueOrDefault(u.Id) is not null && y.GetValueOrDefault(u.Id) is not null).ToList();
                agree[$"{a} / {b}"] = $"{both.Count(u => x[u.Id] == y[u.Id])}/{both.Count}";
            }
        File.WriteAllText(Path.Combine(evidence, "lines.json"), JsonSerializer.Serialize(lines.Select(l => new { id = (string)l!["id"]!, character = (string?)l["character"], text = (string)l["text"]!, given = given.ToDictionary(g => g.Key, g => g.Value.GetValueOrDefault((string)l["id"]!)) }), Json));
        summary["lines"] = new { lines = units.Count, counts, same_category_of_the_ones_both_publish = agree };
    }

    /// <summary>A template from a real game's list on a test copy of a project (never on a project of mine): asked in the panel, written, created, used by the project, and its clips classified again with it.</summary>
    public static async Task<int> RunEngineAsync(string data, string models, string projectName, string listFile, string evidence)
    {
        Directory.CreateDirectory(evidence);
        var notes = new List<string>();
        var clock = Stopwatch.StartNew();
        void Note(string text) { notes.Add($"{clock.Elapsed.TotalSeconds,6:0.0}  {text}"); Console.WriteLine(notes[^1]); }
        return await LiveAssistant.OnCopyAsync(data, models, async engine =>
        {
            var project = engine.ListProjects().Single(p => p.Name == projectName).Id;
            var talk = Guid.NewGuid();
            engine.OpenAssistant("live");
            async Task Until(Func<bool> done, string what, int seconds)
            {
                var until = Environment.TickCount64 + seconds * 1000L;
                while (!done()) { if (Environment.TickCount64 > until) throw new TimeoutException(what); await Task.Delay(50); }
            }
            AssistantTurnDto Last() => engine.GetAssistantConversation(talk).Turns[^1];
            AssistantDraftDto? Draft() => engine.GetAssistantConversation(talk).Turns.SelectMany(t => t.Blocks).Select(b => b.Draft).LastOrDefault(d => d is not null);
            async Task AskAsync(string question, string? pasted = null)
            {
                engine.AskAssistant(talk, new AssistantAskRequest(question, project, AssistantPages.Library, Pasted: pasted));
                await Until(() => Last().State is AssistantTurnState.Done or AssistantTurnState.Failed, "an answer", 300);
                Note($"«{question}» → {Last().State} {Last().ErrorReason} {string.Join(" | ", Last().Blocks.Select(b => b.Text?.Key ?? (b.Lines is { } l ? RichLines.Plain(l).Replace('\n', ' ') : b.Draft is not null ? "draft" : b.Card is not null ? "card" : "other")))}");
            }
            Note("before: " + Count());
            await AskAsync("Hazme una plantilla con estas frases del juego", File.ReadAllText(listFile));
            Note($"{Draft()!.Categories.Count} rows, {Draft()!.Ready} ready");
            await AskAsync("¿cuántos clips tengo sin revisar?");
            await Until(() => Draft() is { Writing: false }, "the texts", 300);
            foreach (var c in Draft()!.Categories) Note($"  {(c.On ? "+" : "-")} {c.Name} ({c.Kind}; {c.From?.Key.Split('.')[^1]}) {c.Text.Definition}" + string.Concat(c.Looks.Select(l => " !" + l.Key.Split('.')[^1])));
            await AskAsync("quita la última y llama a la plantilla Frases de combate");
            await Until(() => Draft() is { Writing: false }, "the texts", 300);
            var created = engine.CreateFromDraft(talk, Draft()!.Id).Turns[^1];
            var template = created.Blocks.First(b => b.Link is not null).Link!.Place.TemplateId!;
            Note($"created: {engine.GetTemplate(template).Summary.Name}, {engine.GetTemplate(template).Categories.Count} categories");
            engine.SetProjectTemplate(project, template);
            engine.OpenProject(project);
            var due = engine.RequestReclassify(project).Due;
            Note($"clips to classify again: {due}");
            await Until(() => engine.GetClips(project) is { Reclassifying: null } && engine.GetModels().Runtime.State != LlmRuntimeState.Loading, "the clips", 900);
            await Task.Delay(1500);
            await Until(() => engine.GetClips(project).Reclassifying is null, "the clips", 900);
            Note("after: " + Count());
            var names = engine.GetTemplate(template).Categories.ToDictionary(c => c.Id, c => c.Name);
            foreach (var clip in engine.GetClips(project).Clips.Where(c => c.Kind == ClipKind.Speech && c.CategoryId is not null && names.ContainsKey(c.CategoryId))) Note($"  {clip.State}: «{clip.Text}» → {names[clip.CategoryId!]}");
            engine.CloseProject(project);
            engine.CloseAssistant("live");
            File.WriteAllLines(Path.Combine(evidence, "engine.txt"), notes);
            return 0;
            string Count() => string.Join(", ", engine.GetClips(project).Clips.GroupBy(c => $"{c.Kind} {c.State}").OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}"));
        });
    }

    static string Op(string op, IEnumerable<int> numbers, string? name) => $"{op} {string.Join(' ', numbers.Order())}" + (name is null ? "" : " " + AssistantLanguage.Key(name));

    static async Task ChangesAsync(IAssistantModel model, string file, string evidence, Dictionary<string, object?> summary)
    {
        var root = JsonNode.Parse(File.ReadAllText(file))!;
        var categories = root["draft"]!["categories"]!.AsArray().Select(c => new DraftCategory(new CategoryDto($"{(int)c!["n"]!}", (string)c["name"]!, null, CategoryKinds.Speech, [], new Dictionary<string, CategoryTextDto>()),
            (string?)c["about"] ?? "", DraftState.Ready)).ToList();
        var rows = new List<object>();
        var (changed, changes, no, others, wrong) = (0, 0, 0, 0, 0);
        var times = new List<long>();
        foreach (var m in root["messages"]!.AsArray())
        {
            var text = (string)m!["text"]!;
            var accept = m["accept"]!.AsArray().Select(a => a!.AsArray().Select(o => o is JsonValue v ? new JsonObject { ["op"] = (string)v! } : o!.AsObject()).ToList()).ToList();
            var isNo = accept[0].Count == 1 && (string)accept[0][0]["op"]! == "no";
            // The two that put one back need it to be out.
            var back = accept.SelectMany(a => a).Where(o => (string)o["op"]! == "on").Select(o => (int)o["n"]!).ToHashSet();
            var draft = new TemplateDraft(Guid.NewGuid(), (string?)root["draft"]!["title"] ?? "Escuadrón", "es", "", default, [.. categories.Select((c, i) => back.Contains(i + 1) ? c with { On = false } : c)]);
            var watch = Stopwatch.StartNew();
            var answer = await model.FillAsync(TemplateWriter.ChangeForm(text, draft), CancellationToken.None);
            times.Add(watch.ElapsedMilliseconds);
            var got = TemplateWriter.ReadChanges(answer.Content, categories.Count);
            // The name of a joined or a new one is compared only when the message gives it; what a rewrite should be is for reading.
            bool Same(List<JsonObject> ops) => ops.Count == got.Count && ops.Select(o =>
            {
                var numbers = o["n"] switch { JsonArray many => many.Select(n => (int)n!), JsonValue one => [(int)one], _ => Enumerable.Empty<int>() };
                var name = (string)o["op"]! is "rename" or "title" or "join" or "add" ? (string?)o["name"] : null;
                return got.Any(g => Op(g.Op, g.Numbers, name is null ? null : g.Name) == Op((string)o["op"]!, numbers, name));
            }).All(x => x);
            var right = isNo ? got.Count == 0 : accept.Any(Same);
            if (isNo) { others++; if (right) no++; else wrong++; }
            else { changes++; if (right) changed++; }
            rows.Add(new { id = (string)m["id"]!, text, accept, answer = answer.Content, right });
        }
        File.WriteAllText(Path.Combine(evidence, "changes.json"), JsonSerializer.Serialize(rows, Json));
        summary["changes"] = new { right = $"{changed}/{changes}", left_alone = $"{no}/{others}", changed_without_asking = wrong, ms_median = times.Order().ElementAt(times.Count / 2) };
    }

    /// <summary>Each list through the Engine: asked, read, its categories written; then what came out against what was expected.</summary>
    static void Lists(Recorded model, string file, string evidence, Dictionary<string, object?> summary, IReadOnlyList<string>? only, bool? freely)
    {
        var read = new System.Text.StringBuilder();
        var rows = new List<object>();
        var (expected, found, extra, kinds, sounds, suggested, wrongly, could, renamed) = (0, 0, 0, 0, 0, 0, 0, 0, 0);
        var (written, failed, again, copies, looks, unfinished) = (0, 0, 0, 0, 0, 0);
        var seconds = new List<double>();
        foreach (var l in JsonNode.Parse(File.ReadAllText(file))!["lists"]!.AsArray().Where(l => only is null || only.Contains((string)l!["id"]!)))
        {
            var (id, lang, message, text) = ((string)l!["id"]!, (string)l["lang"]!, (string)l["message"]!, ((string)l["text"]!).Trim());
            using var s = new ExtractionTests.Setup(assistant: new AssistantOptions { Model = model, Ability = "alone", Converses = freely });
            s.Engine.SetLanguage(lang);
            var talk = Guid.NewGuid();
            lock (model.Fills) model.Fills.Clear();
            var watch = Stopwatch.StartNew();
            s.Engine.AskAssistant(talk, new AssistantAskRequest(message, null, AssistantPages.Categories, Pasted: text));
            AssistantConversationDto Now() => s.Engine.GetAssistantConversation(talk);
            s.WaitUntil(() => Now().Turns[^1].State is AssistantTurnState.Done or AssistantTurnState.Failed, "the list", 400);
            var listed = watch.Elapsed.TotalSeconds;
            AssistantDraftDto? Draft() => Now().Turns[^1].Blocks.FirstOrDefault(b => b.Draft is not null)?.Draft;
            if (Draft() is null)
            {
                lock (model.Fills) File.WriteAllText(Path.Combine(evidence, $"{id}.requests.json"), JsonSerializer.Serialize(model.Fills.Select(f => new { kind = f.Form.Kind, user = f.Form.Messages[^1].Content, answer = f.Answer.Content, whole = f.Answer.Whole }), Json));
                rows.Add(new { id, no_draft = Now().Turns[^1].Blocks.FirstOrDefault()?.Text?.Key ?? Now().Turns[^1].ErrorReason });
                expected += l["expected"]!.AsArray().Count;
                continue;
            }
            s.WaitUntil(() => !Draft()!.Writing, "the texts", 600);
            watch.Stop();
            var draft = Draft()!;
            seconds.Add(watch.Elapsed.TotalSeconds);
            var wanted = l["expected"]!.AsArray().Select(e => e!.AsObject()).ToList();
            var most = (int?)l["max"];
            if (most is { } cap) wanted = wanted[..cap];
            // Which one each expected category became: by its name, whatever its signs; an unnamed one by its place.
            string Bare(string name) => AssistantLanguage.Key(DraftRules.Clean(name, 200));
            var left = draft.Categories.ToList();
            var pairs = new List<(JsonObject Wanted, AssistantDraftCategoryDto? Got)>();
            foreach (var w in wanted)
            {
                var got = (string?)w["name"] is { } name
                    ? left.FirstOrDefault(c => Bare(c.Name) == Bare(name)) ?? left.FirstOrDefault(c => Bare(name) is var bare && c.Name.Length > 14 && (bare.StartsWith(Bare(c.Name), StringComparison.Ordinal) || Bare(c.Name).StartsWith(bare, StringComparison.Ordinal)))
                    : wanted.All(x => (string?)x["name"] is null) && draft.Categories.Count == wanted.Count ? draft.Categories[wanted.IndexOf(w)] : null;
                if (got is not null) left.Remove(got);
                pairs.Add((w, got));
            }
            var problems = new List<string>();
            expected += wanted.Count;
            found += pairs.Count(p => p.Got is not null);
            extra += left.Count;
            foreach (var (w, got) in pairs)
            {
                var name = (string?)w["name"] ?? (string?)w["about"] ?? "?";
                if (got is null) { problems.Add("missing: " + name); continue; }
                if (w["kinds"]!.AsArray().Any(k => (string)k! == got.Kind)) kinds++; else problems.Add($"kind {got.Kind}: {name}");
                var groups = w["groups"]!.AsArray().Select(g => (string)g!).ToHashSet();
                if (got.Kind == CategoryKinds.Speech || groups.IsSubsetOf(got.SoundGroups)) sounds++; else problems.Add($"sounds {string.Join('+', got.SoundGroups)}: {name}");
                var covers = w["covers"]!.AsArray().Select(c => (string)c!).ToHashSet();
                var used = got.From?.Key == "Assistant.Draft.From.Suggestion" ? CategorySuggestions.All.Suggestions.First(x => x.Label[draft.Language] == got.From.Values!["name"].Text).Id : "none";
                if (covers.Any(c => c != "none")) could++;
                if (used != "none") { suggested++; if (!covers.Contains(used)) { wrongly++; problems.Add($"suggestion {used}: {name}"); } }
                else if (!covers.Contains("none")) problems.Add($"written though {string.Join('/', covers)} covers it: {name}");
                if (got.Looks.Any(k => k.Key.EndsWith(".Renamed", StringComparison.Ordinal))) renamed++;
            }
            problems.AddRange(left.Select(c => $"not in the text: {c.Name}"));
            List<(AssistantForm Form, AssistantAnswer Answer, long Ms)> fills;
            lock (model.Fills) fills = [.. model.Fills];
            again += fills.Count(f => f.Form.Messages.Count > 2);
            foreach (var c in draft.Categories)
            {
                if (c.State == AssistantDraftState.Failed) failed++;
                if (c.From?.Key != "Assistant.Draft.From.Model") continue;
                written++;
                if (c.Text.Examples.Any(e => TemplateWriter.Copies(e, text))) copies++;
                if (c.Text.Examples.Count < 3) unfinished++;
            }
            looks += draft.Categories.Count(c => c.Looks.Any(k => k.Key.EndsWith(".Near", StringComparison.Ordinal)));
            var stored = JsonNode.Parse(s.Engine.DraftForTests()!)!;
            File.WriteAllText(Path.Combine(evidence, $"{id}.json"), stored.ToJsonString(Json));
            File.WriteAllText(Path.Combine(evidence, $"{id}.requests.json"), JsonSerializer.Serialize(fills.Select(f => new { kind = f.Form.Kind, user = f.Form.Messages[^1].Content, answer = f.Answer.Content, ms = f.Ms, read = f.Answer.PromptTokens, cached = f.Answer.CachedTokens, tokens = f.Answer.AnswerTokens }), Json));
            rows.Add(new { id, name = draft.Name, categories = draft.Categories.Count, expected = wanted.Count, seconds_listed = Math.Round(listed, 1), seconds = Math.Round(watch.Elapsed.TotalSeconds, 1), again = fills.Count(f => f.Form.Messages.Count > 2),
                problems, wrong = fills.Where(f => f.Form.Messages.Count > 2).Select(f => f.Form.Messages[^1].Content).ToList(), looks = draft.Categories.Where(c => c.Looks.Count > 0).Select(c => $"{c.Name}: {string.Join(", ", c.Looks.Select(k => k.Key[(k.Key.LastIndexOf('.') + 1)..] + " " + string.Join(' ', k.Values?.Values.Select(v => v.Text) ?? [])))}") });
            read.Append($"\n## {id} · {draft.Name}\n\n«{message}»\n\n");
            foreach (var c in stored["categories"]!.AsArray())
            {
                var category = c!["category"]!;
                read.Append($"- **{(string)category["name"]!}** ({(string)category["kind"]!}{string.Concat(category["soundGroups"]!.AsArray().Select(g => " " + (string)g!))}, {(string?)c["from"]} {(string?)c["by"]}) — {(string?)c["about"]}\n");
                if ((string?)c["from"] == DraftFrom.Model)
                    foreach (var language in new[] { "en", "es" })
                        if (category["texts"]![language] is { } t) read.Append($"  - {language}: {(string)t["definition"]!} | {string.Join(" / ", t["examples"]!.AsArray().Select(e => (string)e!))} | {(string)t["exclude"]!}\n");
            }
            Console.WriteLine($"{id}: {draft.Categories.Count} categories, {wanted.Count} expected, {watch.Elapsed.TotalSeconds:0.0} s; {string.Join("; ", problems)}");
        }
        File.WriteAllText(Path.Combine(evidence, "lists.json"), JsonSerializer.Serialize(rows, Json));
        File.WriteAllText(Path.Combine(evidence, "texts.md"), read.ToString());
        summary["lists"] = new
        {
            found = $"{found}/{expected}", not_in_the_text = extra, kinds = $"{kinds}/{found}", sounds = $"{sounds}/{found}", suggestions_used = suggested, suggestions_wrong = wrongly, suggestions_possible = could, names_changed = renamed,
            written, failed, asked_again = again, copies, fewer_examples = unfinished, near = looks, seconds = seconds.Select(x => Math.Round(x, 1)),
        };
    }
}
