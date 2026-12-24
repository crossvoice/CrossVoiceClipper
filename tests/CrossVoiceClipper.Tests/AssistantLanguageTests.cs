using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Guide;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Tests;

/// <summary>I4 (D288): the assistant in the other languages Clipper ships. How a message's language is told, how each request names
/// the answer's language, the names compared by their script, the sentence check per language, Clipper's words from the catalogs, and what each model
/// does in each language (D296): which one it answers in, what goes by itself, and the line that says it answers in English. Nothing here runs a model:
/// whether the answers are good in a language is its measurement's.</summary>
static class AssistantLanguageTests
{
    const string Qwen4 = "qwen4-35b-a3b-ud-iq2_m";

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
            // Spanish without its accents, on an English screen: what it shares with Portuguese does not make it Portuguese.
            Assert.Equal("es", AssistantTongue.Of("de que temporada confirme mas muestras de voz de mando?", "en") ?? "?", "Spanish without accents");
            Assert.Equal("pt-BR", AssistantTongue.Of("de que temporada confirmei mais amostras de voz do mando?", "en") ?? "?", "the same in Portuguese");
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

        t.Add("assistant languages: the sentence check reads a figure against its words, number words as they are spelled, and the names of each screen (I4's measurement)", () =>
        {
            const string facts = "Clips: 214 published, 87 doubtful. \"Mando\": 128 published. \"Cara Dune\": 61 published.";
            string? Wrong(string language, string sentence) =>
                new AssistantCheck(facts, ["Mando", "Cara Dune"], "", "", language, n => ScreenNames.Current.Knows(n, language), ["Mando", "Cara Dune"]).Wrong(sentence);
            foreach (var (language, sentence, wrong) in new (string, string, string?)[]
                     {
                         // The figure against a counter or an ending, right and wrong.
                         ("ja", "要確認のクリップは87件あります。", null), ("ja", "要確認のクリップは88件あります。", AssistantWrong.Number), ("th", "มี87คลิปที่ต้องตรวจ", null),
                         ("hu", "A Cara Dune 61-gyel a második.", null), ("hu", "A Cara Dune 62-vel a második.", AssistantWrong.Number), ("fi", "Cara Dune on toinen 61:llä.", null),
                         // «fel» is up and «fél» half; «sau» after and «sáu» six.
                         ("hu", "A hangot nem ismeri fel.", null), ("hu", "A klipek fél része kész.", AssistantWrong.Number), ("vi", "Sau đó chọn nhân vật.", null), ("vi", "Có sáu nhân vật.", AssistantWrong.Number),
                         // «menu» after a name is English's only in English; a name with a value in it is on the screen.
                         ("it", "Apri **Impostazioni** dal menu laterale.", null), ("fr", "Cliquez ensuite sur **Approuver les N fragments** pour les garder.", null), ("it", "Apri **Preferenze** dal menu laterale.", AssistantWrong.Name),
                     })
                Assert.True(Wrong(language, sentence) == wrong, $"{language} «{sentence}»: {Wrong(language, sentence) ?? "shown"}");
        });

        t.Add("translations: marks of the answer's format are taken off; one that loops or slips into another script keeps the clip's words (I4's measurement)", () =>
        {
            foreach (var (language, source, translation, shown) in new (string, string, string, string?)[]
                     {
                         ("fi", "Move!", "Liikettä!},{", "Liikettä!"), ("es", "Move!", "¡Moveos!", "¡Moveos!"), ("es", "Press [E]", "Pulsa [E]", "Pulsa [E]"), ("ja", "Move!", "動け！", "動け！"), ("uk", "Move!", "Рухайтеся!", "Рухайтеся!"),
                         ("th", "Move!", "ไป" + new string('a', 600), null), ("th", "Move!", "ไป动", null), ("es", "Привет, Mando", "«Привет», dice Mando", "«Привет», dice Mando"),
                     })
                Assert.True(LlmClipClassifier.Readable(translation, source, language) == shown, $"{language} «{translation[..Math.Min(20, translation.Length)]}»: {LlmClipClassifier.Readable(translation, source, language) ?? "none"}");
        });

