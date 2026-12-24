using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>A category the model wrote from the pages it read: its name and what is said in it.</summary>
internal sealed record WebCategory(string Name, string Definition);

/// <summary>How the model ended a template's searches: a template with the pages it comes from, or nothing, with its reason.
/// <see cref="Ask"/>: neither my message nor the conversation says which game it is, so it asks me (D297).
/// <see cref="Where"/>: with nothing, the address the model gives of a page or wiki with the lines that its tools cannot read, for me to open and paste (D283);
/// <see cref="Search"/>, a few words for my own search in my browser. <see cref="Answer"/>: a question's answer, from what it read, with its <see cref="Pages"/> (236 B).
/// <see cref="Facts"/>, <see cref="Missing"/> and <see cref="Other"/>: the answer to a question about a series or about Clipper on GitHub (<see cref="WebFacts"/>, M9.2).</summary>
internal sealed record WebResult(string? Name, IReadOnlyList<WebCategory> Categories, IReadOnlyList<string> Pages, string? Nothing, string? Where = null, string? Answer = null,
    string? Search = null, string? Ask = null, IReadOnlyList<WebFact>? Facts = null, IReadOnlyList<string>? Missing = null, bool Other = false);

/// <summary>M6.2 (D274; Technical Architecture §40): the model searches and reads the wikis by itself, with two tools, and writes the template from the situations it read, as
/// set B measured it (reports/M6.2-TOOLS-20261222.md). Its instructions are the trial's, written on set A and kept by their hash before set B was read, with D283's and D297's
/// additions. What goes to the model is what I wrote in the conversation and what its earlier searches found (D297), never what the assistant said about my projects, nor the project
/// or Clipper's facts; only the words it writes and the pages' names go to the wikis, and Clipper's rules hold every request.</summary>
internal static partial class WebTools
{
    /// <summary>Requests to the internet for a template, by default (D274); D283 makes it a setting of the language model (<see cref="LlmWebRequests"/>), and asks when it is
    /// reached. The parts of a page already read are not requests.</summary>
    public const int MostRequests = LlmWebRequests.Default;
    /// <summary>The model's steps beyond the requests allowed: a step may send nothing new.</summary>
    public const int MoreSteps = 10;
    /// <summary>With no limit: nearly the same look more than this many times is told to answer (M7.3's guard), and steps in a row that send nothing new.</summary>
    public const int CirclingAfter = 3, IdleSteps = 3;
    public const int WordsMaxChars = 80;
    /// <summary>A page's text comes in parts of this many characters.</summary>
    public const int PartChars = 12_000;
    /// <summary>What a step may think and write; the last one, when thinking used it all, again without thinking.</summary>
    public const int StepTokens = 8192, PlainTokens = 4096;
    public const double Temperature = 0.3, TopP = 0.8;
    public const int TopK = 20;
    /// <summary>The most kept of the pages read, as the draft's source text: what the examples are checked against.</summary>
    public const int SourceMaxChars = 400_000;

    public const string Search = "search", Read = "read", Wikis = "wikis", Steam = "steam", Page = "page";

