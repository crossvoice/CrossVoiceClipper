using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Engine.Infrastructure.Media;

/// <summary>A file's audio copy (D76): the identity hash of its decoded audio, its length, its size
/// on disk and its loudness, one byte per 10 ms, for the preview's waveform.</summary>
internal sealed record AudioCopy(string AudioSha256, long DurationMs, long Bytes, byte[] Peaks);

/// <summary>The audio work of acquisition. The real one runs FFmpeg; tests use a fake.</summary>
internal interface IMediaTools
{
    bool Ready { get; }

    /// <summary>Decodes the first audio track of <paramref name="input"/> once, into a 48 kHz mono
    /// FLAC at <paramref name="outputFlac"/>, and returns the hash of the decoded 16-bit samples:
    /// the same audio in another container or file name has the same identity.</summary>
    Task<AudioCopy> CopyAudioAsync(string input, string outputFlac, Action<double>? progress, CancellationToken cancellation);

    /// <summary>Writes <paramref name="seconds"/> of the copy from <paramref name="startSeconds"/> as
    /// 16 kHz mono float WAV, the transcription model's input.</summary>
    Task ExtractPieceAsync(string flac, double startSeconds, double seconds, string outputWav, CancellationToken cancellation);

    /// <summary>Decodes <paramref name="lengthMs"/> of the copy from <paramref name="startMs"/>, exactly,
    /// as 48 kHz mono 16-bit samples in memory, for listening (my S4 check: Windows' own FLAC
    /// decoder lands seconds to tens of seconds away from a requested time in a long copy).</summary>
    Task<byte[]> DecodeAsync(string flac, long startMs, long lengthMs, CancellationToken cancellation);
}

/// <summary>FFmpeg and ffprobe from the model store (D77), run as child processes of the Host's job
/// object, so none outlives the Host.</summary>
internal sealed class FfmpegMediaTools(Func<string> ffmpeg, Func<string> ffprobe) : IMediaTools
{
    public const int SampleRate = 48000;
    const int PeakSamples = SampleRate / 100;

    public bool Ready => File.Exists(ffmpeg()) && File.Exists(ffprobe());

    public async Task<AudioCopy> CopyAudioAsync(string input, string outputFlac, Action<double>? progress, CancellationToken cancellation)
    {
        var duration = await ProbeAsync(input, cancellation).ConfigureAwait(false);
        var start = Start(ffmpeg(),
        [
            "-nostdin", "-hide_banner", "-nostats", "-v", "error", "-i", input, "-map_metadata", "-1",
            "-filter_complex", "[0:a:0]aresample=48000,aformat=sample_fmts=s16:channel_layouts=mono,asplit=2[f][p]",
            "-map", "[f]", "-c:a", "flac", "-compression_level", "5", "-y", outputFlac,
            "-map", "[p]", "-f", "s16le", "-c:a", "pcm_s16le", "pipe:1",
            "-progress", "pipe:2",
        ]);
        using var process = Process.Start(start) ?? throw new ClipperException(ErrorCodes.SourceCopyFailed, "FFmpeg did not start");
        ChildProcessJob.Assign(process);
        using var kill = cancellation.Register(() => Kill(process));
        var errors = new StringBuilder();
        var stderr = Task.Run(async () =>
        {
            string? line;
            while ((line = await process.StandardError.ReadLineAsync().ConfigureAwait(false)) is not null)
            {
                if (line.StartsWith("out_time_us=", StringComparison.Ordinal))
                {
                    if (duration > 0 && long.TryParse(line.AsSpan(12), NumberStyles.Integer, CultureInfo.InvariantCulture, out var us) && us >= 0)
                        progress?.Invoke(Math.Clamp(us / 1_000_000.0 / duration, 0, 1));
                }
                else if (!line.Contains('=') && errors.Length < 4000) errors.AppendLine(line);
            }
        }, CancellationToken.None);

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var peaks = new List<byte>(capacity: (int)Math.Min(int.MaxValue / 2, Math.Max(1024, duration * 100 + 100)));
        long samples = 0;
        int peak = 0, inBin = 0;
        var buffer = new byte[1 << 16];
        var carry = -1;
        var stdout = process.StandardOutput.BaseStream;
        int read;
        while ((read = await stdout.ReadAsync(buffer, cancellation).ConfigureAwait(false)) > 0)
        {
            hash.AppendData(buffer, 0, read);
            var i = 0;
            if (carry >= 0)
            {
                Sample((short)(carry | (buffer[0] << 8)));
                carry = -1;
                i = 1;
            }
            for (; i + 1 < read; i += 2) Sample((short)(buffer[i] | (buffer[i + 1] << 8)));
            if (i < read) carry = buffer[i];
        }
        await process.WaitForExitAsync(cancellation).ConfigureAwait(false);
        await stderr.ConfigureAwait(false);
        if (inBin > 0) peaks.Add(Peak(peak));
        cancellation.ThrowIfCancellationRequested();
        if (process.ExitCode != 0 || samples == 0)
            throw Failure(errors.ToString(), $"FFmpeg exited with {process.ExitCode} copying {input}", samples == 0 && process.ExitCode == 0);
        progress?.Invoke(1);
        return new AudioCopy(Convert.ToHexStringLower(hash.GetHashAndReset()), samples * 1000 / SampleRate, new FileInfo(outputFlac).Length, [.. peaks]);

        void Sample(short value)
        {
            samples++;
            var magnitude = value == short.MinValue ? short.MaxValue : Math.Abs(value);
            if (magnitude > peak) peak = magnitude;
            if (++inBin == PeakSamples)
            {
                peaks.Add(Peak(peak));
                peak = 0;
                inBin = 0;
            }
        }
    }

