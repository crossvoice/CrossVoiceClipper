using System.Globalization;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Localization;

/// <summary>M8: the assistant's sentences as they are read. The Engine sends a key of the catalogs with typed values (a category's name, a
/// count, a size, a time); the words are the catalogs' and each value is written as the rest of the Desktop writes it. D262: all of it in
/// <paramref name="language"/>, the question's, whatever the interface's; only a page keeps the name it has on the screen.</summary>
public sealed partial class AssistantWords(string language)
{
    readonly CultureInfo _culture = Loc.CultureFor(language);
    public string Language => language;

    /// <summary>A text of the catalogs, for the cards' own buttons and notes.</summary>
    public string this[string key] => Loc.TextIn(key, language);
    public string Format(string key, params (string Name, object? Value)[] args) => Loc.FormatIn(key, language, args.ToDictionary(a => a.Name, a => Convert.ToString(a.Value, _culture) ?? ""));
    public string Plural(string key, int count) => Format(Loc.PluralKey(key, count, language), ("count", Whole(count)));
    public string Whole(double number) => number.ToString("N0", _culture);
    public string Seconds(long ms) => Format("Voices.Seconds", ("n", (ms / 1000.0).ToString("N1", _culture)));

    /// <summary>A typed error as the pages say it (Display.ErrorTitle, Display.ErrorHelp).</summary>
    public string Error(string code, IReadOnlyDictionary<string, string>? args)
    {
        var title = Loc.HasIn($"Error.{code}.Title", language) ? Loc.FormatIn($"Error.{code}.Title", language, args) : this["Error." + ErrorCodes.Unexpected + ".Title"];
        var help = args?.GetValueOrDefault("reason") is { Length: > 0 } reason && Loc.HasIn($"Error.{code}.{reason}.Help", language) ? $"Error.{code}.{reason}.Help" : $"Error.{code}.Help";
        return title + " " + (Loc.HasIn(help, language) ? Loc.FormatIn(help, language, args) : this["Error." + ErrorCodes.Unexpected + ".Help"]);
    }

    [GeneratedRegex(@"(\{[A-Za-z]+\})")]
    private static partial Regex Placeholders();

    /// <summary>A sentence in pieces, a category's name apart.</summary>
    public IReadOnlyList<TextPiece> Say(AssistantTextDto text)
    {
        var key = text.Count is int count && Loc.HasIn(text.Key + ".Other", language) ? Loc.PluralKey(text.Key, count, language) : text.Key;
        // Placeholders nobody fills go with their quotes, as everywhere; the others keep their place.
        var names = (text.Values?.Keys ?? []).Concat(text.Count is null ? [] : ["count"]).Distinct().ToDictionary(n => n, n => "{" + n + "}");
        var pieces = new List<TextPiece>();
        foreach (var part in Placeholders().Split(Loc.FormatIn(key, language, names)))
        {
            if (part.Length == 0) continue;
            if (part[0] != '{' || !names.ContainsKey(part[1..^1])) pieces.Add(new TextPiece(part));
            else if (text.Values?.GetValueOrDefault(part[1..^1]) is { } value) pieces.Add(new TextPiece(Value(value), value.Kind == AssistantValueKinds.Code));
            else pieces.Add(new TextPiece(Whole(text.Count!.Value)));
        }
        return pieces;
    }

    /// <summary>Several sentences, one after another.</summary>
    public IReadOnlyList<TextPiece> Say(IEnumerable<AssistantTextDto> texts)
    {
        var pieces = new List<TextPiece>();
        foreach (var text in texts)
        {
            if (pieces.Count > 0) pieces.Add(new TextPiece(" "));
            pieces.AddRange(Say(text));
        }
        return pieces;
    }

    public string Plain(AssistantTextDto text) => string.Concat(Say(text).Select(p => p.Text));

    /// <summary>A line of the guide or of the model's words (M7.1), as the Engine cut it.</summary>
    /// <param name="open">259 A: opens the page a fact comes from, beside it.</param>
    public static IReadOnlyList<TextPiece> Of(AssistantLineDto line, Action<string?> open) => [.. line.Spans.Select(s => new TextPiece(s.Text, s.Style == AssistantSpanStyles.Code, s.Style == AssistantSpanStyles.Bold,
        s.Style == AssistantSpanStyles.Source ? new PageSource(s.Address?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) == true ? s.Address : null, open) : null))];

    /// <summary>A time in the two units that matter: «45 s», «14 min», «2 h 5 min».</summary>
    public string Span(double seconds)
    {
        if (seconds < 60) return Whole(Math.Round(seconds)) + " s";
        var minutes = (long)Math.Round(seconds / 60);
        return minutes < 60 ? Format("Sources.Duration.Minutes", ("minutes", Whole(minutes)))
            : Format("Sources.Duration.Hours", ("hours", Whole(minutes / 60)), ("minutes", minutes % 60));
    }

    string Day(DateTimeOffset when)
    {
        var local = when.ToLocalTime();
        return local.Date == DateTime.Today ? this["Time.TodayLower"] : local.Date == DateTime.Today.AddDays(-1) ? this["Time.YesterdayLower"] : local.ToString("d", _culture);
    }

    static double Number(string text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : 0;

    string Value(AssistantValueDto value) => value.Kind switch
    {
        AssistantValueKinds.Number => Whole(Number(value.Text)),
        AssistantValueKinds.Count => Plural(value.Unit ?? "", (int)Number(value.Text)),
        AssistantValueKinds.Bytes => Display.Bytes((long)Number(value.Text), _culture),
        AssistantValueKinds.Seconds => Span(Number(value.Text)),
        AssistantValueKinds.Date => DateTimeOffset.TryParse(value.Text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var when) ? Day(when) : value.Text,
        AssistantValueKinds.Key => this[value.Text],
        AssistantValueKinds.Page => Loc.Text(value.Text),
        _ => value.Text,
    };
}
