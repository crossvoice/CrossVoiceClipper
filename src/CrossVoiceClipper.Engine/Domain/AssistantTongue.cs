using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>The language a message to the assistant is written in, whatever the interface's is (D262): the answer goes in it. I4 (D288):
/// among CrossVoice Overlay's 30, by Clipper's own tables and no model: the script first (Arabic, Devanagari, Thai, Hangul, kana, Han, Greek, Cyrillic),
/// then, in Latin script, each language's own letters and everyday words, since a message is a line or two and the names in it can be in any language.
/// Spanish and English are told apart exactly as before; another Latin-script language wins only when it has more than both.</summary>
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

    /// <summary>I4 (the measurement of 2026-12-23): the commonest small words of the languages closest to Spanish and of the Nordic ones, which their lists
    /// left out when a word Spanish or English has counted only for those two. None is a Spanish word missing from Spanish's own list («a», «da», «dos», «me»),
    /// nor an English one missing from English's («in»), so a Spanish or English message never gains one against its own language.</summary>
    static readonly Dictionary<string, string> Shared = new()
    {
        ["pt"] = "o os de do em um e que como para por se eu ele ela mais muito faco onde este esta estas todo todos toda todas mas nada algo te tu vez mal ser falta "
            + "pausa cancela busca usa abre apaga exporta recupera elimina excluir incluir repetido repetidos duplicado duplicados episodio episodios",
        ["it"] = "il la le del della di un una e che come con se mi si per sono ci",
        ["fr"] = "le la les de du des un une et en que qui comme pour par avec se il elle on ce y au aux fait",
        ["ro"] = "un o si de la cu pe ce cum se nu mai sau din asta",
        ["da"] = "en mig dig sig i til fra om som har jeg vil skal",
        ["nb-NO"] = "en meg deg seg i til fra om som har jeg vil skal",
        ["sv"] = "en mig dig sig i till fran om som har jag vill ska",
        ["sk"] = "ma mi sa si to tu",
        ["cs"] = "mi se si to tu",
    };

    /// <summary>The other Latin-script languages' everyday words, as Key leaves them. I4 (the measurement of 2026-12-23): a word Spanish or English also has
    /// counts for the other language too, so «de» and «categoria» are Portuguese as much as Spanish, and Spanish and English win only on their own words.
    /// Portuguese, Danish and Norwegian, Czech and Slovak share many words: the interface's language decides between them.</summary>
    static readonly IReadOnlyDictionary<string, HashSet<string>> Others = new Dictionary<string, string>
    {
        ["fr"] = "est sont pas pour avec dans sur mais qui quoi comment combien quand pourquoi mon mes ton tes je il elle nous vous ils elles ce cette ces bonjour merci oui fais peux "
            + "veux voudrais montre ajoute supprime projet projets personnage personnages modele fichier fichiers bibliotheque douteux aussi tres plus moins rien etait avoir etre faire",
        ["de"] = "der die das den dem des ein eine einen einem ist sind nicht und oder mit fur auf ich du wir ihr sie mein meine dein deine wie wo wann warum wieviel viele welche "
            + "kann kannst konnen bitte danke hallo zeig zeige mach mache losche loschen entferne fuge offne starte projekt projekte figur figuren vorlage vorlagen quelle quellen "
            + "datei dateien bibliothek stimme stimmen kategorie kategorien zweifelhaft noch schon auch nur alle sprich antworte fehlt fehlen gibt habe hast hat haben "
            + "wird werden kein keine keinen nichts warum wieso jetzt dann hier dort mehr sehr warte exportiere exportieren importiere importieren speichern zuruck",
        ["it"] = "il lo gli della dello delle dei di che non sono ho hai ha quanto quanti perche cosa questo questa questi mio mia tuo tua per anche ciao grazie mostra aggiungi "
            + "elimina apri progetto progetti personaggio personaggi modello sorgente sorgenti biblioteca voce voci categoria categorie dubbio dubbi posso puoi possiamo "
            + "voglio vorrei dove quando quale quali manca mancano ancora gia sempre adesso ora esporta esportare importa importare salva salvare libreria rispondi",
        ["pt"] = "nao sao voce estou isso esse essa meu minha seu sua com quantos porque os uma um tem ola obrigado obrigada mostre adicione remova abra projeto projetos personagem "
            + "personagens arquivo arquivos vozes duvidoso fonte fontes posso pode podes podemos quero queria onde quais faltam ainda agora exportar importar salvar fala",
        ["nl"] = "het een zijn niet met voor op ik jij je wij jullie hij zij mijn jouw hoe wat waar wanneer waarom hoeveel welke kun kunt graag bedankt hallo toon verwijder voeg "
            + "project projecten personage personages sjabloon bron bronnen bestand bestanden bibliotheek stem stemmen categorie categorieen twijfelachtig ook nog alleen",
        ["pl"] = "jest sa nie lub dla na ja ty my wy on ona moj moja twoj jak co gdzie kiedy dlaczego ile ktory moge mozesz prosze dziekuje czesc pokaz dodaj usun otworz "
            + "projekt projekty postac postacie szablon zrodlo zrodla plik pliki biblioteka glos glosy kategoria kategorie watpliwy tez tylko wszystkie",
        ["cs"] = "je jsou neni nebo pro na ja ty my vy on ona muj moje tvuj jak co kde kdy proc kolik ktery muzu muzes prosim dekuji ahoj ukaz pridej smaz otevri projekt "
            + "projekty postava postavy sablona zdroj zdroje soubor soubory knihovna hlas hlasy kategorie pochybny take jen vsechny",
        ["sk"] = "je su nie alebo pre na ja ty my vy on ona moj moje tvoj ako co kde kedy preco kolko ktory mozem mozes prosim dakujem ahoj ukaz pridaj zmaz otvor projekt "
            + "projekty postava postavy sablona zdroj zdroje subor subory kniznica hlas hlasy kategoria kategorie pochybny tiez len vsetky",
        ["hu"] = "az egy es nem van vannak hogy mit hol mikor miert hany melyik tudsz kerlek koszonom szia mutasd add torold nyisd projekt projektek szereplo szereplok sablon "
            + "forras forrasok fajl fajlok konyvtar hang hangok kategoria kategoriak ketes csak minden",
        ["ro"] = "este sunt nu si sau cu pentru pe eu noi voi ea meu mea tau ce unde cand cat cati care pot poti rog multumesc salut arata adauga sterge deschide proiect "
            + "proiecte personaj personaje sablon sursa surse fisier fisiere voce voci categorie categorii indoielnic doar toate",
        ["sv"] = "och ar inte att det ett med pa jag du vi ni han hon min mitt din hur vad var nar varfor vilken kan tack hej visa lagg ta bort oppna projekt karaktar mall "
            + "kalla kallor fil filer bibliotek rost roster kategori kategorier tveksam ocksa bara alla",
        ["da"] = "og er ikke at det et med pa jeg du vi han hun min mit din hvordan hvad hvor hvornar hvorfor hvilken kan tak hej vis tilfoj slet abn projekt projekter "
            + "karakter skabelon kilde kilder fil filer bibliotek stemme stemmer kategori kategorier tvivlsom ogsa kun alle",
        ["nb-NO"] = "og er ikke at det et med pa jeg du vi dere han hun min mitt din hvordan hva hvor nar hvorfor hvilken kan takk hei vis legg slett apne prosjekt prosjekter "
            + "karakter mal kilde kilder fil filer bibliotek stemme stemmer kategori kategorier tvilsom ogsa bare alle",
        ["fi"] = "ja on ei ole se tama etta kanssa minun sinun mina sina me te han miten mita missa milloin miksi kuinka monta mika voitko kiitos hei nayta lisaa poista avaa "
            + "projekti projektit hahmo hahmot malli lahde lahteet tiedosto tiedostot kirjasto aani aanet kategoria kategoriat epavarma myos vain kaikki",
        ["tr"] = "ve bir bu da ne nasil nerede zaman neden kac hangi benim senin ben sen biz siz mi mu var yok degil lutfen tesekkurler merhaba goster ekle sil ac proje projeler "
            + "karakter sablon kaynak kaynaklar dosya dosyalar kutuphane ses sesler kategori kategoriler supheli sadece hepsi",
        ["vi"] = "la cua co khong va cho voi toi ban chung cai nay nhu nao bao nhieu khi tai sao gi dau xin cam on chao hien them xoa mo du an nhan vat mau nguon tep thu vien giong danh muc",
        ["id"] = "dan yang di ke dari ini itu tidak ada saya kamu anda kami kita apa bagaimana berapa kapan mengapa kenapa dimana bisa tolong terima kasih halo tampilkan tambah "
            + "hapus buka proyek karakter templat sumber berkas perpustakaan suara kategori ragu juga hanya semua",
    }.ToDictionary(p => p.Key, p => Words(p.Value + " " + Shared.GetValueOrDefault(p.Key, "")));

    /// <summary>I4 (the measurement of 2026-12-23): the words each of those languages' screens writes, in the forms its language gives them («projektben»,
    /// «Einstellungen»): a message about Clipper says what its screen says. A word the Spanish or the English screen also writes counts only when it is on
    /// Spanish's or English's own list too, so it counts for both sides («biblioteca», «categoria», «project») or for neither.</summary>
    static readonly Lazy<IReadOnlyDictionary<string, HashSet<string>>> Screens = new(() =>
    {
        var names = Infrastructure.Guide.ScreenNames.Current;
        var common = names.Vocabulary(Languages.Spanish).Concat(names.Vocabulary(Languages.English)).ToHashSet(StringComparer.Ordinal);
        // Without its marks a Vietnamese word is often an English or Spanish one («thẻ» is «the», «cần» «can»): Vietnamese goes by its letters and its list.
        return Others.Keys.ToDictionary(code => code, code => (code == "pt" ? names.Vocabulary("pt-BR").Concat(names.Vocabulary("pt-PT")) : code == "vi" ? [] : names.Vocabulary(code))
            .Where(w => w.Length > 1 && !w.Any(char.IsDigit) && (!common.Contains(w) || Spanish.Contains(w) || English.Contains(w))).ToHashSet(StringComparer.Ordinal));
    });

    /// <summary>Letters only a few of the languages write, three points each: «ł» is Polish, «ř» Czech, «ő» Hungarian, «ã» Portuguese. I4: each group names
    /// every one of the 30 that writes it, Vietnamese among them («â», «ô», «ã», «ý»).</summary>
    /// <summary>I4 (the measurement of 2026-12-23): a vowel with a tone mark (ạ ả ấ … ỹ, U+1EA0 to U+1EF9), which only Vietnamese writes.</summary>
    static readonly string Tones = string.Concat(Enumerable.Range(0x1EA0, 0x1EF9 - 0x1EA0 + 1).Select(c => (char)c));

    static readonly (string Letters, string[] Languages)[] Letters =
    [
        ("łąężźśćń", ["pl"]), ("řěů", ["cs"]), ("ťďňčšž", ["cs", "sk"]), ("ý", ["cs", "sk", "vi"]), ("ľĺŕ", ["sk"]), ("őű", ["hu"]), ("șțŞŢ", ["ro"]), ("ă", ["ro", "vi"]), (Tones, ["vi"]), ("ğıİ", ["tr"]),
        ("ß", ["de"]), ("è", ["it", "fr", "vi"]), ("ç", ["pt", "fr", "tr"]), ("â", ["pt", "fr", "ro", "vi"]), ("êô", ["pt", "fr", "vi"]),
        ("œëïû", ["fr"]), ("î", ["fr", "ro"]), ("ìò", ["it", "vi"]), ("ãõ", ["pt", "vi"]), ("øæ", ["da", "nb-NO"]), ("å", ["sv", "da", "nb-NO"]), ("ơưđ", ["vi"]),
    ];

    /// <summary>Simplified and traditional forms of common characters: which side a Chinese message has more of.</summary>
    const string Simplified = "这个们说时为来会么对发开关后过还没吗进动现话问题样点头删项声音图书载选择剧语简体";
    const string Traditional = "這個們說時為來會麼對發開關後過還沒嗎進動現話問題樣點頭刪項聲音圖書載選擇劇語簡體";

    // German quotes („…“) are another alternative, so Spanish and English quotes are read as before.
    [GeneratedRegex("[\"«“][^\"»”]*[\"»”]|„[^“”\"]*[“”]")]
    private static partial Regex Quoted();

    /// <summary>The language of a message, a code of the roster, or null when nothing in it tells («ok», a name alone). <paramref name="screen"/>, the
    /// interface's language, decides between two languages a line cannot tell apart (Brazil's or Portugal's Portuguese, Danish or Norwegian, Czech or
    /// Slovak, simplified or traditional Chinese, Russian or Ukrainian).</summary>
    public static string? Of(string message, string? screen = null)
    {
        // What goes in quotes is a name or somebody's words.
        var plain = Quoted().Replace(message, " ");
        if (Script(plain, screen) is { } scripted) return scripted;
        var said = AssistantLanguage.Key(plain).Split(' ');
        var (spanish, english) = (0, 0);
        foreach (var word in said)
            if (Spanish.Contains(word)) spanish++;
            else if (English.Contains(word)) english++;
        // Spanish's own marks count against another language; its accents, which Portuguese, French and others write too, only against English.
        var marks = plain.AsSpan().IndexOfAny("¿¡ñÑ") >= 0 ? 2 : 0;
        var accents = marks == 0 && plain.AsSpan().IndexOfAny("áéíóúÁÉÍÓÚ") >= 0 ? 2 : 0;
        var before = spanish + marks + accents == english ? null : spanish + marks + accents > english ? Languages.Spanish : Languages.English;
        spanish += marks;
        // Another Latin-script language: its words and its letters, only when it says more than Spanish and English.
        var screens = Screens.Value;
        var scores = Others.ToDictionary(p => p.Key, p => said.Count(w => p.Value.Contains(w) || screens[p.Key].Contains(w)));
        foreach (var (letters, languages) in Letters)
            if (plain.AsSpan().IndexOfAny(letters) >= 0)
                foreach (var language in languages) scores[language] += 3;
        var best = scores.Max(p => p.Value);
        // I4: words that tie with Spanish's or English's leave it to the interface's language when it is one of the tied (the audit, §7.1).
        if (best == Math.Max(spanish, english) && best > 0 && Pair(screen) is { } shown && scores.GetValueOrDefault(shown) == best) return screen;
        if (best <= Math.Max(spanish, english)) return before;
        var tied = scores.Where(p => p.Value == best).Select(p => p.Key).ToList();
        // A word that only Spanish's screens write («muestras») is Spanish's too: without its accents, a line that shares the rest with Portuguese was read as Portuguese.
        var names = Infrastructure.Guide.ScreenNames.Current;
        bool Writes(string code, string word) => Others[code].Contains(word) || (code == "pt" ? new[] { "pt-BR", "pt-PT" } : [code]).Any(l => names.Vocabulary(l).Contains(word));
        var own = said.Count(w => w.Length > 1 && !Spanish.Contains(w) && names.Vocabulary(Languages.Spanish).Contains(w) && !names.Vocabulary(Languages.English).Contains(w) && !tied.Any(t => Writes(t, w)));
        // Such a word alone may be a name («odeber zdroj Temporada 3» is Czech).
        return spanish > 0 && spanish + own >= best ? Languages.Spanish : Pick(tied, screen);
    }

    /// <summary>The key of <see cref="Others"/> an interface's language has: «pt» for either Portuguese; null for Spanish, English and a non-Latin script.</summary>
    static string? Pair(string? screen) => screen is "pt-BR" or "pt-PT" ? "pt" : screen is not null && Others.ContainsKey(screen) ? screen : null;

    /// <summary>Of several equally likely languages, the interface's when it is one of them, else the more common one.</summary>
    static string Pick(IReadOnlyList<string> tied, string? screen)
    {
        static string Full(string code) => code == "pt" ? "pt-BR" : code;
        if (tied.Contains("pt") && screen is "pt-BR" or "pt-PT") return screen;
        if (screen is not null && tied.Contains(screen)) return screen;
        foreach (var common in new[] { "pt", "de", "fr", "it", "nl", "pl", "cs", "nb-NO", "sv", "da", "fi", "tr", "hu", "ro", "sk", "vi", "id" })
            if (tied.Contains(common)) return Full(common);
        return Full(tied[0]);
    }

    /// <summary>A message mostly in another script than Latin: its language by the script.</summary>
    static string? Script(string text, string? screen)
    {
        int latin = 0, greek = 0, cyrillic = 0, arabic = 0, devanagari = 0, thai = 0, hangul = 0, kana = 0, han = 0;
        foreach (var c in text)
        {
            if (!char.IsLetter(c)) continue;
            switch (c)
            {
                case <= '\u024F' or >= '\u1E00' and <= '\u1EFF': latin++; break;
                case >= '\u0370' and <= '\u03FF' or >= '\u1F00' and <= '\u1FFF': greek++; break;
                case >= '\u0400' and <= '\u04FF': cyrillic++; break;
                case >= '\u0600' and <= '\u06FF' or >= '\u0750' and <= '\u077F' or >= '\uFB50' and <= '\uFDFF' or >= '\uFE70' and <= '\uFEFF': arabic++; break;
                case >= '\u0900' and <= '\u097F': devanagari++; break;
                case >= '\u0E00' and <= '\u0E7F': thai++; break;
                case >= '\uAC00' and <= '\uD7AF' or >= '\u1100' and <= '\u11FF' or >= '\u3130' and <= '\u318F': hangul++; break;
                case >= '\u3040' and <= '\u30FF': kana++; break;
                case >= '\u3400' and <= '\u4DBF' or >= '\u4E00' and <= '\u9FFF': han++; break;
            }
        }
        var other = greek + cyrillic + arabic + devanagari + thai + hangul + kana + han;
        // I4 (the measurement of 2026-12-23): names in Latin letters («Greef Karga», «Game communication») can outnumber a short message's own letters. A Han,
        // kana or Hangul character is a syllable, three Latin letters or so; one alone among Latin words is a quoted word, not the message's language.
        var weighed = other + 2 * (hangul + kana + han);
        if (other == 0 || other < 2 && latin > 0 || weighed * 8 < latin) return null;
        if (kana > 0 && kana + han >= other / 2) return "ja";
        var most = new[] { ("el", greek), ("cyr", cyrillic), ("ar", arabic), ("hi", devanagari), ("th", thai), ("ko", hangul), ("zh", han) }.MaxBy(p => p.Item2);
        if (most.Item1 == "cyr")
            return text.AsSpan().IndexOfAny("іїєґІЇЄҐ") >= 0 ? "uk" : text.AsSpan().IndexOfAny("ыэъЫЭЪё") >= 0 ? "ru" : screen is "uk" ? "uk" : "ru";
        if (most.Item1 != "zh") return most.Item1;
        var (simplified, traditional) = (text.Count(Simplified.Contains), text.Count(Traditional.Contains));
        return simplified > traditional ? "zh-Hans" : traditional > simplified ? "zh-Hant" : screen is "zh-Hant" ? "zh-Hant" : "zh-Hans";
    }

    // Each language by its name, as Key leaves it: English, Spanish and its own (Latin-script forms), the codes it stands for.
    static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>
    {
        ["espanol"] = "es", ["castellano"] = "es", ["spanish"] = "es", ["ingles"] = "en", ["english"] = "en",
        ["frances"] = "fr", ["french"] = "fr", ["francais"] = "fr", ["aleman"] = "de", ["german"] = "de", ["deutsch"] = "de",
        ["italiano"] = "it", ["italian"] = "it", ["portugues"] = "pt", ["portuguese"] = "pt", ["neerlandes"] = "nl", ["holandes"] = "nl", ["dutch"] = "nl",
        ["nederlands"] = "nl", ["polaco"] = "pl", ["polish"] = "pl", ["polski"] = "pl", ["checo"] = "cs", ["czech"] = "cs", ["cestina"] = "cs",
        ["eslovaco"] = "sk", ["slovak"] = "sk", ["slovencina"] = "sk", ["hungaro"] = "hu", ["hungarian"] = "hu", ["magyar"] = "hu", ["rumano"] = "ro",
        ["romanian"] = "ro", ["romana"] = "ro", ["sueco"] = "sv", ["swedish"] = "sv", ["svenska"] = "sv", ["danes"] = "da", ["danish"] = "da", ["dansk"] = "da",
        ["noruego"] = "nb-NO", ["norwegian"] = "nb-NO", ["norsk"] = "nb-NO", ["fines"] = "fi", ["finlandes"] = "fi", ["finnish"] = "fi", ["suomi"] = "fi",
        ["griego"] = "el", ["greek"] = "el", ["ucraniano"] = "uk", ["ukrainian"] = "uk", ["japones"] = "ja", ["japanese"] = "ja", ["coreano"] = "ko",
        ["korean"] = "ko", ["chino"] = "zh-Hans", ["chinese"] = "zh-Hans", ["hindi"] = "hi", ["tailandes"] = "th", ["thai"] = "th", ["vietnamita"] = "vi",
        ["vietnamese"] = "vi", ["indonesio"] = "id", ["indonesian"] = "id", ["turco"] = "tr", ["turkish"] = "tr", ["turkce"] = "tr", ["arabe"] = "ar",
        ["arabic"] = "ar", ["ruso"] = "ru", ["russian"] = "ru",
    };

    static readonly string Named = "(?<named>" + string.Join('|', Names.Keys.OrderByDescending(k => k.Length)) + ")";
    const string Between = "(?:me|nos|conmigo|to|with|us|always|siempre|solo|only|just|back|please|por|favor|mejor|todo|en|in|now|ahora|puedes|podrias|auf|bitte|mit|mir|immer|nur|jetzt|du)";

    static readonly Regex Spoken = new(@"\b(?:(?<other>habla|hablar|speak|talk|respond)|hablas|hablame|hablarme|hablemos|responde|respondes|respondeme|responder|responderme|contesta|contestas|contestame|contestar|contestarme|dime|answer|reply|sprich|sprichst|antworte|antwortest|reponds|repondez|parlez|rispondi|responda|antwoord)(?: " + Between + ")* " + Named + @"\b", RegexOptions.CultureInvariant);

    static readonly Regex Alone = new("^(?:(?:en|in|but|pero|auf|kannst|" + Between + ") )*" + Named + "(?: (?:please|por|favor|mejor|ahora|now|siempre|always|bitte|jetzt))*$", RegexOptions.CultureInvariant);

    static readonly HashSet<string> Around = Words("""
        me puedes podrias can could you would i d like prefer prefiero quiero que want hola hi hey hello ok vale tu y and por favor please do se te ahora now mejor
        a partir de from on gracias thanks oye perdona sorry no lo entiendo en in kannst du bitte danke hallo ich mochte
        """);

    /// <summary>The language a message asks to be answered in («¿me hablas en español?», «in English, please», «auf Deutsch, bitte»), a code of the roster, or
    /// null. <paramref name="only"/>: it asks for nothing else, so Clipper answers it by itself.</summary>
    public static string? Asked(string message, out bool only, string? screen = null)
    {
        var said = AssistantLanguage.Key(message);
        var match = Spoken.Match(said) is { Success: true } spoken ? spoken : Alone.Match(said);
        only = false;
        if (!match.Success)
        {
            // I2: a request written in another language, by that language's own words; Spanish and English messages never reach here with one.
            foreach (var words in AssistantLanguages.All)
                if (AssistantLanguages.Asked(words, said, out only) is { } other)
                    return other is "pt-BR" or "pt-PT" && screen is "pt-BR" or "pt-PT" ? screen : other is "zh-Hans" && screen is "zh-Hant" ? "zh-Hant" : other;
            return null;
        }
        // «habla en español» asks it of the assistant; «¿Mando habla en inglés?» asks about somebody.
        if (match.Groups["other"].Success && !said[..match.Index].Split(' ', StringSplitOptions.RemoveEmptyEntries).All(Around.Contains)) return null;
        // I2: the words around a request in the message's own language count too («per favore»).
        var own = AssistantLanguages.Of(Of(message, screen));
        only = said.Remove(match.Index, match.Length).Split(' ', StringSplitOptions.RemoveEmptyEntries).All(w => Around.Contains(w) || own?.Around.Contains(w) == true);
        var code = Names[match.Groups["named"].Value];
        return code == "pt" ? screen is "pt-PT" ? "pt-PT" : "pt-BR" : code == "zh-Hans" && screen is "zh-Hant" ? "zh-Hant" : code;
    }

    /// <summary>How the second request, a look and a wiki's request name the answer's language: Spanish and English as M7.1 measured them, another one by
    /// its English name, its own name and the register Overlay's website uses in it («GERMAN (Deutsch, informal «du»)»).</summary>
    public static string AnswerIn(string language)
    {
        if (language == Languages.Spanish) return "SPANISH (español, de tú)";
        if (language == Languages.English || Languages.Find(language) is not { } known) return "ENGLISH";
        var register = Registers.GetValueOrDefault(language) ?? AssistantLanguages.Of(language)?.Register;
        return $"{known.EnglishName.ToUpperInvariant()} ({known.NativeName}{(register is null ? "" : ", " + register)})";
    }

    /// <summary>The register of Overlay's website in each language, as the catalogs' glossary writes it (tools/localization/glossary.json); a language gets
    /// its own with its catalog (I2).</summary>
    static readonly IReadOnlyDictionary<string, string> Registers = new Dictionary<string, string>
    {
        ["de"] = "informal «du»", ["fr"] = "formal «vous»",
    };

    /// <summary>The language a question is answered in with the active model (D296). Spanish and English always. Another one, the one it is written in or the one asked for
    /// in the chat (<paramref name="asked"/>): with the recommended model when Clipper ships its catalog, or when asked for even without it; with an imported model when it
    /// is asked for or is the language chosen for Clipper (<paramref name="screen"/>); with Qwen 3.5 4B never. English otherwise, with a line that says so.</summary>
    public static string Answerable(string language, AssistantSpeech speech, string? screen = null, bool asked = false) =>
        language is Languages.Spanish or Languages.English
        || speech != AssistantSpeech.Two && (asked && Languages.Find(language) is not null || Languages.IsSupported(language) && (speech == AssistantSpeech.Every || language == screen))
            ? language : Languages.English;
}
