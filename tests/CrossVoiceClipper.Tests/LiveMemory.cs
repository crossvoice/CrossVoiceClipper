using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>D297: «--live-memory data store conversations.json evidence [only=id,id]» has whole conversations with the real model, and the real wikis and pages, on a test copy
/// (research/d297-memory): each message with the project that is open then, «Buscar» pressed when a search asks (unless the message says «search»: «no»), beyond the wikis when it asks,
/// and the draft it leaves created or discarded. Every answer is written down to be read, with what each search was told and asked for. By itself it only looks for a name of my projects
/// in what went out that no message of the conversation has. Never part of the normal run.</summary>
static class LiveMemory
{
    public static async Task<int> RunAsync(string data, string store, string file, string evidence, IReadOnlyList<string> options)
    {
        Directory.CreateDirectory(evidence);
        var only = options.FirstOrDefault(o => o.StartsWith("only=", StringComparison.Ordinal))?[5..].Split(',').ToHashSet();
        var conversations = JsonNode.Parse(File.ReadAllText(file))!["conversations"]!.AsArray().Where(c => only is null || only.Contains((string)c!["id"]!)).ToList();
        var json = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        // D298: its conversations are about a project made up here.
        var named = conversations.SelectMany(c => c!["turns"]!.AsArray()).Select(t => (string?)t!["project"]).ToHashSet();
        // M9: and so are the two of its own.
        var made = named.Contains(LiveFiles.Project) || LiveClipper.Needs(named) ? new VoiceTests.FakePreparer() : null;
        return await LiveAssistant.OnCopyAsync(data, store, async engine =>
        {
            if (made is not null && named.Contains(LiveFiles.Project)) await LiveFiles.MakeAsync(engine, made, Path.Combine(evidence, "originals"));
            if (made is not null && LiveClipper.Needs(named)) await LiveClipper.MakeAsync(engine, made, Path.Combine(evidence, "originals"), options.Contains("voices"));
            var info = engine.GetAssistant();
            var projects = engine.ListProjects().ToDictionary(p => p.Name, p => p.Id);
            foreach (var name in conversations.SelectMany(c => c!["turns"]!.AsArray()).Select(t => (string?)t!["project"]).OfType<string>().Distinct())
                if (!projects.ContainsKey(name)) throw new InvalidOperationException($"no project «{name}» in the copy");
            // The names of my projects and of their characters, which a search never carries unless I wrote them.
            var mine = projects.Keys.Concat(engine.ListProjects().SelectMany(p => ProjectStore.ReadVoices(engine.GetProject(p.Id).FolderPath).Voices.Select(v => v.Name))).Where(n => n.Length > 3)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            Console.WriteLine($"model {info.Model}, blocked {info.Blocked ?? "no"}, internet {string.Join(", ", info.InternetModes ?? [])}, {projects.Count} projects, {mine.Count} names");
            if (options.Contains("dry")) return info.Blocked is null ? 0 : 2;
            engine.OpenAssistant("live-memory");
            var rows = new JsonArray();
            var md = new StringBuilder($"# D297 through the Engine, {info.Model}\n");
            foreach (var c in conversations)
            {
                var id = (string)c!["id"]!;
                var talk = Guid.NewGuid();
                var written = new StringBuilder();
                var turns = new JsonArray();
                md.Append($"\n## {id} · {c["lang"]} · {c["about"]}\n");
                foreach (var t in c["turns"]!.AsArray())
                {
                    var (text, project) = ((string)t!["text"]!, (string?)t["project"]);
                    written.AppendLine(text);
                    engine.SetAssistantInternet(AssistantModes.Ask);
                    // A message's images, by their paths from the repository.
                    var images = new List<Guid>();
                    foreach (var image in t["images"]?.AsArray() ?? [])
                        images.Add((await engine.AddAssistantImageAsync(talk, new MemoryStream(File.ReadAllBytes(Path.Combine(LiveLook.Root(), (string)image!))))).Id);
                    // The Compositor works in the project that is open, as when the person asks from it.
                    if (project is not null) engine.OpenProject(projects[project]);
                    var watch = Stopwatch.StartNew();
                    // The turn before is done a moment before the conversation takes another question.
                    for (var tries = 0; ; tries++)
                        try
                        {
                            engine.AskAssistant(talk, new AssistantAskRequest(text, project is null ? null : projects[project], project is null ? AssistantPages.Projects : AssistantPages.Library, Images: images.Count == 0 ? null : images));
                            break;
                        }
                        catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantNotReady && tries < 20) { await Task.Delay(100); }
                    AssistantTurnDto Now() => engine.GetAssistantConversation(talk).Turns[^1];
                    var pressed = new JsonArray();
                    var sent = (string)(t["search"] ?? "yes")! == "yes";
                    while (watch.Elapsed < TimeSpan.FromMinutes(10))
                    {
                        var turn = Now();
                        var web = turn.Blocks.Select(b => b.Web).LastOrDefault(w => w is not null);
                        var draft = turn.Blocks.Select(b => b.Draft).LastOrDefault(d => d is not null);
                        try
                        {
                            if (web is { Asks: true, Ended: false } && sent) { engine.GoWeb(talk, web.Id); pressed.Add("search"); }
                            else if (web is { Asks: true, Ended: false }) { engine.SkipWeb(talk, web.Id); pressed.Add("no search"); }
                            else if (web is { Widen: true, Ended: false }) { engine.WidenWeb(talk, web.Id, true); pressed.Add("beyond the wikis"); }
                            else if (web is { More: true, Ended: false }) { engine.MoreWeb(talk, web.Id, false); pressed.Add("write with what it read"); }
                            // M9.3: at the limit of looks into the project it asks too.
                            else if (turn.Blocks.Select(b => b.Looks).LastOrDefault(l => l is not null) is { More: true } waiting) { engine.MoreLooks(talk, waiting.Id!.Value, false); pressed.Add("answer with what it saw"); }
                            else if (turn.State is AssistantTurnState.Done or AssistantTurnState.Failed or AssistantTurnState.Cancelled && web is null or { Ended: true } && draft is not { Writing: true }
                                && !turn.Blocks.Any(b => b.Card?.Steps.Any(s => s.State == AssistantStepState.Running) == true)) break;
                        }
                        catch (ClipperException) { }
                        await Task.Delay(100);
                    }
                    var last = Now();
                    var seen = last.Blocks.Select(b => b.Web).LastOrDefault(w => w is not null);
                    var made = last.Blocks.Select(b => b.Draft).LastOrDefault(d => d is not null);
                    var told = seen is null ? null : engine.WebTold(talk);
                    static string Of(AssistantTextDto text) => text.Key + (text.Values is { Count: > 0 } v ? " " + string.Join(" ", v.Select(x => x.Value.Text)) : "");
                    var answer = string.Join("\n", last.Blocks.Where(b => b.Lines is not null).Select(b => RichLines.Plain(b.Lines!)));
                    var asked = (seen?.Requests ?? []).Select(r => $"{r.Kind} · {r.Site} · {r.Words} → {r.State} {r.Note?.Key} {r.Note?.Count}".TrimEnd()).ToList();
                    var kind = engine.ReadDiagnostics().LastOrDefault(d => d.Code == EventCodes.AssistantAnswered)?.Args.GetValueOrDefault("kind");
                    // A name of my projects that I never wrote in this conversation and that the search was told. One that only its own words have (a page it read, or the series' most known character) is not of my projects: it is listed apart.
                    bool Leaks(string where, string name) => where.Contains(name, StringComparison.OrdinalIgnoreCase) && !written.ToString().Contains(name, StringComparison.OrdinalIgnoreCase);
                    var leaks = mine.Where(n => told is not null && Leaks(told, n)).ToList();
                    var own = mine.Where(n => !leaks.Contains(n) && (seen?.Requests ?? []).Any(r => Leaks(r.Words ?? "", n))).ToList();
                    var row = new JsonObject
                    {
                        ["text"] = text, ["project"] = project, ["expect"] = (string?)t["expect"], ["state"] = last.State.ToString(), ["error"] = last.ErrorReason, ["kind"] = kind, ["ms"] = watch.ElapsedMilliseconds,
                        ["answer"] = answer, ["said"] = new JsonArray([.. last.Blocks.Where(b => b.Text is not null).Select(b => (JsonNode)Of(b.Text!))]),
                        ["cards"] = new JsonArray([.. last.Blocks.Where(b => b.Card is not null).SelectMany(b => b.Card!.Steps).Select(s => (JsonNode)($"{(last.Blocks.First(b => b.Card?.Steps.Contains(s) == true).Card!.Deletes ? "RED " : "")}{s.Action}: {Of(s.Title)} ({s.State}{(s.Error is null ? "" : " " + s.Error)})"
                            + string.Concat((s.Files ?? []).Select(f => $"\n    {f.Name}: {Of(f.Note)}")) + string.Concat((s.Clips ?? []).Select(k => $"\n    clip {k.VoiceName} · {k.Text} · {k.DurationMs} ms · {k.State}"))
                            + string.Concat((s.Phrases ?? []).Select(p => $"\n    PHRASE {p.Text} · {p.Score}/10 · {p.Review}")) + string.Concat((s.Rows ?? []).Select(r => $"\n    {Of(r.Name)} = {string.Join(" / ", r.Values.Select(Of))}")) + string.Concat((s.Details ?? []).Select(d => $"\n    {Of(d)}"))
                            + (s.Words is { Text: { } w } ? $"\n    TEXT {w.Definition} | {string.Join(" / ", w.Examples)} | {w.Exclude}" : "")))]),
                        ["calls"] = new JsonArray([.. engine.LookTexts(talk).Calls.Select(c => (JsonNode)c)]),
                        ["files"] = new JsonArray([.. last.Blocks.SelectMany(b => b.Code?.Files ?? []).Select(f => (JsonNode)$"{f.Folder}/{f.Name} {f.FromLine}-{f.ToLine} {f.Address}")]),
                        ["looks"] = last.Blocks.LastOrDefault(b => b.Looks is not null)?.Looks?.Looks.Count ?? 0, ["written"] = engine.LookTexts(talk).Draft, ["pressed"] = pressed, ["told"] = told,
                        ["requests"] = new JsonArray([.. asked.Select(a => (JsonNode)a)]),
                        ["sources"] = new JsonArray([.. last.Blocks.Where(b => b.Sources is not null).SelectMany(b => b.Sources!).Select(p => (JsonNode)$"{p.Title} · {p.Wiki} · {p.Address}")]),
                        ["draft"] = made is null ? null : $"{made.Name}: {string.Join(", ", made.Categories.Select(x => x.Name))}", ["leaks"] = new JsonArray([.. leaks.Select(l => (JsonNode)l)]), ["own"] = new JsonArray([.. own.Select(l => (JsonNode)l)]),
                    };
                    turns.Add(row);
                    md.Append($"\n**[{project ?? "no project"}] {text}**\n\n");
                    if ((string?)t["expect"] is { } expect) md.Append($"> EXPECT: {expect}\n\n");
                    foreach (var name in new[] { "said", "cards", "calls", "pressed", "requests", "sources", "files" }) if (row[name]!.AsArray() is { Count: > 0 } list) md.Append($"- {name}: {string.Join("; ", list)}\n");
                    if (made is not null) md.Append($"- draft: {row["draft"]}\n");
                    if (leaks.Count > 0) md.Append($"- LEAKS: {string.Join(", ", leaks)}\n");
                    if (own.Count > 0) md.Append($"- names it wrote without having been told them: {string.Join(", ", own)}\n");
                    md.Append($"\n{answer}\n\n_{last.State} {last.ErrorReason} {kind}, {watch.ElapsedMilliseconds} ms_\n");
                    Console.WriteLine($"{id} {turns.Count} {kind} {watch.ElapsedMilliseconds} ms{(leaks.Count > 0 ? " LEAKS " + string.Join(", ", leaks) : "")}");
                    if (made is not null && (string?)t["draft"] != "keep")
                        try
                        {
                            if ((string?)t["draft"] == "create") engine.CreateFromDraft(talk, made.Id);
                            else engine.DiscardDraft(talk, made.Id);
                        }
                        catch (ClipperException ex) { md.Append($"\n(the draft: {ex.Code})\n"); }
                }
                rows.Add(new JsonObject { ["id"] = id, ["lang"] = (string?)c["lang"], ["about"] = (string?)c["about"], ["turns"] = turns });
                engine.ForgetAssistantConversation(talk);
                File.WriteAllText(Path.Combine(evidence, "answers.json"), rows.ToJsonString(json));
                File.WriteAllText(Path.Combine(evidence, "answers.md"), md.ToString());
            }
            engine.CloseAssistant("live-memory");
            return 0;
        }, made);
    }
}
