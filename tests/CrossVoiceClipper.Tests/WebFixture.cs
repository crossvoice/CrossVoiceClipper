using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.Guide;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Host;
using Microsoft.Extensions.Hosting;

namespace CrossVoiceClipper.Tests;

/// <summary>L2: a real loopback Host for the web client's Playwright checks, never part of the normal run:
/// <c>--web-fixture &lt;scenario&gt; &lt;data folder&gt; &lt;web root&gt; [es|en]</c>. It serves the built web client with the tests'
/// fakes (GPU, installer, llama-server, downloads that never leave the process, a Recycle Bin inside the data folder), seeds its
/// scenario through the Engine, prints the launch line as the real Host does and runs until it is stopped.
/// <list type="bullet">
/// <item><c>first-start</c>: nothing done yet; the real catalog downloads slowly from the fake server once started.</item>
/// <item><c>empty</c>: the first start done, no project; the models download.</item>
/// <item><c>projects</c>: three projects, one renamed later by the checks; the models download (22 B2's note).</item>
/// <item><c>unavailable</c>: the library folder is gone (16 A).</item>
/// <item><c>ready</c>: a small catalog fully installed, with the recommended language model.</item>
/// <item><c>no-gpu</c>: no compatible graphics card.</item>
/// <item><c>templates</c> (L3.1): Squire Boy edited by the user while a later Clipper brings its version 2 (D72), a user template
/// «Tarkov PMC», and three projects: one on Game communication, one on Squire Boy and one whose template was deleted (D83).</item>
/// <item><c>sources</c> (L3.2): the tests' media, language and link fakes (S3), files in «media» (a season folder, a video, a file
/// with an English and a Spanish track, a file with no audio), and three projects: «Mandalorian» with a folder, a file, a link and
/// the file with no audio, «Escape from Tarkov» with one file, and «Vacío» without sources. Nothing is copied before a tab opens a
/// project (D156). The second file detected reads as a doubtful language.</item>
/// <item><c>voices</c> (L3.3): the same fakes with the tests' fake preparer (S4): «Mandalorian» with a season folder of two episodes
/// where three voices take turns and an interview with one voice (the single-voice question), prepared before the Host starts;
/// «Mando» recognized with references and answers enough for its meter, «Cara Dune» with one reference, and «Escape from Tarkov»
/// without sources.</item>
/// <item><c>extraction</c> (L3.4): the same fakes with the tests' fake classifier and clip audio (S5): «Mandalorian» with a season
/// folder of three episodes, each answered as all Mando's, prepared before the Host starts; the classifier is held at a gate, so the
/// first episode stays «Clasificando» until the checks send «release» on the input («hold» holds it again), and the third episode
/// fails its classification until they send «mend». «Escape from Tarkov» has one prepared file answered as «PMC», for a second tab to take the
/// work (D156).</item>
/// <item><c>library</c> (L3.5): the same fakes, «Mandalorian» extracted before the Host starts (two episodes answered as Mando's): published
/// clips, two pending because the check did not confirm their category, one rejected by the user and one approved by the user; the
/// category «thanks» is redefined after the extraction, so its pending clip is due for reclassification (D22). «Cara Dune» exists without
/// clips, so the editor offers two characters. «Escape from Tarkov» has no clips (the empty Library).</item>
/// <item><c>exports</c> (L3.6): the same fakes with S8's fake encoder (each master copied with a prefix, no FFmpeg): «Mandalorian»
/// extracted before the Host starts, its first episode answered as Mando's and its second as Cara Dune's, exported once to «WAV 48 kHz»
/// for every character, then one of Mando's published clips rejected, so exporting the folder again removes one file (D118). A profile
/// of the user's own, «MP3 para Discord». The export folder is the fixture's own «Exportaciones», never the user's. The encoder can be
/// held: «hold-export» on the input holds the next export's encoding after its first file and answers «held-export», «release-export» lets it go. «Escape from Tarkov» has no
/// character, so it has nothing to export.</item>
/// <item><c>composer</c> (N2): the same fakes with the tests' fake language model for lines (ComposerTests.FakeComposer): «Mandalorian»
/// with one episode answered as Mando's, whose audio has a pause around every word (but «Talking all at once», said in fluent speech), and
/// only «follow», «thanks» and «insult» active; automatic composition is on for the project (off in Ajustes), so the pass composed lines
/// pending, and a line typed in the Compositor waits without a category. The model then answers the Compositor's requests with a fixed
/// list. «Escape from Tarkov» has no clips.</item>
/// <item><c>reports</c> (L3.7): the first start done, «Mandalorian» and «Escape from Tarkov», and the diagnostics of an afternoon: two errors
/// that name the project and the library (one with a tool's text, which the copied diagnostics leave out), a warning and an information
/// event. The latest release is a file of the fixture's own, 9.0.0 (newer than any real version), so the version notice shows.</item>
/// <item><c>assistant</c> (M8): the «library» scenario's projects with a fake model for the assistant (<see cref="AssistantAnswer"/>) that may do
/// everything; «hold-assistant» on the input holds its next answers «half-assistant» holds them halfway, and «release-assistant» lets them go. <c>assistant-answers</c> is the same
/// with a model that only answers. The «library» scenario itself has no language model on disk.</item>
/// <item>M1 (D244–D247), on an RTX 3070 with 8 GB, where Qwen4 does not fit whole: <c>m1-floor-first-start</c> (nothing done yet,
/// 31 GiB of system memory, a PC sold with 32 GB: 173 A), <c>m1-floor</c> (the same PC after its first start, the models downloading:
/// 172 A), <c>m1-low-memory-first-start</c> and <c>m1-low-memory</c> (16 GiB: 174 B), and <c>m1-updated</c> (31 GiB, three projects,
/// updated from 1.1.0 with part of the 4B's file on disk, so the 4B stays active and the recommended model is offered: 175 A).</item>
/// <item><c>tour</c> (D310): one made-up project from «Extraer» to the Compositor, for the README's animation (<see cref="WebTour"/>).</item>
/// </list>
/// Every scenario has a fixed system memory (34 GB unless named), so a check never depends on the PC it runs on.
/// Clipper sends no report (D197). Only <c>reports</c> has a latest release to read; the others read none.</summary>
static class WebFixture
{
    public static async Task<int> RunAsync(string scenario, string data, string webRoot, string language)
    {
        Directory.CreateDirectory(data);
        var library = Path.Combine(data, "Biblioteca");
        var ready = scenario == "ready";
        // M1: the scenarios of Clipper's floor card.
        var m1 = scenario.StartsWith("m1-", StringComparison.Ordinal);
        long systemMemory = scenario.StartsWith("m1-low-memory", StringComparison.Ordinal) ? 16L << 30 : m1 ? 31L << 30 : 34_000_000_000;
        if (scenario == "m1-updated")
        {
            // Part of the 4B's file, as a PC updated from 1.1.0 that was downloading it or has it: the update keeps it active (M1).
            var small = ModelCatalog.LoadEmbedded().Llms.Single(l => l.Id == "qwen3.5-4b-q4_k_s").Files[0];
            var part = Path.Combine(data, "models", small.Path.Replace('/', Path.DirectorySeparatorChar)) + ".part";
            Directory.CreateDirectory(Path.GetDirectoryName(part)!);
            File.WriteAllBytes(part, new byte[65_536]);
        }
        var models = new ModelsOptions
        {
            StoreFolder = Path.Combine(data, "models"),
            ResumeOnStart = false,
            RetryDelay = TimeSpan.FromSeconds(2),
            Catalog = ready ? SmallCatalog() : null,
            Http = ready ? new MemoryHttp(Files) : new SlowHttp(),
            // S11.1: «below-floor» has a card below the floor, which works with a warning (D174, 114 A).
            Gpu = m1 ? new FloorGpu() : new ModelTests.FakeGpu(scenario switch { "no-gpu" => GpuStatus.NotFound, "below-floor" => GpuStatus.BelowFloor, _ => GpuStatus.Compatible }),
            SystemMemory = () => systemMemory,
            // A drive with room for every model: GitHub's Windows machines have less than 30 GB free.
            FreeSpace = () => 500_000_000_000,
            Installer = new ModelTests.FakeInstaller(),
            LlmLauncher = new ModelTests.FakeLauncher(),
        };
        IReadOnlyList<BuiltInTemplate>? builtIns = null;
        if (scenario == "templates")
        {
            // Seeded by an engine of this Clipper's built-in templates; the Host then runs as a later Clipper with Squire Boy 2.
            var seed = new ClipperEngine(new EngineOptions { DataDirectory = Path.Combine(data, "app"), RecycleBin = new FakeRecycleBin(Path.Combine(data, "bin")), Models = models });
            seed.CompleteFirstStart(new FirstStartRequest(language, library));
            seed.CreateProject("Mandalorian", BuiltInTemplates.GameCommunication);
            seed.CreateProject("Escape from Tarkov", BuiltInTemplates.SquireBoy);
            var squire = seed.GetTemplate(BuiltInTemplates.SquireBoy);
            seed.UpdateCategory(squire.Summary.Id, squire.Categories[0].Id, new CategoryUpdateRequest(Definition: language == "es" ? "Mi propia definición." : "My own definition.", Language: language));
            seed.CreateTemplate(new TemplateCreateRequest("Tarkov PMC", BuiltInTemplates.SquireBoy));
            var old = seed.CreateTemplate(new TemplateCreateRequest(language == "es" ? "Plantilla antigua" : "Old template", BuiltInTemplates.GameCommunication));
            seed.CreateProject("Thomas Sowell", old.Summary.Id);
            seed.DeleteTemplate(old.Summary.Id);
            builtIns = [CategoryTests.Bumped(BuiltInTemplates.SquireBoy, 2), BuiltInTemplates.All.Single(b => b.Id == BuiltInTemplates.GameCommunication)];
        }
        var sources = new SourcesOptions();
        var voices = new VoicesOptions();
        var extraction = new ExtractionOptions();
        if (scenario == "voices") voices = new VoicesOptions { Preparer = Preparer(), RetryDelay = TimeSpan.FromMilliseconds(200) };
        if (scenario == "extraction")
        {
            voices = new VoicesOptions { Preparer = ExtractionPreparer(), RetryDelay = TimeSpan.FromMilliseconds(200) };
            Classifier.Gate = Gate();
            extraction = new ExtractionOptions { Classifier = Classifier, Audio = new ExtractionTests.FakeClipAudio(), RetryDelay = TimeSpan.FromMilliseconds(200) };
        }
        var exportsOptions = new ExportOptions();
        if (scenario == "exports")
        {
            voices = new VoicesOptions { Preparer = LibraryPreparer(), RetryDelay = TimeSpan.FromMilliseconds(200) };
            extraction = new ExtractionOptions { Classifier = Classifier, Audio = new ExtractionTests.FakeClipAudio(), RetryDelay = TimeSpan.FromMilliseconds(200) };
            Encoder.GateAfterFiles = 1;
            exportsOptions = new ExportOptions { DefaultFolder = Path.Combine(data, "Exportaciones"), Encoder = Encoder };
        }
        // M9: the assistant with its tools over the library's project or the Compositor's (below).
        var itself = scenario is "itself" or "itself-composer";
        if (itself) scenario = scenario == "itself" ? "library" : "composer";
        if (scenario == "composer")
        {
            voices = new VoicesOptions { Preparer = ComposerPreparer(), RetryDelay = TimeSpan.FromMilliseconds(200) };
            extraction = new ExtractionOptions { Classifier = Classifier, Audio = new ExtractionTests.FakeClipAudio(), RetryDelay = TimeSpan.FromMilliseconds(200), Composer = Composer, ComposePerCategory = 3 };
        }
        // M8: the assistant's scenarios are the library's with a fake model behind the panel.
        var assistant = new AssistantOptions();
        // M7.4 (D270): «repeats», a project whose files repeat each other, with the assistant's fake model.
        if (scenario == "repeats")
        {
            voices = new VoicesOptions { Preparer = RepeatsPreparer(), RetryDelay = TimeSpan.FromMilliseconds(200) };
            Assistant.Answer = AssistantAnswer;
            assistant = new AssistantOptions { Model = Assistant, Ability = ClipperEngine.AssistantAbility.Alone };
        }
        // M6.2 (D272, D274): «wiki», the library's with the assistant's fake model and a fake wiki on this PC, the only one Clipper may read there.
        if (scenario == "wiki")
        {
            Wiki = WikiTests.Wiki();
            BeyondTests.Others(Wiki);
            Assistant.Answer = AssistantAnswer;
            Assistant.Tools = WikiTools;
            // D297: whether a message goes on with the search before it.
            Assistant.Fills = f => f.Kind == AssistantForm.GoesOn ? f.Messages[^1].Content.EndsWith("Conduit»", StringComparison.Ordinal) ? "yes" : "no" : AssistantDraftTests.Written(f);
            // D283: Wikidata, Steam's store and Community and any page, on the same fake server.
            assistant = new AssistantOptions
            {
                Model = Assistant, Ability = ClipperEngine.AssistantAbility.Alone, Wikis = Wiki.Sites, WikiLoopback = true, WikiTimeout = TimeSpan.FromSeconds(3), AnyWiki = true,
                WikidataApi = $"http://127.0.0.1:{Wiki.Port}/wikidata/w/api.php", SteamStore = $"http://127.0.0.1:{Wiki.Port}/steamstore", SteamCommunity = $"http://127.0.0.1:{Wiki.Port}/steamcommunity",
            };
            scenario = "library";
        }
        // M7.3 (D276, D277): «look», the library's with the assistant's fake model at 32,768 tokens, which looks at the project with its tools (222 A).
        if (scenario == "look")
        {
            Assistant.Answer = AssistantAnswer;
            Assistant.Context = AssistantTables.LeastContext;
            Assistant.Tools = LookTools;
            Assistant.ToolsGate = p => p.Tools is null
                ? (((string?)p.Messages[^1]["content"])?.StartsWith("(Before your answer is shown", StringComparison.Ordinal) == true ? CheckGate?.Task : null)
                : p.Messages.Count(m => m["tool_calls"] is not null) == 1 ? LookGate?.Task : null;
            assistant = new AssistantOptions { Model = Assistant, Ability = ClipperEngine.AssistantAbility.Alone };
            scenario = "library";
        }
        // D292: «images», the library's with the assistant's fake model at 32,768 tokens that reads images: it zooms on the second image (or the first), searches the
        // guide and answers in the question's language. «hold-images» holds it after its zoom. «images-model»: the model reads no images; «images-missing»: its reader is not here.
        if (scenario is "images" or "images-model" or "images-missing")
        {
            Assistant.Answer = AssistantAnswer;
            Assistant.Context = AssistantTables.LeastContext;
            Assistant.Tools = ImageTools;
            Assistant.ToolsGate = p => p.Tools is not null && p.Messages.Count(m => m["tool_calls"] is not null) == 1 ? ImagesGate?.Task : null;
            assistant = new AssistantOptions
            {
                Model = Assistant, Ability = ClipperEngine.AssistantAbility.Alone,
                Images = scenario == "images-model" ? AssistantImageStates.Model : scenario == "images-missing" ? AssistantImageStates.Missing : AssistantImageStates.Ready,
            };
            scenario = "library";
        }
        // M9: «itself», the library's with a fake model at 32,768 tokens that does what the question says after its «>> » (<see cref="ItselfTools"/>), the fake wiki and a small
        // package of Clipper's code; «itself-composer» is the same over the Compositor's project.
        if (itself)
        {
            Wiki = WikiTests.Wiki();
            Wiki.Pages["fake"]["Mando"] = "Mando is a hunter.\n\n== Dubbing ==\nIn Spanish he is voiced by Invented Actor since the first season.";
            Assistant.Answer = (scene, question) => question.Contains(">> DO", StringComparison.Ordinal) ? AssistantAnswer(scene, question) : "ASKED: x\nABOUT other\n" + (scene.Language == "es" ? "Hola." : "Hello.");
            Assistant.Context = AssistantTables.LeastContext;
            Assistant.Tools = ItselfTools;
            assistant = new AssistantOptions
            {
                Model = Assistant, Ability = ClipperEngine.AssistantAbility.Alone, Wikis = Wiki.Sites, WikiLoopback = true, WikiTimeout = TimeSpan.FromSeconds(3), GitHubApi = $"http://127.0.0.1:{Wiki.Port}/github",
            };
            Environment.SetEnvironmentVariable(SourceBook.OverrideVariable, SmallSource(data));
        }
        if (scenario.StartsWith("assistant", StringComparison.Ordinal))
        {
            Assistant.Answer = AssistantAnswer;
            Assistant.Fills = DraftAnswer;
            assistant = new AssistantOptions
            {
                Model = Assistant,
                Ability = scenario == "assistant-answers" ? ClipperEngine.AssistantAbility.Answers : ClipperEngine.AssistantAbility.Alone,
            };
            scenario = "library";
        }
        if (scenario == "library")
        {
            voices = new VoicesOptions { Preparer = LibraryPreparer(), RetryDelay = TimeSpan.FromMilliseconds(200) };
            extraction = new ExtractionOptions { Classifier = Classifier, Audio = new ExtractionTests.FakeClipAudio(), RetryDelay = TimeSpan.FromMilliseconds(200) };
        }
        if (scenario == "tour") (voices, extraction) = (WebTour.Voices(), WebTour.Extraction());
        if (scenario is "sources" or "voices" or "extraction" or "library" or "exports" or "composer" or "repeats" or "tour")
        {
            var language_ = new AcquisitionTests.FakeLanguage();
            // The second file detected hears English in 3 of 5 pieces: «poco seguro» (D81).
            language_.Piece = i => language_.Calls == 2 && i >= 3 ? new LanguagePiece("es", 0.95) : new LanguagePiece("en", 0.97);
            var links = new AcquisitionTests.FakeLinks();
            links.Refuse["https://www.youtube.com/playlist?list=PL0000"] = ErrorCodes.LinkPlaylist;
            // N2 (163 A, 164 A): «Vídeo del momento» plays a real (synthetic) video in the voices checks.
            var media = new AcquisitionTests.FakeMedia
            {
                VideoFixture = scenario == "voices" ? Path.Combine(AppContext.BaseDirectory, "Fixtures", "moment-video.webm") : null,
                Samples = scenario == "tour" ? WebTour.Sample : null,
            };
            sources = new SourcesOptions { Media = media, Language = language_, Links = links, WatchSettle = TimeSpan.FromMilliseconds(300) };
        }
        var release = Path.Combine(data, "latest-release.json");
        if (scenario == "reports")
            File.WriteAllText(release, JsonSerializer.Serialize(new { tag_name = "v9.0.0", html_url = "https://releases.invalid/crossvoice-clipper/v9.0.0", draft = false, prerelease = false }));
        await using var app = HostApp.Build(new ClipperHostOptions
        {
            Loopback = true,
            WebRoot = webRoot,
            UpdateSource = scenario == "reports" ? () => new Uri(release) : () => null,
            Engine = new EngineOptions
            {
                DataDirectory = Path.Combine(data, "app"),
                RecycleBin = new FakeRecycleBin(Path.Combine(data, "bin")),
                Models = models,
                BuiltInTemplates = builtIns,
                Sources = sources,
                Voices = voices,
                Extraction = extraction,
                Exports = exportsOptions,
                Assistant = assistant,
            },
        });
        var engine = (ClipperEngine)app.Services.GetService(typeof(ClipperEngine))!;
        if (scenario is not ("first-start" or "no-gpu" or "templates" or "voices" or "extraction" or "library" or "exports" or "composer" or "repeats" or "tour"
            or "m1-floor-first-start" or "m1-low-memory-first-start"))
        {
            engine.CompleteFirstStart(new FirstStartRequest(language, library));
            if (scenario is "projects" or "reports" or "m1-updated")
            {
                engine.CreateProject("Mandalorian", "game-communication");
                engine.CreateProject("Escape from Tarkov", "squire-boy");
                engine.CreateProject("Thomas Sowell", "game-communication");
            }
        }
        if (scenario == "no-gpu") engine.CompleteFirstStart(new FirstStartRequest(language, library));
        if (scenario == "sources") SeedSources(engine, data, language, library);
        if (scenario == "voices") SeedVoices(engine, data, language, library);
        if (scenario == "extraction") SeedExtraction(engine, data, language, library);
        if (scenario == "library")
        {
            SeedLibrary(engine, data, language, library);
            // D322: from here a clip is cut closer to its words, so «Solo volver a cortar» changes the edges of those it has.
            if (extraction?.Audio is ExtractionTests.FakeClipAudio audio) audio.Edges = words => new(words.FirstStartMs - 40, words.LastEndMs + 120);
        }
        if (scenario == "exports") SeedExports(engine, data, language, library);
        if (scenario == "composer") SeedComposer(engine, data, language, library);
        if (scenario == "repeats") SeedRepeats(engine, data, language, library);
        if (scenario == "tour") WebTour.Seed(engine, data, language, library);
        if (scenario == "reports") SeedReports(engine, data, library);
        if (scenario is "empty" or "projects" or "ready" or "below-floor" or "m1-floor" or "m1-low-memory" or "m1-updated") engine.StartModels();
        if (scenario == "unavailable") Directory.Delete(library, recursive: true);
        await app.StartAsync();
        var endpoint = LoopbackGate.Endpoint(app)!;
        var gate = (LoopbackGate)app.Services.GetService(typeof(LoopbackGate))!;
        Console.Out.WriteLine(JsonSerializer.Serialize(new { web = endpoint.Address.ToString(), launch = gate.NewLaunch(endpoint.Address).ToString(), key = endpoint.Key, library }));
        Console.Out.Flush();
        // Commands on its input: «drop» ends every event stream, as a dropped connection would; «launch» prints another launch line.
        // It stops when the checks close its input, or when it is killed.
        var hub = (EventHub)app.Services.GetService(typeof(EventHub))!;
        await Task.WhenAny(Task.Run(() =>
        {
            string? line;
            while ((line = Console.In.ReadLine()) is not null)
            {
                if (line.Trim() == "drop") hub.DisconnectAll();
                if (line.Trim() == "launch") { Console.Out.WriteLine(gate.NewLaunch(endpoint.Address).ToString()); Console.Out.Flush(); }
                // L3.4: the «extraction» scenario's classifier lets its calls through, or holds them again.
                if (line.Trim() == "release") { var held = Classifier.Gate; Classifier.Gate = null; held?.TrySetResult(); WebTour.Release(); }
                if (line.Trim() == "hold") Classifier.Gate = Gate();
                if (line.Trim() == "mend") Classifier.Explode = false;
                // L3.6: the «exports» scenario's encoder holds the next export, or lets it go.
                if (line.Trim() == "hold-export")
                {
                    Encoder.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    Console.Out.WriteLine("held-export");
                    Console.Out.Flush();
                }
                // M5: the next copy of a project copies its audio whole and waits before its first file, or goes on.
                if (line.Trim() == "hold-copy")
                {
                    var copying = CopyGate = new ManualResetEventSlim();
                    engine.NeverShareAudio = true;
                    engine.BeforeDuplicateFile = _ => copying.Wait();
                    Console.Out.WriteLine("held-copy");
                    Console.Out.Flush();
                }
                if (line.Trim() == "release-copy") { engine.NeverShareAudio = false; engine.BeforeDuplicateFile = null; CopyGate?.Set(); }
                // M8: the assistant's model waits before it answers, or goes on.
                if (line.Trim() == "hold-assistant")
                {
                    Assistant.Gate = Gate();
                    Console.Out.WriteLine("held-assistant");
                    Console.Out.Flush();
                }
                // M7.1: the answer stops halfway while it is being written.
                if (line.Trim() == "half-assistant")
                {
                    Assistant.Half = Gate();
                    Console.Out.WriteLine("half-assistant");
                    Console.Out.Flush();
                }
                if (line.Trim() == "release-assistant")
                {
                    var (held, half) = (Assistant.Gate, Assistant.Half);
                    (Assistant.Gate, Assistant.Half) = (null, null);
                    held?.TrySetResult();
                    half?.TrySetResult();
                }
                // M6.1: the writing of a template's draft waits at one of its categories, or goes on.
                if (line.StartsWith("hold-draft ", StringComparison.Ordinal))
                {
                    var (gate, name) = (Gate(), line.Trim()["hold-draft ".Length..]);
                    DraftGate = gate;
                    Assistant.FillGate = f => f.Kind == AssistantForm.Texts && f.Messages[1].Content.Contains($"\"{name}\"", StringComparison.Ordinal) ? gate.Task : null;
                    Console.Out.WriteLine("held-draft");
                    Console.Out.Flush();
                }
                if (line.Trim() == "release-draft") { Assistant.FillGate = null; DraftGate?.TrySetResult(); }
                // M7.3: the model that looks waits after its first look, or before it checks its answer, or goes on.
                if (line.Trim() == "hold-look") { LookGate = Gate(); Console.Out.WriteLine("held-look"); Console.Out.Flush(); }
                if (line.Trim() == "hold-check") { CheckGate = Gate(); Console.Out.WriteLine("held-check"); Console.Out.Flush(); }
                if (line.Trim() == "release-look") { var held = LookGate; LookGate = null; held?.TrySetResult(); }
                if (line.Trim() == "release-check") { var held = CheckGate; CheckGate = null; held?.TrySetResult(); }
                // D292: the model that reads images waits after its zoom, or goes on.
                if (line.Trim() == "hold-images") { ImagesGate = Gate(); Console.Out.WriteLine("held-images"); Console.Out.Flush(); }
                if (line.Trim() == "release-images") { var held = ImagesGate; ImagesGate = null; held?.TrySetResult(); }
                // M6.2: the fake wiki says no to every request (429), holds its pages until let go, or answers again.
                if (line.Trim() == "wiki-refuse" && Wiki is { } refusing) { refusing.Answer = _ => (429, "slow down", null); Console.Out.WriteLine("wiki-refusing"); Console.Out.Flush(); }
                if (line.Trim() == "wiki-hold" && Wiki is { } holding)
                {
                    var pages = WikiGate = Gate();
                    holding.Gate = seen => seen.Query.ContainsKey("titles") ? pages.Task : null;
                    Console.Out.WriteLine("wiki-held");
                    Console.Out.Flush();
                }
                if (line.Trim() == "wiki-ok" && Wiki is { } answering) { answering.Answer = null; answering.Gate = null; WikiGate?.TrySetResult(); }
                if (line.Trim() == "release-export") { var held = Encoder.Gate; Encoder.Gate = null; held?.TrySetResult(); }
                // D229: the «composer» scenario's next Compositor request reviews one line good and the rest low, and its second round
                // waits, so its live console can be seen; «release-compose» lets it end.
                // D232: «hold-compose <stage>» holds it at that grounded stage, its low lines' review naming the turn as the part that fails.
                if (line.Trim() == "hold-compose" || line.StartsWith("hold-compose ", StringComparison.Ordinal))
                {
                    HoldCompose(line.Trim() is { Length: > 13 } stage ? stage[13..].Trim() : null);
                    Console.Out.WriteLine("held-compose");
                    Console.Out.Flush();
                }
                // M9.5: the Compositor's next requests bring one line, below the score it needs.
                if (line.Trim() == "low-compose")
                {
                    Composer.Lines = _ => ["follow me now thanks for the help friend"];
                    Composer.Scores = _ => 3;
                    Console.Out.WriteLine("low-composed");
                    Console.Out.Flush();
                }
                if (line.Trim() == "release-compose")
                {
                    var held = ComposeGate;
                    ComposeGate = null;
                    Composer.Scores = null;
                    Composer.Reasons = null;
                    Composer.BeforeRequestRound = null;
                    held?.TrySetResult();
                }
            }
        }), app.WaitForShutdownAsync());
        await app.StopAsync();
        return 0;
    }

