using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>Why a sentence of the assistant is left out (M7.1): a number or a name Clipper did not give, something it says that it has done, letters of another script,
/// or its own instructions.</summary>
internal static class AssistantWrong
{
    public const string Number = "number", Name = "name", Claim = "claim", Script = "script", Inside = "inside", Denial = "denial";
}

/// <summary>M7.1 (D255, D262): what the assistant may not say, looked at sentence by sentence before it is shown. A number has to be in what Clipper gave it; a name in
/// bold, or one it says is a button or a page, has to be on the screen, in the guide or in the project; and it never says that it has done or will do
/// something, since what it writes here does nothing. It cannot tell a right number in the wrong place: that is measured, and Clipper's own figures go under the words.</summary>
/// <param name="given">The guide's sections and the facts the model was given.</param>
/// <param name="names">The names of the project's things and of the models, whole.</param>
/// <param name="question">The message it answers: its names can be repeated, and its numbers only to deny them.</param>
/// <param name="earlier">What was already shown in the conversation.</param>
/// <param name="elsewhere">What was shown with another project open, with its name: its names are known, and its figures only in a sentence that names that project (D297).</param>
/// <param name="onScreen">Whether something on the screen has a name.</param>
internal sealed partial class AssistantCheck
{
    /// <summary>D298: whether an order gets its card now, so a sentence that denies one is not so.</summary>
    public bool Acts { get; init; }
    readonly HashSet<string> _numbers, _asked;
    /// <summary>The numbers given with a unit, each with it: «5 h», «12.4 GB».</summary>
    readonly HashSet<(string Number, string Unit)> _measures;
    /// <summary>The characters, and the numbers of the lines that are about each one or about nobody.</summary>
    readonly IReadOnlyList<(string Key, HashSet<string> Numbers)> _people;
    /// <summary>The figures told of each other project, alone and with their unit.</summary>
    readonly IReadOnlyList<(string Key, HashSet<string> Numbers, HashSet<(string Number, string Unit)> Measures)> _elsewhere;
    readonly string _question;
    readonly HashSet<string> _tokens;
    readonly string _text;
    readonly IReadOnlyList<string> _names;
    readonly string _given;
    readonly IReadOnlyList<(string Name, Regex Changed)> _changed;
    readonly Func<string, bool> _onScreen;
    readonly Dictionary<string, string> _words;
    readonly string _language;
    /// <summary>I4: its number words are compared as it spells them.</summary>
    readonly bool _spells;

    [GeneratedRegex(@"^(?<minutes>\d{1,2}:\d{2}):\d{2}(?:\.\d+)?$")]
    private static partial Regex Clock();

    // «[3] Voces», «2. Pulsa…»: where a section or a step goes, not a figure.
    [GeneratedRegex(@"^[ \t]*(?:\[\d+\]|\d{1,3}[.)])[ \t]+", RegexOptions.Multiline)]
    private static partial Regex Places();

    public AssistantCheck(string given, IReadOnlyCollection<string> names, string question, string earlier, string language, Func<string, bool> onScreen, IReadOnlyCollection<string>? people = null,
        IReadOnlyCollection<(string Project, string Answer)>? elsewhere = null)
    {
        _onScreen = onScreen;
        _question = " " + AssistantLanguage.Key(question) + " ";
        (given, earlier) = (Places().Replace(given, ""), Places().Replace(earlier, ""));
        _given = given + "\n" + question + "\n" + earlier + string.Concat((elsewhere ?? []).Select(e => $"\n{e.Project}\n{e.Answer}"));
        _elsewhere = [.. (elsewhere ?? []).GroupBy(e => AssistantLanguage.Key(e.Project)).Where(g => g.Key.Length > 0)
            .Select(g => (g.Key, Text: Places().Replace(string.Join('\n', g.Select(e => e.Answer)), ""))).Select(g => (g.Key, Numbered(g.Text).ToHashSet(), Measures(g.Text).Select(m => (m.Number, m.Unit)).ToHashSet()))];
        // I4: another language's own number words when Clipper has them; none, rather than English's, when it has not.
        _spells = AssistantLanguage.Spells(language);
        _words = NumberWords.GetValueOrDefault(language) ?? (_spells ? AssistantLanguages.Of(language)!.Spelled : AssistantLanguages.Of(language)?.Numbers)?.ToDictionary()
            ?? (language is Languages.Spanish or Languages.English || Languages.Find(language) is null ? NumberWords[Languages.English] : []);
        _language = language;
        _names = [.. names.Where(n => n.Any(char.IsDigit)).Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(n => n.Length)];
        var known = given + "\n" + earlier;
        _changed = [.. names.Where(n => n.Length >= 6 && n.All(char.IsLetter) && char.IsUpper(n[0])).Distinct(StringComparer.Ordinal).Select(n => (n, new Regex($@"\b{n}\p{{Ll}}{{1,2}}\b", RegexOptions.CultureInvariant)))];
        _numbers = [.. Numbered(known)];
        // A time can be said without its seconds: «11:39» for 11:39:12.
        _numbers.UnionWith([.. _numbers.Select(n => Clock().Match(n)).Where(m => m.Success).Select(m => m.Groups["minutes"].Value)]);
        _measures = [.. Measures(known).Select(m => (m.Number, m.Unit))];
        _people = People(given, earlier, [.. (people ?? []).Where(p => AssistantLanguage.Key(p).Length > 0).DistinctBy(AssistantLanguage.Key)]);
        _asked = [.. Figures(question), .. (_spells ? AssistantLanguage.Spelled(question) : AssistantLanguage.Key(question)).Split(' ').Where(_words.ContainsKey).Select(w => _words[w])];
        _tokens = [.. Token().Matches(_given).Select(m => m.Value.TrimEnd('.', ',', ':').ToLowerInvariant())];
        _text = " " + AssistantLanguage.Key(_given + "\n" + string.Join('\n', names)) + " ";
    }

