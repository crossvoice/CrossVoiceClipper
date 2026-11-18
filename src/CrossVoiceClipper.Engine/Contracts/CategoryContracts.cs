namespace CrossVoiceClipper.Engine.Contracts;

/// <summary>What a category looks for (D35): a spoken phrase, a wordless special sound, or
/// either of them.</summary>
public static class CategoryKinds
{
    public const string Speech = "speech";
    public const string Sound = "sound";
    public const string SpeechOrSound = "speechOrSound";
    public static readonly IReadOnlyList<string> All = [Speech, Sound, SpeechOrSound];
}

/// <summary>The four groups of special sounds detected in the first version (D35).</summary>
public static class SoundGroups
{
    public const string Laughter = "laughter";
    public const string Screams = "screams";
    public const string CryingWhimpering = "cryingWhimpering";
    public const string SighsEffort = "sighsEffort";
    public static readonly IReadOnlyList<string> All = [Laughter, Screams, CryingWhimpering, SighsEffort];
}

/// <summary>Keys of <see cref="CategoryDto.Texts"/>: built-in categories carry Spanish and
/// English; a text the user wrote is stored once, under <see cref="Own"/>, and shows as written
/// in every interface language (D70).</summary>
public static class CategoryTexts
{
    public const string Own = "*";
}

/// <summary>What a category looks for, in one language: its definition, a few example lines
/// and what does not belong.</summary>
public sealed record CategoryTextDto(string Definition, IReadOnlyList<string> Examples, string Exclude);

/// <summary>One category of a template version. <see cref="Id"/> is stable inside its
/// template, across versions and renames; <see cref="Name"/> becomes the export name and the
/// <c>.cvo</c> command, so it is never translated (D26, D28, D70).</summary>
public sealed record CategoryDto(
    string Id,
    string Name,
    string? Group,
    string Kind,
    IReadOnlyList<string> SoundGroups,
    IReadOnlyDictionary<string, CategoryTextDto> Texts);

/// <summary>A category template as listed on the Categories page (screen 31 A).</summary>
public sealed record TemplateSummaryDto(
    string Id,
    string Name,
    bool BuiltIn,
    int? LatestVersion,
    bool HasDraft,
    int CategoryCount,
    string? BasedOn,
    int ProjectCount,
    int ProjectsBehind,
    int? BuiltInUpdate = null);

/// <summary>A template with the categories it shows: its draft when there is one, otherwise
/// its latest version. <see cref="Changes"/> marks the draft's categories as «added» or
/// «changed», and <see cref="Removed"/> holds the latest version's categories the draft
/// removed.</summary>
public sealed record TemplateDetailDto(
    TemplateSummaryDto Summary,
    IReadOnlyList<CategoryDto> Categories,
    IReadOnlyDictionary<string, string> Changes,
    IReadOnlyList<CategoryDto> Removed)
{
    public int ChangeCount => Changes.Count + Removed.Count;
}

public static class CategoryChanges
{
    public const string Added = "added";
    public const string Changed = "changed";
    public const string Removed = "removed";
}

/// <summary>A new template: empty, or a copy of another template's latest version.</summary>
public sealed record TemplateCreateRequest(string Name, string? CopyFrom);

public sealed record TemplateNameRequest(string Name);

public sealed record CategoryAddRequest(string Name, string? Group);

public sealed record CategoryAddedDto(TemplateDetailDto Template, string CategoryId);

// ---------------------------------------------------------------- suggestions (D73)

/// <summary>A group of the category suggestions, with its label in each language.</summary>
public sealed record SuggestionGroupDto(string Id, IReadOnlyDictionary<string, string> Label);

/// <summary>One of the prototype's category suggestions (D43, D73): the category it fills, with
/// its texts in Spanish and English.</summary>
public sealed record CategorySuggestionDto(
    string Id,
    string Group,
    string Name,
    string Kind,
    IReadOnlyList<string> SoundGroups,
    IReadOnlyList<string> Aliases,
    IReadOnlyDictionary<string, string> Label,
    IReadOnlyDictionary<string, CategoryTextDto> Texts);

public sealed record CategorySuggestionsDto(IReadOnlyList<SuggestionGroupDto> Groups, IReadOnlyList<CategorySuggestionDto> Suggestions);

public sealed record ApplySuggestionRequest(string SuggestionId);

