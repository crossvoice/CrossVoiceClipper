using System.Text.Json;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>I2 (D288): what the assistant reads by its words in the languages other than Spanish, English and German, from
/// <c>assistant-languages.json</c>: the register of its answer lines, a request for a language, the numbers written as words, and the repeated
/// files' and the wikis' topics. Spanish, English and German keep their own tables (<see cref="AssistantTongue"/>, <see cref="AssistantCheck"/>,
/// <see cref="AssistantRepeatWords"/>, <see cref="AssistantWebWords"/>); these are read only for a message in that language, so the measured
/// two read exactly as before. Every word is kept as <see cref="AssistantLanguage.Key"/> leaves it.</summary>
internal sealed class AssistantLanguageWords
{
    public required string Code { get; init; }
    public required string Register { get; init; }
    public required IReadOnlyDictionary<string, string> Numbers { get; init; }
    /// <summary>The same words as the language spells them, in lower case: without its marks «fél», half, is «fel», up, and «sáu», six, is «sau», after.</summary>
    public required IReadOnlyDictionary<string, string> Spelled { get; init; }
    public required IReadOnlySet<string> Around { get; init; }
    public required Regex VerbFirst { get; init; }
    public required Regex NameFirst { get; init; }
    public required Regex Alone { get; init; }
    public required IReadOnlyDictionary<string, string> Names { get; init; }
    public required Regex Files { get; init; }
    public required Regex Repeated { get; init; }
    public required Regex Others { get; init; }
    public required Regex Exclude { get; init; }
    public required Regex Asks { get; init; }
    public required Regex Not { get; init; }
    public required IReadOnlySet<string> Filler { get; init; }
    public required Regex Lines { get; init; }
    public required Regex Said { get; init; }
    public required Regex Web { get; init; }
}

internal static class AssistantLanguages
{
    static readonly Lazy<IReadOnlyDictionary<string, AssistantLanguageWords>> Loaded = new(Load);

    /// <summary>A language's words, or null for Spanish, English, German and a language without them.</summary>
    public static AssistantLanguageWords? Of(string? language) => language is null ? null : Loaded.Value.GetValueOrDefault(language);

    public static IEnumerable<AssistantLanguageWords> All => Loaded.Value.Values;

    sealed record Source(string Register, List<string> AnswerVerbs, List<string> Between, Dictionary<string, List<string>> Names, List<string> Around,
        Dictionary<string, string> Numbers, RepeatSource Repeat, WebSource Web);

    sealed record RepeatSource(List<string> Files, List<string> Repeated, List<string> Twice, List<string> Others, List<string> Exclude, List<string> Asks,
        List<string> Not, List<string> Filler);

    sealed record WebSource(List<string> Lines, List<string> Said, List<string> Web);

    static IReadOnlyDictionary<string, AssistantLanguageWords> Load()
    {
        using var stream = typeof(AssistantLanguages).Assembly.GetManifestResourceStream("CrossVoiceClipper.Engine.assistant-languages.json")
            ?? throw new InvalidOperationException("the assistant's languages are not in the Engine");
        var sources = JsonSerializer.Deserialize<Dictionary<string, Source>>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
        return sources.Where(p => Languages.Find(p.Key) is not null).ToDictionary(p => p.Key, p => Build(p.Key, p.Value));
    }

    static string Keyed(string word) => AssistantLanguage.Key(word);

    /// <summary>Whole words of a list, as Key leaves a message; a list without any never matches.</summary>
    static Regex Any(IEnumerable<string> words)
    {
        var keys = words.Select(Keyed).Where(k => k.Length > 0).Distinct().OrderByDescending(k => k.Length).Select(Regex.Escape).ToList();
        return new Regex(keys.Count == 0 ? "(?!)" : @"(?<![\w])(?:" + string.Join('|', keys) + @")(?![\w])", RegexOptions.CultureInvariant);
    }

