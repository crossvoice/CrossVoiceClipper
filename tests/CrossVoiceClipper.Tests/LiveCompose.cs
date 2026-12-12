using System.Text.Json;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Tests;

/// <summary>N2: «--live-compose server key evidence [runs.txt]» asks a running llama-server for lines with the composer's own grammar and
/// prompt (<see cref="LlmPhraseComposer"/>), for two categories and two requests, over a fixed list of runs (one per line in
/// <c>runs.txt</c>, or Mando's lines of the S1 fixtures). It checks that llama-server takes the grammar and that every line splits into
/// the runs, and writes the lines to <c>evidence/live-compose.json</c>. Never part of the normal run; no project is read.</summary>
static class LiveCompose
{
    static readonly string[] MandoRuns =
    [
        "stay down", "you little womp rat", "don't worry", "i can pay handsomely", "for", "the little one", "that would be a great honor",
        "droid", "i can't accept", "take your pick", "are you out of your mind", "thanks", "that's very kind", "i'm a mandalorian",
        "weapons are part of my religion", "this is the way", "i have spoken", "come on", "let's go", "stay close", "no", "yes",
        "help", "i need you", "get in", "get out", "hold on", "wait", "don't move", "follow me", "sorry", "good", "you", "me",
        "kid", "the kid", "stays with me", "i'll come back for you", "you have something i want", "it's not safe", "we're leaving",
    ];

    public static async Task<int> RunAsync(string server, string key, string evidence, string? runsFile)
    {
        var runs = runsFile is null ? MandoRuns.ToList() : File.ReadAllLines(runsFile).Select(Composition.LineKey).Where(l => l.Length > 0).Distinct().ToList();
        var keys = runs.ToHashSet();
        var composer = new LlmPhraseComposer(_ => Task.FromResult((new Uri(server), key)));
        var asks = new List<ComposeAsk>
        {
            new("Mando", "thanks", new CategoryTextDto("Thanks someone for help or a favor.", ["Thank you.", "Thanks, I owe you one."], ""), null, runs, [], 3),
            new("Mando", "insult", new CategoryTextDto("Insults, provokes or mocks someone.", ["You idiot.", "Nice aim, genius."], ""), null, runs, [], 3),
            new("Mando", null, null, "a joke about the kid who keeps pressing buttons", runs, [], 3),
            new("Mando", null, null, "say goodbye to a friend", runs, ["this is the way"], 3),
        };
        var results = new List<object>();
        var failures = 0;
        foreach (var ask in asks)
        {
            var started = DateTime.UtcNow;
            IReadOnlyList<string> lines;
            try { lines = await composer.ProposeAsync(ask, CancellationToken.None); }
            catch (ClipperException ex)
            {
                Console.WriteLine($"FAIL {ask.CategoryName ?? ask.Request}: {ex.Code} {ex.Detail}");
                failures++;
                results.Add(new { ask = ask.CategoryName ?? ask.Request, error = ex.Detail });
                continue;
            }
            var split = lines.Select(l => (Line: l, Split: Composition.Segment(l, keys))).ToList();
            var bad = split.Count(s => s.Split.Missing.Count > 0 || s.Split.Pieces.Count == 0);
            failures += bad + (lines.Count == 3 ? 0 : 1);
            Console.WriteLine($"{(bad == 0 && lines.Count == 3 ? "PASS" : "FAIL")} {ask.CategoryName ?? ask.Request} ({(DateTime.UtcNow - started).TotalSeconds:0.0} s)");
            foreach (var (line, (pieces, missing)) in split) Console.WriteLine($"  {line}  →  {string.Join(" | ", pieces)}{(missing.Count > 0 ? "  MISSING " + string.Join(",", missing) : "")}");
            results.Add(new { ask = ask.CategoryName ?? ask.Request, seconds = (DateTime.UtcNow - started).TotalSeconds,
                lines = split.Select(s => new { s.Line, pieces = s.Split.Pieces, missing = s.Split.Missing }) });
        }
        Directory.CreateDirectory(evidence);
        await File.WriteAllTextAsync(Path.Combine(evidence, "live-compose.json"), JsonSerializer.Serialize(new
        {
            runs = runs.Count, grammarBytes = Composition.Grammar(runs, 3).Length, failures, results,
        }, new JsonSerializerOptions { WriteIndented = true }));
        return failures == 0 ? 0 : 1;
    }
}