        t.Add("assistant languages: asking for a language takes the 30; which one is answered in goes by the model (I4, D296)", () =>
        {
            foreach (var (text, language, only) in new[]
                     {
                         ("antworte auf Deutsch", "de", true), ("kannst du Deutsch?", "de", true), ("Sprichst du Deutsch?", "de", true), ("sprich bitte mit mir auf Deutsch", "de", true), ("réponds en français", "fr", true), ("answer in German", "de", true),
                         ("contéstame en alemán", "de", true), ("in English please", "en", true), ("me hablas en español?", "es", true),
                     })
                Assert.True(AssistantTongue.Asked(text, out var alone) == language && alone == only, $"«{text}»: {AssistantTongue.Asked(text, out _)} {alone}");
            foreach (var text in new[] { "pon la fuente Tráiler en inglés", "does Mando speak German?", "the source Trailer is in German", "what is missing?" })
                Assert.True(AssistantTongue.Asked(text, out _) is null, $"«{text}» asks for something else");
            static string In(string language, AssistantSpeech speech, string? screen = null, bool asked = false) => AssistantTongue.Answerable(language, speech, screen, asked);
            foreach (var speech in Enum.GetValues<AssistantSpeech>())
                Assert.True(In("es", speech, "de") == "es" && In("en", speech, "de") == "en" && In("xx", speech, "xx", asked: true) == "en", $"Spanish and English with every model, and none that does not exist: {speech}");
            Assert.True(Languages.Supported.All(l => In(l, AssistantSpeech.Every, "es") == l), "the recommended model: the message's, every one Clipper ships, unasked");
            Assert.True(In("de", AssistantSpeech.Asked, "de") == "de" && In("de", AssistantSpeech.Asked, "es") == "en" && In("de", AssistantSpeech.Asked, "es", asked: true) == "de", "one that was not measured: Clipper's, or asked for");
            Assert.True(Languages.Supported.Where(l => l is not ("es" or "en")).All(l => In(l, AssistantSpeech.Two, l, asked: true) == "en"), "the 4B: English, also as Clipper's language and asked for");
        });

        t.Add("assistant languages: the first request keeps the bytes it was measured with, in the 30 languages (D296)", () =>
        {
            // Its instructions, its data and its grammar over the measurement's made-up project. The catalogs' words are left out: correcting one is not a change here.
            // Line ends apart: they are those of the source's files where it is built.
            var bytes = string.Join("\n=====\n", new[] { "project", "global" }.SelectMany(kind => Languages.Roster.Select(l => l.Code).Order(StringComparer.Ordinal).SelectMany(language =>
            {
                var scene = LiveAssistant.Scene(kind, language);
                if (scene.Words is not null) scene = scene with { Words = "Clipper's words" };
                return new[] { AssistantLanguage.System(scene), AssistantLanguage.User(scene, "q", AssistantLanguage.SmallData), AssistantLanguage.User(scene, "q", AssistantLanguage.LargeData), AssistantLanguage.Grammar(scene) };
            }))).Replace("\r\n", "\n", StringComparison.Ordinal);
            Assert.Equal("60b32328431a78b4116fb2aee763de768f1df3912ecbc7b039836dde1c75fce6", Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(bytes))),
                "the 200 requests of each language were measured with these bytes: a change here has to be measured again (research/i4-languages)");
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

