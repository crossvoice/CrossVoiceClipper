using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Export;

namespace CrossVoiceClipper.Tests;

/// <summary>I1 (D2xx-languages, D2xx-translations): the 30-language roster, the languages Clipper ships, how a preferred language is resolved, the
/// cultures and plural forms, and what a catalog translated by a language model keeps of the English one. A missing text is not a failure here:
/// it shows in English and the catalog check (<c>tools/localization/catalog.py validate</c>) lists it until the release's batch.</summary>
static partial class LanguageTests
{
    static string Root
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CrossVoiceClipper.slnx"))) directory = directory.Parent;
            return directory?.FullName ?? throw new Exception("repository root not found");
        }
    }

    static string Localization => Path.Combine(Root, "src", "CrossVoiceClipper.Desktop", "Localization");

    static Dictionary<string, string> Catalog(string file) =>
        XDocument.Load(Path.Combine(Localization, file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    /// <summary>The languages with a catalog of their own besides English, by code.</summary>
    static IReadOnlyList<string> Translated() =>
        [.. Directory.EnumerateFiles(Localization, "Strings.*.resx").Select(f => Path.GetFileName(f)["Strings.".Length..^".resx".Length]).Order(StringComparer.Ordinal)];

    /// <summary>Words a translation keeps as they are: product, service and format names, and units.</summary>
    static readonly string[] Protected = ["CrossVoice", "Clipper", "Overlay", ".cvo", "GitHub", "YouTube", "Twitch", "NVIDIA", "GB", "MB"];

    public static void Register(TestRunner t)
    {
        t.Add("languages: the roster is Overlay's 30, and Clipper ships all of them, Arabic right to left (I1, I2, I3)", () =>
        {
            Assert.Equal(30, Languages.Roster.Count, "Overlay's 30");
            Assert.Equal(30, Languages.Roster.Select(l => l.Code).Distinct().Count(), "each once");
            Assert.True(Languages.Roster.All(l => l.Plurals.Contains("other") && l.NativeName.Length > 0 && l.EnglishName.Length > 0), "every language has «other» and its names");
            Assert.True(Languages.Supported.All(c => Languages.Find(c) is not null), "every supported language is in the roster");
            Assert.True(Languages.Supported.SequenceEqual(Languages.Roster.Select(l => l.Code).Where(Languages.IsSupported)), "in the roster's order");
            Assert.True(Languages.Supported.SequenceEqual(Languages.Roster.Select(l => l.Code)), "all 30 shipped");
            Assert.True(Languages.Roster.Where(l => Languages.Culture(l.Code).TextInfo.IsRightToLeft).Select(l => l.Code).SequenceEqual(["ar"]), "Arabic alone right to left");
            Assert.True(Languages.Roster.Where(l => !l.Translated).Select(l => l.Code).Order().SequenceEqual(["en", "es"]), "only Spanish and English are written by hand");
        });

        t.Add("languages: a list of preferred languages resolves to the first one Clipper speaks, as Overlay resolves them (I1, sheet 231)", () =>
        {
            Assert.Equal("de", Languages.Resolve(["de-CH", "en-US"]), "Swiss German is German");
            Assert.Equal("es", Languages.Resolve(["ca-ES", "es-ES"]), "Catalan is not spoken, Spanish next");
            Assert.Equal("en", Languages.Resolve(["et-EE"]), "none spoken: English");
            Assert.Equal("en", Languages.Resolve([null, "", "  "]), "nothing: English");
            Assert.Equal("es", Languages.Resolve(["es_419"]), "an underscore as a dash");
            Assert.Equal("ar", Languages.Resolve(["ar-SA", "en"]), "Arabic, since I3");
            Assert.True(Languages.Resolve(["zh-TW"]) == "zh-Hant" && Languages.Resolve(["zh-HK"]) == "zh-Hant" && Languages.Resolve(["zh-CN"]) == "zh-Hans"
                && Languages.Resolve(["pt"]) == "pt-PT" && Languages.Resolve(["pt-BR"]) == "pt-BR" && Languages.Resolve(["no"]) == "nb-NO" && Languages.Resolve(["ja-JP"]) == "ja",
                "Chinese by its script, Portuguese and Norwegian by their region (I2)");
            // The script and region rules, on the roster (whether or not each ships yet).
            Assert.True(Languages.Same("pt", "pt-BR") && Languages.Same("pt", "pt-PT") && Languages.Same("zh", "zh-Hant") && Languages.Same("no", "nb-NO"),
                "Whisper's codes are the same language as the interface's");
            Assert.True(!Languages.Same("es", "en") && !Languages.Same("yue", "zh-Hant") && !Languages.Same(null, "en"), "and different ones are not");
        });

        t.Add("languages: each culture writes on the Gregorian calendar, and CLDR's plural forms (I1)", () =>
        {
            var day = new DateTime(2026, 12, 22);
            foreach (var l in Languages.Roster)
            {
                var culture = Languages.Culture(l.Code);
                Assert.True(culture.DateTimeFormat.Calendar is GregorianCalendar, $"{l.Code}: Gregorian");
                Assert.True(day.ToString("yyyy", culture).EndsWith("2026", StringComparison.Ordinal) || day.ToString("yyyy", culture).Any(c => char.GetNumericValue(c) >= 0), $"{l.Code}: the year 2026");
            }
            Assert.Equal("2026", day.ToString("yyyy", Languages.Culture("th")), "Thai: not the Buddhist 2569");
            Assert.Equal("es-ES", Languages.Culture("es").Name, "Spanish as before");
            Assert.Equal("en-US", Languages.Culture("en").Name, "English as before");
            Assert.Equal("en-US", Languages.Culture("xx").Name, "an unknown code writes as English");
            Assert.Equal("one", Languages.PluralCategory("de", 1), "German one");
            Assert.Equal("other", Languages.PluralCategory("de", 0), "German zero is other");
            Assert.Equal("one", Languages.PluralCategory("fr", 0), "French zero is one");
            Assert.Equal("few", Languages.PluralCategory("pl", 3), "Polish 3");
            Assert.Equal("many", Languages.PluralCategory("pl", 5), "Polish 5");
            Assert.Equal("many", Languages.PluralCategory("ru", 11), "Russian 11");
            Assert.Equal("one", Languages.PluralCategory("ru", 21), "Russian 21");
            Assert.Equal("two", Languages.PluralCategory("ar", 2), "Arabic 2");
            Assert.Equal("other", Languages.PluralCategory("ja", 1), "Japanese has one form");
            Assert.Equal(".Few", Languages.PluralSuffix("few"), "the key's suffix");
        });

        t.Add("languages: the export's CSV separates columns as each language's spreadsheets read them (I1)", () =>
        {
            var entry = new CatalogEntry("id", "a.wav", "Mando", "yes", 1, "speech", "Ok", null, null, "a.mkv", 1.5, 2.25, 0.75, "person", "m", DateTimeOffset.UnixEpoch, "ab");
            string Header(string language) => System.Text.Encoding.UTF8.GetString(CatalogWriter.Csv([entry], language)).TrimStart('\uFEFF').Split("\r\n")[0];
            string Row(string language) => System.Text.Encoding.UTF8.GetString(CatalogWriter.Csv([entry], language)).Split("\r\n")[1];
            Assert.True(Header("es").Contains(';') && Row("es").Contains("1,500"), "Spanish: «;» and a decimal comma, as before");
            Assert.True(Header("en").Contains(',') && Row("en").Contains("1.500"), "English: «,» and a decimal point, as before");
            Assert.True(Header("de").Contains(';') && Row("de").Contains("1,500"), "German: «;» and a decimal comma");
        });

        t.AddWindows("languages: the languages Clipper ships are its catalogs, each language of the roster named in Spanish and English (I1)", () =>
        {
            var shipped = Translated().Append(Languages.English).Order(StringComparer.Ordinal).ToList();
            Assert.True(shipped.SequenceEqual(Languages.Supported.Order(StringComparer.Ordinal)), "Languages.Supported is the catalogs: " + string.Join(", ", shipped));
            var generated = Path.Combine(Root, "src", "CrossVoiceClipper.Web", "src", "generated");
            Assert.True(Languages.Supported.All(c => File.Exists(Path.Combine(generated, $"strings.{c}.json"))), "each with the web client's catalog");
            var flags = Path.Combine(Root, "src", "CrossVoiceClipper.Desktop", "Flags");
            var webFlags = Path.Combine(Root, "src", "CrossVoiceClipper.Web", "public", "flags");
            Assert.True(Languages.Roster.All(l => File.Exists(Path.Combine(flags, l.Flag + ".png")) && File.Exists(Path.Combine(webFlags, l.Flag + ".png"))), "every flag in both clients");
            foreach (var file in new[] { "Strings.resx", "Strings.es.resx" })
            {
                var catalog = Catalog(file);
                var missing = Languages.Roster.Where(l => !catalog.ContainsKey("Settings.Language.Name." + l.Code)).Select(l => l.Code).ToList();
                Assert.True(missing.Count == 0, $"{file}: languages without a name: " + string.Join(", ", missing));
            }
        });

        t.AddWindows("languages: a translated catalog keeps the English one's keys, placeholders, plural forms, names and script (I1, D2xx-translations)", () =>
        {
            var english = Catalog("Strings.resx");
            var families = english.Keys.Where(k => k.EndsWith(".Other", StringComparison.Ordinal) && english.ContainsKey(k[..^".Other".Length] + ".One"))
                .Select(k => k[..^".Other".Length]).ToHashSet(StringComparer.Ordinal);
            var forms = new[] { ".Zero", ".One", ".Two", ".Few", ".Many", ".Other" };
            foreach (var code in Translated().Where(c => c != Languages.Spanish))
            {
                var language = Languages.Find(code);
                Assert.True(language is not null, $"{code}: a language of the roster");
                var catalog = Catalog($"Strings.{code}.resx");
                var problems = new List<string>();
                foreach (var (key, text) in catalog)
                {
                    var form = forms.FirstOrDefault(f => key.EndsWith(f, StringComparison.Ordinal) && families.Contains(key[..^f.Length]));
                    var source = english.GetValueOrDefault(key) ?? (form is not null ? english[key[..^form.Length] + ".Other"] : null);
                    if (source is null) { problems.Add($"{key}: not in the English catalog"); continue; }
                    if (text.Trim().Length == 0) problems.Add($"{key}: empty");
                    // A singular form may write {count} where the English writes «1» (French's «one» also takes 0, Russian's 21).
                    var allowed = key.EndsWith(".One", StringComparison.Ordinal) ? Placeholders(source).Append("{count}").ToHashSet() : Placeholders(source).ToHashSet();
                    if (!Placeholders(source).IsSubsetOf(Placeholders(text)) || !Placeholders(text).IsSubsetOf(allowed)) problems.Add($"{key}: placeholders");
                    foreach (var word in Protected)
                        if (source.Contains(word, StringComparison.Ordinal) && !text.Contains(word, StringComparison.Ordinal)) problems.Add($"{key}: «{word}» changed");
                    if (text.FirstOrDefault(c => char.IsLetter(c) && !InScript(c, code)) is var other and not '\0') problems.Add($"{key}: «{other}» is not of its script");
                }
                // Every plural family it translates has every form the language needs.
                foreach (var family in families.Where(f => forms.Any(x => catalog.ContainsKey(f + x))))
                    foreach (var needed in language!.Plurals.Select(Languages.PluralSuffix))
                        if (!catalog.ContainsKey(family + needed) && !(needed == ".One" && !english.ContainsKey(family + ".One")))
                            problems.Add($"{family}: lacks {needed}");
                Assert.True(problems.Count == 0, $"{code}: " + string.Join("; ", problems.Take(20)) + (problems.Count > 20 ? $" … ({problems.Count})" : ""));
            }
        });
    }

    /// <summary>Whether a letter belongs to a language's script; Latin letters are allowed everywhere (names, units, formats).</summary>
    static bool InScript(char c, string code)
    {
        if (c <= 0x024F || c is >= '\u1E00' and <= '\u1EFF') return true;
        return code switch
        {
            "el" => c is >= '\u0370' and <= '\u03FF' or >= '\u1F00' and <= '\u1FFF',
            "ru" or "uk" => c is >= '\u0400' and <= '\u04FF',
            "ja" => c is '\u3005' or >= '\u3040' and <= '\u30FF' or >= '\u3400' and <= '\u4DBF' or >= '\u4E00' and <= '\u9FFF' or >= '\uFF00' and <= '\uFFEF',
            "zh-Hans" or "zh-Hant" => c is '\u3005' or >= '\u3400' and <= '\u4DBF' or >= '\u4E00' and <= '\u9FFF' or >= '\uFF00' and <= '\uFFEF',
            "ko" => c is >= '\uAC00' and <= '\uD7AF' or >= '\u1100' and <= '\u11FF' or >= '\u3130' and <= '\u318F',
            "hi" => c is >= '\u0900' and <= '\u097F',
            "th" => c is >= '\u0E00' and <= '\u0E7F',
            "ar" => c is >= '\u0600' and <= '\u06FF' or >= '\u0750' and <= '\u077F' or >= '\uFB50' and <= '\uFDFF' or >= '\uFE70' and <= '\uFEFF',
            _ => false,
        };
    }

    static HashSet<string> Placeholders(string text) => [.. Placeholder().Matches(text).Select(m => m.Value)];

    [GeneratedRegex(@"\{[A-Za-z]+\}")]
    private static partial Regex Placeholder();
}
