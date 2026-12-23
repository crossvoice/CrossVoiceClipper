using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using CrossVoiceClipper.Engine.Infrastructure.Categories;

namespace CrossVoiceClipper.Tests;

/// <summary>D298: a made-up project for the measurement of files taken out or excluded: «Faro Norte», whose files say made-up sentences and hold made-up clips. Three of them start with
/// «[OLD]», of which two have another copy, and one ends with it. Never part of the normal run.</summary>
static class LiveFiles
{
    public const string Project = "Faro Norte";

    /// <summary>Each file: its folder, its name, which text it says, how many lines of it, its clips published and doubtful.</summary>
    static readonly (string Folder, string Name, int Text, int Lines, int Published, int Pending)[] Files =
    [
        ("Grabaciones", "Ensayo general.mkv", 1, 120, 9, 3), ("Grabaciones", "Faro 01.mkv", 2, 120, 12, 2), ("Grabaciones", "Faro 02.mkv", 3, 120, 11, 1), ("Grabaciones", "Faro 04 [OLD].mkv", 4, 120, 8, 0),
        ("Grabaciones", "Faro 05.mkv", 5, 120, 10, 4), ("Grabaciones", "TMP_ruido.mkv", 6, 3, 1, 0), ("Grabaciones", "[OLD] Faro 01.mkv", 2, 120, 7, 1), ("Grabaciones", "[OLD] Faro 02.mkv", 3, 120, 6, 0),
        ("Grabaciones", "[OLD] Faro 03.mkv", 7, 120, 5, 2), ("Entrevistas", "Entrevista Luis 720p.mkv", 8, 120, 4, 1), ("Entrevistas", "Entrevista Nora 720p.mkv", 9, 120, 6, 1),
    ];

    /// <summary>The ones that the requests of the measurement name and the conversations do not have.</summary>
    static readonly (string Folder, string Name, int Text, int Lines, int Published, int Pending)[] More = [("Grabaciones", "Faro 03.mkv", 10, 120, 6, 1), ("Grabaciones", "TMP_prueba.wav", 11, 120, 2, 0)];

    static readonly string[] Who = ["La capitana", "El farero", "Mi hermano", "Nadie", "El viejo barco", "Una gaviota", "El cartero", "Nora", "Luis", "La tormenta", "Tu vecina", "El médico", "Aquel marinero", "La niña", "El perro", "Un extraño"],
        Does = ["guarda", "perdió", "encontró", "vigila", "esconde", "rompió", "dibuja", "olvida", "enciende", "recuerda", "vendió", "arregla", "espera", "persigue", "prometió", "abandona"],
        What = ["la llave", "una lámpara", "el mapa", "tres cartas", "la radio", "un cuaderno", "la escalera", "el ancla", "dos remos", "la brújula", "un pañuelo", "la campana", "el reloj", "una moneda", "la red", "el timón"],
        Where = ["junto al muelle", "bajo la nieve", "en la bodega", "tras la puerta", "cerca del acantilado", "sobre el tejado", "dentro del faro", "al otro lado", "entre las rocas", "en la cocina", "frente a la isla", "por el sendero"],
        When = ["antes del alba", "cada invierno", "sin decir nada", "cuando sube la marea", "desde hace años", "con mucho cuidado", "a medianoche", "por última vez", "mientras llueve", "después de cenar", "sin querer", "otra vez"];

    static List<string> Said(int text, int lines)
    {
        var random = new Random(9100 + text);
        string Of(string[] words) => words[random.Next(words.Length)];
        return [.. Enumerable.Range(0, lines).Select(_ => $"{Of(Who)} {Of(Does)} {Of(What)} {Of(Where)} {Of(When)}.")];
    }

    /// <summary>Makes the project in the copy the measurement runs on, with its originals under <paramref name="folder"/>.</summary>
    public static async Task MakeAsync(ClipperEngine engine, VoiceTests.FakePreparer preparer, string folder, bool more = false)
    {
        var Files = more ? [.. LiveFiles.Files, .. More] : LiveFiles.Files;
        var project = engine.CreateProject(Project, BuiltInTemplates.GameCommunication).Id;
        for (var i = 0; i < Files.Length; i++)
        {
            var (at, name, text, lines, _, _) = Files[i];
            Directory.CreateDirectory(Path.Combine(folder, at));
            preparer.Scripts["faro" + i] = [.. Said(text, lines).Select((l, n) => new VoiceTests.Line(2 + n * 4, 5 + n * 4, l, n % 3 == 0 ? "Luis" : "Nora"))];
            File.WriteAllText(Path.Combine(folder, at, name), AcquisitionTests.FakeMedia.Content("faro" + i, 600_000));
        }
        foreach (var at in Files.Select(f => f.Folder).Distinct()) engine.AddSources(project, new SourceAddRequest(SourceKind.Folder, [Path.Combine(folder, at)], null));
        engine.OpenProject(project);
        var until = DateTime.UtcNow.AddSeconds(60);
        ProjectSourcesDto now;
        while ((now = engine.GetSources(project)).Sources.SelectMany(s => s.Items).Count(i => i.Preparation == PreparationState.Prepared) < Files.Length || now.Repeats is not { Comparing: false, Compared: > 0 })
        {
            if (DateTime.UtcNow > until)
                throw new TimeoutException("the made-up project: not prepared and compared: " + string.Join("; ", now.Sources.SelectMany(s => s.Items).Select(i => $"{i.Name} {i.State} {i.Preparation}")) + $" {now.Repeats}");
            await Task.Delay(100);
        }
        Guid[] voices = [engine.AddVoice(project, new VoiceCreateRequest("Nora")).Id, engine.AddVoice(project, new VoiceCreateRequest("Luis")).Id];
        var at0 = engine.GetProject(project).FolderPath;
        string[] categories = ["hello", "yes", "no", "help", "thanks"];
        var stored = ProjectStore.ReadSources(at0).Items.ToDictionary(i => i.Name);
        for (var f = 0; f < Files.Length; f++)
        {
            var (_, name, text, lines, published, pending) = Files[f];
            var item = stored[name];
            var said = Said(text, lines);
            var clips = Enumerable.Range(0, published + pending).Select(n => new ClipRecord(Guid.NewGuid().ToString("N"), item.Id, ClipKind.Speech, 2000 + n * 4000, 5000 + n * 4000, said[n % said.Count], null, null, voices[n % 2], false,
                categories[n % categories.Length], null, n < published ? ClipState.Published : ClipState.Pending, [], "made-up", false, $"{f}-{n}.flac", "0", [], DateTimeOffset.UtcNow)).ToList();
            ProjectStore.SaveExtraction(at0, new ExtractionRecord(item.Id, "made-up", ExtractionStage.Done, null, published, pending, DateTimeOffset.UtcNow), clips, _ => { });
        }
    }
}
