using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.Tests;

/// <summary>M9: the two made-up projects of its measurement (research/m9-clipper). «Cabo Sur» has files told apart by their length, folder, language and clips, a template whose categories
/// mostly have no definition and an export profile; «Star Trek TNG» has three characters of a known series, two of them by the same actor, with the doubtful phrases that leaves. Their
/// phrases are made up. Never part of the normal run.</summary>
static class LiveClipper
{
    public const string Boat = "Cabo Sur", Series = "Star Trek TNG", Template = "Barco", Profile = "Radio";

    sealed record Made(string Folder, string Name, double Minutes, string Language, int Published, int Pending);

    /// <summary>Five under 6 minutes, three over 40, two with no clip, two in English in «Interviews», and two with the same name that say different things.</summary>
    static readonly Made[] BoatFiles =
    [
        new("Grabaciones", "Cubierta.mkv", 24, "es", 6, 1), new("Grabaciones", "Motor.mkv", 41, "es", 5, 2), new("Grabaciones", "Niebla.mkv", 62, "es", 6, 0), new("Grabaciones", "Toma 1.mkv", 2.2, "es", 2, 0),
        new("Grabaciones", "Toma 2.mkv", 3.7, "es", 1, 1), new("Grabaciones", "Prueba de radio.mkv", 4.1, "es", 1, 0), new("Grabaciones", "Puerto.mkv", 18, "es", 4, 1), new("Grabaciones", "Cocina.mkv", 9, "es", 0, 0),
        new("Interviews", "Nora at the pier.mkv", 12, "en", 3, 1), new("Interviews", "Luis on the boat.mkv", 47, "en", 4, 1), new("Interviews", "Entrevista Nora.mkv", 21, "es", 4, 1), new("Interviews", "Toma 1.mkv", 5, "es", 2, 0),
        new("Interviews", "Despedida.mkv", 5.8, "es", 1, 1), new("Interviews", "Silencio.mkv", 8, "es", 0, 0),
    ];

    static readonly Made[] SeriesFiles =
    [
        new("Episodes", "Brothers.mkv", 45, "en", 12, 14), new("Episodes", "Datalore.mkv", 45, "en", 12, 11), new("Episodes", "Family.mkv", 45, "en", 14, 2), new("Episodes", "The Measure of a Man.mkv", 45, "en", 16, 3),
    ];

    static readonly Dictionary<string, (string[] Who, string[] Does, string[] What, string[] Where)> Words = new()
    {
        ["es"] = (["La capitana", "Mi hermano", "Nadie", "El viejo barco", "Una gaviota", "Luis", "Nora", "La tormenta", "El cocinero", "Tu primo"], ["guarda", "perdió", "encontró", "vigila", "rompió", "olvida", "enciende", "vendió", "arregla", "espera"],
            ["la llave", "una lámpara", "el mapa", "tres cartas", "la radio", "el ancla", "dos remos", "la brújula", "la campana", "el timón"], ["junto al muelle", "bajo la nieve", "en la bodega", "tras la puerta", "sobre la cubierta", "al otro lado", "entre las rocas", "en la cocina", "sin decir nada", "cada invierno"]),
        ["en"] = (["The captain", "My brother", "Nobody", "The old ship", "The doctor", "Your friend", "The crew", "A stranger", "The computer", "The pilot"], ["keeps", "lost", "found", "watches", "broke", "forgets", "turns on", "sold", "repairs", "expects"],
            ["the key", "a lamp", "the map", "three letters", "the radio", "the anchor", "two crystals", "the compass", "the bell", "the wheel"], ["near the bridge", "under the snow", "in the cargo bay", "behind the door", "on the deck", "on the other side", "among the rocks", "in the kitchen", "without a word", "every winter"]),
    };

    static List<string> Said(int seed, string language, int lines)
    {
        var random = new Random(9400 + seed);
        string Of(string[] words) => words[random.Next(words.Length)];
        var (who, does, what, where) = Words[language];
        return [.. Enumerable.Range(0, lines).Select(_ => $"{Of(who)} {Of(does)} {Of(what)} {Of(where)}.")];
    }

    public static bool Needs(IEnumerable<string?> projects) => projects.Any(p => p is Boat or Series);

