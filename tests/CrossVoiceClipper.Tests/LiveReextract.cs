using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>Live measurement of s7.1 on a copy of a real one-category project (research/s7-library-editing/
/// copy_owner_project.py with --keep-extraction), never part of the normal run: the file is extracted again with the
/// real language model, first with the category on one sentence per unit, then with «Puede ocupar varias oraciones»
/// (D114), and each time the clips are compared with the phrases they come from: how many stop before the end of a
/// sentence (my check of s7: 21 of 45 did) and how many hold several sentences.</summary>
static class LiveReextract
{
    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName)
    {
        Directory.CreateDirectory(evidence);
        var watch = Stopwatch.StartNew();
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
        });
        var result = new Dictionary<string, object>();
        try
        {
            // As the S5 live run: the graphics card is looked up and the store must be ready for this catalog.
            var models = engine.GetModels(refreshGpu: true);
            if (!models.Ready)
                throw new Exception("the store is not ready: " + JsonSerializer.Serialize(new
                {
                    gpu = models.Gpu, packages = models.Packages.Select(p => new { p.Id, p.State }), llms = models.Llms.Select(l => new { l.Id, l.Name, l.State, l.Active }),
                    models.Runtime,
                }));
            var project = engine.ListProjects().Single(p => p.Name == projectName);
            engine.OpenProject(project.Id);
            var folder = project.FolderPath;
            var template = engine.GetTemplate(project.Template!.TemplateId);
            var category = template.Categories.Single();
            Console.WriteLine($"{watch.Elapsed:mm\\:ss} project {project.Name}, category {category.Name}, model {engine.GetClips(project.Id).ActiveModel}");
            var item = await PreparedAsync(engine, project.Id);
            foreach (var spans in new[] { false, true })
            {
                engine.UpdateCategory(template.Summary.Id, category.Id, new CategoryUpdateRequest(MultiSentence: spans));
                var started = watch.Elapsed;
                await ExtractAgainAsync(engine, project.Id, item);
                var clips = engine.GetClips(project.Id).Clips.Where(c => c.Kind == ClipKind.Speech).ToList();
                var phrases = ProjectStore.ReadPhraseWords(folder, item);
                var shortEnd = 0;
                var several = 0;
                var listing = new List<object>();
                foreach (var clip in clips.OrderBy(c => c.StartMs))
                {
                    var words = clip.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    var stopsMid = words.Length > 0 && !ExtractionRules.EndsSentence(words[^1]);
                    if (stopsMid) shortEnd++;
                    var sentences = words.Count(ExtractionRules.EndsSentence);
                    if (sentences > 1) several++;
                    listing.Add(new { clip.StartMs, seconds = Math.Round(clip.DurationMs / 1000.0, 1), clip.State, reasons = string.Join(",", clip.Reasons), stopsMid, sentences, clip.Text });
                }
                result[spans ? "spanning" : "single"] = new
                {
                    seconds = Math.Round((watch.Elapsed - started).TotalSeconds),
                    clips = clips.Count,
                    published = clips.Count(c => c.State == ClipState.Published),
                    pending = clips.Count(c => c.State == ClipState.Pending),
                    pending_for_edges = clips.Count(c => c.Reasons.Contains(ClipReasons.Edges)),
                    stop_mid_sentence = shortEnd,
                    several_sentences = several,
                    phrases = phrases.Count,
                    listing,
                };
                Console.WriteLine($"{watch.Elapsed:mm\\:ss} {(spans ? "spanning" : "single")}: {clips.Count} clips, {shortEnd} stop mid-sentence, {several} with several sentences");
            }
            File.WriteAllText(Path.Combine(evidence, "live-reextract.json"), JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            File.WriteAllText(Path.Combine(evidence, "live-reextract-failure.txt"), ex.ToString());
            return 1;
        }
        finally
        {
            await engine.ShutdownAsync();
        }
    }

    /// <summary>The project's one file, once prepared (this store may prepare it again).</summary>
    static async Task<Guid> PreparedAsync(ClipperEngine engine, Guid project)
    {
        var deadline = DateTime.UtcNow.AddMinutes(15);
        while (true)
        {
            var item = engine.GetSources(project).Sources.SelectMany(s => s.Items).Single();
            if (item.Preparation == PreparationState.Prepared) return item.Id;
            if (item.Preparation == PreparationState.Failed) throw new Exception("preparation failed: " + item.PreparationErrorCode);
            if (DateTime.UtcNow > deadline) throw new Exception("preparation timed out");
            await Task.Delay(500);
        }
    }

    /// <summary>«Volver a extraer toda la Biblioteca» keeping what was reviewed (D109): unlike one file's «Volver a
    /// extraer», it also makes the automatically published clips again, so the second run is not blocked by the
    /// first run's clips.</summary>
    static async Task ExtractAgainAsync(ClipperEngine engine, Guid project, Guid item)
    {
        engine.ReextractLibrary(project, new LibraryReextractRequest(KeepReviewed: true));
        var deadline = DateTime.UtcNow.AddMinutes(20);
        var running = false;
        while (true)
        {
            var row = engine.GetExtraction(project).Items.Single(i => i.ItemId == item);
            if (row.Stage == ExtractionStage.Failed) throw new Exception("extraction failed: " + row.Error);
            if (row.Stage != ExtractionStage.Done) running = true;
            else if (running) return;
            if (DateTime.UtcNow > deadline) throw new Exception("extraction timed out");
            await Task.Delay(400);
        }
    }
}
