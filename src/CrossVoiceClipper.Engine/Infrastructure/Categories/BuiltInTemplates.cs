using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Infrastructure.Categories;

/// <summary>A built-in template shipped with this Clipper version (D28, D71): read-only, with an
/// explicit version that a later Clipper raises when it improves the template (D70).</summary>
internal sealed record BuiltInTemplate(string Id, string Name, int Version, IReadOnlyList<CategoryDto> Categories);

/// <summary>The built-in templates embedded in the Engine, built by
/// <c>tools/categories/build_builtin.py</c> from the accepted definitions.</summary>
internal static class BuiltInTemplates
{
    public const string GameCommunication = "game-communication";
    public const string SquireBoy = "squire-boy";

    static readonly Lazy<IReadOnlyList<BuiltInTemplate>> Loaded = new(Load);

    public static IReadOnlyList<BuiltInTemplate> All => Loaded.Value;

    sealed record File(int SchemaVersion, IReadOnlyList<BuiltInTemplate> Templates);

    static IReadOnlyList<BuiltInTemplate> Load()
    {
        using var stream = typeof(BuiltInTemplates).Assembly.GetManifestResourceStream("CrossVoiceClipper.Engine.builtin-templates.json")
            ?? throw new InvalidOperationException("built-in templates resource missing");
        var file = JsonSerializer.Deserialize<File>(stream, ContentJson.Options) ?? throw new InvalidOperationException("built-in templates unreadable");
        return file.Templates;
    }
}

/// <summary>The prototype's category suggestions in Spanish and English (D73), embedded in the
/// Engine.</summary>
internal static class CategorySuggestions
{
    static readonly Lazy<CategorySuggestionsDto> Loaded = new(() =>
    {
        using var stream = typeof(CategorySuggestions).Assembly.GetManifestResourceStream("CrossVoiceClipper.Engine.category-suggestions.json")
            ?? throw new InvalidOperationException("category suggestions resource missing");
        return JsonSerializer.Deserialize<CategorySuggestionsDto>(stream, ContentJson.Options) ?? throw new InvalidOperationException("category suggestions unreadable");
    });

    public static CategorySuggestionsDto All => Loaded.Value;
}

/// <summary>How template contents are stored: a JSON list of <see cref="CategoryDto"/>.</summary>
internal static class ContentJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Write(IReadOnlyList<CategoryDto> categories) => JsonSerializer.Serialize(categories, Options);

    public static IReadOnlyList<CategoryDto> Read(string json) =>
        JsonSerializer.Deserialize<List<CategoryDto>>(json, Options) ?? [];
}
