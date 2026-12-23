using System.Text.RegularExpressions;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>M7.4 (D270): whether a message to the assistant is about repeated files, and whether it asks or orders. Clipper tells it by the message's words, as it
/// tells its language (<see cref="AssistantTongue"/>): the first request is left as M8 measured it, since a topic and commands of their own moved its other answers
/// (M8's requests, run again on 2026-12-22, research/m74-repeats). The model still answers a question in its own words; what is repeated is Clipper's.</summary>
internal static partial class AssistantRepeatWords
{
    public enum Ask
    {
        /// <summary>Not about repeated files.</summary>
        None,
        /// <summary>A question about them: Clipper's list goes with the answer, and its card waits for my press.</summary>
        Question,
        /// <summary>An order to exclude them: the card, with the permission I chose.</summary>
        Order,
    }

    // Every pattern reads the message as AssistantLanguage.Key leaves it: lower case, without accents or punctuation. I4: German's words too («doppelte Dateien»).
    const string FileWord = @"(?:fuentes?|archivos?|ficheros?|videos?|capitulos?|episodios?|peliculas?|sources?|files?|episodes?|films?|movies?|chapters?|quellen?|dateien|datei|folgen?|filme?|kapitel)";
    const string RepeatWord = @"(?:repetid[oa]s?|duplicad[oa]s?|repeated|duplicates?|duplicated|dupes|(?:se )?repiten?|doppelten?|doppelt|wiederholten?|dupliziert\w*)";
    const string Twice = @"(?:dos veces|twice|zweimal)";
    const string OtherWord = @"(?:clips?|frases?|phrases?|lineas?|lines?|compuestas?|composed|personajes?|characters?|voz|voces|voices?|categorias?|categories|category|plantillas?|templates?|palabras?|words?|satze|figuren?|stimmen?|kategorien?|vorlagen?|worter)";

    /// <summary>Words of repeats that say it by themselves: «¿cuáles están repetidas?», «is any video repeated?».</summary>
    [GeneratedRegex(@"\b(?:repetid[oa]s?|duplicad[oa]s?|repeated|duplicates|duplicated|dupes|(?:se )?repiten? (?:a )?(?:otros?|otras?)|doppelten?|wiederholten?)\b")]
    private static partial Regex Repeat();

    /// <summary>A word of files next to one of repeats: «archivos repetidos», «la misma película dos veces», «repeated files», «duplicate episodes»; and «son el mismo
    /// capítulo», «the same episode» after a word that says it is so («¿por qué en el mismo capítulo…?» is not).</summary>
    [GeneratedRegex(@"\b(?:" + FileWord + @" (?:\w+ ){0,4}(?:" + RepeatWord + "|" + Twice + @")|" + RepeatWord + @" (?:\w+ ){0,2}" + FileWord
        + @"|(?:es|son|sea|sean|esta|estan|parece|parecen|tengo|tienes|tiene|hay|dos|varios|is|are|be|seem|seems|have|has|two|several) (?:\w+ ){0,3}"
        + @"(?:mism[oa]s? |same )(?:capitulos?|episodios?|peliculas?|videos?|archivos?|episodes?|films?|movies?|videos?|chapters?|files?))\b")]
    private static partial Regex Near();

    /// <summary>Repeats of something else: «clips repetidos», «personajes, voces o categorías repetidos», «repeated phrases».</summary>
    [GeneratedRegex(@"\b(?:" + OtherWord + @" (?:\w+ ){0,3}" + RepeatWord + "|" + RepeatWord + @" (?:\w+ )?" + OtherWord + @")\b")]
    private static partial Regex Other();

    /// <summary>A copy of the project (M5), not of a file.</summary>
    [GeneratedRegex(@"\b(?:duplic\w* (?:\w+ ){0,2}(?:proyectos?|projects?)|(?:proyectos?|projects?) (?:\w+ )?duplicad\w*|copia del proyecto|copy of the project)\b")]
    private static partial Regex Project();

    /// <summary>What is left over after Clipper's list: an order about it needs no other word of repeats.</summary>
    [GeneratedRegex(@"\b(?:lo que sobra|los que sobran|las que sobran|sobrantes|left over|leftovers?|the extra (?:copies|files))\b")]
    private static partial Regex LeftOver();

    [GeneratedRegex(@"\b(?:excluye(?:los|las)?|excluir(?:los|las)?|excluyelos|excluyelas|deja(?:los|las|r)? fuera|dejalos fuera|sacalos del proyecto|saca(?:los)? del proyecto|exclude|leave (?:\w+ ){0,3}out|take (?:\w+ ){0,3}out of the project|schlie\w* (?:\w+ ){0,3}aus|ausschlie\w*)\b")]
    private static partial Regex Exclude();

