using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using FakeSounds = CrossVoiceClipper.Tests.ExtractionTests.FakeSounds;
using Line = CrossVoiceClipper.Tests.VoiceTests.Line;
using Setup = CrossVoiceClipper.Tests.ExtractionTests.Setup;

namespace CrossVoiceClipper.Tests;

/// <summary>D318: the room's echo taken out of what is cut while the option is on: its model comes only with the option and nothing waits for it,
/// and extraction, a save, the editor's draft and the composed lines all cut the same way.</summary>
static class EchoTests
{
    static void RemoveEcho(ClipperEngine engine, bool on) => engine.SetProcessingSettings(engine.GetProcessingSettings() with { RemoveEcho = on });

    static bool Listed(ModelsDto models) => models.Packages.Any(p => p.Id == ModelCatalog.EchoPackage);

    static ModelPackageDto Echo(ModelsDto models) => models.Packages.Single(p => p.Id == ModelCatalog.EchoPackage);

    public static void Register(TestRunner t)
    {
        t.Add("echo: the embedded catalog has its model as an optional one, and no other is", () =>
        {
            var catalog = ModelCatalog.LoadEmbedded();
            var echo = catalog.Package(ModelCatalog.EchoPackage);
            Assert.True(echo is { Optional: true, Group: ModelGroups.Audio, Files.Count: 1 } && echo.Files[0].Size == echo.DownloadBytes, "one file, optional");
            Assert.Equal(1, catalog.Packages.Count(p => p.Optional), "the only one");
            return Task.CompletedTask;
        });

        t.Add("echo: its model is downloaded when the option is turned on and not before; nothing needs it, and it stays when turned off", async () =>
        {
            using var fixture = new ModelTests.Fixture(withEcho: true);
            fixture.Engine.StartModels();
            var models = await fixture.WaitAsync(m => !m.Provisioning.Running);
            Assert.True(models.Ready && !Listed(models), "ready, and the model is not even listed while the option is off");
            var file = fixture.StorePath("audio/echo/room.ckpt");
            Assert.True(!File.Exists(file), "not downloaded");
            var (installed, needed) = (models.Storage.InstalledBytes, models.Storage.RequiredBytes);

            RemoveEcho(fixture.Engine, true);
            models = await fixture.WaitAsync(m => Listed(m) && Echo(m).State == PackageState.Ready && !m.Provisioning.Running);
            Assert.True(models.Ready && File.Exists(file) && new FileInfo(file).Length == 9_000, "downloaded by itself");
            Assert.True(models.Storage.InstalledBytes == installed + 9_000 && models.Storage.RequiredBytes == needed, "counted among what is installed");
            var checks = fixture.Installer.Calls.Count;
            var requests = fixture.Http.Requests;

            RemoveEcho(fixture.Engine, false);
            models = fixture.Engine.GetModels();
            Assert.True(!Listed(models) && models.Ready && File.Exists(file), "off: not listed, and the file stays");
            RemoveEcho(fixture.Engine, true);
            await fixture.WaitAsync(m => Listed(m) && Echo(m).State == PackageState.Ready && !m.Provisioning.Running);
            Assert.True(fixture.Http.Requests == requests && fixture.Installer.Calls.Count == checks, "on again: nothing downloaded or checked again");
        });

        t.Add("echo: with its download failed the PC is ready all the same, and the next start tries again", async () =>
        {
            using var fixture = new ModelTests.Fixture(withEcho: true);
            fixture.Http.Status["https://test/audio/echo/room.ckpt"] = System.Net.HttpStatusCode.NotFound;
            RemoveEcho(fixture.Engine, true);
            Assert.True(!fixture.Engine.GetModels().Provisioning.Running, "a PC without models yet does not start them for the option");
            fixture.Engine.StartModels();
            var models = await fixture.WaitAsync(m => !m.Provisioning.Running && Echo(m).State == PackageState.Failed);
            Assert.True(models.Ready, "everything else was downloaded and checked before it");
            fixture.Http.Status.Clear();
            var next = fixture.NewEngine(resume: true);
            models = await fixture.WaitAsync(m => Echo(m).State == PackageState.Ready, next);
            Assert.True(models.Ready, "ready at the next start");
        });

        t.Add("echo: turned off, its download stops and its failure is forgotten; a model asked for meanwhile does not wait for it", async () =>
        {
            const string url = "https://test/audio/echo/room.ckpt";
            using (var fixture = new ModelTests.Fixture(withEcho: true, withQwen4: true))
            {
                fixture.Http.Status[url] = System.Net.HttpStatusCode.ServiceUnavailable;
                RemoveEcho(fixture.Engine, true);
                fixture.Engine.StartModels();
                await fixture.WaitAsync(m => m.Ready && m.Provisioning is { Running: true, RetryAtUtc: not null });
                fixture.Engine.DownloadAndUseLlm("qwen3.5-4b-q4_k_s");
                await fixture.WaitAsync(m => m.Llms.Single(l => l.Active) is { Id: "qwen3.5-4b-q4_k_s", State: PackageState.Ready } && Echo(m).State != PackageState.Ready);
                fixture.Http.Status.Clear();
                await fixture.WaitAsync(m => !m.Provisioning.Running && Echo(m).State == PackageState.Ready);
            }
            using (var fixture = new ModelTests.Fixture(withEcho: true))
            {
                fixture.Http.Status[url] = System.Net.HttpStatusCode.ServiceUnavailable;
                RemoveEcho(fixture.Engine, true);
                fixture.Engine.StartModels();
                await fixture.WaitAsync(m => m.Ready && m.Provisioning is { Running: true, RetryAtUtc: not null });
                RemoveEcho(fixture.Engine, false);
                var models = await fixture.WaitAsync(m => !m.Provisioning.Running);
                Assert.True(models.Ready && !Listed(models) && models.Provisioning is { ErrorCode: null, Paused: false }, "stopped");
                fixture.Http.Status[url] = System.Net.HttpStatusCode.NotFound;
                RemoveEcho(fixture.Engine, true);
                await fixture.WaitAsync(m => !m.Provisioning.Running && Listed(m) && Echo(m).State == PackageState.Failed && m.Provisioning.ErrorCode is not null);
                RemoveEcho(fixture.Engine, false);
                Assert.True(fixture.Engine.GetModels().Provisioning.ErrorCode is null, "its failure goes with it");
            }
        });

        t.Add("echo: extraction takes it out of every clip somebody speaks in, before the noise and with the scene around; not out of a sound", () =>
        {
            using var s = new Setup(new FakeSounds((4, 8, "music", 0.6f), (40, 42, SoundGroups.Laughter, 0.6f)));
            s.MandoWithReferences("ep1", [new Line(5, 7, "Follow me now", "Mando"), new Line(20, 22, "Thanks for the help friend", "Mando")]);
            s.Audio.CleanedVoice = VoiceTests.FakePreparer.Voice("Mando", 50);
            s.Audio.EchoReady = true;
            RemoveEcho(s.Engine, true);
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var clips = s.Engine.GetClips(s.Project).Clips;
            var speech = clips.Where(c => c.Kind == ClipKind.Speech).ToList();
            Assert.True(speech.Any(c => c.Cleaned) && speech.Any(c => !c.Cleaned) && clips.Any(c => c.Kind != ClipKind.Speech), "noisy, quiet and a sound");
            Assert.Equal(speech.Count, s.Audio.WithoutEcho.Count, "each clip with words once");
            foreach (var clip in speech)
            {
                // Its words with a second on each side, where its edges are looked for (D322); the made-up edges are the words' margins.
                var (first, last) = (clip.StartMs + ExtractionRules.LeadMs, clip.EndMs - ExtractionRules.TailMs);
                var piece = s.Audio.WithoutEcho.First(p => p.LengthMs == last - first + 2 * ClipCuts.AroundMs && p.StartMs == Math.Min(ExtractionRules.EchoContextMs, first - ClipCuts.AroundMs));
                Assert.True(Math.Abs(piece.Heard - (piece.StartMs + piece.LengthMs + ExtractionRules.EchoContextMs) / 1000.0) < 0.01, $"the scene around it: {piece}");
            }
            Assert.True(clips.All(c => File.Exists(Path.Combine(s.W.ProjectFolder, "clips", c.Id + ".wav"))), "every master there");
        });

        t.Add("echo: off, or on without its model yet, clips are cut as always", () =>
        {
            foreach (var (on, ready) in new[] { (false, true), (true, false) })
            {
                using var s = new Setup();
                s.MandoWithReferences("ep1", [new Line(5, 7, "Follow me now", "Mando")]);
                s.Audio.EchoReady = ready;
                RemoveEcho(s.Engine, on);
                s.Engine.StartExtraction(s.Project);
                s.WaitDone();
                var library = s.Engine.GetClips(s.Project);
                Assert.True(library.Clips.Count > 0 && s.Audio.WithoutEcho.Count == 0 && !library.RemovesEcho, $"on {on}, model {ready}");
            }
        });

        t.Add("echo: the lines composed at the end are joined without it while the option is on and its model is there", () =>
        {
            foreach (var (on, ready) in new[] { (true, true), (true, false), (false, true) })
            {
                using var c = new ComposerTests.Composing();
                c.S.Audio.EchoReady = ready;
                RemoveEcho(c.Engine, on);
                c.Engine.StartExtraction(c.Project);
                c.S.WaitDone();
                c.WaitComposed();
                Assert.True(c.S.Audio.Joined.Count > 0 && c.S.Audio.Joined.All(j => j.Echo == (on && ready)), $"on {on}, model {ready}");
            }
        });

        t.Add("echo: a save and the editor's draft lose it as extraction does, cleaned or not", () =>
        {
            using var s = new Setup();
            var (_, mando) = s.MandoWithReferences("ep1", [new Line(5, 7, "Follow me now", "Mando")]);
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var clip = s.Engine.GetClips(s.Project).Clips.Single(c => c.CategoryId == "follow");
            Assert.True(!clip.Cleaned, "not noisy");
            // Its edges were looked for in the cleaned sound (D322).
            var looked = s.Audio.Denoised;
            byte[] Draft(bool clean, bool echo) =>
                s.Engine.GetAudioAsync(s.Project, clip.ItemId, clip.StartMs, 1500, CancellationToken.None, clean, echo).GetAwaiter().GetResult();
            var before = Draft(false, true);
            Assert.Equal(0, s.Audio.WithoutEcho.Count, "off: the copy as it is, though the client asks");
            s.Audio.EchoReady = true;
            RemoveEcho(s.Engine, true);
            Assert.True(s.Engine.GetClips(s.Project).RemovesEcho, "the editor is told");
            Assert.True(!Draft(false, true).AsSpan().SequenceEqual(before) && s.Audio.WithoutEcho.Count == 1 && s.Audio.Denoised == looked, "without the echo, and not cleaned of noise");
            Draft(true, false);
            Assert.True(s.Audio.WithoutEcho.Count == 2 && s.Audio.Denoised == looked + 1, "a cleaned clip's draft loses both");
            Draft(false, false);
            Assert.Equal(2, s.Audio.WithoutEcho.Count, "the copy as it is, when asked so");

            s.Engine.SaveClipAsync(s.Project, clip.Id, new ClipSaveRequest(clip.StartMs + 150, clip.EndMs - 100, null, [new ClipFragmentRequest(mando, "follow")], null),
                CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(s.Audio.WithoutEcho.Count == 3 && s.Audio.WithoutEcho[^1].LengthMs == clip.DurationMs - 250 && s.Audio.Denoised == looked + 1, "the save cuts it without the echo");
        });
    }
}
