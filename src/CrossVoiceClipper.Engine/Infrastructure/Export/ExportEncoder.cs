using System.Diagnostics;
using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Media;

namespace CrossVoiceClipper.Engine.Infrastructure.Export;

/// <summary>How an export profile encodes (D45): its format, quality and sample rate. <see cref="Key"/> is stored with
/// each exported file, so a changed profile writes its files again (D118). D251: <see cref="Level"/> when the project evens out its
/// clips; it joins the key, so switching it writes the files again.</summary>
internal sealed record EncodeSpec(string Format, int? BitrateKbps, int SampleRate, bool Level = false)
{
    public string Key => $"{Format}:{BitrateKbps?.ToString(CultureInfo.InvariantCulture) ?? "-"}:{SampleRate.ToString(CultureInfo.InvariantCulture)}"
        + (Level ? ":" + ClipLevel.Revision : "");

    /// <summary>A WAV at the masters' rate is the master itself (D20, D45), unless it is levelled.</summary>
    public bool IsMasterCopy => Format == ExportFormats.Wav && SampleRate == 48000 && !Level;

    /// <summary>Overlay's own Opus (D45), the encoding of every .cvo.</summary>
    public static EncodeSpec OverlayOpus { get; } = new(ExportFormats.Opus, ExportFormats.OverlayOpusKbps, 48000);
}

/// <summary>One file to encode: a clip's 48 kHz mono WAV master, where its encoded copy goes, and the gain in dB it is written with
/// (D251; 0 leaves it as it is).</summary>
internal sealed record EncodeJob(string Input, string Output, double GainDb = 0)
{
    /// <summary>D316: writes the clip evened out to its character's tone, and levelled, and says where; the encoder reads that file in place
    /// of the master and deletes it. Null leaves the master as it is.</summary>
    public Func<string>? Evened { get; init; }
}

/// <summary>The audio work of an export. The real one runs FFmpeg; tests use a fake.</summary>
internal interface IExportEncoder
{
    bool Ready { get; }

    /// <summary>Encodes every job with <paramref name="spec"/>; <paramref name="done"/> receives how many are finished.</summary>
    Task EncodeAsync(IReadOnlyList<EncodeJob> jobs, EncodeSpec spec, Action<int>? done, CancellationToken cancellation);
}

/// <summary>FFmpeg from the model store (D77), several files per process: one FFmpeg reads up to
/// <see cref="BatchSize"/> masters and writes each one's output, so an export of hundreds of clips starts a few
/// processes, not one per clip.</summary>
internal sealed class FfmpegExportEncoder(Func<string> ffmpeg) : IExportEncoder
{
    const int BatchSize = 24;

    public bool Ready => File.Exists(ffmpeg());

    public async Task EncodeAsync(IReadOnlyList<EncodeJob> jobs, EncodeSpec spec, Action<int>? done, CancellationToken cancellation)
    {
        var finished = 0;
        foreach (var batch in jobs.Chunk(BatchSize))
        {
            cancellation.ThrowIfCancellationRequested();
            var inputs = batch.Select(j => j.Input).ToArray();
            try
            {
                await EvenAsync(batch, inputs, cancellation).ConfigureAwait(false);
                await EncodeBatchAsync(batch, inputs, spec, cancellation).ConfigureAwait(false);
            }
            finally
            {
                for (var i = 0; i < batch.Length; i++)
                    if (inputs[i] != batch[i].Input) TryDelete(inputs[i]);
            }
            finished += batch.Length;
            done?.Invoke(finished);
        }
    }

