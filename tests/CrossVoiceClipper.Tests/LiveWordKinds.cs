using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Tests;

/// <summary>D242: «--live-word-kinds store data evidence project voice…» tags each voice's loose words with the active language model on a
/// copy of a real project, as the Compositor's «Palabras» does, and keeps every word with its kind and the line it was asked with, for
/// checking by hand. Each voice is tagged from scratch (its kept kinds are cleared on the copy first), then read again to time the kept
/// answer. Never part of the normal run; it writes only the copy's project database.</summary>
static class LiveWordKinds
{
    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, string[] voices)
    {
        Directory.CreateDirectory(evidence);
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
        });
        var report = new List<object>();
        if (!engine.GetModels(refreshGpu: true).Ready) throw new Exception("the store is not ready");
        if (Environment.GetEnvironmentVariable("CLIPPER_LIVE_LLM") is { Length: > 0 } llm) engine.ActivateLlm(llm);
        var project = engine.ListProjects().Single(p => p.Name == projectName);
        var composer = engine.GetComposer(project.Id);
        var load = Stopwatch.StartNew();
        await engine.LoadLlmAsync();
        Console.WriteLine($"model {composer.Model} loaded in {load.Elapsed.TotalSeconds:0.0} s");
        foreach (var name in voices)
        {
            var character = composer.Characters.Single(c => c.Name == name);
            engine.ClearWordKindsForTests(project.Id, character.VoiceId);
            var inventory = engine.GetInventory(project.Id, character.VoiceId);
            var watch = Stopwatch.StartNew();
            var kinds = await engine.GetWordKindsAsync(project.Id, character.VoiceId, CancellationToken.None);
            var first = watch.Elapsed.TotalSeconds;
            watch.Restart();
            await engine.GetWordKindsAsync(project.Id, character.VoiceId, CancellationToken.None);
            var again = watch.Elapsed.TotalMilliseconds;
            var lines = engine.WordLinesForTests(project.Id, character.VoiceId);
            var words = inventory.Words.Where(w => w.Cuttable).Select(w => new { w.Text, w.Count, Kind = kinds.Kinds[w.Text], Line = lines.GetValueOrDefault(w.Text, "") })
                .OrderBy(w => w.Kind, StringComparer.Ordinal).ThenBy(w => w.Text, StringComparer.OrdinalIgnoreCase).ToList();
            var counts = words.GroupBy(w => w.Kind).ToDictionary(g => g.Key, g => g.Count());
            Console.WriteLine($"{name}: {words.Count} words in {first:0.0} s (kept: {again:0} ms) · " + string.Join(", ", counts.Select(c => $"{c.Key} {c.Value}")));
            await File.WriteAllLinesAsync(Path.Combine(evidence, $"{name}.tsv"), words.Select(w => $"{w.Kind}\t{w.Text}\t{w.Count}\t{w.Line}"));
            report.Add(new { voice = name, model = composer.Model, words = words.Count, seconds = first, keptMs = again, tagged = kinds.Tagged, counts });
        }
        await File.WriteAllTextAsync(Path.Combine(evidence, "word-kinds.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        await engine.ShutdownAsync();
        return 0;
    }
}
