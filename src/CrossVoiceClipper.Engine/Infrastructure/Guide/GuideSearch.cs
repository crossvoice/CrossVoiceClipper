using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Infrastructure.Guide;

/// <summary>The search over one language of the guide (study §3.1): the words of the question against each section's, BM25, with the headings counted three times,
/// accents removed and endings trimmed. What it misses is vocabulary, so a short list says which words people use for the guide's.</summary>
internal sealed class GuideSearch
{
    readonly IReadOnlyList<Dictionary<string, int>> _words;
    readonly IReadOnlyList<int> _lengths;
    readonly IReadOnlyList<HashSet<string>> _headings;
    readonly Dictionary<string, int> _in = [];
    readonly double _average;
    readonly string _language;

    public GuideSearch(IReadOnlyList<GuideSection> sections, string language)
    {
        _language = language;
        var words = new List<Dictionary<string, int>>();
        foreach (var section in sections)
        {
            var title = $"{section.Page} {section.Under} {section.Heading}";
            var counts = new Dictionary<string, int>();
            foreach (var word in Words($"{section.Text} {title} {title} {title}", language)) counts[word] = counts.GetValueOrDefault(word) + 1;
            foreach (var word in counts.Keys) _in[word] = _in.GetValueOrDefault(word) + 1;
            words.Add(counts);
        }
        _words = words;
        _headings = [.. sections.Select(s => Words(s.Heading, language).ToHashSet())];
        _lengths = [.. words.Select(w => w.Values.Sum())];
        _average = _lengths.Average();
    }

    /// <summary>How well each section fits a question; 0 for the ones that share nothing with it.</summary>
    public double[] Score(string question)
    {
        var scores = new double[_words.Count];
        var said = Words(question, _language).Distinct().ToList();
        // A heading whose every word is in the question, or means the same, is what the question is about.
        var meant = said.Concat(said.SelectMany(Same)).ToHashSet();
        for (var i = 0; i < scores.Length; i++)
            if (_headings[i].Count > 0 && _headings[i].Count(meant.Contains) is > 0 and var shared) scores[i] += HeadingWeight * shared / _headings[i].Count;
        foreach (var word in said)
        {
            // A word and the ones that mean the same count once: a section that has them all is not three times about it.
            var best = new double[_words.Count];
            foreach (var (form, weight) in Same(word).Select(s => (s, 0.7)).Prepend((word, 1.0)))
            {
                if (!_in.TryGetValue(form, out var inSections)) continue;
                var rare = Math.Log(1 + (_words.Count - inSections + 0.5) / (inSections + 0.5));
                for (var i = 0; i < best.Length; i++)
                    if (_words[i].TryGetValue(form, out var times)) best[i] = Math.Max(best[i], weight * rare * times * 2.2 / (times + 1.2 * (0.25 + 0.75 * _lengths[i] / _average)));
            }
            for (var i = 0; i < scores.Length; i++) scores[i] += best[i];
        }
        return scores;
    }

    const double HeadingWeight = 2.5;

    IEnumerable<string> Same(string word) => Equivalents[_language].GetValueOrDefault(word, []);

    static readonly HashSet<string> Courtesy = [.. "hola buenas gracias muchas muchisimas vale ok okay perfecto genial adios hasta luego de nada bien hello hi hey thanks thank you so much great cool nice bye fine good perfect".Split(' ')];

    /// <summary>A greeting or thanks, which asks nothing.</summary>
    public static bool IsCourtesy(string message) => AssistantLanguage.Key(message).Split(' ').All(Courtesy.Contains);

    /// <summary>How many words of a question say what it is about.</summary>
    public static int Told(string question, string language) => Words(question, language).Distinct().Count();

    static IEnumerable<string> Words(string text, string language) =>
        AssistantLanguage.Key(text).Split(' ').Where(w => w.Length > 1 && !Stop.Contains(w)).Select(w => Stem(w, language));

    static readonly IReadOnlyDictionary<string, string[]> Endings = new Dictionary<string, string[]>
    {
        [Languages.Spanish] = ["aciones", "acion", "iciones", "icion", "isimos", "isimas", "isimo", "isima", "mente", "iendo", "ando", "aron", "ados", "adas", "idos", "idas", "ado", "ada", "ido", "ida",
            "an", "en", "as", "ar", "er", "ir", "es", "os", "s", "o", "a", "e"],
        [Languages.English] = ["ations", "ation", "ings", "ing", "ers", "er", "ed", "es", "s", "ly", "e"],
    };

    /// <summary>A word without its ending, so «exported» and «exporting» are the same; never shorter than three letters.</summary>
    static string Stem(string word, string language)
    {
        if (language == Languages.Spanish && word.Length > 2)
            word = word.EndsWith("ces", StringComparison.Ordinal) ? word[..^2] : word[^1] == 'z' ? word[..^1] + "c" : word;
        foreach (var ending in Endings[language])
            if (word.EndsWith(ending, StringComparison.Ordinal) && word.Length - ending.Length >= 3) return word[..^ending.Length];
        return word;
    }

