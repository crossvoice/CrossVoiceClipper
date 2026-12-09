using System.Globalization;
using System.Text;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Reports;

namespace CrossVoiceClipper.Engine.Client;

/// <summary>S11.4b (D197, D199 121 B): the text «Informar en GitHub» copies, in English for whoever reads the issue. The diagnostics sit in
/// one fenced code block, so GitHub shows them as written: nothing in them renders as Markdown or mentions a user. The newest events
/// that fit in <see cref="ReportCatalog.MaxIssueText"/> go, and the text says how many. The web client writes the same text
/// (`issues/text.ts`, <c>issueText</c>).</summary>
public static class ReportIssue
{
    /// <summary>What a detail a tool wrote reads as.</summary>
    public const string DetailRemoved = "‹a tool's text, left out›";

    /// <summary>The text for <paramref name="preview"/>; <paramref name="title"/> gives an event's English title.</summary>
    public static string Text(ReportPreviewDto preview, Func<ReportEventDto, string> title)
    {
        var blocks = new List<string>();
        var used = 1000;
        foreach (var item in preview.Events)
        {
            var block = Block(item, title(item));
            // The line before each block counts too.
            if (used + block.Length + 1 > ReportCatalog.MaxIssueText) break;
            used += block.Length + 1;
            blocks.Add(block);
        }
        var system = preview.System;
        var total = preview.Errors + preview.Warnings;
        var events = $"{total} in the last 7 days ({preview.Errors} {Plural(preview.Errors, "error")}, {preview.Warnings} {Plural(preview.Warnings, "warning")})";
        if (blocks.Count < total) events += $" · the newest {blocks.Count} go";
        var gpu = system.GpuName is null ? "no NVIDIA card was found"
            : string.Join(" · ", new[]
            {
                Clean(system.GpuName),
                system.GpuMemoryBytes is long bytes ? Math.Round(bytes / (double)(1L << 30), MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture) + " GB" : null,
                system.GpuDriver is { Length: > 0 } driver ? "driver " + Clean(driver) : null,
            }.Where(t => !string.IsNullOrEmpty(t)));
        var body = new StringBuilder()
            .Append("Clipper  ").Append(Clean(system.ClipperVersion)).Append(" · ").Append(LanguageName(system.Language)).Append('\n')
            .Append("OS       ").Append(Clean(system.OperatingSystem)).Append('\n')
            .Append("GPU      ").Append(gpu).Append('\n')
            .Append("Events   ").Append(events).Append('\n');
        foreach (var block in blocks) body.Append('\n').Append(block);
        var inner = body.ToString();
        var fence = new string('`', Math.Max(3, LongestRun(inner, '`') + 1));
        return "### Diagnostics\n\nCopied by CrossVoice Clipper's «Report on GitHub». The names and paths of the PC are replaced.\n\n"
            + fence + "text\n" + inner + fence + "\n";
    }

    static string Block(ReportEventDto item, string title)
    {
        var text = new StringBuilder()
            .Append(item.Time.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append(" UTC · ")
            .Append(item.Level).Append(" · ").Append(item.Code).Append('\n')
            .Append("  ").Append(OneLine(title)).Append('\n');
        if (item.Args.Count > 0) text.Append("  Data: ").Append(OneLine(string.Join(" · ", item.Args.Select(a => a.Key + " = " + a.Value)))).Append('\n');
        if (item.DetailRemoved) text.Append("  Detail: ").Append(DetailRemoved).Append('\n');
        else if (item.Detail is { Length: > 0 } detail)
            text.Append("  Detail: ").Append(Clean(detail).Replace("\r", "").TrimEnd(' ', '\t', '\n').Replace("\n", "\n          ")).Append('\n');
        return text.ToString();
    }

    static string Plural(int count, string word) => count == 1 ? word : word + "s";

    static string LanguageName(string language) => language switch
    {
        Languages.Spanish => "Spanish",
        Languages.English => "English",
        _ => Clean(language),
    };

    static string Clean(string text) => ReportRedactor.Sanitize(text);

    static string OneLine(string text) => Clean(text).Replace("\r", "").Replace('\n', ' ').Replace('\t', ' ');

    static int LongestRun(string text, char c)
    {
        int longest = 0, run = 0;
        foreach (var ch in text)
        {
            run = ch == c ? run + 1 : 0;
            if (run > longest) longest = run;
        }
        return longest;
    }
}
