using System.Globalization;
using System.Text;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>A′ (2026-12-12): a «No es de la lista» given on X's suggestion means only «not X». It stays a rejection for X (in X's lead
/// and X's automatic strictness) and holds back no other character; the classifier leaves it out entirely (the simplest sound form:
/// a «not X» answer is no «none» sample, and the rule's classifier never rejects anyway). <c>--live-voice-a2 work project evidence</c>
/// compares n2.24, B (fixed 0.80, answers as now) and A′ + B over the replay, on the whole project and held out by file, and lists
/// the phrases A′ + B makes sure that B leaves doubtful (<c>evidence/a2-only.tsv</c>, <c>evidence/a2.json</c>).</summary>
static partial class LiveVoiceReplay
{
    sealed record A2Models(Dictionary<Guid, VoiceModel> All, List<VoiceModel> Usable, List<float[]> General, Dictionary<Guid, List<float[]>> Against);

    static A2Models BuildA2(IReadOnlyList<VoiceRecord> voices, IReadOnlyList<LabelRecord> labels)
    {
        var general = labels.Where(l => l.Kind == PhraseLabelKind.Other && l.Vector is not null && l.VoiceId is null).Select(l => l.Vector!).ToList();
        var against = voices.ToDictionary(v => v.Id, v => labels.Where(l => l.Kind == PhraseLabelKind.Other && l.Vector is not null && l.VoiceId == v.Id).Select(l => l.Vector!).ToList());
        var all = voices.ToDictionary(v => v.Id, v =>
        {
            var refs = (IReadOnlyList<float[]>)labels.Where(l => l.Kind == PhraseLabelKind.Voice && l.VoiceId == v.Id && l.Vector is not null).Select(l => l.Vector!).ToList();
            var min = v.MinSimilarity ?? AutoStrictness.Minimum(refs, [.. general, .. against[v.Id]], DefaultMin);
            return new VoiceModel(v.Id, refs, min, v.MinSimilarity is null ? DefaultMargin : v.Margin ?? DefaultMargin);
        });
        return new A2Models(all, all.Values.Where(m => m.References.Count >= VoiceRules.MinReferences).ToList(), general, against);
    }

    /// <summary><see cref="VoiceMatcher.Match"/>, with the rejections counted against the likeliest character being the general ones
    /// plus those said on its own suggestions.</summary>
    static VoiceMatch MatchA2(float[] vector, A2Models m)
    {
        Guid? bestId = null;
        double best = double.NegativeInfinity, second = double.NegativeInfinity;
        VoiceModel? bestVoice = null;
        foreach (var voice in m.Usable)
        {
            var score = VoiceMath.Score(vector, voice.References, VoiceRules.Scoring, voice.Centroid);
            if (score > best)
            {
                second = best;
                best = score;
                bestId = voice.Id;
                bestVoice = voice;
            }
            else if (score > second) second = score;
        }
        if (bestVoice is null) return new VoiceMatch(null, null, 0, 0);
        List<float[]> others = [.. m.General, .. m.Against[bestVoice.Id]];
        if (others.Count > 0) second = Math.Max(second, VoiceMath.Score(vector, others, VoiceScoring.Max));
        var lead = double.IsNegativeInfinity(second) ? 1 : best - second;
        var recognized = best >= bestVoice.MinSimilarity - 1e-9 && lead >= bestVoice.Margin - 1e-9;
        return new VoiceMatch(recognized ? bestId : null, bestId, best, lead);
    }

    static readonly Variant Fixed80 = new("fixed80", new(FixedThreshold: 0.80));
    static readonly Variant Product = new("n224", null, Product: true);

    /// <summary>The three options' matches for every unanswered phrase: (base match, final match, model of the base's likeliest).</summary>
    static Dictionary<string, Dictionary<string, (VoiceMatch Base, VoiceMatch Final, Dictionary<Guid, VoiceModel> Models)>> Options3(
        List<LabelRecord> labels, IReadOnlyList<VoiceRecord> voices, IEnumerable<(string Id, float[] Vector, float[]? Style)> phrases)
    {
        var asNow = Build(voices, labels, true);
        var a2 = BuildA2(voices, labels);
        var n224 = Train(Product, labels, asNow.Usable, true);
        var b = Train(Fixed80, labels, asNow.Usable, true);
        var a2b = Train(Fixed80, labels, a2.Usable, false);
        var result = new Dictionary<string, Dictionary<string, (VoiceMatch, VoiceMatch, Dictionary<Guid, VoiceModel>)>> { ["n224"] = [], ["B"] = [], ["A2B"] = [] };
        foreach (var (id, vector, style) in phrases)
        {
            var m = VoiceMatcher.Match(vector, asNow.Usable, asNow.Others);
            result["n224"][id] = (m, m.BestId is { } x ? n224.Combine(m, asNow.All[x], vector, style) : m, asNow.All);
            result["B"][id] = (m, m.BestId is { } y ? b.Combine(m, asNow.All[y], vector, style) : m, asNow.All);
            var m2 = MatchA2(vector, a2);
            result["A2B"][id] = (m2, m2.BestId is { } z ? a2b.Combine(m2, a2.All[z], vector, style) : m2, a2.All);
        }
        return result;
    }

