using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Engine.Infrastructure.Media;

/// <summary>What a link is, read by the downloader before anything is downloaded.</summary>
internal sealed record LinkInfo(string Url, string Site, string? Title, string? Uploader, long? DurationMs, long? AudioBytesEstimate);

/// <summary>The link work of acquisition (D25, D77). The real one runs yt-dlp; tests use a fake.</summary>
internal interface ILinkTool
{
    bool Ready { get; }

    /// <summary>Reads the link without downloading it. A playlist, a live stream, a protected or a
    /// private video is a typed refusal.</summary>
    Task<LinkInfo> CheckAsync(string url, CancellationToken cancellation);

    /// <summary>Downloads only the audio into <paramref name="folder"/> and returns the file.</summary>
    Task<string> DownloadAudioAsync(string url, string folder, Action<double>? progress, CancellationToken cancellation);

    /// <summary>Updates the downloader from its official releases (D77): true when it changed,
    /// false when it was already current, null when it was skipped because the downloader is in use.</summary>
    Task<bool?> UpdateAsync(CancellationToken cancellation);
}

/// <summary>yt-dlp from the model store, with Deno for YouTube and FFmpeg next to it (D77). It never
/// reads configuration files or browser cookies, never signs in and never follows a playlist.</summary>
internal sealed class YtDlpLinkTool(Func<string> ytDlp, Func<string> deno, Func<string> ffmpegFolder, YtDlpUpdater updater) : ILinkTool
{
    long _running;

    static readonly TimeSpan CheckTimeout = TimeSpan.FromMinutes(2);
    static readonly TimeSpan UpdateTimeout = TimeSpan.FromMinutes(5);
    static readonly HashSet<string> Extractors = new(StringComparer.OrdinalIgnoreCase) { "Youtube", "TwitchVod", "TwitchClips" };
    /// <summary>The only extractors yt-dlp may use, so it never runs another one (or the generic one)
    /// on a link; «youtube:tab» is there so a playlist is recognized and refused with its reason.</summary>
    const string AllowedExtractors = "youtube,youtube:tab,twitch:vod,twitch:clips";
    const string ProgressPrefix = "CLIPPER-PROGRESS ";

    public bool Ready => File.Exists(ytDlp()) && File.Exists(deno());

    IEnumerable<string> Common() =>
    [
        // S9: «--no-cache-dir», so nothing grows in the user's profile outside Clipper's data.
        "--ignore-config", "--no-cache-dir", "--no-cookies", "--no-cookies-from-browser", "--no-playlist", "--no-warnings", "--color", "never",
        // Only the pinned Deno runs JavaScript, with the challenge scripts bundled in yt-dlp.exe: nothing
        // else is fetched or run.
        "--no-js-runtimes", "--js-runtimes", "deno:" + deno(), "--no-remote-components", "--ffmpeg-location", ffmpegFolder(),
        "--use-extractors", AllowedExtractors,
    ];

