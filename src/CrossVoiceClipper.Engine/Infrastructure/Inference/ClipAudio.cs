using System.Globalization;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Media;

namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

/// <summary>AST's windows over a prepared WAV (S5, D96): per window the four sound groups, speech, music
/// and effects.</summary>
internal sealed record SoundWindowsResult(double WindowSeconds, double HopSeconds, IReadOnlyList<string> Columns, IReadOnlyList<float[]> Rows);

/// <summary>Preparation's sound step (S5). The real one is the inference operation «sounds»; without one
/// (tests), preparation stores no windows and extraction finds no special sounds.</summary>
internal interface ISoundDetector
{
    Task<SoundWindowsResult> DetectAsync(string wav, double seconds, Action<double> progress, CancellationToken cancellation);
}

internal sealed class InferenceSoundDetector(InferenceHost host) : ISoundDetector
{
    public async Task<SoundWindowsResult> DetectAsync(string wav, double seconds, Action<double> progress, CancellationToken cancellation)
    {
        var request = new JsonObject { ["op"] = "sounds", ["wav"] = wav, ["window"] = 2.0, ["hop"] = 1.0 };
        var timeout = TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(seconds * 0.5);
        var reply = await host.RequestAsync(request, ErrorCodes.PreparationFailed, timeout, cancellation, progress).ConfigureAwait(false);
        var columns = reply["columns"]?.AsArray().Select(c => (string)c!).ToList() ?? [];
        var rows = new List<float[]>();
        foreach (var node in reply["scores"]?.AsArray() ?? [])
        {
            var row = node!.AsArray().Select(v => (float)(double)v!).ToArray();
            if (row.Length != columns.Count)
            {
                await host.DiscardAsync().ConfigureAwait(false);
                throw new ClipperException(ErrorCodes.PreparationFailed, $"a window with {row.Length} scores for {columns.Count} columns");
            }
            rows.Add(row);
        }
        return new SoundWindowsResult((double?)reply["window"] ?? 2.0, (double?)reply["hop"] ?? 1.0, columns, rows);
    }
}

/// <summary>D317: what to compare in one file: the stretches of the words and of the sentences (milliseconds), and the pairs of each, by
/// their place in those lists.</summary>
internal sealed record SceneFitRequest(IReadOnlyList<(long StartMs, long EndMs)> Words, IReadOnlyList<(int First, int Second)> WordPairs,
    IReadOnlyList<(long StartMs, long EndMs)> Phrases, IReadOnlyList<(int First, int Second)> PhrasePairs);

/// <summary>The audio work of extraction (S5): cutting masters from the project's audio copy, cleaning a
/// clip of noise and taking its voice fingerprint again. The real one runs FFmpeg and the inference
/// process; tests use a fake.</summary>
internal interface IClipAudio
{
    bool Ready { get; }

    /// <summary>A 48 kHz mono PCM16 master of <paramref name="lengthMs"/> from <paramref name="startMs"/>,
    /// with a fade of <paramref name="fadeMs"/> at each end.</summary>
    Task CutAsync(string flac, long startMs, long lengthMs, string outputWav, long fadeMs, CancellationToken cancellation);

    /// <summary>A 48 kHz mono float piece, the noise reduction's input.</summary>
    Task CutRawAsync(string flac, long startMs, long lengthMs, string outputWav, CancellationToken cancellation);

    /// <summary>MossFormer2_SE_48K over a 48 kHz WAV (D103).</summary>
    Task DenoiseAsync(string inputWav, string outputWav, CancellationToken cancellation);

    /// <summary>D318: whether the model that takes out a room's echo is on the PC.</summary>
    bool EchoReady { get; }

    /// <summary>D318: a stretch of a 48 kHz WAV without the room's echo; the model hears the whole WAV.</summary>
    Task RemoveEchoAsync(string inputWav, long startMs, long lengthMs, string outputWav, CancellationToken cancellation);

    /// <summary>D322: where a clip starts and ends in a 48 kHz WAV of its phrase and what is around it, in milliseconds of that WAV.</summary>
    Task<ClipEdges> EdgesAsync(string wav, ClipWordTimes words, CancellationToken cancellation);

    /// <summary>D322: the edges clips are left with once each is heard on its own.</summary>
    Task<IReadOnlyList<ClipEdges>> ListenAsync(IReadOnlyList<ClipToHear> clips, string? language, CancellationToken cancellation);

