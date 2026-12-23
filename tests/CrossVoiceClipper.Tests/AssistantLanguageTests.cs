using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Guide;

namespace CrossVoiceClipper.Tests;

/// <summary>I4 (D288): the assistant in the other languages Clipper ships. How a message's language is told, how each request names
/// the answer's language, the names compared by their script, the sentence check per language, Clipper's words from the catalogs, and the line that
/// says a language is not answered in yet. Nothing here runs a model: whether the answers are good in a language is its measurement's.</summary>
static class AssistantLanguageTests
{
    public static void Register(TestRunner t)
    {
        t.Add("assistant languages: a message's language is told by its script, its letters and its words; Spanish and English as before (I4)", () =>
        {
            if (new[]
                     {
                         ("¿qué le falta a Mando?", "es"), ("what is missing for Mando?", "en"), ("Was fehlt Mando noch?", "de"), ("Wie kann ich die Bibliothek exportieren?", "de"),
                         ("Qu'est-ce qui manque à Mando ?", "fr"), ("Come posso esportare la libreria?", "it"), ("Hoe kan ik de bibliotheek exporteren?", "nl"),
                         ("Jak mogę wyeksportować bibliotekę?", "pl"), ("Как экспортировать библиотеку?", "ru"), ("Як експортувати бібліотеку?", "uk"), ("Πώς εξάγω τη βιβλιοθήκη;", "el"),
                         ("ライブラリはどうやって書き出しますか？", "ja"), ("라이브러리를 어떻게 내보내나요?", "ko"), ("我怎么导出这个库？", "zh-Hans"), ("我怎麼匯出這個庫？", "zh-Hant"),
                         ("ฉันจะส่งออกไลบรารีได้อย่างไร", "th"), ("मैं लाइब्रेरी कैसे निर्यात करूँ?", "hi"), ("كيف أصدّر المكتبة؟", "ar"),
                     }.Where(p => AssistantTongue.Of(p.Item1) != p.Item2).Select(p => $"«{p.Item1}» {p.Item2}: {AssistantTongue.Of(p.Item1) ?? "?"}").ToList() is { Count: > 0 } wrong)
                throw new Exception(string.Join(" | ", wrong));
            Assert.True(AssistantTongue.Of("ok") is null && AssistantTongue.Of("Mando") is null, "a word that does not tell, nothing");
            // Portugal's and Brazil's are one language here, the screen's tells.
            Assert.Equal("pt-BR", AssistantTongue.Of("Não consigo exportar a biblioteca, onde fica?", "pt-BR") ?? "?", "Portuguese on a Brazilian screen");
        });

        t.Add("assistant languages: names in Latin letters, words Spanish shares and a tie the screen decides; Spanish and English unchanged (I4's measurement)", () =>
        {
            if (new[]
                     {
                         // A script among names in Latin letters.
                         ("أضف Cara Dune إلى قالب Game communication", "ar", (string?)null), ("Game communication 템플릿에 Cara Dune 추가", "ko", null),
                         ("把 Escape from Tarkov 改成 Squire Boy", "zh-Hans", null),
                         // Words Spanish has too count for the other language, and its screen's words count.
                         ("abre a biblioteca e mostra todos os clipes", "pt-BR", null), ("apri la libreria e mostrami tutte le categorie", "it", null),
                         ("nyisd meg a könyvtárat és mutasd a kategóriákat", "hu", null), ("avaa kirjasto ja näytä kategoriat", "fi", null),
                         // Vietnamese by its tone letters, though its words lose their marks.
                         ("mở thư viện và cho tôi xem các danh mục", "vi", null),
                         // Only the screen tells a tie: Portuguese on a Portuguese screen.
                         ("abre a biblioteca", "pt-PT", "pt-PT"),
                         // Spanish and English as before.
                         ("abre la biblioteca y enséñame todas las categorías", "es", null), ("abre la biblioteca", "es", null), ("open the library and show me every category", "en", null),
                         ("abre la biblioteca y enséñame todas las categorías", "es", "pt-BR"), ("whats the longest video it can handle", "en", null),
                     }.Where(p => AssistantTongue.Of(p.Item1, p.Item3) != p.Item2).Select(p => $"«{p.Item1}» {p.Item2}: {AssistantTongue.Of(p.Item1, p.Item3) ?? "?"}").ToList() is { Count: > 0 } wrong)
                throw new Exception(string.Join(" | ", wrong));
        });

        t.Add("assistant languages: an answer's words can be written with its language's letters and never with a figure of its script (I4's measurement)", () =>
        {
            static System.Text.RegularExpressions.Regex Words(string language) =>
                new("^" + System.Text.RegularExpressions.Regex.Match(AssistantLanguage.Grammar(LiveAssistant.Scene("project", language)), @"words ::= (?:\( )?(\[[^\]]+\])").Groups[1].Value + "+$");
            foreach (var language in new[] { Languages.Spanish, Languages.English })
                Assert.Equal("", AssistantLanguage.OwnLetters(language), "Spanish and English keep M8's letters");
            foreach (var language in Languages.Supported)
            {
                // The languages' own screens: every letter but the characters a figure is written with.
                var missing = Languages.Supported.Contains(language)
                    ? ScreenNames.Current.Text(language, "Assistant.Empty.Example1").Concat(ScreenNames.Current.Text(language, "Settings.Language.Text")).Concat(ScreenNames.Current.Text(language, "Extraction.Translation"))
                        .Where(c => char.IsLetter(c) && !Words(language).IsMatch(c.ToString()) && !"二三四五六七八九十百千万億".Contains(c)).Distinct().ToList() : [];
                Assert.True(missing.Count == 0, $"{language} cannot write {string.Join(' ', missing)}");
                foreach (var figure in "0123456789٠٣٩۰۳۹०३९๐๓๙三十百万萬")
                    Assert.True(!Words(language).IsMatch(figure.ToString()), $"{language} could write the figure {figure}");
            }
            Assert.Equal("Клип сомнительный.", AssistantLanguage.Clean("Клип сомнительный. В проекте семь клипов.", "ru"), "a quantity in words goes, the rest stays");
            Assert.Equal("この声は確かではありません。", AssistantLanguage.Clean("この声は確かではありません。クリップは七つあります。", "ja"), "sentences without a space between them");
        });

        t.Add("assistant languages: asking for a language takes the 30; the measured ones, Clipper's own and one asked for are answered in (I4)", () =>
        {
            foreach (var (text, language, only) in new[]
                     {
                         ("antworte auf Deutsch", "de", true), ("kannst du Deutsch?", "de", true), ("Sprichst du Deutsch?", "de", true), ("sprich bitte mit mir auf Deutsch", "de", true), ("réponds en français", "fr", true), ("answer in German", "de", true),
                         ("contéstame en alemán", "de", true), ("in English please", "en", true), ("me hablas en español?", "es", true),
                     })
                Assert.True(AssistantTongue.Asked(text, out var alone) == language && alone == only, $"«{text}»: {AssistantTongue.Asked(text, out _)} {alone}");
            foreach (var text in new[] { "pon la fuente Tráiler en inglés", "does Mando speak German?", "the source Trailer is in German", "what is missing?" })
                Assert.True(AssistantTongue.Asked(text, out _) is null, $"«{text}» asks for something else");
            Assert.True(AssistantTongue.Answerable("es", false) == "es" && AssistantTongue.Answerable("en", false) == "en", "the measured two");
            Assert.True(AssistantTongue.Answerable("de", false, "de") == "de" && AssistantTongue.Answerable("de", false, "es") == "en", "German before its measurement when it is Clipper's language");
            Assert.True(AssistantTongue.Answerable("de", false) == "en" && AssistantTongue.Answerable("de", true, "es") == "de", "and for a measurement");
            Assert.True(AssistantTongue.Answerable("fr", true, "fr") == "fr" && AssistantTongue.Answerable("fr", false, "es") == "en" && AssistantTongue.Answerable("fr", false, "es", asked: true) == "fr", "another one Clipper ships: as Clipper's, or asked for");
            Assert.True(AssistantTongue.Answerable("de", false, "es", asked: true) == "de" && AssistantTongue.Answerable("xx", true, "xx", asked: true) == "en", "asked for, any of the 30");
        });

        t.Add("assistant languages: every request names the answer's language; Spanish's and English's keep their bytes (I4)", () =>
        {
            Assert.True(AssistantTongue.AnswerIn("es") == "SPANISH (español, de tú)" && AssistantTongue.AnswerIn("en") == "ENGLISH" && AssistantTongue.AnswerIn("xx") == "ENGLISH", "as M7.1 measured them");
            Assert.Equal("GERMAN (Deutsch, informal «du»)", AssistantTongue.AnswerIn("de"), "another one by its name, its own and its register");
            Assert.True(AssistantTongue.AnswerIn("ja").StartsWith("JAPANESE (日本語, ", StringComparison.Ordinal), "in its own script, with its register: " + AssistantTongue.AnswerIn("ja"));
            Assert.True(AssistantTables.Asking("q", "es") == "q\n\n(ANSWER IN SPANISH (español, de tú).)" && AssistantTables.Asking("q", "de") == "q\n\n(ANSWER IN GERMAN (Deutsch, informal «du»).)", "a look's");
            AssistantScene Scene(string language, string? words = null) => new(language, "Mandalorian", "Library", ["2 clips"], [], [], [], [], [], [], [], [], Words: words);
            var spanish = AssistantLanguage.User(Scene("es"), "q");
            var english = AssistantLanguage.User(Scene("en"), "q");
            Assert.True(spanish.Contains("ANSWER LANGUAGE: Spanish", StringComparison.Ordinal) && english.Contains("ANSWER LANGUAGE: English\nDATA\n", StringComparison.Ordinal), "the first request's, as M8 measured them");
            var german = AssistantLanguage.User(Scene("de", ScreenNames.Current.Words("de")), "q");
            Assert.True(german.Contains("ANSWER LANGUAGE: German. Clipper's words in German: Library = Bibliothek", StringComparison.Ordinal), german[..Math.Min(german.Length, 400)]);
        });

        t.Add("assistant languages: Clipper's words and the guide's names in another language come from its catalog (I4)", () =>
        {
            Assert.True(ScreenNames.Current.Words("xx") is null && Languages.Supported.Where(c => c is not (Languages.English or Languages.Spanish)).All(c => ScreenNames.Current.Words(c) is not null), "none for a code without a catalog, every other language Clipper ships has its own");
            var words = ScreenNames.Current.Words("de") ?? "";
            Assert.True(words.StartsWith("Clipper's words in German: Library = Bibliothek, doubtful = Zweifelhaft,", StringComparison.Ordinal), words);
            Assert.True(!words.Contains('●') && !words.Contains('[') && words.Contains("Settings = Einstellungen", StringComparison.Ordinal), "the screen's words, without their marks: " + words);
            Assert.Equal("Einstellungen", ScreenNames.Current.Translate("Settings", "en", "de") ?? "?", "a name by its key");
            Assert.Equal("Einstellungen", ScreenNames.Current.Translate("Ajustes", "es", "de") ?? "?", "from Spanish too");
            Assert.True(ScreenNames.Current.Knows("Einstellungen", "de") && ScreenNames.Current.Knows("Bibliothek", "de") && !ScreenNames.Current.Knows("Einstellungen"), "a German name is known in German only");
            var section = GuideBook.Current.In("en").First(s => s.Text.Contains("**Settings**", StringComparison.Ordinal));
            var shown = GuideBook.Current.OnScreen(section, "en", "de");
            Assert.True(shown.Text.Contains("**Einstellungen**", StringComparison.Ordinal) && !shown.Text.Contains("**Settings**", StringComparison.Ordinal), "the guide in English names the German screen's: " + shown.Text[..Math.Min(shown.Text.Length, 300)]);
            Assert.True(GuideBook.Current.OnScreen(section, "en", "en").Text == section.Text, "on its own screen, as it is");
        });

        t.Add("assistant languages: names compare by their script's letters; a Latin one as before (I4)", () =>
        {
            Assert.Equal("cafe deja vu", AssistantLanguage.Key("Café, déjà vu!"), "accents and punctuation out");
            Assert.Equal("uber große", AssistantLanguage.Key("Über Große"), "German's umlauts as Spanish's accents");
            Assert.Equal("библиотека", AssistantLanguage.Key("Библиотека"), "Cyrillic, lower case");
            Assert.Equal("βιβλιοθηκη", AssistantLanguage.Key("Βιβλιοθήκη"), "Greek without its accents");
            Assert.Equal("ラ イ ブ ラ リ", AssistantLanguage.Key("ライブラリ"), "Japanese one character a word, its voiced kana whole");
            Assert.Equal("设 置", AssistantLanguage.Key("设置"), "Chinese one character a word");
            Assert.Equal("लाइब्रेरी", AssistantLanguage.Key("लाइब्रेरी"), "Devanagari keeps its vowel signs");
            Assert.Equal("ไ ล บ ร า รี", AssistantLanguage.Key("ไลบรารี"), "Thai one letter a word, its vowel signs with it");
            Assert.Equal("ライブラリ", AssistantLanguage.Resolve("ライブラリ", ["ライブラリ", "設定"]) ?? "?", "a Japanese name is found");
            Assert.Equal("設定", AssistantLanguage.Resolve("設定", ["ライブラリ", "設定"]) ?? "?", "and a Chinese character one");
        });

        t.Add("assistant languages: the sentence check keeps the answer's own script and its number words (I4)", () =>
        {
            AssistantCheck Check(string language) => new("Mando has 5 clips waiting.", [], "", "", language, _ => true);
            Assert.Equal(AssistantWrong.Script, Check("en").Wrong("У Мандо 5 клипов.") ?? "?", "Cyrillic in an English answer");
            Assert.True(Check("ru").Wrong("У Мандо 5 клипов.") != AssistantWrong.Script, "and in a Russian one, its own");
            Assert.True(Check("ja").Wrong("マンドには5個のクリップがあります。") != AssistantWrong.Script && Check("de").Wrong("Mando hat 5 Clips, Ἀθῆναι.") == AssistantWrong.Script, "Japanese's own; Greek in German is not");
            Assert.True(Check("de").Wrong("Mando hat fünf Clips.") is null, "a German number word that is in the data");
            Assert.Equal(AssistantWrong.Number, Check("de").Wrong("Mando hat sieben Clips.") ?? "?", "one that is not");
        });

        t.Add("assistant languages: Clipper's language and one asked for in the chat are answered in; another one gets English with a line, once (I4)", () =>
        {
            using var a = new AssistantTests.Talk();
            a.Model.Answer = (scene, _) => "ASKED: x\nABOUT other\n" + scene.Language switch { "de" => "Hallo.", "es" => "Hola.", "fr" => "Bonjour.", _ => "Hello." };
            AssistantTurnDto Ask(string question) { a.Engine.AskAssistant(a.Id, new AssistantAskRequest(question, a.Project)); return a.Wait(); }
            static bool Said(AssistantTurnDto turn, string key, string language = "de") =>
                turn.Blocks.FirstOrDefault()?.Text is { } text && text.Key == key && text.Values!["language"].Text == "Settings.Language.Name." + language;
            static bool NotYet(AssistantTurnDto turn, string language = "de") => Said(turn, "Assistant.Say.LanguageNotYet", language);
            // Clipper in German: German is answered in German, before its measurement.
            a.Engine.SetLanguage("de");
            var german = Ask("Was fehlt Mando noch?");
            Assert.True(german.Language == "de" && !NotYet(german) && AssistantTests.Words(german) == "Hallo.", $"in German: {german.Language} {AssistantTests.Words(german)}");
            var scene = a.Model.Asked[^1].Scene;
            Assert.True(scene.Language == "de" && scene.Words is { } words && words.Contains("Library = Bibliothek", StringComparison.Ordinal), "the first request carries Clipper's German words: " + scene.Words);
            Assert.Equal("en", Ask("what is missing?").Language, "English, by its own words");
            var asked = Ask("antworte auf Deutsch");
            Assert.True(asked.Language == "de" && asked.Blocks.Count == 1 && asked.Blocks[0].Text?.Key == "Assistant.Say.Language", "asked for, Clipper says so by itself, with no way to Settings");
            // Another of the 30, asked for in the chat: answered in it, with its catalog's words, and kept.
            var french = Ask("Réponds en français, qu'est-ce qui manque ?");
            scene = a.Model.Asked[^1].Scene;
            Assert.True(french.Language == "fr" && !NotYet(french, "fr") && AssistantTests.Words(french) == "Bonjour.", $"in French: {french.Language} {AssistantTests.Words(french)}");
            Assert.True(scene.Words is { } frenchWords && frenchWords.StartsWith("Clipper's words in French: ", StringComparison.Ordinal), "named, with its catalog's words: " + scene.Words);
            Assert.Equal("fr", Ask("what is missing?").Language, "kept until another one is asked for");
            var alone = Ask("en français");
            Assert.True(alone.Blocks[0].Text?.Key == "Assistant.Say.Language" && alone.Blocks.Any(b => b.Link?.Place.Page == AssistantPages.Settings), "asked for alone, Clipper says so, with where Clipper's is changed");
            // Clipper in Spanish: German written, not asked for, gets English, said once; asked for, it is answered in.
            a.Engine.ForgetAssistantConversation(a.Id);
            a.Engine.SetLanguage("es");
            var first = Ask("Was fehlt Mando noch?");
            Assert.True(first.Language == "en" && NotYet(first) && AssistantTests.Words(first) == "Hello.", $"in English, said so: {first.Language} {AssistantTests.Words(first)}");
            var next = Ask("Und wie exportiere ich die Bibliothek?");
            Assert.True(next.Language == "en" && !NotYet(next) && AssistantTests.Words(next) == "Hello.", "said once");
            var again = Ask("antworte auf Deutsch");
            Assert.True(again.Language == "de" && again.Blocks[0].Text?.Key == "Assistant.Say.Language" && again.Blocks.Any(b => b.Link?.Place.Page == AssistantPages.Settings), "asked for: German, with where Clipper's is changed");
            Assert.Equal("de", Ask("¿y qué le falta?").Language, "kept");
            Assert.Equal("es", Ask("contéstame en español").Language, "until Spanish is asked for");
            Assert.Equal("es", Ask("¿y qué le falta?").Language, "and Spanish as before");
        });

        t.Add("assistant languages: a measurement answers in every language Clipper ships, whatever Clipper's (I4)", () =>
        {
            using var a = new AssistantTests.Talk(unmeasured: true);
            a.Model.Answer = (scene, _) => "ASKED: x\nABOUT other\n" + scene.Language switch { "de" => "Hallo.", "es" => "Hola.", _ => "Hello." };
            a.Engine.SetLanguage("es");
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("Was fehlt Mando noch?", a.Project));
            var turn = a.Wait();
            Assert.True(turn.Language == "de" && AssistantTests.Words(turn) == "Hallo." && turn.Blocks[0].Text?.Key != "Assistant.Say.LanguageNotYet", $"{turn.Language} {AssistantTests.Words(turn)}");
        });