    /// <summary>A question about excluding: what it does, whether to, how. «¿Puedes excluirlos?» is an order said politely; «¿puedo excluirlos?» asks.</summary>
    [GeneratedRegex(@"\b(?:que pasa si|que pasaria si|que ocurre si|si (?:los )?excluyo|deberia|debo|como (?:puedo|se|hago|excluyo)|puedo|se puede|por que|es seguro|pierdo|perderia|"
        + @"what happens|what would happen|should i|should we|how do i|how can i|how to|can i|why|is it safe|do i lose|would i lose|if i|"
        + @"was passiert|was wurde passieren|sollte ich|wie kann ich|wie geht|kann ich|warum|ist es sicher|verliere ich|wenn ich)\b")]
    private static partial Regex Asks();

    /// <summary>«No los excluyas», «don't exclude them».</summary>
    [GeneratedRegex(@"\b(?:no|nunca|don t|dont|do not|never|not) (?:\w+ ){0,2}(?:excluy\w*|exclu\w*|dej\w* fuera|leave|take)|\b(?:schlie\w*|ausschlie\w*) (?:\w+ ){0,3}(?:nicht|nie|keine?n?)\b|\b(?:nicht|nie|keine?n?) (?:\w+ ){0,2}ausschlie\w*")]
    private static partial Regex Not();

    /// <summary>D298: whether a message in Spanish, English or German asks about doing it («¿puedo borrarlos?») in place of ordering it.</summary>
    public static bool AsksAbout(string message) => Opens().IsMatch(message) || Asks().IsMatch(AssistantLanguage.Key(message));

    /// <summary>A question by how it starts, after a greeting too, or by what comes after its «¿»; «que quites…», without its accent, is an order.</summary>
    [GeneratedRegex(@"¿\s*(?:c[oó]mo|qu[eé]|cu[aá]l(?:es)?|cu[aá]nt[oa]s?|d[oó]nde|cu[aá]ndo)\b|^[\s¿¡]*(?:(?:oye|hola|buenas|perdona|perdón|una (?:pregunta|duda)|y|pero|vale|bueno|ok|okay|hey|hi|hello|so|and|but|sorry|quick question|hallo|und)[\s,.:;!¿¡]+){0,2}"
        + @"(?:cómo|como (?!ayer\b)(?=\w+(?:o|ar|er|ir)\b)|qué|cuál(?:es)?|cuánt[oa]s?|dónde|cuándo|por qué|para qué|(?<=¿)(?:como|que|cual(?:es)?|cuant[oa]s?|donde|cuando|por que|para que)|how|which|what|when|where|why|is|are|does|did"
        + @"|wie|welche[rsnm]?|was|wo|wann|warum)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Opens();

    /// <summary>The words that can go with «exclúyelos» after the list without naming anything else.</summary>
    static readonly HashSet<string> Filler = new(StringComparer.Ordinal)
    {
        "si", "vale", "venga", "vamos", "pues", "entonces", "ya", "claro", "bueno", "y", "por", "favor", "los", "las", "todos", "todas", "esos", "esas", "estos", "estas", "del",
        "proyecto", "ahora", "hazlo", "yes", "ok", "okay", "sure", "then", "please", "them", "those", "these", "all", "of", "the", "project", "now", "go", "ahead", "and", "do", "it",
        // I4: German's, none of them a word of Spanish or English.
        "ja", "bitte", "dann", "alle", "sie", "jetzt", "mach", "das", "doch", "aus", "projekt", "dem",
    };

    /// <summary>What a message is, about repeated files. <paramref name="afterRepeats"/>: the answer before it was about them, so «exclúyelos» means them.</summary>
    /// <param name="language">I2: the message's language; one with its own words (<see cref="AssistantLanguages"/>) is read by them.</param>
    public static Ask Of(string message, bool afterRepeats = false, string? language = null)
    {
        var key = AssistantLanguage.Key(message);
        if (AssistantLanguages.Of(language) is { } words) return AssistantLanguages.Repeats(words, key, afterRepeats);
        // Repeated clips, characters or categories, and a copy of the project, are other things, unless files are said to repeat too.
        var near = Near().IsMatch(key);
        var about = near || Repeat().IsMatch(key) && !Other().IsMatch(key) && !Project().IsMatch(key);
        if (Other().IsMatch(key) && !Near().Matches(key).Any(m => !Other().IsMatch(m.Value))) about = false;
        if (Exclude().IsMatch(key))
        {
            // Asking what excluding does, or saying not to, is answered: only an order acts.
            if (Not().IsMatch(key)) return Ask.None;
            if (Asks().IsMatch(key)) return about ? Ask.Question : Ask.None;
            if (about || LeftOver().IsMatch(key)) return Ask.Order;
            // «Exclúyelos», «déjalos fuera», «exclude them»: after the list, with nothing else named.
            if (afterRepeats && Exclude().Replace(key, " ").Split(' ', StringSplitOptions.RemoveEmptyEntries).All(Filler.Contains)) return Ask.Order;
            return Ask.None;
        }
        return about ? Ask.Question : Ask.None;
    }
}
