using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

/// <summary>What the assistant's model wrote for a request, and what it cost: the tokens read (of them, the ones llama-server already had) and
/// written. <see cref="Whole"/>: it ended by itself, not at the limit.</summary>
internal sealed record AssistantAnswer(string Content, int PromptTokens = 0, int CachedTokens = 0, int AnswerTokens = 0, bool Whole = true);

/// <summary>A step of a model that uses tools (M6.2, D274): the conversation so far, the tools it may call (none for its last step), whether it thinks first, and what it may
/// think and write.</summary>
internal sealed record AssistantToolsPrompt(IReadOnlyList<JsonObject> Messages, JsonArray? Tools, bool Think, int MaxTokens, double Temperature, double TopP, int TopK);

/// <summary>A tool the model called, with its arguments as it wrote them.</summary>
internal sealed record AssistantToolCall(string Id, string Name, string Arguments);

/// <summary>What a step of a model with tools wrote: its words (without its thinking) and the tools it called. <see cref="Whole"/>: it ended by itself, not at the limit.</summary>
internal sealed record AssistantToolAnswer(string Content, IReadOnlyList<AssistantToolCall> Calls, bool Whole, int PromptTokens = 0, int AnswerTokens = 0);

/// <summary>The language model's side of the assistant (M8, M7.1). The real one talks to llama-server; tests use a fake that writes the same text.</summary>
internal interface IAssistantModel
{
    /// <summary>Waits for the turn in front of the model and loads it if it has to: both requests of a question go under it, until it is disposed.</summary>
    Task<IDisposable> EnterAsync(CancellationToken cancellation);

    /// <summary>The first request (M8): an action, a topic or a reason, held by the grammar. <paramref name="whole"/>: with its own words after a topic too, for a model that does not
    /// converse; otherwise it is only read until it has decided.</summary>
    Task<AssistantAnswer> AskAsync(AssistantScene scene, string question, bool whole, CancellationToken cancellation);

    /// <summary>The short one between the two (M7.1): the guide's sections that answer the question, by their numbers.</summary>
    Task<AssistantAnswer> PickAsync(IReadOnlyList<AssistantMessage> messages, CancellationToken cancellation);

    /// <summary>The second one (M7.1): the answer, written freely; <paramref name="wrote"/> is given each piece as it comes.</summary>
    Task<AssistantAnswer> TalkAsync(AssistantChatPrompt prompt, Action<string> wrote, CancellationToken cancellation);

    /// <summary>A request of a template's draft (M6.1), its answer held by a schema or a grammar.</summary>
    Task<AssistantAnswer> FillAsync(AssistantForm form, CancellationToken cancellation);

    /// <summary>A step of the model that searches and reads the wikis by itself (M6.2, D274), with tools and thinking.</summary>
    Task<AssistantToolAnswer> ToolsAsync(AssistantToolsPrompt prompt, CancellationToken cancellation);

    /// <summary>The context the model was loaded with, in tokens.</summary>
    int Context { get; }
}

/// <summary>llama-server's chat endpoint, thinking off and streamed. The first request goes with the assistant's grammar at temperature 0 (study §4.3; not tool
/// calling, which cannot be joined to a grammar and an imported model may lack) and stops being read once it has decided; the second one goes without a
/// grammar, at a chat's temperature.</summary>
internal sealed class LlmAssistant(Func<CancellationToken, Task<(Uri BaseAddress, string ApiKey)>> server, LlmTurn? turn = null, Func<int>? context = null) : IAssistantModel
{
    /// <summary>For each request, from when it has its turn.</summary>
    internal static TimeSpan RequestTimeout { get; set; } = TimeSpan.FromMinutes(2);
    /// <summary>For a pasted list: 40 categories are some 2,400 tokens, more than two minutes with part of the model in system memory.</summary>
    static readonly TimeSpan ListTimeout = TimeSpan.FromMinutes(6);
    /// <summary>The same drafts again, for the measurement; null for others each time.</summary>
    internal static int? Seed { get; set; }
    /// <summary>Another temperature for the second request, for the measurement.</summary>
    internal static double TalkTemperature { get; set; } = AssistantChat.Temperature;
    /// <summary>An answer that is not read to its end is closed at once: .NET would go on reading it for up to two seconds, and llama-server writing it in its only slot.</summary>
    static readonly HttpClient Http = new(new SocketsHttpHandler { ResponseDrainTimeout = TimeSpan.Zero }) { Timeout = Timeout.InfiniteTimeSpan };

    public int Context => context?.Invoke() ?? 0;

    sealed class NoTurn : IDisposable
    {
        public void Dispose() { }
    }