    /// <summary>Makes both in the copy the measurement runs on, with their originals under <paramref name="folder"/>.</summary>
    /// <param name="voices">With samples of both voices of the boat and its words apart, so the Compositor has what to work with. Only for the messages about it: the other ones were written
    /// for a project whose voices have no samples.</param>
    public static async Task MakeAsync(ClipperEngine engine, VoiceTests.FakePreparer preparer, string folder, bool voices = false)
    {
        var template = engine.CreateTemplate(new TemplateCreateRequest(Template, null)).Summary.Id;
        foreach (var name in new[] { "Saludar", "Insultar o burlarse", "Dar las gracias", "Avisar de un peligro", "Pedir ayuda" })
        {
            var id = engine.AddCategory(template, new CategoryAddRequest(name, null)).CategoryId;
            if (name == "Saludar")
                engine.UpdateCategory(template, id, new CategoryUpdateRequest(Definition: "Frases con las que alguien saluda al llegar o al encontrarse con otro.", Examples: ["Buenos días, capitana.", "Hola, Luis."], Exclude: "Las despedidas.", Language: Languages.Spanish));
        }
        engine.CreateExportProfile(new ExportProfileRequest(Profile, ExportTarget.AudioFolder, ExportFormats.Mp3, 128, 44100));
        var categories = engine.GetTemplate(template).Categories.Select(c => c.Id).ToArray();
        await MakeAsync(engine, preparer, Path.Combine(folder, "cabo"), Boat, template, BoatFiles, ["Nora", "Luis"], categories, (file, n, pending) => (n + file) % 2);
        if (voices) Sampled(engine, preparer);
        // Data's and Lore's doubtful phrases are told apart by nobody but the person: the same actor plays both.
        await MakeAsync(engine, preparer, Path.Combine(folder, "tng"), Series, BuiltInTemplates.GameCommunication, SeriesFiles, ["Data", "Lore", "Picard"], ["hello", "yes", "no", "help", "thanks"],
            (file, n, pending) => pending ? file < 2 ? n % 2 : n % 5 == 4 ? 2 : n % 2 : n % 3 == 1 && file > 1 ? 2 : n % 3);
    }