    /// <summary>How the facts say that a line adds every character up: its figures are nobody's own.</summary>
    public const string OfAll = "of every character";

    /// <summary>The numbers that can be said of each character: those of the lines about it or about nobody. Of a line about several, what comes before them all and what
    /// follows its name; of an earlier answer about several, none, since Clipper's own lines have them.</summary>
    static IReadOnlyList<(string Key, HashSet<string> Numbers)> People(string given, string earlier, IReadOnlyList<string> people)
    {
        var found = people.Select(p => (Key: AssistantLanguage.Key(p), Numbers: new HashSet<string>())).ToList();
        void Read(string line, bool given)
        {
            if (line.Contains(OfAll, StringComparison.Ordinal)) return;
            var said = " " + AssistantLanguage.Key(line) + " ";
            var about = Enumerable.Range(0, people.Count).Where(i => said.Contains(" " + found[i].Key + " ", StringComparison.Ordinal)).ToList();
            if (about.Count <= 1) foreach (var i in about.Count == 0 ? Enumerable.Range(0, people.Count) : about) found[i].Numbers.UnionWith(Numbered(line));
            else if (given)
            {
                var at = about.Select(i => (Who: i, At: line.IndexOf(people[i], StringComparison.OrdinalIgnoreCase))).Where(x => x.At >= 0).OrderBy(x => x.At).ToList();
                // What comes before the first name is about all of them.
                if (at.Count > 0) foreach (var i in about) found[i].Numbers.UnionWith(Numbered(line[..at[0].At]));
                for (var n = 0; n < at.Count; n++)
                {
                    var from = at[n].At + people[at[n].Who].Length;
                    found[at[n].Who].Numbers.UnionWith(Numbered(line[from..(n + 1 < at.Count ? Math.Max(from, at[n + 1].At) : line.Length)]));
                }
            }
        }
        foreach (var line in given.Split('\n')) Read(line, true);
        foreach (var line in earlier.Split('\n')) Read(line, false);
        return found;
    }

    /// <summary>Why a sentence cannot be shown, or null when it can.</summary>
    public string? Wrong(string sentence)
    {
        if (Inside().IsMatch(sentence)) return AssistantWrong.Inside;
        // I4: a letter of the answer's own script is not a slip into another one (Spanish and English have none above U+024F).
        if (sentence.Any(c => char.IsLetter(c) && c > 0x024F && !InScript(c, _language) && !_given.Contains(c))) return AssistantWrong.Script;
        var said = AssistantLanguage.Key(sentence);
        if (Claims(sentence, said)) return AssistantWrong.Claim;
        if (Acts && AssistantDenials.In(sentence)) return AssistantWrong.Denial;
        if (!NamesRight(sentence)) return AssistantWrong.Name;
        return NumbersRight(sentence, said) ? null : AssistantWrong.Number;
    }

    [GeneratedRegex(@"\b(?:GUIDE|FACTS|ANSWER IN|END OF DATA)\b|\[\d+(?:,\s*\d+)*\]|</?think>")]
    private static partial Regex Inside();

    // ------------------------------------------------------------------ numbers

    [GeneratedRegex(@"[\p{L}\p{N}][\p{L}\p{N}.,:_%-]*")]
    private static partial Regex Token();
    [GeneratedRegex(@"(?<![\p{L}\p{N}])\d+(?:[.,:]\d+)*")]
    private static partial Regex Figure();
    [GeneratedRegex(@"^\d{1,3}(?:[.,]\d{3})+$")]
    private static partial Regex Thousands();
    [GeneratedRegex(@"^(?<number>\d+(?:[.,:]\d+)*)(?<rest>\p{L}[\p{L}\p{N}.-]*)?$")]
    private static partial Regex Joined();
    [GeneratedRegex(@"^(?<number>\d+(?:[.,]\d+)*)[-:’']\p{L}+$")]
    private static partial Regex Ending();
    // Han, kana, Hangul and Thai beside a digit.
    [GeneratedRegex(@"(?<=[\u0E00-\u0E4E\u3040-\u30FF\u3400-\u9FFF\uAC00-\uD7AF])(?=[0-9])|(?<=[0-9])(?=[\u0E00-\u0E4E\u3040-\u30FF\u3400-\u9FFF\uAC00-\uD7AF])")]
    private static partial Regex Against();
    [GeneratedRegex(@"\b(?:no|ni|sino|nunca|tampoco|not|never|isn t|aren t|don t|doesn t|can t|instead|rather|en vez|en lugar)\b")]
    private static partial Regex Denies();
    // «dos maneras», «three steps»: it counts what it says itself, not my clips.
    [GeneratedRegex(@"^(?:\w+ )?(?:formas?|maneras?|modos?|opciones|opcion|pasos?|cosas?|motivos?|razones|casos?|sitios?|lugares|tipos?|clases?|preguntas?|respuestas?|grupos?|ways?|options?|steps?|things?|reasons?|cases?|places?|kinds?|types?|sorts?|groups?|questions?)\b")]
    private static partial Regex OwnCount();
    [GeneratedRegex(@"\b(?:paso|punto|opcion|parte|step|point|option|part)$")]
    private static partial Regex OwnPlace();
    [GeneratedRegex(@"\b(?:los|las|estos|estas|esos|esas|the|these|those|entre|between|ambos|all) $")]
    private static partial Regex Pointed();