        t.Add("assistant languages: a template drafted in German writes its categories in German too, a suggestion shows its German (I4, I2)", () =>
        {
            using var a = new AssistantTests.Talk(extracted: false);
            a.Engine.SetLanguage("de");
            a.Model.Fills = form => form.Kind != AssistantForm.Interface ? AssistantDraftTests.Written(form)
                : System.Text.Json.JsonSerializer.Serialize(new { definition = "Die sprechende Person lädt nach.", examples = new[] { "Lade nach!", "Gebt mir Deckung.", "Letztes Magazin." }, exclude = "Nicht dazu gehören Waffen." });
            a.Model.Answer = (_, _) => "ASKED: a template from a list\nCANNOT pasted list\n";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("Erstelle eine Vorlage aus dieser Liste", null, AssistantPages.Categories, Pasted: "saludo\nrecargando\nretirada"));
            Assert.Equal("de", a.Wait().Language, "answered in German");
            AssistantDraftDto? draft = null;
            a.S.WaitUntil(() => (draft = a.Engine.GetAssistantConversation(a.Id).Turns.SelectMany(t => t.Blocks).Select(b => b.Draft).SingleOrDefault(d => d is not null)) is { Writing: false }, "the draft written");
            Assert.True(draft!.Language == "de" && a.Model.Filled.Any(f => f.Kind == AssistantForm.Interface && f.Messages[0].Content.Contains("in German", StringComparison.Ordinal)), "the German form asked for");
            Assert.Equal("Die sprechende Person lädt nach.", draft.Categories.Single(c => c.Name == "recargando").Text.Definition, "the new category in German");
            var greeting = draft.Categories.Single(c => c.Name == "saludo");
            Assert.Equal("Den Kontakt mit einem Gruß an eine andere Person eröffnen.", greeting.Text.Definition, "a suggestion shows its German");
        });

        t.Add("assistant languages: the other languages' own words: a request for a language, the register, numbers and the two topics (I2)", () =>
        {
            Assert.True(AssistantLanguages.All.Count() >= 9 && AssistantLanguages.Of("es") is null && AssistantLanguages.Of("de") is null, "the others, not the measured two nor German");
            foreach (var (text, language, only) in new[] { ("réponds en français", "fr", true), ("répondez-moi en anglais", "en", true), ("rispondi in italiano per favore", "it", true),
                                                           ("antwoord in het Nederlands", "nl", true), ("svara på svenska", "sv", true) })
                Assert.True(AssistantTongue.Asked(text, out var alone) == language && alone == only, $"«{text}»: {AssistantTongue.Asked(text, out _)} {alone}");
            Assert.True(AssistantTongue.Asked("réponds en français : qu'est-ce qui manque ?", out var more) == "fr" && !more, "and something else asked");
            Assert.True(AssistantTongue.AnswerIn("it").StartsWith("ITALIAN (Italiano, ", StringComparison.Ordinal) && AssistantTongue.AnswerIn("it").Length > "ITALIAN (Italiano)".Length, AssistantTongue.AnswerIn("it"));
            AssistantCheck Check(string language) => new("Mando has 5 clips waiting.", [], "", "", language, _ => true);
            Assert.True(Check("fr").Wrong("Mando a cinq clips.") is null && Check("fr").Wrong("Mando a sept clips.") == AssistantWrong.Number, "French number words");
            var words = AssistantLanguages.Of("fr")!;
            string Word(System.Text.RegularExpressions.Regex list) => list.ToString().Split("(?:")[1].Split('|')[0];
            var file = Word(words.Files);
            var repeated = Word(words.Repeated);
            Assert.Equal(AssistantRepeatWords.Ask.Question, AssistantRepeatWords.Of($"{file} {repeated}", false, "fr"), $"«{file} {repeated}» asks about them");
            Assert.Equal(AssistantRepeatWords.Ask.None, AssistantRepeatWords.Of($"{file} {repeated}", false, "es"), "read as Spanish, not French's words");
            Assert.True(AssistantWebWords.Of("cherche sur fandom", AssistantReasons.Internet, "fr") && AssistantWebWords.Of($"{Word(words.Lines)}", AssistantReasons.Internet, "fr"), "a wiki, and a template's lines");
        });

        t.Add("assistant languages: changing Clipper's language by asking takes each language it ships (I4)", () =>
        {
            using var a = new AssistantTests.Talk();
            var before = a.Engine.GetSettings().Language;
            var card = a.Card(a.Do("interface in German"));
            Assert.Equal(before, a.Engine.GetSettings().Language, "nothing before the button");
            var ran = a.Run(card);
            Assert.True(ran.Steps[0] is { State: AssistantStepState.Done, CanUndo: true } && a.Engine.GetSettings().Language == "de", $"{ran.Steps[0].State} {ran.Steps[0].Error}");
            Assert.True(a.Undo(ran).State == AssistantStepState.Undone && a.Engine.GetSettings().Language == before, "undone");
        });
    }
}
