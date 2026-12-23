using System.Net;
using System.Net.Sockets;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>A wiki Clipper may read for a template (M6.2, D272). <see cref="Host"/> is the address's authority (a port only in tests): its own rules let a program read it through its API. <see cref="About"/> is what the request that writes the
/// searches is told of it, in English.</summary>
internal sealed record WikiSite(string Id, string Name, string Host, string Api, string Language, string Licence, string LicenceAddress, string About)
{
    /// <summary>The page's address, as a person opens it: under «/wiki/», after the language's own folder when the API has one («/es/api.php»), not after Wikipedia's «/w/».</summary>
    public string PageAddress(string title)
    {
        var api = new Uri(Api);
        var folder = api.AbsolutePath[..api.AbsolutePath.LastIndexOf('/')];
        if (folder == "/w") folder = "";
        return $"{api.Scheme}://{Host}{folder}/wiki/{Uri.EscapeDataString(title.Replace(' ', '_')).Replace("%2F", "/", StringComparison.Ordinal)}";
    }
}

/// <summary>The wikis that ship with Clipper (M6.2, D272). Each one's rules were read on 2026-12-22 (reports/M6.2-AUDIT-20261222.md §2): Wikipedia's Action API and wiki.gg's
/// Automation policy let a program read with a user agent that names it, one request at a time. Fandom, and the wikis whose rules refuse a program, are not here: their text is
/// pasted.</summary>
internal static class WikiSites
{
    const string BySa4 = "https://creativecommons.org/licenses/by-sa/4.0/", ByNcSa4 = "https://creativecommons.org/licenses/by-nc-sa/4.0/", ByNcSa3 = "https://creativecommons.org/licenses/by-nc-sa/3.0/";

    static WikiSite WikiGg(string id, string name, string licence, string address, string about) =>
        new(id, name, $"{id}.wiki.gg", $"https://{id}.wiki.gg/api.php", "en", licence, address, about);

    public static readonly IReadOnlyList<WikiSite> All =
    [
        new("wikipedia-en", "English Wikipedia", "en.wikipedia.org", "https://en.wikipedia.org/w/api.php", "en", "CC BY-SA 4.0", BySa4,
            "articles about any game, film or series and its characters, in English; it seldom lists their lines"),
        new("wikipedia-es", "Wikipedia en español", "es.wikipedia.org", "https://es.wikipedia.org/w/api.php", "es", "CC BY-SA 4.0", BySa4,
            "articles about any game, film or series and its characters, in Spanish; it seldom lists their lines"),
        WikiGg("apexlegends", "Apex Legends Wiki", "CC BY-NC-SA 4.0", ByNcSa4, "the game Apex Legends; each legend's lines are on a page named «Legend/Voice lines», as «Conduit/Voice lines»"),
        WikiGg("deeprockgalactic", "Deep Rock Galactic Wiki", "CC BY-NC-SA 3.0", ByNcSa3, "the game Deep Rock Galactic; the dwarves' lines are on «Voicelines/Dwarves», and other «Voicelines/…» pages have the rest"),
        WikiGg("darkestdungeon", "Darkest Dungeon Wiki", "CC BY-NC-SA 4.0", ByNcSa4, "the games Darkest Dungeon; the narrator's lines are on the pages of each area, hero and enemy"),
        WikiGg("deadbydaylight", "Dead by Daylight Wiki", "CC BY-NC-SA 3.0", ByNcSa3, "the game Dead by Daylight, its killers and survivors"),
        WikiGg("marvelrivals", "Marvel Rivals Wiki", "CC BY-SA 4.0", BySa4, "the game Marvel Rivals and its heroes"),
        WikiGg("ultrakill", "ULTRAKILL Wiki", "CC BY-SA 4.0", BySa4, "the game ULTRAKILL; its bosses' lines are on their pages"),
        WikiGg("hades", "Hades Wiki", "CC BY-SA 4.0", BySa4, "the games Hades and Hades II and their characters"),
    ];

    public static WikiSite? ById(IReadOnlyList<WikiSite> sites, string id) => sites.FirstOrDefault(s => s.Id == id);

    public static WikiSite? ByHost(IReadOnlyList<WikiSite> sites, string host) => sites.FirstOrDefault(s => string.Equals(s.Host, host, StringComparison.OrdinalIgnoreCase));
}

/// <summary>A page a search found, with a few of its words.</summary>
internal sealed record WikiHit(string Title, string Snippet);

