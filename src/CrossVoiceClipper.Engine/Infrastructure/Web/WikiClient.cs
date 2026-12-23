using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Infrastructure.Web;

/// <summary>How a request to a wiki ended: read; refused by the wiki (402, 403, 429 or its API's own refusal); no such wiki or page; not answered well or in time; too
/// large; or never sent, because it pointed to the PC or its network, left the site or was not https.</summary>
internal enum WikiOutcome { Read, Refused, Missing, Failed, Timeout, TooLarge, Local, OffSite, NotHttps, NotText }

internal sealed record WikiReply<T>(WikiOutcome Outcome, T? Value = default, int? Status = null, double Seconds = 0);

/// <summary>D283: a page read as text: its title and words; what a wiki's API says of itself.</summary>
internal sealed record WebText(string Title, string Text, string Raw = "");

internal sealed record WikiInfo(string? Licence, string? LicenceAddress);

/// <summary>M6.2 (D272; Technical Architecture §40): Clipper's only way to a wiki, with the release check's safeguards (§16) and the wikis' own rules (reports/M6.2-AUDIT-20261222.md §2).
/// `GET` and https only; no cookies, credentials or anything of the PC; a user agent that names the program and its public page; 10 s and 2 MB; gzip; a redirect only inside the
/// same site; never an address on the PC or its local network, checked when the connection is made, so a name cannot be pointed there afterwards. One request at a time, and five
/// seconds before the next one after a slow answer, as Wikimedia asks. Nothing is retried: a refusal is the wiki's answer. No proxy: the check of where it connects needs the
/// wiki's own address.</summary>
internal sealed partial class WikiClient : IDisposable
{
    public static readonly string UserAgent = $"CrossVoiceClipper/{Application.ClipperEngine.ClipperVersion} (https://github.com/CrossVoice/CrossVoiceClipper)";
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    public const int MaxBytes = 2 * 1024 * 1024;
    const int MaxRedirects = 3;
    /// <summary>Results of a search.</summary>
    public const int Hits = 10;
    static readonly TimeSpan Slow = TimeSpan.FromSeconds(1), AfterSlow = TimeSpan.FromSeconds(5);

    readonly HttpClient _http;
    readonly bool _loopback;
    readonly TimeSpan _timeout;
    readonly SemaphoreSlim _one = new(1, 1);
    long _nextAt;