    /// <summary>D317: how alike the parts of each possible join of a file sound; null for one that could not be measured.</summary>
    Task<(IReadOnlyList<SceneWordFit?> Words, IReadOnlyList<ScenePhraseFit?> Phrases)> SceneFitAsync(string flac, SceneFitRequest request, CancellationToken cancellation);

    /// <summary>D317: makes a line of parts of one scene as a 48 kHz float WAV, cleaned when <paramref name="clean"/> and
    /// without the room's echo when <paramref name="echo"/>.
    /// <paramref name="pauseMs"/> is the character's usual pause.</summary>
    Task<SceneJoinResult> SceneJoinAsync(string flac, SceneLine line, long pauseMs, bool clean, bool echo, string outputWav, CancellationToken cancellation);

    /// <summary>D317: what the transcription hears in each 48 kHz WAV.</summary>
    Task<IReadOnlyList<string>> HeardAsync(IReadOnlyList<string> wavs, string? language, CancellationToken cancellation);

    /// <summary>How far the voice of each stretch of an audio file stands over what is behind it, in dB (D313), or null when it is too short to tell.</summary>
    Task<IReadOnlyList<double?>> VoiceOverNoiseAsync(string flac, IReadOnlyList<(long StartMs, long EndMs)> spans, CancellationToken cancellation);

    /// <summary>Loads the cleaning model ahead of a save or a cleaned listen, unless the process is busy with another request.</summary>
    Task ReadyCleaningAsync(CancellationToken cancellation);

    /// <summary>A master from part of a cleaned piece, with fades.</summary>
    Task TrimAsync(string inputWav, long startMs, long lengthMs, string outputWav, long fadeMs, CancellationToken cancellation);

    /// <summary>A voice fingerprint of each 48 kHz WAV, or null when too short.</summary>
    Task<IReadOnlyList<float[]?>> FingerprintsAsync(IReadOnlyList<string> wavs, CancellationToken cancellation);
}

internal sealed class InferenceClipAudio(Func<string> ffmpeg, InferenceHost host, Func<bool> ready, Func<bool> echoReady) : IClipAudio
{
    public bool Ready => ready() && File.Exists(ffmpeg());
    public bool EchoReady => echoReady();

    static string Seconds(long ms) => (ms / 1000.0).ToString("0.000", CultureInfo.InvariantCulture);

    async Task RunAsync(IEnumerable<string> arguments, string what, CancellationToken cancellation)
    {
        var start = FfmpegMediaTools.Start(ffmpeg(), arguments);
        var (code, errors) = await FfmpegMediaTools.RunAsync(start, cancellation).ConfigureAwait(false);
        if (code == 0) return;
        if (errors.Contains("No space left on device", StringComparison.OrdinalIgnoreCase) || errors.Contains("not enough space", StringComparison.OrdinalIgnoreCase))
            throw new ClipperException(ErrorCodes.SourceDiskFull, $"{what}: {errors.Trim()}");
        throw new ClipperException(ErrorCodes.ExtractionFailed, $"FFmpeg exited with {code} {what}: {errors.Trim()}", ClipperException.Arg("reason", "audio"));
    }

    static string Fades(long lengthMs, long fadeMs)
    {
        var fade = Seconds(Math.Min(fadeMs, Math.Max(1, lengthMs / 4)));
        var outStart = Seconds(Math.Max(0, lengthMs - Math.Min(fadeMs, Math.Max(1, lengthMs / 4))));
        return $"afade=t=in:st=0:d={fade},afade=t=out:st={outStart}:d={fade}";
    }

    public Task CutAsync(string flac, long startMs, long lengthMs, string outputWav, long fadeMs, CancellationToken cancellation) => RunAsync(
    [
        "-nostdin", "-hide_banner", "-nostats", "-v", "error", "-ss", Seconds(startMs), "-t", Seconds(lengthMs), "-i", flac,
        "-ac", "1", "-ar", "48000", "-af", Fades(lengthMs, fadeMs), "-c:a", "pcm_s16le", "-f", "wav", "-y", outputWav,
    ], $"cutting a clip of {flac}", cancellation);

    public Task CutRawAsync(string flac, long startMs, long lengthMs, string outputWav, CancellationToken cancellation) => RunAsync(
    [
        "-nostdin", "-hide_banner", "-nostats", "-v", "error", "-ss", Seconds(startMs), "-t", Seconds(lengthMs), "-i", flac,
        "-ac", "1", "-ar", "48000", "-c:a", "pcm_f32le", "-f", "wav", "-y", outputWav,
    ], $"cutting a piece of {flac}", cancellation);

