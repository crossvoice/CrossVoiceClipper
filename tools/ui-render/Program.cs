using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.UiRender;

/// <summary>Renders the Desktop's real S2 screens to PNG without showing a window: the views are
/// laid out in never-shown HwndSources, bound to the real view models, which talk to a real Host
/// running in this process with isolated data. usage: UiRender [output folder]</summary>
static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        var output = Path.GetFullPath(args.Length > 0 ? args[0] : "ui-render");
        // S3: «--s3 store fixtures» renders the sources screens with a real model store (tools and
        // models installed), so acquisition, language detection and link checks are real.
        var at = Array.IndexOf(args, "--s3");
        (string Store, string Fixtures)? s3 = at >= 0 && args.Length > at + 2 ? (args[at + 1], args[at + 2]) : null;
        // S4: «--s4» renders the voices screens with fake media, language and preparation (no models).
        var s4 = args.Contains("--s4");
        // S5: «--s5» renders the Extraction tab and the Library with the mockups' illustrative data.
        var s5 = args.Contains("--s5");
        // S7: «--s7» renders the Library's clip editor (71 A, 72, 73, 74) with S5's data and S7's fields.
        var s7 = args.Contains("--s7");
        // S8: «--s8» renders the Exportación tab, the export profiles and the export folder in Ajustes.
        var s8 = args.Contains("--s8");
        // s8.1: «--s8.1» renders the Models page with an imported split model that lacks a part.
        var s81 = args.Contains("--s8.1");
        // S9: «--s9» renders the audio track step (91 A), sheet 92's track notes and sheet 93's notices.
        var s9 = args.Contains("--s9");
        // S10 and S11.4b: «--s10» renders «Incidencias» and «Informar en GitHub» (101 A), the text it copies (121 B) and the
        // version notice (103 A).
        var s10 = args.Contains("--s10");
        // «--player» drives the exact player with silent pieces (my S4 check); it renders nothing.
        var player = args.Contains("--player");
        // n2.14: «--moment-frame cut.mp4 out.png» checks that a prepared moment shows its first picture before «Reproducir».
        var frame = Array.IndexOf(args, "--moment-frame") is var frameAt and >= 0 && frameAt + 2 < args.Length ? (args[frameAt + 1], args[frameAt + 2]) : ((string, string)?)null;
        // «--moment-player folder» drives that player with a folder's silent cuts, refused ones too; it renders nothing.
        var moments = Array.IndexOf(args, "--moment-player") is var momentsAt and >= 0 && momentsAt + 1 < args.Length ? args[momentsAt + 1] : null;
        // N1: «--n1» renders the first start's step 3, Categories with its welcome strip and the empty Projects page (Categories first).
        var n1 = args.Contains("--n1");
        // D235: «--d235» renders 170 C (a folder's episodes gone from it: the filter, the selection, its bar) and the shared dialog.
        var d235 = args.Contains("--d235");
        // M1 (D247): «--m1» renders 172 A, 173 A, 174 B and 175 A with the real catalog on a fake RTX 3070 with 8 GB.
        var m1 = args.Contains("--m1");
        // M2 (D249): «--m2» renders 176 D, 177 A, 178 B and 179 A with B, and checks the Library with 70.000 clips and Fuentes' big folder.
        var m2 = args.Contains("--m2");
        // M3 (D251): «--m3» renders 180 A: the switch in Ajustes, the project's choice and the Library's chip.
        var m3 = args.Contains("--m3");
        // M4 (D254): «--m4» renders 182 B (the Library's grid and decision), 183 A (a project's cover) and 184 A (the cover in the .cvo).
        // «--es» or «--en» renders one language, so both can run at the same time into the same folder.
        var m4 = args.Contains("--m4");
        // M5 (D253): «--m5» renders 185 A and 186 A, a project duplicated by parts; it takes «--es» or «--en» too.
        var m5 = args.Contains("--m5");
        // M8 (D255, D256): «--m8» renders the assistant's panel (194 A to 199, 203 A, 204); it takes «--es» or «--en» too.
        var m8 = args.Contains("--m8");
        // M6.1 (D255, D267): «--m61» renders a template's draft in that panel (197 A, 207 to 210); it takes «--es» or «--en» too.
        var m61 = args.Contains("--m61");
        // M7.4 (D270, D271): «--m74» renders Fuentes' repeated files (214 A) and the assistant's card of them (215 A, 216); it takes «--es» or «--en» too.
        var m74 = args.Contains("--m74");
        // D298: «--files-card» renders the assistant's cards about files taken out and excluded; it takes «--es», «--en» or «--languages» too.
        var filesCard = args.Contains("--files-card");
        // 227 A: «--library-order» orders the Library of 70.000 clips by each header, times it and renders it ordered by Personaje.
        var libraryOrder = args.Contains("--library-order");
        // 31: a template copied before the dialog's list arrives.
        var templateCopy = args.Contains("--template-copy");
        // M6.2 (D272, D273): «--m62» renders the assistant's requests to wikis (217 as chosen, 218 A, 219 A, 220) and the internet's permission; it takes «--es» or «--en» too.
        var m62 = args.Contains("--m62");
        // M7.3 (D276, D277): «--m73» renders 222 A, the assistant looking at my project by itself; it takes «--es» or «--en» too.
        var m73 = args.Contains("--m73");
        // The vertical-screen audit: «--narrow» lays out every page at decreasing widths and lists what is cut; it takes «--es» or «--en» too.
        var narrow = args.Contains("--narrow");
        // D292: «--images» renders images with a question (248 A, 251 A, 249); it takes «--es» or «--en» too.
        var images = args.Contains("--images");
        // M9: «--m9» renders the new cards (256 C, 257 A, 258), the limit of looks (255 A), an answer's pages and files (259 A) and the rejected clips (252 C); it takes «--es» or «--en» too.
        var m9 = args.Contains("--m9");
        // D307: «--voices-named» renders «Buscar donde dicen su nombre» on a character's page (261 A, 262); it takes «--es», «--en» or «--languages» too.
        var voicesNamed = args.Contains("--voices-named");
        // D314: «--voices-enough» renders when a character has enough answers (264 A and C, 265); it takes «--es», «--en» or «--languages» too.
        var voicesEnough = args.Contains("--voices-enough");
        string[] languages = args.Contains("--es") ? [Languages.Spanish] : args.Contains("--en") ? [Languages.English]
            : Array.IndexOf(args, "--languages") is var some and >= 0 && some + 1 < args.Length ? args[some + 1].Split(',') : [Languages.Spanish, Languages.English];
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        foreach (var name in new[] { "Brand", "Typography", "Controls" })
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"pack://application:,,,/CrossVoiceClipper.Desktop;component/Theme/{name}.xaml") });
        // The Desktop's font path is relative to the entry assembly; point it at the Desktop's.
        app.Resources["Clipper.Font"] = new FontFamily(new Uri("pack://application:,,,/CrossVoiceClipper.Desktop;component/"), "./Fonts/#Noto Sans, Segoe UI");
        var code = 0;
        app.Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                if (frame is { } cut) code = await MomentFrameCheck.RunAsync(cut.Item1, cut.Item2);
                else if (moments is not null) code = await MomentPlayerCheck.RunAsync(moments);
                else if (player) code = await PlayerCheck.RunAsync();
                else if (s4) code = await new Renderer(output).RunVoicesAsync();
                else if (s5) code = await new Renderer(output).RunExtractionAsync();
                else if (s7) code = await new Renderer(output).RunEditingAsync();
                else if (s8) code = await new Renderer(output).RunExportsAsync();
                else if (s81) code = await new Renderer(output).RunSplitModelsAsync();
                else if (s9) code = await new Renderer(output).RunRobustnessAsync();
                else if (s10) code = await new Renderer(output).RunReportsAsync();
                else if (n1) code = await new Renderer(output).RunOrderAsync();
                else if (d235) code = await new Renderer(output).RunSourcesGoneAsync();
                else if (m1) code = await new Renderer(output).RunRecommendedModelAsync();
                else if (m2) code = await new Renderer(output).RunLargeProjectsAsync();
                else if (m3) code = await new Renderer(output).RunLevelAsync();
                else if (m4) code = await new Renderer(output).RunGridAndCoversAsync(languages);
                else if (m5) code = await new Renderer(output).RunDuplicateAsync(languages);
                else if (m8 || m61) code = await new Renderer(output).RunAssistantAsync(languages, drafts: m61);
                else if (m62) code = await new Renderer(output).RunAssistantAsync(languages, web: true);
                else if (m73) code = await new Renderer(output).RunAssistantAsync(languages, looks: true);
                else if (m9) code = await new Renderer(output).RunAssistantAsync(languages, itself: true);
                else if (images) code = await new Renderer(output).RunAssistantAsync(languages, images: true);
                else if (filesCard) code = await new Renderer(output).RunFilesCardAsync(languages);
                else if (m74) code = await new Renderer(output).RunRepeatsAsync(languages);
                else if (libraryOrder) code = await new Renderer(output).RunLibraryOrderAsync();
                else if (templateCopy) code = await new Renderer(output).RunTemplateCopyAsync();
                else if (voicesNamed) code = await new Renderer(output).RunVoicesNamedAsync(languages);
                else if (voicesEnough) code = await new Renderer(output).RunVoicesEnoughAsync(languages);
                else if (narrow) code = await new Renderer(output).RunNarrowAsync(languages, shellOnly: args.Contains("--shell"));
                else if (s3 is { } live) await new Renderer(output).RunSourcesAsync(live.Item1, live.Item2);
                else await new Renderer(output)
                {
                    AllLanguages = args.Contains("--all-languages"),
                    // «--languages ar,ja»: those alone after Spanish and English.
                    OnlyLanguages = Array.IndexOf(args, "--languages") is var only and >= 0 && only + 1 < args.Length ? args[only + 1].Split(',') : [],
                }.RunAsync();
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); code = 1; }
            finally { app.Shutdown(); }
        });
        app.Run();
        return code;
    }
}