    const string SystemText = """
        You make templates for CrossVoice Clipper, an app that cuts a character's lines out of videos and sorts them into categories.
        A template is a list of categories: the situations in which a character speaks (or a sound is heard), each with a one-sentence definition
        of what is said in it. The user asks for a template of a game's or a character's lines. Find, on the wikis below, a page that lists those
        lines grouped by situation; read it; and write the template from it. To know which are a game's wikis, call wikis(game) first: Wikidata
        names them, and says which ones Clipper may read.

        - One category for each situation under which the page lists lines; join very small ones; leave out what is not lines (trivia, gallery,
          history, patch notes, cosmetics, lore). At most 40 categories.
        - Name each category as the page names its situation, and write its definition from the lines you read: what the character says there.
          Never copy more than five words in a row of a line.
        - Names and definitions in the language of the user's message.
        - Never write a category you did not read on a page. If no page of these wikis lists the lines, say so: the user will paste a text.
          When you know they are on a wiki you cannot read, give its page's address too: the user will open it and paste its text.
        - Which game or character they mean is in their message, or in what came before it when that is given to you. When neither says it, ask them (the last JSON below)
          before you look anything up: never guess a game, and never try wikis to find out.
        - Search with few words: a character's name with «voice lines» or «quotes». A page's text is the wiki's source (wikitext): lines are often
          in list items, in tables, or in templates such as {{Quote|…}} on lines of their own. A long page comes in parts: read the rest with part=2, 3…
        - For a group of characters («the survivors», «the bosses»), the lines may be on each one's own page: read several of them and make the
          categories from the situations they share.
        - Never repeat a search: change its words, or another wiki. When several searches find no page with the lines, they are not there: say so.
        - If the user asks a question rather than for a template (which games have lines, whether a wiki has someone's lines…), answer it from
          what you found, without a template.

        Wikis you can search and read:
        WIKIS

        When you have read enough, answer with only this JSON, nothing else:
        {"name": "the template's name", "categories": [{"name": "…", "definition": "…"}], "pages": ["wiki: page title", …]}
        or, when no page has the lines: {"nothing": "what you found, in one sentence", "where": "https://… (only when you know the wiki that has them)",
        "search": "a few words the user can search for in their own browser"}
        or, for a question: {"answer": "a few sentences in the user's language, naming what you found, and offering to make a template of one",
        "pages": ["wiki: page title", …]}
        or, only when you cannot know which game or character they mean: {"ask": "one short question in the user's language"}
        """;

    const string AnyWiki = "- any other wiki, by its host: «<game>.wiki.gg», a wiki's own host, or one that wikis() names; one whose rules refuse a program, or that does not exist, says so.";

    /// <summary>D283: what the model is told when I let it go beyond the wikis, with its two more tools.</summary>
    public const string WidenText = "(The user lets you look beyond the wikis now. Two more tools: steam(game, words) searches the Steam Community's guides of a game; "
        + "page(address, part) reads any page by its https address, as text, in parts. A guide that lists the lines grouped by situation is as good as a wiki's page. "
        + "Sites whose rules refuse a program, as Fandom and Reddit, are never read.)";

    /// <summary>D297: a game «test» or «the game», which the model once looked up only to try, before asking which game it was: no request goes for it.</summary>
    public static bool IsNoGame(string game) => !game.Any(char.IsLetterOrDigit) || NoGames.Contains(game.Trim().Trim('«', '»', '"', '<', '>', '.', '?').Trim());
    static readonly HashSet<string> NoGames = new(["test", "testing", "example", "unknown", "none", "null", "game", "the game", "game name", "video game", "character", "juego", "el juego", "videojuego", "personaje"],
        StringComparer.OrdinalIgnoreCase);
    public const string NoGameText = "That is not a game's name, so nothing was looked up. When neither their message nor what came before it says which game or character they mean, ask them: {\"ask\": \"…\"}.";

    public const string NowText = "(No more looking: answer now, only the JSON, with what you read.)";

    /// <summary>The instructions, with Clipper's wikis and what each is about.</summary>
    public static string System(IReadOnlyList<WikiSite> sites, bool anyWiki) =>
        SystemText.Replace("WIKIS", string.Join('\n', sites.Select(s => $"- {s.Id}: {s.Name}: {s.About}")) + (anyWiki ? "\n" + AnyWiki : ""), StringComparison.Ordinal);

    internal static JsonObject Function(string name, string description, JsonObject properties, params string[] required) => new()
    {
        ["type"] = "function",
        ["function"] = new JsonObject
        {
            ["name"] = name, ["description"] = description,
            ["parameters"] = new JsonObject { ["type"] = "object", ["properties"] = properties, ["required"] = new JsonArray([.. required.Select(r => (JsonNode)r)]) },
        },
    };

