using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>D307: «Buscar donde dicen su nombre»: how a name is found in what is said, which name of a character is looked for, the voice
/// that comes back near it first, and when the search is on: by itself until the voice is recognized, or as I set it.</summary>
static partial class VoiceTests
{
    static string? Found(string name, string text) => new SpokenName(name).In(text) is { } at ? text.Substring(at.Start, at.Length) : null;

    /// <summary>Files where Vega calls Brax, whose voice in the script is «Zed», and Zed answers; elsewhere Vega, Kit and Lin talk.</summary>
    static void AddCalls(World w, int files, string name = "Brax")
    {
        for (var f = 0; f < files; f++)
        {
            var lines = Script(24, 9, ("Vega", 2), ("Kit", 1), ("Lin", 1));
            for (var call = 0; call < 2; call++)
            {
                var at = 230 + call * 120;
                lines.Add(new Line(at, at + 1.6, $"{name}, come here at once {f}{call} said by Vega", "Vega"));
                lines.Add(new Line(at + 2.2, at + 4.2, $"I am coming, I am coming {f}{call} said by Zed", "Zed"));
                lines.Add(new Line(at + 5, at + 6.8, $"look at that {f}{call} said by {(call == 0 ? "Kit" : "Lin")}", call == 0 ? "Kit" : "Lin"));
            }
            w.AddFile("call" + f, lines);
        }
        w.WaitPrepared(files);
    }

