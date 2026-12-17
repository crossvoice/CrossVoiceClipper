using System.Text.RegularExpressions;
using System.Xml.Linq;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Tests;

/// <summary>Checks on the source tree (D10, D50): the Spanish and English catalogs
/// match, every key the Desktop uses exists, public text in XAML comes from the catalogs, and
/// the Desktop uses only the Engine's Contracts and Client. L1: they read the Windows Desktop's source, so they run on Windows,
/// where the Desktop is built; the Linux build carries no repository.</summary>
static partial class SourceTests
{
    static readonly string[] KeySections =
    [
        "App", "Window", "Brand", "Nav", "Footer", "Tip", "Banner", "Common", "Projects", "Library", "Detail", "Project",
        "Settings", "FirstStart", "NameDialog", "Delete", "ChangeLibrary", "Diagnostics", "Time", "Models",
        "Templates", "Category", "ChangeTemplate", "Sources", "Voices", "Extraction", "Clips", "Report", "Update", "Instance",
    ];

    // Brand words and symbols that are the same in every language.
    static readonly HashSet<string> InvariantLiterals = ["Cross", "Voice", "Clipper", "–", "▫", "×", " ", "F2"];

    static string Root
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CrossVoiceClipper.slnx"))) directory = directory.Parent;
            return directory?.FullName ?? throw new Exception("repository root not found");
        }
    }

    static string Desktop => Path.Combine(Root, "src", "CrossVoiceClipper.Desktop");

    static Dictionary<string, string> Catalog(string file) =>
        XDocument.Load(Path.Combine(Desktop, "Localization", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    static IEnumerable<string> Files(string pattern) =>
        Directory.EnumerateFiles(Desktop, pattern, SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar));

    public static void Register(TestRunner t)
    {
        t.AddWindows("localization: Spanish and English catalogs have the same keys and placeholders", () =>
        {
            var en = Catalog("Strings.resx");
            var es = Catalog("Strings.es.resx");
            var missing = en.Keys.Except(es.Keys).Concat(es.Keys.Except(en.Keys)).ToList();
            Assert.True(missing.Count == 0, "same keys; differing: " + string.Join(", ", missing));
            var empty = en.Where(p => p.Value.Trim().Length == 0).Concat(es.Where(p => p.Value.Trim().Length == 0)).Select(p => p.Key).ToList();
            Assert.True(empty.Count == 0, "no empty texts: " + string.Join(", ", empty));
            var placeholders = en.Keys.Where(k => !Placeholders(en[k]).SetEquals(Placeholders(es[k]))).ToList();
            Assert.True(placeholders.Count == 0, "same placeholders: " + string.Join(", ", placeholders));
        });

        t.AddWindows("localization: every key used by the Desktop exists", () =>
        {
            var catalog = Catalog("Strings.resx");
            var used = new HashSet<string>();
            foreach (var file in Files("*.xaml"))
                foreach (Match m in LocMarkup().Matches(File.ReadAllText(file))) used.Add(m.Groups[1].Value);
            foreach (var file in Files("*.cs"))
                foreach (Match m in KeyLiteral().Matches(File.ReadAllText(file)))
                    if (KeySections.Contains(m.Groups[1].Value)) used.Add(m.Groups[0].Value.Trim('"'));
            var missing = used.Where(k => !catalog.ContainsKey(k) && !(catalog.ContainsKey(k + ".One") && catalog.ContainsKey(k + ".Other"))).ToList();
            Assert.True(used.Count > 100, $"keys found in the sources ({used.Count})");
            Assert.True(missing.Count == 0, "keys missing from the catalog: " + string.Join(", ", missing));
        });

        t.AddWindows("localization: the loading screen has exactly its phrases in both catalogs", () =>
        {
            // The keys are built at run time (Splash.Message01...), so the key scan above cannot see them.
            var source = File.ReadAllText(Path.Combine(Desktop, "Views", "StartupSplash.cs"));
            var count = int.Parse(Regex.Match(source, @"MessageCount = (\d+);").Groups[1].Value);
            Assert.True(count == 30, $"phrase count in the source ({count})");
            var expected = Enumerable.Range(1, count).Select(i => $"Splash.Message{i:00}").ToHashSet();
            foreach (var file in new[] { "Strings.resx", "Strings.es.resx" })
            {
                var present = Catalog(file).Keys.Where(k => k.StartsWith("Splash.Message", StringComparison.Ordinal)).ToHashSet();
                Assert.True(present.SetEquals(expected), $"{file}: phrases differ: " + string.Join(", ", present.Except(expected).Concat(expected.Except(present))));
            }
        });

        t.AddWindows("localization: every error and event code has its text", () =>
        {
            var catalog = Catalog("Strings.resx");
            var missing = ErrorCodes.All.SelectMany(c => new[] { $"Error.{c}.Title", $"Error.{c}.Help" })
                .Concat(EventCodes.All.Select(c => $"Event.{c}"))
                .Where(k => !catalog.ContainsKey(k)).ToList();
            Assert.True(missing.Count == 0, "missing: " + string.Join(", ", missing));
        });

        t.AddWindows("localization: every language a source can have is named in both catalogs (S3)", () =>
        {
            // «Lang.» keys are built at run time from the Engine's list, so the key scan cannot see them.
            foreach (var file in new[] { "Strings.resx", "Strings.es.resx" })
            {
                var catalog = Catalog(file);
                var missing = SourceLanguages.Codes.Where(c => !catalog.ContainsKey("Lang." + c)).ToList();
                Assert.True(missing.Count == 0, $"{file}: languages without a name: " + string.Join(", ", missing));
                var extra = catalog.Keys.Where(k => k.StartsWith("Lang.", StringComparison.Ordinal) && !SourceLanguages.Codes.Contains(k[5..])).ToList();
                Assert.True(extra.Count == 0, $"{file}: names of unknown languages: " + string.Join(", ", extra));
            }
        });

        t.AddWindows("localization: every replacement word is named in both catalogs (S10)", () =>
        {
            // «Report.Token.» keys are built at run time from the Engine's list.
            var expected = ReportCatalog.TokenKinds.Select(k => "Report.Token." + k).ToList();
            foreach (var file in new[] { "Strings.resx", "Strings.es.resx" })
            {
                var catalog = Catalog(file);
                var missing = expected.Where(k => !catalog.ContainsKey(k)).ToList();
                Assert.True(missing.Count == 0, $"{file}: missing: " + string.Join(", ", missing));
            }
        });

        t.AddWindows("localization: XAML has no public literal text", () =>
        {
            var offenders = new List<string>();
            foreach (var file in Files("*.xaml"))
                foreach (Match m in TextAttribute().Matches(File.ReadAllText(file)))
                {
                    var value = m.Groups[2].Value;
                    if (value.StartsWith('{') || InvariantLiterals.Contains(value) || !value.Any(char.IsLetter)) continue;
                    offenders.Add($"{Path.GetFileName(file)}: {m.Groups[1].Value}=\"{value}\"");
                }
            Assert.True(offenders.Count == 0, "literals: " + string.Join("; ", offenders));
        });

        t.AddWindows("theme: resource keys are unique across the theme dictionaries", () =>
        {
            // A brush and a style with the same key make the later one win silently, and a
            // DynamicResource then receives the wrong type at run time.
            var keys = Directory.EnumerateFiles(Path.Combine(Desktop, "Theme"), "*.xaml")
                .SelectMany(f => ResourceKey().Matches(File.ReadAllText(f)).Select(m => m.Groups[1].Value)).ToList();
            var duplicates = keys.GroupBy(k => k).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.True(keys.Count > 50, $"theme keys found ({keys.Count})");
            Assert.True(duplicates.Count == 0, "duplicate keys: " + string.Join(", ", duplicates));
        });

        t.AddWindows("theme: no Loaded trigger animates a template part by name", () =>
        {
            // A collapsed control is loaded before its template exists, so a storyboard that
            // looks a part up by name fails (my S1 check: 26 diagnostics errors). The
            // animation belongs on the part itself.
            var offenders = Files("*.xaml")
                .Where(f => Regex.IsMatch(File.ReadAllText(f), @"<ControlTemplate\.Triggers>(?:(?!</ControlTemplate\.Triggers>).)*?FrameworkElement\.Loaded(?:(?!</ControlTemplate\.Triggers>).)*?Storyboard\.TargetName", RegexOptions.Singleline))
                .Select(Path.GetFileName).ToList();
            Assert.True(offenders.Count == 0, "files: " + string.Join(", ", offenders));
        });

        t.Add("models: system memory reads as PCs are sold, in GB (M1, 174 B)", () =>
        {
            const long Gib = 1L << 30;
            static int Gb(double gib) => CrossVoiceClipper.Desktop.Localization.SystemMemorySize.Gigabytes((long)(gib * Gib));
            Assert.Equal(32, Gb(30), "the catalog's 30 GiB threshold reads as 32");
            Assert.Equal(32, Gb(31), "a PC sold with 32 GB, which reports 31 GiB");
            Assert.Equal(16, Gb(15.9), "a PC sold with 16 GB");
            Assert.Equal(16, Gb(16), "exactly 16 GiB");
            Assert.Equal(8, Gb(7.8), "a PC sold with 8 GB");
            Assert.Equal(12, Gb(11.9), "12 GB");
            Assert.Equal(24, Gb(23.5), "24 GB");
            Assert.Equal(48, Gb(32.5), "more than 32 GiB is the next size");
            Assert.Equal(64, Gb(63.8), "64 GB");
            Assert.Equal(96, Gb(95.5), "96 GB");
            Assert.Equal(128, Gb(127.9), "128 GB");
            Assert.Equal(6, Gb(5.9), "below 8 GiB, the GiB rounded up");
            Assert.Equal(1, Gb(0.2), "never 0");
            Assert.Equal(192, Gb(191.5), "above 128 GiB, the GiB rounded up");
        });

        t.AddWindows("layering: the Desktop uses only the Engine's Contracts and Client", () =>
        {
            var offenders = Files("*.cs")
                .Where(f => InternalLayer().IsMatch(File.ReadAllText(f)))
                .Select(Path.GetFileName).ToList();
            Assert.True(offenders.Count == 0, "files using internal Engine layers: " + string.Join(", ", offenders));
        });
    }

    static HashSet<string> Placeholders(string text) => [.. Placeholder().Matches(text).Select(m => m.Value)];

    [GeneratedRegex(@"\{l:Loc ([A-Za-z0-9_.]+)\}")]
    private static partial Regex LocMarkup();

    [GeneratedRegex(@"""([A-Z][A-Za-z]+)(\.[A-Za-z0-9_]+)+""")]
    private static partial Regex KeyLiteral();

    [GeneratedRegex(@"\b(Text|Content|ToolTip|Header|Title)=""([^""]*)""")]
    private static partial Regex TextAttribute();

    [GeneratedRegex(@"CrossVoiceClipper\.Engine\.(Domain|Application|Infrastructure)\b")]
    private static partial Regex InternalLayer();

    [GeneratedRegex(@"\{[a-z]+\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"x:Key=""([^""]+)""")]
    private static partial Regex ResourceKey();
}
