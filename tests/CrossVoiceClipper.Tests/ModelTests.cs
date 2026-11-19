using System.Net;
using System.Security.Cryptography;
using System.Text;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.Tests;

/// <summary>Slice S1: the model catalog, the GPU rule, verified and resumable downloads, the
/// background provisioning and the LLM (D38, D44, D61–D66). Downloads come from an in-memory
/// HTTP server, so no test touches the network; the engine installer, the GPU and llama-server
/// are fakes. The real chain is executed live separately.</summary>
static class ModelTests
{
    public static void Register(TestRunner t)
    {
        t.Add("models: the embedded catalog pins every file", () =>
        {
            var catalog = ModelCatalog.LoadEmbedded();
            var files = catalog.Packages.SelectMany(p => p.Files).Concat(catalog.Llms.SelectMany(l => l.Files)).ToList();
            Assert.True(files.All(f => f.Url.StartsWith("https://", StringComparison.Ordinal)), "every URL is https");
            Assert.True(files.All(f => f.Sha256.Length == 64 && f.Sha256.All(Uri.IsHexDigit)), "every file has a SHA-256");
            Assert.True(files.All(f => f.Size > 0), "every file has a size");
            Assert.Equal(files.Count, files.Select(f => f.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count(), "store paths are unique");
            foreach (var id in new[] { ModelCatalog.PythonPackage, ModelCatalog.LlamaPackage, ModelCatalog.WheelsPackage, "audio.transcription", "audio.voices", "audio.sounds",
                         ModelCatalog.FfmpegPackage, ModelCatalog.DenoPackage, ModelCatalog.YtDlpPackage })
                Assert.True(catalog.Packages.Any(p => p.Id == id), $"package {id}");
            var wheels = catalog.Package(ModelCatalog.WheelsPackage);
            Assert.Equal(wheels.Files.Count, wheels.Lock!.Count, "one hashed lock line per wheel");
            Assert.True(wheels.Lock.All(l => l.Contains("--hash=sha256:", StringComparison.Ordinal)), "the lock is hashed");
            Assert.Equal("qwen3.5-4b-q4_k_s", catalog.RecommendedLlm.Id, "the recommended LLM (D66)");
            Assert.Equal(1, catalog.Llms.Count(l => l.Recommended), "one recommended LLM");
        });

        t.Add("models: the GPU rule is an RTX 3070 class NVIDIA card with a recent driver", () =>
        {
            const long gib8 = 8L * 1024 * 1024 * 1024;
            Assert.Equal(GpuStatus.Compatible, GpuRequirement.Evaluate("NVIDIA GeForce RTX 3070", gib8, "610.88", "8.6"), "RTX 3070");
            Assert.Equal(GpuStatus.Compatible, GpuRequirement.Evaluate("NVIDIA GeForce RTX 5090", 4 * gib8, "610.88", "12.0"), "RTX 5090");
            Assert.Equal(GpuStatus.BelowFloor, GpuRequirement.Evaluate("NVIDIA GeForce RTX 2080 Ti", gib8 + gib8 / 2, "610.88", "7.5"), "Turing");
            Assert.Equal(GpuStatus.BelowFloor, GpuRequirement.Evaluate("NVIDIA GeForce RTX 3050", 6L * 1024 * 1024 * 1024, "610.88", "8.6"), "6 GB");
            Assert.Equal(GpuStatus.DriverTooOld, GpuRequirement.Evaluate("NVIDIA GeForce RTX 3070", gib8, "560.94", "8.6"), "old driver");
            Assert.Equal(GpuStatus.NotFound, GpuRequirement.Evaluate(null, null, null, null), "no GPU");
            var parsed = NvidiaSmiProbe.Parse("NVIDIA GeForce GT 1030, 2048, 610.88, 6.1\nNVIDIA GeForce RTX 3080, 10240, 610.88, 8.6\n");
            Assert.Equal("NVIDIA GeForce RTX 3080", parsed.Name, "the capable GPU is chosen");
            Assert.Equal(10240L * 1024 * 1024, parsed.MemoryBytes, "memory from MiB");
            Assert.Equal(GpuStatus.NotFound, NvidiaSmiProbe.Parse("").Status, "empty output");
        });

        t.Add("models: a cut download resumes with Range and is verified", async () =>
        {
            using var temp = new TempDir();
            var data = Bytes(300_000, 1);
            var file = new CatalogFile("https://test/a.bin", "a/a.bin", data.Length, Sha(data));
            var server = new FakeHttp { [file.Url] = data };
            server.CutOnce(file.Url, 120_000);
            var downloader = new Downloader(new HttpClient(server), TimeSpan.FromSeconds(10));
            var target = Path.Combine(temp.Path, "a.bin");
            await Assert.FailsAsyncCore(ErrorCodes.ModelsDownloadInterrupted, () => downloader.DownloadAsync(file, target, _ => { }, CancellationToken.None));
            Assert.True(File.Exists(target + Downloader.PartSuffix) && !File.Exists(target), "the part stays after a cut");
            await downloader.DownloadAsync(file, target, _ => { }, CancellationToken.None);
            Assert.True(server.RangeRequests.Contains(file.Url), "the second request resumed with Range");
            Assert.Equal(Sha(data), Sha(File.ReadAllBytes(target)), "the file is complete");
            Assert.True(!File.Exists(target + Downloader.PartSuffix), "no part left");
        });

        t.Add("models: a wrong file is deleted, and HTTP failures are typed", async () =>
        {
            using var temp = new TempDir();
            var data = Bytes(5000, 2);
            var wrong = new CatalogFile("https://test/w.bin", "w.bin", data.Length, new string('0', 64));
            var server = new FakeHttp { [wrong.Url] = data };
            var downloader = new Downloader(new HttpClient(server), TimeSpan.FromSeconds(10));
            var target = Path.Combine(temp.Path, "w.bin");
            await Assert.FailsAsyncCore(ErrorCodes.ModelsVerificationFailed, () => downloader.DownloadAsync(wrong, target, _ => { }, CancellationToken.None));
            Assert.True(!File.Exists(target) && !File.Exists(target + Downloader.PartSuffix), "nothing kept");
            server.Status["https://test/missing"] = HttpStatusCode.NotFound;
            await Assert.FailsAsyncCore(ErrorCodes.ModelsDownloadFailed, () => downloader.DownloadAsync(
                new CatalogFile("https://test/missing", "m", 10, new string('0', 64)), target, _ => { }, CancellationToken.None));
            server.Status["https://test/busy"] = HttpStatusCode.ServiceUnavailable;
            await Assert.FailsAsyncCore(ErrorCodes.ModelsDownloadInterrupted, () => downloader.DownloadAsync(
                new CatalogFile("https://test/busy", "b", 10, new string('0', 64)), target, _ => { }, CancellationToken.None));
        });

        t.Add("models: provisioning downloads, installs, checks and cleans up", async () =>
        {
            using var fixture = new Fixture();
            var events = new List<string>();
            fixture.Engine.EventRaised += e => { lock (events) events.Add(e.Kind); };
            fixture.Engine.StartModels();
            var models = await fixture.WaitAsync(m => !m.Provisioning.Running);
            Assert.True(models.Ready, "everything is ready");
            Assert.True(models.Packages.All(p => p.State == PackageState.Ready), "every package is ready");
            Assert.Equal("python,llama,packages,check", string.Join(",", fixture.Installer.Calls), "install order");
            Assert.True(!File.Exists(fixture.StorePath("engine/downloads/python.tar.gz")), "engine archives are removed once checked");
            Assert.True(File.Exists(fixture.StorePath("audio/transcription/model.bin")), "audio models stay");
            Assert.True(models.Llms.Single(l => l.Active).State == PackageState.Ready, "the recommended LLM is downloaded");
            Assert.Equal(models.Provisioning.TotalBytes, models.Provisioning.DoneBytes, "progress is complete");
            lock (events) Assert.True(events.Contains(HostEventKinds.ModelsChanged), "change events");
            Assert.True(fixture.Engine.ReadDiagnostics().Any(d => d.Code == EventCodes.ModelsProvisioningCompleted), "completion is recorded");
        });

        t.Add("models: a lost connection waits and resumes on its own", async () =>
        {
            using var fixture = new Fixture();
            fixture.Http.CutOnce("https://test/audio/transcription/model.bin", 30_000);
            fixture.Engine.StartModels();
            var models = await fixture.WaitAsync(m => !m.Provisioning.Running);
            Assert.True(models.Ready, "ready after the retry");
            Assert.True(fixture.Http.RangeRequests.Contains("https://test/audio/transcription/model.bin"), "resumed with Range");
            Assert.True(fixture.Engine.ReadDiagnostics().Any(d => d.Code == ErrorCodes.ModelsDownloadInterrupted), "the interruption is recorded");
        });

        t.Add("models: no download without a compatible GPU, or without space", async () =>
        {
            using (var fixture = new Fixture(gpu: GpuStatus.BelowFloor))
            {
                var error = Assert.Fails(ErrorCodes.ModelsGpuUnavailable, () => fixture.Engine.StartModels());
                Assert.Equal("BelowFloor", error.Args["reason"], "the reason");
                Assert.Equal(0, fixture.Http.Requests, "nothing downloaded");
            }
            using (var fixture = new Fixture(freeSpace: 1000))
            {
                fixture.Engine.StartModels();
                var models = await fixture.WaitAsync(m => !m.Provisioning.Running);
                Assert.Equal(ErrorCodes.ModelsDiskSpaceInsufficient, models.Provisioning.ErrorCode, "the space error");
                Assert.Equal(0, fixture.Http.Requests, "nothing downloaded");
            }
        });

        t.Add("models: a file that fails its check stops provisioning until Retry", async () =>
        {
            using var fixture = new Fixture();
            var url = "https://test/audio/voices/embedding_model.ckpt";
            var good = fixture.Http[url];
            fixture.Http[url] = Bytes(good.Length, 99);
            fixture.Engine.StartModels();
            var models = await fixture.WaitAsync(m => !m.Provisioning.Running);
            Assert.Equal(ErrorCodes.ModelsVerificationFailed, models.Provisioning.ErrorCode, "the verification error");
            Assert.Equal(PackageState.Failed, models.Packages.Single(p => p.Id == "audio.voices").State, "the failed package");
            fixture.Http[url] = good;
            fixture.Engine.StartModels();
            models = await fixture.WaitAsync(m => !m.Provisioning.Running);
            Assert.True(models.Ready, "ready after Retry");
            Assert.Equal(null, models.Provisioning.ErrorCode, "the error is cleared");
        });

        t.Add("models: an unfinished download resumes when the Engine starts again", async () =>
        {
            using var fixture = new Fixture();
            fixture.Http.Delay = TimeSpan.FromMilliseconds(30);
            fixture.Engine.StartModels();
            await fixture.WaitAsync(m => m.Provisioning.DoneBytes > 0);
            await fixture.Engine.ShutdownAsync(); // Clipper closes mid-download, without a pause
            var before = fixture.Engine.GetModels();
            Assert.True(!before.Ready && before.Provisioning.DoneBytes < before.Provisioning.TotalBytes, "the first Engine stopped unfinished");
            var requests = fixture.Http.Requests;
            fixture.Http.Delay = TimeSpan.Zero;
            var second = fixture.NewEngine(resume: true);
            var models = await fixture.WaitAsync(m => !m.Provisioning.Running && m.Ready, second);
            Assert.True(models.Ready, "the second Engine finished the download");
            Assert.True(fixture.Http.Requests > requests, "the second Engine downloaded the rest");
        });

        t.Add("models: import, activate and remove LLMs (D66)", async () =>
        {
            using var fixture = new Fixture();
            fixture.Engine.StartModels();
            await fixture.WaitAsync(m => !m.Provisioning.Running);
            var source = fixture.Temp.Sub("My-Model-Q5_K_M.gguf");
            File.WriteAllBytes(source, [.. "GGUF"u8.ToArray(), .. Bytes(10_000, 7)]);
            var models = fixture.Engine.ImportLlm(source);
            var imported = models.Llms.Single(l => l.Source == LlmSource.Imported);
            Assert.Equal("My-Model-Q5_K_M", imported.Name, "the name");
            Assert.Equal("Q5_K_M", imported.Quantization, "the quantization");
            Assert.True(File.Exists(source), "the original file is untouched");
            // Same volume: a hard link, which is not counted as space the store takes.
            var store = new ModelStore(fixture.Temp.Sub("models"));
            var link = Directory.GetFiles(store.ImportedFolder(imported.Id)).Single();
            Assert.Equal(2u, ModelStore.LinkCount(link), "the import is a hard link");
            var used = store.UsedBytes();
            File.Delete(source);
            Assert.Equal(used + new FileInfo(link).Length, store.UsedBytes(), "counted once the original is gone");
            File.WriteAllBytes(source, File.ReadAllBytes(link));
            Assert.Equal(1, fixture.Engine.ImportLlm(source).Llms.Count(l => l.Source == LlmSource.Imported), "no duplicate");
            var notModel = fixture.Temp.Sub("notes.gguf");
            File.WriteAllText(notModel, "hello");
            Assert.Fails(ErrorCodes.ModelsImportInvalid, () => fixture.Engine.ImportLlm(notModel));
            Assert.Fails(ErrorCodes.ModelsImportInvalid, () => fixture.Engine.ImportLlm(fixture.Temp.Sub("missing.gguf")));
            fixture.Engine.ActivateLlm(imported.Id);
            Assert.Fails(ErrorCodes.ModelsLlmInUse, () => fixture.Engine.RemoveLlm(imported.Id));
            var recommended = fixture.Engine.GetModels().Llms.Single(l => l.Source == LlmSource.Recommended);
            models = fixture.Engine.RemoveLlm(recommended.Id);
            Assert.Equal(PackageState.Missing, models.Llms.Single(l => l.Id == recommended.Id).State, "the recommended file is removed");
            Assert.Fails(ErrorCodes.ModelsLlmNotFound, () => fixture.Engine.RemoveLlm("nope"));
            // Activating the removed recommended model downloads it again.
            fixture.Engine.ActivateLlm(recommended.Id);
            models = await fixture.WaitAsync(m => !m.Provisioning.Running);
            Assert.Equal(PackageState.Ready, models.Llms.Single(l => l.Id == recommended.Id).State, "downloaded again");
            Assert.True(models.Llms.Single(l => l.Id == recommended.Id).Active && models.Ready, "active and ready");
            Assert.True(models.Storage.InstalledBytes > models.Packages.Where(p => p.Group == ModelGroups.Audio).Sum(p => p.DownloadBytes),
                "the installed size covers the engine, the audio models and the LLM");
        });

        t.Add("models: «Liberar memoria» cancels a load in progress", async () =>
        {
            using var fixture = new Fixture();
            fixture.Engine.StartModels();
            await fixture.WaitAsync(m => !m.Provisioning.Running);
            fixture.Launcher.Delay = TimeSpan.FromSeconds(30);
            var load = fixture.Engine.LoadLlmAsync();
            await fixture.WaitAsync(m => m.Runtime.State == LlmRuntimeState.Loading);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var models = await fixture.Engine.ReleaseLlmAsync();
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), "the load stops at once");
            Assert.Equal(LlmRuntimeState.NotLoaded, models.Runtime.State, "not loaded");
            Assert.Equal(LlmRuntimeState.NotLoaded, (await load).Runtime.State, "the cancelled load reports not loaded");
            Assert.True(fixture.Launcher.Cancelled, "the launcher saw the cancellation");
        });

