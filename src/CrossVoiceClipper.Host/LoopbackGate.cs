using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace CrossVoiceClipper.Host;

/// <summary>Where a loopback Host listens, its per-start key (the cookie's value) and the secret with which a launcher asks it for
/// launch addresses.</summary>
public sealed record LoopbackEndpoint(Uri Address, string Key, string Launcher);

/// <summary>L1 (D140, D145), with L2's launch codes (D148 point 3): the protections of the loopback transport, which a browser on
/// the same PC uses (the web client). The named pipe needs none of this: Windows lets only the current user open it.
/// <list type="bullet">
/// <item>The Host listens on 127.0.0.1 only, on a port the system picks at each start.</item>
/// <item>A key of 32 random bytes is made at each start; it is the value of an <c>HttpOnly</c>, <c>SameSite=Strict</c> cookie named
/// after the port, which every request needs. A client that is not a browser sends the same cookie.</item>
/// <item>A browser gets the cookie from a launch address, <c>/launch?code=…</c>: a code of 32 random bytes that works once, for 60 s,
/// and sends the browser on to «/», so the address is worthless once used or copied. The Host prints one at start; a launcher asks
/// for more on <c>/control/launch</c> with the launcher secret it read from the data folder's note, which a browser cannot read.</item>
/// <item>Only the <c>Host</c> header «127.0.0.1:&lt;port&gt;» is accepted, which stops DNS rebinding.</item>
/// <item>A request that carries an <c>Origin</c> must come from «http://127.0.0.1:&lt;port&gt;». One that carries
/// <c>Sec-Fetch-Site</c> must be «same-origin» or «none» (the user's own navigation), which also refuses the image and audio
/// requests of a page on another port of 127.0.0.1. <c>/control/</c> refuses any request a browser makes.</item>
/// <item>No CORS headers are ever sent, and frames, sniffing and referrers are refused.</item>
/// </list>
/// A refusal is a bare 401 or 403, with no body; since S11.1 a refused launch address or a refused «/» that the user navigated to
/// gets <see cref="LaunchPage"/> with the same status (113 B).</summary>
public sealed class LoopbackGate(TimeProvider time)
{
    /// <summary>How long a launch code works (D148 point 3).</summary>
    public static readonly TimeSpan LaunchLife = TimeSpan.FromSeconds(60);

    readonly ConcurrentDictionary<string, DateTimeOffset> _codes = new(StringComparer.Ordinal);

    public LoopbackGate() : this(TimeProvider.System) { }

    /// <summary>The per-start key, URL-safe base64: the cookie's value.</summary>
    public string Key { get; } = Secret();

    /// <summary>The per-start launcher secret, kept in the data folder's note for launchers.</summary>
    public string Launcher { get; } = Secret();

    /// <summary>S11.2 (D182): asked by the desktop app on its start through <c>/control/handover</c>; true when the Host has no tab
    /// open and agrees to stop so the desktop app can take the data folder and its work. Set by the Host once it has started.</summary>
    public Func<bool>? HandOver { get; set; }

    static string Secret() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>A new one-time launch address on <paramref name="address"/>.</summary>
    public Uri NewLaunch(Uri address)
    {
        var now = time.GetUtcNow();
        foreach (var (old, expires) in _codes)
            if (expires <= now) _codes.TryRemove(old, out _);
        var code = Secret();
        _codes[code] = now + LaunchLife;
        return new Uri(address, "launch?code=" + Uri.EscapeDataString(code));
    }

    /// <summary>Whether a launch address was given and is still waiting for its browser (the Host does not stop by itself
    /// meanwhile).</summary>
    public bool LaunchPending
    {
        get
        {
            var now = time.GetUtcNow();
            return _codes.Values.Any(expires => expires > now);
        }
    }

