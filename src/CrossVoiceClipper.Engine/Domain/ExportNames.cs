using System.Globalization;
using System.Text;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>Exported file names (D26, D119): <c>Character_categoryN_text.ext</c>. The character's and the category's
/// words are joined, each word after the first starting with a capital letter, without accents, so «_» only separates
/// the character, the category with its number and the text. The text is the clip's own text in lowercase, without
/// punctuation, at most <see cref="TextLimit"/> characters; a special sound has none.</summary>
public static class ExportNames
{
    public const int TextLimit = 80;
    /// <summary>N2: a composed clip's file name ends with this before its extension (D212).</summary>
    public const string ComposedSuffix = "_compuesta";

    /// <summary>A name with its words joined (D119): «Señor Ñu» → «SenorNu», «No ammo» → «NoAmmo», «follow» → «follow».
    /// Letters with no Latin form are dropped; an empty result is <paramref name="fallback"/>.</summary>
    public static string JoinWords(string name, string fallback)
    {
        var plain = Plain(name);
        var result = new StringBuilder(plain.Length);
        var first = true;
        foreach (var word in plain.Split(Separators(plain), StringSplitOptions.RemoveEmptyEntries))
        {
            var letters = new string(word.Where(IsAsciiLetterOrDigit).ToArray());
            if (letters.Length == 0) continue;
            result.Append(first ? letters : char.ToUpperInvariant(letters[0]) + letters[1..]);
            first = false;
        }
        return result.Length == 0 ? fallback : result.ToString();
    }

    /// <summary>A clip's text for its file name: lowercase words without accents or punctuation joined by «_»,
    /// cut at a whole word within <paramref name="limit"/> characters (the prototype's dialogue slug).</summary>
    public static string TextSlug(string? text, int limit = TextLimit)
    {
        var plain = Plain(text ?? "").ToLowerInvariant().Replace("'", "", StringComparison.Ordinal).Replace("’", "", StringComparison.Ordinal);
        var words = plain.Split(Separators(plain), StringSplitOptions.RemoveEmptyEntries)
            .Select(w => new string(w.Where(IsAsciiLetterOrDigit).ToArray()))
            .Where(w => w.Length > 0);
        var result = new StringBuilder();
        foreach (var word in words)
        {
            var extra = result.Length == 0 ? word.Length : word.Length + 1;
            if (result.Length + extra > limit)
            {
                if (result.Length == 0) result.Append(word[..limit]);
                break;
            }
            if (result.Length > 0) result.Append('_');
            result.Append(word);
        }
        return result.ToString();
    }

    /// <summary>The file name stem: <c>Character_categoryN</c> or <c>Character_categoryN_text</c>.</summary>
    public static string Stem(string character, string category, int number, string? text) =>
        Compose(JoinWords(character, "Character"), JoinWords(category, "Category"), number, TextSlug(text));

    /// <summary>The stem from a character's and a category's names as already joined (the export's tokens, unique per project).</summary>
    public static string FromTokens(string character, string category, int number, string? text) => Compose(character, category, number, TextSlug(text));

    static string Compose(string character, string category, int number, string slug) =>
        $"{character}_{category}{number.ToString(CultureInfo.InvariantCulture)}" + (slug.Length == 0 ? "" : "_" + slug);

    /// <summary>A folder name from a display name (an export profile's): characters a file name cannot hold become
    /// spaces, and runs of spaces collapse, so «Opus / OGG» becomes «Opus OGG».</summary>
    public static string FolderName(string name)
    {
        // L1: Windows' rules on every OS (D140).
        var cleaned = new string(name.Select(c => ProjectName.IsInvalidNameChar(c) ? ' ' : c).ToArray());
        var folder = string.Join(' ', cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries)).TrimEnd('.');
        return folder.Length == 0 ? "Export" : folder;
    }

    /// <summary>The text without accents: «ñ» is «n», «é» is «e».</summary>
    static string Plain(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            // Latin letters that do not decompose into a base letter and an accent.
            result.Append(c switch
            {
                'ø' => "o", 'Ø' => "O", 'æ' => "ae", 'Æ' => "AE", 'œ' => "oe", 'Œ' => "OE", 'ß' => "ss",
                'đ' => "d", 'Đ' => "D", 'ł' => "l", 'Ł' => "L", 'þ' => "th", 'Þ' => "Th",
                _ => c.ToString(),
            });
        }
        return result.ToString().Normalize(NormalizationForm.FormC);
    }

    static bool IsAsciiLetterOrDigit(char c) => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9';

    /// <summary>Anything that is not an ASCII letter or digit separates words.</summary>
    static char[] Separators(string text) => text.Where(c => !IsAsciiLetterOrDigit(c)).Distinct().ToArray();
}