    public Task TrimAsync(string inputWav, long startMs, long lengthMs, string outputWav, long fadeMs, CancellationToken cancellation) => RunAsync(
    [
        "-nostdin", "-hide_banner", "-nostats", "-v", "error", "-ss", Seconds(startMs), "-t", Seconds(lengthMs), "-i", inputWav,
        "-ac", "1", "-ar", "48000", "-af", Fades(lengthMs, fadeMs), "-c:a", "pcm_s16le", "-f", "wav", "-y", outputWav,
    ], $"trimming {inputWav}", cancellation);

    public async Task DenoiseAsync(string inputWav, string outputWav, CancellationToken cancellation)
    {
        var request = new JsonObject { ["op"] = "denoise", ["input"] = inputWav, ["output"] = outputWav };
        await host.RequestAsync(request, ErrorCodes.ExtractionFailed, TimeSpan.FromMinutes(3), cancellation).ConfigureAwait(false);
        if (!File.Exists(outputWav)) throw new ClipperException(ErrorCodes.ExtractionFailed, $"no cleaned audio at {outputWav}", ClipperException.Arg("reason", "denoise"));
    }

    public async Task RemoveEchoAsync(string inputWav, long startMs, long lengthMs, string outputWav, CancellationToken cancellation)
    {
        var request = new JsonObject
        {
            ["op"] = "echo", ["input"] = inputWav, ["output"] = outputWav, ["keep"] = new JsonArray(startMs / 1000.0, (startMs + lengthMs) / 1000.0),
        };
        await host.RequestAsync(request, ErrorCodes.ExtractionFailed, TimeSpan.FromMinutes(3), cancellation).ConfigureAwait(false);
        if (!File.Exists(outputWav)) throw new ClipperException(ErrorCodes.ExtractionFailed, $"no audio without echo at {outputWav}", ClipperException.Arg("reason", "audio"));
    }

    static long Ms(JsonNode? seconds) => (long)Math.Round((double)seconds! * 1000);

    static JsonArray Span(long startMs, long endMs) => new(startMs / 1000.0, endMs / 1000.0);

    public async Task<ClipEdges> EdgesAsync(string wav, ClipWordTimes words, CancellationToken cancellation)
    {
        var request = new JsonObject
        {
            ["op"] = "edges", ["audio"] = wav, ["first"] = Span(words.FirstStartMs, words.FirstEndMs), ["last"] = words.LastEndMs / 1000.0,
            ["previous"] = words.PreviousEndMs / 1000.0, ["next"] = words.NextStartMs / 1000.0,
        };
        var reply = await host.RequestAsync(request, ErrorCodes.ExtractionFailed, TimeSpan.FromMinutes(1), cancellation).ConfigureAwait(false);
        return new ClipEdges(Ms(reply["start"]), Ms(reply["end"]), (bool)reply["doubtful"]!);
    }

    public async Task<IReadOnlyList<ClipEdges>> ListenAsync(IReadOnlyList<ClipToHear> clips, string? language, CancellationToken cancellation)
    {
        var request = new JsonObject
        {
            ["op"] = "listen", ["language"] = language,
            ["clips"] = new JsonArray([.. clips.Select(c => (JsonNode)new JsonObject
            {
                ["audio"] = c.Wav, ["start"] = c.StartMs / 1000.0, ["end"] = c.EndMs / 1000.0, ["first"] = Span(c.Words.FirstStartMs, c.Words.FirstEndMs),
                ["last"] = c.Words.LastEndMs / 1000.0, ["text"] = c.Text, ["before"] = c.Before, ["after"] = c.After,
                ["previous"] = c.Words.PreviousEndMs / 1000.0, ["next"] = c.Words.NextStartMs / 1000.0,
            })]),
        };
        var reply = await host.RequestAsync(request, ErrorCodes.ExtractionFailed, TimeSpan.FromMinutes(3) + TimeSpan.FromSeconds(clips.Count * 5), cancellation).ConfigureAwait(false);
        var edges = reply["clips"]?.AsArray().Select(c => new ClipEdges(Ms(c![0]), Ms(c[1]))).ToList() ?? [];
        if (edges.Count == clips.Count) return edges;
        await host.DiscardAsync().ConfigureAwait(false);
        throw new ClipperException(ErrorCodes.ExtractionFailed, $"{edges.Count} clips heard of {clips.Count}", ClipperException.Arg("reason", "audio"));
    }

