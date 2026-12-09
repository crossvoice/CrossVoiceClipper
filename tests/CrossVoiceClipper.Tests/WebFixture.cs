using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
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
/// <item><c>reports</c> (L3.7): the first start done, «Mandalorian» and «Escape from Tarkov», and the diagnostics of an afternoon: two errors
/// that name the project and the library (one with a tool's text, which a report leaves out), a warning and an information event. The
/// latest release is a file of the fixture's own, 1.0.0, so the version notice shows. «refuse-report» on the input makes the fake
/// reporting service answer the next reports with its limit (429) and answers «refusing-report», «accept-report» takes it back, and
/// «reports-count» answers «reports N» with the reports it accepted.</item>
/// </list>
/// Every scenario sends reports only to <see cref="Reports"/>, a fake service inside the process: no check can reach CrossVoice
/// Overlay's real service (D33, D137). Only <c>reports</c> has a latest release to read; the others read none.</summary>
static class WebFixture
{
    public static async Task<int> RunAsync(string scenario, string data, string webRoot, string language)
    {
        Directory.CreateDirectory(data);
        var library = Path.Combine(data, "Biblioteca");
        var ready = scenario == "ready";
        var models = new ModelsOptions
        {
            StoreFolder = Path.Combine(data, "models"),
            ResumeOnStart = false,
            RetryDelay = TimeSpan.FromSeconds(2),
            Catalog = ready ? SmallCatalog() : null,
            Http = ready ? new MemoryHttp(Files) : new SlowHttp(),
            // S11.1: «below-floor» has a card below the floor, which works with a warning (D174, 114 A).
            Gpu = new ModelTests.FakeGpu(scenario switch { "no-gpu" => GpuStatus.NotFound, "below-floor" => GpuStatus.BelowFloor, _ => GpuStatus.Compatible }),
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
        if (scenario == "library")
        {
            voices = new VoicesOptions { Preparer = LibraryPreparer(), RetryDelay = TimeSpan.FromMilliseconds(200) };
            extraction = new ExtractionOptions { Classifier = Classifier, Audio = new ExtractionTests.FakeClipAudio(), RetryDelay = TimeSpan.FromMilliseconds(200) };
        }
        if (scenario is "sources" or "voices" or "extraction" or "library" or "exports")
        {
            var language_ = new AcquisitionTests.FakeLanguage();
            // The second file detected hears English in 3 of 5 pieces: «poco seguro» (D81).
            language_.Piece = i => language_.Calls == 2 && i >= 3 ? new LanguagePiece("es", 0.95) : new LanguagePiece("en", 0.97);
            var links = new AcquisitionTests.FakeLinks();
            links.Refuse["https://www.youtube.com/playlist?list=PL0000"] = ErrorCodes.LinkPlaylist;
            sources = new SourcesOptions { Media = new AcquisitionTests.FakeMedia(), Language = language_, Links = links, WatchSettle = TimeSpan.FromMilliseconds(300) };
        }
        var release = Path.Combine(data, "latest-release.json");
        if (scenario == "reports")
            File.WriteAllText(release, JsonSerializer.Serialize(new { tag_name = "v1.0.0", html_url = "https://releases.invalid/crossvoice-clipper/v1.0.0", draft = false, prerelease = false }));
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
                Reports = new ReportsOptions { Endpoint = new Uri("https://reports.fixture.invalid/"), Handler = Reports },
            },
        });
        var engine = (ClipperEngine)app.Services.GetService(typeof(ClipperEngine))!;
        if (scenario is not ("first-start" or "no-gpu" or "templates" or "voices" or "extraction" or "library" or "exports"))
        {
            engine.CompleteFirstStart(new FirstStartRequest(language, library));
            if (scenario is "projects" or "reports")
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
        if (scenario == "library") SeedLibrary(engine, data, language, library);
        if (scenario == "exports") SeedExports(engine, data, language, library);
        if (scenario == "reports") SeedReports(engine, data, library);
        if (scenario is "empty" or "projects" or "ready" or "below-floor") engine.StartModels();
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
                if (line.Trim() == "release") { var held = Classifier.Gate; Classifier.Gate = null; held?.TrySetResult(); }
                if (line.Trim() == "hold") Classifier.Gate = Gate();
                if (line.Trim() == "mend") Classifier.Explode = false;
                // L3.6: the «exports» scenario's encoder holds the next export, or lets it go.
                if (line.Trim() == "hold-export")
                {
                    Encoder.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    Console.Out.WriteLine("held-export");
                    Console.Out.Flush();
                }
                if (line.Trim() == "release-export") { var held = Encoder.Gate; Encoder.Gate = null; held?.TrySetResult(); }
                // L3.7: the fake reporting service's limit, and how many reports it accepted.
                if (line.Trim() == "refuse-report") { Reports.Refuse = true; Console.Out.WriteLine("refusing-report"); Console.Out.Flush(); }
                if (line.Trim() == "accept-report") { Reports.Refuse = false; Console.Out.WriteLine("accepting-report"); Console.Out.Flush(); }
                if (line.Trim() == "reports-count") { Console.Out.WriteLine("reports " + Reports.Accepted); Console.Out.Flush(); }
            }
        }), app.WaitForShutdownAsync());
        await app.StopAsync();
        return 0;
    }

    /// <summary>L3.7: the reporting service every scenario sends to, inside the process (never Overlay's real one): it answers with the
    /// service's receipt, or with its limit while <see cref="Refuse"/> is set.</summary>
    internal static readonly FakeReportService Reports = new();

    internal sealed class FakeReportService : HttpMessageHandler
    {
        public volatile bool Refuse;
        int _accepted;
        public int Accepted => Volatile.Read(ref _accepted);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Content is not null) await request.Content.ReadAsByteArrayAsync(cancellationToken);
            if (Refuse) return Json(HttpStatusCode.TooManyRequests, new { schema = "problem/1", code = "rate_limited", retryable = true });
            var number = Interlocked.Increment(ref _accepted);
            var reportId = $"7f3a2c91-0000-4000-8000-{number:D12}";
            return Json(HttpStatusCode.Created, new
            {
                schema = "receipt/1", receiptId = Guid.NewGuid(), reportId, reference = "REF-7F3A2C9" + number.ToString(System.Globalization.CultureInfo.InvariantCulture),
                clientDraftId = Guid.NewGuid(), receivedUtc = DateTimeOffset.UtcNow, metadataSha256 = new string('A', 64), product = "CrossVoice Clipper",
            });
        }

        static HttpResponseMessage Json(HttpStatusCode status, object value) =>
            new(status) { Content = new StringContent(JsonSerializer.Serialize(value), System.Text.Encoding.UTF8, "application/json") };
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
            || seeded.Clips.Count(c => c.Reviewed && c.State == ClipState.Published) != 1) throw new InvalidOperationException(
            $"the library scenario: {seeded.Published} published, {seeded.Pending} pending, {seeded.Rejected} rejected, {seeded.Due} due");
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

    static readonly Dictionary<string, byte[]> Files = [];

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
            await Task.Delay(10, cancellationToken);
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
