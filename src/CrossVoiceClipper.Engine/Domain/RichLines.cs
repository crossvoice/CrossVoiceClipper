using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>M7.1 (D262): the guide's Markdown and the assistant's own as the lines both clients draw: paragraphs, list items, steps, headings and code, each
/// made of plain, bold and code pieces. Images are left out and a link keeps only its words. A table becomes one item for each row, which is what fits
/// in a panel.</summary>
internal static partial class RichLines
{
    [GeneratedRegex(@"^(\s*)(?:[-*•+])\s+(.*)$")]
    private static partial Regex Item();
    [GeneratedRegex(@"^(\s*)(\d{1,3})[.)]\s+(.*)$")]
    private static partial Regex Step();
    [GeneratedRegex(@"^\s*#{1,6}\s+(.*?)\s*#*$")]
    private static partial Regex Head();
    [GeneratedRegex(@"^\s*\|?(?:\s*:?-{2,}:?\s*\|)+\s*:?-*:?\s*$")]
    private static partial Regex TableRule();

    /// <summary>Whether a line is the rule under a table's titles («|---|---|»).</summary>
    internal static bool IsTableRule(string line) => TableRule().IsMatch(line);
    [GeneratedRegex(@"!\[[^\]]*\]\([^)]*\)")]
    private static partial Regex Image();
    [GeneratedRegex(@"\[([^\]]+)\]\([^)]*\)")]
    private static partial Regex Link();
    // «**Es *nombre***»: the bold ends at the last two of the three.
    [GeneratedRegex(@"\*\*(?<bold>.+?)\*\*(?!\*)|`(?<code>[^`]+)`|(?<![\p{L}\p{N}*])\*(?<soft>[^*\s](?:[^*]*[^*\s])?)\*(?![\p{L}\p{N}*])")]
    private static partial Regex Mark();

