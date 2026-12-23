using System.Globalization;
using System.Text;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>D298 (Technical Architecture §50): which files of a project an order names: one by its name, or the ones whose name starts, ends or holds some words, each also turned
/// round («the ones that do not start with…»). The model only writes the rule; Clipper finds the files, so the card never lists one the rule does not take.</summary>
internal static class AssistantFileRules
{
    const string Not = "not ";
    public const string Named = "named", Starts = "starting with", Ends = "ending with", Holds = "containing", NotStarts = Not + Starts, NotEnds = Not + Ends, NotHolds = Not + Holds;
    public static readonly IReadOnlyList<string> All = [Named, Starts, Ends, Holds, NotStarts, NotEnds, NotHolds];

    /// <summary>A rule turned round («not starting with»), and the one it turns.</summary>
    public static bool Turned(string rule) => rule.StartsWith(Not, StringComparison.Ordinal);
    public static string Plain(string rule) => Turned(rule) ? rule[Not.Length..] : rule;

    /// <summary>What a rule finds: <c>Nothing</c>, no file is so (for a rule turned round, no file has its words); <c>Every</c>, a rule turned round whose words all of them have;
    /// <c>Several</c>, a name that more than one file could mean, so none is taken.</summary>
    public enum Outcome { Taken, Nothing, Every, Several }

    /// <summary>The files of an order, and what each of its rules found. The rules add up, except the ones turned round, which only take files away: «all but the ones with 3 and the ones
    /// with 5» leaves both out. One of those whose words are in no file takes nothing in all: with a word written wrong it would take every file.</summary>
    public static (IReadOnlyList<T> Files, IReadOnlyList<Outcome> Found) Of<T>(IReadOnlyList<(string Rule, string Words)> rules, IReadOnlyList<(string Name, T File)> files)
    {
        var found = new List<Outcome>();
        var taken = new HashSet<int>();
        var away = new HashSet<int>();
        foreach (var (rule, words) in rules)
        {
            var (those, several) = rule == Named ? One(words, files) : (Matching(Plain(rule), words, files), false);
            found.Add(several ? Outcome.Several : those.Count == 0 ? Outcome.Nothing : Turned(rule) && those.Count == files.Count ? Outcome.Every : Outcome.Taken);
            (Turned(rule) ? away : taken).UnionWith(those);
        }
        var turnedRound = rules.Select(r => Turned(r.Rule)).ToList();
        if (found.Contains(Outcome.Several) || turnedRound.Where((t, i) => t && found[i] == Outcome.Nothing).Any()) return ([], found);
        if (turnedRound.All(t => t)) taken = [.. Enumerable.Range(0, files.Count)];
        return ([.. taken.Where(i => !away.Contains(i)).Order().Select(i => files[i].File)], found);
    }

    /// <summary>Whether a file has just this name, with or without its extension: before a source whose name only looks like it.</summary>
    public static bool Is(string name, string words) => Fold(name) == Fold(words.Trim()) || Fold(Stem(name)) == Fold(words.Trim());

    /// <summary>The file a name means: the same one, with or without its extension; else the same but for signs; else the only one with those words, or that starts with them. The same file
    /// name in two folders is the same name: both are on the card, each with its folder.</summary>
    static (HashSet<int> Those, bool Several) One<T>(string words, IReadOnlyList<(string Name, T File)> files)
    {
        var key = AssistantLanguage.Key(words);
        if (key.Length == 0) return ([], false);
        foreach (var takes in new Func<string, bool>[]
        {
            name => Fold(name) == Fold(words.Trim()), name => Is(name, words), name => AssistantLanguage.Key(name) == key || AssistantLanguage.Key(Stem(name)) == key,
            name => $" {AssistantLanguage.Key(name)} ".Contains($" {key} ", StringComparison.Ordinal) || key.Length >= 4 && Begins(AssistantLanguage.Key(name), key),
        })
        {
            var those = Enumerable.Range(0, files.Count).Where(i => takes(files[i].Name)).ToHashSet();
            if (those.Count > 0) return those.Select(i => Fold(files[i].Name)).Distinct().Count() > 1 ? ([], true) : (those, false);
        }
        return ([], false);

        // «Ep 1» is not «Ep 10».
        static bool Begins(string name, string key) => name.StartsWith(key, StringComparison.Ordinal) && !(char.IsDigit(key[^1]) && name.Length > key.Length && char.IsDigit(name[key.Length]));
    }

    /// <summary>The places of the files a rule takes. Words that start or end with a sign («[ES]», «C++», «(1)») are looked for just so, since without it they would say something else; for the
    /// rest, capitals, accents and signs do not count.</summary>
    static HashSet<int> Matching<T>(string rule, string words, IReadOnlyList<(string Name, T File)> files)
    {
        words = words.Trim();
        if (words.Length == 0) return [];
        HashSet<int> Where(Func<string, string> read, string asked) => asked.Length == 0 ? [] : [.. Enumerable.Range(0, files.Count).Where(i =>
        {
            var name = read(Part(files[i].Name, words));
            return rule switch
            {
                Starts => name.StartsWith(asked, StringComparison.Ordinal),
                Ends => name.EndsWith(asked, StringComparison.Ordinal),
                _ => name.Contains(asked, StringComparison.Ordinal),
            };
        })];
        var exact = Where(Fold, Fold(words));
        return exact.Count > 0 && words.Any(Sign) || Sign(words[0]) || Sign(words[^1]) ? exact : Where(AssistantLanguage.Key, AssistantLanguage.Key(words));
    }

    static bool Sign(char c) => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c)
        && CharUnicodeInfo.GetUnicodeCategory(c) is not (UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark);

    /// <summary>The part of a name a rule looks at: without its extension, or «4» would take every .mp4; with it when the rule names it («.mp4», «mkv», «720p.mkv»).</summary>
    static string Part(string name, string words)
    {
        var stem = Stem(name);
        var extension = name[stem.Length..];
        return extension.Length > 0 && (words.EndsWith(extension, StringComparison.OrdinalIgnoreCase) || words.Equals(extension[1..], StringComparison.OrdinalIgnoreCase)) ? name : stem;
    }

    /// <summary>A name without a video's or audio's extension; a link's title has none, and may have a dot of its own.</summary>
    public static string Stem(string name) => MediaFiles.IsMedia(name) ? name[..^Path.GetExtension(name).Length] : name;

    /// <summary>A name to compare with its signs: lowercase and without Latin, Greek or Cyrillic accents.</summary>
    static string Fold(string text) => string.Concat(text.Normalize(NormalizationForm.FormD).Where(c => c is < '\u0300' or > '\u036f')).Normalize(NormalizationForm.FormC).ToLowerInvariant();
}
