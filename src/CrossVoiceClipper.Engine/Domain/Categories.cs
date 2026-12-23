using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>Rules for template and category names. A category name becomes part of exported
/// file names and an Overlay command (D26, D23), so it is file-safe; names are unique ignoring
/// case, like Windows file names.</summary>
public static class CategoryNames
{
    public const int TemplateMaxLength = 60;
    public const int CategoryMaxLength = 40;

    static readonly char[] Invalid = ['<', '>', ':', '"', '/', '\\', '|', '?', '*'];

    public static string ValidateTemplate(string? raw)
    {
        var name = (raw ?? "").Trim();
        if (name.Length == 0) throw new ClipperException(ErrorCodes.TemplateNameEmpty);
        if (name.Length > TemplateMaxLength)
            throw new ClipperException(ErrorCodes.TemplateNameTooLong, args: ClipperException.Arg("max", TemplateMaxLength.ToString()));
        if (name.Any(char.IsControl)) throw new ClipperException(ErrorCodes.TemplateNameEmpty);
        return name;
    }

    public static string ValidateCategory(string? raw)
    {
        var name = (raw ?? "").Trim();
        if (name.Length == 0) throw new ClipperException(ErrorCodes.CategoryNameEmpty);
        if (name.Length > CategoryMaxLength)
            throw new ClipperException(ErrorCodes.CategoryNameTooLong, args: ClipperException.Arg("max", CategoryMaxLength.ToString()));
        if (name.Any(c => char.IsControl(c) || Invalid.Contains(c)) || name.EndsWith('.') || ProjectName.IsReservedDeviceName(name))
            throw new ClipperException(ErrorCodes.CategoryNameInvalid, name, ClipperException.Arg("name", name));
        return name;
    }

    public static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}

/// <summary>Operations on a template's list of categories. Every edit applies at once (D83), so
/// a category can be incomplete for a while: classification (S5) leaves out a category without a
/// definition, or a sound category without its sounds.</summary>
public static class TemplateContent
{
    /// <summary>Adds a category with an empty text of the user's own.</summary>
    public static (List<CategoryDto> Categories, string Id) Add(IReadOnlyList<CategoryDto> categories, string requestedName, string? group)
    {
        var name = CategoryNames.ValidateCategory(requestedName);
        EnsureUnique(categories, name, except: null);
        var id = Guid.NewGuid().ToString("N");
        var item = new CategoryDto(id, name, NormalizeGroup(group), CategoryKinds.Speech, [],
            new Dictionary<string, CategoryTextDto> { [CategoryTexts.Own] = new("", [], "") });
        var list = categories.ToList();
        // A category joins the end of its group, or the end of the list.
        var last = item.Group is null ? -1 : list.FindLastIndex(c => c.Group is not null && CategoryNames.Same(c.Group, item.Group));
        if (last >= 0) list.Insert(last + 1, item with { Group = list[last].Group });
        else list.Add(item);
        return (list, id);
    }

    public static List<CategoryDto> Update(IReadOnlyList<CategoryDto> categories, string id, CategoryUpdateRequest request)
    {
        var list = categories.ToList();
        var index = list.FindIndex(c => c.Id == id);
        if (index < 0) throw new ClipperException(ErrorCodes.CategoryNotFound, id);
        var item = list[index];
        var previousGroup = item.Group;
        if (request.Name is not null)
        {
            var name = CategoryNames.ValidateCategory(request.Name);
            EnsureUnique(list, name, except: id);
            item = item with { Name = name };
        }
        if (request.Group is not null)
        {
            var group = NormalizeGroup(request.Group);
            // Same spelling as the group already in the template, so «tactical» joins «Tactical».
            var existing = group is null ? null : list.Select(c => c.Group).FirstOrDefault(g => g is not null && CategoryNames.Same(g, group));
            item = item with { Group = existing ?? group };
        }
        if (request.Kind is not null)
        {
            if (!CategoryKinds.All.Contains(request.Kind)) throw new ClipperException(ErrorCodes.InvalidRequest, "kind " + request.Kind);
            item = item with { Kind = request.Kind, SoundGroups = request.Kind == CategoryKinds.Speech ? [] : item.SoundGroups };
        }
        if (request.SoundGroups is not null)
        {
            if (request.SoundGroups.Any(g => !SoundGroups.All.Contains(g))) throw new ClipperException(ErrorCodes.InvalidRequest, "sound groups");
            item = item with { SoundGroups = SoundGroups.All.Where(request.SoundGroups.Contains).ToList() };
        }
        if (request.Definition is not null || request.Examples is not null || request.Exclude is not null)
        {
            // Editing a built-in, bilingual text makes it the user's own, starting from the
            // language the user sees (D70).
            var current = TextFor(item, request.Language);
            var text = new CategoryTextDto(
                request.Definition?.Trim() ?? current.Definition,
                request.Examples?.Where(e => e is not null).Select(e => e.Trim()).ToList() ?? current.Examples,
                request.Exclude?.Trim() ?? current.Exclude);
            // Typing the same text again changes nothing, so a built-in text stays bilingual.
            if (text.Definition != current.Definition || text.Exclude != current.Exclude || !text.Examples.SequenceEqual(current.Examples))
                item = item with { Texts = new Dictionary<string, CategoryTextDto> { [CategoryTexts.Own] = text } };
        }
        if (request.MultiSentence is { } multi) item = item with { MultiSentence = multi };
        if (item.Kind == CategoryKinds.Speech && item.SoundGroups.Count > 0) item = item with { SoundGroups = [] };
        // D114: only words span sentences; a sound-only category never does.
        if (item.Kind == CategoryKinds.Sound && item.MultiSentence) item = item with { MultiSentence = false };
        // A group left empty by a move disappears on its own: groups are just names.
        list[index] = item;
        if (!SameGroup(previousGroup, item.Group) && list.Count(c => SameGroup(c.Group, item.Group)) > 1)
        {
            // A category that changes group moves to the end of its new group.
            list.RemoveAt(index);
            var last = list.FindLastIndex(c => SameGroup(c.Group, item.Group));
            list.Insert(last < 0 ? list.Count : last + 1, item);
        }
        return list;
    }

