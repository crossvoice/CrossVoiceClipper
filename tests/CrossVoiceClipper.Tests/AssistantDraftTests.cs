using System.Text.Json;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>M6.1 (D255): a template from a pasted list. The language model is a fake that writes what the schemas and the grammars allow.</summary>
static class AssistantDraftTests
{
    /// <summary>What a model would answer to each request of a draft: one category for each line of the text, no suggestion for any, and texts made of its name.</summary>
    public static string Written(AssistantForm form)
    {
        var user = form.Messages[1].Content;
        switch (form.Kind)
        {
            case AssistantForm.List:
                var text = user.Contains("\nThe text:\n") ? user[(user.IndexOf("\nThe text:\n", StringComparison.Ordinal) + 11)..] : user;
                return JsonSerializer.Serialize(new { categories = text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).Select(l => new { name = l.Split(':')[0], about = $"The speaker does {l}.", kind = "speech", sound_groups = Array.Empty<string>() }) });
            case AssistantForm.Match:
                return "NAME: Shooter\n" + string.Join('\n', Regex.Matches(user, @"^(\d+)\. ", RegexOptions.Multiline).Select(m => m.Groups[1].Value + " none"));
            case AssistantForm.Texts:
                var name = JsonDocument.Parse(user[user.IndexOf('{')..]).RootElement.GetProperty("name").GetString()!;
                return JsonSerializer.Serialize(new
                {
                    kind = "speech", sound_groups = Array.Empty<string>(),
                    en = new { definition = $"The speaker {name} one way or another.", examples = new[] { $"{name} first.", $"{name} second.", $"{name} third." }, exclude = "Does not include anything else." },
                });
            case AssistantForm.Spanish:
                var english = JsonDocument.Parse(user).RootElement;
                return JsonSerializer.Serialize(new { definition = "ES " + english.GetProperty("definition").GetString(), examples = english.GetProperty("examples").EnumerateArray().Select(e => "ES " + e.GetString()), exclude = "ES " + english.GetProperty("exclude").GetString() });
            default:
                return "NO";
        }
    }
}

static partial class AssistantTests
{
    const string Shooter = "saludo\nrecargando\nenemigo a la vista\nretirada";

    /// <summary>Asks for a template with a pasted text, and gives the finished turn; its texts may still be being written.</summary>
    static AssistantTurnDto Paste(Talk a, string text = Shooter, string message = "Crea una plantilla con esto")
    {
        a.Model.Answer = (_, _) => "ASKED: a template from a list\nCANNOT pasted list\n";
        a.Engine.AskAssistant(a.Id, new AssistantAskRequest(message, null, AssistantPages.Categories, Pasted: text));
        return a.Wait();
    }

    static AssistantDraftDto? DraftIn(Talk a, Guid? talk = null) => a.Engine.GetAssistantConversation(talk ?? a.Id).Turns.SelectMany(t => t.Blocks).Select(b => b.Draft).SingleOrDefault(d => d is not null);

    static AssistantDraftDto Drafted(Talk a)
    {
        AssistantDraftDto? draft = null;
        a.S.WaitUntil(() => (draft = DraftIn(a)) is { Writing: false }, "the draft written");
        return draft!;
    }

    static AssistantDraftCategoryDto Row(AssistantDraftDto draft, string name) => draft.Categories.Single(c => c.Name == name);
    static IReadOnlyList<string> Keys(AssistantTurnDto turn) => [.. turn.Blocks.Where(b => b.Text is not null).Select(b => b.Text!.Key)];
    static string States(AssistantDraftDto draft) => string.Join(", ", draft.Categories.Select(c => c.State));

    /// <summary>The fake's own answers, but for what <paramref name="other"/> gives.</summary>
    static Func<AssistantForm, string> Fills(Func<AssistantForm, string?> other) => form => other(form) ?? AssistantDraftTests.Written(form);

    static string Listed(params (string Name, string Kind, string[] Sounds)[] items) => JsonSerializer.Serialize(new { categories = items.Select(i => new { name = i.Name, about = "The speaker does it.", kind = i.Kind, sound_groups = i.Sounds }) });
    static string Texts(string definition, string[]? examples = null, string kind = "speech", string[]? sounds = null) =>
        JsonSerializer.Serialize(new { kind, sound_groups = sounds ?? [], en = new { definition, examples = examples ?? ["One line.", "Two lines.", "Three lines."], exclude = "Does not include anything else." } });

    static string UserOf(AssistantForm form) => form.Messages[1].Content;
    static bool About(AssistantForm form, string category) => form.Kind == AssistantForm.Texts && UserOf(form).Contains($"\"name\":\"{category}\"", StringComparison.Ordinal);

    static void Refused(Action action, string code, string what, string? reason = null)
    {
        try { action(); }
        catch (ClipperException ex) when (ex.Code == code && (reason is null || ex.Args.GetValueOrDefault("reason") == reason)) { return; }
        throw new Exception($"{what}: expected {code} {reason}");
    }

