using System.Text;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>An earlier question and what was answered. <paramref name="Elsewhere"/>: the project that was open then, when it is not the one open now («» for none open); null when it is
/// the same one (D297). <paramref name="Words"/>: what I wrote, when <paramref name="Question"/> has a pasted text with it; <paramref name="Answered"/>: false when it was stopped or
/// failed.</summary>
internal sealed record AssistantExchange(string Question, string Answer, string? Elsewhere = null, string? Words = null, bool Answered = true);

/// <summary>An earlier message as a search on the internet is told of it: what I wrote, and how the search it made ended, if it made one (D297).</summary>
internal sealed record AssistantSearched(string Question, string? Search);

/// <summary>D297: the assistant remembers its conversation until «+» or until Clipper closes, also when the project changes, as far as the model's context holds: the newest whole, the
/// oldest left out. What was answered with another project open says which one, so its figures are not taken for this one's. A search on the internet reads what I wrote and what the
/// earlier searches found, never what the assistant said about my projects.</summary>
internal static class AssistantMemory
{
    /// <summary>An earlier message and an earlier answer, at most, in characters.</summary>
    public const int Question = 1_000, Answer = 2_500;
    /// <summary>The least the earlier exchanges have, whatever the context.</summary>
    public const int Least = 2_400;
    /// <summary>What a search reads of the conversation, at most; of each message, and of how each search ended.</summary>
    public const int Search = 12_000, SearchQuestion = 600, SearchFound = 1_500;

    /// <summary>With less room than this, not even the last exchange goes, cut as it would be.</summary>
    const int LeastOne = 600;

    /// <summary>What I wrote in the exchanges left out, at most: each message, and all of them.</summary>
    const int Wrote = 200, AllWrote = 1_500;

    static string Place(string elsewhere) => elsewhere.Length == 0 ? "with no project open" : $"with another project open, «{elsewhere}»";

    /// <summary>An earlier question as the model reads it: with the project it was about, when it is not the one open now.</summary>
    public static string Asked(AssistantExchange exchange) => exchange.Elsewhere is { } elsewhere ? $"[Asked {Place(elsewhere)}]\n{exchange.Question}" : exchange.Question;

    /// <summary>What goes with the question after a change of project, or nothing: which project is open now.</summary>
    public static string Now(IReadOnlyList<AssistantExchange> earlier, string? project) => earlier.All(e => e.Elsewhere is null) ? ""
        : (project is null ? "\n\n(No project is open now." : $"\n\n(The project open now is «{project}».") + " What was said with another one open is about that one, not about this one.)";

    /// <summary>The question before this one that was answered, which says what a short one («¿y de Grogu?») is about.</summary>
    public static string? Before(IReadOnlyList<AssistantExchange> earlier) => earlier.LastOrDefault(e => e.Answered) is { } before ? before.Words ?? before.Question : null;

    /// <summary>The exchanges that fit in <paramref name="chars"/>, the newest first, in their order; each cut to its own most, and the last answer, which the next question is usually
    /// about, to <paramref name="last"/> when that is more. The last exchange always goes, cut to the room there is. The second value: some were left out.</summary>
    public static (IReadOnlyList<AssistantExchange> Kept, bool Cut) Within(IReadOnlyList<AssistantExchange> earlier, int chars, int question = Question, int answer = Answer, int last = 0)
    {
        var kept = new List<AssistantExchange>();
        foreach (var exchange in earlier.Reverse())
        {
            var one = exchange with { Question = AssistantChat.Cut(exchange.Question, question), Answer = AssistantChat.Cut(exchange.Answer, kept.Count == 0 ? Math.Max(answer, last) : answer) };
            if (kept.Count == 0 && Asked(one).Length + one.Answer.Length > chars && chars >= LeastOne)
            {
                one = one with { Question = AssistantChat.Cut(one.Question, chars / 3) };
                one = one with { Answer = AssistantChat.Cut(one.Answer, Math.Max(1, chars - Asked(one).Length - 1)) };
            }
            if ((chars -= Asked(one).Length + one.Answer.Length) < 0) break;
            kept.Insert(0, one);
        }
        return (kept, kept.Count < earlier.Count);
    }

