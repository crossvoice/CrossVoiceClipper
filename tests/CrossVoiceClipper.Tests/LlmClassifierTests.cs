using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;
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
            string content;
            lock (Requests)
            {
                Requests.Add(request);
                content = Answer(request);
            }
            var reply = Encoding.UTF8.GetBytes(new JsonObject
            {
                ["choices"] = new JsonArray(new JsonObject { ["message"] = new JsonObject { ["content"] = content } }),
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

    static JsonObject Classified(string id, string category, int first, int last) =>
        new() { ["id"] = id, ["reason"] = "r", ["category"] = category, ["first_word"] = first, ["last_word"] = last };

    static readonly ClassifyCategory Follow = new("follow", new CategoryTextDto("Asks to be followed.", ["Follow me."], ""));

    public static void Register(TestRunner t)
    {
        t.Add("llm classifier: the request is a strict schema with the line first, an off-list category is asked again, and the check confirms", async () =>
        {
            using var server = new FakeLlmServer();
            var retries = 0;
            var classifier = new LlmClipClassifier(_ => Task.FromResult((server.Address, "key")), () => Interlocked.Increment(ref retries));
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
            var classifier = new LlmClipClassifier(_ => Task.FromResult((server.Address, "key")));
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
