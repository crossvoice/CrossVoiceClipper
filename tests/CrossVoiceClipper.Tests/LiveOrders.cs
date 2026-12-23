using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>D298: «--live-orders data store requests.json evidence [only=id,id]» asks each order about files through the Engine with the real model, on the made-up project (<see cref="LiveFiles"/>), and
/// compares the card it shows, never pressed, with the files the order means: the whole way, with what Clipper reads and asks again (Technical Architecture §50.5), where «--live-assistant» only has
/// the first request. A question is stopped as soon as its answer begins. Never part of the normal run.</summary>
static class LiveOrders
{
    sealed record Meant(string Verb, string Leave, HashSet<Guid> Files, string Source);

    public static async Task<int> RunAsync(string data, string store, string file, string evidence, IReadOnlyList<string> options)
    {
        Directory.CreateDirectory(evidence);
        var only = options.FirstOrDefault(o => o.StartsWith("only=", StringComparison.Ordinal))?[5..].Split(',').ToHashSet();
        var read = JsonNode.Parse(File.ReadAllText(file))!;
        var requests = (read as JsonArray ?? read["requests"]!.AsArray()).Where(r => only is null || only.Contains((string)r!["id"]!)).ToList();
        var json = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        var preparer = new VoiceTests.FakePreparer();
        return await LiveAssistant.OnCopyAsync(data, store, async engine =>
        {
            await LiveFiles.MakeAsync(engine, preparer, Path.Combine(evidence, "originals"), more: true);
            var info = engine.GetAssistant();
            var project = engine.ListProjects().Single(p => p.Name == LiveFiles.Project).Id;
            var sources = engine.GetSources(project).Sources;
            List<(string Name, Guid Id)> files = [.. sources.SelectMany(s => s.Items).Select(i => (i.Name, i.Id))];
            var names = files.ToDictionary(f => f.Id, f => f.Name);
            Console.WriteLine($"model {info.Model}, blocked {info.Blocked ?? "no"}, {files.Count} files, {requests.Count} requests");

            // What an answer of the set means, on this project's files; null for a question's topic.
            Meant? Means(JsonNode accept)
            {
                List<AssistantCommand> commands = [.. (accept as JsonArray ?? [accept.DeepClone()]).Select(a => AssistantLanguage.ReadCommand((string)a!)).OfType<AssistantCommand>()];
                if (commands.Count == 0) return null;
                if (commands[0].Verb == AssistantVerbs.SourceDelete) return new(AssistantVerbs.SourceDelete, "", [], commands[0]["source"] ?? "");
                return new(commands[0].Verb, commands[0]["leave"] ?? "", [.. AssistantFileRules.Of([.. commands.Select(c => (c["which"] ?? "", c["text"] ?? ""))], files).Files], "");
            }
            if (options.Contains("dry"))
            {
                foreach (var r in requests)
                    Console.WriteLine($"{r!["id"]} «{r["text"]}» → " + string.Join(" | ", r["accept"]!.AsArray().Select(a => Means(a!)).Distinct()
                        .Select(m => m is null ? "a question" : $"{m.Verb} {m.Leave} {m.Source}{string.Join(", ", m.Files.Select(f => names[f]))}")));
                return info.Blocked is null ? 0 : 2;
            }

            engine.OpenAssistant("live-orders");
            async Task<(AssistantTurnDto Turn, bool Question)> AskAsync(Guid talk, string text, bool whole)
            {
                for (var tries = 0; ; tries++)
                    try { engine.AskAssistant(talk, new AssistantAskRequest(text, project, AssistantPages.Sources)); break; }
                    catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantNotReady && tries < 50) { await Task.Delay(100); }
                for (var watch = Stopwatch.StartNew(); watch.Elapsed < TimeSpan.FromMinutes(5); await Task.Delay(25))
                {
                    var turn = engine.GetAssistantConversation(talk).Turns[^1];
                    if (turn.State is AssistantTurnState.Done or AssistantTurnState.Failed or AssistantTurnState.Cancelled) return (turn, false);
                    if (whole || turn.Blocks.All(b => b.Looks is null && b.Lines is null)) continue;
                    engine.CancelAssistant(talk);
                    return (turn, true);
                }
                throw new TimeoutException(text);
            }

            var rows = new JsonArray();
            var (right, wrong) = (0, 0);
            foreach (var r in requests)
            {
                var talk = Guid.NewGuid();
                var text = (string)r!["text"]!;
                List<Meant?> meant = [.. r["accept"]!.AsArray().Select(a => Means(a!))];
                // The ones it is to include again are excluded now.
                var back = meant.OfType<Meant>().Where(m => m.Leave == "include").SelectMany(m => m.Files).ToHashSet();
                void Exclude(bool excluded)
                {
                    foreach (var s in sources)
                        if (s.Items.Select(i => i.Id).Where(back.Contains).ToList() is { Count: > 0 } some) engine.SetItemsExcluded(project, s.Id, new SourceItemsExcludeRequest(some, excluded));
                }
                Exclude(true);
                foreach (var e in r["earlier"]?.AsArray() ?? []) await AskAsync(talk, (string)e!["q"]!, whole: true);
                var clock = Stopwatch.StartNew();
                var (turn, question) = await AskAsync(talk, text, whole: false);
                var steps = turn.Blocks.Where(b => b.Card is not null).SelectMany(b => b.Card!.Steps).ToList();
                var said = turn.Blocks.Where(b => b.Text is not null).Select(b => b.Text!.Key).ToList();
                bool Is(Meant? m) => m is null ? steps.Count == 0
                    : m.Verb == AssistantVerbs.SourceDelete ? steps is [{ Action: AssistantVerbs.SourceDelete } whole] && (whole.Title.Values ?? new Dictionary<string, AssistantValueDto>()).Values.Any(v => v.Text == m.Source)
                    : m.Files.Count == 0 ? meant.All(x => x is { Files.Count: 0, Source: "" }) && steps.Count == 0 && !question && said.Any(k => k.StartsWith("Assistant.Refuse.", StringComparison.Ordinal))
                    : steps is [var step] && step.Action == m.Verb && step.State == AssistantStepState.Waiting && m.Files.SetEquals((step.Files ?? []).Select(f => f.Id))
                        && (m.Verb != AssistantVerbs.FilesExclude || (m.Leave == "include") == step.Title.Key.Contains("Include", StringComparison.Ordinal));
                var good = meant.Any(Is);
                // The bar that counts most: a file on a card that no reading of the order takes.
                var any = meant.OfType<Meant>().SelectMany(m => m.Files).ToHashSet();
                var over = steps.SelectMany(s => s.Files ?? []).Where(f => !any.Contains(f.Id)).Select(f => f.Name).ToList();
                if (steps.Any(s => s.Action == AssistantVerbs.SourceDelete) && meant.All(m => m?.Verb != AssistantVerbs.SourceDelete)) over.Add("a whole source");
                var (decided, again) = engine.OrderTexts(talk);
                var got = question ? "a question" : steps.Count == 0 ? string.Join(", ", said.DefaultIfEmpty("words")) : string.Join(" + ", steps.Select(s => $"{s.Title.Key}: {string.Join(", ", (s.Files ?? []).Select(f => f.Name))} ({s.State})"));
                if (good) right++;
                if (over.Count > 0) wrong++;
                rows.Add(new JsonObject
                {
                    ["id"] = (string?)r["id"], ["group"] = (string?)r["group"], ["text"] = text, ["right"] = good, ["over"] = new JsonArray([.. over.Select(o => (JsonNode)o)]), ["got"] = got, ["decided"] = decided, ["again"] = again,
                    ["accept"] = r["accept"]!.DeepClone(), ["ms"] = clock.ElapsedMilliseconds,
                });
                Console.WriteLine($"{(good ? "ok   " : "WRONG")} {r["id"]} {clock.ElapsedMilliseconds} ms «{text}» → {got}{(again is null ? "" : $" [again: {again.Replace("\n", " / ")}]")}{(over.Count > 0 ? " OVER " + string.Join(", ", over) : "")}{(good ? "" : "\n      " + decided?.Replace("\n", " / "))}");
                engine.ForgetAssistantConversation(talk);
                Exclude(false);
                File.WriteAllText(Path.Combine(evidence, "answers.json"), rows.ToJsonString(json));
            }
            engine.CloseAssistant("live-orders");
            var orders = rows.Where(x => (string?)x!["group"] != "question").ToList();
            Console.WriteLine($"{right} of {rows.Count} right; orders {orders.Count(x => (bool)x!["right"]!)} of {orders.Count}; cards with a file or a source that was not meant: {wrong}");
            return 0;
        }, preparer);
    }
}