    static void Sampled(ClipperEngine engine, VoiceTests.FakePreparer preparer)
    {
        var project = engine.ListProjects().Single(p => p.Name == Boat).Id;
        engine.OpenProject(project);
        var at = engine.GetProject(project).FolderPath;
        var data = ProjectStore.ReadSources(at);
        // The words of one phrase in three are apart in one file, about as many as in a real project; in the rest they touch, and nothing can be cut out of them.
        for (var f = 0; f < BoatFiles.Length; f++)
        {
            var file = BoatFiles[f];
            var source = data.Sources.Single(s => Path.GetFileName(s.Origin.TrimEnd('\\', '/')) == file.Folder);
            var item = data.Items.Single(i => i.Name == file.Name && i.SourceId == source.Id);
            var path = Directory.GetFiles(at, Path.ChangeExtension(Path.GetFileName(item.AudioFile!), ".peaks"), SearchOption.AllDirectories).Single();
            var said = preparer.Scripts[$"{Boat[..4].Trim()}{f}"];
            File.WriteAllBytes(path, ComposerTests.PeaksOf(said, (long)(file.Minutes * 60_000), [.. said.Where((_, n) => f > 0 || n % 3 > 0).Select(l => l.Text)]));
        }
        var first = data.Items.Single(i => i.Name == "Cubierta.mkv").Id;
        var spoken = ProjectStore.ReadVoices(at).Phrases.Where(p => p.ItemId == first).ToList();
        var lines = preparer.Scripts[$"{Boat[..4].Trim()}0"];
        foreach (var voice in engine.GetVoices(project, 1, null).Voices)
            foreach (var line in lines.Where(l => l.Voice == voice.Name).DistinctBy(l => l.Text).Take(8))
                engine.SetPhraseLabel(project, spoken.MinBy(p => Math.Abs(p.StartMs - line.Start * 1000))!.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, voice.Id, null));
    }

    static async Task MakeAsync(ClipperEngine engine, VoiceTests.FakePreparer preparer, string folder, string name, string template, Made[] files, string[] characters, string[] categories, Func<int, int, bool, int> who)
    {
        var project = engine.CreateProject(name, template).Id;
        for (var i = 0; i < files.Length; i++)
        {
            var file = files[i];
            Directory.CreateDirectory(Path.Combine(folder, file.Folder));
            var lines = Math.Min(120, (int)(file.Minutes * 6));
            preparer.Scripts[$"{name[..4].Trim()}{i}"] = [.. Said(name.Length * 100 + i, file.Language, lines).Select((l, n) => new VoiceTests.Line(2 + n * 6, 5 + n * 6, l, characters[n % characters.Length]))];
            File.WriteAllText(Path.Combine(folder, file.Folder, file.Name), AcquisitionTests.FakeMedia.Content($"{name[..4].Trim()}{i}", (long)(file.Minutes * 60_000)));
        }
        foreach (var at in files.Select(f => f.Folder).Distinct()) engine.AddSources(project, new SourceAddRequest(SourceKind.Folder, [Path.Combine(folder, at)], null));
        engine.OpenProject(project);
        var until = DateTime.UtcNow.AddSeconds(90);
        ProjectSourcesDto now;
        while ((now = engine.GetSources(project)).Sources.SelectMany(s => s.Items).Count(i => i.Preparation == PreparationState.Prepared) < files.Length || now.Repeats is not { Comparing: false, Compared: > 0 })
        {
            if (DateTime.UtcNow > until) throw new TimeoutException($"{name}: not prepared and compared: " + string.Join("; ", now.Sources.SelectMany(s => s.Items).Select(i => $"{i.Name} {i.State} {i.Preparation}")) + $" {now.Repeats}");
            await Task.Delay(100);
        }
        var voices = characters.Select(c => engine.AddVoice(project, new VoiceCreateRequest(c)).Id).ToArray();
        var at0 = engine.GetProject(project).FolderPath;
        var data = ProjectStore.ReadSources(at0);
        for (var f = 0; f < files.Length; f++)
        {
            var file = files[f];
            // Two of them have the same name, in two folders.
            var source = data.Sources.Single(s => Path.GetFileName(s.Origin.TrimEnd('\\', '/')) == file.Folder);
            var item = data.Items.Single(i => i.Name == file.Name && i.SourceId == source.Id);
            var said = Said(name.Length * 100 + f, file.Language, Math.Min(120, (int)(file.Minutes * 6)));
            var clips = new List<ClipRecord>();
            for (var n = 0; n < file.Published + file.Pending; n++)
            {
                var pending = n >= file.Published;
                var whose = who(f, n, pending);
                var (text, start) = (said[n % said.Count], 2000L + n * 6000);
                clips.Add(new ClipRecord(Guid.NewGuid().ToString("N"), item.Id, ClipKind.Speech, start, start + 3000, text, null, null, voices[whose], false, categories[n % categories.Length], null,
                    pending ? ClipState.Pending : ClipState.Published, pending ? [name == Series ? ClipReasons.Voice : n % 2 == 0 ? ClipReasons.Voice : ClipReasons.Category] : [], "made-up", false, $"{f}-{n}.flac", "0", [], DateTimeOffset.UtcNow));
            }
            if (name == Boat)
            {
                // Three of Nora's under a second and one of Luis's; one phrase of Luis asked for by its words; and three rejected.
                if (file.Name == "Cubierta.mkv")
                {
                    clips[0] = clips[0] with { VoiceId = voices[0], EndMs = clips[0].StartMs + 620, Text = "¡Cuidado!" };
                    clips[2] = clips[2] with { VoiceId = voices[0], EndMs = clips[2].StartMs + 840, Text = "¡Ya voy!" };
                    clips[1] = clips[1] with { VoiceId = voices[1], Text = "Nadie esconde la campana" };
                }
                if (file.Name == "Niebla.mkv")
                {
                    clips[0] = clips[0] with { VoiceId = voices[0], EndMs = clips[0].StartMs + 700, Text = "Hola." };
                    clips[1] = clips[1] with { VoiceId = voices[1], EndMs = clips[1].StartMs + 910, Text = "No." };
                    clips[4] = clips[4] with { State = ClipState.Rejected };
                }
                if (file.Name is "Motor.mkv" or "Puerto.mkv") clips[3] = clips[3] with { State = ClipState.Rejected };
            }
            if (clips.Count == 0) continue;
            ProjectStore.SaveExtraction(at0, new ExtractionRecord(item.Id, "made-up", ExtractionStage.Done, null, clips.Count(c => c.State == ClipState.Published), clips.Count(c => c.State == ClipState.Pending), DateTimeOffset.UtcNow), clips, _ => { });
        }
        using var database = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Path.Combine(at0, "clipper-project.db"), Pooling = false }.ToString());
        database.Open();
        foreach (var file in files)
        {
            using var command = database.CreateCommand();
            command.CommandText = "UPDATE source_items SET detected_language = $language WHERE name = $name; UPDATE preparations SET language = $language WHERE item_id IN (SELECT id FROM source_items WHERE name = $name)";
            command.Parameters.AddWithValue("$language", file.Language);
            command.Parameters.AddWithValue("$name", file.Name);
            command.ExecuteNonQuery();
        }
    }
}
