using System.Net;
using System.Security.Cryptography;
using System.Text;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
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
            Assert.Equal("qwen4-35b-a3b-ud-iq2_m", catalog.RecommendedLlm.Id, "the recommended LLM (D66; Qwen4 since M1, D244)");
            Assert.Equal(1, catalog.Llms.Count(l => l.Recommended), "one recommended LLM");
            // M1 (D244): Qwen4 in its two parts, the first given to llama.cpp, the second beside it; the 4B stays as an option.
            var qwen4 = catalog.RecommendedLlm;
            Assert.True(qwen4.Files.Count == 2 && qwen4.Files[0].Path.EndsWith("-00001-of-00002.gguf", StringComparison.Ordinal)
                && Path.GetDirectoryName(qwen4.Files[0].Path) == Path.GetDirectoryName(qwen4.Files[1].Path), "two parts in one folder, the first first");
            Assert.True(catalog.Llms.Any(l => l.Id == "qwen3.5-4b-q4_k_s" && !l.Recommended), "the 4B, not recommended");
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
            // S11.1 (D174): below the floor is usable with a warning; only what the engine cannot run is refused.
            Assert.Equal(GpuStatus.Unsupported, GpuRequirement.Evaluate("NVIDIA GeForce GTX 1080", gib8, "610.88", "6.1"), "Pascal: no float16 for the transcription");
            Assert.Equal(GpuStatus.BelowFloor, GpuRequirement.Evaluate("NVIDIA GeForce GTX 1660", 6L * 1024 * 1024 * 1024, "610.88", "7.5"), "Turing, 6 GB");
            Assert.Equal(GpuStatus.Unsupported, GpuRequirement.Evaluate("NVIDIA GeForce GTX 980", 4L * 1024 * 1024 * 1024, "610.88", "5.2"), "Maxwell");
            Assert.Equal(GpuStatus.Unsupported, GpuRequirement.Evaluate("NVIDIA GeForce RTX 2070", gib8, "610.88", null), "no capability");
            Assert.Equal(GpuStatus.DriverTooOld, GpuRequirement.Evaluate("NVIDIA GeForce RTX 2070", gib8, "560.94", "7.5"), "below the floor, old driver");
            Assert.True(GpuRequirement.IsUsable(GpuStatus.Compatible) && GpuRequirement.IsUsable(GpuStatus.BelowFloor), "usable");
            Assert.True(!(GpuRequirement.IsUsable(GpuStatus.Unsupported) || GpuRequirement.IsUsable(GpuStatus.DriverTooOld)
                || GpuRequirement.IsUsable(GpuStatus.NotFound)), "not usable");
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

        t.Add("models: no download without a usable GPU, or without space; below the floor downloads (S11.1)", async () =>
        {
            using (var fixture = new Fixture(gpu: GpuStatus.Unsupported))
            {
                var error = Assert.Fails(ErrorCodes.ModelsGpuUnavailable, () => fixture.Engine.StartModels());
                Assert.Equal("Unsupported", error.Args["reason"], "the reason");
                Assert.Equal(0, fixture.Http.Requests, "nothing downloaded");
            }
            using (var fixture = new Fixture(gpu: GpuStatus.BelowFloor))
            {
                fixture.Engine.StartModels();
                var models = await fixture.WaitAsync(m => !m.Provisioning.Running);
                Assert.True(models.Ready, "a card below the floor downloads and installs (D174)");
                Assert.Equal(GpuStatus.BelowFloor, models.Gpu.Status, "and keeps its status for the warning");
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
            var recommended = fixture.Engine.GetModels().Llms.Single(l => l.Recommended);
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

        t.Add("models: a model split into several files is imported whole, from any of its parts", async () =>
        {
            using var fixture = new Fixture();
            fixture.Engine.StartModels();
            await fixture.WaitAsync(m => !m.Provisioning.Running);
            var recommended = fixture.Engine.GetModels().Llms.Single(l => l.Recommended);
            var folder = fixture.Temp.Sub("downloads");
            Directory.CreateDirectory(folder);
            string[] names = ["Big-UD-IQ2_M-00001-of-00003.gguf", "Big-UD-IQ2_M-00002-of-00003.gguf", "Big-UD-IQ2_M-00003-of-00003.gguf"];
            var contents = names.Select((_, i) => (byte[])[.. "GGUF"u8.ToArray(), .. Bytes(5_000 + i * 1_000, i + 3)]).ToArray();
            for (var i = 0; i < names.Length; i++) File.WriteAllBytes(Path.Combine(folder, names[i]), contents[i]);

            // Chosen by its second part: every part comes in, each with its own name.
            var imported = fixture.Engine.ImportLlm(Path.Combine(folder, names[1])).Llms.Single(l => l.Source == LlmSource.Imported);
            Assert.Equal("Big-UD-IQ2_M", imported.Name, "the name without the part suffix");
            Assert.Equal("IQ2_M", imported.Quantization, "the quantization");
            Assert.Equal((long)contents.Sum(c => c.Length), imported.SizeBytes, "the size of every part");
            Assert.Equal(PackageState.Ready, imported.State, "ready");
            var whole = Convert.ToHexStringLower(SHA256.HashData(contents.SelectMany(c => c).ToArray()));
            Assert.Equal("imported-" + whole[..12], imported.Id, "the identity hashes the parts in order");
            var store = new ModelStore(fixture.Temp.Sub("models"));
            var stored = store.ImportedFolder(imported.Id);
            Assert.Equal(string.Join("|", names), string.Join("|", Directory.GetFiles(stored).Select(Path.GetFileName).Order()), "every part in the store");
            Assert.True(names.All(n => ModelStore.LinkCount(Path.Combine(stored, n)) == 2), "each part is a hard link");
            Assert.Equal(1, fixture.Engine.ImportLlm(Path.Combine(folder, names[0])).Llms.Count(l => l.Source == LlmSource.Imported), "no duplicate from another part");

            // llama.cpp is given the first part and finds the others next to it.
            fixture.Engine.ActivateLlm(imported.Id);
            await fixture.Engine.LoadLlmAsync();
            Assert.Equal(Path.Combine(stored, names[0]), fixture.Launcher.LastModel, "the first part is loaded");
            await fixture.Engine.ReleaseLlmAsync();
            fixture.Engine.ActivateLlm(recommended.Id);

            // A store that lacks a part (a split model imported before its parts came together)
            // cannot be used; importing it again brings the part back, and it can be removed.
            File.Delete(Path.Combine(stored, names[2]));
            Assert.Equal(PackageState.Missing, fixture.Engine.GetModels().Llms.Single(l => l.Id == imported.Id).State, "a part is missing");
            Assert.Fails(ErrorCodes.ModelsNotReady, () => fixture.Engine.ActivateLlm(imported.Id));
            Assert.Equal(PackageState.Ready, fixture.Engine.ImportLlm(Path.Combine(folder, names[2])).Llms.Single(l => l.Id == imported.Id).State, "repaired");
            File.Delete(Path.Combine(stored, names[0]));
            fixture.Engine.RemoveLlm(imported.Id);
            Assert.True(!Directory.Exists(stored), "removed while incomplete");
            Assert.True(names.All(n => File.Exists(Path.Combine(folder, n))), "the original files are untouched");

            // A missing part refuses the import and registers nothing; so does a part that is not a GGUF file.
            var half = fixture.Temp.Sub("half");
            Directory.CreateDirectory(half);
            File.WriteAllBytes(Path.Combine(half, "Half-Q4_K_M-00001-of-00002.gguf"), [.. "GGUF"u8.ToArray(), .. Bytes(3_000, 9)]);
            var error = Assert.Fails(ErrorCodes.ModelsImportPartMissing, () => fixture.Engine.ImportLlm(Path.Combine(half, "Half-Q4_K_M-00001-of-00002.gguf")));
            Assert.Equal("Half-Q4_K_M-00002-of-00002.gguf", error.Args["file"], "the missing part is named");
            Assert.Equal("2", error.Args["count"], "the number of parts");
            File.WriteAllText(Path.Combine(half, "Half-Q4_K_M-00002-of-00002.gguf"), "hello");
            Assert.Fails(ErrorCodes.ModelsImportInvalid, () => fixture.Engine.ImportLlm(Path.Combine(half, "Half-Q4_K_M-00001-of-00002.gguf")));
            Assert.Equal(0, fixture.Engine.GetModels().Llms.Count(l => l.Source == LlmSource.Imported), "nothing registered");

            // A model in one file keeps the identity of that file, as imported before.
            var single = fixture.Temp.Sub("Single-Q8_0-00001-of-00001.gguf");
            File.WriteAllBytes(single, [.. "GGUF"u8.ToArray(), .. Bytes(4_000, 11)]);
            var one = fixture.Engine.ImportLlm(single).Llms.Single(l => l.Source == LlmSource.Imported);
            Assert.Equal("imported-" + Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(single)))[..12], one.Id, "the identity of one file");
            Assert.Equal("Single-Q8_0-00001-of-00001", one.Name, "a single part keeps its whole name");
        });

        t.Add("models: the part names of a split model, as llama.cpp derives them", () =>
        {
            Assert.Equal("M-00001-of-00003.gguf|M-00002-of-00003.gguf|M-00003-of-00003.gguf", string.Join("|", GgufParts.Names("M-00002-OF-00003.GGUF")), "any part, any case");
            Assert.Equal("M-00004-of-00003.gguf", string.Join("|", GgufParts.Names("M-00004-of-00003.gguf")), "a number past the count is one file");
            Assert.Equal("M-00001-of-00001.gguf", string.Join("|", GgufParts.Names("M-00001-of-00001.gguf")), "one part of one");
            Assert.Equal("M-1-of-2.gguf", string.Join("|", GgufParts.Names("M-1-of-2.gguf")), "five digits only");
            Assert.Equal("Big Model", GgufParts.ModelName("Big Model-00001-of-00002.gguf"), "the name without the suffix");
            Assert.Equal("plain", GgufParts.ModelName("plain.gguf"), "a plain file");
            return Task.CompletedTask;
        });

        t.Add("models: a split model imported before s8.1 waits for its parts; a failed import leaves nothing", async () =>
        {
            using var fixture = new Fixture();
            fixture.Engine.StartModels();
            await fixture.WaitAsync(m => !m.Provisioning.Running);
            var folder = fixture.Temp.Sub("downloads");
            Directory.CreateDirectory(folder);
            string[] names = ["Old-Q4_K_M-00001-of-00002.gguf", "Old-Q4_K_M-00002-of-00002.gguf"];
            var contents = names.Select((_, i) => (byte[])[.. "GGUF"u8.ToArray(), .. Bytes(4_000 + i * 500, i + 21)]).ToArray();
            for (var i = 0; i < names.Length; i++) File.WriteAllBytes(Path.Combine(folder, names[i]), contents[i]);

            // What s8 registered when the second part was chosen: that file alone, under its own hash and name.
            var store = new ModelStore(fixture.Temp.Sub("models"));
            var oldId = "imported-" + Convert.ToHexStringLower(SHA256.HashData(contents[1]))[..12];
            Directory.CreateDirectory(store.ImportedFolder(oldId));
            File.Copy(Path.Combine(folder, names[1]), Path.Combine(store.ImportedFolder(oldId), names[1]));
            new AppStore(fixture.Temp.Sub("data")).AddImportedLlm(new ImportedLlm(oldId, "Old-Q4_K_M-00002-of-00002", names[1], contents[1].Length, oldId, DateTimeOffset.UtcNow));
            Assert.Equal(PackageState.Missing, fixture.Engine.GetModels().Llms.Single(l => l.Id == oldId).State, "the old entry lacks a part");
            Assert.Fails(ErrorCodes.ModelsNotReady, () => fixture.Engine.ActivateLlm(oldId));
            // With every part next to it, llama.cpp is given the first part, not the one recorded.
            File.Copy(Path.Combine(folder, names[0]), Path.Combine(store.ImportedFolder(oldId), names[0]));
            fixture.Engine.ActivateLlm(oldId);
            await fixture.Engine.LoadLlmAsync();
            Assert.Equal(Path.Combine(store.ImportedFolder(oldId), names[0]), fixture.Launcher.LastModel, "the first part is loaded");
            await fixture.Engine.ReleaseLlmAsync();
            fixture.Engine.ActivateLlm(fixture.Engine.GetModels().Llms.Single(l => l.Recommended).Id);
            fixture.Engine.RemoveLlm(oldId);
            Assert.True(!Directory.Exists(store.ImportedFolder(oldId)), "the old entry is removed");

            // A failure while the parts go into the store (here the second part's name is taken by a folder)
            // leaves no files behind and registers nothing.
            var newId = "imported-" + Convert.ToHexStringLower(SHA256.HashData(contents.SelectMany(c => c).ToArray()))[..12];
            Directory.CreateDirectory(Path.Combine(store.ImportedFolder(newId), names[1]));
            Assert.Fails(ErrorCodes.ModelsImportFailed, () => fixture.Engine.ImportLlm(Path.Combine(folder, names[0])));
            Assert.True(!Directory.Exists(store.ImportedFolder(newId)), "nothing left in the store");
            Assert.Equal(0, fixture.Engine.GetModels().Llms.Count(l => l.Source == LlmSource.Imported), "nothing registered");
            Assert.Equal(PackageState.Ready, fixture.Engine.ImportLlm(Path.Combine(folder, names[0])).Llms.Single(l => l.Id == newId).State, "the next import works");
        });

        t.Add("models: a language model that does not load is remembered through the real classifier, and cleared (s8.1)", async () =>
        {
            using var fixture = new Fixture();
            fixture.Engine.StartModels();
            await fixture.WaitAsync(m => !m.Provisioning.Running);
            fixture.Engine.CompleteFirstStart(new FirstStartRequest(Languages.English, fixture.Temp.Sub("library")));
            var project = fixture.Engine.CreateProject("Mandalorian", "game-communication").Id;
            var recommended = fixture.Engine.GetModels().Llms.Single(l => l.Recommended).Id;

            // «Volver a extraer toda la Biblioteca» loads the model first through llama-server's launcher.
            fixture.Launcher.Fail = true;
            var error = Assert.Fails(ErrorCodes.ModelsLlmLoadFailed, () => fixture.Engine.ReextractLibrary(project, new LibraryReextractRequest(KeepReviewed: false)));
            Assert.Equal("memory", error.Args["reason"], "the launcher's reason");
            // D232: out of memory, each smaller context is tried down to the model's own, which fails too; M1 (D244): then each again
            // with part of the model in system memory, which fails too.
            Assert.True(fixture.Launcher.Contexts.SequenceEqual([32768, 16384, 8192, 4096, 8192, 4096])
                && fixture.Launcher.Margins.Take(4).All(m => m is null) && fixture.Launcher.Margins.Skip(4).All(m => m is not null),
                "every context once whole, then once with the fit up to 8,192: " + string.Join(",", fixture.Launcher.Contexts));
            Assert.Equal("memory", fixture.Engine.LlmFailureReason, "remembered for the Extraction tab");
            Assert.Equal("memory", fixture.Engine.GetModels().Runtime.ErrorReason, "the Models page has the reason");
            // Activating a model clears it; a load that works clears it too.
            fixture.Engine.ActivateLlm(recommended);
            Assert.True(fixture.Engine.LlmFailureReason is null, "cleared by activating a model");
            Assert.Fails(ErrorCodes.ModelsLlmLoadFailed, () => fixture.Engine.ReextractLibrary(project, new LibraryReextractRequest(KeepReviewed: false)));
            // Each failed load tries every context whole, then up to 8,192 with part in system memory (M1): 6 starts each.
            Assert.Equal(12, fixture.Launcher.Starts, "the Library request tries again");
            fixture.Launcher.Fail = false;
            await fixture.Engine.LoadLlmAsync();
            Assert.True(fixture.Engine.LlmFailureReason is null && fixture.Engine.GetModels().Runtime.ErrorReason is null, "cleared by a load that works");
            await fixture.Engine.ReleaseLlmAsync();

            // A load cancelled by «Liberar memoria» refuses the request but is not remembered as a failure.
            fixture.Launcher.Delay = TimeSpan.FromSeconds(30);
            var request = Task.Run(() => fixture.Engine.ReextractLibrary(project, new LibraryReextractRequest(KeepReviewed: false)));
            await fixture.WaitAsync(m => m.Runtime.State == LlmRuntimeState.Loading);
            await fixture.Engine.ReleaseLlmAsync();
            await Assert.FailsAsyncCore(ErrorCodes.ModelsLlmLoadFailed, () => request);
            Assert.True(fixture.Engine.LlmFailureReason is null, "a cancelled load is not a failure");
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
            Assert.Equal(4, fixture.Engine.LlmTogether, "four classifications at the same time at 32,768 tokens");
            models = await fixture.Engine.ReleaseLlmAsync();
            Assert.Equal(LlmRuntimeState.NotLoaded, models.Runtime.State, "released");
            Assert.True(fixture.Launcher.Disposed == 1, "the server was stopped");
            Assert.Equal(1, fixture.Engine.LlmTogether, "the next load is asked for by one alone");
            fixture.Launcher.Fail = true;
            await Assert.FailsAsyncCore(ErrorCodes.ModelsLlmLoadFailed, () => fixture.Engine.LoadLlmAsync());
            Assert.Equal(LlmRuntimeState.Failed, fixture.Engine.GetModels().Runtime.State, "the failure is shown");
        });

        t.Add("models: the language model's context is the largest the card allows, from 32,768 down to the model's own, remembered (D232)", async () =>
        {
            using var fixture = new Fixture();
            fixture.Engine.StartModels();
            await fixture.WaitAsync(m => !m.Provisioning.Running);
            // Larger than 8,192 runs out of memory: each smaller context is tried, and the one that loads is remembered.
            fixture.Launcher.FailAbove = 8192;
            await fixture.Engine.LoadLlmAsync();
            Assert.True(fixture.Launcher.Contexts.SequenceEqual([32768, 16384, 8192]), "stepped down: " + string.Join(",", fixture.Launcher.Contexts));
            Assert.Equal(8192, fixture.Engine.LlmContextTokens, "loaded at 8,192");
            var loaded = fixture.Engine.ReadDiagnostics().Last(e => e.Code == EventCodes.ModelsLlmLoaded);
            Assert.True(loaded.Args["context"] == "8192" && loaded.Args["tried"] == "32768:memory,16384:memory", "recorded in the diagnostics: " + loaded.Args["tried"]);
            await fixture.Engine.ReleaseLlmAsync();
            fixture.Launcher.Contexts.Clear();
            await fixture.Engine.LoadLlmAsync();
            Assert.True(fixture.Launcher.Contexts.SequenceEqual([8192]), "the next load starts at the remembered one: " + string.Join(",", fixture.Launcher.Contexts));
            await fixture.Engine.ReleaseLlmAsync();

            // A context that loads but leaves the card (34 GB here) less than the inference process needs steps down too, to the model's own.
            using var small = new Fixture();
            small.Engine.StartModels();
            await small.WaitAsync(m => !m.Provisioning.Running);
            small.GpuMemory = _ => 31_000_000_000;
            await small.Engine.LoadLlmAsync();
            Assert.True(small.Launcher.Contexts.SequenceEqual([32768, 16384, 8192, 4096]) && small.Launcher.Disposed == 3,
                "each larger one stopped: " + string.Join(",", small.Launcher.Contexts));
            Assert.Equal(4096, small.Engine.LlmContextTokens, "the model's own context, so the Compositor's short prompt");
            Assert.Equal(1, small.Engine.LlmTogether, "and one classification at a time");
            Assert.Equal(LlmRuntimeState.Loaded, small.Engine.GetModels().Runtime.State, "loaded");
            Assert.True(small.Launcher.Margins.All(m => m is null) && !small.Engine.GetModels().Runtime.PartlyInSystemMemory,
                "a model that fits whole always loads whole, as before M1");
        });

        t.Add("models: llama-server's arguments and the fit rules: the whole model with -ngl 99, else llama.cpp's fit with a margin (M1, D244)", () =>
        {
            var whole = LlamaServerLauncher.Arguments("m.gguf", 8192, 5000, null, LlmExtraMemory.DefaultMib);
            Assert.True(whole.SequenceEqual(["-m", "m.gguf", "-ngl", "99", "-c", "8192", "--host", "127.0.0.1", "--port", "5000", "-np", "1", "--no-webui",
                "--cache-ram", "2048"]), "as before M1, with 2 GiB for the prompts already read (D259, D266): " + string.Join(' ', whole));
            Assert.True(LlamaServerLauncher.Arguments("m.gguf", 8192, 5000, null, 0).TakeLast(2).SequenceEqual(["--cache-ram", "0"]), "none is said too");
            var fit = LlamaServerLauncher.Arguments("m.gguf", 8192, 5000, LlmContext.ReserveBytes, LlmExtraMemory.DefaultMib);
            Assert.True(!fit.Contains("-ngl") && fit.Take(6).SequenceEqual(["-m", "m.gguf", "--fit", "on", "--fit-target", "4608"]),
                "no -ngl, or llama.cpp refuses to fit; the margin in MiB: " + string.Join(' ', fit));
            var large = LlamaServerLauncher.Arguments("m.gguf", 32_768, 5000, null, LlmExtraMemory.DefaultMib);
            Assert.True(string.Join(' ', large).Contains("-c 32768 ", StringComparison.Ordinal) && string.Join(' ', large).Contains("-np 4 ", StringComparison.Ordinal) && large.Contains("--kv-unified"),
                "four classifications at the same time in one shared context: " + string.Join(' ', large));
            Assert.True(!whole.Contains("--kv-unified") && !fit.Contains("--kv-unified"), "one slot, as before, with a small context or part of the model in system memory");
            Assert.Equal("4 4 2 1 1 1", string.Join(' ', LlmContext.Together(65_536, null), LlmContext.Together(32_768, null), LlmContext.Together(16_384, null),
                LlmContext.Together(8192, null), LlmContext.Together(4096, null), LlmContext.Together(32_768, 1)), "how many, by the context");
            const long gib = 1L << 30;
            Assert.True(LlmContext.FitsWhole(34_000_000_000, 15_600_000_000), "Qwen4 on a 32 GB card");
            Assert.True(!LlmContext.FitsWhole(8 * gib, 15_600_000_000) && !LlmContext.FitsWhole(12 * gib, 15_600_000_000), "not on 8 or 12 GB");
            Assert.True(LlmContext.FitsWhole(8 * gib, 3_510_000_000), "the 4B on an 8 GB card");
            Assert.True(LlmContext.FitsWhole(null, 15_600_000_000) && LlmContext.FitsWhole(8 * gib, null), "unknown card or need: whole, as before");
            Assert.Equal(LlmContext.ReserveBytes, LlmContext.FitMargin(null), "no inference process: the whole reserve");
            Assert.Equal(LlmContext.ReserveBytes - gib, LlmContext.FitMargin(gib), "what the inference process holds is not counted twice");
            Assert.Equal(LlmContext.MinFitMarginBytes, LlmContext.FitMargin(4 * gib), "never under 1 GiB");
            Assert.True(LlmContext.FitContexts([32768, 16384, 8192, 4096]).SequenceEqual([8192, 4096]) && LlmContext.FitContexts([16384]).SequenceEqual([16384]),
                "with the fit, none above 8,192, or the smallest given");
            return Task.CompletedTask;
        });

        t.Add("models: the extra memory is 2 GB until another is chosen, is kept, and a loaded model keeps its own until its next load (M1, D259, D266)", async () =>
        {
            using var fixture = new Fixture();
            fixture.Engine.StartModels();
            var models = await fixture.WaitAsync(m => !m.Provisioning.Running);
            Assert.True(models.ExtraMemoryMib == 2048 && models.ExtraMemoryChoicesMib!.SequenceEqual([0, 1024, 2048, 4096, 8192]), "2 GB, among five values");
            Assert.True(models.Runtime.ExtraMemoryMib is null, "none in use without a loaded model");
            Assert.Fails(ErrorCodes.InvalidRequest, () => fixture.Engine.SetLlmExtraMemory(1000));
            Assert.Fails(ErrorCodes.InvalidRequest, () => fixture.Engine.SetLlmExtraMemory(-1));
            models = await fixture.Engine.LoadLlmAsync();
            Assert.Equal(2048, models.Runtime.ExtraMemoryMib, "loaded with 2 GB");
            models = fixture.Engine.SetLlmExtraMemory(4096);
            Assert.True(models.ExtraMemoryMib == 4096 && models.Runtime is { State: LlmRuntimeState.Loaded, ExtraMemoryMib: 2048 } && fixture.Launcher.Disposed == 0,
                "chosen, and the loaded model goes on with its own");
            await fixture.Engine.ReleaseLlmAsync();
            models = await fixture.Engine.LoadLlmAsync();
            Assert.Equal(4096, models.Runtime.ExtraMemoryMib, "the next load uses it");
            Assert.Equal("4096", fixture.Engine.ReadDiagnostics().First(e => e.Code == EventCodes.ModelsLlmLoaded).Args["extra_memory"], "recorded in the diagnostics");
            Assert.Equal(0, fixture.Engine.SetLlmExtraMemory(0).ExtraMemoryMib, "none is a value of its own");
            await fixture.Engine.ReleaseLlmAsync();
            await fixture.Engine.ShutdownAsync();
            Assert.Equal(0, fixture.NewEngine(resume: false).GetModels().ExtraMemoryMib, "kept for the next start");
        });

        t.Add("models: Qwen4 is slower on an 8 GB card, the system memory is given, and a PC that had the 4B keeps it (M1, D244–D246)", () =>
        {
            // A fresh install on a floor PC: the recommended Qwen4 is active, slower on this card; the 4B is not.
            using var floor = new Fixture(cardBytes: 8L << 30, withQwen4: true) { SystemMemory = 31L << 30 };
            var models = floor.Engine.GetModels();
            var qwen4 = models.Llms.Single(l => l.Id == "qwen4-35b-a3b-ud-iq2_m");
            var small = models.Llms.Single(l => l.Id == "qwen3.5-4b-q4_k_s");
            Assert.True(qwen4.Active && qwen4.SlowerOnThisCard && !small.Active && !small.SlowerOnThisCard, "Qwen4 active and slower here, the 4B neither");
            Assert.True(qwen4.Recommended && !small.Recommended && qwen4.Source == LlmSource.Recommended && small.Source == LlmSource.Recommended,
                "both from the catalog, only Qwen4 recommended");
            Assert.Equal(31L << 30, models.SystemMemoryBytes, "the system memory read: a PC sold with 32 GB");

            // On a 32 GB card nothing is slower.
            using var large = new Fixture(withQwen4: true);
            Assert.True(large.Engine.GetModels().Llms.All(l => !l.SlowerOnThisCard), "both fit whole on 34 GB");

            // A PC updated from before M1 without a saved active model, with the 4B's file (or part of it) on disk, keeps the 4B.
            using var updated = new Fixture(withQwen4: true);
            Directory.CreateDirectory(Path.GetDirectoryName(updated.StorePath("llm/qwen/qwen.gguf"))!);
            File.WriteAllBytes(updated.StorePath("llm/qwen/qwen.gguf") + ".part", updated.Http["https://test/llm/qwen/qwen.gguf"][..10]);
            var engine = updated.NewEngine(resume: false);
            Assert.True(engine.GetModels().Llms.Single(l => l.Id == "qwen3.5-4b-q4_k_s").Active, "the 4B stays active after the update");
            return Task.CompletedTask;
        });

        t.Add("models: under 32 GB the 4B is suggested and used; after an update the recommended one is offered, downloaded while the 4B works, then used (M1, D245–D247)", async () =>
        {
            // 174 B: a fresh install with 16 GB starts with the 4B, suggested; Qwen4 is short of memory, and nothing is offered.
            using var low = new Fixture(withQwen4: true) { SystemMemory = 16L << 30 };
            var models = low.NewEngine(resume: false).GetModels();
            var qwen4 = models.Llms.Single(l => l.Id == "qwen4-35b-a3b-ud-iq2_m");
            var small = models.Llms.Single(l => l.Id == "qwen3.5-4b-q4_k_s");
            Assert.True(small.Active && small.SuggestedForThisPc && !small.SystemMemoryShort, "the 4B, suggested and active");
            Assert.True(!qwen4.Active && qwen4.SystemMemoryShort && qwen4.MinSystemMemoryBytes is not null && !models.OfferRecommended, "Qwen4 short of memory, no offer");

            // 175 A: a PC updated with the 4B, with 32 GB, gets the offer once; «Ahora no» ends it.
            using var updated = new Fixture(withQwen4: true);
            Directory.CreateDirectory(Path.GetDirectoryName(updated.StorePath("llm/qwen/qwen.gguf"))!);
            File.WriteAllBytes(updated.StorePath("llm/qwen/qwen.gguf") + ".part", updated.Http["https://test/llm/qwen/qwen.gguf"][..10]);
            var engine = updated.NewEngine(resume: false);
            engine.StartModels();
            models = await updated.WaitAsync(m => !m.Provisioning.Running && m.Ready, engine);
            Assert.True(models.OfferRecommended && models.Llms.Single(l => l.Active).Id == "qwen3.5-4b-q4_k_s", "offered, with the 4B ready and active");
            Assert.True(!engine.DismissRecommendedOffer().OfferRecommended, "«Ahora no»");

            // «Descargar y usar»: the 4B stays active while Qwen4 downloads, and Qwen4 is active once it is there.
            using var second = new Fixture(withQwen4: true);
            Directory.CreateDirectory(Path.GetDirectoryName(second.StorePath("llm/qwen/qwen.gguf"))!);
            File.WriteAllBytes(second.StorePath("llm/qwen/qwen.gguf") + ".part", second.Http["https://test/llm/qwen/qwen.gguf"][..10]);
            engine = second.NewEngine(resume: false);
            engine.StartModels();
            await second.WaitAsync(m => !m.Provisioning.Running && m.Ready, engine);
            models = engine.DownloadAndUseLlm("qwen4-35b-a3b-ud-iq2_m");
            Assert.True(models.Llms.Single(l => l.Active).Id == "qwen3.5-4b-q4_k_s" && models.Llms.Single(l => l.Id == "qwen4-35b-a3b-ud-iq2_m").ActivatesWhenReady
                && !models.OfferRecommended, "the 4B still active, Qwen4 waiting for its download, the offer answered");
            models = await second.WaitAsync(m => !m.Provisioning.Running && m.Llms.Single(l => l.Id == "qwen4-35b-a3b-ud-iq2_m").Active, engine);
            var used = models.Llms.Single(l => l.Id == "qwen4-35b-a3b-ud-iq2_m");
            Assert.True(used.State == PackageState.Ready && !used.ActivatesWhenReady && models.Ready && !models.OfferRecommended, "Qwen4 downloaded and active");
        });

        t.Add("models: a model that does not fit whole on the card loads with part in system memory, and says so (M1, D244)", async () =>
        {
            using var fixture = new Fixture(cardBytes: 8L << 30, llmGpuBytes: 15_600_000_000);
            fixture.Engine.StartModels();
            await fixture.WaitAsync(m => !m.Provisioning.Running);
            var models = await fixture.Engine.LoadLlmAsync();
            Assert.True(fixture.Launcher.Contexts[0] == 8192 && fixture.Engine.LlmContextTokens == 8192, "the fit starts at 8,192: " + string.Join(",", fixture.Launcher.Contexts));
            Assert.True(fixture.Launcher.Margins.Count > 0 && fixture.Launcher.Margins.All(m => m == LlmContext.ReserveBytes),
                "every start with the reserve as fit margin: " + string.Join(",", fixture.Launcher.Margins));
            Assert.True(models.Runtime.State == LlmRuntimeState.Loaded && models.Runtime.PartlyInSystemMemory, "loaded, partly in system memory");
            var loaded = fixture.Engine.ReadDiagnostics().Last(e => e.Code == EventCodes.ModelsLlmLoaded);
            Assert.Equal(LlmContext.ReserveBytes.ToString(System.Globalization.CultureInfo.InvariantCulture), loaded.Args["fit_margin"], "the margin in the diagnostics");
            models = await fixture.Engine.ReleaseLlmAsync();
            Assert.True(!models.Runtime.PartlyInSystemMemory, "released: nothing loaded");

            // A model the estimate puts whole on the card, but which runs out of memory at every context, loads again with the fit.
            using var surprise = new Fixture();
            surprise.Engine.StartModels();
            await surprise.WaitAsync(m => !m.Provisioning.Running);
            surprise.Launcher.WholeFails = true;
            models = await surprise.Engine.LoadLlmAsync();
            Assert.True(surprise.Launcher.Margins.Take(4).All(m => m is null) && surprise.Launcher.Margins[4] is not null,
                "four whole attempts, then the fit: " + string.Join(",", surprise.Launcher.Margins));
            Assert.True(models.Runtime.PartlyInSystemMemory && surprise.Engine.LlmContextTokens == 8192, "loaded with the fit at 8,192, the largest it tries");
            var tried = surprise.Engine.ReadDiagnostics().Last(e => e.Code == EventCodes.ModelsLlmLoaded).Args["tried"];
            Assert.Equal("32768:memory,16384:memory,8192:memory,4096:memory,fit", tried, "recorded");
        });

        t.Add("models: the API serves the models and refuses a download without a GPU", async () =>
        {
            using var temp = new TempDir();
            var app = TestHost.Build(new EngineOptions
            {
                DataDirectory = temp.Sub("data"),
                Models = TestPc.Models(new FakeGpu(GpuStatus.NotFound)),
            });
            await app.StartAsync();
            try
            {
                using var client = TestHost.Client(app);
                var models = await client.ModelsAsync();
                Assert.Equal(GpuStatus.NotFound, models.Gpu.Status, "the GPU status");
                Assert.True(models.Llms.Any(l => l.Recommended && l.Active), "the recommended LLM is active by default");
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
    internal sealed class Fixture : IDisposable
    {
        public readonly TempDir Temp = new();
        public readonly FakeHttp Http = new();
        public readonly FakeInstaller Installer = new();
        public readonly FakeLauncher Launcher = new();
        /// <summary>D232: the loaded server's GPU memory; unknown (accepted) by default.</summary>
        public Func<int, long?> GpuMemory = _ => null;
        readonly AssistantOptions _assistant;
        readonly ModelCatalog _catalog;
        readonly GpuStatus _gpu;
        readonly long? _free;
        readonly List<ClipperEngine> _engines = [];

        /// <summary>M1: the card's memory and what the catalog's model needs on it.</summary>
        readonly long _cardBytes;

        /// <summary>M1 (D246): the PC's system memory as the Engine reads it.</summary>
        public long? SystemMemory = 34_000_000_000;

        /// <param name="withQwen4">M1: the catalog as since M1, Qwen4 recommended before the 4B, which is not.</param>
        /// <param name="withProjector">D295: Qwen4 with its image reader in the catalog.</param>
        /// <param name="withEcho">D318: with the model only an option uses.</param>
        public Fixture(GpuStatus gpu = GpuStatus.Compatible, long? freeSpace = null, long cardBytes = 34_000_000_000, long llmGpuBytes = 3_500_000_000,
            bool withQwen4 = false, AssistantOptions? assistant = null, bool withProjector = false, bool withEcho = false)
        {
            _assistant = assistant ?? new AssistantOptions();
            _gpu = gpu;
            _free = freeSpace;
            _cardBytes = cardBytes;
            CatalogPackage Package(string id, string group, params (string Path, int Size)[] files) =>
                new(id, group, files.Select(f => MakeFile(f.Path, f.Size)).ToList(), files.Sum(f => f.Size), id == ModelCatalog.WheelsPackage ? ["x==1 --hash=sha256:00"] : null);
            _catalog = new ModelCatalog(1, "test",
            [
                Package(ModelCatalog.PythonPackage, ModelGroups.Engine, ("engine/downloads/python.tar.gz", 4000)),
                Package(ModelCatalog.LlamaPackage, ModelGroups.Engine, ("engine/downloads/llama-server.zip", 3000)),
                Package(ModelCatalog.WheelsPackage, ModelGroups.Engine, ("engine/downloads/wheels/a.whl", 5000), ("engine/downloads/wheels/b.whl", 2000)),
                Package("audio.transcription", ModelGroups.Audio, ("audio/transcription/model.bin", 120_000), ("audio/transcription/config.json", 300)),
                Package("audio.voices", ModelGroups.Audio, ("audio/voices/embedding_model.ckpt", 20_000)),
                .. withEcho ? [Package(ModelCatalog.EchoPackage, ModelGroups.Audio, ("audio/echo/room.ckpt", 9_000)) with { Optional = true }] : Array.Empty<CatalogPackage>(),
            ],
            withQwen4
                ? [new CatalogLlm("qwen4-35b-a3b-ud-iq2_m", "Qwen4 35B A3B", "UD-IQ2_M", 15_600_000_000, 4096, true,
                        [MakeFile("llm/qwen4/q-00001-of-00002.gguf", 60_000), MakeFile("llm/qwen4/q-00002-of-00002.gguf", 40_000)], 30L << 30,
                        withProjector ? MakeFile("llm/qwen4/mmproj-F16.gguf", 7_000) : null),
                    new CatalogLlm("qwen3.5-4b-q4_k_s", "Qwen 3.5 4B", "Q4_K_S", 3_510_000_000, 4096, false, [MakeFile("llm/qwen/qwen.gguf", 50_000)])]
                : [new CatalogLlm("qwen3.5-4b-q4_k_s", "Qwen 3.5 4B", "Q4_K_S", llmGpuBytes, 4096, true, [MakeFile("llm/qwen/qwen.gguf", 50_000)])]);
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
                    Gpu = new FakeGpu(gpu ?? _gpu, _cardBytes),
                    ReadTimeout = TimeSpan.FromMilliseconds(300),
                    Installer = Installer,
                    LlmLauncher = Launcher,
                    GpuMemoryOf = pid => GpuMemory(pid),
                    SystemMemory = () => SystemMemory,
                    FreeSpace = _free is null ? null : () => _free,
                },
                Assistant = _assistant,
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

    internal sealed class FakeGpu(GpuStatus status, long cardBytes = 34_000_000_000) : IGpuProbe
    {
        public GpuDto Probe() => new(status == GpuStatus.NotFound ? null : "NVIDIA GeForce RTX 5090", cardBytes, "610.88", "12.0", status);
    }

    internal sealed class FakeInstaller : IEngineInstaller
    {
        public readonly List<string> Calls = [];

        public void InstallPython(ModelStore store, string archive)
        {
            lock (Calls) Calls.Add("python");
            // python.exe sits in the folder itself on Windows, bin/python3 below it on Linux.
            Directory.CreateDirectory(Path.GetDirectoryName(store.PythonExe)!);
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

    internal sealed class FakeLauncher : ILlmServerLauncher
    {
        public string? LastModel;
        public int Disposed;
        public bool Fail;
        public bool Cancelled;
        public TimeSpan Delay = TimeSpan.Zero;

        public int Starts;
        /// <summary>D232: the context of every start, and the largest one that loads (larger ones run out of memory).</summary>
        public readonly List<int> Contexts = [];
        public int FailAbove = int.MaxValue;
        /// <summary>M1: the fit margin of every start (null: the whole model on the card), and whole loads that run out of memory.</summary>
        public readonly List<long?> Margins = [];
        public bool WholeFails;
        /// <summary>D295: the image reader of every start (null: none).</summary>
        public readonly List<string?> Projectors = [];

        public async Task<ILlmServer> StartAsync(string serverExe, string modelPath, int contextSize, long? fitMarginBytes, string logPath, CancellationToken cancellation,
            string? projectorPath = null)
        {
            Interlocked.Increment(ref Starts);
            lock (Contexts) { Contexts.Add(contextSize); Margins.Add(fitMarginBytes); Projectors.Add(projectorPath); }
            if (Fail || contextSize > FailAbove || (WholeFails && fitMarginBytes is null))
                throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, "out of memory", ClipperException.Arg("reason", "memory"));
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
    internal sealed class FakeHttp : HttpMessageHandler
    {
        readonly Dictionary<string, byte[]> _files = [];
        readonly Dictionary<string, long> _cuts = [];
        public readonly System.Collections.Concurrent.ConcurrentDictionary<string, HttpStatusCode> Status = [];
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
