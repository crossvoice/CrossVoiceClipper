using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>D283: where a template's search may go beyond Clipper's wikis, and what Clipper reads of it (reports/M6.2-WEB-AUDIT-20261223.md). Sites whose own rules refuse a program
/// are never asked, by any of its ways; a site's `robots.txt` decides for an unknown wiki and for any page; Wikidata says which are a game's wikis; Steam's guides are found by its
/// store's and its Community's own searches. No key, account or charge.</summary>
internal static partial class WebSources
{
    /// <summary>Sites whose own terms refuse a program (the audit's §2 to §4), by the end of their host: never asked, whatever the model writes.</summary>
    static readonly string[] Refusing =
    [
        "fandom.com", "wikia.org", "wikia.com", "gamepedia.com",            // Fandom's Terms of Use: no automated access without written permission
        "reddit.com", "redd.it",                                            // Reddit's User Agreement and Responsible Builder Policy
        "101soundboards.com",                                               // its terms forbid any automatic means
        "minecraft.wiki", "runescape.wiki", "wiki.leagueoflegends.com", "wiki.playvalorant.com", "weirdgloop.org", // Weird Gloop's terms: no automated use without consent
        "wikia.nocookie.net",                                              // Fandom's files
        "wiki.teamfortress.com", "liquipedia.net", "uesp.net", "bulbagarden.net",
        // Copies of other sites' pages under an address that does not say whose they are: they may be of any of these.
        "archive.today", "archive.ph", "archive.is", "archive.li", "archive.vn", "archive.fo", "archive.md",
    ];

    /// <summary>A search engine's own pages: Clipper never reads them; «Buscar en el navegador» opens them for me. The list cannot hold every engine, so a host named
    /// `search.…` or with `searx` in it is one too, and so is any address that is a search's results (<see cref="NeverPage"/>).</summary>
    static readonly string[] Engines =
    [
        "google.com", "google.es", "bing.com", "duckduckgo.com", "brave.com", "yahoo.com", "yandex.com", "yandex.ru", "baidu.com", "ecosia.org", "startpage.com", "mojeek.com",
        "qwant.com", "marginalia.nu", "kagi.com", "naver.com", "sogou.com", "seznam.cz", "metager.org", "swisscows.com", "presearch.com", "you.com", "ask.com", "aol.com",
        "perplexity.ai", "yep.com", "dogpile.com", "searx.be", "translate.goog", "googleusercontent.com",
    ];

    static bool Ends(string host, string end) => host == end || host.EndsWith("." + end, StringComparison.Ordinal);

    /// <summary>Why a host is never asked: its rules refuse a program, or it is a search engine; null when Clipper's other rules decide.</summary>
    public static string? Never(string host)
    {
        var h = host.ToLowerInvariant().TrimEnd('.');
        var colon = h.LastIndexOf(':');
        if (colon > 0 && !h.Contains(']', StringComparison.Ordinal)) h = h[..colon];
        if (Refusing.Any(r => Ends(h, r))) return "rules";
        if (Engines.Any(e => Ends(h, e)) || h.StartsWith("google.", StringComparison.Ordinal) || h.StartsWith("www.google.", StringComparison.Ordinal)
            || h.StartsWith("search.", StringComparison.Ordinal) || h.Contains("searx", StringComparison.Ordinal)) return "engine";
        return null;
    }

    [GeneratedRegex(@"[a-z0-9-]+(?:\.[a-z0-9-]+)+", RegexOptions.IgnoreCase)]
    private static partial Regex Hosts();

    /// <summary>The site whose rules refuse a program that an address reads through another one, as the Wayback Machine's «/web/2024/https://….fandom.com/…»: a copy of its page is its page (seen in M9's
    /// run of set C, where the model went that way after being refused). Null when there is none.</summary>
    public static string? CopyOf(Uri uri) => Hosts().Matches(Uri.UnescapeDataString(uri.PathAndQuery)).Select(m => m.Value.ToLowerInvariant()).FirstOrDefault(h => Never(h) == "rules");

