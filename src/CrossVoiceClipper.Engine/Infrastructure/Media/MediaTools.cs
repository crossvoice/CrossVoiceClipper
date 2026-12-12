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

    /// <summary>Decodes audio track <paramref name="track"/> (S9, D129; the first until S9) of <paramref name="input"/> once,
    /// into a 48 kHz mono FLAC at <paramref name="outputFlac"/>, and returns the hash of the decoded 16-bit samples: the same
    /// audio in another container or file name has the same identity.</summary>
    Task<AudioCopy> CopyAudioAsync(string input, string outputFlac, Action<double>? progress, CancellationToken cancellation, int track = 0);

    /// <summary>S9 (D129): the audio tracks of a file, in order; a file without audio has none.</summary>
    Task<IReadOnlyList<Contracts.AudioTrackDto>> ProbeTracksAsync(string input, CancellationToken cancellation);

    /// <summary>S9: a file's length in milliseconds (0 when unknown), to listen from the middle of a track.</summary>
    Task<long> DurationMsAsync(string input, CancellationToken cancellation);

    /// <summary>S9: <paramref name="lengthMs"/> of track <paramref name="track"/> of a file not added yet, from
    /// <paramref name="startMs"/>, as 48 kHz mono 16-bit samples, to listen to before choosing it.</summary>
    Task<byte[]> DecodeTrackAsync(string input, int track, long startMs, long lengthMs, CancellationToken cancellation);

    /// <summary>Writes <paramref name="seconds"/> of the copy from <paramref name="startSeconds"/> as
    /// 16 kHz mono float WAV, the transcription model's input.</summary>
    Task ExtractPieceAsync(string flac, double startSeconds, double seconds, string outputWav, CancellationToken cancellation);

    /// <summary>Decodes <paramref name="lengthMs"/> of the copy from <paramref name="startMs"/>, exactly,
    /// as 48 kHz mono 16-bit samples in memory, for listening (my S4 check: Windows' own FLAC
    /// decoder lands seconds to tens of seconds away from a requested time in a long copy).</summary>
    Task<byte[]> DecodeAsync(string flac, long startMs, long lengthMs, CancellationToken cancellation);

    /// <summary>N2 (163 A): cuts <paramref name="lengthMs"/> of the original <paramref name="input"/> from <paramref name="startMs"/>, its
    /// picture and audio track <paramref name="track"/>, into a small H.264/AAC MP4 at <paramref name="outputMp4"/>. False, and nothing
    /// written, when the file has no picture (an audio file; a cover image does not count).</summary>
    Task<bool> CutVideoAsync(string input, int track, long startMs, long lengthMs, string outputMp4, CancellationToken cancellation);
}

/// <summary>FFmpeg and ffprobe from the model store (D77), run as child processes of the Host's job
/// object, so none outlives the Host.</summary>
internal sealed class FfmpegMediaTools(Func<string> ffmpeg, Func<string> ffprobe) : IMediaTools
{
    public const int SampleRate = 48000;
    const int PeakSamples = SampleRate / 100;

    public bool Ready => File.Exists(ffmpeg()) && File.Exists(ffprobe());

    public async Task<AudioCopy> CopyAudioAsync(string input, string outputFlac, Action<double>? progress, CancellationToken cancellation, int track = 0)
    {
        var duration = await ProbeAsync(input, cancellation, track).ConfigureAwait(false);
        var start = Start(ffmpeg(),
        [
            "-nostdin", "-hide_banner", "-nostats", "-v", "error", "-i", input, "-map_metadata", "-1",
            "-filter_complex", $"[0:a:{track.ToString(CultureInfo.InvariantCulture)}]aresample=48000,aformat=sample_fmts=s16:channel_layouts=mono,asplit=2[f][p]",
            "-map", "[f]", "-c:a", "flac", "-compression_level", "5", "-y", outputFlac,
            "-map", "[p]", "-f", "s16le", "-c:a", "pcm_s16le", "pipe:1",
            "-progress", "pipe:2",
        ]);
        using var process = ChildProcessJob.Start(start) ?? throw new ClipperException(ErrorCodes.SourceCopyFailed, "FFmpeg did not start");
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
        using var process = ChildProcessJob.Start(start) ?? throw new ClipperException(ErrorCodes.SourceAudioFailed, "FFmpeg did not start");
        using var kill = cancellation.Register(() => Kill(process));
        var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
        using var pcm = new MemoryStream((int)Math.Min(int.MaxValue, lengthMs * SampleRate / 1000 * 2 + 4096));
        await process.StandardOutput.BaseStream.CopyToAsync(pcm, cancellation).ConfigureAwait(false);
        await process.WaitForExitAsync(cancellation).ConfigureAwait(false);
        var text = await errors.ConfigureAwait(false);
        if (process.ExitCode != 0) throw Failure(text, $"FFmpeg exited with {process.ExitCode} decoding {flac}", noAudio: false, failureCode: ErrorCodes.SourceAudioFailed);
        return pcm.ToArray();
    }

