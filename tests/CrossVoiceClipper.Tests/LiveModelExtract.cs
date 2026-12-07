using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Tests;

/// <summary>Live check of s8.2, never part of the normal run: an imported language model extracts an isolated copy of a
/// real project (research/s7-library-editing/copy_owner_project.py) again, with «Volver a extraer toda la Biblioteca»
/// keeping what was reviewed, through the real llama-server. It reports the clips before and after, the time, the GPU
/// memory and the answers asked again. The model is imported into the store for the run and removed at the end.</summary>
static class LiveModelExtract
{
    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, string modelPart)
    {
        Directory.CreateDirectory(evidence);
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
        });
        var result = new Dictionary<string, object?>();
        string? modelId = null;
        var importedHere = false;
        string? activeBefore = null;
        var ok = false;
        try
        {
            var models = engine.GetModels(refreshGpu: true);
            activeBefore = models.Llms.Single(l => l.Active).Id;
            var known = models.Llms.Where(l => l.State == PackageState.Ready).Select(l => l.Id).ToHashSet();
            var after = engine.ImportLlm(modelPart).Llms.Where(l => l.Source == LlmSource.Imported && l.State == PackageState.Ready).ToList();
            // The model is the one this import added; one already in the store is used and kept (review of s8.2).
            var added = after.Where(l => !known.Contains(l.Id)).ToList();
            importedHere = added.Count == 1;
            modelId = importedHere ? added[0].Id : after.Single(l => Path.GetFileName(modelPart).StartsWith(l.Name, StringComparison.Ordinal)).Id;
            engine.ActivateLlm(modelId);
            var project = engine.ListProjects().Single(p => p.Name == projectName);
            engine.OpenProject(project.Id);
            object Summary(IReadOnlyList<ClipDto> clips) => new
            {
                total = clips.Count,
                published = clips.Count(c => c.State == ClipState.Published),
                pending = clips.Count(c => c.State == ClipState.Pending),
                speech = clips.Count(c => c.Kind == ClipKind.Speech),
                reasons = clips.SelectMany(c => c.Reasons).GroupBy(r => r).ToDictionary(g => g.Key, g => g.Count()),
            };
            var before = engine.GetClips(project.Id);
            result["model"] = new { modelId, gpu = models.Gpu.Name, before_model = before.ActiveModel };
            result["before"] = Summary(before.Clips);
            var retriedBefore = Count(data, EventCodes.ClassificationRetried);

            var watch = Stopwatch.StartNew();
            engine.ReextractLibrary(project.Id, new LibraryReextractRequest(KeepReviewed: true));
            long? memory = null;
            while (true)
            {
                var extraction = engine.GetExtraction(project.Id);
                memory ??= engine.GetModels().Runtime.GpuMemoryBytes;
                if (extraction.Items.Any(i => i.Stage == ExtractionStage.Failed) || extraction.Blocked is not null)
                    throw new Exception("extraction stopped: " + JsonSerializer.Serialize(new { extraction.Blocked, errors = extraction.Items.Select(i => i.Error) }));
                if (extraction.Items.All(i => i.Stage == ExtractionStage.Done)) break;
                if (watch.Elapsed > TimeSpan.FromMinutes(40)) throw new Exception("timed out");
                await Task.Delay(1000);
            }
            var extracted = engine.GetClips(project.Id);
            result["after"] = Summary(extracted.Clips);
            result["seconds"] = Math.Round(watch.Elapsed.TotalSeconds);
            result["gpu_memory_bytes"] = memory;
            result["answers_asked_again"] = Count(data, EventCodes.ClassificationRetried) - retriedBefore;
            result["texts"] = extracted.Clips.Where(c => c.Kind == ClipKind.Speech).OrderBy(c => c.StartMs)
                .Select(c => new { c.State, c.CategoryId, reasons = string.Join(",", c.Reasons), c.Text }).ToList();
            engine.CancelExtraction(project.Id);
            await engine.ReleaseLlmAsync();
            // The model classified: some clip has a category and passed every control (review of s8.2).
            ok = extracted.Clips.Any(c => c.Kind == ClipKind.Speech && c.CategoryId is not null && c.State == ClipState.Published);
        }
        catch (Exception ex)
        {
            result["error"] = ex.ToString();
        }
        finally
        {
            try
            {
                await engine.ReleaseLlmAsync();
                var restore = activeBefore is not null && activeBefore != modelId ? activeBefore : engine.GetModels().Llms.Single(l => l.Source == LlmSource.Recommended).Id;
                engine.ActivateLlm(restore);
                if (modelId is not null && importedHere)
                    result["removed"] = engine.RemoveLlm(modelId).Llms.All(l => l.Id != modelId) && !Directory.Exists(Path.Combine(store, "llm", modelId));
                else result["removed"] = true; // nothing of this run to remove
            }
            catch (Exception ex)
            {
                result["cleanup_error"] = ex.ToString();
            }
            await engine.ShutdownAsync();
        }
        ok = ok && result.GetValueOrDefault("removed") is true;
        result["ok"] = ok;
        var json = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(Path.Combine(evidence, "live-model-extract.json"), json);
        Console.WriteLine(json);
        return ok ? 0 : 1;
    }

    static int Count(string data, string code)
    {
        var count = 0;
        foreach (var file in Directory.GetFiles(Path.Combine(data, "diagnostics"), "events-*.jsonl"))
        {
            // Shared for writing, so the Engine keeps appending its events meanwhile (review of s8.2).
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);
            while (reader.ReadLine() is { } line)
            {
                if (line.Length == 0) continue;
                using var row = JsonDocument.Parse(line);
                if (row.RootElement.GetProperty("code").GetString() == code) count++;
            }
        }
        return count;
    }
}