    /// <summary>A number as it is compared: «6,842», «6.842» and «6842» are one, and so are «1,6» and «1.6», and «8,0» and «8».</summary>
    static string Normal(string figure)
    {
        if (Thousands().IsMatch(figure)) return figure.Replace(".", "").Replace(",", "");
        figure = figure.Replace(',', '.');
        // «8,0» is 8 and «1,40» is 1,4: the zeros at the end of a decimal say nothing.
        if (figure.Contains('.', StringComparison.Ordinal) && !figure.Contains(':', StringComparison.Ordinal)) figure = figure.TrimEnd('0').TrimEnd('.');
        return figure.TrimStart('0') is { Length: > 0 } rest && char.IsDigit(rest[0]) ? rest : "0" + figure.TrimStart('0');
    }

    /// <summary>A number said in words, in either language, or null.</summary>
    // The given text is written in Spanish or English (the facts in English, the guide in either): their number words, as before I4.
    static string? InWords(string word) => NumberWords[Languages.Spanish].GetValueOrDefault(word) ?? NumberWords[Languages.English].GetValueOrDefault(word);

    /// <summary>Every number of a text, in digits or in words.</summary>
    static IEnumerable<string> Numbered(string text) => Figures(text).Concat(AssistantLanguage.Key(text).Split(' ').Select(InWords).OfType<string>());

    static IEnumerable<string> Figures(string text) => Figure().Matches(text).Select(m => Normal(m.Value));

    /// <summary>The unit after a number, as one word whatever the language.</summary>
    static string? Unit(string word) => AssistantLanguage.Key(word) switch
    {
        "h" or "hora" or "horas" or "hour" or "hours" or "hr" or "hrs" => "h",
        "min" or "mins" or "minuto" or "minutos" or "minute" or "minutes" => "min",
        "s" or "seg" or "segundo" or "segundos" or "sec" or "secs" or "second" or "seconds" => "s",
        "dia" or "dias" or "day" or "days" => "day",
        "gb" or "gigas" or "gigabytes" or "gigs" => "gb",
        "mb" or "megas" or "megabytes" => "mb",
        "tb" => "tb",
        "db" => "db",
        "khz" => "khz",
        "kbps" => "kbps",
        "categoria" or "categorias" or "category" or "categories" => "category",
        _ => null,
    };

    [GeneratedRegex(@"(?<![\p{L}\p{N}])(?<number>\d+(?:[.,:]\d+)*)\s?(?<unit>\p{L}+|%)")]
    private static partial Regex Measured();

    static IEnumerable<(string Number, string Unit, string After)> Measures(string text)
    {
        foreach (Match m in Measured().Matches(text))
            if ((m.Groups["unit"].Value == "%" ? "%" : Unit(m.Groups["unit"].Value)) is { } unit) yield return (Normal(m.Groups["number"].Value), unit, AssistantLanguage.Key(text[m.Groups["unit"].Index..]));
        // Said in words too: «six categories», «cinco horas»; but «las tres categorías con menos» points at what it has just listed.
        var words = AssistantLanguage.Key(text).Split(' ');
        for (var i = 0; i + 1 < words.Length; i++)
            if (Unit(words[i + 1]) is { } unit && InWords(words[i]) is { } number && !(i > 0 && Pointed().IsMatch(words[i - 1] + " "))) yield return (number, unit, string.Join(' ', words[(i + 1)..]));
    }

    // What Clipper counts: a number of the question before one of these would be a figure of mine taken for good.
    [GeneratedRegex(@"^\W*(?:\w+ ){0,2}(?:clips?|publicad\w*|dudos\w*|rechazad\w*|published|doubtful|rejected|personajes?|characters?|fuentes?|sources?|archivos?|files?|proyectos?|projects?|muestras?|samples?|referencias?|references?|categorias?|categories|voces|voices|frases|phrases|exportaciones|exports)\b")]
    private static partial Regex Counted();

