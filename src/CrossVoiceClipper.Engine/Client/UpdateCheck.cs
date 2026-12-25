using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CrossVoiceClipper.Engine.Client;

/// <summary>S10 (D41, D136, D138 points 11–12): once per start, a few seconds after the window opens, Clipper reads the latest
/// release of its GitHub repository with one anonymous request (no cookies, no credentials, no data of the PC or the user)
/// and, when it names a newer version, the caption shows the notice (103 A). It never downloads or installs anything; every
/// failure is silent for the user and recorded as information.</summary>
public static partial class UpdateCheck
{
    /// <summary>The repository's latest release on GitHub's API (S11.4, D190). GitHub answers only with the latest published
    /// release, never a draft or a pre-release; before the first one it answers 404, recorded as information.</summary>
    public static readonly Uri? RepositoryLatest = new("https://api.github.com/repos/CrossVoice/CrossVoiceClipper/releases/latest");

    /// <summary>A test source of the latest release: an http or https address, or a JSON file with GitHub's fields.</summary>
    public const string OverrideVariable = "CROSSVOICE_CLIPPER_RELEASES_URL";

    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    const int MaxBytes = 256 * 1024;

    public sealed record Result(string Outcome, string? Latest = null, Uri? Page = null, string? Detail = null)
    {
        public bool Newer => Outcome == "Newer";
    }

    /// <summary>Where the latest release is read from, or null when there is nowhere to read it.</summary>
    public static Uri? Source(string? value = null)
    {
        value ??= Environment.GetEnvironmentVariable(OverrideVariable);
        if (!string.IsNullOrWhiteSpace(value))
        {
            if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https") return uri;
            if (uri is { IsFile: true } && File.Exists(uri.LocalPath)) return uri;
            if (File.Exists(value)) return new Uri(Path.GetFullPath(value));
            return null;
        }
        return RepositoryLatest;
    }

    [GeneratedRegex(@"^[vV]?(\d{1,4})\.(\d{1,4})\.(\d{1,4})(?:[-+][0-9A-Za-z.-]{1,64})?$")]
    private static partial Regex VersionPattern();

    /// <summary>The numbers of a version («v0.11.0» or «0.11.0-beta» → 0.11.0), or null when it is not one.</summary>
    public static (int, int, int)? Parse(string? version)
    {
        if (version is null || VersionPattern().Match(version.Trim()) is not { Success: true } m) return null;
        return (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value));
    }

    /// <summary>Higher numbers, or the same ones when the current version is a trial of that release: 1.2.0 is newer than 1.2.0-rc.1.</summary>
    public static bool IsNewer(string latest, string current)
    {
        if (Parse(latest) is not { } l || Parse(current) is not { } c) return false;
        var order = l.CompareTo(c);
        return order > 0 || order == 0 && IsTrial(current) && !IsTrial(latest);
    }

    /// <summary>«1.2.0-rc.1»; what follows a «+» only names the build.</summary>
    static bool IsTrial(string version) => version.Split('+')[0].Contains('-');

    /// <summary>One read of the latest release. Never throws for network or content problems.</summary>
    public static async Task<Result> CheckAsync(string current, Uri source, HttpMessageHandler? handler = null, CancellationToken cancellation = default)
    {
        if (Parse(current) is null) return new("NoCurrentVersion");
        byte[] bytes;
        try
        {
            using var bound = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            bound.CancelAfter(Timeout);
            if (source.IsFile)
            {
                var info = new FileInfo(source.LocalPath);
                if (!info.Exists) return new("Unavailable", Detail: "missing");
                if (info.Length > MaxBytes) return new("TooLarge");
                bytes = await File.ReadAllBytesAsync(source.LocalPath, bound.Token);
            }
            else
            {
                using var client = handler is null
                    ? new HttpClient(new SocketsHttpHandler
                    {
                        UseCookies = false, Credentials = null, PreAuthenticate = false, AllowAutoRedirect = true, MaxAutomaticRedirections = 3,
                        AutomaticDecompression = DecompressionMethods.None, ConnectTimeout = Timeout,
                    }, disposeHandler: true)
                    : new HttpClient(handler, disposeHandler: false);
                client.Timeout = System.Threading.Timeout.InfiniteTimeSpan;
                using var request = new HttpRequestMessage(HttpMethod.Get, source);
                // GitHub's API needs a user agent; it names the check, never the PC.
                request.Headers.UserAgent.ParseAdd("CrossVoiceClipper-UpdateCheck/1");
                request.Headers.Accept.ParseAdd("application/vnd.github+json");
                request.Headers.CacheControl = new() { NoCache = true };
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, bound.Token);
                if (response.StatusCode != HttpStatusCode.OK) return new("HttpStatus", Detail: ((int)response.StatusCode).ToString(System.Globalization.CultureInfo.InvariantCulture));
                if (response.Content.Headers.ContentLength is > MaxBytes) return new("TooLarge");
                await using var stream = await response.Content.ReadAsStreamAsync(bound.Token);
                var buffer = new byte[MaxBytes + 1];
                int read = 0, n;
                while (read < buffer.Length && (n = await stream.ReadAsync(buffer.AsMemory(read), bound.Token)) > 0) read += n;
                if (read > MaxBytes) return new("TooLarge");
                bytes = buffer[..read];
            }
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested) { return new("Timeout"); }
        catch (Exception error) when (error is HttpRequestException or IOException or UnauthorizedAccessException)
        { return new("Unavailable", Detail: error.GetType().Name); }
        return Read(bytes, current);
    }

    /// <summary>What a release's JSON says: GitHub's «tag_name», «html_url», «draft» and «prerelease».</summary>
    public static Result Read(byte[] bytes, string current)
    {
        try
        {
            using var json = JsonDocument.Parse(bytes);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return new("Malformed");
            bool Flag(string name) => root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
            if (Flag("draft") || Flag("prerelease")) return new("NotRelease");
            var tag = root.TryGetProperty("tag_name", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() : null;
            if (Parse(tag) is null) return new("Malformed");
            var latest = tag!.Trim().TrimStart('v', 'V');
            // «Descargar» opens only an https page.
            Uri? page = root.TryGetProperty("html_url", out var h) && h.ValueKind == JsonValueKind.String
                && Uri.TryCreate(h.GetString(), UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps ? u : null;
            return IsNewer(latest, current) ? new("Newer", latest, page) : new("Current", latest);
        }
        catch (JsonException) { return new("Malformed"); }
    }
}