    public async Task<IReadOnlyList<double?>> VoiceOverNoiseAsync(string flac, IReadOnlyList<(long StartMs, long EndMs)> spans, CancellationToken cancellation)
    {
        var request = new JsonObject
        {
            ["op"] = "noise", ["audio"] = flac,
            ["spans"] = new JsonArray(spans.Select(s => (JsonNode)new JsonArray(s.StartMs / 1000.0, s.EndMs / 1000.0)).ToArray()),
        };
        var reply = await host.RequestAsync(request, ErrorCodes.ExtractionFailed, TimeSpan.FromMinutes(2) + TimeSpan.FromSeconds(spans.Count * 0.5), cancellation)
            .ConfigureAwait(false);
        var over = reply["over"]?.AsArray().Select(v => (double?)v).ToList() ?? [];
        if (over.Count == spans.Count) return over;
        await host.DiscardAsync().ConfigureAwait(false);
        throw new ClipperException(ErrorCodes.ExtractionFailed, $"{over.Count} noise levels for {spans.Count} clips", ClipperException.Arg("reason", "audio"));
    }

    public async Task<(IReadOnlyList<SceneWordFit?> Words, IReadOnlyList<ScenePhraseFit?> Phrases)> SceneFitAsync(string flac, SceneFitRequest request,
        CancellationToken cancellation)
    {
        static JsonArray Spans(IReadOnlyList<(long StartMs, long EndMs)> spans) =>
            new([.. spans.Select(s => (JsonNode)new JsonArray(s.StartMs / 1000.0, s.EndMs / 1000.0))]);
        static JsonArray Pairs(IReadOnlyList<(int First, int Second)> pairs) => new([.. pairs.Select(p => (JsonNode)new JsonArray(p.First, p.Second))]);
        var body = new JsonObject
        {
            ["op"] = "scene_fit", ["audio"] = flac, ["words"] = Spans(request.Words), ["wordPairs"] = Pairs(request.WordPairs),
            ["phrases"] = Spans(request.Phrases), ["phrasePairs"] = Pairs(request.PhrasePairs),
        };
        var limit = TimeSpan.FromMinutes(2) + TimeSpan.FromSeconds((request.Words.Count + request.Phrases.Count) * 0.5);
        var reply = await host.RequestAsync(body, ErrorCodes.ExtractionFailed, limit, cancellation).ConfigureAwait(false);
        var words = reply["words"]?.AsArray().Select(v => v is null ? null
            : new SceneWordFit((double)v["cost"]!, (double)v["first"]!, (double)v["second"]!, (double?)v["pitch"])).ToList() ?? [];
        var phrases = reply["phrases"]?.AsArray().Select(v => v is null ? null
            : new ScenePhraseFit((double)v["tone"]!, (double)v["pitch"]!, (double)v["loudness"]!, (double)v["background"]!)).ToList() ?? [];
        if (words.Count == request.WordPairs.Count && phrases.Count == request.PhrasePairs.Count) return (words, phrases);
        await host.DiscardAsync().ConfigureAwait(false);
        throw new ClipperException(ErrorCodes.ExtractionFailed, $"{words.Count} and {phrases.Count} joins measured", ClipperException.Arg("reason", "audio"));
    }

