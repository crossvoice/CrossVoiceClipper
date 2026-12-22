using System.Text.Json;
using System.Text.Json.Nodes;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>A conversation with a model that calls tools (M6.2, D274), whatever its tools are: its calls and their results as llama-server's chat endpoint takes them, its size in
/// characters of text, and what leaves it first when it outgrows the model's context. M6.2's wikis use it (<see cref="WebTools"/>); another loop with other tools can too.</summary>
internal static class ToolConversation
{
    /// <summary>What the model wrote and the tools it called, as the conversation keeps it.</summary>
    public static JsonObject Called(string content, IReadOnlyList<(string Id, string Name, string Arguments)> calls) => new()
    {
        ["role"] = "assistant", ["content"] = content,
        ["tool_calls"] = new JsonArray([.. calls.Select(c => (JsonNode)new JsonObject
        {
            ["id"] = c.Id, ["type"] = "function", ["function"] = new JsonObject { ["name"] = c.Name, ["arguments"] = c.Arguments },
        })]),
    };

    /// <summary>A tool's result for the model.</summary>
    public static JsonObject Answered(string id, string text) => new() { ["role"] = "tool", ["tool_call_id"] = id, ["content"] = text };

    /// <summary>A last message of mine, as when its tools are taken away and it must answer.</summary>
    public static JsonObject Now(string text) => new() { ["role"] = "user", ["content"] = text };

    const string LeftOutText = "(read before; left out to make room. Read it again if you need it.)";

    /// <summary>The conversation's size in characters of text, as the model reads it: what each message says and the arguments of its calls, never JSON's escapes.</summary>
    public static int Size(IEnumerable<JsonObject> messages) => messages.Sum(m => (Text(m["content"])?.Length ?? 0) + 16
        + (m["tool_calls"] is JsonArray calls ? calls.Sum(c => (Text(c?["function"]?["arguments"])?.Length ?? 0) + (Text(c?["function"]?["name"])?.Length ?? 0) + 16) : 0));

    /// <summary>The conversation within <paramref name="chars"/>: what was read first leaves it first, and is read again from what Clipper kept if the model asks for it. Returns how many
    /// results were left out.</summary>
    public static int Fit(List<JsonObject> messages, int chars)
    {
        var left = 0;
        while (chars > 0 && Size(messages) > chars && messages.FirstOrDefault(m => (string?)m["role"] == "tool" && Text(m["content"]) != LeftOutText) is { } old)
        {
            old["content"] = LeftOutText;
            left++;
        }
        return left;
    }

    /// <summary>The ids of the calls whose results were left out: the same call is no longer «already done».</summary>
    public static IEnumerable<string> LeftOut(IEnumerable<JsonObject> messages) =>
        messages.Where(m => (string?)m["role"] == "tool" && Text(m["content"]) == LeftOutText).Select(m => Text(m["tool_call_id"]) ?? "");

    /// <summary>A value that is text, or null for anything else (a number, a list, an object).</summary>
    public static string? Text(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    /// <summary>A tool call's arguments, when they are a JSON object.</summary>
    public static JsonObject? Arguments(string arguments)
    {
        try { return JsonNode.Parse(arguments.Length == 0 ? "{}" : arguments) as JsonObject; }
        catch (JsonException) { return null; }
    }
}