    public static void RegisterDraft(TestRunner t)
    {
        // ------------------------------------------------------------------ from the list to the draft

        t.Add("assistant draft: a pasted list becomes rows with its names, written one by one, and no template changes", () =>
        {
            using var a = new Talk(extracted: false);
            var before = a.Engine.ListTemplates();
            var gate = new TaskCompletionSource();
            a.Model.FillGate = f => f.Kind == AssistantForm.Texts ? gate.Task : null;
            var turn = Paste(a, "  saludo\r\nrecargando: avisa de que recarga\n\nretirada  ");
            Assert.True(turn is { State: AssistantTurnState.Done, PastedLines: 3, Question: "Crea una plantilla con esto", Language: "es" }, "the question with its text apart");
            const string Text = "saludo\nrecargando: avisa de que recarga\n\nretirada";
            Assert.Equal(Text, a.Engine.GetAssistantPasted(a.Id, turn.Id).Text, "«Ver»");
            var asked = a.Model.Asked.Single().Question;
            Assert.True(asked.StartsWith("Crea una plantilla con esto\n\n[They pasted a text with it, 3 lines:]\nsaludo\n", StringComparison.Ordinal), "the first request sees what came with it: " + asked);
            var list = a.Model.Filled.Single(f => f.Kind == AssistantForm.List);
            Assert.True(list.Schema is not null && UserOf(list).EndsWith("The text:\n" + Text, StringComparison.Ordinal), "the whole text goes to the list's own request");
            // «saludo» and «retirada» are names of Clipper's own suggestions, so nothing about them is asked.
            a.S.WaitUntil(() => Row(DraftIn(a)!, "recargando").State == AssistantDraftState.Writing, "writing");
            var draft = DraftIn(a)!;
            Assert.Equal("Ready, Writing, Ready", States(draft), "the rows are there from the start");
            Assert.True(draft is { Name: "Shooter", Writing: true, Done: 0, Ready: 2 } && Row(draft, "saludo").Text.Definition.StartsWith("Iniciar el contacto", StringComparison.Ordinal), "a suggestion's own texts, in the language asked");
            Assert.True(turn.Blocks[0].Text is { Key: "Assistant.Draft.Found" } said && said.Values!["known"].Text == "2" && said.Count == 1, "what came out of it");
            gate.SetResult();
            draft = Drafted(a);
            var written = Row(draft, "recargando");
            Assert.True(written is { State: AssistantDraftState.Ready, On: true, From.Key: "Assistant.Draft.From.Model" } && written.Text.Definition == "ES The speaker recargando one way or another." && written.Text.Examples.Count == 3, "written in English and then in Spanish");
            Assert.True(draft is { Ready: 3, Left: 0, ErrorReason: null } && draft.Categories.All(c => c.Looks.Count == 0), "ready");
            var shared = a.Model.Filled.Single(f => f.Kind == AssistantForm.Texts);
            Assert.True(shared.Messages[0].Content.Contains("- saludo (speech): ") && shared.Messages[0].Content.Contains("- retirada (speech): ") && shared.Temperature == 0.7, "one request for the new one, told apart from the others");
            Assert.True(a.Model.Filled.Single(f => f.Kind == AssistantForm.Spanish) is { Temperature: 0.2 } spanish && UserOf(spanish).Contains("The speaker recargando"), "the Spanish from the English");
            Assert.Equal(JsonSerializer.Serialize(before), JsonSerializer.Serialize(a.Engine.ListTemplates()), "nothing reached the templates");
        });

        t.Add("assistant draft: a list typed in the box is one too, and the model says which suggestion covers each", () =>
        {
            using var a = new Talk(extracted: false);
            a.Model.Fills = Fills(f => f.Kind switch
            {
                AssistantForm.List => Listed(("decir hola a todos", "speech", []), ("risotadas", "sound", ["laughter"]), ("munición", "speech", []), ("saludos varios", "speech", [])),
                AssistantForm.Match => "NAME: Taberna\n1 hello same\n2 laugh same\n3 need_weapon wider\n4 hello same",
                _ => null,
            });
            a.Model.Answer = (_, _) => "ASKED: x\nCANNOT pasted list\n";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("hazme una plantilla con: decir hola a todos, risotadas, munición y saludos varios"));
            a.Wait();
            var draft = Drafted(a);
            Assert.True(UserOf(a.Model.Filled.First(f => f.Kind == AssistantForm.List)).StartsWith("hazme una plantilla con:", StringComparison.Ordinal), "the question is the text");
            Assert.Equal("Taberna", draft.Name, "its name");
            Assert.Equal("decir hola a todos Suggestion, risotadas Suggestion, munición Model, saludos varios Model", string.Join(", ", draft.Categories.Select(c => c.Name + " " + c.From!.Key.Split('.')[^1])), "only the same lines, and a suggestion once");
            Assert.True(Row(draft, "risotadas") is { Kind: "sound" } laugh && laugh.SoundGroups.SequenceEqual(["laughter"]), "a sound with its group");
        });

        t.Add("assistant draft: a suggestion of another kind is not taken, and neither is one that does not exist", () =>
        {
            IReadOnlyList<ListedCategory> items = [new("reír sin parar", CategoryKinds.Sound, ["laughter"], ""), new("b", CategoryKinds.Speech, [], "")];
            var all = CategorySuggestions.All.Suggestions;
            var (name, matches) = TemplateWriter.ReadMatch("NAME: «Mi lista»\n1 hello same\n2 nothing same\n9 yes same\nrubbish", items, all, new CategorySuggestionDto?[2]);
            Assert.True(name == "Mi lista" && matches.All(m => m is null), "no match");
            var grammar = TemplateWriter.MatchForm("x", "es", items, all).Grammar!;
            Assert.True(grammar.Contains("\"1 \" match \"\\n\" \"2 \" match", StringComparison.Ordinal) && all.All(s => grammar.Contains($"\"{s.Id}\"")), "a line for each category, and every suggestion");
        });

        t.Add("assistant draft: names are made valid and unique, and the row says so", () =>
        {
            Assert.Equal("quién va", DraftRules.Clean(" quién/va?."), "what a file cannot have");
            Assert.Equal("a b", DraftRules.Clean("a\t:\"b\"..."), "signs and spaces");
            Assert.Equal("CON 1", DraftRules.Clean("CON"), "Windows' own names");
            Assert.Equal("Mumble|Risa (corta)", DraftRules.Clean("Mumble (what he says to himself when nothing is going on)") + "|" + DraftRules.Clean("Risa (corta)"), "explained in the same line, only when it does not fit");
            Assert.True(DraftRules.Clean("Cuando le preguntan por su familia y se pone triste al recordarla") is { Length: <= 40 } cut && "Cuando le preguntan por su familia y se pone triste".StartsWith(cut, StringComparison.Ordinal) && !cut.EndsWith(' '), "cut at a word");
            Assert.Equal(39, DraftRules.Clean(new string('a', 39) + "😀😀").Length, "never half a character");
            Assert.Equal("Risa 3", DraftRules.Unique("Risa", ["risa", "RISA 2"]), "numbered, ignoring case");
            Assert.Equal(40, DraftRules.Unique(new string('b', 40), [new string('b', 40)]).Length, "with room for its number");
            using var a = new Talk(extracted: false);
            a.Model.Fills = Fills(f => f.Kind == AssistantForm.List ? Listed(("¿Dónde/estás?", "speech", []), ("dónde estás", "speech", []), ("Risa", "sound", []), ("¡RISA!", "sound", []), ("???", "speech", []), ("Cuando le preguntan por su familia y se pone triste", "speech", [])) : null);
            Paste(a);
            var draft = Drafted(a);
            Assert.Equal("¿Dónde estás|Risa|The speaker does it|Cuando le preguntan por su familia y se", string.Join('|', draft.Categories.Select(c => c.Name)), "the same name twice is one category");
            Assert.True(draft.Categories[3].Looks.Any(l => l.Key == "Assistant.Draft.Look.Renamed" && l.Values!["listed"].Text == "Cuando le preguntan por su familia y se pone triste"), "why it is not as in the list");
            Assert.True(draft.Categories[0].Looks.All(l => l.Key != "Assistant.Draft.Look.Renamed"), "one that only lost a sign is not worth a look");
        });

        t.Add("assistant draft: more than 40 categories are cut, a long text goes in parts, and one without any says so", () =>
        {
            using var a = new Talk(extracted: false);
            a.Model.Context = 4096;
            var lines = Enumerable.Range(1, 60).Select(i => $"category {i}: " + new string('w', 90)).ToList();
            Paste(a, string.Join('\n', lines));
            var draft = Drafted(a);
            Assert.True(a.Model.Filled.Count(f => f.Kind == AssistantForm.List) == 2 && draft.Categories.Count == 40 && draft.Notes.Any(n => n.Key == "Assistant.Draft.Note.More"), "the first 40, from both parts");
            a.Engine.DiscardDraft(a.Id, draft.Id);
            // With room for the whole text in one request, the list still says that there were more.
            a.Model.Context = 8192;
            Paste(a, string.Join('\n', Enumerable.Range(1, 60).Select(i => $"category {i}")));
            draft = Drafted(a);
            Assert.True(draft.Categories.Count == 40 && draft.Notes.Single(n => n.Key == "Assistant.Draft.Note.More").Values!["max"].Text == "40", "the first 40 of one request");
            a.Engine.DiscardDraft(a.Id, draft.Id);
            a.Model.Cut = f => f.Kind == AssistantForm.List;
            Paste(a, "uno\ndos\ntres");
            Assert.Equal("3", Drafted(a).Notes.Single(n => n.Key == "Assistant.Draft.Note.More").Values!["max"].Text, "an answer cut at its limit says how many came in");
            Assert.True(TemplateWriter.Parts(new string('x', 9000), 4096) is { Count: 3 } parts && parts.Sum(p => p.Length) == 9000, "nothing of a text without lines is lost");
            Assert.Equal(1, TemplateWriter.Parts(string.Join('\n', lines)[..5000], 8192).Count, "whole with room for it");
            var page = string.Join("\n\n", Enumerable.Range(1, 9).Select(i => $"Heading {i}\n" + new string('l', 700)));
            Assert.True(TemplateWriter.Parts(page, 4096) is { Count: 2 } sections && sections.All(p => p.StartsWith("Heading ", StringComparison.Ordinal)) && string.Join("\n\n", sections) == page, "a heading stays with what is under it");
            using var b = new Talk(extracted: false);
            b.Model.Fills = Fills(f => f.Kind == AssistantForm.List ? "{\"categories\": []}" : null);
            Assert.Equal("Assistant.Draft.None", Keys(Paste(b)).Single(), "nothing to make a template of");
            Assert.True(DraftIn(b) is null, "no draft");
        });

