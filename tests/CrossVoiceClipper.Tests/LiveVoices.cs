using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>Live qualification of S4's real chain (GPU, the S1 store's engine and models), never part of
/// the normal run: real files are copied, their language detected and prepared by the real inference
/// process; the single-voice question is checked on single-voice files; references are confirmed from
/// the synthetic files' truth and recognition is compared with it.</summary>
static class LiveVoices
{
    public static async Task<int> RunAsync(string store, string work, string synthetic, string excerpts, string evidence)
    {
        var watch = Stopwatch.StartNew();
        var log = new List<object>();
        void Note(string what, object? detail = null)
        {
            Console.WriteLine($"{watch.Elapsed:mm\\:ss} {what} {(detail is null ? "" : JsonSerializer.Serialize(detail))}");
            log.Add(new { seconds = Math.Round(watch.Elapsed.TotalSeconds, 1), what, detail });
        }

        var truth = JsonDocument.Parse(File.ReadAllText(Path.Combine(synthetic, "truth.json"))).RootElement.GetProperty("files");
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = Path.Combine(work, "data"),
            Models = new ModelsOptions
            {
                StoreFolder = store, ResumeOnStart = false,
                InferenceScript = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "inference", "clipper_inference.py"),
            },
        });
        var result = 1;
        try
        {
            engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, Path.Combine(work, "Biblioteca Raúl ñ")));
            var models = engine.GetModels(refreshGpu: true);
            Note("models", new { models.Ready, models.Gpu.Name, gpus = models.Gpus?.Count });
            var project = engine.CreateProject("S4 live", "game-communication");
            engine.OpenProject(project.Id);
            var files = new[]
            {
                Path.Combine(synthetic, "single-mando.wav"), Path.Combine(synthetic, "two-mando80-scav20.wav"),
                Path.Combine(synthetic, "three-neenoh60-mando25-rexnor15.wav"), Path.Combine(excerpts, "squireboy-battlecries.wav"),
                Path.Combine(excerpts, "futurama-s01e01.wav"),
            };
            engine.AddSources(project.Id, new SourceAddRequest(SourceKind.File, files, null));
            ProjectSourcesDto sources;
            var deadline = DateTime.UtcNow.AddMinutes(15);
            var seen = new HashSet<string>();
            while (true)
            {
                sources = engine.GetSources(project.Id);
                foreach (var item in sources.Sources.SelectMany(s => s.Items))
                    if (seen.Add($"{item.Name}:{item.State}:{item.Preparation}"))
                        Note("state", new { item.Name, item.State, item.Preparation, item.PreparationErrorCode, language = item.Language.Code });
                var items = sources.Sources.SelectMany(s => s.Items).ToList();
                if (items.Count == files.Length && items.All(i => i.Preparation is PreparationState.Prepared or PreparationState.Failed)) break;
                if (DateTime.UtcNow > deadline) throw new TimeoutException("preparation did not finish");
                await Task.Delay(500);
            }
            var folder = engine.GetProject(project.Id).FolderPath;
            var data = ProjectStore.ReadVoices(folder);
            var byName = sources.Sources.SelectMany(s => s.Items).ToDictionary(i => i.Name);
            foreach (var (name, item) in byName)
            {
                var preparation = data.Preparations.FirstOrDefault(p => p.ItemId == item.Id);
                var phrases = data.Phrases.Where(p => p.ItemId == item.Id).ToList();
                Note("prepared", new
                {
                    name, item.Preparation, phrases = phrases.Count, fingerprints = phrases.Count(p => p.Vector is not null),
                    mixed = phrases.Count(p => p.Unstable), groups = phrases.Select(p => p.Group).Distinct().Count(),
                    samples = phrases.Count(p => p.SampleRank is not null), share = preparation?.LargestShare, preparation?.Language,
                    speechSeconds = Math.Round((preparation?.SpeechMs ?? 0) / 1000.0, 1),
                });
            }
            var voices = engine.GetVoices(project.Id, 200);
            Note("questions", voices.Questions.Select(q => new { q.ItemName, samples = q.Samples.Count }));
            var expectSingle = new[] { "single-mando.wav", "squireboy-battlecries.wav" };
            var single = voices.Questions.Select(q => q.ItemName).ToHashSet();
            var questionsOk = expectSingle.All(single.Contains) && !single.Contains("two-mando80-scav20.wav") && !single.Contains("futurama-s01e01.wav")
                && !single.Contains("three-neenoh60-mando25-rexnor15.wav");
            Note("single-voice questions as expected", questionsOk);

            // References from the truth: three Mando phrases of the two-voice file.
            foreach (var question in voices.Questions) engine.DeclineSingleVoice(project.Id, question.ItemId);
            var mando = engine.AddVoice(project.Id, new VoiceCreateRequest("Mando"));
            string? Truth(PhraseRecord phrase, string itemName)
            {
                var key = Path.GetFileNameWithoutExtension(itemName);
                if (!truth.TryGetProperty(key, out var file)) return null;
                var middle = (phrase.StartMs + phrase.EndMs) / 2000.0;
                foreach (var span in file.GetProperty("spans").EnumerateArray())
                    if (middle >= span.GetProperty("start").GetDouble() && middle <= span.GetProperty("end").GetDouble())
                        return span.GetProperty("character").GetString();
                return null;
            }
            var two = byName["two-mando80-scav20.wav"];
            var pool = engine.GetVoices(project.Id, 200, two.Id).Pool;
            var confirmed = 0;
            foreach (var sample in pool)
            {
                var phrase = data.Phrases.First(p => p.Id == sample.Id);
                if (Truth(phrase, two.Name) != "Mando") continue;
                engine.SetPhraseLabel(project.Id, sample.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, mando.Id, null));
                if (++confirmed == 3) break;
            }
            Note("references confirmed", confirmed);
            var detail = engine.GetVoice(project.Id, mando.Id);
            Note("Mando", new { detail.Voice.State, detail.Voice.References, detail.Count, suggestions = detail.Suggestions.Count });
            // Recognition against the truth, on the synthetic files.
            var labeled = ProjectStore.ReadVoices(folder).Labels.Select(l => l.PhraseId).ToHashSet();
            int tp = 0, fp = 0, fn = 0, tn = 0;
            foreach (var name in new[] { "single-mando.wav", "two-mando80-scav20.wav", "three-neenoh60-mando25-rexnor15.wav" })
            {
                var item = byName[name];
                var recognized = engine.GetSources(project.Id).Sources.SelectMany(s => s.Items).First(i => i.Id == item.Id).Voices;
                Note("item voices", new { name, recognized?.Characters, unrecognizedSeconds = Math.Round((recognized?.UnrecognizedMs ?? 0) / 1000.0, 1), recognized?.AskForVoices });
            }
            var r = engine.GetVoice(project.Id, mando.Id);
            Note("recognition count", new { r.Count.Phrases, r.Count.Items, r.Count.Doubtful });
            var phraseVoices = engine.PhraseVoices(project.Id);
            foreach (var phrase in ProjectStore.ReadVoices(folder).Phrases)
            {
                var item = byName.Values.First(i => i.Id == phrase.ItemId);
                var who = Truth(phrase, item.Name);
                if (who is null || labeled.Contains(phrase.Id)) continue;
                var said = phraseVoices.TryGetValue(phrase.Id, out var voice) && voice == mando.Id;
                if (who == "Mando") { if (said) tp++; else fn++; }
                else if (said) fp++; else tn++;
            }
            Note("recognition against the truth (synthetic files, Normal 0.35/0.10, 3 references)", new
            {
                truePositives = tp, falsePositives = fp, falseNegatives = fn, trueNegatives = tn,
                precision = tp + fp == 0 ? 0 : Math.Round(tp / (double)(tp + fp), 3), recall = tp + fn == 0 ? 0 : Math.Round(tp / (double)(tp + fn), 3),
            });
            result = questionsOk && confirmed == 3 && detail.Voice.State == VoiceState.Recognized ? 0 : 1;
        }
        catch (Exception ex)
        {
            Note("failed", ex.ToString());
        }
        finally
        {
            await engine.ShutdownAsync();
            Directory.CreateDirectory(evidence);
            File.WriteAllText(Path.Combine(evidence, "live-voices.json"), JsonSerializer.Serialize(new { result, log }, new JsonSerializerOptions { WriteIndented = true }));
        }
        return result;
    }
}