    static readonly HashSet<string> Stop = [.. """
        a al algo alguna alguno como con cual cuales cuando de del desde donde dos el ella ellos en entre es esa ese eso esta este esto ha hay he hola la las le les lo los mas me mi
        mis muy no nos o para pero por porque que quien se si sin sobre son su sus tambien te tengo tu tus un una uno unos unas y ya tiene tienen pasa puedo puedes puede quiero dice ser
        hago hace hacer va van ir ves dime favor gracias vale ok bien mejor hacen hecho estoy estan asi ahora todo todos toda todas solo nada otro otra otros otras aqui ahi ni oye pues
        mio mia mios mias cada nunca siempre igual iguales saber sabes sirve poner pone ponen meter usar uso alguien clipper programa clip clips
        the an and any are as at be by can could do does did for from get got have has how if in into is it its my not of on one or so some that then there this to two want what when where which
        who why with your also happens would should will just please thanks hello hi am been was were them they these those me im dont doesnt isnt cant about out up lots many much other others
        make makes made put use using let its ive id youre whats theres program way work works need every each them he she his her ever never always like tell show
        """.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)];

    /// <summary>Words that mean the same when asking about Clipper, each line a group, as people say them and as the guide does.</summary>
    static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, HashSet<string>>> Equivalents = new Dictionary<string, IReadOnlyDictionary<string, HashSet<string>>>
    {
        [Languages.Spanish] = Groups(Languages.Spanish, """
            borrar eliminar quitar suprimir papelera desinstalar
            alto fuerte volumen flojo suena oye
            actor persona personaje voz hablante habla hablando
            confundir mezclar equivocar confunde confundiendo parecido parecen distinguir
            guardar guardado carpeta disco ruta biblioteca datos cosas
            musica ruido fondo limpiar sucio
            parar parado pausar detener pausa reanudar mañana
            seguir reanudar continuar
            fallo error problema incidencia informar avisar aviso
            grafica tarjeta gpu nvidia
            ordenador equipo pc
            internet conexion red privacidad envia nube sale
            video fuente archivo episodio capitulo pelicula
            youtube twitch enlace link url
            grito risa llanto suspiro especiales
            partir cortar dividir trozo separar
            juntar unir pegar
            inventar componer compuesta compositor falsa
            sacar exportar llevar pasar formato
            overlay cvo profile
            copiar duplicar copia
            foto imagen portada icono
            lento tardar tarda tiempo rapido
            espacio ocupar ocupa tamaño pesa disco
            amarillo ambar naranja dudoso revisar
            morado violeta compuesta
            verde publicado
            navegador firefox chrome web
            idioma traducir traduccion ingles español
            actualizar version nueva actualizacion
            empezar primer comenzar principio
            rehacer repetir volver extraer
            oir escuchar reproducir
            alrededor contexto antes despues
            asistente chat panel ia
            memoria ram vram liberar
            descargar bajar baja descarga
            recortar acortar alargar bordes
            robotica cortada entrecortada piezas
            gratis precio licencia
            crear crea creo nueva nuevo propia propias añadir
            muestra referencia confirmar
            """),
        [Languages.English] = Groups(Languages.English, """
            delete remove erase bin uninstall
            loud louder loudness volume quiet quieter even
            actor person character voice speaker speaking speaks talking
            mixes mixing mix confuses confused alike similar mistaken
            stored store saved save folder disk library data things stuff
            music noise background clean
            stop pause paused resume halt tomorrow
            continue resume
            bug error problem issue report crash fails
            graphics card gpu nvidia
            computer pc machine
            internet online connection network privacy sent offline cloud leave
            video source file episode movie film
            youtube twitch link url
            scream laugh cry sigh special
            cut split divide separate
            join merge together glue
            invent compose composed compositor fake said
            export take bring format spit
            overlay cvo profile
            copy duplicate
            picture image cover icon thumbnail
            slow long time fast
            space size disk
            yellow amber orange doubtful review
            purple violet composed
            green published
            browser firefox chrome web
            language translate translation english spanish
            update version new upgrade
            start first begin beginning
            redo again repeat extract
            hear listen play
            around context before after
            assistant chat panel ai
            memory ram vram free
            download fetch
            shorten trim lengthen edges
            free price license cost
            create creating own new add adding
            sample reference confirm
            sound sounds clips
            type types format kind
            """),
    };

    static Dictionary<string, HashSet<string>> Groups(string language, string lines)
    {
        var groups = new Dictionary<string, HashSet<string>>();
        foreach (var line in lines.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var words = AssistantLanguage.Key(line).Split(' ').Select(w => Stem(w, language)).Distinct().ToList();
            foreach (var word in words)
            {
                if (!groups.TryGetValue(word, out var same)) groups[word] = same = [];
                same.UnionWith(words.Where(w => w != word));
            }
        }
        return groups;
    }
}
