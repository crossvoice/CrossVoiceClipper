using System.Buffers.Binary;
using System.Text;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.Tests;

/// <summary>Slice S4: preparation and voices (D13, D15, D85–D88) with a fake preparer whose phrases and
/// voices come from a script: the phrase rules, voice groups, varied samples and recognition; preparing
/// once and again when the range or language changes; one retry after a failure; the samples to assign,
/// references, the single-voice question and files nobody recognizes; characters and their strictness;
/// the migrations; the inference supervisor against a fake process that crashes; the API; and the
/// graphics card choice.</summary>
static partial class VoiceTests
{
    // ------------------------------------------------------------------ fakes

    /// <summary>One scripted phrase of a fake file: where it is, what it says and who says it.</summary>
    internal sealed record Line(double Start, double End, string Text, string Voice);

    /// <summary>A preparer that reads the fake media's «FLAC id start» and answers from a script: the
    /// phrases of that id inside the prepared range, and a fingerprint per voice with a little noise per
    /// phrase, so one voice's phrases resemble each other and other voices' do not.</summary>
    internal sealed class FakePreparer : IVoicePreparer
    {
        public bool Ready { get; set; } = true;
        public readonly Dictionary<string, List<Line>> Scripts = [];
        public int Transcriptions;
        public int Embeddings;
        /// <summary>D312: the lines of an id that only the second pass hears, how many times it ran, and how many times it still fails.</summary>
        public readonly Dictionary<string, List<Line>> Missed = [];
        public int SecondPasses;
        public int FailSecondPass;
        /// <summary>Holds the second pass until it is set, and the languages it was asked with.</summary>
        public TaskCompletionSource? SecondGate { get; set; }
        public readonly List<string?> SecondLanguages = [];
        public int SpansEmbedded;
        public readonly List<string?> Languages = [];
        /// <summary>Failures to throw before succeeding, per id.</summary>
        public readonly Dictionary<string, int> Fail = [];
        /// <summary>Windows' «disk full» to throw before succeeding, per id.</summary>
        public readonly Dictionary<string, int> DiskFull = [];
        public TaskCompletionSource? Gate { get; set; }
        /// <summary>How different one voice's phrases are from each other.</summary>
        public double Noise { get; set; } = 0.45;

        static (string Id, double Offset) Read(string wav)
        {
            var parts = File.ReadAllText(wav).Split(' ');
            return (parts[1], double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture));
        }

        public async Task<Transcript> TranscribeAsync(string wav, string? language, double seconds, Action<double> progress, CancellationToken cancellation)
        {
            Interlocked.Increment(ref Transcriptions);
            lock (Languages) Languages.Add(language);
            var (id, offset) = Read(wav);
            if (Gate is { } gate) await gate.Task.WaitAsync(cancellation);
            lock (Fail)
                if (Fail.TryGetValue(id, out var left) && left > 0)
                {
                    Fail[id] = left - 1;
                    throw new ClipperException(ErrorCodes.PreparationFailed, "fake: the inference process exited", ClipperException.Arg("reason", "exited"));
                }
            lock (DiskFull)
                if (DiskFull.TryGetValue(id, out var full) && full > 0)
                {
                    DiskFull[id] = full - 1;
                    throw new IOException("There is not enough space on the disk.", unchecked((int)0x80070070));
                }
            progress(0.5);
            var lines = Scripts.GetValueOrDefault(id) ?? [];
            var segments = lines.Where(l => l.Start >= offset && l.End <= offset + seconds).Select(l =>
            {
                var words = l.Text.Split(' ');
                var step = (l.End - l.Start) / words.Length;
                return new TranscriptSegment(l.Start - offset, l.End - offset, l.Text, -0.2,
                    words.Select((w, i) => new TranscriptWord(l.Start - offset + i * step, l.Start - offset + (i + 1) * step - 0.01,
                        " " + w + (i == words.Length - 1 ? "." : ""), 0.9)).ToList());
            }).ToList();
            return new Transcript(language ?? "en", seconds, segments);
        }

        /// <summary>Answers with everything there is in the windows, as Whisper does: the lines already heard and the missed ones.</summary>
        public async Task<Transcript> TranscribeWindowsAsync(string wav, string? language, double seconds, IReadOnlyList<(double Start, double End)> windows,
            Action<double> progress, CancellationToken cancellation)
        {
            Interlocked.Increment(ref SecondPasses);
            lock (SecondLanguages) SecondLanguages.Add(language);
            if (SecondGate is { } held) await held.Task.WaitAsync(cancellation);
            if (Interlocked.Decrement(ref FailSecondPass) >= 0)
                throw new ClipperException(ErrorCodes.PreparationFailed, "fake: the inference process exited", ClipperException.Arg("reason", "exited"));
            var (id, offset) = Read(wav);
            var segments = windows.Select(window =>
            {
                var words = (Scripts.GetValueOrDefault(id) ?? []).Concat(Missed.GetValueOrDefault(id) ?? []).OrderBy(l => l.Start).SelectMany(l =>
                {
                    var texts = l.Text.Split(' ');
                    var step = (l.End - l.Start) / texts.Length;
                    return texts.Select((w, i) => new TranscriptWord(l.Start - offset + i * step, l.Start - offset + (i + 1) * step - 0.01,
                        " " + w + (i == texts.Length - 1 ? "." : ""), 0.9));
                }).Where(w => w.Start >= window.Start && w.End <= window.End).ToList();
                return new TranscriptSegment(window.Start, window.End, "", -0.2, words);
            }).ToList();
            return new Transcript(language ?? "es", seconds, segments);
        }

        public Task<IReadOnlyList<float[]?>> EmbedAsync(string wav, IReadOnlyList<(double Start, double End)> spans, Action<double> progress, CancellationToken cancellation)
        {
            Interlocked.Increment(ref Embeddings);
            Interlocked.Add(ref SpansEmbedded, spans.Count);
            var (id, offset) = Read(wav);
            var lines = (Scripts.GetValueOrDefault(id) ?? []).Concat(Missed.GetValueOrDefault(id) ?? []).ToList();
            IReadOnlyList<float[]?> vectors = spans.Select(span =>
            {
                var middle = offset + (span.Start + span.End) / 2;
                var line = lines.First(l => middle >= l.Start - 0.05 && middle <= l.End + 0.05);
                return (float[]?)Voice(line.Voice, (int)(line.Start * 10), Noise);
            }).ToList();
            return Task.FromResult(vectors);
        }

        /// <summary>A voice's fingerprint: a fixed direction per voice plus a little noise per phrase. D278: «A*B» is one actor's other
        /// voice, A's direction blended with B's, so it resembles A without being A.</summary>
        public static float[] Voice(string voice, int seed, double noise = 0.45)
        {
            if (voice.Split('*') is [var first, var second])
            {
                var a = Voice(first, 0, 0);
                var b = Voice(second, 0, 0);
                var noiseRandom = new Random(seed * 7919 + voice.Length);
                var blend = new float[a.Length];
                for (var i = 0; i < blend.Length; i++)
                    blend[i] = (float)((0.35 * a[i] + 0.94 * b[i]) * Math.Sqrt(a.Length) + noise * Gaussian(noiseRandom));
                return VoiceMath.Normalize(blend);
            }
            var baseRandom = new Random(voice.Aggregate(17, (h, c) => h * 31 + c));
            var phraseRandom = new Random(seed * 7919 + voice.Length);
            var vector = new float[192];
            for (var i = 0; i < vector.Length; i++)
                vector[i] = (float)(Gaussian(baseRandom) + noise * Gaussian(phraseRandom));
            return VoiceMath.Normalize(vector);
        }

