using System.Windows.Automation;
using System.Windows.Controls;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.UiRender;

/// <summary>M6.1 (D255, D267), in Spanish and English: the text pasted in the box (210), a template's draft while it is written (207), ready (197 A), with a row open wide and narrow (208 A),
/// its other states, and then through the real Host with a fake model: written, corrected, created, taken back and discarded.</summary>
sealed partial class Renderer
{
    /// <summary>What the fake model answers to a request of a draft, by its kind and what it is told.</summary>
    static string DraftAnswer(object form)
    {
        var kind = (string)form.GetType().GetProperty("Kind")!.GetValue(form)!;
        var messages = ((System.Collections.IEnumerable)form.GetType().GetProperty("Messages")!.GetValue(form)!).Cast<object>().ToList();
        var user = (string)messages[1].GetType().GetProperty("Content")!.GetValue(messages[1])!;
        static string Json(object value) => System.Text.Json.JsonSerializer.Serialize(value);
        return kind switch
        {
            "list" => Json(new { categories = user[(user.IndexOf("The text:\n", StringComparison.Ordinal) + 10)..].Split('\n').Select(l => new { name = l, about = "The speaker does it.", kind = "speech", sound_groups = Array.Empty<string>() }) }),
            "match" => "NAME: Shooter",
            "texts" => Json(new { kind = "speech", sound_groups = Array.Empty<string>(), en = new { definition = "The speaker does it in some way.", examples = new[] { "One.", "Two.", "Three." }, exclude = "Does not include the rest." } }),
            "spanish" => Json(new { definition = "El hablante lo hace de alguna manera.", examples = new[] { "Uno.", "Dos.", "Tres." }, exclude = "Queda fuera el resto." }),
            _ => "NO",
        };
    }

    static AssistantDraftCategoryDto Row(string name, string definition, AssistantDraftState state = AssistantDraftState.Ready, bool on = true, string kind = "speech", string from = "Suggestion", params AssistantTextDto[] looks) =>
        new(name, name, kind, [], new CategoryTextDto(definition, definition.Length == 0 ? [] : ["¿Alguien puede ponerse un tanque?", "Cambio, con este no hago nada.", "Así no pasamos, coge a otro."], definition.Length == 0 ? "" : "Quedan fuera pedir ayuda sin hablar del personaje y quejarse de cómo juega alguien."), on, state,
            definition.Length == 0 ? null : from == "Suggestion" ? Say("Assistant.Draft.From.Suggestion", ("name", Named("Saludar"))) : Say("Assistant.Draft.From.Model", ("model", Named("Qwen4-35B-A3B"))), looks);