        t.Add("assistant draft: an answer cut or with spaces is read, an unreadable one is asked again", () =>
        {
            Assert.Equal(1, TemplateWriter.ReadList("{\n  \"categories\": [\n    {\"name\": \"a\", \"about\": \"x\", \"kind\": \"speech\", \"sound_groups\": []}\n  ]\n}")!.Count, "with spaces");
            Assert.Equal("a|b", string.Join('|', TemplateWriter.ReadList("{\"categories\":[{\"name\":\"a\",\"about\":\"x\",\"kind\":\"speech\",\"sound_groups\":[\"laughter\"]},{\"name\":\"b\",\"about\":\"y\",\"kind\":\"sound\",\"sound_groups\":[\"screams\",\"laughter\"]},{\"name\":\"c\",\"abo")!.Select(c => c.Name)), "cut at its limit");
            Assert.True(TemplateWriter.ReadList("sorry") is null && TemplateWriter.ReadList("[]") is null, "not a list");
            using var a = new Talk(extracted: false);
            var times = 0;
            a.Model.Fills = Fills(f => f.Kind == AssistantForm.List && ++times < 3 ? "no" : null);
            Paste(a);
            Assert.True(Drafted(a).Categories.Count == 4 && times == 3, "the third time");
            using var b = new Talk(extracted: false);
            b.Model.Fills = Fills(f => f.Kind == AssistantForm.List ? "no" : null);
            Assert.True(Paste(b) is { State: AssistantTurnState.Failed, ErrorReason: "unreadable" }, "it fails as a question does");
        });

        // ------------------------------------------------------------------ the texts

        t.Add("assistant draft: what is wrong with a text is asked again, with why", () =>
        {
            string? Wrong(string answer, string source = "") => TemplateWriter.WrongTexts(TemplateWriter.ReadTexts(answer)!, source, [("other", new CategoryTextDto("The speaker waves at somebody far away.", [], ""))]);
            Assert.True(Wrong(Texts("The speaker greets.")) is null, "nothing wrong");
            Assert.True(Wrong(Texts("The speaker greets and")) is { } cut && cut.Contains("not a finished sentence"), "cut");
            Assert.True(Wrong(Texts("The speaker greets.", ["Hi.", "hi.", "Hello."])) is not null, "two the same");
            Assert.True(Wrong(Texts("The speaker greets.", kind: "sound")) is not null, "a sound without saying which");
            Assert.True(TemplateWriter.ReadTexts(Texts("The speaker greets.", sounds: ["laughter"])) is { Kind: "speech", Sounds.Count: 0 } && TemplateWriter.ReadTexts(Texts("The speaker greets.", kind: "speechOrSound")) is { Kind: "speech" }
                && TemplateWriter.ReadTexts(Texts("The speaker greets.", kind: "speechOrSound", sounds: ["laughter"])) is { Kind: "speechOrSound", Sounds.Count: 1 }, "a phrase has no sounds, and «phrase or sound» without one is a phrase");
            Assert.True(Wrong(Texts("The speaker waves at somebody far away.")) is { } same && same.Contains("«other»"), "the definition of another");
            Assert.True(Wrong(Texts("The speaker greets.", ["[a y弹]", "Hi.", "Hello."])) is { } odd && odd.Contains('弹'), "a letter that is not of the language");
            Assert.True(Wrong(Texts("The speaker greets.", [new string('a', 120), "Hi.", "Hello."])) is not null, "an example that fills its room");
            Assert.True(TemplateWriter.ReadTexts(Texts("The speaker greets.", ["[A long scream.", "[A gasp]", "Hello."]))!.Text.Examples.SequenceEqual(["[A long scream]", "[A gasp]", "Hello."]), "a described sound's bracket is closed");
            const string Source = "Al verte: «Por fin llegas, ya pensaba que no venías nunca.»";
            Assert.True(TemplateWriter.Copies("¡Por fin llegas! Ya pensaba que no venías.", Source) && !TemplateWriter.Copies("Ya pensaba que no venías.", Source) && !TemplateWriter.Copies("Pensaba que no llegarías nunca, ya ves.", Source), "more than five words in a row");
            Assert.True(TemplateWriter.WrongSpanish(new CategoryTextDto("El hablante saluda.", ["Por fin llegas, ya pensaba que no venías.", "Hola.", "Buenas."], "Quedan fuera las despedidas."), Source) is not null, "in Spanish too");
            var kept = TemplateWriter.Kept(new CategoryTextDto("The speaker greets. And also, when", ["Por fin llegas, ya pensaba que no venías.", "Hi.", "hi."], "Does not include goodbyes, nor"), Source);
            Assert.True(kept.Definition == "The speaker greets." && kept.Examples.SequenceEqual(["Hi."]) && kept.Exclude == "Does not include goodbyes.", "what stays in the end is whole and copies nothing: " + kept.Exclude);
        });

        t.Add("assistant draft: a text corrected at the second time, one kept as well as it can be, and one that fails alone", () =>
        {
            using var a = new Talk(extracted: false);
            a.Model.Fills = Fills(f => About(f, "recargando") && f.Messages.Count == 2 ? Texts("The speaker reloads and")
                : About(f, "enemigo a la vista") ? Texts("The speaker sees an enemy.", kind: "sound") : About(f, "tiros") ? "{}" : null);
            Paste(a, "recargando\nenemigo a la vista\ntiros\nracha");
            var draft = Drafted(a);
            var again = a.Model.Filled.First(f => About(f, "recargando") && f.Messages.Count == 4);
            Assert.True(again.Messages[2].Role == "assistant" && again.Messages[3].Content == "Correct the previous response: en definition is not a finished sentence; write it shorter", "told what was wrong");
            Assert.True(Row(draft, "recargando") is { State: AssistantDraftState.Ready } ok && ok.Text.Definition.EndsWith("one way or another.", StringComparison.Ordinal), "corrected");
            Assert.True(Row(draft, "enemigo a la vista") is { State: AssistantDraftState.Ready, Kind: "sound" } sound && sound.Looks.Single().Key == "Assistant.Draft.Look.NoSound", "a sound without saying which is worth a look");
            Assert.True(Row(draft, "tiros") is { State: AssistantDraftState.Failed } failed && failed.Looks.Single().Key == "Assistant.Draft.Look.Failed" && Row(draft, "racha").State == AssistantDraftState.Ready, "one that fails does not stop the others");
            Assert.True(draft is { Left: 1, Ready: 3, ErrorReason: null }, "one left to write");
        });

