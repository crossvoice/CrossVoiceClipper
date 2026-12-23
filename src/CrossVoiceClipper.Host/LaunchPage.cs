using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Host;

/// <summary>S11.1 (113 B, D176): the page a browser gets when it opens a launch address that was already used or expired, or the
/// web client's address without the Host's cookie (another browser, an old bookmark). It still refuses (403 or 401): it says why
/// and how to open a new tab from the shortcut on Windows or the menu entry on Linux. Self-contained (inline style and icon), since
/// nothing else the Host serves is reachable without the cookie. Its texts are the catalogs' <c>Launch.*</c> keys, from the web
/// client's generated catalogs embedded in the Host, in the browser's language.</summary>
public static class LaunchPage
{
    static readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, string>> Loaded = new(StringComparer.Ordinal);

    static IReadOnlyDictionary<string, string> Load(string language)
    {
        using var stream = typeof(LaunchPage).Assembly.GetManifestResourceStream($"CrossVoiceClipper.Host.strings.{language}.json")
            ?? throw new InvalidOperationException($"the {language} catalog is not embedded");
        var all = JsonSerializer.Deserialize<Dictionary<string, string>>(stream) ?? [];
        return all.Where(p => p.Key.StartsWith("Launch.", StringComparison.Ordinal)).ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
    }

    /// <summary>I1: the first of the browser's languages, in its order, that Clipper speaks (<see cref="Languages.Resolve"/>); none, English.</summary>
    public static string LanguageOf(string? acceptLanguage) =>
        Languages.Resolve((acceptLanguage ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(tag => tag.Split(';')[0].Trim()));

    /// <summary>Whether a refused request is a page the user navigated to, rather than the web client's calls or a launcher's.</summary>
    public static bool IsNavigation(HttpRequest request) =>
        HttpMethods.IsGet(request.Method)
        && (request.Headers["Sec-Fetch-Mode"].ToString() == "navigate" || request.Headers.Accept.ToString().Contains("text/html", StringComparison.Ordinal));

    public static string Html(string language)
    {
        var text = Loaded.GetOrAdd(Languages.IsSupported(language) ? language : Languages.English, Load);
        string T(string key) => WebUtility.HtmlEncode(text.TryGetValue(key, out var value) ? value : key);
        return $$"""
            <!doctype html>
            <html lang="{{language}}"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
            <meta name="robots" content="noindex"><title>CrossVoice Clipper</title>
            <style>
            body{margin:0;background:#0A0A08;color:#F4F1EB;font:14px/1.55 "Segoe UI","Noto Sans",system-ui,sans-serif}
            .card{max-width:640px;margin:110px auto 24px;padding:30px 34px;border:1px solid #3C3B40;border-radius:12px;background:#141416}
            .head{display:flex;gap:14px;align-items:center}
            h1{font-size:22px;font-weight:600;margin:0}
            .s{color:#B6B4BD;font-size:13px}
            .lead{color:#B6B4BD;margin:16px 0 14px}
            .steps{display:grid;grid-template-columns:26px 1fr;gap:10px;color:#B6B4BD}
            .k{width:22px;height:22px;border-radius:50%;border:1px solid #58A6FF;color:#58A6FF;font-size:12px;display:flex;align-items:center;justify-content:center}
            b{color:#F4F1EB;font-weight:600}
            .local{color:#95939D;font-size:12px;margin-top:18px}
            </style></head><body><main class="card">
            <div class="head">{{Icon}}<div><h1>{{T("Launch.Used.Title")}}</h1><div class="s">{{T("Launch.Used.Reason")}}</div></div></div>
            <p class="lead">{{T("Launch.Used.Text")}}</p>
            <div class="steps"><span class="k">1</span><span><b>{{T("Launch.Used.Windows")}}</b> {{T("Launch.Used.WindowsText")}}</span>
            <span class="k">2</span><span><b>{{T("Launch.Used.Linux")}}</b> {{T("Launch.Used.LinuxText")}}</span></div>
            <p class="local">{{T("Launch.Used.Local")}}</p>
            </main></body></html>
            """;
    }

    /// <summary>The application icon (111 A, D176): the brand mark on a dark tile.</summary>
    const string Icon = """<svg width="44" height="44" viewBox="0 0 64 64" fill="none" aria-hidden="true"><rect width="64" height="64" rx="14" fill="#141416" stroke="#3C3B40" stroke-width="1.5"/><g transform="translate(5 5) scale(1.5)"><rect x="2" y="7" width="22" height="22" rx="5" stroke="#B6B4BD" stroke-width="2"/><rect x="11" y="3" width="23" height="23" rx="5" fill="#58A6FF"/><path d="M15 15h2M18.5 11v8M22 8.5v13M25.5 12v6M29 14v2" stroke="#0A0A08" stroke-width="2" stroke-linecap="round"/></g></svg>""";

    /// <summary>Writes the page with <paramref name="status"/>, never cached.</summary>
    public static async Task WriteAsync(HttpContext context, int status)
    {
        context.Response.StatusCode = status;
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; img-src 'none'; frame-ancestors 'none'";
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync(Html(LanguageOf(context.Request.Headers.AcceptLanguage.ToString())));
    }

}