    public async Task<IReadOnlyList<AudioTrackDto>> ProbeTracksAsync(string input, CancellationToken cancellation)
    {
        var start = Start(ffprobe(), ["-v", "error", "-select_streams", "a", "-show_entries",
            "stream=index,channels:stream_tags=language,title:stream_disposition=default", "-of", "json", input]);
        int code;
        string output;
        // Review of S9: a probe that cannot run gives no tracks (the file is copied from its first track, as before S9).
        try { (code, output, _) = await ReadAsync(start, cancellation).ConfigureAwait(false); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or ClipperException or IOException or InvalidOperationException) { return []; }
        if (code != 0) return [];
        JsonObject? json = null;
        try { json = JsonNode.Parse(output) as JsonObject; }
        catch (System.Text.Json.JsonException) { }
        var streams = json?["streams"] as JsonArray ?? [];
        var tracks = new List<AudioTrackDto>();
        foreach (var stream in streams.OfType<JsonObject>())
        {
            var language = ((string?)stream["tags"]?["language"])?.Trim().ToLowerInvariant();
            if (language is "" or "und" or "unk" or "zxx" or "mis") language = null;
            var title = ((string?)stream["tags"]?["title"])?.Trim();
            var channels = stream["channels"] is JsonValue c && c.TryGetValue<int>(out var n) ? n : 0;
            var isDefault = stream["disposition"]?["default"] is JsonValue d && d.TryGetValue<int>(out var flag) && flag == 1;
            tracks.Add(new AudioTrackDto(tracks.Count, language, string.IsNullOrEmpty(title) ? null : title, channels, isDefault));
        }
        // The main track is the one the file marks as default, or the first.
        var main = tracks.FindIndex(t => t.Main);
        return tracks.Select((t, i) => t with { Main = i == (main < 0 ? 0 : main) }).ToList();
    }

    public async Task<long> DurationMsAsync(string input, CancellationToken cancellation)
    {
        try { return (long)(await ProbeAsync(input, cancellation).ConfigureAwait(false) * 1000); }
        catch (ClipperException) { return 0; }
    }

    public async Task<byte[]> DecodeTrackAsync(string input, int track, long startMs, long lengthMs, CancellationToken cancellation)
    {
        var start = Start(ffmpeg(),
        [
            "-nostdin", "-hide_banner", "-nostats", "-v", "error",
            "-ss", (startMs / 1000.0).ToString("0.000", CultureInfo.InvariantCulture), "-t", (lengthMs / 1000.0).ToString("0.000", CultureInfo.InvariantCulture),
            "-i", input, "-map", $"0:a:{track.ToString(CultureInfo.InvariantCulture)}",
            "-ac", "1", "-ar", SampleRate.ToString(CultureInfo.InvariantCulture), "-f", "s16le", "-c:a", "pcm_s16le", "pipe:1",
        ]);
        using var process = ChildProcessJob.Start(start) ?? throw new ClipperException(ErrorCodes.SourceAudioFailed, "FFmpeg did not start");
        using var kill = cancellation.Register(() => Kill(process));
        var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
        using var pcm = new MemoryStream();
        await process.StandardOutput.BaseStream.CopyToAsync(pcm, cancellation).ConfigureAwait(false);
        await process.WaitForExitAsync(cancellation).ConfigureAwait(false);
        var text = await errors.ConfigureAwait(false);
        if (process.ExitCode != 0) throw Failure(text, $"FFmpeg exited with {process.ExitCode} decoding track {track} of {input}", noAudio: false, failureCode: ErrorCodes.SourceAudioFailed);
        return pcm.ToArray();
    }

