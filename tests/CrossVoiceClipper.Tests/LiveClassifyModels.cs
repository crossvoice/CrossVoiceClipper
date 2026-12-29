using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Tests;

/// <summary>Live measurement, never part of the normal run: how well each language model classifies with Clipper's
/// own classifier (the instructions, batches of 5, the explicit «none» and the verification pass of
/// <see cref="LlmClipClassifier"/>) against the Game communication template's English texts. The data is S5's
/// (reports/S5-MEASUREMENT-20261119.md): the 180 labeled fixture clips, as their cached transcripts, and the 280
/// unlabeled utterances of the five fixture excerpts, each with the utterances before and after it as context.
/// Each model runs alone on the chosen card through the real llama-server, one after another.
/// A clip is one unit and an utterance is one unit; the product's own splitting into sentences is not applied.</summary>
static class LiveClassifyModels
{
    static readonly string[] Excerpts = ["futurama-s01e01", "rickmorty-s01e01", "neenoh-stream", "squireboy-battlecries", "tarkov-scav"];

    sealed record Item(string Id, string Text, string? Expected, string? FixtureCategory, string? Character, string? Language, string? Excerpt);

    public static async Task<int> RunAsync(string serverExe, string card, string fixtures, string clipTranscripts, string excerptTranscripts,
        string evidence, IReadOnlyList<string> models)
    {
        Directory.CreateDirectory(evidence);
        var template = BuiltInTemplates.All.Single(t => t.Id == BuiltInTemplates.GameCommunication);
        var offered = template.Categories.Where(c => c.Kind is CategoryKinds.Speech or CategoryKinds.SpeechOrSound).ToList();
        var builtIn = offered.Select(c => new ClassifyCategory(c.Id, ExtractionRules.ClassificationText(c)!)).ToList();
        var categories = builtIn;
        var ids = categories.Select(c => c.Id).ToHashSet();

        // The fixture clips: the cached transcript, or the fixture's own text when nothing was transcribed (as S5).
        var manifest = JsonNode.Parse(File.ReadAllText(fixtures + "/manifest.json"))!;
        var transcripts = JsonNode.Parse(File.ReadAllText(clipTranscripts))!;
        var clips = new List<Item>();
        foreach (var clip in manifest["clips"]!.AsArray())
        {
            var id = (string)clip!["id"]!;
            var text = ((string?)transcripts[id]?["text"])?.Trim();
            if (string.IsNullOrEmpty(text)) text = (string)clip["text"]!;
            var category = (string?)clip["category"];
            clips.Add(new Item($"c{clips.Count}", text, category is not null && ids.Contains(category) ? category : null, category,
                (string?)clip["character"], (string?)transcripts[id]?["language"], null));
        }
        var excerpts = new List<List<Item>>();
        var s4 = JsonNode.Parse(File.ReadAllText(excerptTranscripts))!;
        var count = 0;
        foreach (var name in Excerpts)
            excerpts.Add([.. s4[name]!["utterances"]!.AsArray().Select(u => new Item($"e{count++}", ((string)u!["text"]!).Trim(), null, null, null, null, name))]);

        static ClassifyUnit Unit(Item item, string? previous, string? next) =>
            new(item.Id, item.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), previous, next);

