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

    /// <summary>How far the voice of each stretch of an audio file stands over what is behind it, in dB (D313), or null when it is too short to tell.</summary>
    Task<IReadOnlyList<double?>> VoiceOverNoiseAsync(string flac, IReadOnlyList<(long StartMs, long EndMs)> spans, CancellationToken cancellation);

    /// <summary>Loads the cleaning model ahead of a save or a cleaned listen, unless the process is busy with another request.</summary>
    Task ReadyCleaningAsync(CancellationToken cancellation);

    /// <summary>A master from part of a cleaned piece, with fades.</summary>
    Task TrimAsync(string inputWav, long startMs, long lengthMs, string outputWav, long fadeMs, CancellationToken cancellation);

    /// <summary>A voice fingerprint of each 48 kHz WAV, or null when too short.</summary>
    Task<IReadOnlyList<float[]?>> FingerprintsAsync(IReadOnlyList<string> wavs, CancellationToken cancellation);
}

internal sealed class InferenceClipAudio(Func<string> ffmpeg, InferenceHost host, Func<bool> ready) : IClipAudio
{
    public bool Ready => ready() && File.Exists(ffmpeg());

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
