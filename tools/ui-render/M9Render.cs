using System.Windows.Controls;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.UiRender;

/// <summary>M9, in Spanish and English, with made-up projects in the Host's contracts: 252 C and 253 A (the rejected clips' bar and the question), 255 A (the limit of looks, and none), 256 C (a
/// category's text in boxes), 257 A (the Compositor's phrases), 258 (the cards with rows), 259 A (a fact with its page, the files of Clipper's code), and a card of files whose totals follow
/// the ones left marked.</summary>
sealed partial class Renderer
{
    static AssistantRowDto CardRow(string name, params AssistantTextDto[] values) => new(Say("Assistant.Row." + name), values);
    static AssistantTextDto Can(bool undo) => Say(undo ? "Assistant.Can.Undo" : "Assistant.Can.Not");
    static AssistantTextDto Plainly(string text) => Only(Named(text));
    static AssistantValueDto Bytes(long bytes) => new(AssistantValueKinds.Bytes, bytes.ToString(System.Globalization.CultureInfo.InvariantCulture));

    async Task ShootClipperItselfAsync(string language, Guid id)
    {
        var es = language == "es";
        string L(string spanish, string english) => es ? spanish : english;
        var assistant = _shell.Assistant;
        (_host.Width, _host.Height) = (2048, 1152);
        assistant.IsOpen = false;
        await ProjectTabAsync(id, p => p.IsLibraryTab = true);
        await Settle(600);
        assistant.IsOpen = true;
        await Settle(600);
        assistant.SetWidth(620, keep: false);
        AssistantTurnDto Asked(string question, AssistantTurnState state, params AssistantBlockDto[] blocks) => Turn(id, question, state, blocks);
        AssistantBlockDto Words(string text) => new(Lines: [Line(text)]);
        AssistantBlockDto Card(AssistantStepDto step, bool deletes = false) => new(Card: new AssistantCardDto(Guid.NewGuid(), deletes, true, id, [step]));
        AssistantCard Shown() => assistant.Turns[^1].Blocks.OfType<AssistantCard>().Last();

        // 258: a project duplicated and an export profile.
        Talk(Asked(L("Duplica este proyecto y llámalo «Mandalorian pruebas»", "Duplicate this project and call it “Mandalorian tests”"), AssistantTurnState.Done, Card(Step("projects.copy", AssistantStepState.Waiting,
                Say("Assistant.Do.ProjectCopy.Title", ("name", Named("Mandalorian")), ("new", Named(L("Mandalorian pruebas", "Mandalorian tests")))), [Say("Assistant.Do.ProjectCopy.Same")], "Duplicate") with
            {
                Rows = [CardRow("Called", Plainly(L("Mandalorian pruebas", "Mandalorian tests"))), CardRow("Copies", Say("Assistant.Do.ProjectCopy.HoldsClips", ("sources", Counted("Assistant.Unit.Sources", 3)), ("voices", Counted("Assistant.Unit.Voices", 6)),
                        ("clips", Counted("Assistant.Unit.Clips", 412)))), CardRow("Leaves", Say("Assistant.Do.ProjectCopy.NoExports")), CardRow("Takes", Say("Assistant.Do.ProjectCopy.Size", ("size", Bytes(4_187_593_113)), ("free", Bytes(870_000_000_000))))],
            })),
            Asked(L("Crea un perfil de exportación en MP3 a 192 que se llame Radio", "Create an export profile in MP3 at 192 called Radio"), AssistantTurnState.Done, Card(Step("profiles.create", AssistantStepState.Waiting,
                Say("Assistant.Do.ProfileCreate.Title", ("name", Named("Radio"))), [Can(true)], "Create") with
            {
                Rows = [CardRow("Target", Say("Assistant.Do.Profile.Folder")), CardRow("Format", Say("Assistant.Do.Profile.Lossy", ("format", Named("MP3")), ("kbps", Named("192")), ("khz", Named("48"))))],
            })));
        await Settle(600);
        Check(Shown().First is { ShowRows: true } step && step.Rows.Count == 2 && ReferenceEquals(step.Icon, Icons.Export) && InPanel<Border>("AssistantRows") is not null, "258: the rows of a card");
        Shot($"258-filas-{language}");

        // 258: the Library's folder, with a second button that moves nothing.
        Talk(Asked(L("Pasa la Biblioteca al disco E", "Move the Library to drive E"), AssistantTurnState.Done, Card(Step("settings.library", AssistantStepState.Waiting, Say("Assistant.Do.Library.Move"), [Say("Assistant.Do.Library.How")], "Move") with
        {
            Rows = [CardRow("From", Plainly(@"C:\Clipper\Library")), CardRow("To", Plainly(@"E:\Clipper\Library")), CardRow("Moves", Say("Assistant.Do.Library.Moves", ("projects", Counted("Assistant.Unit.Projects", 5)), ("size", Bytes(38_654_705_664)))),
                CardRow("Checked", Say("Assistant.Do.Library.Free", ("free", Bytes(512_000_000_000))), Say("Assistant.Do.Library.CanWrite"), Say("Assistant.Do.Library.NoClash")) with { Checked = true }],
            Other = Say("Assistant.Button.JustChange"),
        })));
        await Settle(600);
        Check(InPanel<Button>("AssistantCardOther") is { Content: string other } && other == L("Solo cambiar de carpeta", Loc.Text("Assistant.Button.JustChange")), "258: the second button");
        Shot($"258-biblioteca-{language}");

        // 256 C: a category's text in boxes, with what it says now under it.
        var text = new CategoryTextDto(L("Frases con las que alguien insulta a otra persona o se burla de ella, en serio o en broma.", "Lines in which someone insults another person or mocks them, in earnest or as a joke."),
            es ? ["Eres un inútil.", "¿A eso lo llamas pilotar?", "Menudo payaso."] : ["You are useless.", "You call that flying?", "What a clown."],
            L("Amenazas y enfados sin insulto.", "Threats, and anger without an insult."));
        Talk(Asked(L("Escribe bien la definición de «insultar»", "Write the definition of “insult” properly"), AssistantTurnState.Done, Card(Step("templates.define", AssistantStepState.Waiting,
                Say("Assistant.Do.Define.Title", ("name", Category(L("Insultar o burlarse", "Insult or mock")))), [Say("Assistant.Do.Define.Clips"), Can(true)], "Save") with
            { Words = new AssistantWordsDto(text, new CategoryTextDto(L("Insultos.", "Insults."), [], "")) })));
        await Settle(600);
        var box = Shown().First.Box!;
        Check(InPanel<TextBox>("AssistantWordsDefinition")?.Text == text.Definition && InPanel<TextBox>("AssistantWordsExamples")?.LineCount >= 3 && Shown().CanRun, "256 C: the boxes");
        box.ShowNowCommand.Execute(null);
        await Settle(300);
        Shot($"256C-definicion-{language}");
        box.Definition = " ";
        await Settle(200);
        Check(!Shown().CanRun && InPanel<TextBlock>("AssistantWordsEmpty") is not null, "256 C: with nothing in it, there is nothing to save");

        // 257 A: the Compositor's phrases; one the review did not like comes without its mark.
        AssistantPhraseDto Phrase(int n, string said, int pieces, int score) => new($"p{n}", id, said, [.. Enumerable.Range(0, pieces).Select(i => new ComposedPieceRef(id, i * 1000, i * 1000 + 700, "x"))], score, null, score < 6);
        assistant.PhraseSource = (_, _) => S5Data.Audio("phrase", 0, 1200, CancellationToken.None);
        Talk(Asked(L("Haz que Mando diga «este es el camino»", "Make Mando say “this is the way”"), AssistantTurnState.Done, Words(L("El Compositor ha encontrado 3 frases con palabras de Mando.", "The Compositor found 3 phrases with Mando's words.")),
            Card(Step("composer.save", AssistantStepState.Waiting, SayCount("Assistant.Do.Phrases.Title", 3, ("name", Named("Mando"))), [Say("Assistant.Do.Phrases.Listen"), Say("Assistant.Do.Phrases.Where"), Can(true)], "ToLibrary") with
            { Phrases = [Phrase(1, L("Este es el camino.", "This is the way."), 1, 9), Phrase(2, L("El camino es este.", "The way is this."), 3, 7), Phrase(3, L("Este, el camino.", "This, the way."), 2, 4)] })));
        await Settle(600);
        Check(Shown() is { First.ShowPhrases: true } card && card.First.Phrases.Count(p => p.IsMarked) == 2 && card.RunText == Loc.Plural("Assistant.Button.ToLibrary.Marked", 2) && InPanel<Button>("AssistantCardMore") is not null,
            $"257 A: «{Shown().RunText}»");
        Shot($"257A-frases-{language}");
        // One alone, below the score it needs: there is nothing to choose, and its button sends it.
        Talk(Asked(L("Haz que Mando pida ayuda", "Make Mando ask for help"), AssistantTurnState.Done,
            Card(Step("composer.save", AssistantStepState.Waiting, SayCount("Assistant.Do.Phrases.Title", 1, ("name", Named("Mando"))), [Say("Assistant.Do.Phrases.LowOne"), Say("Assistant.Do.Phrases.ListenOne"), Say("Assistant.Do.Phrases.WhereOne"), Can(true)],
                "ToLibrary") with { Phrases = [Phrase(4, L("Este, el camino.", "This, the way."), 2, 4)] })));
        await Settle(400);
        Check(Shown() is { CanRun: true } alone && alone.First.Phrases.Single().IsMarked, $"257 A: one phrase alone: «{Shown().RunText}»");
        Shot($"257A-una-{language}");

        // 255 A: at the limit of looks it asks; without one, how many and no bar.
        var clips = LookAt(AssistantLookKinds.Query, AssistantLookState.Done, 14, null, "source_items", "voices", "clips");
        var read = LookAt(AssistantLookKinds.Read, AssistantLookState.Done, 212, "S02E03.mkv");
        var ask = L("¿Quién se despide más a lo largo de la serie?", "Who says goodbye the most in the series?");
        Talk(Asked(ask, AssistantTurnState.Writing, new AssistantBlockDto(Looks: new AssistantLooksDto(true, false, false, 30, 30, [clips, read, clips], Guid.NewGuid(), true, 30))));
        await Settle(600);
        var looks = assistant.Turns[^1].Blocks.OfType<AssistantLooks>().Single();
        Check(looks is { AsksMore: true, ShowWorking: false, ShowRules: false, HasLimit: true } && InPanel<Button>("AssistantLooksMoreGo") is not null && InPanel<Button>("AssistantLooksEnough") is not null, $"255 A: «{looks.MoreQuestion}»");
        Shot($"255A-limite-{language}");
        Talk(Asked(ask, AssistantTurnState.Writing, new AssistantBlockDto(Looks: new AssistantLooksDto(true, false, false, 3, 0, [clips, read, clips], Guid.NewGuid()))));
        await Settle(400);
        looks = assistant.Turns[^1].Blocks.OfType<AssistantLooks>().Single();
        Check(looks is { HasLimit: false } && (looks.Count == L("3 consultas", "3 lookups") || Loc.Instance.Language is not (Languages.Spanish or Languages.English) && string.Concat(looks.Count.Where(char.IsDigit)) == "3"), $"no limit: «{looks.Count}»");

        // 259 A: how Clipper works, with the files its answer comes from, and what it looked at.
        AssistantLookDto Inside(string kind, int? found, string? words) => LookAt(kind, AssistantLookState.Done, found, words);
        Talk(Asked(L("¿Cuánto audio deja Clipper antes y después de cada clip?", "How much audio does Clipper leave before and after each clip?"), AssistantTurnState.Done,
                Words(L("Deja |*100 ms| antes de la primera palabra y |*250 ms| después de la última.", "It leaves |*100 ms| before the first word and |*250 ms| after the last one.")),
                new AssistantBlockDto(Code: new AssistantCodeDto("1.1.0", [new("ExtractionRules.cs", "src/CrossVoiceClipper.Engine/Domain", 60, 91, "https://github.com/x/y"), new("Technical-Architecture.md", "docs/crossvoice-clipper", 210, 240, "https://github.com/x/y")])),
                new AssistantBlockDto(Looks: new AssistantLooksDto(false, false, true, 3, 30, [Inside(AssistantLookKinds.Clipper, null, null), Inside(AssistantLookKinds.Code, 4, "lead tail clip"), Inside(AssistantLookKinds.File, 32, "ExtractionRules.cs")]))),
            // Each fact with its page beside it, and the search left for my browser.
            Asked(L("¿Quién dobla a Mando en español?", "Who voices Mando in Spanish?"), AssistantTurnState.Done, new AssistantBlockDto(Lines: [new AssistantLineDto(AssistantLineKinds.Text, [new(L("Según la ficha de doblaje, lo dobla ", "The dubbing page says it is ")),
                    new("Actor Inventado", AssistantSpanStyles.Bold), new("."), new("eldoblaje.example", AssistantSpanStyles.Source, "https://eldoblaje.example/mando")])]),
                new AssistantBlockDto(Search: "https://duckduckgo.com/?q=mando")));
        await Settle(600);
        Check(InPanel<Border>("AssistantCode") is not null && InPanel<Button>("AssistantFactSource") is { IsEnabled: true } && InPanel<Button>("AssistantWebBrowser") is not null, "259 A: the files and the page beside a fact");
        Shot($"259A-referencias-{language}");

        // M9.6: the card of files, whose totals follow the marks.
        AssistantFileDto File(string name, string note, AssistantTakesDto takes, long minutes, string? copy = null) => new(Guid.NewGuid(), name, new AssistantTextDto("Assistant.Do.FilesRemove." + note,
            new Dictionary<string, AssistantValueDto> { ["clips"] = Counted("Assistant.Unit.Clips", takes.Clips), ["published"] = Counted("Assistant.Unit.Published", takes.Published), ["name"] = Named(copy ?? "") }), minutes * 60_000, takes);
        List<AssistantFileDto> files = [File("Extra 01.mkv", "None", new(40, 3, 1, 1), 4), File("Extra 02.mkv", "None", new(61, 5, 2, 0), 5), File("Extra 02 (1).mkv", "Leaves", new(61, 5, 0, 0), 5, "Extra 02.mkv")];
        Talk(Asked(L("Quita las fuentes que duran menos de 6 minutos", "Remove the sources under 6 minutes"), AssistantTurnState.Done, Card(Step("sources.remove_files", AssistantStepState.Waiting, SayCount("Assistant.Do.FilesRemove.Title", 3),
            [Say("Assistant.Do.SourceDelete.Holds", ("files", Counted("Assistant.Unit.Files", 3)), ("phrases", Counted("Assistant.Unit.Phrases", 162)), ("clips", Counted("Assistant.Unit.Clips", 13)), ("published", Counted("Assistant.Unit.Published", 3))), SayCount("Assistant.Do.FilesRemove.Samples", 1), SayCount("Assistant.Do.FilesRemove.Alone", 3),
                SayCount("Assistant.Do.FilesRemove.Composed", 2), Can(false)], "Remove") with { Files = files }, deletes: true)));
        await Settle(600);
        Shot($"M9-archivos-todos-{language}");
        var list = Shown().First;
        list.Files[0].IsMarked = false;
        list.Files[1].IsMarked = false;
        await Settle(300);
        string Read(IReadOnlyList<TextPiece> pieces) => string.Concat(pieces.Select(p => p.Text));
        Check(Read(list.Title) == Loc.Plural("Assistant.Do.FilesRemove.Title", 1) && Read(list.Files[2].Note).Contains("Extra 02.mkv", StringComparison.Ordinal) && !Read(list.Details).Contains("162", StringComparison.Ordinal)
            && Read(list.Details).Contains("61", StringComparison.Ordinal), $"the totals follow the marks: «{Read(list.Title)}» «{Read(list.Details)}»");
        Shot($"M9-archivos-uno-{language}");

        // 252 C: the card that deletes rejected clips; how many, their size and the exported ones follow the marks too.
        AssistantClipDto Gone(int n, string said, long bytes, bool exported) => new($"r{n}", said, null, 1_400, "Mando", null, ClipState.Rejected, bytes, exported);
        Talk(Asked(L("Borra los clips rechazados", "Delete the rejected clips"), AssistantTurnState.Done, Card(Step("clips.delete", AssistantStepState.Waiting, SayCount("Assistant.Do.ClipsDelete.Title", 3),
            [Say("Assistant.Do.ClipsDelete.Recycled", ("size", new AssistantValueDto(AssistantValueKinds.Bytes, "450000"))), SayCount("Assistant.Do.ClipsDelete.Exported", 1), Say("Assistant.Do.ClipsDelete.NotBack"), Can(false)], "DeleteClips") with
            { Clips = [Gone(1, L("Sígueme.", "Follow me."), 200_000, true), Gone(2, L("Gracias.", "Thanks."), 150_000, false), Gone(3, L("Al suelo.", "Get down."), 100_000, false)] }, deletes: true)));
        await Settle(600);
        Shown().First.Clips[0].IsMarked = false;
        await Settle(300);
        var gone = Shown().First;
        Check(Read(gone.Title) == Loc.Plural("Assistant.Do.ClipsDelete.Title", 2) && Read(gone.Details).Contains(Display.Bytes(250_000), StringComparison.Ordinal) && !Read(gone.Details).Contains(Loc.Plural("Assistant.Do.ClipsDelete.Exported", 1), StringComparison.Ordinal),
            $"252 C: the totals follow the marks: «{Read(gone.Title)}» «{Read(gone.Details)}»");
        Shot($"252C-tarjeta-{language}");

        // 252 C and 253 A: «Rechazados» with its bar, «Borrar» in the open clip, and the question.
        assistant.IsOpen = false;
        var project = await ProjectTabAsync(id, p => p.IsLibraryTab = true);
        var library = project.Library;
        library.AudioSource = S5Data.AudioOrFailure;
        library.LevelSource = (_, _) => Task.FromResult(new ClipLevelDto(true, 21.3));
        library.DeleteCheck = ids => Task.FromResult(new ClipDeleteCheckDto(ids.Count, 1, 1_363_149, true));
        var grid = await GridLibraryAsync(id, language);
        var rejected = 0;
        library.Apply(grid with { Clips = [.. grid.Clips.Select(c => c.State == ClipState.Published && rejected++ < 7 ? c with { State = ClipState.Rejected } : c)], Rejected = 7 });
        library.IsRejected = true;
        await Settle(900);
        Check(library.ShowRejectedBar && library.RejectedBarText.Contains(Display.Bytes(1_363_149), StringComparison.Ordinal) && library.DeleteRejectedText == Loc.Plural("Clips.Delete.All", library.Rows.Count) && InPanel<Button>("EditorDelete") is not null,
            $"252 C: «{library.RejectedBarText}» «{library.DeleteRejectedText}»");
        Shot($"252C-rechazados-{language}");
        library.IsAll = true;
        await Settle(300);
        Check(!library.ShowRejectedBar && InPanel<Button>("EditorDelete") is null, "252 C: nothing to delete elsewhere");
    }
}
