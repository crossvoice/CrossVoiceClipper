using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>Research check on a copy of a real project, never part of the normal run (Voces suggestions, D278):
/// <c>--live-voice-pool pristine.db work evidence project [step]</c>. Copies the database into <c>work/Library/project</c> (the
/// original copy is only read), takes its answers away and gives them back in the order they were given. Before each answer
/// (every <c>step</c> answers), an Engine on the copy (the project is not opened, so no worker runs) reads the Voices tab as a
/// client does: «Muestras por asignar» with 500 samples, and each character's suggestions, with what recognition says about the
/// phrases they show and how long the reads took. Writes <c>evidence/replay.jsonl</c> (one line per read) and, with every answer
/// given, <c>evidence/final.tsv</c> (every phrase's character, likeliest character, score, lead and doubt).</summary>
static class LiveVoicePool
{
    public static int Run(string pristine, string work, string evidence, string projectName, int step)
    {
        (pristine, work, evidence) = (Path.GetFullPath(pristine), Path.GetFullPath(work), Path.GetFullPath(evidence));
        Directory.CreateDirectory(evidence);
        var folder = Path.Combine(work, "Library", projectName);
        var data = Path.Combine(work, "data");
        if (Directory.Exists(work)) Directory.Delete(work, recursive: true);
        Directory.CreateDirectory(folder);
        Directory.CreateDirectory(data);
        File.Copy(pristine, Path.Combine(folder, "clipper-project.db"));
        var labels = ProjectStore.ReadVoices(Path.GetDirectoryName(pristine)!, withPhrases: false).Labels.OrderBy(l => l.LabeledUtc).ToList();
        foreach (var label in labels) ProjectStore.SetLabel(folder, label.PhraseId, null);

        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            RecycleBin = new FakeRecycleBin(Path.Combine(work, "bin")),
            Models = new ModelsOptions
            {
                StoreFolder = Path.Combine(work, "store"), ResumeOnStart = false,
                Gpu = new ModelTests.FakeGpu(GpuStatus.Compatible), Installer = new ModelTests.FakeInstaller(), LlmLauncher = new ModelTests.FakeLauncher(),
            },
            Voices = new VoicesOptions { Preparer = new VoiceTests.FakePreparer() },
        });
        engine.CompleteFirstStart(new FirstStartRequest("es", Path.Combine(work, "Library")));
        var project = engine.ListProjects().Single(p => p.Name == projectName);
        using var output = new StreamWriter(Path.Combine(evidence, "replay.jsonl"));
        var options = new JsonSerializerOptions { WriteIndented = false };
        for (var k = 0; k <= labels.Count; k++)
        {
            if (k % step == 0 || k == labels.Count)
            {
                engine.InvalidateRecognitionForTests();
                var watch = Stopwatch.StartNew();
                var voices = engine.GetVoices(project.Id, 500);
                var firstMs = watch.Elapsed.TotalMilliseconds;
                watch.Restart();
                voices = engine.GetVoices(project.Id, 500);
                var againMs = watch.Elapsed.TotalMilliseconds;
                var suggestions = new Dictionary<string, object>();
                double suggestMs = 0;
                foreach (var voice in voices.Voices.Where(v => v.References > 0))
                {
                    watch.Restart();
                    var detail = engine.GetVoice(project.Id, voice.Id);
                    suggestMs += watch.Elapsed.TotalMilliseconds;
                    suggestions[voice.Id.ToString("N")] = detail.Suggestions.Select(s => new object?[] { s.Id, s.Similarity, s.Attributed }).ToList();
                }
                var matches = engine.PhraseMatches(project.Id);
                // The pool's next cards, the suggestions and the phrase about to be answered.
                var wanted = voices.Pool.Where(p => p.Label is null).Take(80).Select(p => p.Id)
                    .Concat(suggestions.Values.SelectMany(s => ((List<object?[]>)s).Select(x => (string)x[0]!)))
                    .Concat(k < labels.Count ? [labels[k].PhraseId] : []).Distinct();
                var line = new Dictionary<string, object?>
                {
                    ["k"] = k,
                    ["next"] = k < labels.Count ? new object?[] { labels[k].PhraseId, labels[k].Kind.ToString(), labels[k].VoiceId?.ToString("N") } : null,
                    ["firstReadMs"] = Math.Round(firstMs, 1),
                    ["readMs"] = Math.Round(againMs, 1),
                    ["suggestionsMs"] = Math.Round(suggestMs, 1),
                    ["poolMore"] = voices.PoolMore,
                    ["poolItems"] = voices.PoolItems,
                    ["prepared"] = voices.ItemsPrepared,
                    ["total"] = voices.ItemsTotal,
                    ["voices"] = voices.Voices.Select(v => new object?[] { v.Id.ToString("N"), v.Name, v.References, v.Strictness.MinSimilarity, v.Strictness.Margin }).ToList(),
                    ["pool"] = voices.Pool.Select(p => new object?[] { p.Id, p.Label?.ToString(), p.VoiceId?.ToString("N") }).ToList(),
                    ["matches"] = wanted.Where(matches.ContainsKey).ToDictionary(id => id, id => new object?[]
                        { matches[id].VoiceId?.ToString("N"), matches[id].BestId?.ToString("N"), Math.Round(matches[id].BestScore, 4), Math.Round(matches[id].Lead, 4) }),
                    ["suggestions"] = suggestions,
                    ["extra"] = Extra(voices),
                };
                output.WriteLine(JsonSerializer.Serialize(line, options));
                output.Flush();
                Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
                    $"{k}/{labels.Count}: read {firstMs:0} ms (again {againMs:0} ms), suggestions {suggestMs:0} ms, pool {voices.Pool.Count}, prepared {voices.ItemsPrepared}/{voices.ItemsTotal}"));
            }
            if (k < labels.Count) ProjectStore.SetLabel(folder, labels[k].PhraseId, labels[k]);
        }
        engine.InvalidateRecognitionForTests();
        var snapshot = engine.RecognitionSnapshot(project.Id);
        using var final = new StreamWriter(Path.Combine(evidence, "final.tsv"));
        final.Write("phrase\tvoice\tbest\tscore\tlead\tdoubtful\n");
        foreach (var p in snapshot)
            final.Write(string.Create(CultureInfo.InvariantCulture,
                $"{p.Phrase}\t{p.Voice?.ToString("N") ?? "-"}\t{p.Best?.ToString("N") ?? "-"}\t{p.Score:R}\t{p.Lead:R}\t{(p.Doubtful ? 1 : 0)}\n"));
        return 0;
    }

    /// <summary>D278: the possible new characters offered: id, «No» count, files, characters it is not, its «No» answers.</summary>
    static object? Extra(ProjectVoicesDto voices) =>
        voices.NewVoices?.Select(v => new object?[] { v.Id.ToString("N"), v.PhraseIds.Count, v.Items, v.NotOf.Count, v.PhraseIds }).ToList();
}