    /// <summary>M6.2: the «wiki» scenario's fake wiki, and what holds its pages.</summary>
    static WikiTests.FakeWiki? Wiki;
    static TaskCompletionSource? WikiGate;

    /// <summary>M6.2 (D274): what the model searches and reads, by what is asked, and the draft of the pages it read, as the Engine's tests have them.
    /// For Mordhau, one search that finds nothing, and then where its lines are, on a site Clipper does not read (D283).</summary>
    static AssistantToolAnswer WikiTools(AssistantToolsPrompt prompt) => AskedNow(prompt) switch
    {
        // D297: neither the message nor the ones before say which character; it asks, and searches with the reply.
        var m when m.Contains("ese personaje", StringComparison.Ordinal) || m.Contains("that character", StringComparison.Ordinal) => prompt.Messages.Any(x => (string?)x["role"] == "assistant")
            ? WikiTests.Model("asked", "search fake Conduit voice lines", "read fake Conduit/Voice lines")(prompt)
            : new AssistantToolAnswer(m.Contains("ese personaje", StringComparison.Ordinal) ? "{\"ask\": \"¿De qué personaje, y de qué juego?\"}" : "{\"ask\": \"Which character, and from which game?\"}", [], true, 100, 20),
        // D283 (233 A): nothing in the wikis; once I let it, Steam's guides and the guide's page, and the draft of it.
        var m when m.Contains("Fake Game", StringComparison.Ordinal) => AssistantTests.Script(null, AssistantTests.Call(WebTools.Search, new { wiki = "fake", words = "Fake Game voice lines" }), "final",
            AssistantTests.Call(WebTools.Steam, new { game = "Fake Game", words = "voice lines" }),
            AssistantTests.Call(WebTools.Page, new { address = $"http://127.0.0.1:{Wiki!.Port}/steamcommunity/sharedfiles/filedetails/?id=777" }) + " | "
                + AssistantTests.Call(WebTools.Page, new { address = "https://www.reddit.com/r/fakegame/comments/1/lines/" }))(prompt),
        // D283 (233 A): more searches than the limit; it asks whether to go on.
        var m when m.Contains("muchas", StringComparison.Ordinal) => AssistantTests.Script(null,
            [.. Enumerable.Range(1, 12).Select(i => string.Join(" | ", Enumerable.Range(1, 3).Select(j => AssistantTests.Call(WebTools.Search, new { wiki = "fake", words = $"w{i} x{j}" }))))])(prompt),
        // D283 (236 B): a question, answered with its page.
        var m when m.Contains("qué personajes", StringComparison.Ordinal) || m.Contains("which characters", StringComparison.Ordinal) => AssistantTests.Script(
            m.Contains("qué personajes", StringComparison.Ordinal) ? "{\"answer\": \"Conduit tiene sus frases en la wiki. ¿Te hago su plantilla?\", \"pages\": [\"fake: Conduit/Voice lines\"]}"
                : "{\"answer\": \"Conduit has her lines on the wiki. Shall I make her template?\", \"pages\": [\"fake: Conduit/Voice lines\"]}",
            AssistantTests.Call(WebTools.Search, new { wiki = "fake", words = "Conduit voice lines" }))(prompt),
        _ => Mordhau(prompt),
    };

