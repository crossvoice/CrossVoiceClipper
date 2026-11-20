using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Tests;

/// <summary>Live qualification of S5's real chain (GPU, a store provisioned with this Clipper's catalog), never part
/// of the normal run: real single-voice files are added, prepared (with the special-sound windows), answered as one
/// character each (D85), extracted with the real language model, noise reduction and masters, and the clips are
/// summarized. I listen to the results in the candidate; this only proves the chain runs end to end.</summary>
static class LiveExtraction
{
    /// <summary>The repository's inference script, found upwards from this program (it may run from a copy of its
    /// folder, so builds are not locked meanwhile).</summary>
    internal static string RepositoryScript()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var script = Path.Combine(folder.FullName, "src", "inference", "clipper_inference.py");
            if (File.Exists(script)) return script;
        }
        throw new FileNotFoundException("the repository's inference script was not found above " + AppContext.BaseDirectory);
    }

    public static async Task<int> RunAsync(string store, string work, string evidence, string[] files)
    {
        var watch = Stopwatch.StartNew();
        var log = new List<object>();
        void Note(string what, object? detail = null)
        {
            Console.WriteLine($"{watch.Elapsed:mm\\:ss} {what} {(detail is null ? "" : JsonSerializer.Serialize(detail))}");
            log.Add(new { seconds = Math.Round(watch.Elapsed.TotalSeconds, 1), what, detail });
        }

        Directory.CreateDirectory(evidence);
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = Path.Combine(work, "data"),
            Models = new ModelsOptions
            {
                StoreFolder = store, ResumeOnStart = false,
                InferenceScript = RepositoryScript(),
            },
        });
        var result = 1;
        try
        {
            engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, Path.Combine(work, "Biblioteca Raúl ñ")));
            var models = engine.GetModels(refreshGpu: true);
            Note("models", new { models.Ready, models.Gpu.Name });
            if (!models.Ready) throw new Exception("the store is not ready for this catalog: provision it first with --live-provision");
            var project = engine.CreateProject("S5 live", "game-communication");
            engine.OpenProject(project.Id);
            engine.AddSources(project.Id, new SourceAddRequest(SourceKind.File, files, null));
            var deadline = DateTime.UtcNow.AddMinutes(20);
            var seen = new HashSet<string>();
            ProjectSourcesDto sources;
            while (true)
            {
                sources = engine.GetSources(project.Id);
                foreach (var item in sources.Sources.SelectMany(s => s.Items))
                    if (seen.Add($"{item.Name}:{item.State}:{item.Preparation}"))
                        Note("state", new { item.Name, item.State, item.Preparation, item.PreparationErrorCode, language = item.Language.Code });
                var items = sources.Sources.SelectMany(s => s.Items).ToList();
                if (items.Count == files.Length && items.All(i => i.Preparation is PreparationState.Prepared or PreparationState.Failed)) break;
                if (DateTime.UtcNow > deadline) throw new Exception("preparation timed out");
                await Task.Delay(500);
            }
            Note("prepared", new { seconds = Math.Round(watch.Elapsed.TotalSeconds) });
            foreach (var item in sources.Sources.SelectMany(s => s.Items))
            {
                var voice = engine.AddVoice(project.Id, new VoiceCreateRequest(Path.GetFileNameWithoutExtension(item.Name)[..Math.Min(20, Path.GetFileNameWithoutExtension(item.Name).Length)]));
                engine.AnswerSource(project.Id, item.Id, new SourceAnswerRequest(voice.Id, null));
            }
            var extraction = engine.StartExtraction(project.Id);
            Note("started", new { extraction.Run, extraction.Prepared, extraction.SecondsLeft });
            var stages = new HashSet<string>();
            var started = watch.Elapsed;
            while (true)
            {
                extraction = engine.GetExtraction(project.Id);
                foreach (var item in extraction.Items)
                    if (stages.Add($"{item.Name}:{item.Stage}")) Note("stage", new { item.Name, item.Stage, item.Published, item.Pending, item.Error });
                if (extraction.Items.All(i => i.Stage is ExtractionStage.Done or ExtractionStage.Failed)) break;
                if (DateTime.UtcNow > deadline) throw new Exception("extraction timed out");
                await Task.Delay(500);
            }
            var extractSeconds = (watch.Elapsed - started).TotalSeconds;
            // Translation runs after a file is stored: wait for it a little.
            var clips = engine.GetClips(project.Id);
            for (var i = 0; i < 120 && clips.Clips.Any(c => c.Kind == ClipKind.Speech && c.Translation is null); i++)
            {
                await Task.Delay(500);
                clips = engine.GetClips(project.Id);
            }
            var summary = new
            {
                extractSeconds = Math.Round(extractSeconds, 1),
                files = extraction.Items.Select(i => new { i.Name, i.Stage, i.Published, i.Pending, i.Error }),
                clips.Total, clips.Published, clips.Pending,
                byKind = clips.Clips.GroupBy(c => c.Kind).ToDictionary(g => g.Key.ToString(), g => g.Count()),
                byCategory = clips.Clips.GroupBy(c => c.CategoryName ?? "-").ToDictionary(g => g.Key, g => g.Count()),
                bySound = clips.Clips.Where(c => c.Kind == ClipKind.Sound).GroupBy(c => $"{c.SoundGroup}:{c.State}").ToDictionary(g => g.Key, g => g.Count()),
                byReason = clips.Clips.SelectMany(c => c.Reasons).GroupBy(r => r).ToDictionary(g => g.Key, g => g.Count()),
                cleaned = clips.Clips.Count(c => c.Cleaned),
                translated = clips.Clips.Count(c => c.Translation is not null),
                samples = clips.Clips.Take(40).Select(c => new { c.Kind, c.Text, c.Translation, c.CategoryName, c.SoundGroup, c.State, c.Reasons, c.VoiceName, c.Cleaned, c.DurationMs }),
            };
            Note("clips", summary);
            // The «Modelo local» box (my check of s5): the real model's responses kept per file.
            var consoles = extraction.Items.Select(i => (Item: i, Console: engine.GetExtractionConsole(project.Id, i.ItemId))).ToList();
            Note("console", consoles.Select(c => new
            {
                c.Item.Name, c.Console.Activity, responses = c.Console.Responses.Count,
                byKind = c.Console.Responses.GroupBy(r => r.Kind).ToDictionary(g => g.Key.ToString(), g => g.Count()),
                sample = c.Console.Responses.Take(3).Select(r => new { r.Kind, r.Batch, r.Batches, r.Attempt, lines = r.Lines.Take(3) }),
            }));
            var masters = Path.Combine(engine.GetProject(project.Id).FolderPath, "clips");
            var missing = clips.Clips.Count(c => !File.Exists(Path.Combine(masters, c.Id + ".wav")));
            Note("masters", new { folder = masters, missing });
            result = clips.Total > 0 && missing == 0 && extraction.Items.All(i => i.Stage == ExtractionStage.Done)
                && consoles.All(c => c.Console.Responses.Any(r => r.Kind == ModelResponseKind.Classification && r.Lines.Count > 0)) ? 0 : 1;
        }
        catch (Exception ex)
        {
            Note("failed", ex.ToString());
        }
        finally
        {
            await engine.ShutdownAsync();
            File.WriteAllText(Path.Combine(evidence, "live-extraction.json"), JsonSerializer.Serialize(log, new JsonSerializerOptions { WriteIndented = true }));
        }
        Console.WriteLine(result == 0 ? "LIVE EXTRACTION PASS" : "LIVE EXTRACTION FAIL");
        return result;
    }
}
