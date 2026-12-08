using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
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
/// </list></summary>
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
            Gpu = new ModelTests.FakeGpu(scenario == "no-gpu" ? GpuStatus.NotFound : GpuStatus.Compatible),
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
        await using var app = HostApp.Build(new ClipperHostOptions
        {
            Loopback = true,
            WebRoot = webRoot,
            Engine = new EngineOptions
            {
                DataDirectory = Path.Combine(data, "app"),
                RecycleBin = new FakeRecycleBin(Path.Combine(data, "bin")),
                Models = models,
                BuiltInTemplates = builtIns,
            },
        });
        var engine = (ClipperEngine)app.Services.GetService(typeof(ClipperEngine))!;
        if (scenario != "first-start" && scenario != "no-gpu" && scenario != "templates")
        {
            engine.CompleteFirstStart(new FirstStartRequest(language, library));
            if (scenario == "projects")
            {
                engine.CreateProject("Mandalorian", "game-communication");
                engine.CreateProject("Escape from Tarkov", "squire-boy");
                engine.CreateProject("Thomas Sowell", "game-communication");
            }
        }
        if (scenario == "no-gpu") engine.CompleteFirstStart(new FirstStartRequest(language, library));
        if (scenario is "empty" or "projects" or "ready") engine.StartModels();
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
            }
        }), app.WaitForShutdownAsync());
        await app.StopAsync();
        return 0;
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