        t.Add("assistant languages: with a model that was not measured, Clipper's language and one asked for in the chat; another one gets English with a line, once (I4, D296)", () =>
        {
            using var a = new AssistantTests.Talk(ability: "asks");
            a.Model.Answer = (scene, _) => "ASKED: x\nABOUT other\n" + scene.Language switch { "de" => "Hallo.", "es" => "Hola.", "fr" => "Bonjour.", _ => "Hello." };
            AssistantTurnDto Ask(string question) { a.Engine.AskAssistant(a.Id, new AssistantAskRequest(question, a.Project)); return a.Wait(); }
            static bool Said(AssistantTurnDto turn, string key, string language = "de") =>
                turn.Blocks.FirstOrDefault()?.Text is { } text && text.Key == key && text.Values!["language"].Text == "Settings.Language.Name." + language;
            static bool NotYet(AssistantTurnDto turn, string language = "de") => Said(turn, "Assistant.Say.LanguageNotYet", language);
            // Clipper in German: German is answered in German.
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

        t.Add("assistant languages: the recommended model answers in the message's language without being asked for it, whatever Clipper's (D296)", () =>
        {
            using var a = new AssistantTests.Talk(ability: null, converses: null);
            a.Use(Qwen4);
            a.Model.Answer = (scene, _) => "ASKED: x\nABOUT other\n" + scene.Language switch { "de" => "Hallo.", "es" => "Hola.", "fr" => "Bonjour.", "ja" => "こんにちは。", _ => "Hello." };
            AssistantTurnDto Ask(string question) { a.Engine.AskAssistant(a.Id, new AssistantAskRequest(question, a.Project)); return a.Wait(); }
            a.Engine.SetLanguage("es");
            foreach (var (question, language, answer) in new[] { ("Was fehlt Mando noch?", "de", "Hallo."), ("Qu'est-ce qui manque à Mando ?", "fr", "Bonjour."), ("ライブラリはどうやって書き出しますか？", "ja", "こんにちは。"), ("¿qué le falta a Mando?", "es", "Hola."), ("what is missing?", "en", "Hello.") })
            {
                var turn = Ask(question);
                Assert.True(turn.Language == language && AssistantTests.Words(turn) == answer && !turn.Blocks.Any(b => b.Text?.Key.StartsWith("Assistant.Say.Language", StringComparison.Ordinal) == true), $"«{question}»: {turn.Language} {AssistantTests.Words(turn)}");
                Assert.Equal(language, a.Model.Asked[^1].Scene.Language, "what the model is asked for");
            }
            Assert.Equal("en", Ask("ok").Language, "one that does not tell follows the conversation");
            // One asked for is kept, as before.
            Assert.Equal("Assistant.Say.Language", Ask("antworte auf Deutsch").Blocks[0].Text?.Key ?? "?", "said by Clipper");
            Assert.Equal("de", Ask("¿qué le falta a Mando?").Language, "until another one is asked for");
        });

        t.Add("assistant languages: Qwen 3.5 4B answers in English outside Spanish and English, says so with the model that does, and Clipper's texts stay in the screen's language (D296)", () =>
        {
            using var a = new AssistantTests.Talk(ability: null, converses: null);
            a.Use(ClipperEngine.PreviousRecommendedLlm);
            a.Model.Answer = (scene, _) => "ASKED: x\nABOUT other\n" + scene.Language switch { "es" => "Hola.", "en" => "Hello.", _ => "?" };
            AssistantTurnDto Ask(string question) { a.Engine.AskAssistant(a.Id, new AssistantAskRequest(question, a.Project)); return a.Wait(); }
            static bool Line(AssistantTurnDto turn, string language) => turn.Blocks.FirstOrDefault()?.Text is { Key: "Assistant.Say.LanguageModel", Values: { } values }
                && values["language"].Text == "Settings.Language.Name." + language && values["model"].Text == "Qwen 3.5 4B" && values["recommended"].Text!.StartsWith("Qwen4", StringComparison.Ordinal);
            // Clipper in German: its language does not change the answer's, only Clipper's own texts.
            a.Engine.SetLanguage("de");
            var german = Ask("Was fehlt Mando noch?");
            Assert.True(Line(german, "de") && AssistantTests.Words(german) == "Hello." && a.Model.Asked[^1].Scene.Language == "en", $"English, said so: {german.Blocks[0].Text?.Key} {AssistantTests.Words(german)}");
            Assert.Equal("de", german.Language, "Clipper's own texts, on the German screen");
            Assert.True(!Line(Ask("Und wie viele Clips hat Mando?"), "de"), "said once");
            // The guide's sections and the text over them are Clipper's.
            a.Model.Picks = _ => "1";
            var how = a.Ask("CANNOT how-to", "Wie exportiere ich die Bibliothek?");
            Assert.True(how.Language == "de" && how.Blocks[0].Text?.Key == "Assistant.Say.InGuide" && how.Blocks.Any(b => b.Guide is { Found: true, Links.Count: > 0 }), "the guide, on the German screen");
            a.Model.Answer = (scene, _) => "ASKED: x\nABOUT other\n" + scene.Language switch { "es" => "Hola.", "en" => "Hello.", _ => "?" };
            // Asked for, it says the same, without a way to Settings: changing Clipper's language would not help.
            var asked = Ask("réponds en français");
            Assert.True(asked.Blocks.Count == 1 && Line(asked, "fr") && asked.Language == "de", "asked for alone");
            var both = Ask("answer in Italian: what is missing?");
            Assert.True(Line(both, "it") && AssistantTests.Words(both) == "Hello.", "asked for with something else");
            // What it cannot do does not stay in the conversation: Spanish is still answered in Spanish.
            var spanish = Ask("¿qué le falta a Mando?");
            Assert.True(spanish.Language == "es" && AssistantTests.Words(spanish) == "Hola." && !Line(spanish, "it"), $"Spanish: {spanish.Language} {AssistantTests.Words(spanish)}");
            var english = Ask("what is missing?");
            Assert.True(english.Language == "en" && AssistantTests.Words(english) == "Hello." && !Line(english, "it"), "and English");
            Assert.True(Ask("contéstame en español").Blocks[0].Text?.Key == "Assistant.Say.Language" && Ask("what is missing?").Language == "es", "one it does answer in is kept, as before");
            // With the recommended one again, the same conversation is answered in the message's language; back with the 4B, it is said again.
            a.Engine.ForgetAssistantConversation(a.Id);
            Assert.True(Line(Ask("Was fehlt Mando noch?"), "de"), "a new conversation");
            a.Use(Qwen4);
            a.Model.Answer = (scene, _) => "ASKED: x\nABOUT other\n" + (scene.Language == "de" ? "Hallo." : "?");
            Assert.Equal("Hallo.", AssistantTests.Words(Ask("Was fehlt Mando noch?")), "Qwen4 answers in German");
            a.Use(ClipperEngine.PreviousRecommendedLlm);
            a.Model.Answer = (_, _) => "ASKED: x\nABOUT other\nHello.";
            Assert.True(Line(Ask("Was fehlt Mando noch?"), "de"), "the model changed: said again");
        });

        t.Add("assistant languages: «Revisión automática» asks first in the nine languages that do worse, by the message's own language (D296)", () =>
        {
            Assert.Equal("ar cs el fi fr nl pl sk th", string.Join(" ", Languages.Roster.Select(l => l.Code).Where(ModelLanguages.AsksFirst).Order(StringComparer.Ordinal)), "the nine");
            using var a = new AssistantTests.Talk(mode: AssistantModes.Auto);
            string[] off = ["noise reduction off"], on = ["noise reduction on"];
            AssistantCardDto Card(string question, string[] commands) => a.Card(a.Ask("DO\n" + string.Join("\n", commands), question));
            foreach (var (question, language) in new[]
                     {
                         ("Désactive la réduction du bruit dans ce projet", "fr"), ("Kun je de ruisonderdrukking uitzetten voor dit project?", "nl"), ("Wyłącz redukcję szumów w tym projekcie, proszę", "pl"),
                         ("Můžeš v tomto projektu vypnout potlačení šumu? Děkuji", "cs"), ("Môžeš v tomto projekte vypnúť potlačenie šumu? Ďakujem", "sk"), ("Voitko poistaa kohinanvaimennuksen käytöstä tässä projektissa?", "fi"),
                         ("Απενεργοποίησε τη μείωση θορύβου", "el"), ("أوقف تقليل الضوضاء في هذا المشروع", "ar"), ("ปิดการลดเสียงรบกวนในโปรเจกต์นี้", "th"),
                     })
            {
                Assert.Equal(language, AssistantTongue.Of(question, "es") ?? "?", question);
                Assert.True(Card(question, off) is { Open: true } card && card.Steps[0].State == AssistantStepState.Waiting && a.Settings.NoiseReductionOverride is null, $"{language}: on its card, nothing done");
            }
            Assert.True(Card("ok", off) is { Open: true }, "one that does not tell goes by the message before");
            Assert.True(a.Ask("DO\ndelete character \"Mando\"", "Supprime le personnage Mando").Blocks.Any(b => b.Text?.Key == "Assistant.Say.Delete"), "a deletion says what it says when everything asks");
            // The others, as before.
            Assert.True(a.Ended(Card("Schalte die Rauschunterdrückung in diesem Projekt aus", off).Id) is { Open: false } german && german.Steps[0].State == AssistantStepState.Done, "German goes by itself");
            Assert.True(a.Ended(Card("ok", on).Id) is { Open: false }, "and what follows it");
            Assert.True(a.Ended(Card("quita la reducción de ruido", off).Id) is { Open: false }, "Spanish");
            // The message's language, not the answer's.
            Assert.True(a.Ended(Card("contéstame en francés y pon la reducción de ruido", on).Id) is { Open: false }, "Spanish answered in French");
            Assert.True(Card("Désactive la réduction du bruit dans ce projet", off) is { Open: true }, "French, whatever it is answered in");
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