    bool NumbersRight(string sentence, string said)
    {
        // A name with a number in it («S01E07.mkv», «WAV 48 kHz») is a name.
        foreach (var name in _names) sentence = sentence.Replace(name, " ", StringComparison.OrdinalIgnoreCase);
        // I4: «87件», «กว่า 41»: a script without spaces writes a figure against its words.
        sentence = Against().Replace(sentence, " ");
        var key = " " + AssistantLanguage.Key(sentence) + " ";
        // Numbers I wrote can be said back when they are mine (a size, a time), not as a count of Clipper's.
        bool Mine(string number, string after) => _asked.Contains(number) && (Denies().IsMatch(said) || !Counted().IsMatch(after));
        // D297: the figures of another project are said only of it, by its name, in the sentence or in my question; one called as a character here is not told apart.
        var there = _elsewhere.Where(e => (key.Contains(" " + e.Key + " ", StringComparison.Ordinal) || _question.Contains(" " + e.Key + " ", StringComparison.Ordinal)) && _people.All(p => p.Key != e.Key)).ToList();
        bool There(string number) => there.Any(e => e.Numbers.Contains(number));
        // 5 h 20 min is not 5 h 24 min, even if there is a 24 somewhere: with a unit, both have to have been given together.
        foreach (var (number, unit, after) in Measures(sentence)) if (!_measures.Contains((number, unit)) && !Mine(number, after) && !there.Any(e => e.Measures.Contains((number, unit)))) return false;
        // About one character, its figures or everybody's, never another one's.
        var about = _people.Where(p => key.Contains(" " + p.Key + " ", StringComparison.Ordinal)).ToList();
        var numbers = about.Count == 1 && _people.Count > 1 ? about[0].Numbers : _numbers;
        foreach (Match token in Token().Matches(sentence))
        {
            if (!token.Value.Any(char.IsAsciiDigit)) continue;
            var value = token.Value.TrimEnd('.', ',', ':', '%', '-', '_');
            var after = AssistantLanguage.Key(sentence[(token.Index + value.Length)..]);
            // «Paso 2», «3 formas»: it numbers or counts what it says itself.
            if (value.All(char.IsAsciiDigit) && (OwnCount().IsMatch(after) || OwnPlace().IsMatch(AssistantLanguage.Key(sentence[..token.Index])))) continue;
            bool Right(string number) => numbers.Contains(number) || Mine(number, after) || There(number);
            if (_tokens.Contains(value.ToLowerInvariant())) { if (!char.IsAsciiDigit(value[0]) || value.Any(char.IsLetter)) continue; }
            if (Joined().Match(value) is { Success: true } joined) { if (!Right(Normal(joined.Groups["number"].Value))) return false; }
            // I4: Hungarian's and Finnish's endings after a figure («61-gyel», «25:llä»).
            else if (_language is not (Languages.Spanish or Languages.English) && Ending().Match(value) is { Success: true } ended) { if (!Right(Normal(ended.Groups["number"].Value))) return false; }
            else if (value.Split('-', ':') is { Length: > 1 } parts && parts.All(p => Joined().Match(p) is { Success: true } j && Right(Normal(j.Groups["number"].Value)))) continue;
            else if (!_tokens.Contains(value.ToLowerInvariant())) return false;
        }
        // «Uno de cada tres», «two out of five»: a share it worked out, even when both numbers are somewhere.
        if (Share().Matches(said).Any(m => !_text.Contains(" " + m.Value + " ", StringComparison.Ordinal))) return false;
        if (_spells) said = AssistantLanguage.Spelled(sentence);
        foreach (Match word in Word().Matches(said))
        {
            if (!_words.TryGetValue(word.Value, out var number) || numbers.Contains(number) || Mine(number, said[(word.Index + word.Length)..].TrimStart()) || There(number)) continue;
            if (OwnCount().IsMatch(said[(word.Index + word.Length)..].TrimStart()) || Pointed().IsMatch(said[..word.Index])) continue;
            return false;
        }
        return true;
    }

    [GeneratedRegex(@"\b(?:un|uno|una|dos|tres|cuatro|cinco|seis|siete|ocho|nueve|\d+) de cada (?:dos|tres|cuatro|cinco|seis|siete|ocho|nueve|diez|cien|\d+)\b|\b(?:one|two|three|four|five|six|seven|eight|nine|\d+) (?:in|out of)(?: every)? (?:two|three|four|five|six|seven|eight|nine|ten)\b")]
    private static partial Regex Share();
    [GeneratedRegex(@"\w+")]
    private static partial Regex Word();

    /// <summary>A sentence whose last clause has the number that is not right («Mando tiene 128, casi la mitad del total»), without that clause; null when nothing right is left.</summary>
    public string? WithoutTail(string sentence)
    {
        for (var end = sentence.Length; end > 0;)
        {
            var at = new[] { ", ", " — ", " – ", "; ", " (" }.Select(m => sentence.LastIndexOf(m, end - 1, StringComparison.Ordinal)).Max();
            if (at <= 0) return null;
            var head = sentence[..at].TrimEnd();
            if (head.Split(' ').Length < 4) return null;
            if (head.Split("**").Length % 2 == 1 && head.Count(c => c == '(') == head.Count(c => c == ')') && Wrong(head) is null && !Hanging().IsMatch(head)) return head + ".";
            end = at;
        }
        return null;
    }

