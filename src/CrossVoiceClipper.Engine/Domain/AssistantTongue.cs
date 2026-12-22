using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>The language a message to the assistant is written in, Spanish or English, whatever the interface's is (D262): the answer goes in it.
/// By its everyday words, since a message is a line or two and the names in it can be in any language.</summary>
internal static partial class AssistantTongue
{
    static HashSet<string> Words(string words) => [.. words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)];

    // As AssistantLanguage.Key leaves them: lower case, without accents, «don't» as «don t». A word of both languages («a», «no», «me», «clip») is in neither.
    static readonly HashSet<string> Spanish = Words("""
        el la los las un una unos unas de del al que y o en por para con sin es son esta estan este estos estas esto ese esa eso hay mi mis te tu tus se lo le les
        como cuando donde cual cuales cuanto cuanta cuantos cuantas quien quienes porque pero muy mas menos ya si todo todos toda todas otra otro nada algo solo tambien
        hola buenas gracias adios vale quiero quieres puedes puedo podrias sabes haz hazme pon ponme quita quitale borra borrame elimina abre cierra activa desactiva
        apaga enciende extrae saca exporta aprueba rechaza recupera cambia crea anade agrega renombra llama ensename muestrame dime cuentame habla hablas hablame
        falta faltan tiene tienen va van queda quedan sigue para reanuda pausa cancela busca usa sube baja escribe deja vuelve
        proyecto proyectos personaje personajes plantilla plantillas dudoso dudosos ajustes fuente fuentes archivo archivos biblioteca voz voces categoria categorias
        ruido idioma modelo clave frase frases video videos hasta ahora hoy vez bien mal ser fue
        excluye excluir incluye incluir repetido repetidos repetida repetidas duplicado duplicados capitulo capitulos episodio episodios mismo misma
        """);
    static readonly HashSet<string> English = Words("""
        the an of to is are was were it its this that these those and or for with without my you your i we they he she him her his
        what which who whose when where why how many much do does did don s t ll re can could would should will not all any some every nothing something only also
        hello hi hey thanks thank please bye want show open close delete remove turn switch extract export approve reject add create rename change use make give set
        tell list get put bring take keep go goes going missing left again back off on out up down from by at as be been has have had there here now today
        project projects character characters template templates doubtful settings source sources file files library voice voices category categories
        noise language model phrase phrases ones one speak talk free pause resume stop start run lower raise
        exclude include repeated duplicate duplicates episode episodes same twice
        """);

    [GeneratedRegex("[\"«“][^\"»”]*[\"»”]")]
    private static partial Regex Quoted();

    /// <summary>The language of a message, or null when nothing in it tells («ok», a name alone).</summary>
    public static string? Of(string message)
    {
        // What goes in quotes is a name or somebody's words.
        var own = Quoted().Replace(message, " ");
        var (spanish, english) = (0, 0);
        foreach (var word in AssistantLanguage.Key(own).Split(' '))
            if (Spanish.Contains(word)) spanish++;
            else if (English.Contains(word)) english++;
        if (own.AsSpan().IndexOfAny("¿¡ñÑáéíóúÁÉÍÓÚ") >= 0) spanish += 2;
        return spanish == english ? null : spanish > english ? Languages.Spanish : Languages.English;
    }

    const string Named = "(?<named>espanol|castellano|spanish|ingles|english)";
    const string Between = "(?:me|nos|conmigo|to|with|us|always|siempre|solo|only|just|back|please|por|favor|mejor|todo|en|in|now|ahora|puedes|podrias)";

    [GeneratedRegex(@"\b(?:(?<other>habla|hablar|speak|talk|respond)|hablas|hablame|hablarme|hablemos|responde|respondes|respondeme|responder|responderme|contesta|contestas|contestame|contestar|contestarme|dime|answer|reply)(?: " + Between + ")* " + Named + @"\b")]
    private static partial Regex Spoken();

    [GeneratedRegex("^(?:(?:en|in|but|pero|" + Between + ") )*" + Named + "(?: (?:please|por|favor|mejor|ahora|now|siempre|always))*$")]
    private static partial Regex Alone();

    static readonly HashSet<string> Around = Words("""
        me puedes podrias can could you would i d like prefer prefiero quiero que want hola hi hey hello ok vale tu y and por favor please do se te ahora now mejor
        a partir de from on gracias thanks oye perdona sorry no lo entiendo en in
        """);

    /// <summary>The language a message asks to be answered in («¿me hablas en español?», «in English, please»), or null. <paramref name="only"/>: it
    /// asks for nothing else, so Clipper answers it by itself.</summary>
    public static string? Asked(string message, out bool only)
    {
        var said = AssistantLanguage.Key(message);
        var match = Spoken().Match(said) is { Success: true } spoken ? spoken : Alone().Match(said);
        only = false;
        if (!match.Success) return null;
        // «habla en español» asks it of the assistant; «¿Mando habla en inglés?» asks about somebody.
        if (match.Groups["other"].Success && !said[..match.Index].Split(' ', StringSplitOptions.RemoveEmptyEntries).All(Around.Contains)) return null;
        only = said.Remove(match.Index, match.Length).Split(' ', StringSplitOptions.RemoveEmptyEntries).All(Around.Contains);
        return match.Groups["named"].Value is "spanish" or "espanol" or "castellano" ? Languages.Spanish : Languages.English;
    }
}
