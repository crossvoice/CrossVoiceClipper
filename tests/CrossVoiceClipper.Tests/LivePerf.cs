using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Host;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;

namespace CrossVoiceClipper.Tests;

/// <summary>D231: the cost of the Host's main calls on a copy of a large real project, never part of the normal run.
/// <list type="bullet">
/// <item><c>--live-perf store data evidence project</c>: a loopback Host on the copy times every main read (time and answer size),
/// the Library's decisions with the reads the clients make after them (from the code: the Desktop reads the Library, the extraction
/// and the Compositor on «clips.changed»; the web the Library and the extraction), counts the events each decision raises and how
/// long a trivial call waits for the Engine's lock while the Library is read in a loop. Writes <c>evidence/live-perf.json</c>.</item>
/// <item><c>--live-perf-host store data web-root</c>: the same Host serving the web client, with the launch line on its output, for
/// the web's live check (<c>tests-live/perf.spec.ts</c>).</item>
/// </list>
/// The copy's real store is only read: language model, audio work and preparation are the tests' fakes, so nothing uses the GPU.</summary>
static class LivePerf
{
    static WebApplication Build(string store, string data, string? webRoot) => HostApp.Build(new ClipperHostOptions
    {
        Loopback = true,
        WebRoot = webRoot,
        UpdateSource = () => null,
        Engine = new EngineOptions
        {
            DataDirectory = data,
            RecycleBin = new FakeRecycleBin(Path.Combine(data, "..", "bin")),
            Models = new ModelsOptions
            {
                StoreFolder = store, ResumeOnStart = false,
                Gpu = new ModelTests.FakeGpu(GpuStatus.Compatible), Installer = new ModelTests.FakeInstaller(), LlmLauncher = new ModelTests.FakeLauncher(),
            },
            Voices = new VoicesOptions { Preparer = new VoiceTests.FakePreparer() },
            Extraction = new ExtractionOptions
            {
                Classifier = new ExtractionTests.FakeClassifier(), Audio = new ExtractionTests.FakeClipAudio(), Composer = new ComposerTests.FakeComposer(),
            },
        },
    });

    public static async Task<int> HostAsync(string store, string data, string webRoot)
    {
        await using var app = Build(store, data, webRoot);
        await app.StartAsync();
        var endpoint = LoopbackGate.Endpoint(app)!;
        var gate = (LoopbackGate)app.Services.GetService(typeof(LoopbackGate))!;
        Console.Out.WriteLine(JsonSerializer.Serialize(new { web = endpoint.Address.ToString(), launch = gate.NewLaunch(endpoint.Address).ToString(), key = endpoint.Key, library = "" }));
        Console.Out.Flush();
        await Task.WhenAny(Task.Run(() => { while (Console.In.ReadLine() is not null) { } }), app.WaitForShutdownAsync());
        await app.StopAsync();
        return 0;
    }