    // Half a comparison or a condition says something else than the whole.
    [GeneratedRegex(@"^\W*(?:si|aunque|cuando|como|if|although|though|when|while|since|unless)\b[^,]*$|\b(?:no|not|ni|nor|pero|but|y|and|o|or|que|that|of|de|for example|for instance|such as|like|por ejemplo|como)$", RegexOptions.IgnoreCase)]
    private static partial Regex Hanging();

    static readonly IReadOnlyDictionary<string, Dictionary<string, string>> NumberWords = new Dictionary<string, Dictionary<string, string>>
    {
        [Languages.Spanish] = Numbers("dos=2 tres=3 cuatro=4 cinco=5 seis=6 siete=7 ocho=8 nueve=9 diez=10 once=11 doce=12 trece=13 catorce=14 quince=15 dieciseis=16 diecisiete=17 dieciocho=18 diecinueve=19 veinte=20 "
            + "treinta=30 cuarenta=40 cincuenta=50 sesenta=60 setenta=70 ochenta=80 noventa=90 cien=100 ciento=100 cientos=100s doscientos=200 trescientos=300 quinientos=500 mil=1000 miles=1000s millon=1000000 docena=12 decenas=10s mitad=half"),
        [Languages.English] = Numbers("two=2 three=3 four=4 five=5 six=6 seven=7 eight=8 nine=9 ten=10 eleven=11 twelve=12 thirteen=13 fourteen=14 fifteen=15 sixteen=16 seventeen=17 eighteen=18 nineteen=19 twenty=20 "
            + "thirty=30 forty=40 fifty=50 sixty=60 seventy=70 eighty=80 ninety=90 hundred=100 hundreds=100s thousand=1000 thousands=1000s million=1000000 dozen=12 dozens=10s half=half"),
        // I4: each language Clipper ships, as Key leaves its words.
        ["de"] = Numbers("zwei=2 drei=3 vier=4 funf=5 sechs=6 sieben=7 acht=8 neun=9 zehn=10 elf=11 zwolf=12 dreizehn=13 vierzehn=14 funfzehn=15 sechzehn=16 siebzehn=17 "
            + "achtzehn=18 neunzehn=19 zwanzig=20 dreißig=30 dreissig=30 vierzig=40 funfzig=50 sechzig=60 siebzig=70 achtzig=80 neunzig=90 hundert=100 hunderte=100s "
            + "tausend=1000 tausende=1000s million=1000000 dutzend=12 dutzende=10s halfte=half"),
    };

    /// <summary>I4: whether a letter is of a language's own script above U+024F: Vietnamese's stacked marks, Greek, Cyrillic, Arabic, Devanagari, Thai, Hangul,
    /// kana and Han. Spanish, English and the other Latin-script languages have none there.</summary>
    internal static bool InScript(char c, string language) => language switch
    {
        "vi" => c is >= '\u1E00' and <= '\u1EFF',
        "el" => c is >= '\u0370' and <= '\u03FF' or >= '\u1F00' and <= '\u1FFF',
        "ru" or "uk" => c is >= '\u0400' and <= '\u04FF',
        "ar" => c is >= '\u0600' and <= '\u06FF' or >= '\u0750' and <= '\u077F' or >= '\uFB50' and <= '\uFDFF' or >= '\uFE70' and <= '\uFEFF',
        "hi" => c is >= '\u0900' and <= '\u097F',
        "th" => c is >= '\u0E00' and <= '\u0E7F',
        "ko" => c is >= '\uAC00' and <= '\uD7AF' or >= '\u1100' and <= '\u11FF' or >= '\u3130' and <= '\u318F',
        "ja" => c is >= '\u3040' and <= '\u30FF' or >= '\u3400' and <= '\u4DBF' or >= '\u4E00' and <= '\u9FFF',
        "zh-Hans" or "zh-Hant" => c is >= '\u3400' and <= '\u4DBF' or >= '\u4E00' and <= '\u9FFF',
        _ => false,
    };

    static Dictionary<string, string> Numbers(string pairs) => pairs.Split(' ').Select(p => p.Split('=')).ToDictionary(p => p[0], p => p[1]);

    // ------------------------------------------------------------------ names

    /// <summary>What a line starts with in bold («**Primero**: …», «**Revisa los dudosos.**») is how it is written, not something on the screen: all of it, what goes before a colon or a
    /// dash, or a phrase longer than a button.</summary>
    static bool Leads(string sentence, Match bold)
    {
        var name = bold.Groups["bold"].Value.TrimEnd();
        var after = sentence[(bold.Index + bold.Length)..].TrimStart();
        return bold.Index == 0 && (name.EndsWith(':') || after.Length == 0 || after[0] is ':' or '—' or '–' or '-' or '.' || name.Split(' ').Length >= 4);
    }

