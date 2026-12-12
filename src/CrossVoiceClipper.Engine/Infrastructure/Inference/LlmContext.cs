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