    /// <summary>The message a search is for, without what came before it in the conversation (D297).</summary>
    static string AskedNow(AssistantToolsPrompt prompt) => ((string?)prompt.Messages[1]["content"] ?? "").Split("Their message now: ")[^1];

    static AssistantToolAnswer Mordhau(AssistantToolsPrompt prompt) => AskedNow(prompt).Contains("Mordhau", StringComparison.Ordinal)
        ? (prompt.Tools is not null && !prompt.Messages.Any(m => (string?)m["role"] == "assistant")
            ? new AssistantToolAnswer("", [new AssistantToolCall("m0", WebTools.Search, "{\"wiki\": \"fake\", \"words\": \"Mordhau voice lines\"}")], true, 100, 20)
            : new AssistantToolAnswer("{\"nothing\": \"Its lines are on its Fandom wiki.\", \"where\": \"https://mordhau.fandom.com/wiki/Knight_(Voice)\"}", [], true, 100, 20))
        : (AskedNow(prompt).Contains("Lifeline", StringComparison.Ordinal)
        ? WikiTests.Model("search fake Conduit voice lines|search fake Lifeline voice lines", "read fake Conduit/Voice lines|read fake Lifeline/Voice lines")
        : WikiTests.Model("search fake Conduit voice lines", "read fake Conduit/Voice lines"))(prompt);