        t.Add("assistant draft: two definitions that nearly say the same name each other; two of Clipper's own do not", () =>
        {
            Assert.True(DraftRules.Overlap("The speaker announces that their ultimate ability is fully charged and ready to use.", "The speaker announces that their ultimate ability is nearly charged, almost ready to use.") >= DraftRules.Near, "nearly the same");
            Assert.True(DraftRules.Overlap("The speaker greets someone, welcomes them or says hello.", "The speaker says goodbye, takes their leave or announces they are going.") < DraftRules.Near, "two others");
            Assert.True(DraftRules.Overlap("", "") == 0, "nothing to compare");
            using var a = new Talk(extracted: false);
            a.Model.Fills = Fills(f => About(f, "definitiva lista") ? Texts("The speaker says their strongest ability is charged and ready.") : About(f, "definitiva casi lista") ? Texts("The speaker says their strongest ability is nearly charged and ready soon.") : null);
            Paste(a, "definitiva lista\ndefinitiva casi lista\nizquierda\nderecha");
            var draft = Drafted(a);
            Assert.True(Row(draft, "definitiva lista").Looks.Single() is { Key: "Assistant.Draft.Look.Near" } near && near.Values!["name"].Text == "definitiva casi lista", "it names the other");
            Assert.True(Row(draft, "izquierda") is { Looks.Count: 0, From.Key: "Assistant.Draft.From.Suggestion" } && Row(draft, "derecha").Looks.Count == 0, "told apart by hand");
            a.Engine.ChangeDraftCategory(a.Id, draft.Id, Row(draft, "definitiva casi lista").Id, new AssistantDraftCategoryRequest(On: false));
            Assert.Equal(0, Row(DraftIn(a)!, "definitiva lista").Looks.Count, "without the other one marked there is nothing to look at");
        });

        // ------------------------------------------------------------------ stopping, going on, writing again

