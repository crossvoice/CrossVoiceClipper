using System.Buffers.Binary;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>D234: the phrases' style (pitch and the rest, on synthetic tones), the per-project classifier and its threshold on
/// synthetic separable and inseparable answers, its rule inside recognition (a doubtful phrase becomes a character only when
/// the classifier is sure of one; its «none» never rejects; below the minimum, or with one character, nothing changes), the
/// migration of a project from before it, and the background worker that works out the styles of a prepared project.</summary>
static class VoiceStyleTests
{
    // ------------------------------------------------------------------ synthetic audio

    /// <summary>A voiced sound: ten harmonics of <paramref name="hz"/> falling off, like a vowel.</summary>
    static float[] Tone(double hz, double seconds, double amplitude = 0.1)
    {
        var samples = new float[(int)(seconds * VoiceStyle.SampleRate)];
        for (var i = 0; i < samples.Length; i++)
        {
            var t = i / (double)VoiceStyle.SampleRate;
            double v = 0;
            for (var h = 1; h <= 10; h++) v += Math.Pow(0.7, h - 1) * Math.Sin(2 * Math.PI * h * hz * t);
            samples[i] = (float)(amplitude * v);
        }
        return samples;
    }

    static float[] Sine(double hz, double seconds) =>
        Enumerable.Range(0, (int)(seconds * VoiceStyle.SampleRate)).Select(i => (float)(0.5 * Math.Sin(2 * Math.PI * hz * i / VoiceStyle.SampleRate))).ToArray();

    static float[] Noise(double seconds, int seed)
    {
        var random = new Random(seed);
        return Enumerable.Range(0, (int)(seconds * VoiceStyle.SampleRate)).Select(_ => (float)(random.NextDouble() - 0.5) * 0.2f).ToArray();
    }