    sealed record Sample(string Name, double Ms, long Bytes);

    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, bool since = true)
    {
        Directory.CreateDirectory(evidence);
        await using var app = Build(store, data, null);
        var engine = (ClipperEngine)app.Services.GetService(typeof(ClipperEngine))!;
        await app.StartAsync();
        var endpoint = LoopbackGate.Endpoint(app)!;
        using var http = new HttpClient(new SocketsHttpHandler { UseCookies = false, UseProxy = false }) { BaseAddress = endpoint.Address, Timeout = TimeSpan.FromMinutes(5) };
        http.DefaultRequestHeaders.Add("Cookie", ApiInfo.LoopbackCookie(endpoint.Address.Port) + "=" + endpoint.Key);
        var events = new List<string>();
        engine.EventRaised += e => { lock (events) events.Add(e.Kind); };

        async Task<(Sample Sample, byte[] Body)> Call(string name, HttpMethod method, string path, object? body = null)
        {
            using var request = new HttpRequestMessage(method, path);
            if (body is not null) request.Content = JsonContent.Create(body, options: HostClient.Json);
            var watch = Stopwatch.StartNew();
            using var response = await http.SendAsync(request);
            var bytes = await response.Content.ReadAsByteArrayAsync();
            watch.Stop();
            if (!response.IsSuccessStatusCode) throw new Exception($"{name}: {(int)response.StatusCode} {System.Text.Encoding.UTF8.GetString(bytes)}");
            return (new Sample(name, watch.Elapsed.TotalMilliseconds, bytes.Length), bytes);
        }
        T Read<T>(byte[] body) => JsonSerializer.Deserialize<T>(body, HostClient.Json)!;

        var reads = new List<object>();
        async Task<byte[]> Measure(string name, string path, int times = 5)
        {
            var samples = new List<Sample>();
            byte[] last = [];
            for (var i = 0; i < times; i++) { var (s, b) = await Call(name, HttpMethod.Get, path); samples.Add(s); last = b; }
            var ms = samples.Select(s => s.Ms).Order().ToList();
            reads.Add(new { name, path, firstMs = samples[0].Ms, medianMs = ms[ms.Count / 2], bytes = samples[^1].Bytes });
            Console.WriteLine($"{name,-28} first {samples[0].Ms,8:0.0} ms  median {ms[ms.Count / 2],8:0.0} ms  {samples[^1].Bytes / 1024.0,9:0.0} KiB");
            return last;
        }

        var (_, projectsBody) = await Call("projects", HttpMethod.Get, "api/projects");
        var project = Read<List<ProjectDto>>(projectsBody).Single(p => p.Name == projectName);
        var p = $"api/projects/{project.Id:D}";
        var (open, _) = await Call("open", HttpMethod.Post, $"{p}/open");
        Console.WriteLine($"open {open.Ms:0} ms");
        // The first read after the start builds the project's voice recognition (every phrase against every reference).
        var cold = Stopwatch.StartNew();
        engine.GetExtraction(project.Id);
        var coldMs = cold.Elapsed.TotalMilliseconds;
        Console.WriteLine($"first extraction read after the start (recognition built) {coldMs:0} ms");
        // M2: «CLIPPER_PERF_OPEN_ONLY» stops after the opening, for a profile of it alone.
        if (Environment.GetEnvironmentVariable("CLIPPER_PERF_OPEN_ONLY") == "1")
        {
            await app.StopAsync();
            return 0;
        }
        // The queue stays still while the reads are timed.
        try { engine.PauseExtraction(project.Id); } catch (ClipperException) { }

        await Measure("projects", "api/projects");
        await Measure("project", p);
        await Measure("sources", $"{p}/sources");
        await Measure("categories", $"{p}/categories");
        var voices = Read<ProjectVoicesDto>(await Measure("voices", $"{p}/voices?pool=24"));
        await Measure("extraction", $"{p}/extraction");
        var library = Read<ClipLibraryDto>(await Measure("clips (Library)", $"{p}/clips"));
        await Measure("composer", $"{p}/composer");
        foreach (var v in voices.Voices.Take(2)) await Measure($"inventory {v.Name}", $"{p}/composer/voices/{v.Id:D}/inventory");
        foreach (var v in voices.Voices.Take(2)) await Measure($"voice {v.Name}", $"{p}/voices/{v.Id:D}");
        await Measure("export state", $"{p}/export");
        Console.WriteLine($"Library: {library.Clips.Count} clips ({library.Composed} composed), {library.Pending} pending");

        // Engine side: the Library read with the lock held.
        var engineMs = new List<double>();
        for (var i = 0; i < 5; i++) { var w = Stopwatch.StartNew(); engine.GetClips(project.Id); engineMs.Add(w.Elapsed.TotalMilliseconds); }
        Console.WriteLine($"engine GetClips median {engineMs.Order().ElementAt(2):0.0} ms");
        // What the Library's read is made of: the project database's reads, and its parts of the answer.
        var folder = Path.Combine(engine.GetSettings().LibraryRoot!, projectName);
        var storeMs = new Dictionary<string, double>();
        void Time(string name, Action read) { var w = Stopwatch.StartNew(); read(); storeMs[name] = w.Elapsed.TotalMilliseconds; Console.WriteLine($"  store {name,-22} {storeMs[name],8:0.0} ms"); }
        Time("ReadClips", () => Engine.Infrastructure.Storage.ProjectStore.ReadClips(folder));
        Time("ReadSources", () => Engine.Infrastructure.Storage.ProjectStore.ReadSources(folder));
        Time("ReadVoices", () => Engine.Infrastructure.Storage.ProjectStore.ReadVoices(folder, withVectors: false));
        Time("ReadVoices+vectors", () => Engine.Infrastructure.Storage.ProjectStore.ReadVoices(folder));
        Time("ReadEdits", () => Engine.Infrastructure.Storage.ProjectStore.ReadEdits(folder));
        Time("ReadComposed", () => Engine.Infrastructure.Storage.ProjectStore.ReadComposed(folder));
        Time("ReadVoiceList", () => Engine.Infrastructure.Storage.ProjectStore.ReadVoiceList(folder));
        // What building an inventory reads, file by file.
        var sourceItems = Engine.Infrastructure.Storage.ProjectStore.ReadSources(folder).Items;
        Time("ReadPhraseWords (all files)", () => { foreach (var i in sourceItems) Engine.Infrastructure.Storage.ProjectStore.ReadPhraseWords(folder, i.Id); });
        Time("ReadSoundWindows (all files)", () => { foreach (var i in sourceItems) Engine.Infrastructure.Storage.ProjectStore.ReadSoundWindows(folder, i.Id); });
        var composedBytes = JsonSerializer.SerializeToUtf8Bytes(library.Clips.Where(c => c.Composed).ToList(), HostClient.Json).Length;
        var realBytes = JsonSerializer.SerializeToUtf8Bytes(library.Clips.Where(c => !c.Composed).ToList(), HostClient.Json).Length;
        Console.WriteLine($"  Library answer: real clips {realBytes / 1024.0:0} KiB, composed clips {composedBytes / 1024.0:0} KiB");

        // Decisions, each followed by what the clients read on «clips.changed».
        var choices = library.CategoryChoices!.Select(c => c.Id).ToHashSet();
        var pending = library.Clips.Where(c => !c.Composed && c.State == ClipState.Pending && c.VoiceId is not null && c.CategoryId is { } k && choices.Contains(k)).ToList();
        var composedPending = library.Clips.Where(c => c.Composed && c.State == ClipState.Pending && c.VoiceId is not null && c.CategoryId is { } k && choices.Contains(k)).ToList();
        var decisions = new List<object>();
        // M2: a client that shows the Library at a revision reads only what changed since (another tab's or window's view of the
        // decision); a client without since-reads (D231's) reads the whole Library.
        var shown = library.Revision;
        async Task Decide(string name, string path, object? body)
        {
            lock (events) events.Clear();
            var (s, b) = await Call(name, HttpMethod.Post, path, body);
            // The clients' reads after the event (their timers wait 400–600 ms; the wait is not counted).
            await Task.Delay(700);
            List<string> raised;
            lock (events) raised = events.ToList();
            var clipsPath = since ? $"{p}/clips?since={shown}" : $"{p}/clips";
            var watch = Stopwatch.StartNew();
            var desktop = await Task.WhenAll(Call("clips", HttpMethod.Get, clipsPath), Call("extraction", HttpMethod.Get, $"{p}/extraction"), Call("composer", HttpMethod.Get, $"{p}/composer"));
            var desktopMs = watch.Elapsed.TotalMilliseconds;
            watch.Restart();
            var web = await Task.WhenAll(Call("clips", HttpMethod.Get, clipsPath), Call("extraction", HttpMethod.Get, $"{p}/extraction"));
            var webMs = watch.Elapsed.TotalMilliseconds;
            var read = Read<ClipLibraryDto>(desktop[0].Body);
            if (since) shown = read.Revision;
            Console.WriteLine($"    clips read {(read.Partial ? "partial" : "whole")}: {read.Clips.Count} clips, {desktop[0].Sample.Bytes / 1024.0:0.0} KiB");
            decisions.Add(new
            {
                name, ms = s.Ms, bytes = s.Bytes, clipsChanged = raised.Count(k => k == HostEventKinds.ClipsChanged), events = raised,
                desktopRefetchMs = desktopMs, desktopRefetchBytes = desktop.Sum(d => d.Sample.Bytes), webRefetchMs = webMs, webRefetchBytes = web.Sum(d => d.Sample.Bytes),
            });
            Console.WriteLine($"{name,-28} {s.Ms,8:0.0} ms {s.Bytes / 1024.0,9:0.0} KiB  events {string.Join(",", raised)}  + desktop reads {desktopMs:0} ms, web reads {webMs:0} ms");
        }
        foreach (var c in pending.Take(4))
            await Decide("approve", $"{p}/clips/{c.Id}/save", new ClipSaveRequest(c.StartMs, c.EndMs, null, [new ClipFragmentRequest(c.VoiceId, c.CategoryId)], null));
        foreach (var c in pending.Skip(4).Take(3)) await Decide("reject", $"{p}/clips/{c.Id}/reject", null);
        foreach (var c in pending.Skip(4).Take(3)) await Decide("recover", $"{p}/clips/{c.Id}/recover", null);
        foreach (var c in pending.Take(2)) await Decide("undo", $"{p}/clips/{c.Id}/undo", null);
        foreach (var c in composedPending.Take(2))
            await Decide("approve composed", $"{p}/clips/{c.Id}/save", new ClipSaveRequest(0, c.EndMs, null, [new ClipFragmentRequest(c.VoiceId, c.CategoryId)], null));

        // What a decision costs the next reads: the extraction and the Compositor read the character's inventory, built again when it changed.
        var afterDecision = new List<object>();
        foreach (var c in pending.Skip(8).Where(c => c.VoiceId == voices.Voices[0].Id).Take(2))
        {
            await Call("approve", HttpMethod.Post, $"{p}/clips/{c.Id}/save", new ClipSaveRequest(c.StartMs, c.EndMs, null, [new ClipFragmentRequest(c.VoiceId, c.CategoryId)], null));
            var w = Stopwatch.StartNew();
            engine.GetExtraction(project.Id);
            var first = w.Elapsed.TotalMilliseconds;
            w.Restart();
            engine.GetExtraction(project.Id);
            var second = w.Elapsed.TotalMilliseconds;
            w.Restart();
            engine.GetComposer(project.Id);
            afterDecision.Add(new { extractionFirstMs = first, extractionAgainMs = second, composerMs = w.Elapsed.TotalMilliseconds });
            Console.WriteLine($"after an approval: extraction {first:0} ms, again {second:0} ms, composer {w.Elapsed.TotalMilliseconds:0} ms");
        }

        // The lock: a trivial call while the Library is read in a loop (another tab, a refresh after every event).
        async Task<object> LockWait(string name, Func<CancellationToken, Task> load)
        {
            using var stop = new CancellationTokenSource();
            var loader = Task.Run(() => load(stop.Token));
            var waits = new List<double>();
            var until = DateTime.UtcNow.AddSeconds(5);
            await Task.Delay(100);
            while (DateTime.UtcNow < until)
            {
                var w = Stopwatch.StartNew();
                engine.GetSettings();
                waits.Add(w.Elapsed.TotalMilliseconds);
                await Task.Delay(20);
            }
            await stop.CancelAsync();
            try { await loader; } catch (OperationCanceledException) { }
            var sorted = waits.Order().ToList();
            Console.WriteLine($"lock wait ({name}): median {sorted[sorted.Count / 2]:0.0} ms, p95 {sorted[(int)(sorted.Count * 0.95)]:0.0} ms, max {sorted[^1]:0.0} ms");
            return new { name, medianMs = sorted[sorted.Count / 2], p95Ms = sorted[(int)(sorted.Count * 0.95)], maxMs = sorted[^1] };
        }
        var locks = new List<object>
        {
            await LockWait("idle", _ => Task.CompletedTask),
            await LockWait("Library read in a loop", async token => { while (!token.IsCancellationRequested) await Call("clips", HttpMethod.Get, $"{p}/clips"); }),
            await LockWait("extraction read in a loop", async token => { while (!token.IsCancellationRequested) await Call("extraction", HttpMethod.Get, $"{p}/extraction"); }),
        };

        File.WriteAllText(Path.Combine(evidence, "live-perf.json"), JsonSerializer.Serialize(new
        {
            project = projectName, clips = library.Clips.Count, composed = library.Composed, pending = library.Pending, reads, engineGetClipsMs = engineMs, storeMs, libraryBytes = new { real = realBytes, composed = composedBytes }, coldExtractionMs = coldMs, decisions, afterDecision, locks,
        }, new JsonSerializerOptions { WriteIndented = true }));
        await app.StopAsync();
        return 0;
    }
}
