namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

/// <summary>D232: the language model's context. The Compositor's grounded prompt needs about 20,000 tokens, so a load tries 32,768
/// tokens first and steps down while the model does not load for lack of memory, or loads but leaves the card less than
/// <see cref="ReserveBytes"/>; at the model's own context (4,096) the Compositor uses its earlier, short prompt.</summary>
internal static class LlmContext
{
    /// <summary>The largest context tried: the grounded prompt fits with room for the answer.</summary>
    public const int Large = 32768;
    /// <summary>The smallest context at which the grounded prompt is used; below it the Compositor uses the short prompt.</summary>
    public const int Grounded = 8192;
    /// <summary>What a larger context must leave of the card: the inference process (3.7 GiB with both its models, §11) and the desktop.</summary>
    public const long ReserveBytes = 4_831_838_208; // 4.5 GiB

    /// <summary>The contexts to try, largest first, ending at the model's own: from the one that fitted this model on this card last time,
    /// when it is known, never larger than <see cref="Large"/>.</summary>
    public static IReadOnlyList<int> Candidates(int modelContext, int? remembered)
    {
        var top = Math.Min(Large, remembered is { } r && r >= modelContext ? r : Large);
        var list = new List<int>();
        for (var c = top; c > modelContext; c /= 2) list.Add(c);
        list.Add(modelContext);
        return list;
    }

    /// <summary>Whether a load leaves the card enough: its memory minus the server's own. Unknown memory (a card or a server it cannot
    /// read) is accepted; a load that runs out of memory still steps down.</summary>
    public static bool Fits(long? cardBytes, long? serverBytes) =>
        cardBytes is not > 0 || serverBytes is not > 0 || cardBytes.Value - serverBytes.Value >= ReserveBytes;

    /// <summary>M1 (D244): whether a model that needs <paramref name="modelBytes"/> on the card fits there whole with
    /// <see cref="ReserveBytes"/> left; otherwise part of it stays in system memory and it runs slower. An unknown card or need
    /// counts as fitting, as before M1.</summary>
    public static bool FitsWhole(long? cardBytes, long? modelBytes) => Fits(cardBytes, modelBytes);

    /// <summary>M1: the contexts a load with part of the model in system memory tries: none larger than <see cref="Grounded"/>, since
    /// there a larger context costs more speed than it brings (Qwen4 IQ2_M with about 3.7 GiB of the card classified S5's data in
    /// 1,208 s at 32,768 tokens and 881 s at 8,192, with the same answers; EXPERIMENT_LOG 2026-12-17). The smallest is kept when all
    /// are larger.</summary>
    public static IReadOnlyList<int> FitContexts(IReadOnlyList<int> contexts)
    {
        var fit = contexts.Where(c => c <= Grounded).ToList();
        return fit.Count > 0 ? fit : [contexts[^1]];
    }

    /// <summary>M1: the least llama.cpp's fit keeps free on the card (its own default is 1 GiB).</summary>
    public const long MinFitMarginBytes = 1L << 30;

    /// <summary>M1: what llama.cpp's fit keeps free on the card: the reserve, less what the inference process already holds there (it
    /// is counted in the card's free memory once), never under <see cref="MinFitMarginBytes"/>.</summary>
    public static long FitMargin(long? inferenceHeldBytes) =>
        Math.Max(MinFitMarginBytes, ReserveBytes - Math.Max(0, inferenceHeldBytes ?? 0));

    /// <summary>The most classification requests answered at the same time.</summary>
    public const int MaxTogether = 4;
    /// <summary>What each of them must have of the context: twice the smallest context a model is loaded with, which holds one.</summary>
    public const int TogetherTokens = 8192;

    /// <summary>How many classification requests a load answers at the same time: they share its context, so 4 at 32,768 tokens, 2 at 16,384 and
    /// one below; and one when part of the model is in system memory, where the card is not what they wait for.</summary>
    public static int Together(int context, long? fitMarginBytes) =>
        fitMarginBytes is not null ? 1 : Math.Clamp(context / TogetherTokens, 1, MaxTogether);

    /// <summary>Whether a request and its answer fit in <see cref="TogetherTokens"/>, so it may go beside others.</summary>
    public static bool FitsTogether(int requestTokens, int answerTokens) => requestTokens + answerTokens <= TogetherTokens;

    /// <summary>The most tokens <paramref name="text"/> can be, near enough and never less. English has over three characters for each; the lines go
    /// as JSON, which writes a letter outside English, and an apostrophe, as «\uXXXX»: five or six tokens, as the model reads digits one by one.</summary>
    public static int MostTokens(string text)
    {
        int plain = 0, other = 0, escapes = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\\' && i + 5 < text.Length && text[i + 1] == 'u') { escapes++; i += 5; }
            else if (text[i] < 128) plain++;
            else other++;
        }
        return plain / 3 + other * 2 + escapes * 6;
    }

    /// <summary>The remembered context of a model as stored: «context|card name|card bytes»; null when it was for another card.</summary>
    public static int? Remembered(string? stored, string? cardName, long? cardBytes)
    {
        var parts = stored?.Split('|');
        if (parts is not { Length: 3 } || !int.TryParse(parts[0], out var context)) return null;
        return parts[1] == (cardName ?? "") && parts[2] == (cardBytes?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "") ? context : null;
    }

    public static string Store(int context, string? cardName, long? cardBytes) =>
        $"{context}|{cardName ?? ""}|{cardBytes?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? ""}";
}