    /// <summary>M7.3: what holds the «look» scenario's model after its first look, and before it checks its answer.</summary>
    static TaskCompletionSource? LookGate, CheckGate;

    /// <summary>M7.3 (D276): three looks at the open project (its clips, its characters, the guide), then the answer in the question's language; its own check changes nothing.</summary>
    static AssistantToolAnswer LookTools(AssistantToolsPrompt prompt)
    {
        if (prompt.Tools is null && ((string?)prompt.Messages[^1]["content"])?.StartsWith("(Before your answer is shown", StringComparison.Ordinal) == true) return new AssistantToolAnswer("none", [], true, 100, 5);
        (string Name, string Arguments)[] steps = [(AssistantTables.Query, "{\"sql\": \"SELECT count(*) AS n FROM clips\"}"), (AssistantTables.Query, "{\"sql\": \"SELECT name FROM voices\"}"),
            (AssistantTables.Guide, "{\"search\": \"exportar\"}")];
        var done = prompt.Messages.Count(m => m["tool_calls"] is not null);
        if (prompt.Tools is not null && done < steps.Length) return new AssistantToolAnswer("", [new AssistantToolCall($"c{done}", steps[done].Name, steps[done].Arguments)], true, 100, 10);
        var spanish = prompt.Messages.Any(m => ((string?)m["content"])?.Contains("(ANSWER IN SPANISH", StringComparison.Ordinal) == true);
        return new AssistantToolAnswer(spanish ? "Casi todos los clips son de **Mando**." : "Nearly all the clips are **Mando**'s.", [], true, 100, 20);
    }

    /// <summary>M9: what the «itself» scenario's model does: the steps after the question's «>> », separated by «;;», each one or more calls («tool {arguments}») joined by « | »; the last one is
    /// its answer. After «##», what it does on the internet once it is let. Its own check changes nothing.</summary>
    static AssistantToolAnswer ItselfTools(AssistantToolsPrompt prompt)
    {
        if (prompt.Tools is null && ((string?)prompt.Messages[^1]["content"])?.StartsWith("(Before your answer is shown", StringComparison.Ordinal) == true) return new AssistantToolAnswer("none", [], true, 100, 5);
        var asked = (string)prompt.Messages.Last(m => (string?)m["role"] == "user" && ((string?)m["content"])?.Contains(">> ", StringComparison.Ordinal) == true)["content"]!;
        var parts = asked[(asked.LastIndexOf(">> ", StringComparison.Ordinal) + 3)..].Split("\n\n(")[0].Split(" ## ");
        var steps = (asked.Contains("(WRITE THE FACTS IN", StringComparison.Ordinal) ? parts[^1] : parts[0]).Split(";;", StringSplitOptions.TrimEntries);
        // Many looks at once: «look 31» is as many different queries.
        if (steps[0].StartsWith("look ", StringComparison.Ordinal))
            steps = [.. Enumerable.Range(1, int.Parse(steps[0][5..], System.Globalization.CultureInfo.InvariantCulture)).Select(i => $"query {{\"sql\": \"SELECT count(*) AS n{(char)('a' + i % 26)}{(i < 26 ? "" : "z")} FROM clips\"}}"), .. steps[1..]];
        var done = prompt.Messages.SkipWhile(m => (string?)m["content"] != asked).Count(m => m["tool_calls"] is not null);
        if (prompt.Tools is null || done >= steps.Length - 1) return new AssistantToolAnswer(steps[^1], [], true, 100, 20);
        return new AssistantToolAnswer("", [.. steps[done].Split(" | ").Select((call, i) => new AssistantToolCall($"i{done}-{i}", call[..call.IndexOf(' ', StringComparison.Ordinal)], call[(call.IndexOf(' ', StringComparison.Ordinal) + 1)..]))], true, 100, 10);
    }

    /// <summary>M9.1: a package of Clipper's code with one file, packed from a commit that is not one.</summary>
    static string SmallSource(string data)
    {
        Directory.CreateDirectory(data);
        var path = Path.Combine(data, "small-source.zip");
        using var zip = System.IO.Compression.ZipFile.Open(path, System.IO.Compression.ZipArchiveMode.Create);
        var entry = zip.CreateEntry("src/CrossVoiceClipper.Engine/Domain/ExtractionRules.cs");
        entry.Comment = new string('a', 40);
        using var to = new StreamWriter(entry.Open());
        to.Write("namespace CrossVoiceClipper.Engine.Domain;\n\n/// <summary>How a clip is cut.</summary>\npublic static class ExtractionRules\n{\n    public const int LeadMs = 100;\n    public const int TailMs = 250;\n}\n");
        return path;
    }

    /// <summary>D292: what holds the «images» scenario's model after its zoom.</summary>
    static TaskCompletionSource? ImagesGate;

    /// <summary>D292: a zoom on the second image (the first when there is one), a search of the guide, then the answer in the question's language, naming the image and
    /// how many there are.</summary>
    static AssistantToolAnswer ImageTools(AssistantToolsPrompt prompt)
    {
        var asking = prompt.Messages.Last(m => (string?)m["role"] == "user" && m["content"] is JsonArray);
        var parts = (JsonArray)asking["content"]!;
        var count = parts.Count(p => (string?)p?["type"] == "image_url");
        var image = Math.Min(2, count);
        var done = prompt.Messages.Count(m => m["tool_calls"] is not null);
        if (prompt.Tools is not null && done == 0)
            return new AssistantToolAnswer("", [new AssistantToolCall("z0", AssistantImages.Zoom, $"{{\"image\": {image}, \"left\": 0, \"top\": 0, \"right\": 500, \"bottom\": 500}}")], true, 100, 10);
        if (prompt.Tools is not null && done == 1) return new AssistantToolAnswer("", [new AssistantToolCall("g1", AssistantImages.Guide, "{\"search\": \"dudosos\"}")], true, 100, 10);
        var spanish = ((string?)parts[^1]?["text"])?.Contains("[Answer in Spanish.]", StringComparison.Ordinal) == true;
        return new AssistantToolAnswer(spanish ? $"En la **imagen {image}** se ve la **Biblioteca**. Me has mandado {count}." : $"**Image {image}** shows the **Library**. You sent {count}.", [], true, 100, 20);
    }

    /// <summary>M8: the «assistant» scenario's model.</summary>
    static readonly AssistantTests.FakeAssistant Assistant = new();

    static TaskCompletionSource? DraftGate;