    bool TakeCode(string? code)
    {
        if (string.IsNullOrEmpty(code) || !_codes.TryRemove(code, out var expires)) return false;
        return expires > time.GetUtcNow();
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var port = context.Connection.LocalPort;
        var self = "127.0.0.1:" + port.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        if (!string.Equals(context.Request.Host.Value, self, StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        if (context.Request.Headers.Origin.Count > 0 && !string.Equals(context.Request.Headers.Origin.ToString(), "http://" + self, StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        // Review of L1: a page served on another port of 127.0.0.1 is «same-site», so its image or audio requests carry the
        // cookie and no Origin. A browser says where a request comes from in Sec-Fetch-Site: only this origin, or the user's
        // own navigation («none», as the launch address opens), is let through.
        if (context.Request.Headers.TryGetValue("Sec-Fetch-Site", out var site) && site.ToString() is not ("same-origin" or "none"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        if (context.Request.Path.StartsWithSegments("/control", StringComparison.Ordinal))
        {
            await ControlAsync(context, self);
            return;
        }
        var cookie = ApiInfo.LoopbackCookie(port);
        if (context.Request.Path.Equals("/launch", StringComparison.Ordinal))
        {
            headers.CacheControl = "no-store";
            if (!TakeCode(context.Request.Query["code"].ToString()))
            {
                // S11.1 (113 B): a used or expired address says why and how to open a new tab; it is still refused.
                if (LaunchPage.IsNavigation(context.Request)) await LaunchPage.WriteAsync(context, StatusCodes.Status403Forbidden);
                else context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
            context.Response.Cookies.Append(cookie, Key, new CookieOptions
            {
                HttpOnly = true, SameSite = SameSiteMode.Strict, Path = "/", IsEssential = true, Secure = false,
            });
            context.Response.StatusCode = StatusCodes.Status303SeeOther;
            headers.Location = "/";
            return;
        }
        if (!context.Request.Cookies.TryGetValue(cookie, out var value) || !Matches(value, Key))
        {
            // S11.1 (113 B): the web client's address opened without the cookie (another browser, an old bookmark) gets the same page.
            if (context.Request.Path.Equals("/", StringComparison.Ordinal) && LaunchPage.IsNavigation(context.Request))
                await LaunchPage.WriteAsync(context, StatusCodes.Status401Unauthorized);
            else context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }
        await next(context);
    }

    /// <summary>L2: a launcher's requests. Only a client that read the note has the secret, and nothing a browser sends (an
    /// Origin, a Sec-Fetch header) is accepted here.</summary>
    async Task ControlAsync(HttpContext context, string self)
    {
        var request = context.Request;
        context.Response.Headers.CacheControl = "no-store";
        var browser = request.Headers.Origin.Count > 0 || request.Headers.Keys.Any(k => k.StartsWith("Sec-Fetch-", StringComparison.OrdinalIgnoreCase));
        if (browser || !request.Headers.TryGetValue(ClipperInstance.LauncherHeader, out var secret) || !Matches(secret.ToString(), Launcher))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        if (request.Path.Equals("/control/status", StringComparison.Ordinal) && HttpMethods.IsGet(request.Method))
        {
            context.Response.StatusCode = StatusCodes.Status204NoContent;
            return;
        }
        if (request.Path.Equals("/control/handover", StringComparison.Ordinal) && HttpMethods.IsPost(request.Method))
        {
            // 202: it stops now; 409: a tab is open (or about to open), so the browser keeps Clipper (122 A).
            context.Response.StatusCode = HandOver?.Invoke() == true ? StatusCodes.Status202Accepted : StatusCodes.Status409Conflict;
            return;
        }
        if (request.Path.Equals("/control/launch", StringComparison.Ordinal) && HttpMethods.IsPost(request.Method))
        {
            var launch = NewLaunch(new Uri("http://" + self + "/"));
            await context.Response.WriteAsJsonAsync(new LaunchDto(launch.AbsoluteUri), HostClient.Json);
            return;
        }
        context.Response.StatusCode = StatusCodes.Status404NotFound;
    }

    static bool Matches(string? candidate, string expected) =>
        candidate is not null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(candidate), Encoding.UTF8.GetBytes(expected));

    /// <summary>The address and secrets of a started loopback Host; null for a Host on the named pipe.</summary>
    public static LoopbackEndpoint? Endpoint(WebApplication app)
    {
        var gate = app.Services.GetService<LoopbackGate>();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()?.Addresses.FirstOrDefault();
        if (gate is null || address is null) return null;
        // Kestrel reports the port it was given, «http://127.0.0.1:41234».
        return new LoopbackEndpoint(new Uri(address.EndsWith('/') ? address : address + "/"), gate.Key, gate.Launcher);
    }
}