    /// <summary>The tools: a game's wikis, a wiki's search and a page read in parts; beyond the wikis (D283), Steam's guides and any page.</summary>
    public static JsonArray Tools(bool beyond = false)
    {
        JsonObject Wiki() => new() { ["type"] = "string", ["description"] = "A wiki's id from the list, or a wiki's host («<game>.wiki.gg», or one that wikis() names)" };
        JsonObject Part() => new() { ["type"] = "integer", ["description"] = "1 for the start, then 2, 3…" };
        JsonObject Text(string? description = null) => description is null ? new() { ["type"] = "string" } : new() { ["type"] = "string", ["description"] = description };
        JsonArray tools =
        [
            Function(Wikis, "Which are a game's wikis, as Wikidata names them, and which ones Clipper may read; and its Steam application.", new JsonObject { ["game"] = Text("the game's name") }, "game"),
            Function(Search, "Search one wiki; up to 10 pages with a snippet each.", new JsonObject { ["wiki"] = Wiki(), ["words"] = Text("a few words") }, "wiki", "words"),
            Function(Read, "Read one page of a wiki: its source text, in parts of 12,000 characters.", new JsonObject { ["wiki"] = Wiki(), ["title"] = Text(), ["part"] = Part() }, "wiki", "title"),
        ];
        if (beyond)
        {
            tools.Add(Function(Steam, "Search the Steam Community's guides of a game; up to 10 guides, each with its address.",
                new JsonObject { ["game"] = Text("the game's name"), ["words"] = Text("a few words, as «voice lines»") }, "game", "words"));
            tools.Add(Function(Page, "Read any page by its https address, as text, in parts of 12,000 characters.", new JsonObject { ["address"] = Text("https://…"), ["part"] = Part() }, "address"));
        }
        return tools;
    }

    /// <summary>The conversation's start: the instructions, and my message with the language its names and definitions are written in, after what came before in the conversation
    /// (<see cref="AssistantMemory.ForSearch"/>) when something did.</summary>
    public static List<JsonObject> Start(string message, string language, IReadOnlyList<WikiSite> sites, bool anyWiki, string? before = null) =>
    [
        new() { ["role"] = "system", ["content"] = System(sites, anyWiki) },
        new() { ["role"] = "user", ["content"] = $"{before}{message}\n\n(NAMES AND DEFINITIONS IN {AssistantTongue.AnswerIn(language)}.)" },
    ];

    public static JsonObject Now() => ToolConversation.Now(NowText);

    /// <summary>What makes two looks nearly the same (M7.3's guard): the tool, its site, and its words without case, accents, order or repeats.</summary>
    public static string Shape(string name, string arguments)
    {
        var args = ToolConversation.Arguments(arguments);
        var site = ToolConversation.Text(args?["wiki"]) ?? ToolConversation.Text(args?["game"]) ?? "";
        var words = ToolConversation.Text(args?["words"]) ?? ToolConversation.Text(args?["title"]) ?? ToolConversation.Text(args?["address"]) ?? "";
        var key = AssistantLanguage.Key(words);
        // Each part of a page is a look of its own.
        var part = args?["part"] is JsonValue p && p.TryGetValue<int>(out var n) ? n : 1;
        return name + "\n" + site.Trim().ToLowerInvariant() + "\n" + string.Join(' ', key.Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct().Order(StringComparer.Ordinal)) + "\n" + part;
    }

    /// <summary>D283: I let it go beyond the wikis; it goes on from what it read.</summary>
    public static JsonObject Widened() => ToolConversation.Now(WidenText);

    /// <summary>What a call refused only for now begins with: at the limit, or a tool not given yet. Once I let it, the same call can be made again.</summary>
    public const string NotNow = "Not now: ";

    public const string ResumeText = "(The user lets you make more requests: go on with what you were doing, or answer with what you read.)";

    /// <summary>D283: «Sigue» at the limit.</summary>
    public static JsonObject Resumed() => ToolConversation.Now(ResumeText);