    async Task ShootDraftAsync(string language)
    {
        var es = language == "es";
        var assistant = _shell.Assistant;
        (_host.Width, _host.Height) = (2048, 1152);
        assistant.IsOpen = false;
        _shell.ShowCategories();
        await Settle(600);
        assistant.IsOpen = true;
        await Settle(600);
        Check(assistant.Examples.Contains(Loc.Text("Assistant.Empty.Example8")), "the empty panel does not offer a template from a list");

        // 210: what is pasted goes apart from what I write; a few words do not.
        string[] list = ["saludo", "gracias", "recargando", "enemigo a la vista", "definitiva lista", "definitiva casi lista", "cambio de héroe", "racha"];
        assistant.Text = es ? "Crea una plantilla con esto" : "Make a template from this";
        Check(!assistant.Paste("dos\r\npalabras") && !assistant.HasPasted, "a few words go apart");
        Check(assistant.Paste(string.Join("\r\n", list)) && assistant.Pasted!.Title == Loc.Plural("Assistant.Pasted", 8) && assistant.CanSend, "a list does not go apart: " + assistant.Pasted?.Title);
        assistant.Pasted!.ToggleCommand.Execute(null);
        await Settle(300);
        Check(assistant.Pasted.Text == string.Join("\n", list) && InPanel<TextBlock>("AssistantPastedText") is not null, "«Ver» does not unfold it");
        Shot($"210-pegado-{language}");
        assistant.Paste(string.Join("\n", Enumerable.Repeat(new string('x', 100), 130)));
        Check(!assistant.CanSend && assistant.IsPastedTooLong, "a text too long can be sent");
        assistant.Pasted!.RemoveCommand.Execute(null);
        Check(!assistant.HasPasted, "the pasted text cannot be taken out");
        assistant.Text = "";

        // 207: while it is written.
        string[] definitions = ["Iniciar el contacto con un saludo dirigido a otra persona.", "Expresar gratitud por ayuda, favores o acciones recibidas.", "El hablante avisa de que está recargando, se ha quedado sin munición o le queda poca.",
            "El hablante avisa a los demás de que ve a un enemigo, dice dónde está o hacia dónde va.", "El hablante anuncia que su habilidad más fuerte está cargada, que la tiene o que va a usarla.", "El hablante dice que a su habilidad más fuerte le falta poco o pide un momento para tenerla.",
            "El hablante pide a un compañero que cambie de personaje, se lo sugiere o anuncia que cambia él.", "El hablante presume de llevar varias eliminaciones seguidas."];
        var draft = Guid.NewGuid();
        AssistantDraftDto Draft(bool writing, int left, IReadOnlyList<AssistantDraftCategoryDto> rows, params AssistantTextDto[] notes) => new(draft, "Shooter por equipos", language, writing, writing ? 2 : 0, writing ? 6 : 0, left, rows.Count(r => r.On && r.Text.Definition.Length > 0), rows, notes);
        AssistantTurnDto Asked(AssistantDraftDto dto) => new(new Guid("00000000-0000-0000-0000-000000000061"), null, null, es ? "Crea una plantilla con esto" : "Make a template from this", AssistantTurnState.Done, DateTimeOffset.UtcNow,
            [new AssistantBlockDto(Text: Say("Assistant.Draft.Found", ("categories", Amount(8)), ("known", Amount(2))) with { Count = 6 }), new AssistantBlockDto(Draft: dto)], Language: language, PastedLines: 8);
        var rows = list.Select((name, i) => i < 4 ? Row(name, definitions[i], from: i < 2 ? "Suggestion" : "Model") : Row(name, "", i == 4 ? AssistantDraftState.Writing : AssistantDraftState.Waiting)).ToList();
        assistant.SetWidth(720, keep: false);
        Talk(Asked(Draft(true, 3, rows, Say("Assistant.Draft.Note.Extraction"))));
        await Settle(500);
        var shown = assistant.Turns[^1].Blocks.OfType<AssistantDraft>().Single();
        Check(shown is { IsWriting: true, CanCreate: false, ShowWriteLeft: false } && shown.WritingText == Loc.Format("Assistant.Draft.Writing", ("at", 3), ("total", 6)) && shown.Rows[7].Under == Loc.Text("Assistant.Draft.State.Waiting"), $"while it is written it says «{shown.WritingText}»");
        Shot($"207-escribiendo-{language}");
        shown.Rows[0].ToggleCommand.Execute(null);
        // 197 A and 208 A: ready, in its place, with the open row still open.
        AssistantTextDto Near(string other) => Say("Assistant.Draft.Look.Near", ("name", Category(other)));
        rows = [.. list.Select((name, i) => Row(name, definitions[i], from: i < 2 ? "Suggestion" : "Model", looks: i == 4 ? [Near(list[5])] : i == 5 ? [Near(list[4])] : []))];
        Talk(Asked(Draft(false, 0, rows)));
        await Settle(400);
        Check(ReferenceEquals(assistant.Turns[^1].Blocks.OfType<AssistantDraft>().Single(), shown) && shown.Rows[0].IsOpen, "a draft that changes is drawn again, and its open row folds");
        shown.Rows[0].ToggleCommand.Execute(null);
        await Settle(300);
        Check(shown.CreateText == Loc.Format("Assistant.Draft.CreateWith", ("count", 8)) && shown.MarkedText.Contains(Loc.Plural("Assistant.Draft.Looks", 2), StringComparison.Ordinal), $"ready it says «{shown.MarkedText}», «{shown.CreateText}»");
        Shot($"197A-borrador-{language}");
        shown.Rows[5].ToggleCommand.Execute(null);
        await Settle(400);
        Check(shown.Rows.Count(r => r.IsOpen) == 1 && InPanel<TextBox>("AssistantDraftDefinition") is { Text: var text } && text == definitions[5], "the row does not open its fields");
        Shot($"208A-fila-{language}");
        // What is being typed stays when the draft is told again.
        shown.Rows[5].Definition = "a medio escribir";
        Talk(Asked(Draft(false, 0, [.. rows.Select(r => r with { On = r.Id != "racha" })])));
        Check(shown.Rows[5].Definition == "a medio escribir" && shown.Rows[7].IsOff, "what is being typed is lost");
        assistant.ResetWidth();
        await Settle(500);
        Shot($"208A-estrecho-{language}");
        // 210: what was left, with the small model, and the first thing after closing Clipper.
        rows = [.. list.Select((name, i) => i < 5 ? Row(name, definitions[i], from: "Model") : Row(name, "", i == 5 ? AssistantDraftState.Failed : AssistantDraftState.Waiting, looks: i == 5 ? [Say("Assistant.Draft.Look.Failed")] : []))];
        var kept = Draft(false, 3, rows, Say("Assistant.Draft.Note.Model", ("model", Named("Qwen 3.5 4B")), ("better", Named("Qwen4-35B-A3B")))) with { ErrorReason = "llm" };
        Talk(new AssistantTurnDto(Guid.NewGuid(), null, null, "", AssistantTurnState.Done, DateTimeOffset.UtcNow, [new AssistantBlockDto(Text: Say("Assistant.Draft.Kept")), new AssistantBlockDto(Draft: kept)], Language: language));
        await Settle(400);
        shown = assistant.Turns[^1].Blocks.OfType<AssistantDraft>().Single();
        Check(!assistant.Turns[^1].HasQuestion && shown is { ShowWriteLeft: true, CanCreate: true } && shown.WriteLeftText == Loc.Plural("Assistant.Draft.WriteLeft", 3) && shown.ErrorText.Length > 0, "what is left is not offered");
        Shot($"210-a-medias-{language}");
        await UseDraftAsync(language, list);
    }

