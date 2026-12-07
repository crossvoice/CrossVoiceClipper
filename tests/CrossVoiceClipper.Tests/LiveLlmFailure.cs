using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Tests;

/// <summary>Live check of s8.1, never part of the normal run, on an isolated copy of a real project
/// (research/s7-library-editing/copy_owner_project.py): with a language model the real llama-server cannot load
/// active, «Volver a extraer toda la Biblioteca» is refused and deletes nothing, and the queue pauses once with the
/// reason instead of failing the file; with a model that loads, «Reanudar» goes on. The model that cannot load is
/// imported into the store for the run and removed at the end. It needs a model the pinned llama.cpp cannot read: the
/// my Qwen4 was one with b12503 and loads since s8.2 (b13030).</summary>
static class LiveLlmFailure
{
    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, string badModelPart)
    {
        Directory.CreateDirectory(evidence);
        var watch = Stopwatch.StartNew();
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
        });
        var result = new Dictionary<string, object?>();
        string? badId = null;
        var ok = false;
        try
        {
            var models = engine.GetModels(refreshGpu: true);
            var recommended = models.Llms.Single(l => l.Source == LlmSource.Recommended);
            badId = engine.ImportLlm(badModelPart).Llms.Single(l => l.Source == LlmSource.Imported && l.State == PackageState.Ready
                && Path.GetFileName(badModelPart).StartsWith(l.Name, StringComparison.Ordinal)).Id;
            engine.ActivateLlm(badId);
            result["models"] = new { bad = badId, recommended = recommended.Id, gpu = models.Gpu.Name };

            var project = engine.ListProjects().Single(p => p.Name == projectName);
            engine.OpenProject(project.Id);
            var clipsFolder = Path.Combine(project.FolderPath, "clips");
            int Masters() => Directory.Exists(clipsFolder) ? Directory.GetFiles(clipsFolder, "*.wav").Length : 0;
            var item = engine.GetExtraction(project.Id).Items.Single();
            var before = new { clips = engine.GetClips(project.Id).Clips.Count, masters = Masters(), stage = item.Stage.ToString() };
            result["before"] = before;

            // «Volver a extraer toda la Biblioteca», deleting everything: refused before anything goes.
            var started = watch.Elapsed;
            string? code = null, reason = null;
            try { engine.ReextractLibrary(project.Id, new LibraryReextractRequest(KeepReviewed: false)); }
            catch (ClipperException ex) { code = ex.Code; reason = ex.Args.GetValueOrDefault("reason"); }
            var afterRefusal = new { clips = engine.GetClips(project.Id).Clips.Count, masters = Masters(), stage = engine.GetExtraction(project.Id).Items.Single().Stage.ToString() };
            var tab = engine.GetExtraction(project.Id);
            result["library_reextract"] = new
            {
                seconds = Math.Round((watch.Elapsed - started).TotalSeconds, 1), code, reason, after = afterRefusal, loads = Loads(data),
                extraction_tab = new { tab.Blocked, tab.CanStart },
            };

            // The queue: choosing the model again clears the reason (as the user can), then one file extracted again
            // with it pauses the queue once.
            engine.ActivateLlm(badId);
            var loadsBefore = Loads(data);
            started = watch.Elapsed;
            engine.Reextract(project.Id, item.ItemId);
            if (engine.GetExtraction(project.Id).Run == ExtractionRun.Stopped) engine.StartExtraction(project.Id);
            var paused = await WaitAsync(engine, project.Id, e => e.Run == ExtractionRun.Paused, TimeSpan.FromMinutes(5));
            await Task.Delay(TimeSpan.FromSeconds(5)); // nothing else is tried meanwhile
            var pausedItem = engine.GetExtraction(project.Id).Items.Single();
            result["queue"] = new
            {
                seconds = Math.Round((watch.Elapsed - started).TotalSeconds, 1), run = paused.Run.ToString(), paused.Blocked, paused.CanStart,
                item = new { stage = pausedItem.Stage.ToString(), pausedItem.Error }, loads = Loads(data) - loadsBefore,
            };

            // Another model clears the reason; «Reanudar» goes on and the model loads.
            engine.ActivateLlm(recommended.Id);
            var cleared = engine.GetExtraction(project.Id);
            started = watch.Elapsed;
            engine.ResumeExtraction(project.Id);
            var going = await WaitAsync(engine, project.Id, e => e.Items.Single().Stage is ExtractionStage.Cleaning or ExtractionStage.Publishing or ExtractionStage.Done
                || e.Items.Single().Stage == ExtractionStage.Classifying && e.Items.Single().Percent > 0, TimeSpan.FromMinutes(10));
            var runtime = engine.GetModels().Runtime;
            result["resumed"] = new
            {
                blocked_after_switch = cleared.Blocked, seconds = Math.Round((watch.Elapsed - started).TotalSeconds, 1),
                stage = going.Items.Single().Stage.ToString(), going.Items.Single().Percent, runtime = runtime.State.ToString(), runtime.GpuMemoryBytes,
            };
            engine.CancelExtraction(project.Id);
            await engine.ReleaseLlmAsync();

            ok = code == ErrorCodes.ModelsLlmLoadFailed && reason == "unsupported" && afterRefusal.clips == before.clips && afterRefusal.masters == before.masters
                && tab.Blocked == "llmUnsupported"
                && paused.Blocked == "llmUnsupported" && pausedItem.Stage != ExtractionStage.Failed && cleared.Blocked is null
                && runtime.State == LlmRuntimeState.Loaded;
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
                var recommended = engine.GetModels().Llms.Single(l => l.Source == LlmSource.Recommended);
                engine.ActivateLlm(recommended.Id);
                if (badId is not null) result["removed"] = engine.RemoveLlm(badId).Llms.All(l => l.Id != badId) && !Directory.Exists(Path.Combine(store, "llm", badId));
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
        await File.WriteAllTextAsync(Path.Combine(evidence, "live-llm-failure.json"), json);
        Console.WriteLine(json);
        return ok ? 0 : 1;
    }

    static async Task<ExtractionDto> WaitAsync(ClipperEngine engine, Guid project, Func<ExtractionDto, bool> done, TimeSpan limit)
    {
        var deadline = DateTime.UtcNow + limit;
        while (true)
        {
            var extraction = engine.GetExtraction(project);
            if (done(extraction)) return extraction;
            if (extraction.Items.Any(i => i.Stage == ExtractionStage.Failed)) throw new Exception("a file failed: " + string.Join(",", extraction.Items.Select(i => i.Error)));
            if (DateTime.UtcNow > deadline) throw new Exception("timed out: " + JsonSerializer.Serialize(new { extraction.Run, extraction.Blocked, stages = extraction.Items.Select(i => i.Stage.ToString()) }));
            await Task.Delay(300);
        }
    }

    /// <summary>The real llama-server starts that failed: the load's own record carries llama-server's log (the
    /// queue's record of the same failure carries the exception instead).</summary>
    static int Loads(string data)
    {
        var count = 0;
        foreach (var file in Directory.GetFiles(Path.Combine(data, "diagnostics"), "events-*.jsonl"))
            foreach (var line in ReadShared(file))
            {
                if (line.Length == 0) continue;
                using var row = JsonDocument.Parse(line);
                if (row.RootElement.GetProperty("code").GetString() != ErrorCodes.ModelsLlmLoadFailed) continue;
                var detail = row.RootElement.TryGetProperty("detail", out var d) ? d.GetString() ?? "" : "";
                if (!detail.StartsWith("CrossVoiceClipper.", StringComparison.Ordinal)) count++;
            }
        return count;
    }

    /// <summary>The lines of an event file the Engine may be appending to meanwhile.</summary>
    static IEnumerable<string> ReadShared(string file)
    {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line) yield return line;
    }
}