    public static void RegisterNamed(TestRunner t)
    {
        t.Add("voices (D307): a name is found as whole words, whatever its case, accents, hyphens or script", () =>
        {
            Assert.Equal("BRAX", Found("Brax", "where is BRAX's hammer?"), "another case, a possessive");
            Assert.Equal("Brax", Found("Brax", "Braxton called Brax"), "never a part of a longer word");
            Assert.True(Found("Brax", "Braxton") is null && Found("Brax", "") is null && Found("Bo", "robot") is null, "part of a word is not the name");
            Assert.Equal("José", Found("Jose", "¡Ven aquí, José!"), "said with its accent");
            Assert.Equal("Jose", Found("José", "Come here, Jose!"), "said without it");
            Assert.Equal("Jose\u0301", Found("José", "¡Ven, Jose\u0301!"), "an accent written apart stays with its letter");
            Assert.Equal("Obi-Wan", Found("Obi Wan", "Help me, Obi-Wan."), "a hyphen for a space");
            Assert.Equal("K-9", Found("k 9", "Good dog, K-9"), "with a number");
            Assert.Equal("T’Pol", Found("T'Pol", "Subcommander T’Pol"), "another apostrophe");
            Assert.Equal("Зорн", Found("зорн", "Ну что, Зорн?"), "Cyrillic");
            Assert.True(Found("Зорн", "Зорновский") is null, "whole words in Cyrillic too");
            Assert.Equal("太郎", Found("太郎", "おい太郎、来い"), "Japanese has no spaces");
            Assert.Equal("철수", Found("철수", "철수야 이리 와"), "a Korean name with its particle");
            Assert.True(new SpokenName("¿?").Key.Length == 0 && Found("¿?", "¿Qué?") is null, "nothing to look for");
        });

        t.Add("voices (D307): the name looked for is the character's without its title, or the one that is said", () =>
        {
            static string Words(string name) => string.Join("|", SpokenName.Of(name).Select(n => n.Name));
            Assert.Equal("Zorn|Mr", Words("Mr. Zorn"), "the title last");
            Assert.Equal("Vega|Capitana", Words("Capitana Vega"), "a rank last");
            Assert.Equal("Brax|smith", Words("Brax the smith"), "without «the»");
            Assert.Equal("Lena|Orvik", Words("Lena Orvik"), "the first name first");
            Assert.Equal("Doctor", Words("Doctor"), "a title alone is the name");
            Assert.Equal("The", Words("The"), "a character called with a word that says nothing");
            Assert.True(NameSpelling.OneApart("orvik", "ordvik") && NameSpelling.OneApart("tarlom", "tarlon") && NameSpelling.OneApart("bar", "ba"), "one letter");
            Assert.True(!NameSpelling.OneApart("tarlon", "tarlon") && !NameSpelling.OneApart("tarlon", "torlan") && !NameSpelling.OneApart("ab", "abcd"), "none, or more than one");
        });

        t.Add("voices (D307): in every language, the help's example is what the search does: a name with its title is looked for without it", () =>
        {
            var folder = Path.Combine(LanguageTests.Root, "src", "CrossVoiceClipper.Desktop", "Localization");
            foreach (var code in Languages.Supported)
            {
                var catalog = System.Xml.Linq.XDocument.Load(Path.Combine(folder, code == Languages.English ? "Strings.resx" : $"Strings.{code}.resx")).Root!.Elements("data")
                    .ToDictionary(d => (string)d.Attribute("name")!, d => (string)d.Element("value")!);
                var quotes = catalog["Voices.Quote"].Split("{text}");
                var said = System.Text.RegularExpressions.Regex.Matches(catalog["Voices.Named.Hint"], $"{System.Text.RegularExpressions.Regex.Escape(quotes[0])}(.+?){System.Text.RegularExpressions.Regex.Escape(quotes[1])}")
                    .Select(m => m.Groups[1].Value.Trim()).ToList();
                Assert.Equal(2, said.Count, $"{code}: two names in {catalog["Voices.Named.Hint"]}");
                Assert.Equal(said[1], SpokenName.Of(said[0])[0].Name, $"{code}: what «{said[0]}» looks for");
            }
        });

        t.Add("voices (D307): the voice that answers when a character is called comes first among its suggestions, until it is recognized", () =>
        {
            using var w = new World();
            AddCalls(w, 3);
            var brax = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Ingeniero Brax"));
            Assert.True(brax.SearchesName && w.Voices().Voices.Single().SearchesName, "on by itself in a new character");
            var detail = w.Engine.GetVoice(w.Project, brax.Id);
            var named = detail.Named!;
            Assert.True(named is { On: true, ByHand: false, OwnNames: true, Mentions: 6, Items: 3 } && named.Names.SequenceEqual(["Brax"]),
                $"«Brax» said 6 times in 3 files: {string.Join(", ", named.Names)} {named.Mentions} {named.Items}");
            var first = detail.Suggestions[0];
            Assert.True(Says(first, "Zed") && first.Named is { Items: 3, Moments: 6 }, $"Zed's voice first, back in 3 files: {first.Text} {first.Named}");
            Assert.True(first.Named!.Text.Substring(first.Named.Start, first.Named.Length) == "Brax" && first.Named.StartMs < first.StartMs, "with the phrase that calls Brax");
            Assert.True(detail.Suggestions.Take(9).Count(s => Says(s, "Zed")) >= 3, "in turns with the other voices");
            Assert.True(detail.Suggestions.Select(s => s.Id).Distinct().Count() == detail.Suggestions.Count && detail.Suggestions.Count <= VoiceRules.NameLimit, "each phrase once");
            Assert.True(detail.Suggestions.All(s => s.Named!.PhraseId != s.Id), "a phrase does not name itself");

            // «No» to another voice takes it out of the search, with every phrase that sounds like it.
            var wrong = detail.Suggestions.First(s => !Says(s, "Zed"));
            w.Engine.SetPhraseLabel(w.Project, wrong.Id, new PhraseLabelRequest(PhraseLabelKind.Other, brax.Id, null));
            Assert.True(w.Engine.GetVoice(w.Project, brax.Id).Suggestions.All(s => Speaker(s) != Speaker(wrong)), $"nothing more of {Speaker(wrong)}");

            // One reference: what sounds like it first, then what is near the name.
            w.Engine.SetPhraseLabel(w.Project, first.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, brax.Id, null));
            detail = w.Engine.GetVoice(w.Project, brax.Id);
            Assert.True(detail.Named!.On && detail.Suggestions[0] is { Named: null, Similarity: not null } && Says(detail.Suggestions[0], "Zed"), "a phrase like the reference first");
            Assert.True(detail.Suggestions.Any(s => s.Named is not null) && detail.Suggestions.Select(s => s.Id).Distinct().Count() == detail.Suggestions.Count, "then those near the name, each once");

            // With three it turns itself off.
            foreach (var s in detail.Suggestions.Where(s => Says(s, "Zed")).Take(2).ToList())
                w.Engine.SetPhraseLabel(w.Project, s.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, brax.Id, null));
            detail = w.Engine.GetVoice(w.Project, brax.Id);
            Assert.True(detail.Voice is { References: 3, SearchesName: false } && detail.Named is { On: false, ByHand: false, Mentions: 0 } && detail.Suggestions.All(s => s.Named is null),
                "recognized: the search is off by itself");
            // Without one of them it is on again.
            w.Engine.SetPhraseLabel(w.Project, first.Id, new PhraseLabelRequest(null, null, null));
            Assert.True(w.Engine.GetVoice(w.Project, brax.Id).Named is { On: true, ByHand: false }, "two references: on again");
        });

        t.Add("voices (D307): another character's voice does not come near the name, but one that only resembles it does", () =>
        {
            using var w = new World();
            AddCalls(w, 3);
            var vega = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Vega"));
            Confirm(w, vega.Id, "Vega", 3);
            var brax = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Brax"));
            var suggestions = w.Engine.GetVoice(w.Project, brax.Id).Suggestions;
            Assert.True(suggestions.Count > 0 && suggestions.All(s => Speaker(s) != "Vega"), "nothing of Vega, already recognized");
            Assert.True(Says(suggestions[0], "Zed"), "Zed first");
            // Vega's strictness is so loose that recognition gives Vega whatever is a little alike: Zed still comes.
            w.Engine.SetVoiceStrictness(w.Project, vega.Id, new VoiceStrictnessRequest(ProcessingLimits.MinSimilarityLow, ProcessingLimits.MarginLow));
            Assert.True(Says(w.Engine.GetVoice(w.Project, brax.Id).Suggestions[0], "Zed"), "Zed first with a loose Vega too");
        });

        t.Add("voices (D307): the search stays as I set it, and asking for what it does by itself leaves it to itself", () =>
        {
            using var w = new World();
            AddCalls(w, 2);
            var brax = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Brax"));
            VoiceNamedDto Set(bool? on, params string[]? names)
            {
                w.Engine.SetVoiceNamed(w.Project, brax.Id, new VoiceNamedRequest(on, names));
                return w.Engine.GetVoice(w.Project, brax.Id).Named!;
            }
            Assert.True(Set(false, null) is { On: false, ByHand: true } && w.Engine.GetVoice(w.Project, brax.Id).Suggestions.Count == 0, "turned off: no suggestions near the name");
            Assert.True(Set(true, null) is { On: true, ByHand: false }, "on again is what it does by itself");
            Set(false, null);
            Confirm(w, brax.Id, "Zed", 3);
            Assert.True(w.Engine.GetVoice(w.Project, brax.Id).Named is { On: false, ByHand: true }, "off by hand and recognized: still off");
            Assert.True(Set(true, null) is { On: true, ByHand: true }, "on by hand with its voice recognized");
            Assert.True(w.Engine.GetVoice(w.Project, brax.Id).Suggestions.All(s => !Says(s, "Zed") || s.Named is null || s.Label is null), "nothing already confirmed");
            Assert.True(Set(false, null) is { On: false, ByHand: false }, "off is what it does by itself now");

            Assert.True(Set(true, " Zorn ", "brax", "Brax", "") is { OwnNames: false, Mentions: 4 } set && set.Names.SequenceEqual(["Zorn", "brax"]), "two names, each once");
            Assert.True(Set(null, "Zorn") is { Mentions: 0, Items: 0 }, "nobody says it");
            Assert.True(w.Engine.GetVoice(w.Project, brax.Id).Suggestions.All(s => s.Named is null), "so nothing comes near it");
            Assert.Fails(ErrorCodes.VoiceNameTooLong, () => Set(null, new string('x', 41)));
            Assert.Fails(ErrorCodes.InvalidRequest, () => Set(null, "one", "two", "three", "four", "five", "six"));
            Assert.Fails(ErrorCodes.VoiceNotFound, () => w.Engine.SetVoiceNamed(w.Project, Guid.NewGuid(), new VoiceNamedRequest(true, null)));
            Assert.True(ProjectStore.ReadVoices(w.ProjectFolder).Voices.Single() is { NamedOn: true, NamedWords: ["Zorn"] }
                && ProjectStore.ReadVoiceList(w.ProjectFolder).Single() is { NamedOn: true, NamedWords: ["Zorn"] }, "kept in the project");
            Assert.True(Set(null) is { OwnNames: true, On: true } own && own.Names.SequenceEqual(["Brax"]), "no names: its own again");
        });

        t.Add("voices (D307): a name written with one letter less than it is said is found all the same", () =>
        {
            using var w = new World();
            AddCalls(w, 5, "Ordvik");
            var orvik = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Dr. Orvik"));
            var named = w.Engine.GetVoice(w.Project, orvik.Id).Named!;
            Assert.True(named.Names.SequenceEqual(["Ordvik"]) && named is { OwnNames: true, Mentions: 10 }, $"«Ordvik», said 10 times: {string.Join(", ", named.Names)} {named.Mentions}");
            // What I write is looked for as it is.
            w.Engine.SetVoiceNamed(w.Project, orvik.Id, new VoiceNamedRequest(null, ["Orvik"]));
            Assert.Equal(0, w.Engine.GetVoice(w.Project, orvik.Id).Named!.Mentions, "only what I wrote");
        });

        t.Add("voices (D307): a title or an everyday word is looked for only when nothing better of the name is said", () =>
        {
            using var w = new World();
            AddCalls(w, 5, "Ordvik");
            w.AddFile("ward", [.. Enumerable.Range(0, 24).Select(i => new Line(5 + i * 9, 7 + i * 9, $"yes Doctor, I will be there {i} said by {(i % 2 == 0 ? "Kit" : "Lin")}", i % 2 == 0 ? "Kit" : "Lin"))]);
            w.WaitPrepared(6);
            string Looked(string character)
            {
                var named = w.Engine.GetVoice(w.Project, w.Engine.AddVoice(w.Project, new VoiceCreateRequest(character)).Id).Named!;
                return $"{string.Join("|", named.Names)} {named.Mentions}";
            }
            Assert.Equal("Ordvik 10", Looked("Doctor Orvik"), "the name a letter away, though people say «Doctor»");
            Assert.Equal("Ordvik 10", Looked("Will Ordvik"), "not every «will»");
            Assert.Equal("Doctor 24", Looked("The Doctor"), "a character called by the title");
            Assert.Equal("Will 24", Looked("Will"), "nothing else to look for");
            Assert.Equal("Zorn 0", Looked("Zorn"), "nobody says it");
        });

        t.Add("voices (D307): around each name, up to 4 phrases before and 4 after, within 20 s and of 1 to 7 s, and not of the voice that says it", () =>
        {
            var item = Guid.NewGuid();
            var random = new Random(307);
            float[] Voice() => VoiceMath.Normalize([.. Enumerable.Range(0, 32).Select(_ => (float)(random.NextDouble() - 0.5))]);
            PhraseRecord Said(double start, double length, string text, int? group = null) => new($"p{start}", item, (long)(start * 1000), (long)((start + length) * 1000), text, 1, Voice(), false, group, null);
            List<string> Near(params PhraseRecord[] phrases)
            {
                IReadOnlyList<IReadOnlyList<PhraseRecord>> files = [phrases];
                return [.. NearName.Cards(files, NearName.Mentions(files, [new SpokenName("Brax")]), p => p.DurationMs is >= 1000 and <= 7000, _ => true, 24).Select(c => c.Phrase.Text).Order(StringComparer.Ordinal)];
            }
            var around = Enumerable.Range(0, 12).Select(i => Said(100 + i * 3, 2, i == 6 ? "Brax!" : $"line {i:00}")).ToArray();
            Assert.Equal("line 02|line 03|line 04|line 05|line 07|line 08|line 09|line 10", string.Join("|", Near(around)), "4 on each side");
            Assert.Equal("in reach", string.Join("|", Near(Said(10, 2, "too early"), Said(40, 2, "Brax!"), Said(61, 2, "in reach"), Said(63.5, 2, "too late"))), "within 20 s");
            Assert.Equal("long enough", string.Join("|", Near(Said(40, 2, "Brax!"), Said(43, 0.5, "short"), Said(44, 2, "long enough"), Said(47, 8, "too long"))), "of 1 to 7 s");
            Assert.Equal("coming", string.Join("|", Near(Said(40, 2, "Brax, come here", 1), Said(43, 2, "at once", 1), Said(46, 2, "coming", 2))), "who says the name is not the one called");
        });

        t.Add("storage: a project from before the search near the name reads without it, and keeps its characters when it is updated (D307)", () =>
        {
            using var temp = new TempDir();
            var folder = temp.Sub("Patrulla");
            Directory.CreateDirectory(folder);
            var id = Guid.NewGuid();
            using (var connection = ProjectStore.OpenForTests(folder))
            {
                SqliteStore.Migrate(connection, [.. ProjectStore.Migrations.Where(m => m.Version < 14)], "project");
                SqliteStore.Execute(connection, $"INSERT INTO voices (id, name, position, created_utc) VALUES ('{id:D}', 'Brax', 0, '2026-12-10T10:00:00.0000000+00:00');");
            }
            Assert.True(ProjectStore.ReadVoiceList(folder).Single() is { Name: "Brax", NamedOn: null, NamedWords: null }
                && ProjectStore.ReadVoices(folder).Voices.Single() is { Name: "Brax", NamedOn: null }, "read as it was");
            ProjectStore.SetVoiceNamed(folder, id, false, ["Zorn"]);
            Assert.True(ProjectStore.ReadVoiceList(folder).Single() is { Name: "Brax", NamedOn: false, NamedWords: ["Zorn"] }, "updated with the first change");
        });
    }
}
