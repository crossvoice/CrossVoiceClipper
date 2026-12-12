using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>D234's live check on a copy of a real project, never part of the normal run:
/// <c>--live-voice-style store work evidence source-db project</c>. The project folder <c>work/Biblioteca/project</c> holds a
/// real copy of the audio (made beforehand, only read here); its database is copied again from <c>source-db</c> at every run,
/// so the run starts without styles. A first Engine (no style worker) gives recognition as before D234; a second one works
/// out every phrase's style with the real FFmpeg of the model store, then gives recognition with the classifier. Also: the
/// labels held out by file with the product's own pieces, and the cost on a synthetic project of Futurama's size. Language
/// model, preparation and extraction are the tests' fakes, so nothing uses the GPU. Writes <c>evidence/live-voice-style.json</c>.</summary>
static class LiveVoiceStyle
{
    static ClipperEngine Build(string store, string work, bool style) => new(new EngineOptions
    {
        DataDirectory = Path.Combine(work, "data"),
        RecycleBin = new FakeRecycleBin(Path.Combine(work, "bin")),
        Models = new ModelsOptions
        {
            StoreFolder = store, ResumeOnStart = false,
            Gpu = new ModelTests.FakeGpu(GpuStatus.Compatible), Installer = new ModelTests.FakeInstaller(), LlmLauncher = new ModelTests.FakeLauncher(),
        },
        Sources = new SourcesOptions { Language = new AcquisitionTests.FakeLanguage(), Links = new AcquisitionTests.FakeLinks() },
        Voices = new VoicesOptions { Preparer = new VoiceTests.FakePreparer { Ready = false }, StyleBackfill = style },
        Extraction = new ExtractionOptions
        {
            Classifier = new ExtractionTests.FakeClassifier(), Audio = new ExtractionTests.FakeClipAudio(), Composer = new ComposerTests.FakeComposer(),
        },
    });

