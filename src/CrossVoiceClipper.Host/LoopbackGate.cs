using System.Security.Cryptography;
using System.Text;
using CrossVoiceClipper.Engine.Contracts;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace CrossVoiceClipper.Host;

/// <summary>Where a loopback Host listens and the launch address that hands its key to a browser once.</summary>
public sealed record LoopbackEndpoint(Uri Address, string Key)
{
    public Uri Launch => new(Address, "launch?key=" + Uri.EscapeDataString(Key));
}

/// <summary>L1 (D140, D145): the protections of the loopback transport, which a browser on the same PC uses (the web client,
/// L2). The named pipe needs none of this: Windows lets only the current user open it.
/// <list type="bullet">
/// <item>The Host listens on 127.0.0.1 only, on a port the system picks at each start.</item>
/// <item>A key of 32 random bytes is made at each start. It is given once, in the launch address the Host writes on its
/// output; <c>/launch?key=…</c> answers with an <c>HttpOnly</c>, <c>SameSite=Strict</c> cookie named after the port and
/// sends the browser on, so the key leaves the address bar. Every other request needs that cookie; a client that is not a
/// browser sends the same cookie.</item>
/// <item>Only the <c>Host</c> header «127.0.0.1:&lt;port&gt;» is accepted, which stops DNS rebinding.</item>
/// <item>A request that carries an <c>Origin</c> must come from «http://127.0.0.1:&lt;port&gt;». Browsers send it on every
/// change and on a cross-origin event stream. One that carries <c>Sec-Fetch-Site</c> must be «same-origin» or «none» (the
/// user's own navigation), which also refuses the image and audio requests of a page on another port of 127.0.0.1.</item>
/// <item>No CORS headers are ever sent, and frames, sniffing and referrers are refused.</item>
/// </list>
/// A refusal is a bare 401 or 403, with no body.</summary>
public sealed class LoopbackGate
{
    public LoopbackGate() => Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>The per-start key, URL-safe base64.</summary>
    public string Key { get; }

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
        var cookie = ApiInfo.LoopbackCookie(port);
        if (context.Request.Path.Equals("/launch", StringComparison.Ordinal))
        {
            headers.CacheControl = "no-store";
            if (!Matches(context.Request.Query["key"].ToString()))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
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
        if (!context.Request.Cookies.TryGetValue(cookie, out var value) || !Matches(value))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }
        await next(context);
    }

    bool Matches(string? candidate) =>
        candidate is not null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(candidate), Encoding.UTF8.GetBytes(Key));

    /// <summary>The address and key of a started loopback Host; null for a Host on the named pipe.</summary>
    public static LoopbackEndpoint? Endpoint(WebApplication app)
    {
        var gate = app.Services.GetService<LoopbackGate>();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()?.Addresses.FirstOrDefault();
        if (gate is null || address is null) return null;
        // Kestrel reports the port it was given, «http://127.0.0.1:41234».
        return new LoopbackEndpoint(new Uri(address.EndsWith('/') ? address : address + "/"), gate.Key);
    }
}
