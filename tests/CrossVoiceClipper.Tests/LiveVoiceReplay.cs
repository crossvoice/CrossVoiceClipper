using System.Globalization;
using System.Text;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>Research check on a copy of a real project, never part of the normal run (2026-12-12, «why doubts grew on n2.24»):
/// <c>--live-voice-replay work project evidence [store]</c>. Reads <c>work/Biblioteca/project</c> (a copied database; nothing is
/// written to it) and replays its answers in the order they were given, ten at a time: after each batch, recognition as the
/// Engine builds it (references, automatic strictness, «No es de la lista» in the lead) without the classifier and with D234's,
/// and with the classifier variants of <see cref="ReplayClassifier"/>. Then every answer held out by its file for each variant.
/// With <c>store</c>, an Engine opens a further copy of the database and its recognition is compared with the replay's last
/// batch. Writes <c>evidence/replay.json</c> and <c>evidence/curve.tsv</c>.</summary>
static partial class LiveVoiceReplay
{
    const double DefaultMin = 0.35;
    const double DefaultMargin = 0.10;
    const int Batch = 10;

    sealed record Variant(string Name, ReplayClassifier.Options? Options, bool Product = false);

    static readonly Variant[] Variants =
    [
        new("preD234", null),
        new("n224", null, Product: true),
        new("copy", new()),
        new("noneWithoutOtherWithVoice", new(NoneOnlyWithoutVoice: true)),
        new("fixed80", new(FixedThreshold: 0.80)),
        new("fixed90", new(FixedThreshold: 0.90)),
        new("charsOnly", new(IncludeNone: false)),
        new("charsOnlyFixed80", new(IncludeNone: false, FixedThreshold: 0.80)),
        new("charsOnlyFixed90", new(IncludeNone: false, FixedThreshold: 0.90)),
    ];

    sealed class Trained
    {
        public VoiceClassifier? Product;
        public ReplayClassifier? Replay;
        public double? Threshold => Product is not null ? Product.Threshold : Replay is { } r ? r.Threshold : null;
        public string Thresholds => Replay is { } r ? string.Join("/", r.Thresholds.Select(t => double.IsNaN(t) ? "-" : t.ToString("0.00", CultureInfo.InvariantCulture))) : Product is { } p ? p.Threshold.ToString("0.00", CultureInfo.InvariantCulture) : "";
        public VoiceMatch Combine(VoiceMatch m, VoiceModel? likeliest, float[] vector, float[]? style) =>
            Product is not null ? VoiceClassifier.Combine(m, likeliest, vector, style, Product)
            : ReplayClassifier.Combine(m, likeliest, vector, style, Replay);
    }

    static Trained Train(Variant variant, IReadOnlyList<LabelRecord> labels, IReadOnlyList<VoiceModel> usable, bool othersWithVoice = true)
    {
        var trained = new Trained();
        if (variant.Options is null && !variant.Product) return trained;
        var answered = labels.Where(l => l.Vector is not null && l.Style is not null && l.Kind is PhraseLabelKind.Voice or PhraseLabelKind.Noisy or PhraseLabelKind.Other
            && (l.Kind == PhraseLabelKind.Other || l.VoiceId is not null)
            && (othersWithVoice || !(l.Kind == PhraseLabelKind.Other && l.VoiceId is not null))).ToList();
        var characters = usable.Select(m => m.Id).Order().ToList();
        if (variant.Product)
        {
            // ClipperEngine.ClassifierFor's own gate, then the product's class.
            var samples = answered.Select(l => new ClassifierSample(l.Vector!, l.Style!, l.Kind == PhraseLabelKind.Other ? null : l.VoiceId, l.ItemId)).ToList();
            if (usable.Count >= 2 && samples.Count(s => s.Voice is null) >= VoiceClassifier.MinAnswers) trained.Product = VoiceClassifier.Train(samples, characters);
            return trained;
        }
        var replay = answered.Select(l => new ReplayClassifier.Sample(l.Vector!, l.Style!, l.Kind == PhraseLabelKind.Other ? null : l.VoiceId, l.ItemId,
            l.Kind == PhraseLabelKind.Other && l.VoiceId is not null)).ToList();
        if (usable.Count >= 2) trained.Replay = ReplayClassifier.Train(replay, characters, variant.Options!);
        return trained;
    }