/// <summary>Changes one category of a template's draft. A null field stays as it is; an empty
/// <see cref="Group"/> means no group. When the texts of a built-in, bilingual category are
/// edited, the category keeps one text of the user's own, starting from <see cref="Language"/>
/// (D70).</summary>
public sealed record CategoryUpdateRequest(
    string? Name = null,
    string? Group = null,
    string? Kind = null,
    IReadOnlyList<string>? SoundGroups = null,
    string? Definition = null,
    IReadOnlyList<string>? Examples = null,
    string? Exclude = null,
    string Language = Languages.English);

// ---------------------------------------------------------------- projects

/// <summary>The template copy a project keeps (D21, D70). <see cref="TemplateId"/> is null
/// when the template no longer exists; <see cref="LatestVersion"/> is the template's newest
/// published version, when it still exists.</summary>
public sealed record ProjectTemplateDto(
    string? TemplateId,
    string Name,
    int Version,
    int? LatestVersion,
    int CategoryCount,
    int EnabledCount)
{
    public bool TemplateDeleted => TemplateId is null;
    public bool UpdateAvailable => LatestVersion is int latest && latest > Version;
}

public sealed record ProjectCreateRequest(string Name, string? TemplateId);

public sealed record ProjectTemplateRequest(string TemplateId);

public sealed record CategorySwitchRequest(bool Enabled);

/// <summary>The project's audio override (D14): null follows the global setting.</summary>
public sealed record ProjectAudioRequest(bool? NoiseReduction);

public sealed record ProjectCategoryDto(CategoryDto Category, bool Enabled);

/// <summary>The «Ajustes del proyecto» tab (screen 33 B).</summary>
public sealed record ProjectCategoriesDto(
    Guid ProjectId,
    ProjectTemplateDto? Template,
    IReadOnlyList<ProjectCategoryDto> Categories,
    bool? NoiseReductionOverride,
    bool NoiseReductionDefault);

/// <summary>One difference between two versions of a template, by category identity.</summary>
public sealed record CategoryChangeDto(
    string CategoryId,
    string Change,
    CategoryDto? Before,
    CategoryDto? After,
    bool NameChanged,
    bool GroupChanged,
    bool KindChanged,
    bool TextChanged,
    bool? EnabledBefore);

/// <summary>What updating a project to its template's latest version would change
/// (screen 34 B, D21).</summary>
public sealed record TemplateUpdatePreviewDto(
    Guid ProjectId,
    string TemplateName,
    int FromVersion,
    int ToVersion,
    IReadOnlyList<CategoryChangeDto> Changes,
    int UnchangedCount);

/// <summary>Updates a project to <see cref="ToVersion"/>, switching on the new categories
/// listed in <see cref="Enable"/>; switches of the other categories carry over.</summary>
public sealed record TemplateUpdateRequest(int ToVersion, IReadOnlyList<string> Enable);

// ---------------------------------------------------------------- global settings

/// <summary>Processing defaults shared by every project (D14, D15, D19, D70).</summary>
public sealed record ProcessingSettingsDto(bool NoiseReduction, double VoiceMinSimilarity, double VoiceMargin, int ClipMaxSeconds);

public static class ProcessingLimits
{
    public const bool DefaultNoiseReduction = true;
    public const double DefaultMinSimilarity = 0.65;
    public const double DefaultMargin = 0.10;
    public const int DefaultClipMaxSeconds = 10;
    public const double MinSimilarityLow = 0.30;
    public const double MinSimilarityHigh = 0.95;
    public const double MarginLow = 0.00;
    public const double MarginHigh = 0.40;
    public const int ClipSecondsLow = 2;
    public const int ClipSecondsHigh = 30;

    public static ProcessingSettingsDto Defaults => new(DefaultNoiseReduction, DefaultMinSimilarity, DefaultMargin, DefaultClipMaxSeconds);
}

/// <summary>The five steps of the voice strictness scale (screen 35 B). «Normal» is the
/// prototype's 0.65 and 0.10 (D15); «Muy permisiva» starts at the 0.50 I used for a hard
/// voice in the prototype.</summary>
public static class VoiceStrictness
{
    public sealed record Step(string Key, double MinSimilarity, double Margin);

    public static readonly IReadOnlyList<Step> Steps =
    [
        new("veryLenient", 0.50, 0.05),
        new("lenient", 0.58, 0.08),
        new("normal", ProcessingLimits.DefaultMinSimilarity, ProcessingLimits.DefaultMargin),
        new("strict", 0.72, 0.13),
        new("veryStrict", 0.80, 0.16),
    ];

    /// <summary>The step whose two values match, or null for custom values.</summary>
    public static Step? Match(double minSimilarity, double margin) =>
        Steps.FirstOrDefault(s => Math.Abs(s.MinSimilarity - minSimilarity) < 0.0005 && Math.Abs(s.Margin - margin) < 0.0005);
}
