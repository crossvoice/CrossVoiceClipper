using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>A rule about files' names and its words, as <see cref="AssistantFileRules"/> reads it.</summary>
internal readonly record struct FileRule(string Which, string Words);

/// <summary>D298 (Technical Architecture §50.2): what the first request understood of a message about files, read from its own English line («ASKED: remove sources ending in [OLD]»). In the
/// measurement that line was right in every order that then went wrong: the model took it for a question, for something not of Clipper, or wrote the files out one by one. Clipper reads
/// the order and its rule from there, and only when it cannot does it ask the model again, for the files alone. The first request's text stays as it was measured.</summary>
internal static partial class AssistantFileWords
{
    const string Name = @"(?:files?|sources?|videos?|episodes?|chapters?|films?|movies?|recordings?|folders?)";
    const string Named = @"(?:names?|titles?|filenames?|file names?)";
    /// <summary>How a rule is said in English, with its words after it. «With X» and «having X» are only a rule when they say that it is in the name.</summary>
    const string Kind = @"(?:(?<starts>start(?:s|ing)?|begin(?:s|ning)?) (?:with|by|in)|(?<ends>end(?:s|ing)?|finish(?:es|ing)?) (?:with|in|by|on)|(?<holds>contain(?:s|ing)?)|(?<has>with|has|have|having))";
    const string InName = @" in (?:the|their|its)(?: file)? " + Named;
    const string Not = @"(?:(?:(?:do|does|is|are) )?not |don't |doesn't |without )";
    const string Several = @"(?:ones|files|sources|videos|episodes|chapters|films|movies|recordings|folders)";
    /// <summary>All the others. «The other one» is a single file.</summary>
    const string Rest = @"(?:(?:all )?(?:of )?(?:the )?(?:rest|others|other " + Several + @")|everything else)";
    const string Goes = @"(?:remove|delete|erase|discard|drop|get rid of|exclude|leave out|set aside)";
    const string KeepOnly = @"(?:(?:only |just )?keep(?: only| just)?|leave (?:only|just))";
    /// <summary>What can come after a rule and changes nothing of it.</summary>
    const string Tail = @"(?:,? (?:(?:and|with|along with|together with|including) )?(?:all )?(?:their|its|the)?(?: )?clips(?: and all| included| too)?|,? (?:from|in|of) (?:the|this|my) project|,? back(?: in)?|,? again|,? too|,? now|,? please)*";

    [GeneratedRegex(@"^(?:please )?(?:(?<remove>remove|delete|erase|discard|drop|get rid of|clear|purge|wipe)|(?<exclude>exclude|leave out|set aside|skip|ignore|omit)|(?<include>include(?: back)?|re-?include|bring back|add back|restore|un-?exclude)|(?<keep>" + KeepOnly + @")) (?<what>.+?)[.!]?$", RegexOptions.IgnoreCase)]
    private static partial Regex Ordered();

    /// <summary>The first thing the order is about, when it is not a file: «delete clips from the new episodes».</summary>
    [GeneratedRegex(@"\b(?:(?<file>" + Name + @"|ones|everything|anything|all but)|(?<other>clips?|characters?|voices?|categor(?:y|ies)|templates?|models?|library|phrases?|lines?|samples?))\b", RegexOptions.IgnoreCase)]
    private static partial Regex About();

    [GeneratedRegex(@"^(?:(?:all|every|any|each|of|the|those|these|project|project's) )*(?:(?:" + Name + @"|ones|everything|anything) ?)?(?<turned>(?:except|but|other than|apart from)(?: for)? (?:(?:the|those|ones|"
        + Name + @") )*)?(?:(?:that|which|whose|with a?|(?:the|their|a) |" + Named + @") ?)*?(?<not>" + Not + @")?" + Kind + @" (?<words>""[^""]+""|.+?)(?<named>" + InName + @")?" + Tail
        + @"(?:,? and (?:(?<remove>remove|delete|erase|discard|drop)|(?<exclude>exclude|leave out|set aside)) " + Rest + Tail + @")?$", RegexOptions.IgnoreCase)]
    private static partial Regex Ruled();

    [GeneratedRegex(@"^(?:the )?(?:file|source|video|episode|film|movie|recording)(?: named| called)? (?<name>.+?)" + Tail + "$", RegexOptions.IgnoreCase)]
    private static partial Regex OneFile();

    /// <summary>A rule in the middle of a question: «how many files start with [OLD]», «whether to delete sources ending in [OLD]».</summary>
    [GeneratedRegex(@"\b(?:" + Name + @"|ones)(?: (?:that|which|whose|with|a|" + Named + @"))* (?<not>" + Not + @")?" + Kind + @" (?<words>.+?)(?<named>" + InName + @")?" + Tail + @"\??$", RegexOptions.IgnoreCase)]
    private static partial Regex Asking();