    sealed record Models(Dictionary<Guid, VoiceModel> All, List<VoiceModel> Usable, List<float[]> Others, Dictionary<Guid, double> Min);

    static Models Build(IReadOnlyList<VoiceRecord> voices, IReadOnlyList<LabelRecord> labels, bool othersWithVoice = true)
    {
        var others = labels.Where(l => l.Kind == PhraseLabelKind.Other && l.Vector is not null && (othersWithVoice || l.VoiceId is null)).Select(l => l.Vector!).ToList();
        var min = new Dictionary<Guid, double>();
        var all = voices.ToDictionary(v => v.Id, v =>
        {
            var refs = (IReadOnlyList<float[]>)labels.Where(l => l.Kind == PhraseLabelKind.Voice && l.VoiceId == v.Id && l.Vector is not null).Select(l => l.Vector!).ToList();
            var m = v.MinSimilarity ?? AutoStrictness.Minimum(refs, others, DefaultMin);
            min[v.Id] = m;
            return new VoiceModel(v.Id, refs, m, v.MinSimilarity is null ? DefaultMargin : v.Margin ?? DefaultMargin);
        });
        return new Models(all, all.Values.Where(m => m.References.Count >= VoiceRules.MinReferences).ToList(), others, min);
    }

    public static async Task<int> RunAsync(string work, string projectName, string evidence, string? store)
    {
        work = Path.GetFullPath(work);
        var folder = Path.Combine(work, "Biblioteca", projectName);
        Directory.CreateDirectory(evidence);
        var data = ProjectStore.ReadVoices(folder);
        var sources = ProjectStore.ReadSources(folder);
        var prepared = data.Preparations.Where(p => p.State == PreparationState.Prepared).Select(p => p.ItemId).ToHashSet();
        var current = sources.Items.Where(i => i.State == SourceItemState.Ready && !i.Excluded && prepared.Contains(i.Id)).Select(i => i.Id).ToHashSet();
        var phrases = data.Phrases.Where(p => current.Contains(p.ItemId)).ToList();
        var labels = data.Labels.OrderBy(l => l.LabeledUtc).ToList();
        var names = data.Voices.ToDictionary(v => v.Id, v => v.Name);
        // n2.24 opened the project at its schema 11 migration: answers given before it were given on n2.22.
        var migrated = ReadSchema11(folder);
        var beforeN224 = labels.Count(l => l.LabeledUtc < migrated);
        Console.WriteLine($"{phrases.Count} phrases in {current.Count} files, {labels.Count} answers ({beforeN224} before n2.24 at {migrated:O})");

        var cuts = new SortedSet<int>(Enumerable.Range(1, labels.Count / Batch).Select(k => k * Batch)) { labels.Count, beforeN224 };
        var rows = new List<Dictionary<string, object?>>();
        var tsv = new StringBuilder();
        Dictionary<string, VoiceMatch>? lastProduct = null;
        foreach (var cut in cuts)
        {
            var prefix = labels.Take(cut).ToList();
            var row = Step(prefix, data, phrases, names, out var productMatches);
            row["answers"] = cut;
            row["lastAnswerUtc"] = prefix[^1].LabeledUtc.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            row["onN224"] = cut > beforeN224;
            rows.Add(row);
            lastProduct = productMatches;
            Console.WriteLine($"{cut,4} {row["summary"]}");
        }
        // The curve as a table.
        var columns = new List<string> { "answers", "lastAnswerUtc", "onN224" };
        columns.AddRange(rows[0].Keys.Where(k => k is not ("answers" or "lastAnswerUtc" or "onN224" or "summary" or "decomposition")));
        tsv.AppendLine(string.Join('\t', columns));
        foreach (var r in rows) tsv.AppendLine(string.Join('\t', columns.Select(c => Convert.ToString(r.GetValueOrDefault(c), CultureInfo.InvariantCulture))));
        File.WriteAllText(Path.Combine(evidence, "curve.tsv"), tsv.ToString());

        var result = new Dictionary<string, object?>
        {
            ["phrases"] = phrases.Count, ["withFingerprint"] = phrases.Count(p => p.Vector is not null), ["files"] = current.Count,
            ["answers"] = labels.Count, ["answersBeforeN224"] = beforeN224, ["n224OpenedUtc"] = migrated,
            ["curve"] = rows,
            ["otherLabels"] = OtherLabels(labels, data, names),
            ["heldOutBeforeN224"] = HeldOut(labels.Take(beforeN224).ToList(), data.Voices, names, true),
            ["heldOutNow"] = HeldOut(labels, data.Voices, names, true),
            ["heldOutNowOthersNoVoice"] = HeldOut(labels, data.Voices, names, false),
            ["innerCvBeforeN224"] = InnerCv(labels.Take(beforeN224).ToList(), data.Voices),
            ["innerCvNow"] = InnerCv(labels, data.Voices),
        };
        if (store is not null && lastProduct is not null) result["engineCheck"] = await EngineCheck(store, work, projectName, lastProduct);
        File.WriteAllText(Path.Combine(evidence, "replay.json"), JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("written " + Path.Combine(evidence, "replay.json"));
        return 0;
    }

    /// <summary><c>--live-voice-replay-export work project out.tsv</c>: with every answer, the phrases C′ (characters only, fixed 0.80)
    /// makes sure that A + B (a suggestion's «No» left out everywhere, fixed 0.80) leaves doubtful, for listening.</summary>
    /// <summary><c>--live-voice-replay-export-ab work project out.tsv</c>: with every answer, the phrases A + B (a suggestion's «No» left
    /// out everywhere, fixed 0.80) makes sure that the product's rule (n2.24) leaves doubtful or undecided. Same columns as
    /// <see cref="Export"/>: «c_» is A + B's character and probability, «ab_doubtful_for» is n2.24's state.</summary>
    public static int ExportAb(string work, string projectName, string output)
    {
        var folder = Path.Combine(Path.GetFullPath(work), "Biblioteca", projectName);
        var data = ProjectStore.ReadVoices(folder);
        var sources = ProjectStore.ReadSources(folder);
        var prepared = data.Preparations.Where(p => p.State == PreparationState.Prepared).Select(p => p.ItemId).ToHashSet();
        var current = sources.Items.Where(i => i.State == SourceItemState.Ready && !i.Excluded && prepared.Contains(i.Id)).Select(i => i.Id).ToHashSet();
        var labels = data.Labels.OrderBy(l => l.LabeledUtc).ToList();
        var labeled = labels.Select(l => l.PhraseId).ToHashSet();
        var names = data.Voices.ToDictionary(v => v.Id, v => v.Name);
        var withOthers = Build(data.Voices, labels, true);
        var withoutOthers = Build(data.Voices, labels, false);
        var product = Train(Variants.Single(v => v.Name == "n224"), labels, withOthers.Usable, true);
        var ab = Train(Variants.Single(v => v.Name == "fixed80"), labels, withoutOthers.Usable, false).Replay!;
        Console.WriteLine($"n2.24 threshold {product.Threshold}, A + B {ab.Threshold}");
        var text = new StringBuilder("phrase\titem\tstart_ms\tend_ms\tc_character\tc_probability\tab_doubtful_for\tbest_similarity\tlead\tvia\ttext\n");
        int count = 0;
        foreach (var p in data.Phrases)
        {
            if (!current.Contains(p.ItemId) || labeled.Contains(p.Id) || p.Vector is null) continue;
            var m1 = VoiceMatcher.Match(p.Vector, withOthers.Usable, withOthers.Others);
            var now = m1.BestId is { } b1 ? product.Combine(m1, withOthers.All[b1], p.Vector, p.Style) : m1;
            if (now.VoiceId is not null) continue;
            var m2 = VoiceMatcher.Match(p.Vector, withoutOthers.Usable, withoutOthers.Others);
            var abMatch = m2.BestId is { } b2 ? ReplayClassifier.Combine(m2, withoutOthers.All[b2], p.Vector, p.Style, ab) : m2;
            if (abMatch.VoiceId is not { } abVoice) continue;
            var state = now.BestId is { } nb && VoiceMatcher.Doubtful(now, withOthers.All[nb]) ? $"doubtful for {names[nb]}" : "undecided";
            var prob = p.Style is null ? double.NaN : ab.Top(p.Vector, p.Style).P;
            count++;
            text.Append(CultureInfo.InvariantCulture, $"{p.Id}\t{p.ItemId}\t{p.StartMs}\t{p.EndMs}\t{names[abVoice]}\t{prob:0.000}\t{state}\t{m1.BestScore:0.000}\t{m1.Lead:0.000}\t{(m2.VoiceId is not null ? "recognition" : "classifier")}\t{p.Text.Replace('\t', ' ').Replace('\n', ' ')}\n");
        }
        File.WriteAllText(output, text.ToString());
        Console.WriteLine($"{count} phrases A + B makes sure and n2.24 leaves doubtful or undecided -> {output}");
        return 0;
    }

    public static int Export(string work, string projectName, string output)
    {
        var folder = Path.Combine(Path.GetFullPath(work), "Biblioteca", projectName);
        var data = ProjectStore.ReadVoices(folder);
        var sources = ProjectStore.ReadSources(folder);
        var prepared = data.Preparations.Where(p => p.State == PreparationState.Prepared).Select(p => p.ItemId).ToHashSet();
        var current = sources.Items.Where(i => i.State == SourceItemState.Ready && !i.Excluded && prepared.Contains(i.Id)).Select(i => i.Id).ToHashSet();
        var labels = data.Labels.OrderBy(l => l.LabeledUtc).ToList();
        var labeled = labels.Select(l => l.PhraseId).ToHashSet();
        var names = data.Voices.ToDictionary(v => v.Id, v => v.Name);
        var withOthers = Build(data.Voices, labels, true);
        var withoutOthers = Build(data.Voices, labels, false);
        var c = Train(Variants.Single(v => v.Name == "charsOnlyFixed80"), labels, withOthers.Usable, true).Replay!;
        var ab = Train(Variants.Single(v => v.Name == "fixed80"), labels, withoutOthers.Usable, false).Replay!;
        var text = new StringBuilder("phrase\titem\tstart_ms\tend_ms\tc_character\tc_probability\tab_doubtful_for\tbest_similarity\tlead\ttext\n");
        int count = 0;
        foreach (var p in data.Phrases)
        {
            if (!current.Contains(p.ItemId) || labeled.Contains(p.Id) || p.Vector is null) continue;
            var m1 = VoiceMatcher.Match(p.Vector, withOthers.Usable, withOthers.Others);
            var cMatch = m1.BestId is { } b1 ? ReplayClassifier.Combine(m1, withOthers.All[b1], p.Vector, p.Style, c) : m1;
            if (cMatch.VoiceId is not { } cVoice || m1.VoiceId is not null) continue;
            var m2 = VoiceMatcher.Match(p.Vector, withoutOthers.Usable, withoutOthers.Others);
            var abMatch = m2.BestId is { } b2 ? ReplayClassifier.Combine(m2, withoutOthers.All[b2], p.Vector, p.Style, ab) : m2;
            if (abMatch.VoiceId is not null || abMatch.BestId is not { } abBest || !VoiceMatcher.Doubtful(abMatch, withoutOthers.All[abBest])) continue;
            var (_, prob) = c.Top(p.Vector, p.Style!);
            count++;
            text.Append(CultureInfo.InvariantCulture, $"{p.Id}\t{p.ItemId}\t{p.StartMs}\t{p.EndMs}\t{names[cVoice]}\t{prob:0.000}\t{names[abBest]}\t{m1.BestScore:0.000}\t{m1.Lead:0.000}\t{p.Text.Replace('\t', ' ').Replace('\n', ' ')}\n");
        }
        File.WriteAllText(output, text.ToString());
        Console.WriteLine($"{count} phrases C′ makes sure and A + B leaves doubtful -> {output}");
        return 0;
    }

    static DateTimeOffset ReadSchema11(string folder)
    {
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={ProjectStore.DatabasePath(folder)};Mode=ReadOnly");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT applied_utc FROM schema_migrations WHERE version = 11;";
        try { return DateTimeOffset.Parse((string)command.ExecuteScalar()!, CultureInfo.InvariantCulture); }
        catch (Exception ex) when (ex is Microsoft.Data.Sqlite.SqliteException or InvalidCastException or NullReferenceException) { return DateTimeOffset.MaxValue; }
    }

    /// <summary>One batch: the Voices page's counts for every variant, the thresholds, and why the pre-D234 rule leaves phrases doubtful.</summary>
    static Dictionary<string, object?> Step(List<LabelRecord> prefix, ProjectVoicesData data, List<PhraseRecord> phrases, Dictionary<Guid, string> names,
        out Dictionary<string, VoiceMatch> productMatches)
    {
        var row = new Dictionary<string, object?>();
        var labeled = prefix.ToDictionary(l => l.PhraseId);
        var phraseIds = phrases.Select(p => p.Id).ToHashSet();
        var summary = new StringBuilder();
        productMatches = [];
        foreach (var withVoice in new[] { true, false })
        {
            var models = Build(data.Voices, prefix, withVoice);
            var tag = withVoice ? "" : "|othersNoVoice";
            if (withVoice)
            {
                row["others"] = models.Others.Count;
                foreach (var v in data.Voices)
                {
                    row[$"refs.{names[v.Id]}"] = models.All[v.Id].References.Count;
                    row[$"min.{names[v.Id]}"] = Math.Round(models.Min[v.Id], 2);
                }
            }
            else foreach (var v in data.Voices) row[$"min.{names[v.Id]}{tag}"] = Math.Round(models.Min[v.Id], 2);
            var baseMatches = new Dictionary<string, VoiceMatch>();
            foreach (var p in phrases)
                if (!labeled.ContainsKey(p.Id) && p.Vector is not null) baseMatches[p.Id] = VoiceMatcher.Match(p.Vector, models.Usable, models.Others);
            if (withVoice) row["decomposition"] = Decompose(baseMatches, phrases, models, names);
            foreach (var variant in Variants)
            {
                var trained = Train(variant, prefix, models.Usable, withVoice);
                var key = variant.Name + tag;
                row[$"thr.{key}"] = variant.Options is not null || variant.Product ? (trained.Product is null && trained.Replay is null ? "off" : trained.Thresholds) : null;
                var matches = new Dictionary<string, VoiceMatch>(baseMatches.Count);
                foreach (var p in phrases)
                    if (baseMatches.TryGetValue(p.Id, out var m))
                        matches[p.Id] = m.BestId is { } best ? trained.Combine(m, models.All.GetValueOrDefault(best), p.Vector!, p.Style) : m;
                if (variant.Product && withVoice) productMatches = matches;
                foreach (var v in data.Voices)
                {
                    var model = models.All[v.Id];
                    int sure = 0, doubtful = 0;
                    if (model.References.Count >= VoiceRules.MinReferences)
                        foreach (var m in matches.Values)
                        {
                            if (m.VoiceId == v.Id) sure++;
                            else if (VoiceMatcher.Doubtful(m, model)) doubtful++;
                        }
                    var labels = prefix.Count(l => l.Kind is PhraseLabelKind.Voice or PhraseLabelKind.Noisy && l.VoiceId == v.Id && phraseIds.Contains(l.PhraseId));
                    row[$"sure.{names[v.Id]}.{key}"] = sure;
                    row[$"doubt.{names[v.Id]}.{key}"] = doubtful;
                    row[$"decides.{names[v.Id]}.{key}"] = sure + doubtful == 0 ? null : Math.Round(sure / (double)(sure + doubtful), 3);
                    row[$"phrases.{names[v.Id]}.{key}"] = sure + labels;
                }
                if (withVoice && variant.Name is "preD234" or "n224" or "charsOnly")
                    summary.Append(variant.Name).Append(": ").Append(string.Join(", ", data.Voices.Select(v =>
                        $"{names[v.Id]} {row[$"sure.{names[v.Id]}.{key}"]}/{row[$"doubt.{names[v.Id]}.{key}"]} ({row[$"decides.{names[v.Id]}.{key}"]})")))
                        .Append(" thr ").Append(row[$"thr.{key}"]).Append(" | ");
            }
        }
        row["summary"] = summary.ToString();
        return row;
    }

    /// <summary>Why the pre-D234 rule leaves a character's likeliest phrases doubtful: under its minimum, or over it but without the
    /// lead, held back by the other character or by a «No es de la lista» answer.</summary>
    static Dictionary<string, object> Decompose(Dictionary<string, VoiceMatch> matches, List<PhraseRecord> phrases, Models models, Dictionary<Guid, string> names)
    {
        var byId = phrases.ToDictionary(p => p.Id);
        var result = new Dictionary<string, object>();
        foreach (var model in models.Usable)
        {
            int below = 0, leadCharacter = 0, leadOthers = 0;
            foreach (var (id, m) in matches)
            {
                if (!VoiceMatcher.Doubtful(m, model)) continue;
                if (m.BestScore < model.MinSimilarity - 1e-9)
                {
                    below++;
                    continue;
                }
                var v = byId[id].Vector!;
                var character = models.Usable.Where(u => u.Id != model.Id).Select(u => VoiceMath.Score(v, u.References, VoiceRules.Scoring, u.Centroid)).DefaultIfEmpty(double.NegativeInfinity).Max();
                var others = models.Others.Count > 0 ? VoiceMath.Score(v, models.Others, VoiceScoring.Max) : double.NegativeInfinity;
                if (others >= character) leadOthers++;
                else leadCharacter++;
            }
            result[names[model.Id]] = new { belowMinimum = below, leadHeldByOtherCharacter = leadCharacter, leadHeldByNoEsDeLaLista = leadOthers };
        }
        return result;
    }

    /// <summary>The «No es de la lista» answers: when given, whether from a character's suggestion, and how alike each character they are.</summary>
    static object OtherLabels(List<LabelRecord> labels, ProjectVoicesData data, Dictionary<Guid, string> names)
    {
        var models = Build(data.Voices, labels);
        return labels.Where(l => l.Kind == PhraseLabelKind.Other).Select(l => new
        {
            utc = l.LabeledUtc.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            fromSuggestionOf = l.VoiceId is { } v ? names[v] : null,
            ms = l.EndMs - l.StartMs,
            fingerprint = l.Vector is not null,
            style = l.Style is not null,
            similarity = l.Vector is null ? null : models.Usable.ToDictionary(m => names[m.Id], m => Math.Round(VoiceMath.Dot(l.Vector, m.Centroid), 3)),
            aboveMinimumOf = l.Vector is null ? null : models.Usable.Where(m => VoiceMath.Dot(l.Vector, m.Centroid) >= m.MinSimilarity).Select(m => names[m.Id]).ToList(),
            text = l.Text.Length > 40 ? l.Text[..40] : l.Text,
        }).ToList();
    }

    /// <summary>Every answer held out by its file: recognition, the automatic strictness and each classifier trained without that file.</summary>
    /// <summary>The product's inner cross-validation on these answers (the research copy, «none» included): per threshold, answers given a
    /// character, wrong characters, and «No es de la lista» answers given a character (with and without a suggestion's character).</summary>
    static object InnerCv(List<LabelRecord> labels, IReadOnlyList<VoiceRecord> voices)
    {
        var models = Build(voices, labels);
        var trained = Train(Variants.Single(v => v.Name == "copy"), labels, models.Usable).Replay;
        return trained is null ? "off" : new
        {
            threshold = trained.Threshold,
            table = trained.CvTable.Where(r => Math.Round(r.Tau * 100) % 5 == 0 || r.Tau >= 0.95).Select(r => new { r.Tau, r.Decided, r.WrongCharacter, r.NoneTaken, r.OtherWithVoiceTaken, error = r.Decided == 0 ? 0 : Math.Round((r.WrongCharacter + r.NoneTaken + r.OtherWithVoiceTaken) / (double)r.Decided, 4) }).ToList(),
        };
    }

    static object HeldOut(List<LabelRecord> labels, IReadOnlyList<VoiceRecord> voices, Dictionary<Guid, string> names, bool othersWithVoice)
    {
        var usableLabels = labels.Where(l => l.Vector is not null && l.Kind != PhraseLabelKind.Mixed).ToList();
        var outcome = Variants.ToDictionary(v => v.Name, _ => new Dictionary<string, int>());
        var thresholds = Variants.ToDictionary(v => v.Name, _ => new List<double>());
        var misses = Variants.ToDictionary(v => v.Name, _ => new List<string>());
        foreach (var file in usableLabels.Select(l => l.ItemId).Distinct())
        {
            var train = usableLabels.Where(l => l.ItemId != file).ToList();
            var models = Build(voices, train, othersWithVoice);
            foreach (var variant in Variants)
            {
                var trained = Train(variant, train, models.Usable, othersWithVoice);
                if (trained.Threshold is { } t && !double.IsNaN(t)) thresholds[variant.Name].Add(t);
                var counts = outcome[variant.Name];
                foreach (var l in usableLabels.Where(l => l.ItemId == file))
                {
                    Guid? truth = l.Kind is PhraseLabelKind.Voice or PhraseLabelKind.Noisy ? l.VoiceId : null;
                    var match = VoiceMatcher.Match(l.Vector!, models.Usable, models.Others);
                    var decided = match.BestId is { } best ? trained.Combine(match, models.All.GetValueOrDefault(best), l.Vector!, l.Style) : match;
                    var kind = l.Kind == PhraseLabelKind.Other && l.VoiceId is not null ? "otherWithVoice" : truth is null ? "other" : "character";
                    string key = truth is null
                        ? decided.VoiceId is null ? $"{kind}.left" : $"{kind}.takenAsCharacter"
                        : decided.VoiceId is null ? "character.undecided" : decided.VoiceId == truth ? "character.correct" : "character.wrongCharacter";
                    counts[key] = counts.GetValueOrDefault(key) + 1;
                    if (key.EndsWith(".takenAsCharacter", StringComparison.Ordinal) || key == "character.wrongCharacter")
                        misses[variant.Name].Add($"{l.LabeledUtc:HH:mm:ss} {key} as {names[decided.VoiceId!.Value]}{(l.VoiceId is { } s && truth is null ? $" (from {names[s]}'s suggestion)" : "")}: {l.Text}");
                }
            }
        }
        var characters = usableLabels.Count(l => l.Kind is PhraseLabelKind.Voice or PhraseLabelKind.Noisy);
        return new
        {
            answers = usableLabels.Count, characterAnswers = characters, files = usableLabels.Select(l => l.ItemId).Distinct().Count(),
            variants = Variants.ToDictionary(v => v.Name, v => new
            {
                decided = Math.Round((outcome[v.Name].GetValueOrDefault("character.correct") + outcome[v.Name].GetValueOrDefault("character.wrongCharacter")) / (double)characters, 3),
                thresholds = thresholds[v.Name].Count == 0 ? null : new[] { thresholds[v.Name].Min(), thresholds[v.Name].Max() },
                folds = thresholds[v.Name].Count,
                outcome = outcome[v.Name].OrderBy(o => o.Key).ToDictionary(o => o.Key, o => o.Value),
                misses = misses[v.Name],
            }),
        };
    }

    /// <summary>The Engine's own recognition on a further copy of the database, against the replay's last batch (n2.24 rule).</summary>
    static async Task<object> EngineCheck(string store, string work, string projectName, Dictionary<string, VoiceMatch> replay)
    {
        var check = Path.Combine(work, "engine-check");
        if (Directory.Exists(check)) Directory.Delete(check, recursive: true);
        var library = Path.Combine(check, "Biblioteca");
        var folder = Path.Combine(library, projectName);
        Directory.CreateDirectory(folder);
        File.Copy(ProjectStore.DatabasePath(Path.Combine(work, "Biblioteca", projectName)), ProjectStore.DatabasePath(folder));
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = Path.Combine(check, "data"),
            RecycleBin = new FakeRecycleBin(Path.Combine(check, "bin")),
            Models = new ModelsOptions
            {
                StoreFolder = store, ResumeOnStart = false,
                Gpu = new ModelTests.FakeGpu(GpuStatus.Compatible), Installer = new ModelTests.FakeInstaller(), LlmLauncher = new ModelTests.FakeLauncher(),
            },
            Sources = new SourcesOptions { Language = new AcquisitionTests.FakeLanguage(), Links = new AcquisitionTests.FakeLinks() },
            Voices = new VoicesOptions { Preparer = new VoiceTests.FakePreparer { Ready = false }, StyleBackfill = false },
            Extraction = new ExtractionOptions
            {
                Classifier = new ExtractionTests.FakeClassifier(), Audio = new ExtractionTests.FakeClipAudio(), Composer = new ComposerTests.FakeComposer(),
            },
        });
        try
        {
            engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, library));
            var projectId = engine.ListProjects().Single(p => p.Name == projectName).Id;
            engine.OpenProject(projectId);
            try { engine.PauseExtraction(projectId); } catch (ClipperException) { }
            var matches = engine.PhraseMatches(projectId);
            var voices = engine.GetVoices(projectId).Voices;
            var page = voices.ToDictionary(v => v.Name, v =>
            {
                var detail = engine.GetVoice(projectId, v.Id);
                return (object)new { v.References, phrases = detail.Count.Phrases, doubtful = detail.Count.Doubtful, decides = v.Security, strictness = v.Strictness.MinSimilarity };
            });
            var same = matches.Count(p => replay.TryGetValue(p.Key, out var r) && r.VoiceId == p.Value.VoiceId);
            Console.WriteLine($"engine check: {same} of {matches.Count} phrases agree with the replay ({replay.Count})");
            return new { enginePhrases = matches.Count, replayPhrases = replay.Count, agree = same, page };
        }
        finally { await engine.ShutdownAsync(); }
    }
}