        t.Add("models: a connection that goes silent counts as lost and resumes", async () =>
        {
            using var fixture = new Fixture();
            fixture.Http.StallOnce("https://test/audio/transcription/model.bin", 40_000);
            fixture.Engine.StartModels();
            var models = await fixture.WaitAsync(m => !m.Provisioning.Running);
            Assert.True(models.Ready, "ready after the stall");
            Assert.True(fixture.Engine.ReadDiagnostics().Any(d => d.Code == ErrorCodes.ModelsDownloadInterrupted
                && (d.Detail ?? "").Contains("no data", StringComparison.Ordinal)), "the stall is recorded as a lost connection");
        });

        t.Add("models: resuming on start with no compatible GPU never stops the Engine", async () =>
        {
            using var fixture = new Fixture();
            fixture.Http.Delay = TimeSpan.FromMilliseconds(30);
            fixture.Engine.StartModels();
            await fixture.WaitAsync(m => m.Provisioning.DoneBytes > 0);
            await fixture.Engine.ShutdownAsync();
            var second = fixture.NewEngine(resume: true, gpu: GpuStatus.NotFound); // must not throw
            var models = await fixture.WaitAsync(m => m.Provisioning.ErrorCode is not null, second);
            Assert.Equal(ErrorCodes.ModelsGpuUnavailable, models.Provisioning.ErrorCode, "the refusal is shown, not thrown");
        });