    /// <summary>The model's answer, when it is the JSON asked for: a template with at least one category, or nothing with its reason.</summary>
    public static WebResult? ReadResult(string content)
    {
        if (Json(content) is not { } json) return null;
        try
        {
            var pages = json["pages"] is JsonArray named ? named.Select(p => p is JsonValue v && v.TryGetValue<string>(out var s) ? s.Trim() : "").Where(s => s.Length > 0).ToList() : [];
            if (json["answer"] is JsonValue said && said.TryGetValue<string>(out var answer) && answer.Trim().Length > 0)
                return new WebResult(null, [], pages, null, Answer: answer.Trim());
            // A template that also asks something is a template.
            if (json["categories"] is not JsonArray { Count: > 0 } && json["ask"] is JsonValue asked && asked.TryGetValue<string>(out var ask) && ask.Trim().Length > 0)
                return new WebResult(null, [], [], null, Ask: ask.Trim());
            if (json["nothing"] is JsonValue nothing && nothing.TryGetValue<string>(out var why))
                return new WebResult(null, [], [], why.Trim().Length > 0 ? why.Trim() : "-", WikiAddresses.Elsewhere(ToolConversation.Text(json["where"])),
                    Search: ToolConversation.Text(json["search"]) is { } words && words.Trim().Length is > 0 and <= WordsMaxChars ? words.Trim() : null);
            if (json["categories"] is not JsonArray items) return null;
            var categories = items.OfType<JsonObject>()
                .Select(c => new WebCategory(((string?)c["name"] ?? "").Trim(), ((string?)c["definition"] ?? "").Trim()))
                .Where(c => c.Name.Length > 0).ToList();
            if (categories.Count == 0) return null;
            return new WebResult(((string?)json["name"])?.Trim(), categories, pages, null);
        }
        catch (JsonException) { return null; }
        catch (InvalidOperationException) { return null; }
    }

