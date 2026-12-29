using System.Buffers.Binary;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Tests;

/// <summary>D310: the web fixture's «tour» scenario, one made-up project from «Extraer» to the Compositor for the animation of the README and of the
/// guide's first page: «Orbit Patrol», three episodes with Captain Vega and Nox, a laugh among the clips, one clip left doubtful and no failure. The
/// second episode waits at the classifier until «release» comes on the input, with its first answers already on the screen.</summary>
static class WebTour
{
    sealed record Said(double Start, string Voice, string Text, string? Category, string Spanish, bool Fits = true)
    {
        public double End => Start + 0.45 * Text.Split(' ').Length;
    }

    const string Vega = "Captain Vega", Nox = "Nox";

    static readonly Dictionary<string, List<Said>> Episodes = new()
    {
        ["tour1"] =
        [
            new(5, Vega, "Good morning, crew", "hello", "Buenos días, tripulación."),
            new(9, Vega, "Follow my lead", "follow", "Seguidme."),
            new(13, Nox, "Thanks, I owe you", "thanks", "Gracias, te debo una."),
            new(18, Vega, "The engines are at half power", null, "Los motores van a media potencia."),
            new(23, Nox, "I am so sorry", "sorry", "Lo siento mucho."),
            new(28, Vega, "Hold this position", "hold", "Mantened esta posición."),
            new(33, Vega, "Fall back, now", "retreat", "Retirada, ya."),
        ],
        ["tour2"] =
        [
            new(5, Nox, "Yes, captain", "yes", "Sí, capitana."),
            new(9, Vega, "Thank you, old friend", "thanks", "Gracias, viejo amigo."),
            new(14, Nox, "I need some help here", "help", "Necesito ayuda aquí."),
            new(19, Vega, "Maybe wait for the others", "hold", "Quizá esperar a los demás.", Fits: false),
            new(24, Vega, "Here they come", "battle", "Ahí vienen."),
            new(28, Vega, "Stay close to me", "follow", "No os separéis de mí."),
            new(33, Nox, "The door is stuck again", null, "La puerta se ha vuelto a atascar."),
        ],
        // The whole episode is Nox's, so his laugh publishes by itself (D102).
        ["tour3"] =
        [
            new(5, Nox, "Hello again, captain", "hello", "Hola otra vez, capitana."),
            new(9, Nox, "Thanks for waiting", "thanks", "Gracias por esperar."),
            new(20, Nox, "You fly like a rock", "insult", "Pilotas como una piedra."),
            new(25, Nox, "Back to the ship", "retreat", "Volved a la nave."),
        ],
    };

    static readonly TaskCompletionSource Second = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public static void Release() => Second.TrySetResult();

    static string Plain(string text) => new([.. text.ToLowerInvariant().Where(c => char.IsLetter(c) || c == ' ')]);
    static Said? Find(string text) => Episodes.Values.SelectMany(l => l).FirstOrDefault(l => Plain(l.Text) == Plain(text));

    public static VoicesOptions Voices()
    {
        var preparer = new VoiceTests.FakePreparer();
        foreach (var (id, lines) in Episodes) preparer.Scripts[id] = [.. lines.Select(l => new VoiceTests.Line(l.Start, l.End, l.Text, l.Voice))];
        return new VoicesOptions { Preparer = preparer, SoundDetector = new Laugh(), RetryDelay = TimeSpan.FromMilliseconds(200) };
    }

    public static ExtractionOptions Extraction() => new()
    {
        Classifier = new Model(),
        Audio = new Speech(),
        RetryDelay = TimeSpan.FromMilliseconds(200),
        ComposePerCategory = 3,
        Composer = new ComposerTests.FakeComposer
        {
            DefaultReason = "sounds like her",
            Lines = _ => ["good morning crew follow my lead", "thank you old friend stay close to me", "fall back now follow my lead"],
        },
    };