    /// <summary>Why a page is never asked: its host's (<see cref="Never"/>), or that of the site it copies (<see cref="CopyOf"/>), or it is a search's results, by a path part `search` or a `q`, `query` or `search` in its
    /// query; a wiki's search goes through the wiki's API, and Steam's through its own tool.</summary>
    public static string? NeverPage(Uri uri)
    {
        if (Never(uri.Host) is { } why) return why;
        if (CopyOf(uri) is not null) return "rules";
        if (uri.AbsolutePath.Split('/').Any(p => p.Equals("search", StringComparison.OrdinalIgnoreCase))) return "engine";
        foreach (var pair in uri.Query.TrimStart('?').Split('&'))
        {
            var key = Uri.UnescapeDataString(pair.Split('=')[0]);
            if (key.Equals("q", StringComparison.OrdinalIgnoreCase) || key.Equals("query", StringComparison.OrdinalIgnoreCase) || key.Equals("search", StringComparison.OrdinalIgnoreCase))
                return "engine";
        }
        return null;
    }

    /// <summary>Hosts whose API rules govern rather than their crawlers' `robots.txt` (D272, D283): Wikimedia's, wiki.gg's and Miraheze's, which invite programs to their API.</summary>
    public static bool ApiRulesGovern(string host)
    {
        var h = host.ToLowerInvariant();
        return Ends(h, "wikipedia.org") || Ends(h, "wikidata.org") || Ends(h, "wiki.gg") || Ends(h, "miraheze.org");
    }

    // ------------------------------------------------------------------ Wikidata

    /// <summary>A game as Wikidata knows it: its wikis (Fandom's and Gamepedia's, now Fandom's; wiki.gg's), its Steam application and its website.</summary>
    public sealed record Game(string Id, string Label, string Description, IReadOnlyList<string> Fandom, IReadOnlyList<string> WikiGg, string? Steam, string? Website);

    /// <summary>What `wikis()` tells the model of a game. With no wiki of wiki.gg named, it says that many moved there from Fandom and Gamepedia under another name: for
    /// World of Warcraft Wikidata names only Fandom's 22 wikis, and the one Clipper can read is warcraft.wiki.gg (the run of 2026-12-23).</summary>
    public static string Told(Game card)
    {
        var lines = new List<string> { $"{card.Label} ({card.Description}), on Wikidata:" };
        foreach (var wiki in card.WikiGg) lines.Add($"- {wiki}: a wiki of wiki.gg; Clipper can read it with search and read.");
        foreach (var wiki in card.Fandom) lines.Add($"- {wiki}: Fandom's rules refuse a program; it cannot be read.");
        if (card.WikiGg.Count + card.Fandom.Count == 0) lines.Add("- It names no wiki of Fandom or wiki.gg.");
        if (card.WikiGg.Count == 0)
            lines.Add("- No wiki of wiki.gg is named, but many wikis moved there from Fandom and Gamepedia under another name, the series' or a short one: search on such a "
                + "«<name>.wiki.gg» before you end.");
        if (card.Steam is { } app) lines.Add($"- Steam application {app}.");
        if (card.Website is { } website) lines.Add($"- Its own site: {website}");
        return string.Join('\n', lines);
    }

