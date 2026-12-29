using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Tests;

/// <summary>D322 on a copy of a real project, never part of the normal run: «Solo volver a cortar» over all of it, or over its first files, with the
/// real models. It writes where every clip was and is, and what the second listening took off. Nothing else of the project may change.</summary>
static class LiveRecut
{
    /// <summary>The real audio work, with what the second listening was given and what it left.</summary>
    sealed class Recorder(IClipAudio real) : IClipAudio
    {
        public readonly List<(ClipToHear Clip, ClipEdges Left)> Heard = [];
        public int Doubtful, Looked;
        public readonly Dictionary<string, TimeSpan> Took = [];

        async Task Timed(string step, Task work)
        {
            var watch = Stopwatch.StartNew();
            await work;
            lock (Took) Took[step] = Took.GetValueOrDefault(step) + watch.Elapsed;
        }

        public bool Ready => real.Ready;
        public bool EchoReady => real.EchoReady;
        public Task CutAsync(string flac, long startMs, long lengthMs, string outputWav, long fadeMs, CancellationToken c) => real.CutAsync(flac, startMs, lengthMs, outputWav, fadeMs, c);
        public Task CutRawAsync(string flac, long startMs, long lengthMs, string outputWav, CancellationToken c) => Timed("cut", real.CutRawAsync(flac, startMs, lengthMs, outputWav, c));
        public Task DenoiseAsync(string inputWav, string outputWav, CancellationToken c) => Timed("denoise", real.DenoiseAsync(inputWav, outputWav, c));
        public Task RemoveEchoAsync(string inputWav, long startMs, long lengthMs, string outputWav, CancellationToken c) =>
            Timed("echo", real.RemoveEchoAsync(inputWav, startMs, lengthMs, outputWav, c));
        public Task<(IReadOnlyList<SceneWordFit?> Words, IReadOnlyList<ScenePhraseFit?> Phrases)> SceneFitAsync(string flac, SceneFitRequest request, CancellationToken c) =>
            real.SceneFitAsync(flac, request, c);
        public Task<SceneJoinResult> SceneJoinAsync(string flac, SceneLine line, long pauseMs, bool clean, bool echo, string outputWav, CancellationToken c) =>
            real.SceneJoinAsync(flac, line, pauseMs, clean, echo, outputWav, c);
        public Task<IReadOnlyList<string>> HeardAsync(IReadOnlyList<string> wavs, string? language, CancellationToken c) => real.HeardAsync(wavs, language, c);
        public Task<IReadOnlyList<double?>> VoiceOverNoiseAsync(string flac, IReadOnlyList<(long StartMs, long EndMs)> spans, CancellationToken c) => real.VoiceOverNoiseAsync(flac, spans, c);
        public Task ReadyCleaningAsync(CancellationToken c) => real.ReadyCleaningAsync(c);
        public Task TrimAsync(string inputWav, long startMs, long lengthMs, string outputWav, long fadeMs, CancellationToken c) =>
            Timed("trim", real.TrimAsync(inputWav, startMs, lengthMs, outputWav, fadeMs, c));
        public Task<IReadOnlyList<float[]?>> FingerprintsAsync(IReadOnlyList<string> wavs, CancellationToken c) => real.FingerprintsAsync(wavs, c);

        public async Task<ClipEdges> EdgesAsync(string wav, ClipWordTimes words, CancellationToken c)
        {
            var looking = real.EdgesAsync(wav, words, c);
            await Timed("edges", looking);
            var edges = await looking;
            Looked++;
            if (edges.Doubtful) Doubtful++;
            return edges;
        }

        public string? Keep;

