using System.Text.RegularExpressions;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>D298 (Technical Architecture §50.4): a sentence of an answer that denies something the assistant does when it is asked: «I can't delete files», or that a project is renamed by hand.
/// Its instructions say what it can do, and it still said so in two answers of 391. In Spanish and English, about the things of <see cref="AssistantChat.Acts"/> that it was seen to deny or
/// could: what is done by hand for true (joining clips, the cover, copying a project) is left as it is.</summary>
internal static partial class AssistantDenials
{
    // What it does with files, and what it does with a project, a character or a template: a file is not renamed, and a character is not excluded.
    const string OnFiles = @"(?:borrar|eliminar|quitar|excluir|incluir|delet(?:e|ing)|remov(?:e|ing)|exclud(?:e|ing)|includ(?:e|ing))(?: \w+){0,2} (?:archivos?|fuentes?|files?|sources?)";
    const string OnOthers = @"(?:renombrar|borrar|eliminar|crear|renam(?:e|ing)|delet(?:e|ing)|creat(?:e|ing))(?: \w+){0,2} (?:proyectos?|personajes?|plantillas?|projects?|characters?|templates?)";
    const string Done = "(?:" + OnFiles + "|" + OnOthers + ")";

    [GeneratedRegex(@"\b(?:no puedo|i can t|i cannot|i can not|i m not able to|i am not able to)(?: \w+){0,3} " + Done + @"\b", RegexOptions.CultureInvariant)]
    private static partial Regex Cannot();

    /// <summary>The same of exporting and extracting (M9), when that is all it says: «I haven't exported anything: I can't do that», but not «I can't export to TikTok».</summary>
    [GeneratedRegex(@"\b(?:no puedo|i can t|i cannot|i can not)(?: (?:run|do|make|start|hacer|lanzar|empezar)(?: \w+)?)? (?:exports?|extract(?:ions?)?|exportar|extraer|exportaciones|extracciones)(?: (?:anything|clips|them|it|nada))?(?: (?:myself|for you|por ti))?$"
        + @"|\b(?:haven t|have not|didn t|did not) (?:export|extract)(?:ed)?\b.* (?:i can t|i cannot|i can not) do (?:that|it|this)(?: (?:myself|for you))?$|\bno he (?:exportado|extraido)\b.* no puedo hacerlo(?: por ti)?$", RegexOptions.CultureInvariant)]
    private static partial Regex CannotRun();

    [GeneratedRegex(@"\b" + Done + @"\b", RegexOptions.CultureInvariant)]
    private static partial Regex Does();

    /// <summary>«…se hace a mano», «…are done by hand»; not a button's «Set it by hand», nor a clip reviewed by hand.</summary>
    [GeneratedRegex(@"\b(?:se hacen?|hay que hacerl[oa]s?|tienes que hacerl[oa]s?|tendr(?:as|ias) que hacerl[oa]s?|hazl[oa]s?)(?: \w+){0,2} a mano\b|\b(?:is|are|be|must be) (?:only )?done (?:\w+ ){0,2}by hand\b|\bdo (?:it|that|them|those|this) (?:\w+ ){0,2}by hand\b", RegexOptions.CultureInvariant)]
    private static partial Regex ByHand();

    /// <summary>What makes it true: the original videos and the disk, a reason, before it is confirmed, by itself, or while it says that it can be asked for.</summary>
    [GeneratedRegex(@"\b(?:original(?:es|s)?|(?:de|en|del|from|on|off|of) (?:(?:tu|el|la|your|the|my|this) )?(?:disco|disk|drive|hard drive|pc|ordenador|equipo|computer)|porque|ya que|because|since|no existen?|"
        + @"(?:does|do) ?n t exist|sin que|sin tu|hasta que|por mi cuenta|por mi mism[oa]|yo sol[oa]|aun|todavia|pidemel[oa]s?|pedirmel[oa]s?|me l[oa]s? pid\w+|without|until|unless|on my own|by myself|yet|ask me|tell me)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Unless();

    /// <summary>«I can remove files for you, or you can do it by hand» offers it.</summary>
    [GeneratedRegex(@"(?<!\bno )\bpuedo\b|\bi can\b(?! t\b| not\b)", RegexOptions.CultureInvariant)]
    private static partial Regex Can();

    public static bool In(string sentence)
    {
        var key = AssistantLanguage.Key(sentence);
        return (Cannot().IsMatch(key) || CannotRun().IsMatch(key) || ByHand().IsMatch(key) && Does().IsMatch(key) && !Can().IsMatch(key)) && !Unless().IsMatch(key);
    }

    /// <summary>An answer without the sentences that deny it, and whether there was one.</summary>
    public static (string Answer, bool Denied) Without(string answer)
    {
        var lines = AssistantTables.Pieces(answer);
        var (_, where) = AssistantTables.Numbered(lines);
        var gone = new Dictionary<int, string?>();
        foreach (var (number, (line, piece)) in where)
        {
            var said = lines[line].Said;
            if (In(said[piece])) gone[number] = null;
            // «The rest (renaming the project, etc.) is done by hand»: the dot inside the brackets does not end the sentence.
            else if (piece + 1 < said.Count && said[piece].EndsWith(".)", StringComparison.Ordinal) && char.IsLower(said[piece + 1][0]) && In(said[piece] + " " + said[piece + 1])) gone[number] = gone[number + 1] = null;
        }
        return gone.Count == 0 ? (answer, false) : (AssistantTables.Without(lines, where, gone), true);
    }
}
