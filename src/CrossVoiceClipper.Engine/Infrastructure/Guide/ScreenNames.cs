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

    readonly Dictionary<string, Dictionary<string, string>> _texts;
    readonly Dictionary<string, HashSet<string>> _exact = [];
    /// <summary>The names with a value in them («Es {name}»), as patterns.</summary>
    readonly List<(string Language, Regex Form)> _forms = [];
    /// <summary>A name of a language and the ones of the other with the same key.</summary>
    readonly Dictionary<(string Language, string Name), HashSet<string>> _others = [];

    [GeneratedRegex(@"\{[A-Za-z]+\}")]
    private static partial Regex Value();

    ScreenNames()
    {
        var texts = _texts = new[] { Languages.Spanish, Languages.English }.ToDictionary(l => l, Read);
        foreach (var (language, catalog) in texts)
        {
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
        using var stream = typeof(ScreenNames).Assembly.GetManifestResourceStream($"CrossVoiceClipper.Engine.strings.{language}.xml") ?? throw new InvalidOperationException("the catalogs are not in the Engine");
        return XDocument.Load(stream).Root!.Elements("data").ToDictionary(d => (string)d.Attribute("name")!, d => ((string?)d.Element("value") ?? "").Trim());
    }

    /// <summary>A name of the interface by its key.</summary>
    public string Text(string language, string key) => _texts[language].GetValueOrDefault(key, key);

    /// <summary>Whether something on the screen has this name, in either language: the interface's, or the one it is asked in.</summary>
    public bool Knows(string name) => _exact.Keys.Any(language => Knows(name, language));

    /// <summary>Whether something on the screen has this name in <paramref name="language"/>.</summary>
    public bool Knows(string name, string language)
    {
        var key = AssistantLanguage.Key(name);
        if (key.Length == 0 || _exact[language].Contains(key)) return true;
        var padded = " " + key + " ";
        return _forms.Any(f => f.Language == language && f.Form.IsMatch(padded));
    }

    /// <summary>Whether a name of a language and <paramref name="there"/> are the same button or page in the two catalogs.</summary>
    public bool Same(string name, string language, string there)
    {
        var wanted = AssistantLanguage.Key(there);
        return _others.TryGetValue((language, AssistantLanguage.Key(name)), out var same) && same.Any(s => AssistantLanguage.Key(s) == wanted);
    }
}
