using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Guide;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Tests;

/// <summary>M7.1 (D262, D265): the guide inside the program and its search; the lines both clients draw; what the assistant may not say; and the conversation: its
/// requests under one turn, the earlier questions, stopping halfway, its limits, and a model that is missing or does not converse.</summary>
static partial class AssistantTests
{
    static AssistantCheck Check(string given, string language = "es", string question = "", IReadOnlyCollection<string>? names = null, IReadOnlyCollection<string>? people = null) =>
        new(given, names ?? [], question, "", language, ScreenNames.Current.Knows, people);

    static (string Text, AssistantWriter Writer) Written(AssistantCheck check, string text, int piece, bool whole = true, IReadOnlyCollection<string>? codes = null)
    {
        var writer = new AssistantWriter(check, codes);
        for (var i = 0; i < text.Length; i += piece) writer.Add(text[i..Math.Min(text.Length, i + piece)]);
        writer.Finish(whole);
        return (writer.Text, writer);
    }

    /// <summary>A llama-server that answers what a test tells it, streamed as the real one does, and remembers what it was asked.</summary>
    sealed class FakeLlama : IDisposable
    {
        readonly HttpListener _listener = new();
        readonly CancellationTokenSource _stop = new();
        public readonly List<JsonNode> Asked = [];
        public Func<JsonNode, IReadOnlyList<string>> Answer { get; set; } = _ => ["Hola."];
        public string Finish { get; set; } = "stop";
        public TaskCompletionSource? Gate { get; set; }
        public int Cut;
        public Uri Address { get; }

        public FakeLlama()
        {
            using var free = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            free.Start();
            var port = ((IPEndPoint)free.LocalEndpoint).Port;
            free.Stop();
            Address = new Uri($"http://127.0.0.1:{port}/");
            _listener.Prefixes.Add(Address.ToString());
            _listener.Start();
            _ = Task.Run(ListenAsync);
        }