    public async Task<SceneJoinResult> SceneJoinAsync(string flac, SceneLine line, long pauseMs, bool clean, bool echo, string outputWav, CancellationToken cancellation)
    {
        static JsonArray Span(double start, double end) => new(start / 1000, end / 1000);
        static JsonNode Join(SceneLine join)
        {
            var (a, b) = (join.First, join.Second);
            return new JsonObject
            {
                ["kind"] = join.Kind,
                // In a word join each part holds the whole word: the cut is somewhere inside it.
                ["first"] = Span(a.StartMs, join.Kind == SceneJoinKinds.Word ? a.Words[join.FirstEnd].EndMs : a.EndMs),
                ["second"] = Span(b.Words[join.SecondStart].StartMs, b.EndMs),
                ["firstLimit"] = Span(a.PreviousEnd, Math.Min(a.NextStart, MaxFileMs)), ["secondLimit"] = Span(b.PreviousEnd, Math.Min(b.NextStart, MaxFileMs)),
                ["cut"] = join.Cut is { } cut ? new JsonArray(cut.First, cut.Second) : null,
                ["letters"] = new JsonArray(SceneJoins.Letters(join.FirstText), SceneJoins.Letters(join.SecondText)),
            };
        }
        var body = new JsonObject
        {
            ["op"] = "scene_join", ["audio"] = flac, ["output"] = outputWav, ["clean"] = clean, ["echo"] = echo, ["pause"] = pauseMs / 1000.0,
            ["joins"] = new JsonArray([.. line.Joins.Select(Join)]), ["opens"] = line.First.Words[0].EndMs / 1000.0,
        };
        var reply = await host.RequestAsync(body, ErrorCodes.ExtractionFailed, TimeSpan.FromMinutes(5), cancellation).ConfigureAwait(false);
        if (!File.Exists(outputWav)) throw new ClipperException(ErrorCodes.ExtractionFailed, $"no line at {outputWav}", ClipperException.Arg("reason", "audio"));
        static (long, long) Edges(JsonNode? node) => ((long)Math.Round((double)node![0]! * 1000), (long)Math.Round((double)node[1]! * 1000));
        return new SceneJoinResult([.. reply["noise"]!.AsArray().Select(v => (double)v!)], [.. reply["likes"]!.AsArray().Select(v => (double?)v)], (bool?)reply["runsOn"] ?? false,
            [.. reply["parts"]!.AsArray().Select(Edges)], ((double?)reply["pause"] ?? 0) * 1000, ((double?)reply["missing"] ?? 0) * 1000,
            (bool?)reply["doubtful"] ?? false);
    }

    /// <summary>Longer than any file: a sentence with nothing after it.</summary>
    const long MaxFileMs = 1_000_000_000;

    public async Task<IReadOnlyList<string>> HeardAsync(IReadOnlyList<string> wavs, string? language, CancellationToken cancellation)
    {
        var result = new List<string>();
        foreach (var wav in wavs)
        {
            var low = Path.ChangeExtension(wav, ".16k.wav");
            await RunAsync(["-nostdin", "-hide_banner", "-nostats", "-v", "error", "-i", wav, "-ac", "1", "-ar", "16000", "-c:a", "pcm_f32le", "-f", "wav", "-y", low],
                $"resampling {wav}", cancellation).ConfigureAwait(false);
            // The whole line as one stretch: the voice detector could leave a short word out.
            var request = new JsonObject { ["op"] = "transcribe", ["wav"] = low, ["language"] = language, ["windows"] = new JsonArray(new JsonArray(0, MaxFileMs / 1000)) };
            var reply = await host.RequestAsync(request, ErrorCodes.ExtractionFailed, TimeSpan.FromMinutes(3), cancellation).ConfigureAwait(false);
            result.Add(string.Join(' ', reply["segments"]?.AsArray().Select(s => ((string?)s?["text"] ?? "").Trim()) ?? []));
            try { File.Delete(low); } catch (IOException) { }
        }
        return result;
    }

    public Task ReadyCleaningAsync(CancellationToken cancellation) =>
        host.RequestIfIdleAsync(new JsonObject { ["op"] = "warm", ["model"] = "denoise" }, ErrorCodes.ExtractionFailed, TimeSpan.FromMinutes(3), cancellation);

    public async Task<IReadOnlyList<float[]?>> FingerprintsAsync(IReadOnlyList<string> wavs, CancellationToken cancellation)
    {
        var result = new List<float[]?>();
        foreach (var wav in wavs)
        {
            var low = Path.ChangeExtension(wav, ".16k.wav");
            await RunAsync(["-nostdin", "-hide_banner", "-nostats", "-v", "error", "-i", wav, "-ac", "1", "-ar", "16000", "-c:a", "pcm_f32le", "-f", "wav", "-y", low],
                $"resampling {wav}", cancellation).ConfigureAwait(false);
            var seconds = new FileInfo(low).Length / (16000.0 * 4);
            var request = new JsonObject
            {
                ["op"] = "embed", ["wav"] = low, ["spans"] = new JsonArray(new JsonArray(0.0, Math.Round(Math.Max(seconds, 0.01), 3))),
            };
            var reply = await host.RequestAsync(request, ErrorCodes.ExtractionFailed, TimeSpan.FromMinutes(2), cancellation).ConfigureAwait(false);
            var value = reply["embeddings"]?.AsArray().FirstOrDefault();
            result.Add(value is null ? null : VoiceMath.FromBytes(Convert.FromBase64String((string)value!)));
            try { File.Delete(low); } catch (IOException) { }
        }
        return result;
    }
}
