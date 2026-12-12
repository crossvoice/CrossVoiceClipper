using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.Tests;

/// <summary>The cut rule under music (experiment, 2026-12-12): «--live-cut-rule store data evidence project voice…» builds each
/// character's inventory of a copied, extracted project with the product's rule and with the alternatives of <see cref="CutRule"/>, on the
/// copy's peaks and, when <c>evidence/cleaned/&lt;item&gt;.peaks</c> exist (the phrases' stretches denoised with MossFormer2 by
/// <c>research/n2-cut-rule/denoise_stretches.py</c>), on the cleaned peaks. Reports runs, whole lines and the old failures measured on the
/// cleaned peaks; writes <c>stretches.json</c> for the denoiser and, with CLIPPER_LIVE_WAV, WAVs of recovered pieces. Stores
/// nothing in the project; never part of the normal run.</summary>
static class LiveCutRule
{
    sealed record Variant(string Name, CutRule Rule, bool Cleaned);

    sealed record Measure(int Takes, int Keys, int WholeKeys, int WholePhrases, int Complete, int StartIntoVoice, int EndIntoVoice, int Voiceless,
        int FluentEdge, double Seconds);

    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, string[] voiceNames)
    {
        Directory.CreateDirectory(evidence);
        var captured = new List<(IReadOnlyList<InventoryPhrase> Phrases, Inventory Inventory)>();
        Composition.Built = (p, i) => { lock (captured) captured.Add((p, i)); };
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
        });
        var project = engine.ListProjects().Single(p => p.Name == projectName);
        var folder = project.FolderPath;
        var composer = engine.GetComposer(project.Id);
        var items = new Dictionary<Guid, (string Flac, long DurationMs)>();
        using (var connection = new SqliteConnection($"Data Source={Path.Combine(folder, "clipper-project.db")};Mode=ReadOnly"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT id, audio_file, duration_ms FROM source_items WHERE audio_file IS NOT NULL";
            using var reader = command.ExecuteReader();
            while (reader.Read())
                items[Guid.Parse(reader.GetString(0))] = (Path.Combine(folder, reader.GetString(1).Replace('/', Path.DirectorySeparatorChar)), reader.IsDBNull(2) ? 0 : reader.GetInt64(2));
        }
        var raw = new Dictionary<Guid, byte[]?>();
        byte[]? Raw(Guid id)
        {
            if (raw.TryGetValue(id, out var p)) return p;
            return raw[id] = items.TryGetValue(id, out var item) && File.Exists(Path.ChangeExtension(item.Flac, ".peaks")) ? File.ReadAllBytes(Path.ChangeExtension(item.Flac, ".peaks")) : null;
        }
        var cleanedFolder = Path.Combine(evidence, "cleaned");
        var cleaned = new Dictionary<Guid, byte[]?>();
        byte[]? Cleaned(Guid id)
        {
            if (cleaned.TryGetValue(id, out var p)) return p;
            var file = Path.Combine(cleanedFolder, id.ToString("D") + ".peaks");
            return cleaned[id] = File.Exists(file) ? File.ReadAllBytes(file) : null;
        }
        var windows = new Dictionary<Guid, SoundWindowsRecord?>();
        SoundWindowsRecord? Windows(Guid id) => windows.TryGetValue(id, out var w) ? w : windows[id] = ProjectStore.ReadSoundWindows(folder, id);
        var haveCleaned = Directory.Exists(cleanedFolder) && Directory.EnumerateFiles(cleanedFolder, "*.peaks").Any();

        var variants = new List<Variant>
        {
            new("current", CutRule.Default, false),
            new("dip9", new CutRule(LocalDipDb: 9), false),
            new("dip12", new CutRule(LocalDipDb: 12), false),
            new("dip15", new CutRule(LocalDipDb: 15), false),
            new("edges", new CutRule(PhraseEdges: true), false),
            new("edges400", new CutRule(PhraseEdges: true, EdgeGapMs: 400), false),
            new("edges600", new CutRule(PhraseEdges: true, EdgeGapMs: 600), false),
            new("edges600tail400", new CutRule(PhraseEdges: true, EdgeGapMs: 600, EdgeTailMs: 400), false),
            new("dip12+edges", new CutRule(LocalDipDb: 12, PhraseEdges: true), false),
            new("sentence", new CutRule(SentenceEnds: true), false),
            new("sentence+edges600tail400", new CutRule(SentenceEnds: true, PhraseEdges: true, EdgeGapMs: 600, EdgeTailMs: 400), false),
        };
        if (haveCleaned)
            variants.AddRange([
                new("cleaned", CutRule.Default, true),
                new("cleaned+edges", new CutRule(PhraseEdges: true), true),
                new("cleaned+sentence", new CutRule(SentenceEnds: true), true),
                new("cleaned+sentence+edges600tail400", new CutRule(SentenceEnds: true, PhraseEdges: true, EdgeGapMs: 600, EdgeTailMs: 400), true),
                new("cleaned+edges400", new CutRule(PhraseEdges: true, EdgeGapMs: 400), true),
                new("cleaned+edges600", new CutRule(PhraseEdges: true, EdgeGapMs: 600), true),
                new("cleaned+dip12", new CutRule(LocalDipDb: 12), true),
                new("cleaned+dip12+edges", new CutRule(LocalDipDb: 12, PhraseEdges: true), true),
            ]);
        var report = new StringBuilder();
        var stretches = new List<object>();
        var json = new Dictionary<string, object>();
        foreach (var voiceName in voiceNames)
        {
            var character = composer.Characters.Single(c => c.Name == voiceName);
            var built = engine.ComposerInventory(project.Id, character.VoiceId);
            var phrases = captured.Single(c => ReferenceEquals(c.Inventory, built)).Phrases
                .Select(p => p with { Words = p.Words.Where(w => Composition.WordKey(w.Text).Length > 0).ToList() }).Where(p => p.Words.Count > 0).ToList();
            var byId = phrases.ToDictionary(p => p.PhraseId);
            foreach (var p in phrases)
                if (items.TryGetValue(p.ItemId, out var item))
                    stretches.Add(new { voice = voiceName, item = p.ItemId, flac = item.Flac, fromMs = Math.Max(0, p.Words[0].StartMs - 1000), toMs = p.Words[^1].EndMs + 1000 });
            report.AppendLine(CultureInfo.InvariantCulture, $"== {voiceName}: {phrases.Count} phrases, product inventory {built.Runs.Count} keys");
            Console.WriteLine($"{voiceName}: {phrases.Count} phrases");

            // Why the current rule leaves a phrase without a whole run: its two outer edges, on the copy's peaks.
            report.AppendLine(Diagnose(phrases, Raw, out var sample));
            await File.WriteAllLinesAsync(Path.Combine(evidence, $"failures-{voiceName}.txt"), sample);
            if (haveCleaned)
            {
                report.AppendLine("on the cleaned peaks:");
                report.AppendLine(Diagnose(phrases, id => Cleaned(id) ?? Raw(id), out var cleanedSample));
                await File.WriteAllLinesAsync(Path.Combine(evidence, $"failures-cleaned-{voiceName}.txt"), cleanedSample);
            }

            HashSet<(string, int, int)>? baseline = null;
            var sets = new Dictionary<string, HashSet<(string, int, int)>>();
            var results = new Dictionary<string, object>();
            report.AppendLine("variant | keys | takes | whole keys | whole phrases | complete | new takes | lost takes | start into voice | end into voice | voiceless | fluent edge | build s");
            foreach (var v in variants)
            {
                Func<Guid, byte[]?> peaksOf = v.Cleaned ? id => Cleaned(id) ?? Raw(id) : Raw;
                var watch = Stopwatch.StartNew();
                var inventory = Composition.Build(phrases, peaksOf, Composition.MaxComposedMs, Windows, v.Rule);
                var seconds = watch.Elapsed.TotalSeconds;
                var takes = inventory.Runs.Values.SelectMany(t => t).ToList();
                var set = takes.Select(t => (t.PhraseId, t.First, t.Last)).ToHashSet();
                baseline ??= set;
                var added = takes.Where(t => !baseline.Contains((t.PhraseId, t.First, t.Last))).ToList();
                var lost = baseline.Count(b => !set.Contains(b));
                var all = Failures(takes, byId, Cleaned, Raw);
                var fresh = Failures(added, byId, Cleaned, Raw);
                bool Whole(CutRun t) => t.First == 0 && t.Last == byId[t.PhraseId].Words.Count - 1;
                var wholeKeys = inventory.Runs.Count(r => r.Value.Any(Whole));
                var wholePhrases = takes.Where(Whole).Select(t => t.PhraseId).Distinct().Count();
                var complete = LlmPhraseComposer.MaterialPreview(inventory).Complete;
                var line = $"{v.Name} | {inventory.Runs.Count} | {takes.Count} | {wholeKeys} | {wholePhrases} | {complete} | {added.Count} | {lost} | "
                    + $"{all.Start} ({fresh.Start}) | {all.End} ({fresh.End}) | {all.Voiceless} ({fresh.Voiceless}) | {all.Fluent} ({fresh.Fluent}) | {seconds:0.0}"
                    + (inventory.Runs.ContainsKey("thanks sucker") ? " | «Thanks, sucker.»" : "");
                report.AppendLine(line);
                Console.WriteLine(line);
                results[v.Name] = new
                {
                    keys = inventory.Runs.Count, takes = takes.Count, wholeKeys, wholePhrases, complete, added = added.Count, lost,
                    failures = all, failuresOfNew = fresh, seconds,
                };
                if (Environment.GetEnvironmentVariable("CLIPPER_LIVE_DUMP") == v.Name)
                {
                    // The flagged ends of the new takes, with the cleaned peaks around them, to see what the measure flags.
                    var dump = new List<string>();
                    foreach (var t in added.Where(t => Check(t, byId[t.PhraseId], Cleaned(t.ItemId) ?? Raw(t.ItemId)!).End).OrderBy(t => t.PhraseId).Take(40))
                    {
                        var ph = byId[t.PhraseId];
                        var pk = Cleaned(t.ItemId) ?? Raw(t.ItemId)!;
                        var level = Composition.Level(pk, ph.Words[0].StartMs, ph.Words[^1].EndMs);
                        var w = ph.Words[t.Last];
                        var from = w.EndMs - 200;
                        var frames = Enumerable.Range(0, (int)((t.EndMs + 300 - from) / 10)).Select(k => (from / 10 + k) < pk.Length ? pk[from / 10 + k] : 0);
                        dump.Add($"{t.Text.Trim()} | whole {t.First == 0 && t.Last == ph.Words.Count - 1} | word {w.StartMs}–{w.EndMs} end {t.EndMs} (+{t.EndMs - w.EndMs}) next {ph.NextStart - w.EndMs} | level {level} | from {from}: {string.Join(' ', frames)}");
                    }
                    await File.WriteAllLinesAsync(Path.Combine(evidence, $"dump-{voiceName}-{v.Name}.txt"), dump);
                }
                sets[v.Name] = set;
                // CLIPPER_LIVE_WAV: «variant:count[:other]» entries, comma-separated: WAVs of the variant's new takes, without the other's.
                foreach (var spec in (Environment.GetEnvironmentVariable("CLIPPER_LIVE_WAV") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = spec.Split(':');
                    if (parts[0] != v.Name) continue;
                    var pool = parts.Length > 2 && sets.TryGetValue(parts[2], out var other) ? added.Where(t => !other.Contains((t.PhraseId, t.First, t.Last))).ToList() : added;
                    await WavsAsync(store, evidence, voiceName, v.Name, pool, byId, items, Cleaned, Raw, int.Parse(parts[1], CultureInfo.InvariantCulture));
                }
            }
            report.AppendLine("(failures: all takes, and in brackets the takes the current rule does not have; measured on the cleaned peaks where denoised)");
            report.AppendLine();
            json[voiceName] = results;
        }
        if (!File.Exists(Path.Combine(evidence, "stretches.json")))
            await File.WriteAllTextAsync(Path.Combine(evidence, "stretches.json"), JsonSerializer.Serialize(stretches));
        await File.WriteAllTextAsync(Path.Combine(evidence, haveCleaned ? "report.txt" : "report-raw.txt"), report.ToString());
        await File.WriteAllTextAsync(Path.Combine(evidence, haveCleaned ? "report.json" : "report-raw.json"), JsonSerializer.Serialize(json, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(report);
        return 0;
    }

    public sealed record FailureCounts(int Start, int End, int Voiceless, int Fluent);

    /// <summary>The old failures, measured on the cleaned peaks (the copy's where a file was not denoised): a piece that starts or ends in
    /// voice (a frame of its first or last 30 ms above the phrase's cleaned level −18 dB and above 3 of 255), a piece with too little voice (frames above
    /// the phrase's cleaned level −24 dB under 80 ms or 30 % of its words' span), and an inner edge with no 120 ms pause in the cleaned
    /// audio between the words (a word cut out of fluent speech).</summary>
    static FailureCounts Failures(IEnumerable<CutRun> takes, IReadOnlyDictionary<string, InventoryPhrase> byId, Func<Guid, byte[]?> cleaned, Func<Guid, byte[]?> raw)
    {
        int start = 0, end = 0, voiceless = 0, fluent = 0;
        foreach (var t in takes)
        {
            var (s, e, v, f) = Check(t, byId[t.PhraseId], cleaned(t.ItemId) ?? raw(t.ItemId)!);
            start += s ? 1 : 0; end += e ? 1 : 0; voiceless += v ? 1 : 0; fluent += f ? 1 : 0;
        }
        return new FailureCounts(start, end, voiceless, fluent);
    }

    static (bool Start, bool End, bool Voiceless, bool Fluent) Check(CutRun t, InventoryPhrase phrase, byte[] peaks)
    {
        var words = phrase.Words;
        var level = Composition.Level(peaks, words[0].StartMs, words[^1].EndMs);
        // Voice: −18 dB under the phrase's level and above 3 of 255 (a quieter frame is a fade's last trace, −38 dBFS).
        var voiced = Math.Max(level / 8.0, 3);
        byte At(long ms) => ms / 10 >= 0 && ms / 10 < peaks.Length ? peaks[ms / 10] : (byte)0;
        var startVoice = Enumerable.Range(0, 3).Any(k => At(t.StartMs + k * 10) > voiced);
        var endVoice = Enumerable.Range(1, 3).Any(k => At(t.EndMs - k * 10) > voiced);
        long voice = 0;
        for (var ms = t.StartMs; ms < t.EndMs; ms += 10) if (At(ms) > level / 16.0) voice += 10;
        var span = words[t.Last].EndMs - words[t.First].StartMs;
        var voiceless = voice < Math.Max(80, 0.3 * span);
        bool NoPause(int k)
        {
            var (a, b) = (words[k - 1], words[k]);
            var from = Math.Max(Math.Min(a.EndMs, b.StartMs) - 200, (a.StartMs + a.EndMs) / 2);
            var to = Math.Min(Math.Max(a.EndMs, b.StartMs) + 200, (b.StartMs + b.EndMs) / 2);
            return to - from < 120 || Composition.FindQuiet(peaks, Math.Max(2, level / 16), from, to) is null;
        }
        var fluent = t.First > 0 && NoPause(t.First) || t.Last < words.Count - 1 && NoPause(t.Last + 1);
        return (startVoice, endVoice, voiceless, fluent);
    }

    /// <summary>For each phrase with no whole run under the current rule: why its first and its last edge give no pause.</summary>
    static string Diagnose(IReadOnlyList<InventoryPhrase> phrases, Func<Guid, byte[]?> raw, out List<string> sample)
    {
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var floors = new List<double>();
        sample = [];
        var whole = 0;
        var rng = new Random(7);
        var failing = new List<string>();
        foreach (var p in phrases)
        {
            var peaks = raw(p.ItemId);
            if (peaks is null) continue;
            var w = p.Words;
            var runs = Composition.Runs(p, Composition.Boundaries(p, peaks), Composition.MaxComposedMs, peaks);
            if (runs.Any(r => r.First == 0 && r.Last == w.Count - 1)) { whole++; continue; }
            var level = Composition.Level(peaks, w[0].StartMs, w[^1].EndMs);
            var quiet = Math.Max(2, level / Composition.QuietRatio);
            (string Reason, double FloorDb) Edge(long from, long to, bool end)
            {
                var a = (int)Math.Floor(from / 10.0);
                var b = (int)Math.Ceiling(to / 10.0);
                var frames = Enumerable.Range(a, Math.Max(0, b - a)).Select(f => f < 0 || f >= peaks.Length ? 0 : (int)peaks[f]).ToList();
                if (frames.Count < Composition.MinPauseFrames) return ("windowShort", 0);
                // The floor: the quietest 120 ms of the window (its loudest frame), against the phrase's level.
                var floor = Enumerable.Range(0, frames.Count - Composition.MinPauseFrames + 1).Min(i => frames.Skip(i).Take(Composition.MinPauseFrames).Max());
                var db = 20 * Math.Log10(Math.Max(1, floor) / (double)Math.Max(1, level));
                if (!frames.Any(f => f <= quiet)) return ("noQuietFrame", db);
                var pause = Composition.FindPause(peaks, level, from, to);
                if (pause is null) return ("quietUnder120ms", db);
                if (end && pause.EndMs - pause.StartMs < Composition.MinEndPauseMs && pause.EndMs < peaks.Length * 10L) return ("endPauseUnder200ms", db);
                return ("ok", db);
            }
            var first = Edge(Math.Max(w[0].StartMs - Composition.Reach - Composition.EdgeReach, p.PreviousEnd ?? long.MinValue),
                Math.Min(w[0].StartMs + Composition.Reach, (w[0].StartMs + w[0].EndMs) / 2), false);
            var last = Edge(Math.Max(w[^1].EndMs - Composition.Reach, (w[^1].StartMs + w[^1].EndMs) / 2),
                Math.Min(w[^1].EndMs + Composition.Reach + Composition.EdgeReach, p.NextStart ?? long.MaxValue), true);
            string reason;
            if (first.Reason != "ok" || last.Reason != "ok") reason = $"start {first.Reason}, end {last.Reason}";
            else if (w.Any(x => x.Probability < Composition.MinWordProbability || !Composition.WordKey(x.Text).Any(char.IsLetter))) reason = "an unsure or letterless word";
            else if (w.Count > Composition.MaxRunWords) reason = "more than 10 words";
            else reason = "the voice checks";
            counts[reason] = counts.GetValueOrDefault(reason) + 1;
            foreach (var e in new[] { first, last }) if (e.Reason is "noQuietFrame" or "quietUnder120ms") floors.Add(e.FloorDb);
            failing.Add($"{p.Text.Trim()} | {p.ItemId} {w[0].StartMs}–{w[^1].EndMs} | {reason} | floor {first.FloorDb:0} / {last.FloorDb:0} dB");
        }
        sample = failing.OrderBy(_ => rng.Next()).Take(40).ToList();
        var text = new StringBuilder();
        text.AppendLine(CultureInfo.InvariantCulture, $"current rule: {whole} of {phrases.Count} phrases have a whole run; the {phrases.Count - whole} others:");
        foreach (var (reason, n) in counts.OrderByDescending(c => c.Value)) text.AppendLine(CultureInfo.InvariantCulture, $"  {n,5}  {reason}");
        if (floors.Count > 0)
        {
            floors.Sort();
            text.AppendLine(CultureInfo.InvariantCulture,
                $"  floor of an edge with no pause, against the phrase's level: median {floors[floors.Count / 2]:0} dB, quartiles {floors[floors.Count / 4]:0} / {floors[floors.Count * 3 / 4]:0} dB (n {floors.Count})");
        }
        return text.ToString();
    }

    /// <summary>WAVs of a variant's recovered takes, for listening: <paramref name="count"/> of them, whole phrases of three words or more
    /// first, then other pieces, a few of each kind of failure the measure flags, with a list file.</summary>
    static async Task WavsAsync(string store, string evidence, string voice, string variant, IReadOnlyList<CutRun> added,
        IReadOnlyDictionary<string, InventoryPhrase> byId, IReadOnlyDictionary<Guid, (string Flac, long DurationMs)> items,
        Func<Guid, byte[]?> cleaned, Func<Guid, byte[]?> raw, int count)
    {
        var folder = Path.Combine(evidence, "wav");
        Directory.CreateDirectory(folder);
        var ffmpeg = Path.Combine(store, "tools", "ffmpeg", OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg");
        var rng = new Random(11);
        var flagged = added.Select(t => (Take: t, Check: Check(t, byId[t.PhraseId], cleaned(t.ItemId) ?? raw(t.ItemId)!))).ToList();
        bool Whole(CutRun t) => t.First == 0 && t.Last == byId[t.PhraseId].Words.Count - 1;
        var clean = flagged.Where(f => !f.Check.Start && !f.Check.End && !f.Check.Voiceless && !f.Check.Fluent).Select(f => f.Take).ToList();
        var chosen = new List<(CutRun Take, string Kind)>();
        // «Thanks, sucker.», the published clip the rule missed, when this variant recovers it.
        foreach (var t in added.Where(t => Composition.LineKey(t.Text) == "thanks sucker").Take(1)) chosen.Add((t, "known"));
        var flaggedCount = flagged.Count(f => f.Check.End || f.Check.Start || f.Check.Fluent || f.Check.Voiceless);
        var flaggedShare = flaggedCount == 0 ? 0 : Math.Max(1, count / 3);
        chosen.AddRange(clean.Where(t => Whole(t) && t.Last - t.First >= 2).OrderBy(_ => rng.Next()).Take((count - flaggedShare) * 3 / 4).Select(t => (t, "whole line")));
        chosen.AddRange(clean.Where(t => !Whole(t)).OrderBy(_ => rng.Next()).Take(count - flaggedShare - chosen.Count).Select(t => (t, "piece")));
        chosen.AddRange(flagged.Where(f => f.Check.End).OrderBy(_ => rng.Next()).Take((flaggedShare + 1) / 2).Select(f => (f.Take, "borderline: last 30 ms flagged as voice")));
        chosen.AddRange(flagged.Where(f => f.Check.Start && !f.Check.End).OrderBy(_ => rng.Next()).Take(flaggedShare / 2).Select(f => (f.Take, "borderline: first 30 ms flagged as voice")));
        var list = new List<string>();
        var n = Directory.EnumerateFiles(folder, "*.wav").Count();
        foreach (var (t, kind) in chosen.DistinctBy(x => (x.Take.PhraseId, x.Take.First, x.Take.Last)).Take(count + 1))
        {
            var name = $"{++n:00}-{voice}-{Composition.LineKey(t.Text).Replace(' ', '-')}";
            if (name.Length > 60) name = name[..60];
            var file = Path.Combine(folder, name + ".wav");
            var start = (t.StartMs / 1000.0).ToString("0.000", CultureInfo.InvariantCulture);
            var length = ((t.EndMs - t.StartMs) / 1000.0).ToString("0.000", CultureInfo.InvariantCulture);
            var info = new ProcessStartInfo(ffmpeg) { RedirectStandardError = true, UseShellExecute = false };
            foreach (var a in new[] { "-nostdin", "-v", "error", "-ss", start, "-t", length, "-i", items[t.ItemId].Flac, "-ac", "1", "-ar", "48000", "-c:a", "pcm_s16le", "-y", file })
                info.ArgumentList.Add(a);
            using (var process = Process.Start(info)!) { await process.StandardError.ReadToEndAsync(); await process.WaitForExitAsync(); }
            list.Add($"{Path.GetFileName(file)}\t{t.Text.Trim()}\t{t.StartMs / 1000.0:0.00}–{t.EndMs / 1000.0:0.00} s\titem {t.ItemId}\t{variant}\t{kind}\tphrase «{byId[t.PhraseId].Text.Trim()}»");
        }
        await File.AppendAllLinesAsync(Path.Combine(folder, "list.tsv"), list);
    }
}