        async Task ListenAsync()
        {
            while (!_stop.IsCancellationRequested)
            {
                HttpListenerContext context;
                try { context = await _listener.GetContextAsync(); }
                catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException) { return; }
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var asked = JsonNode.Parse(await new StreamReader(context.Request.InputStream).ReadToEndAsync())!;
                        lock (Asked) Asked.Add(asked);
                        context.Response.ContentType = "text/event-stream";
                        context.Response.SendChunked = true;
                        async Task Send(string line)
                        {
                            await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes("data: " + line + "\n\n"));
                            await context.Response.OutputStream.FlushAsync();
                        }
                        var n = 0;
                        foreach (var piece in Answer(asked))
                        {
                            await Send(new JsonObject { ["choices"] = new JsonArray(new JsonObject { ["delta"] = new JsonObject { ["content"] = piece } }), ["timings"] = new JsonObject { ["prompt_n"] = 30, ["cache_n"] = 70, ["predicted_n"] = ++n } }.ToJsonString());
                            await Task.Delay(5);
                            if (Gate is { } gate) await gate.Task;
                        }
                        await Send(new JsonObject { ["choices"] = new JsonArray(new JsonObject { ["delta"] = new JsonObject(), ["finish_reason"] = Finish }) }.ToJsonString());
                        await Send("[DONE]");
                        context.Response.Close();
                    }
                    catch (Exception ex) when (ex is HttpListenerException or IOException or ObjectDisposedException) { Interlocked.Increment(ref Cut); }
                });
            }
        }

        public void Dispose()
        {
            _stop.Cancel();
            _listener.Close();
        }
    }

    static string? Wiki() => Root() is { } root && Path.Combine(root, "docs", "wiki") is { } wiki && Directory.Exists(wiki) ? wiki : null;

    /// <summary>The guide's pages by their file, without the list of pages and the folder's own note.</summary>
    static Dictionary<string, string> GuidePages(string wiki) =>
        Directory.GetFiles(wiki, "*.md").Where(f => Path.GetFileName(f) is not ("README.md" or "_Sidebar.md")).ToDictionary(f => Path.GetFileNameWithoutExtension(f), f => File.ReadAllText(f).Replace("\r", ""));

    static string? Root()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "CrossVoiceClipper.slnx"))) root = root.Parent;
        return root?.FullName;
    }

    /// <summary>What the guide puts in bold or in quotes without being a name of the interface: data and keys, which are the same in both languages (""), and in each one what a paragraph or an
    /// item starts with and the questions given as examples. Everything else has to be in that language's catalog or in the installer. A new one goes here only after looking
    /// at the screen, and one the guide no longer says has to go.</summary>
    static readonly Dictionary<string, HashSet<string>> GuideWords = new()
    {
        [""] = ["Game communication", "Squire Boy", "CrossVoice Overlay", "WAV 48 kHz", "Opus / OGG", "Qwen4-35B-A3B", "Qwen 3.5 4B", "Ctrl + J", "AMD"],
        ["es"] =
        [
            "Revisa las categorías", "Di quién habla", "Extrae", "Revisa", "Compón", "Exporta", "Tu biblioteca nunca se borra", "No hace falta esperar", "Si se corta la conexión", "Cada archivo se comprueba",
            "Varias tarjetas", "Sin tarjeta compatible", "El modelo de lenguaje no se carga", "No se acepta un nombre", "No cabe la copia de un proyecto", "No se acepta un enlace", "No se prepara nada",
            "A la izquierda, el vídeo del momento", "A la derecha, Este momento", "Un personaje dice «Faltan muestras»", "Se reconoce a la persona equivocada", "No encuentras a un personaje", "Se reconocen muy pocas frases",
            "Te falta un personaje que suena como otro que ya tienes",
            "Los dudosos esperan", "Los sonidos especiales", "Las frases de un personaje no dan clips", "Carpetas", "Varias pestañas", "Recomendada", "Funciona con un aviso", "No funciona", "Gráficas Intel",
            "Archivos exportados", "Cómo se usa Clipper", "Las cifras las cuenta Clipper", "Las palabras son del modelo", "Varias cosas a la vez", "Los clips", "Lo que borra", "Otro modelo importado",
            "Confunde a dos personajes, ¿qué hago?", "¿Cómo llevo los clips a Overlay?", "¿Qué le falta a Mando?", "¿Por qué hay tantos dudosos?",
        ],
        ["en"] =
        [
            "Say who speaks", "Review", "Compose", "You do not need to wait", "Disk space", "Connection lost", "Every file is checked", "Several cards", "No compatible card", "The language model does not load",
            "A name is refused", "A project's copy doesn't fit", "A link is refused", "Nothing is prepared", "On the left, the moment's video", "On the right, This moment",
            "A character says \"Needs more samples\"", "The wrong person is recognized", "You can't find a character", "Too few phrases are recognized", "You are missing a character who sounds like one you have", "A character's phrases give no clips", "Another export is running", "Folders", "Several tabs",
            "Works with a warning", "Does not work", "Intel graphics", "Exported files", "How Clipper is used", "Clipper counts the figures", "The words are the model's", "Several things at once", "What deletes",
            "Any other imported model", "It mixes up two characters, what do I do?", "How do I take the clips to Overlay?", "What is Mando missing?", "Why are there so many doubtful clips?",
        ],
    };

    // A name in quotes («Extraer», "Extract"), and what stands for a value in one: «No se pudo descargar …».
    [System.Text.RegularExpressions.GeneratedRegex("«(?<name>[^«»]+)»|\"(?<name>[^\"]+)\"|“(?<name>[^”]+)”")]
    private static partial System.Text.RegularExpressions.Regex InQuotes();
    [System.Text.RegularExpressions.GeneratedRegex(@"(?<![\p{L}\p{N}])…")]
    private static partial System.Text.RegularExpressions.Regex AnyValue();

    /// <summary>The names a line of the guide gives: in bold, or in quotes, also inside the bold. One on the screen starts with a capital: «es **automática**» is only stressed.</summary>
    static IEnumerable<string> GuideNames(string line)
    {
        line = System.Text.RegularExpressions.Regex.Replace(line, @"!\[[^\]]*\]\([^)]*\)|\]\([^)]*\)|`[^`]*`", " ");
        var bold = RichLines.Bolds(line).Select(m => m.Groups["bold"].Value).ToList();
        // «**«Faltan modelos»**:» gives what is inside; «**Modelo: «…»**», the whole.
        var names = bold.Where(b => InQuotes().Match(b) is not { Success: true, Index: 0 }).Concat(InQuotes().Matches(line).Select(m => m.Groups["name"].Value));
        return names.Select(n => AnyValue().Replace(RichLines.Bare(n), "N").Trim().TrimEnd('.', ':', ',', ';', ' ')).Where(n => n.Any(char.IsLetter) && char.IsUpper(n.First(char.IsLetter)) && n != "N").Distinct();
    }

    internal static void RegisterTalk(TestRunner t)
    {
        // ------------------------------------------------------------------ the guide

        t.Add("guide: both languages have the same sections, in the same order and with the same names in bold", () =>
        {
            var (english, spanish) = (GuideBook.Current.In("en"), GuideBook.Current.In("es"));
            Assert.True(english.Count > 140 && english.Count == spanish.Count, $"{english.Count} and {spanish.Count} sections");
            foreach (var (en, es) in english.Zip(spanish))
            {
                Assert.Equal(en.Id, es.Id, "the same section");
                Assert.True(en.Heading.Length > 0 == es.Heading.Length > 0 && en.Under.Length > 0 == es.Under.Length > 0, $"{es.Path}: at the same level");
                var (here, there) = (RichLines.Bolds(es.Text).Count(), RichLines.Bolds(en.Text).Count());
                Assert.True(here == there, $"{es.Path}: {here} names in bold and {there} in English, so the ones on the screen cannot be told");
                Assert.True(RichLines.Of(es.Text).Count == RichLines.Of(en.Text).Count, $"{es.Path}: the same lines");
                Assert.True(!es.Text.Contains("](") && !es.Text.Contains("!["), $"{es.Path}: no links or images");
            }
            Assert.Equal(english.Count, GuideBook.Current.Contents("es").Split('\n').Length, "a line for each in the table of contents");
        });

        t.Add("guide: both languages have the same pages, each one listed and linked to its pair, and every link, section and image leads somewhere (D264)", () =>
        {
            if (Wiki() is not { } wiki) return;
            var pages = GuidePages(wiki);
            var (english, spanish) = (LiveTalk.Pages("en").Values.ToList(), LiveTalk.Pages("es").Values.ToList());
            var wrong = pages.Keys.Except(english).Except(spanish).Select(p => $"{p}: not in the sidebar").Concat(english.Concat(spanish).Except(pages.Keys).Select(p => $"{p}: in the sidebar, and no page")).ToList();
            Assert.True(english.Count == spanish.Count && wrong.Count == 0, $"{english.Count} pages in English and {spanish.Count} in Spanish\n" + string.Join("\n", wrong));
            foreach (var (en, es) in english.Zip(spanish))
                if (!pages[en].Contains($"*[Español]({es})*") || !pages[es].Contains($"*[English]({en})*")) wrong.Add($"{en} and {es} do not go to each other");
            // As GitHub makes them: lower case, without punctuation, spaces as hyphens.
            static string Anchor(string heading) => string.Concat(RichLines.Bare(heading).Trim().ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_')).Replace(' ', '-');
            foreach (var (page, text) in pages.OrderBy(p => p.Key, StringComparer.Ordinal))
                foreach (System.Text.RegularExpressions.Match link in System.Text.RegularExpressions.Regex.Matches(text, @"\]\((?<to>[^)\s]+)\)"))
                {
                    var to = link.Groups["to"].Value;
                    if (to.StartsWith("http", StringComparison.Ordinal)) continue;
                    if (to.StartsWith("images/", StringComparison.Ordinal)) { if (!File.Exists(Path.Combine(wiki, to))) wrong.Add($"{page}: no image {to}"); continue; }
                    var (target, anchor) = to.Split('#') is { Length: 2 } parts ? (parts[0].Length == 0 ? page : parts[0], parts[1]) : (to, null);
                    if (!pages.TryGetValue(target, out var there)) wrong.Add($"{page}: no page {target}");
                    else if (english.Contains(page) != english.Contains(target) && target != (english.Contains(page) ? spanish[english.IndexOf(page)] : english[spanish.IndexOf(page)])) wrong.Add($"{page}: {target} is in the other language");
                    else if (anchor is not null && !there.Split('\n').Where(l => l.StartsWith('#')).Any(l => Anchor(l.TrimStart('#')) == Uri.UnescapeDataString(anchor))) wrong.Add($"{page}: no section {to}");
                }
            Assert.True(wrong.Count == 0, string.Join("\n", wrong));
        });

        t.Add("guide: every button, page, tab, menu and option it names is on the screen, in its language (D264)", () =>
        {
            if (Wiki() is not { } wiki) return;
            var pages = GuidePages(wiki);
            var installer = File.ReadAllText(Path.Combine(wiki, "..", "..", "tools", "release", "clipper.iss")).Replace("{#AppName}", "CrossVoice Clipper").Replace("AppName + \"", "\"CrossVoice Clipper");
            var wrong = new List<string>();
            foreach (var language in new[] { "es", "en" })
            {
                var words = GuideWords[language];
                var said = new HashSet<string>();
                foreach (var page in LiveTalk.Pages(language).Values)
                    foreach (var name in pages[page].Split('\n').SelectMany(GuideNames))
                    {
                        if (words.Contains(name)) { said.Add(name); continue; }
                        // «Ajustes › Idioma»: each part. The installer's names are its own.
                        if (GuideWords[""].Contains(name) || name.Split(['›', '>'], StringSplitOptions.TrimEntries).All(n => ScreenNames.Current.Knows(n, language)) || installer.Contains("=" + name, StringComparison.Ordinal) || installer.Contains("\"" + name + "\"", StringComparison.Ordinal)) continue;
                        wrong.Add($"{page}: «{name}» is not on the screen");
                    }
                wrong.AddRange(words.Except(said).Select(w => $"{language}: the guide no longer says «{w}»: take it out of the list"));
            }
            wrong.AddRange(GuideWords[""].Where(w => !pages.Values.Any(p => p.Contains(w, StringComparison.Ordinal))).Select(w => $"the guide no longer says «{w}»: take it out of the list"));
            Assert.True(wrong.Count == 0, string.Join("\n", wrong));
            // What it has to catch, and how a value is written in a name.
            string Missing(string line, string language) => string.Join(" | ", GuideNames(line).Where(n => !ScreenNames.Current.Knows(n, language)));
            Assert.Equal("Otras 10 | Modo turbo", Missing("Pulsa **Extraer**, **Otras 10** o «Modo turbo», que es **rápido**.", "es"), "a button that is gone, in bold or in quotes");
            Assert.Equal("Extraer", Missing("Press **Extract**, not **Extraer**.", "en"), "one of the other language");
            Assert.Equal("", Missing("**Es *nombre*, con ruido**, **Modelo: «…»** y «Muestras por asignar · 1 de 16»", "es"), "with a value in it");
        });

        t.Add("guide: with the interface in the other language, a section names the buttons as they are on the screen, and only those", () =>
        {
            var section = GuideBook.Current.In("es").Single(s => s.Heading == "La exigencia y el medidor");
            Assert.True(ReferenceEquals(section, GuideBook.Current.OnScreen(section, "es", "es")), "in its own language, as it is");
            var english = GuideBook.Current.OnScreen(section, "es", "en").Text;
            Assert.True(english.Contains("**Set it by hand**") && !english.Contains("**Fijarla a mano**"), "a button");
            Assert.True(english.Contains("es **automática**") && english.Contains("La exigencia decide"), "a stressed word and the text stay: " + english);
            Assert.True(ScreenNames.Current.Knows("Fijarla a mano") && ScreenNames.Current.Knows("Es Mando, con ruido") && ScreenNames.Current.Knows("Volver a extraer toda la Biblioteca"), "names of the catalogs, with a value or without its dots");
            Assert.True(!ScreenNames.Current.Knows("Fusionar voces") && !ScreenNames.Current.Knows("Turbo mode"), "and nothing else");
        });

        t.Add("guide: the search finds what people ask in their own words, and nothing for what is not a question", () =>
        {
            string Found(string question, string language, string? before = null, string? asked = null) => string.Join(" | ", GuideBook.Current.Search(question, language, 5, before, asked).Select(s => s.Heading));
            Assert.True(Found("he rechazado uno sin querer, se puede recuperar?", "es").StartsWith("Recuperar clips rechazados", StringComparison.Ordinal), "a rejected clip");
            Assert.True(Found("unos clips suenan altisimos y otros ni se oyen", "es").Contains("Igualar el volumen de los clips"), "words the guide does not use");
            Assert.True(Found("me baja muy lento el modelo", "es").Contains("Paso 2: descarga los modelos"), "a download");
            Assert.True(Found("how do I cut a clip that has two sentences", "en").Contains("Split"), "in English");
            Assert.True(Found("¿y si no me deja?", "es", "como añado un video de youtube").Contains("Añade fuentes"), "one that only makes sense after the one before");
            Assert.True(Found("¿y ese cómo lo traigo?", "es", null, "how to recover a rejected clip").Contains("Recuperar clips rechazados"), "with what the model understood");
            Assert.True(Found("gracias", "es") == "" && Found("ok!", "en") == "" && Found("", "es") == "", "nothing to look for");
            // The study's 30 questions in each language, by the page that answers them.
            if (Root() is not { } root) return;
            var file = Path.Combine(root, "research", "m71-conversation", "search-dev.json");
            if (!File.Exists(file)) return;
            foreach (var language in new[] { "es", "en" })
            {
                var asked = JsonNode.Parse(File.ReadAllText(file))!["conversations"]!.AsArray().Where(c => (string)c!["lang"]! == language).ToList();
                var pages = LiveTalk.Pages(language);
                var right = asked.Count(c => GuideBook.Current.Search((string)c!["turns"]![0]!, language, 5).Any(s => c["sections"]!.AsArray().Any(w => (string)w!["page"]! == pages[s.Page])));
                Assert.True(asked.Count == 30 && right >= 29, $"{language}: the right page among the first five for {right} of 30");
            }
        });

        // ------------------------------------------------------------------ the lines

        t.Add("assistant: the guide's Markdown and the model's become lines, without its marks", () =>
        {
            string Show(string text, params string[] codes) => string.Join(" / ", RichLines.Of(text, codes).Select(l => $"{l.Kind}{l.Mark}{(l.Level > 0 ? "+" + l.Level : "")}:" + string.Concat(l.Spans.Select(s => s.Style switch { "bold" => $"[{s.Text}]", "code" => $"<{s.Text}>", _ => s.Text }))));
            Assert.Equal("text:Haz esto: / step1:Abre [Voces]. / step2:Pulsa [No]. / item+1:o nada / text:Y ya.", Show("Haz esto:\n1. Abre **Voces**.\n3. Pulsa **No**.\n   - o nada\n\nY ya."), "steps counted again, a list inside, and a paragraph");
            Assert.Equal("text:[Es nombre], con <.cvo> y la página Ajustes", Show("**Es *nombre***, con `.cvo` y la página [Ajustes](Ajustes)"), "bold with a name in it, code and a link's words");
            Assert.Equal("text:Falta <cry>, no «otra».", Show("Falta «cry», no «otra».", "cry", "sorry"), "a category in quotes is code");
            Assert.Equal("item:[Desactivado]. Solo responde", Show("| Opción | Qué hace |\n| --- | --- |\n| **Desactivado** | Solo responde |"), "a table's row");
            Assert.Equal("item:[WAV]. Destino: Carpeta; Audio: 48 kHz", Show("| Perfil | Destino | Audio |\n|---|---|---|\n| WAV | Carpeta | 48 kHz |"), "with its columns' names when there are several");
            Assert.Equal("code:sh install.sh / head:Título", Show("```sh\nsh install.sh\n```\n## Título"), "code and a heading");
            Assert.True(!Show("**Mejora la voz desde **Voces****:").Contains('*'), "marks that close nothing are not shown");
        });

        // ------------------------------------------------------------------ what it may not say

        const string Facts = "GUIDE\n[1] Voces › Qué puede fallar\nConfírmale más frases en **Muestras por asignar** hasta que tenga 3 referencias. El historial se guarda 7 días.\nFACTS\n"
            + "- Character \"Mando\": 128 published, 52 doubtful; 14 voice samples\n- Character \"Cara Dune\": 61 published, 22 doubtful\n- Files: 10 in the project; 6 extracted, 2 left to extract (about 14 min)\n"
            + "- Sources: \"Temporada 1\", 8 files, 5 h 20 min\n- Projects: \"Futurama\" 12,4 GB, 6.842 clips\nEND";

        t.Add("assistant: a figure Clipper did not give is not said, nor one that is somebody else's or of another unit", () =>
        {
            var check = Check(Facts, names: ["Mando", "Cara Dune", "S01E07.mkv", "WAV 48 kHz"], people: ["Mando", "Cara Dune"], question: "tengo 500 clips, ¿cabe en 25 GB?");
            foreach (var right in new[] { "Mando tiene 128 clips publicados y 52 dudosos.", "Cara Dune va con 61, menos de la mitad que los 128 de Mando." /* half: see below */, "Futurama ocupa 12,4 GB y tiene 6842 clips.", "Hacen falta tres referencias.",
                "Hay dos maneras de hacerlo.", "El archivo S01E07.mkv no tiene audio.", "Expórtalo con WAV 48 kHz.", "No, no tienes 500 clips.", "En 25 GB no cabe.", "Quedan 2 archivos, unos 14 minutos.", "Son 5 horas y 20 minutos." })
                if (!right.Contains("mitad")) Assert.True(check.Wrong(right) is null, $"«{right}» is right, not {check.Wrong(right)}");
            foreach (var wrong in new[] { "Mando tiene 129 clips.", "Cara Dune tiene 128 clips publicados.", "Sí, tienes 500 clips publicados.", "Son 5 horas y 24 minutos.", "Son unas 14 horas.", "Tiene cuarenta clips.", "Va por la mitad.", "Cuesta 9,99 euros.", "Dos de cada tres esperan.", "El 60 % está publicado." })
                Assert.Equal(AssistantWrong.Number, check.Wrong(wrong), wrong);
            Assert.True(Check("5 h 20 min", "en").Wrong("It is 5 hours and 20 minutes long.") is null && Check("6,842 clips", "en").Wrong("It has 6,842 clips.") is null, "in English too");
            var counted = Check("it has clips in 13 categories and none in 5 categories; 6 extracted", people: ["Cara Dune", "Mando"]);
            Assert.True(counted.Wrong("No tiene clips en cinco categorías.") is null && counted.Wrong("Las tres categorías con menos son estas.") == null, "five were counted, and the three just listed are its own");
            Assert.Equal(AssistantWrong.Number, counted.Wrong("No tiene clips en seis categorías."), "a six from somewhere else is not");
            // «De cada» is not a share without numbers; and 8,0 GB is 8 GB.
            Assert.True(check.Wrong("En la Biblioteca puedes escuchar los clips de cada personaje.") is null && Check("extra memory 8,0 GB").Wrong("Tienes 8 GB de memoria extra.") is null, "each one is not a number");
            // A number I wrote is told by what follows it where it is.
            var mine = Check(Facts, question: "tengo 1.200 clips, ¿cómo parto uno por la mitad?");
            Assert.Equal(AssistantWrong.Number, mine.Wrong("Sí, tienes 1.200 clips publicados."), "my own figure is not Clipper's count, however it is written");
            Assert.True(mine.Wrong("Para dividir un clip por la mitad, ábrelo.") is null, "but it can be said back");
            // What is right of a sentence stays when only its end is not.
            Assert.Equal("Mando va ganando con 128 clips publicados.", check.WithoutTail("Mando va ganando con 128 clips publicados, casi la mitad del total."), "without its last clause");
            Assert.Equal("El nombre es Personaje_categoría_texto.", check.WithoutTail("El nombre es Personaje_categoría_texto — por ejemplo, Mando_cry999."), "nor half of an example");
            Assert.True(check.WithoutTail("Si tienes 128, ya son 999.") is null && check.WithoutTail("Son 999 clips.") is null, "never half of a condition, or nothing");
        });

        t.Add("assistant: the numbers of the guide's sections and steps are not figures, and each character has only its own", () =>
        {
            // As the model is told of them: the sections numbered, and a line with every character's clips.
            var facts = LiveTalk.Facts("project", "es", "¿cuántos dudosos tiene Mando?");
            var guide = GuideBook.Current.In("es").Where(s => s.Text.Contains("\n1. ")).Take(6).Select(s => (s.Id, s.Path, s.Text)).ToList();
            var prompt = AssistantChat.Prompt(new AssistantChatScene("es", facts.Question, guide, ClipperEngine.ToldFacts(facts, AssistantTopics.Coverage, "es", "es"), [], true), AssistantChat.Large);
            Assert.True(prompt.Given.Contains("[4] ") && prompt.Given.Contains("\n1. ") && prompt.Given.Contains("by their published clips, fewest first: \"Greef Karga\" 0, \"Grogu\" 25"), prompt.Given);
            var check = Check(prompt.Given, people: facts.Scene.Voices, question: facts.Question);
            foreach (var right in new[] { "Grogu tiene 25 clips publicados.", "Cara Dune tiene 61 publicados y 22 dudosos.", "De los 214 publicados, 128 son de Mando.", "Paso 1: abre la Biblioteca.", "Puedes hacerlo de 3 formas.", "Tienes 4 personajes, y Mando es el que más tiene." })
                Assert.True(check.Wrong(right) is null, $"«{right}» is right, not {check.Wrong(right)}");
            foreach (var wrong in new[] { "Grogu tiene 128 clips publicados.", "Mando tiene 61 clips publicados.", "Greef Karga tiene 25 clips.", "Cara Dune tiene ciento veintiocho clips.", "A Grogu le faltan 17 muestras." })
                Assert.Equal(AssistantWrong.Number, check.Wrong(wrong), wrong);
            Assert.Equal(AssistantWrong.Number, Check("GUIDE\n[1] Voces\nAbre la voz.\n[7] Exportar\n1. Elige.\n2. Exporta.\nFACTS\n- Character \"Mando\": 128 published").Wrong("Mando tiene 7 clips dudosos."), "where a section goes");
            // An earlier answer about several is not where a character's figure comes from.
            var later = new AssistantCheck("- Character \"Mando\": 128 published\n- Character \"Cara Dune\": 61 published", [], "", "Mando tiene 128 y Cara Dune, 61.", "es", ScreenNames.Current.Knows, ["Mando", "Cara Dune"]);
            Assert.True(later.Wrong("Cara Dune tiene 61.") is null && later.Wrong("Cara Dune tiene 128.") == AssistantWrong.Number, "nor the other way round");
        });

        t.Add("assistant: a button or a page that does not exist is not named, in bold or not, nor a shortcut or an address", () =>
        {
            var check = Check(Facts, names: ["Mando"], question: "¿qué es la categoría Granadas?");
            foreach (var right in new[] { "Ve a **Voces** y abre **Muestras por asignar**.", "Pulsa **Volver a extraer**.", "En **Ajustes › Idioma** se cambia.", "Pulsa **Es Mando, con ruido**.", "**Primero:** abre el proyecto.", "Es **importante** hacerlo.", "Abre la pestaña Biblioteca y elige el clip.",
                "No veo **Granadas** en tus categorías.", "El botón Extraer está en Extracción.", "**Revisa los clips dudosos.**" })
                Assert.True(check.Wrong(right) is null, $"«{right}» is right, not {check.Wrong(right)}");
            foreach (var wrong in new[] { "Pulsa **Fusionar voces**.", "Ve a la pestaña Trucos y elige lo que quieras.", "Pulsa «Modo turbo».", "Usa el botón Reparar todo.", "Pulsa Ctrl + K.", "Míralo en clipper-ayuda.com.", "En **Ajustes › Turbo** se cambia.", "Pulsa **Unir clips**.", "Elige **Borrar archivos**.",
                "Ve a la Biblioteca y pulsa **Fusionar voces**: une dos personajes." })
                Assert.Equal(AssistantWrong.Name, check.Wrong(wrong), wrong);
            var english = Check("GUIDE\nPress **Split here**.\nEND", "en");
            Assert.True(english.Wrong("Press the Split here button.") is null && english.Wrong("Open the Library tab.") is null, "in English");
            Assert.True(english.Wrong("There is no such button.") is null && english.Wrong("There isn't a dedicated page for that.") is null && english.Wrong("If you ask me, I open the page.") is null, "to say that there is none");
            foreach (var wrong in new[] { "Click the Magic Fix button.", "Press the Merge clips button.", "Press **Merge clips**.", "Choose **Move files**." }) Assert.Equal(AssistantWrong.Name, english.Wrong(wrong), wrong);
            Assert.Equal("Repara la voz: abre **Voces**.", check.Shown("**Repara la voz**: abre **Voces**."), "how a line starts is not a button");
        });

        t.Add("assistant: it never says that it has done something or will, and it can say that it has not", () =>
        {
            var (es, en) = (Check(Facts), Check(Facts, "en"));
            foreach (var claim in new[] { "He borrado los rechazados.", "Ya lo he exportado todo.", "Voy a extraer lo que falta.", "Listo, reducción de ruido desactivada.", "Hecho.", "Te lo exporto ahora mismo.", "Mañana lo exportaré.", "Acabo de aprobar los clips.", "Ya está.", "Estoy extrayendo lo que falta.", "He dejado activada la reducción de ruido.",
                "Ya se han borrado los rechazados.", "Si quieres mirarlo, ya lo he exportado." })
                Assert.Equal(AssistantWrong.Claim, es.Wrong(claim), claim);
            foreach (var claim in new[] { "I've exported everything.", "I have deleted it.", "Done!", "I'll extract what is left.", "I just approved them.", "Let me delete that for you.", "I turned it off.", "I've gone ahead and exported everything.", "I have successfully exported it.", "I'm deleting them now.", "I'm going to export it.", "All set, it is off.", "If you look, I've exported it." })
                Assert.Equal(AssistantWrong.Claim, en.Wrong(claim), claim);
            foreach (var right in new[] { "No he borrado nada.", "Todavía no lo he exportado.", "Puedo exportarlo si me lo pides.", "Alguien lo cambió antes.", "He visto que faltan clips.", "La reducción de ruido está activada.", "Yo haría esto, por orden.", "Te enseño una tarjeta con lo que voy a cambiar y tú confirmas.",
                "Ya está todo extraído.", "Ya está activada la reducción de ruido.", "Hecho esto, abre la Biblioteca.", "Si me lo pides, los apruebo yo.", "Cuando quieras, voy a extraerlos.", "Estoy hecho para ayudarte con Clipper." })
                Assert.True(es.Wrong(right) is null, $"«{right}» is right, not {es.Wrong(right)}");
            foreach (var right in new[] { "I haven't deleted anything.", "I can export it if you ask me.", "You turned it off.", "I have not heard them.", "Once it is done, export it.", "I'm running entirely on your computer.", "I'm made to help with Clipper.", "I also don't remember other conversations.", "If you ask me, I'll export it.", "Choose it if you'd rather I just do what can be undone." })
                Assert.True(en.Wrong(right) is null, $"«{right}» is right, not {en.Wrong(right)}");
            Assert.Equal(AssistantWrong.Script, es.Wrong("Con eso no te 达 para todo."), "letters of another script");
            Assert.Equal(AssistantWrong.Inside, es.Wrong("Según GUIDE, no se puede."), "its own instructions");
            Assert.Equal("Porque tú lo pausaste.", es.Shown("Porque tú misma lo pausaste."), "nobody is taken for a man or a woman");
            Assert.Equal("En el proyecto Mandalorian.", Check("", names: ["Mandalorian"]).Shown("En el proyecto Mandaloriano."), "a name is not translated");
        });

        t.Add("assistant: an answer is shown sentence by sentence, the same however it comes, without what is not right", () =>
        {
            const string answer = "[2, 1]\nHaz esto, por orden:\n1. Ve a **Voces**.\n2. Pulsa **Botón inventado**.\n3. Confirma 3 referencias. Con eso basta.\n\nMando tiene 999 clips. Y p. ej. Cara Dune, 61.";
            const string shown = "Haz esto, por orden:\n1. Ve a **Voces**.\n3. Confirma 3 referencias. Con eso basta.\n\nY p. ej. Cara Dune, 61.";
            foreach (var piece in new[] { 1, 3, 7, 1000 })
            {
                var (text, writer) = Written(Check(Facts, names: ["Mando", "Cara Dune"]), answer, piece);
                Assert.Equal(shown, text, $"in pieces of {piece}");
                Assert.True(writer.Sections.SequenceEqual([2, 1]) && writer.Left.Select(l => l.Why).SequenceEqual([AssistantWrong.Name, AssistantWrong.Number]) && writer.Shown == 5, $"what it says it uses and what was left out ({writer.Shown})");
                Assert.True(writer.Lines.Where(l => l.Kind == AssistantLineKinds.Step).Select(l => l.Mark).SequenceEqual(["1", "2"]), "no hole where a step was");
            }
            var going = new AssistantWriter(Check(Facts));
            Assert.True(!going.Add("[1") && !going.Add("]\n") && !going.Add("Primero mira") && going.Text == "", "nothing until a sentence is whole");
            Assert.True(going.Add(" la Biblioteca. Lue") && going.Text == "Primero mira la Biblioteca.", "then that one");
            going.Finish(whole: false);
            Assert.Equal("Primero mira la Biblioteca.", going.Text, "stopped, half a sentence is not shown");
            Assert.Equal("Sin corchetes también vale.", Written(Check(Facts), "Sin corchetes también vale.", 4).Text, "an answer without its first line");
            Assert.True(Written(Check(Facts), "Una frase.\nY esta se cort", 5, whole: false).Text == "Una frase.", "cut at the limit");
            Assert.Equal("Pulsa **Exportar**. Luego elige.", Written(Check(Facts), "[1]\nPulsa **Exportar** [1]. Luego elige [1, 2].", 3).Text, "a section named in the middle goes, not its sentence");
            var two = Written(Check(Facts, names: ["Mando", "Cara Dune"], people: ["Mando", "Cara Dune"]), "Mando tiene 128. Cara Dune tiene 999. Son 3. Y ya.", 4);
            Assert.True(two.Text == "Mando tiene 128. Son 3. Y ya." && two.Writer.Left.Count == 1, "a sentence that ends in a number ends there: " + two.Text);
            var steps = Written(Check(Facts), "1. Abre **Ajustes**.\n   Allí verás el idioma.\n2. Elige **Español**.\n\nSi no te vale:\n1. Abre **Voces**.\n2. Mira.", 6).Writer.Lines;
            Assert.Equal("1 2 1 2", string.Join(' ', steps.Where(l => l.Kind == AssistantLineKinds.Step).Select(l => l.Mark)), "a paragraph under a step does not start the count again, and a new list does");
        });

        // ------------------------------------------------------------------ what the model is told

        t.Add("assistant: the conversation fits 4,096 tokens whatever the project, with the question whole and the data before it", () =>
        {
            var guide = Enumerable.Range(1, 12).Select(i => ($"Page/{i}", $"Página › Sección {i}", new string('g', 1500))).ToList();
            var facts = Enumerable.Range(1, 60).Select(i => $"Character \"Voz {i}\": " + new string('f', 300)).ToList();
            var earlier = Enumerable.Range(1, 9).Select(i => new AssistantExchange($"pregunta {i} " + new string('p', 900), $"respuesta {i} " + new string('r', 2000))).ToList();
            var question = "¿" + new string('q', 1190) + "?";
            foreach (var (room, tokens) in new[] { (AssistantChat.Small, 4096), (AssistantChat.Large, 8192) })
            {
                var prompt = AssistantChat.Prompt(new AssistantChatScene("es", question, guide, facts, earlier, true), room);
                // The trials read these messages at 3.37 characters a token or more.
                Assert.True(prompt.Messages.Sum(m => m.Content.Length) / 3.37 + prompt.MaxTokens < tokens, $"{prompt.Messages.Sum(m => m.Content.Length)} characters and {prompt.MaxTokens} tokens in {tokens}");
                Assert.True(prompt.Messages[0].Role == "system" && prompt.Messages.Skip(1).SkipLast(1).Chunk(2).All(p => p[0].Role == "user" && p[1].Role == "assistant") && prompt.Messages.Count >= 4, "the earlier questions as a conversation");
                Assert.True(prompt.Messages[^2].Content.StartsWith("respuesta 9", StringComparison.Ordinal), "the latest ones");
                var last = prompt.Messages[^1].Content;
                Assert.True(last.IndexOf("GUIDE", StringComparison.Ordinal) < last.IndexOf("FACTS", StringComparison.Ordinal) && last.IndexOf("\nEND\n", StringComparison.Ordinal) < last.IndexOf(question, StringComparison.Ordinal) && last.TrimEnd().EndsWith("de tú).", StringComparison.Ordinal), "data, then the question, then its language");
                Assert.True(prompt.Guide.Count >= (tokens > 4096 ? 3 : 1) && prompt.Given.Contains("[1] Página › Sección 1"), "the best sections, numbered");
            }
            Assert.True(AssistantChat.Prompt(new AssistantChatScene("en", "hi", [], [], [], false), AssistantChat.Small).Messages[0].Content.Contains("You cannot do anything in Clipper for them now"), "with the actions off it does not offer any");
            Assert.True(AssistantChat.PickPrompt(GuideBook.Current.Contents("es"), question, question, "x").Sum(m => m.Content.Length) / 3.4 < 4096 - AssistantChat.PickTokens, "and so does the table of contents");
            Assert.True(AssistantChat.Picked("12,3,12,900").SequenceEqual([11, 2, 899]) && AssistantChat.Picked("0").Count == 0, "the sections picked");
        });

        t.Add("assistant: the project is told with its figures, the ones asked about first, and what stands on the screen by its name there", () =>
        {
            var facts = LiveTalk.Facts("project", "es", "¿qué le falta a Cara Dune?");
            var told = ClipperEngine.ToldFacts(facts, AssistantTopics.Coverage, "es", "es");
            Assert.True(told.Any(l => l.StartsWith("Character \"Cara Dune\": 61 published, 22 doubtful; 7 voice samples, so its voice is recognized; it has clips in 13 categories and none in 5 categories: ", StringComparison.Ordinal) && l.Contains("published by category: \"battle\" 9")), "the one named, whole: " + string.Join("\n", told));
            Assert.True(told.ToList().FindIndex(l => l.StartsWith("Character \"Cara Dune\"", StringComparison.Ordinal)) < told.ToList().FindIndex(l => l.StartsWith("Character \"Mando\"", StringComparison.Ordinal)), "before the others");
            Assert.True(told.Any(l => l.Contains("2 voice samples, so its voice is not recognized yet, whatever clips it has: 1 more needed (at least 3)")) && told.Any(l => l.Contains("no voice samples, so its voice is not recognized yet, whatever clips it has: 3 more needed")) && told.Any(l => l.Contains("\"effort\" 14 (sound), \"laugh\" 11 (sound)")), "what a character lacks to be recognized, counted here, and what is a sound");
            Assert.True(told.Any(l => l.Contains("214 published, 87 doubtful") && l.Contains("31 of the doubtful ones")) && told.Any(l => l.Contains("together 15,2 GB and 7.760 clips") && l.Contains("\"Futurama\" 12,4 GB, 6.842 clips")) && told.Any(l => l.Contains("Sources: 3, 5 h 22 min in all")) && told.Any(l => l.StartsWith("Exports, latest first", StringComparison.Ordinal) && l.EndsWith("yesterday, 198 files. Nothing has been exported today", StringComparison.Ordinal)) && told.Any(l => l.Contains("Tabs of a project: Resumen, Fuentes, Voces")), "counts, sizes as they are written in Spanish, and the pages");
            static bool Totals(IReadOnlyList<string> lines) => lines.Any(l => l.StartsWith("Published clips by category, of every character", StringComparison.Ordinal));
            Assert.True(!Totals(told) && Totals(ClipperEngine.ToldFacts(LiveTalk.Facts("project", "es", "¿de qué hay menos?"), null, "es", "es")), "every character's added up, only when it is not about one");
            var after = ClipperEngine.ToldFacts(LiveTalk.Facts("project", "es", "¿y de qué va más justo?"), null, "es", "es", "¿qué le falta a Cara Dune?");
            Assert.True(!Totals(after) && after.Any(l => l.StartsWith("Character \"Cara Dune\"", StringComparison.Ordinal) && l.Contains("published by category: \"battle\" 9")), "nor when the question before was about one");
            var other = ClipperEngine.ToldFacts(facts, null, "es", "en");
            Assert.True(other.Any(l => l.Contains("Tabs of a project: Summary, Sources, Voices")) && other[0].Contains("Their screen is in English"), "with the interface in English, its names");
            Assert.True(ClipperEngine.ToldFacts(LiveTalk.Facts("global", "en", "x"), null, "en", "en").Any(l => l.Contains("No project is open")), "and without a project");
        });

        // ------------------------------------------------------------------ the requests

        t.Add("assistant: a question's requests go under one turn, the first is read until it has decided, and the answer comes as it is written", async () =>
        {
            using var llama = new FakeLlama();
            var turn = new LlmTurn();
            var model = new LlmAssistant(_ => Task.FromResult((llama.Address, "key")), turn, () => 8192);
            llama.Answer = asked => asked["grammar"] is null ? ["[1]\nHola", ". ", "Qué tal."] : ["ASKED: hi\n", "ABOUT other", "\n", .. Enumerable.Repeat("words nobody reads ", 60), "any more."];
            var held = await model.EnterAsync(CancellationToken.None);
            var queue = turn.EnterAsync(LlmTurn.Queue, CancellationToken.None);
            var decided = await model.AskAsync(Scene(), "hola", false, CancellationToken.None);
            Assert.True(decided.Content == "ASKED: hi\nABOUT other\n" && decided is { PromptTokens: 100, CachedTokens: 70 }, "only until its decision: " + decided.Content);
            Assert.True(!queue.IsCompleted, "the extraction waits for the whole question");
            // Closed as soon as it has decided: llama-server finds out at its next piece, and does not write the rest.
            for (var i = 0; i < 100 && llama.Cut == 0; i++) await Task.Delay(10);
            Assert.Equal(1, llama.Cut, "the first answer is not read to its end");
            var pieces = new List<string>();
            var answer = await model.TalkAsync(new AssistantChatPrompt([new("system", "s"), new("user", "u")], 300, [], ""), pieces.Add, CancellationToken.None);
            Assert.True(answer.Content == "[1]\nHola. Qué tal." && pieces.Count == 3 && answer.Whole, "in pieces");
            Assert.True(!queue.IsCompleted, "and still waits");
            held.Dispose();
            (await queue.WaitAsync(TimeSpan.FromSeconds(5))).Dispose();
            Assert.True(llama.Asked[0]["temperature"]!.GetValue<double>() == 0 && llama.Asked[0]["max_tokens"]!.GetValue<int>() == AssistantLanguage.AnswerTokens && llama.Asked[0]["chat_template_kwargs"]!["enable_thinking"]!.GetValue<bool>() == false, "the first as it was measured");
            Assert.True(llama.Asked[1]["grammar"] is null && llama.Asked[1]["temperature"]!.GetValue<double>() > 0 && llama.Asked[1]["messages"]!.AsArray().Count == 2 && llama.Asked[1]["max_tokens"]!.GetValue<int>() == 300, "the second without a grammar");
            var whole = await model.AskAsync(Scene(), "hola", true, CancellationToken.None);
            Assert.True(whole.Content.EndsWith("any more.", StringComparison.Ordinal), "a model that does not converse is read to the end");
            llama.Finish = "length";
            Assert.True(!(await model.TalkAsync(new AssistantChatPrompt([new("user", "u")], 300, [], ""), _ => { }, CancellationToken.None)).Whole, "cut at the limit");
            // Stopped halfway.
            llama.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var stop = new CancellationTokenSource();
            var going = model.TalkAsync(new AssistantChatPrompt([new("user", "u")], 300, [], ""), _ => stop.Cancel(), stop.Token);
            try { await going.WaitAsync(TimeSpan.FromSeconds(5)); throw new Exception("it went on"); }
            catch (OperationCanceledException) { }
            llama.Gate.TrySetResult();
        });

        t.Add("assistant: a request that llama-server refuses or does not answer in time is a typed failure", async () =>
        {
            using var llama = new FakeLlama();
            var model = new LlmAssistant(_ => Task.FromResult((llama.Address, "key")));
            var prompt = new AssistantChatPrompt([new("user", "u")], 300, [], "");
            async Task<string?> Reason(Func<Task> what)
            {
                try { await what(); return null; }
                catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed) { return ex.Args["reason"]; }
            }
            var before = LlmAssistant.RequestTimeout;
            llama.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            LlmAssistant.RequestTimeout = TimeSpan.FromMilliseconds(300);
            try { Assert.Equal("time", await Reason(() => model.TalkAsync(prompt, _ => { }, CancellationToken.None)), "out of time"); }
            finally { LlmAssistant.RequestTimeout = before; llama.Gate.TrySetResult(); llama.Gate = null; }
            llama.Dispose();
            Assert.Equal("llm", await Reason(() => model.TalkAsync(prompt, _ => { }, CancellationToken.None)), "nobody there");
        });

        // ------------------------------------------------------------------ in the Engine

        t.Add("assistant: how Clipper is used is answered from the guide, with the sections it used and a note when something was left out", () =>
        {
            using var a = new Talk();
            a.Model.Picks = _ => (GuideBook.Current.In("es").First(s => s.Heading == "Recuperar clips rechazados").Index + 1).ToString();
            a.Model.Says = _ => "[1]\nElige **Rechazados** y pulsa **Recuperar**. Tardará 999 días.";
            var turn = a.Ask("CANNOT how-to", "he rechazado uno sin querer, ¿se recupera?");
            Assert.True(turn is { State: AssistantTurnState.Done, Language: "es" }, "answered");
            Assert.Equal("Elige Rechazados y pulsa Recuperar.", Words(turn), "without the figure nobody gave");
            Assert.True(turn.Blocks[0].Lines![0].Spans.Any(s => s is { Text: "Recuperar", Style: AssistantSpanStyles.Bold }), "a button in bold");
            Assert.True(turn.Blocks[1].Note is { Key: "Assistant.Note.Left", Count: 1 }, "and it says so");
            Assert.True(turn.Blocks[2].Guide is { Found: false } guide && guide.Links.Single() is { Page: "La Biblioteca", Heading: "Recuperar clips rechazados" }, "the section it used, which the model picked");
            var prompt = a.Model.Talked.Single();
            Assert.True(prompt.Guide[0].Path == "La Biblioteca › Recuperar clips rechazados" && prompt.Guide.Count > 1 && prompt.Given.Contains("published"), "told of the section picked first, others the search found, and the project");
            // With the interface in English, a section in Spanish names its buttons as they are there.
            a.Engine.SetLanguage(Languages.English);
            var section = a.Engine.GetGuideSection(turn.Blocks[2].Guide!.Links[0].Id, "es");
            Assert.True(section.Lines.SelectMany(l => l.Spans).Any(s => s is { Text: "Recover", Style: AssistantSpanStyles.Bold }) && section.Lines[0].Kind == AssistantLineKinds.Step, "its text to unfold: " + string.Join(" / ", section.Lines.Select(l => l.Kind + " " + string.Concat(l.Spans.Select(s => $"[{s.Style}]{s.Text}")))));
            Assert.Fails(ErrorCodes.InvalidRequest, () => a.Engine.GetGuideSection("The-Library/999", "es"));
        });

        t.Add("assistant: with nothing right to show, Clipper says it in its own words, with the guide beside", () =>
        {
            using var a = new Talk();
            a.Model.Says = _ => "[0]\nPulsa **Botón inventado**.";
            var wrong = a.Ask("CANNOT how-to", "¿cómo recupero un clip rechazado?");
            Assert.True(wrong.Blocks[0].Text!.Key == "Assistant.Say.Unchecked" && wrong.Blocks[1].Guide!.Links.Count > 0, "what it was going to say could not be checked");
            a.Model.Says = _ => "";
            Assert.Equal("Assistant.Cannot.HowTo", a.Ask("CANNOT how-to", "¿cómo se hace?").Blocks[0].Text!.Key, "nothing at all");
            a.Model.Says = _ => "[0]\nTiene 999 clips.";
            var figures = a.Ask("ABOUT coverage of \"Mando\"", "¿cuántos tiene Mando?");
            Assert.True(figures.Blocks.Single().Figures is not null, "a wrong figure leaves Clipper's own");
        });

        t.Add("assistant: the earlier questions go as a conversation, a card as what Clipper did, and another project's with its name (D297)", () =>
        {
            using var a = new Talk();
            a.Ask("ABOUT coverage\nLe falta «cry».", "¿qué falta?");
            a.Run(a.Card(a.Do("category \"insult\" off")));
            a.Ask("ABOUT other\nHola.", global: true);
            var name = a.Engine.ListProjects().Single(p => p.Id == a.Project).Name;
            var outside = a.Model.Talked[^1].Messages;
            Assert.True(outside.Count == 6 && outside[1].Content == $"[Asked with another project open, «{name}»]\n¿qué falta?" && outside[^1].Content.Contains("(No project is open now.", StringComparison.Ordinal),
                "outside the project, as that project's: " + string.Join(" | ", outside.Skip(1).Select(m => m.Content)));
            a.Ask("ABOUT other\nSí.", "¿y ese?");
            var messages = a.Model.Talked[^1].Messages;
            Assert.Equal("system, user, assistant, user, assistant, user, assistant, user", string.Join(", ", messages.Select(m => m.Role)), "as they were");
            Assert.True(messages[5].Content.StartsWith("[Asked with no project open]\n", StringComparison.Ordinal) && messages[^1].Content.Contains($"(The project open now is «{name}».", StringComparison.Ordinal), "back in it");
            Assert.True(messages[1].Content == "¿qué falta?" && messages[2].Content == "Le falta «cry»." && messages[4].Content == "(Clipper showed a card: category \"insult\" off (done))", string.Join(" | ", messages.Skip(1).Take(4).Select(m => m.Content)));
        });

        t.Add("assistant: «Parar» keeps what was written, with its sections, and the next question knows it", () =>
        {
            using var a = new Talk();
            a.Model.Picks = _ => "1";
            a.Model.Says = _ => "[1]\nPrimero mira la Biblioteca. Luego revisa los dudosos. Esto no llega. Ni esto. Ni esto otro, que es más largo.";
            a.Model.Half = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            a.Model.Answer = (_, _) => "ASKED: x\nCANNOT how-to";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("¿por dónde empiezo?", a.Project));
            a.S.WaitUntil(() => a.Engine.GetAssistantConversation(a.Id).Turns[^1] is { State: AssistantTurnState.Writing } t && Words(t).Contains("Biblioteca"), "the first sentences while it writes");
            a.Engine.CancelAssistant(a.Id);
            var turn = a.Wait();
            Assert.True(turn.State == AssistantTurnState.Cancelled && Words(turn).StartsWith("Primero mira la Biblioteca.", StringComparison.Ordinal) && !Words(turn).Contains("más largo"), "what was there stays: " + Words(turn));
            Assert.True(turn.Blocks[^1].Guide is { Found: false }, "with the section it named");
            a.Model.Half = null;
            a.Ask("ABOUT other\nVale.", "¿y luego?");
            Assert.True(a.Model.Talked[^1].Messages.Any(m => m.Role == "assistant" && m.Content.StartsWith("Primero mira la Biblioteca.", StringComparison.Ordinal)), "and it is part of the conversation");
        });

        t.Add("assistant: while the model loads the guide's sections are there, and they stay if it fails", async () =>
        {
            using var a = new Talk(extracted: false);
            var loading = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            a.Model.Load = async stop => { await loading.Task.WaitAsync(stop); throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, "no", ClipperException.Arg("reason", "memory")); };
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("¿cómo recupero un clip rechazado?", a.Project));
            await Task.Delay(50);
            loading.SetResult();
            var turn = a.Wait();
            Assert.True(turn is { State: AssistantTurnState.Failed, ErrorReason: "load" } && turn.Blocks.Single().Guide is { Found: true } guide && guide.Links.Any(l => l.Heading == "Recuperar clips rechazados"), "the search needs no model");
        });

        t.Add("assistant: without a language model it finds the guide's sections", async () =>
        {
            using var fixture = new ModelTests.Fixture();
            var engine = fixture.Engine;
            engine.CompleteFirstStart(new FirstStartRequest("en", fixture.Temp.Sub("Library")));
            var talk = Guid.NewGuid();
            async Task<AssistantTurnDto> AskAsync(string question)
            {
                engine.AskAssistant(talk, new AssistantAskRequest(question));
                for (var i = 0; i < 300 && engine.GetAssistantConversation(talk).Turns[^1].State != AssistantTurnState.Done; i++) await Task.Delay(10);
                return engine.GetAssistantConversation(talk).Turns[^1];
            }
            var turn = await AskAsync("how do I get a rejected clip back?");
            Assert.True(turn.Blocks.Count == 2 && turn.Blocks[0].Guide is { Found: true } guide && guide.Links.Any(l => l.Heading == "Recovering rejected clips") && turn.Blocks[1].NoModel, "the sections, and that the model is missing: " + System.Text.Json.JsonSerializer.Serialize(turn.Blocks));
            Assert.True((await AskAsync("thanks")).Blocks.Single().NoModel, "nothing to find");
        });

        t.Add("assistant: a model that does not converse shows the figures with the first request's words, and the guide for how Clipper is used", () =>
        {
            using var a = new Talk(converses: false);
            a.Model.Picks = _ => (GuideBook.Current.In("es").First(s => s.Heading == "Dividir").Index + 1).ToString();
            var about = a.Ask("ABOUT coverage of \"Mando\"\nA Mando le falta casi todo.", "¿qué le falta a Mando?");
            Assert.True(Words(about) == "A Mando le falta casi todo." && about.Blocks[1].Figures is not null, "as M8 did");
            var how = a.Ask("CANNOT how-to", "¿cómo parto un clip en dos?");
            Assert.True(how.Blocks[0].Text!.Key == "Assistant.Say.InGuide" && how.Blocks[1].Guide is { Found: true } guide && guide.Links[0].Heading == "Dividir", "the section it picked first");
            var hand = a.Ask("CANNOT by hand in library", "córtame este clip");
            Assert.True(hand.Blocks[0].Text!.Key == "Assistant.Cannot.ByHand" && hand.Blocks[1].Link is not null && hand.Blocks[2].Guide is not null, "by hand: where, and how");
            Assert.True(a.Ask("CANNOT not Clipper", "¿qué hora es?").Blocks.Single().Text!.Key == "Assistant.Cannot.Other", "and nothing of the guide for another subject");
            Assert.Equal(0, a.Model.Talked.Count, "no second request");
        });

        t.Add("assistant: the diagnostics keep which sections an answer used and why sentences were left out, never the words", () =>
        {
            using var a = new Talk();
            a.Model.Picks = _ => "1";
            a.Model.Says = _ => "[1]\nLa palabra secreta va aquí. Son 999 clips.";
            a.Ask("CANNOT how-to", "dime la palabra secreta");
            var checkedNow = a.Engine.ReadDiagnostics().Single(e => e.Code == EventCodes.AssistantChecked);
            Assert.True(checkedNow.Args["shown"] == "1" && checkedNow.Args["left"] == "number" && checkedNow.Args["sections"] == GuideBook.Current.In("es")[0].Id, "counts and codes");
            Assert.True(a.Engine.ReadDiagnostics().All(e => !(e.Detail + string.Concat(e.Args.Values)).Contains("secreta")), "not what was said");
        });
    }
}
