using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>D318: «--live-echo store data evidence project file» extracts one file of a copy of a real, extracted project again, never part of the
/// normal run: twice as always (the first brings its second pass up to date) and once with «Quitar el eco de la sala en los clips», with a store
/// that has its model. The clips must be the same ones with the same length, the voice still there and only its tail lower; then one is saved with
/// other edges. Writes <c>evidence/live-echo.json</c> and the pairs, to listen to.</summary>
static class LiveEcho
{
    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, string fileName)
    {
        Directory.CreateDirectory(evidence);
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
        });
        try
        {
            void Echo(bool on) => engine.SetProcessingSettings(engine.GetProcessingSettings() with { RemoveEcho = on });
            var models = engine.GetModels(refreshGpu: true);
            if (!models.Ready) throw new Exception("the store is not ready: " + string.Join(", ", models.Packages.Select(p => $"{p.Id} {p.State}")));
            Echo(false);
            var project = engine.ListProjects().Single(p => p.Name == projectName);
            engine.OpenProject(project.Id);
            engine.SetProjectComposition(project.Id, false);
            var item = engine.GetSources(project.Id).Sources.SelectMany(s => s.Items).Single(i => i.Name == fileName).Id;
            var clipsFolder = Path.Combine(project.FolderPath, "clips");

            async Task<(double Seconds, List<ClipDto> Clips)> AgainAsync(string name)
            {
                var watch = Stopwatch.StartNew();
                engine.Reextract(project.Id, item);
                if (engine.GetExtraction(project.Id).Run != ExtractionRun.Running) engine.StartExtraction(project.Id);
                while (true)
                {
                    var row = engine.GetExtraction(project.Id).Items.Single(i => i.ItemId == item);
                    if (row.Stage == ExtractionStage.Failed) throw new Exception("extraction failed: " + row.Error);
                    if (row.Stage == ExtractionStage.Done) break;
                    if (watch.Elapsed > TimeSpan.FromMinutes(10)) throw new Exception("timed out");
                    await Task.Delay(200);
                }
                var clips = engine.GetClips(project.Id).Clips.Where(c => c.ItemId == item && c.State == ClipState.Pending).ToList();
                var folder = Directory.CreateDirectory(Path.Combine(evidence, name)).FullName;
                foreach (var clip in clips) File.Copy(Path.Combine(clipsFolder, clip.Id + ".wav"), Path.Combine(folder, clip.Id + ".wav"), overwrite: true);
                Console.WriteLine($"{name}: {watch.Elapsed.TotalSeconds:0} s, {clips.Count} pending clips");
                return (watch.Elapsed.TotalSeconds, clips);
            }

            await AgainAsync("first");
            var (without, before) = await AgainAsync("without");
            Echo(true);
            var asked = Stopwatch.StartNew();
            while (engine.GetModels().Packages.Single(p => p.Id == "audio.echo").State != PackageState.Ready)
            {
                if (asked.Elapsed > TimeSpan.FromMinutes(2)) throw new Exception("the echo model is not in the store");
                await Task.Delay(200);
            }
            var (with, after) = await AgainAsync("with");

            static double Db(IEnumerable<float> samples) => 10 * Math.Log10(samples.Select(s => (double)s * s).DefaultIfEmpty(0).Average() + 1e-12);
            static double Alike(float[] a, float[] b)
            {
                double ab = 0, aa = 1e-12, bb = 1e-12;
                for (var i = 0; i < Math.Min(a.Length, b.Length); i++) (ab, aa, bb) = (ab + a[i] * b[i], aa + a[i] * a[i], bb + b[i] * b[i]);
                return ab / Math.Sqrt(aa * bb);
            }
            var pairs = new List<(ClipDto Clip, double Alike, double Voice, double Tail, bool SameLength)>();
            foreach (var clip in after.Where(c => before.Any(b => b.Id == c.Id)))
            {
                var (dry, wet) = (ClipperEngine.ReadWavSamples(Path.Combine(evidence, "with", clip.Id + ".wav")), ClipperEngine.ReadWavSamples(Path.Combine(evidence, "without", clip.Id + ".wav")));
                const int tail = 48 * 100;
                pairs.Add((clip, Alike(dry, wet), Db(dry) - Db(wet), Db(dry.TakeLast(tail)) - Db(wet.TakeLast(tail)), dry.Length == wet.Length));
            }
            var speech = pairs.Where(p => p.Clip.Kind == ClipKind.Speech).ToList();
            var sounds = pairs.Where(p => p.Clip.Kind == ClipKind.Sound).ToList();

            // «Guardar» with other edges cuts it again, without the echo too.
            var edited = speech.First(p => p.Clip is { DurationMs: > 1500, CategoryId: not null, VoiceId: not null }).Clip;
            await engine.SaveClipAsync(project.Id, edited.Id, new ClipSaveRequest(edited.StartMs + 100, edited.EndMs + 100, null, [new ClipFragmentRequest(edited.VoiceId, edited.CategoryId)], null), CancellationToken.None);
            var saved = engine.GetClips(project.Id).Clips.Where(c => c.ItemId == item && c.State == ClipState.Published).OrderByDescending(c => c.CreatedUtc).First();

            static double Median(IEnumerable<double> values) => values.Order().ToList() is { Count: > 0 } v ? Math.Round(v[v.Count / 2], 3) : double.NaN;
            var report = new
            {
                file = fileName, secondsWithout = Math.Round(without, 1), secondsWith = Math.Round(with, 1), clipsWithout = before.Count, clipsWith = after.Count, inBoth = pairs.Count,
                speech = new
                {
                    count = speech.Count, sameLength = speech.Count(p => p.SameLength), alike = Median(speech.Select(p => p.Alike)), leastAlike = speech.Select(p => p.Alike).DefaultIfEmpty().Min(),
                    voiceDb = Median(speech.Select(p => p.Voice)), tailDb = Median(speech.Select(p => p.Tail)), silent = speech.Count(p => p.Voice < -12),
                },
                soundsUnchanged = sounds.Count(p => p.Alike > 0.9999), sounds = sounds.Count,
                saved = new { was = edited.Text, now = saved.Text, saved.DurationMs, asked = edited.DurationMs, db = Math.Round(Db(ClipperEngine.ReadWavSamples(Path.Combine(clipsFolder, saved.Id + ".wav"))), 1) },
                clips = speech.Select(p => new { p.Clip.Id, p.Clip.Text, p.Clip.Cleaned, alike = Math.Round(p.Alike, 3), voiceDb = Math.Round(p.Voice, 1), tailDb = Math.Round(p.Tail, 1) }),
            };
            var text = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(Path.Combine(evidence, "live-echo.json"), text);
            Console.WriteLine(text[..Math.Min(text.Length, 1200)]);
            engine.CancelExtraction(project.Id);
            Echo(false);
            return speech.Count > 0 && speech.All(p => p.SameLength) && sounds.All(p => p.Alike > 0.9999) ? 0 : 1;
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
