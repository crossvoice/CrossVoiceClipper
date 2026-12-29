using System.Buffers.Binary;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using CrossVoiceClipper.Host;
using Line = CrossVoiceClipper.Tests.VoiceTests.Line;
using World = CrossVoiceClipper.Tests.VoiceTests.World;

namespace CrossVoiceClipper.Tests;

/// <summary>Slice S5: extraction (D96–D106) with a fake classifier, a fake sound detector and fake clip audio:
/// the rules (units, cutting, background, special sounds and their category and character, the decision and the
/// category text), storage (schema 6, published clips kept, a removed character), the queue (start, pause, resume,
/// cancel, files joining, «Volver a extraer», a failed classification), noise reduction with its voice check,
/// translation and the API.</summary>
static class ExtractionTests
{
    /// <summary>Classifies by keyword: a unit with «follow» is follow, «thanks» is thanks, «crash» fails, and
    /// «maybe» is not confirmed by the verification; anything else is none.</summary>
    internal sealed class FakeClassifier : IClipClassifier
    {
        public int Classified;
        public int UnitsClassified;
        public int Translations;
        public int CategoryTranslations;
        public bool FailTranslation { get; set; }
        public bool FailCategory { get; set; }
        /// <summary>S7: the verification confirms every category, «maybe» included.</summary>
        public bool VerifyAll { get; set; }
        /// <summary>D319: no category takes anything.</summary>
        public bool FitsNone { get; set; }
        public TaskCompletionSource? Gate { get; set; }
        /// <summary>Calls that pass before <see cref="Gate"/> holds the rest.</summary>
        public int GateAfter { get; set; }
        public readonly List<IReadOnlyList<ClassifyCategory>> Categories = [];
        /// <summary>D226: the words of every unit classified, in order.</summary>
        public readonly List<string> Units = [];
        /// <summary>s8.1: the language model «does not load» for this reason, as the real classifier's first request
        /// throws when llama-server cannot start.</summary>
        public string? LoadFailure { get; set; }
        /// <summary>s8.3: a file with a line saying «explode» fails its classification every time while this is on.</summary>
        public bool Explode { get; set; } = true;
        public int Prepared;
        /// <summary>Called at the start of each request, in its own flow.</summary>
        public Action? Asked { get; set; }

        ClipperException LoadError(string reason) => new(ErrorCodes.ModelsLlmLoadFailed, "fake", ClipperException.Arg("reason", reason));

        public Task PrepareAsync(CancellationToken cancellation)
        {
            Interlocked.Increment(ref Prepared);
            return LoadFailure is { } reason ? Task.FromException(LoadError(reason)) : Task.CompletedTask;
        }

        public async Task<IReadOnlyList<ClassifyMatch>> ClassifyAsync(IReadOnlyList<ClassifyUnit> units, IReadOnlyList<ClassifyCategory> categories,
            Action<double> progress, Action<ClassifierResponse> responded, CancellationToken cancellation)
        {
            var call = Interlocked.Increment(ref Classified);
            Asked?.Invoke();
            if (LoadFailure is { } failure) throw LoadError(failure);
            if (Explode && units.Any(u => string.Join(" ", u.Words).Contains("explode", StringComparison.OrdinalIgnoreCase)))
                throw new ClipperException(ErrorCodes.ExtractionFailed, "fake: the file fails");
            lock (Categories) Categories.Add(categories);
            if (Gate is { } gate && call > GateAfter) await gate.Task.WaitAsync(cancellation);
            Interlocked.Add(ref UnitsClassified, units.Count);
            lock (Units) Units.AddRange(units.Select(u => string.Join(" ", u.Words)));
            progress(0.5);
            var result = new List<ClassifyMatch>();
            foreach (var unit in units)
            {
                var text = string.Join(" ", unit.Words).ToLowerInvariant();
                if (text.Contains("crash")) { result.Add(new ClassifyMatch(unit.Id, null, 0, unit.Words.Count - 1, "", false, Failed: true)); continue; }
                var category = text.Contains("follow") ? "follow" : text.Contains("thanks") ? "thanks" : null;
                if (FitsNone || category is null || categories.All(c => c.Id != category)) { result.Add(new ClassifyMatch(unit.Id, null, 0, unit.Words.Count - 1, "none", false)); continue; }
                var fits = VerifyAll || !text.Contains("maybe");
                result.Add(new ClassifyMatch(unit.Id, category, 0, unit.Words.Count - 1, "keyword", fits, CheckReason: fits ? "fits" : "does not fit"));
            }
            // The «Modelo local» box: one proposal for the call and, when something was categorized, one check.
            responded(new ClassifierResponse(ClassifierPhase.Classify, 1, 1, 1, false,
                result.Select(m => new ClassifierAnswer(m.UnitId, m.CategoryId, m.FirstWord, m.LastWord, null, m.Reason)).ToList()));
            var categorized = result.Where(m => m.CategoryId is not null && !m.Failed).ToList();
            if (categorized.Count > 0)
            {
                responded(new ClassifierResponse(ClassifierPhase.Check, 0, 1, 0, false, [], Starting: true));
                responded(new ClassifierResponse(ClassifierPhase.Check, 1, 1, 1, false,
                    categorized.Select(m => new ClassifierAnswer(m.UnitId, null, 0, 0, m.Verified, m.Verified ? "fits" : "does not fit")).ToList()));
            }
            return result;
        }

        public Task<IReadOnlyDictionary<string, string>> TranslateAsync(IReadOnlyList<(string Id, string Text)> texts, string language, CancellationToken cancellation)
        {
            Interlocked.Increment(ref Translations);
            if (FailTranslation) throw new ClipperException(ErrorCodes.ExtractionFailed, "fake: no translation", ClipperException.Arg("reason", "llm"));
            IReadOnlyDictionary<string, string> result = texts.ToDictionary(t => t.Id, t => $"{language.ToUpperInvariant()}: {t.Text}");
            return Task.FromResult(result);
        }

        public Task<CategoryTextDto?> TranslateCategoryAsync(CategoryTextDto own, CancellationToken cancellation)
        {
            Interlocked.Increment(ref CategoryTranslations);
            return Task.FromResult<CategoryTextDto?>(FailCategory ? null : own with { Definition = "EN: " + own.Definition });
        }
    }

    /// <summary>Masters as real 48 kHz PCM16 WAV files of the asked length; the cleaned voice can be made to
    /// change, to check the voice check after cleaning.</summary>
    internal sealed class FakeClipAudio : IClipAudio
    {
        public bool Ready { get; set; } = true;
        public int Denoised;
        public float[]? CleanedVoice { get; set; }
        /// <summary>Each raw cut asked for, as (start, length) in milliseconds.</summary>
        public readonly List<(long StartMs, long LengthMs)> RawCuts = [];
        /// <summary>How many times the cleaning was made ready ahead of a save or a cleaned listen.</summary>
        public int Readied;
        /// <summary>How far a clip's voice stands over its noise, in dB, from its times (D313), and each stretch measured.</summary>
        public Func<long, long, double?> OverNoise { get; set; } = (_, _) => 60;
        public readonly List<(long StartMs, long EndMs)> Measured = [];

        public Task<IReadOnlyList<double?>> VoiceOverNoiseAsync(string flac, IReadOnlyList<(long StartMs, long EndMs)> spans, CancellationToken cancellation)
        {
            lock (Measured) Measured.AddRange(spans);
            return Task.FromResult<IReadOnlyList<double?>>(spans.Select(s => OverNoise(s.StartMs, s.EndMs)).ToList());
        }

        /// <summary>D318: whether the echo model is there, and each piece asked without echo, with the seconds the model heard.</summary>
        public bool EchoReady { get; set; }
        public readonly List<(long StartMs, long LengthMs, double Heard)> WithoutEcho = [];

        public Task RemoveEchoAsync(string inputWav, long startMs, long lengthMs, string outputWav, CancellationToken cancellation)
        {
            lock (WithoutEcho) WithoutEcho.Add((startMs, lengthMs, (new FileInfo(inputWav).Length - 44) / 96_000.0));
            Interlocked.Add(ref _pieceMs, startMs);
            WriteWav(outputWav, lengthMs, 700);
            return Task.CompletedTask;
        }

        /// <summary>D322: where a phrase starts and ends, from its words' times in the file; by default a tenth of a second before its first word and a
        /// quarter after its last one, never into the words beside it. And each one asked for, with the file it was looked for in.</summary>
        public Func<ClipWordTimes, ClipEdges>? Edges { get; set; }
        public readonly List<(ClipWordTimes Words, string Wav)> Looked = [];
        /// <summary>D322: what a clip is left with once heard, all of it by default, and each one heard.</summary>
        public Func<ClipToHear, ClipEdges>? Listens { get; set; }
        public readonly List<(ClipToHear Clip, string? Language)> Listened = [];

