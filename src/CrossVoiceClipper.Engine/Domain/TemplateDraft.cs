using System.Runtime.CompilerServices;
using System.Text;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>Where a category of a draft is: to be written, being written, ready to review, or not written because the model failed on it.</summary>
internal enum DraftState { Waiting, Writing, Ready, Failed }

/// <summary>Who wrote a category's texts: Clipper's suggestion, the model or me.</summary>
internal static class DraftFrom
{
    public const string Suggestion = "suggestion", Model = "model", Own = "own";
}

/// <summary>A category of a draft. <see cref="Category"/> is what the template would get. <see cref="Listed"/> is its name as the text had it, while Clipper's
/// change of it has not been seen; <see cref="About"/> what it is in one sentence, which is what its texts are written from; <see cref="By"/> the
/// suggestion's id or the model's name; <see cref="Again"/> asked to be written once more, its texts staying until the new ones come.</summary>
internal sealed record DraftCategory(CategoryDto Category, string About, DraftState State, bool On = true, string? Listed = null, string? From = null, string? By = null,
    bool Again = false, bool KindOwn = false, string? Error = null)
{
    public string Id => Category.Id;
    public string Name => Category.Name;
    /// <summary>It has texts, so it can go in the template.</summary>
    public bool Written => Category.Texts.Values.Any(t => t.Definition.Length > 0);
    /// <summary>What it is, in the words the text or I gave (the model's own guess is not).</summary>
    public string Given => Listed ?? Name;
}

/// <summary>M6.2: a wiki page a draft was written from: its title and address, its wiki and the licence the wiki states.</summary>
internal sealed record DraftPage(string Title, string Address, string Wiki, string Licence, string? LicenceAddress);

/// <summary>A template being drafted (M6.1, D255): it lives outside the templates, where a saved edit would reach every project at once (D83), until I create it
/// or discard it. There is one at a time. <see cref="Source"/> is the text it comes from, which its examples must not copy; <see cref="Cut"/> how many of its first categories came in when it had more;
/// <see cref="Pages"/> the wiki pages that text came from (M6.2), null for a pasted one.</summary>
internal sealed record TemplateDraft(Guid Id, string Name, string Language, string Source, DateTimeOffset CreatedUtc, IReadOnlyList<DraftCategory> Categories, int Cut = 0,
    IReadOnlyList<DraftPage>? Pages = null)
{
    public IEnumerable<DraftCategory> ToWrite => Categories.Where(c => c.On && c.State == DraftState.Waiting);
    /// <summary>What «Crear plantilla» saves: the ones left marked that have their texts.</summary>
    public IReadOnlyList<DraftCategory> Chosen => [.. Categories.Where(c => c.On && c.Written)];
    public DraftCategory? Find(string id) => Categories.FirstOrDefault(c => c.Id == id);
    public TemplateDraft With(DraftCategory changed) => this with { Categories = [.. Categories.Select(c => c.Id == changed.Id ? changed : c)] };
}

/// <summary>The rules of a draft: its names made valid and unique, and what is worth a look in it.</summary>
internal static class DraftRules
{
    /// <summary>The most categories of a list, and the longest text that can be pasted.</summary>
    public const int MaxCategories = 40, SourceMaxChars = 12_000;

    static readonly char[] Invalid = ['<', '>', ':', '"', '/', '\\', '|', '?', '*'];

