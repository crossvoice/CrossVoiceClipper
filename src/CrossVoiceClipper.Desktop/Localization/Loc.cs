using System.ComponentModel;
using System.Globalization;
using System.Resources;
using System.Windows.Data;
using System.Windows.Markup;

namespace CrossVoiceClipper.Desktop.Localization;

/// <summary>Interface text from the Spanish and English resource catalogs (D10), with stable
/// semantic keys. Changing the language updates every bound text at once. A missing key shows
/// as «[key]»: it is a defect for the catalog tests, never a silent English fallback.</summary>
public sealed class Loc : INotifyPropertyChanged
{
    static readonly ResourceManager Resources = new("CrossVoiceClipper.Desktop.Localization.Strings", typeof(Loc).Assembly);

    public static Loc Instance { get; } = new();

    Loc() { }

    public CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("en-US");
    public string Language { get; private set; } = "en";

    public event PropertyChangedEventHandler? PropertyChanged;

    public string this[string key] => Text(key);

    public static string Text(string key) => Resources.GetString(key, Instance.Culture) ?? "[" + key + "]";

    public static bool Has(string key) => Resources.GetString(key, Instance.Culture) is not null;

    /// <summary>A text in a given language, without changing the current one. Safe from any
    /// thread: the loading screen reads its phrases on its own.</summary>
    public static string TextIn(string key, string language) => Resources.GetString(key, CultureFor(language)) ?? "[" + key + "]";

    public static CultureInfo CultureFor(string language) => CultureInfo.GetCultureInfo(language == "es" ? "es-ES" : "en-US");

    /// <summary>Replaces named placeholders such as «{name}».</summary>
    public static string Format(string key, IReadOnlyDictionary<string, string>? args)
    {
        var text = Text(key);
        // S9: placeholders nobody fills are dropped from the template first, so a user's own «{…}» in a value stays.
        if (text.Contains('{')) text = WithoutPlaceholders(text, args);
        if (args is not null)
            foreach (var (name, value) in args) text = text.Replace("{" + name + "}", value, StringComparison.Ordinal);
        return text;
    }

    /// <summary>S9: a placeholder nobody fills (an error raised without the name it mentions) is never shown as «{name}»:
    /// it goes with the quotes around it («No se pudo eliminar «{name}»» reads «No se pudo eliminar»).</summary>
    static string WithoutPlaceholders(string template, IReadOnlyDictionary<string, string>? args)
    {
        bool Unfilled(System.Text.RegularExpressions.Match m) => args is null || !args.ContainsKey(m.Groups[1].Value);
        template = System.Text.RegularExpressions.Regex.Replace(template, @"\s?«\{([A-Za-z]+)\}»", m => Unfilled(m) ? "" : m.Value);
        return System.Text.RegularExpressions.Regex.Replace(template, @"\s?\{([A-Za-z]+)\}", m => Unfilled(m) ? "" : m.Value);
    }

    /// <summary>S10: a text in a given language with its placeholders filled, without changing the current language (a
    /// report's English texts).</summary>
    public static string FormatIn(string key, string language, IReadOnlyDictionary<string, string>? args)
    {
        var text = TextIn(key, language);
        if (text.Contains('{')) text = WithoutPlaceholders(text, args);
        if (args is not null)
            foreach (var (name, value) in args) text = text.Replace("{" + name + "}", value, StringComparison.Ordinal);
        return text;
    }

    public static bool HasIn(string key, string language) => Resources.GetString(key, CultureFor(language)) is not null;

    public static string Format(string key, params (string Name, object? Value)[] args) =>
        Format(key, args.ToDictionary(a => a.Name, a => Convert.ToString(a.Value, Instance.Culture) ?? ""));

    /// <summary>«key.One» for one, «key.Other» otherwise, with {count}.</summary>
    public static string Plural(string key, int count, params (string Name, object? Value)[] args) =>
        Format(key + (count == 1 ? ".One" : ".Other"), [("count", count.ToString("N0", Instance.Culture)), .. args]);

    public static string WindowsLanguage() =>
        CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "es" ? "es" : "en";

    public void SetLanguage(string language)
    {
        language = language == "es" ? "es" : "en";
        if (language == Language && CultureInfo.CurrentUICulture.Name == Culture.Name) return;
        Language = language;
        Culture = CultureFor(language);
        CultureInfo.CurrentUICulture = Culture;
        CultureInfo.CurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
        CultureInfo.DefaultThreadCurrentCulture = Culture;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Culture)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Language)));
    }
}

/// <summary>{l:Loc Key} in XAML: a one-way binding that follows language changes.</summary>
[MarkupExtensionReturnType(typeof(object))]
public sealed class LocExtension(string key) : MarkupExtension
{
    public string Key { get; set; } = key;

    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new Binding("[" + Key + "]") { Source = Loc.Instance, Mode = BindingMode.OneWay }.ProvideValue(serviceProvider);
}