        t.Add("models: a paused download stays paused across a restart", async () =>
        {
            using var fixture = new Fixture();
            fixture.Http.Delay = TimeSpan.FromMilliseconds(30);
            fixture.Engine.StartModels();
            await fixture.WaitAsync(m => m.Provisioning.DoneBytes > 0);
            fixture.Engine.PauseModels();
            await fixture.WaitAsync(m => !m.Provisioning.Running);
            await fixture.Engine.ShutdownAsync();
            var requests = fixture.Http.Requests;
            var second = fixture.NewEngine(resume: true);
            await Task.Delay(300);
            Assert.True(!second.GetModels().Provisioning.Running && fixture.Http.Requests == requests, "nothing resumed after a pause");
            second.StartModels();
            var models = await fixture.WaitAsync(m => !m.Provisioning.Running && m.Ready, second);
            Assert.True(models.Ready, "an explicit start resumes it");
        });

        t.Add("models: a new Python means installing the packages again", async () =>
        {
            using var fixture = new Fixture();
            fixture.Engine.StartModels();
            await fixture.WaitAsync(m => !m.Provisioning.Running);
            await fixture.Engine.ShutdownAsync();
            fixture.Installer.Calls.Clear();
            var second = fixture.NewEngine(resume: false, changePython: true);
            var models = second.GetModels();
            Assert.Equal(PackageState.Missing, models.Packages.Single(p => p.Id == ModelCatalog.PythonPackage).State, "Python is new");
            Assert.Equal(PackageState.Missing, models.Packages.Single(p => p.Id == ModelCatalog.WheelsPackage).State, "the packages follow Python");
            second.StartModels();
            models = await fixture.WaitAsync(m => !m.Provisioning.Running, second);
            Assert.True(models.Ready, "ready again");
            Assert.True(fixture.Installer.Calls.Contains("packages"), "pip ran again");
        });

