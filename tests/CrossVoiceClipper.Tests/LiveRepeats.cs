using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Models;

namespace CrossVoiceClipper.Tests;

/// <summary>M7.4 (D270): <c>--live-repeats data evidence expected.json project…</c> measures the comparison of what is said in the files, through the Engine, on a
/// test copy of real projects (research/m74-repeats). No project is opened, so no worker copies, prepares or extracts anything; nothing is written but the evidence.
/// For each project it reads Fuentes as a client does and waits for the comparison behind it, works it out again three times from the phrases kept, times what it
/// adds to a read of Fuentes, and checks the pairs and Clipper's choice against the expected ones.</summary>
static class LiveRepeats
{
    public static int Run(string data, string evidence, string expectedPath, IReadOnlyList<string> projects)
    {
        Directory.CreateDirectory(evidence);
        var expected = JsonDocument.Parse(File.ReadAllText(expectedPath)).RootElement.GetProperty("projects");
        var report = new StringBuilder();
        var failures = 0;
        report.AppendLine(CultureInfo.InvariantCulture, $"processors {Environment.ProcessorCount}, {DateTime.Now:yyyy-MM-dd HH:mm}");
        foreach (var name in projects)
        {
            // A fresh Engine for each project: its first read builds recognition, as after starting Clipper.
            var engine = new ClipperEngine(new EngineOptions
            {
                DataDirectory = data,
                RecycleBin = new FakeRecycleBin(Path.Combine(data, "..", "bin")),
                Models = new ModelsOptions
                {
                    StoreFolder = Path.Combine(data, "store"), ResumeOnStart = false,
                    Gpu = new ModelTests.FakeGpu(GpuStatus.Compatible), Installer = new ModelTests.FakeInstaller(), LlmLauncher = new ModelTests.FakeLauncher(),
                },
                Voices = new VoicesOptions { Preparer = new VoiceTests.FakePreparer() },
            });
            var project = engine.ListProjects().Single(p => p.Name == name);
            report.AppendLine().AppendLine(CultureInfo.InvariantCulture, $"== {name}");

            // Fuentes' first read, then the comparison behind it.
            var watch = Stopwatch.StartNew();
            var first = engine.GetSources(project.Id);
            var read = watch.Elapsed;
            var waited = TimeSpan.Zero;
            while (first.Repeats is { Comparing: true } && watch.Elapsed < TimeSpan.FromMinutes(2))
            {
                Thread.Sleep(20);
                first = engine.GetSources(project.Id);
            }
            waited = watch.Elapsed - read;
            report.AppendLine(CultureInfo.InvariantCulture, $"first read of Fuentes (recognition built): {read.TotalMilliseconds:0} ms; comparison shown {waited.TotalMilliseconds:0} ms later");

            for (var i = 0; i < 3; i++)
            {
                engine.ForgetRepeatsForTests();
                var (_, _, took) = engine.CompareSourcesNow(project.Id);
                report.AppendLine(CultureInfo.InvariantCulture, $"worked out again from the phrases kept {i + 1}: {took.TotalMilliseconds:0} ms");
            }
            var reads = Enumerable.Range(0, 5).Select(_ => engine.TimeRepeatsReadForTests(project.Id).TotalMilliseconds).ToList();
            report.AppendLine(CultureInfo.InvariantCulture, $"what it adds to a read of Fuentes, with the comparison kept: {string.Join(", ", reads.Select(r => r.ToString("0.0", CultureInfo.InvariantCulture)))} ms");

            var (sources, view, _) = engine.CompareSourcesNow(project.Id);
            var items = sources.Sources.SelectMany(s => s.Items).ToDictionary(i => i.Id);
            var summary = sources.Repeats!;
            report.AppendLine(CultureInfo.InvariantCulture, $"files {items.Count}: compared {summary.Compared}, not transcribed {summary.NotTranscribed}, too little said {summary.LittleSaid}; "
                + $"repeating another {summary.Repeated}, left over {summary.LeftOver}; languages [{string.Join(", ", summary.Languages)}]");
            var pairs = view!.Pairs;
            report.AppendLine(CultureInfo.InvariantCulture, $"pairs: {pairs.Count(p => p.Kind == Engine.Domain.TextRepeats.Kind.Same)} the same, {pairs.Count(p => p.Kind == Engine.Domain.TextRepeats.Kind.Inside)} inside, "
                + $"{pairs.Count(p => p.Kind == Engine.Domain.TextRepeats.Kind.Parts)} parts");
            foreach (var p in pairs)
            {
                var left = view.LeftOver.TryGetValue(p.Shorter, out var k1) && k1 == p.Longer ? "  ← first left over"
                    : view.LeftOver.TryGetValue(p.Longer, out var k2) && k2 == p.Shorter ? "  ← second left over" : "";
                report.AppendLine(CultureInfo.InvariantCulture, $"  {p.Percent,3} %  {p.Kind,-6} {items[p.Shorter].Name} | {items[p.Longer].Name}{left}");
            }
            foreach (var (file, kept) in view.LeftOver.Where(l => !pairs.Any(p => p.Shorter == l.Key && p.Longer == l.Value || p.Longer == l.Key && p.Shorter == l.Value)))
                report.AppendLine(CultureInfo.InvariantCulture, $"  left over {items[file].Name}, in place of {items[kept].Name}");

            // Against what was expected, written before the first run.
            if (!expected.TryGetProperty(name, out var want)) continue;
            Guid Find(string prefix)
            {
                // «name|part of its path» tells apart two files of the same name in different folders.
                var (start, path) = prefix.Split('|') is [var n, var f] ? (n, f) : (prefix, "");
                var found = items.Values.Where(i => i.Name.StartsWith(start, StringComparison.Ordinal) && (i.RelativePath ?? "").Contains(path, StringComparison.Ordinal)).ToList();
                if (found.Count != 1) throw new InvalidOperationException($"{name}: «{prefix}» names {found.Count} files");
                return found[0].Id;
            }
            List<(Guid A, Guid B)> Read(string kind) => [.. want.GetProperty(kind).EnumerateArray().Select(e => (Find(e[0].GetString()!), Find(e[1].GetString()!)))];
            Engine.Domain.TextRepeats.Pair? PairOf((Guid A, Guid B) e) => pairs.FirstOrDefault(p => p.Shorter == e.A && p.Longer == e.B || p.Shorter == e.B && p.Longer == e.A);
            var same = Read("same");
            var inside = Read("inside");
            var parts = Read("parts");
            var sameFound = same.Count(e => PairOf(e)?.Kind == Engine.Domain.TextRepeats.Kind.Same);
            var insideFound = inside.Count(e => PairOf(e)?.Kind is Engine.Domain.TextRepeats.Kind.Inside or Engine.Domain.TextRepeats.Kind.Same);
            var known = same.Concat(inside).Select(PairOf).OfType<Engine.Domain.TextRepeats.Pair>().ToHashSet();
            var other = pairs.Where(p => p.Kind != Engine.Domain.TextRepeats.Kind.Parts && !known.Contains(p)).ToList();
            report.AppendLine(CultureInfo.InvariantCulture, $"BAR the same: {sameFound} of {same.Count}; inside: {insideFound} of {inside.Count}; any other pair the same or inside: {other.Count}");
            foreach (var e in same.Where(e => PairOf(e)?.Kind != Engine.Domain.TextRepeats.Kind.Same)) report.AppendLine(CultureInfo.InvariantCulture, $"  MISSED the same: {items[e.A].Name} | {items[e.B].Name} ({PairOf(e)?.Kind}, {PairOf(e)?.Percent} %)");
            foreach (var e in inside.Where(e => PairOf(e)?.Kind is not (Engine.Domain.TextRepeats.Kind.Inside or Engine.Domain.TextRepeats.Kind.Same)))
                report.AppendLine(CultureInfo.InvariantCulture, $"  MISSED inside: {items[e.A].Name} | {items[e.B].Name} ({PairOf(e)?.Kind}, {PairOf(e)?.Percent} %)");
            foreach (var p in other) report.AppendLine(CultureInfo.InvariantCulture, $"  NOT SO: {p.Kind} {p.Percent} % {items[p.Shorter].Name} | {items[p.Longer].Name}");
            foreach (var e in parts) report.AppendLine(CultureInfo.InvariantCulture, $"  expected parts: {items[e.A].Name} | {items[e.B].Name}: {(PairOf(e) is { } p ? $"{p.Kind} {p.Percent} %" : "not listed")}");
            // Clipper's choice: one copy of each episode out, every file inside another out, nothing else.
            var choiceWrong = 0;
            foreach (var e in same)
                if (view.LeftOver.ContainsKey(e.A) == view.LeftOver.ContainsKey(e.B)
                    && !(view.LeftOver.ContainsKey(e.A) && view.LeftOver.ContainsKey(e.B) && inside.Any(i => i.A == e.A || i.A == e.B))) choiceWrong++;
            foreach (var e in inside) if (!view.LeftOver.ContainsKey(e.A)) choiceWrong++;
            var leftAllowed = same.SelectMany(e => new[] { e.A, e.B }).Concat(inside.Select(e => e.A)).ToHashSet();
            choiceWrong += view.LeftOver.Keys.Count(k => !leftAllowed.Contains(k));
            report.AppendLine(CultureInfo.InvariantCulture, $"BAR Clipper's choice wrong: {choiceWrong}");
            failures += same.Count - sameFound + inside.Count - insideFound + other.Count + choiceWrong;
        }
        report.AppendLine().AppendLine(CultureInfo.InvariantCulture, $"misses against the expected pairs: {failures}");
        File.WriteAllText(Path.Combine(evidence, "repeats.txt"), report.ToString());
        Console.Write(report);
        return failures == 0 ? 0 : 1;
    }
}
