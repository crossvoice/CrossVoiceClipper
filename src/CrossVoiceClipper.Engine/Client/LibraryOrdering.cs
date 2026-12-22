using System.Globalization;
using System.Text;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Client;

/// <summary>227 A: the Library's table ordered by a column. Each client orders the clips it already holds, after its filters; this is the
/// rule, and the Desktop orders with it (the web client's library/order.ts is the same rule). The project only keeps the column and its
/// direction (ClipperEngine.LibraryOrder.cs). A clip's key is worked out once and the
/// comparison is by numbers and ordinal text, so 70,000 clips are ordered in tens of milliseconds.
/// <list type="bullet">
/// <item>Clip: its words, without case or accents and without what opens them («¡», «¿», quotes); sounds without words go after the
/// clips with words, by their group's name as the table shows it.</item>
/// <item>Personaje and Categoría: the name; a clip without one, or with a category retired from the template, goes last.</item>
/// <item>Estado: doubtful clips first, together by the reason the table shows under them, in the order of <see cref="ClipReasons.All"/>
/// (one with no reason last among them); then the published ones; then the rejected ones.</item>
/// </list>
/// What has no value (and the sounds without words, for Clip) stays last in both directions; clips with the same key keep the order they
/// had without a column, the Engine's «Más recientes primero».</summary>
public static class LibraryOrdering
{
    /// <summary>A clip's place: its group first (0 a value, 1 a sound without words, 2 no value), never reversed; then its rank and its
    /// text, reversed from Z to A.</summary>
    public readonly record struct Key(int Group, int Rank, string Text);

    /// <summary>The next order after a click on <paramref name="column"/>'s header: from A to Z, from Z to A, then «Más recientes primero».</summary>
    public static LibraryOrderDto Next(LibraryOrderDto? now, string column) =>
        now?.Column != column ? new LibraryOrderDto(column, false)
        : !now.Descending ? new LibraryOrderDto(column, true)
        : new LibraryOrderDto();

    /// <summary>The key of <paramref name="clip"/> for <paramref name="column"/>. <paramref name="soundName"/> is the name the table shows
    /// for a sound without words («Risa», «Grito»…), in the interface's language.</summary>
    public static Key KeyOf(ClipDto clip, string column, string soundName) => column switch
    {
        LibraryColumns.Clip => clip.Text.Trim().Length > 0 ? new Key(0, 0, Fold(clip.Text)) : new Key(1, 0, Fold(soundName)),
        LibraryColumns.Character => clip.VoiceName is { Length: > 0 } name ? new Key(0, 0, Fold(name)) : new Key(2, 0, ""),
        LibraryColumns.Category => clip.CategoryName is { Length: > 0 } category ? new Key(0, 0, Fold(category)) : new Key(2, 0, ""),
        _ => new Key(0, StateRank(clip), ""),
    };

    /// <summary>Estado's rank: the state, then the reason the table shows (ClipText.MainReason): a composed line's, or the first one.</summary>
    static int StateRank(ClipDto clip)
    {
        if (clip.State == ClipState.Published) return 100;
        if (clip.State == ClipState.Rejected) return 200;
        var reason = clip.Composed ? ClipReasons.Composed : clip.Reasons.Count > 0 ? clip.Reasons[0] : null;
        var index = reason is null ? -1 : IndexOf(reason);
        return index < 0 ? ClipReasons.All.Count : index;
    }

    static int IndexOf(string reason)
    {
        for (var i = 0; i < ClipReasons.All.Count; i++)
            if (ClipReasons.All[i] == reason) return i;
        return -1;
    }

    /// <summary>Two keys in the column's direction; 0 for the same place (the caller keeps their order).</summary>
    public static int Compare(in Key a, in Key b, bool descending)
    {
        if (a.Group != b.Group) return a.Group.CompareTo(b.Group);
        var by = a.Rank != b.Rank ? a.Rank.CompareTo(b.Rank) : string.CompareOrdinal(a.Text, b.Text);
        return descending ? -by : by;
    }

    /// <summary><paramref name="items"/> in the order of <paramref name="keys"/> (one per item), keeping the order of items with the same key.</summary>
    public static List<T> Sort<T>(IReadOnlyList<T> items, IReadOnlyList<Key> keys, bool descending)
    {
        var at = new int[items.Count];
        for (var i = 0; i < at.Length; i++) at[i] = i;
        Array.Sort(at, (x, y) =>
        {
            var by = Compare(keys[x], keys[y], descending);
            return by != 0 ? by : x.CompareTo(y);
        });
        var sorted = new List<T>(at.Length);
        foreach (var i in at) sorted.Add(items[i]);
        return sorted;
    }

    /// <summary>A text as it is ordered: lower case, without accents, and without what opens it before its first letter or digit.</summary>
    public static string Fold(string text)
    {
        var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var folded = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (folded.Length == 0 && !char.IsLetterOrDigit(c)) continue;
            folded.Append(c);
        }
        return folded.ToString();
    }
}
