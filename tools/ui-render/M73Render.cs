using System.Windows.Controls;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.UiRender;

/// <summary>M7.3 (D276, D277), in Spanish and English: 222 A, the assistant looking at my project by itself. While it thinks between looks, while a look is under way, while it checks its
/// answer, once it has answered with the list under the answer, and stopped between two looks. The project and its figures are made up, given as the Host's contracts.</summary>
sealed partial class Renderer
{
    static AssistantLookDto LookAt(string kind, AssistantLookState state, int? found, string? words = null, params string[] tables) => new(kind, tables, words, found, state);

    static AssistantLooksDto Looking(IReadOnlyList<AssistantLookDto> looks, bool checking = false, bool ended = false) => new(!ended && !checking, checking, ended, looks.Count, 30, looks);

    async Task ShootLooksAsync(string language, Guid project)
    {
        var es = language == "es";
        var assistant = _shell.Assistant;
        (_host.Width, _host.Height) = (2048, 1152);
        assistant.IsOpen = false;
        _shell.ShowProjects();
        await Settle(600);
        assistant.IsOpen = true;
        await Settle(600);
        assistant.SetWidth(620, keep: false);
        var ask = es ? "¿quién tiene más clips publicados en la temporada 2? ¿y en qué categoría?" : "who has the most published clips in season 2? and in which category?";
        AssistantTurnDto Asked(AssistantTurnState state, params AssistantBlockDto[] blocks) => new(Guid.NewGuid(), project, "Mandalorian", ask, state, DateTimeOffset.UtcNow, blocks, Language: language);
        var clips = LookAt(AssistantLookKinds.Query, AssistantLookState.Done, 14, null, "source_items", "voices", "clips");
        var template = LookAt(AssistantLookKinds.Query, AssistantLookState.Done, 18, null, "project_template", "templates");
        var categories = LookAt(AssistantLookKinds.Query, AssistantLookState.Done, 11, null, "voices", "clips");

        // While it thinks what to look at next: the last row, and «Parar» instead of the waiting line.
        Talk(Asked(AssistantTurnState.Writing, new AssistantBlockDto(Looks: Looking([clips, template]))));
        await Settle(500);
        var looks = assistant.Turns[^1].Blocks.OfType<AssistantLooks>().Single();
        Check(looks is { IsGoing: true, ShowWorking: true, HasList: true } && looks.Looks.Count == 2 && !assistant.Turns[^1].ShowWaiting && InPanel<Button>("AssistantLooksStop") is not null
            && InPanel<DockPanel>("AssistantWaiting") is null && InPanel<Border>("AssistantLooksWorking") is not null, "222 A while it thinks");
        Check(looks.Looks[0].About == (es ? "Archivos, personajes y clips" : "Files, characters and clips") && looks.Looks[0].Found == (es ? "14 filas" : "14 rows"), $"a look says «{looks.Looks[0].About}» «{looks.Looks[0].Found}»");
        Shot($"222A-piensa-{language}");

        // A look under way, a file read, the comparison and the guide.
        Talk(Asked(AssistantTurnState.Writing, new AssistantBlockDto(Looks: Looking([clips, template,
            LookAt(AssistantLookKinds.Read, AssistantLookState.Done, 212, "S02E03.mkv"), LookAt(AssistantLookKinds.Compare, AssistantLookState.Done, 2), LookAt(AssistantLookKinds.Guide, AssistantLookState.Done, 3, es ? "exportar" : "export"),
            LookAt(AssistantLookKinds.Query, AssistantLookState.Failed, null, null, "clips"), LookAt(AssistantLookKinds.Query, AssistantLookState.Going, null, "Futurama", "clips")]))));
        await Settle(500);
        looks = assistant.Turns[^1].Blocks.OfType<AssistantLooks>().Single();
        Check(looks is { ShowWorking: false } && looks.Looks[^1].IsGoing && looks.Looks[^1].Other == "Futurama" && looks.Looks[2].Found == (es ? "212 frases" : "212 phrases"), "the kinds of look");
        Shot($"222A-mira-{language}");

        // While it checks its answer against what it looked at.
        Talk(Asked(AssistantTurnState.Writing, new AssistantBlockDto(Looks: Looking([clips, template, categories], checking: true))));
        await Settle(500);
        looks = assistant.Turns[^1].Blocks.OfType<AssistantLooks>().Single();
        Check(looks is { ShowWorking: true } && looks.WorkingKind == (es ? "Comprueba" : "Checks") && looks.Count == (es ? "3 de 30 consultas" : "3 of 30 lookups"), $"checking: «{looks.WorkingKind}» «{looks.Count}»");
        Shot($"222A-comprueba-{language}");

        // Answered: the answer, and the list under it.
        AssistantBlockDto Words(string text) => new(Lines: [Line(text)]);
        Talk(Asked(AssistantTurnState.Done, Words(es ? "En la temporada 2 quien más clips publicados tiene es |*Mando|: 46 de los 98. Donde más tiene es en |saludo| (12), seguida de |gracias| (9)."
                : "In season 2 the one with the most published clips is |*Mando|: 46 of the 98. Most are in |hello| (12), then |thanks| (9)."),
            new AssistantBlockDto(Looks: Looking([clips, template, categories], ended: true))));
        await Settle(500);
        looks = assistant.Turns[^1].Blocks.OfType<AssistantLooks>().Single();
        Check(looks is { IsGoing: false, ShowWorking: false } && looks.Title == (es ? "Lo que ha mirado · 3 consultas" : "What it looked at · 3 lookups") && InPanel<Button>("AssistantLooksStop") is null, $"answered: «{looks.Title}»");
        Shot($"222A-respuesta-{language}");

        // Stopped between two looks: what it looked at stays, and it says that it did not get to answer.
        Talk(Asked(AssistantTurnState.Cancelled, new AssistantBlockDto(Looks: Looking([clips], ended: true))));
        await Settle(500);
        Check(assistant.Turns[^1].CancelledText == (es ? "La has parado antes de que respondiera." : "You stopped it before it answered."), $"stopped: «{assistant.Turns[^1].CancelledText}»");
        Shot($"222A-parada-{language}");
    }
}