    /// <param name="loopback">Tests only: the fake wiki on this PC, over http, may be read.</param>
    /// <param name="timeout">Tests only: a shorter wait than <see cref="Timeout"/>.</param>
    public WikiClient(bool loopback = false, TimeSpan? timeout = null)
    {
        _loopback = loopback;
        _timeout = timeout ?? Timeout;
        _http = new HttpClient(new SocketsHttpHandler
        {
            UseCookies = false, Credentials = null, PreAuthenticate = false, UseProxy = false, AllowAutoRedirect = false, MaxConnectionsPerServer = 1,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate, ConnectTimeout = _timeout, PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            ConnectCallback = ConnectAsync,
        }, disposeHandler: true) { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
    }

    public void Dispose()
    {
        _http.Dispose();
        _one.Dispose();
    }

    sealed class LocalAddressException() : IOException("the address is on this PC or its local network");

    /// <summary>Connects only to an address on the internet, whatever the name said.</summary>
    async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellation)
    {
        var host = context.DnsEndPoint.Host;
        var addresses = IPAddress.TryParse(host, out var literal) ? [literal] : await Dns.GetHostAddressesAsync(host, cancellation).ConfigureAwait(false);
        var allowed = addresses.Where(a => !WikiAddresses.IsLocal(a) || _loopback && IPAddress.IsLoopback(a)).ToList();
        if (allowed.Count == 0) throw new LocalAddressException();
        // Each allowed address in turn: a PC whose IPv6 does not work still reaches the wiki over IPv4.
        for (var i = 0; ; i++)
        {
            var socket = new Socket(allowed[i].AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(allowed[i], context.DnsEndPoint.Port, cancellation).ConfigureAwait(false);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (SocketException) when (i + 1 < allowed.Count && !cancellation.IsCancellationRequested) { socket.Dispose(); }
            catch
            {
                socket.Dispose();
                throw;
            }
        }
    }

    // ------------------------------------------------------------------ what Clipper asks

    /// <summary>A search: the titles of the pages it finds, with a few of their words.</summary>
    public async Task<WikiReply<IReadOnlyList<WikiHit>>> SearchAsync(WikiSite site, string words, CancellationToken cancellation)
    {
        var (outcome, json, status, seconds, _) = await GetAsync(site, new()
        {
            ["action"] = "query", ["list"] = "search", ["srsearch"] = words, ["srlimit"] = Hits.ToString(CultureInfo.InvariantCulture), ["srprop"] = "snippet",
            ["format"] = "json", ["formatversion"] = "2",
        }, cancellation).ConfigureAwait(false);
        if (outcome != WikiOutcome.Read) return new(outcome, null, status, seconds);
        try
        {
            using var document = JsonDocument.Parse(json!);
            if (Refusal(document.RootElement) is { } refused) return new(refused, null, status, seconds);
            var hits = new List<WikiHit>();
            if (document.RootElement.TryGetProperty("query", out var query) && query.TryGetProperty("search", out var search) && search.ValueKind == JsonValueKind.Array)
                foreach (var hit in search.EnumerateArray())
                    if (hit.TryGetProperty("title", out var title) && title.GetString() is { Length: > 0 } t)
                        hits.Add(new WikiHit(t, hit.TryGetProperty("snippet", out var snippet) ? Snippet(snippet.GetString() ?? "") : ""));
            return new(WikiOutcome.Read, hits.Take(Hits).ToList(), status, seconds);
        }
        catch (Exception ex) when (Unreadable(ex)) { return new(WikiOutcome.Failed, null, status, seconds); }
    }

    /// <summary>An answer that is JSON of another shape than MediaWiki's.</summary>
    static bool Unreadable(Exception ex) => ex is JsonException or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException or FormatException;

    /// <summary>A page's source text and the wiki's licence, in one request.</summary>
    public async Task<WikiReply<WikiPage>> PageAsync(WikiSite site, string title, CancellationToken cancellation)
    {
        var (outcome, json, status, seconds, _) = await GetAsync(site, new()
        {
            ["action"] = "query", ["prop"] = "revisions", ["rvprop"] = "content", ["rvslots"] = "main", ["titles"] = title, ["redirects"] = "1",
            ["meta"] = "siteinfo", ["siprop"] = "rightsinfo", ["format"] = "json", ["formatversion"] = "2",
        }, cancellation).ConfigureAwait(false);
        if (outcome != WikiOutcome.Read) return new(outcome, null, status, seconds);
        try
        {
            using var document = JsonDocument.Parse(json!);
            var root = document.RootElement;
            if (Refusal(root) is { } refused) return new(refused, null, status, seconds);
            if (!root.TryGetProperty("query", out var query) || !query.TryGetProperty("pages", out var pages) || pages.ValueKind != JsonValueKind.Array || pages.GetArrayLength() == 0)
                return new(WikiOutcome.Missing, null, status, seconds);
            var page = pages[0];
            if (page.TryGetProperty("missing", out _) || page.TryGetProperty("invalid", out _) || !page.TryGetProperty("revisions", out var revisions) || revisions.GetArrayLength() == 0)
                return new(WikiOutcome.Missing, null, status, seconds);
            var content = revisions[0].TryGetProperty("slots", out var slots) && slots.TryGetProperty("main", out var main) && main.TryGetProperty("content", out var c) ? c.GetString() : null;
            if (content is null) return new(WikiOutcome.Missing, null, status, seconds);
            string? licence = null, address = null;
            if (query.TryGetProperty("rightsinfo", out var rights))
            {
                licence = rights.TryGetProperty("text", out var text) ? text.GetString() : null;
                address = rights.TryGetProperty("url", out var url) && Uri.TryCreate(url.GetString(), UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps ? u.AbsoluteUri : null;
            }
            return new(WikiOutcome.Read, new WikiPage(page.TryGetProperty("title", out var t) ? t.GetString() ?? title : title, content, licence, address), status, seconds);
        }
        catch (Exception ex) when (Unreadable(ex)) { return new(WikiOutcome.Failed, null, status, seconds); }
    }

    /// <summary>MediaWiki says «no» in the answer too: too many requests, or reading not allowed.</summary>
    static WikiOutcome? Refusal(JsonElement root) =>
        root.TryGetProperty("error", out var error) && error.TryGetProperty("code", out var code)
            ? code.GetString() is "ratelimited" or "readapidenied" or "permissiondenied" or "blocked" or "autoblocked" or "mwoauth-invalid-authorization" ? WikiOutcome.Refused : WikiOutcome.Failed
            : null;

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Tag();

    static string Snippet(string html) => WebUtility.HtmlDecode(Tag().Replace(html, "")).Replace('\n', ' ').Trim();

    // ------------------------------------------------------------------ D283: beyond a wiki's search and page

    /// <summary>JSON from an API that is not a wiki's: Wikidata's, Steam's store.</summary>
    public async Task<WikiReply<byte[]>> JsonAsync(Uri address, CancellationToken cancellation)
    {
        var (outcome, body, status, seconds, _) = await GetAsync(address, "application/json", cancellation).ConfigureAwait(false);
        return new(outcome, outcome == WikiOutcome.Read ? body : null, status, seconds);
    }

    /// <summary>A site's `robots.txt` (RFC 9309): read when there; none (a 4xx) lets every path; not answered (a 5xx, no answer) lets none.</summary>
    public async Task<(Robots Rules, int? Status, double Seconds)> RobotsAsync(Uri site, CancellationToken cancellation)
    {
        var (outcome, body, status, seconds, _) = await GetAsync(new Uri(site, "/robots.txt"), "text/plain", cancellation).ConfigureAwait(false);
        if (outcome == WikiOutcome.Read) return (Robots.Parse(Encoding.UTF8.GetString(body!, 0, Math.Min(body!.Length, Robots.MaxBytes))), status, seconds);
        return (status is >= 400 and < 500 ? Robots.None : Robots.Unreachable, status, seconds);
    }

    /// <summary>A page as text: HTML, XHTML or plain text only, decoded by its charset; a page that asks to prove a person reads it is a refusal.</summary>
    public async Task<WikiReply<WebText>> TextAsync(Uri address, CancellationToken cancellation)
    {
        var (outcome, body, status, seconds, type) = await GetAsync(address, PageTypes, cancellation).ConfigureAwait(false);
        if (outcome != WikiOutcome.Read) return new(outcome, null, status, seconds);
        var raw = EncodingOf(type, body!).GetString(body!);
        if (Challenge().IsMatch(raw)) return new(WikiOutcome.Refused, null, status, seconds);
        if (raw.TrimStart().StartsWith('<') || raw.Contains("<html", StringComparison.OrdinalIgnoreCase))
        {
            var (title, text) = WebSources.Text(raw);
            return new(WikiOutcome.Read, new WebText(title, text, raw), status, seconds);
        }
        return new(WikiOutcome.Read, new WebText("", raw.Trim(), raw), status, seconds);
    }

    /// <summary>A check that a person reads: Cloudflare's «Just a moment…», Anubis's proof of work.</summary>
    [GeneratedRegex(@"<title>\s*Just a moment\.\.\.\s*</title>|_cf_chl_opt|Making sure you(?:&#39;|')re not a bot|anubis_version", RegexOptions.IgnoreCase)]
    private static partial Regex Challenge();

    /// <summary>Whether an address is a MediaWiki's API, and its licence: one `meta=siteinfo`.</summary>
    public async Task<WikiReply<WikiInfo>> SiteInfoAsync(Uri api, CancellationToken cancellation)
    {
        var (outcome, json, status, seconds, _) = await GetAsync(new Uri(api + "?" + Query(new()
        {
            ["action"] = "query", ["meta"] = "siteinfo", ["siprop"] = "general|rightsinfo", ["format"] = "json", ["formatversion"] = "2",
        })), "application/json", cancellation).ConfigureAwait(false);
        if (outcome != WikiOutcome.Read) return new(outcome, null, status, seconds);
        try
        {
            using var document = JsonDocument.Parse(json!);
            var root = document.RootElement;
            if (Refusal(root) is { } refused) return new(refused, null, status, seconds);
            if (!root.TryGetProperty("query", out var query) || !query.TryGetProperty("general", out var general)
                || !(general.TryGetProperty("generator", out var generator) && generator.GetString()?.StartsWith("MediaWiki", StringComparison.Ordinal) == true))
                return new(WikiOutcome.Missing, null, status, seconds);
            string? licence = null, address = null;
            if (query.TryGetProperty("rightsinfo", out var rights))
            {
                licence = rights.TryGetProperty("text", out var text) ? text.GetString() : null;
                address = rights.TryGetProperty("url", out var url) && Uri.TryCreate(url.GetString(), UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps ? u.AbsoluteUri : null;
            }
            return new(WikiOutcome.Read, new WikiInfo(licence, address), status, seconds);
        }
        catch (Exception ex) when (Unreadable(ex)) { return new(WikiOutcome.Missing, null, status, seconds); }
    }

    // ------------------------------------------------------------------ the request itself

    Task<(WikiOutcome Outcome, byte[]? Json, int? Status, double Seconds, string? Type)> GetAsync(WikiSite site, Dictionary<string, string> query, CancellationToken cancellation) =>
        GetAsync(new Uri(site.Api + "?" + Query(query)), "application/json", cancellation);

    /// <summary>What a page may be: HTML, XHTML or plain text; anything else is refused before its body is read.</summary>
    const string PageTypes = "text/html, application/xhtml+xml, text/plain;q=0.8";

    static WikiClient() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    /// <summary>A page's charset: its header's, else its own «meta», else UTF-8.</summary>
    static Encoding EncodingOf(string? type, byte[] body)
    {
        string? name = null;
        if (type is not null && System.Net.Http.Headers.MediaTypeHeaderValue.TryParse(type, out var media)) name = media.CharSet?.Trim('"');
        if (string.IsNullOrEmpty(name) && MetaCharset().Match(Encoding.ASCII.GetString(body, 0, Math.Min(body.Length, 4096))) is { Success: true } meta) name = meta.Groups[1].Value;
        try { return string.IsNullOrEmpty(name) ? Encoding.UTF8 : Encoding.GetEncoding(name); }
        catch (ArgumentException) { return Encoding.UTF8; }
    }

    [GeneratedRegex(@"<meta[^>]+charset\s*=\s*[""']?([A-Za-z0-9_\-]+)", RegexOptions.IgnoreCase)]
    private static partial Regex MetaCharset();

    static string Query(Dictionary<string, string> query) => string.Join('&', query.Select(q => q.Key + "=" + Uri.EscapeDataString(q.Value)));

    async Task<(WikiOutcome Outcome, byte[]? Body, int? Status, double Seconds, string? Type)> GetAsync(Uri address, string accept, CancellationToken cancellation)
    {
        await _one.WaitAsync(cancellation).ConfigureAwait(false);
        var watch = new Stopwatch();
        try
        {
            if (Interlocked.Read(ref _nextAt) - Environment.TickCount64 is var wait and > 0) await Task.Delay(TimeSpan.FromMilliseconds(wait), cancellation).ConfigureAwait(false);
            watch.Start();
            var (outcome, body, status, type) = await SendAsync(address, accept, cancellation).ConfigureAwait(false);
            if (watch.Elapsed > Slow) Interlocked.Exchange(ref _nextAt, Environment.TickCount64 + (long)AfterSlow.TotalMilliseconds);
            return (outcome, body, status, watch.Elapsed.TotalSeconds, type);
        }
        finally { _one.Release(); }
    }

    bool Plain(Uri address) => _loopback && address.Scheme == Uri.UriSchemeHttp && (IPAddress.TryParse(address.Host, out var ip) && IPAddress.IsLoopback(ip) || address.Host == "localhost");

    async Task<(WikiOutcome, byte[]?, int?, string?)> SendAsync(Uri address, string accept, CancellationToken cancellation)
    {
        var origin = address;
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        bound.CancelAfter(_timeout);
        try
        {
            for (var redirects = 0; ; redirects++)
            {
                if (address.Scheme != Uri.UriSchemeHttps && !Plain(address)) return (WikiOutcome.NotHttps, null, null, null);
                using var request = new HttpRequestMessage(HttpMethod.Get, address);
                request.Headers.UserAgent.ParseAdd(UserAgent);
                request.Headers.Accept.ParseAdd(accept);
                request.Headers.AcceptEncoding.ParseAdd("gzip");
                using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, bound.Token).ConfigureAwait(false);
                var status = (int)response.StatusCode;
                if (status is 301 or 302 or 303 or 307 or 308)
                {
                    // Only inside the same site, and never to http.
                    if (redirects == MaxRedirects || response.Headers.Location is not { } location) return (WikiOutcome.Failed, null, status, null);
                    var next = location.IsAbsoluteUri ? location : new Uri(address, location);
                    if (!string.Equals(next.Authority, origin.Authority, StringComparison.OrdinalIgnoreCase) || next.Scheme != origin.Scheme) return (WikiOutcome.OffSite, null, status, null);
                    address = next;
                    continue;
                }
                // A challenge to prove a person reads (Cloudflare's) is a site's no to a program, whatever its status.
                if (status is 402 or 403 or 429 || response.Headers.TryGetValues("cf-mitigated", out _)) return (WikiOutcome.Refused, null, status, null);
                if (status is 401 or 404 or 410) return (WikiOutcome.Missing, null, status, null);
                if (status != 200) return (WikiOutcome.Failed, null, status, null);
                if (response.Content.Headers.ContentLength is > MaxBytes) return (WikiOutcome.TooLarge, null, status, null);
                // A page is HTML, XHTML or plain text: a file of another kind is not read at all.
                var type = response.Content.Headers.ContentType;
                if (accept == PageTypes && type?.MediaType is { } media && media is not ("text/html" or "application/xhtml+xml" or "text/plain")) return (WikiOutcome.NotText, null, status, null);
                await using var stream = await response.Content.ReadAsStreamAsync(bound.Token).ConfigureAwait(false);
                var buffer = new byte[MaxBytes + 1];
                int read = 0, n;
                // Counted after decompression: a small answer cannot become a large one.
                while (read < buffer.Length && (n = await stream.ReadAsync(buffer.AsMemory(read), bound.Token).ConfigureAwait(false)) > 0) read += n;
                return read > MaxBytes ? (WikiOutcome.TooLarge, null, status, null) : (WikiOutcome.Read, buffer[..read], status, type?.ToString());
            }
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested) { return (WikiOutcome.Timeout, null, null, null); }
        catch (HttpRequestException ex) when (ex.InnerException is LocalAddressException || ex.InnerException?.InnerException is LocalAddressException) { return (WikiOutcome.Local, null, null, null); }
        catch (Exception ex) when (ex is HttpRequestException or IOException or SocketException or InvalidDataException) { return (WikiOutcome.Failed, null, null, null); }
    }
}