    /// <summary>A name as a category can have it: without what a file name cannot hold, at most 40 characters cut at a word, and none of Windows' own names.</summary>
    public static string Clean(string raw, int max = CategoryNames.CategoryMaxLength)
    {
        var s = new StringBuilder(raw.Length);
        foreach (var c in raw.Normalize(NormalizationForm.FormC)) s.Append(char.IsControl(c) || Invalid.Contains(c) ? ' ' : c);
        var name = string.Join(' ', s.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)).TrimEnd('.', ' ');
        // Too long because it is explained right there («Mumble (what he says to himself when nothing is going on)»): the name is what goes before.
        if (name.Length > max && name.IndexOfAny(['(', '[']) is >= 2 and var open) name = name[..open].TrimEnd();
        if (name.Length > max)
        {
            var at = name.LastIndexOf(' ', max);
            name = name[..(at >= max / 2 ? at : Whole(name, max))].TrimEnd('.', ' ', ',', ';', '-', '(');
        }
        return ProjectName.IsReservedDeviceName(name) ? name + " 1" : name;
    }

    /// <summary>The place to cut a text without breaking a character in two.</summary>
    static int Whole(string text, int max) => char.IsHighSurrogate(text[max - 1]) ? max - 1 : max;

    /// <summary>The name, or the first of «name 2», «name 3»… that none of <paramref name="taken"/> has.</summary>
    public static string Unique(string name, IReadOnlyCollection<string> taken, int max = CategoryNames.CategoryMaxLength)
    {
        if (!taken.Any(t => CategoryNames.Same(t, name))) return name;
        for (var n = 2; ; n++)
        {
            var tail = $" {n}";
            var next = (name.Length + tail.Length > max ? name[..Whole(name, max - tail.Length)].TrimEnd() : name) + tail;
            if (!taken.Any(t => CategoryNames.Same(t, next))) return next;
        }
    }

    // ------------------------------------------------------------------ definitions that nearly overlap

    /// <summary>Two definitions share at least this much of the words that say something, in one of the languages. Of the 2,750 pairs of the drafts measured on 2026-12-21, the nine from 0.31 up are the
    /// ones to look at («Reloading» and «Out of ammo», «the ultimate is ready» and «is almost ready»), and no other passes 0.29.</summary>
    public const double Near = 0.30;

    static readonly HashSet<string> Small = [.. """
        the a an of to and or that is are be been being it its them they their he she his her someone somebody something another other others person people speaker
        says say saying who what does do not did has have had go going one ones way ways than when while so if can could would will about into out up on in for with by from at as this these those
        any some such each every all no nor but also just like there here themselves
        el la los las un una unos unas de del al que y o u en por para con sin es son esta estan este estos estas esto ese esa eso se lo le les su sus como cuando donde cual quien
        alguien algo otro otra otros otras persona personas hablante dice decir no ni si ya muy mas menos ha han haber hay ser estar hace hacer a ante sobre entre hacia
        """.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)];

    /// <summary>The draft is told again with each change, and every definition is compared with every other one: each is read once.</summary>
    static readonly ConditionalWeakTable<string, HashSet<string>> Read = new();

    static HashSet<string> Meaning(string text) => Read.GetValue(text, static t => MeaningOf(t));

    static HashSet<string> MeaningOf(string text) => [.. AssistantLanguage.Key(text).Split(' ').Where(w => w.Length > 1 && !Small.Contains(w)).Select(w => w.Length > 4 ? w.TrimEnd('s') : w)];

    public static double Overlap(string a, string b)
    {
        var (x, y) = (Meaning(a), Meaning(b));
        var shared = x.Count(y.Contains);
        return shared == 0 ? 0 : (double)shared / (x.Count + y.Count - shared);
    }

    /// <summary>The marked category whose definition nearly says the same as this one's, or null. Two of Clipper's suggestions are told apart by hand, so they are not compared.</summary>
    public static DraftCategory? NearlyThe(TemplateDraft draft, DraftCategory category)
    {
        if (!category.On || !category.Written) return null;
        // The Spanish of two that say the same in English can part ways, and the other way round.
        double Shared(DraftCategory other) => new[] { Languages.English, Languages.Spanish }.Where(l => category.Category.Texts.ContainsKey(l) && other.Category.Texts.ContainsKey(l)).DefaultIfEmpty(draft.Language)
            .Max(l => Overlap(TemplateContent.TextFor(category.Category, l).Definition, TemplateContent.TextFor(other.Category, l).Definition));
        return draft.Chosen.Where(c => c.Id != category.Id && !(c.From == DraftFrom.Suggestion && category.From == DraftFrom.Suggestion))
            .Select(c => (Category: c, Shared: Shared(c))).Where(c => c.Shared >= Near)
            .OrderByDescending(c => c.Shared).Select(c => c.Category).FirstOrDefault();
    }

    /// <summary>A sound without saying which finds nothing (S5).</summary>
    public static bool LacksSound(DraftCategory category) => category.Written && category.Category is { Kind: not CategoryKinds.Speech, SoundGroups.Count: 0 };
}
