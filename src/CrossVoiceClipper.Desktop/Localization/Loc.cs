using System.ComponentModel;
using System.Globalization;
using System.Resources;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Localization;

/// <summary>Interface text from the resource catalogs (D10), with stable semantic keys, in any language Clipper ships (I1, D2xx-languages).
/// Changing the language updates every bound text at once. A key missing from the English catalog shows as «[key]»: it is a defect for the
/// catalog tests. A key missing from a translated language's catalog shows its English text (the resource manager's own fallback) and is
/// counted (<see cref="Untranslated"/>), never silently taken as translated.</summary>
public sealed class Loc : INotifyPropertyChanged
{
    static readonly ResourceManager Resources = new("CrossVoiceClipper.Desktop.Localization.Strings", typeof(Loc).Assembly);

    public static Loc Instance { get; } = new();

    Loc() { }

    public CultureInfo Culture { get; private set; } = CultureFor(Languages.English);
    public string Language { get; private set; } = Languages.English;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string this[string key] => Text(key);

    public static string Text(string key) => Resources.GetString(key, Instance.Culture) ?? "[" + key + "]";

    public static bool Has(string key) => Resources.GetString(key, Instance.Culture) is not null;

    /// <summary>A text in a given language, without changing the current one. Safe from any
    /// thread: the loading screen reads its phrases on its own.</summary>
    public static string TextIn(string key, string language) => Resources.GetString(key, CultureFor(language)) ?? "[" + key + "]";

    /// <summary>I1: the culture a language's numbers and dates are written with, on the Gregorian calendar (<see cref="Languages.Culture"/>).
    /// Its name also finds the language's catalog: de-DE finds «de», zh-CN «zh-Hans», zh-TW «zh-Hant».</summary>
    public static CultureInfo CultureFor(string language) => Languages.Culture(language);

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
        // I1: with any language's quotation marks («…», „…“, “…”).
        template = System.Text.RegularExpressions.Regex.Replace(template, @"\s?[«„“‚]\{([A-Za-z]+)\}[»“”‘]", m => Unfilled(m) ? "" : m.Value);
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

    /// <summary>The key of a count's form in a language (I1): «key.Few» for a Polish 3, «key.One» for an English 1, «key.Other» when the
    /// catalogs have no key of that form (CLDR forms by <see cref="Languages.PluralCategory"/>).</summary>
    public static string PluralKey(string key, long count, string language)
    {
        var form = key + Languages.PluralSuffix(Languages.PluralCategory(language, count));
        return HasIn(form, language) ? form : key + (count == 1 ? ".One" : ".Other");
    }

    /// <summary>The count's form of a key, with {count}.</summary>
    public static string Plural(string key, int count, params (string Name, object? Value)[] args) =>
        Format(PluralKey(key, count, Instance.Language), [("count", count.ToString("N0", Instance.Culture)), .. args]);

    /// <summary>I1 (sheet 231): the language Windows prefers, the first of its preferred UI languages in order that Clipper speaks; none,
    /// English.</summary>
    public static string WindowsLanguage() => Languages.Resolve(WindowsLanguages());

    static IEnumerable<string> WindowsLanguages()
    {
        // MUI_LANGUAGE_NAME: «de-CH», «en-US»… separated by NUL, as Overlay reads them.
        uint size = 0;
        if (GetUserPreferredUILanguages(8, out _, null, ref size) && size is > 0 and <= 65536)
        {
            var buffer = new char[size];
            if (GetUserPreferredUILanguages(8, out _, buffer, ref size))
                return new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries);
        }
        return [CultureInfo.InstalledUICulture.Name];
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetUserPreferredUILanguages(uint flags, out uint count, [Out] char[]? buffer, ref uint length);

    /// <summary>I1 (D2xx-translations): how many of the English catalog's texts a language's own catalog lacks, which show in English. Zero for
    /// English, and for a language Clipper does not ship.</summary>
    public static int Untranslated(string language)
    {
        if (language == Languages.English || !Languages.IsSupported(language)) return 0;
        var english = Resources.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false);
        var own = Resources.GetResourceSet(CultureInfo.GetCultureInfo(language), createIfNotExists: true, tryParents: false);
        if (english is null) return 0;
        var count = 0;
        foreach (System.Collections.DictionaryEntry entry in english)
            if (entry.Key is string key && own?.GetString(key) is not { Length: > 0 }) count++;
        return count;
    }

    public void SetLanguage(string language)
    {
        language = Languages.IsSupported(language) ? language : Languages.English;
        if (language == Language && CultureInfo.CurrentUICulture.Name == Culture.Name) return;
        Language = language;
        Culture = CultureFor(language);
        CultureInfo.CurrentUICulture = Culture;
        CultureInfo.CurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
        CultureInfo.DefaultThreadCurrentCulture = Culture;
        ApplyToWindows();
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Culture)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Language)));
    }

    // ------------------------------------------------------------------ each window's language (I1)

    static bool _windowsFollow;

    /// <summary>I3: the direction the interface's language is written in; Arabic mirrors every window, as CrossVoice Overlay does. What is not
    /// text, a waveform, a video, a picture, keeps left to right (their own <c>FlowDirection</c>).</summary>
    public FlowDirection Direction => Culture.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    /// <summary>I3: a window's language and direction, and digits always drawn as European ones, as Overlay draws its values: an Arabic window would
    /// otherwise draw them as Arabic-Indic after Arabic letters only, and read them as Arabic numbers, which breaks an English sentence with a
    /// number into pieces in reverse order.</summary>
    public static void Apply(FrameworkElement window)
    {
        window.Language = XmlLanguage.GetLanguage(Instance.Culture.IetfLanguageTag);
        window.FlowDirection = Instance.Direction;
        System.Windows.Media.NumberSubstitution.SetCultureSource(window, System.Windows.Media.NumberCultureSource.Override);
        System.Windows.Media.NumberSubstitution.SetSubstitution(window, System.Windows.Media.NumberSubstitutionMethod.European);
    }

    /// <summary>I1: every window takes the interface's language as its WPF <c>Language</c>, so its text is drawn with that language's forms (Japanese
    /// kanji and not Chinese ones from Windows' fonts) and its bindings format numbers with its culture. Called once at start.</summary>
    public static void FollowInWindows()
    {
        if (_windowsFollow || Application.Current is null) return;
        _windowsFollow = true;
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((sender, _) =>
        {
            if (sender is Window window) Apply(window);
        }));
        ApplyToWindows();
    }

    static void ApplyToWindows()
    {
        if (!_windowsFollow || Application.Current is not { } app) return;
        app.Dispatcher.Invoke(() =>
        {
            foreach (Window window in app.Windows) Apply(window);
        });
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
