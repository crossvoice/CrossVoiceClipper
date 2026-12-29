using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Tests;

/// <summary>D320: «--live-scene-chains store data evidence project parts» finds the lines of up to that many parts each character of a copied project
/// could be given, has the active language model read the ones that sound best of each length, and makes a few of the ones it finds whole. Nothing is
/// stored in the project. Never part of the normal run. Writes <c>evidence/live-scene-chains.json</c> and the sounds beside it.</summary>
static class LiveSceneChains
{
    const int Read = 150, Made = 12;

    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, int parts)
    {
        Directory.CreateDirectory(evidence);
        var watch = Stopwatch.StartNew();
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
        });
        try
        {
            if (!engine.GetModels(refreshGpu: true).Ready) throw new Exception("the store is not ready");
            var project = engine.ListProjects().Single(p => p.Name == projectName);
            engine.OpenProject(project.Id);
            var report = new List<object>();
            foreach (var character in engine.GetComposer(project.Id).Characters)
            {
                var (fitting, pause) = await engine.ScenesForCheckAsync(project.Id, character.VoiceId, CancellationToken.None, parts);
                static string Group(SceneLine l) => $"{l.Joins.Count() + 1}{(l.HasAlone ? " with a loose word" : "")}";
                Console.WriteLine($"{watch.Elapsed:mm\\:ss} {character.Name}: " + string.Join(", ", fitting.GroupBy(Group).OrderBy(g => g.Key).Select(g => $"{g.Key}: {g.Count()}")));
                foreach (var group in fitting.Where(l => l.Then is not null || l.HasAlone).GroupBy(Group).OrderBy(g => g.Key))
                {
                    var lines = SceneJoins.Varied(group, Read);
                    var scores = await engine.JudgeForCheckAsync(character.Name, lines, CancellationToken.None);
                    var good = lines.Zip(scores).Where(x => SceneJoins.ReadsWell(x.First, x.Second.Score)).OrderByDescending(x => x.Second.Score).ThenBy(x => x.First.Cost).ToList();
                    var made = await engine.MakeForCheckAsync(project.Id, good.Take(Made).Select(x => x.First).ToList(), pause, evidence, CancellationToken.None);
                    Console.WriteLine($"{watch.Elapsed:mm\\:ss}   {group.Key}: {lines.Count} read, {scores.Count(s => s.Score == SceneJoins.BrokenSense && s.Reason is null)} broken in the second reading, "
                        + $"{good.Count} whole; of {made.Count} made: " + string.Join(", ", made.GroupBy(m => m.Fault ?? "good").Select(g => $"{g.Key} {g.Count()}")));
                    report.AddRange(good.Select((x, i) => new
                    {
                        character.Name, group = group.Key, text = SceneJoins.Display(x.First), x.Second.Score, x.Second.Reason, cost = Math.Round(x.First.Cost, 2),
                        joins = x.First.Joins.Select(j => j.Kind), parts = x.First.Parts.Select(p => p.Text.Trim()), fault = i < made.Count ? made[i].Fault : null, wav = i < made.Count ? made[i].Wav : null,
                        edges = (i < made.Count ? made[i].Result : null)?.Parts.Select(p => new[] { p.StartMs, p.EndMs }),
                    }));
                }
            }
            File.WriteAllText(Path.Combine(evidence, "live-scene-chains.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions
            {
                WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            }));
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally { await engine.ShutdownAsync(); }
    }
}