    /// <summary>What says that some files stay: the order is then about the rest, and never about a file that has what stays. «…and extract the rest» does not.</summary>
    [GeneratedRegex(@"^(?:please )?" + KeepOnly + @"\b|\b(?:except|everything but|but (?:the|those|not|for)|other than|apart from|all (?:(?:of )?(?:the )?" + Several + @" )?but)\b|\b" + Goes + " " + Rest + @"\b|\b"
        + Not + "(?:" + Belongs + @")|\b" + IsNot + @"\b|\bnon-\w", RegexOptions.IgnoreCase)]
    private static partial Regex Keeping();
    const string IsNot = "(?:(?:are|is) not|aren't|isn't)";
    const string Belongs = @"start|begin|end|finish|contain|hav|with|named|called|from|of|about|by|in|match|belong";

    /// <summary>The words of what stays, and what is said before them: «remove folder Serie except Faro 01».</summary>
    [GeneratedRegex(@"^(?:please )?" + KeepOnly + @" (?<stay>.+?)(?:(?:,? (?:and|but|then)(?: then)?|,) " + Goes + @"\b.*)?$"
        + @"|^(?<gone>.*?)\b(?:(?:except|everything but|but not|other than|apart from)(?: for)?|but(?: for)?(?= (?:the|those)\b)|all (?:(?:of )?(?:the )?" + Several + @" )?but) (?<stay>.+)$"
        + @"|^(?<gone>.*?)\b" + Not + "(?<stay>(?:" + Belongs + @").*)$|^(?<gone>.*?)\b" + IsNot + @" (?<stay>.+)$|^(?<gone>.*?)\bnon-(?<stay>\w+)", RegexOptions.IgnoreCase)]
    private static partial Regex Staying();

    /// <summary>A message that says itself how the names are: it does not mean the files of the one before it. «Los que me acabas de decir» says nothing of a name.</summary>
    [GeneratedRegex(@"\b(?:(?<starts>(?:empie\w*|empez\w*|comien\w*) (?:por|con|en)|(?:start|begin)\w* (?:with|by|in))|(?<ends>(?:termin\w*|acab\w*) (?:en|con|por)|(?:ends?|ending|finish\w*) (?:with|in|by|on))"
        + @"|(?<holds>contien\w*|conten\w*|llev(?:a|an|e|en)|contain\w*))\b")]
    private static partial Regex Says();

    /// <summary>Spanish and English for leaving out, and for taking out: a line that says «remove» of a message that only says «deja fuera» is not taken.</summary>
    [GeneratedRegex(@"\b(?:(?<out>exclu\w*|(?:deja|dejar|saca|sacar|aparta|apartar)\w*|leave|set aside)|(?<gone>borr\w*|elimin\w*|quit\w*|suprim\w*|remov\w*|delet\w*|eras\w*|rid|drop\w*|discard\w*))\b")]
    private static partial Regex Done();

    /// <summary>Whether the line says the same as the message, as far as Clipper reads it: the same thing done, and names that start or end so. A message in another language says neither.</summary>
    static bool Agrees(string message, string verb, string which)
    {
        var key = AssistantLanguage.Key(message);
        var (does, says) = (Done().Matches(key), Says().Matches(key));
        bool Only(MatchCollection all, string group) => all.Count > 0 && all.All(m => m.Groups[group].Success);
        return !(verb == AssistantVerbs.FilesRemove && Only(does, "out")) && !(verb == AssistantVerbs.FilesExclude && Only(does, "gone"))
            && !(AssistantFileRules.Plain(which) != AssistantFileRules.Starts && Only(says, "starts")) && !(AssistantFileRules.Plain(which) != AssistantFileRules.Ends && Only(says, "ends"));
    }

    /// <summary>The verb of an order about files, or null when the line is a question or is about something else.</summary>
    /// <param name="names">The project's files: one said by its name alone is a file too.</param>
    /// <param name="found">The rules of the files found before it: «exclude it» is about them.</param>
    public static (string Verb, string? Leave)? Order(string asked, IReadOnlyList<string> names, IReadOnlyList<FileRule>? found = null)
    {
        asked = Plain(asked);
        if (Ordered().Match(asked) is not { Success: true } order) return null;
        var what = Whole(order.Groups["what"].Value);
        if (About().Match(what) is not { Success: true } about ? !(found is { Count: > 0 } && Points(asked, found)) && !Finds(new FileRule(AssistantFileRules.Named, what), names) : about.Groups["other"].Success) return null;
        return order.Groups["remove"].Success ? (AssistantVerbs.FilesRemove, null) : order.Groups["include"].Success ? (AssistantVerbs.FilesExclude, "include")
            : order.Groups["exclude"].Success ? (AssistantVerbs.FilesExclude, "exclude") : Second(what, order.Groups["keep"].Value);
    }

    /// <summary>Whether the line says that it is about files, not only a name that a file has too: «remove music» may be something else.</summary>
    public static bool OfFiles(string asked) => About().Match(asked).Groups["file"].Success;

    /// <summary>«Files without Faro in the name» as «files not with Faro in the name», and without what only says that nothing else is touched: the rest, the clips, the disk.</summary>
    static string Plain(string asked) => Without().Replace(RestStays().Replace(asked, ""), "not with $1$2");
    [GeneratedRegex(@"\bwithout (\S.*?)(" + InName + ")", RegexOptions.IgnoreCase)]
    private static partial Regex Without();