/// <summary>A page as its wiki has it: its title after redirects, its source text, and the licence the wiki states.</summary>
internal sealed record WikiPage(string Title, string Source, string? Licence, string? LicenceAddress);

/// <summary>A page's address in a message: its site and title, or only its host when Clipper does not read that site.</summary>
internal sealed record WikiPageAddress(string Host, string Address, WikiSite? Site, string? Title);

/// <summary>What Clipper's rules say of an address (M6.2): only https, and never the PC itself or its local network.</summary>
internal static partial class WikiAddresses
{
    [System.Text.RegularExpressions.GeneratedRegex(@"^([a-z0-9][a-z0-9-]{0,62})\.wiki\.gg$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)]
    private static partial System.Text.RegularExpressions.Regex WikiGg();

    /// <summary>The first web address of a message, as the site and page it names; null when there is none. <paramref name="anyWikiGg"/>: a wiki of wiki.gg that is not on the list is
    /// read too, since its Automation policy holds for every wiki it hosts (D273); its licence is the one it states when its page is read.</summary>
    public static WikiPageAddress? In(string message, IReadOnlyList<WikiSite> sites, bool anyWikiGg = false)
    {
        var match = System.Text.RegularExpressions.Regex.Match(message, @"https?://[^\s<>«»""']+", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!match.Success || !Uri.TryCreate(match.Value.TrimEnd('.', ',', ';', ')', '!', '?'), UriKind.Absolute, out var uri)) return null;
        // The authority, so a port is part of it; only the scheme the site's own API has.
        var site = WikiSites.ByHost(sites, uri.Authority);
        if (WikiGg().Match(uri.Host) is { Success: true } gg && uri.IsDefaultPort && (site is not null || anyWikiGg))
        {
            // A language of its own has its own API: «/es/wiki/…» is read through «/es/api.php», with the licence that wiki states.
            var name = gg.Groups[1].Value.ToLowerInvariant();
            if (System.Text.RegularExpressions.Regex.Match(uri.AbsolutePath, "^/([a-z]{2}(?:-[a-z]{2,4})?)/wiki/") is { Success: true } local)
            {
                var language = local.Groups[1].Value;
                site = new WikiSite($"{name}-{language}", site?.Name ?? $"{name}.wiki.gg", uri.Host, $"https://{uri.Host}/{language}/api.php", language, "", "", site?.About ?? "a wiki of wiki.gg");
            }
            else site ??= new WikiSite(name, $"{name}.wiki.gg", uri.Host, $"https://{uri.Host}/api.php", "en", "", "", "a wiki of wiki.gg");
        }
        if (site is not null && !site.Api.StartsWith(uri.Scheme + "://", StringComparison.OrdinalIgnoreCase)) site = null;
        return new WikiPageAddress(uri.Authority, uri.AbsoluteUri, site, site is null ? null : TitleOf(uri));
    }

    /// <summary>The wiki a tool call names (D274): an id or a host of Clipper's list, or, with <paramref name="anyWikiGg"/>, any wiki of wiki.gg by its host; null for any other site.</summary>
    public static WikiSite? Site(string? wiki, IReadOnlyList<WikiSite> sites, bool anyWikiGg)
    {
        var name = (wiki ?? "").Trim().TrimEnd('/');
        if (name.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) name = name[8..];
        if (name.Length == 0) return null;
        if ((WikiSites.ById(sites, name) ?? WikiSites.ByHost(sites, name)) is { } listed) return listed;
        if (anyWikiGg && WikiGg().Match(name) is { Success: true } gg)
        {
            var id = gg.Groups[1].Value.ToLowerInvariant();
            return WikiSites.ById(sites, id) ?? new WikiSite(id, $"{id}.wiki.gg", $"{id}.wiki.gg", $"https://{id}.wiki.gg/api.php", "en", "", "", "a wiki of wiki.gg");
        }
        return null;
    }

    /// <summary>An address the model gives of where a template's lines are, as I may be shown it to open (D283): https, a name on the internet (never an IP, a port or a name
    /// with a password), and not too long; null for anything else. Only the address itself is taken: a model may write words after it («…/Jett (its «Voice lines» section…)»).</summary>
    public static string? Elsewhere(string? address)
    {
        var text = (address ?? "").Trim();
        if (!text.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return null;
        // Up to the first space or quote, without a closing mark of the sentence; a bracket stays when the address opened it («Knight_(Voice)»).
        var end = text.IndexOfAny([' ', '\t', '\r', '\n', '«', '»', '"', '<', '>']);
        if (end >= 0) text = text[..end];
        text = text.TrimEnd('.', ',', ';', ':', '!', '?');
        while (text.EndsWith(')') && text.Count(c => c == ')') > text.Count(c => c == '(')) text = text[..^1];
        if (text.Length is <= 8 or > 300 || !Uri.TryCreate(text, UriKind.Absolute, out var uri)) return null;
        if (uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length > 0 || !uri.IsDefaultPort || uri.HostNameType != UriHostNameType.Dns) return null;
        var host = uri.Host.TrimEnd('.').ToLowerInvariant();
        if (!host.Contains('.') || host is "localhost" || host.EndsWith(".localhost", StringComparison.Ordinal) || host.EndsWith(".local", StringComparison.Ordinal)
            || host.EndsWith(".internal", StringComparison.Ordinal) || host.EndsWith(".lan", StringComparison.Ordinal) || host.EndsWith(".home.arpa", StringComparison.Ordinal)) return null;
        return uri.AbsoluteUri;
    }

    /// <summary>What «Abrir en el navegador» opens for an address of <see cref="Elsewhere"/>: a wiki's page as that wiki's search for its title, which shows the page when it is there
    /// and what is near it when the model guessed the title (D283: Mordhau's «Voice_lines» is no page, its search lists every voice pack); any other address as it is.</summary>
    public static string Opened(string address)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri)) return address;
        var path = Uri.UnescapeDataString(uri.AbsolutePath);
        if (System.Text.RegularExpressions.Regex.Match(path, "^(/[a-z]{2}(?:-[a-z]{2,4})?)?/wiki/(.+)$") is not { Success: true } page || page.Groups[2].Value.Contains(':')) return uri.AbsoluteUri;
        var title = page.Groups[2].Value.Replace('_', ' ').Trim();
        return $"https://{uri.Host}{page.Groups[1].Value}/wiki/Special:Search?search={Uri.EscapeDataString(title)}";
    }

