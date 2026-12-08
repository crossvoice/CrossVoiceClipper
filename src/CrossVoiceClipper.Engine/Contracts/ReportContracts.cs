namespace CrossVoiceClipper.Engine.Contracts;

/// <summary>S10 (D134, D135): the types and areas a report is classified with. The ids travel to Overlay's reporting
/// service in Clipper's classification catalog; the Desktop names them from its catalogs («Report.Area.&lt;id&gt;»).</summary>
public static class ReportCatalog
{
    public const string CatalogVersion = "clipper-areas/1";
    public const string Technical = "technical";
    public const string Suggestion = "suggestion";

    public static readonly IReadOnlyList<string> TechnicalAreas =
        ["sources", "voices", "extraction", "library", "exports", "models-gpu", "settings", "performance-startup", "other-technical"];

    public static readonly IReadOnlyList<string> SuggestionAreas =
        ["interface-usability", "feature-request", "accessibility", "other-feedback"];

    public static IReadOnlyList<string> AreasOf(string type) => type switch
    {
        Technical => TechnicalAreas,
        Suggestion => SuggestionAreas,
        _ => [],
    };

    /// <summary>The longest text a report takes, as Overlay's service does.</summary>
    public const int MaxText = 6000;

    /// <summary>The consent notice a report is shown under (sheet 104 case 7); sent with each report.</summary>
    public const string NoticeVersion = "clipper-reports-1";

    /// <summary>At most this many errors and warnings of the last 7 days go in a report, the newest ones (D138 point 3).</summary>
    public const int MaxEvents = 300;

    /// <summary>The reports sent from this PC that are remembered, newest first (point 7).</summary>
    public const int SentKept = 20;

    /// <summary>The kinds of the words that replace names and paths (point 4). The Desktop gives each its word in the
    /// interface language, so a report reads «‹archivo 3›» in Spanish and «‹file 3›» in English.</summary>
    public static readonly IReadOnlyList<string> TokenKinds =
        ["project", "source", "file", "folder", "character", "template", "category", "profile", "link", "name", "value",
         "library", "export", "user", "computer", "removed"];
}

/// <summary>Asks the Engine to gather what a report would carry: <see cref="Words"/> holds, for every
/// <see cref="ReportCatalog.TokenKinds"/> kind, the word in <see cref="Language"/> that names a replaced value.</summary>
public sealed record ReportPreviewRequest(string Language, IReadOnlyDictionary<string, string> Words);

/// <summary>The PC facts a report carries (point 3).</summary>
public sealed record ReportSystemDto(string ClipperVersion, string Language, string OperatingSystem, string? GpuName, long? GpuMemoryBytes, string? GpuDriver);

/// <summary>An error or warning as the report carries it, with its names and paths already replaced; a detail written by a
/// tool is left out (<see cref="DetailRemoved"/>).</summary>
public sealed record ReportEventDto(DateTimeOffset Time, string Level, string Code, IReadOnlyDictionary<string, string> Args, string? Detail,
    bool DetailRemoved);

/// <summary>What a report will carry besides what the user writes, frozen as draft <see cref="DraftId"/>: sending that draft
/// sends exactly these events (point 5). <see cref="Errors"/> and <see cref="Warnings"/> count the last 7 days; at most
/// <see cref="ReportCatalog.MaxEvents"/> of them are in <see cref="Events"/>.</summary>
public sealed record ReportPreviewDto(Guid DraftId, ReportSystemDto System, IReadOnlyList<ReportEventDto> Events, int Errors, int Warnings);

/// <summary>An event's text in English, for the person who reads the report: its title and help with the replaced values.</summary>
public sealed record ReportEventTextDto(string Title, string Help);

/// <summary>Sends draft <see cref="DraftId"/> with what the user wrote. <see cref="Texts"/> holds one entry per draft event,
/// in order.</summary>
public sealed record ReportSendRequest(Guid DraftId, string Type, string Area, string Text, string? Contact, IReadOnlyList<ReportEventTextDto> Texts);

/// <summary>A report sent from this PC (sheet 104 cases 2 and 3): only here, with the beginning of its text.</summary>
public sealed record ReportSentDto(DateTimeOffset SentUtc, string Type, string Area, string Excerpt, string? Reference);