    /// <summary>The project prepared and its characters answered before the Host starts; no extraction started.</summary>
    public static void Seed(ClipperEngine engine, string data, string language, string library)
    {
        engine.CompleteFirstStart(new FirstStartRequest(language, library));
        var season = Path.Combine(data, "media", language == "es" ? "Temporada 1" : "Season 1");
        Directory.CreateDirectory(season);
        for (var i = 1; i <= 3; i++) File.WriteAllText(Path.Combine(season, $"S01E0{i}.mkv"), AcquisitionTests.FakeMedia.Content("tour" + i, DurationMs));
        var project = engine.CreateProject(language == "es" ? "Patrulla Orbital" : "Orbit Patrol", BuiltInTemplates.GameCommunication).Id;
        engine.AddSources(project, new SourceAddRequest(SourceKind.Folder, [season], null));
        engine.OpenProject(project);
        List<SourceItemDto> Items() => [.. engine.GetSources(project).Sources.SelectMany(s => s.Items)];
        var until = DateTime.UtcNow.AddSeconds(30);
        while (Items().Count(i => i.Preparation == PreparationState.Prepared) < 3)
        {
            if (DateTime.UtcNow > until) throw new TimeoutException("the tour's files were not prepared");
            Thread.Sleep(50);
        }
        var voices = new[] { Vega, Nox }.ToDictionary(n => n, n => engine.AddVoice(project, new VoiceCreateRequest(n)).Id);
        foreach (var phrase in CrossVoiceClipper.Engine.Infrastructure.Storage.ProjectStore.ReadVoices(engine.GetProject(project).FolderPath).Phrases)
            engine.SetPhraseLabel(project, phrase.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, voices[Find(phrase.Text)!.Voice], null));
        foreach (var item in Items())
        {
            var id = "tour" + item.Name["S01E0".Length];
            if (id == "tour3") engine.AnswerSource(project, item.Id, new SourceAnswerRequest(voices[Nox], null));
            File.WriteAllBytes(Path.ChangeExtension(item.AudioPath!, ".peaks"), Loudness.Value[id]);
        }
        engine.CloseProject(project);
    }

    const long DurationMs = 600_000;
    static readonly Lazy<Dictionary<string, byte[]>> Loudness = new(() => Episodes.ToDictionary(e => e.Key, e => Peaks(e.Value)));
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> Ids = new();

    /// <summary>A sample of an episode's copy: a tone as loud as its loudness there.</summary>
    public static short Sample(string flac, long index)
    {
        var peaks = Loudness.Value[Ids.GetOrAdd(flac, f => File.ReadAllText(f).Split(' ')[1])];
        var at = index / 480;
        return (short)(at < 0 || at >= peaks.Length ? 0 : 9000 * peaks[at] / 255.0 * Math.Sin(index / 20.0));
    }

    /// <summary>The episode's loudness every 10 ms: a hump in each word with a pause at its edges, so the Compositor can cut them, and the laugh.</summary>
    static byte[] Peaks(List<Said> lines)
    {
        var peaks = new byte[DurationMs / 10];
        Array.Fill(peaks, (byte)1);
        var random = new Random(7);
        void Hump(double fromMs, double toMs, double height)
        {
            for (var f = (int)(fromMs / 10); f < toMs / 10 && f < peaks.Length; f++)
                peaks[f] = (byte)Math.Max(1, 235 * height * Math.Sin(Math.PI * (f * 10 - fromMs) / (toMs - fromMs)) * (0.6 + 0.4 * random.NextDouble()));
        }
        foreach (var line in lines)
        {
            var words = line.Text.Split(' ').Length;
            for (var w = 0; w < words; w++) Hump((line.Start + w * 0.45) * 1000 + 80, (line.Start + (w + 1) * 0.45) * 1000 - 80, 0.55 + 0.45 * random.NextDouble());
        }
        if (lines == Episodes["tour3"]) for (var h = 0; h < 7; h++) Hump(14_050 + h * 260, 14_050 + h * 260 + 220, 1 - h * 0.09);
        return peaks;
    }

    /// <summary>The language model: each line's own category, and the made-up reason it gives. Of the second episode it answers and then waits.</summary>
    sealed class Model : IClipClassifier
    {
        public async Task<IReadOnlyList<ClassifyMatch>> ClassifyAsync(IReadOnlyList<ClassifyUnit> units, IReadOnlyList<ClassifyCategory> categories,
            Action<double> progress, Action<ClassifierResponse> responded, CancellationToken cancellation)
        {
            var said = units.Select(u => (Unit: u, Line: Find(string.Join(' ', u.Words)))).ToList();
            var result = said.Select(s => new ClassifyMatch(s.Unit.Id, s.Line?.Category, 0, s.Unit.Words.Count - 1, s.Line?.Category is null ? "fits no category" : s.Line.Fits ? $"a clear “{s.Line.Category}”" : $"close to “{s.Line.Category}”",
                s.Line is { Category: not null, Fits: true }, CheckReason: s.Line?.Fits == false ? "a doubt, not an order" : "fits the definition")).ToList();
            responded(new ClassifierResponse(ClassifierPhase.Classify, 1, 1, 1, false, [.. result.Select(m => new ClassifierAnswer(m.UnitId, m.CategoryId, m.FirstWord, m.LastWord, null, m.Reason))]));
            progress(0.6);
            if (said.Any(s => s.Line is { } line && Episodes["tour2"].Contains(line))) await Second.Task.WaitAsync(cancellation);
            responded(new ClassifierResponse(ClassifierPhase.Check, 0, 1, 0, false, [], Starting: true));
            responded(new ClassifierResponse(ClassifierPhase.Check, 1, 1, 1, false,
                [.. result.Where(m => m.CategoryId is not null).Select(m => new ClassifierAnswer(m.UnitId, null, 0, 0, m.Verified, m.CheckReason!))]));
            return result;
        }

        public Task<IReadOnlyDictionary<string, string>> TranslateAsync(IReadOnlyList<(string Id, string Text)> texts, string language, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyDictionary<string, string>>(texts.ToDictionary(t => t.Id, t => language == "es" && Find(t.Text) is { } line ? line.Spanish : t.Text));

        public Task<CategoryTextDto?> TranslateCategoryAsync(CategoryTextDto own, CancellationToken cancellation) => Task.FromResult<CategoryTextDto?>(own);
    }

    /// <summary>Nox's laugh, between 14 and 16 s of the third episode.</summary>
    sealed class Laugh : ISoundDetector
    {
        public Task<SoundWindowsResult> DetectAsync(string wav, double seconds, Action<double> progress, CancellationToken cancellation) =>
            (File.ReadAllText(wav).Split(' ')[1] == "tour3" ? new ExtractionTests.FakeSounds((14, 16, SoundGroups.Laughter, 0.8f)) : new ExtractionTests.FakeSounds())
                .DetectAsync(wav, seconds, progress, cancellation);
    }

    /// <summary>The clips' audio: the episode's own samples, so a clip and its context have the same waveform.</summary>
    sealed class Speech : IClipAudio
    {
        public bool Ready => true;

        static Task Write(string flac, long startMs, long lengthMs, string path)
        {
            ExtractionTests.FakeClipAudio.WriteWav(path, lengthMs);
            var wav = File.ReadAllBytes(path);
            for (var at = 44; at + 1 < wav.Length; at += 2) BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(at), Sample(flac, startMs * 48 + (at - 44) / 2));
            File.WriteAllBytes(path, wav);
            return Task.CompletedTask;
        }

        public Task CutAsync(string flac, long startMs, long lengthMs, string outputWav, long fadeMs, CancellationToken cancellation) => Write(flac, startMs, lengthMs, outputWav);
        public Task CutRawAsync(string flac, long startMs, long lengthMs, string outputWav, CancellationToken cancellation) => Write(flac, startMs, lengthMs, outputWav);
        public Task ReadyCleaningAsync(CancellationToken cancellation) => Task.CompletedTask;

        // Nothing in the tour is noisy, so nothing is cleaned.
        public Task<IReadOnlyList<double?>> VoiceOverNoiseAsync(string flac, IReadOnlyList<(long StartMs, long EndMs)> spans, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<double?>>([.. spans.Select(_ => (double?)60)]);
        // Every clip is looked at cleaned, to find where its voice starts and ends (D322).
        public Task DenoiseAsync(string inputWav, string outputWav, CancellationToken cancellation)
        {
            File.Copy(inputWav, outputWav, overwrite: true);
            return Task.CompletedTask;
        }

        public Task TrimAsync(string inputWav, long startMs, long lengthMs, string outputWav, long fadeMs, CancellationToken cancellation)
        {
            ExtractionTests.FakeClipAudio.WriteWav(outputWav, lengthMs);
            var (from, to) = (File.ReadAllBytes(inputWav), File.ReadAllBytes(outputWav));
            var start = 44 + (int)startMs * 96;
            from.AsSpan(start, Math.Min(from.Length - start, to.Length - 44)).CopyTo(to.AsSpan(44));
            File.WriteAllBytes(outputWav, to);
            return Task.CompletedTask;
        }

        public Task<ClipEdges> EdgesAsync(string wav, ClipWordTimes words, CancellationToken cancellation) => Task.FromResult(ExtractionTests.FakeClipAudio.Margins(words));
        public Task<IReadOnlyList<ClipEdges>> ListenAsync(IReadOnlyList<ClipToHear> clips, string? language, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<ClipEdges>>([.. clips.Select(c => new ClipEdges(c.StartMs, c.EndMs))]);

        // The echo's model is not there, and lines are only composed when asked for in the Compositor.
        public bool EchoReady => false;
        public Task RemoveEchoAsync(string inputWav, long startMs, long lengthMs, string outputWav, CancellationToken cancellation) => throw new NotSupportedException();
        public Task<(IReadOnlyList<SceneWordFit?> Words, IReadOnlyList<ScenePhraseFit?> Phrases)> SceneFitAsync(string flac, SceneFitRequest request, CancellationToken cancellation) =>
            throw new NotSupportedException();
        public Task<SceneJoinResult> SceneJoinAsync(string flac, SceneLine line, long pauseMs, bool clean, bool echo, string outputWav, CancellationToken cancellation) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<string>> HeardAsync(IReadOnlyList<string> wavs, string? language, CancellationToken cancellation) => throw new NotSupportedException();

        public Task<IReadOnlyList<float[]?>> FingerprintsAsync(IReadOnlyList<string> wavs, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<float[]?>>([.. wavs.Select(_ => (float[]?)null)]);
    }
}