    public async Task ExtractPieceAsync(string flac, double startSeconds, double seconds, string outputWav, CancellationToken cancellation)
    {
        var start = Start(ffmpeg(),
        [
            "-nostdin", "-hide_banner", "-nostats", "-v", "error",
            "-ss", startSeconds.ToString("0.###", CultureInfo.InvariantCulture), "-t", seconds.ToString("0.###", CultureInfo.InvariantCulture),
            "-i", flac, "-ac", "1", "-ar", "16000", "-c:a", "pcm_f32le", "-f", "wav", "-rf64", "auto", "-y", outputWav,
        ]);
        var (code, errors) = await RunAsync(start, cancellation).ConfigureAwait(false);
        if (code != 0) throw Failure(errors, $"FFmpeg exited with {code} cutting {flac}", noAudio: false, failureCode: ErrorCodes.SourceLanguageFailed);
    }

    public async Task<byte[]> DecodeAsync(string flac, long startMs, long lengthMs, CancellationToken cancellation)
    {
        // FFmpeg's input seek decodes up to the exact time; whole milliseconds are whole samples at 48 kHz,
        // so consecutive pieces join without a gap.
        var start = Start(ffmpeg(),
        [
            "-nostdin", "-hide_banner", "-nostats", "-v", "error",
            "-ss", (startMs / 1000.0).ToString("0.000", CultureInfo.InvariantCulture), "-t", (lengthMs / 1000.0).ToString("0.000", CultureInfo.InvariantCulture),
            "-i", flac, "-ac", "1", "-ar", SampleRate.ToString(CultureInfo.InvariantCulture), "-f", "s16le", "-c:a", "pcm_s16le", "pipe:1",
        ]);
        using var process = Process.Start(start) ?? throw new ClipperException(ErrorCodes.SourceAudioFailed, "FFmpeg did not start");
        ChildProcessJob.Assign(process);
        using var kill = cancellation.Register(() => Kill(process));
        var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
        using var pcm = new MemoryStream((int)Math.Min(int.MaxValue, lengthMs * SampleRate / 1000 * 2 + 4096));
        await process.StandardOutput.BaseStream.CopyToAsync(pcm, cancellation).ConfigureAwait(false);
        await process.WaitForExitAsync(cancellation).ConfigureAwait(false);
        var text = await errors.ConfigureAwait(false);
        if (process.ExitCode != 0) throw Failure(text, $"FFmpeg exited with {process.ExitCode} decoding {flac}", noAudio: false, failureCode: ErrorCodes.SourceAudioFailed);
        return pcm.ToArray();
    }

    /// <summary>The input's length in seconds (0 when unknown); a file without an audio track is
    /// <see cref="ErrorCodes.SourceNoAudio"/>.</summary>
    async Task<double> ProbeAsync(string input, CancellationToken cancellation)
    {
        var start = Start(ffprobe(), ["-v", "error", "-select_streams", "a:0", "-show_entries", "stream=index:format=duration", "-of", "json", input]);
        using var process = Process.Start(start) ?? throw new ClipperException(ErrorCodes.SourceCopyFailed, "ffprobe did not start");
        ChildProcessJob.Assign(process);
        using var kill = cancellation.Register(() => Kill(process));
        var output = process.StandardOutput.ReadToEndAsync(cancellation);
        var errors = process.StandardError.ReadToEndAsync(cancellation);
        await process.WaitForExitAsync(cancellation).ConfigureAwait(false);
        var text = await output.ConfigureAwait(false);
        if (process.ExitCode != 0)
            throw new ClipperException(ErrorCodes.SourceNoAudio, $"ffprobe exited with {process.ExitCode}: {await errors.ConfigureAwait(false)}");
        JsonObject? json = null;
        try { json = JsonNode.Parse(text) as JsonObject; }
        catch (System.Text.Json.JsonException) { }
        if (json?["streams"] is not JsonArray { Count: > 0 })
            throw new ClipperException(ErrorCodes.SourceNoAudio, $"{input} has no audio track");
        return double.TryParse((string?)json["format"]?["duration"], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) ? seconds : 0;
    }

    static ClipperException Failure(string errors, string what, bool noAudio, string failureCode = ErrorCodes.SourceCopyFailed)
    {
        if (errors.Contains("No space left on device", StringComparison.OrdinalIgnoreCase)
            || errors.Contains("not enough space", StringComparison.OrdinalIgnoreCase))
            return new ClipperException(ErrorCodes.SourceDiskFull, $"{what}: {errors.Trim()}");
        if (noAudio || errors.Contains("matches no streams", StringComparison.OrdinalIgnoreCase)
            || errors.Contains("does not contain any stream", StringComparison.OrdinalIgnoreCase))
            return new ClipperException(ErrorCodes.SourceNoAudio, $"{what}: {errors.Trim()}");
        return new ClipperException(failureCode, $"{what}: {errors.Trim()}");
    }

    static byte Peak(int magnitude) => (byte)Math.Min(255, magnitude * 255 / short.MaxValue);

    internal static ProcessStartInfo Start(string exe, IEnumerable<string> arguments)
    {
        var start = new ProcessStartInfo(exe)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = false,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        return start;
    }

    internal static async Task<(int Code, string Errors)> RunAsync(ProcessStartInfo start, CancellationToken cancellation)
    {
        using var process = Process.Start(start) ?? throw new ClipperException(ErrorCodes.SourceCopyFailed, $"{start.FileName} did not start");
        ChildProcessJob.Assign(process);
        using var kill = cancellation.Register(() => Kill(process));
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
        await process.WaitForExitAsync(cancellation).ConfigureAwait(false);
        await output.ConfigureAwait(false);
        return (process.ExitCode, await errors.ConfigureAwait(false));
    }

    internal static void Kill(Process process)
    {
        try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
    }
}
