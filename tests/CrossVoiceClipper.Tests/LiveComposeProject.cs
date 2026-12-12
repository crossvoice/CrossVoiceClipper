using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Tests;

/// <summary>N2: «--live-compose-project store data evidence project [voice]» runs the automatic pass on a copy of a real, extracted
/// project with the real store (FFmpeg, MossFormer2 and the active language model), never part of the normal run: composition is turned
/// on for the project, the queue started, and once the pass is done every composed line is listed with its pieces and their takes'
/// cleanliness; the first three are approved with their category and exported to a WAV folder and a .cvo, whose names and catalog are
/// checked for the marks. Writes <c>evidence/live-compose-project.json</c>; the masters stay in the copy for listening.</summary>
static class LiveComposeProject
{
    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, string? voiceName)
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
            var models = engine.GetModels(refreshGpu: true);
            if (!models.Ready) throw new Exception("the store is not ready: " + JsonSerializer.Serialize(models.Packages.Select(p => new { p.Id, p.State })));
            // The copied application database keeps the real export folder: exports go inside the copy, never there.
            engine.SetExportFolder(Path.Combine(Path.GetFullPath(data), "..", "Exports"));
            var project = engine.ListProjects().Single(p => p.Name == projectName);
            engine.OpenProject(project.Id);
            var composer = engine.GetComposer(project.Id);
            Console.WriteLine($"{watch.Elapsed:mm\\:ss} {project.Name}: model {composer.Model}; " +
                string.Join(", ", composer.Characters.Select(c => $"{c.Name} {c.Words} words {c.Runs} runs")));
            engine.SetProjectComposition(project.Id, true);
            var before = engine.GetExtraction(project.Id);
            if (before.Run != ExtractionRun.Running) engine.StartExtraction(project.Id);
            var deadline = DateTime.UtcNow.AddMinutes(60);
            CompositionDto? state = null;
            var lastStage = "";
            while (DateTime.UtcNow < deadline)
            {
                var e = engine.GetExtraction(project.Id);
                state = e.Composition;
                var stage = $"{state?.Stage} {state?.VoiceName} {state?.Composed}/{state?.Target} {e.Blocked}";
                if (stage != lastStage) Console.WriteLine($"{watch.Elapsed:mm\\:ss} {stage}");
                lastStage = stage;
                if (e.Run == ExtractionRun.Paused) throw new Exception("the queue paused: " + e.Blocked);
                if (state is { Stage: CompositionStage.Done } && e.Items.All(i => i.Stage is ExtractionStage.Done or ExtractionStage.Failed)) break;
                await Task.Delay(1000);
            }
            if (state is not { Stage: CompositionStage.Done }) throw new Exception("the pass did not finish in time");
            var composeSeconds = watch.Elapsed.TotalSeconds;

            var library = engine.GetClips(project.Id);
            var composed = library.Clips.Where(c => c.Composed).ToList();
            var sample = composed.Where(c => voiceName is null || c.VoiceName == voiceName).Take(3).ToList();
            foreach (var clip in sample)
                await engine.SaveClipAsync(project.Id, clip.Id, new ClipSaveRequest(0, clip.EndMs, null, [new ClipFragmentRequest(clip.VoiceId, clip.CategoryId)], null),
                    CancellationToken.None);
            var exports = new List<object>();
            foreach (var (profile, voice) in new[] { ("wav-48", (Guid?)null), ("overlay", sample.FirstOrDefault()?.VoiceId) })
            {
                if (sample.Count == 0) break;
                engine.StartExport(project.Id, new ExportRequest(profile, voice));
                ExportRunDto? run;
                while ((run = engine.GetExportState(project.Id).Run) is null or { Outcome: ExportOutcome.Running }) await Task.Delay(300);
                var marked = run.Target == ExportTarget.AudioFolder
                    ? Directory.GetFiles(run.Path, "*_compuesta.wav").Select(Path.GetFileName).ToList()
                    : [];
                var catalog = run.Target == ExportTarget.AudioFolder ? File.ReadAllText(Path.Combine(run.Path, "catalog.json")) : null;
                exports.Add(new
                {
                    profile, run.Outcome, run.Path, run.Error, markedFiles = marked,
                    catalogComposed = catalog is null ? 0 : JsonDocument.Parse(catalog).RootElement.GetProperty("clips").EnumerateArray().Count(c => c.GetProperty("composed").GetBoolean()),
                });
                Console.WriteLine($"{watch.Elapsed:mm\\:ss} export {profile}: {run.Outcome} {run.Path} {marked.Count} marked");
            }
            var report = new
            {
                project = project.Name, model = composer.Model, seconds = Math.Round(composeSeconds),
                characters = state.Characters, composed = composed.Count,
                lines = composed.Select(c => new
                {
                    c.Id, c.VoiceName, c.CategoryName, c.Text, c.Translation, seconds = Math.Round(c.DurationMs / 1000.0, 2), c.Cleaned,
                    pieces = c.Pieces!.Select(p => new { p.Text, p.ItemName, p.StartMs, p.EndMs, takes = p.Takes.Count, clean = p.Takes[p.Take].Clean }),
                }),
                approved = sample.Select(c => c.Id), exports,
            };
            File.WriteAllText(Path.Combine(evidence, "live-compose-project.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"{watch.Elapsed:mm\\:ss} {composed.Count} composed lines");
            return composed.Count > 0 ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            File.WriteAllText(Path.Combine(evidence, "live-compose-project-failure.txt"), ex.ToString());
            return 1;
        }
        finally
        {
            await engine.ShutdownAsync();
        }
    }
}