        var summary = new Dictionary<string, object?>
        {
            ["card"] = card,
            ["server"] = serverExe,
            ["categories"] = categories.Select(c => c.Id).ToList(),
            ["clips"] = clips.Count,
            ["clips_expected_category"] = clips.Count(c => c.Expected is not null),
            ["excerpt_utterances"] = count,
        };
        var results = new List<object>();
        var ok = true;
        // S9 (D130): «format=words|sentences», «tolerate=on|off» and «context=N» before a model set how the models after
        // them are run, so one call compares the classifier's variants.
        var format = ClassifyLineFormat.NumberedWords;
        var tolerate = false;
        var context = 4096;
        // «extra=a,b,c» adds llama-server arguments for the models after it («extra=» clears them): measuring expert offload.
        string[] extra = [];
        // «together=N» asks N batches at the same time for the models after it, as the product does with the context for it.
        var together = 1;
        // M1: «fit=MiB» loads the models after it as Clipper does when they do not fit whole on the card («fit=» back to whole).
        long? fitMargin = null;
        // M6.1: «template=file.json» gives the models after it that file's texts for the same categories («template=» back to the
        // built-in template). The file is a template's stored content, a list of categories, with every id of the built-in one.
        string? templateFile = null;
        foreach (var model in models)
        {
            if (model.StartsWith("template=", StringComparison.Ordinal))
            {
                templateFile = model.Length > 9 ? model[9..] : null;
                categories = templateFile is null ? builtIn : ReadTexts(templateFile, builtIn);
                continue;
            }
            if (model.StartsWith("together=", StringComparison.Ordinal)) { together = int.Parse(model[9..], System.Globalization.CultureInfo.InvariantCulture); continue; }
            if (model.StartsWith("fit=", StringComparison.Ordinal))
            {
                fitMargin = model.Length > 4 ? long.Parse(model[4..], System.Globalization.CultureInfo.InvariantCulture) * 1024 * 1024 : null;
                continue;
            }
            if (model.StartsWith("format=", StringComparison.Ordinal)) { format = model[7..] == "sentences" ? ClassifyLineFormat.Sentences : ClassifyLineFormat.NumberedWords; continue; }
            if (model.StartsWith("tolerate=", StringComparison.Ordinal)) { tolerate = model[9..] == "on"; continue; }
            if (model.StartsWith("context=", StringComparison.Ordinal)) { context = int.Parse(model[8..], System.Globalization.CultureInfo.InvariantCulture); continue; }
            if (model.StartsWith("extra=", StringComparison.Ordinal)) { extra = model[6..].Split(',', StringSplitOptions.RemoveEmptyEntries); continue; }
            var variant = $"{(format == ClassifyLineFormat.Sentences ? "sentences" : "words")}{(tolerate ? "-tolerant" : "")}-ctx{context}"
                + (extra.Length > 0 ? "-x" + string.Concat(string.Join('_', extra).Select(ch => char.IsLetterOrDigit(ch) || ch is '_' or '-' ? ch : '-')) : "")
                + (fitMargin is long marginBytes ? $"-fit{marginBytes / (1024 * 1024)}" : "")
                + (together > 1 ? $"-together{together}" : "")
                + (templateFile is null ? "" : "-t." + Path.GetFileNameWithoutExtension(templateFile));
            var name = Path.GetFileNameWithoutExtension(model) + "." + variant;
            var folder = Path.Combine(evidence, name);
            Directory.CreateDirectory(folder);
            var result = new Dictionary<string, object?> { ["model"] = Path.GetFileName(model), ["variant"] = variant, ["extra"] = extra, ["template"] = templateFile ?? template.Id };
            try
            {
                var launcher = new LlamaServerLauncher(() => new ChosenCard(card, 0)) { ExtraArguments = extra };
                var watch = Stopwatch.StartNew();
                await using var server = await launcher.StartAsync(serverExe, model, context, fitMargin, Path.Combine(folder, "llama-server.log"), CancellationToken.None);
                result["load_seconds"] = Math.Round(watch.Elapsed.TotalSeconds, 1);
                result["gpu_memory_bytes"] = ProcessGpuMemory.Read(server.ProcessId);
                var retried = 0;
                var classifier = new LlmClipClassifier(_ => Task.FromResult((server.BaseAddress, server.ApiKey)), _ => Interlocked.Increment(ref retried),
                    new LlmTurn { Together = together })
                {
                    Format = format,
                    ExclusiveEndTolerated = tolerate,
                };
                var firstReasons = new Dictionary<string, string>();
                var checkReasons = new Dictionary<string, string>();
                var errors = new List<string>();
                void Responded(ClassifierResponse response)
                {
                    if (response.Error is { } error) errors.Add($"{response.Phase} {response.Batch}/{response.Batches} attempt {response.Attempt}: {error}");
                    foreach (var a in response.Answers)
                        (response.Phase == ClassifierPhase.Classify ? firstReasons : checkReasons)[a.UnitId] = a.Reason;
                }
                watch.Restart();
                var matches = new Dictionary<string, ClassifyMatch>();
                foreach (var m in await classifier.ClassifyAsync([.. clips.Select(c => Unit(c, null, null))], categories, _ => { }, Responded, CancellationToken.None))
                    matches[m.UnitId] = m;
                var clipSeconds = watch.Elapsed.TotalSeconds;
                foreach (var excerpt in excerpts)
                {
                    var units = excerpt.Select((u, i) => Unit(u, i > 0 ? excerpt[i - 1].Text : null, i + 1 < excerpt.Count ? excerpt[i + 1].Text : null)).ToList();
                    foreach (var m in await classifier.ClassifyAsync(units, categories, _ => { }, Responded, CancellationToken.None))
                        matches[m.UnitId] = m;
                }
                result["classify_seconds"] = Math.Round(watch.Elapsed.TotalSeconds, 1);
                result["clips_seconds"] = Math.Round(clipSeconds, 1);
                result["answers_asked_again"] = retried;
                result["asked_again_because"] = errors;
                result["gpu_memory_bytes_after"] = ProcessGpuMemory.Read(server.ProcessId);
                // The server's system memory: its peak working set and its private (committed) bytes.
                using (var process = Process.GetProcessById(server.ProcessId))
                {
                    result["ram_peak_working_set_bytes"] = process.PeakWorkingSet64;
                    result["ram_private_bytes"] = process.PrivateMemorySize64;
                }
                result["score"] = Score(clips, excerpts.SelectMany(e => e).ToList(), matches);
                var rows = clips.Concat(excerpts.SelectMany(e => e)).Select(i =>
                {
                    var m = matches.GetValueOrDefault(i.Id);
                    return new
                    {
                        i.Id, i.Excerpt, i.Character, i.Language, i.FixtureCategory, i.Expected, i.Text,
                        category = m?.CategoryId, verified = m?.Verified ?? false, failed = m?.Failed ?? true,
                        words = m is null ? null : $"{m.FirstWord}..{m.LastWord}",
                        reason = firstReasons.GetValueOrDefault(i.Id), check = checkReasons.GetValueOrDefault(i.Id),
                    };
                }).ToList();
                await File.WriteAllTextAsync(Path.Combine(folder, "answers.json"), JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception ex)
            {
                result["error"] = ex.ToString();
                ok = false;
            }
            results.Add(result);
            Console.WriteLine(JsonSerializer.Serialize(result));
        }
        summary["models"] = results;
        var json = JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(Path.Combine(evidence, "classify-models.json"), json);
        Console.WriteLine(json);
        return ok ? 0 : 1;
    }