        long _pieceMs;

        public static ClipEdges Margins(ClipWordTimes words) => new(Math.Max(words.FirstStartMs - ExtractionRules.LeadMs, words.PreviousEndMs ?? long.MinValue),
            Math.Min(words.LastEndMs + ExtractionRules.TailMs, words.NextStartMs ?? long.MaxValue));

        public Task<ClipEdges> EdgesAsync(string wav, ClipWordTimes words, CancellationToken cancellation)
        {
            // The piece asked for last is the one in the WAV: from where it starts in the file, its times there.
            var from = Interlocked.Read(ref _pieceMs);
            var file = words.From(-from);
            lock (Looked) Looked.Add((file, wav));
            var edges = (Edges ?? Margins)(file);
            return Task.FromResult(edges with { StartMs = edges.StartMs - from, EndMs = edges.EndMs - from });
        }

        public Task<IReadOnlyList<ClipEdges>> ListenAsync(IReadOnlyList<ClipToHear> clips, string? language, CancellationToken cancellation)
        {
            lock (Listened) Listened.AddRange(clips.Select(c => (c, language)));
            return Task.FromResult<IReadOnlyList<ClipEdges>>([.. clips.Select(c => Listens?.Invoke(c) ?? new ClipEdges(c.StartMs, c.EndMs))]);
        }

        /// <summary>D317: how alike the parts of a join sound, by its place in the request; alike by default. And each file asked about.</summary>
        public Func<int, SceneWordFit?>? WordFits { get; set; }
        public Func<int, ScenePhraseFit?>? PhraseFits { get; set; }
        public readonly List<(string Flac, SceneFitRequest Request)> Compared = [];
        /// <summary>D317: what comes out of making a line, and what is heard in it (its own words by default).</summary>
        public Func<SceneLine, SceneJoinResult>? Joins { get; set; }
        public Func<string, string>? Hears { get; set; }
        public readonly List<(SceneLine Line, long PauseMs, bool Clean, bool Echo)> Joined = [];
        readonly Dictionary<string, string> _says = [];

        /// <summary>Awaited while a file's joins are measured, to hold it as a long file does.</summary>
        public Func<CancellationToken, Task>? Measuring { get; set; }

        public async Task<(IReadOnlyList<SceneWordFit?> Words, IReadOnlyList<ScenePhraseFit?> Phrases)> SceneFitAsync(string flac, SceneFitRequest request,
            CancellationToken cancellation)
        {
            if (Measuring is { } measuring) await measuring(cancellation);
            lock (Compared) Compared.Add((flac, request));
            return (
                request.WordPairs.Select((p, i) => WordFits is { } f ? f(i)
                    : new SceneWordFit(5, request.Words[p.First].StartMs / 1000.0 + 0.1, request.Words[p.Second].StartMs / 1000.0 + 0.1, 0.5)).ToList(),
                request.PhrasePairs.Select((_, i) => PhraseFits is { } f ? f(i) : new ScenePhraseFit(3, 1, 1, 1)).ToList());
        }

        public Task<SceneJoinResult> SceneJoinAsync(string flac, SceneLine line, long pauseMs, bool clean, bool echo, string outputWav, CancellationToken cancellation)
        {
            lock (Joined) Joined.Add((line, pauseMs, clean, echo));
            var parts = line.Parts.Select((p, i) => (p.Sentence.Words[p.From].StartMs + (p.Join == SceneJoinKinds.Word ? 100 : 0),
                line.Joins.ElementAtOrDefault(i) is { Kind: SceneJoinKinds.Word } next ? next.First.Words[next.FirstEnd].StartMs + 100 : p.Sentence.Words[p.To - 1].EndMs)).ToList();
            WriteWav(outputWav, parts.Sum(p => p.Item2 - p.Item1));
            // The master is trimmed from this file into one beside it, without «.raw».
            lock (_says) _says[outputWav.Replace(".raw.wav", ".wav", StringComparison.Ordinal)] = line.Text;
            return Task.FromResult(Joins?.Invoke(line) ?? new SceneJoinResult([.. parts.Select(_ => 0.2)],
                [.. line.Joins.Select(j => j.Kind == SceneJoinKinds.Word ? 0.9 : (double?)null)], false, parts));
        }

        public Task<IReadOnlyList<string>> HeardAsync(IReadOnlyList<string> wavs, string? language, CancellationToken cancellation)
        {
            lock (_says) return Task.FromResult<IReadOnlyList<string>>(wavs.Select(w => Hears?.Invoke(_says[w]) ?? _says[w]).ToList());
        }

        public static void WriteWav(string path, long lengthMs, double amplitude = 1000)
        {
            var samples = (int)Math.Max(1, lengthMs * 48);
            var data = new byte[samples * 2];
            for (var i = 0; i < samples; i++) BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(i * 2), (short)(amplitude * Math.Sin(i / 20.0)));
            using var stream = File.Create(path);
            Span<byte> header = stackalloc byte[44];
            "RIFF"u8.CopyTo(header);
            BinaryPrimitives.WriteInt32LittleEndian(header[4..], 36 + data.Length);
            "WAVEfmt "u8.CopyTo(header[8..]);
            BinaryPrimitives.WriteInt32LittleEndian(header[16..], 16);
            BinaryPrimitives.WriteInt16LittleEndian(header[20..], 1);
            BinaryPrimitives.WriteInt16LittleEndian(header[22..], 1);
            BinaryPrimitives.WriteInt32LittleEndian(header[24..], 48000);
            BinaryPrimitives.WriteInt32LittleEndian(header[28..], 96000);
            BinaryPrimitives.WriteInt16LittleEndian(header[32..], 2);
            BinaryPrimitives.WriteInt16LittleEndian(header[34..], 16);
            "data"u8.CopyTo(header[36..]);
            BinaryPrimitives.WriteInt32LittleEndian(header[40..], data.Length);
            stream.Write(header);
            stream.Write(data);
        }

        public Task CutAsync(string flac, long startMs, long lengthMs, string outputWav, long fadeMs, CancellationToken cancellation)
        {
            WriteWav(outputWav, lengthMs);
            return Task.CompletedTask;
        }

        public Task CutRawAsync(string flac, long startMs, long lengthMs, string outputWav, CancellationToken cancellation)
        {
            lock (RawCuts) RawCuts.Add((startMs, lengthMs));
            Interlocked.Exchange(ref _pieceMs, startMs);
            WriteWav(outputWav, lengthMs);
            return Task.CompletedTask;
        }

        public Task ReadyCleaningAsync(CancellationToken cancellation)
        {
            Interlocked.Increment(ref Readied);
            return Task.CompletedTask;
        }

        public Task DenoiseAsync(string inputWav, string outputWav, CancellationToken cancellation)
        {
            Interlocked.Increment(ref Denoised);
            // A cleaned piece sounds different from a raw cut, so a master written over shows.
            WriteWav(outputWav, (new FileInfo(inputWav).Length - 44) / 96, 400);
            return Task.CompletedTask;
        }

        public Task TrimAsync(string inputWav, long startMs, long lengthMs, string outputWav, long fadeMs, CancellationToken cancellation)
        {
            // As loud as the piece it comes from.
            var piece = File.ReadAllBytes(inputWav).AsSpan(44);
            short loudest = 0;
            for (var i = 0; i + 1 < piece.Length; i += 2) loudest = Math.Max(loudest, BinaryPrimitives.ReadInt16LittleEndian(piece[i..]));
            WriteWav(outputWav, lengthMs, loudest);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<float[]?>> FingerprintsAsync(IReadOnlyList<string> wavs, CancellationToken cancellation)
        {
            IReadOnlyList<float[]?> result = wavs.Select(_ => CleanedVoice).ToList();
            return Task.FromResult(result);
        }
    }

    /// <summary>Sound windows from a list of (start s, end s, column, score): every window inside one gets that score.</summary>
    internal sealed class FakeSounds(params (double Start, double End, string Column, float Score)[] events) : ISoundDetector
    {
        public static readonly string[] Columns = [SoundGroups.Laughter, SoundGroups.Screams, SoundGroups.CryingWhimpering, SoundGroups.SighsEffort, "speech", "music", "effects"];

        public Task<SoundWindowsResult> DetectAsync(string wav, double seconds, Action<double> progress, CancellationToken cancellation)
        {
            var rows = new List<float[]>();
            for (var i = 0; i + 2 <= seconds + 0.001; i++)
            {
                var row = new float[Columns.Length];
                foreach (var e in events)
                    if (i >= e.Start - 0.001 && i + 2 <= e.End + 0.001) row[Array.IndexOf(Columns, e.Column)] = e.Score;
                rows.Add(row);
            }
            return Task.FromResult(new SoundWindowsResult(2, 1, Columns, rows));
        }
    }