    /// <summary><c>--live-voice-d237 work project evidence store</c>: the product (D237) through an Engine on a further copy of the
    /// database, against the A′ + B replay, phrase by phrase. Writes <c>evidence/d237-engine.json</c>.</summary>
    public static async Task<int> RunD237Check(string work, string projectName, string evidence, string store)
    {
        var folder = Path.Combine(Path.GetFullPath(work), "Biblioteca", projectName);
        var data = ProjectStore.ReadVoices(folder);
        var sources = ProjectStore.ReadSources(folder);
        var prepared = data.Preparations.Where(p => p.State == PreparationState.Prepared).Select(p => p.ItemId).ToHashSet();
        var current = sources.Items.Where(i => i.State == SourceItemState.Ready && !i.Excluded && prepared.Contains(i.Id)).Select(i => i.Id).ToHashSet();
        var labeled = data.Labels.Select(l => l.PhraseId).ToHashSet();
        var phrases = data.Phrases.Where(p => current.Contains(p.ItemId) && p.Vector is not null && !labeled.Contains(p.Id)).ToList();
        var replay = Options3(data.Labels.OrderBy(l => l.LabeledUtc).ToList(), data.Voices, phrases.Select(p => (p.Id, p.Vector!, p.Style)))["A2B"];
        var names = data.Voices.ToDictionary(v => v.Id, v => v.Name);
        var counts = data.Voices.ToDictionary(v => v.Name, v => new
        {
            sure = replay.Values.Count(x => x.Final.VoiceId == v.Id),
            doubtful = replay.Values.Count(x => VoiceMatcher.Doubtful(x.Final, x.Models[v.Id])),
        });
        var engine = await EngineCheck(store, Path.GetFullPath(work), projectName, replay.ToDictionary(p => p.Key, p => p.Value.Final));
        var result = new { replay = counts, engine };
        var json = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(Path.Combine(evidence, "d237-engine.json"), json);
        Console.WriteLine(json);
        return 0;
    }

