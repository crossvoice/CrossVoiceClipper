using System.Diagnostics;
using System.Globalization;
using System.Text;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Infrastructure.Models;

namespace CrossVoiceClipper.Tests;

/// <summary>M2: recognition on a copy of a real project, never part of the normal run.
/// <list type="bullet">
/// <item><c>--live-recognition data evidence project</c>: an Engine on the copy (the project is not opened, so no worker runs) builds
/// recognition three times and writes every phrase's answer to <c>evidence/recognition.tsv</c> (character, likeliest character, score
/// and lead with every digit, doubtful) and the build times to <c>evidence/recognition-times.txt</c>.</item>
/// <item><c>--live-recognition-compare before.tsv after.tsv out.txt</c>: the phrases whose character, likeliest character or doubtful
/// state changed, and the largest change of a score or a lead.</item>
/// </list></summary>
static class LiveRecognition
{
    public static int Run(string data, string evidence, string projectName)
    {
        Directory.CreateDirectory(evidence);
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            RecycleBin = new FakeRecycleBin(Path.Combine(data, "..", "bin")),
            Models = new ModelsOptions
            {
                StoreFolder = Path.Combine(data, "store"), ResumeOnStart = false,
                Gpu = new ModelTests.FakeGpu(Engine.Contracts.GpuStatus.Compatible), Installer = new ModelTests.FakeInstaller(), LlmLauncher = new ModelTests.FakeLauncher(),
            },
            Voices = new VoicesOptions { Preparer = new VoiceTests.FakePreparer() },
        });
        var project = engine.ListProjects().Single(p => p.Name == projectName);
        var times = new StringBuilder();
        times.AppendLine(CultureInfo.InvariantCulture, $"processors {Environment.ProcessorCount}, Vector<float> {System.Numerics.Vector<float>.Count} lanes, accelerated {System.Numerics.Vector.IsHardwareAccelerated}, " +
            $"AVX2 {System.Runtime.Intrinsics.X86.Avx2.IsSupported}, FMA {System.Runtime.Intrinsics.X86.Fma.IsSupported}, AVX-512 {System.Runtime.Intrinsics.X86.Avx512F.IsSupported}, server GC {System.Runtime.GCSettings.IsServerGC}");
        IReadOnlyList<(string Phrase, Guid? Voice, Guid? Best, double Score, double Lead, bool Doubtful)> snapshot = [];
        for (var i = 0; i < 3; i++)
        {
            engine.ForgetRecognition();
            var watch = Stopwatch.StartNew();
            snapshot = engine.RecognitionSnapshot(project.Id);
            times.AppendLine(CultureInfo.InvariantCulture, $"build {i + 1}: {watch.Elapsed.TotalMilliseconds:0} ms, {snapshot.Count} phrases");
        }
        // M2: a change that keeps every file's phrases and the answers (a file of another project prepared, a source renamed) rebuilds
        // recognition from what is kept.
        for (var i = 0; i < 3; i++)
        {
            engine.InvalidateRecognitionForTests();
            var watch = Stopwatch.StartNew();
            var again = engine.RecognitionSnapshot(project.Id);
            times.AppendLine(CultureInfo.InvariantCulture, $"rebuild from what is kept {i + 1}: {watch.Elapsed.TotalMilliseconds:0} ms, {again.Count} phrases");
        }
        for (var i = 0; i < 2; i++) times.AppendLine("first extraction read, by part: " + engine.FirstReadParts(project.Id));
        var text = new StringBuilder("phrase\tvoice\tbest\tscore\tlead\tdoubtful\n");
        foreach (var p in snapshot)
            text.Append(p.Phrase).Append('\t').Append(p.Voice?.ToString("N") ?? "-").Append('\t').Append(p.Best?.ToString("N") ?? "-").Append('\t')
                .Append(p.Score.ToString("R", CultureInfo.InvariantCulture)).Append('\t').Append(p.Lead.ToString("R", CultureInfo.InvariantCulture)).Append('\t')
                .Append(p.Doubtful ? '1' : '0').Append('\n');
        File.WriteAllText(Path.Combine(evidence, "recognition.tsv"), text.ToString());
        times.AppendLine(CultureInfo.InvariantCulture, $"recognized {snapshot.Count(p => p.Voice is not null)}, doubtful {snapshot.Count(p => p.Doubtful)}");
        File.WriteAllText(Path.Combine(evidence, "recognition-times.txt"), times.ToString());
        Console.Write(times);
        return 0;
    }

    /// <summary><c>--live-fix-copy-identities project.db</c>: the large copy (<c>.local/big-perf/make_big.py</c>) gives each repeated file a
    /// made-up audio hash, so its stored preparation no longer matched what it depends on and the file was never recognized. Its
    /// preparation takes the identity this Clipper works out for it, so every copy counts as prepared. Prints what it changed.</summary>
    public static int FixCopyIdentities(string database)
    {
        var models = string.Concat(Engine.Infrastructure.Models.ModelCatalog.LoadEmbedded().Packages
            .Where(p => p.Id is "audio.transcription" or "audio.voices" or "audio.sounds").Select(p => p.Fingerprint));
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={database}");
        connection.Open();
        var sources = new Dictionary<string, (string Kind, string? Language, long? Start, long? End)>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT id, kind, manual_language, range_start_ms, range_end_ms FROM sources;";
            using var reader = command.ExecuteReader();
            while (reader.Read())
                sources[reader.GetString(0)] = (reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2),
                    reader.IsDBNull(3) ? null : reader.GetInt64(3), reader.IsDBNull(4) ? null : reader.GetInt64(4));
        }
        var rows = new List<(string Id, string Identity, string Stored)>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT i.id, i.source_id, i.audio_sha256, i.manual_language, i.detected_language, p.identity
                FROM source_items i JOIN preparations p ON p.item_id = i.id WHERE i.audio_sha256 IS NOT NULL;
                """;
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var source = sources[reader.GetString(1)];
                var (start, end) = source.Kind == "Folder" ? ((long?)null, (long?)null) : (source.Start, source.End);
                var language = (reader.IsDBNull(3) ? null : reader.GetString(3)) ?? source.Language ?? (reader.IsDBNull(4) ? null : reader.GetString(4));
                rows.Add((reader.GetString(0), Engine.Domain.VoiceRules.PreparationIdentity(reader.GetString(2), start, end, language, models), reader.GetString(5)));
            }
        }
        var matching = rows.Count(r => r.Identity == r.Stored);
        Console.WriteLine($"{rows.Count} prepared files, {matching} already match");
        if (matching == 0) { Console.WriteLine("no file matches: the formula is not this Clipper's; nothing changed"); return 1; }
        using var transaction = connection.BeginTransaction();
        var changed = 0;
        foreach (var row in rows.Where(r => r.Identity != r.Stored))
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "UPDATE preparations SET identity = $identity WHERE item_id = $id;";
            command.Parameters.AddWithValue("$identity", row.Identity);
            command.Parameters.AddWithValue("$id", row.Id);
            changed += command.ExecuteNonQuery();
        }
        transaction.Commit();
        Console.WriteLine($"{changed} preparations given their identity");
        return 0;
    }

    /// <summary><c>--live-kernel</c>: the rejection kernel alone on random fingerprints, one thread and every thread.</summary>
    public static int Kernel()
    {
        var random = new Random(3);
        float[] Vector() => Engine.Domain.VoiceMath.Normalize(Enumerable.Range(0, 192).Select(_ => (float)(random.NextDouble() * 2 - 1)).ToArray());
        var set = new Engine.Domain.FingerprintSet(Enumerable.Range(0, 1080).Select(_ => Vector()).ToList());
        var phrases = Enumerable.Range(0, 40_000).Select(_ => Vector()).ToArray();
        var scratch = new float[set.ScratchLength];
        double sink = 0;
        foreach (var p in phrases.Take(2000)) sink += set.Max(p, scratch);
        var watch = Stopwatch.StartNew();
        foreach (var p in phrases) sink += set.Max(p, scratch);
        var one = watch.Elapsed.TotalMilliseconds;
        watch.Restart();
        Parallel.For(0, phrases.Length / 500, () => new float[set.ScratchLength], (c, _, buffer) =>
        {
            for (var i = c * 500; i < c * 500 + 500; i++) set.Max(phrases[i], buffer);
            return buffer;
        }, _ => { });
        var all = watch.Elapsed.TotalMilliseconds;
        var four = new float[4 * set.ScratchLength];
        var results = new double[4];
        watch.Restart();
        for (var i = 0; i + 4 <= phrases.Length; i += 4) set.Max4(phrases[i], phrases[i + 1], phrases[i + 2], phrases[i + 3], results, four);
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"four at a time, one thread: {watch.Elapsed.TotalMilliseconds * 1000 / phrases.Length:0.00} µs a phrase"));
        watch.Restart();
        Parallel.For(0, phrases.Length / 500, () => new float[4 * set.ScratchLength], (c, _, buffer) =>
        {
            var r = new double[4];
            for (var i = c * 500; i < c * 500 + 500; i += 4) set.Max4(phrases[i], phrases[i + 1], phrases[i + 2], phrases[i + 3], r, buffer);
            return buffer;
        }, _ => { });
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"four at a time, every thread: {watch.Elapsed.TotalMilliseconds * 1000 / phrases.Length:0.00} µs a phrase"));
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"one thread: {one * 1000 / phrases.Length:0.00} µs a phrase; every thread: {all * 1000 / phrases.Length:0.00} µs a phrase ({sink:0})"));
        return 0;
    }

    public static int Compare(string before, string after, string output)
    {
        static Dictionary<string, string[]> Read(string path) =>
            File.ReadLines(path).Skip(1).Select(l => l.Split('\t')).ToDictionary(f => f[0], StringComparer.Ordinal);
        var a = Read(before);
        var b = Read(after);
        var report = new StringBuilder();
        int changed = 0, missing = 0, exact = 0;
        double scoreMax = 0, leadMax = 0;
        foreach (var (id, x) in a)
        {
            if (!b.TryGetValue(id, out var y)) { missing++; report.AppendLine(CultureInfo.InvariantCulture, $"missing after: {id}"); continue; }
            if (x[1] != y[1] || x[2] != y[2] || x[5] != y[5])
            {
                changed++;
                report.AppendLine(CultureInfo.InvariantCulture, $"changed {id}: voice {x[1]}→{y[1]}, likeliest {x[2]}→{y[2]}, doubtful {x[5]}→{y[5]}, score {x[3]}→{y[3]}, lead {x[4]}→{y[4]}");
            }
            if (x[3] == y[3] && x[4] == y[4]) exact++;
            if (double.TryParse(x[3], CultureInfo.InvariantCulture, out var s1) && double.TryParse(y[3], CultureInfo.InvariantCulture, out var s2) && !double.IsNaN(s1))
                scoreMax = Math.Max(scoreMax, Math.Abs(s1 - s2));
            if (double.TryParse(x[4], CultureInfo.InvariantCulture, out var l1) && double.TryParse(y[4], CultureInfo.InvariantCulture, out var l2) && !double.IsNaN(l1))
                leadMax = Math.Max(leadMax, Math.Abs(l1 - l2));
        }
        var extra = b.Keys.Count(k => !a.ContainsKey(k));
        var summary = $"phrases {a.Count} before, {b.Count} after; changed {changed}; missing after {missing}; new after {extra}; " +
            $"score and lead equal to the last digit {exact}; largest score change {scoreMax:R}; largest lead change {leadMax:R}";
        File.WriteAllText(output, summary + "\n" + report);
        Console.WriteLine(summary);
        return changed == 0 && missing == 0 && extra == 0 ? 0 : 1;
    }
}