    /// <summary>«…without losing the originals»: not part of which files.</summary>
    static string Whole(string what) => what.Split(" without ", 2) is [var first, var rest] && !Kinds().IsMatch(rest) ? first : what;
    [GeneratedRegex("^" + Kind + @"\b", RegexOptions.IgnoreCase)]
    private static partial Regex Kinds();

    /// <summary>«Keep only these and delete the rest»: what is done is what is said of the rest. With «only» and nothing said, it is not known here; «keep those», alone, orders nothing.</summary>
    [GeneratedRegex(@"\b(?:(?<remove>remove|delete|erase|discard|drop|get rid of)|(?<exclude>exclude|leave out|set aside)) " + Rest + @"\b", RegexOptions.IgnoreCase)]
    private static partial Regex OfTheRest();
    static (string, string?)? Second(string what, string keep) => OfTheRest().Match(what) is not { Success: true } rest ? keep.Contains(' ', StringComparison.Ordinal) ? (AssistantVerbs.FilesExclude, null) : null
        : rest.Groups["remove"].Success ? (AssistantVerbs.FilesRemove, null) : (AssistantVerbs.FilesExclude, "exclude");

    /// <summary>Whether the line says that some files stay. «Remove Faro 01 and keep the rest» only says that no other goes.</summary>
    public static bool Keeps(string asked) => Keeping().IsMatch(Plain(asked));

    [GeneratedRegex(@"(?:,? (?:and|but))? (?:keep(?:ing)?|leav(?:e|ing)|(?:do not |don't |not )(?:touch|remove|delete|exclude)(?:ing)?) " + Rest + @"(?: (?:as (?:they are|is)|alone|in|untouched))?\b"
        + @"|,? (?:and|but) (?:not|keep|leave) (?:its|their|the) clips\b|,? (?:(?:and|but) )?(?:not|don't|do not)(?: (?:delete|remove|erase))?(?: (?:it|them))? (?:from|on|in) (?:(?:the|my|your) )?(?:disk|computer|pc|(?:hard )?drive|original folder)\b", RegexOptions.IgnoreCase)]
    private static partial Regex RestStays();

    /// <summary>An order about files with the files it names, or null when the line does not say it in a way Clipper is sure of: two rules, words that are not in the message, a list.</summary>
    /// <param name="names">The project's files.</param>
    public static AssistantCommand? Read(string asked, string message, IReadOnlyList<string> names)
    {
        asked = Plain(asked);
        if (Order(asked, names) is not { } order || Ordered().Match(asked) is not { Success: true } match) return null;
        var (what, keeps) = (Whole(match.Groups["what"].Value), match.Groups["keep"].Success);
        if (Ruled().Match(what) is { Success: true } ruled && (!ruled.Groups["has"].Success || ruled.Groups["named"].Success))
        {
            // «Keep» without what is done with the rest, and «remove these and delete the rest», say two things or half of one.
            if (keeps != (ruled.Groups["remove"].Success || ruled.Groups["exclude"].Success) || ruled.Groups["turned"].Success && ruled.Groups["not"].Success) return null;
            if (Words(ruled.Groups["words"].Value, message) is not { } words) return null;
            var rule = new FileRule((ruled.Groups["not"].Success != (keeps || ruled.Groups["turned"].Success) ? "not " : "") + KindOf(ruled), words);
            if (!Finds(rule, names))
            {
                // «…starting with the word Faro»; «…with a number», which are no words of a name; «…starting with TMP for me», when some do with fewer of those words.
                var said = words.Split(' ');
                if (Lead().Replace(words, "") is var bare && bare != words && Finds(rule with { Words = bare }, names)) rule = rule with { Words = bare };
                else if (Vague(words) || Enumerable.Range(1, said.Length - 1).Any(n => Finds(rule with { Words = string.Join(' ', said[..n]) }, names))) return null;
            }
            return Agrees(message, order.Verb, rule.Which) ? Command(order, rule) : null;
        }
        var one = OneFile().Match(what);
        if (keeps || Keeps(asked) || Words(one.Success ? one.Groups["name"].Value : what, message) is not { } name) return null;
        // «Remove source Temporada 3», which is not there, is told so; «remove the interview from the sources» names none for sure.
        var named = new FileRule(AssistantFileRules.Named, name);
        return Finds(named, names) || one.Success && name.Any(c => char.IsDigit(c) || char.IsUpper(c)) && !Within().IsMatch(name) ? Command(order, named) : null;
    }

