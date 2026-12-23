using System.Text.RegularExpressions;
using System.Xml.Linq;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Infrastructure.Guide;

/// <summary>M7.1: the names on the screen, from the catalogs the clients show (D10), embedded in the Engine: whether a button or a page the assistant names exists,
/// and what a name of one language reads in the other. The Engine still sends keys; it never words the interface from here.</summary>
internal sealed partial class ScreenNames
{
    /// <summary>A name on the screen is short; a longer text of the catalogs is a sentence.</summary>
    const int NameMaxChars = 70;

    static readonly Lazy<ScreenNames> Loaded = new(() => new ScreenNames());
    public static ScreenNames Current => Loaded.Value;

    readonly System.Collections.Concurrent.ConcurrentDictionary<string, Dictionary<string, string>> _texts = new(StringComparer.Ordinal);
    readonly Dictionary<string, HashSet<string>> _exact = [];
    /// <summary>The names with a value in them («Es {name}»), as patterns.</summary>
    readonly List<(string Language, Regex Form)> _forms = [];
    /// <summary>A name of a language and the ones of the other with the same key.</summary>
    readonly Dictionary<(string Language, string Name), HashSet<string>> _others = [];

    [GeneratedRegex(@"\{[A-Za-z]+\}")]
    private static partial Regex Value();

    ScreenNames()
    {
        var texts = new[] { Languages.Spanish, Languages.English }.ToDictionary(l => l, Read);
        foreach (var (language, catalog) in texts)
        {
            _texts[language] = catalog;
            var names = _exact[language] = new HashSet<string>(StringComparer.Ordinal);
            var forms = new HashSet<string>(StringComparer.Ordinal);
            var other = texts[language == Languages.Spanish ? Languages.English : Languages.Spanish];
            foreach (var (key, text) in catalog)
            {
                if (text.Length is 0 or > NameMaxChars) continue;
                var name = AssistantLanguage.Key(Value().Replace(text, " "));
                if (Value().IsMatch(text))
                {
                    // One that starts with its value («{count} clips», «{name} copia») would take anything that ends so for a name («Unir clips»).
                    // The guide, which writes a value as N, can name it whole («N could not be downloaded»).
                    if (text[0] == '{' && name.Length > 0) names.Add("n " + name);
                    if (text[0] == '{' || name.Length < 2) continue;
                    var form = string.Join("(?:.+)", Value().Split(text).Select(p => AssistantLanguage.Key(p)).Select(p => p.Length == 0 ? "" : " " + Regex.Escape(p).Replace("\\ ", " ") + " "));
                    if (forms.Add(form)) _forms.Add((language, new Regex("^" + form + "$", RegexOptions.CultureInvariant)));
                }
                if (name.Length == 0) continue;
                names.Add(name);
                if (!other.TryGetValue(key, out var there) || Value().IsMatch(text)) continue;
                if (!_others.TryGetValue((language, name), out var same)) _others[(language, name)] = same = new HashSet<string>(StringComparer.Ordinal);
                same.Add(there);
            }
        }
    }

    static Dictionary<string, string> Read(string language)
    {
        using var stream = typeof(ScreenNames).Assembly.GetManifestResourceStream($"CrossVoiceClipper.Engine.Strings.{language}.xml") ?? throw new InvalidOperationException("the catalogs are not in the Engine");
        return XDocument.Load(stream).Root!.Elements("data").ToDictionary(d => (string)d.Attribute("name")!, d => ((string?)d.Element("value") ?? "").Trim());
    }

    /// <summary>A name of the interface by its key. I4: in any language Clipper ships, read the first time it is asked for; a key its catalog lacks is its
    /// English, as the clients show it.</summary>
    public string Text(string language, string key) =>
        Catalog(language).GetValueOrDefault(key) ?? Catalog(Languages.English).GetValueOrDefault(key, key);

    Dictionary<string, string> Catalog(string language) =>
        _texts.GetOrAdd(Languages.IsSupported(language) ? language : Languages.English, Read);