    public async Task<IDisposable> EnterAsync(CancellationToken cancellation)
    {
        // The turn first: a question waits for the request going on, never for the whole extraction, and its two minutes start afterwards.
        var held = turn is null ? new NoTurn() : await turn.EnterAsync(LlmTurn.Person, cancellation).ConfigureAwait(false);
        try { await server(cancellation).ConfigureAwait(false); }
        catch
        {
            held.Dispose();
            throw;
        }
        return held;
    }

    public Task<AssistantAnswer> AskAsync(AssistantScene scene, string question, bool whole, CancellationToken cancellation)
    {
        // Everything fits the smallest context; a larger one gets the whole lists and every earlier exchange.
        var room = Context >= LlmContext.Grounded ? AssistantLanguage.LargeData : AssistantLanguage.SmallData;
        return SendAsync(new JsonObject
        {
            ["messages"] = new JsonArray(
                new JsonObject { ["role"] = "system", ["content"] = AssistantLanguage.System(scene) },
                new JsonObject { ["role"] = "user", ["content"] = AssistantLanguage.User(scene, question, room) }),
            ["temperature"] = 0,
            ["max_tokens"] = AssistantLanguage.AnswerTokens,
            ["grammar"] = AssistantLanguage.Grammar(scene),
        }, null, whole ? null : AssistantLanguage.Decided, cancellation);
    }

    static JsonArray Messages(IEnumerable<AssistantMessage> messages) => new([.. messages.Select(m => (JsonNode)new JsonObject { ["role"] = m.Role, ["content"] = m.Content })]);

    public Task<AssistantAnswer> PickAsync(IReadOnlyList<AssistantMessage> messages, CancellationToken cancellation) => SendAsync(new JsonObject
    {
        ["messages"] = Messages(messages), ["temperature"] = 0, ["max_tokens"] = AssistantChat.PickTokens, ["grammar"] = AssistantChat.PickGrammar,
    }, null, null, cancellation);

    public Task<AssistantAnswer> TalkAsync(AssistantChatPrompt prompt, Action<string> wrote, CancellationToken cancellation) => SendAsync(new JsonObject
    {
        ["messages"] = Messages(prompt.Messages),
        ["temperature"] = TalkTemperature,
        ["top_p"] = AssistantChat.TopP,
        ["top_k"] = AssistantChat.TopK,
        ["max_tokens"] = prompt.MaxTokens,
    }, wrote, null, cancellation);

    public Task<AssistantAnswer> FillAsync(AssistantForm form, CancellationToken cancellation)
    {
        var body = new JsonObject { ["messages"] = Messages(form.Messages), ["temperature"] = form.Temperature, ["max_tokens"] = form.MaxTokens };
        if (form.Schema is { } schema)
            body["response_format"] = new JsonObject { ["type"] = "json_schema", ["json_schema"] = new JsonObject { ["name"] = "answer", ["strict"] = true, ["schema"] = schema.DeepClone() } };
        if (form.Grammar is { } grammar) body["grammar"] = grammar;
        if (Seed is { } seed) body["seed"] = seed;
        return SendAsync(body, null, null, cancellation, form.Kind == AssistantForm.List ? ListTimeout : null);
    }

    /// <summary>A step with tools may think for a while before it writes: 8,192 tokens with part of the model in system memory.</summary>
    static readonly TimeSpan ToolsTimeout = TimeSpan.FromMinutes(6);

