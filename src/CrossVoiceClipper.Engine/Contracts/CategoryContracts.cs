using System.Text.Json.Serialization;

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

/// <summary>One category of a template. <see cref="Id"/> is stable inside its template, across
/// edits and renames; <see cref="Name"/> becomes the export name and the <c>.cvo</c> command, so it
/// is never translated (D26, D28, D70).</summary>
public sealed record CategoryDto(
    string Id,
    string Name,
    string? Group,
    string Kind,
    IReadOnlyList<string> SoundGroups,
    IReadOnlyDictionary<string, CategoryTextDto> Texts,
    // D114: a speech category whose lines can span several sentences (quotes): consecutive sentences of the same
    // character with short pauses are classified together. Written only when on, so a template's stored content, and
    // a built-in template's fingerprint (D72), stay as they were.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool MultiSentence = false);

/// <summary>A category template as listed on the Categories page (screen 31 A). Templates have no
/// versions (D83): every edit applies at once to the projects that use it.
/// <see cref="BuiltInUpdate"/> is a later Clipper's version of an edited built-in template, waiting
/// for the user's choice (D72).</summary>
public sealed record TemplateSummaryDto(
    string Id,
    string Name,
    bool BuiltIn,
    int CategoryCount,
    string? BasedOn,
    int ProjectCount,
    int? BuiltInUpdate = null);

/// <summary>A template with its categories, in template order.</summary>
public sealed record TemplateDetailDto(TemplateSummaryDto Summary, IReadOnlyList<CategoryDto> Categories);

/// <summary>A new template: empty, or a copy of another template's categories.</summary>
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

/// <summary>Changes one category of a template. A null field stays as it is; an empty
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
    string Language = Languages.English,
    // D114: «Puede ocupar varias oraciones».
    bool? MultiSentence = null);

// ---------------------------------------------------------------- projects

/// <summary>The template a project uses (D83): the project follows it as it is now, with its own
/// switches (D36). When the template was deleted, <see cref="TemplateDeleted"/> is true,
/// <see cref="Name"/> is the name it had, and the project chooses another one.</summary>
public sealed record ProjectTemplateDto(
    string TemplateId,
    string Name,
    bool TemplateDeleted,
    int CategoryCount,
    int EnabledCount);

public sealed record ProjectCreateRequest(string Name, string? TemplateId);

public sealed record ProjectTemplateRequest(string TemplateId);

public sealed record CategorySwitchRequest(bool Enabled);

/// <summary>The project's audio override (D14): null follows the global setting.</summary>
public sealed record ProjectAudioRequest(bool? NoiseReduction);

/// <summary>D251: the project's «Igualar el volumen de los clips»; null follows Ajustes.</summary>
public sealed record ProjectLevelRequest(bool? LevelVolume);

public sealed record ProjectCategoryDto(CategoryDto Category, bool Enabled);

/// <summary>The «Ajustes del proyecto» tab (screen 33 B).</summary>
public sealed record ProjectCategoriesDto(
    Guid ProjectId,
    ProjectTemplateDto? Template,
    IReadOnlyList<ProjectCategoryDto> Categories,
    bool? NoiseReductionOverride,
    bool NoiseReductionDefault,
    // N2: automatic composition's override and Ajustes' value (D212).
    bool? CompositionOverride = null,
    bool CompositionDefault = false,
    // D251: «Igualar el volumen de los clips»' override and Ajustes' value.
    bool? LevelVolumeOverride = null,
    bool LevelVolumeDefault = ProcessingLimits.DefaultLevelVolume);

// ---------------------------------------------------------------- global settings

/// <summary>Processing defaults shared by every project (D14, D15, D19, D70, D88).</summary>
public sealed record ProcessingSettingsDto(bool NoiseReduction, double VoiceMinSimilarity, double VoiceMargin, int ClipMaxSeconds,
    // N2: automatic composition after extraction, off by default (D212); and whether the composer's first-use notice was seen (read only).
    bool Composition = false,
    bool ComposerNoticeSeen = false,
    // D219: the most lines the automatic pass composes per character and category; at least 3, no maximum.
    int CompositionPerCategory = ProcessingLimits.DefaultCompositionPerCategory,
    // D251: one loudness for the clips when they are played and exported, on by default.
    bool LevelVolume = ProcessingLimits.DefaultLevelVolume,
    // D316: one tone for a character's clips when they are played and exported, off by default.
    bool EvenTone = ProcessingLimits.DefaultEvenTone,
    // D318: the room's echo taken out of the clips as they are cut, off by default.
    bool RemoveEcho = ProcessingLimits.DefaultRemoveEcho);

public static class ProcessingLimits
{
    public const bool DefaultNoiseReduction = true;
    public const bool DefaultLevelVolume = true;
    public const bool DefaultEvenTone = false;
    public const bool DefaultRemoveEcho = false;
    public const double DefaultMinSimilarity = 0.35;
    public const double DefaultMargin = 0.10;
    public const int DefaultClipMaxSeconds = 10;
    public const double MinSimilarityLow = 0.10;
    public const double MinSimilarityHigh = 0.70;
    public const double MarginLow = 0.00;
    public const double MarginHigh = 0.40;
    public const int ClipSecondsLow = 2;
    public const int ClipSecondsHigh = 30;
    public const bool DefaultComposition = false;
    public const int DefaultCompositionPerCategory = 100;
    public const int CompositionPerCategoryLow = 3;

    public static ProcessingSettingsDto Defaults => new(DefaultNoiseReduction, DefaultMinSimilarity, DefaultMargin, DefaultClipMaxSeconds);
}

/// <summary>The five steps of the voice strictness scale (screen 35 B), as measured on the S4 fixtures
/// (D88): the cosine similarity of a phrase's voice fingerprint to the centroid of a character's
/// references, and its lead over the next character. «Normal» is 0.35 and 0.10.</summary>
public static class VoiceStrictness
{
    public sealed record Step(string Key, double MinSimilarity, double Margin);

    public static readonly IReadOnlyList<Step> Steps =
    [
        new("veryLenient", 0.25, 0.05),
        new("lenient", 0.30, 0.08),
        new("normal", ProcessingLimits.DefaultMinSimilarity, ProcessingLimits.DefaultMargin),
        new("strict", 0.40, 0.13),
        new("veryStrict", 0.45, 0.16),
    ];

    /// <summary>The scale before D88 (S2), whose saved values move to the step in the same place.</summary>
    public static readonly IReadOnlyList<(double MinSimilarity, double Margin)> FormerSteps =
        [(0.50, 0.05), (0.58, 0.08), (0.65, 0.10), (0.72, 0.13), (0.80, 0.16)];

    /// <summary>The step whose two values match, or null for custom values.</summary>
    public static Step? Match(double minSimilarity, double margin) =>
        Steps.FirstOrDefault(s => Math.Abs(s.MinSimilarity - minSimilarity) < 0.0005 && Math.Abs(s.Margin - margin) < 0.0005);
}
