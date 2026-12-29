using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Tests;

/// <summary>D317: «--live-scenes store data evidence project judge|no» lists the lines each character of a copied project could be given, joined
/// inside its scenes, with how far apart their parts sound and, with «judge», the active language model's score of each. Nothing is stored.
/// Never part of the normal run. Writes <c>evidence/live-scenes.json</c>.</summary>
static class LiveScenes
{
    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, bool judge)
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
                var start = watch.Elapsed;
                var (lines, pause) = await engine.ScenesForCheckAsync(project.Id, character.VoiceId, CancellationToken.None);
                var found = watch.Elapsed - start;
                var scores = judge && lines.Count > 0 ? await engine.JudgeForCheckAsync(character.Name, lines, CancellationToken.None) : [];
                Console.WriteLine($"{watch.Elapsed:mm\\:ss} {character.Name}: {lines.Count(l => l.Then is null && l.Kind == SceneJoinKinds.Pause)} with a pause, " +
                    $"{lines.Count(l => l.Then is null && l.Kind == SceneJoinKinds.Word)} in a word, {lines.Count(l => l.Then is not null)} of more than two parts, usual pause {pause} ms, {found.TotalSeconds:0.0} s" +
                    (judge ? $", {scores.Zip(lines).Count(x => SceneJoins.ReadsWell(x.Second, x.First.Score))} read well, {(watch.Elapsed - start - found).TotalSeconds:0} s" : ""));
                report.Add(new
                {
                    character.Name, pause,
                    lines = lines.Select((l, i) => new
                    {
                        l.Kind, text = SceneJoins.Display(l), cost = Math.Round(l.Cost, 2), item = l.First.ItemId, first = l.First.StartMs, second = l.Second.StartMs,
                        score = i < scores.Count ? scores[i].Score : (int?)null, reason = i < scores.Count ? scores[i].Reason : null,
                    }),
                });
            }
            File.WriteAllText(Path.Combine(evidence, "live-scenes.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions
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