        t.Add("assistant draft: «Parar» keeps what is written, the rest is written later, and a question goes in between", () =>
        {
            using var a = new Talk(extracted: false);
            a.Model.Turn = new LlmTurn();
            var gate = new TaskCompletionSource();
            a.Model.FillGate = f => About(f, "dos") ? gate.Task : null;
            Paste(a, "uno\ndos\ntres");
            a.S.WaitUntil(() => DraftIn(a) is { Done: 1 } d && Row(d, "dos").State == AssistantDraftState.Writing, "the first one written");
            Assert.True(DraftIn(a) is { Writing: true, Ready: 1 } && a.Engine.IsWorking && DraftIn(a)!.Total == 3, "it is work, the one going on included");
            Refused(() => a.Engine.CreateFromDraft(a.Id, DraftIn(a)!.Id), ErrorCodes.AssistantNotReady, "not while it is written", "writing");
            a.Engine.StopDraft(a.Id, DraftIn(a)!.Id);
            var draft = Drafted(a);
            Assert.Equal("Ready, Waiting, Waiting", States(draft), "stopped");
            Assert.True(draft is { Left: 2, Ready: 1, Done: 0, Total: 0 }, "two left");
            // The next writing holds at its first request; the question waits for that one alone.
            gate = new TaskCompletionSource();
            a.Engine.WriteDraft(a.Id, draft.Id, new AssistantDraftWriteRequest());
            a.S.WaitUntil(() => a.Model.Filled.ToList().Count(f => About(f, "dos")) == 2, "it goes on where it was");
            a.Model.Answer = (_, _) => "ASKED: x\nABOUT other\nHola.";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("hola"));
            gate.SetResult();
            Assert.Equal("Hola.", Words(a.Wait()), "answered");
            Assert.True(Drafted(a).Categories.All(c => c.State == AssistantDraftState.Ready), "and all written");
            Assert.True(a.Engine.GetAssistantConversation(a.Id).Turns[0].Blocks.Any(b => b.Draft is not null), "the draft stays in its answer");
        });

        t.Add("assistant draft: one is written again with my words, and stopped keeps its texts", () =>
        {
            using var a = new Talk(extracted: false);
            Paste(a, "saludo\nracha");
            var draft = Drafted(a);
            a.Engine.WriteDraft(a.Id, draft.Id, new AssistantDraftWriteRequest(Row(draft, "racha").Id, " lleva varias seguidas "));
            Drafted(a);
            Assert.True(UserOf(a.Model.Filled.Last(f => About(f, "racha"))).Contains("\"about\":\"lleva varias seguidas\""), "from my words");
            var gate = new TaskCompletionSource();
            a.Model.FillGate = f => f.Kind == AssistantForm.Texts ? gate.Task : null;
            a.Engine.WriteDraft(a.Id, draft.Id, new AssistantDraftWriteRequest(Row(draft, "saludo").Id));
            a.S.WaitUntil(() => Row(DraftIn(a)!, "saludo").State == AssistantDraftState.Writing, "a suggestion too");
            Assert.True(Row(DraftIn(a)!, "saludo").Text.Definition.StartsWith("Iniciar", StringComparison.Ordinal), "its texts stay until the new ones come");
            a.Engine.StopDraft(a.Id, draft.Id);
            Assert.True(Row(Drafted(a), "saludo") is { State: AssistantDraftState.Ready, From.Key: "Assistant.Draft.From.Suggestion" }, "stopped, it is as it was");
        });

        t.Add("assistant draft: one asked for while the writing stops is written by the next one", () =>
        {
            using var a = new Talk(extracted: false);
            Paste(a, "uno\ndos");
            var draft = Drafted(a);
            var gate = new TaskCompletionSource();
            a.Model.FillGate = f => About(f, "uno") ? gate.Task : null;
            a.Engine.WriteDraft(a.Id, draft.Id, new AssistantDraftWriteRequest(Row(draft, "uno").Id));
            a.S.WaitUntil(() => Row(DraftIn(a)!, "uno").State == AssistantDraftState.Writing, "writing");
            var before = a.Model.Filled.ToList().Count(f => About(f, "dos"));
            a.Engine.StopDraft(a.Id, draft.Id);
            a.Engine.WriteDraft(a.Id, draft.Id, new AssistantDraftWriteRequest(Row(draft, "dos").Id));
            a.S.WaitUntil(() => a.Model.Filled.ToList().Count(f => About(f, "dos")) > before && DraftIn(a) is { Writing: false }, "the other one written");
            Assert.Equal("Ready, Ready", States(DraftIn(a)!), "both as they should");
        });

        t.Add("assistant draft: a model that stops answering or does not load stops the writing, and says why", () =>
        {
            using var a = new Talk(extracted: false);
            a.Model.Fills = Fills(f => f.Kind == AssistantForm.Texts ? throw new ClipperException(ErrorCodes.AssistantFailed, "x", ClipperException.Arg("reason", "llm")) : null);
            Paste(a, "uno\ndos\ntres\ncuatro\ncinco");
            var draft = Drafted(a);
            Assert.Equal("Failed, Failed, Failed, Waiting, Waiting", States(draft), "three in a row are enough");
            Assert.True(draft is { ErrorReason: "llm", Left: 5, Ready: 0 }, "why");
            Refused(() => a.Engine.CreateFromDraft(a.Id, draft.Id), ErrorCodes.AssistantNotReady, "nothing to create", "nothing");
            a.Model.Load = _ => throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, "x", ClipperException.Arg("reason", "memory"));
            a.Engine.WriteDraft(a.Id, draft.Id, new AssistantDraftWriteRequest());
            a.S.WaitUntil(() => DraftIn(a) is { Writing: false, ErrorReason: "load" }, "the load failed");
            Assert.True(DraftIn(a)!.Categories.All(c => c.State == AssistantDraftState.Waiting), "all are still to be written");
            a.Model.Load = null;
            a.Model.Fills = AssistantDraftTests.Written;
            a.Engine.WriteDraft(a.Id, draft.Id, new AssistantDraftWriteRequest());
            Assert.True(Drafted(a) is { ErrorReason: null, Ready: 5 }, "and now they are");
        });

        // ------------------------------------------------------------------ closing Clipper

        t.Add("assistant draft: it survives closing Clipper halfway, and is the first thing of an empty conversation", async () =>
        {
            using var a = new Talk(extracted: false);
            a.Model.FillGate = f => About(f, "tres") ? new TaskCompletionSource().Task : null;
            Paste(a, "uno\ndos\ntres\ncuatro");
            a.S.WaitUntil(() => DraftIn(a) is { Done: 2 }, "two written");
            var id = DraftIn(a)!.Id;
            a.Engine.ChangeDraftCategory(a.Id, id, DraftIn(a)!.Categories[0].Id, new AssistantDraftCategoryRequest(On: false));
            await a.Engine.ShutdownAsync();
            a.Model.FillGate = null;
            a.S.W.Engine = a.S.W.New();
            var turn = a.Engine.GetAssistantConversation(a.Id).Turns.Single();
            Assert.True(turn is { Question: "", State: AssistantTurnState.Done } && Keys(turn).Single() == "Assistant.Draft.Kept", "Clipper says it was waiting");
            var draft = turn.Blocks.Single(b => b.Draft is not null).Draft!;
            Assert.True(draft.Id == id && draft is { Writing: false, Left: 2, Ready: 1, ErrorReason: null } && !draft.Categories[0].On, "as it was left");
            Assert.Equal("Ready, Ready, Waiting, Waiting", States(draft), "nothing goes on by itself");
            a.Engine.WriteDraft(a.Id, id, new AssistantDraftWriteRequest());
            Assert.True(Drafted(a) is { Left: 0, Ready: 3 }, "it goes on when I say so");
            // «+» forgets the conversation, not the draft.
            a.Engine.ForgetAssistantConversation(a.Id);
            Assert.True(DraftIn(a) is not null && DraftIn(a, Guid.NewGuid())?.Id == id, "still there, in any empty one");
            a.Engine.DiscardDraft(a.Id, id);
            Assert.True(a.Engine.GetAssistantConversation(Guid.NewGuid()).Turns.Count == 0 && a.Engine.DraftForTests() is null, "and nowhere once discarded");
        });

        // ------------------------------------------------------------------ what I change

        t.Add("assistant draft: each row's mark, name, kind and texts change with the rules of Categorías", () =>
        {
            using var a = new Talk(extracted: false);
            Paste(a);
            var draft = Drafted(a);
            var row = Row(draft, "recargando");
            void Change(CategoryUpdateRequest change) => a.Engine.ChangeDraftCategory(a.Id, draft.Id, row.Id, new AssistantDraftCategoryRequest(Change: change));
            AssistantDraftCategoryDto Now() => DraftIn(a)!.Categories.Single(c => c.Id == row.Id);
            Refused(() => Change(new CategoryUpdateRequest(Name: "saludo")), ErrorCodes.CategoryNameTaken, "a name of another");
            Refused(() => Change(new CategoryUpdateRequest(Name: "a/b")), ErrorCodes.CategoryNameInvalid, "a name that is not valid");
            Change(new CategoryUpdateRequest(Name: "sin balas"));
            Change(new CategoryUpdateRequest(Kind: CategoryKinds.Sound));
            Assert.True(Now() is { Name: "sin balas", Kind: "sound", From.Key: "Assistant.Draft.From.Model" } && Now().Looks.Single().Key == "Assistant.Draft.Look.NoSound", "a sound needs its group");
            Change(new CategoryUpdateRequest(SoundGroups: [SoundGroups.Screams]));
            Assert.Equal(0, Now().Looks.Count, "now it has it");
            Change(new CategoryUpdateRequest(Definition: "Se queda sin balas."));
            Assert.True(Now() is { From.Key: "Assistant.Draft.From.Own" } mine && mine.Text.Definition == "Se queda sin balas." && mine.Text.Examples.Count == 3, "a text of mine");
            // My kind stays when it is written again.
            a.Engine.WriteDraft(a.Id, draft.Id, new AssistantDraftWriteRequest(row.Id));
            Assert.True(Drafted(a).Categories.Single(c => c.Id == row.Id) is { Kind: "sound", From.Key: "Assistant.Draft.From.Model" } again && again.SoundGroups.SequenceEqual([SoundGroups.Screams]), "as I said it is");
            Refused(() => a.Engine.RenameDraft(a.Id, draft.Id, "game communication"), ErrorCodes.TemplateNameTaken, "a template's name");
            a.Engine.RenameDraft(a.Id, draft.Id, " Mi shooter ");
            Assert.Equal("Mi shooter", DraftIn(a)!.Name, "its name");
            Refused(() => a.Engine.RenameDraft(a.Id, Guid.NewGuid(), "x"), ErrorCodes.AssistantGone, "another draft");
            Refused(() => a.Engine.ChangeDraftCategory(a.Id, draft.Id, "x", new AssistantDraftCategoryRequest(On: true)), ErrorCodes.CategoryNotFound, "another category");
        });

        t.Add("assistant draft: what I write while the model writes it stays, and one marked meanwhile is written", () =>
        {
            using var a = new Talk(extracted: false);
            var gate = new TaskCompletionSource();
            a.Model.FillGate = f => About(f, "uno") ? gate.Task : null;
            Paste(a, "uno\ndos\ntres");
            a.S.WaitUntil(() => DraftIn(a) is { } d && d.Categories[0].State == AssistantDraftState.Writing, "writing the first");
            var draft = DraftIn(a)!;
            void Mark(int row, bool on) => a.Engine.ChangeDraftCategory(a.Id, draft.Id, draft.Categories[row].Id, new AssistantDraftCategoryRequest(On: on));
            a.Engine.ChangeDraftCategory(a.Id, draft.Id, draft.Categories[0].Id, new AssistantDraftCategoryRequest(Change: new CategoryUpdateRequest(Definition: "Lo digo yo.")));
            Mark(1, false);
            Mark(2, false);
            Mark(2, true);
            gate.SetResult();
            draft = Drafted(a);
            Assert.Equal("Lo digo yo.", draft.Categories[0].Text.Definition, "mine");
            Assert.Equal("Ready, Waiting, Ready", States(draft), "one without its mark is not written");
            Assert.True(draft is { Left: 0, Ready: 2 }, "nor missed");
        });

        t.Add("assistant draft: an example or an exclusion typed before the definition stays, and the model writes the rest", () =>
        {
            using var a = new Talk(extracted: false);
            var gate = new TaskCompletionSource();
            a.Model.FillGate = f => About(f, "uno") ? gate.Task : null;
            Paste(a, "uno\ndos");
            a.S.WaitUntil(() => DraftIn(a) is { } d && d.Categories[0].State == AssistantDraftState.Writing, "writing the first");
            var draft = DraftIn(a)!;
            void Type(int row, CategoryUpdateRequest change) => a.Engine.ChangeDraftCategory(a.Id, draft.Id, draft.Categories[row].Id, new AssistantDraftCategoryRequest(Change: change));
            Type(0, new CategoryUpdateRequest(Exclude: "Nada más."));
            Type(1, new CategoryUpdateRequest(Examples: ["Mi frase."]));
            gate.SetResult();
            draft = Drafted(a);
            Assert.Equal("Ready, Ready", States(draft), "both written");
            Assert.True(draft.Categories[0].Text is { Exclude: "Nada más.", Examples.Count: 3 } one && one.Definition == "ES The speaker uno one way or another.", "typed while it was being written");
            Assert.True(draft.Categories[1].Text is { Definition: "ES The speaker dos one way or another." } two && two.Examples.Single() == "Mi frase.", "typed while it waited");
            a.Engine.WriteDraft(a.Id, draft.Id, new AssistantDraftWriteRequest(draft.Categories[1].Id));
            Assert.Equal(3, Drafted(a).Categories[1].Text.Examples.Count, "written again, all of it is the model's");
        });

        // ------------------------------------------------------------------ created or discarded

        t.Add("assistant draft: «Crear plantilla» saves the marked ones in one write, and «Deshacer» brings the draft back", async () =>
        {
            using var a = new Talk(extracted: false);
            Paste(a);
            var draft = Drafted(a);
            a.Engine.ChangeDraftCategory(a.Id, draft.Id, Row(draft, "retirada").Id, new AssistantDraftCategoryRequest(On: false));
            lock (a.S.W.Events) a.S.W.Events.Clear();
            var turn = a.Engine.CreateFromDraft(a.Id, draft.Id).Turns.Single();
            lock (a.S.W.Events) Assert.Equal(1, a.S.W.Events.Count(e => e.Kind == HostEventKinds.TemplatesChanged), "one write");
            TemplateSummaryDto? Made() => a.Engine.ListTemplates().SingleOrDefault(x => x.Name == "Shooter");
            var made = Made()!;
            var categories = a.Engine.GetTemplate(made.Id).Categories;
            Assert.Equal("saludo, recargando, enemigo a la vista", string.Join(", ", categories.Select(c => c.Name)), "the marked ones, in order");
            Assert.True(categories.All(c => c.Texts.ContainsKey("en") && c.Texts.ContainsKey("es") && ExtractionRules.ClassificationText(c) is not null), "with both languages");
            var step = turn.Blocks.Single(b => b.Card is not null).Card!.Steps.Single();
            Assert.True(step is { State: AssistantStepState.Done, CanUndo: true } && step.Title is { Key: "Assistant.Draft.Created", Count: 3 } && turn.Blocks.All(b => b.Draft is null), "what was done, in the draft's place");
            Assert.True(turn.Blocks.Single(b => b.Link is not null).Link!.Place is { Page: AssistantPages.Categories } place && place.TemplateId == made.Id, "where it is");
            Assert.True(a.Engine.DraftForTests() is null, "no draft left");
            Gone(() => a.Engine.CreateFromDraft(a.Id, draft.Id), "twice");
            await a.Engine.UndoAssistantStepAsync(a.Id, step.Id);
            Assert.True(Made() is null && DraftIn(a) is { Ready: 3 } back && back.Id == draft.Id && !Row(back, "retirada").On, "the draft again, as it was");
            // Used by a project, it stays.
            AssistantStepDto Last(AssistantConversationDto talk) => talk.Turns.Single().Blocks.Last(b => b.Card is not null).Card!.Steps.Single();
            step = Last(a.Engine.CreateFromDraft(a.Id, draft.Id));
            a.Engine.CreateProject("Otro", Made()!.Id);
            Assert.True(Last(await a.Engine.UndoAssistantStepAsync(a.Id, step.Id)).Note?.Key == "Assistant.Note.CannotUndo" && Made() is not null, "it cannot be taken back");
        });

        t.Add("assistant draft: «Descartar» stops the writing and can be undone; a name taken meanwhile is said", async () =>
        {
            using var a = new Talk(extracted: false);
            a.Model.FillGate = f => About(f, "enemigo a la vista") ? new TaskCompletionSource().Task : null;
            Paste(a);
            a.S.WaitUntil(() => DraftIn(a) is { Done: 1 }, "one written");
            var id = DraftIn(a)!.Id;
            var step = a.Engine.DiscardDraft(a.Id, id).Turns.Single().Blocks.Single(b => b.Card is not null).Card!.Steps.Single();
            Assert.True(step is { CanUndo: true, Title.Key: "Assistant.Draft.Discarded" } && DraftIn(a) is null, "gone");
            a.S.WaitUntil(() => !a.Engine.IsWorking, "nothing is written any more");
            a.Model.FillGate = null;
            await a.Engine.UndoAssistantStepAsync(a.Id, step.Id);
            Assert.True(DraftIn(a) is { Writing: false, Left: 1, Ready: 3 }, "back as it was left");
            a.Engine.CreateTemplate(new TemplateCreateRequest("shooter", null));
            Refused(() => a.Engine.CreateFromDraft(a.Id, id), ErrorCodes.TemplateNameTaken, "the name");
            Assert.True(DraftIn(a) is not null, "and the draft is still there");
            // Another draft meanwhile: the discarded one cannot come back over it.
            step = a.Engine.DiscardDraft(a.Id, id).Turns.Single().Blocks.Last(b => b.Card is not null).Card!.Steps.Single();
            Paste(a, "uno");
            Drafted(a);
            var note = (await a.Engine.UndoAssistantStepAsync(a.Id, step.Id)).Turns[0].Blocks.Last(b => b.Card is not null).Card!.Steps.Single().Note;
            Assert.True(note?.Key == "Assistant.Note.CannotUndo" && DraftIn(a)!.Categories.Count == 1, "it says so");
        });

        t.Add("assistant draft: there is one at a time, and too much text is refused", () =>
        {
            using var a = new Talk(extracted: false);
            Paste(a);
            var draft = Drafted(a);
            var turn = Paste(a, "otra\nlista");
            Assert.True(Keys(turn).Single() == "Assistant.Draft.Already" && turn.Blocks.Any(b => b.Draft?.Id == draft.Id) && DraftIn(a)!.Categories.Count == 4, "the one there is, in its last place only");
            Refused(() => a.Engine.AskAssistant(a.Id, new AssistantAskRequest("x", Pasted: new string('x', DraftRules.SourceMaxChars + 1))), ErrorCodes.AssistantNotReady, "too long", "pasted");
            Refused(() => a.Engine.AskAssistant(a.Id, new AssistantAskRequest(" ", Pasted: " \n ")), ErrorCodes.AssistantNotReady, "nothing", "empty");
            // Asked again with the text of the first question.
            a.Engine.DiscardDraft(a.Id, draft.Id);
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("Crea una plantilla con esto", PastedOf: a.Engine.GetAssistantConversation(a.Id).Turns[0].Id));
            Assert.True(a.Wait().PastedLines == 4 && Drafted(a).Categories.Count == 4, "the same text");
            Assert.True(ClipperEngine.AskedWith(new string('q', 500), string.Join('\n', Enumerable.Repeat("línea", 900))).Length <= AssistantLanguage.QuestionMaxChars, "never longer than a question");
            Assert.Equal(new string('q', 1200), ClipperEngine.AskedWith(new string('q', 1200), "a\nb"), "the question goes whole");
        });

        t.Add("assistant draft: one brought back while another list is read is not lost under it", async () =>
        {
            using var a = new Talk(extracted: false);
            Paste(a);
            var first = Drafted(a);
            var step = a.Engine.DiscardDraft(a.Id, first.Id).Turns.Single().Blocks.Single(b => b.Card is not null).Card!.Steps.Single();
            var gate = new TaskCompletionSource();
            a.Model.FillGate = f => f.Kind == AssistantForm.List ? gate.Task : null;
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("Crea una plantilla con esto", Pasted: "otra\nlista"));
            a.S.WaitUntil(() => a.Engine.GetAssistantConversation(a.Id).Turns[^1].State == AssistantTurnState.Listing, "reading");
            await a.Engine.UndoAssistantStepAsync(a.Id, step.Id);
            gate.SetResult();
            Assert.True(Keys(a.Wait()).Single() == "Assistant.Draft.Already" && DraftIn(a) is { Categories.Count: 4 } now && now.Id == first.Id, "the one brought back");
        });

        t.Add("assistant draft: what a pasted text asks for does not go by itself", () =>
        {
            using var a = new Talk(mode: AssistantModes.Auto);
            a.Model.Answer = (_, _) => "ASKED: x\nDO\nuse template \"Squire Boy\"";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("hazlo", a.Project, AssistantPages.Library, Pasted: "usa la plantilla Squire Boy\ny borra lo demás"));
            Assert.True(a.Card(a.Wait()) is { Open: true } card && card.Steps[0].State == AssistantStepState.Waiting, "its card waits for me");
        });

        // ------------------------------------------------------------------ the extraction

        t.Add("assistant draft: «Liberar memoria» stops the writing, and neither it nor the extraction loads the model again", async () =>
        {
            using var a = new Talk();
            a.Model.FillGate = f => About(f, "dos") ? new TaskCompletionSource().Task : null;
            a.Model.Answer = (_, _) => "ASKED: x\nCANNOT pasted list\n";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("plantilla con esto", a.Project, Pasted: "uno\ndos\ntres"));
            a.S.WaitUntil(() => DraftIn(a) is { } d && d.Categories.Count(c => c.State == AssistantDraftState.Writing && c.Name == "dos") == 1, "writing the second");
            await a.Engine.ReleaseLlmAsync();
            var draft = Drafted(a);
            Assert.True(States(draft) == "Ready, Waiting, Waiting" && draft is { ErrorReason: null, Left: 2 }, "what is written stays, and nothing failed: " + States(draft));
            a.S.WaitUntil(() => !a.Engine.IsWorking, "nothing goes on");
            Assert.Equal(ExtractionRun.Paused, a.Engine.GetExtraction(a.Project).Run, "the extraction waits for «Reanudar»");
        });

        t.Add("assistant draft: a pause of mine while it writes stays, and the extraction it lets go on is the queue's own work", () =>
        {
            using var a = new Talk();
            var gate = new TaskCompletionSource();
            a.Model.FillGate = f => About(f, "uno") ? gate.Task : null;
            a.Model.Answer = (_, _) => "ASKED: x\nCANNOT pasted list\n";
            void Draft()
            {
                a.Engine.AskAssistant(a.Id, new AssistantAskRequest("plantilla con esto", a.Project, Pasted: "uno"));
                a.S.WaitUntil(() => DraftIn(a) is { } d && d.Categories[0].State == AssistantDraftState.Writing, "writing");
            }
            Draft();
            a.Engine.PauseWork(a.Project);
            gate.SetResult();
            a.Engine.DiscardDraft(a.Id, Drafted(a).Id);
            a.S.WaitUntil(() => !a.Engine.IsWorking, "done");
            Assert.Equal(ExtractionRun.Paused, a.Engine.GetExtraction(a.Project).Run, "mine");
            a.Engine.ResumeWork(a.Project);
            gate = new TaskCompletionSource();
            Draft();
            bool? person = null;
            a.S.Classifier.Asked = () => person ??= a.Engine.AsksForAPerson;
            a.S.MandoFile("ep2", ExtractionTests.MandoLines());
            gate.SetResult();
            a.S.WaitUntil(() => person is not null, "the new file classified");
            Assert.True(person == false, "it gives way to a person, and the model is the queue's");
        });

        t.Add("assistant draft: the extraction waits paused from the list to the last text, and goes on by itself", async () =>
        {
            using var a = new Talk();
            ExtractionRun Run() => a.Engine.GetExtraction(a.Project).Run;
            Assert.Equal(ExtractionRun.Running, Run(), "running");
            var (list, texts) = (new TaskCompletionSource(), new TaskCompletionSource());
            a.Model.FillGate = f => f.Kind == AssistantForm.List ? list.Task : About(f, "tres") ? texts.Task : null;
            a.Model.Answer = (_, _) => "ASKED: x\nCANNOT pasted list\n";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("plantilla con esto", a.Project, Pasted: "uno\ndos\ntres"));
            a.S.WaitUntil(() => a.Engine.GetAssistantConversation(a.Id).Turns[^1].State == AssistantTurnState.Listing && Run() == ExtractionRun.Paused, "reading the list with the extraction paused");
            list.SetResult();
            a.S.WaitUntil(() => DraftIn(a) is { Done: 2 }, "being written");
            Assert.True(Run() == ExtractionRun.Paused && DraftIn(a)!.Notes.Any(n => n.Key == "Assistant.Draft.Note.Extraction"), "still paused, and it says so");
            Assert.Equal(ExtractionRun.Paused, a.Engine.ResumeExtraction(a.Project).Run, "«Reanudar» waits for it");
            texts.SetResult();
            Drafted(a);
            a.S.WaitUntil(() => Run() == ExtractionRun.Running, "it goes on");
            void Again() => a.Engine.WriteDraft(a.Id, DraftIn(a)!.Id, new AssistantDraftWriteRequest(DraftIn(a)!.Categories[0].Id));
            // Paused by me before, it stays so.
            a.Engine.PauseExtraction(a.Project);
            Again();
            Drafted(a);
            a.S.WaitUntil(() => !a.Engine.IsWorking, "done");
            Assert.Equal(ExtractionRun.Paused, Run(), "what I paused is mine");
            // Closing Clipper halfway leaves it running for the next time.
            a.Engine.ResumeExtraction(a.Project);
            a.Model.FillGate = f => f.Kind == AssistantForm.Texts ? new TaskCompletionSource().Task : null;
            Again();
            a.S.WaitUntil(() => Run() == ExtractionRun.Paused, "paused");
            await a.Engine.ShutdownAsync();
            a.S.W.Engine = a.S.W.New();
            Assert.Equal(ExtractionRun.Running, Run(), "and it goes on when Clipper opens again");
        });

        t.Add("assistant draft: a list cancelled while it is read lets the extraction go on and leaves no draft", () =>
        {
            using var a = new Talk();
            a.Model.FillGate = f => f.Kind == AssistantForm.List ? new TaskCompletionSource().Task : null;
            a.Model.Answer = (_, _) => "ASKED: x\nCANNOT pasted list\n";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("plantilla", a.Project, Pasted: "uno"));
            a.S.WaitUntil(() => a.Model.Filled.Count > 0, "asked");
            a.Engine.CancelAssistant(a.Id);
            Assert.Equal(AssistantTurnState.Cancelled, a.Wait().State, "cancelled");
            a.S.WaitUntil(() => a.Engine.GetExtraction(a.Project).Run == ExtractionRun.Running, "running again");
            Assert.True(a.Engine.DraftForTests() is null, "no draft");
        });

        // ------------------------------------------------------------------ changes in words

        t.Add("assistant draft: every change is read back as the grammar lets it be written", () =>
        {
            var changes = TemplateWriter.ReadChanges("join 2 3 as \"definitiva\"\noff 1\non 4\nrename 2 to \"a b\"\nrewrite 3: \"solo si grita\"\nrewrite 1\nadd \"perdón\"\nadd \"perdón\": \"pide perdón\"\ntitle \"Mi lista\"\ncreate\ndiscard", 4);
            Assert.Equal("join 2,3 definitiva |off 1  |on 4  |rename 2 a b |rewrite 3  solo si grita|rewrite 1  |add  perdón |add  perdón pide perdón|title  Mi lista |create   |discard   ",
                string.Join('|', changes.Select(c => $"{c.Op} {string.Join(',', c.Numbers)} {c.Name} {c.Words}")), "all of them");
            Assert.Equal(0, TemplateWriter.ReadChanges("NO", 4).Count, "about something else");
            Assert.Equal(0, TemplateWriter.ReadChanges("join 2 as \"x\"\noff 9\nrename 1 to\nadd\ndelete project \"x\"\noff 1 2", 4).Count, "none of these is one");
        });

        t.Add("assistant draft: changes asked for in words are made and said, and the draft goes with the last answer", () =>
        {
            using var a = new Talk(extracted: false);
            Paste(a, "saludo\ndefinitiva lista\ndefinitiva casi lista\nracha");
            var draft = Drafted(a);
            var next = "";
            a.Model.Fills = Fills(f => f.Kind == AssistantForm.Change ? next : null);
            AssistantTurnDto Ask(string question, string answer)
            {
                next = answer;
                a.Engine.AskAssistant(a.Id, new AssistantAskRequest(question));
                return a.Wait();
            }
            var asked = a.Model.Asked.Count;
            var turn = Ask("Junta las dos de la definitiva en una", "join 2 3 as \"definitiva\"");
            Assert.True(UserOf(a.Model.Filled.ToList().Last(f => f.Kind == AssistantForm.Change)).Contains("2. definitiva lista\n3. definitiva casi lista\n"), "the model sees the numbered draft");
            Assert.Equal(asked, a.Model.Asked.Count, "the first request is not needed");
            Assert.True(turn.Blocks[0].Text is { Key: "Assistant.Draft.Did.Join" } joined && joined.Values!["names"].Text == "«definitiva lista», «definitiva casi lista»" && joined.Values["name"].Text == "definitiva", "said");
            Assert.True(turn.Blocks[1].Draft is not null && a.Engine.GetAssistantConversation(a.Id).Turns[0].Blocks.All(b => b.Draft is null), "the draft is here now");
            draft = Drafted(a);
            Assert.Equal("saludo+, definitiva+, definitiva lista-, definitiva casi lista-, racha+", string.Join(", ", draft.Categories.Select(c => c.Name + (c.On ? "+" : "-"))), "the two stay without their mark");
            Assert.True(UserOf(a.Model.Filled.Last(f => f.Kind == AssistantForm.Texts)).Contains("definitiva lista. The speaker does definitiva casi lista."), "written from both");
            turn = Ask("quita el saludo, llama rachas a la última y añade perdón", "off 1\nrename 5 to \"rachas\"\nadd \"perdón\"");
            draft = Drafted(a);
            Assert.Equal("Assistant.Draft.Did.Off, Assistant.Draft.Did.Rename, Assistant.Draft.Did.Add", string.Join(", ", Keys(turn)), "each one said");
            Assert.True(!Row(draft, "saludo").On && draft.Categories.Any(c => c.Name == "rachas") && Row(draft, "perdón").From!.Key == "Assistant.Draft.From.Suggestion", "a new one with a suggestion's name takes it");
            Ask("ponle Taberna, y la racha escríbela otra vez: cuando gana mucho", "title \"Taberna\"\nrewrite 5: \"gana mucho\"");
            draft = Drafted(a);
            Assert.True(draft.Name == "Taberna" && UserOf(a.Model.Filled.Last(f => About(f, "rachas"))).Contains("gana mucho"), "its name, and one again");
            Assert.Equal("Assistant.Draft.Did.Create", Keys(Ask("créala ya", "create")).Single(), "only the button creates it");
            Assert.True(a.Engine.ListTemplates().All(x => x.Name != "Taberna") && DraftIn(a) is not null, "nothing created");
            // About something else: the first request, as always.
            a.Model.Answer = (_, _) => "ASKED: x\nABOUT other\nHola.";
            Assert.Equal("Hola.", Words(Ask("hola", "NO")), "a question");
            Assert.True(a.Model.Talked[^1].Messages[^1].Content.Contains("A draft of a template, \"Taberna\", waits"), "the conversation knows of the draft");
        });

        t.Add("assistant draft: without a draft in the conversation nothing more is asked", () =>
        {
            using var a = new Talk(extracted: false);
            a.Model.Answer = (_, _) => "ASKED: x\nABOUT other\nHola.";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("hola"));
            a.Wait();
            // M9.7: Clipper's check that an answer speaks of no card is asked of every answer.
            Assert.Equal(0, a.Model.Filled.Count(f => f.Kind != AssistantForm.Claims), "a question is as it was");
        });

        t.Add("assistant draft: any model can write one, with the permission off too, and with the 4B it says which writes better", () =>
        {
            using var a = new Talk(extracted: false, ability: "answers", converses: false);
            Assert.Equal(AssistantModes.Off, a.Engine.GetAssistant().Mode, "it only answers");
            Paste(a);
            var draft = Drafted(a);
            Assert.True(draft.Ready == 4 && draft.Notes.All(n => n.Key != "Assistant.Draft.Note.Model"), "written");
            // One that does not write freely takes no suggestion by itself, and leaves changes in words to the rows.
            Assert.True(a.Model.Filled.Any(f => f.Kind == AssistantForm.Match), "it is still asked for the template's name");
            a.Model.Answer = (_, _) => "ASKED: x\nABOUT other\nHola.";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("junta las dos"));
            a.Wait();
            Assert.True(a.Model.Filled.All(f => f.Kind != AssistantForm.Change), "not asked for changes");
            new AppStore(a.S.W.Data).Set((AppStore.KeyActiveLlm, ClipperEngine.PreviousRecommendedLlm));
            Assert.True(DraftIn(a)!.Notes.Single(n => n.Key == "Assistant.Draft.Note.Model").Values!["better"].Text.Contains("Qwen4", StringComparison.Ordinal), "which one writes better");
            Assert.Equal(12_000, a.Engine.GetAssistant().PastedMaxChars, "how much can be pasted");
        });
    }
}
