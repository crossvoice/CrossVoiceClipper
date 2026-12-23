using System.Text;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Infrastructure.Guide;

/// <summary>A section of the guide: its page and heading in its language and its text without images or links. <see cref="Id"/> is the same in both
/// languages: the English page's name and the section's place in it. <see cref="Under"/>: the heading above it, for a section inside another.</summary>
internal sealed record GuideSection(string Id, int Index, string Page, string Heading, string Text, string Under = "")
{
    public string Path => Heading.Length == 0 ? Page : $"{Page} › {Heading}";
}

/// <summary>M7.1 (D262): the user's guide (docs/wiki) inside the program, in both languages, so it is the installed version's. The two run in parallel, which a test
/// holds: the same sections in the same order, each with the same names in bold. So a section found in one language is shown in the other, and a
/// button is named as the screen has it when I ask in the language the interface is not in (D262).</summary>
internal sealed partial class GuideBook
{
    static readonly Lazy<GuideBook> Loaded = new(() => new GuideBook());
    public static GuideBook Current => Loaded.Value;

    readonly Dictionary<string, IReadOnlyList<GuideSection>> _sections = [];
    readonly Dictionary<string, GuideSearch> _search = [];
    readonly Dictionary<string, string> _contents = [];

    [GeneratedRegex(@"^- \[([^\]]+)\]\(([^)]+)\)\s*$", RegexOptions.Multiline)]
    private static partial Regex Listed();
    [GeneratedRegex("(?m)^(?=#{2,3} )")]
    private static partial Regex Sections();
    [GeneratedRegex(@"^#{2,3} (.+)$")]
    private static partial Regex Heading();
    [GeneratedRegex(@"!\[[^\]]*\]\([^)]*\)\n*")]
    private static partial Regex Image();
    [GeneratedRegex(@"\[([^\]]+)\]\([^)]*\)")]
    private static partial Regex Link();
    // The last line of each page goes to it in the other language.
    [GeneratedRegex(@"^\*\[(?:English|Español)\]\([^)]*\)\*\s*$", RegexOptions.Multiline)]
    private static partial Regex Other();

    GuideBook()
    {
        // The wiki's own list of pages, first the English ones and then the Spanish, in the same order.
        var listed = Listed().Matches(Read("_Sidebar")).Select(m => (Title: m.Groups[1].Value, File: m.Groups[2].Value)).ToList();
        var half = listed.Count / 2;
        foreach (var (language, pages) in new[] { (Languages.English, listed[..half]), (Languages.Spanish, listed[half..]) })
        {
            var sections = new List<GuideSection>();
            for (var p = 0; p < pages.Count; p++)
            {
                var place = 0;
                var under = "";
                foreach (var part in Sections().Split(Read(pages[p].File)).Where(s => s.Trim().Length > 0))
                {
                    var heading = Heading().Match(part.Split('\n')[0]);
                    var text = heading.Success ? part[(part.IndexOf('\n') + 1)..] : part;
                    text = Link().Replace(Image().Replace(Other().Replace(text, ""), ""), "$1").Trim();
                    var name = heading.Success ? heading.Groups[1].Value.Trim() : "";
                    var inside = part.StartsWith("### ", StringComparison.Ordinal);
                    sections.Add(new GuideSection($"{listed[p].File}/{place++}", sections.Count, pages[p].Title, name, text, inside ? under : ""));
                    if (!inside) under = name;
                }
            }
            _sections[language] = sections;
            _search[language] = new GuideSearch(sections, language);
            _contents[language] = string.Join('\n', sections.Select(s => $"{s.Index + 1} {(s.Under.Length > 0 ? $"{s.Page} › {s.Under} › {s.Heading}" : s.Path)}"));
        }
    }

    static string Read(string file)
    {
        using var stream = typeof(GuideBook).Assembly.GetManifestResourceStream($"CrossVoiceClipper.Engine.guide.{file}.md") ?? throw new InvalidOperationException($"the guide's page {file} is not in the Engine");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd().Replace("\r", "");
    }

    static string Known(string language) => language == Languages.Spanish ? Languages.Spanish : Languages.English;

    public IReadOnlyList<GuideSection> In(string language) => _sections[Known(language)];