    /// <summary>What stays of the exchanges left out: what I wrote in them, which is short and is what I ask about later («¿qué personaje te dije?»); what was answered is gone. The
    /// oldest go when not even that fits.</summary>
    static string LeftOut(IReadOnlyList<AssistantExchange> gone, int chars)
    {
        var wrote = new List<string>();
        foreach (var one in gone.Reverse())
        {
            var line = $"«{AssistantChat.Cut((one.Words ?? one.Question).ReplaceLineEndings(" "), Wrote)}»" + (one.Elsewhere is { } elsewhere ? $" ({Place(elsewhere)})" : "");
            if ((chars -= line.Length + 1) < 0) break;
            wrote.Insert(0, line);
        }
        return "[The start of this conversation is not here any more: it did not fit." + (wrote.Count == 0 ? "" : " This is what they wrote in it, oldest first, without what you answered:\n" + string.Join('\n', wrote)) + "]\n";
    }

    /// <summary>The earlier exchanges as a conversation with a model that uses tools, within <paramref name="chars"/>.</summary>
    public static IEnumerable<JsonObject> Messages(IReadOnlyList<AssistantExchange> earlier, int chars)
    {
        var (kept, cut) = Within(earlier, chars, last: chars / 2);
        var wrote = Math.Min(AllWrote, chars / 5);
        if (cut) (kept, _) = Within(earlier, chars - wrote, last: chars / 2);
        for (var i = 0; i < kept.Count; i++)
        {
            yield return ToolConversation.Now((cut && i == 0 ? LeftOut([.. earlier.SkipLast(kept.Count)], wrote) : "") + Asked(kept[i]));
            yield return new JsonObject { ["role"] = "assistant", ["content"] = kept[i].Answer };
        }
    }

    /// <summary>What the earlier exchanges may take of a loop with tools whose whole room is <paramref name="room"/> characters (0: not known): a quarter, so what it looks at keeps
    /// the rest.</summary>
    public static int Share(int room) => room > 0 ? Math.Max(Least, room / 4) : Search;

    /// <summary>The conversation as a search on the internet reads it, before my message: what I wrote, oldest first, and what each search found; null when there is nothing.</summary>
    public static string? ForSearch(IReadOnlyList<AssistantSearched> earlier, int chars)
    {
        var lines = new List<string>();
        foreach (var one in earlier.Reverse())
        {
            var line = $"They wrote: «{AssistantChat.Cut(one.Question, SearchQuestion)}»" + (one.Search is { Length: > 0 } search ? $"\nYour search then {AssistantChat.Cut(search, SearchFound)}" : "");
            if ((chars -= line.Length) < 0) break;
            lines.Insert(0, line);
        }
        if (lines.Count == 0) return null;
        return new StringBuilder("(What came before in this conversation, oldest first: what they wrote, and how your searches ended. A game or a character they do not name now may be named here. ")
            .Append("What the assistant answered them about Clipper or their projects is not shown to you.")
            .Append(lines.Count < earlier.Count ? " The start of the conversation did not fit.\n" : "\n")
            .AppendJoin('\n', lines).Append(")\n\nTheir message now: ").ToString();
    }

    // ------------------------------------------------------------------ whether a message goes on with a search

    const string GoesOnSystem = """
        Somebody is using CrossVoice Clipper, a program that cuts characters' voice clips out of videos and sorts them with templates of categories. Its assistant has just searched wikis and
        pages on the internet for them: a game's or a character's lines, to make a template of them or to answer about them. You are given what they asked, how it went and their next message.
        Say whether that message goes on with the search.

        yes: it answers what the assistant asked them (a game, a character, an address); it names another game, character or site to look in; it asks to look again, for more or elsewhere; or it
        asks something else about what was searched or found.
        no: it is about anything else: their own project, characters, files or clips; how something is done in Clipper; an order to do something in Clipper; thanks, or leaving it; or another
        subject, as the weather, a price or a result.

        Answer only yes or no.
        """;

    /// <summary>D297: right after a search, whether my next message goes on with it: «Mordhau», after «¿De qué juego?», or «¿y las del herrero?». A request of its own, held by a grammar.</summary>
    public static AssistantForm GoesOnForm(string asked, string went, string message) => new(AssistantForm.GoesOn,
    [
        new("system", GoesOnSystem),
        new("user", $"They asked: «{AssistantChat.Cut(asked, SearchQuestion)}»\nThe assistant {AssistantChat.Cut(went, SearchQuestion)}\nTheir next message: «{message.Trim()}»"),
    ], 0, 3, Grammar: "root ::= \"yes\" | \"no\"\n");

    public static bool GoesOn(string content) => content.Trim().StartsWith("yes", StringComparison.OrdinalIgnoreCase);
}