    /// <summary>A name exists when it is on the screen, or in what the model was given or told; a path («Ajustes › Idioma») when each part does.</summary>
    bool Exists(string name)
    {
        name = RichLines.Bare(name).Trim().Trim('«', '»', '"', '“', '”', '.', ',', ':', ';').Trim();
        var key = AssistantLanguage.Key(name);
        if (key.Length == 0 || _onScreen(name) || _text.Contains(" " + key + " ", StringComparison.Ordinal)) return true;
        var parts = name.Split(['›', '>', '→', '/'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length > 1 && parts.All(Exists);
    }

    // The words that say that what follows is on the screen.
    [GeneratedRegex(@"(?:\b[Bb]ot[oó]n|\b[Pp]esta[nñ]a|\b[Pp][aá]gina|\b[Mm]en[uú]|\b[Cc]asilla|\b[Aa]partado|\b[Oo]pci[oó]n)(?:\s+(?:de|del|llamad[oa]|que dice))?\s+(?<quote>[«""“])?(?<name>\p{Lu}[^.,;:!?()«»""“”*\n]*)")]
    private static partial Regex NamedAfter();
    [GeneratedRegex(@"(?<name>\p{Lu}[\p{L}\p{N}'’-]*(?:\s+\p{L}[\p{L}\p{N}'’-]*){0,5}?)[»""”]?\s+(?:button|tab|page|menu|checkbox)\b")]
    private static partial Regex NamedBefore();
    [GeneratedRegex(@"(?:\b[Pp]ulsa|\b[Hh]az clic en|\b[Aa]bre|\b[Vv]e a|\b[Ee]lige|\b[Mm]arca|\b[Uu]sa|\b[Cc]lick(?: on)?|\b[Pp]ress|\b[Oo]pen|\b[Gg]o to|\b[Cc]hoose|\b[Ss]elect|\b[Uu]se)(?:\s+(?:en|el|la|los|las|the|on))?\s+[«""“](?<name>[^«»""“”\n]{1,70})[»""”]")]
    private static partial Regex Pressed();
    [GeneratedRegex(@"\b(?:Ctrl|Control|Alt|Shift|May[uú]s|Cmd|Win)\s*\+\s*(?:\p{L}+|\d)", RegexOptions.IgnoreCase)]
    private static partial Regex Shortcut();
    [GeneratedRegex(@"\b(?:https?://\S+|[\w-]+(?:\.[\w-]+)*\.(?:com|org|net|io|es|gg|dev|app))\b", RegexOptions.IgnoreCase)]
    private static partial Regex Address();

    bool NamesRight(string sentence)
    {
        foreach (var bold in RichLines.Bolds(sentence))
        {
            var name = RichLines.Bare(bold.Groups["bold"].Value).Trim();
            if (name.Length == 0 || !name.Any(char.IsLetter) || char.IsLower(name.First(char.IsLetter)) || Leads(sentence, bold)) continue;
            if (!Exists(name)) return false;
        }
        var plain = RichLines.Bare(sentence);
        // I4: the words that say that a name is on the screen are Spanish's and English's, and «menu» is many languages' («Impostazioni dal menu»): the others go by their marks.
        if (_language is not (Languages.Spanish or Languages.English)) return Written(plain);
        foreach (Match m in Pressed().Matches(plain)) if (!Exists(m.Groups["name"].Value)) return false;
        // Without a mark nobody says where the name ends: some first words of it have to be one.
        foreach (Match m in NamedAfter().Matches(plain))
        {
            var words = m.Groups["name"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (!Enumerable.Range(1, Math.Min(8, words.Length)).Any(n => Exists(string.Join(' ', words[..n])))) return false;
        }
        foreach (Match m in NamedBefore().Matches(plain))
        {
            // «There is no such button» names none: a name has a capital besides the sentence's own.
            var words = m.Groups["name"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var first = plain[..m.Index].Any(char.IsLetterOrDigit) ? 0 : 1;
            var names = Enumerable.Range(first, Math.Max(0, words.Length - first)).Where(n => char.IsUpper(words[n][0]) && words[n].Split('\'', '’')[0] != "I").ToList();
            if (names.Count > 0 && !names.Any(n => Exists(string.Join(' ', words[n..])))) return false;
        }
        return Written(plain);
    }

    /// <summary>Whether every shortcut and address of a sentence was given.</summary>
    bool Written(string plain)
    {
        var given = Spaceless(_given);
        return Shortcut().Matches(plain).All(m => given.Contains(Spaceless(m.Value), StringComparison.OrdinalIgnoreCase)) && Address().Matches(plain).All(m => given.Contains(m.Value.TrimEnd('.'), StringComparison.OrdinalIgnoreCase));
    }

    static string Spaceless(string text) => string.Concat(text.Where(c => !char.IsWhiteSpace(c)));

    // «tú mismo», «tú misma»: it does not know which.
    [GeneratedRegex(@"\b([Tt]ú) mism[oa]\b")]
    private static partial Regex Yourself();

    /// <summary>The sentence as it is shown: a name in bold at its start that is nowhere on the screen is written as the rest, a name of the project the model translated
    /// («Mandaloriano») is put back, and nobody is taken for a man or a woman.</summary>
    public string Shown(string sentence)
    {
        sentence = Yourself().Replace(sentence, "$1");
        foreach (var (name, changed) in _changed) sentence = changed.Replace(sentence, m => _text.Contains(" " + AssistantLanguage.Key(m.Value) + " ", StringComparison.Ordinal) ? m.Value : name);
        foreach (var bold in RichLines.Bolds(sentence).Reverse())
            if (Leads(sentence, bold) && !Exists(bold.Groups["bold"].Value))
                sentence = sentence[..bold.Index] + bold.Groups["bold"].Value + sentence[(bold.Index + bold.Length)..];
        return sentence;
    }

    // ------------------------------------------------------------------ what it says that it does

    // Each verb of Clipper's actions by the start of its forms, as AssistantLanguage.Key leaves them.
    const string SpanishActions = "borr|elimin|quit|suprim|activ|desactiv|encend|apag|cambi|extra[iey]|export|aprob|aprueb|rechaz|recuper|cread|crear|anad|agreg|renombr|paus|reanud|cancel|guard|hech|hacer|puest|poner|empez|inici|lanz|termin|descarg|reclasific|clasific|aplic|ajust|configur|abiert|abrir|mov|marc|limpi|arregl|correg|actualiz|instal|envi|mand|reproduc";
    const string EnglishActions = "delet|remov|turn|switch|chang|extract|export|approv|reject|recover|creat|add|renam|paus|resum|cancel|sav|done|do|made|make|start|launch|appli|apply|set|mov|clean|fix|updat|install|sent|send|download|reclassif|classif|disabl|enabl|open|put|took|take|mark|play|run|ran";

    [GeneratedRegex(@"(?<!\bno )(?<!\bno (?:te|se|lo|la|los|las|me) )(?<!\bno (?:te|se|me) (?:lo|la|los|las) )(?<!\b(?:que|cuando|como|donde) )\b(?:"
        + @"(?:he|hemos|acabo de|acabamos de|voy a|vamos a)(?: ya)? (?:(?:te|lo|la|los|las|se) )*(?:dejado (?:ya )?)?(?:" + SpanishActions + @")\w*"
        + @"|(?:estoy|estamos)(?: ya)? (?:" + SpanishActions + @")\w*(?:ando|endo)(?:te|lo|la|los|las)*\b)"
        + @"|^ya se (?:ha|han) (?:borr|elimin|quit|activ|desactiv|cambi|renombr|cread|anad)\w*", RegexOptions.CultureInvariant)]
    private static partial Regex SpanishClaim();
    // With its accents: «lo cambio» is the assistant's, «lo cambió» somebody else's.
    [GeneratedRegex(@"(?<!\bno )\b(?:te |se )?(?:lo|la|los|las) (?:borro|elimino|quito|activo|desactivo|cambio|extraigo|exporto|apruebo|rechazo|añado|hago|pongo|pauso|reanudo)\b"
        + @"|(?<!\bno )(?<!\bno (?:te|se|lo|la|los|las) )\b(?:haré|borraré|eliminaré|quitaré|activaré|desactivaré|cambiaré|extraeré|exportaré|aprobaré|rechazaré|crearé|añadiré|pondré|pausaré|reanudaré|empezaré)\b", RegexOptions.CultureInvariant)]
    private static partial Regex SpanishDoing();
    [GeneratedRegex(@"\b(?:i|we)(?: ve| have| ll| will| just| already| now| also| successfully| gone ahead and| go ahead and)+ (?!don )(?:" + EnglishActions + @")\w*"
        + @"|\b(?:i|we)(?: m| am| re| are)(?: just| already| now)* (?:done\b|(?:going|about) to (?:" + EnglishActions + @")\w*|(?:delet|remov|turn|switch|chang|extract|export|approv|reject|recover|creat|add|renam|paus|resum|cancel|sav|do|mak|start|launch|apply|mov|clean|fix|updat|install|send|download|reclassify|classify|disabl|enabl)\w*ing\b)"
        + @"|\bi (?:deleted|removed|turned|switched|changed|extracted|exported|approved|rejected|recovered|created|added|renamed|paused|resumed|cancelled|canceled|saved|started|applied|moved|did it|did that)\b|\blet me (?:delete|remove|turn|switch|change|extract|export|approve|reject|recover|create|add|rename|pause|resume|cancel|start|do that|do it)\b", RegexOptions.CultureInvariant)]
    private static partial Regex EnglishClaim();
    // «Listo.», «Done, …»: by itself; «Hecho esto, …» and «Ya está activada» tell how things are.
    [GeneratedRegex(@"^\W*(?:ya está|listo|hecho|ya lo tienes|done|all done|all set|there you go)\s*(?:[.,:;!—–-]|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Ready();

    // «Te enseño lo que voy a cambiar» says how a card works, and «lo que he visto», what was seen: only what it says by itself is a claim.
    static bool Claims(string sentence, string said)
    {
        // «Si me lo pides, lo exporto»: what it would do if I ask is an offer, since only a card does it. What it says that it has done is not.
        var offers = Offers().IsMatch(said);
        if (offers) said = Future().Replace(said, " ");
        return SpanishClaim().IsMatch(said) || !offers && SpanishDoing().IsMatch(sentence.ToLowerInvariant()) || EnglishClaim().IsMatch(said) || Ready().IsMatch(sentence);
    }

    [GeneratedRegex(@"\b(?:si (?:me|te|lo|la|los|las|quieres|prefieres|confirmas)|cuando (?:me|lo|la|los|las|quieras|confirmes)|if you|when you|once you|whenever you)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Offers();
    [GeneratedRegex(@"\b(?:voy a|vamos a|(?:i|we) (?:ll|will|just do)|let me)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Future();
}

/// <summary>The model's answer while it is written: its first line with the sections it uses, and each sentence shown once it is whole and
/// <see cref="AssistantCheck"/> lets it. A sentence left out goes alone; a list's item left empty goes with it.</summary>
internal sealed partial class AssistantWriter(AssistantCheck check, IReadOnlyCollection<string>? codes = null)
{
    readonly StringBuilder _written = new(), _kept = new();
    string _line = "", _mark = "";
    int _at;
    bool _begun;

    /// <summary>The numbers of the sections the answer says it uses.</summary>
    public IReadOnlyList<int> Sections { get; private set; } = [];
    /// <summary>What was left out, and why.</summary>
    public List<(string Sentence, string Why)> Left { get; } = [];
    /// <summary>Sentences shown.</summary>
    public int Shown { get; private set; }
    public string Written => _written.ToString();

    /// <summary>The answer as far as it can be shown.</summary>
    public string Text => (_kept.ToString() + (_line.Length > 0 ? _mark + _line : "")).TrimEnd();
    public IReadOnlyList<AssistantLineDto> Lines => RichLines.Of(Text, codes);

    [GeneratedRegex(@"\n|[.!?…]+[""»”')\]*]*(?=\s)")]
    private static partial Regex End();
    [GeneratedRegex(@"^(\s*(?:[-*•+]|\d{1,3}[.)]|#{1,6}|>)\s+)")]
    private static partial Regex Marker();
    // «p. ej.», «e.g.», and «1.» where a step starts: a full stop that ends nothing.
    [GeneratedRegex(@"(?:^|[\s(])(?:p|ej|vs|e\.g|i\.e|aprox|approx)\.$|(?:^|[.:;])\s*\d{1,3}\.$")]
    private static partial Regex NoEnd();
    [GeneratedRegex(@"\s*\[\d+(?:,\s*\d+)*\]")]
    private static partial Regex Named();

    /// <summary>Sentences shown without the end of theirs that could not be checked.</summary>
    public int Trimmed { get; private set; }

    /// <summary>Takes what the model wrote now; true when more of the answer can be shown.</summary>
    public bool Add(string text)
    {
        _written.Append(text);
        return Read(ended: false);
    }

    /// <summary>The model ended. <paramref name="whole"/>: by itself, so its last words are a sentence; cut at the limit or stopped, they are not.</summary>
    public void Finish(bool whole)
    {
        Read(ended: true);
        var rest = _written.ToString(_at, _written.Length - _at);
        _at = _written.Length;
        if (whole || Shown == 0 && rest.Trim().Length > 60) Take(rest, whole ? "" : "…");
        Break();
    }

    bool Read(bool ended)
    {
        var written = _written.ToString();
        if (!_begun)
        {
            if (AssistantChat.Sources(written, ended) is not { } first) return false;
            (Sections, _at, _begun) = (first.Sections, first.Start, true);
        }
        var before = (Shown, _kept.Length);
        for (var from = _at; End().Match(written, from) is { Success: true } end;)
        {
            var stop = end.Index + end.Length;
            var piece = written[_at..stop];
            if (end.Value != "\n" && (NoEnd().IsMatch(piece) || piece.Split("**").Length % 2 == 0)) { from = stop; continue; }
            _at = from = stop;
            if (end.Value == "\n") { Take(piece[..^1]); Break(); }
            else Take(piece);
        }
        return before != (Shown, _kept.Length);
    }

    /// <summary>A sentence, or the piece of a line that is left.</summary>
    void Take(string piece, string tail = "")
    {
        if (_line.Length == 0 && _mark.Length == 0 && Marker().Match(piece) is { Success: true } mark)
        {
            _mark = mark.Value;
            piece = piece[mark.Length..];
        }
        // An indented paragraph goes with the step above it: its spaces stay.
        else if (_line.Length == 0 && _mark.Length == 0 && _kept.Length > 0 && piece.StartsWith("  ", StringComparison.Ordinal) && piece.Trim().Length > 0) _mark = piece[..^piece.TrimStart(' ', '\t').Length];
        // «Pulsa **Exportar** [2].»: the sections go in the first line and under the answer.
        piece = Named().Replace(piece, "").Trim();
        // A table's rule under its titles («|---|---|») says nothing to check, but the table needs it: without it, its titles become a row.
        if (_line.Length == 0 && RichLines.IsTableRule(piece))
        {
            _line = piece.Trim();
            return;
        }
        if (piece.Length == 0 || !piece.Any(char.IsLetterOrDigit) && _line.Length == 0) return;
        if (check.Wrong(piece) is { } why)
        {
            if (why != AssistantWrong.Number || check.WithoutTail(piece) is not { } head) { Left.Add((piece, why)); return; }
            piece = head;
            Trimmed++;
        }
        _line += (_line.Length > 0 ? " " : "") + check.Shown(piece) + tail;
        Shown++;
    }

    void Break()
    {
        if (_line.Length > 0) _kept.Append(_mark).Append(_line);
        if (_line.Length > 0 || _mark.Length == 0) _kept.Append('\n');
        (_line, _mark) = ("", "");
    }
}