        t.Add("models: «Cargar ahora» and «Liberar memoria» (D66)", async () =>
        {
            using var fixture = new Fixture();
            await Assert.FailsAsyncCore(ErrorCodes.ModelsNotReady, () => fixture.Engine.LoadLlmAsync());
            fixture.Engine.StartModels();
            await fixture.WaitAsync(m => !m.Provisioning.Running);
            var models = await fixture.Engine.LoadLlmAsync();
            Assert.Equal(LlmRuntimeState.Loaded, models.Runtime.State, "loaded");
            Assert.Equal(fixture.StorePath("llm/qwen/qwen.gguf"), fixture.Launcher.LastModel, "the active model file");
            models = await fixture.Engine.ReleaseLlmAsync();
            Assert.Equal(LlmRuntimeState.NotLoaded, models.Runtime.State, "released");
            Assert.True(fixture.Launcher.Disposed == 1, "the server was stopped");
            fixture.Launcher.Fail = true;
            await Assert.FailsAsyncCore(ErrorCodes.ModelsLlmLoadFailed, () => fixture.Engine.LoadLlmAsync());
            Assert.Equal(LlmRuntimeState.Failed, fixture.Engine.GetModels().Runtime.State, "the failure is shown");
        });

        t.Add("models: the API serves the models and refuses a download without a GPU", async () =>
        {
            using var temp = new TempDir();
            var pipe = "CrossVoiceClipper.Tests." + Guid.NewGuid().ToString("N");
            var app = HostApp.Build(new ClipperHostOptions
            {
                PipeName = pipe,
                Engine = new EngineOptions
                {
                    DataDirectory = temp.Sub("data"),
                    Models = new ModelsOptions { ResumeOnStart = false, Gpu = new FakeGpu(GpuStatus.NotFound) },
                },
            });
            await app.StartAsync();
            try
            {
                using var client = new CrossVoiceClipper.Engine.Client.HostClient(pipe);
                var models = await client.ModelsAsync();
                Assert.Equal(GpuStatus.NotFound, models.Gpu.Status, "the GPU status");
                Assert.True(models.Llms.Any(l => l.Source == LlmSource.Recommended && l.Active), "the recommended LLM is active by default");
                await Assert.FailsAsync(ErrorCodes.ModelsGpuUnavailable, () => client.StartModelsAsync());
            }
            finally
            {
                await app.StopAsync();
                await app.DisposeAsync();
            }
        });
    }

    static byte[] Bytes(int length, int seed)
    {
        var data = new byte[length];
        new Random(seed).NextBytes(data);
        return data;
    }

    static string Sha(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));

    /// <summary>A tiny catalog served by <see cref="FakeHttp"/>, with fake installer, GPU and
    /// llama-server.</summary>
    sealed class Fixture : IDisposable
    {
        public readonly TempDir Temp = new();
        public readonly FakeHttp Http = new();
        public readonly FakeInstaller Installer = new();
        public readonly FakeLauncher Launcher = new();
        readonly ModelCatalog _catalog;
        readonly GpuStatus _gpu;
        readonly long? _free;
        readonly List<ClipperEngine> _engines = [];

        public Fixture(GpuStatus gpu = GpuStatus.Compatible, long? freeSpace = null)
        {
            _gpu = gpu;
            _free = freeSpace;
            CatalogPackage Package(string id, string group, params (string Path, int Size)[] files) =>
                new(id, group, files.Select(f => MakeFile(f.Path, f.Size)).ToList(), files.Sum(f => f.Size), id == ModelCatalog.WheelsPackage ? ["x==1 --hash=sha256:00"] : null);
            _catalog = new ModelCatalog(1, "test",
            [
                Package(ModelCatalog.PythonPackage, ModelGroups.Engine, ("engine/downloads/python.tar.gz", 4000)),
                Package(ModelCatalog.LlamaPackage, ModelGroups.Engine, ("engine/downloads/llama-server.zip", 3000)),
                Package(ModelCatalog.WheelsPackage, ModelGroups.Engine, ("engine/downloads/wheels/a.whl", 5000), ("engine/downloads/wheels/b.whl", 2000)),
                Package("audio.transcription", ModelGroups.Audio, ("audio/transcription/model.bin", 120_000), ("audio/transcription/config.json", 300)),
                Package("audio.voices", ModelGroups.Audio, ("audio/voices/embedding_model.ckpt", 20_000)),
            ],
            [new CatalogLlm("qwen3.5-4b-q4_k_s", "Qwen 3.5 4B", "Q4_K_S", 3_500_000_000, 4096, true, [MakeFile("llm/qwen/qwen.gguf", 50_000)])]);
            NewEngine(resume: false);
        }

        CatalogFile MakeFile(string path, int size)
        {
            var data = Bytes(size, path.GetHashCode());
            var url = "https://test/" + path;
            Http[url] = data;
            return new CatalogFile(url, path, size, Sha(data));
        }

        public ClipperEngine Engine => _engines[^1];

        public ClipperEngine NewEngine(bool resume, GpuStatus? gpu = null, bool changePython = false)
        {
            var catalog = _catalog;
            if (changePython)
            {
                var python = _catalog.Package(ModelCatalog.PythonPackage);
                var file = MakeFile("engine/downloads/python-new.tar.gz", 4100);
                catalog = _catalog with
                {
                    Packages = [.. _catalog.Packages.Select(p => p.Id == python.Id ? python with { Files = [file], DownloadBytes = file.Size } : p)],
                };
            }
            var engine = new ClipperEngine(new EngineOptions
            {
                DataDirectory = Temp.Sub("data"),
                Models = new ModelsOptions
                {
                    StoreFolder = Temp.Sub("models"),
                    ResumeOnStart = resume,
                    RetryDelay = TimeSpan.FromMilliseconds(50),
                    Catalog = catalog,
                    Http = Http,
                    Gpu = new FakeGpu(gpu ?? _gpu),
                    ReadTimeout = TimeSpan.FromMilliseconds(300),
                    Installer = Installer,
                    LlmLauncher = Launcher,
                    FreeSpace = _free is null ? null : () => _free,
                },
            });
            _engines.Add(engine);
            return engine;
        }

        public string StorePath(string relative) => Path.Combine(Temp.Sub("models"), relative.Replace('/', Path.DirectorySeparatorChar));

        public async Task<ModelsDto> WaitAsync(Func<ModelsDto, bool> condition, ClipperEngine? engine = null)
        {
            engine ??= Engine;
            var deadline = DateTime.UtcNow.AddSeconds(30);
            while (true)
            {
                var models = engine.GetModels();
                if (condition(models)) return models;
                if (DateTime.UtcNow > deadline) throw new TimeoutException("models did not reach the expected state");
                await Task.Delay(20);
            }
        }

        public void Dispose()
        {
            foreach (var engine in _engines) engine.ShutdownAsync().Wait(TimeSpan.FromSeconds(10));
            Temp.Dispose();
        }
    }

    sealed class FakeGpu(GpuStatus status) : IGpuProbe
    {
        public GpuDto Probe() => new(status == GpuStatus.NotFound ? null : "NVIDIA GeForce RTX 5090", 34_000_000_000, "610.88", "12.0", status);
    }

    sealed class FakeInstaller : IEngineInstaller
    {
        public readonly List<string> Calls = [];

        public void InstallPython(ModelStore store, string archive)
        {
            lock (Calls) Calls.Add("python");
            Directory.CreateDirectory(store.PythonFolder);
            File.WriteAllText(store.PythonExe, "fake");
        }

        public void InstallLlama(ModelStore store, string archive)
        {
            lock (Calls) Calls.Add("llama");
            Directory.CreateDirectory(store.LlamaFolder);
            File.WriteAllText(store.LlamaServerExe, "fake");
        }

        public void InstallPackages(ModelStore store, CatalogPackage wheels, string wheelFolder, string logPath, CancellationToken cancellation)
        {
            lock (Calls) Calls.Add("packages");
        }

        public void InstallTool(ModelStore store, CatalogPackage package, string download)
        {
            lock (Calls) Calls.Add(package.Id);
            var exes = package.Id switch
            {
                ModelCatalog.FfmpegPackage => new[] { store.FfmpegExe, store.FfprobeExe },
                ModelCatalog.DenoPackage => [store.DenoExe],
                _ => [store.YtDlpExe],
            };
            foreach (var exe in exes)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(exe)!);
                File.WriteAllText(exe, "fake");
            }
        }

        public Task<string> CheckAsync(ModelStore store, string logPath, CancellationToken cancellation)
        {
            lock (Calls) Calls.Add("check");
            return Task.FromResult("{\"device\":\"fake\"}");
        }
    }

    sealed class FakeLauncher : ILlmServerLauncher
    {
        public string? LastModel;
        public int Disposed;
        public bool Fail;
        public bool Cancelled;
        public TimeSpan Delay = TimeSpan.Zero;

        public async Task<ILlmServer> StartAsync(string serverExe, string modelPath, int contextSize, string logPath, CancellationToken cancellation)
        {
            if (Fail) throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, "out of memory", ClipperException.Arg("reason", "memory"));
            LastModel = modelPath;
            try { await Task.Delay(Delay, cancellation); }
            catch (OperationCanceledException) { Cancelled = true; throw; }
            return new Server(this);
        }

        sealed class Server(FakeLauncher owner) : ILlmServer
        {
            public int ProcessId => Environment.ProcessId;
            public Uri BaseAddress => new("http://127.0.0.1:1/");
            public string ApiKey => "key";
            public bool HasExited => false;

            public ValueTask DisposeAsync()
            {
                Interlocked.Increment(ref owner.Disposed);
                return ValueTask.CompletedTask;
            }
        }
    }

    /// <summary>An in-memory HTTP server with Range support, status overrides and one-off cuts.</summary>
    sealed class FakeHttp : HttpMessageHandler
    {
        readonly Dictionary<string, byte[]> _files = [];
        readonly Dictionary<string, long> _cuts = [];
        public readonly Dictionary<string, HttpStatusCode> Status = [];
        public readonly HashSet<string> RangeRequests = [];
        public int Requests;
        public TimeSpan Delay = TimeSpan.Zero;

        public byte[] this[string url]
        {
            get { lock (_files) return _files[url]; }
            set { lock (_files) _files[url] = value; }
        }

        public void CutOnce(string url, long afterBytes)
        {
            lock (_files) _cuts[url] = afterBytes;
        }

        readonly Dictionary<string, long> _stalls = [];

        /// <summary>The connection stops sending after a number of bytes, without closing.</summary>
        public void StallOnce(string url, long afterBytes)
        {
            lock (_files) _stalls[url] = afterBytes;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Requests);
            var url = request.RequestUri!.ToString();
            if (Delay > TimeSpan.Zero) await Task.Delay(Delay, cancellationToken);
            if (Status.TryGetValue(url, out var status)) return new HttpResponseMessage(status);
            byte[] data;
            long? cut, stall;
            lock (_files)
            {
                if (!_files.TryGetValue(url, out data!)) return new HttpResponseMessage(HttpStatusCode.NotFound);
                cut = _cuts.Remove(url, out var c) ? c : null;
                stall = _stalls.Remove(url, out var st) ? st : null;
            }
            var from = request.Headers.Range?.Ranges.First().From ?? 0;
            if (from > 0) lock (RangeRequests) RangeRequests.Add(url);
            var body = new CuttingStream(data[(int)from..], cut is null ? null : cut - from, stall is null ? null : stall - from);
            var response = new HttpResponseMessage(from > 0 ? HttpStatusCode.PartialContent : HttpStatusCode.OK) { Content = new StreamContent(body) };
            response.Content.Headers.ContentLength = data.Length - from;
            return response;
        }
    }

    /// <summary>Fails with an IOException after a number of bytes, like a dropped connection.</summary>
    sealed class CuttingStream(byte[] data, long? cutAfter, long? stallAfter = null) : Stream
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (stallAfter is { } stall && _position >= stall) await Task.Delay(Timeout.Infinite, cancellationToken);
            var limit = stallAfter is { } s ? (int)Math.Min(buffer.Length, Math.Max(1, s - _position)) : buffer.Length;
            var chunk = new byte[limit];
            var n = Read(chunk, 0, limit);
            chunk.AsSpan(0, n).CopyTo(buffer.Span);
            return n;
        }

        long _position;
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => data.Length;
        public override long Position { get => _position; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (cutAfter is { } cut && _position >= cut) throw new IOException("connection reset (test)");
            var limit = cutAfter is { } c ? (int)Math.Min(count, c - _position) : count;
            var n = (int)Math.Min(limit, data.Length - _position);
            if (n <= 0) return 0;
            Array.Copy(data, _position, buffer, offset, n);
            _position += n;
            return n;
        }
    }
}