    static ExtractionPhrase P(string id, long start, long end, string text, Guid? voice, bool doubtful = false) =>
        new(id, start, end, text, -0.2, [new PhraseWord(start, end, text, 0.9)], voice, doubtful, false);

    static SoundWindowsRecord Windows(params (int Index, string Column, float Score)[] cells)
    {
        var rows = Enumerable.Range(0, 30).Select(_ => new float[FakeSounds.Columns.Length]).ToList();
        foreach (var (index, column, score) in cells) rows[index][Array.IndexOf(FakeSounds.Columns, column)] = score;
        return new SoundWindowsRecord(Guid.NewGuid(), 2, 1, 0, FakeSounds.Columns, rows);
    }

    internal sealed class Setup : IDisposable
    {
        public readonly FakeClassifier Classifier = new();
        public readonly FakeClipAudio Audio = new();
        public readonly World W;

        public Setup(ISoundDetector? sounds = null, int chunk = ExtractionRules.ClassifyChunk, IPhraseComposer? composer = null, int perCategory = 3,
            AssistantOptions? assistant = null)
        {
            W = new World(extraction: new ExtractionOptions { Classifier = Classifier, Audio = Audio, RetryDelay = TimeSpan.FromMilliseconds(50), ClassifyChunk = chunk,
                Composer = composer, ComposePerCategory = perCategory },
                sounds: sounds, assistant: assistant);
        }

        public void WaitUntil(Func<bool> done, string what, int seconds = 10)
        {
            var until = DateTime.UtcNow.AddSeconds(seconds);
            while (!done())
            {
                if (DateTime.UtcNow > until) throw new Exception($"timed out waiting for {what}");
                Thread.Sleep(20);
            }
        }

        public ClipperEngine Engine => W.Engine;
        public Guid Project => W.Project;

        /// <summary>A file of Mando's lines, answered as all Mando's (D85).</summary>
        public (Guid Source, Guid Item, Guid Mando) MandoFile(string id, List<Line> lines)
        {
            var source = W.AddFile(id, lines);
            W.WaitFor(s => s.Sources.SelectMany(x => x.Items).Any(i => i.Id != Guid.Empty && i.Preparation == PreparationState.Prepared && s.Sources.First(x => x.Id == source).Items.Single().Id == i.Id), "prepared");
            var item = W.Item(source).Id;
            var mando = Engine.GetVoices(Project, 24, null).Voices.FirstOrDefault(v => v.Name == "Mando")?.Id
                ?? Engine.AddVoice(Project, new VoiceCreateRequest("Mando")).Id;
            Engine.AnswerSource(Project, item, new SourceAnswerRequest(mando, null));
            return (source, item, mando);
        }

        /// <summary>A file with twelve reference lines of Mando and the given lines; Mando gets six references from
        /// the project's phrases (a single-voice file shows no samples to assign).</summary>
        public (Guid Source, Guid Mando) MandoWithReferences(string id, List<Line> lines)
        {
            var all = Enumerable.Range(0, 12).Select(i => new Line(60 + i * 3, 61.5 + i * 3, $"reference line {i}", "Mando")).ToList();
            all.InsertRange(0, lines);
            var source = W.AddFile(id, all);
            W.WaitFor(x => x.Sources.First(v => v.Id == source).Items.Single().Preparation == PreparationState.Prepared, "prepared");
            var mando = Engine.AddVoice(Project, new VoiceCreateRequest("Mando")).Id;
            var item = W.Item(source).Id;
            foreach (var phrase in ProjectStore.ReadVoices(W.ProjectFolder).Phrases.Where(x => x.ItemId == item && x.Text.StartsWith("reference", StringComparison.Ordinal)).Take(6))
                Engine.SetPhraseLabel(Project, phrase.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, mando, null));
            return (source, mando);
        }

        public void English() => W.Language.Piece = _ => new LanguagePiece("en", 0.98);

        public IReadOnlyList<ClipDto> WaitClips(Func<IReadOnlyList<ClipDto>, bool> done, string what, int seconds = 10)
        {
            var until = DateTime.UtcNow.AddSeconds(seconds);
            while (true)
            {
                var clips = Engine.GetClips(Project).Clips;
                if (done(clips)) return clips;
                if (DateTime.UtcNow > until) throw new Exception($"timed out waiting for {what}");
                Thread.Sleep(25);
            }
        }

        public ExtractionDto WaitDone(int files = 1, int seconds = 20)
        {
            var until = DateTime.UtcNow.AddSeconds(seconds);
            while (true)
            {
                var e = Engine.GetExtraction(Project);
                if (e.Items.Count(i => i.Stage is ExtractionStage.Done or ExtractionStage.Failed) >= files) return e;
                if (DateTime.UtcNow > until)
                    throw new Exception("timed out waiting for the extraction: " + string.Join("; ", e.Items.Select(i => $"{i.Name} {i.Stage} {i.Error}")));
                Thread.Sleep(25);
            }
        }