    /// <summary>The real Host with a fake model: from the box to a template, and back.</summary>
    async Task UseDraftAsync(string language, string[] list)
    {
        var es = language == "es";
        var assistant = _shell.Assistant;
        assistant.NewCommand.Execute(null);
        await Settle(300);
        _reply = "CANNOT pasted list\n";
        assistant.Text = es ? "Crea una plantilla con esto" : "Make a template from this";
        assistant.Paste(string.Join("\n", list));
        assistant.SendCommand.Execute(null);
        Check(!assistant.HasPasted && assistant.Text == "", "the box keeps what was sent");
        AssistantDraft? Shown() => assistant.Turns.SelectMany(t => t.Blocks).OfType<AssistantDraft>().SingleOrDefault();
        await Until(() => Shown() is { IsWriting: false, CanCreate: true }, "a draft written");
        if (Shown() is not { } draft) return;
        Check(draft.Rows.Count == 8 && draft.Rows.All(r => r.FromText.Length > 0) && assistant.Turns[0].Pasted is not null, $"{draft.Rows.Count} rows");
        assistant.Turns[0].Pasted!.ToggleCommand.Execute(null);
        await Until(() => assistant.Turns[0].Pasted!.IsOpen, "the pasted text read again");
        // A name that is not valid is said, and the texts typed with it are saved; the name with them once it is.
        var row = draft.Rows[7];
        row.ToggleCommand.Execute(null);
        row.EditName = "a/b";
        row.Definition = es ? "Lo escribo yo." : "I write it.";
        await row.FlushAsync();
        await Until(() => row.Under == row.Definition, "the texts saved without the name");
        Check(row.HasNameError && row.Under == row.Definition && row.FromText == Loc.TextIn("Assistant.Draft.From.Own", language), $"the texts wait for the name: «{row.Under}», «{row.NameError}»");
        row.EditName = es ? "seguidas" : "in a row";
        await row.FlushAsync();
        await Until(() => row.Name == row.EditName, "the name saved");
        Check(!row.HasNameError, "a name that is valid still says it is not");
        row.IsSound = true;
        await Until(() => row is { ShowsSounds: true, HasLook: true }, "a sound without saying which");
        row.Sounds[0].IsOn = true;
        await Until(() => !row.HasLook, "its sound");
        row.AddExampleCommand.Execute(null);
        Check(row.Examples.Count == 4, "no place for another example");
        draft.Rows[0].IsOn = false;
        await Until(() => draft.CreateText == Loc.TextIn("Assistant.Draft.CreateWith", language).Replace("{count}", "7"), "one without its mark");
        draft.RenameCommand.Execute(null);
        draft.TypedName = "Game communication";
        draft.SaveNameCommand.Execute(null);
        await Until(() => draft.HasNameError, "a name that is taken");
        draft.TypedName = "Mi shooter " + language;
        draft.SaveNameCommand.Execute(null);
        await Until(() => draft is { IsNaming: false } && draft.Name == "Mi shooter " + language, "the template's name");
        await Settle(200);
        Shot($"208A-real-{language}");
        draft.CreateCommand.Execute(null);
        await Until(() => assistant.Turns[0].Blocks.OfType<AssistantCard>().Any(), "the template created");
        var card = assistant.Turns[0].Blocks.OfType<AssistantCard>().Single();
        Check(card.ShowResult && card.First.CanUndo && Shown() is null, "what was done is not in the draft's place");
        assistant.Turns[0].Blocks.OfType<AssistantLink>().Single().GoCommand.Execute(null);
        await Until(() => _shell.Page is CategoriesPageViewModel { Selected: { } selected } && selected.Name == "Mi shooter " + language, "the new template in Categorías");
        await Settle(400);
        Shot($"210-creada-{language}");
        card.First.UndoCommand.Execute(null);
        await Until(() => Shown() is not null, "the draft back");
        Shown()!.DiscardCommand.Execute(null);
        await Until(() => Shown() is null && assistant.Turns[0].Blocks.OfType<AssistantCard>().Count() == 2, "the draft discarded");
        await Settle(200);
        Shot($"210-descartada-{language}");
        assistant.NewCommand.Execute(null);
        await Settle(300);
        Check(!assistant.HasTurns, "a discarded draft comes back");
    }
}