    /// <summary>A 16 kHz mono 32-bit float WAV, as FFmpeg writes for the worker.</summary>
    internal static void WriteWav(string path, float[] samples)
    {
        var data = samples.Length * 4;
        var bytes = new byte[44 + data];
        "RIFF"u8.CopyTo(bytes);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4), 36 + data);
        "WAVE"u8.CopyTo(bytes.AsSpan(8));
        "fmt "u8.CopyTo(bytes.AsSpan(12));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(16), 16);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(20), 3);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(22), 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(24), VoiceStyle.SampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(28), VoiceStyle.SampleRate * 4);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(32), 4);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(34), 32);
        "data"u8.CopyTo(bytes.AsSpan(36));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(40), data);
        Buffer.BlockCopy(samples, 0, bytes, 44, data);
        File.WriteAllBytes(path, bytes);
    }

    static double Semitones(double hz) => 12 * Math.Log2(hz / 100);

    // ------------------------------------------------------------------ synthetic answers

    /// <summary>A style: the pitch (first value) of the voice, with a little spread, and noise elsewhere.</summary>
    static float[] StyleOf(double pitch, Random random, double spread = 0.5)
    {
        var style = new float[VoiceStyle.Count];
        for (var i = 0; i < style.Length; i++) style[i] = (float)Gaussian(random);
        style[0] = (float)(pitch + spread * Gaussian(random));
        return style;
    }

    static double Gaussian(Random random) => Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());

    static float[] Mix(float[] a, double wa, float[] b, double wb)
    {
        var v = new float[a.Length];
        for (var i = 0; i < v.Length; i++) v[i] = (float)(wa * a[i] + wb * b[i]);
        return VoiceMath.Normalize(v);
    }

    /// <summary>One actor's two characters: fingerprints close to each other (a shared voice), told apart by pitch; and
    /// strangers for «No es de la lista».</summary>
    sealed class Actor(int seed)
    {
        readonly Random _random = new(seed);
        static readonly float[] Shared = VoiceTests.FakePreparer.Voice("actor", 1, 0);
        public static readonly Guid A = Guid.Parse("00000000-0000-0000-0000-00000000000a");
        public static readonly Guid B = Guid.Parse("00000000-0000-0000-0000-00000000000b");

        public (float[] Vector, float[] Style) Phrase(string who, int n) => who switch
        {
            "A" => (Mix(Shared, 1, VoiceTests.FakePreparer.Voice("A", n, 2.2), 0.45), StyleOf(12, _random)),
            "B" => (Mix(Shared, 1, VoiceTests.FakePreparer.Voice("B", n, 2.2), 0.45), StyleOf(21, _random)),
            _ => (Mix(Shared, 0.3, VoiceTests.FakePreparer.Voice("stranger" + n % 5, n, 0.8), 1), StyleOf(8, _random, 2)),
        };

        public List<ClassifierSample> Samples(int perClass, int files, bool separable = true)
        {
            var samples = new List<ClassifierSample>();
            var groups = Enumerable.Range(0, files).Select(i => Guid.Parse($"00000000-0000-0000-0001-{i:000000000000}")).ToList();
            for (var k = 0; k < perClass; k++)
                foreach (var who in new[] { "A", "B", "X" })
                {
                    var (vector, style) = Phrase(who, 100 + k);
                    Guid? voice = who switch { "A" => A, "B" => B, _ => null };
                    if (!separable) voice = _random.Next(3) switch { 0 => A, 1 => B, _ => null };
                    // Every file holds answers of every class.
                    samples.Add(new ClassifierSample(vector, style, voice, groups[(k + samples.Count) % files]));
                }
            return samples;
        }
    }

    public static void Register(TestRunner t)
    {
        t.Add("voice style: pitch of 200 and 340 Hz voices, periodicity, spectrum and MFCCs, NaN when too short (D234)", () =>
        {
            var low = VoiceStyle.Compute(Tone(200, 1.5));
            var high = VoiceStyle.Compute(Tone(340, 1.5));
            Assert.Equal(VoiceStyle.Count, low.Length, "36 values");
            Assert.True(Math.Abs(low[0] - Semitones(200)) < 0.2, $"200 Hz is {Semitones(200):0.00} st: {low[0]:0.00}");
            Assert.True(Math.Abs(high[0] - Semitones(340)) < 0.2, $"340 Hz is {Semitones(340):0.00} st: {high[0]:0.00}");
            Assert.True(Math.Abs(low[1] - low[2]) < 0.3 && low[3] < 0.3 && low[4] < 0.1, $"a steady pitch: p10 {low[1]}, p90 {low[2]}, range {low[3]}, jump {low[4]}");
            Assert.True(low[5] > 0.9 && high[5] > 0.9 && low[6] > 0.9, $"voiced {low[5]}/{high[5]}, periodic {low[6]}");
            Assert.True(low.All(float.IsFinite) && high.All(float.IsFinite), "every value measured");
            Assert.True(VoiceStyle.Compute(Tone(200, 1.5)).SequenceEqual(low), "deterministic");

            var noise = VoiceStyle.Compute(Noise(1.5, 3));
            Assert.True(noise[5] < 0.2 && noise[6] < 0.6, $"noise is neither voiced ({noise[5]}) nor periodic ({noise[6]})");
            var tone1k = VoiceStyle.Compute(Sine(1000, 1));
            var tone4k = VoiceStyle.Compute(Sine(4000, 1));
            Assert.True(Math.Abs(tone1k[7] - 1000) < 30 && tone1k[9] < 0.01, $"1 kHz: centroid {tone1k[7]}, above 3 kHz {tone1k[9]}");
            Assert.True(Math.Abs(tone4k[7] - 4000) < 30 && tone4k[9] > 0.99, $"4 kHz: centroid {tone4k[7]}, above 3 kHz {tone4k[9]}");
            Assert.True(tone4k[8] > tone1k[8], $"a higher tone tilts up: {tone1k[8]} < {tone4k[8]}");
            Assert.True(VoiceStyle.Compute(Tone(200, 0.03)).All(float.IsNaN), "shorter than one frame: nothing measured");
            Assert.True(VoiceStyle.Compute(new float[16000]) is var silent && float.IsNaN(silent[0]) && silent[5] == 0, "silence has no pitch");
        });

        t.Add("voice style: the worker's WAV is read at the phrase's samples", () =>
        {
            using var temp = new TempDir();
            var path = Path.Combine(temp.Path, "w.wav");
            WriteWav(path, [.. Tone(200, 1.0), .. Tone(340, 1.0)]);
            using var stream = File.OpenRead(path);
            var notWav = Path.Combine(temp.Path, "text.wav");
            var data = VoiceStyle.FloatWav(stream);
            Assert.Equal(32000L * 4, data.Length, "the data chunk");
            // The WAV starts 5 s into the file.
            var second = VoiceStyle.Compute(VoiceStyle.Samples(stream, data, 5000, 6000, 7000));
            Assert.True(Math.Abs(second[0] - Semitones(340)) < 0.2, $"the second second is 340 Hz: {second[0]}");
            Assert.Equal(0, VoiceStyle.Samples(stream, data, 5000, 8000, 9000).Length, "past the end");
            File.WriteAllText(notWav, "AUDIO x 1000 0");
            using var text = File.OpenRead(notWav);
            Assert.True(Throws<InvalidDataException>(() => VoiceStyle.FloatWav(text)), "a text file is not a WAV");
        });

        t.Add("voice classifier: separable answers train it, sure from the fixed threshold (D237); deterministic", () =>
        {
            var samples = new Actor(1).Samples(20, 6);
            var characters = new[] { Actor.A, Actor.B };
            var classifier = VoiceClassifier.Train(samples, characters);
            Assert.True(classifier is not null, "trained");
            Assert.True(classifier!.Threshold == VoiceClassifier.FixedThreshold, $"threshold {classifier.Threshold}");
            Assert.Equal(3, classifier.Classes.Count, "two characters and none");
            var fresh = new Actor(2);
            int right = 0, wrong = 0;
            for (var n = 0; n < 60; n++)
                foreach (var (who, id) in new[] { ("A", (Guid?)Actor.A), ("B", Actor.B), ("X", null) })
                {
                    var (vector, style) = fresh.Phrase(who, 500 + n);
                    var decided = classifier.Decide(vector, style);
                    if (decided is null) continue;
                    if (decided == id) right++;
                    else wrong++;
                }
            Assert.True(right >= 100 && wrong <= 2, $"fresh phrases: {right} right, {wrong} wrong");
            var again = VoiceClassifier.Train(samples, characters)!;
            var (v0, s0) = fresh.Phrase("A", 1);
            var row = v0.Select(x => (double)x).Concat(s0.Select(x => (double)x)).ToArray();
            Assert.True(again.Threshold == classifier.Threshold && again.Probabilities(row).SequenceEqual(classifier.Probabilities(row)), "the same answers give the same classifier");
            Assert.True(Math.Abs(classifier.Probabilities(row).Sum() - 1) < 1e-9, "probabilities sum to one");
            // A missing style value is the training median, not a failure.
            var withGap = (float[])s0.Clone();
            withGap[3] = float.NaN;
            Assert.Equal(classifier.Decide(v0, s0), classifier.Decide(v0, withGap), "a value that could not be measured is the training median");
        });

        t.Add("voice classifier: answers that say nothing decide little (D237), and too few answers keep it out", () =>
        {
            var characters = new[] { Actor.A, Actor.B };
            var noise = VoiceClassifier.Train(new Actor(3).Samples(20, 6, separable: false), characters);
            if (noise is not null)
            {
                var fresh = new Actor(4);
                var decided = Enumerable.Range(0, 100).Count(n => fresh.Phrase(new[] { "A", "B", "X" }[n % 3], 700 + n) is var p && noise.Decide(p.Vector, p.Style) is not null);
                // D237: with the fixed threshold nothing keeps such a classifier out any more (D234's cross-validation did); it stays
                // far from deciding what it does with real answers, and the rule acts only on phrases recognition finds doubtful.
                Assert.True(decided <= 25, $"labels unrelated to the voices: {decided} of 100 decided at {noise.Threshold}");
            }
            var all = new Actor(5).Samples(20, 6);
            List<ClassifierSample> Keep(int perCharacter, int others) =>
                all.Where(s => s.Voice == Actor.A).Take(perCharacter).Concat(all.Where(s => s.Voice == Actor.B).Take(perCharacter))
                    .Concat(all.Where(s => s.Voice is null).Take(others)).ToList();
            Assert.True(VoiceClassifier.Train(Keep(VoiceClassifier.MinAnswers, VoiceClassifier.MinAnswers), characters) is not null, $"{VoiceClassifier.MinAnswers} of each: trained");
            Assert.True(VoiceClassifier.Train(Keep(VoiceClassifier.MinAnswers - 1, 20), characters) is null, "too few answers per character");
            Assert.True(VoiceClassifier.Train(Keep(20, VoiceClassifier.MinAnswers - 1), characters) is null, "too few «No es de la lista»");
            Assert.True(VoiceClassifier.Train(Keep(20, 20), [Actor.A]) is null, "one character recognition can give");
            Assert.True(VoiceClassifier.Train(all.Select(s => s with { Group = Guid.Empty }).ToList(), characters) is null, "answers from a single file");
        });

        t.Add("voice classifier: the rule keeps what recognition decides, turns only doubtful phrases into a character, never rejects", () =>
        {
            var actor = new Actor(6);
            var classifier = VoiceClassifier.Train(actor.Samples(20, 6), [Actor.A, Actor.B])!;
            var a = new VoiceModel(Actor.A, [actor.Phrase("A", 1).Vector, actor.Phrase("A", 2).Vector, actor.Phrase("A", 3).Vector], 0.40, 0.10);
            var (vA, sA) = actor.Phrase("A", 900);
            var (vB, sB) = actor.Phrase("B", 901);
            var (vX, sX) = actor.Phrase("X", 902);
            var doubtful = new VoiceMatch(null, Actor.A, 0.35, 0.02);
            Assert.True(VoiceMatcher.Doubtful(doubtful, a), "the setting: a doubtful phrase");
            Assert.Equal(Actor.A, VoiceClassifier.Combine(doubtful, a, vA, sA, classifier).VoiceId, "doubtful, and surely A: A");
            Assert.Equal(Actor.B, VoiceClassifier.Combine(doubtful, a, vB, sB, classifier).VoiceId, "doubtful for A, and surely B: B (between characters)");
            Assert.Equal(doubtful, VoiceClassifier.Combine(doubtful, a, vX, sX, classifier), "«none» leaves it doubtful, never rejected");
            var recognized = new VoiceMatch(Actor.A, Actor.A, 0.6, 0.2);
            Assert.Equal(recognized, VoiceClassifier.Combine(recognized, a, vB, sB, classifier), "what recognition decides stays");
            var far = new VoiceMatch(null, Actor.A, 0.2, 0.02);
            Assert.Equal(far, VoiceClassifier.Combine(far, a, vA, sA, classifier), "not doubtful: unchanged");
            Assert.Equal(doubtful, VoiceClassifier.Combine(doubtful, a, vA, null, classifier), "no style yet: unchanged");
            Assert.Equal(doubtful, VoiceClassifier.Combine(doubtful, a, vA, sA, null), "no classifier: unchanged");
            Assert.Equal(doubtful, VoiceClassifier.Combine(doubtful, a, vA[..64], sA, classifier), "a fingerprint of another size: unchanged");
        });

        t.Add("voices: with answers and styles, doubtful phrases of one actor's characters become theirs; below the minimum or with one character nothing changes", () =>
        {
            foreach (var (references, characters, expectChange) in new[] { (10, 2, true), (VoiceClassifier.MinAnswers - 1, 2, false), (10, 1, false) })
            {
                using var w = new VoiceTests.World();
                var files = Enumerable.Range(0, 3).Select(f => w.AddFile($"actor{f}", Enumerable.Range(0, 60).Select(i =>
                {
                    var who = new[] { "A", "B", "X" }[i % 3];
                    var start = 5 + i * 4.0;
                    return new VoiceTests.Line(start, start + 1.6, $"line {i} said by {who}", who);
                }).ToList())).ToList();
                w.WaitPrepared(3);
                var folder = w.ProjectFolder;
                var actor = new Actor(7);
                var phrases = ProjectStore.ReadVoices(folder).Phrases.Where(p => p.Vector is not null).ToList();
                string Who(PhraseRecord p) => p.Text.TrimEnd('.')[^1..];
                var styles = new List<(string, float[])>();
                using (var connection = ProjectStore.OpenForTests(folder))
                    foreach (var (p, n) in phrases.Select((p, n) => (p, n)))
                    {
                        var (vector, style) = actor.Phrase(Who(p), n);
                        styles.Add((p.Id, style));
                        using var command = connection.CreateCommand();
                        command.CommandText = "UPDATE phrases SET embedding = $e WHERE id = $id;";
                        command.Parameters.AddWithValue("$e", VoiceMath.ToBytes(vector));
                        command.Parameters.AddWithValue("$id", p.Id);
                        command.ExecuteNonQuery();
                    }
                w.Engine.ForgetRecognition();
                var a = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("A")).Id;
                var b = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("B")).Id;
                // Answers from the first two files, taken from both in turn.
                var answered = phrases.Where(p => p.ItemId != phrases.Last().ItemId).OrderBy(p => p.StartMs).ToList();
                foreach (var p in answered.Where(p => Who(p) == "A").Take(references))
                    w.Engine.SetPhraseLabel(w.Project, p.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, a, null));
                if (characters == 2)
                    foreach (var p in answered.Where(p => Who(p) == "B").Take(references))
                        w.Engine.SetPhraseLabel(w.Project, p.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, b, null));
                foreach (var p in answered.Where(p => Who(p) == "X").Take(10))
                    w.Engine.SetPhraseLabel(w.Project, p.Id, new PhraseLabelRequest(PhraseLabelKind.Other, null, null));
                var before = w.Engine.PhraseMatches(w.Project);
                var securityBefore = w.Engine.GetVoice(w.Project, a).Voice.Security;
                var doubtfulBefore = before.Values.Count(m => m.VoiceId is null && m.BestId is not null);
                Assert.True(doubtfulBefore > 0, "the setting: recognition leaves phrases undecided");

                ProjectStore.SaveStyles(folder, styles);
                w.Engine.ForgetRecognition();
                var after = w.Engine.PhraseMatches(w.Project);
                var byId = phrases.ToDictionary(p => p.Id);
                var name = new Dictionary<Guid, string> { [a] = "A", [b] = "B" };
                int flips = 0, wrong = 0;
                foreach (var (id, then) in before)
                {
                    var now = after[id];
                    if (then.VoiceId is not null) Assert.Equal(then, now, "a phrase recognition decided stays as it was");
                    else if (now.VoiceId is { } v)
                    {
                        flips++;
                        if (name[v] != Who(byId[id])) wrong++;
                        Assert.True(VoiceMatcher.Doubtful(then, new VoiceModel(then.BestId!.Value, [byId[id].Vector!], w.Engine.GetVoice(w.Project, then.BestId.Value).Voice.Strictness.MinSimilarity, 0.1)),
                            "only a doubtful phrase becomes a character");
                    }
                    else Assert.Equal(then, now, "an undecided phrase stays exactly as it was");
                }
                if (expectChange)
                {
                    // At most 2 % wrong among what it decides.
                    Assert.True(flips >= 50 && wrong <= flips * 0.02, $"doubtful phrases became their character: {flips}, {wrong} wrong");
                    Assert.True(before.Where(p => Who(byId[p.Key]) == "X").All(p => after[p.Key].VoiceId == p.Value.VoiceId), "no stranger became a character");
                    Assert.True(w.Engine.GetVoice(w.Project, a).Voice.Security > securityBefore, $"«Clipper ya decide» goes up: {securityBefore} → {w.Engine.GetVoice(w.Project, a).Voice.Security}");
                }
                else Assert.Equal(0, flips, $"nothing changes ({references} answers, {characters} character(s))");
            }
        });

        t.Add("voices: a project from before D234 reads without styles, and its first write adds them (migration 11)", () =>
        {
            using var w = new VoiceTests.World();
            w.AddFile("old", Enumerable.Range(0, 6).Select(i => new VoiceTests.Line(5 + i * 3, 6.5 + i * 3, $"line {i}", "A")).ToList());
            w.WaitPrepared(1);
            var folder = w.ProjectFolder;
            using (var connection = ProjectStore.OpenForTests(folder))
                SqliteStore.Execute(connection, """
                    DROP INDEX phrases_style_missing; ALTER TABLE phrases DROP COLUMN style; ALTER TABLE phrase_labels DROP COLUMN style; ALTER TABLE clips DROP COLUMN model_reason; ALTER TABLE clips DROP COLUMN check_reason; ALTER TABLE voices DROP COLUMN named_on; ALTER TABLE voices DROP COLUMN named_words;
                    DROP TABLE deleted_clips;
                    DELETE FROM schema_migrations WHERE version >= 11;
                    """);
            var phrases = ProjectStore.ReadVoices(folder).Phrases;
            Assert.True(phrases.Count == 6 && phrases.All(p => p.Style is null && p.Vector is not null), "phrases read, without style");
            var missing = ProjectStore.ReadMissingStyles(folder);
            Assert.Equal(6, missing.Values.Sum(l => l.Count), "every phrase with a fingerprint needs its style");
            using (var connection = ProjectStore.OpenForTests(folder))
                Assert.Equal(10, SqliteStore.CurrentVersion(connection), "reading does not migrate it");
            Assert.True(w.Voices().Voices.Count == 0, "the Voices page reads it");
            ProjectStore.SaveStyles(folder, [(phrases[0].Id, Enumerable.Repeat(1f, VoiceStyle.Count).ToArray())]);
            using (var connection = ProjectStore.OpenForTests(folder))
                Assert.Equal(ProjectStore.Migrations.Max(m => m.Version), SqliteStore.CurrentVersion(connection), "the first write migrates it");
            Assert.True(ProjectStore.ReadVoices(folder).Phrases.Single(p => p.Id == phrases[0].Id).Style?[0] == 1f, "the style is stored");
            Assert.Equal(5, ProjectStore.ReadMissingStyles(folder).Values.Sum(l => l.Count), "five left");
            Assert.True(ProjectStore.ReadVoices(folder, withVectors: false).Phrases.All(p => p.Style is null), "without vectors, without styles");
        });

        t.Add("voices: the style worker gives every prepared phrase its style in the background, skips an unreadable file and resumes after a restart", () =>
        {
            using var w = new VoiceTests.World(style: true);
            var lines = Enumerable.Range(0, 12).Select(i =>
            {
                var start = 5 + i * 2.5;
                var who = i % 2 == 0 ? "A" : "B";
                return new VoiceTests.Line(start, start + 1.4, $"line {i} said by {who}", who);
            }).ToList();
            void Audio(string content, double start, double seconds, string wav)
            {
                var id = content.Split(' ')[1];
                var script = w.Preparer.Scripts[id];
                var samples = new float[(int)(seconds * VoiceStyle.SampleRate)];
                var low = Tone(200, 40);
                var high = Tone(340, 40);
                for (var i = 0; i < samples.Length; i++)
                {
                    var t = start + i / (double)VoiceStyle.SampleRate;
                    var line = script.FirstOrDefault(l => t >= l.Start && t < l.End);
                    if (line is not null) samples[i] = (line.Voice == "A" ? low : high)[(int)((t - line.Start) * VoiceStyle.SampleRate)];
                }
                WriteWav(wav, samples);
            }
            // First without readable audio: the file is skipped this session, nothing breaks.
            w.AddFile("styled", lines);
            w.WaitPrepared(1);
            Wait(() => !w.Engine.StyleRunning, "the worker");
            var folder = w.ProjectFolder;
            Assert.Equal(12, ProjectStore.ReadMissingStyles(folder).Values.Sum(l => l.Count), "an unreadable copy leaves its phrases without style");

            // Clipper starts again, the audio reads: the worker resumes by itself when the project opens.
            w.Engine.ShutdownAsync().Wait();
            w.Media.StyleWav = Audio;
            w.Events.Clear();
            w.Engine = w.New();
            w.Engine.OpenProject(w.Project);
            Wait(() => ProjectStore.ReadMissingStyles(folder).Count == 0 && !w.Engine.StyleRunning, "the styles");
            var phrases = ProjectStore.ReadVoices(folder).Phrases;
            foreach (var p in phrases)
            {
                var expected = Semitones(p.Text.EndsWith('A') || p.Text.EndsWith("A.") ? 200 : 340);
                Assert.True(p.Style is { Length: VoiceStyle.Count } s && Math.Abs(s[0] - expected) < 0.3, $"{p.Text}: pitch {p.Style?[0]} for {expected:0.0}");
            }
            Assert.True(w.Events.Any(e => e.Kind == HostEventKinds.VoicesChanged), "the Voices page is told when the styles are in");

            // A file prepared later gets its style too.
            w.AddFile("later", lines.Select(l => l with { Voice = "A", Text = l.Text[..^1] + "A" }).ToList());
            w.WaitPrepared(2);
            Wait(() => ProjectStore.ReadMissingStyles(folder).Count == 0 && !w.Engine.StyleRunning, "the later file's styles");
            Assert.Equal(24, ProjectStore.ReadVoices(folder).Phrases.Count(p => p.Style is not null), "both files have their styles");
        });
    }

    static void Wait(Func<bool> done, string what, int seconds = 30)
    {
        var until = DateTime.UtcNow.AddSeconds(seconds);
        while (!done())
        {
            if (DateTime.UtcNow > until) throw new Exception($"timed out waiting for {what}");
            Thread.Sleep(25);
        }
    }

    static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return true; }
        return false;
    }
}
