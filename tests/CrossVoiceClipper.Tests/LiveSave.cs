using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>Live measurement of a cleaned clip's save, never part of the normal run (2026-12-22): where its seconds go. On a copy of
/// a real project with cleaned clips and a model store of its own, never mine:
/// <list type="bullet">
/// <item>as the editor works now, through the Host's pipe: the cleaning made ready when a cleaned clip is shown, a save right after it
/// and a second or three after it was asked for, a cleaned clip's context heard cleaned (with the model loaded and without), and
/// whether what is heard is the master the save writes;</item>
/// <item>a save that nothing made ready: the first one (no inference process running), with it running, after it was released,
/// approving without a change, and undoing;</item>
/// <item>the save's pieces alone, on an inference process of their own: starting it, the raw cut, the first cleaning (the model
/// loads), the next ones, the trim, and the cleaning by length.</item>
/// </list>
/// Every save is undone, so the copy ends as it began.</summary>
static class LiveSave
{
    static double Ms(Stopwatch watch) => Math.Round(watch.Elapsed.TotalMilliseconds, 1);

    static object Stats(List<double> values) => values.Count == 0 ? new { count = 0 } : (object)new
    {
        count = values.Count,
        median = Math.Round(values.OrderBy(v => v).ElementAt(values.Count / 2), 1),
        min = Math.Round(values.Min(), 1),
        max = Math.Round(values.Max(), 1),
        each = values,
    };

    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName)
    {
        Directory.CreateDirectory(evidence);
        var result = new Dictionary<string, object>();
        var idle = InferenceHost.IdleRelease;
        try
        {
            string folder;
            List<ClipDto> cleaned;
            Guid projectId;
            {
                var app = TestHost.Build(new EngineOptions
                {
                    DataDirectory = data,
                    Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
                });
                await app.StartAsync();
                try
                {
                    using var client = TestHost.Client(app);
                    var models = await client.ModelsAsync();
                    var missing = models.Packages.Where(p => p.Group != "llm" && p.State != PackageState.Ready).Select(p => $"{p.Id}:{p.State}").ToList();
                    if (missing.Count > 0) Console.Error.WriteLine("not installed: " + string.Join(", ", missing));
                    var project = (await client.ProjectsAsync()).Single(p => p.Name == projectName);
                    projectId = project.Id;
                    folder = project.FolderPath;
                    var clips = await client.ClipsAsync(project.Id);
                    var choices = clips.CategoryChoices ?? [];
                    cleaned = clips.Clips.Where(c => c.Cleaned && c.VoiceId is not null && c.CategoryId is not null && choices.Any(t => t.Id == c.CategoryId)
                        && c.DurationMs > 1200).OrderBy(c => c.StartMs).ToList();
                    result["clips"] = new { total = clips.Clips.Count, cleaned = cleaned.Count };
                    if (cleaned.Count < 8) throw new Exception($"only {cleaned.Count} cleaned clips to save");

                    async Task<double> TrimAsync(ClipDto clip)
                    {
                        var watch = Stopwatch.StartNew();
                        var change = await client.SaveClipAsync(project.Id, clip.Id,
                            new ClipSaveRequest(clip.StartMs + 100, clip.EndMs - 100, null, [new ClipFragmentRequest(clip.VoiceId, clip.CategoryId)], null));
                        var ms = Ms(watch);
                        var made = change.Library.Clips.Single(c => c.Id == change.Produced[0]);
                        if (!made.Cleaned) throw new Exception($"{made.Id}: the trimmed clip is not marked cleaned");
                        await client.UndoClipAsync(project.Id, made.Id);
                        return ms;
                    }

                    // As the editor works now: a cleaned clip is shown, so its cleaning is made ready (the first after the start).
                    var watch0 = Stopwatch.StartNew();
                    await client.ReadyCleaningAsync(project.Id);
                    var readyFirst = Ms(watch0);
                    var afterReady = await TrimAsync(cleaned[0]);
                    // Heard with its context, cleaned: 5 s before the clip to 5 s after it, as «Con contexto» shows it.
                    async Task<(double Ms, byte[] Pcm)> ListenAsync(ClipDto clip, long before, long after)
                    {
                        var start = Math.Max(0, clip.StartMs - before);
                        var watch = Stopwatch.StartNew();
                        var pcm = await client.CleanAudioAsync(project.Id, clip.ItemId, start, clip.EndMs + after - start);
                        return (Ms(watch), pcm);
                    }
                    var listenLoaded = new List<double>();
                    foreach (var clip in cleaned.Skip(1).Take(5)) listenLoaded.Add((await ListenAsync(clip, 5000, 5000)).Ms);
                    // What is heard of the clip itself is the master its save writes: the same span, cleaned the same way.
                    var probe = cleaned[1];
                    var heard = (await ListenAsync(probe, 0, 0)).Pcm;
                    var saved = await client.SaveClipAsync(project.Id, probe.Id,
                        new ClipSaveRequest(probe.StartMs, probe.EndMs - 1, null, [new ClipFragmentRequest(probe.VoiceId, probe.CategoryId)], null));
                    var master = Path.Combine(folder, "clips", saved.Produced[0] + ".wav");
                    var written = File.ReadAllBytes(master);
                    var reheard = (await client.CleanAudioAsync(project.Id, probe.ItemId, probe.StartMs, probe.EndMs - 1 - probe.StartMs));
                    await client.UndoClipAsync(project.Id, saved.Produced[0]);
                    var stored = written.AsSpan(written.Length - reheard.Length);
                    var differ = 0;
                    var largest = 0;
                    for (var i = 0; i + 1 < reheard.Length; i += 2)
                    {
                        var a = (short)(reheard[i] | reheard[i + 1] << 8);
                        var b = (short)(stored[i] | stored[i + 1] << 8);
                        if (a != b) differ++;
                        largest = Math.Max(largest, Math.Abs(a - b));
                    }
                    result["heard_is_saved"] = new { samples = reheard.Length / 2, differ, largest_difference = largest, first_listen_samples = heard.Length / 2 };
                    // The process released (3 minutes without requests in Clipper; 2 s here, from the next request), then a clip shown and saved
                    // a second or three later.
                    InferenceHost.IdleRelease = TimeSpan.FromSeconds(2);
                    await client.ReadyCleaningAsync(project.Id);
                    async Task<(double Save, double Ready)> ShownThenSavedAsync(ClipDto clip, int after)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(5));
                        var watch = Stopwatch.StartNew();
                        var ready = client.ReadyCleaningAsync(project.Id).ContinueWith(_ => Ms(watch), TaskScheduler.Default);
                        await Task.Delay(after);
                        var save = await TrimAsync(clip);
                        return (save, await ready);
                    }
                    var oneSecond = await ShownThenSavedAsync(cleaned[2], 1000);
                    var threeSeconds = await ShownThenSavedAsync(cleaned[3], 3000);
                    // Heard with its context and nothing made ready: the process starts for it.
                    await Task.Delay(TimeSpan.FromSeconds(5));
                    var listenCold = (await ListenAsync(cleaned[4], 5000, 5000)).Ms;
                    InferenceHost.IdleRelease = idle;
                    result["editor_now_ms"] = new
                    {
                        ready_first_after_start = readyFirst, save_after_ready = afterReady,
                        released_then_shown_and_saved_1s_later = new { save = oneSecond.Save, ready_took = oneSecond.Ready },
                        released_then_shown_and_saved_3s_later = new { save = threeSeconds.Save, ready_took = threeSeconds.Ready },
                        context_listen_cleaned_loaded = Stats(listenLoaded), context_listen_cleaned_released = listenCold,
                    };
                }
                finally
                {
                    InferenceHost.IdleRelease = idle;
                    await app.StopAsync();
                    await app.DisposeAsync();
                }
            }
            {
                var app = TestHost.Build(new EngineOptions
                {
                    DataDirectory = data,
                    Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
                });
                await app.StartAsync();
                try
                {
                    using var client = TestHost.Client(app);
                    var clips = await client.ClipsAsync(projectId);
                    async Task<double> TrimAsync(ClipDto clip)
                    {
                        var watch = Stopwatch.StartNew();
                        var change = await client.SaveClipAsync(projectId, clip.Id,
                            new ClipSaveRequest(clip.StartMs + 100, clip.EndMs - 100, null, [new ClipFragmentRequest(clip.VoiceId, clip.CategoryId)], null));
                        var ms = Ms(watch);
                        var made = change.Library.Clips.Single(c => c.Id == change.Produced[0]);
                        if (!made.Cleaned) throw new Exception($"{made.Id}: the trimmed clip is not marked cleaned");
                        await client.UndoClipAsync(projectId, made.Id);
                        return ms;
                    }
                    var project = (await client.ProjectsAsync()).Single(p => p.Id == projectId);

                    // Nothing made ready: the first save starts the inference process and loads the cleaning model; the next ones find them.
                    var first = await TrimAsync(cleaned[0]);
                    var warm = new List<double>();
                    foreach (var clip in cleaned.Skip(1).Take(5)) warm.Add(await TrimAsync(clip));
                    // A save after the process was released (3 minutes without requests in Clipper; 2 s here).
                    InferenceHost.IdleRelease = TimeSpan.FromSeconds(2);
                    await TrimAsync(cleaned[6]);
                    await Task.Delay(TimeSpan.FromSeconds(5));
                    var released = await TrimAsync(cleaned[7]);
                    InferenceHost.IdleRelease = idle;
                    var approve = new List<double>();
                    var undo = new List<double>();
                    foreach (var clip in cleaned.Take(5))
                    {
                        var watch = Stopwatch.StartNew();
                        var change = await client.SaveClipAsync(project.Id, clip.Id, new ClipSaveRequest(clip.StartMs, clip.EndMs, null, [new ClipFragmentRequest(clip.VoiceId, clip.CategoryId)], null));
                        approve.Add(Ms(watch));
                        watch.Restart();
                        await client.UndoClipAsync(project.Id, change.Produced[0]);
                        undo.Add(Ms(watch));
                    }
                    result["save_through_pipe_ms"] = new
                    {
                        trim_cleaned_first = first, trim_cleaned_running = Stats(warm), trim_cleaned_after_release = released,
                        approve_unchanged = Stats(approve), undo = Stats(undo),
                    };
                    var after = await client.ClipsAsync(project.Id);
                    if (after.Clips.Count != clips.Clips.Count || after.Clips.Count(c => c.Reviewed) != clips.Clips.Count(c => c.Reviewed))
                        throw new Exception("the copy did not come back to how it was after the undos");
                    result["copy_restored"] = true;
                }
                finally
                {
                    InferenceHost.IdleRelease = idle;
                    await app.StopAsync();
                    await app.DisposeAsync();
                }
            }

            // The pieces alone, on an inference process of their own (the Host's has stopped).
            var flac = Directory.GetFiles(Path.Combine(folder, "sources"), "*.flac").Single();
            var python = OperatingSystem.IsWindows() ? Path.Combine(store, "engine", "python", "python.exe") : Path.Combine(store, "engine", "python", "bin", "python3");
            var ffmpeg = Directory.GetFiles(Path.Combine(store, "tools"), OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg", SearchOption.AllDirectories).First();
            var host = new InferenceHost(() => new InferencePaths(python, LiveExtraction.RepositoryScript(), store, Path.Combine(evidence, "inference.log")));
            var audio = new InferenceClipAudio(() => ffmpeg, host, () => true, () => false);
            var work = Path.Combine(evidence, "work");
            Directory.CreateDirectory(work);
            try
            {
                var watch = Stopwatch.StartNew();
                await host.RequestAsync(new JsonObject { ["op"] = "ping" }, ErrorCodes.ExtractionFailed, TimeSpan.FromMinutes(2), CancellationToken.None);
                var start = Ms(watch);
                var cut = new List<double>();
                var clean = new List<double>();
                var trim = new List<double>();
                for (var i = 0; i < 6; i++)
                {
                    var clip = cleaned[i];
                    var raw = Path.Combine(work, $"{i}.raw.wav");
                    var cleanWav = Path.Combine(work, $"{i}.clean.wav");
                    var master = Path.Combine(work, $"{i}.wav");
                    var lead = Math.Min(500, clip.StartMs);
                    watch.Restart();
                    await audio.CutRawAsync(flac, clip.StartMs - lead, clip.DurationMs + lead + 500, raw, CancellationToken.None);
                    cut.Add(Ms(watch));
                    watch.Restart();
                    await audio.DenoiseAsync(raw, cleanWav, CancellationToken.None);
                    clean.Add(Ms(watch));
                    watch.Restart();
                    await audio.TrimAsync(cleanWav, lead, clip.DurationMs, master, 10, CancellationToken.None);
                    trim.Add(Ms(watch));
                }
                // How long cleaning takes by length, with the model loaded: what «Con contexto» would cost to hear cleaned.
                var byLength = new Dictionary<string, double>();
                foreach (var seconds in new[] { 5, 10, 20, 40, 70 })
                {
                    var raw = Path.Combine(work, $"len{seconds}.raw.wav");
                    var cleanWav = Path.Combine(work, $"len{seconds}.clean.wav");
                    await audio.CutRawAsync(flac, 0, seconds * 1000L, raw, CancellationToken.None);
                    watch.Restart();
                    await audio.DenoiseAsync(raw, cleanWav, CancellationToken.None);
                    byLength[$"{seconds}s"] = Ms(watch);
                }
                result["pieces_alone_ms"] = new
                {
                    process_start = start, cut_raw = Stats(cut), clean_first_then_loaded = Stats(clean), trim = Stats(trim),
                    clean_by_length_loaded = byLength,
                };
            }
            finally
            {
                await host.StopAsync();
                try { Directory.Delete(work, recursive: true); } catch (IOException) { }
            }
            var text = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
            Console.WriteLine(text);
            File.WriteAllText(Path.Combine(evidence, "live-save.json"), text);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            File.WriteAllText(Path.Combine(evidence, "live-save-failure.txt"), ex.ToString());
            return 1;
        }
        finally
        {
            InferenceHost.IdleRelease = idle;
        }
    }
}
