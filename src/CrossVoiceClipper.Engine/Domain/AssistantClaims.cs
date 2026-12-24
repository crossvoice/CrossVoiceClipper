using System.Globalization;
using System.Text.RegularExpressions;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>M9.7 (D303; Technical Architecture §51.6): an answer with no card that speaks of one: «I have prepared the card, press Remove», with nothing there. Telling the model not to was not enough, and
/// words to look for would have to be written for each language; so a short request of its own reads the answer's sentences, in whatever language they are, and says which ones tell of a
/// card, a button or something done. It only ever takes a sentence out, or has the model called to order it for real.</summary>
internal static partial class AssistantClaims
{
    const string System = """
        You check what the assistant of CrossVoice Clipper, a program that makes voice clips from videos, is about to tell a person. The assistant can only do things with cards: a card says what would be done and has a button to confirm it. This time it made no card and did nothing. You are given the person's message and the answer, in numbered sentences, in any language. Say which sentences are not so because of that.

        Give the sentences that say, or take for granted:
        - that a card, a list to mark, a button, a window or a confirmation is ready, is shown, is here or below, or waits for them now; or that they only have to press, mark or confirm it;
        - that the assistant, or Clipper for it, has just done, prepared, started or arranged something, is doing it, or is going to do it now.

        Do not give the sentences that:
        - explain how the person does something in Clipper's own pages, with their buttons and dialogs, or what a button does;
        - offer to do something if they ask for it, or ask them a question;
        - tell what there is in their project, what was done in it before (clips published, files extracted or exported), or what the assistant looked at, read, found or did not find;
        - say that something was not done or cannot be done;
        - speak of the cards that are really there, or of what was really done, when you are given any.

        Reply only with the numbers of those sentences, separated by commas, or with none.
        """;

    /// <param name="listed">The answer's sentences, numbered (<see cref="AssistantTables.Numbered"/>).</param>
    /// <param name="there">The cards of earlier messages, each with how it is; empty with none.</param>
    public static AssistantForm Form(string question, string listed, int sentences, IReadOnlyList<string> there) => new(AssistantForm.Claims,
    [
        new("system", System),
        new("user", (there.Count > 0 ? "Cards that are really there, from before: " + AssistantChat.Cut(string.Join("; ", there), 900) + ".\n\n" : "")
            + $"Their message: «{AssistantChat.Cut(question, 600)}»\n\nThe answer:\n{listed}"),
    ], 0, 8 + 4 * Math.Min(sentences, MostNumbers), Grammar: $"root ::= \"none\" | n ( \",\" n ){{0,{MostNumbers - 1}}}\nn ::= [1-9] [0-9]{{0,2}}\n");

    const int MostNumbers = 40;

    [GeneratedRegex(@"\d+")]
    private static partial Regex Digits();

    /// <summary>The sentences it says, of the ones there are.</summary>
    public static IReadOnlyList<int> Read(string content, int sentences) => content.Contains("none", StringComparison.OrdinalIgnoreCase) ? []
        : [.. Digits().Matches(content).Select(m => int.TryParse(m.Value, CultureInfo.InvariantCulture, out var n) ? n : 0).Where(n => n >= 1 && n <= sentences).Distinct()];
}