    /// <summary>The same categories with the texts of a template's stored content; one that is missing or has no text is an error,
    /// since the labels name the built-in template's categories.</summary>
    static List<ClassifyCategory> ReadTexts(string file, IReadOnlyList<ClassifyCategory> categories)
    {
        var read = ContentJson.Read(File.ReadAllText(file)).ToDictionary(c => c.Id);
        return [.. categories.Select(c => new ClassifyCategory(c.Id, (read.TryGetValue(c.Id, out var other) ? ExtractionRules.ClassificationText(other) : null)
            ?? throw new InvalidOperationException($"{file}: no text for «{c.Id}»")))];
    }

    /// <summary>A verified category is published straight away; a category the check rejects goes to review with it
    /// (S5's proposal 1), so «right, in review» is not lost.</summary>
    static object Score(IReadOnlyList<Item> clips, IReadOnlyList<Item> excerpts, IReadOnlyDictionary<string, ClassifyMatch> matches)
    {
        ClassifyMatch? M(Item i) => matches.GetValueOrDefault(i.Id);
        var positives = clips.Where(c => c.Expected is not null).ToList();
        var nulls = clips.Where(c => c.Expected is null).ToList();
        bool Published(Item i) => M(i) is { Verified: true, Failed: false, CategoryId: not null };
        bool Review(Item i) => M(i) is { Verified: false, Failed: false, CategoryId: not null };
        return new
        {
            positives = new
            {
                n = positives.Count,
                published_right = positives.Count(i => Published(i) && M(i)!.CategoryId == i.Expected),
                published_wrong = positives.Count(i => Published(i) && M(i)!.CategoryId != i.Expected),
                review_right = positives.Count(i => Review(i) && M(i)!.CategoryId == i.Expected),
                review_wrong = positives.Count(i => Review(i) && M(i)!.CategoryId != i.Expected),
                none = positives.Count(i => M(i) is { Failed: false, CategoryId: null }),
                failed = positives.Count(i => M(i) is null or { Failed: true }),
            },
            expected_none = new
            {
                n = nulls.Count,
                kept_none = nulls.Count(i => M(i) is { Failed: false, CategoryId: null }),
                published = nulls.Count(Published),
                review = nulls.Count(Review),
            },
            excerpts = new
            {
                n = excerpts.Count,
                published = excerpts.Count(Published),
                review = excerpts.Count(Review),
                failed = excerpts.Count(i => M(i) is null or { Failed: true }),
                published_by_category = excerpts.Where(Published).GroupBy(i => M(i)!.CategoryId!).OrderByDescending(g => g.Count()).ToDictionary(g => g.Key, g => g.Count()),
            },
            per_category = positives.GroupBy(i => i.Expected!).OrderBy(g => g.Key).ToDictionary(g => g.Key,
                g => new { n = g.Count(), published_right = g.Count(i => Published(i) && M(i)!.CategoryId == i.Expected), first_pass_right = g.Count(i => M(i)?.CategoryId == i.Expected) }),
            by_language = positives.GroupBy(i => i.Language ?? "?").OrderBy(g => g.Key).ToDictionary(g => g.Key,
                g => new { n = g.Count(), published_right = g.Count(i => Published(i) && M(i)!.CategoryId == i.Expected) }),
            wrong = positives.Where(i => M(i)?.CategoryId is { } c && c != i.Expected).GroupBy(i => $"{i.Expected}->{M(i)!.CategoryId}{(Published(i) ? " (published)" : "")}")
                .OrderByDescending(g => g.Count()).Take(15).ToDictionary(g => g.Key, g => g.Count()),
        };
    }
}