    [GeneratedRegex(@"\b(?:from|in|of|that|which|with)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Within();

    [GeneratedRegex(@"^(?:the |a )?(?:words?|tags?|prefix|suffix|texts?|letters?|labels?|names?) (?=\S)", RegexOptions.IgnoreCase)]
    private static partial Regex Lead();

    static readonly HashSet<string> OfAKind = new(StringComparer.Ordinal)
    {
        "a", "an", "the", "any", "some", "same", "number", "numbers", "digit", "digits", "letter", "letters", "capital", "capitals", "uppercase", "lowercase", "vowel", "consonant", "bracket", "brackets", "parenthesis", "parentheses",
        "symbol", "symbols", "sign", "tag", "tags", "word", "words", "year", "years", "date", "dates", "prefix", "suffix", "text", "name", "names", "it", "them", "that", "this", "those", "these",
    };

    /// <summary>«A number», «the same letter»: a kind of words, not words that a name has.</summary>
    static bool Vague(string words) => words.All(c => char.IsLetter(c) || c == ' ') && AssistantLanguage.Key(words).Split(' ').All(OfAKind.Contains);

    /// <summary>Whether an order the model wrote is to be put right by what its own line says (<see cref="Read"/>): never one that already is that, or that names a file the line may mean in other words.</summary>
    /// <param name="wrote">What it wrote about files: rules, and whole sources by their name.</param>
    public static bool Corrects(AssistantCommand read, IReadOnlyList<FileRule> wrote, string message, IReadOnlyList<string> names)
    {
        var rule = new FileRule(read["which"] ?? AssistantFileRules.Named, read["text"] ?? "");
        if (rule.Which == AssistantFileRules.Named) return !wrote.Any(w => Means(w.Words, rule.Words, Finds(rule, names)));
        bool Same(FileRule w) => w.Which == rule.Which && AssistantLanguage.Key(w.Words) == AssistantLanguage.Key(rule.Words) && message.Contains(w.Words, StringComparison.OrdinalIgnoreCase);
        if (wrote.Any(Same) && wrote.All(w => Same(w) || Has(message, w.Words))) return false;
        // It says less of the same: «Faro», for a line with more words than the name has.
        return Finds(rule, names) || !wrote.All(w => w.Which == rule.Which && Finds(w, names) && $" {AssistantLanguage.Key(rule.Words)} ".Contains($" {AssistantLanguage.Key(w.Words)} ", StringComparison.Ordinal));
    }

    static bool Finds(FileRule rule, IReadOnlyList<string> names) => AssistantFileRules.Of([(AssistantFileRules.Plain(rule.Which), rule.Words)], [.. names.Select(n => (n, n))]).Files.Count > 0;

    /// <summary>The rule a question asks about («which files end with [OLD]»), when it says one; its words are the ones that some file has, if any does.</summary>
    public static FileRule? Asked(string asked, string message, IReadOnlyList<string> names)
    {
        if (Asking().Match(Plain(asked)) is not { Success: true } match || !match.Groups["starts"].Success && !match.Groups["ends"].Success && !match.Groups["named"].Success) return null;
        var which = (match.Groups["not"].Success ? "not " : "") + KindOf(match);
        FileRule? first = null;
        // «…starting with [OLD] loses their clips»: the longest start of it that is in the message and in a file's name.
        var words = match.Groups["words"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var n = words.Length; n > 0; n--)
        {
            var some = string.Join(' ', words[..n]);
            // «A number» is not «a», which would find «Arena».
            if (n < words.Length && (Vague(some) || some.Length <= 2 && some.All(char.IsLetter)) || Words(some, message) is not { } said) continue;
            first = new FileRule(which, said);
            if (Finds(first.Value, names)) return first;
            if (Lead().Replace(said, "") is var bare && bare != said && Finds(new FileRule(which, bare), names)) return new FileRule(which, bare);
        }
        return first is { } none && Vague(none.Words) ? null : first;
    }

    static string KindOf(Match match) => match.Groups["starts"].Success ? AssistantFileRules.Starts : match.Groups["ends"].Success ? AssistantFileRules.Ends : AssistantFileRules.Holds;

    /// <summary>The same rule turned round: the ones that stay for the ones that go.</summary>
    public static FileRule Turn(FileRule rule) => rule with { Which = AssistantFileRules.Turned(rule.Which) ? AssistantFileRules.Plain(rule.Which) : "not " + rule.Which };

    public static AssistantCommand Command((string Verb, string? Leave) order, params IReadOnlyList<FileRule> rules)
    {
        AssistantCommand One(FileRule rule)
        {
            var values = new Dictionary<string, string> { ["which"] = rule.Which, ["text"] = rule.Words };
            if (order.Verb == AssistantVerbs.FilesExclude) values["leave"] = order.Leave ?? "exclude";
            return new AssistantCommand(order.Verb, values, new HashSet<string>());
        }
        return One(rules[0]) with { Also = [.. rules.Skip(1).Select(One)] };
    }

    /// <summary>The rules of an order about files.</summary>
    public static IReadOnlyList<FileRule> Rules(AssistantCommand command) => [.. new[] { command }.Concat(command.Also).Select(c => new FileRule(c["which"] ?? AssistantFileRules.Named, c["text"] ?? ""))];

    // ------------------------------------------------------------------ the words

    static readonly char[] Around = ['"', '\'', '«', '»', '“', '”', '‘', '’', '`', ',', '.', ';', ':', '?', '!', '¿', '¡', '、', '。', '，', '？', '！', '؟', '،'];

    /// <summary>Some words as the message has them, with their signs: the model's line may say OLD for [OLD]. Null when the message does not have them, or they join two things.</summary>
    static string? Words(string words, string message)
    {
        words = words.Trim().Trim(Around).Trim();
        var key = AssistantLanguage.Key(words);
        if (words.Length == 0 || Joins().IsMatch(words)) return null;
        var said = message.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        string? alike = null;
        for (var from = 0; key.Length > 0 && from < said.Length; from++)
            for (var to = from + 1; to <= said.Length && to - from <= 12; to++)
            {
                var some = string.Join(' ', said[from..to]).Trim(Around).Trim();
                // Just as the line has them, before others that only sound the same: «the old ones, the files ending with [OLD]».
                if (some.Equals(words, StringComparison.OrdinalIgnoreCase)) return some;
                if (some.Length > 0 && AssistantLanguage.Key(some) == key) alike ??= some;
            }
        if (alike is not null) return alike;
        // Chinese, Japanese or Thai, without spaces; or a word with an ending of the language stuck to it.
        return message.Contains(words, StringComparison.OrdinalIgnoreCase) ? words : null;
    }

    [GeneratedRegex(@"\b(?:and|or|but|nor)\b|,", RegexOptions.IgnoreCase)]
    private static partial Regex Joins();

    /// <summary>Whether a message has some word of these, so it names them itself. «3» is in «Faro 03.mkv»; a word of any sentence («de», «the») does not count.</summary>
    public static bool Has(string message, string words)
    {
        var tokens = Tokens(message).ToHashSet();
        return Tokens(AssistantFileRules.Stem(words)).Any(t => (t.Length > 2 && !Little.Contains(t) || t.Any(char.IsDigit) || t.Any(c => c > '\u02ff')) && tokens.Contains(t));
    }

    static readonly HashSet<string> Little = new(StringComparer.Ordinal)
    {
        "the", "and", "for", "from", "with", "that", "this", "all", "los", "las", "una", "uno", "del", "con", "por", "para", "que", "les", "des", "une", "der", "die", "das", "und", "ein", "eine",
    };

    /// <summary>The words of a text, a number without its first zeros.</summary>
    static string[] Tokens(string text) => [.. AssistantLanguage.Key(text).Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(t => t.All(char.IsDigit) ? t.TrimStart('0') : t)];

    public static bool SaysRule(string message) => Says().IsMatch(AssistantLanguage.Key(message));

    /// <summary>The words an order can have when it only points at the files said before it: «exclude those», «delete the files found, with their clips».</summary>
    static readonly HashSet<string> Pointing = new(StringComparer.Ordinal)
    {
        "please", "remove", "delete", "erase", "discard", "drop", "get", "rid", "exclude", "leave", "out", "set", "aside", "skip", "ignore", "omit", "include", "bring", "back", "add", "restore", "re", "them", "it",
        "that", "this", "those", "these", "the", "all", "both", "of", "file", "files", "source", "sources", "video", "videos", "episode", "episodes", "one", "ones", "found", "listed", "mentioned", "shown", "named",
        "matching", "previous", "earlier", "same", "just", "with", "their", "its", "and", "clips", "clip", "from", "in", "project", "now", "again", "too", "instead", "removing", "excluding", "deleting", "said",
        "told", "you", "me", "i", "which", "whose", "are", "were", "name", "names",
    };

    /// <summary>The words of the kind of rule that found them: «exclude the file ending with [OLD]», after asking which one does.</summary>
    static IEnumerable<string> SaysKind(string which) => AssistantFileRules.Plain(which) switch
    {
        AssistantFileRules.Starts => ["start", "starts", "starting", "begin", "begins", "beginning"],
        AssistantFileRules.Ends => ["end", "ends", "ending", "finish", "finishes", "finishing"],
        AssistantFileRules.Holds => ["contain", "contains", "containing", "have", "has", "having"],
        _ => [],
    };

    /// <summary>«Those [OLD] files»: the ones said before, though it says a word of theirs.</summary>
    public static bool Those(string asked) => Pointed().IsMatch(asked);
    [GeneratedRegex(@"\b(?:those|these|them|that|this|it)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Pointed();

    /// <summary>And when the files said before are the ones that stay: «keep those and delete the rest».</summary>
    static readonly HashSet<string> OfStaying = new(StringComparer.Ordinal) { "keep", "only", "rest", "other", "others", "everything", "else", "except", "but", "for", "apart", "than" };

    /// <summary>Whether the line only points at files said before, besides the words of the rule that found them.</summary>
    public static bool Points(string asked, IReadOnlyList<FileRule> found)
    {
        var words = found.SelectMany(r => AssistantLanguage.Key(r.Words).Split(' ').Concat(SaysKind(r.Which))).ToHashSet();
        if (Keeps(asked)) words.UnionWith(OfStaying);
        return AssistantLanguage.Key(asked).Split(' ', StringSplitOptions.RemoveEmptyEntries).All(w => Pointing.Contains(w) || words.Contains(w));
    }

    /// <summary>«The second one», «the longest»: some of the files said before, not all of them.</summary>
    public static bool Picks(string asked) => Picking().IsMatch(asked);
    [GeneratedRegex(@"\b(?:first|second|third|fourth|fifth|last|latest|other one|(?:one|some|any|half|most) of|oldest|newest|largest|biggest|smallest|longest|shortest|\d+(?:st|nd|rd|th))\b", RegexOptions.IgnoreCase)]
    private static partial Regex Picking();

    /// <summary>Whether a name the model wrote can be the one the line says: «Tráiler» for «Trailer», «S01E02» for «episode 2», and never «Temporada 1» for «Temporada 3». With no word of it, it can be a
    /// translation («Snow White» for «Blancanieves»), unless there is a file with the name that the line says.</summary>
    public static bool Means(string wrote, string says, bool there)
    {
        static HashSet<string> Numbers(string text) => [.. Digits().Matches(text).Select(m => m.Value.TrimStart('0'))];
        return Numbers(says).IsSubsetOf(Numbers(wrote)) && (!there || Has(wrote, says) || !says.Any(char.IsLetter));
    }
    [GeneratedRegex(@"\d+")]
    private static partial Regex Digits();

    // ------------------------------------------------------------------ what stays

    /// <summary>What an order about «the rest» says that stays, by the places of the project's files.</summary>
    /// <param name="Files">The files that stay, as far as Clipper reads them in the line.</param>
    /// <param name="Parts">How many things it says that stay, and whether some of them is none that a file has («the good ones»).</param>
    /// <param name="Some">It takes out only some files and leaves one of those («Faro 01 and 02 but not 03»), not all the others.</param>
    /// <param name="Within">The files of the one folder it takes them from, when it says one.</param>
    public sealed record Stay(HashSet<int> Files, int Parts, bool Unsure, bool Some, HashSet<int>? Within);

    const string Noise = @"(?:the|those|these|all|any|only|just|both|for|that|which|whose|are|is|a|an|ones|from|of|about|by|in|called|matching|belonging|to|" + Name + "|" + Named + ")";
    [GeneratedRegex("^(?:" + Noise + " )*" + Kind + @" (?<words>.+?)(?:" + InName + ")?$", RegexOptions.IgnoreCase)]
    private static partial Regex Rule();
    [GeneratedRegex("^(?:" + Noise + @"(?: |$))+|(?: (?:ones|only|just|" + Name + "))+$", RegexOptions.IgnoreCase)]
    private static partial Regex Noises();
    [GeneratedRegex(@",? (?:and|or|nor) |, ?", RegexOptions.IgnoreCase)]
    private static partial Regex Between();
    [GeneratedRegex(Tail + "$", RegexOptions.IgnoreCase)]
    private static partial Regex Tails();

    /// <summary>What is said of all of them, before what stays: «remove all the files of the project except…».</summary>
    static readonly HashSet<string> Everything = new(StringComparer.Ordinal)
    {
        "please", "remove", "delete", "erase", "discard", "drop", "get", "rid", "exclude", "leave", "out", "set", "aside", "skip", "ignore", "omit", "clear", "purge", "wipe", "include", "back", "all", "every", "everything", "any",
        "anything", "each", "of", "the", "those", "these", "ones", "file", "files", "source", "sources", "video", "videos", "episode", "episodes", "chapter", "chapters", "film", "films", "movie", "movies", "recording", "recordings",
        "folder", "folders", "project", "s", "from", "in", "this", "my", "that", "which", "whose", "are", "is", "do", "does", "with", "name", "names", "and",
    };

    /// <param name="found">The files found for the question before it: «delete the others» is all but those.</param>
    public static Stay Stays(string asked, IReadOnlyList<(string Name, string? Folder)> files, IReadOnlyList<FileRule>? found)
    {
        var match = Staying().Match(Plain(asked));
        var parts = Tails().Replace(match.Groups["stay"].Value.TrimEnd('.', '!'), "") is { Length: > 0 } stay
            ? Kept(stay, files) is { Count: > 0 } whole ? [whole] : Parts(stay).Select(p => Kept(p, files)).OfType<HashSet<int>>().ToList() : [];
        if (parts.Count == 0 && found is { Count: > 0 })
            parts = [[.. AssistantFileRules.Of([.. found.Select(r => (r.Which, r.Words))], [.. files.Select((f, i) => (f.Name, i))]).Files]];
        var gone = string.Join(' ', Tokens(match.Groups["gone"].Value).Where(t => !Everything.Contains(t)));
        HashSet<int> within = gone.Length == 0 ? [] : InFolder(gone, files);
        return new Stay([.. parts.SelectMany(p => p)], parts.Count, parts.Count == 0 || parts.Any(p => p.Count == 0), gone.Length > 0, within.Count > 0 ? within : null);
    }

    /// <summary>What stays, one by one: «Faro 01 and 02» are «Faro 01» and «Faro 02».</summary>
    static IEnumerable<string> Parts(string stay)
    {
        var before = "";
        foreach (var part in Between().Split(stay).Select(p => p.Trim()).Where(p => p.Length > 0))
        {
            var number = part.All(char.IsDigit);
            yield return number ? before + part : part;
            if (!number) before = part.Any(char.IsDigit) ? part.TrimEnd("0123456789".ToCharArray()) : "";
        }
    }

    /// <summary>The line with «sources without Faro» said as «not with Faro in the name», when some file or folder has it: «without clips» is not about a name.</summary>
    public static string OfNames(string asked, IReadOnlyList<(string Name, string? Folder)> files) => Lacking().Replace(Plain(asked), m =>
        Kept(m.Groups["words"].Value, files) is { Count: > 0 } ? $"not with {m.Groups["words"].Value} in the name" : m.Value);
    [GeneratedRegex(@"\bwithout (?<words>[^,]+?)(?=,| and |$)", RegexOptions.IgnoreCase)]
    private static partial Regex Lacking();

    static HashSet<int> InFolder(string name, IReadOnlyList<(string Name, string? Folder)> files) =>
        [.. Enumerable.Range(0, files.Count).Where(i => files[i].Folder is { } folder && string.Join(' ', Tokens(folder)) == string.Join(' ', Tokens(name)))];

    /// <summary>The files a part of what stays means: by a rule, a folder, a file's own name or the ones with those words; none when nothing is so, and null when it says nothing («those»).</summary>
    static HashSet<int>? Kept(string part, IReadOnlyList<(string Name, string? Folder)> files)
    {
        HashSet<int> Where(Func<string, bool> so) => [.. Enumerable.Range(0, files.Count).Where(i => so(files[i].Name))];
        part = part.Trim();
        if (Rule().Match(part) is { Success: true } rule)
            return [.. AssistantFileRules.Of([(KindOf(rule), rule.Groups["words"].Value.Trim(Around).Trim())], [.. files.Select((f, i) => (f.Name, i))]).Files];
        var words = Noises().Replace(part, "").Trim().Trim(Around).Trim();
        if (words.Length == 0) return null;
        if (InFolder(words, files) is { Count: > 0 } folder) return folder;
        if (Where(n => AssistantFileRules.Is(n, words)) is { Count: > 0 } itself) return itself;
        var key = $" {string.Join(' ', Tokens(words))} ";
        return Where(n => $" {string.Join(' ', Tokens(n))} ".Contains(key, StringComparison.Ordinal));
    }

    // ------------------------------------------------------------------ what the answer is told

    const int MostTold = 40;

    /// <summary>What goes with a question about the files whose names are so: Clipper's own look at them. A look of the model's found none that ends with «[OLD]», since a name has its extension
    /// after it. Nothing when no file is so: the model says it by itself.</summary>
    public static string Told(FileRule rule, IReadOnlyList<string> files) => files.Count == 0 ? ""
        : $"\n\n(Clipper has looked at the names of this project's files, without their extension, which nobody counts. The ones {Meant(rule.Which)} «{rule.Words}» are {files.Count}: "
            + string.Join(", ", files.Take(MostTold).Select(f => $"«{f}»")) + (files.Count > MostTold ? ", …" : "") + ". No other one is.)";

    static string Meant(string which) => AssistantFileRules.Turned(which) ? "not " + AssistantFileRules.Plain(which) : which;

    // ------------------------------------------------------------------ the request for the files alone

    const string System = """
        Somebody is using CrossVoice Clipper, a program that cuts characters' voice clips out of the files of a project (videos and audio, which they may call sources, episodes or videos). Their message tells
        it to do something with some of those files. Write what they order, one command per line and nothing else:

        remove files <which>: take them out of the project, when they say remove, delete, erase or get rid of them
        exclude files <which>: leave them out without deleting them, when they say exclude, leave out, set aside or do not use
        include files <which>: use again files that were excluded

        <which> is one of:
        named "a file's name", one line for each file they name, copied from FILES; for a whole folder, the folder's name
        starting with "words", ending with "words" or containing "words": one line for all the files whose names are so
        not starting with "words", not ending with "words" or not containing "words": one line for all the others

        - When they say which files stay («keep only…», «all but…», «everything except…», «the rest»), write one line with not and the words of the files that stay. Never write the others one by one.
        - With «in the name» or nothing said of where, it is containing.
        - The words are theirs, with their signs: [RAW], not RAW.
        - An order said politely («can you delete…?», «could you…?») is an order.
        - When they speak of some files of one folder, name them one by one, as they are under it in FILES: a rule is for every folder.
        - «Those», «the others»: look at their message before.
        - Answer only none when they do not order it (they ask how it is done, whether it can be, what would happen, how many or which), when it is not about files, or when it does not say which files.

        Examples, from another project:
        «quédate solo con los de Baker y borra lo demás»
        remove files not containing "Baker"
        «would you get rid of the ones that finish in [RAW]?»
        remove files ending with "[RAW]"
        «aparta todo menos lo que empiece por Baker»
        exclude files not starting with "Baker"
        «quita el vídeo Baker 1 y el 2»
        remove files named "Baker 1.mkv"
        remove files named "Baker 2.mkv"
        «can loose files be deleted?»
        none
        """;

    const string Lines = """
        root ::= "none" | line ( "\n" line ){0,29}
        line ::= ( "remove" | "exclude" | "include" ) " files " ( "named" | ( "not " )? ( "starting with" | "ending with" | "containing" ) ) " \"" [^"\n]{1,160} "\""

        """;

    /// <summary>What the names may take, in characters: it fits the smallest context (4,096 tokens) with the message. One of Japanese or Cyrillic takes the room of three.</summary>
    const int NamesChars = 4_500, MessageChars = 1_500;
    static int Size(string text) => text.Sum(c => c > '\u02ff' ? 3 : 1);

    /// <summary>What an order about files asks: that they go, that they stay and are not extracted, one for some and the other for others, or nothing of it in their words («yes, do it»).</summary>
    public const string Remove = "remove", Exclude = "exclude", Both = "both", Unclear = "unclear";

    const string ActionSystem = """
        A person has files (videos, episodes, audio) in a project of a program that makes voice clips from them. They ask, in any language, to do something with some of those files. Say which of these it is.

        remove: they want them out of the project, gone: remove, delete, erase, take out, take away, throw out, get rid of, clear out, drop them; or they say that they do not want them, that they are of no use or in the way, and to take them out.
        exclude: they stay in the project and only are not extracted: exclude, skip, ignore, leave out, set aside, do not extract, do not process, do not use them, no clips from them; or they say not to delete them.
        both: they ask to remove some files and to exclude other ones, in the same message.
        unclear: they only agree or say to go on (yes, do it, go ahead), and their message before does not ask to remove or to exclude anything either.

        Taking them out of the project, off the project or off the list is remove. Leaving them out of the extraction, or without extracting, is exclude. Only what they ask of the files counts: deleting or rejecting clips says nothing about the files.
        Reply only with remove, exclude, both or unclear.
        """;

    /// <summary>D303: whether files are to be removed or only excluded, asked apart when the model that looks at the project orders an exclusion: in the phrases nobody had seen, «take the ones in English out of the
    /// project» became one in Spanish, French and Portuguese.</summary>
    public static AssistantForm ActionForm(string message, string before) => new(AssistantForm.FileAction,
        [new("system", ActionSystem), new("user", (before.Length > 0 ? $"Their message before: «{AssistantChat.Cut(before, 300)}»\n" : "") + $"Their message: «{AssistantChat.Cut(message, AssistantLanguage.QuestionMaxChars)}»")], 0, 4,
        Grammar: $"root ::= \"{Remove}\" | \"{Exclude}\" | \"{Both}\" | \"{Unclear}\"\n");

    /// <summary>The request for the files of an order that the first request understood and did not write well: its forms alone, held by a grammar.</summary>
    /// <param name="before">What I wrote before it.</param>
    /// <param name="files">The project's files, each with its folder, or null for one added on its own.</param>
    public static AssistantForm Form(string message, string asked, string? before, IReadOnlyList<(string Name, string? Folder)> files)
    {
        var room = NamesChars;
        // The ones the message has some word of go first when they do not all fit.
        var fit = files.OrderByDescending(f => Has(message, f.Name)).TakeWhile(f => (room -= Size(f.Name) + 1) >= 0).ToHashSet();
        List<string> listed = [.. files.Where(fit.Contains).GroupBy(f => f.Folder).SelectMany(g => g.Select(f => f.Name).Prepend(g.Key is null ? "On their own:" : $"Folder «{g.Key}»:"))];
        return new AssistantForm(AssistantForm.Files,
        [
            new("system", System),
            new("user", $"FILES{(fit.Count < files.Distinct().Count() ? $" (some of {files.Count})" : "")}\n{string.Join('\n', listed)}\nEND\n\n"
                + (before is { Length: > 0 } ? $"Their message before: «{AssistantChat.Cut(before, 300)}»\n" : "") + $"In short: {asked}\nTheir message: «{AssistantChat.Cut(message, MessageChars)}»"),
        ], 0, 700, Grammar: Lines);
    }

    /// <summary>What it answered: one command for each thing done, or none when it says that the message orders nothing about files, or when it wrote something nobody said: a file whose name has no
    /// word of mine and whose folder I did not name («the longest one» is not for it to choose), or a rule with words that no file has either.</summary>
    /// <param name="said">What I wrote in this message and before it.</param>
    public static IReadOnlyList<AssistantCommand> Written(string content, string said, IReadOnlyList<(string Name, string? Folder)> files)
    {
        List<AssistantCommand> lines = [.. content.Split('\n').Select(l => AssistantLanguage.ReadCommand(l.Trim())).OfType<AssistantCommand>()];
        List<string> names = [.. files.Select(f => f.Name)];
        return lines.All(l => l["text"] is { Length: > 0 } words && (Said(said, words) || (l["which"] == AssistantFileRules.Named
            ? files.Any(f => AssistantLanguage.Key(f.Name) == AssistantLanguage.Key(words) && f.Folder is not null && Said(said, f.Folder))
            : Finds(new FileRule(l["which"] ?? "", words), names)))) ? lines : [];
    }

    /// <summary>Whether I said some of these words, also stuck to others, as Chinese and Japanese write them.</summary>
    public static bool Said(string said, string words) => Has(said, words) || said.Contains(words, StringComparison.OrdinalIgnoreCase);
}
