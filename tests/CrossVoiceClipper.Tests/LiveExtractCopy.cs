using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Tests;

/// <summary>Live measurement on a copy of a real project, never part of the normal run: extracts what the copy has left with the real models and
/// writes how long it took and the clips of the files extracted, to compare them with the ones the project had. «context=N» loads the language
/// model with that context, which also sets how many classifications go at the same time (8192: one). «resume=N» goes on with the extraction the copy
/// had paused, as «Reanudar», and pauses it again after N files; what was already answered for the first is said.</summary>
static class LiveExtractCopy
{
    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, IReadOnlyList<string> options)
    {
        Directory.CreateDirectory(evidence);
        var context = options.FirstOrDefault(o => o.StartsWith("context=", StringComparison.Ordinal)) is { } given
            ? int.Parse(given[8..], CultureInfo.InvariantCulture) : 0;
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript(), LlmContextSize = context },
        });
        try
        {
            var models = engine.GetModels(refreshGpu: true);
            if (!models.Ready) throw new Exception("the store is not ready: " + string.Join(", ", models.Packages.Select(p => $"{p.Id} {p.State}")));
            var project = engine.ListProjects().Single(p => p.Name == projectName);
            engine.OpenProject(project.Id);
            var resume = options.FirstOrDefault(o => o.StartsWith("resume=", StringComparison.Ordinal)) is { } files
                ? int.Parse(files[7..], CultureInfo.InvariantCulture) : 0;
            var left = engine.GetExtraction(project.Id).Items.Where(i => i.Stage != ExtractionStage.Done).Select(i => i.ItemId).ToHashSet();
            if (left.Count == 0) throw new Exception("nothing is left to extract");
            Console.WriteLine($"{left.Count} files left");
            var watch = Stopwatch.StartNew();
            if (resume > 0)
            {
                Console.WriteLine($"before: {engine.GetExtraction(project.Id).Run}, {engine.GetExtraction(project.Id).Items.Count(i => i.Stage == ExtractionStage.Done)} files done, {engine.GetClips(project.Id).Clips.Count} clips");
                engine.ResumeWork(project.Id);
            }
            else engine.StartExtraction(project.Id);
            var together = 1;
            var said = 0;
            while (true)
            {
                var extraction = engine.GetExtraction(project.Id);
                together = Math.Max(together, engine.LlmTogether);
                var mine = extraction.Items.Where(i => left.Contains(i.ItemId)).ToList();
                if (mine.Any(i => i.Stage == ExtractionStage.Failed) || extraction.Blocked is not null)
                    throw new Exception("extraction stopped: " + JsonSerializer.Serialize(new { extraction.Blocked, errors = mine.Select(i => i.Error) }));
                var done = mine.Count(i => i.Stage == ExtractionStage.Done);
                if (done > said) Console.WriteLine($"{watch.Elapsed.TotalSeconds:0} s: {said = done} of {left.Count}");
                if (done == left.Count || resume > 0 && done >= resume) break;
                if (watch.Elapsed > TimeSpan.FromMinutes(30)) throw new Exception("timed out");
                await Task.Delay(250);
            }
            if (resume > 0)
            {
                engine.PauseExtraction(project.Id);
                Console.WriteLine($"after: {engine.GetExtraction(project.Id).Run}, {engine.GetExtraction(project.Id).Items.Count(i => i.Stage == ExtractionStage.Done)} files done, {engine.GetClips(project.Id).Clips.Count} clips");
            }
            var clips = engine.GetClips(project.Id).Clips.Where(c => left.Contains(c.ItemId)).ToList();
            await File.WriteAllTextAsync(Path.Combine(evidence, "clips.json"), JsonSerializer.Serialize(new
            {
                seconds = Math.Round(watch.Elapsed.TotalSeconds, 1), together, context = engine.LlmContextTokens,
                clips = clips.Select(c => new { c.Id, c.ItemId, kind = c.Kind.ToString(), state = c.State.ToString(), c.CategoryId, c.VoiceId, reasons = string.Join(",", c.Reasons), c.Text }),
            }, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"{watch.Elapsed.TotalSeconds:0} s, {together} at the same time, {clips.Count} clips");
            if (resume == 0) engine.CancelExtraction(project.Id);
            await engine.ReleaseLlmAsync();
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally
        {
            await engine.ShutdownAsync();
        }
    }
}
