namespace CrossVoiceClipper.Engine.Contracts;

/// <summary>Error reports (S10, D138; S11.4b, D197): what the diagnostics a GitHub issue carries hold, and where the issue opens.</summary>
public static class ReportCatalog
{
    /// <summary>At most this many errors and warnings of the last 7 days go in a report, the newest ones (D138 point 3).</summary>
    public const int MaxEvents = 300;

    /// <summary>The new issue «Informar en GitHub» opens: the bug report form, with no data in the address (D197).</summary>
    public const string IssueAddress = "https://github.com/crossvoice/CrossVoiceClipper/issues/new?template=bug_report.yml";

    /// <summary>The most characters the copied text takes: GitHub refuses an issue body over 65,536, and the user writes the rest.</summary>
    public const int MaxIssueText = 60_000;

    /// <summary>The kinds of the words that replace names and paths (point 4). The client gives each its word, so the text reads
    /// «‹file 3›».</summary>
    public static readonly IReadOnlyList<string> TokenKinds =
        ["project", "source", "file", "folder", "character", "template", "category", "profile", "link", "name", "value",
         "library", "export", "user", "computer", "removed"];
}

/// <summary>Asks the Engine to gather what a report carries: <see cref="Words"/> holds, for every
/// <see cref="ReportCatalog.TokenKinds"/> kind, the word that names a replaced value; <see cref="Language"/> is the interface
/// language the report names.</summary>
public sealed record ReportPreviewRequest(string Language, IReadOnlyDictionary<string, string> Words);

/// <summary>The PC facts a report carries (point 3).</summary>
public sealed record ReportSystemDto(string ClipperVersion, string Language, string OperatingSystem, string? GpuName, long? GpuMemoryBytes, string? GpuDriver);

/// <summary>An error or warning as the report carries it, with its names and paths already replaced; a detail written by a
/// tool is left out (<see cref="DetailRemoved"/>).</summary>
public sealed record ReportEventDto(DateTimeOffset Time, string Level, string Code, IReadOnlyDictionary<string, string> Args, string? Detail,
    bool DetailRemoved);

/// <summary>What a report carries. <see cref="Errors"/> and <see cref="Warnings"/> count the last 7 days; at most
/// <see cref="ReportCatalog.MaxEvents"/> of them are in <see cref="Events"/>, newest first.</summary>
public sealed record ReportPreviewDto(ReportSystemDto System, IReadOnlyList<ReportEventDto> Events, int Errors, int Warnings);