        static double Gaussian(Random random) =>
            Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
    }

    /// <summary>A script: phrases every <paramref name="every"/> seconds, each voice taking its turn by weight.</summary>
    static List<Line> Script(int count, double every, params (string Voice, int Weight)[] voices)
    {
        var turns = voices.SelectMany(v => Enumerable.Repeat(v.Voice, v.Weight)).ToList();
        return Enumerable.Range(0, count).Select(i =>
        {
            var start = 5 + i * every;
            var length = 1.2 + (i % 4) * 0.6;
            return new Line(start, start + length, $"line {i} said by {turns[i % turns.Count]}".Replace(' ', ' '), turns[i % turns.Count]);
        }).ToList();
    }

    internal sealed class World : IDisposable
    {
        public readonly TempDir Temp = new();
        public readonly FakeRecycleBin Bin;
        public readonly ManualTime Time = new(new DateTimeOffset(2026, 11, 19, 10, 0, 0, TimeSpan.Zero));
        public readonly AcquisitionTests.FakeMedia Media = new();
        public readonly AcquisitionTests.FakeLanguage Language = new();
        public readonly AcquisitionTests.FakeLinks Links = new();
        public readonly FakePreparer Preparer = new();
        /// <summary>S8: exports encode with a fake and go to the test's own folder, never to the user's Documents.</summary>
        public readonly ExportTests.FakeEncoder Encoder = new();
        public readonly List<HostEventDto> Events = [];
        public ClipperEngine Engine;
        public Guid Project;

        readonly ExtractionOptions? _extraction;
        readonly ISoundDetector? _sounds;
        /// <summary>D234: the style worker, off unless a test asks for it.</summary>
        readonly bool _style;
        /// <summary>M8: the assistant with a fake language model.</summary>
        readonly AssistantOptions? _assistant;

        public World(bool open = true, IVoicePreparer? preparer = null, ExtractionOptions? extraction = null, ISoundDetector? sounds = null, bool style = false,
            AssistantOptions? assistant = null)
        {
            _extraction = extraction;
            _assistant = assistant;
            _sounds = sounds;
            _style = style;
            Bin = new FakeRecycleBin(Temp.Sub("bin"));
            Engine = New(preparer);
            Engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, Library));
            Project = Engine.CreateProject("Mandalorian", "game-communication").Id;
            if (open) Engine.OpenProject(Project);
            Directory.CreateDirectory(Originals);
        }

        public string Data => Temp.Sub("data");
        public string Library => Temp.Sub("Biblioteca");
        public string Originals => Temp.Sub("Originales");
        public string ProjectFolder => Engine.GetProject(Project).FolderPath;

        public ClipperEngine New(IVoicePreparer? preparer = null)
        {
            var engine = new ClipperEngine(new EngineOptions
            {
                DataDirectory = Data, Time = Time, RecycleBin = Bin,
                Models = TestPc.Models(),
                Sources = new SourcesOptions { Media = Media, Language = Language, Links = Links, DiskRetry = TimeSpan.FromMilliseconds(200) },
                Voices = new VoicesOptions { Preparer = preparer ?? Preparer, RetryDelay = TimeSpan.FromMilliseconds(50), SoundDetector = _sounds, StyleBackfill = _style },
                Extraction = _extraction ?? new ExtractionOptions(),
                Exports = new ExportOptions { Encoder = Encoder, DefaultFolder = Temp.Sub("Exportaciones") },
                Assistant = _assistant ?? new AssistantOptions(),
            });
            engine.EventRaised += e => { lock (Events) Events.Add(e); };
            return engine;
        }

        /// <summary>Adds a file whose fake audio id is <paramref name="id"/> and whose phrases follow <paramref name="lines"/>.</summary>
        public Guid AddFile(string id, List<Line> lines, long durationMs = 600_000)
        {
            Preparer.Scripts[id] = lines;
            var path = Path.Combine(Originals, id + ".mkv");
            File.WriteAllText(path, AcquisitionTests.FakeMedia.Content(id, durationMs));
            return Engine.AddSources(Project, new SourceAddRequest(SourceKind.File, [path], null)).Added.Single();
        }

        public ProjectSourcesDto Sources() => Engine.GetSources(Project);
        public ProjectVoicesDto Voices(int pool = 24, Guid? item = null) => Engine.GetVoices(Project, pool, item);
        public SourceItemDto Item(Guid sourceId) => Sources().Sources.First(s => s.Id == sourceId).Items.Single();

        public ProjectSourcesDto WaitFor(Func<ProjectSourcesDto, bool> done, string what, int seconds = 15)
        {
            var until = DateTime.UtcNow.AddSeconds(seconds);
            while (true)
            {
                var sources = Sources();
                if (done(sources)) return sources;
                if (DateTime.UtcNow > until)
                    throw new Exception($"timed out waiting for {what}: " + string.Join("; ", sources.Sources.SelectMany(s => s.Items)
                        .Select(i => $"{i.Name} {i.State} {i.Preparation} {i.PreparationErrorCode}")));
                Thread.Sleep(25);
            }
        }

        public ProjectSourcesDto WaitPrepared(int count) =>
            WaitFor(s => s.Sources.SelectMany(x => x.Items).Count(i => i.Preparation == PreparationState.Prepared) == count, $"{count} prepared files");

        public void Dispose()
        {
            Engine.ShutdownAsync().Wait(TimeSpan.FromSeconds(10));
            Temp.Dispose();
        }
    }

    /// <summary>Who says a scripted phrase («line 3 said by Cara.» → Cara).</summary>
    internal static string Speaker(PhraseDto phrase)
    {
        var text = phrase.Text.TrimEnd('.');
        return text[(text.LastIndexOf("said by ", StringComparison.Ordinal) + "said by ".Length)..];
    }

    /// <summary>Confirms the first <paramref name="count"/> unlabeled pool samples of <paramref name="voice"/>
    /// (by the script's truth) as that character's references.</summary>
    static void Confirm(World w, Guid voiceId, string voice, int count)
    {
        var done = 0;
        foreach (var sample in w.Voices(200).Pool.Where(p => p.Label is null))
        {
            if (done == count) break;
            if (!sample.Text.TrimEnd('.').EndsWith("said by " + voice, StringComparison.Ordinal)) continue;
            w.Engine.SetPhraseLabel(w.Project, sample.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, voiceId, null));
            done++;
        }
        Assert.Equal(count, done, $"{count} samples of {voice} to confirm");
    }

    public static void Register(TestRunner t)
    {
        RegisterRules(t);
        RegisterPreparation(t);
        RegisterVoices(t);
        RegisterInfrastructure(t);
    }

    // ------------------------------------------------------------------ rules

    static void RegisterRules(TestRunner t)
    {
        t.Add("voices: phrases split on pauses, sentence ends and long runs, within 0.12–10 s (prototype)", () =>
        {
            TranscriptWord W(double s, double e, string text) => new(s, e, text, 0.9);
            var transcript = new Transcript("en", 60, [
                new TranscriptSegment(0, 20, "", -0.3, [
                    W(0.0, 0.4, " Stay"), W(0.45, 0.9, " close."), W(0.95, 1.3, " Now"), W(1.32, 1.6, " move"),   // sentence end with a gap of 0.05
                    W(2.2, 2.6, " go"),                                                                              // pause of 0.6
                    W(3.1, 3.15, " x"),                                                                              // 0.05 s: too short
                    W(4.0, 5.0, " a"), W(5.0, 7.0, " b"), W(7.0, 9.0, " c"), W(9.0, 12.6, " d"),                     // runs past 8.5 s
                ]),
            ]);
            var phrases = VoiceRules.Split(transcript);
            Assert.Equal("Stay close.|Now move|go|a b c|d", string.Join("|", phrases.Select(p => p.Text)), "phrases");
            Assert.True(phrases.All(p => p.End - p.Start is >= VoiceRules.MinPhrase and <= VoiceRules.MaxPhrase), "lengths");
            Assert.Equal(VoiceRules.PhraseId("abc", 1000, 2000), VoiceRules.PhraseId("abc", 1000, 2000), "a phrase id depends only on the audio and the span");
            Assert.True(VoiceRules.PhraseId("abc", 1000, 2000) != VoiceRules.PhraseId("abd", 1000, 2000), "another audio, another id");
        });

        t.Add("voices: average-linkage groups match the full tree, and one voice is one group at 0.80 (D85 measured)", () =>
        {
            var random = new Random(5);
            var vectors = Enumerable.Range(0, 60).Select(i => FakePreparer.Voice(i % 3 == 0 ? "A" : i % 3 == 1 ? "B" : "C", i, random.NextDouble() + 0.3)).ToList();
            foreach (var threshold in new[] { 0.3, 0.48, 0.6, 0.8 })
                Assert.Equal(string.Join(",", NaiveAverage(vectors, threshold)), string.Join(",", VoiceGrouping.Group(vectors, threshold)),
                    $"nearest-neighbour chain equals the naive average linkage at {threshold}");
            var one = Enumerable.Range(0, 30).Select(i => FakePreparer.Voice("Squire", i, 1.0)).ToList();
            var durations = one.Select(_ => 2.0).ToList();
            Assert.True(VoiceGrouping.LargestShare(VoiceGrouping.Group(one, VoiceRules.SingleVoiceDistance), durations) >= VoiceRules.SingleVoiceShare,
                "a single noisy voice is one group at 0.80");
            var two = one.Take(18).Concat(Enumerable.Range(0, 12).Select(i => FakePreparer.Voice("Cara", i, 1.0))).ToList();
            Assert.True(VoiceGrouping.LargestShare(VoiceGrouping.Group(two, VoiceRules.SingleVoiceDistance), durations) < VoiceRules.SingleVoiceShare,
                "two voices 60/40 are not one");
        });

        t.Add("voices: varied samples cover every voice group, short second picks, 12 s apart, then the longest (D87 point 3)", () =>
        {
            var candidates = new List<SampleCandidate>();
            for (var i = 0; i < 40; i++)
            {
                var voice = i % 4 == 3 ? "B" : "A";
                var length = i % 5 == 1 ? 1.0 : 2.5;
                candidates.Add(new SampleCandidate(i, i * 15, i * 15 + length, FakePreparer.Voice(voice, i, 0.3), Unstable: i == 7, Group: voice == "A" ? 0 : 1));
            }
            candidates.Add(new SampleCandidate(40, 700, 708, FakePreparer.Voice("A", 40, 0.3), false, 0)); // 8 s: too long for a sample
            var ranked = SampleRanking.Rank(candidates);
            var first = ranked.Take(6).Select(i => candidates[i]).ToList();
            Assert.True(first.Any(c => c.Group == 1) && first.Count(c => c.Group == 0) == 3, "both groups, three of the larger");
            Assert.True(!ranked.Contains(7) && !ranked.Contains(40), "no mixed or too long phrase");
            Assert.True(first.Where(c => c.Group == 0).Skip(1).First().End - first.Where(c => c.Group == 0).Skip(1).First().Start < VoiceRules.SampleShort,
                "the second of a group is a short one");
            var a = first.Where(c => c.Group == 0).ToList();
            Assert.True(a.Zip(a.Skip(1)).All(p => Math.Abs(p.First.Start - p.Second.Start) >= VoiceRules.SampleSpacing), "12 s apart");
            Assert.Equal(candidates.Count(c => !c.Unstable && c.End - c.Start <= VoiceRules.SampleMax), ranked.Count, "every eligible phrase is ranked");
            var rest = ranked.Skip(6).Select(i => candidates[i].End - candidates[i].Start).ToList();
            Assert.True(rest.Zip(rest.Skip(1)).All(p => p.First >= p.Second), "the rest, longest first");
        });

        t.Add("voices: recognition by the centroid, with a minimum of 3 references, the margin and «No es de la lista» (D88)", () =>
        {
            var a = Guid.NewGuid();
            var b = Guid.NewGuid();
            VoiceModel Model(Guid id, string voice, int count) =>
                new(id, Enumerable.Range(0, count).Select(i => FakePreparer.Voice(voice, 100 + i)).ToList(), 0.35, 0.10);
            var phrase = FakePreparer.Voice("Mando", 7);
            Assert.True(VoiceMatcher.Match(phrase, [Model(a, "Mando", 2)], []).VoiceId is null, "two references do not recognize (D87 point 5)");
            var match = VoiceMatcher.Match(phrase, [Model(a, "Mando", 3), Model(b, "Cara", 3)], []);
            Assert.Equal(a, match.VoiceId, "three references recognize, and the other voice is far behind");
            Assert.True(VoiceMatcher.Match(FakePreparer.Voice("Stranger", 1), [Model(a, "Mando", 3), Model(b, "Cara", 3)], []).VoiceId is null,
                "an unknown voice is nobody's");
            var near = VoiceMatcher.Match(phrase, [Model(a, "Mando", 3)], [FakePreparer.Voice("Mando", 900)]);
            Assert.True(near.VoiceId is null && near.BestId == a, "a «No es de la lista» that sounds like it takes the margin away");
            var strict = new VoiceModel(a, Model(a, "Mando", 3).References, 0.999, 0.10);
            var doubtful = VoiceMatcher.Match(phrase, [strict], []);
            Assert.True(doubtful.VoiceId is null && !VoiceMatcher.Doubtful(doubtful, strict) == (doubtful.BestScore < strict.MinSimilarity - VoiceRules.DoubtfulBand),
                "doubtful means close to the strictness");
        });

        t.Add("voices: a «No» on a character's suggestion counts against that character only, in the lead and the strictness (D237)", () =>
        {
            var a = Guid.NewGuid();
            var b = Guid.NewGuid();
            VoiceModel Model(Guid id, string voice) => new(id, Enumerable.Range(0, 3).Select(i => FakePreparer.Voice(voice, 100 + i)).ToList(), 0.35, 0.10);
            var phrase = FakePreparer.Voice("Mando", 7);
            var models = new[] { Model(a, "Mando"), Model(b, "Cara") };
            var rejection = FakePreparer.Voice("Mando", 900);
            Assert.Equal(a, VoiceMatcher.Match(phrase, models, []).VoiceId, "the setting: Mando recognized");
            Assert.True(VoiceMatcher.Match(phrase, models, [rejection]).VoiceId is null, "«No es de la lista» from the pool holds every character back");
            var againstCara = new Dictionary<Guid, IReadOnlyList<float[]>> { [b] = [rejection] };
            Assert.Equal(a, VoiceMatcher.Match(phrase, models, [], against: againstCara).VoiceId, "a «No» on Cara's suggestion does not hold Mando back");
            var againstMando = new Dictionary<Guid, IReadOnlyList<float[]>> { [a] = [rejection] };
            Assert.True(VoiceMatcher.Match(phrase, models, [], against: againstMando) is { VoiceId: null } m && m.BestId == a, "a «No» on Mando's suggestion still holds Mando back");

            // In the Engine: the same «No» said as «not Mando» or as «none of the list».
            using var w = new World();
            w.Preparer.Noise = 0.9;
            w.AddFile("m1", Script(80, 14, ("Mando", 1), ("Cara", 1)));
            w.WaitPrepared(1);
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando"));
            var cara = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Cara"));
            Confirm(w, mando.Id, "Mando", 4);
            Confirm(w, cara.Id, "Cara", 4);
            var labeled = ProjectStore.ReadVoices(w.ProjectFolder).Labels.Select(l => l.PhraseId).ToHashSet();
            var caraLines = ProjectStore.ReadVoices(w.ProjectFolder).Phrases
                .Where(p => p.Vector is not null && !labeled.Contains(p.Id) && p.Text.TrimEnd('.').EndsWith("said by Cara", StringComparison.Ordinal)).Take(3).ToList();
            Assert.True(caraLines.Count == 3, "the setting: Cara's lines to answer");
            (double Mando, double Cara, Dictionary<string, Guid?> Matches) State() => (w.Engine.GetVoice(w.Project, mando.Id).Voice.Strictness.MinSimilarity,
                w.Engine.GetVoice(w.Project, cara.Id).Voice.Strictness.MinSimilarity,
                w.Engine.PhraseMatches(w.Project).Where(p => caraLines.All(c => c.Id != p.Key)).ToDictionary(p => p.Key, p => p.Value.VoiceId));
            var baseline = State();
            foreach (var line in caraLines) w.Engine.SetPhraseLabel(w.Project, line.Id, new PhraseLabelRequest(PhraseLabelKind.Other, mando.Id, null));
            var notMando = State();
            foreach (var line in caraLines) w.Engine.SetPhraseLabel(w.Project, line.Id, new PhraseLabelRequest(PhraseLabelKind.Other, null, null));
            var none = State();
            Assert.Equal(baseline.Cara, notMando.Cara, "«not Mando» leaves Cara's strictness as it was");
            Assert.True(notMando.Matches.All(p => baseline.Matches[p.Key] != cara.Id || p.Value == cara.Id), "«not Mando» takes no phrase from Cara");
            Assert.Equal(none.Mando, notMando.Mando, "«not Mando» counts against Mando's strictness as «none of the list» does");        });

        t.Add("voices: a preparation's identity follows the audio, range, language and models, never the folder", () =>
        {
            var one = VoiceRules.PreparationIdentity("sha", null, null, "en", "m1");
            Assert.Equal(one, VoiceRules.PreparationIdentity("sha", null, null, "en", "m1"), "stable");
            Assert.True(one != VoiceRules.PreparationIdentity("sha", 0, 5000, "en", "m1"), "range");
            Assert.True(one != VoiceRules.PreparationIdentity("sha", null, null, "es", "m1"), "language");
            Assert.True(one != VoiceRules.PreparationIdentity("sha", null, null, "en", "m2"), "models");
        });
    }

    /// <summary>Average linkage by the textbook O(n³) merges, for comparison.</summary>
    static int[] NaiveAverage(IReadOnlyList<float[]> vectors, double threshold)
    {
        var clusters = vectors.Select((_, i) => new List<int> { i }).ToList();
        double Distance(List<int> x, List<int> y) => x.SelectMany(i => y.Select(j => 1 - VoiceMath.Dot(vectors[i], vectors[j]))).Average();
        while (clusters.Count > 1)
        {
            var best = (I: -1, J: -1, D: double.PositiveInfinity);
            for (var i = 0; i < clusters.Count; i++)
            for (var j = i + 1; j < clusters.Count; j++)
            {
                var d = Distance(clusters[i], clusters[j]);
                if (d < best.D) best = (i, j, d);
            }
            if (best.D >= threshold) break;
            clusters[best.I].AddRange(clusters[best.J]);
            clusters.RemoveAt(best.J);
        }
        var groups = new int[vectors.Count];
        var order = clusters.OrderBy(c => c.Min()).ToList();
        for (var g = 0; g < order.Count; g++) foreach (var i in order[g]) groups[i] = g;
        return groups;
    }

    // ------------------------------------------------------------------ preparation

    static void RegisterPreparation(TestRunner t)
    {
        t.Add("preparation: a ready file is prepared once, with phrases, groups and samples; a library move keeps it (D87 points 1, 12)", () =>
        {
            using var w = new World();
            var source = w.AddFile("ep1", Script(30, 18, ("Mando", 2), ("Cara", 1)));
            var item = w.WaitPrepared(1).Sources.Single().Items.Single();
            Assert.True(item.Voices is { SpeechMs: > 0, Characters.Count: 0 }, "prepared, nobody recognized yet");
            var data = ProjectStore.ReadVoices(w.ProjectFolder);
            Assert.Equal(30, data.Phrases.Count, "every phrase stored");
            Assert.True(data.Phrases.All(p => p.Vector is { Length: 192 }), "a fingerprint per phrase");
            Assert.True(data.Phrases.Count(p => p.SampleRank is not null) == 30 && data.Phrases.Select(p => p.Group).Distinct().Count() >= 2, "groups and samples");
            Assert.Equal(1, w.Preparer.Transcriptions, "transcribed once");
            Assert.True(w.Events.Any(e => e.Kind == HostEventKinds.PreparationProgress), "progress events");
            // Moving the library: the same audio, the same identity.
            var moved = w.Temp.Sub("Otra biblioteca");
            w.Engine.ChangeLibrary(new LibraryChangeRequest(moved, LibraryChangeMode.Move));
            w.Engine.OpenProject(w.Project);
            Thread.Sleep(300);
            Assert.Equal(PreparationState.Prepared, w.Item(source).Preparation, "still prepared after the move");
            Assert.Equal(1, w.Preparer.Transcriptions, "never transcribed again");
        });

        t.Add("preparation: another range or language prepares the file again; another file keeps waiting for the open project (D87 point 2, D40)", () =>
        {
            using var w = new World();
            var source = w.AddFile("ep2", Script(20, 20, ("Mando", 1)));
            w.WaitPrepared(1);
            w.Engine.SetSourceRange(w.Project, source, new SourceRangeRequest(60_000, 300_000));
            w.WaitFor(s => w.Preparer.Transcriptions == 2 && s.Sources[0].Items[0].Preparation == PreparationState.Prepared, "prepared again for the range");
            var phrases = ProjectStore.ReadVoices(w.ProjectFolder).Phrases;
            Assert.True(phrases.Count > 0 && phrases.All(p => p.StartMs >= 60_000 && p.EndMs <= 300_000), "only the range's phrases, in the copy's times");
            w.Engine.SetSourceLanguage(w.Project, source, new SourceLanguageRequest("ru", null));
            w.WaitFor(s => w.Preparer.Transcriptions == 3 && s.Sources[0].Items[0].Preparation == PreparationState.Prepared, "prepared again in Russian");
            Assert.Equal("ru", w.Preparer.Languages[^1], "transcribed in the chosen language");
            w.Engine.CloseProject(w.Project);
            w.AddFile("ep3", Script(10, 20, ("Cara", 1)));
            Thread.Sleep(300);
            Assert.Equal(3, w.Preparer.Transcriptions, "nothing runs while the project is closed");
        });

        t.Add("preparation: a failure is prepared once more; a second one fails until «Reintentar» (D87 point 11)", () =>
        {
            using var w = new World();
            w.Preparer.Fail["once"] = 1;
            w.Preparer.Gate = new TaskCompletionSource();
            w.AddFile("once", Script(10, 20, ("Mando", 1)));
            var until = DateTime.UtcNow.AddSeconds(10);
            while (w.Voices().RestartedItem is null && DateTime.UtcNow < until) { w.Preparer.Gate.TrySetResult(); w.Preparer.Gate = new TaskCompletionSource(); Thread.Sleep(20); }
            Assert.Equal("once.mkv", w.Voices().RestartedItem, "the Voices tab says the file is prepared again (sheet case 3)");
            w.Preparer.Gate.TrySetResult();
            w.Preparer.Gate = null;
            w.WaitPrepared(1);
            Assert.Equal(2, w.Preparer.Transcriptions, "the second attempt worked");
            Assert.Equal(null, w.Voices().RestartedItem, "the notice goes once it is prepared");
            w.Preparer.Fail["twice"] = 2;
            var failing = w.AddFile("twice", Script(10, 20, ("Cara", 1)));
            var failed = w.WaitFor(s => s.Sources.First(x => x.Id == failing).Items[0].Preparation == PreparationState.Failed, "failed after two");
            Assert.Equal(ErrorCodes.PreparationFailed, failed.Sources.First(x => x.Id == failing).Items[0].PreparationErrorCode, "typed");
            Thread.Sleep(200);
            Assert.Equal(4, w.Preparer.Transcriptions, "not tried a third time on its own");
            w.Engine.RetrySource(w.Project, failing);
            w.WaitPrepared(2);
        });

        t.Add("preparation: a full disk waits and goes on without counting as a failure; confirming the same language does not restart it (review 4, 15)", () =>
        {
            using var w = new World();
            w.Preparer.DiskFull["full"] = 2;
            var source = w.AddFile("full", Script(10, 20, ("Mando", 1)));
            w.WaitPrepared(1);
            Assert.Equal(3, w.Preparer.Transcriptions, "two waits for room, then prepared, never failed");
            var detected = w.Item(source).Language.Code;
            w.Preparer.Gate = new TaskCompletionSource();
            w.Engine.SetSourceRange(w.Project, source, new SourceRangeRequest(20_000, 300_000));
            w.WaitFor(s => s.Sources[0].Items[0].Preparation == PreparationState.Transcribing, "preparing the range");
            w.Engine.SetSourceLanguage(w.Project, source, new SourceLanguageRequest(detected, null));
            Thread.Sleep(150);
            Assert.Equal(PreparationState.Transcribing, w.Item(source).Preparation, "the same language keeps the running transcription");
            w.Preparer.Gate.TrySetResult();
            w.WaitFor(s => s.Sources[0].Items[0].Preparation == PreparationState.Prepared, "prepared");
            Assert.Equal(4, w.Preparer.Transcriptions, "transcribed once for the range");
        });

        t.Add("preparation: removing a source removes its phrases, references and answers (D87 point 9)", () =>
        {
            using var w = new World();
            var keep = w.AddFile("keep", Script(12, 20, ("Mando", 1)));
            var gone = w.AddFile("gone", Script(12, 20, ("Mando", 1), ("Cara", 1)));
            w.WaitPrepared(2);
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando"));
            var goneSample = w.Voices(200).Pool.First(p => p.SourceId == gone);
            w.Engine.SetPhraseLabel(w.Project, goneSample.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, mando.Id, null));
            w.Engine.AnswerSource(w.Project, w.Item(keep).Id, new SourceAnswerRequest(mando.Id, null));
            w.Engine.RemoveSource(w.Project, gone);
            var data = ProjectStore.ReadVoices(w.ProjectFolder);
            Assert.True(data.Phrases.All(p => p.ItemId == w.Item(keep).Id) && data.Labels.Count == 0, "its phrases and its reference went");
            Assert.Equal(1, data.Answers.Count, "the other file's answer stays");
            Assert.Equal(1, data.Preparations.Count, "its preparation went");
        });
    }

    // ------------------------------------------------------------------ voices

    static void RegisterVoices(TestRunner t)
    {
        t.Add("voices: a sample is heard from its exact start to its end, decoded by the Host from the project's copy (my S4 check)", () =>
        {
            using var w = new World();
            w.AddFile("e1", Script(20, 14, ("Mando", 1), ("Cara", 1)), durationMs: 600_000);
            w.WaitPrepared(1);
            var sample = w.Voices().Pool.First();
            var length = sample.EndMs - sample.StartMs;
            var pcm = w.Engine.GetAudioAsync(w.Project, sample.ItemId, sample.StartMs, length, default).Result;
            Assert.Equal(length * 48 * 2, (long)pcm.Length, "48 kHz mono 16-bit, the phrase's length");
            Assert.Equal(AcquisitionTests.FakeMedia.Sample(sample.StartMs * 48), BinaryPrimitives.ReadInt16LittleEndian(pcm), "it starts at the phrase's first sample");
            Assert.Equal(AcquisitionTests.FakeMedia.Sample(sample.EndMs * 48 - 1), BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(pcm.Length - 2)), "and ends at its last");
            Assert.Equal(sample.AudioPath, w.Media.Decoded[^1].Flac, "from the project's copy");

            var a = w.Engine.GetAudioAsync(w.Project, sample.ItemId, 10_000, 4_000, default).Result;
            var b = w.Engine.GetAudioAsync(w.Project, sample.ItemId, 14_000, 15_000, default).Result;
            Assert.True(BinaryPrimitives.ReadInt16LittleEndian(a.AsSpan(a.Length - 2)) == AcquisitionTests.FakeMedia.Sample(14_000 * 48 - 1)
                && BinaryPrimitives.ReadInt16LittleEndian(b) == AcquisitionTests.FakeMedia.Sample(14_000 * 48), "consecutive pieces join without a gap");
            Assert.Equal(30_000L * 48 * 2, (long)w.Engine.GetAudioAsync(w.Project, sample.ItemId, 0, 120_000, default).Result.Length, "at most 30 s per request");
            Assert.Equal(1_000L * 48 * 2, (long)w.Engine.GetAudioAsync(w.Project, sample.ItemId, 599_000, 15_000, default).Result.Length, "cut at the end of the file");
            Assert.Equal(0, w.Engine.GetAudioAsync(w.Project, sample.ItemId, 600_000, 1_000, default).Result.Length, "empty past the end");
            Assert.FailsAsyncCore(ErrorCodes.InvalidRequest, () => w.Engine.GetAudioAsync(w.Project, sample.ItemId, -1, 1_000, default)).Wait();
            Assert.FailsAsyncCore(ErrorCodes.SourceNotFound, () => w.Engine.GetAudioAsync(w.Project, Guid.NewGuid(), 0, 1_000, default)).Wait();
            File.Delete(sample.AudioPath!);
            Assert.FailsAsyncCore(ErrorCodes.SourceAudioFailed, () => w.Engine.GetAudioAsync(w.Project, sample.ItemId, 0, 1_000, default)).Wait();
        });

        t.Add("voices: removing a source waits for a piece being decoded, which holds its copy open (review 3)", () =>
        {
            using var w = new World();
            var source = w.AddFile("e1", Script(10, 14, ("Mando", 1)));
            w.WaitFor(s => s.Sources.Single().Items.Single().AudioPath is not null, "copied");
            var item = w.Item(source);
            w.Media.DecodeGate = new TaskCompletionSource();
            var piece = w.Engine.GetAudioAsync(w.Project, item.Id, 0, 2_000, default);
            w.Media.Decoding.Task.Wait(TimeSpan.FromSeconds(5));
            var release = Task.Run(async () => { await Task.Delay(300); w.Media.DecodeGate.TrySetResult(); });
            var clock = System.Diagnostics.Stopwatch.StartNew();
            w.Engine.RemoveSource(w.Project, source);
            Assert.True(clock.ElapsedMilliseconds >= 250 && piece.IsCompletedSuccessfully, $"waited for the piece ({clock.ElapsedMilliseconds} ms)");
            Assert.True(w.Sources().Sources.Count == 0 && !File.Exists(item.AudioPath!), "then removed");
            release.Wait();
        });

        t.Add("voices: samples to assign come from every prepared file, in turns, with «Otras 10» and one file alone (51 A)", () =>
        {
            using var w = new World();
            var e1 = w.AddFile("e1", Script(40, 14, ("Mando", 1), ("Cara", 1)));
            var e2 = w.AddFile("e2", Script(40, 14, ("Mando", 1), ("Greef", 1)));
            w.WaitPrepared(2);
            var voices = w.Voices();
            Assert.Equal(24, voices.Pool.Count, "24 samples");
            // D278: the files take turns, but a sample waits rather than follow its own voice (Mando opens both files).
            Assert.True(voices.Pool.Take(3).Select(p => p.SourceId).Distinct().Count() == 2, "the files take turns");
            Assert.True(voices.Pool.Zip(voices.Pool.Skip(1)).All(x => Speaker(x.First) != Speaker(x.Second)),
                "never the same voice twice in a row: " + string.Join(", ", voices.Pool.Select(Speaker)));
            Assert.True(voices.PoolMore > 0 && voices.PoolItems == 2, "more to bring");
            Assert.Equal(34, w.Voices(34).Pool.Count, "«Otras 10»");
            w.Preparer.Gate = new TaskCompletionSource();
            w.AddFile("e3", Script(10, 14, ("Mando", 1)));
            w.WaitFor(s => s.Sources.SelectMany(x => x.Items).Count(i => i.State == SourceItemState.Ready) == 3, "the third file copied");
            var counting = w.Voices();
            Assert.True(counting.ItemsTotal == 3 && counting.ItemsPreparing >= 1, $"a new file counts at once (review 6): {counting.ItemsTotal}, {counting.ItemsPreparing}");
            w.Preparer.Gate.TrySetResult();
            var one = w.Voices(24, w.Item(e2).Id);
            Assert.True(one.Pool.All(p => p.SourceId == e2), "one file alone");
            Assert.True(voices.Pool.All(p => p.AudioPath is not null && File.Exists(p.AudioPath) && p.EndMs > p.StartMs), "each plays from the project's copy");
            Assert.Equal(2, voices.ItemsPrepared, "prepared count");
            Assert.True(voices.Questions.Count == 0, "two voices each: no question");
        });

        t.Add("voices: confirmed samples become references; from 3 they recognize the whole project, a new file too (D86, D87 points 4, 5, 7)", () =>
        {
            using var w = new World();
            w.AddFile("a1", Script(40, 14, ("Mando", 2), ("Cara", 1)));
            w.WaitPrepared(1);
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando"));
            Confirm(w, mando.Id, "Mando", 2);
            var detail = w.Engine.GetVoice(w.Project, mando.Id);
            Assert.True(detail.Voice is { State: VoiceState.NeedsMore, References: 2 } && detail.Count.Phrases == 2, "two references: only themselves");
            Confirm(w, mando.Id, "Mando", 1);
            detail = w.Engine.GetVoice(w.Project, mando.Id);
            Assert.Equal(VoiceState.Recognized, detail.Voice.State, "recognized from three");
            var truth = w.Preparer.Scripts["a1"].Count(l => l.Voice == "Mando");
            Assert.True(detail.Count.Phrases >= truth * 0.8 && detail.Count.Phrases <= truth, $"most of Mando's {truth} phrases and nobody else's: {detail.Count.Phrases}");
            // «No es de la lista» and «Varias voces».
            var cara = w.Voices(200).Pool.First(p => p.Label is null && p.Text.TrimEnd('.').EndsWith("Cara", StringComparison.Ordinal));
            w.Engine.SetPhraseLabel(w.Project, cara.Id, new PhraseLabelRequest(PhraseLabelKind.Other, null, null));
            var mixed = w.Voices(200).Pool.First(p => p.Label is null);
            w.Engine.SetPhraseLabel(w.Project, mixed.Id, new PhraseLabelRequest(PhraseLabelKind.Mixed, null, null));
            Assert.Equal(3, w.Engine.GetVoice(w.Project, mando.Id).References.Count, "labels other than Mando's are not his references");
            Assert.Equal(PhraseLabelKind.Other, w.Voices(200).Pool.First(p => p.Id == cara.Id).Label, "«No es de la lista» stays shown as assigned");
            // A new file of the same voices is recognized without asking (D86).
            var a2 = w.AddFile("a2", Script(30, 14, ("Mando", 1)));
            w.WaitPrepared(2);
            var item = w.Item(a2);
            Assert.True(item.Voices is { Characters: ["Mando"], AskForVoices: false }, "recognized in the new file: " + string.Join(",", item.Voices?.Characters ?? []));
            Assert.True(w.Voices().Questions.All(q => q.ItemId != item.Id), "a recognized single-voice file does not ask");
            // Removing a reference.
            w.Engine.SetPhraseLabel(w.Project, w.Engine.GetVoice(w.Project, mando.Id).References[0].Id, new PhraseLabelRequest(null, null, null));
            Assert.Equal(VoiceState.NeedsMore, w.Engine.GetVoice(w.Project, mando.Id).Voice.State, "back under three");
        });

        t.Add("voices: a single-voice file asks once; «Sí» attributes it without references, «No» sends its samples to the pool (D85)", () =>
        {
            using var w = new World();
            var sb = w.AddFile("battlecries", Script(25, 16, ("Squire", 1)));
            w.WaitPrepared(1);
            var voices = w.Voices();
            var question = voices.Questions.Single();
            Assert.True(question.Samples.Count == 3 && question.SuggestedVoiceId is null, "three samples, no character to propose yet");
            Assert.True(voices.Pool.Count == 0, "its samples are in the question, not the pool");
            Assert.True(w.Item(sb).Voices!.AskForVoices, "the file asks in Sources (53 A)");
            w.Engine.AnswerSource(w.Project, question.ItemId, new SourceAnswerRequest(null, "Squire Boy"));
            voices = w.Voices();
            var squire = voices.Voices.Single();
            Assert.True(squire is { Name: "Squire Boy", State: VoiceState.AnsweredOnly, References: 0, AnsweredSources: 1 }, "a new character, no references");
            Assert.True(voices.Questions.Count == 0 && voices.Answered.Single().VoiceId == squire.Id, "answered");
            Assert.True(w.Item(sb).Voices is { Characters: ["Squire Boy"], UnrecognizedMs: 0 }, "the whole file is his");
            Assert.Equal(w.Item(sb).Voices!.SpeechMs, w.Engine.GetVoice(w.Project, squire.Id).Count.SpeechMs, "counted as his");
            Assert.Equal(0, ProjectStore.ReadVoices(w.ProjectFolder).Labels.Count, "nothing became a reference");
            // «Cambiar la respuesta», then «No, hay más voces».
            w.Engine.AnswerSource(w.Project, question.ItemId, new SourceAnswerRequest(null, null));
            Assert.Equal(1, w.Voices().Questions.Count, "asks again");
            w.Engine.DeclineSingleVoice(w.Project, question.ItemId);
            voices = w.Voices();
            Assert.True(voices.Questions.Count == 0 && voices.Pool.Count > 0, "its samples go to the pool");
            w.Preparer.Ready = false;
            var waiting = w.AddFile("late", Script(5, 20, ("Squire", 1)));
            Assert.Fails(ErrorCodes.ItemNotPrepared, () => w.Engine.AnswerSource(w.Project, w.Item(waiting).Id, new SourceAnswerRequest(squire.Id, null)));
        });

        t.Add("voices: a file with speech nobody recognizes asks nothing; a character's suggestions mix doubtful and attributed phrases (D90)", () =>
        {
            using var w = new World();
            w.Preparer.Noise = 0.7;
            w.AddFile("known", Script(60, 14, ("Mando", 1), ("Cara", 1)));
            w.AddFile("known2", Script(40, 14, ("Mando", 1), ("Cara", 1)));
            w.WaitPrepared(2);
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando"));
            Confirm(w, mando.Id, "Mando", 4);
            var other = w.AddFile("other", Script(30, 14, ("Greef", 2), ("Kuiil", 1)));
            w.WaitPrepared(3);
            Assert.True(w.Voices().Questions.Count == 0, "a file of other voices asks nothing in Voices (D90)");
            Assert.True(w.Item(other).Voices is { AskForVoices: true } heard && heard.UnrecognizedMs > heard.SpeechMs / 2,
                "the Sources column still shows its speech nobody recognizes (53 A)");
            var detail = w.Engine.GetVoice(w.Project, mando.Id);
            var attributed = detail.Suggestions.Where(s => s.Attributed).ToList();
            var doubtful = detail.Suggestions.Where(s => !s.Attributed).ToList();
            Assert.True(attributed.Count is > 0 and <= 3 && doubtful.Count <= 6, $"doubtful and attributed suggestions: {doubtful.Count}, {attributed.Count}");
            Assert.True(detail.Suggestions.SkipWhile(s => !s.Attributed).All(s => s.Attributed), "doubtful ones first");
            Assert.True(attributed.Select(s => s.ItemId).Distinct().Count() == attributed.Count, "attributed ones come from different files");
            Assert.True(attributed.All(s => s.Text.TrimEnd('.').EndsWith("said by Mando", StringComparison.Ordinal) && s.Label is null),
                "attributed ones are recognized as Mando, not labeled");
            Assert.True(doubtful.Zip(doubtful.Skip(1)).All(p => p.First.Similarity >= p.Second.Similarity), "doubtful ones most alike first");

            // «No» on an attributed suggestion marks it «No es de la lista», saying whose suggestion it was: it
            // leaves Mando and is not suggested to him again.
            var before = detail.Count.Phrases;
            var wrong = attributed[0];
            w.Engine.SetPhraseLabel(w.Project, wrong.Id, new PhraseLabelRequest(PhraseLabelKind.Other, mando.Id, null));
            detail = w.Engine.GetVoice(w.Project, mando.Id);
            Assert.True(detail.Count.Phrases < before && detail.Suggestions.All(s => s.Id != wrong.Id), $"left Mando ({before} -> {detail.Count.Phrases}) and his suggestions");
            var stored = ProjectStore.ReadVoices(w.ProjectFolder).Labels.Single(l => l.PhraseId == wrong.Id);
            Assert.True(stored is { Kind: PhraseLabelKind.Other } && stored.VoiceId == mando.Id, "stored as «No es de la lista», from Mando's suggestions");
            Assert.True(w.Voices(500).Pool.Where(p => p.Id == wrong.Id).All(p => p.Label == PhraseLabelKind.Other && p.VoiceId == mando.Id),
                "the pool shows it as «No es de la lista»");
            Assert.Fails(ErrorCodes.VoiceNotFound, () => w.Engine.SetPhraseLabel(w.Project, wrong.Id, new PhraseLabelRequest(PhraseLabelKind.Other, Guid.NewGuid(), null)));

            // A phrase of Greef marked «No es de la lista» before Greef exists is suggested to Greef once he is added.
            var greefLine = w.Voices(500).Pool.First(p => p.Label is null && p.Text.TrimEnd('.').EndsWith("said by Greef", StringComparison.Ordinal));
            w.Engine.SetPhraseLabel(w.Project, greefLine.Id, new PhraseLabelRequest(PhraseLabelKind.Other, null, null));
            w.Time.Now = w.Time.Now.AddMinutes(1);
            var greef = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Greef"));
            Confirm(w, greef.Id, "Greef", 3);
            // The suggestions renew with every answer (D91 shows 3 doubtful at a time): answering them by the
            // truth, the earlier «No es de la lista» comes up for Greef.
            var greefDetail = w.Engine.GetVoice(w.Project, greef.Id);
            for (var round = 0; round < 25 && !greefDetail.Suggestions.Any(s => s.Id == greefLine.Id); round++)
            {
                var first = greefDetail.Suggestions.FirstOrDefault(s => !s.Attributed);
                if (first is null) break;
                var isGreef = first.Text.TrimEnd('.').EndsWith("said by Greef", StringComparison.Ordinal);
                w.Engine.SetPhraseLabel(w.Project, first.Id, isGreef
                    ? new PhraseLabelRequest(PhraseLabelKind.Voice, greef.Id, null)
                    : new PhraseLabelRequest(PhraseLabelKind.Other, greef.Id, null));
                greefDetail = w.Engine.GetVoice(w.Project, greef.Id);
            }
            Assert.True(greefDetail.Suggestions.Any(s => s.Id == greefLine.Id && !s.Attributed), "a new character starts from zero: its earlier «No es de la lista» is suggested");
            Assert.True(w.Engine.GetVoice(w.Project, mando.Id).Suggestions.All(s => s.Id != greefLine.Id), "but never to Mando, who existed when it was marked");
            Assert.True(greefDetail.Suggestions.All(s => !w.Engine.GetVoice(w.Project, mando.Id).References.Any(r => r.Id == s.Id)), "phrases confirmed for Mando are left out");
            var greefReferences = w.Engine.GetVoice(w.Project, greef.Id).References.Count;
            w.Engine.SetPhraseLabel(w.Project, greefLine.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, greef.Id, null));
            Assert.Equal(greefReferences + 1, w.Engine.GetVoice(w.Project, greef.Id).References.Count, "confirmed for Greef, it becomes his reference");

            // «No» on Greef's suggestion keeps it from Greef but not from a character that existed before (review 1).
            var notGreef = w.Engine.GetVoice(w.Project, greef.Id).Suggestions.FirstOrDefault(s => s.Text.TrimEnd('.').EndsWith("said by Mando", StringComparison.Ordinal))
                ?? w.Engine.GetVoice(w.Project, greef.Id).Suggestions.First();
            w.Engine.SetPhraseLabel(w.Project, notGreef.Id, new PhraseLabelRequest(PhraseLabelKind.Other, greef.Id, null));
            Assert.True(w.Engine.GetVoice(w.Project, greef.Id).Suggestions.All(s => s.Id != notGreef.Id), "not suggested to Greef again");
            // Removing Mando keeps the «No es de la lista» said on his suggestions, for nobody in particular.
            w.Engine.RemoveVoice(w.Project, mando.Id);
            var kept = ProjectStore.ReadVoices(w.ProjectFolder).Labels.Single(l => l.PhraseId == wrong.Id);
            Assert.True(kept is { Kind: PhraseLabelKind.Other, VoiceId: null }, "his «No» stays as «No es de la lista»");
        });

        t.Add("voices: names, renames, a new character from a sample, and removing one undoes its references and answers (D87 point 9)", () =>
        {
            using var w = new World();
            var file = w.AddFile("n1", Script(30, 14, ("Mando", 1)));
            w.WaitPrepared(1);
            Assert.Fails(ErrorCodes.VoiceNameEmpty, () => w.Engine.AddVoice(w.Project, new VoiceCreateRequest("  ")));
            Assert.Fails(ErrorCodes.VoiceNameTooLong, () => w.Engine.AddVoice(w.Project, new VoiceCreateRequest(new string('a', 41))));
            Assert.Fails(ErrorCodes.VoiceNameInvalid, () => w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando: el")));
            Assert.Fails(ErrorCodes.VoiceNameInvalid, () => w.Engine.AddVoice(w.Project, new VoiceCreateRequest("CON")));
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest(" Mando "));
            Assert.Equal("Mando", mando.Name, "trimmed");
            Assert.Fails(ErrorCodes.VoiceNameTaken, () => w.Engine.AddVoice(w.Project, new VoiceCreateRequest("mando")));
            w.Engine.DeclineSingleVoice(w.Project, w.Item(file).Id);
            var sample = w.Voices().Pool.First();
            w.Engine.SetPhraseLabel(w.Project, sample.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, null, "Din Djarin"));
            var din = w.Voices().Voices.Single(v => v.Name == "Din Djarin");
            Assert.Equal(1, din.References, "created with the sample as its reference");
            Assert.Equal("Djarin", w.Engine.RenameVoice(w.Project, din.Id, new VoiceNameRequest("Djarin")).Name, "renamed");
            var second = w.Voices().Pool.First(p => p.Label is null);
            w.Engine.SetPhraseLabel(w.Project, second.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, null, "djarin"));
            Assert.True(w.Voices().Voices.Single(v => v.Id == din.Id).References == 2 && w.Voices().Voices.Count == 2,
                "«+ Otro personaje» with an existing name means that character (review 16)");
            Assert.Fails(ErrorCodes.VoiceNameTaken, () => w.Engine.RenameVoice(w.Project, din.Id, new VoiceNameRequest("MANDO")));
            w.Engine.AnswerSource(w.Project, w.Item(file).Id, new SourceAnswerRequest(din.Id, null));
            w.Engine.RemoveVoice(w.Project, din.Id);
            var data = ProjectStore.ReadVoices(w.ProjectFolder);
            Assert.True(data.Labels.Count == 0 && data.Answers.Count == 0 && data.Voices.Single().Name == "Mando", "its reference and answer went");
            Assert.True(w.Voices().Questions.Any(q => q.ItemId == w.Item(file).Id), "the file asks its question again");
            Assert.Fails(ErrorCodes.VoiceNotFound, () => w.Engine.RemoveVoice(w.Project, din.Id));
            Assert.Fails(ErrorCodes.PhraseNotFound, () => w.Engine.SetPhraseLabel(w.Project, "nope", new PhraseLabelRequest(PhraseLabelKind.Mixed, null, null)));
        });

        t.Add("voices: each character's strictness, automatic or by hand, and the live count (D15, D87 point 8, D88, D91)", () =>
        {
            using var w = new World();
            w.Preparer.Noise = 1.2;
            w.AddFile("s1", Script(40, 14, ("Mando", 2), ("Cara", 1)));
            w.WaitPrepared(1);
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando"));
            Confirm(w, mando.Id, "Mando", 3);
            var normal = w.Engine.GetVoice(w.Project, mando.Id);
            Assert.True(normal.Voice.Strictness is { MinSimilarity: 0.35, Margin: 0.10, Automatic: true }, "automatic: Settings' Normal while nothing is rejected");
            var strictCount = w.Engine.GetVoiceCount(w.Project, mando.Id, 0.70, 0.40);
            Assert.True(strictCount.Phrases < normal.Count.Phrases, "a stricter value would recognize fewer");
            Assert.Equal(normal.Count.Phrases, w.Engine.GetVoice(w.Project, mando.Id).Count.Phrases, "asking does not change it");
            var set = w.Engine.SetVoiceStrictness(w.Project, mando.Id, new VoiceStrictnessRequest(0.70, 0.40));
            Assert.True(set.Strictness is { MinSimilarity: 0.70, Automatic: false }, "fixed by hand");
            Assert.Equal(strictCount.Phrases, w.Engine.GetVoice(w.Project, mando.Id).Count.Phrases, "the count matches the preview");
            Assert.Fails(ErrorCodes.SettingsOutOfRange, () => w.Engine.SetVoiceStrictness(w.Project, mando.Id, new VoiceStrictnessRequest(0.9, 0.1)));
            w.Engine.SetVoiceStrictness(w.Project, mando.Id, new VoiceStrictnessRequest(null, null));
            w.Engine.SetProcessingSettings(ProcessingLimits.Defaults with { VoiceMinSimilarity = 0.45, VoiceMargin = 0.16 });
            Assert.True(w.Engine.GetVoice(w.Project, mando.Id).Voice.Strictness is { MinSimilarity: 0.45, Automatic: true }, "automatic again, from Settings' values");
        });

        t.Add("voices: the meter's learning and the samples' play window (D93, D94)", () =>
        {
            using var w = new World();
            w.Preparer.Noise = 0.9;
            w.AddFile("l1", Script(60, 14, ("Mando", 1), ("Cara", 1)));
            w.WaitPrepared(1);
            // D94: a sample plays 0.10 s before and 0.25 s after, never into its neighbours or past the file.
            var phrases = ProjectStore.ReadVoices(w.ProjectFolder).Phrases.OrderBy(x => x.StartMs).ToList();
            foreach (var sample in w.Voices(60).Pool)
            {
                var index = phrases.FindIndex(x => x.Id == sample.Id);
                long? previousEnd = index > 0 ? phrases[index - 1].EndMs : null, nextStart = index + 1 < phrases.Count ? phrases[index + 1].StartMs : null;
                Assert.True(sample.PlayStartMs <= sample.StartMs && sample.PlayStartMs >= Math.Max(0, sample.StartMs - VoiceRules.PlayLeadMs)
                    && (previousEnd is null || sample.PlayStartMs >= Math.Min(sample.StartMs, previousEnd.Value)), $"start of {sample.Id}: {sample.PlayStartMs} for {sample.StartMs}");
                Assert.True(sample.PlayEndMs >= sample.EndMs && sample.PlayEndMs <= sample.EndMs + VoiceRules.PlayTailMs
                    && (nextStart is null || sample.PlayEndMs <= Math.Max(sample.EndMs, nextStart.Value)), $"end of {sample.Id}: {sample.PlayEndMs} for {sample.EndMs}");
            }
            Assert.True(w.Voices(60).Pool.Any(x => x.PlayEndMs > x.EndMs), "some sample gets its tail");

            // D93: «aprendiendo» until there are 5 answers after it is recognized; then the share left as it was.
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando"));
            Confirm(w, mando.Id, "Mando", 3);
            Assert.True(w.Engine.GetVoice(w.Project, mando.Id).Voice.Learning is null, "learning: not measured right after it is recognized");
            // Five answers that change nothing for Mando: «Varias voces» on phrases of Cara.
            foreach (var cara in w.Voices(500).Pool.Where(x => x.Label is null && x.Text.TrimEnd('.').EndsWith("said by Cara", StringComparison.Ordinal)).Take(5))
                w.Engine.SetPhraseLabel(w.Project, cara.Id, new PhraseLabelRequest(PhraseLabelKind.Mixed, null, null));
            var steady = w.Engine.GetVoice(w.Project, mando.Id).Voice;
            Assert.Equal(1.0, steady.Learning ?? -1, "answers that change nothing: fully learned");
            Assert.True(steady.Security is >= 0 and <= 1, "the decided share stays");
            // More references of Mando (phrases he already holds) change what he holds a little.
            var held = w.Engine.GetVoice(w.Project, mando.Id).References.Select(x => x.Id).ToHashSet();
            foreach (var id in w.Engine.PhraseVoices(w.Project).Where(x => x.Value == mando.Id && !held.Contains(x.Key)).Select(x => x.Key).Take(5).ToList())
                w.Engine.SetPhraseLabel(w.Project, id, new PhraseLabelRequest(PhraseLabelKind.Voice, mando.Id, null));
            var moved = w.Engine.GetVoice(w.Project, mando.Id).Voice.Learning;
            Assert.True(moved is >= 0 and <= 1, $"after new references: {moved}");
        });

        t.Add("voices: when a character needs no more answers, and which one is next (D314)", () =>
        {
            using var w = new World();
            w.Preparer.Noise = 0.9;
            w.AddFile("e1", Script(200, 5, ("Mando", 1), ("Cara", 1)), 1_100_000);
            w.WaitPrepared(1);
            VoiceDto Of(Guid id) => w.Voices().Voices.Single(v => v.Id == id);
            // From the project's phrases: those of a voice already recognized are no samples any more.
            var said = ProjectStore.ReadVoices(w.ProjectFolder).Phrases.GroupBy(p => p.Text.TrimEnd('.').Split(' ')[^1]).ToDictionary(g => g.Key, g => new Queue<string>(g.Select(p => p.Id)));
            void Answer(Guid id, string who, int count)
            {
                for (var i = 0; i < count; i++) w.Engine.SetPhraseLabel(w.Project, said[who].Dequeue(), new PhraseLabelRequest(PhraseLabelKind.Voice, id, null));
            }
            var none = w.Voices().Enough!;
            Assert.True(none is { References: VoiceRules.EnoughReferences, Settled: VoiceRules.EnoughSettled, Many: VoiceRules.EnoughAnyway, Ready: 0, Next: null, Total: null }, $"no characters: {none}");
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando"));
            var cara = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Cara"));
            Assert.Equal(VoiceEnough.Missing, Of(mando.Id).Enough, "no references");
            Answer(mando.Id, "Mando", 2);
            Assert.Equal(VoiceEnough.Missing, Of(mando.Id).Enough, "not recognized yet");
            Assert.Equal((Guid?)cara.Id, w.Voices().Enough!.Next, "the one with the fewest references, looked for near her name");
            w.Engine.SetVoiceNamed(w.Project, cara.Id, new VoiceNamedRequest(false, null));
            Assert.Equal((Guid?)mando.Id, w.Voices().Enough!.Next, "with that search off her page has nothing to answer, so she goes last");
            w.Engine.SetVoiceNamed(w.Project, cara.Id, new VoiceNamedRequest(true, null));
            Answer(mando.Id, "Mando", 7);
            Assert.True(Of(mando.Id) is { Enough: VoiceEnough.More, Progress: 0.9 }, $"recognized, with nine of the ten references it needs: {Of(mando.Id)}");
            // From ten references on, the bar decides; it is steady here, since the voices are far apart.
            Answer(mando.Id, "Mando", 6);
            var ready = Of(mando.Id);
            Assert.True(ready is { References: 15, Learning: >= VoiceRules.EnoughSettled, Enough: VoiceEnough.Settled, Progress: 1 }, $"settled: {ready}");
            var one = w.Voices().Enough!;
            Assert.True(one is { Ready: 1, Total: null } && one.Next == cara.Id, $"Cara is next: {one}");
            Answer(cara.Id, "Cara", 15);
            var all = w.Voices().Enough!;
            Assert.True(all is { Ready: 2, Next: null }, $"both ready: {all}");
            var counts = new[] { mando.Id, cara.Id }.Select(id => w.Engine.GetVoice(w.Project, id).Count).ToList();
            Assert.True(all.Total!.Phrases == counts.Sum(c => c.Phrases) && all.Total.SpeechMs == counts.Sum(c => c.SpeechMs) && all.Total.Items == 1,
                $"the total adds them up: {all.Total}");
        });

        t.Add("voices: confirming a phrase the character already had does not lower the bar, so few phrases reach the top too (D314)", () =>
        {
            using var w = new World();
            w.Preparer.Noise = 0.9;
            w.AddFile("f1", Script(60, 5, ("Mando", 1), ("Cara", 1)));
            w.WaitPrepared(1);
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando")).Id;
            var said = ProjectStore.ReadVoices(w.ProjectFolder).Phrases.Where(p => p.Text.TrimEnd('.').EndsWith("said by Mando", StringComparison.Ordinal)).Select(p => p.Id).ToList();
            void Yes(string id) => w.Engine.SetPhraseLabel(w.Project, id, new PhraseLabelRequest(PhraseLabelKind.Voice, mando, null));
            foreach (var id in said.Take(5)) Yes(id);
            for (var i = 5; i < 12; i++)
            {
                var has = w.Engine.PhraseVoices(w.Project);
                Yes(said.Skip(i).First(id => has.GetValueOrDefault(id) == mando));
            }
            var now = w.Voices().Voices.Single(v => v.Id == mando);
            Assert.True(now is { References: >= 10, Learning: >= 0.95, Enough: VoiceEnough.Settled }, $"about 18 of his 30 phrases are left, and the last five were already his: {now}");
        });

        t.Add("voices: once enough, more answers never withdraw it nor take the bar down; taking answers back does (D315)", () =>
        {
            using var w = new World();
            w.Preparer.Noise = 0.9;
            w.AddFile("k1", Script(200, 5, ("Mando", 1), ("Cara", 1)), 1_100_000);
            w.WaitPrepared(1);
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando")).Id;
            var said = ProjectStore.ReadVoices(w.ProjectFolder).Phrases.GroupBy(p => p.Text.TrimEnd('.').Split(' ')[^1]).ToDictionary(g => g.Key, g => new Queue<string>(g.Select(p => p.Id)));
            VoiceDto Now() => w.Voices().Voices.Single(v => v.Id == mando);
            var given = new List<string>();
            var steps = new List<VoiceDto>();
            void Answer(string who)
            {
                given.Add(said[who].Dequeue());
                w.Engine.SetPhraseLabel(w.Project, given[^1], new PhraseLabelRequest(PhraseLabelKind.Voice, mando, null));
                steps.Add(Now());
            }
            for (var i = 0; i < 13; i++) Answer("Mando");
            Assert.True(Now() is { Enough: VoiceEnough.Settled, Progress: 1 }, $"thirteen of his: {Now()}");
            Assert.True(ProjectStore.ReadSetting(w.ProjectFolder, ClipperEngine.SettledKey)?.Contains(mando.ToString("D"), StringComparison.Ordinal) == true, "the project keeps it");

            // Another person's phrases taken for his move the last answers' share under the rule, as mine did with a real voice.
            for (var i = 0; i < 14; i++) Answer("Cara");
            Assert.True(steps.Skip(13).Any(v => v.Learning < VoiceRules.EnoughSettled), $"these answers do change what is recognized: {string.Join(' ', steps.Select(v => v.Learning))}");
            Assert.True(steps.Skip(13).All(v => v is { Enough: VoiceEnough.Settled, Progress: 1 }), $"and it still has enough: {string.Join(' ', steps.Select(v => v.Enough))}");
            Assert.True(steps.Zip(steps.Skip(1)).All(x => (x.Second.Progress ?? 0) >= (x.First.Progress ?? 0)), $"the bar never goes down: {string.Join(' ', steps.Select(v => v.Progress))}");
            w.Engine.InvalidateRecognitionForTests();
            Assert.Equal(VoiceEnough.Settled, Now().Enough, "read again from the project");
            var copy = w.Engine.DuplicateProject(w.Project, new ProjectDuplicateRequest("Copia", true, true, true, false));
            Assert.Equal(ProjectStore.ReadSetting(w.ProjectFolder, ClipperEngine.SettledKey), ProjectStore.ReadSetting(w.Engine.GetProject(copy.Id).FolderPath, ClipperEngine.SettledKey), "a copy with the voices keeps it");

            // Fewer references than it needs: there is something to answer again.
            foreach (var phrase in given.Skip(9)) w.Engine.SetPhraseLabel(w.Project, phrase, new PhraseLabelRequest(null, null, null));
            Assert.True(Now() is { References: 9, Enough: VoiceEnough.More, Progress: 0.9 }, $"all but nine taken back: {Now()}");
            Assert.True(ProjectStore.ReadSetting(w.ProjectFolder, ClipperEngine.SettledKey) is null, "and the project forgets it");
        });

        t.Add("voices: enough for a whole answered source, with many references, and with nothing left to answer (D314)", () =>
        {
            using var w = new World();
            w.Preparer.Noise = 0.9;
            var single = w.AddFile("s1", Script(30, 5, ("Greef", 1)));
            w.AddFile("s2", Script(12, 14, ("Mando", 1)));
            w.WaitPrepared(2);
            var greef = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Greef"));
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando"));
            w.Engine.AnswerSource(w.Project, w.Item(single).Id, new SourceAnswerRequest(greef.Id, null));
            var answered = w.Voices();
            Assert.Equal(VoiceState.AnsweredOnly, answered.Voices.Single(v => v.Id == greef.Id).State, "its whole file is Greef's");
            Assert.True(answered.Enough is { Ready: 1 } && answered.Enough.Next == mando.Id, $"a whole answered source counts as ready: {answered.Enough}");
            // Every phrase of the other file is confirmed for Mando, so nothing of his is left to answer.
            foreach (var item in w.Voices().Questions.ToList()) w.Engine.DeclineSingleVoice(w.Project, item.ItemId);
            var said = ProjectStore.ReadVoices(w.ProjectFolder).Phrases.Where(p => p.Text.TrimEnd('.').EndsWith("said by Mando", StringComparison.Ordinal)).ToList();
            foreach (var phrase in said.Take(6)) w.Engine.SetPhraseLabel(w.Project, phrase.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, mando.Id, null));
            Assert.Equal(VoiceEnough.More, w.Voices().Voices.Single(v => v.Id == mando.Id).Enough, "six, with more to answer");
            foreach (var phrase in said.Skip(6)) w.Engine.SetPhraseLabel(w.Project, phrase.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, mando.Id, null));
            var done = w.Voices();
            var last = done.Voices.Single(v => v.Id == mando.Id);
            Assert.True(last.Enough is VoiceEnough.NothingLeft && w.Engine.GetVoice(w.Project, mando.Id).Suggestions.Count == 0, $"nothing left to answer: {last}");
            Assert.True(done.Enough is { Ready: 2, Next: null, Total: not null }, $"all ready: {done.Enough}");

            // D315: with its ten references that was enough, and a new file with more of him does not take it back.
            Assert.True(last.References >= VoiceRules.EnoughReferences && ProjectStore.ReadSetting(w.ProjectFolder, ClipperEngine.SettledKey)?.Contains(mando.Id.ToString("D"), StringComparison.Ordinal) == true,
                $"the project keeps it: {last}");
            w.AddFile("s3", Script(12, 21, ("Mando", 1), ("Cara", 1)));
            w.WaitPrepared(3);
            var more = w.Voices().Voices.Single(v => v.Id == mando.Id);
            Assert.True(w.Engine.GetVoice(w.Project, mando.Id).Suggestions.Count > 0, "the new file brings something to answer");
            Assert.True(more is { Enough: VoiceEnough.Settled, Progress: 1 }, $"and he still has enough: {more}");
        });

        t.Add("voices: «Es X, con ruido» counts for the character without becoming a reference (D92)", () =>
        {
            using var w = new World();
            w.Preparer.Noise = 0.9;
            w.AddFile("n1", Script(50, 14, ("Mando", 1), ("Cara", 1)));
            w.WaitPrepared(1);
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando"));
            Confirm(w, mando.Id, "Mando", 3);
            var before = w.Engine.GetVoice(w.Project, mando.Id);
            // A suggestion of his (doubtful or already attributed), or else any phrase recognized as his.
            var references = before.References.Select(x => x.Id).ToHashSet();
            var noisyId = before.Suggestions.FirstOrDefault()?.Id
                ?? w.Engine.PhraseVoices(w.Project).First(x => x.Value == mando.Id && !references.Contains(x.Key)).Key;
            var noisy = new { Id = noisyId };
            var heldBefore = w.Engine.PhraseVoices(w.Project).GetValueOrDefault(noisy.Id);
            w.Engine.SetPhraseLabel(w.Project, noisy.Id, new PhraseLabelRequest(PhraseLabelKind.Noisy, mando.Id, null));
            var after = w.Engine.GetVoice(w.Project, mando.Id);
            Assert.Equal(before.References.Count, after.References.Count, "not a reference");
            Assert.True(after.Suggestions.All(x => x.Id != noisy.Id), "it leaves the suggestions");
            Assert.Equal((Guid?)mando.Id, w.Engine.PhraseVoices(w.Project).GetValueOrDefault(noisy.Id), "it is Mando's phrase");
            Assert.True(heldBefore == mando.Id ? after.Count.Phrases == before.Count.Phrases : after.Count.Phrases == before.Count.Phrases + 1,
                $"counted for Mando ({before.Count.Phrases} -> {after.Count.Phrases})");
            Assert.True(after.Voice.Strictness.MinSimilarity == before.Voice.Strictness.MinSimilarity, "the automatic strictness does not learn from it");
            var stored = ProjectStore.ReadVoices(w.ProjectFolder).Labels.Single(l => l.PhraseId == noisy.Id);
            Assert.True(stored is { Kind: PhraseLabelKind.Noisy } && stored.VoiceId == mando.Id, "stored as noisy, for Mando");
            Assert.Fails(ErrorCodes.InvalidRequest, () => w.Engine.SetPhraseLabel(w.Project, noisy.Id, new PhraseLabelRequest(PhraseLabelKind.Noisy, null, null)));
            Assert.Fails(ErrorCodes.VoiceNotFound, () => w.Engine.SetPhraseLabel(w.Project, noisy.Id, new PhraseLabelRequest(PhraseLabelKind.Noisy, Guid.NewGuid(), null)));
            w.Engine.SetPhraseLabel(w.Project, noisy.Id, new PhraseLabelRequest(null, null, null));
            Assert.True(ProjectStore.ReadVoices(w.ProjectFolder).Labels.All(l => l.PhraseId != noisy.Id), "«Deshacer» removes it");
        });

        t.Add("voices: the automatic strictness balances held-out references and rejections; the meter (D91)", () =>
        {
            // Unit: references around one voice, rejections far away, then one rejection more alike than some references.
            var rng = new Random(7);
            float[] Around(float[] center, double noise) => VoiceMath.Normalize(center.Select(c => (float)(c + noise * (rng.NextDouble() - 0.5))).ToArray());
            var voice = FakePreparer.Voice("Mando", 1, 0);
            var references = Enumerable.Range(0, 12).Select(_ => Around(voice, 0.12)).ToList();
            var far = Enumerable.Range(0, 6).Select(i => FakePreparer.Voice("Other" + i, 1, 0.3)).ToList();
            Assert.Equal(0.35, AutoStrictness.Minimum(references, [], 0.35), "no rejection: Settings' minimum");
            Assert.Equal(0.35, AutoStrictness.Minimum(references.Take(1).ToList(), far, 0.35), "one reference: Settings' minimum");
            var separated = AutoStrictness.Minimum(references, far, 0.35);
            var center = VoiceMath.Normalize(VoiceMath.Mean(references));
            Assert.True(separated > far.Max(v => VoiceMath.Dot(v, center)) && separated <= VoiceRules.AutoMinHigh, $"above every rejection: {separated}");
            var alike = far.Append(Around(voice, 0.12)).ToList();
            var balanced = AutoStrictness.Minimum(references, alike, 0.35);
            Assert.True(balanced < VoiceMath.Dot(alike[^1], center) + 0.02, $"one very alike rejection does not drive it above the references: {balanced}");
            // Review 1: when nothing separates them (every rejection above every held-out reference), Settings' minimum.
            var loose = Enumerable.Range(0, 3).Select(_ => Around(voice, 2.5)).ToList();
            var looseCenter = VoiceMath.Normalize(VoiceMath.Mean(loose));
            var above = new List<float[]> { looseCenter };
            Assert.Equal(0.35, AutoStrictness.Minimum(loose, above, 0.35), "no separation at all: Settings' minimum, not the highest value");
            // Review 2: tight references and a far rejection stay within D88's scale.
            var tight = Enumerable.Range(0, 4).Select(_ => Around(voice, 0.01)).ToList();
            Assert.True(AutoStrictness.Minimum(tight, far, 0.35) <= VoiceRules.AutoMinHigh, "never above «Muy estricta»");
            // Review 9: a fingerprint of another length is left out, not compared.
            Assert.True(AutoStrictness.Minimum(references, [.. far, new float[10]], 0.35) is >= VoiceRules.AutoMinLow and <= VoiceRules.AutoMinHigh, "another length is ignored");

            // Engine: «No» answers move the automatic minimum, the meter is a share, «No está claro» leaves the suggestions.
            using var w = new World();
            w.Preparer.Noise = 0.9;
            w.AddFile("m1", Script(60, 14, ("Mando", 1), ("Cara", 1)));
            w.WaitPrepared(1);
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando"));
            Confirm(w, mando.Id, "Mando", 2);
            Assert.True(w.Engine.GetVoice(w.Project, mando.Id).Voice.Security is null, "no meter before it is recognized");
            Confirm(w, mando.Id, "Mando", 3);
            var detail = w.Engine.GetVoice(w.Project, mando.Id);
            Assert.True(detail.Voice.Security is >= 0 and <= 1, $"the meter is a share: {detail.Voice.Security}");
            Assert.True(detail.Suggestions.Count(s => !s.Attributed) <= 3 && detail.Suggestions.Count(s => s.Attributed) <= 1, "3 doubtful and 1 attributed at most");
            foreach (var cara in w.Voices(500).Pool.Where(p => p.Label is null && p.Text.TrimEnd('.').EndsWith("said by Cara", StringComparison.Ordinal)).Take(4))
                w.Engine.SetPhraseLabel(w.Project, cara.Id, new PhraseLabelRequest(PhraseLabelKind.Other, mando.Id, null));
            var after = w.Engine.GetVoice(w.Project, mando.Id).Voice;
            Assert.True(after.Strictness.Automatic && after.Strictness.MinSimilarity is >= VoiceRules.AutoMinLow and <= VoiceRules.AutoMinHigh, $"automatic from the answers: {after.Strictness.MinSimilarity}");
            if (w.Engine.GetVoice(w.Project, mando.Id).Suggestions.FirstOrDefault() is { } unclear)
            {
                w.Engine.SetPhraseLabel(w.Project, unclear.Id, new PhraseLabelRequest(PhraseLabelKind.Mixed, null, null));
                Assert.True(w.Engine.GetVoice(w.Project, mando.Id).Suggestions.All(s => s.Id != unclear.Id), "«No está claro» leaves the suggestions");
            }
        });

        t.Add("voices: an S3 project gains the S4 tables on its first write, and the D88 scale moves saved strictness to its step", () =>
        {
            using var w = new World(open: false);
            using (var connection = ProjectStore.OpenForTests(w.ProjectFolder))
                SqliteStore.Execute(connection, """
                    DROP TABLE deleted_clips; DROP TABLE composed_clips; DROP TABLE extraction_memo; ALTER TABLE sources DROP COLUMN audio_track; ALTER TABLE source_items DROP COLUMN audio_track; ALTER TABLE source_items DROP COLUMN original_mtime;
                    DROP TABLE export_files; DROP TABLE export_numbers; DROP TABLE exports; DROP TABLE clip_edits; DROP TABLE clips; DROP TABLE extractions; DROP TABLE sound_windows;
                    DROP TABLE item_flags; DROP TABLE source_answers; DROP TABLE phrase_labels; DROP TABLE voices;
                    DROP TABLE phrases; DROP TABLE preparations; DELETE FROM schema_migrations WHERE version >= 5;
                    """);
            Assert.True(w.Voices().Voices.Count == 0, "an S3 project reads with no voices");
            using (var connection = ProjectStore.OpenForTests(w.ProjectFolder))
                Assert.Equal(4, SqliteStore.CurrentVersion(connection), "reading does not migrate it");
            w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando"));
            using (var connection = ProjectStore.OpenForTests(w.ProjectFolder))
                Assert.Equal(ProjectStore.Migrations.Max(m => m.Version), SqliteStore.CurrentVersion(connection), "a write migrates it to the current version");
            foreach (var (stored, expected) in new[] { ("0.65|0.10", (0.35, 0.10)), ("0.72|0.13", (0.40, 0.13)), ("0.60|0.10", (0.30, 0.08)), ("0.80|0.16", (0.45, 0.16)) })
            {
                w.Engine.ShutdownAsync().Wait();
                var app = new AppStore(w.Data);
                var values = stored.Split('|');
                app.Set((AppStore.KeyVoiceMinSimilarity, values[0]), (AppStore.KeyVoiceMargin, values[1]), (AppStore.KeyVoiceScale, "1"));
                w.Engine = w.New();
                var processing = w.Engine.GetProcessingSettings();
                Assert.Equal(expected, (processing.VoiceMinSimilarity, processing.VoiceMargin), $"{stored} moves to its step");
            }
            w.Engine.SetProcessingSettings(ProcessingLimits.Defaults with { VoiceMinSimilarity = 0.62 });
            w.Engine.ShutdownAsync().Wait();
            w.Engine = w.New();
            Assert.Equal(0.62, w.Engine.GetProcessingSettings().VoiceMinSimilarity, "a value saved under the new scale is kept");
        });
    }

    // ------------------------------------------------------------------ infrastructure

    static void RegisterInfrastructure(TestRunner t)
    {
        t.Add("preparation: the inference supervisor reads progress lines, and starts the process again after it dies (D87 point 11)", async () =>
        {
            using var temp = new TempDir();
            var exe = TestHost.Exe;
            var script = temp.Sub("fake-inference.py");
            File.WriteAllText(script, "fake");
            var crash = temp.Sub("crash");
            Directory.CreateDirectory(crash);
            Environment.SetEnvironmentVariable("CLIPPER_FAKE_CRASH", crash);
            var host = new InferenceHost(() => new InferencePaths(exe, script, temp.Path, temp.Sub("inference.log")));
            var preparer = new InferenceVoicePreparer(() => true, host);
            try
            {
                var wav = temp.Sub("speech.wav");
                File.WriteAllText(wav, "FLAC ep 0");
                var progress = new List<double>();
                var transcript = await preparer.TranscribeAsync(wav, "en", 60, p => { lock (progress) progress.Add(p); }, CancellationToken.None);
                Assert.True(transcript.Segments.Count == 2 && transcript.Segments[0].Words.Count == 2, "segments and words");
                Assert.True(progress.Contains(0.5) && progress.Contains(1), "progress lines reach the caller");
                Assert.Equal("Hello there.|Stay close.", string.Join("|", VoiceRules.Split(transcript).Select(p => p.Text)), "phrases from the reply");
                var vectors = await preparer.EmbedAsync(wav, [(0.0, 1.0), (2.0, 3.5)], _ => { }, CancellationToken.None);
                Assert.True(vectors.Count == 2 && vectors.All(v => v is { Length: 192 } && v[0] == 1), "fingerprints decoded");
                File.WriteAllText(Path.Combine(crash, "ep"), "");
                var failed = await Assert.FailsAsyncCore(ErrorCodes.PreparationFailed, () => preparer.TranscribeAsync(wav, "en", 60, _ => { }, CancellationToken.None));
                Assert.Equal("exited", failed.Args.GetValueOrDefault("reason"), "the process died during the request");
                await preparer.TranscribeAsync(wav, "en", 60, _ => { }, CancellationToken.None);
                Assert.Equal(2, host.Starts, "started again for the next request");
            }
            finally
            {
                await host.StopAsync();
                Environment.SetEnvironmentVariable("CLIPPER_FAKE_CRASH", null);
            }
        });

        t.Add("preparation: with the real supervisor, a process that dies is started again and the file prepared (D87 point 11)", () =>
        {
            var temp = new TempDir();
            var exe = TestHost.Exe;
            var script = temp.Sub("fake-inference.py");
            File.WriteAllText(script, "fake");
            var crash = temp.Sub("crash");
            Directory.CreateDirectory(crash);
            File.WriteAllText(Path.Combine(crash, "crashy"), "");
            Environment.SetEnvironmentVariable("CLIPPER_FAKE_CRASH", crash);
            var host = new InferenceHost(() => new InferencePaths(exe, script, temp.Path, temp.Sub("inference.log")));
            try
            {
                using var w = new World(preparer: new InferenceVoicePreparer(() => true, host));
                var path = Path.Combine(w.Originals, "crashy.mkv");
                File.WriteAllText(path, AcquisitionTests.FakeMedia.Content("crashy", 60_000));
                w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [path], null));
                w.WaitPrepared(1);
                Assert.Equal(2, host.Starts, "the second process prepared it");
                Assert.Equal(2, ProjectStore.ReadVoices(w.ProjectFolder).Phrases.Count, "its two phrases");
            }
            finally
            {
                host.StopAsync().Wait();
                Environment.SetEnvironmentVariable("CLIPPER_FAKE_CRASH", null);
                temp.Dispose();
            }
        });

        t.Add("voices: the API reads voices, confirms samples, answers a file and chooses nothing on one card", async () =>
        {
            using var temp = new TempDir();
            var media = new AcquisitionTests.FakeMedia();
            var preparer = new FakePreparer();
            preparer.Scripts["api"] = Script(30, 14, ("Mando", 1));
            await using var app = TestHost.Build(new EngineOptions
            {
                DataDirectory = temp.Sub("data"), RecycleBin = new FakeRecycleBin(temp.Sub("bin")),
                Models = TestPc.Models(new OneCard()),
                Sources = new SourcesOptions { Media = media, Language = new AcquisitionTests.FakeLanguage(), Links = new AcquisitionTests.FakeLinks() },
                Voices = new VoicesOptions { Preparer = preparer },
            });
            await app.StartAsync();
            using var client = TestHost.Client(app);
            await client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, temp.Sub("Biblioteca")));
            var project = await client.CreateProjectAsync("Squire", "game-communication");
            await client.OpenProjectAsync(project.Id);
            var original = temp.Sub("api.mkv");
            File.WriteAllText(original, AcquisitionTests.FakeMedia.Content("api"));
            await client.AddSourcesAsync(project.Id, new SourceAddRequest(SourceKind.File, [original], null));
            ProjectVoicesDto voices;
            var until = DateTime.UtcNow.AddSeconds(15);
            while ((voices = await client.VoicesAsync(project.Id)).Questions.Count == 0)
            {
                if (DateTime.UtcNow > until) throw new Exception("no question");
                await Task.Delay(50);
            }
            var question = voices.Questions.Single();
            await client.AnswerSourceAsync(project.Id, question.ItemId, new SourceAnswerRequest(null, "Squire Boy"));
            voices = await client.VoicesAsync(project.Id);
            var squire = voices.Voices.Single();
            Assert.Equal(VoiceState.AnsweredOnly, squire.State, "answered through the API");
            await client.AnswerSourceAsync(project.Id, question.ItemId, new SourceAnswerRequest(null, null));
            await client.DeclineSingleVoiceAsync(project.Id, question.ItemId);
            voices = await client.VoicesAsync(project.Id, 10);
            Assert.Equal(10, voices.Pool.Count, "pool size from the query");
            var heard = voices.Pool[0];
            var piece = await client.AudioAsync(project.Id, heard.ItemId, heard.StartMs, heard.EndMs - heard.StartMs);
            Assert.True(piece.Length == (heard.EndMs - heard.StartMs) * 96
                && BinaryPrimitives.ReadInt16LittleEndian(piece) == AcquisitionTests.FakeMedia.Sample(heard.StartMs * 48), "a sample's audio through the API");
            await Assert.FailsAsync(ErrorCodes.SourceNotFound, () => client.AudioAsync(project.Id, Guid.NewGuid(), 0, 1_000));
            await client.SetPhraseLabelAsync(project.Id, voices.Pool[0].Id, new PhraseLabelRequest(PhraseLabelKind.Voice, squire.Id, null));
            var detail = await client.VoiceAsync(project.Id, squire.Id);
            Assert.Equal(1, detail.References.Count, "a reference");
            var count = await client.VoiceCountAsync(project.Id, squire.Id, 0.3, 0.08);
            Assert.True(count.Phrases >= 0, "a count");
            await client.SetVoiceStrictnessAsync(project.Id, squire.Id, new VoiceStrictnessRequest(0.4, 0.13));
            Assert.True(!(await client.SetVoiceNamedAsync(project.Id, squire.Id, new VoiceNamedRequest(false, ["Sire"]))).SearchesName
                && (await client.VoiceAsync(project.Id, squire.Id)).Named is { On: false, ByHand: true, OwnNames: false, Names: ["Sire"] }, "the search near the name through the API");
            await Assert.FailsAsync(ErrorCodes.VoiceNameTaken, () => client.AddVoiceAsync(project.Id, "squire boy"));
            await Assert.FailsAsync(ErrorCodes.VoiceNotFound, () => client.VoiceAsync(project.Id, Guid.NewGuid()));
            await client.RenameVoiceAsync(project.Id, squire.Id, "Squire");
            await client.RemoveVoiceAsync(project.Id, squire.Id);
            Assert.Equal(0, (await client.VoicesAsync(project.Id)).Voices.Count, "removed");
            var models = await client.ModelsAsync(true);
            Assert.True(models.Gpus is { Count: 1 } && models.ChosenGpu is null, "one card: nothing to choose");
            await Assert.FailsAsync(ErrorCodes.InvalidRequest, () => client.ChooseGpuAsync("GPU-unknown"));
            await app.StopAsync();
        });

        t.Add("models: the graphics card is chosen among several compatible ones and reaches llama-server (D87 point 10)", () =>
        {
            var csv = """
                NVIDIA GeForce RTX 5090, 32607, 591.44, 12.0, GPU-aaaa
                NVIDIA GeForce RTX 3070, 8192, 591.44, 8.6, GPU-bbbb
                NVIDIA GeForce GTX 980, 4096, 591.44, 5.2, GPU-cccc
                """;
            var all = NvidiaSmiProbe.ParseAll(csv);
            // S11.1 (D174): a card below the floor is choosable; only one the engine cannot run (Maxwell here) is refused.
            Assert.True(all.Count == 3 && all[1].Uuid == "GPU-bbbb" && all[2].Status == GpuStatus.Unsupported, "every card with its UUID");
            Assert.Equal("NVIDIA GeForce RTX 5090", NvidiaSmiProbe.Parse(csv).Name, "the best is still the most capable");
            Assert.Equal("NVIDIA GeForce RTX 5090", NvidiaSmiProbe.Parse("NVIDIA GeForce RTX 5090, 32607, 591.44, 12.0").Name, "lines without a UUID still read (S1)");
            var listing = """
                Available devices:
                  Vulkan0: NVIDIA GeForce RTX 5090 (32607 MiB, 30927 MiB free)
                  Vulkan1: AMD Radeon(TM) Graphics (24576 MiB, 24000 MiB free)
                  Vulkan2: NVIDIA GeForce RTX 3070 (8192 MiB, 7000 MiB free)
                """;
            Assert.Equal("Vulkan2", LlamaServerLauncher.MatchDevice(listing, new ChosenCard("NVIDIA GeForce RTX 3070", 0)), "the 3070 is Vulkan2");
            Assert.Equal(null, LlamaServerLauncher.MatchDevice(listing, new ChosenCard("NVIDIA GeForce RTX 3070", 1)), "no second 3070");
            var ti = "  Vulkan0: NVIDIA GeForce RTX 3070 Ti (8192 MiB, 7000 MiB free)\n  Vulkan1: NVIDIA GeForce RTX 3070 (8192 MiB, 7000 MiB free)";
            Assert.Equal("Vulkan1", LlamaServerLauncher.MatchDevice(ti, new ChosenCard("NVIDIA GeForce RTX 3070", 0)), "a 3070 is not a 3070 Ti (review 7)");
            using var w = new GpuWorld(new SeveralCards(all));
            var models = w.Engine.GetModels(true);
            Assert.True(models.Gpus!.Count == 3 && models.ChosenGpu is null, "nothing chosen yet");
            models = w.Engine.ChooseGpuAsync("GPU-bbbb").Result;
            Assert.True(models.ChosenGpu == "GPU-bbbb" && models.Gpu.Name == "NVIDIA GeForce RTX 3070", "the 3070 chosen and shown");
            Assert.True(w.Engine.ChooseGpuAsync("GPU-cccc").Exception?.InnerException is ClipperException { Code: ErrorCodes.InvalidRequest }, "a card the engine cannot run is refused");
            w.Engine.ShutdownAsync().Wait();
            w.Engine = w.New(new SeveralCards([all[0]]));
            Assert.True(w.Engine.GetModels(true).ChosenGpu is null, "with one card left, the choice no longer applies");
        });
    }

    sealed class OneCard : IGpuProbe
    {
        public GpuDto Probe() => new("NVIDIA GeForce RTX 5090", 32L << 30, "591.44", "12.0", GpuStatus.Compatible, "GPU-only");
    }

    sealed class SeveralCards(IReadOnlyList<GpuDto> cards) : IGpuProbe
    {
        public GpuDto Probe() => NvidiaSmiProbe.Best(cards);
        public IReadOnlyList<GpuDto> ProbeAll() => cards;
    }

    sealed class GpuWorld : IDisposable
    {
        public readonly TempDir Temp = new();
        public ClipperEngine Engine;

        public GpuWorld(IGpuProbe probe) => Engine = New(probe);

        public ClipperEngine New(IGpuProbe probe) => new(new EngineOptions
        {
            DataDirectory = Temp.Sub("data"), RecycleBin = new FakeRecycleBin(Temp.Sub("bin")),
            Models = TestPc.Models(probe),
            Voices = new VoicesOptions { Preparer = new FakePreparer { Ready = false } },
        });

        public void Dispose()
        {
            Engine.ShutdownAsync().Wait(TimeSpan.FromSeconds(10));
            Temp.Dispose();
        }
    }
}
