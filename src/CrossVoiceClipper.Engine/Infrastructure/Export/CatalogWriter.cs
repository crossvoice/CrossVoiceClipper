using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Infrastructure.Export;

/// <summary>One exported file in the catalog (D48, D121 point 13): the file, the clip's character, category, number,
/// text and its translation, its source (the file, or the link of a link source), start and end in the source and
/// duration in seconds, who approved it, the model that classified it, its date and the exported file's SHA-256.</summary>
internal sealed record CatalogEntry(
    string Id,
    string File,
    string Character,
    string Category,
    int Number,
    string Kind,
    string Text,
    string? Translation,
    string? TranslationLanguage,
    string Source,
    double Start,
    double End,
    double Duration,
    string Approval,
    string Model,
    DateTimeOffset Date,
    string Sha256,
    // N2: a composed line (D212) and the pieces it is made of; null for a real clip.
    bool Composed = false,
    IReadOnlyList<CatalogPiece>? Pieces = null);

/// <summary>A piece of a composed clip in the catalog: its source (the file, or a link source's link), its start and end in seconds and
/// its words.</summary>
internal sealed record CatalogPiece(string Source, double Start, double End, string Text);

/// <summary>The catalog of an audio-folder export (D30): <c>catalog.json</c>, complete and versioned, for programs, and
/// <c>catalog.csv</c> for spreadsheets. The CSV is UTF-8 with a byte order mark; with the interface in Spanish it uses
/// «;» and a decimal comma, so Excel opens it in columns, and in English «,» and a decimal point.</summary>
internal static class CatalogWriter
{
    public const string JsonFile = "catalog.json";
    public const string CsvFile = "catalog.csv";
    public const string Format = "crossvoice-clipper-catalog";
    public const int Version = 1;

    public static readonly JsonSerializerOptions EntryJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    static readonly JsonSerializerOptions DocumentJson = new(EntryJson) { WriteIndented = true };

    public static byte[] Json(string project, string profile, EncodeSpec spec, DateTimeOffset exported, IReadOnlyList<CatalogEntry> entries)
    {
        var document = new
        {
            format = Format,
            version = Version,
            project,
            profile,
            audio = new { format = spec.Format, sampleRate = spec.SampleRate, channels = 1, bitrateKbps = spec.BitrateKbps },
            exported,
            clips = entries,
        };
        return JsonSerializer.SerializeToUtf8Bytes(document, DocumentJson);
    }

    static readonly string[] Columns =
        ["file", "character", "category", "number", "kind", "text", "translation", "source", "start", "end", "duration", "approval", "model", "date", "sha256",
         "composed", "pieces"];

    public static byte[] Csv(IReadOnlyList<CatalogEntry> entries, string interfaceLanguage)
    {
        // I1: a language whose numbers take a decimal comma (Spanish, German, French…) separates the columns with «;», as its spreadsheets
        // read them; the others with «,» and a decimal point.
        var language = Languages.Culture(interfaceLanguage);
        var comma = language.NumberFormat.NumberDecimalSeparator == ",";
        var separator = comma ? ';' : ',';
        var culture = comma ? language : CultureInfo.InvariantCulture;
        var text = new StringBuilder();
        text.Append(string.Join(separator, Columns)).Append("\r\n");
        foreach (var e in entries)
        {
            string[] values =
            [
                e.File, e.Character, e.Category, e.Number.ToString(CultureInfo.InvariantCulture), e.Kind, e.Text, e.Translation ?? "", e.Source,
                Seconds(e.Start, culture), Seconds(e.End, culture), Seconds(e.Duration, culture), e.Approval, e.Model,
                e.Date.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), e.Sha256,
                e.Composed ? "yes" : "no",
                string.Join(" | ", (e.Pieces ?? []).Select(p => $"{p.Source} {Seconds(p.Start, culture)}-{Seconds(p.End, culture)} {p.Text}")),
            ];
            text.Append(string.Join(separator, values.Select(v => Quote(v, separator)))).Append("\r\n");
        }
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text.ToString())];
    }

    static string Seconds(double value, CultureInfo culture) => value.ToString("0.000", culture);

    /// <summary>A value Excel would read as a formula («-Get down!», «=…», «+…», «@…») keeps an apostrophe in front
    /// (review 12); the JSON keeps the text as it is.</summary>
    static string Quote(string value, char separator)
    {
        if (value.Length > 0 && value[0] is '-' or '=' or '+' or '@') value = "'" + value;
        return value.IndexOfAny([separator, '"', '\r', '\n']) >= 0 ? "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : value;
    }
}
