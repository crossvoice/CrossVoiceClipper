using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Tests;

/// <summary>Live measurement, never part of the normal run (I4, D32): the clips' translation into each interface language, with the classifier's own
/// request through the real llama-server, over the lines of research/i4-languages. It writes every translation to be read back, and counts by itself only
/// what needs no reading: lines without a translation, and the language Clipper's detector reads in each.</summary>
static class LiveTranslate
{
    /// <summary>«--live-translate server card model lines.json evidence [languages=a,b] [context=N]».</summary>
    public static async Task<int> RunAsync(string serverExe, string card, string model, string file, string evidence, IReadOnlyList<string> options)
    {
        Directory.CreateDirectory(evidence);
        string? Text(string name) => options.FirstOrDefault(o => o.StartsWith(name, StringComparison.Ordinal))?[name.Length..];
        var context = int.Parse(Text("context=") ?? "8192");
        var languages = Text("languages=")?.Split(',') ?? [.. Languages.Supported.Where(l => l != Languages.English)];
        var lines = JsonNode.Parse(File.ReadAllText(file))!["lines"]!.AsArray().Select(l => ((string)l!["id"]!, (string)l["text"]!)).ToList();
        var launcher = new LlamaServerLauncher(() => new ChosenCard(card, 0));
        await using var server = await launcher.StartAsync(serverExe, model, context, null, Path.Combine(evidence, "llama-server.log"), CancellationToken.None);
        var classifier = new LlmClipClassifier(_ => Task.FromResult((server.BaseAddress, server.ApiKey)));
        var all = new JsonObject();
        // The instructions' own bytes: a build made from a working copy with Windows line ends carries others.
        var asked = (string)typeof(LlmClipClassifier).GetField("TranslateSystem", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
        var summary = new JsonObject
        {
            ["model"] = Path.GetFileName(model), ["lines"] = lines.Count, ["instructions_line_ends"] = asked.Contains('\r') ? "CRLF" : "LF",
            ["instructions_sha256"] = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(asked))),
        };
        foreach (var language in languages)
        {
            var watch = Stopwatch.StartNew();
            var got = await classifier.TranslateAsync(lines, language, CancellationToken.None);
            var ms = watch.ElapsedMilliseconds;
            var rows = new JsonObject();
            foreach (var (id, text) in lines)
                rows[id] = got.TryGetValue(id, out var translation)
                    ? new JsonObject { ["text"] = text, ["translation"] = translation, ["read_as"] = AssistantTongue.Of(translation) }
                    : new JsonObject { ["text"] = text, ["translation"] = null };
            all[language] = rows;
            var read = got.Values.Count(t => AssistantTongue.Of(t) is { } l && (l == language || Pair(l, language)));
            summary[language] = $"translated {got.Count}/{lines.Count}, read as the language {read}, {ms / 1000.0:0.0} s";
            Console.WriteLine($"{language}: {summary[language]}");
        }
        var json = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        File.WriteAllText(Path.Combine(evidence, "translations.json"), all.ToJsonString(json));
        File.WriteAllText(Path.Combine(evidence, "summary.json"), summary.ToJsonString(json));
        return 0;
    }

    /// <summary>«--tongue [screen=same|es|en] file.json…»: without a model, the language Clipper's detector reads in each request of a translated M8 set or each
    /// turn of a conversation set (I4's bar: 190 of 200, never a wrong script); a pair a line cannot tell apart counts as right. With «screen», the interface's
    /// language is the text's own («same») or the one named.</summary>
    public static int Tongue(IReadOnlyList<string> args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var screen = args.FirstOrDefault(a => a.StartsWith("screen=", StringComparison.Ordinal))?[7..];
        foreach (var file in args.Where(a => !a.StartsWith("screen=", StringComparison.Ordinal)))
        {
            var root = JsonNode.Parse(File.ReadAllText(file))!;
            var texts = root["requests"] is JsonArray requests
                ? requests.Select(r => ((string)r!["id"]!, (string)r["lang"]!, (string)r["text"]!)).ToList()
                : root["conversations"]!.AsArray().SelectMany(c => c!["turns"]!.AsArray().Select((t, i) => ($"{(string)c["id"]!}#{i + 1}", (string)c["lang"]!, (string)t!))).ToList();
            var wrong = texts.Select(r => (r.Item1, r.Item2, r.Item3, Read: AssistantTongue.Of(r.Item3, screen == "same" ? r.Item2 : screen)))
                .Where(r => r.Read != r.Item2 && !(r.Read is { } read && Pair(read, r.Item2))).ToList();
            Console.WriteLine($"{texts[0].Item2}: {texts.Count - wrong.Count}/{texts.Count}" + string.Concat(wrong.Select(w => $"\n  {w.Item1} → {w.Read ?? "null"}: {w.Item3}")));
        }
        return 0;
    }

    /// <summary>Two languages a line cannot tell apart, which Clipper decides by the interface's language.</summary>
    static bool Pair(string read, string language) =>
        new[] { ("pt-BR", "pt-PT"), ("da", "nb-NO"), ("cs", "sk"), ("zh-Hans", "zh-Hant"), ("ru", "uk") }.Any(p => (p.Item1, p.Item2) == (read, language) || (p.Item2, p.Item1) == (read, language));
}