    static AssistantLanguageWords Build(string code, Source s)
    {
        // A language's names as this language writes them: its own, English's and Spanish's.
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (who, forms) in s.Names)
            foreach (var form in forms.Select(Keyed).Where(f => f.Length > 0))
                names.TryAdd(form, who == "self" ? code : who);
        string Alternation(IEnumerable<string> words)
        {
            var keys = words.Select(Keyed).Where(k => k.Length > 0).Distinct().OrderByDescending(k => k.Length).Select(Regex.Escape).ToList();
            return keys.Count == 0 ? "(?!)" : "(?:" + string.Join('|', keys) + ")";
        }
        var named = names.Count == 0 ? "(?<named>(?!))" : "(?<named>" + string.Join('|', names.Keys.OrderByDescending(k => k.Length).Select(Regex.Escape)) + ")";
        var verbs = Alternation(s.AnswerVerbs);
        var between = Alternation(s.Between);
        var around = Alternation(s.Around);
        const RegexOptions Options = RegexOptions.CultureInvariant;
        return new AssistantLanguageWords
        {
            Code = code,
            Register = s.Register,
            Spelled = s.Numbers.GroupBy(p => AssistantLanguage.Spelled(p.Key)).ToDictionary(g => g.Key, g => g.First().Value),
            Numbers = s.Numbers.Where(p => Keyed(p.Key).Length > 0).GroupBy(p => Keyed(p.Key)).ToDictionary(g => g.Key, g => g.First().Value),
            Around = s.Around.Concat(s.Between).SelectMany(w => Keyed(w).Split(' ')).Where(w => w.Length > 0).ToHashSet(StringComparer.Ordinal),
            VerbFirst = new Regex(@"(?<![\w])" + verbs + "(?: " + between + ")* " + named + @"(?![\w])", Options),
            NameFirst = new Regex(@"(?<![\w])" + named + "(?: " + between + ")* " + verbs + @"(?![\w])", Options),
            Alone = new Regex("^(?:" + between + " )*" + named + "(?: (?:" + around + "|" + between + "))*$", Options),
            Names = names,
            Files = Any(s.Repeat.Files),
            Repeated = Any(s.Repeat.Repeated.Concat(s.Repeat.Twice)),
            Others = Any(s.Repeat.Others),
            Exclude = Any(s.Repeat.Exclude),
            Asks = Any(s.Repeat.Asks),
            Not = Any(s.Repeat.Not),
            Filler = s.Repeat.Filler.SelectMany(w => Keyed(w).Split(' ')).Where(w => w.Length > 0).ToHashSet(StringComparer.Ordinal),
            Lines = Any(s.Web.Lines),
            Said = Any(s.Web.Said),
            Web = Any(s.Web.Web),
        };
    }

    /// <summary>The language a message in this language asks to be answered in, and whether it asks for nothing else; null when it does not.</summary>
    public static string? Asked(AssistantLanguageWords words, string said, out bool only)
    {
        only = false;
        var match = new[] { words.VerbFirst.Match(said), words.NameFirst.Match(said), words.Alone.Match(said) }.FirstOrDefault(m => m.Success);
        if (match is null) return null;
        only = said.Remove(match.Index, match.Length).Split(' ', StringSplitOptions.RemoveEmptyEntries).All(words.Around.Contains);
        return words.Names[match.Groups["named"].Value];
    }

    /// <summary>What a message in this language is about repeated files, as <see cref="AssistantRepeatWords.Of"/> reads Spanish and English.</summary>
    public static AssistantRepeatWords.Ask Repeats(AssistantLanguageWords words, string key, bool afterRepeats)
    {
        var about = words.Repeated.IsMatch(key) && (words.Files.IsMatch(key) || !words.Others.IsMatch(key));
        if (!words.Exclude.IsMatch(key)) return about ? AssistantRepeatWords.Ask.Question : AssistantRepeatWords.Ask.None;
        if (words.Not.IsMatch(key)) return AssistantRepeatWords.Ask.None;
        if (words.Asks.IsMatch(key)) return about ? AssistantRepeatWords.Ask.Question : AssistantRepeatWords.Ask.None;
        if (about) return AssistantRepeatWords.Ask.Order;
        return afterRepeats && words.Exclude.Replace(key, " ").Split(' ', StringSplitOptions.RemoveEmptyEntries).All(words.Filler.Contains)
            ? AssistantRepeatWords.Ask.Order : AssistantRepeatWords.Ask.None;
    }
}