    /// <summary>Fills a category with a suggestion: its name, type and texts in both languages
    /// (D73). The category keeps its identity and group.</summary>
    public static List<CategoryDto> ApplySuggestion(IReadOnlyList<CategoryDto> categories, string id, CategorySuggestionDto suggestion)
    {
        var list = categories.ToList();
        var index = list.FindIndex(c => c.Id == id);
        if (index < 0) throw new ClipperException(ErrorCodes.CategoryNotFound, id);
        EnsureUnique(list, suggestion.Name, except: id);
        list[index] = list[index] with
        {
            Name = suggestion.Name,
            Kind = suggestion.Kind,
            SoundGroups = suggestion.SoundGroups.ToList(),
            Texts = suggestion.Texts.ToDictionary(p => p.Key, p => p.Value),
        };
        return list;
    }

    public static List<CategoryDto> Remove(IReadOnlyList<CategoryDto> categories, string id)
    {
        if (categories.All(c => c.Id != id)) throw new ClipperException(ErrorCodes.CategoryNotFound, id);
        return categories.Where(c => c.Id != id).ToList();
    }

    /// <summary>The text shown in a language: that language, the user's own text, the English one (I1: a built-in category in a language it
    /// has no text in), or any.</summary>
    public static CategoryTextDto TextFor(CategoryDto category, string language) =>
        category.Texts.TryGetValue(language, out var text) ? text
        : category.Texts.TryGetValue(CategoryTexts.Own, out var own) ? own
        : category.Texts.TryGetValue(Languages.English, out var english) ? english
        : category.Texts.Values.FirstOrDefault() ?? new CategoryTextDto("", [], "");

    /// <summary>The same categories with the same content. Order alone is not a change: the
    /// interface has no reordering, and a category moved to another group and back returns. The
    /// interface shows no groups (D74), so a group alone is not a change either.</summary>
    public static bool SameContent(IReadOnlyList<CategoryDto> a, IReadOnlyList<CategoryDto> b)
    {
        if (a.Count != b.Count) return false;
        var other = b.ToDictionary(c => c.Id);
        return a.All(c => other.TryGetValue(c.Id, out var o) && o.Name == c.Name && o.Kind == c.Kind
            && o.SoundGroups.SequenceEqual(c.SoundGroups) && SameTexts(o.Texts, c.Texts) && o.MultiSentence == c.MultiSentence);
    }

    static bool SameTexts(IReadOnlyDictionary<string, CategoryTextDto> a, IReadOnlyDictionary<string, CategoryTextDto> b) =>
        a.Count == b.Count && a.All(p => b.TryGetValue(p.Key, out var other)
            && other.Definition == p.Value.Definition && other.Exclude == p.Value.Exclude && other.Examples.SequenceEqual(p.Value.Examples));

    static void EnsureUnique(IEnumerable<CategoryDto> categories, string name, string? except)
    {
        if (categories.Any(c => c.Id != except && CategoryNames.Same(c.Name, name)))
            throw new ClipperException(ErrorCodes.CategoryNameTaken, name, ClipperException.Arg("name", name));
    }

    static string? NormalizeGroup(string? group)
    {
        var value = group?.Trim();
        return string.IsNullOrEmpty(value) ? null : value.Length > CategoryNames.CategoryMaxLength ? value[..CategoryNames.CategoryMaxLength] : value;
    }

    static bool SameGroup(string? a, string? b) => a is null ? b is null : b is not null && CategoryNames.Same(a, b);
}

/// <summary>Which of its template's categories a project looks for (D36, D83). A category without
/// a stored switch is on, so a category added to the template later starts on. When none of the
/// template's categories is on, for example after the template lost the ones that were, all of
/// them are: a project never looks for nothing.</summary>
internal static class ProjectSwitches
{
    public static HashSet<string> Enabled(IReadOnlyList<CategoryDto> categories, IReadOnlyDictionary<string, bool> switches)
    {
        var on = categories.Where(c => !switches.TryGetValue(c.Id, out var value) || value).Select(c => c.Id).ToHashSet();
        return on.Count > 0 ? on : categories.Select(c => c.Id).ToHashSet();
    }

    /// <summary>The stored switches turn every category off, so they no longer count and a new
    /// change starts from all on.</summary>
    public static bool AllOff(IReadOnlyList<CategoryDto> categories, IReadOnlyDictionary<string, bool> switches) =>
        categories.Count > 0 && categories.All(c => switches.TryGetValue(c.Id, out var value) && !value);
}
