using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Tests;

/// <summary>N2: «--live-compose-project store data evidence project [voice] [recompose]» runs the automatic pass on a copy of a real, extracted
/// project with the real store (FFmpeg, MossFormer2 and the active language model), never part of the normal run: composition is turned
/// on for the project, the queue started, and once the pass is done every composed line is listed with its pieces and their takes'
/// cleanliness; the first three are approved with their category and exported to a WAV folder and a .cvo, whose names and catalog are
/// checked for the marks. With «recompose» it presses «Volver a componer» instead of starting the queue. What each character's inventory has after,
/// how long the Compositor takes to read it and to play a joined line, alone and with another run, is said too (D319). Writes <c>evidence/live-compose-project.json</c>; the masters stay in the copy for listening.</summary>
static class LiveComposeProject
{
    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, string? voiceName, bool recompose)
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
            if (recompose) engine.Recompose(project.Id);
            if (engine.GetExtraction(project.Id).Run != ExtractionRun.Running) engine.StartExtraction(project.Id);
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
            foreach (var o in engine.GetComposerConsole(project.Id).Entries.SelectMany(e => e.Lines).GroupBy(l => l.Outcome)) Console.WriteLine($"  the last steps: {o.Key} {o.Count()}");
            await InventoryAsync(engine, project.Id, evidence);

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

    static async Task InventoryAsync(ClipperEngine engine, Guid project, string evidence)
    {
        var clock = Stopwatch.StartNew();
        long Took()
        {
            var took = clock.ElapsedMilliseconds;
            clock.Restart();
            return took;
        }
        for (var i = 0; i < 3; i++)
        {
            Took();
            engine.GetComposer(project);
            Console.WriteLine($"GetComposer {Took()} ms");
        }
        foreach (var voice in engine.GetComposer(project).Characters)
        {
            Took();
            var inventory = engine.GetInventory(project, voice.VoiceId);
            Console.WriteLine($"{voice.Name}: {inventory.Whole} whole lines, {inventory.Runs} runs, {inventory.Joined} joined, in {Took()} ms");
            var joined = inventory.Phrases!.Where(p => p.Join is not null).ToList();
            await File.WriteAllLinesAsync(Path.Combine(evidence, $"joined-{voice.Name}.txt"), joined.Select(p => $"{p.Join!.DurationMs}\t{string.Join('+', p.Join.Places.Select(j => j.Kind))}\t{p.Text}"));
            if (joined.Count == 0) continue;
            var (first, loose) = (joined[joined.Count / 2], inventory.Phrases!.First(p => p.Join is null && p.Key.Contains(' ')));
            async Task<byte[]> PlayAsync(IReadOnlyList<ComposedPieceRef> pieces) =>
                await engine.PreviewMontageAsync(project, new ComposerMontageRequest(voice.VoiceId, pieces, ComposedOrigin.Typed, null), CancellationToken.None);
            var line = engine.CoverLine(project, new ComposerLineRequest(voice.VoiceId, first.Text + " " + loose.Text));
            Took();
            var alone = await PlayAsync(first.Join!.Pieces);
            Console.WriteLine($"  «{first.Text}»: {alone.Length / 96} ms of sound in {Took()} ms");
            var both = await PlayAsync([.. line.Pieces.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs, p.Key))]);
            Console.WriteLine($"  «{line.Text}»: {line.Pieces.Count} pieces, {line.Missing.Count} words missing, {both.Length / 96} ms of sound in {Took()} ms");
            await File.WriteAllBytesAsync(Path.Combine(evidence, $"alone-{voice.Name}.pcm"), alone);
            await File.WriteAllBytesAsync(Path.Combine(evidence, $"both-{voice.Name}.pcm"), both);
        }
    }
}