    /// <summary>The page a wiki address names: «/wiki/Conduit/Voice_lines» or «index.php?title=…».</summary>
    static string? TitleOf(Uri uri)
    {
        var path = Uri.UnescapeDataString(uri.AbsolutePath);
        string? title = null;
        if (path.StartsWith("/wiki/", StringComparison.Ordinal)) title = path[6..];
        else if (System.Text.RegularExpressions.Regex.Match(path, "^/[a-z]{2}(?:-[a-z]{2,4})?/wiki/(.+)$") is { Success: true } local) title = local.Groups[1].Value;
        else if (System.Web.HttpUtility.ParseQueryString(uri.Query)["title"] is { Length: > 0 } t) title = t;
        title = title?.Replace('_', ' ').Trim();
        return string.IsNullOrEmpty(title) ? null : title;
    }

    /// <summary>The PC itself, its local network, or what is not a place on the internet: Clipper never connects there for a wiki, whatever name pointed to it.</summary>
    public static bool IsLocal(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any) || address.Equals(IPAddress.IPv6None)) return true;
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = address.GetAddressBytes();
            return b[0] is 0 or 10 or 127 || b[0] >= 224                 // this network, private, loopback, multicast and reserved
                || b[0] == 100 && b[1] is >= 64 and <= 127               // shared address space
                || b[0] == 169 && b[1] == 254                            // link-local
                || b[0] == 172 && b[1] is >= 16 and <= 31
                || b[0] == 192 && b[1] == 168
                || b[0] == 192 && b[1] == 0 && b[2] is 0 or 2          // protocol assignments, documentation
                || b[0] == 198 && b[1] is 18 or 19                       // benchmarking
                || b[0] == 198 && b[1] == 51 && b[2] == 100 || b[0] == 203 && b[1] == 0 && b[2] == 113;
        }
        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            var b = address.GetAddressBytes();
            // An IPv4 address inside one (NAT64 64:ff9b::/96, 6to4 2002::/16) is that address.
            if (b[0] == 0x00 && b[1] == 0x64 && b[2] == 0xFF && b[3] == 0x9B && b.Skip(4).Take(8).All(x => x == 0)) return IsLocal(new IPAddress(b[12..16]));
            if (b[0] == 0x20 && b[1] == 0x02) return IsLocal(new IPAddress(b[2..6]));
            return address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6Multicast || (b[0] & 0xFE) == 0xFC  // unique local
                || b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x0D && b[3] == 0xB8;                                           // documentation
        }
        return true;
    }
}
