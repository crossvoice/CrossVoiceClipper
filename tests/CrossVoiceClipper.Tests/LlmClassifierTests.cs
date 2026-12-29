using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Tests;

/// <summary>Slice S5: the real classifier against a fake llama-server on the loopback (review 22): the request
/// (strict schema with the line's id first, temperature 0, thinking off), an answer asked again with its error, a
/// category that was not offered, the unit-by-unit fallback, an unreadable verification and a category text that
/// could not be translated.</summary>
static class LlmClassifierTests
{
    /// <summary>A minimal OpenAI-style chat endpoint: each request is kept and answered with the content
    /// <see cref="Answer"/> gives for it.</summary>
    sealed class FakeLlmServer : IDisposable
    {
        readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        readonly CancellationTokenSource _stop = new();
        public readonly List<JsonObject> Requests = [];
        public Func<JsonObject, string> Answer { get; set; } = _ => "{}";
        /// <summary>S9: why an answer stopped («stop»; «length» when cut at the token limit).</summary>
        public Func<JsonObject, string> Finish { get; set; } = _ => "stop";
        /// <summary>What an answer waits for, outside the lock, so several can be waiting at the same time.</summary>
        public Func<JsonObject, Task> Before { get; set; } = _ => Task.CompletedTask;

        public FakeLlmServer()
        {
            _listener.Start();
            _ = Task.Run(LoopAsync);
        }

        public Uri Address => new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/");

        async Task LoopAsync()
        {
            while (!_stop.IsCancellationRequested)
            {
                TcpClient client;
                try { client = await _listener.AcceptTcpClientAsync(_stop.Token); }
                catch (Exception) { return; }
                _ = Task.Run(() => ServeAsync(client));
            }
        }

        async Task ServeAsync(TcpClient client)
        {
            using var _ = client;
            var stream = client.GetStream();
            var head = new List<byte>();
            var one = new byte[1];
            while (head.Count < 4 || head[^4] != '\r' || head[^3] != '\n' || head[^2] != '\r' || head[^1] != '\n')
            {
                if (await stream.ReadAsync(one) == 0) return;
                head.Add(one[0]);
            }
            var headers = Encoding.ASCII.GetString([.. head]);
            var length = int.Parse(Regex.Match(headers, @"Content-Length:\s*(\d+)", RegexOptions.IgnoreCase).Groups[1].Value);
            var body = new byte[length];
            await stream.ReadExactlyAsync(body);
            var request = JsonNode.Parse(body)!.AsObject();
            await Before(request);
            string content, finish;
            lock (Requests)
            {
                Requests.Add(request);
                finish = Finish(request);
                content = Answer(request);
            }
            var reply = Encoding.UTF8.GetBytes(new JsonObject
            {
                ["choices"] = new JsonArray(new JsonObject { ["message"] = new JsonObject { ["content"] = content }, ["finish_reason"] = finish }),
            }.ToJsonString());
            await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: {reply.Length}\r\nConnection: close\r\n\r\n"));
            await stream.WriteAsync(reply);
        }

        public void Dispose()
        {
            _stop.Cancel();
            _listener.Stop();
        }
    }

    static string System(JsonObject request) => (string)request["messages"]![0]!["content"]!;
    static JsonArray Lines(JsonObject request) => JsonNode.Parse((string)request["messages"]![1]!["content"]!)!.AsArray();
    static bool Correction(JsonObject request) => request["messages"]!.AsArray().Count > 2;

    static string Results(IEnumerable<JsonObject> results) => new JsonObject { ["results"] = new JsonArray([.. results]) }.ToJsonString();

    // Both formats' fields, so one answer fits whichever the classifier asked for (S9, D130).
    static JsonObject Classified(string id, string category, int first, int last) =>
        new()
        {
            ["id"] = id, ["reason"] = "r", ["category"] = category, ["first_word"] = first, ["last_word"] = last,
            ["first_sentence"] = first, ["last_sentence"] = last,
        };

    static readonly ClassifyCategory Follow = new("follow", new CategoryTextDto("Asks to be followed.", ["Follow me."], ""));