    public static int RunA2(string work, string projectName, string evidence)
    {
        var folder = Path.Combine(Path.GetFullPath(work), "Biblioteca", projectName);
        Directory.CreateDirectory(evidence);
        var data = ProjectStore.ReadVoices(folder);
        var sources = ProjectStore.ReadSources(folder);
        var prepared = data.Preparations.Where(p => p.State == PreparationState.Prepared).Select(p => p.ItemId).ToHashSet();
        var current = sources.Items.Where(i => i.State == SourceItemState.Ready && !i.Excluded && prepared.Contains(i.Id)).Select(i => i.Id).ToHashSet();
        var phrases = data.Phrases.Where(p => current.Contains(p.ItemId) && p.Vector is not null).ToList();
        var labels = data.Labels.OrderBy(l => l.LabeledUtc).ToList();
        var names = data.Voices.ToDictionary(v => v.Id, v => v.Name);
        var options = new[] { "n224", "B", "A2B" };

        Dictionary<string, object?> Counts(Dictionary<string, Dictionary<string, (VoiceMatch Base, VoiceMatch Final, Dictionary<Guid, VoiceModel> Models)>> all)
        {
            var row = new Dictionary<string, object?>();
            foreach (var o in options)
                foreach (var v in data.Voices)
                {
                    int sure = 0, doubtful = 0;
                    foreach (var (_, final, models) in all[o].Values)
                    {
                        if (final.VoiceId == v.Id) sure++;
                        else if (VoiceMatcher.Doubtful(final, models[v.Id])) doubtful++;
                    }
                    row[$"{o}.{names[v.Id]}.sure"] = sure;
                    row[$"{o}.{names[v.Id]}.doubtful"] = doubtful;
                    row[$"{o}.{names[v.Id]}.decides"] = sure + doubtful == 0 ? null : Math.Round(sure / (double)(sure + doubtful), 3);
                }
            return row;
        }

        // The replay, every ten answers.
        var curve = new List<Dictionary<string, object?>>();
        var beforeN224 = labels.Count(l => l.LabeledUtc < ReadSchema11(folder));
        foreach (var cut in new SortedSet<int>(Enumerable.Range(1, labels.Count / Batch).Select(k => k * Batch)) { labels.Count, beforeN224 })
        {
            var prefix = labels.Take(cut).ToList();
            var answered = prefix.Select(l => l.PhraseId).ToHashSet();
            var row = Counts(Options3(prefix, data.Voices, phrases.Where(p => !answered.Contains(p.Id)).Select(p => (p.Id, p.Vector!, p.Style))));
            row["answers"] = cut;
            curve.Add(row);
            Console.WriteLine($"{cut,4} " + string.Join(" | ", options.Select(o => $"{o} R {row[$"{o}.Rick.decides"]} M {row[$"{o}.Morty.decides"]}")));
        }
        var labeledIds = labels.Select(l => l.PhraseId).ToHashSet();
        var final = Options3(labels, data.Voices, phrases.Where(p => !labeledIds.Contains(p.Id)).Select(p => (p.Id, p.Vector!, p.Style)));
        var whole = Counts(final);

        // Held out by file.
        var usableLabels = labels.Where(l => l.Vector is not null && l.Kind != PhraseLabelKind.Mixed).ToList();
        var outcome = options.ToDictionary(o => o, _ => new Dictionary<string, int>());
        foreach (var file in usableLabels.Select(l => l.ItemId).Distinct())
        {
            var train = usableLabels.Where(l => l.ItemId != file).ToList();
            var test = usableLabels.Where(l => l.ItemId == file).ToList();
            var matches = Options3(train, data.Voices, test.Select(l => (l.PhraseId, l.Vector!, l.Style)));
            foreach (var o in options)
                foreach (var l in test)
                {
                    var decided = matches[o][l.PhraseId].Final;
                    Guid? truth = l.Kind is PhraseLabelKind.Voice or PhraseLabelKind.Noisy ? l.VoiceId : null;
                    var kind = l.Kind == PhraseLabelKind.Other && l.VoiceId is not null ? "otherWithVoice" : truth is null ? "other" : "character";
                    var key = truth is null
                        ? decided.VoiceId is null ? $"{kind}.left" : decided.VoiceId == l.VoiceId ? $"{kind}.takenAsTheRejectedCharacter" : $"{kind}.takenAsCharacter"
                        : decided.VoiceId is null ? "character.undecided" : decided.VoiceId == truth ? "character.correct" : "character.wrongCharacter";
                    outcome[o][key] = outcome[o].GetValueOrDefault(key) + 1;
                }
        }
        var characters = usableLabels.Count(l => l.Kind is PhraseLabelKind.Voice or PhraseLabelKind.Noisy);

        // The phrases A′ + B makes sure that B leaves doubtful.
        var text = new StringBuilder("phrase\titem\tstart_ms\tend_ms\tc_character\tc_probability\tab_doubtful_for\tbest_similarity\tlead\tvia\ttext\n");
        var a2 = BuildA2(data.Voices, labels);
        var classifier = Train(Fixed80, labels, a2.Usable, false).Replay!;
        var byId = phrases.ToDictionary(p => p.Id);
        int added = 0;
        foreach (var (id, (abBase, abFinal, _)) in final["A2B"])
        {
            var (bBase, bFinal, bModels) = final["B"][id];
            if (abFinal.VoiceId is not { } voice || bFinal.VoiceId is not null || bFinal.BestId is not { } bBest || !VoiceMatcher.Doubtful(bFinal, bModels[bBest])) continue;
            var p = byId[id];
            var prob = p.Style is null ? double.NaN : classifier.Top(p.Vector!, p.Style).P;
            added++;
            text.Append(CultureInfo.InvariantCulture, $"{p.Id}\t{p.ItemId}\t{p.StartMs}\t{p.EndMs}\t{names[voice]}\t{prob:0.000}\tdoubtful for {names[bBest]}\t{bBase.BestScore:0.000}\t{bBase.Lead:0.000}\t{(abBase.VoiceId is not null ? "recognition" : "classifier")}\t{p.Text.Replace('\t', ' ').Replace('\n', ' ')}\n");
        }
        File.WriteAllText(Path.Combine(evidence, "a2-only.tsv"), text.ToString());
        Console.WriteLine($"{added} phrases A′ + B makes sure and B leaves doubtful");

        var result = new Dictionary<string, object?>
        {
            ["classifierChoice"] = "a «No» on a suggestion is left out of the classifier entirely",
            ["whole"] = whole, ["curve"] = curve, ["added"] = added,
            ["minimum"] = new { asNow = Build(data.Voices, labels, true).Min.ToDictionary(k => names[k.Key], k => Math.Round(k.Value, 2)), a2 = a2.All.ToDictionary(k => names[k.Key], k => Math.Round(k.Value.MinSimilarity, 2)) },
            ["heldOut"] = new
            {
                answers = usableLabels.Count, characterAnswers = characters, files = usableLabels.Select(l => l.ItemId).Distinct().Count(),
                options = options.ToDictionary(o => o, o => new
                {
                    decided = Math.Round((outcome[o].GetValueOrDefault("character.correct") + outcome[o].GetValueOrDefault("character.wrongCharacter")) / (double)characters, 3),
                    outcome = outcome[o].OrderBy(x => x.Key).ToDictionary(x => x.Key, x => x.Value),
                }),
            },
        };
        File.WriteAllText(Path.Combine(evidence, "a2.json"), JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        return 0;
    }
}