    /// <summary>M6.1: what it writes of a template's draft (the list of sheet 197 A): two that nearly say the same, a sound without saying which, a name to shorten, and the join of the first two.</summary>
    internal static string DraftAnswer(AssistantForm form)
    {
        var user = form.Messages[1].Content;
        static string Written(string kind, string definition, string exclude, params string[] examples) => System.Text.Json.JsonSerializer.Serialize(new { kind, sound_groups = Array.Empty<string>(), en = new { definition, examples, exclude } });
        static string Spanish(string definition, string exclude, params string[] examples) => System.Text.Json.JsonSerializer.Serialize(new { definition, examples, exclude });
        return form.Kind switch
        {
            AssistantForm.Match => "NAME: " + (user.EndsWith("Spanish.", StringComparison.Ordinal) ? "Shooter por equipos" : "Team shooter") + AssistantDraftTests.Written(form)["NAME: Shooter".Length..],
            AssistantForm.Change => user.Contains("«Junta las dos", StringComparison.Ordinal) || user.Contains("«Join the two", StringComparison.Ordinal) ? "join 3 4 as \"" + (user.Contains("Junta") ? "definitiva" : "ultimate") + "\"" : "NO",
            AssistantForm.Texts when user.Contains("\"definitiva casi lista\"") || user.Contains("\"ultimate almost ready\"") => Written("speech", "The speaker says their strongest ability is nearly charged or asks for a moment to have it ready.", "Does not include saying it is ready now.",
                "Ultimate almost charged, hold tight.", "Give me ten seconds and I'll have it.", "One more fight and I'm good to go."),
            AssistantForm.Texts when user.Contains("\"definitiva lista\"") || user.Contains("\"ultimate ready\"") => Written("speech", "The speaker announces that their strongest ability is charged, that they have it ready or are about to use it.", "Does not include saying it is nearly ready.",
                "I've got my ultimate!", "I'm charged, say when.", "It's coming, get away from them."),
            AssistantForm.Texts when user.Contains("\"carcajada malvada\"") || user.Contains("\"evil laugh\"") => Written("sound", "The speaker laughs with malice or gloats over a plan.", "Does not include a friendly laugh.", "[a low, evil laugh]", "[cackles]", "[a slow, dark chuckle]"),
            AssistantForm.Spanish when user.Contains("nearly charged") => Spanish("El hablante dice que a su habilidad más fuerte le falta poco o pide un momento para tenerla lista.", "Queda fuera decir que ya está lista.", "La definitiva casi está, aguantad.", "Dadme diez segundos y la tengo.", "Un combate más y la tengo."),
            AssistantForm.Spanish when user.Contains("strongest ability is charged") => Spanish("El hablante anuncia que su habilidad más fuerte está cargada, que la tiene lista o que va a usarla.", "Queda fuera decir que le falta poco.", "¡Tengo la definitiva!", "Cargado, avisad.", "Allá va, apartaos."),
            AssistantForm.Spanish when user.Contains("with malice") => Spanish("El hablante se ríe con maldad o se regodea de su plan.", "Queda fuera la risa amistosa.", "[risa grave y malvada]", "[carcajada]", "[risita lenta y oscura]"),
            _ => AssistantDraftTests.Written(form),
        };
    }

    /// <summary>What it answers: the text after «&gt;&gt; » as the model would write it, its lines separated by « | », or one of the questions
    /// the checks' screens ask.</summary>
    static string AssistantAnswer(AssistantScene scene, string question)
    {
        if (question.IndexOf(">> ", StringComparison.Ordinal) is >= 0 and var at) return "ASKED: a check\n" + question[(at + 3)..].Replace(" | ", "\n", StringComparison.Ordinal);
        if (question.Contains("\n[They pasted a text with it", StringComparison.Ordinal)) return "ASKED: a template from a list\nCANNOT pasted list\n";
        // M6.2: a template's lines from a wiki.
        if (question.Contains("wiki", StringComparison.OrdinalIgnoreCase) || question.Contains("http", StringComparison.Ordinal)) return "ASKED: a template from a wiki\nCANNOT internet\n";
        return "ASKED: x\n" + question switch
        {
            "¿Qué le falta a Mando?" => "ABOUT coverage of \"Mando\"\nA Mando le faltan casi todas las categorías. Tiene clips de «follow» y de «thanks», y ninguno de las demás.",
            "What is Mando missing?" => "ABOUT coverage of \"Mando\"\nMando is missing most categories. He has clips in “follow” and “thanks”, and none in the others.",
            "¿Qué falta?" => "ABOUT doubtful\nQuedan clips dudosos por revisar, todos de Mando.",
            "What's left?" => "ABOUT doubtful\nThere are doubtful clips left to review, all of them Mando's.",
            "¿Qué proyecto ocupa más?" => "ABOUT projects\nEl que más ocupa es Mandalorian.",
            "Which project takes the most space?" => "ABOUT projects\nMandalorian takes the most.",
            "Desactiva «no» y «help», y quita la reducción de ruido" or "Turn off “no” and “help”, and noise reduction too"
                => "DO\ncategory \"no\" off\ncategory \"help\" off\nnoise reduction off",
            "Enséñame los clips dudosos" or "Show me the doubtful clips" => "DO\nshow the doubtful clips",
            "Aprueba los dudosos de Mando" or "Approve Mando's doubtful clips" => "DO\napprove the doubtful clips of \"Mando\"",
            "Borra a Mando" or "Delete Mando" => "DO\ndelete character \"Mando\"",
            // M7.1: an answer from the guide, whose last sentence has a number nobody gave.
            "¿Cómo se exporta a Overlay?" => "CANNOT how-to\n[1]\nDesde la pestaña **Exportación** de tu proyecto:\n1. Elige el perfil **CrossVoice Overlay**.\n2. Elige el personaje y pulsa **Exportar**.\n\nSale un archivo `.cvo` que importas en Overlay. Tarda 999 segundos.",
            "How do I export to Overlay?" => "CANNOT how-to\n[1]\nFrom your project's **Export** tab:\n1. Choose the **CrossVoice Overlay** profile.\n2. Pick the character and press **Export**.\n\nYou get a `.cvo` file to import into Overlay. It takes 999 seconds.",
            _ => scene.Language == "es" ? "ABOUT other\nHola." : "ABOUT other\nHello.",
        };
    }

    /// <summary>L3.7: the «reports» scenario's diagnostics, recorded before the Host starts.</summary>
    static void SeedReports(ClipperEngine engine, string data, string library)
    {
        var project = Path.Combine(library, "Mandalorian");
        engine.Log(DiagnosticLevels.Error, ErrorCodes.StorageFailed, new Dictionary<string, string> { ["project"] = "Mandalorian" },
            "SQLite Error 5: 'database is locked'. " + Path.Combine(project, "project.db"));
        engine.Log(DiagnosticLevels.Error, ErrorCodes.LinkDownloadFailed, new Dictionary<string, string> { ["project"] = "Mandalorian", ["url"] = "https://www.youtube.com/watch?v=fixture01" },
            "ERROR: [youtube] fixture01: I can bring you in warm, or I can bring you cold");
        engine.Log(DiagnosticLevels.Warning, EventCodes.RetentionFailed, new Dictionary<string, string> { ["path"] = Path.Combine(data, "app", "cache") });
        engine.Log(DiagnosticLevels.Info, EventCodes.LanguageChanged, new Dictionary<string, string> { ["language"] = "es" });
    }

    /// <summary>L3.2: the «sources» scenario's files (the fake media's «AUDIO id ms [tracks]») and projects.</summary>
    static void SeedSources(ClipperEngine engine, string data, string language, string library)
    {
        engine.CompleteFirstStart(new FirstStartRequest(language, library));
        var media = Path.Combine(data, "media");
        var season = Path.Combine(media, "Temporada 1");
        Directory.CreateDirectory(season);
        for (var i = 1; i <= 3; i++) File.WriteAllText(Path.Combine(season, $"S01E0{i}.mkv"), AcquisitionTests.FakeMedia.Content("ep" + i, 2_000_000 + i * 60_000));
        File.WriteAllText(Path.Combine(media, "Detrás de las cámaras.mkv"), AcquisitionTests.FakeMedia.Content("bts", 1_440_000));
        File.WriteAllText(Path.Combine(media, "Película dual.mkv"), AcquisitionTests.FakeMedia.Content("dual", "eng*,spa", 5_400_000));
        File.WriteAllText(Path.Combine(media, "Entrevista.mp4"), AcquisitionTests.FakeMedia.Content("interview", 900_000));
        File.WriteAllText(Path.Combine(media, "Raid en Customs.mkv"), AcquisitionTests.FakeMedia.Content("customs", 1_860_000));
        File.WriteAllText(Path.Combine(media, "Notas rotas.mkv"), "not audio");
        File.WriteAllText(Path.Combine(media, "leeme.txt"), "text");
        var mando = engine.CreateProject("Mandalorian", BuiltInTemplates.GameCommunication).Id;
        engine.AddSources(mando, new SourceAddRequest(SourceKind.Folder, [season], null));
        engine.AddSources(mando, new SourceAddRequest(SourceKind.File, [Path.Combine(media, "Detrás de las cámaras.mkv")], null));
        engine.AddSources(mando, new SourceAddRequest(SourceKind.Link, null, "https://www.youtube.com/watch?v=abcd1234"));
        engine.AddSources(mando, new SourceAddRequest(SourceKind.File, [Path.Combine(media, "Notas rotas.mkv")], null));
        var tarkov = engine.CreateProject("Escape from Tarkov", BuiltInTemplates.GameCommunication).Id;
        engine.AddSources(tarkov, new SourceAddRequest(SourceKind.File, [Path.Combine(media, "Raid en Customs.mkv")], null));
        engine.CreateProject(language == "es" ? "Vacío" : "Empty", BuiltInTemplates.GameCommunication);
    }

    /// <summary>L3.3: the lines of the «voices» scenario's files: three voices taking turns in the episodes, one in the interview.</summary>
    static VoiceTests.FakePreparer Preparer()
    {
        string[] mando = ["This is the way", "I have spoken", "Weapons are part of my religion", "I can bring you in warm", "Stay close kid", "Bad news",
            "I am not a bounty hunter today", "We need to go now", "Where is the child", "That is not how this works"];
        string[] cara = ["You look like you could use a drink", "I am retired", "Let me handle this", "Nice shot", "Stay behind me"];
        string[] greef = ["I have a job for you", "The client is waiting", "Good to see you", "Half up front", "Take the puck"];
        List<VoiceTests.Line> Episode(int offset)
        {
            var lines = new List<VoiceTests.Line>();
            for (var i = 0; i < 30; i++)
            {
                var start = 6 + i * 3.4;
                var length = 1.3 + (i % 3) * 0.5;
                var (voice, text) = (i % 6) switch
                {
                    0 or 2 or 4 => ("mando", mando[(i / 2 + offset) % mando.Length]),
                    1 or 5 => ("cara", cara[(i / 3 + offset) % cara.Length]),
                    _ => ("greef", greef[(i / 6 + offset) % greef.Length]),
                };
                lines.Add(new VoiceTests.Line(start, start + length, text, voice));
            }
            return lines;
        }
        string[] pedro = ["Thank you for having me", "It was a long shoot", "The helmet was heavy", "We had a great crew", "I loved every day"];
        var preparer = new VoiceTests.FakePreparer();
        preparer.Scripts["ep1"] = Episode(0);
        preparer.Scripts["ep2"] = Episode(3);
        preparer.Scripts["interview"] = Enumerable.Range(0, 15).Select(i => new VoiceTests.Line(5 + i * 3.2, 6.6 + i * 3.2, pedro[i % pedro.Length], "pedro")).ToList();
        return preparer;
    }

