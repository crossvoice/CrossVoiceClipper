using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>In which languages the active language model answers a message (D296).</summary>
internal enum AssistantSpeech
{
    /// <summary>In the message's, any Clipper ships: the recommended model (Qwen4 IQ2_M).</summary>
    Every,
    /// <summary>In Spanish and English, and in another one when it is Clipper's or is asked for in the chat: a model nobody measured (an imported one).</summary>
    Asked,
    /// <summary>In Spanish and English only: Qwen 3.5 4B, a third of whose answers in another language came in English.</summary>
    Two,
}

/// <summary>What each language model does in each language, as I decided it from the measurement of 2026-12-23 (D296; reports/I4-MEASUREMENT-20261223.md, §7).</summary>
internal static class ModelLanguages
{
    /// <summary>The languages of a message in which more actions than in Spanish would have gone by themselves without being asked for, in all or on something else when what is
    /// named does not exist: with «Revisión automática» every action waits on its card.</summary>
    static readonly IReadOnlySet<string> Asking = new HashSet<string>(StringComparer.Ordinal) { "fr", "nl", "pl", "cs", "sk", "fi", "el", "ar", "th" };

    /// <summary>The languages Qwen 3.5 4B translated 40 of 50 lines or more into with their meaning. English was not measured as a target, and stays as it was.</summary>
    static readonly IReadOnlySet<string> SmallTranslates = new HashSet<string>(StringComparer.Ordinal)
    {
        Languages.English, Languages.Spanish, "fr", "it", "pt-BR", "pt-PT", "ro", "ru", "th", "vi", "id", "zh-Hans", "zh-Hant",
    };

    /// <summary>Whether a message written in <paramref name="language"/> has its actions asked for first, whatever the permission.</summary>
    public static bool AsksFirst(string language) => Asking.Contains(language);

    /// <summary>Whether the clips are translated into <paramref name="language"/>: with every model but Qwen 3.5 4B (<paramref name="small"/>), and with it into the ones it does well.</summary>
    public static bool Translates(bool small, string language) => !small || SmallTranslates.Contains(language);
}