        public async Task<IReadOnlyList<ClipEdges>> ListenAsync(IReadOnlyList<ClipToHear> clips, string? language, CancellationToken c)
        {
            var listening = real.ListenAsync(clips, language, c);
            await Timed("listen", listening);
            var left = await listening;
            foreach (var (clip, edges) in clips.Zip(left))
            {
                if (clip.StartMs == edges.StartMs && clip.EndMs == edges.EndMs) continue;
                lock (Heard) Heard.Add((clip, edges));
                // The piece both cuts come from, to hear what went.
                if (Keep is { } folder) File.Copy(clip.Wav, Path.Combine(folder, Path.GetFileName(clip.Wav)), overwrite: true);
            }
            return left;
        }
    }

    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, int files)
    {
        Directory.CreateDirectory(Path.Combine(evidence, "pieces"));
        var python = OperatingSystem.IsWindows() ? Path.Combine(store, "engine", "python", "python.exe") : Path.Combine(store, "engine", "python", "bin", "python3");
        var ffmpeg = Directory.GetFiles(Path.Combine(store, "tools"), OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg", SearchOption.AllDirectories).First();
        var host = new InferenceHost(() => new InferencePaths(python, LiveExtraction.RepositoryScript(), store, Path.Combine(evidence, "inference.log")));
        var audio = new Recorder(new InferenceClipAudio(() => ffmpeg, host, () => true, () => Directory.Exists(Path.Combine(store, "audio", "echo")))) { Keep = Path.Combine(evidence, "pieces") };
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
            Extraction = new ExtractionOptions { Audio = audio },
        });
        try
        {
            var project = engine.ListProjects().Single(p => p.Name == projectName);
            engine.OpenProject(project.Id);
            var before = engine.GetClips(project.Id).Clips.ToDictionary(c => c.Id);
            var watch = Stopwatch.StartNew();
            // A copy left half way goes on with the files it has waiting; one with nothing waiting is asked whole.
            if (engine.GetExtraction(project.Id).Items.Any(i => i.Stage != ExtractionStage.Done)) engine.StartExtraction(project.Id);
            else engine.ReextractLibrary(project.Id, new LibraryReextractRequest(KeepReviewed: true, OnlyCut: true));
            Console.WriteLine($"{watch.Elapsed:mm\\:ss} asked; about {engine.GetExtraction(project.Id).SecondsLeft:0} s said");
            while (true)
            {
                await Task.Delay(1000);
                var e = engine.GetExtraction(project.Id);
                if (e.Items.FirstOrDefault(i => i.Stage == ExtractionStage.Failed) is { } failed) throw new Exception($"{failed.Name} failed: {failed.Error}");
                var done = e.Items.Count(i => i.Stage == ExtractionStage.Done);
                if (done >= Math.Min(files, e.Items.Count)) break;
                if ((int)watch.Elapsed.TotalSeconds % 30 == 0) Console.WriteLine($"{watch.Elapsed:mm\\:ss} {done}/{e.Items.Count} files, {audio.Looked} clips, {audio.Doubtful} doubtful, {audio.Heard.Count} changed");
            }
            var took = watch.Elapsed;
            engine.PauseExtraction(project.Id);
            var after = engine.GetClips(project.Id).Clips.ToDictionary(c => c.Id);
            var changed = before.Values.Where(b => after.TryGetValue(b.Id, out var a) && (a.StartMs, a.EndMs) != (b.StartMs, b.EndMs)).ToList();
            var other = before.Values.Where(b => !after.TryGetValue(b.Id, out var a)
                || JsonSerializer.Serialize(a with { StartMs = b.StartMs, EndMs = b.EndMs, DurationMs = b.DurationMs }) != JsonSerializer.Serialize(b)).Select(b => b.Id).ToList();
            File.WriteAllText(Path.Combine(evidence, "recut.json"), JsonSerializer.Serialize(new
            {
                seconds = Math.Round(took.TotalSeconds), steps = audio.Took.ToDictionary(t => t.Key, t => Math.Round(t.Value.TotalSeconds, 1)), looked = audio.Looked, doubtful = audio.Doubtful, changed = changed.Count,
                otherwiseChanged = other, added = after.Keys.Except(before.Keys).Count(),
                heard = audio.Heard.Select(h => new
                {
                    file = Path.GetFileName(h.Clip.Wav), h.Clip.Text, h.Clip.Before, h.Clip.After, start = h.Clip.StartMs, end = h.Clip.EndMs, newStart = h.Left.StartMs, newEnd = h.Left.EndMs,
                }),
                clips = changed.Select(b => new { b.Id, b.ItemId, b.ItemName, b.Text, was = new[] { b.StartMs, b.EndMs }, now = new[] { after[b.Id].StartMs, after[b.Id].EndMs } }),
            }, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"{took:mm\\:ss} {audio.Looked} clips cut again, {changed.Count} with other edges, {audio.Doubtful} heard, {audio.Heard.Count} changed by it; {string.Join(", ", audio.Took.Select(t => $"{t.Key} {t.Value.TotalSeconds:0} s"))}; {other.Count} changed in anything else");
            return other.Count == 0 && after.Count == before.Count ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally
        {
            await engine.ShutdownAsync();
            await host.StopAsync();
        }
    }
}