    /// <summary>The item a search names first as a game, or the first one.</summary>
    public static (string Id, string Label, string Description)? Found(byte[] json)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("search", out var search) || search.ValueKind != JsonValueKind.Array) return null;
        var items = search.EnumerateArray().Select(i => (Id: Str(i, "id"), Label: Str(i, "label"), Description: Str(i, "description"))).Where(i => i.Id.Length > 0).ToList();
        if (items.Count == 0) return null;
        var game = items.FirstOrDefault(i => i.Description.Contains("game", StringComparison.OrdinalIgnoreCase));
        return game.Id is { Length: > 0 } ? game : items[0];
    }

    static string Str(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    public static Game? GameOf(byte[] json, string id, string label, string description)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("entities", out var entities) || !entities.TryGetProperty(id, out var entity) || !entity.TryGetProperty("claims", out var claims)) return null;
        List<string> Values(string property)
        {
            var values = new List<string>();
            if (claims.TryGetProperty(property, out var list) && list.ValueKind == JsonValueKind.Array)
                foreach (var claim in list.EnumerateArray())
                    if (claim.TryGetProperty("mainsnak", out var snak) && snak.TryGetProperty("datavalue", out var value) && value.TryGetProperty("value", out var v)
                        && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s && Name().IsMatch(s))
                        values.Add(s.ToLowerInvariant());
            return values;
        }
        var fandom = Values("P4073").Concat(Values("P6867")).Select(f => f.Split('/')[0]).Where(f => f.Length > 0).Distinct().Select(f => f + ".fandom.com").ToList();
        var wikiGg = Values("P11994").Distinct().Select(w => w + ".wiki.gg").ToList();
        var steam = Values("P1733").FirstOrDefault(s => s.All(char.IsAsciiDigit));
        string? website = null;
        if (claims.TryGetProperty("P856", out var sites) && sites.ValueKind == JsonValueKind.Array)
            foreach (var claim in sites.EnumerateArray())
                if (claim.TryGetProperty("mainsnak", out var snak) && snak.TryGetProperty("datavalue", out var value) && value.TryGetProperty("value", out var v) && v.ValueKind == JsonValueKind.String
                    && WikiAddresses.Elsewhere(v.GetString()) is { } site) { website = site; break; }
        return new Game(id, label, description, fandom, wikiGg, steam, website);
    }

    /// <summary>A wiki's id or a Steam id as Wikidata keeps them: letters, digits, dashes, a slash for Fandom's language.</summary>
    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9._/-]{0,80}$")]
    private static partial Regex Name();

    // ------------------------------------------------------------------ Steam

    /// <summary>The application a store search names: the one whose name is the game's, or the first.</summary>
    public static (string Id, string Name)? App(byte[] json, string game)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array) return null;
        var apps = new List<(string Id, string Name)>();
        foreach (var item in items.EnumerateArray())
            if (item.TryGetProperty("id", out var id) && id.TryGetInt64(out var n) && item.TryGetProperty("name", out var name) && name.GetString() is { Length: > 0 } s)
                apps.Add((n.ToString(System.Globalization.CultureInfo.InvariantCulture), s));
        if (apps.Count == 0) return null;
        var key = Plain(game);
        return apps.FirstOrDefault(a => Plain(a.Name) == key) is { Id.Length: > 0 } same ? same : apps[0];
    }

    static string Plain(string text) => new([.. text.ToLowerInvariant().Where(char.IsLetterOrDigit)]);

    /// <summary>The guides a Community search lists: each one's id and title.</summary>
    public static IReadOnlyList<(string Id, string Title)> Guides(string html)
    {
        var guides = new List<(string, string)>();
        foreach (Match m in GuideItem().Matches(html))
        {
            var title = WebUtility.HtmlDecode(Tag().Replace(m.Groups[2].Value, "")).Trim();
            if (title.Length > 0 && guides.All(g => g.Item1 != m.Groups[1].Value)) guides.Add((m.Groups[1].Value, title));
        }
        return guides;
    }

    [GeneratedRegex(@"sharedfiles/filedetails/\?id=(\d+)[^""]*""[^>]*>.*?workshopItemTitle"">(.*?)</div>", RegexOptions.Singleline)]
    private static partial Regex GuideItem();

    // ------------------------------------------------------------------ a page as text

    /// <summary>A page's title and its text, from HTML read as text only: nothing in it runs. What holds no words of the page (scripts, styles, frames, drawings, the head, forms,
    /// navigation) is left out, comments too; blocks become lines.</summary>
    public static (string Title, string Text) Text(string html)
    {
        var title = TitleTag().Match(html) is { Success: true } t ? Words(t.Groups[1].Value) : "";
        var body = Comment().Replace(html, " ");
        body = Unread().Replace(body, " ");
        body = Hidden().Replace(body, " ");
        body = Block().Replace(body, "\n");
        body = WebUtility.HtmlDecode(Tag().Replace(body, " "));
        var lines = body.Replace("\r", "").Split('\n').Select(l => Space().Replace(l, " ").Trim()).Where(l => l.Length > 0);
        var text = new StringBuilder();
        foreach (var line in lines) text.Append(line).Append('\n');
        return (title, text.ToString().Trim());
    }

    static string Words(string html) => Space().Replace(WebUtility.HtmlDecode(Tag().Replace(html, " ")), " ").Trim();

    [GeneratedRegex(@"<title[^>]*>(.*?)</title>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex TitleTag();

    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"<(script|style|noscript|template|svg|iframe|object|head|nav|select|textarea|button)\b[^>]*>.*?</\1\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Unread();

    /// <summary>An element said to be hidden on one line of its own, the usual case of text a reader does not see.</summary>
    [GeneratedRegex(@"<(div|span|p|section)\b[^>]*(?:\shidden\b|aria-hidden=""true""|display:\s*none|visibility:\s*hidden)[^>]*>[^<]*</\1>", RegexOptions.IgnoreCase)]
    private static partial Regex Hidden();

    [GeneratedRegex(@"<(?:br|/?p|/?div|/?li|/?ul|/?ol|/?tr|/?h[1-6]|/?section|/?article|/?blockquote|/?pre|/?table|/?dd|/?dt)\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex Block();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"[ \t\u00a0]+")]
    private static partial Regex Space();
}

/// <summary>A site's `robots.txt` as RFC 9309 reads it, for Clipper's own name or for every program: the longest rule that matches a path decides, an allow wins a tie, `*` and
/// `$` as patterns. A `Content-Signal` with `ai-input=no` refuses every page too, since a page Clipper reads goes to a model (D283).</summary>
internal sealed class Robots
{
    public const string Agent = "crossvoiceclipper";
    /// <summary>What a `robots.txt` larger than this has beyond it is not read.</summary>
    public const int MaxBytes = 500 * 1024;

    readonly List<(bool Allow, string Pattern)> _rules;
    public bool NoAiInput { get; }

    Robots(List<(bool, string)> rules, bool noAiInput) => (_rules, NoAiInput) = (rules, noAiInput);

    /// <summary>No `robots.txt` (a 4xx): every path is allowed.</summary>
    public static readonly Robots None = new([], false);
    /// <summary>Not answered (a 5xx or no answer): nothing is read.</summary>
    public static readonly Robots Unreachable = new([(false, "/")], false);

    sealed class Group
    {
        public readonly List<string> UserAgents = [];
        public readonly List<(bool, string)> Rules = [];
        public bool NoAi;
    }

    public static Robots Parse(string text)
    {
        var groups = new List<Group>();
        Group? current = null;
        var inAgents = false;
        foreach (var raw in text.Replace("\r", "").Split('\n'))
        {
            var line = raw.Split('#')[0].Trim();
            var colon = line.IndexOf(':');
            if (colon <= 0) continue;
            var key = line[..colon].Trim().ToLowerInvariant();
            var value = line[(colon + 1)..].Trim();
            if (key == "user-agent")
            {
                // User-agent lines one after another open one group.
                if (!inAgents || current is null) groups.Add(current = new Group());
                current.UserAgents.Add(value.ToLowerInvariant());
                inAgents = true;
                continue;
            }
            inAgents = false;
            if (current is null) continue;
            if (key is "allow" or "disallow" && value.Length > 0) current.Rules.Add((key == "allow", value));
            else if (key == "content-signal" && Regex.IsMatch(value, @"(?:^|[\s,])ai-input\s*=\s*no\b", RegexOptions.IgnoreCase)) current.NoAi = true;
        }
        var mine = groups.Where(g => g.UserAgents.Contains(Agent)).ToList();
        if (mine.Count == 0) mine = [.. groups.Where(g => g.UserAgents.Contains("*"))];
        return new Robots([.. mine.SelectMany(g => g.Rules)], mine.Any(g => g.NoAi));
    }

    public bool Allows(string pathAndQuery)
    {
        if (NoAiInput) return false;
        if (pathAndQuery == "/robots.txt") return true;
        (bool Allow, int Length)? best = null;
        try
        {
            foreach (var (allow, pattern) in _rules)
                if (Matches(pattern, pathAndQuery) && (best is null || pattern.Length > best.Value.Length || pattern.Length == best.Value.Length && allow))
                    best = (allow, pattern.Length);
        }
        // A rule too slow to match is read as a no.
        catch (RegexMatchTimeoutException) { return false; }
        return best?.Allow ?? true;
    }

    static bool Matches(string pattern, string path)
    {
        var anchored = pattern.EndsWith('$');
        var body = anchored ? pattern[..^1] : pattern;
        var regex = "^" + string.Join(".*", body.Split('*').Select(Regex.Escape)) + (anchored ? "$" : "");
        return Regex.IsMatch(path, regex, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    }
}