    /// <summary>L3.3: the «voices» scenario's projects, prepared and answered before the Host starts.</summary>
    static void SeedVoices(ClipperEngine engine, string data, string language, string library)
    {
        engine.CompleteFirstStart(new FirstStartRequest(language, library));
        var media = Path.Combine(data, "media");
        var season = Path.Combine(media, "Temporada 1");
        Directory.CreateDirectory(season);
        File.WriteAllText(Path.Combine(season, "S01E01.mkv"), AcquisitionTests.FakeMedia.Content("ep1", 1_800_000));
        File.WriteAllText(Path.Combine(season, "S01E02.mkv"), AcquisitionTests.FakeMedia.Content("ep2", 1_800_000));
        File.WriteAllText(Path.Combine(media, "Entrevista.mp4"), AcquisitionTests.FakeMedia.Content("interview", 900_000));
        var mando = engine.CreateProject("Mandalorian", BuiltInTemplates.GameCommunication).Id;
        engine.CreateProject("Escape from Tarkov", BuiltInTemplates.GameCommunication);
        engine.AddSources(mando, new SourceAddRequest(SourceKind.Folder, [season], null));
        engine.AddSources(mando, new SourceAddRequest(SourceKind.File, [Path.Combine(media, "Entrevista.mp4")], null));
        engine.OpenProject(mando);
        var until = DateTime.UtcNow.AddSeconds(20);
        while (engine.GetSources(mando).Sources.SelectMany(s => s.Items).Count(i => i.Preparation == PreparationState.Prepared) < 3)
        {
            if (DateTime.UtcNow > until) throw new TimeoutException("the voices scenario's files were not prepared");
            Thread.Sleep(50);
        }
        // Answers in «Muestras por asignar»: five references for Mando (recognized from the third), two «No es de la lista» and
        // Cara Dune's one reference, so five answers follow his recognition and his meter starts (D93). The phrases are found by
        // their text.
        var pool = engine.GetVoices(mando, 200).Pool;
        var mandoLines = new[] { "This is the way", "I have spoken", "Weapons are part of my religion", "I can bring you in warm", "Stay close kid", "Bad news" };
        var mine = pool.Where(p => mandoLines.Any(l => p.Text.Trim().TrimEnd('.').Equals(l, StringComparison.Ordinal))).Take(5).ToList();
        engine.SetPhraseLabel(mando, mine[0].Id, new PhraseLabelRequest(PhraseLabelKind.Voice, null, "Mando"));
        var mandoId = engine.GetVoices(mando).Voices.Single().Id;
        foreach (var phrase in mine.Skip(1)) engine.SetPhraseLabel(mando, phrase.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, mandoId, null));
        var greefs = pool.Where(p => p.Text.Contains("job", StringComparison.Ordinal) || p.Text.Contains("client", StringComparison.Ordinal)).Take(2).ToList();
        foreach (var phrase in greefs) engine.SetPhraseLabel(mando, phrase.Id, new PhraseLabelRequest(PhraseLabelKind.Other, null, null));
        var cara = pool.First(p => p.Text.Contains("drink", StringComparison.Ordinal) || p.Text.Contains("retired", StringComparison.Ordinal));
        engine.SetPhraseLabel(mando, cara.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, null, "Cara Dune"));
        engine.CloseProject(mando);
    }

    /// <summary>L3.4: the «extraction» scenario's classifier (keywords: «follow», «thanks», «maybe» not confirmed, «explode» fails).</summary>
    static readonly ExtractionTests.FakeClassifier Classifier = new();

    /// <summary>The classifier's gate: released from the input's thread, so its calls go on elsewhere and later commands are read (review
    /// of L3.4).</summary>
    static TaskCompletionSource Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>L3.4: Mando's lines in the three episodes (the third fails its classification) and the PMC's in the raid.</summary>
    static VoiceTests.FakePreparer ExtractionPreparer()
    {
        List<VoiceTests.Line> Lines(string voice, params string[] texts) =>
            texts.Select((text, i) => new VoiceTests.Line(5 + i * 5, 7 + i * 5, text, voice)).ToList();
        var preparer = new VoiceTests.FakePreparer();
        preparer.Scripts["ep1"] = Lines("mando", "Follow me now", "Thanks for the help friend", "The weather is nice today", "Maybe follow the river");
        preparer.Scripts["ep2"] = Lines("mando", "Follow the light", "Thanks again", "Nothing to see here");
        preparer.Scripts["ep3"] = Lines("mando", "We will explode the door", "Follow my lead");
        preparer.Scripts["customs"] = Lines("pmc", "Follow me to the exit", "Thanks for the cover");
        return preparer;
    }

    /// <summary>L3.4: the «extraction» scenario's projects, prepared and answered before the Host starts; no extraction started.</summary>
    static void SeedExtraction(ClipperEngine engine, string data, string language, string library)
    {
        engine.CompleteFirstStart(new FirstStartRequest(language, library));
        var media = Path.Combine(data, "media");
        var season = Path.Combine(media, "Temporada 1");
        Directory.CreateDirectory(season);
        for (var i = 1; i <= 3; i++) File.WriteAllText(Path.Combine(season, $"S01E0{i}.mkv"), AcquisitionTests.FakeMedia.Content("ep" + i, 600_000));
        File.WriteAllText(Path.Combine(media, "Raid en Customs.mkv"), AcquisitionTests.FakeMedia.Content("customs", 600_000));
        var mando = engine.CreateProject("Mandalorian", BuiltInTemplates.GameCommunication).Id;
        var tarkov = engine.CreateProject("Escape from Tarkov", BuiltInTemplates.GameCommunication).Id;
        engine.AddSources(mando, new SourceAddRequest(SourceKind.Folder, [season], null));
        engine.AddSources(tarkov, new SourceAddRequest(SourceKind.File, [Path.Combine(media, "Raid en Customs.mkv")], null));
        void Prepare(Guid project, int count, string character)
        {
            engine.OpenProject(project);
            var until = DateTime.UtcNow.AddSeconds(20);
            while (engine.GetSources(project).Sources.SelectMany(s => s.Items).Count(i => i.Preparation == PreparationState.Prepared) < count)
            {
                if (DateTime.UtcNow > until) throw new TimeoutException("the extraction scenario's files were not prepared");
                Thread.Sleep(50);
            }
            var voice = engine.AddVoice(project, new VoiceCreateRequest(character)).Id;
            foreach (var item in engine.GetSources(project).Sources.SelectMany(s => s.Items))
                engine.AnswerSource(project, item.Id, new SourceAnswerRequest(voice, null));
            engine.CloseProject(project);
        }
        Prepare(mando, 3, "Mando");
        Prepare(tarkov, 1, "PMC");
    }

    /// <summary>L3.5: Mando's lines in the «library» scenario's two episodes. The first two are 0,6 s apart, so «Unir con el siguiente» joins
    /// them; «maybe» is not confirmed by the check, so those clips wait.</summary>
    static VoiceTests.FakePreparer LibraryPreparer()
    {
        var preparer = new VoiceTests.FakePreparer();
        preparer.Scripts["lib1"] =
        [
            new(5.0, 6.6, "Follow me now", "mando"),
            new(7.2, 9.0, "Thanks for the help friend", "mando"),
            new(14, 16, "Maybe follow the river", "mando"),
            new(21, 23, "Maybe thanks for that", "mando"),
            new(28, 30, "Follow my lead", "mando"),
            new(35, 37, "Thanks a lot", "mando"),
            new(42, 44, "The weather is nice today", "mando"),
        ];
        preparer.Scripts["lib2"] =
        [
            new(5, 7, "Follow the light", "mando"),
            new(19, 21, "Thanks again", "mando"),
        ];
        return preparer;
    }

    /// <summary>M7.4: made-up episodes of a made-up series: the second season's first episode in two qualities (the 720p one says a little less), a deleted scene
    /// whose lines are all in the second episode, a third episode, and a Christmas special that is the third episode again.</summary>
    static VoiceTests.FakePreparer RepeatsPreparer()
    {
        var preparer = new VoiceTests.FakePreparer();
        List<VoiceTests.Line> Lines(IEnumerable<string> said) => [.. said.Select((text, i) => new VoiceTests.Line(2 + i * 4, 5 + i * 4, text, "kara"))];
        var (first, second, third) = (RepeatsTests.Said(70, 120), RepeatsTests.Said(71, 120), RepeatsTests.Said(72, 120));
        preparer.Scripts["rep1"] = Lines(first);
        preparer.Scripts["rep1b"] = Lines(first.Take(114).Select((l, i) => i % 12 == 5 ? string.Join(' ', RepeatsTests.Said(700 + i, 1)) : l));
        preparer.Scripts["rep2"] = Lines(second);
        preparer.Scripts["rep2s"] = Lines(second.Skip(40).Take(25));
        preparer.Scripts["rep3"] = Lines(third);
        preparer.Scripts["rep3x"] = Lines(third);
        return preparer;
    }

    /// <summary>M7.4: «Patrulla Galáctica», its files prepared and compared before the Host starts.</summary>
    static void SeedRepeats(ClipperEngine engine, string data, string language, string library)
    {
        engine.CompleteFirstStart(new FirstStartRequest(language, library));
        var media = Path.Combine(data, "media");
        var season = Path.Combine(media, "Temporada 2");
        Directory.CreateDirectory(season);
        foreach (var (name, id) in new[] { ("Patrulla.Galactica.S02E01.1080p.mkv", "rep1"), ("Patrulla Galáctica T2x01 720p.mp4", "rep1b"), ("Patrulla.Galactica.S02E02.1080p.mkv", "rep2"),
                     ("Escena eliminada - El hangar.mkv", "rep2s"), ("Patrulla.Galactica.S02E03.1080p.mkv", "rep3") })
            File.WriteAllText(Path.Combine(season, name), AcquisitionTests.FakeMedia.Content(id, 600_000));
        var special = Path.Combine(media, "Especial de Navidad.mkv");
        File.WriteAllText(special, AcquisitionTests.FakeMedia.Content("rep3x", 600_000));
        var project = engine.CreateProject("Patrulla Galáctica", BuiltInTemplates.GameCommunication).Id;
        engine.AddSources(project, new SourceAddRequest(SourceKind.Folder, [season], null));
        engine.AddSources(project, new SourceAddRequest(SourceKind.File, [special], null));
        engine.OpenProject(project);
        var until = DateTime.UtcNow.AddSeconds(30);
        while (engine.GetSources(project) is not { Repeats: { Comparing: false, LeftOver: 3 } } sources
               || sources.Sources.SelectMany(s => s.Items).Count(i => i.Preparation == PreparationState.Prepared) < 6)
        {
            if (DateTime.UtcNow > until) throw new TimeoutException("the repeats scenario: not prepared and compared");
            Thread.Sleep(50);
        }
    }

    /// <summary>L3.5: the «library» scenario, extracted and partly reviewed before the Host starts.</summary>
    static void SeedLibrary(ClipperEngine engine, string data, string language, string library)
    {
        engine.CompleteFirstStart(new FirstStartRequest(language, library));
        var media = Path.Combine(data, "media");
        var season = Path.Combine(media, "Temporada 1");
        Directory.CreateDirectory(season);
        File.WriteAllText(Path.Combine(season, "S01E01.mkv"), AcquisitionTests.FakeMedia.Content("lib1", 600_000));
        File.WriteAllText(Path.Combine(season, "S01E02.mkv"), AcquisitionTests.FakeMedia.Content("lib2", 600_000));
        var mando = engine.CreateProject("Mandalorian", BuiltInTemplates.GameCommunication).Id;
        engine.CreateProject("Escape from Tarkov", BuiltInTemplates.GameCommunication);
        engine.AddSources(mando, new SourceAddRequest(SourceKind.Folder, [season], null));
        engine.OpenProject(mando);
        void Until(Func<bool> done, string what)
        {
            var until = DateTime.UtcNow.AddSeconds(30);
            while (!done())
            {
                if (DateTime.UtcNow > until) throw new TimeoutException("the library scenario: " + what);
                Thread.Sleep(50);
            }
        }
        Until(() => engine.GetSources(mando).Sources.SelectMany(s => s.Items).Count(i => i.Preparation == PreparationState.Prepared) == 2, "not prepared");
        var voice = engine.AddVoice(mando, new VoiceCreateRequest("Mando")).Id;
        engine.AddVoice(mando, new VoiceCreateRequest("Cara Dune"));
        foreach (var item in engine.GetSources(mando).Sources.SelectMany(s => s.Items))
            engine.AnswerSource(mando, item.Id, new SourceAnswerRequest(voice, null));
        // «Follow me now» is Mando's with noise: its clip is cleaned (D99), so the editor hears its context cleaned as its save cleans it.
        var noisy = CrossVoiceClipper.Engine.Infrastructure.Storage.ProjectStore.ReadVoices(engine.GetProject(mando).FolderPath).Phrases
            .Single(p => p.Text.StartsWith("Follow me now", StringComparison.Ordinal));
        engine.SetPhraseLabel(mando, noisy.Id, new PhraseLabelRequest(PhraseLabelKind.Noisy, voice, null));
        engine.StartExtraction(mando);
        Until(() => engine.GetExtraction(mando).Items is { Count: 2 } items && items.All(i => i.Stage == ExtractionStage.Done), "not extracted");
        var clips = engine.GetClips(mando).Clips;
        ClipDto Clip(string text) => clips.Single(c => c.Text.Contains(text, StringComparison.Ordinal));
        engine.RejectClip(mando, Clip("Follow my lead").Id);
        var approved = Clip("Thanks a lot");
        engine.SaveClipAsync(mando, approved.Id, new ClipSaveRequest(approved.StartMs, approved.EndMs, null,
            [new ClipFragmentRequest(approved.VoiceId, approved.CategoryId)], null), CancellationToken.None).GetAwaiter().GetResult();
        // The category's English text changes after the extraction: its pending clip is due (D22, D70).
        engine.UpdateCategory(BuiltInTemplates.GameCommunication, "thanks", new CategoryUpdateRequest(Definition: "Thanks someone for help or a gift.", Language: "en"));
        var seeded = engine.GetClips(mando);
        if (seeded.Due == 0 || seeded.Rejected != 1 || seeded.Pending != 2 || seeded.Published != 5 || seeded.Total != 7
            || seeded.Clips.Count(c => c.Reviewed && c.State == ClipState.Published) != 1
            || seeded.Clips.Count(c => c.Cleaned) != 1 || !seeded.Clips.Single(c => c.Cleaned).Text.StartsWith("Follow me now", StringComparison.Ordinal)) throw new InvalidOperationException(
            $"the library scenario: {seeded.Published} published, {seeded.Pending} pending, {seeded.Rejected} rejected, {seeded.Due} due");
        engine.CloseProject(mando);
    }

    /// <summary>N2: the «composer» scenario's language model for lines.</summary>
    static readonly ComposerTests.FakeComposer Composer = new() { DefaultReason = "a natural line for him" };
    static TaskCompletionSource? ComposeGate;

    static void HoldCompose(string? stage = null)
    {
        var gate = ComposeGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var rounds = 0;
        Composer.Scores = line => line.StartsWith("Follow me now", StringComparison.Ordinal) ? 8 : 4;
        if (stage is not null) Composer.Reasons = line => line.StartsWith("Follow me now", StringComparison.Ordinal) ? "none - a natural line for him" : "turn - a natural line for him";
        Composer.BeforeRequestRound = ask =>
        {
            if (Interlocked.Increment(ref rounds) < 2) return Task.CompletedTask;
            // D232: the grounded composer says which stage it is in before it asks the model.
            if (stage is not null) ask.Stage?.Invoke(stage);
            return gate.Task;
        };
    }

    /// <summary>N2: Mando's lines in the «composer» scenario's episode: «follow», «thanks» and «friend» said more than once (so their pieces
    /// have takes), «maybe» left pending by the check, and one line said in fluent speech.</summary>
    static readonly List<VoiceTests.Line> ComposerLines =
    [
        new(5, 7, "Follow me now", "mando"),
        new(10, 12, "Thanks for the help friend", "mando"),
        new(15, 17, "Stay down womp rat", "mando"),
        new(20, 22, "I can pay handsomely", "mando"),
        new(25, 27, "Follow the light", "mando"),
        new(30, 32, "Thanks again friend", "mando"),
        new(35, 37, "Maybe follow the river", "mando"),
        new(40, 42, "Talking all at once", "mando"),
    ];
    const string FluentLine = "Talking all at once";

    static VoiceTests.FakePreparer ComposerPreparer()
    {
        var preparer = new VoiceTests.FakePreparer();
        preparer.Scripts["cmp1"] = ComposerLines;
        return preparer;
    }

    /// <summary>N2: the episode's audio as loud only inside each word, with a pause at every edge (ComposerTests' rule), but the fluent line,
    /// whose words touch: every word and run can be cut except inside that line.</summary>
    static void QuietBetweenWords(string folder, long durationMs)
    {
        var peaks = new byte[durationMs / 10];
        foreach (var line in ComposerLines)
        {
            var words = line.Text.Split(' ');
            var step = (line.End - line.Start) / words.Length;
            for (var i = 0; i < words.Length; i++)
            {
                var start = (long)((line.Start + i * step) * 1000);
                var end = (long)((line.Start + (i + 1) * step - 0.01) * 1000);
                var (from, to) = line.Text == FluentLine ? (start - 60, end + 60) : (start + 110, end - 110);
                for (var f = from / 10; f < to / 10 && f < peaks.Length; f++) peaks[f] = 200;
            }
        }
        foreach (var file in Directory.GetFiles(folder, "*.peaks", SearchOption.AllDirectories)) File.WriteAllBytes(file, peaks);
    }

    /// <summary>N2: the «composer» scenario, extracted and composed before the Host starts.</summary>
    static void SeedComposer(ClipperEngine engine, string data, string language, string library)
    {
        engine.CompleteFirstStart(new FirstStartRequest(language, library));
        var season = Path.Combine(data, "media", "Temporada 1");
        Directory.CreateDirectory(season);
        File.WriteAllText(Path.Combine(season, "S01E01.mkv"), AcquisitionTests.FakeMedia.Content("cmp1", 600_000));
        var mando = engine.CreateProject("Mandalorian", BuiltInTemplates.GameCommunication).Id;
        engine.CreateProject("Escape from Tarkov", BuiltInTemplates.GameCommunication);
        engine.AddSources(mando, new SourceAddRequest(SourceKind.Folder, [season], null));
        engine.OpenProject(mando);
        void Until(Func<bool> done, string what)
        {
            var until = DateTime.UtcNow.AddSeconds(30);
            while (!done())
            {
                if (DateTime.UtcNow > until) throw new TimeoutException("the composer scenario: " + what);
                Thread.Sleep(50);
            }
        }
        Until(() => engine.GetSources(mando).Sources.SelectMany(s => s.Items).Count(i => i.Preparation == PreparationState.Prepared) == 1, "not prepared");
        QuietBetweenWords(Path.Combine(library, "Mandalorian"), 600_000);
        string[] active = ["follow", "thanks", "insult"];
        foreach (var category in engine.GetProjectCategories(mando).Categories.Where(c => !active.Contains(c.Category.Id)))
            engine.SetCategoryEnabled(mando, category.Category.Id, false);
        engine.SetProjectComposition(mando, true);
        var voice = engine.AddVoice(mando, new VoiceCreateRequest("Mando")).Id;
        engine.AddVoice(mando, new VoiceCreateRequest("Cara Dune"));
        foreach (var item in engine.GetSources(mando).Sources.SelectMany(s => s.Items))
            engine.AnswerSource(mando, item.Id, new SourceAnswerRequest(voice, null));
        engine.StartExtraction(mando);
        Until(() => engine.GetExtraction(mando).Items is { Count: 1 } items && items.All(i => i.Stage == ExtractionStage.Done), "not extracted");
        Until(() => engine.GetExtraction(mando).Composition is { Stage: CompositionStage.Done }, "not composed");
        // A line written in the Compositor, sent to the Library without a category (159 B).
        var typed = engine.CoverLine(mando, new ComposerLineRequest(voice, "thanks friend follow"));
        engine.SaveComposedAsync(mando, new ComposerMontageRequest(voice, typed.Pieces.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs)).ToList(),
            ComposedOrigin.Typed, null), CancellationToken.None).GetAwaiter().GetResult();
        var seeded = engine.GetClips(mando);
        var composed = seeded.Clips.Where(c => c.Composed).ToList();
        if (typed.Missing.Count > 0 || typed.Pieces.Count != 3 || composed.Count(c => c.CategoryId is null) != 1 || composed.Count(c => c.CategoryId is not null) == 0
            || seeded.Clips.Count(c => !c.Composed && c.State == ClipState.Published) == 0 || engine.GetComposer(mando).Characters.Count != 1)
            throw new InvalidOperationException($"the composer scenario: {typed.Pieces.Count} pieces, {composed.Count} composed, {seeded.Published} published");
        // The Compositor's requests get a fixed list of lines of two runs each: three, three more, and one with a word Mando never said,
        // after the model's idea for the next line, which «Ver el modelo» shows and is never montaged.
        Composer.Lines = _ => ["idea: Mando thanks a friend and asks him to follow", "follow me now thanks for the help friend", "stay down womp rat friend", "i can pay handsomely thanks",
            "thanks again friend follow the light", "follow the light stay down", "talking all at once thanks", "cookies please"];
        engine.CloseProject(mando);
    }

    /// <summary>L3.6: the «exports» scenario's encoder (S8's fake), held by «hold-export».</summary>
    static readonly ExportTests.FakeEncoder Encoder = new();

    /// <summary>L3.6: the «exports» scenario, extracted and exported once before the Host starts.</summary>
    static void SeedExports(ClipperEngine engine, string data, string language, string library)
    {
        engine.CompleteFirstStart(new FirstStartRequest(language, library));
        var season = Path.Combine(data, "media", "Temporada 1");
        Directory.CreateDirectory(season);
        File.WriteAllText(Path.Combine(season, "S01E01.mkv"), AcquisitionTests.FakeMedia.Content("lib1", 600_000));
        File.WriteAllText(Path.Combine(season, "S01E02.mkv"), AcquisitionTests.FakeMedia.Content("lib2", 600_000));
        var mando = engine.CreateProject("Mandalorian", BuiltInTemplates.GameCommunication).Id;
        engine.CreateProject("Escape from Tarkov", BuiltInTemplates.GameCommunication);
        engine.AddSources(mando, new SourceAddRequest(SourceKind.Folder, [season], null));
        engine.OpenProject(mando);
        void Until(Func<bool> done, string what)
        {
            var until = DateTime.UtcNow.AddSeconds(30);
            while (!done())
            {
                if (DateTime.UtcNow > until) throw new TimeoutException("the exports scenario: " + what);
                Thread.Sleep(50);
            }
        }
        Until(() => engine.GetSources(mando).Sources.SelectMany(s => s.Items).Count(i => i.Preparation == PreparationState.Prepared) == 2, "not prepared");
        var mandoVoice = engine.AddVoice(mando, new VoiceCreateRequest("Mando")).Id;
        var cara = engine.AddVoice(mando, new VoiceCreateRequest("Cara Dune")).Id;
        foreach (var item in engine.GetSources(mando).Sources.SelectMany(s => s.Items))
            engine.AnswerSource(mando, item.Id, new SourceAnswerRequest(item.Name.Contains("E02", StringComparison.Ordinal) ? cara : mandoVoice, null));
        engine.StartExtraction(mando);
        Until(() => engine.GetExtraction(mando).Items is { Count: 2 } items && items.All(i => i.Stage == ExtractionStage.Done), "not extracted");
        engine.CreateExportProfile(new ExportProfileRequest("MP3 para Discord", ExportTarget.AudioFolder, ExportFormats.Mp3, 192, 44100));
        engine.StartExport(mando, new ExportRequest("wav-48", null));
        Until(() => engine.GetExportState(mando).Run is { Outcome: not ExportOutcome.Running }, "not exported");
        var run = engine.GetExportState(mando).Run!;
        if (run.Outcome != ExportOutcome.Done) throw new InvalidOperationException("the exports scenario: the first export " + run.Outcome + " " + run.Error);
        // After the export one of Mando's published clips is rejected: exporting the folder again sends its file to the Recycle Bin.
        var clips = engine.GetClips(mando).Clips;
        engine.RejectClip(mando, clips.Single(c => c.Text.Contains("Follow my lead", StringComparison.Ordinal)).Id);
        var preview = engine.PreviewExport(mando, new ExportRequest("wav-48", null));
        var cvo = engine.PreviewExport(mando, new ExportRequest("overlay", mandoVoice));
        if (preview.Sync is not { Removed: 1 } || cvo.Blocked is not null || cvo.Voicelines.All(v => v.Variants > 0) || cvo.Characters.Count != 2)
            throw new InvalidOperationException($"the exports scenario: sync {preview.Sync}, .cvo {cvo.Blocked} {cvo.Voicelines.Count} {cvo.Characters.Count}");
        engine.CloseProject(mando);
    }

    static ManualResetEventSlim? CopyGate;
    static readonly Dictionary<string, byte[]> Files = [];

    /// <summary>M1: an RTX 3070 with 8 GB, Clipper's floor (D62), where Qwen4 does not fit whole.</summary>
    sealed class FloorGpu : CrossVoiceClipper.Engine.Infrastructure.Models.IGpuProbe
    {
        public GpuDto Probe() => new("NVIDIA GeForce RTX 3070", 8L << 30, "610.88", "8.6", GpuStatus.Compatible, "GPU-3070-0000-fixture");
    }

    /// <summary>A catalog of small files with real hashes, served from memory, so «ready» is reached in a moment.</summary>
    static ModelCatalog SmallCatalog()
    {
        CatalogFile File(string path, int size)
        {
            var bytes = new byte[size];
            new Random(path.Length * 7919 + size).NextBytes(bytes);
            var url = "https://fixture.test/" + path;
            Files[url] = bytes;
            return new CatalogFile(url, path, size, Convert.ToHexStringLower(SHA256.HashData(bytes)));
        }
        CatalogPackage Package(string id, string group, params (string Path, int Size)[] files) =>
            new(id, group, files.Select(f => File(f.Path, f.Size)).ToList(), files.Sum(f => (long)f.Size), id == ModelCatalog.WheelsPackage ? ["x==1 --hash=sha256:00"] : null);
        return new ModelCatalog(1, "fixture",
        [
            Package(ModelCatalog.PythonPackage, ModelGroups.Engine, ("engine/downloads/python.tar.gz", 40_000)),
            Package(ModelCatalog.LlamaPackage, ModelGroups.Engine, ("engine/downloads/llama-server.zip", 30_000)),
            Package(ModelCatalog.WheelsPackage, ModelGroups.Engine, ("engine/downloads/wheels/a.whl", 50_000)),
            Package("audio.transcription", ModelGroups.Audio, ("audio/transcription/model.bin", 120_000)),
            Package("audio.voices", ModelGroups.Audio, ("audio/voices/embedding_model.ckpt", 20_000)),
        ],
        [new CatalogLlm("qwen3.5-4b-q4_k_s", "Qwen 3.5 4B", "Q4_K_S", 3_500_000_000, 4096, true, [File("llm/qwen/qwen.gguf", 60_000)])]);
    }

    sealed class MemoryHttp(Dictionary<string, byte[]> files) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (!files.TryGetValue(request.RequestUri!.ToString(), out var data)) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            var from = request.Headers.Range?.Ranges.First().From ?? 0;
            var response = new HttpResponseMessage(from > 0 ? HttpStatusCode.PartialContent : HttpStatusCode.OK) { Content = new ByteArrayContent(data[(int)from..]) };
            return Task.FromResult(response);
        }
    }

    /// <summary>The real catalog's files at about 6 MB/s of zeros: the download moves, and never ends while the checks run.</summary>
    sealed class SlowHttp : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var from = request.Headers.Range?.Ranges.First().From ?? 0;
            var size = ModelCatalog.LoadEmbedded().Packages.SelectMany(p => p.Files)
                .Concat(ModelCatalog.LoadEmbedded().Llms.SelectMany(l => l.Files)).FirstOrDefault(f => f.Url == request.RequestUri!.ToString())?.Size ?? 1_000_000;
            var response = new HttpResponseMessage(from > 0 ? HttpStatusCode.PartialContent : HttpStatusCode.OK) { Content = new StreamContent(new Zeros(size - from)) };
            response.Content.Headers.ContentLength = size - from;
            return Task.FromResult(response);
        }
    }

    sealed class Zeros(long length) : Stream
    {
        long _position;
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => length;
        public override long Position { get => _position; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            // The last piece never comes: a check slower than a file's download would otherwise see it fail its verification.
            await Task.Delay(length - _position <= 65_536 ? Timeout.Infinite : 10, cancellationToken);
            var n = (int)Math.Min(Math.Min(buffer.Length, 65_536), length - _position);
            if (n <= 0) return 0;
            buffer.Span[..n].Clear();
            _position += n;
            return n;
        }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