sealed partial class Renderer(string output)
{
    const int WsPopup = unchecked((int)0x80000000);
    readonly string _temp = Path.Combine(Path.GetTempPath(), "clipper-ui-render", Guid.NewGuid().ToString("N")[..8]);
    /// <summary>I2: the main screens in every language Clipper ships, not German alone.</summary>
    public bool AllLanguages { get; init; }
    public string[] OnlyLanguages { get; init; } = [];
    bool _allLanguages => AllLanguages;
    HostConnection _connection = null!;
    ShellViewModel _shell = null!;
    HwndSource? _source;
    Border _host = null!;
    readonly List<string> _problems = [];

    HostClient Client => _connection.Client;
    string _data = "";

    public async Task RunAsync()
    {
        Directory.CreateDirectory(output);
        var data = Path.Combine(_temp, "data");
        _data = data;
        _connection = new HostConnection(data);
        var host = HostApp.Build(new ClipperHostOptions { PipeName = _connection.PipeName, Engine = new EngineOptions { DataDirectory = data } });
        await host.StartAsync();
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });

            _shell.ShowProjects();
            await Settle();
            Shot("32C-sin-proyectos");

            var ids = await SeedAsync();
            await ShootAsync(ids, "es");
            await Client.SetLanguageAsync(Languages.English);
            Loc.Instance.SetLanguage(Languages.English);
            await ShootAsync(ids, "en");
            // I1, I2: the main screens in every other language Clipper ships (with «--all-languages»; German alone otherwise, the pilot with the
            // longest words); cut.txt lists the texts that do not fit their place. I3: Arabic is drawn right to left.
            foreach (var other in Languages.Supported.Where(l => l is not (Languages.Spanish or Languages.English) && (OnlyLanguages.Length > 0 ? OnlyLanguages.Contains(l) : _allLanguages || l == "de")))
            {
                await Client.SetLanguageAsync(other);
                Loc.Instance.SetLanguage(other);
                await ShootAsync(ids, other);
            }
            await Client.SetLanguageAsync(Languages.English);

            // A change of template (D82), as the dialog makes it, then the project's settings.
            Loc.Instance.SetLanguage(Languages.Spanish);
            await Client.SetProjectTemplateAsync(ids.Tarkov, "game-communication");
            var after = await Client.ProjectAsync(ids.Tarkov);
            if (after.Template is not { TemplateId: "game-communication", EnabledCount: 18 }) _problems.Add($"change: project at {after.Template?.TemplateId} with {after.Template?.EnabledCount} on");
            await OpenAsync(ids.Tarkov, settingsTab: true);
            Shot("33B-tras-cambiar-es");

            await CheckCategoryEditorAsync(ids.TemplateId);
        }
        finally
        {
            _source?.Dispose();
            await host.StopAsync();
            await host.DisposeAsync();
            try { Directory.Delete(_temp, recursive: true); } catch (IOException) { }
        }
        var diagnostics = await Task.FromResult(_problems);
        File.WriteAllLines(Path.Combine(output, "problems.txt"), diagnostics);
        File.WriteAllLines(Path.Combine(output, "cut.txt"), _cut.Distinct());
        Console.WriteLine(diagnostics.Count == 0 ? "no problems" : "problems:\n" + string.Join("\n", diagnostics));
    }

    sealed record Ids(Guid Tarkov, Guid Old, string TemplateId, Guid Orphan);

    /// <summary>Slice S3 (D80): the Sources tab (41 B) while files are copied and once they are
    /// ready, the empty project (42 C), the add dialog with a checked link (42 A), the preview with a
    /// range (43 A) and the tools row on the Models page, in Spanish and English. The Host uses the
    /// given model store, so every state shown was reached by the real tools and models.</summary>
    public async Task RunSourcesAsync(string store, string fixtures)
    {
        Directory.CreateDirectory(output);
        var data = Path.Combine(_temp, "data");
        _data = data;
        _connection = new HostConnection(data);
        var host = HostApp.Build(new ClipperHostOptions
        {
            PipeName = _connection.PipeName,
            Engine = new EngineOptions { DataDirectory = data, Models = new ModelsOptions { StoreFolder = Path.GetFullPath(store), ResumeOnStart = false } },
        });
        await host.StartAsync();
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });
            var mandalorian = await Client.CreateProjectAsync("Mandalorian", "game-communication");
            var tarkov = await Client.CreateProjectAsync("Escape from Tarkov", "squire-boy");

            // 42 C: a project with no sources.
            await OpenSourcesAsync(tarkov.Id);
            Shot("42C-sin-fuentes-es");

            // 41 B while copying, then ready.
            var season = Path.Combine(_temp, "Originales", "Temporada 1");
            Directory.CreateDirectory(season);
            File.Copy(Path.Combine(fixtures, "excerpts", "futurama-s01e01.wav"), Path.Combine(season, "S01E01.wav"));
            File.Copy(Path.Combine(fixtures, "excerpts", "rickmorty-s01e01.wav"), Path.Combine(season, "S01E02.wav"));
            File.Copy(Path.Combine(fixtures, "excerpts", "neenoh-stream.wav"), Path.Combine(season, "S01E03.wav"));
            var behind = Path.Combine(_temp, "Originales", "Detrás de las cámaras.wav");
            File.Copy(Path.Combine(fixtures, "excerpts", "squireboy-battlecries.wav"), behind);
            var sources = await OpenSourcesAsync(mandalorian.Id);
            await sources.DropAsync([season, behind]);
            await Settle(250);
            Shot("41B-copiando-es");
            await WaitReadyAsync(mandalorian.Id, 4);
            await sources.RefreshAsync();
            await Settle();
            Shot("41B-fuentes-es");

            // 43 A: the preview of the single file, with a range.
            var row = sources.Rows.First(r => !r.IsFolder);
            sources.OpenDetail(row);
            await Settle(1500);
            if (sources.Detail is { } detail)
            {
                detail.IsRanged = true;
                detail.RangeStart = 12_000;
                detail.RangeEnd = 150_000;
                await Settle(1500);
            }
            else _problems.Add("43A: the preview did not open");
            if (sources.Detail is { AudioReady: false }) _problems.Add("43A: Windows did not open the FLAC copy for playback");
            Shot("43A-tramo-es");
            sources.CloseDetail();

            // 42 A: the add dialog with a checked link.
            await ShotDialogAsync("42A-anadir-enlace-es", new AddSourceDialog(_shell, new Dialogs(), mandalorian.Id, "https://www.youtube.com/watch?v=jNQXAC9IVRw"), 9000);
            await ShotDialogAsync("42A-enlace-rechazado-es", new AddSourceDialog(_shell, new Dialogs(), mandalorian.Id, "https://www.youtube.com/playlist?list=PLbpi6ZahtOH6Blw3RGYpWkSByi_T7Rygb"), 9000);

            // The tools row on the Models page (41 sheet, case 9).
            _shell.ShowModels();
            await Settle(1500);
            Shot("21A-herramientas-es");

            // English.
            await Client.SetLanguageAsync(Languages.English);
            Loc.Instance.SetLanguage(Languages.English);
            sources = await OpenSourcesAsync(mandalorian.Id);
            await Settle();
            Shot("41B-fuentes-en");
            await OpenSourcesAsync(tarkov.Id);
            Shot("42C-sin-fuentes-en");
            sources = await OpenSourcesAsync(mandalorian.Id);
            sources.OpenDetail(sources.Rows.First(r => !r.IsFolder));
            await Settle(1500);
            Shot("43A-tramo-en");
            sources.CloseDetail();
            await ShotDialogAsync("42A-anadir-enlace-en", new AddSourceDialog(_shell, new Dialogs(), mandalorian.Id, "https://www.youtube.com/watch?v=jNQXAC9IVRw"), 9000);
            var final = await Client.SourcesAsync(mandalorian.Id);
            var stored = final.Sources.Single(s => s.Kind == SourceKind.File).Range;
            if (stored is not { StartMs: 12_000, EndMs: 150_000 }) _problems.Add($"43A: the range was not stored: {stored}");
            foreach (var item in final.Sources.SelectMany(s => s.Items))
                if (item.State != SourceItemState.Ready) _problems.Add($"41B: {item.Name} is {item.State} {item.ErrorCode}");
        }
        finally
        {
            _source?.Dispose();
            await host.StopAsync();
            await host.DisposeAsync();
            try { Directory.Delete(_temp, recursive: true); } catch (IOException) { }
        }
        File.WriteAllLines(Path.Combine(output, "problems.txt"), _problems);
        Console.WriteLine(_problems.Count == 0 ? "no problems" : "problems:\n" + string.Join("\n", _problems));
    }

    async Task<SourcesViewModel> OpenSourcesAsync(Guid id)
    {
        await _shell.OpenProjectAsync(await Client.ProjectAsync(id));
        var project = (ProjectViewModel)_shell.Page!;
        project.IsSourcesTab = true;
        await project.Sources.RefreshAsync();
        await Settle();
        return project.Sources;
    }

    async Task WaitReadyAsync(Guid project, int count)
    {
        var until = DateTime.UtcNow.AddMinutes(5);
        while (DateTime.UtcNow < until)
        {
            var items = (await Client.SourcesAsync(project)).Sources.SelectMany(s => s.Items).ToList();
            if (items.Count >= count && items.All(i => i.State is SourceItemState.Ready or SourceItemState.Failed)) return;
            await Task.Delay(300);
        }
        _problems.Add("41B: the sources did not finish in 5 minutes");
    }

    /// <summary>Drives the Categories page's view models through «Usar», «Deshacer», a late edit
    /// and a double «x», and checks what the Engine stored (review of D72–D74, findings 1, 2, 7).
    /// Problems go to problems.txt.</summary>
    async Task CheckCategoryEditorAsync(string templateId)
    {
        _shell.ShowCategories();
        await Settle();
        var page = _shell.Categories;
        page.Selected = page.Templates.First(t => t.Id == templateId);
        await Settle();
        var chip = page.Chips.FirstOrDefault(c => c.Name == "Nueva categoría");
        if (chip is null) { _problems.Add("check: no «Nueva categoría»"); return; }
        page.SelectedChip = chip;
        await Settle();
        var id = chip.Id;

        async Task<CategoryDto> Stored() => (await Client.TemplateAsync(templateId)).Categories.First(c => c.Id == id);
        static string Definition(CategoryDto c) => c.Texts.Values.First().Definition;

        // 1. Text typed before «Usar» comes back with «Deshacer».
        var editor = page.Editor!;
        editor.Definition = "Texto propio de prueba";
        await editor.FlushAsync();
        editor.UseSuggestionCommand.Execute(editor.SuggestionRows.First());
        await Settle(1500);
        if ((await Stored()).Name == "Nueva categoría") _problems.Add("check: «Usar» did not fill the category");
        if (page.Editor is not { HasSuggestionUndo: true } filled) { _problems.Add("check: no «Deshacer» after «Usar»"); return; }
        filled.UndoSuggestionCommand.Execute(null);
        await Settle(1500);
        var undone = await Stored();
        if (undone.Name != "Nueva categoría" || Definition(undone) != "Texto propio de prueba")
            _problems.Add($"check: «Deshacer» stored «{undone.Name}» / «{Definition(undone)}»");
        if (page.Editor is not { ShowsSuggestions: true }) _problems.Add("check: the suggestions did not come back after «Deshacer»");

        // 2. A late edit right before «Deshacer» does not land after it.
        page.Editor!.UseSuggestionCommand.Execute(page.Editor.SuggestionRows.First());
        await Settle(1500);
        var late = page.Editor!;
        late.Definition = "Tecleado justo antes";
        late.UndoSuggestionCommand.Execute(null);
        await Settle(2500);
        var final = await Stored();
        if (Definition(final) != "Texto propio de prueba") _problems.Add($"check: after a late edit the Engine stored «{Definition(final)}»");
        if (page.Editor?.Definition != Definition(final)) _problems.Add($"check: the editor shows «{page.Editor?.Definition}», the Engine «{Definition(final)}»");

        // A removal asks first (D83) in a modal window, which an off-screen run cannot open.
        Console.WriteLine("checked the category editor");
    }

    /// <summary>The mockups' situation (docs/design/s2-categories-20261118/README.md).</summary>
    async Task<Ids> SeedAsync()
    {
        var template = (await Client.CreateTemplateAsync(new TemplateCreateRequest("Tarkov PMC", "squire-boy"))).Summary.Id;
        await Client.CreateTemplateAsync(new TemplateCreateRequest("Vacía", null));
        await Client.CreateProjectAsync("Mandalorian", "game-communication");
        await Client.CreateProjectAsync("Collinfurze", "game-communication");
        var tarkov = (await Client.CreateProjectAsync("Escape from Tarkov", template)).Id;
        var old = (await Client.CreateProjectAsync("Antiguo")).Id;
        // A project whose template is deleted chooses another (D83).
        var gone = (await Client.CreateTemplateAsync(new TemplateCreateRequest("Partida antigua", "game-communication"))).Summary.Id;
        var orphan = (await Client.CreateProjectAsync("Huérfano", gone)).Id;
        await Client.DeleteTemplateAsync(gone);
        var categories = (await Client.TemplateAsync(template)).Categories;
        string Id(string name) => categories.First(c => c.Name == name).Id;
        foreach (var name in new[] { "Sit", "Whinging", "Bye" }) await Client.SetCategoryEnabledAsync(tarkov, Id(name), false);

        // Edits that reach the project at once (D83): Grenade and Extract added, Sit removed,
        // Reviving renamed, Enemy redefined.
        await Client.UpdateCategoryAsync(template, Id("Reviving"), new CategoryUpdateRequest(Name: "Healing"));
        await Client.UpdateCategoryAsync(template, Id("Enemy"), new CategoryUpdateRequest(Definition: "El hablante avisa de jugadores enemigos cerca o a la vista.", Language: Languages.Spanish));
        await Client.RemoveCategoryAsync(template, Id("Sit"));
        foreach (var (name, definition) in new[] { ("Grenade", "El hablante avisa de una granada o anuncia que lanza una."), ("Extract", "El hablante habla de ir a la extracción o de salir de la partida.") })
        {
            var added = await Client.AddCategoryAsync(template, new CategoryAddRequest(name, null));
            await Client.UpdateCategoryAsync(template, added.CategoryId, new CategoryUpdateRequest(Definition: definition, Language: Languages.Spanish));
        }

        // More edits: Scav added, Enemy edited, Bye removed.
        var scav = await Client.AddCategoryAsync(template, new CategoryAddRequest("Scav", null));
        await Client.UpdateCategoryAsync(template, scav.CategoryId, new CategoryUpdateRequest(
            Definition: "El hablante avisa de que hay scavs (enemigos que controla la partida) cerca o a la vista.",
            Examples: ["¡Scav a la izquierda!", "Cuidado, hay scavs en la gasolinera.", "Oigo scavs por la carretera."],
            Exclude: "Avisos de jugadores enemigos y órdenes de atacar.", Language: Languages.Spanish));
        await Client.UpdateCategoryAsync(template, Id("Enemy"), new CategoryUpdateRequest(Definition: "El hablante avisa de jugadores enemigos cerca o a la vista, sin pedir una acción concreta.", Language: Languages.Spanish));
        await Client.RemoveCategoryAsync(template, Id("Bye"));
        // A new category without a definition: the editor offers the suggestions (D73).
        await Client.AddCategoryAsync(template, new CategoryAddRequest("Nueva categoría", null));

        // A later Clipper's version of Game communication waiting for the user's choice (D72):
        // what the Engine records when the user had edited it.
        using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Path.Combine(_data, "clipper.db"), Pooling = false }.ToString()))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "UPDATE templates SET builtin_pending = 2, builtin_edited = 1 WHERE id = 'game-communication';";
            command.ExecuteNonQuery();
        }
        return new Ids(tarkov, old, template, orphan);
    }

    async Task ShootAsync(Ids ids, string language)
    {
        _shell.ShowProjects();
        await Settle();
        var row = _shell.Projects.Items.FirstOrDefault(i => i.Id == ids.Tarkov);
        if (row is not null) _shell.Projects.Selected = row;
        await Settle(300);
        Shot($"01-proyectos-{language}");

        _shell.ShowCategories();
        await Settle();
        var categories = _shell.Categories;
        categories.Selected = categories.Templates.First(t => t.Id == ids.TemplateId);
        await Settle();
        categories.SelectedChip = categories.Chips.First(c => c.Name == "Scav");
        await Settle();
        Shot($"31A-categorias-{language}");

        categories.SelectedChip = categories.Chips.First(c => c.Name == "Nueva categoría");
        await Settle();
        Shot($"31A-nueva-categoria-sugerencias-{language}");
        await TallShotAsync($"31A-nueva-categoria-sugerencias-alta-{language}");
        if (categories.Editor is { } editor)
        {
            editor.SuggestionQuery = language == "es" ? "enem" : "enem";
            await Settle(300);
            Shot($"31A-sugerencias-buscar-{language}");
            editor.SuggestionQuery = "";
        }

        var empty = categories.Templates.FirstOrDefault(t => t.Name == "Vacía");
        if (empty is not null)
        {
            categories.Selected = empty;
            await Settle();
            Shot($"31A-plantilla-vacia-{language}");
        }

        categories.Selected = categories.Templates.First(t => t.Id == "squire-boy");
        await Settle();
        categories.SelectedChip = categories.Chips.First(c => c.Name == "Laugh");
        await Settle();
        Shot($"31A-plantilla-de-serie-{language}");
        await TallShotAsync($"31A-plantilla-de-serie-alta-{language}");
        categories.CategoryQuery = "re";
        await Settle(300);
        Shot($"31A-buscar-categoria-{language}");
        categories.CategoryQuery = "";

        categories.Selected = categories.Templates.First(t => t.Id == "game-communication");
        await Settle();
        Shot($"31A-aviso-de-clipper-{language}");

        var tarkov = await OpenAsync(ids.Tarkov, settingsTab: true);
        Shot($"33B-ajustes-del-proyecto-{language}");
        tarkov.IsSummaryTab = true;
        await Settle();
        Shot($"17-resumen-con-plantilla-{language}");
        var current = (await Client.ProjectAsync(ids.Tarkov)).Template!;
        await ShotDialogAsync($"33-cambiar-plantilla-{language}", new ChangeTemplateDialog(_shell, ids.Tarkov, "Escape from Tarkov", current));

        await OpenAsync(ids.Old, settingsTab: true);
        Shot($"33-sin-plantilla-{language}");
        await OpenAsync(ids.Orphan, settingsTab: true);
        Shot($"33-plantilla-eliminada-{language}");

        var scavCategory = (await Client.TemplateAsync(ids.TemplateId)).Categories.First(c => c.Name == "Scav");
        await ShotDialogAsync($"31-quitar-categoria-{language}", new ConfirmDialog(Loc.Text("Templates.RemoveDialog.Caption"),
            Loc.Format("Templates.RemoveDialog.Question", ("name", scavCategory.Name)), Loc.Plural("Templates.RemoveDialog.Projects", 1),
            Loc.Text("Templates.RemoveDialog.Action"), danger: true, () => Task.CompletedTask), settle: 400);

        _shell.ShowSettings();
        await Settle();
        _shell.Settings.Customize = true;
        await Settle();
        Shot($"35B-ajustes-{language}");

        await ShotDialogAsync($"32B-crear-proyecto-{language}", new ProjectNameDialog(_shell, null));
        await ShotDialogAsync($"31-nueva-plantilla-{language}", new TemplateNameDialog(_shell, null, null));
        var detail = await Client.TemplateAsync(ids.TemplateId);
        await ShotDialogAsync($"31-anadir-categoria-{language}", new AddCategoryDialog(_shell, detail));
    }

    async Task<ProjectViewModel> OpenAsync(Guid id, bool settingsTab)
    {
        await _shell.OpenProjectAsync(await Client.ProjectAsync(id));
        var project = (ProjectViewModel)_shell.Page!;
        project.IsSettingsTab = settingsTab;
        await Settle();
        return project;
    }

    /// <summary>The main window's content, with its page templates, in a never-shown HwndSource.</summary>
    void Attach(MainWindow window)
    {
        var root = (FrameworkElement)window.Content;
        window.Content = null;
        _host = new Border { Width = 1600, Height = 900, Child = root, DataContext = _shell };
        _host.SetResourceReference(Border.BackgroundProperty, "Clipper.Window");
        _host.SetResourceReference(TextElement.FontFamilyProperty, "Clipper.Font");
        foreach (var key in window.Resources.Keys) _host.Resources[key] = window.Resources[key];
        _source = new HwndSource(new HwndSourceParameters("clipper-ui-render") { Width = 1600, Height = 900, PositionX = -30000, PositionY = -30000, WindowStyle = WsPopup })
        {
            RootVisual = _host,
            SizeToContent = SizeToContent.WidthAndHeight,
        };
    }

    /// <summary>The same screen in a taller window (1600 × 1300), as on a 1440p monitor.</summary>
    async Task TallShotAsync(string name)
    {
        _host.Height = 1300;
        await Settle(400);
        Shot(name);
        _host.Height = 900;
        await Settle(300);
    }

    async Task ShotDialogAsync(string name, Window dialog, int settle = 1500)
    {
        var content = (FrameworkElement)dialog.Content;
        dialog.Content = null;
        var host = new Border { Width = dialog.Width, Child = content, Background = new SolidColorBrush(Color.FromRgb(0x10, 0x10, 0x12)) };
        host.SetResourceReference(TextElement.FontFamilyProperty, "Clipper.Font");
        using var source = new HwndSource(new HwndSourceParameters("clipper-ui-render-dialog") { Width = (int)dialog.Width, Height = 1000, PositionX = -30000, PositionY = -30000, WindowStyle = WsPopup })
        {
            RootVisual = host,
            SizeToContent = SizeToContent.Height,
        };
        dialog.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent, dialog));
        await Settle(settle);
        Shot(name, host);
    }

    void Shot(string name, FrameworkElement? element = null)
    {
        var target = element ?? _host;
        // I3: the window's direction and language, as Loc gives every Window of the app (the views are moved out of theirs here).
        Loc.Apply(target);
        target.UpdateLayout();
        CheckText(name, target);
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(target.ActualWidth * 1.5), (int)Math.Ceiling(target.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32);
        bitmap.Render(target);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(Path.Combine(output, name + ".png"));
        encoder.Save(file);
        Console.WriteLine("shot " + name);
    }

    readonly List<string> _cut = [];

    /// <summary>A missing catalog key shows as «[key]»: record it. I1: a one-line text wider than the place it got is cut (or ends in «…»): list
    /// it in cut.txt, to read per language; some are cut on purpose (long file names).</summary>
    void CheckText(string shot, DependencyObject root)
    {
        if (root is TextBlock block && block.Text.Contains('[') && block.Text.Contains(']') && block.Text.Contains('.')) _problems.Add($"{shot}: {block.Text}");
        if (root is TextBlock { TextWrapping: TextWrapping.NoWrap, Visibility: Visibility.Visible, ActualWidth: > 0 } line && line.Text.Length > 0)
        {
            var probe = new TextBlock { Text = line.Text, FontFamily = line.FontFamily, FontSize = line.FontSize, FontWeight = line.FontWeight, FontStyle = line.FontStyle, FontStretch = line.FontStretch };
            probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            if (probe.DesiredSize.Width > line.ActualWidth + 1.5) _cut.Add($"{shot}: «{line.Text}» needs {probe.DesiredSize.Width:0} px, has {line.ActualWidth:0}");
            // A text its container gives less room than it takes is clipped there, not trimmed by itself.
            else if (LayoutInformation.GetLayoutSlot(line) is { Width: > 0 } slot && line.ActualWidth > slot.Width + 1.5)
                _cut.Add($"{shot}: «{line.Text}» takes {line.ActualWidth:0} px of a {slot.Width:0} px place");
        }
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++) CheckText(shot, VisualTreeHelper.GetChild(root, i));
    }

    static Task Settle(int ms = 900) => Task.Delay(ms);
}