    public static void Register(TestRunner t)
    {
        t.Add("llm classifier: the request is a strict schema with the line first, an off-list category is asked again, and the check confirms", async () =>
        {
            using var server = new FakeLlmServer();
            var retries = 0;
            var classifier = new LlmClipClassifier(_ => Task.FromResult((server.Address, "key")), _ => Interlocked.Increment(ref retries));
            server.Answer = request =>
            {
                if (System(request).StartsWith("You check", StringComparison.Ordinal))
                    return Results(Lines(request).Select(l => new JsonObject { ["id"] = (string)l!["id"]!, ["reason"] = "r", ["fits"] = true }));
                // The first answer names a category nobody offered (review 18); the correction is right.
                return Results([Classified("u0", Correction(request) ? "follow" : "bogus", 0, 1), Classified("u1", "none", 0, 0)]);
            };
            var responses = new List<ClassifierResponse>();
            var units = new List<ClassifyUnit> { new("u0", ["Follow", "me"], null, "Hi"), new("u1", ["Hi"], "Follow me", null) };
            var matches = await classifier.ClassifyAsync(units, [Follow], _ => { }, responses.Add, CancellationToken.None);
            var u0 = matches.Single(m => m.UnitId == "u0");
            Assert.True(u0.CategoryId == "follow" && u0.Verified && u0.FirstWord == 0 && u0.LastWord == 1 && !u0.Failed, "classified and confirmed");
            Assert.True(matches.Single(m => m.UnitId == "u1").CategoryId is null, "none");
            Assert.Equal(1, retries, "the off-list answer was asked again once");
            // The «Modelo local» box: the retry, the proposal on its second attempt, the start of the checks and the check.
            Assert.True(responses[0] is { Phase: ClassifierPhase.Classify, Attempt: 1, Error: not null, Answers.Count: 0 }, "the answer asked again");
            Assert.True(responses[1] is { Phase: ClassifierPhase.Classify, Attempt: 2, Batch: 1, Batches: 1, Error: null }
                && responses[1].Answers.Single(a => a.UnitId == "u0") is { CategoryId: "follow", Reason: "r" }, "the proposal with its reason");
            Assert.True(responses[2].Starting && responses[3] is { Phase: ClassifierPhase.Check, Attempt: 1 } && responses[3].Answers.Single().Fits == true, "the check");
            var first = server.Requests[0];
            var item = first["response_format"]!["json_schema"]!["schema"]!["properties"]!["results"]!["items"]!.AsObject();
            Assert.Equal("id", item["properties"]!.AsObject().First().Key, "the line's id comes first (review 8)");
            Assert.True(item["required"]!.AsArray().Select(n => (string)n!).Contains("id") && (bool)first["response_format"]!["json_schema"]!["strict"]!, "strict, with the id required");
            Assert.True((int)first["temperature"]! == 0 && (bool)first["chat_template_kwargs"]!["enable_thinking"]! == false, "temperature 0, thinking off");
            var verify = server.Requests.Last();
            var verifyItem = verify["response_format"]!["json_schema"]!["schema"]!["properties"]!["results"]!["items"]!.AsObject();
            Assert.Equal("id", verifyItem["properties"]!.AsObject().First().Key, "the check's schema too");
        });

        t.Add("llm classifier: words go numbered, and a part that stops mid-sentence comes back as whole sentences (s7.1)", async () =>
        {
            using var server = new FakeLlmServer();
            // S9: S7's format is no longer the default; it is kept, and this test keeps it working.
            var classifier = new LlmClipClassifier(_ => Task.FromResult((server.Address, "key"))) { Format = ClassifyLineFormat.NumberedWords };
            server.Answer = request =>
            {
                if (System(request).StartsWith("You check", StringComparison.Ordinal))
                    return Results(Lines(request).Select(l => new JsonObject { ["id"] = (string)l!["id"]!, ["reason"] = "r", ["fits"] = true }));
                // The model miscounts: the line ends at word 6, it says 4.
                return Results([Classified("u0", "follow", 0, 4)]);
            };
            var units = new List<ClassifyUnit> { new("u0", ["Follow", "me", "now,", "and", "stay", "close", "behind."], null, null) };
            var match = (await classifier.ClassifyAsync(units, [Follow], _ => { }, _ => { }, CancellationToken.None)).Single();
            Assert.True(match.FirstWord == 0 && match.LastWord == 6, $"to the sentence end: {match.FirstWord}..{match.LastWord}");
            var words = Lines(server.Requests[0])[0]!["words"]!.AsArray().Select(w => (string)w!).ToList();
            Assert.True(words[0] == "0:Follow" && words[6] == "6:behind.", "each word with its number: " + string.Join(" ", words));
            Assert.True(System(server.Requests[0]).Contains("numbers of the first and last word", StringComparison.Ordinal), "the prompt asks for the numbers");
            var check = Lines(server.Requests.Last())[0]!;
            Assert.True(check.ToJsonString().Contains("behind", StringComparison.Ordinal), "the check sees the whole sentence");
        });

        t.Add("llm classifier: the line goes as its text, several sentences numbered, and the part comes back by sentences (S9, D130)", async () =>
        {
            using var server = new FakeLlmServer();
            var classifier = new LlmClipClassifier(_ => Task.FromResult((server.Address, "key")));
            server.Answer = request =>
            {
                if (System(request).StartsWith("You check", StringComparison.Ordinal))
                    return Results(Lines(request).Select(l => new JsonObject { ["id"] = (string)l!["id"]!, ["reason"] = "r", ["fits"] = true }));
                // The second sentence of «quote» does it; «one» has one sentence, so its numbers do not matter.
                return Results([Classified("quote", "follow", 1, 1), Classified("one", "follow", 0, 7)]);
            };
            var units = new List<ClassifyUnit>
            {
                new("quote", ["Hold", "on.", "Follow", "me", "now.", "Then", "rest"], "Before", "After"),
                new("one", ["Follow", "me."], null, null),
            };
            var matches = await classifier.ClassifyAsync(units, [Follow], _ => { }, _ => { }, CancellationToken.None);
            var quote = matches.Single(m => m.UnitId == "quote");
            Assert.True(quote is { CategoryId: "follow", FirstWord: 2, LastWord: 4 }, $"the second sentence: {quote.FirstWord}..{quote.LastWord}");
            var one = matches.Single(m => m.UnitId == "one");
            Assert.True(one is { FirstWord: 0, LastWord: 1 }, $"a line of one sentence is whole: {one.FirstWord}..{one.LastWord}");
            var lines = Lines(server.Requests[0]);
            var first = lines.Single(l => (string)l!["id"]! == "quote")!;
            Assert.Equal("Hold on. Follow me now. Then rest", (string)first["line"]!, "the line as its text");
            Assert.True(first["sentences"]!.AsArray().Select(n => (string)n!).SequenceEqual(["0: Hold on.", "1: Follow me now.", "2: Then rest"]), "numbered sentences");
            Assert.True(lines.Single(l => (string)l!["id"]! == "one")!["sentences"] is null && first["words"] is null, "no sentences for one, no numbered words");
            var schema = server.Requests[0]["response_format"]!["json_schema"]!["schema"]!["properties"]!["results"]!["items"]!["properties"]!.AsObject();
            Assert.True(schema.ContainsKey("first_sentence") && !schema.ContainsKey("first_word"), "the schema asks for sentences");
            Assert.True(System(server.Requests[0]).Contains("first and last sentence", StringComparison.Ordinal), "the prompt asks for sentences");
        });

        t.Add("llm classifier: a span one past the end is read as an exclusive end, and a cut-off answer says so (S9)", async () =>
        {
            using var server = new FakeLlmServer();
            var errors = new List<string>();
            var retried = new List<string>();
            var classifier = new LlmClipClassifier(_ => Task.FromResult((server.Address, "key")), retried.Add) { Format = ClassifyLineFormat.NumberedWords };
            var cut = true;
            server.Finish = request => System(request).StartsWith("You classify", StringComparison.Ordinal) && cut ? "length" : "stop";
            server.Answer = request =>
            {
                if (System(request).StartsWith("You check", StringComparison.Ordinal))
                    return Results(Lines(request).Select(l => new JsonObject { ["id"] = (string)l!["id"]!, ["reason"] = "r", ["fits"] = true }));
                if (cut) { cut = false; return "{\"results\": [{\"id\": \"u0\", \"reas"; }
                // The 4B's habit (s8.2): one word, last word 1.
                return Results([Classified("u0", "follow", 0, 1)]);
            };
            var units = new List<ClassifyUnit> { new("u0", ["Follow!"], null, null) };
            var match = (await classifier.ClassifyAsync(units, [Follow], _ => { }, r => { if (r.Error is { } e) errors.Add(e); }, CancellationToken.None)).Single();
            Assert.True(match is { CategoryId: "follow", FirstWord: 0, LastWord: 0, Failed: false }, "accepted as the whole word");
            Assert.True(errors.Count == 1 && errors[0].Contains("cut off", StringComparison.Ordinal), "the cut answer is named: " + string.Join(" | ", errors));
            Assert.True(retried.Count == 1 && retried[0].Contains("cut off", StringComparison.Ordinal), "the reason reaches the retry log");
        });

        t.Add("llm classifier: a batch that never fits is classified unit by unit; an unreadable check confirms nothing", async () =>
        {
            using var server = new FakeLlmServer();
            var classifier = new LlmClipClassifier(_ => Task.FromResult((server.Address, "key")));
            server.Answer = request =>
            {
                if (System(request).StartsWith("You check", StringComparison.Ordinal)) return "not json";
                var lines = Lines(request);
                // The batch of two always answers one line only; alone, «crash» never fits and the rest do.
                if (lines.Count > 1) return Results([Classified((string)lines[0]!["id"]!, "none", 0, 0)]);
                var id = (string)lines[0]!["id"]!;
                return id == "crash" ? "{\"results\": []}" : Results([Classified(id, "follow", 0, 0)]);
            };
            var responses = new List<ClassifierResponse>();
            var units = new List<ClassifyUnit> { new("ok", ["Follow"], null, null), new("crash", ["Crash"], null, null) };
            var matches = await classifier.ClassifyAsync(units, [Follow], _ => { }, responses.Add, CancellationToken.None);
            var ok = matches.Single(m => m.UnitId == "ok");
            Assert.True(ok.CategoryId == "follow" && !ok.Verified && !ok.Failed, "classified alone; the unreadable check did not confirm it");
            Assert.True(matches.Single(m => m.UnitId == "crash").Failed, "a unit that never fits is reported failed");
        });

        t.Add("llm classifier: four batches at the same time, told in their order whichever ends first, with the answers of one at a time", async () =>
        {
            using var server = new FakeLlmServer();
            // Every third line does it, and the check turns down the odd ones.
            server.Answer = request => System(request).StartsWith("You check", StringComparison.Ordinal)
                ? Results(Lines(request).Select(l => new JsonObject { ["id"] = (string)l!["id"]!, ["reason"] = "r", ["fits"] = int.Parse(((string)l["id"]!)[1..]) % 2 == 0 }))
                : Results(Lines(request).Select(l => Classified((string)l!["id"]!, int.Parse(((string)l["id"]!)[1..]) % 3 == 0 ? "follow" : "none", 0, 0)));
            var units = Enumerable.Range(0, 63).Select(i => new ClassifyUnit($"u{i}", ["Follow"], null, null)).ToList();
            async Task<(string Matches, string Told, int Most)> Run(int together, ClassifyCategory category)
            {
                int now = 0, most = 0;
                server.Before = async request =>
                {
                    lock (server) most = Math.Max(most, ++now);
                    // The earlier a batch, the longer it takes: the later ones end first.
                    await Task.Delay(Math.Max(5, 60 - int.Parse(((string)Lines(request)[0]!["id"]!)[1..])));
                    lock (server) now--;
                };
                var told = new List<string>();
                var progress = new List<double>();
                var classifier = new LlmClipClassifier(_ => Task.FromResult((server.Address, "key")), turn: new LlmTurn { Together = together });
                var matches = await classifier.ClassifyAsync(units, [category], progress.Add,
                    r => told.Add(r.Starting ? "checks" : $"{r.Phase} {r.Batch}/{r.Batches}"), CancellationToken.None);
                Assert.True(progress.SequenceEqual(progress.Order()) && progress[^1] == 1, "the progress only grows");
                return (string.Join(' ', matches.Select(m => $"{m.UnitId}:{m.CategoryId}:{m.Verified}")), string.Join(", ", told), most);
            }
            var (alone, four) = (await Run(1, Follow), await Run(4, Follow));
            Assert.True(alone.Most == 1 && four.Most == 4, $"at the same time: {alone.Most} and {four.Most}");
            Assert.Equal(alone.Matches, four.Matches, "the same answers, in the same order");
            Assert.Equal(alone.Told, four.Told, "the same responses, in the same order");
            // Categories too long for a share of the context: only the checks, which carry one category's text per line, could go together, and here not even they.
            var huge = await Run(4, Follow with { Text = new CategoryTextDto(new string('x', 20_000), [], "") });
            Assert.True(huge.Most == 1 && huge.Matches == alone.Matches, $"long requests go alone: {huge.Most}");
            // The same with lines whose letters go as «\uXXXX» in the request, many more tokens than an English line as long.
            var english = units;
            units = [.. english.Select(u => u with { Words = [.. Enumerable.Repeat("Follow", 40)] })];
            Assert.Equal(4, (await Run(4, Follow)).Most, "lines of 240 letters in English go together");
            units = [.. english.Select(u => u with { Words = [.. Enumerable.Repeat("Следуй", 40)] })];
            Assert.Equal(1, (await Run(4, Follow)).Most, "and in Russian alone");
        });

        t.Add("llm classifier: with four at the same time, an answer that cannot be read is asked again and then line by line, as one at a time", async () =>
        {
            using var server = new FakeLlmServer();
            // Lines 7 and 23 spoil every batch they are in; alone, 7 can be read and 23 never.
            server.Answer = request =>
            {
                var ids = Lines(request).Select(l => (string)l!["id"]!).ToList();
                if (System(request).StartsWith("You check", StringComparison.Ordinal)) return Results(ids.Select(id => new JsonObject { ["id"] = id, ["reason"] = "r", ["fits"] = true }));
                if (ids.Contains("u23") || ids.Count > 1 && ids.Contains("u7")) return "{\"results\": []}";
                return Results(ids.Select(id => Classified(id, "follow", 0, 0)));
            };
            var units = Enumerable.Range(0, 40).Select(i => new ClassifyUnit($"u{i}", ["Follow"], null, null)).ToList();
            async Task<(string Matches, string Told)> Run(int together)
            {
                var told = new List<string>();
                var classifier = new LlmClipClassifier(_ => Task.FromResult((server.Address, "key")), turn: new LlmTurn { Together = together });
                var matches = await classifier.ClassifyAsync(units, [Follow], _ => { }, r => told.Add($"{r.Phase} {r.Batch}/{r.Batches} {r.Attempt} {r.Error is null}"), CancellationToken.None);
                Assert.True(matches.Where(m => m.Failed).Select(m => m.UnitId).SequenceEqual(["u23"]) && matches.Count(m => m.CategoryId == "follow") == 39, "only the line that never can be read fails");
                return (string.Join(' ', matches.Select(m => $"{m.UnitId}:{m.CategoryId}:{m.Verified}:{m.Failed}")), string.Join(", ", told));
            }
            Assert.Equal(await Run(1), await Run(4), "the same answers and responses, in the same order");
        });

        t.Add("llm classifier: with four at the same time, one that fails or a pause stops the rest at once", async () =>
        {
            using var server = new FakeLlmServer();
            var units = Enumerable.Range(0, 40).Select(i => new ClassifyUnit($"u{i}", ["Follow"], null, null)).ToList();
            var turn = new LlmTurn { Together = 4 };
            var asked = 0;
            // The fourth request has no server; the three before it are going and would wait a minute.
            var classifier = new LlmClipClassifier(_ => Interlocked.Increment(ref asked) == 4 ? throw new ClipperException(ErrorCodes.ModelsNotReady, "gone") : Task.FromResult((server.Address, "key")),
                turn: turn);
            server.Before = _ => Task.Delay(TimeSpan.FromMinutes(1));
            try { await classifier.ClassifyAsync(units, [Follow], _ => { }, _ => { }, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10)); throw new Exception("it went on"); }
            catch (ClipperException ex) { Assert.Equal(ErrorCodes.ModelsNotReady, ex.Code, "the first failure is the one told"); }
            Assert.True(!turn.Busy && turn.Count == 0, "nobody is left in the line");
            using var stop = new CancellationTokenSource();
            var going = classifier.ClassifyAsync(units, [Follow], _ => { }, _ => { }, stop.Token);
            for (var i = 0; i < 500 && !turn.Busy; i++) await Task.Delay(10);
            stop.Cancel();
            try { await going.WaitAsync(TimeSpan.FromSeconds(10)); throw new Exception("it went on"); }
            catch (OperationCanceledException) { }
            Assert.True(!turn.Busy && turn.Count == 0, "nor after a pause");
        });

        t.Add("llm classifier: a category text the model cannot translate gives null, so it is not kept (D104, review 15)", async () =>
        {
            using var server = new FakeLlmServer();
            var classifier = new LlmClipClassifier(_ => Task.FromResult((server.Address, "key")));
            var own = new CategoryTextDto("Pide que le sigan", ["Sígueme"], "");
            server.Answer = _ => "{\"definition\": \"\"}";
            Assert.True(await classifier.TranslateCategoryAsync(own, CancellationToken.None) is null, "three empty answers: no translation");
            server.Answer = _ => "{\"definition\": \"Asks to be followed\", \"examples\": [\"Follow me\"], \"exclude\": \"\"}";
            var english = await classifier.TranslateCategoryAsync(own, CancellationToken.None);
            Assert.True(english is { Definition: "Asks to be followed" } && english.Examples.SequenceEqual(["Follow me"]), "translated");
        });
    }
}