    /// <summary>I4: the names a language's screen has, as <see cref="Knows(string, string)"/> reads them; Spanish and English are built at start.</summary>
    HashSet<string> Exact(string language)
    {
        lock (_exact)
        {
            if (_exact.TryGetValue(language, out var known)) return known;
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var text in Catalog(language).Values)
            {
                if (text.Length is 0 or > NameMaxChars) continue;
                var name = AssistantLanguage.Key(Value().Replace(text, " "));
                if (name.Length == 0) continue;
                if (!Value().IsMatch(text)) names.Add(name);
                // A name with a value in it («Approva i {count} frammenti»), which the guide writes N, as at the start for Spanish and English.
                else if (text[0] == '{') names.Add("n " + name);
                else if (name.Length >= 2) _forms.Add((language, new Regex("^" + string.Join("(?:.+)", Value().Split(text).Select(p => AssistantLanguage.Key(p)).Select(p => p.Length == 0 ? "" : " " + Regex.Escape(p).Replace("\\ ", " ") + " ")) + "$", RegexOptions.CultureInvariant)));
            }
            return _exact[language] = names;
        }
    }

    /// <summary>I4: a name of the screen in another language Clipper ships, by the catalog key it has in <paramref name="from"/> («Settings» → «Einstellungen»);
    /// null when no key has it, or when its keys read differently there.</summary>
    public string? Translate(string name, string from, string to)
    {
        var wanted = AssistantLanguage.Key(name);
        if (wanted.Length == 0) return null;
        var found = Catalog(from).Where(p => p.Value.Length is > 0 and <= NameMaxChars && !Value().IsMatch(p.Value) && AssistantLanguage.Key(p.Value) == wanted)
            .Select(p => Catalog(to).GetValueOrDefault(p.Key)).Where(v => v is { Length: > 0 }).Distinct(StringComparer.Ordinal).ToList();
        return found.Count == 1 ? found[0] : null;
    }

    readonly System.Collections.Concurrent.ConcurrentDictionary<string, IReadOnlySet<string>> _vocabulary = new(StringComparer.Ordinal);

    /// <summary>I4: every word a language's screen writes, as <see cref="AssistantLanguage.Key"/> leaves them, without the values put into a text
    /// («{name}»); read the first time it is asked for.</summary>
    public IReadOnlySet<string> Vocabulary(string language) =>
        _vocabulary.GetOrAdd(language, l => Catalog(l).Values.SelectMany(t => AssistantLanguage.Key(Value().Replace(t, " ")).Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToHashSet(StringComparer.Ordinal));

    /// <summary>I4: what the pages call Clipper's own words in a language other than Spanish and English, from its catalog, for the model's request:
    /// «Clipper's words in German: Library = Bibliothek, doubtful = Zweifelhaft…». Spanish and English keep their written lists.</summary>
    public string? Words(string language)
    {
        // A language without a catalog has none: its words would be English's.
        if (!Languages.IsSupported(language)) return null;
        (string Term, string Key)[] words =
        [
            ("Library", "Project.Tab.Library"), ("doubtful", "Clips.State.Pending"), ("published", "Clips.State.Published"), ("rejected", "Clips.State.Rejected"),
            ("source", "Sources.Column.Source"), ("character", "Clips.Column.Character"), ("voices", "Project.Tab.Voices"), ("category", "Clips.Column.Category"),
            ("template", "Detail.Template"), ("Settings", "Nav.Settings"), ("extract", "Extraction.Start"), ("even volume", "Settings.Level.Title"),
            ("automatic composition", "Settings.Composition.Title"),
        ];
        static string Plain(string text) => text.TrimStart('✓', '●', '✕', '○', ' ').Trim();
        return $"Clipper's words in {Languages.EnglishName(language)}: " + string.Join(", ", words.Select(w => $"{w.Term} = {Plain(Text(language, w.Key))}"));
    }

    /// <summary>Whether something on the screen has this name, in either language: the interface's, or the one it is asked in.</summary>
    public bool Knows(string name) => Knows(name, Languages.Spanish) || Knows(name, Languages.English);

    /// <summary>Whether something on the screen has this name in <paramref name="language"/>.</summary>
    public bool Knows(string name, string language)
    {
        var key = AssistantLanguage.Key(name);
        if (key.Length == 0 || Exact(language).Contains(key)) return true;
        var padded = " " + key + " ";
        lock (_exact) return _forms.Any(f => f.Language == language && f.Form.IsMatch(padded));
    }

    /// <summary>Whether a name of a language and <paramref name="there"/> are the same button or page in the two catalogs.</summary>
    public bool Same(string name, string language, string there)
    {
        var wanted = AssistantLanguage.Key(there);
        return _others.TryGetValue((language, AssistantLanguage.Key(name)), out var same) && same.Any(s => AssistantLanguage.Key(s) == wanted);
    }
}