        public void Dispose() => W.Dispose();
    }

    internal static List<Line> MandoLines() =>
    [
        new(5, 7, "Follow me now", "Mando"),
        new(10, 12, "Thanks for the help friend", "Mando"),
        new(15, 17, "The weather is nice today", "Mando"),
        new(20, 22, "Maybe follow the river", "Mando"),
        new(25, 27, "The crash site is close", "Mando"),
    ];

    public static void Register(TestRunner t)
    {
        // ------------------------------------------------------------------ rules
        t.Add("extraction rules: an unfinished phrase joins the next one of the same character within 1.5 s", () =>
        {
            var mando = Guid.NewGuid();
            var greef = Guid.NewGuid();
            Assert.True(ExtractionRules.Unfinished("Come with me and"), "a function word at the end");
            Assert.True(ExtractionRules.Unfinished("Listen,"), "a comma");
            Assert.True(!ExtractionRules.Unfinished("Come with me."), "a sentence end");
            var units = ExtractionRules.Units([P("a", 0, 1000, "If you follow me,", mando), P("b", 1500, 2500, "you will live.", mando),
                P("c", 3000, 4000, "Fine and", greef), P("d", 4500, 5000, "Not mine", mando), P("e", 9000, 9500, "Nobody", null)], 10_000);
            Assert.Equal(3, units.Count, "a joined pair, a phrase whose next one is another character's, and the last; nobody's phrase gives none");
            Assert.Equal(2, units[0].Phrases.Count, "the first two joined");
            var limited = ExtractionRules.Units([P("a", 0, 6000, "Long and", mando), P("b", 6500, 12_000, "longer.", mando)], 10_000);
            Assert.Equal(2, limited.Count, "a pair longer than the limit stays apart");
            var across = ExtractionRules.Units([P("a", 0, 1000, "I think that,", mando), P("b", 1200, 1500, "yeah", null), P("c", 1700, 2500, "we go.", mando)], 10_000);
            Assert.Equal(2, across.Count, "a phrase nobody holds in between keeps them apart (review 9)");
        });

        t.Add("extraction rules: a clip keeps 0.10 s before and 0.25 s after, never into its neighbours, and knows clean edges", () =>
        {
            var (start, end, clean, tooLong) = ExtractionRules.Cut(1000, 2000, 500, 3000, 10_000, 10_000);
            Assert.True(start == 900 && end == 2250 && clean && !tooLong, $"margins: {start}..{end} {clean}");
            (start, end, clean, _) = ExtractionRules.Cut(1000, 2000, 960, 2030, 10_000, 10_000);
            Assert.True(start == 960 && end == 2030 && !clean, $"neighbours close: {start}..{end} {clean}");
            (start, end, _, _) = ExtractionRules.Cut(50, 9900, null, null, 10_000, 20_000);
            Assert.True(start == 0 && end == 10_000, "the file's ends");
            // Review 5: the margins shrink to fit the limit; only words longer than it are too long.
            (start, end, _, tooLong) = ExtractionRules.Cut(1000, 10_800, null, null, 60_000, 10_000);
            Assert.True(end - start == 10_000 && start < 1000 && end > 10_800 && !tooLong, $"9.8 s of words fit 10 s: {start}..{end}");
            (start, end, _, tooLong) = ExtractionRules.Cut(1000, 11_500, null, null, 60_000, 10_000);
            Assert.True(tooLong && start == 900 && end == 11_750, $"10.5 s of words are too long: {start}..{end}");
        });

        t.Add("extraction rules: background is the music and effects of the windows a clip covers", () =>
        {
            var windows = Windows((5, "music", 0.5f), (6, "music", 0.5f), (12, "effects", 0.35f));
            Assert.True(ExtractionRules.Noisy(ExtractionRules.Background(windows, 5200, 7000)), "music behind");
            Assert.True(ExtractionRules.Noisy(ExtractionRules.Background(windows, 12_400, 13_400)), "effects behind");
            Assert.True(!ExtractionRules.Noisy(ExtractionRules.Background(windows, 20_000, 22_000)), "clean");
            Assert.True(!ExtractionRules.Noisy(ExtractionRules.Background(null, 0, 1000)), "no windows");
        });

        t.Add("extraction rules: a special sound is a run of windows at 0.15 or more where no confident word was heard", () =>
        {
            var words = new List<PhraseWord> { new(1000, 2000, "hello", 0.9), new(9000, 9500, "there", 0.9), new(15_400, 15_600, "eh", 0.2),
                new(20_000, 21_500, "go", 0.9), new(25_100, 25_500, "shout", 0.9), new(26_600, 27_000, "loud", 0.9) };
            var windows = Windows((3, SoundGroups.Laughter, 0.4f), (4, SoundGroups.Laughter, 0.6f), (8, SoundGroups.Screams, 0.9f),
                (14, SoundGroups.SighsEffort, 0.10f), (15, SoundGroups.CryingWhimpering, 0.2f), (21, SoundGroups.Laughter, 0.5f), (22, SoundGroups.Laughter, 0.5f),
                (25, SoundGroups.Screams, 0.8f), (26, SoundGroups.Screams, 0.8f));
            var events = ExtractionRules.SoundEvents(windows, words, 10_000);
            var laugh = events.Single(e => e.Group == SoundGroups.Laughter && e.StartMs < 10_000);
            Assert.True(laugh.StartMs >= 2000 && laugh.EndMs <= 9000 && laugh.CleanEdges, "the laugh between the words, clear of them");
            Assert.True(events.All(e => e.Group != SoundGroups.Screams), "a run with confident words in every window is speech (review 7)");
            Assert.True(events.All(e => e.Group != SoundGroups.SighsEffort), "below the threshold");
            Assert.True(events.Any(e => e.Group == SoundGroups.CryingWhimpering), "an unconfident word does not count as speech");
            var late = events.Single(e => e.Group == SoundGroups.Laughter && e.StartMs > 20_000);
            Assert.True(late.StartMs == 21_500 && !late.CleanEdges, $"a laugh against a word has no clean edge (review 6): {late.StartMs}..{late.EndMs}");
        });

        t.Add("extraction rules: a special sound goes to a sound category first and takes its character from context only (D102)", () =>
        {
            CategoryDto Cat(string id, string kind, params string[] groups) => new(id, id, null, kind, groups, new Dictionary<string, CategoryTextDto>());
            var active = new List<CategoryDto> { Cat("battle", CategoryKinds.SpeechOrSound, SoundGroups.Screams), Cat("scream", CategoryKinds.Sound, SoundGroups.Screams) };
            Assert.Equal("scream", ExtractionRules.SoundCategory(SoundGroups.Screams, active)?.Id, "the sound-only category first");
            Assert.True(ExtractionRules.SoundCategory(SoundGroups.Laughter, active) is null, "no category takes laughter");
            var mando = Guid.NewGuid();
            var greef = Guid.NewGuid();
            Assert.True(ExtractionRules.SoundVoice(greef, [], 0, 1000) == (greef, true), "an answered source is certain");
            var phrases = new List<ExtractionPhrase> { P("a", 0, 1000, "x", mando), P("b", 3000, 4000, "y", mando), P("c", 9000, 9500, "z", greef) };
            Assert.True(ExtractionRules.SoundVoice(null, phrases, 1500, 2500) == (mando, false), "the same character before and after: proposed");
            Assert.True(ExtractionRules.SoundVoice(null, phrases, 6000, 8000) == (greef, false), "only one side near: proposed");
            Assert.True(ExtractionRules.SoundVoice(null, [P("a", 0, 1000, "x", mando), P("b", 2000, 2500, "y", greef)], 1200, 1800) == (null, false), "different characters: nobody");
        });

        t.Add("extraction rules: the decision publishes only safe clips and names every reason (D24, D102)", () =>
        {
            var safe = new ClipFacts(ClipKind.Speech, true, true, false, true, true, false, false);
            Assert.Equal(ClipState.Published, ExtractionRules.Decide(safe).State, "a safe speech clip");
            var (state, reasons) = ExtractionRules.Decide(safe with { VoiceRecognized = false, CategoryVerified = false, Background = true });
            Assert.True(state == ClipState.Pending && reasons.SequenceEqual([ClipReasons.Voice, ClipReasons.Category, ClipReasons.Background]), string.Join(",", reasons));
            Assert.True(ExtractionRules.Decide(safe with { Uncategorized = true }).Reasons.SequenceEqual([ClipReasons.Uncategorized]), "uncategorized");
            var laugh = new ClipFacts(ClipKind.Sound, true, true, false, true, true, false, false, true, SoundGroups.Laughter);
            Assert.Equal(ClipState.Published, ExtractionRules.Decide(laugh).State, "a certain laugh publishes");
            Assert.True(ExtractionRules.Decide(laugh with { SoundCertain = false }).Reasons.SequenceEqual([ClipReasons.SoundWho]), "a proposed character waits");
            Assert.True(ExtractionRules.Decide(laugh with { SoundGroup = SoundGroups.SighsEffort }).Reasons.SequenceEqual([ClipReasons.SoundGroup]), "a sigh waits");
        });

        t.Add("extraction rules: a category is classified with its English text, or the user's own, and left out when incomplete", () =>
        {
            var english = new CategoryTextDto("Agrees", ["Yes."], "No refusals.");
            var builtIn = new CategoryDto("yes", "yes", null, CategoryKinds.Speech, [], new Dictionary<string, CategoryTextDto>
                { [Languages.Spanish] = new("Acepta", [], ""), [Languages.English] = english });
            Assert.True(ExtractionRules.ClassificationText(builtIn) == english, "the built-in English text (D101)");
            var own = new CategoryDto("x", "x", null, CategoryKinds.Speech, [], new Dictionary<string, CategoryTextDto> { [CategoryTexts.Own] = new("Saluda", [], "") });
            Assert.Equal("Saluda", ExtractionRules.ClassificationText(own)?.Definition, "the user's own text, to translate (D104)");
            var empty = own with { Texts = new Dictionary<string, CategoryTextDto> { [CategoryTexts.Own] = new("", [], "") } };
            Assert.True(ExtractionRules.ClassificationText(empty) is null, "incomplete");
        });

        // ------------------------------------------------------------------ the queue
        t.Add("extraction: «Extraer» classifies, checks and publishes the safe clips, and leaves the rest pending with their reasons", () =>
        {
            using var s = new Setup(new FakeSounds((32, 34, SoundGroups.Laughter, 0.6f), (40, 42, SoundGroups.SighsEffort, 0.5f)));
            var lines = MandoLines();
            lines.Add(new Line(50, 52, "Follow the plan", "Mando"));
            s.English();
            var (_, item, mando) = s.MandoFile("ep1", lines);
            var before = s.Engine.GetExtraction(s.Project);
            Assert.True(before.Run == ExtractionRun.Stopped && before.CanStart && before.Items.Single().Stage == ExtractionStage.Queued, "ready before «Extraer»");
            Assert.Equal(0, s.Classifier.Classified, "nothing runs before «Extraer» (D98)");
            s.Engine.StartExtraction(s.Project);
            var done = s.WaitDone();
            Assert.Equal(ExtractionStage.Done, done.Items.Single().Stage, "the file is done");
            // My check of s5: the «Modelo local» box keeps the model's responses for the file.
            var console = s.Engine.GetExtractionConsole(s.Project, item);
            Assert.True(console.Activity == ModelActivity.Idle && console.Responses.Any(r => r.Kind == ModelResponseKind.Classification
                && r.Lines.Any(l => l.Fragment.StartsWith("Follow me now", StringComparison.Ordinal) && l.CategoryId == "follow" && l.CategoryName is not null && l.Reason == "keyword")),
                "the proposals with their fragment, category and reason: " + string.Join(" | ", console.Responses.SelectMany(r => r.Lines).Select(l => $"{l.Fragment}={l.CategoryId}")));
            Assert.True(console.Responses.Any(r => r.Kind == ModelResponseKind.Check && r.Lines.Any(l => l.Fragment.StartsWith("Maybe", StringComparison.Ordinal) && l.Fits == false)),
                "the checks with their answer");
            Assert.Equal(console.Responses.Count, done.Items.Single().ModelResponses, "the row knows its box has responses");
            var clips = s.Engine.GetClips(s.Project).Clips;
            var follow = clips.Single(c => c.Text.StartsWith("Follow me", StringComparison.Ordinal));
            Assert.True(follow.State == ClipState.Published && follow.CategoryId == "follow" && follow.VoiceId == mando && follow.Reasons.Count == 0, "follow published");
            Assert.True(clips.Any(c => c.CategoryId == "thanks" && c.State == ClipState.Published), "thanks published");
            Assert.True(clips.All(c => !c.Text.Contains("weather")), "a line that fits no category gives no clip");
            var maybe = clips.Single(c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            Assert.True(maybe.State == ClipState.Pending && maybe.Reasons.Contains(ClipReasons.Category), "the verification did not confirm it");
            // D241: the model's own words for its category and its check are kept with the clip; a sound has none.
            Assert.True(follow is { ModelReason: "keyword", CheckReason: "fits" } && maybe is { ModelReason: "keyword", CheckReason: "does not fit" },
                $"the reasons kept: {follow.ModelReason}/{follow.CheckReason}, {maybe.ModelReason}/{maybe.CheckReason}");
            Assert.True(clips.Where(c => c.Kind == ClipKind.Sound).All(c => c.ModelReason is null && c.CheckReason is null), "a sound has no model reason");
            var crash = clips.Single(c => c.Text.Contains("crash"));
            Assert.True(crash.State == ClipState.Pending && crash.Reasons.Contains(ClipReasons.Uncategorized) && crash.CategoryId is null, "a failed classification keeps the phrase, uncategorized");
            var laugh = clips.Single(c => c.Kind == ClipKind.Sound && c.SoundGroup == SoundGroups.Laughter);
            Assert.True(laugh.State == ClipState.Published && laugh.VoiceId == mando && !laugh.VoiceProposed && laugh.CategoryId == "laugh", "a laugh of an answered source publishes (D102)");
            var effort = clips.Single(c => c.Kind == ClipKind.Sound && c.SoundGroup == SoundGroups.SighsEffort);
            Assert.True(effort.State == ClipState.Pending && effort.Reasons.Contains(ClipReasons.SoundGroup) && effort.CategoryId == "effort", "a sigh waits (D102)");
            Assert.True(clips.All(c => File.Exists(Path.Combine(s.W.ProjectFolder, "clips", c.Id + ".wav"))), "every clip has its master");
            Assert.True(done.Published == clips.Count(c => c.State == ClipState.Published) && done.Pending == clips.Count(c => c.State == ClipState.Pending), "the totals");
            var audio = s.Engine.ReadClipAudio(s.Project, follow.Id, 0, 30_000);
            Assert.Equal(follow.DurationMs * 48 * 2, (long)audio.Length, "the master plays whole");
            clips = s.WaitClips(list => list.Where(c => c.Kind == ClipKind.Speech).All(c => c.Translation is not null), "the translations");
            Assert.True(clips.Where(c => c.Kind == ClipKind.Speech).All(c => c.Translation == $"ES: {c.Text}"), "translated into the interface language (D32)");
            Assert.True(clips.All(c => c.Model == (c.Kind == ClipKind.Sound ? "AST AudioSet" : "Qwen4 35B A3B")), "the classifying or detecting model (D22): the recommended one, D244");
        });

        t.Add("extraction: pause stops the running file and resume goes on from its classified lines; cancel stops new files until «Extraer»", () =>
        {
            using var s = new Setup(chunk: 2);
            s.Classifier.GateAfter = 1;
            s.Classifier.Gate = new TaskCompletionSource();
            s.MandoFile("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitUntil(() => s.Classifier.Classified >= 2, "the second call to the classifier");
            var paused = s.Engine.PauseExtraction(s.Project);
            Assert.Equal(ExtractionRun.Paused, paused.Run, "paused");
            Thread.Sleep(200);
            Assert.True(s.Engine.GetClips(s.Project).Clips.Count == 0, "nothing stored while paused");
            Assert.True(s.Engine.GetExtraction(s.Project).Items.Single().Stage == ExtractionStage.Queued, "the file waits, not failed");
            s.Classifier.Gate = null;
            s.Engine.ResumeExtraction(s.Project);
            s.WaitDone();
            Assert.True(s.Engine.GetClips(s.Project).Clips.Count > 0, "resumed and finished");
            Assert.Equal(5, s.Classifier.UnitsClassified, "the lines classified before the pause were not asked again (README point 2)");
            s.Engine.CancelExtraction(s.Project);
            Assert.Equal(ExtractionRun.Stopped, s.Engine.GetExtraction(s.Project).Run, "cancelled");
            var classified = s.Classifier.Classified;
            s.MandoFile("ep2", [new Line(5, 7, "Follow the light", "Mando")]);
            Thread.Sleep(400);
            Assert.Equal(classified, s.Classifier.Classified, "a new file waits for «Extraer» after a cancel");
            s.Engine.StartExtraction(s.Project);
            s.WaitDone(2);
            Assert.True(s.Engine.GetClips(s.Project).Clips.Any(c => c.Text.Contains("light")), "extracted after «Extraer»");
        });

        t.Add("extraction: with two classifications at the same time the calls are twice as long, and a pause keeps the ones answered", () =>
        {
            using var s = new Setup(chunk: 2);
            s.Classifier.GateAfter = 1;
            s.Classifier.Gate = new TaskCompletionSource();
            // The model is loaded by the first request; from there on two go together.
            s.Classifier.Asked = () => s.Engine.LlmTogether = 2;
            s.MandoFile("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitUntil(() => s.Classifier.Classified >= 2, "the second call to the classifier");
            s.Engine.PauseExtraction(s.Project);
            Assert.Equal(2, s.Classifier.UnitsClassified, "the first call, before the model was loaded, had two lines");
            s.Classifier.Gate = null;
            s.Engine.ResumeExtraction(s.Project);
            s.WaitDone();
            Assert.Equal(5, s.Classifier.UnitsClassified, "and the other three were asked once");
            Assert.True(s.Classifier.Classified == 3, $"in one call, not two: {s.Classifier.Classified} calls with the one the pause stopped");
        });

        t.Add("extraction (L3.4): pausing or cancelling a project that is not being extracted leaves the running file alone", () =>
        {
            // A browser tab whose project waits for another tab (D156) can pause or cancel its own queue. The other project here is
            // stopped; the fix does not depend on its run state, only on which project the running job belongs to.
            using var s = new Setup();
            s.Classifier.Gate = new TaskCompletionSource();
            s.MandoFile("ep1", MandoLines());
            var other = s.Engine.CreateProject("Escape from Tarkov", "game-communication").Id;
            s.Engine.StartExtraction(s.Project);
            s.WaitUntil(() => s.Classifier.Classified >= 1, "the first call to the classifier");
            Assert.Equal(ExtractionRun.Stopped, s.Engine.PauseExtraction(other).Run, "the other project has nothing to pause");
            Assert.Equal(ExtractionRun.Stopped, s.Engine.CancelExtraction(other).Run, "nor to cancel");
            Thread.Sleep(300);
            Assert.Equal(1, s.Classifier.Classified, "the running file was not stopped and started again");
            Assert.Equal(ExtractionStage.Classifying, s.Engine.GetExtraction(s.Project).Items.Single().Stage, "still classifying");
            s.Classifier.Gate.TrySetResult();
            Assert.Equal(ExtractionStage.Done, s.WaitDone().Items.Single().Stage, "extracted");
        });

        t.Add("extraction: a file prepared after «Extraer» joins by itself, and a file is extracted once", () =>
        {
            using var s = new Setup();
            s.MandoWithReferences("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var classified = s.Classifier.Classified;
            s.W.Time.Now = s.W.Time.Now.AddMinutes(5);
            s.W.AddFile("ep2", [new Line(5, 7, "Follow the stars", "Mando"), new Line(10, 12, "Nothing here", "Mando")]);
            var done = s.WaitDone(2);
            Assert.True(s.Engine.GetClips(s.Project).Clips.Any(c => c.Text.Contains("stars")), "the new file joined (D98)");
            Assert.True(done.Items.Single(i => i.Name.StartsWith("ep2", StringComparison.Ordinal)).New, "marked new in 61 A");
            Assert.Equal(classified + 1, s.Classifier.Classified, "the first file was not extracted again");
            Assert.Equal("started", ProjectStore.ReadSetting(s.W.ProjectFolder, "extraction"), "the queue's state is kept in the project, so it survives a restart");
        });

        t.Add("extraction: «Volver a extraer» replaces the pending clips and keeps the published ones; a removed character leaves its clips pending", () =>
        {
            using var s = new Setup();
            var (_, item, mando) = s.MandoFile("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var first = s.Engine.GetClips(s.Project).Clips;
            var published = first.Where(c => c.State == ClipState.Published).Select(c => c.Id).ToHashSet();
            s.Engine.Reextract(s.Project, item);
            s.WaitDone();
            var second = s.Engine.GetClips(s.Project).Clips;
            Assert.True(published.All(id => second.Any(c => c.Id == id)), "published clips stay");
            Assert.Equal(first.Count, second.Count, "no duplicates");
            s.Engine.RemoveVoice(s.Project, mando);
            var after = s.Engine.GetClips(s.Project).Clips;
            Assert.True(after.All(c => c.VoiceId is null && c.State == ClipState.Pending && c.Reasons.Contains(ClipReasons.Voice)), "without character, pending");
        });

        t.Add("extraction: the Projects page counts the clips, and removing a source takes its clips and their masters", () =>
        {
            using var s = new Setup();
            var (source, _, _) = s.MandoFile("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var clips = s.Engine.GetClips(s.Project);
            var listed = s.Engine.ListProjects().Single(p => p.Id == s.Project);
            Assert.True(listed.ClipCount == clips.Total && listed.PendingCount == clips.Pending && clips.Total > 0, "counted on the Projects page");
            var masters = Path.Combine(s.W.ProjectFolder, "clips");
            Assert.True(Directory.GetFiles(masters, "*.wav").Length == clips.Total, "one master per clip");
            s.Engine.RemoveSource(s.Project, source);
            Assert.Equal(0, s.Engine.GetClips(s.Project).Total, "its clips went with its rows");
            Assert.Equal(0, Directory.GetFiles(masters, "*.wav").Length, "and their masters were deleted");
        });

        t.Add("extraction: noise reduction cleans noisy clips and publishes them while their voice is still recognized (D99, D103)", () =>
        {
            using var s = new Setup(new FakeSounds((4, 8, "music", 0.6f)));
            var (source, _) = s.MandoWithReferences("ep1", [new Line(5, 7, "Follow me now", "Mando")]);
            s.Audio.CleanedVoice = VoiceTests.FakePreparer.Voice("Mando", 50);
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var follow = s.Engine.GetClips(s.Project).Clips.Single(c => c.CategoryId == "follow");
            Assert.True(s.Audio.Denoised >= 1 && follow.Cleaned && follow.State == ClipState.Published, $"cleaned and published: {follow.State} {string.Join(",", follow.Reasons)}");
            var master = Path.Combine(s.W.ProjectFolder, "clips", follow.Id + ".wav");
            var bytes = File.ReadAllBytes(master);
            // Review 1: with noise reduction off, the same span would be cut raw; the published master stays as it was.
            s.Engine.SetProjectAudio(s.Project, false);
            s.Audio.CleanedVoice = VoiceTests.FakePreparer.Voice("Someone else", 7);
            s.Engine.Reextract(s.Project, s.W.Item(source).Id);
            s.WaitDone();
            var again = s.Engine.GetClips(s.Project).Clips.Single(c => c.CategoryId == "follow");
            Assert.True(again.State == ClipState.Published && again.Id == follow.Id && again.Cleaned, "a published clip is kept by «Volver a extraer»");
            Assert.True(File.ReadAllBytes(master).AsSpan().SequenceEqual(bytes), "its master was not written over (README point 7)");
            var record = ProjectStore.ReadClips(s.W.ProjectFolder).Single(c => c.Id == follow.Id);
            Assert.Equal(record.Sha256, Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(bytes)), "and its stored hash still matches it");
            Assert.Equal(s.Engine.GetClips(s.Project).Total, Directory.GetFiles(Path.Combine(s.W.ProjectFolder, "clips"), "*.wav").Length, "no master left over (review 14)");
            using var off = new Setup(new FakeSounds((4, 8, "music", 0.6f)));
            off.Engine.SetProjectAudio(off.Project, false);
            off.MandoFile("ep1", [new Line(5, 7, "Follow me now", "Mando")]);
            off.Engine.StartExtraction(off.Project);
            off.WaitDone();
            var noisy = off.Engine.GetClips(off.Project).Clips.Single();
            Assert.True(!noisy.Cleaned && noisy.State == ClipState.Pending && noisy.Reasons.Contains(ClipReasons.Background), "noise reduction off: pending with background");
        });

        t.Add("extraction: a clip whose own sound is noisy is cleaned though no music or effect was heard (D313)", () =>
        {
            Assert.True(ExtractionRules.Noisy(19.9) && !ExtractionRules.Noisy(20.0) && !ExtractionRules.Noisy(null), "under 20 dB; one too short to tell counts as clean");
            // Music behind the first line, hiss behind the second and nothing behind the others.
            using var s = new Setup(new FakeSounds((4, 8, "music", 0.6f), (40, 42, SoundGroups.Laughter, 0.6f)));
            s.Audio.OverNoise = (start, end) => start < 12_000 && end > 10_000 ? 12 : 35;
            s.Audio.CleanedVoice = VoiceTests.FakePreparer.Voice("Mando", 50);
            s.MandoWithReferences("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var clips = s.Engine.GetClips(s.Project).Clips.Where(c => c.Kind == ClipKind.Speech).ToList();
            var hiss = clips.Single(c => c.StartMs < 12_000 && c.EndMs > 10_000);
            Assert.True(hiss.Cleaned && !hiss.Reasons.Contains(ClipReasons.Background), $"cleaned, not in doubt for it: {string.Join(",", hiss.Reasons)}");
            Assert.True(clips.Single(c => c.StartMs < 7000 && c.EndMs > 5000).Cleaned, "music behind, as before");
            Assert.True(clips.Where(c => c.StartMs > 14_000).All(c => !c.Cleaned) && clips.Any(c => c.StartMs > 14_000), "the others are left as they are");
            Assert.Equal(2, clips.Count(c => c.Cleaned), "only those two");
            Assert.True(s.Audio.Denoised == clips.Count && s.Audio.Looked.Count == clips.Count && s.Audio.Looked.All(l => l.Wav.EndsWith(".clean.wav", StringComparison.Ordinal)),
                "each clip's edges are looked for in the cleaned sound, once (D322)");
            Assert.True(s.Audio.Measured.All(m => clips.Any(c => c.StartMs == m.StartMs && c.EndMs == m.EndMs)) && s.Audio.Measured.All(m => m.StartMs > 8000),
                "a clip already to be cleaned and a special sound are not measured");

            using var changed = new Setup();
            changed.Audio.OverNoise = (_, _) => 12;
            changed.Audio.CleanedVoice = VoiceTests.FakePreparer.Voice("Someone else", 7);
            changed.MandoWithReferences("ep1", [new Line(5, 7, "Follow me now", "Mando")]);
            changed.Engine.StartExtraction(changed.Project);
            changed.WaitDone();
            var lost = changed.Engine.GetClips(changed.Project).Clips.Single(c => c.CategoryId == "follow");
            Assert.True(lost.Cleaned && lost.State == ClipState.Pending && lost.Reasons.Contains(ClipReasons.Background), "the voice changed after cleaning: it waits");

            using var off = new Setup();
            off.Audio.OverNoise = (_, _) => 12;
            off.Engine.SetProjectAudio(off.Project, false);
            off.MandoFile("ep1", [new Line(5, 7, "Follow me now", "Mando")]);
            off.Engine.StartExtraction(off.Project);
            off.WaitDone();
            var raw = off.Engine.GetClips(off.Project).Clips.Single();
            Assert.True(!raw.Cleaned && !raw.Reasons.Contains(ClipReasons.Background) && off.Audio.Measured.Count == 0, "noise reduction off: as before");
            Assert.True(off.Audio.Denoised == 0 && off.Audio.Looked.Single().Wav.EndsWith(".raw.wav", StringComparison.Ordinal), "and its edges are looked for in its own sound (D322)");
        });

        t.Add("extraction: a cleaned clip whose voice changed waits with background", () =>
        {
            using var s = new Setup(new FakeSounds((4, 8, "music", 0.6f)));
            s.MandoWithReferences("ep1", [new Line(5, 7, "Follow me now", "Mando")]);
            s.Audio.CleanedVoice = VoiceTests.FakePreparer.Voice("Someone else", 7);
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var follow = s.Engine.GetClips(s.Project).Clips.Single(c => c.CategoryId == "follow");
            Assert.True(follow.Cleaned && follow.State == ClipState.Pending && follow.Reasons.Contains(ClipReasons.Background), "the voice changed after cleaning");
        });

        t.Add("extraction: a failed translation never stops the queue, and the model gets English texts and no sound categories (D32, D101)", () =>
        {
            using var s = new Setup();
            s.Classifier.FailTranslation = true;
            s.English();
            s.MandoFile("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            Assert.True(s.Engine.GetClips(s.Project).Clips.All(c => c.Translation is null) && s.Engine.GetClips(s.Project).Clips.Count > 0, "clips without translation");
            Assert.True(s.Classifier.Translations >= 1, "the translation was tried");
            var follow = s.Classifier.Categories[0].Single(c => c.Id == "follow");
            Assert.True(follow.Text.Definition.StartsWith("The speaker", StringComparison.Ordinal), $"a built-in category in English: {follow.Text.Definition}");
            Assert.True(s.Classifier.Categories[0].All(c => c.Id is not "laugh" and not "cry" and not "scream" and not "effort"), "sound categories are not offered to the model");
        });

        t.Add("extraction: Qwen 3.5 4B translates the clips only into the languages it does well; in the others they wait for a model that does (D296)", () =>
        {
            Assert.Equal("en es fr id it pt-BR pt-PT ro ru th vi zh-Hans zh-Hant", string.Join(" ", Languages.Roster.Select(l => l.Code).Where(l => ModelLanguages.Translates(true, l)).Order(StringComparer.Ordinal)),
                "the twelve, and English as it was");
            Assert.True(Languages.Roster.All(l => ModelLanguages.Translates(false, l.Code)), "every other model, every language");
            using var s = new Setup();
            new AppStore(s.W.Data).Set((AppStore.KeyActiveLlm, ClipperEngine.PreviousRecommendedLlm));
            s.Engine.SetLanguage("de");
            s.English();
            s.MandoFile("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            IReadOnlyList<ClipDto> Speech() => [.. s.Engine.GetClips(s.Project).Clips.Where(c => c.Kind == ClipKind.Speech)];
            void Open() { s.Engine.OpenProject(s.Project); Thread.Sleep(400); }
            Open();
            Assert.True(s.Classifier.Translations == 0 && Speech() is { Count: > 0 } german && german.All(c => c.Translation is null), $"into German the model is not asked, and the clips keep their words: {s.Classifier.Translations}");
            Assert.True(!s.Engine.GetExtraction(s.Project).Translates, "and the page does not say that they are translated");
            // One it does well, with the same model.
            s.Engine.SetLanguage("fr");
            Open();
            s.WaitUntil(() => Speech().All(c => c.Translation == $"FR: {c.Text}"), "French, with the 4B");
            Assert.True(s.Engine.GetExtraction(s.Project).Translates, "said");
            var asked = s.Classifier.Translations;
            // The ones saved are not touched while German waits.
            s.Engine.SetLanguage("de");
            Open();
            Assert.True(s.Classifier.Translations == asked && Speech().All(c => c.Translation is null), "German still waits");
            s.Engine.SetLanguage("fr");
            Assert.True(Speech().All(c => c.Translation == $"FR: {c.Text}"), "the French ones are still there");
            // The recommended model, here from a file of mine, becomes the active one: the ones left are translated without anything else being done.
            s.Engine.SetLanguage("de");
            var file = s.W.Temp.Sub("Qwen4-35B-A3B-UD-IQ2_M.gguf");
            File.WriteAllBytes(file, [.. "GGUF"u8.ToArray(), .. new byte[10_000]]);
            s.Engine.ActivateLlm(s.Engine.ImportLlm(file).Llms.Single(l => l.Source == LlmSource.Imported).Id);
            s.WaitUntil(() => Speech().All(c => c.Translation == $"DE: {c.Text}"), "German, with Qwen4");
            Assert.True(s.Engine.GetExtraction(s.Project).Translates, "and said again");
        });

        t.Add("extraction: a clip one model could not translate is tried again when another becomes the active one (D296)", () =>
        {
            using var s = new Setup();
            s.Classifier.FailTranslation = true;
            s.English();
            s.MandoFile("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            s.WaitUntil(() => s.Classifier.Translations >= 2, "tried with its file and once more");
            s.Classifier.FailTranslation = false;
            var file = s.W.Temp.Sub("Other-Q5_K_M.gguf");
            File.WriteAllBytes(file, [.. "GGUF"u8.ToArray(), .. new byte[10_000]]);
            s.Engine.ActivateLlm(s.Engine.ImportLlm(file).Llms.Single(l => l.Source == LlmSource.Imported).Id);
            s.WaitUntil(() => s.Engine.GetClips(s.Project).Clips.Where(c => c.Kind == ClipKind.Speech).All(c => c.Translation == $"ES: {c.Text}"), "translated with the other");
        });

        t.Add("extraction: a user's category is translated into English once and kept; a failed translation is asked again (D104)", () =>
        {
            void Run(bool fail, int expected)
            {
                using var s = new Setup();
                s.Classifier.FailCategory = fail;
                var template = s.Engine.CreateTemplate(new TemplateCreateRequest("Mía", null)).Summary.Id;
                var category = s.Engine.AddCategory(template, new CategoryAddRequest("Sígueme", null)).CategoryId;
                s.Engine.UpdateCategory(template, category, new CategoryUpdateRequest(Kind: CategoryKinds.Speech, Definition: "Pide a alguien que le siga",
                    Examples: ["Sígueme"], Language: Languages.Spanish));
                s.Engine.SetProjectTemplate(s.Project, template);
                s.MandoFile("ep1", MandoLines());
                s.Engine.StartExtraction(s.Project);
                s.WaitDone();
                var offered = s.Classifier.Categories[^1].Single(c => c.Id == category);
                Assert.Equal(fail ? "Pide a alguien que le siga" : "EN: Pide a alguien que le siga", offered.Text.Definition, "classified with its English text, or its own when that failed");
                s.MandoFile("ep2", [new Line(5, 7, "Follow the light", "Mando")]);
                s.WaitDone(2);
                Assert.Equal(expected, s.Classifier.CategoryTranslations, fail ? "a failed translation is not kept (review 15)" : "translated once for both files");
            }
            Run(fail: false, expected: 1);
            Run(fail: true, expected: 2);
        });

        t.Add("extraction: «Liberar memoria» while classifying pauses the queue without failing the file (review 4)", async () =>
        {
            using var s = new Setup();
            s.Classifier.Gate = new TaskCompletionSource();
            s.MandoFile("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitUntil(() => s.Engine.GetExtraction(s.Project).Items.Single().Stage == ExtractionStage.Classifying, "classifying");
            await s.Engine.ReleaseLlmAsync();
            var e = s.Engine.GetExtraction(s.Project);
            Assert.Equal(ExtractionRun.Paused, e.Run, "paused, so the queue does not load the model again by itself");
            await Task.Delay(300);
            Assert.True(s.Engine.GetExtraction(s.Project).Items.Single() is { Stage: ExtractionStage.Queued, Error: null }, "the file waits, with no failure");
            s.Classifier.Gate = null;
            s.Engine.ResumeExtraction(s.Project);
            Assert.Equal(ExtractionStage.Done, s.WaitDone().Items.Single().Stage, "resumed and finished");
        });

        t.Add("extraction: a language model that does not load pauses the queue once with the reason; «Reanudar» tries again (s8.1)", () =>
        {
            using var s = new Setup();
            s.English();
            s.MandoFile("ep1", MandoLines());
            s.MandoFile("ep2", MandoLines());
            s.Classifier.LoadFailure = "unsupported";
            s.Engine.StartExtraction(s.Project);
            s.WaitUntil(() => s.Engine.GetExtraction(s.Project).Run == ExtractionRun.Paused, "paused by the model");
            var paused = s.Engine.GetExtraction(s.Project);
            Assert.Equal("llmUnsupported", paused.Blocked, "the reason");
            Assert.True(paused.CanStart, "the reason is said, but trying again stays possible (review of s8.1)");
            Assert.Equal(1, s.Classifier.Classified, "one attempt, not one per file");
            Assert.True(paused.Items.All(i => i.Stage != ExtractionStage.Failed && i.Error is null), "no file is failed");
            // «Reanudar» tries again; this time it does not fit in memory.
            s.Classifier.LoadFailure = "memory";
            s.Engine.ResumeExtraction(s.Project);
            s.WaitUntil(() => s.Engine.GetExtraction(s.Project) is { Run: ExtractionRun.Paused, Blocked: "llmMemory" }, "paused again");
            Assert.Equal(2, s.Classifier.Classified, "one more attempt");
            s.Classifier.LoadFailure = "start";
            s.Engine.ResumeExtraction(s.Project);
            s.WaitUntil(() => s.Engine.GetExtraction(s.Project) is { Run: ExtractionRun.Paused, Blocked: "llmFailed" }, "any other reason");
            // Cancelled, the reason stays said and «Extraer» tries again (review of s8.1).
            var stopped = s.Engine.CancelExtraction(s.Project);
            Assert.True(stopped is { Run: ExtractionRun.Stopped, Blocked: "llmFailed", CanStart: true }, "«Extraer» stays possible");
            s.Classifier.LoadFailure = null;
            s.Engine.StartExtraction(s.Project);
            var done = s.WaitDone(files: 2);
            Assert.True(done.Blocked is null && done.Items.All(i => i.Stage == ExtractionStage.Done), "both files extracted once it loads");
            Assert.True(s.Engine.GetClips(s.Project).Clips.Count > 0, "with their clips");
        });

        t.Add("extraction: «Reintentar las fuentes» extracts every failed file again and leaves the extracted ones (s8.3)", () =>
        {
            using var s = new Setup();
            s.English();
            s.MandoFile("ep1", MandoLines());
            s.MandoFile("ep2", [.. MandoLines(), new(30, 32, "Explode the door", "Mando")]);
            s.MandoFile("ep3", [.. MandoLines(), new(30, 32, "Explode the wall", "Mando")]);
            s.Engine.StartExtraction(s.Project);
            var ended = s.WaitDone(files: 3);
            Assert.Equal(2, ended.Items.Count(i => i.Stage == ExtractionStage.Failed), "two files failed");
            Assert.True(ended.Items.Where(i => i.Stage == ExtractionStage.Failed).All(i => i.Error == ErrorCodes.ExtractionFailed), "with their error");
            var extracted = s.Engine.GetClips(s.Project).Clips.Select(c => c.Id).ToHashSet();
            var classified = s.Classifier.Classified;
            s.Classifier.Explode = false;
            var retried = s.Engine.RetryFailedExtraction(s.Project);
            Assert.True(retried.Items.All(i => i.Stage != ExtractionStage.Failed && i.Error is null), "no file is failed any more");
            Assert.Equal(ExtractionRun.Running, retried.Run, "the queue goes on");
            var done = s.WaitDone(files: 3);
            Assert.True(done.Items.All(i => i.Stage == ExtractionStage.Done), "all three extracted");
            Assert.Equal(classified + 2, s.Classifier.Classified, "only the two failed files were classified again");
            Assert.True(extracted.All(id => s.Engine.GetClips(s.Project).Clips.Any(c => c.Id == id)), "the first file's clips stay");
            // Nothing failed: nothing changes.
            var again = s.Engine.RetryFailedExtraction(s.Project);
            Assert.True(again.Items.All(i => i.Stage == ExtractionStage.Done), "extracted files are not extracted again");
            Assert.Equal(classified + 2, s.Classifier.Classified, "no classification");
        });

        t.Add("extraction: «Reintentar las fuentes» refuses when no character is recognized, and failed files stay failed (review of s8.3)", () =>
        {
            using var s = new Setup();
            s.English();
            var (_, _, mando) = s.MandoFile("ep1", [.. MandoLines(), new(30, 32, "Explode the door", "Mando")]);
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            s.Engine.RemoveVoice(s.Project, mando);
            var blocked = s.Engine.GetExtraction(s.Project);
            Assert.Equal("noVoices", blocked.Blocked, "nothing to recognize now");
            s.Classifier.Explode = false;
            string? code = null;
            try { s.Engine.RetryFailedExtraction(s.Project); }
            catch (ClipperException ex) { code = ex.Code; }
            Assert.Equal(ErrorCodes.ExtractionNotReady, code, "refused with the reason «Extraer» gives");
            Assert.Equal(ExtractionStage.Failed, s.Engine.GetExtraction(s.Project).Items.Single().Stage, "the file stays failed");
        });

        t.Add("extraction: llama-server's log says why the model did not load (s8.1)", () =>
        {
            Assert.Equal("unsupported", LlamaServerLauncher.FailureReason(
                "E llama_model_load: error loading model: error loading model vocabulary: unknown pre-tokenizer type: 'qwen4'"), "Qwen4's tokenizer in b12503");
            Assert.Equal("unsupported", LlamaServerLauncher.FailureReason("E llama_model_load: error loading model: unknown model architecture: 'foo'"), "an architecture");
            Assert.Equal("memory", LlamaServerLauncher.FailureReason("ggml_vulkan: Device memory allocation of size 123 failed: ErrorOutOfDeviceMemory"), "memory");
            Assert.Equal("start", LlamaServerLauncher.FailureReason("E srv  load_model: failed to load model"), "anything else");
            return Task.CompletedTask;
        });

        t.Add("extraction: «Extraer» waits for a prepared file and a recognized character", () =>
        {
            using var s = new Setup();
            var e = s.Engine.GetExtraction(s.Project);
            Assert.True(!e.CanStart && e.Blocked == "noPrepared", "nothing prepared");
            s.W.AddFile("ep1", MandoLines());
            s.W.WaitPrepared(1);
            e = s.Engine.GetExtraction(s.Project);
            Assert.True(!e.CanStart && e.Blocked == "noVoices", "nobody recognized");
            try
            {
                s.Engine.StartExtraction(s.Project);
                throw new Exception("started without voices");
            }
            catch (ClipperException ex) when (ex.Code == ErrorCodes.ExtractionNotReady) { }
            s.Audio.Ready = false;
            Assert.Equal("noModels", s.Engine.GetExtraction(s.Project).Blocked, "the audio work not ready");
        });

        // ------------------------------------------------------------------ the API
        t.Add("extraction: the API starts and reads the queue, lists the clips and plays a master", async () =>
        {
            using var temp = new TempDir();
            var classifier = new FakeClassifier();
            var audio = new FakeClipAudio();
            var preparer = new VoiceTests.FakePreparer();
            var media = new AcquisitionTests.FakeMedia();
            await using var app = TestHost.Build(new EngineOptions
            {
                DataDirectory = temp.Sub("data"), RecycleBin = new FakeRecycleBin(temp.Sub("bin")),
                Models = TestPc.Models(),
                Sources = new SourcesOptions { Media = media, Language = new AcquisitionTests.FakeLanguage(), Links = new AcquisitionTests.FakeLinks() },
                Voices = new VoicesOptions { Preparer = preparer },
                Extraction = new ExtractionOptions { Classifier = classifier, Audio = audio },
            });
            await app.StartAsync();
            using var client = TestHost.Client(app);
            await client.CompleteFirstStartAsync(new FirstStartRequest(Languages.English, temp.Sub("Library")));
            var project = (await client.CreateProjectAsync("Mandalorian", "game-communication")).Id;
            await client.OpenProjectAsync(project);
            preparer.Scripts["ep1"] = MandoLines();
            var path = Path.Combine(temp.Sub("Originales"), "ep1.mkv");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, AcquisitionTests.FakeMedia.Content("ep1"));
            await client.AddSourcesAsync(project, new SourceAddRequest(SourceKind.File, [path], null));
            var until = DateTime.UtcNow.AddSeconds(15);
            while ((await client.ExtractionAsync(project)).Prepared == 0 && DateTime.UtcNow < until) await Task.Delay(25);
            var item = (await client.SourcesAsync(project)).Sources.Single().Items.Single().Id;
            var mando = (await client.AddVoiceAsync(project, "Mando")).Id;
            await client.AnswerSourceAsync(project, item, new SourceAnswerRequest(mando, null));
            var started = await client.StartExtractionAsync(project);
            Assert.Equal(ExtractionRun.Running, started.Run, "started over the API");
            while ((await client.ExtractionAsync(project)).Items.Single().Stage != ExtractionStage.Done && DateTime.UtcNow < until) await Task.Delay(25);
            var library = await client.ClipsAsync(project);
            Assert.True(library.Total > 0 && library.Published + library.Pending == library.Total, "the Library over the API");
            Assert.True(library.Categories.Any(c => c.Id == "follow") && library.Voices.Single().Name == "Mando", "filter options");
            var clip = library.Clips.First();
            var bytes = await client.ClipAudioAsync(project, clip.Id, 0, 500);
            Assert.Equal(500 * 48 * 2, bytes.Length, "half a second of the master");
            Assert.Equal(ExtractionRun.Paused, (await client.PauseExtractionAsync(project)).Run, "paused over the API");
            Assert.Equal(ExtractionRun.Running, (await client.ResumeExtractionAsync(project)).Run, "resumed over the API");
            Assert.Equal(ExtractionRun.Stopped, (await client.CancelExtractionAsync(project)).Run, "cancelled over the API");
            // s8.3: «Reintentar las fuentes» over the API; nothing failed, so the file stays extracted.
            Assert.Equal(ExtractionStage.Done, (await client.RetryFailedExtractionAsync(project)).Items.Single().Stage, "retried over the API");
            await app.StopAsync();
        });
    }
}