    /// <summary>The JSON object of an answer, without the thinking or the fence around it; null when there is none.</summary>
    internal static JsonObject? Json(string? content)
    {
        var text = ThinkBlock().Replace(content ?? "", "").Trim();
        text = Fence().Replace(text, "").Trim();
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start) return null;
        try { return JsonNode.Parse(text[start..(end + 1)]) as JsonObject; }
        catch (JsonException) { return null; }
    }

    [GeneratedRegex(@"<think>.*?</think>", RegexOptions.Singleline)]
    private static partial Regex ThinkBlock();

    [GeneratedRegex(@"^```(?:json)?\s*|\s*```$")]
    private static partial Regex Fence();

    // ------------------------------------------------------------------ what a tool gives the model

    /// <summary>A search's results, as the model reads them.</summary>
    public static string Results(IReadOnlyList<WikiHit> hits) =>
        hits.Count == 0 ? "No results." : string.Join('\n', hits.Select(h => $"- {h.Title}: {(h.Snippet.Length > 200 ? h.Snippet[..200] : h.Snippet)}"));

    /// <summary>A page's source without what holds no lines: comments, references, galleries and files.</summary>
    public static string Cleaned(string source)
    {
        var text = Comment().Replace(source.Replace("\r\n", "\n"), "");
        text = Reference().Replace(text, "");
        text = Gallery().Replace(text, "");
        for (var round = 0; round < 3; round++) text = FileLink().Replace(text, "");
        return Blank().Replace(text, "\n\n").Trim();
    }

    public static int Parts(string text) => Math.Max(1, (text.Length + PartChars - 1) / PartChars);

    /// <summary>One part of a page, with its title, licence and place, as the model reads it.</summary>
    public static string Part(string title, string licence, string text, int part)
    {
        var parts = Parts(text);
        var n = Math.Clamp(part, 1, parts);
        var start = (n - 1) * PartChars;
        return $"«{title}» ({licence}), part {n} of {parts}:\n\n{text[start..Math.Min(text.Length, start + PartChars)]}";
    }

    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"<ref[^>/]*/>|<ref[^>]*>.*?</ref>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Reference();

    [GeneratedRegex(@"<gallery[^>]*>.*?</gallery>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Gallery();

    [GeneratedRegex(@"\[\[(?:File|Image|Archivo|Imagen):[^\[\]]*(?:\[\[[^\[\]]*\]\][^\[\]]*)*\]\]", RegexOptions.IgnoreCase)]
    private static partial Regex FileLink();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex Blank();

}

/// <summary>M6.2 (D272, D274): whether a message the first request could not answer goes to the wikis. The first request stays as M8 measured it (its reasons «internet» and «pasted
/// list»); Clipper tells by the message's own words whether it is about a template, its lines or a wiki, as it tells its language and repeated files
/// (<see cref="AssistantRepeatWords"/>). The weather, a download or a result are not.</summary>
internal static partial class AssistantWebWords
{
    // Every pattern reads the message as AssistantLanguage.Key leaves it: lower case, without accents or punctuation.

    /// <summary>A template, its categories, or the lines that make one.</summary>
    // I4: German's words too («Vorlage», «Sätze», «Zitate»).
    [GeneratedRegex(@"\b(?:plantillas?|templates?|categorias?|categories|category|frases?|lineas?|lines?|dialogos?|dialogues?|dialogs?|citas?|quotes?|voicelines?|voice ?lines?|voces|respuestas|responses|callouts?|barks?|quips?|vorlagen?|kategorien?|satze|zeilen?|dialoge?|zitate?|spruche)\b")]
    private static partial Regex Lines();

    /// <summary>What a character says: the words of a template of someone's lines, not of the template itself.</summary>
    [GeneratedRegex(@"\b(?:frases|lineas|lines|dialogos?|dialogues?|citas|quotes|voicelines?|voice ?lines?|voces|barks|quips|callouts|lo que dicen?|lo que diga|what (?:\w+ ){1,4}says?|what (?:\w+ ){1,4}said|satze|zeilen|dialoge|zitate|spruche|was (?:\w+ ){1,4}sagt|was (?:\w+ ){1,4}gesagt)\b")]
    private static partial Regex Said();

    /// <summary>A wiki by name, or a page of one.</summary>
    [GeneratedRegex(@"\b(?:wikis?|wikipedia|fandom|wiki gg)\b")]
    private static partial Regex Wiki();

    /// <summary>The web itself. A list's own words («buscar cobertura», «look up») are not: only where the text is to come from.</summary>
    [GeneratedRegex(@"\b(?:internet|web|online|en linea|en la red|de la red|im netz|aus dem netz)\b")]
    private static partial Regex Web();

    [GeneratedRegex(@"https?://\S+", RegexOptions.IgnoreCase)]
    private static partial Regex Address();

    /// <summary>The joints of a list written in one line: commas, semicolons, and its last «y», «and», «o», «or».</summary>
    [GeneratedRegex(@"[,;]|\s(?:y|e|and|o|u|or)\s", RegexOptions.IgnoreCase)]
    private static partial Regex Joints();

    /// <summary>Whether a message goes to the wikis, given the reason the first request said it cannot answer it.</summary>
    /// <param name="language">I2: the message's language; one with its own words (<see cref="AssistantLanguages"/>) is read by them too.</param>
    public static bool Of(string message, string? reason, string? language = null)
    {
        if (reason is not (AssistantReasons.Internet or AssistantReasons.PastedList)) return false;
        var key = AssistantLanguage.Key(message);
        var address = Address().IsMatch(message);
        if (AssistantLanguages.Of(language) is { } words)
            return reason == AssistantReasons.Internet ? address || words.Lines.IsMatch(key) || Wiki().IsMatch(key)
                : address || Wiki().IsMatch(key) || words.Web.IsMatch(key) || words.Said.IsMatch(key) && !HasList(message);
        // «Busca en la wiki las frases de…», «search the web for more quotes», a page's address: about a template's lines and the web.
        if (reason == AssistantReasons.Internet) return address || Lines().IsMatch(key) || Wiki().IsMatch(key);
        // A template the first request saw as one written from a list: when the message says where to look, or asks for someone's lines and holds no list (D274).
        return address || Wiki().IsMatch(key) || Web().IsMatch(key) || Said().IsMatch(key) && !HasList(message);
    }

    /// <summary>A list in the message itself: three lines or more, or three items or more in one line.</summary>
    public static bool HasList(string message)
    {
        var lines = message.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        if (lines.Count >= 3) return true;
        return lines.Any(l => l.Contains(',', StringComparison.Ordinal) || l.Contains(';', StringComparison.Ordinal) ? Joints().Split(l).Count(p => p.Trim().Length > 0) >= 3 : false);
    }
}
