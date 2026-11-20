using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.Tests;

/// <summary>Live measurement of S7's Library on a copy of a real project (research/s7-library-editing/
/// copy_owner_project.py), never part of the normal run. Through the Host's pipe, as the Desktop calls it: reading the
/// Library, each clip's master as the editor reads it when a clip is chosen, the audio copy around a clip («Con
/// contexto»), and, on the copy, approving, trimming (FFmpeg) and undoing. The project is never opened, so nothing is
/// prepared or extracted. I noticed the prototype was slow from one clip to the next.</summary>
static class LiveEditing
{
    static double Ms(Stopwatch watch) => Math.Round(watch.Elapsed.TotalMilliseconds, 1);

    static object Stats(List<double> values) => values.Count == 0 ? new { count = 0 } : (object)new
    {
        count = values.Count,
        median = Math.Round(values.OrderBy(v => v).ElementAt(values.Count / 2), 1),
        p90 = Math.Round(values.OrderBy(v => v).ElementAt(Math.Min(values.Count - 1, (int)(values.Count * 0.9))), 1),
        max = Math.Round(values.Max(), 1),
    };

    public static async Task<int> RunAsync(string store, string data, string evidence)
    {
        Directory.CreateDirectory(evidence);
        var pipe = "CrossVoiceClipper.Perf." + Guid.NewGuid().ToString("N");
        var app = HostApp.Build(new ClipperHostOptions
        {
            PipeName = pipe,
            Engine = new EngineOptions
            {
                DataDirectory = data,
                Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
            },
        });
        await app.StartAsync();
        var result = new Dictionary<string, object>();
        try
        {
            using var client = new HostClient(pipe);
            var project = (await client.ProjectsAsync()).Single(p => p.Name == "Mandalorian");
            var folder = project.FolderPath;

            // The Library, as the Desktop reads it on every refresh.
            var library = new List<double>();
            ClipLibraryDto clips = null!;
            for (var i = 0; i < 6; i++)
            {
                var watch = Stopwatch.StartNew();
                clips = await client.ClipsAsync(project.Id);
                library.Add(Ms(watch));
            }
            result["clips"] = new { total = clips.Clips.Count, clips.Published, clips.Pending, clips.Rejected, clips.Due };
            result["library_read_ms"] = new { first = library[0], rest = Stats(library.Skip(1).ToList()) };

            // What each audio piece used to cost: reading every clip to find one (S5), against reading one by its id (S7).
            var all = new List<double>();
            var one = new List<double>();
            for (var i = 0; i < 20; i++)
            {
                var watch = Stopwatch.StartNew();
                _ = ProjectStore.ReadClips(folder).First(c => c.Id == clips.Clips[i].Id);
                all.Add(Ms(watch));
                watch.Restart();
                _ = ProjectStore.ReadClip(folder, clips.Clips[i].Id);
                one.Add(Ms(watch));
            }
            result["find_clip_ms"] = new { read_every_clip_s5 = Stats(all), read_one_by_id_s7 = Stats(one) };

            // Choosing a clip: its master's waveform, through the pipe; the pending clips in the table's order.
            var pending = clips.Clips.Where(c => c.State == ClipState.Pending).Take(60).ToList();
            var choose = new List<double>();
            foreach (var clip in pending)
            {
                var watch = Stopwatch.StartNew();
                var pcm = await client.ClipAudioAsync(project.Id, clip.Id, 0, Math.Clamp(clip.DurationMs, 1, 30_000));
                choose.Add(Ms(watch));
                if (pcm.Length == 0) throw new Exception($"{clip.Id}: no audio");
            }
            result["choose_clip_master_ms"] = Stats(choose);

            // «Con contexto»: the copy 5 s around the clip, decoded exactly by FFmpeg (S4's pieces).
            var context = new List<double>();
            var contextNote = "";
            try
            {
                foreach (var clip in pending.Take(20))
                {
                    var start = Math.Max(0, clip.StartMs - 5000);
                    var watch = Stopwatch.StartNew();
                    var pcm = await client.AudioAsync(project.Id, clip.ItemId, start, clip.EndMs + 5000 - start);
                    context.Add(Ms(watch));
                    if (pcm.Length == 0) throw new Exception($"{clip.Id}: no context audio");
                }
            }
            catch (HostApiException ex)
            {
                contextNote = ex.Code;
            }
            result["context_decode_ms"] = new { stats = Stats(context), error = contextNote };

            // On the copy: approve and undo (database only), and trim an uncleaned clip (FFmpeg) and undo.
            var approve = new List<double>();
            var undo = new List<double>();
            var target = clips.CategoryChoices ?? [];
            foreach (var clip in pending.Where(c => c.VoiceId is not null && c.CategoryId is not null && target.Any(t => t.Id == c.CategoryId)).Take(5))
            {
                var watch = Stopwatch.StartNew();
                var change = await client.SaveClipAsync(project.Id, clip.Id, new ClipSaveRequest(clip.StartMs, clip.EndMs, null, [new ClipFragmentRequest(clip.VoiceId, clip.CategoryId)], null));
                approve.Add(Ms(watch));
                watch.Restart();
                await client.UndoClipAsync(project.Id, change.Produced[0]);
                undo.Add(Ms(watch));
            }
            result["approve_ms"] = Stats(approve);
            result["undo_ms"] = Stats(undo);
            var trim = new List<double>();
            var trimNote = "";
            try
            {
                foreach (var clip in pending.Where(c => !c.Cleaned && c.VoiceId is not null && c.CategoryId is not null && target.Any(t => t.Id == c.CategoryId) && c.DurationMs > 800).Take(3))
                {
                    var watch = Stopwatch.StartNew();
                    var change = await client.SaveClipAsync(project.Id, clip.Id,
                        new ClipSaveRequest(clip.StartMs + 100, clip.EndMs - 100, null, [new ClipFragmentRequest(clip.VoiceId, clip.CategoryId)], null));
                    trim.Add(Ms(watch));
                    var made = change.Library.Clips.Single(c => c.Id == change.Produced[0]);
                    var master = Path.Combine(folder, "clips", made.Id + ".wav");
                    var seconds = (new FileInfo(master).Length - 44) / 96000.0;
                    if (Math.Abs(seconds * 1000 - made.DurationMs) > 30) throw new Exception($"{made.Id}: master {seconds:0.000} s for {made.DurationMs} ms");
                    await client.UndoClipAsync(project.Id, made.Id);
                }
            }
            catch (HostApiException ex)
            {
                trimNote = ex.Code;
            }
            result["trim_ms"] = new { stats = Stats(trim), error = trimNote };
            // A cleaned clip is cut with context and cleaned again on the graphics card (D112 point 3).
            var cleanTrim = new List<double>();
            var cleanNote = "";
            try
            {
                foreach (var clip in clips.Clips.Where(c => c.Cleaned && c.State == ClipState.Pending && c.VoiceId is not null && c.CategoryId is not null
                             && target.Any(t => t.Id == c.CategoryId) && c.DurationMs > 800).Take(2))
                {
                    var watch = Stopwatch.StartNew();
                    var change = await client.SaveClipAsync(project.Id, clip.Id,
                        new ClipSaveRequest(clip.StartMs + 100, clip.EndMs - 100, null, [new ClipFragmentRequest(clip.VoiceId, clip.CategoryId)], null));
                    cleanTrim.Add(Ms(watch));
                    var made = change.Library.Clips.Single(c => c.Id == change.Produced[0]);
                    if (!made.Cleaned) throw new Exception($"{made.Id}: the trimmed clip is not marked cleaned");
                    var master = Path.Combine(folder, "clips", made.Id + ".wav");
                    var seconds = (new FileInfo(master).Length - 44) / 96000.0;
                    if (Math.Abs(seconds * 1000 - made.DurationMs) > 30) throw new Exception($"{made.Id}: master {seconds:0.000} s for {made.DurationMs} ms");
                    await client.UndoClipAsync(project.Id, made.Id);
                }
            }
            catch (HostApiException ex)
            {
                cleanNote = ex.Code + ": " + ex.Message;
            }
            result["trim_cleaned_ms"] = new { each = cleanTrim, error = cleanNote };
            var after = await client.ClipsAsync(project.Id);
            if (after.Clips.Count != clips.Clips.Count || after.Clips.Any(c => c.Reviewed)) throw new Exception("the copy did not come back to how it was after the undos");
            result["copy_restored"] = true;
            Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            File.WriteAllText(Path.Combine(evidence, "live-editing.json"), JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            File.WriteAllText(Path.Combine(evidence, "live-editing-failure.txt"), ex.ToString());
            return 1;
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }
}