    public async Task<LinkInfo> CheckAsync(string url, CancellationToken cancellation)
    {
        var site = LinkRules.Parse(url).Site;
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(CheckTimeout);
        var (code, output, errors) = await RunAsync([.. Common(), "--dump-single-json", "--", url], null, limit.Token, cancellation).ConfigureAwait(false);
        if (code != 0) throw Refusal(errors, $"yt-dlp exited with {code} reading {url}", ErrorCodes.LinkCheckFailed);
        JsonObject info;
        try { info = JsonNode.Parse(output)!.AsObject(); }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            throw new ClipperException(ErrorCodes.LinkCheckFailed, $"unreadable yt-dlp answer for {url}", inner: ex);
        }
        if ((string?)info["_type"] is "playlist" or "multi_video") throw new ClipperException(ErrorCodes.LinkPlaylist, url);
        if (info["is_live"]?.GetValue<bool>() == true || (string?)info["live_status"] is "is_live" or "is_upcoming" or "post_live")
            throw new ClipperException(ErrorCodes.LinkLive, url);
        if (info["has_drm"] is JsonValue drm && drm.TryGetValue<bool>(out var protectedVideo) && protectedVideo)
            throw new ClipperException(ErrorCodes.LinkProtected, url);
        var extractor = (string?)info["extractor_key"];
        if (extractor is null || !Extractors.Contains(extractor))
            throw new ClipperException(ErrorCodes.LinkUnsupportedSite, $"{url}: extractor {extractor}");
        long? duration = info["duration"] is JsonValue d && d.TryGetValue<double>(out var seconds) ? (long)(seconds * 1000) : null;
        return new LinkInfo(url, site, (string?)info["title"], (string?)info["uploader"] ?? (string?)info["channel"], duration,
            AudioEstimate(info, duration));
    }

    public async Task<string> DownloadAudioAsync(string url, string folder, Action<double>? progress, CancellationToken cancellation)
    {
        Directory.CreateDirectory(folder);
        var template = Path.Combine(folder, "download.%(ext)s");
        var (code, _, errors) = await RunAsync(
        [
            .. Common(), "--format", "bestaudio/best", "--output", template, "--no-part", "--no-mtime", "--newline",
            "--progress-template", "download:" + ProgressPrefix + "%(progress.downloaded_bytes)s %(progress.total_bytes)s %(progress.total_bytes_estimate)s",
            "--", url,
        ], line =>
        {
            if (!line.StartsWith(ProgressPrefix, StringComparison.Ordinal)) return false;
            var parts = line[ProgressPrefix.Length..].Split(' ');
            if (parts.Length == 3 && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var done))
            {
                var total = double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var t) && t > 0 ? t
                    : double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var e) ? e : 0;
                if (total > 0) progress?.Invoke(Math.Clamp(done / total, 0, 1));
            }
            return true;
        }, cancellation, cancellation).ConfigureAwait(false);
        if (code != 0) throw Refusal(errors, $"yt-dlp exited with {code} downloading {url}", ErrorCodes.LinkDownloadFailed);
        var file = Directory.EnumerateFiles(folder, "download.*").FirstOrDefault()
            ?? throw new ClipperException(ErrorCodes.LinkDownloadFailed, $"yt-dlp wrote no file for {url}");
        return file;
    }

    /// <summary>D77: the signed update of <see cref="YtDlpUpdater"/>. It waits for a moment when no
    /// yt-dlp runs, since a running yt-dlp.exe cannot be replaced; then it is simply tried later.</summary>
    public async Task<bool?> UpdateAsync(CancellationToken cancellation)
    {
        if (Interlocked.Read(ref _running) > 0) return null;
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(UpdateTimeout);
        try
        {
            return await updater.UpdateAsync(limit.Token).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException
                                       || (ex is OperationCanceledException && !cancellation.IsCancellationRequested))
        {
            throw new ClipperException(ErrorCodes.LinkDownloadFailed, "yt-dlp update: " + ex.Message, inner: ex);
        }
    }

    /// <summary>The size of the best audio-only format, from its size or its bit rate.</summary>
    static long? AudioEstimate(JsonObject info, long? durationMs)
    {
        if (info["formats"] is not JsonArray formats) return null;
        var best = formats.OfType<JsonObject>()
            .Where(f => (string?)f["vcodec"] == "none" && (string?)f["acodec"] is { } a && a != "none")
            .OrderByDescending(f => Number(f["abr"]) ?? 0).FirstOrDefault();
        if (best is null) return null;
        if (Number(best["filesize"]) is { } size) return (long)size;
        if (Number(best["filesize_approx"]) is { } approx) return (long)approx;
        if (Number(best["abr"]) is { } kbps && durationMs is { } ms) return (long)(kbps * 1000 / 8 * ms / 1000);
        return null;
    }

    static double? Number(JsonNode? node) => node is JsonValue v && v.TryGetValue<double>(out var d) ? d : null;

    /// <summary>yt-dlp's error text, as the typed reason a link is refused.</summary>
    static ClipperException Refusal(string errors, string what, string otherwise)
    {
        var text = errors.ToLowerInvariant();
        var detail = $"{what}: {errors.Trim()}";
        if (text.Contains("drm")) return new ClipperException(ErrorCodes.LinkProtected, detail);
        if (text.Contains("is live") || text.Contains("live event") || text.Contains("premieres in") || text.Contains("is_live"))
            return new ClipperException(ErrorCodes.LinkLive, detail);
        if (text.Contains("private video") || text.Contains("sign in") || text.Contains("members-only") || text.Contains("video unavailable")
            || text.Contains("not available") || text.Contains("has been removed") || text.Contains("http error 404")
            || text.Contains("does not exist") || text.Contains("subscriber"))
            return new ClipperException(ErrorCodes.LinkUnavailable, detail);
        if (text.Contains("no space left") || text.Contains("not enough space")) return new ClipperException(ErrorCodes.SourceDiskFull, detail);
        if (text.Contains("unsupported url") || text.Contains("no suitable extractor")) return new ClipperException(ErrorCodes.LinkUnsupportedSite, detail);
        return new ClipperException(otherwise, detail);
    }

    async Task<(int Code, string Output, string Errors)> RunAsync(IEnumerable<string> arguments, Func<string, bool>? onLine, CancellationToken limit,
        CancellationToken cancellation)
    {
        var start = new ProcessStartInfo(ytDlp())
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = Path.GetDirectoryName(ytDlp())!,
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        // No user configuration reaches it («--ignore-config»); the user's proxy settings still apply.
        start.Environment["PYTHONIOENCODING"] = "utf-8";
        Interlocked.Increment(ref _running);
        try
        {
            return await RunProcessAsync(start, onLine, limit, cancellation).ConfigureAwait(false);
        }
        finally
        {
            Interlocked.Decrement(ref _running);
        }
    }

    static async Task<(int Code, string Output, string Errors)> RunProcessAsync(ProcessStartInfo start, Func<string, bool>? onLine,
        CancellationToken limit, CancellationToken cancellation)
    {
        using var process = Process.Start(start) ?? throw new ClipperException(ErrorCodes.LinkCheckFailed, "yt-dlp did not start");
        ChildProcessJob.Assign(process);
        using var kill = limit.Register(() => FfmpegMediaTools.Kill(process));
        var output = new StringBuilder();
        var errors = new StringBuilder();
        var stdout = Task.Run(async () =>
        {
            string? line;
            while ((line = await process.StandardOutput.ReadLineAsync().ConfigureAwait(false)) is not null)
                if (onLine?.Invoke(line) != true) output.AppendLine(line);
        }, CancellationToken.None);
        var stderr = Task.Run(async () =>
        {
            string? line;
            while ((line = await process.StandardError.ReadLineAsync().ConfigureAwait(false)) is not null)
                if (errors.Length < 8000) errors.AppendLine(line);
        }, CancellationToken.None);
        try
        {
            await process.WaitForExitAsync(limit).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            throw new ClipperException(ErrorCodes.LinkCheckFailed, "yt-dlp took too long");
        }
        await Task.WhenAll(stdout, stderr).ConfigureAwait(false);
        return (process.ExitCode, output.ToString(), errors.ToString());
    }
}