    public async Task<AssistantToolAnswer> ToolsAsync(AssistantToolsPrompt prompt, CancellationToken cancellation)
    {
        var (address, key) = await server(cancellation).ConfigureAwait(false);
        var body = new JsonObject
        {
            ["messages"] = new JsonArray([.. prompt.Messages.Select(m => m.DeepClone())]),
            ["temperature"] = prompt.Temperature, ["top_p"] = prompt.TopP, ["top_k"] = prompt.TopK, ["max_tokens"] = prompt.MaxTokens,
            ["chat_template_kwargs"] = new JsonObject { ["enable_thinking"] = prompt.Think },
            ["stream"] = true, ["timings_per_token"] = true,
        };
        if (prompt.Tools is { Count: > 0 } tools) body["tools"] = tools.DeepClone();
        if (Seed is { } seed) body["seed"] = seed;
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(address, "v1/chat/completions"))
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(ToolsTimeout);
        try
        {
            using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                var said = await response.Content.ReadAsStringAsync(limit.Token).ConfigureAwait(false);
                // Too long for the context: the caller leaves out what it read first and asks again.
                throw Failed($"llama-server answered {(int)response.StatusCode}: {said}", said.Contains("context", StringComparison.OrdinalIgnoreCase) ? "context" : "llm");
            }
            using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(limit.Token).ConfigureAwait(false), Encoding.UTF8);
            var content = new StringBuilder();
            var calls = new SortedDictionary<int, (string Id, StringBuilder Name, StringBuilder Arguments)>();
            var (read, written, whole) = (0, 0, true);
            while (await reader.ReadLineAsync(limit.Token).ConfigureAwait(false) is { } line)
            {
                if (!line.StartsWith("data: ", StringComparison.Ordinal))
                {
                    if (line.StartsWith("error", StringComparison.Ordinal)) throw Failed("llama-server: " + line, "llm");
                    continue;
                }
                if (line == "data: [DONE]") break;
                var piece = JsonNode.Parse(line[6..]);
                if (piece?["error"] is { } error) throw Failed("llama-server: " + error.ToJsonString(), "llm");
                if (piece?["timings"] is { } timings) (read, written) = (((int?)timings["prompt_n"] ?? 0) + ((int?)timings["cache_n"] ?? 0), (int?)timings["predicted_n"] ?? written);
                if (piece?["choices"] is not JsonArray { Count: > 0 } choices) continue;
                if ((string?)choices[0]?["finish_reason"] == "length") whole = false;
                var delta = choices[0]?["delta"];
                if ((string?)delta?["content"] is { Length: > 0 } text) content.Append(text);
                if (delta?["tool_calls"] is JsonArray pieces)
                    foreach (var call in pieces.OfType<JsonObject>())
                    {
                        var index = (int?)call["index"] ?? 0;
                        if (!calls.TryGetValue(index, out var one)) calls[index] = one = ("", new StringBuilder(), new StringBuilder());
                        if ((string?)call["id"] is { Length: > 0 } id) calls[index] = one = (id, one.Name, one.Arguments);
                        one.Name.Append((string?)call["function"]?["name"]);
                        one.Arguments.Append((string?)call["function"]?["arguments"]);
                    }
            }
            return new AssistantToolAnswer(content.ToString(), [.. calls.Select(c => new AssistantToolCall(c.Value.Id.Length > 0 ? c.Value.Id : $"call{c.Key}", c.Value.Name.ToString(), c.Value.Arguments.ToString()))],
                whole, read, written);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested) { throw Failed("llama-server did not answer in time", "time"); }
        catch (Exception ex) when (ex is HttpRequestException or IOException) { throw Failed(ex.Message, "llm", ex); }
        catch (JsonException ex) { throw Failed($"llama-server's answer is not JSON: {ex.Message}", "llm", ex); }
    }

    async Task<AssistantAnswer> SendAsync(JsonObject body, Action<string>? wrote, Func<string, bool>? enough, CancellationToken cancellation, TimeSpan? timeout = null)
    {
        var (address, key) = await server(cancellation).ConfigureAwait(false);
        body["chat_template_kwargs"] = new JsonObject { ["enable_thinking"] = false };
        body["stream"] = true;
        // Each piece says what was read so far, so one that is not read to its end is counted too.
        body["timings_per_token"] = true;
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(address, "v1/chat/completions"))
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(timeout ?? RequestTimeout);
        try
        {
            using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw Failed($"llama-server answered {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync(limit.Token).ConfigureAwait(false)}", "llm");
            using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(limit.Token).ConfigureAwait(false), Encoding.UTF8);
            var content = new StringBuilder();
            var (read, cached, written, whole) = (0, 0, 0, true);
            while (await reader.ReadLineAsync(limit.Token).ConfigureAwait(false) is { } line)
            {
                if (!line.StartsWith("data: ", StringComparison.Ordinal))
                {
                    if (line.StartsWith("error", StringComparison.Ordinal)) throw Failed("llama-server: " + line, "llm");
                    continue;
                }
                if (line == "data: [DONE]") break;
                var piece = JsonNode.Parse(line[6..]);
                if (piece?["error"] is { } error) throw Failed("llama-server: " + error.ToJsonString(), "llm");
                if (piece?["timings"] is { } timings)
                    (read, cached, written) = ((int?)timings["prompt_n"] ?? read, (int?)timings["cache_n"] ?? cached, (int?)timings["predicted_n"] ?? written);
                if (piece?["choices"] is not JsonArray { Count: > 0 } choices) continue;
                if ((string?)choices[0]?["finish_reason"] == "length") whole = false;
                if ((string?)choices[0]?["delta"]?["content"] is not { Length: > 0 } text) continue;
                content.Append(text);
                wrote?.Invoke(text);
                // Closing the answer is how llama-server is told to stop writing it.
                if (enough is not null && enough(content.ToString())) break;
            }
            return new AssistantAnswer(content.ToString(), read + cached, cached, written, whole);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested) { throw Failed("llama-server did not answer in time", "time"); }
        catch (Exception ex) when (ex is HttpRequestException or IOException) { throw Failed(ex.Message, "llm", ex); }
        catch (JsonException ex) { throw Failed($"llama-server's answer is not JSON: {ex.Message}", "llm", ex); }
    }

    static ClipperException Failed(string detail, string reason, Exception? inner = null) => new(ErrorCodes.AssistantFailed, detail, ClipperException.Arg("reason", reason), inner);
}