    public async Task<bool> CutVideoAsync(string input, int track, long startMs, long lengthMs, string outputMp4, CancellationToken cancellation)
    {
        // The first picture stream that is not a cover image (an MP3's or an M4A's attached picture).
        var probe = Start(ffprobe(), ["-v", "error", "-select_streams", "v", "-show_entries", "stream=index:stream_disposition=attached_pic", "-of", "json", input]);
        var (probed, output, probeErrors) = await ReadAsync(probe, cancellation).ConfigureAwait(false);
        if (probed != 0) throw new ClipperException(ErrorCodes.VoiceVideoFailed, $"ffprobe exited with {probed} reading {input}: {probeErrors.Trim()}");
        JsonObject? json = null;
        try { json = JsonNode.Parse(output) as JsonObject; }
        catch (System.Text.Json.JsonException) { }
        var picture = (json?["streams"] as JsonArray ?? []).OfType<JsonObject>()
            .FirstOrDefault(s => !(s["disposition"]?["attached_pic"] is JsonValue a && a.TryGetValue<int>(out var flag) && flag == 1));
        if (picture?["index"] is not JsonValue i || !i.TryGetValue<int>(out var index)) return false;
        var start = Start(ffmpeg(),
        [
            "-nostdin", "-hide_banner", "-nostats", "-v", "error",
            "-ss", (startMs / 1000.0).ToString("0.000", CultureInfo.InvariantCulture), "-t", (lengthMs / 1000.0).ToString("0.000", CultureInfo.InvariantCulture),
            "-i", input, "-map", "0:" + index.ToString(CultureInfo.InvariantCulture), "-map", $"0:a:{track.ToString(CultureInfo.InvariantCulture)}?",
            "-map_metadata", "-1", "-map_chapters", "-1", "-sn", "-dn",
            // At most 640 px wide, even sides, as H.264 any player and Media Foundation open; small and quick, not for keeping.
            "-vf", "scale='trunc(min(640,iw)/2)*2':-2,format=yuv420p", "-c:v", "libx264", "-preset", "veryfast", "-crf", "28",
            "-c:a", "aac", "-b:a", "128k", "-ac", "2", "-movflags", "+faststart", "-f", "mp4", "-y", outputMp4,
        ]);
        var (code, errors) = await RunAsync(start, cancellation).ConfigureAwait(false);
        if (code != 0)
        {
            try { File.Delete(outputMp4); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            throw Failure(errors, $"FFmpeg exited with {code} cutting the moment of {input}", noAudio: false, failureCode: ErrorCodes.VoiceVideoFailed);
        }
        return true;
    }

    /// <summary>The input's length in seconds (0 when unknown); a file without that audio track is
    /// <see cref="ErrorCodes.SourceNoAudio"/>.</summary>
    async Task<double> ProbeAsync(string input, CancellationToken cancellation, int track = 0)
    {
        var start = Start(ffprobe(), ["-v", "error", "-select_streams", $"a:{track.ToString(CultureInfo.InvariantCulture)}",
            "-show_entries", "stream=index:format=duration", "-of", "json", input]);
        using var process = ChildProcessJob.Start(start) ?? throw new ClipperException(ErrorCodes.SourceCopyFailed, "ffprobe did not start");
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
            // S9: ffprobe's JSON is UTF-8 (a track's title can have accents); raw samples are read from the base stream.
            StandardOutputEncoding = Encoding.UTF8,
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        return start;
    }

    /// <summary>Runs a program to the end: its exit code, standard output and errors.</summary>
    internal static async Task<(int Code, string Output, string Errors)> ReadAsync(ProcessStartInfo start, CancellationToken cancellation)
    {
        using var process = ChildProcessJob.Start(start) ?? throw new ClipperException(ErrorCodes.SourceCopyFailed, $"{start.FileName} did not start");
        using var kill = cancellation.Register(() => Kill(process));
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
        await process.WaitForExitAsync(cancellation).ConfigureAwait(false);
        return (process.ExitCode, await output.ConfigureAwait(false), await errors.ConfigureAwait(false));
    }

    internal static async Task<(int Code, string Errors)> RunAsync(ProcessStartInfo start, CancellationToken cancellation)
    {
        using var process = ChildProcessJob.Start(start) ?? throw new ClipperException(ErrorCodes.SourceCopyFailed, $"{start.FileName} did not start");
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