    public static async Task<int> RunAsync(string store, string work, string evidence, string sourceDb, string projectName)
    {
        work = Path.GetFullPath(work);
        var library = Path.Combine(work, "Biblioteca");
        var folder = Path.Combine(library, projectName);
        if (!Directory.Exists(Path.Combine(folder, "sources")))
        {
            Console.WriteLine($"no copy of the audio in {folder}");
            return 2;
        }
        Directory.CreateDirectory(evidence);
        if (Directory.Exists(Path.Combine(work, "data"))) Directory.Delete(Path.Combine(work, "data"), recursive: true);
        foreach (var file in Directory.GetFiles(folder, "clipper-project.db*")) File.Delete(file);
        File.Copy(sourceDb, ProjectStore.DatabasePath(folder));
        var result = new Dictionary<string, object?>();

        // ---------------------------------------------------------------- before: recognition as it was
        Dictionary<string, VoiceMatch> before;
        Guid projectId;
        var engine = Build(store, work, style: false);
        try
        {
            engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, library));
            projectId = engine.ListProjects().Single(p => p.Name == projectName).Id;
            engine.OpenProject(projectId);
            try { engine.PauseExtraction(projectId); } catch (ClipperException) { }
            result["before"] = Snapshot(engine, projectId, out before);
        }
        finally { await engine.ShutdownAsync(); }

        // ---------------------------------------------------------------- the style of every phrase
        var missing = ProjectStore.ReadMissingStyles(folder).Values.Sum(l => l.Count);
        engine = Build(store, work, style: true);
        try
        {
            var watch = Stopwatch.StartNew();
            engine.OpenProject(projectId);
            try { engine.PauseExtraction(projectId); } catch (ClipperException) { }
            await Task.Delay(500);
            var until = DateTime.UtcNow.AddHours(3);
            while (engine.StyleRunning)
            {
                if (DateTime.UtcNow > until) throw new TimeoutException("the styles");
                await Task.Delay(1000);
            }
            var seconds = watch.Elapsed.TotalSeconds;
            var left = ProjectStore.ReadMissingStyles(folder).Values.Sum(l => l.Count);
            result["backfill"] = new { spans = missing, left, seconds = Math.Round(seconds, 1), msPerSpan = Math.Round(seconds * 1000 / Math.Max(1, missing - left), 2) };
            Console.WriteLine($"backfill: {missing - left} of {missing} spans in {seconds:0} s");

            result["after"] = Snapshot(engine, projectId, out var after);
            // What changed, phrase by phrase.
            var data = ProjectStore.ReadVoices(folder);
            var names = data.Voices.ToDictionary(v => v.Id, v => v.Name);
            int flips = 0, flipsOtherThanLikeliest = 0, recognizedChanged = 0;
            var flipsBy = new Dictionary<string, int>();
            foreach (var (id, now) in after)
            {
                if (!before.TryGetValue(id, out var then)) continue;
                if (then.VoiceId is not null && then.VoiceId != now.VoiceId) recognizedChanged++;
                if (then.VoiceId is null && now.VoiceId is { } v)
                {
                    flips++;
                    flipsBy[names[v]] = flipsBy.GetValueOrDefault(names[v]) + 1;
                    if (now.BestId != v) flipsOtherThanLikeliest++;
                }
            }
            result["changes"] = new { doubtfulToCharacter = flips, byCharacter = flipsBy, toCharacterOtherThanLikeliest = flipsOtherThanLikeliest, recognizedChanged };

            // The classifier on everything answered, its cost and threshold.
            var settings = engine.GetProcessingSettings();
            result["heldOut"] = HeldOut(data, settings);
            result["training"] = Training(data, settings);
        }
        finally { await engine.ShutdownAsync(); }

        result["synthetic"] = Synthetic();
        var path = Path.Combine(evidence, "live-voice-style.json");
        File.WriteAllText(path, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(File.ReadAllText(path));
        return 0;
    }

    /// <summary>The counts the Voices page shows, recognition's per-phrase answers, and how long a cold recognition takes.</summary>
    static object Snapshot(ClipperEngine engine, Guid projectId, out Dictionary<string, VoiceMatch> matches)
    {
        var cold = new List<double>();
        for (var i = 0; i < 3; i++)
        {
            engine.ForgetRecognition();
            var watch = Stopwatch.StartNew();
            engine.GetVoices(projectId);
            cold.Add(watch.Elapsed.TotalMilliseconds);
        }
        matches = engine.PhraseMatches(projectId).ToDictionary(p => p.Key, p => p.Value);
        var voices = engine.GetVoices(projectId).Voices;
        var characters = new Dictionary<string, object>();
        foreach (var v in voices)
        {
            var detail = engine.GetVoice(projectId, v.Id);
            var recognized = matches.Values.Count(m => m.VoiceId == v.Id);
            characters[v.Name] = new
            {
                references = v.References, recognizedByRecognition = recognized, doubtful = detail.Count.Doubtful, allPhrases = detail.Count.Phrases,
                speechMinutes = Math.Round(detail.Count.SpeechMs / 60000.0, 1), security = v.Security, learning = v.Learning,
            };
            Console.WriteLine($"  {v.Name}: recognized {recognized}, doubtful {detail.Count.Doubtful}, decides {v.Security:P0}");
        }
        var undecided = matches.Values.Count(m => m.VoiceId is null);
        Console.WriteLine($"  cold recognition {string.Join(" / ", cold.Select(c => c.ToString("0")))} ms");
        return new { characters, unlabeledPhrases = matches.Count, undecided, coldRecognitionMs = cold.Select(c => Math.Round(c, 1)).ToList() };
    }

    /// <summary>D237: <paramref name="others"/> are the general «No es de la lista» plus those said on this character's suggestions.</summary>
    static VoiceModel Model(VoiceRecord v, IReadOnlyList<float[]> refs, IReadOnlyList<float[]> others, ProcessingSettingsDto settings) =>
        new(v.Id, refs, v.MinSimilarity ?? AutoStrictness.Minimum(refs, others, settings.VoiceMinSimilarity),
            v.MinSimilarity is null ? settings.VoiceMargin : v.Margin ?? settings.VoiceMargin);

    static IEnumerable<ClassifierSample> Samples(IEnumerable<LabelRecord> labels) => labels
        .Where(l => l.Vector is not null && l.Style is not null && (l.Kind == PhraseLabelKind.Other && l.VoiceId is null || l.Kind is PhraseLabelKind.Voice or PhraseLabelKind.Noisy && l.VoiceId is not null))
        .Select(l => new ClassifierSample(l.Vector!, l.Style!, l.Kind == PhraseLabelKind.Other ? null : l.VoiceId, l.ItemId));

    /// <summary>Every answered phrase held out by its file: recognition now and D234's rule, each trained without that file.</summary>
    static object HeldOut(ProjectVoicesData data, ProcessingSettingsDto settings)
    {
        var labels = data.Labels.Where(l => l.Vector is not null && l.Kind != PhraseLabelKind.Mixed).ToList();
        var outcome = new Dictionary<string, int>();
        void Add(string key) => outcome[key] = outcome.GetValueOrDefault(key) + 1;
        var thresholds = new List<double>();
        int foldsWithClassifier = 0, folds = 0;
        foreach (var file in labels.Select(l => l.ItemId).Distinct())
        {
            folds++;
            var train = labels.Where(l => l.ItemId != file).ToList();
            var (others, against) = ClipperEngine.Rejections(train);
            var models = data.Voices.ToDictionary(v => v.Id, v => Model(v,
                train.Where(l => l.Kind == PhraseLabelKind.Voice && l.VoiceId == v.Id).Select(l => l.Vector!).ToList(), [.. others, .. against.GetValueOrDefault(v.Id) ?? []], settings));
            var usable = models.Values.Where(m => m.References.Count >= VoiceRules.MinReferences).ToList();
            var classifier = VoiceClassifier.Train(Samples(train).ToList(), usable.Select(m => m.Id).Order().ToList());
            if (classifier is not null)
            {
                foldsWithClassifier++;
                thresholds.Add(classifier.Threshold);
            }
            foreach (var l in labels.Where(l => l.ItemId == file))
            {
                Guid? truth = l.Kind is PhraseLabelKind.Voice or PhraseLabelKind.Noisy ? l.VoiceId : null;
                var match = VoiceMatcher.Match(l.Vector!, usable, others, against: against);
                var rule = match.BestId is { } best ? VoiceClassifier.Combine(match, models.GetValueOrDefault(best), l.Vector!, l.Style, classifier) : match;
                foreach (var (name, decision) in new[] { ("now", match.VoiceId), ("rule", rule.VoiceId) })
                {
                    if (truth is null) Add(decision is null ? $"{name}.other.left" : $"{name}.other.takenAsCharacter");
                    else if (decision is null) Add($"{name}.character.undecided");
                    else Add(decision == truth ? $"{name}.character.correct" : $"{name}.character.wrongCharacter");
                }
            }
        }
        var characters = labels.Count(l => l.Kind is PhraseLabelKind.Voice or PhraseLabelKind.Noisy);
        double Coverage(string name) => Math.Round((outcome.GetValueOrDefault($"{name}.character.correct") + outcome.GetValueOrDefault($"{name}.character.wrongCharacter")) / (double)characters, 3);
        return new
        {
            labels = labels.Count, characterLabels = characters, files = folds, foldsWithClassifier,
            thresholdRange = thresholds.Count > 0 ? new[] { thresholds.Min(), thresholds.Max() } : null,
            coverageNow = Coverage("now"), coverageRule = Coverage("rule"),
            outcome = outcome.OrderBy(o => o.Key).ToDictionary(o => o.Key, o => o.Value),
        };
    }

    static object Training(ProjectVoicesData data, ProcessingSettingsDto settings)
    {
        var labels = data.Labels.Where(l => l.Vector is not null && l.Kind != PhraseLabelKind.Mixed).ToList();
        var (others, against) = ClipperEngine.Rejections(labels);
        var usable = data.Voices.Select(v => Model(v, labels.Where(l => l.Kind == PhraseLabelKind.Voice && l.VoiceId == v.Id).Select(l => l.Vector!).ToList(), [.. others, .. against.GetValueOrDefault(v.Id) ?? []], settings))
            .Where(m => m.References.Count >= VoiceRules.MinReferences).Select(m => m.Id).Order().ToList();
        var samples = Samples(labels).ToList();
        var times = new List<double>();
        VoiceClassifier? classifier = null;
        for (var i = 0; i < 3; i++)
        {
            var watch = Stopwatch.StartNew();
            classifier = VoiceClassifier.Train(samples, usable);
            times.Add(watch.Elapsed.TotalMilliseconds);
        }
        var names = data.Voices.ToDictionary(v => v.Id, v => v.Name);
        return new
        {
            samples = samples.Count, trainMs = times.Select(t => Math.Round(t, 1)).ToList(), threshold = classifier?.Threshold,
            classes = classifier?.Classes.Select(c => c is { } id ? names[id] : "none").ToList(),
        };
    }

    /// <summary><c>--live-voice-style-synthetic evidence</c>: only the synthetic cost.</summary>
    public static int RunSynthetic(string evidence)
    {
        Directory.CreateDirectory(evidence);
        var path = Path.Combine(evidence, "live-voice-style-synthetic.json");
        File.WriteAllText(path, JsonSerializer.Serialize(Synthetic(), new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(File.ReadAllText(path));
        return 0;
    }

    /// <summary>Recognition's cost per phrase with and without the classifier, and its training, on Futurama's size: 61,589
    /// phrases, three characters (two of them one actor's, close in fingerprint, so many phrases are doubtful), 60 answers
    /// each and 60 «No es de la lista».</summary>
    static object Synthetic()
    {
        const int Phrases = 61_589;
        var voices = new[] { "a", "b", "c" };
        var ids = voices.ToDictionary(v => v, _ => Guid.NewGuid());
        var random = new Random(7);
        float[] Style(string voice)
        {
            var style = new float[VoiceStyle.Count];
            for (var i = 0; i < style.Length; i++) style[i] = (float)(random.NextDouble() * 2 - 1 + (i == 0 ? Array.IndexOf(voices, voice) * 3 : 0));
            return style;
        }
        var shared = VoiceTests.FakePreparer.Voice("actor", 1, 0);
        float[] Fingerprint(string voice, int seed)
        {
            if (voice == "c" || voice.StartsWith("other", StringComparison.Ordinal)) return VoiceTests.FakePreparer.Voice(voice, seed, 0.9);
            var own = VoiceTests.FakePreparer.Voice(voice, seed, 2.2);
            var v = new float[own.Length];
            for (var i = 0; i < v.Length; i++) v[i] = shared[i] + 0.45f * own[i];
            return VoiceMath.Normalize(v);
        }
        var labels = new List<ClassifierSample>();
        var refs = voices.ToDictionary(v => v, _ => new List<float[]>());
        var groups = Enumerable.Range(0, 20).Select(_ => Guid.NewGuid()).ToList();
        var others = new List<float[]>();
        for (var k = 0; k < 60; k++)
        {
            foreach (var v in voices)
            {
                var vector = Fingerprint(v, 1000 + k);
                refs[v].Add(vector);
                labels.Add(new ClassifierSample(vector, Style(v), ids[v], groups[k % 20]));
            }
            var other = Fingerprint("other" + k % 7, 2000 + k);
            others.Add(other);
            var strangerStyle = Style("c");
            strangerStyle[0] = -3;
            labels.Add(new ClassifierSample(other, strangerStyle, null, groups[k % 20]));
        }
        var models = voices.ToDictionary(v => ids[v], v => new VoiceModel(ids[v], refs[v], AutoStrictness.Minimum(refs[v], others, 0.35), 0.10));
        var phrases = Enumerable.Range(0, Phrases).Select(i =>
        {
            var v = voices[i % 3];
            return (Vector: Fingerprint(v, 10_000 + i), Style: Style(v));
        }).ToList();
        var train = Stopwatch.StartNew();
        var classifier = VoiceClassifier.Train(labels, ids.Values.Order().ToList());
        var trainMs = train.Elapsed.TotalMilliseconds;
        // Again, once the code is compiled (the first includes the JIT).
        train.Restart();
        VoiceClassifier.Train(labels, ids.Values.Order().ToList());
        var trainWarmMs = train.Elapsed.TotalMilliseconds;
        var usable = models.Values.ToList();
        double MatchOnly()
        {
            var watch = Stopwatch.StartNew();
            foreach (var p in phrases) VoiceMatcher.Match(p.Vector, usable, others);
            return watch.Elapsed.TotalMilliseconds;
        }
        int flips = 0;
        double WithClassifier()
        {
            flips = 0;
            var watch = Stopwatch.StartNew();
            foreach (var p in phrases)
            {
                var match = VoiceMatcher.Match(p.Vector, usable, others);
                var combined = match.BestId is { } best ? VoiceClassifier.Combine(match, models[best], p.Vector, p.Style, classifier) : match;
                if (combined.VoiceId != match.VoiceId) flips++;
            }
            return watch.Elapsed.TotalMilliseconds;
        }
        MatchOnly();
        WithClassifier();
        var matchMs = Enumerable.Range(0, 3).Select(_ => MatchOnly()).Order().ElementAt(1);
        var combinedMs = Enumerable.Range(0, 3).Select(_ => WithClassifier()).Order().ElementAt(1);
        var doubtful = phrases.Count(p => VoiceMatcher.Match(p.Vector, usable, others) is { VoiceId: null, BestId: { } b } m && VoiceMatcher.Doubtful(m, models[b]));
        return new
        {
            phrases = Phrases, answers = labels.Count, classifierActive = classifier is not null, threshold = classifier?.Threshold,
            trainMs = Math.Round(trainMs, 1), trainWarmMs = Math.Round(trainWarmMs, 1), matchMs = Math.Round(matchMs, 1), matchAndClassifierMs = Math.Round(combinedMs, 1), doubtful, flips,
        };
    }
}