    /// <summary>D316: writes the batch's evened-out clips, several at a time, and leaves in <paramref name="inputs"/> what to read for each.</summary>
    static async Task EvenAsync(EncodeJob[] batch, string[] inputs, CancellationToken cancellation)
    {
        if (batch.All(j => j.Evened is null)) return;
        var options = new ParallelOptions { CancellationToken = cancellation, MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };
        try
        {
            await Task.Run(() => Parallel.For(0, batch.Length, options, i => inputs[i] = batch[i].Evened?.Invoke() ?? inputs[i]), cancellation).ConfigureAwait(false);
        }
        catch (AggregateException ex) when (ex.InnerExceptions.Count > 0)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerExceptions[0]).Throw();
        }
    }

    static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    async Task EncodeBatchAsync(EncodeJob[] batch, string[] inputs, EncodeSpec spec, CancellationToken cancellation)
    {
        var arguments = new List<string> { "-nostdin", "-hide_banner", "-nostats", "-v", "error" };
        foreach (var input in inputs) arguments.AddRange(["-i", input]);
        for (var i = 0; i < batch.Length; i++)
        {
            arguments.AddRange(["-map", $"{i.ToString(CultureInfo.InvariantCulture)}:a:0", "-map_metadata", "-1"]);
            // D251: the clip's levelling gain, held below the peak ceiling when it was worked out.
            if (batch[i].GainDb != 0) arguments.AddRange(["-af", "volume=" + batch[i].GainDb.ToString("0.00", CultureInfo.InvariantCulture) + "dB"]);
            arguments.AddRange(Codec(spec));
            arguments.AddRange(["-y", batch[i].Output]);
        }
        var (code, errors) = await RunAsync(FfmpegMediaTools.Start(ffmpeg(), arguments), cancellation).ConfigureAwait(false);
        cancellation.ThrowIfCancellationRequested();
        if (code != 0 || batch.Any(j => !File.Exists(j.Output) || new FileInfo(j.Output).Length == 0))
            throw Failure(errors, $"FFmpeg exited with {code} encoding {batch.Length} clips as {spec.Key}");
    }

    /// <summary>The codec options of each format, always mono like the clips (D121 point 15). Opus uses Overlay's
    /// parameters (D45) at its bitrate.</summary>
    static IEnumerable<string> Codec(EncodeSpec spec)
    {
        var rate = spec.SampleRate.ToString(CultureInfo.InvariantCulture);
        var kbps = (spec.BitrateKbps ?? ExportFormats.OverlayOpusKbps).ToString(CultureInfo.InvariantCulture) + "k";
        return spec.Format switch
        {
            ExportFormats.Wav => ["-c:a", "pcm_s16le", "-ar", rate, "-ac", "1", "-f", "wav"],
            ExportFormats.Flac => ["-c:a", "flac", "-compression_level", "5", "-ar", rate, "-ac", "1", "-f", "flac"],
            ExportFormats.Opus => ["-c:a", "libopus", "-b:a", kbps, "-vbr", "on", "-compression_level", "10", "-frame_duration", "20",
                "-application", "audio", "-ar", "48000", "-ac", "1", "-f", "opus"],
            ExportFormats.Mp3 => ["-c:a", "libmp3lame", "-b:a", kbps, "-ar", rate, "-ac", "1", "-f", "mp3"],
            ExportFormats.Vorbis => ["-c:a", "libvorbis", "-b:a", kbps, "-ar", rate, "-ac", "1", "-f", "ogg"],
            ExportFormats.Aac => ["-c:a", "aac", "-b:a", kbps, "-ar", rate, "-ac", "1", "-f", "ipod"],
            _ => throw new ArgumentOutOfRangeException(nameof(spec), spec.Format, null),
        };
    }

    /// <summary>Runs FFmpeg; a cancel kills it and waits for it to end, so its half-written outputs can be deleted (review 6).</summary>
    static async Task<(int Code, string Errors)> RunAsync(ProcessStartInfo start, CancellationToken cancellation)
    {
        using var process = ChildProcessJob.Start(start) ?? throw new ClipperException(ErrorCodes.ExportToolsMissing, $"{start.FileName} did not start");
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
        try
        {
            await process.WaitForExitAsync(cancellation).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            FfmpegMediaTools.Kill(process);
            try { await process.WaitForExitAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false); }
            catch (TimeoutException) { }
            throw;
        }
        await output.ConfigureAwait(false);
        return (process.ExitCode, await errors.ConfigureAwait(false));
    }

    static ClipperException Failure(string errors, string what)
    {
        if (errors.Contains("No space left on device", StringComparison.OrdinalIgnoreCase) || errors.Contains("not enough space", StringComparison.OrdinalIgnoreCase))
            return new ClipperException(ErrorCodes.ExportDiskFull, $"{what}: {errors.Trim()}");
        return new ClipperException(ErrorCodes.ExportFailed, $"{what}: {errors.Trim()}");
    }
}