    /// <summary>The lines of a text, without the empty ones. <paramref name="codes"/>: names (the project's categories) that are drawn as code when they come
    /// in quotes, in place of them.</summary>
    public static IReadOnlyList<AssistantLineDto> Of(string markdown, IReadOnlyCollection<string>? codes = null)
    {
        var lines = new List<AssistantLineDto>();
        var known = codes is { Count: > 0 } ? codes.ToHashSet(StringComparer.OrdinalIgnoreCase) : null;
        var fenced = false;
        string[]? titles = null;
        // The count of the steps, the last number written, and whether something came after it that could be the end of the list.
        var (step, last, apart) = (0, 0, false);
        foreach (var raw in markdown.Replace("\r", "").Split('\n'))
        {
            var line = Image().Replace(raw, "").TrimEnd();
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal)) { fenced = !fenced; continue; }
            if (fenced)
            {
                if (line.Trim().Length > 0) lines.Add(new AssistantLineDto(AssistantLineKinds.Code, [new AssistantSpanDto(line.Trim())]));
                continue;
            }
            if (line.TrimStart().StartsWith('|'))
            {
                var cells = line.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                if (TableRule().IsMatch(line)) continue;
                if (titles is null) { titles = cells; continue; }
                lines.Add(new AssistantLineDto(AssistantLineKinds.Item, Spans(Row(titles, cells), known)));
                continue;
            }
            titles = null;
            if (line.Trim().Length == 0) continue;
            if (Head().Match(line) is { Success: true } head)
            {
                (step, last) = (0, 0);
                lines.Add(new AssistantLineDto(AssistantLineKinds.Head, Spans(head.Groups[1].Value.Trim('*'), known)));
            }
            else if (Step().Match(line) is { Success: true } numbered)
            {
                // Counted here: a step left out (a sentence Clipper could not check) must not leave a hole. After a paragraph the count goes on, unless the numbers start again.
                var level = Level(numbered.Groups[1].Value);
                if (level == 0)
                {
                    var written = int.Parse(numbered.Groups[2].Value, CultureInfo.InvariantCulture);
                    step = apart && written <= last ? 1 : step + 1;
                    (last, apart) = (written, false);
                }
                lines.Add(new AssistantLineDto(AssistantLineKinds.Step, Spans(numbered.Groups[3].Value, known), level > 0 ? numbered.Groups[2].Value : step.ToString(CultureInfo.InvariantCulture), level));
            }
            else if (Item().Match(line) is { Success: true } item)
                lines.Add(new AssistantLineDto(AssistantLineKinds.Item, Spans(item.Groups[2].Value, known), null, Level(item.Groups[1].Value)));
            else
            {
                apart = true;
                lines.Add(new AssistantLineDto(AssistantLineKinds.Text, Spans(line.TrimStart('>', ' '), known)));
            }
        }
        return lines;
    }

    static int Level(string indent) => Math.Min(2, indent.Replace("\t", "   ").Length / 2);

    /// <summary>A table's row as a sentence: its first cell in bold, then each one, named by its column when there are several.</summary>
    static string Row(string[] titles, string[] cells)
    {
        if (cells.Length == 0) return "";
        var rest = cells.Skip(1).Select((c, i) => cells.Length > 2 && i + 1 < titles.Length ? $"{titles[i + 1]}: {c}" : c).Where(c => c.Length > 0);
        var first = cells[0].StartsWith("**", StringComparison.Ordinal) || cells[0].StartsWith('`') ? cells[0] : $"**{cells[0]}**";
        return first + ". " + string.Join("; ", rest);
    }

    static IReadOnlyList<AssistantSpanDto> Spans(string text, HashSet<string>? codes)
    {
        text = Link().Replace(text, "$1");
        var spans = new List<AssistantSpanDto>();
        void Plain(string part)
        {
            // Marks that close nothing («**one **inside****»).
            part = part.Replace("**", "");
            if (part.Length == 0) return;
            if (codes is null) { spans.Add(new AssistantSpanDto(part)); return; }
            var at = 0;
            foreach (Match quoted in Quoted().Matches(part))
            {
                if (!codes.Contains(quoted.Groups[1].Value)) continue;
                if (quoted.Index > at) spans.Add(new AssistantSpanDto(part[at..quoted.Index]));
                spans.Add(new AssistantSpanDto(quoted.Groups[1].Value, AssistantSpanStyles.Code));
                at = quoted.Index + quoted.Length;
            }
            if (at < part.Length) spans.Add(new AssistantSpanDto(part[at..]));
        }
        var from = 0;
        foreach (Match mark in Mark().Matches(text))
        {
            Plain(text[from..mark.Index]);
            from = mark.Index + mark.Length;
            if (mark.Groups["bold"] is { Success: true } bold)
            {
                var name = Bare(bold.Value);
                spans.Add(codes is not null && codes.Contains(name.Trim('«', '»', '"', '“', '”')) ? new AssistantSpanDto(name.Trim('«', '»', '"', '“', '”'), AssistantSpanStyles.Code) : new AssistantSpanDto(name, AssistantSpanStyles.Bold));
            }
            else if (mark.Groups["code"] is { Success: true } code) spans.Add(new AssistantSpanDto(code.Value, AssistantSpanStyles.Code));
            else Plain(mark.Groups["soft"].Value);
        }
        Plain(text[from..]);
        return spans;
    }

    [GeneratedRegex("[\"«“]([^\"«»“”]{1,60})[\"»”]")]
    private static partial Regex Quoted();

    /// <summary>A name without the marks inside it («Es *nombre*»).</summary>
    public static string Bare(string text) => text.Replace("`", "").Replace("*", "");

    /// <summary>The names in bold of a text, in order.</summary>
    public static IEnumerable<Match> Bolds(string markdown) => Mark().Matches(markdown).Where(m => m.Groups["bold"].Success);

    /// <summary>The lines as plain text, as the model is told of its own answer in the next question.</summary>
    public static string Plain(IReadOnlyList<AssistantLineDto> lines)
    {
        var s = new StringBuilder();
        foreach (var line in lines)
        {
            if (s.Length > 0) s.Append('\n');
            s.Append(line.Kind switch { AssistantLineKinds.Step => line.Mark + ". ", AssistantLineKinds.Item => "- ", _ => "" });
            foreach (var span in line.Spans) s.Append(span.Text);
        }
        return s.ToString();
    }
}
