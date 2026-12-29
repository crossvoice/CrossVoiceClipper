using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>Live check of D312 on a copy of a real project, never part of the normal run: a file prepared before the second pass is extracted
/// again with the real models; what it had must be the same, and what the pass added and the clips before and after are written.</summary>
static class LiveSecondPass
{
    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, string file)
    {
        Directory.CreateDirectory(evidence);
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
        });
        try
        {
            var models = engine.GetModels(refreshGpu: true);
            if (!models.Ready) throw new Exception("the store is not ready: " + string.Join(", ", models.Packages.Select(p => $"{p.Id} {p.State}")));
            var project = engine.ListProjects().Single(p => p.Name == projectName);
            engine.OpenProject(project.Id);
            var folder = project.FolderPath;
            var item = engine.GetSources(project.Id).Sources.SelectMany(s => s.Items).Single(i => i.Name.StartsWith(file, StringComparison.OrdinalIgnoreCase)).Id;
            List<PhraseRecord> Phrases() => ProjectStore.ReadPhrases(folder, [item])[item];
            List<ClipDto> Clips() => engine.GetClips(project.Id).Clips.Where(c => c.ItemId == item).ToList();
            object Shown(ClipDto c) => new { c.StartMs, kind = c.Kind.ToString(), state = c.State.ToString(), c.CategoryId, reasons = string.Join(",", c.Reasons), c.Text };
            var before = Phrases();
            var clipsBefore = Clips();
            var watch = Stopwatch.StartNew();
            engine.Reextract(project.Id, item);
            TimeSpan? passed = null;
            while (true)
            {
                var extraction = engine.GetExtraction(project.Id);
                var mine = extraction.Items.Single(i => i.ItemId == item);
                if (passed is null && mine.Stage != ExtractionStage.Preparing)
                {
                    passed = watch.Elapsed;
                    Console.WriteLine($"{passed.Value.TotalSeconds:0} s: the second pass ended, {Phrases().Count - before.Count} phrases more");
                }
                if (mine.Stage == ExtractionStage.Failed || extraction.Blocked is not null) throw new Exception($"stopped: {extraction.Blocked} {mine.Error}");
                if (mine.Stage == ExtractionStage.Done) break;
                if (watch.Elapsed > TimeSpan.FromMinutes(9)) throw new Exception("timed out");
                await Task.Delay(250);
            }
            var after = Phrases();
            var ids = before.Select(p => p.Id).ToHashSet();
            var kept = after.ToDictionary(p => p.Id);
            var changed = before.Count(p => !kept.TryGetValue(p.Id, out var now) || now.Text != p.Text || now.Quality != p.Quality || !now.Vector.AsSpan().SequenceEqual(p.Vector)
                || !now.Style.AsSpan().SequenceEqual(p.Style));
            var clips = Clips();
            var had = clipsBefore.Select(c => c.Id).ToHashSet();
            Console.WriteLine($"{watch.Elapsed.TotalSeconds:0} s in all; {before.Count} phrases before, {changed} of them changed, {after.Count} now; clips {clipsBefore.Count} → {clips.Count}, "
                + $"published {clipsBefore.Count(c => c.State == ClipState.Published)} → {clips.Count(c => c.State == ClipState.Published)}");
            await File.WriteAllTextAsync(Path.Combine(evidence, "second-pass.json"), JsonSerializer.Serialize(new
            {
                secondPass = passed?.TotalSeconds, seconds = watch.Elapsed.TotalSeconds, before = before.Count, changed,
                added = after.Where(p => !ids.Contains(p.Id)).Select(p => new { p.StartMs, p.EndMs, p.Quality, voice = p.Vector is not null, p.Text }),
                gone = clipsBefore.Where(c => clips.All(x => x.Id != c.Id)).Select(Shown), clips = clips.Where(c => !had.Contains(c.Id)).Select(Shown),
            }, new JsonSerializerOptions { WriteIndented = true }));
            engine.CancelExtraction(project.Id);
            await engine.ReleaseLlmAsync();
            return changed == 0 ? 0 : 1;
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
