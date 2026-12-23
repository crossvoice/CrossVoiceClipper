using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Tests;

/// <summary>M6.2 (D272–D274): «--live-web data store requests.json evidence» asks the whole assistant, with the real model and the real wikis of Clipper's list, for a template of each
/// game of research/m62-wikis, in «Revisión automática». Every request it made is written down with its site, words and outcome, with the pages read, the sections marked and the draft's
/// categories. One template at a time; nothing of a project is open. Never part of the normal run.</summary>
static class LiveWeb
{
    public static async Task<int> RunAsync(string data, string store, string requestsFile, string evidence)
    {
        Directory.CreateDirectory(evidence);
        var requests = JsonNode.Parse(File.ReadAllText(requestsFile))!["requests"]!.AsArray();
        var results = new JsonArray();
        var log = new List<string>();
        void Note(string text)
        {
            log.Add(text);
            Console.WriteLine(text);
        }
        return await LiveAssistant.OnCopyAsync(data, store, async engine =>
        {
            engine.OpenAssistant("live");
            var info = engine.GetAssistant();
            Note($"model {info.Model}, internet modes {string.Join(", ", info.InternetModes ?? [])}");
            foreach (var request in requests)
            {
                var id = (string)request!["id"]!;
                var question = (string)request["text"]!;
                var talk = Guid.NewGuid();
                engine.SetAssistantInternet(AssistantModes.Auto);
                var clock = Stopwatch.StartNew();
                engine.AskAssistant(talk, new AssistantAskRequest(question, null, AssistantPages.Categories));
                AssistantConversationDto Now() => engine.GetAssistantConversation(talk);
                AssistantWebDto? Web() => Now().Turns.SelectMany(t => t.Blocks).Select(b => b.Web).LastOrDefault(w => w is not null);
                AssistantDraftDto? Draft() => Now().Turns.SelectMany(t => t.Blocks).Select(b => b.Draft).LastOrDefault(d => d is not null);
                // The question's turn, then the requests, then the draft's texts.
                var until = Environment.TickCount64 + 600_000;
                while (Environment.TickCount64 < until)
                {
                    var turn = Now().Turns[^1];
                    var turnDone = turn.State is AssistantTurnState.Done or AssistantTurnState.Failed or AssistantTurnState.Cancelled;
                    var web = Web();
                    // D283: as the plan says, it goes beyond the wikis when it asks, and writes with what it read at the limit.
                    if (web is { Widen: true, Ended: false })
                    {
                        Note($"{id}      asked to go beyond the wikis after {web.Used} requests: yes");
                        try { engine.WidenWeb(talk, web.Id, true); } catch (ClipperException) { }
                    }
                    else if (web is { More: true, Ended: false })
                    {
                        Note($"{id}      asked to go on after {web.Used} requests: write with what it read");
                        try { engine.MoreWeb(talk, web.Id, false); } catch (ClipperException) { }
                    }
                    else if (turnDone && (web is null || web.Ended || web.Asks) && Draft() is not { Writing: true }) break;
                    await Task.Delay(250);
                }
                var seconds = clock.Elapsed.TotalSeconds;
                var last = Now().Turns[^1];
                var webNow = Web();
                var draft = Draft();
                var said = last.Blocks.Where(b => b.Text is not null).Select(b => b.Text!.Key).ToList();
                var entry = new JsonObject
                {
                    ["id"] = id, ["text"] = question, ["state"] = last.State.ToString(), ["error"] = last.ErrorReason, ["seconds"] = Math.Round(seconds, 1),
                    ["said"] = new JsonArray([.. said.Select(s => (JsonNode)s)]),
                    ["paste"] = last.Blocks.Any(b => b.Paste),
                    // D283: where the lines seem to be, on a site Clipper does not read, to open.
                    ["open"] = last.Blocks.FirstOrDefault(b => b.Paste)?.Open,
                    ["search"] = last.Blocks.FirstOrDefault(b => b.Paste)?.Search,
                    ["level"] = webNow?.Level,
                    ["answer"] = string.Join("\n", last.Blocks.Where(b => b.Lines is not null).SelectMany(b => b.Lines!).Select(l => string.Concat(l.Spans.Select(x => x.Text)))),
                    ["sources"] = new JsonArray([.. last.Blocks.Where(b => b.Sources is not null).SelectMany(b => b.Sources!).Select(p => (JsonNode)$"{p.Title} · {p.Wiki} · {p.Address}")]),
                    ["requests"] = new JsonArray([.. (webNow?.Requests ?? []).Select(r => (JsonNode)new JsonObject
                    {
                        ["kind"] = r.Kind, ["source"] = r.Source, ["site"] = r.Site, ["words"] = r.Words, ["state"] = r.State.ToString(), ["note"] = r.Note?.Key, ["count"] = r.Note?.Count,
                    })]),
                    ["draft"] = draft is null ? null : new JsonObject
                    {
                        ["name"] = draft.Name, ["pages"] = new JsonArray([.. (draft.Pages ?? []).Select(p => (JsonNode)$"{p.Title} · {p.Wiki} · {p.Licence}")]),
                        ["categories"] = new JsonArray([.. draft.Categories.Select(c => (JsonNode)$"{c.Name}: {c.Text.Definition}")]),
                    },
                };
                results.Add(entry);
                Note($"{id} {seconds,6:0.0}s «{question}» → {last.State} {string.Join(" ", said)}{(last.Blocks.Any(b => b.Paste) ? " +paste" : "")}{(last.Blocks.FirstOrDefault(b => b.Paste)?.Open is { } open ? " open " + open : "")}");
                foreach (var r in webNow?.Requests ?? []) Note($"     {r.Kind,-6} {r.Site,-26} {r.Words,-40} {r.State} {r.Note?.Key}{(r.Note?.Count is { } n ? " " + n : "")}");
                if (draft is not null)
                {
                    Note($"     draft «{draft.Name}», {draft.Categories.Count} categories: {string.Join(", ", draft.Categories.Select(c => c.Name))}");
                    engine.DiscardDraft(talk, draft.Id);
                }
                if (webNow is { Ended: false }) engine.StopWeb(talk, webNow.Id);
                engine.ForgetAssistantConversation(talk);
                File.WriteAllText(Path.Combine(evidence, "results.json"), results.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
                File.WriteAllLines(Path.Combine(evidence, "log.txt"), log);
            }
            engine.CloseAssistant("live");
            return 0;
        });
    }
}