    /// <summary>The guide's table of contents, a numbered line for each section, for the model to pick from.</summary>
    public string Contents(string language) => _contents[Known(language)];

    /// <summary>A section by its id, with its names as <paramref name="screen"/>'s language has them; null when there is none.</summary>
    public GuideSection? Find(string id, string language, string screen) => In(language).FirstOrDefault(s => s.Id == id) is { } found ? OnScreen(found, language, screen) : null;

    /// <summary>The sections that fit a question, the nearest first and never more than <paramref name="most"/>. <paramref name="before"/> is the question before it, which counts less,
    /// for one that only makes sense after it; <paramref name="asked"/> is what the model understood, in English, once it has read it. A question with
    /// nothing of the guide in it («gracias») has none.</summary>
    public IReadOnlyList<GuideSection> Search(string question, string language, int most, string? before = null, string? asked = null)
    {
        language = Known(language);
        if (GuideSearch.IsCourtesy(question)) return [];
        var scores = new double[_sections[language].Count];
        void Add(double[] found, double weight)
        {
            for (var i = 0; i < scores.Length; i++) scores[i] += weight * found[i];
        }
        Add(_search[language].Score(question), 1);
        if (asked is { Length: > 0 }) Add(_search[Languages.English].Score(asked), 1);
        // A question that hardly says anything by itself («¿y si no me deja?») is about what the one before it was.
        if (before is { Length: > 0 }) Add(_search[language].Score(before), GuideSearch.Told(question, language) >= 3 ? 0.2 : 0.6);
        return [.. scores.Select((score, i) => (score, i)).Where(x => x.score > Least).OrderByDescending(x => x.score).ThenBy(x => x.i).Take(most).Select(x => _sections[language][x.i])];
    }

    /// <summary>What a section has to share with the question: one word that is not everywhere.</summary>
    const double Least = 1.5;

    /// <summary>D262: the section's buttons and pages as they are on the screen, when it is in the other language: the n-th name in bold of a section is the
    /// n-th one of its other language, and it is only changed when the catalogs say that they are the same.</summary>
    public GuideSection OnScreen(GuideSection section, string language, string screen)
    {
        // I4: a screen in a language the guide is not written in: each name in bold, by its catalog key, as that screen shows it.
        if (Languages.IsSupported(screen) && screen is not (Languages.Spanish or Languages.English)) return OnOtherScreen(section, Known(language), screen);
        (language, screen) = (Known(language), Known(screen));
        if (language == screen) return section;
        var (mine, theirs) = (RichLines.Bolds(section.Text).ToList(), RichLines.Bolds(_sections[screen][section.Index].Text).ToList());
        if (mine.Count != theirs.Count) return section;
        var text = new StringBuilder();
        var at = 0;
        for (var i = 0; i < mine.Count; i++)
        {
            var (here, there) = (mine[i].Groups["bold"], theirs[i].Groups["bold"]);
            // A word that is only stressed («es **automática**») starts in lower case, and stays in the sentence's language.
            if (char.IsLower(here.Value[0]) || !ScreenNames.Current.Same(RichLines.Bare(here.Value), language, RichLines.Bare(there.Value))) continue;
            text.Append(section.Text, at, here.Index - at).Append(there.Value);
            at = here.Index + here.Length;
        }
        return at == 0 ? section : section with { Text = text.Append(section.Text, at, section.Text.Length - at).ToString() };
    }

    static GuideSection OnOtherScreen(GuideSection section, string language, string screen)
    {
        var text = new StringBuilder();
        var at = 0;
        foreach (var bold in RichLines.Bolds(section.Text))
        {
            var here = bold.Groups["bold"];
            if (char.IsLower(here.Value[0]) || ScreenNames.Current.Translate(RichLines.Bare(here.Value), language, screen) is not { } there) continue;
            text.Append(section.Text, at, here.Index - at).Append(here.Value.Replace(RichLines.Bare(here.Value), there, StringComparison.Ordinal));
            at = here.Index + here.Length;
        }
        return at == 0 ? section : section with { Text = text.Append(section.Text, at, section.Text.Length - at).ToString() };
    }
}
