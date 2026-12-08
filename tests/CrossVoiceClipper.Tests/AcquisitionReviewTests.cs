using System.Net;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Media;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using Org.BouncyCastle.Bcpg;
using Org.BouncyCastle.Bcpg.OpenPgp;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Security;

namespace CrossVoiceClipper.Tests;

/// <summary>The S3 review's findings that can be reproduced, kept as maintained tests:
/// stale inference replies (H1), a full disk as Windows reports it (H2), a worker that survives an
/// unreadable row (M1), duplicates inside watched folders and nested folders (M2), a hand choice
/// made during a copy (M3), removal of an audio copy in use (M4), files waiting for an unavailable
/// folder (L2), a copy deleted outside Clipper (L13), switching projects during a copy, and yt-dlp's
/// signed update end to end.</summary>
static partial class AcquisitionTests
{
    sealed class StaticHttp : HttpMessageHandler
    {
        public readonly Dictionary<string, byte[]> Files = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(Files.TryGetValue(request.RequestUri!.AbsoluteUri, out var bytes)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    /// <summary>A detached signature of <paramref name="data"/> by a freshly made key, not yt-dlp's.</summary>
    static byte[] SignWithAnotherKey(byte[] data)
    {
        var generator = new RsaKeyPairGenerator();
        generator.Init(new RsaKeyGenerationParameters(BigInteger.ValueOf(65537), new SecureRandom(), 2048, 12));
        var key = new PgpKeyPair(PublicKeyAlgorithmTag.RsaGeneral, generator.GenerateKeyPair(), DateTime.UtcNow);
        var signer = new PgpSignatureGenerator(PublicKeyAlgorithmTag.RsaGeneral, HashAlgorithmTag.Sha256);
        signer.InitSign(PgpSignature.BinaryDocument, key.PrivateKey);
        signer.Update(data);
        using var output = new MemoryStream();
        signer.Generate().Encode(output);
        return output.ToArray();
    }

    static void RegisterReview(TestRunner t)
    {
        t.Add("sources: a cancelled language detection never lends its reply to the next file (review H1)", async () =>
        {
            using var temp = new TempDir();
            var exe = TestHost.Exe;
            var script = temp.Sub("fake-inference.py");
            File.WriteAllText(script, "fake");
            var detector = new InferenceLanguageDetector(() => true, () => new InferencePaths(exe, script, temp.Path, temp.Sub("inference.log")));
            try
            {
                var slow = temp.Sub("a.wav");
                File.WriteAllText(slow, "slow:ru");
                var fast = temp.Sub("b.wav");
                File.WriteAllText(fast, "en");
                using (var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(400)))
                {
                    var cancelled = false;
                    try { await detector.DetectAsync([slow], cancel.Token); }
                    catch (OperationCanceledException) { cancelled = true; }
                    Assert.True(cancelled, "the slow request is cancelled");
                }
                var next = await detector.DetectAsync([fast], CancellationToken.None);
                Assert.True(next.Count == 1 && next[0].Code == "en", "the next file gets its own answer, not the cancelled one's: " + string.Join(",", next.Select(p => p.Code)));
                var twice = temp.Sub("c.wav");
                File.WriteAllText(twice, "count:es");
                await Assert.FailsAsyncCore(ErrorCodes.SourceLanguageFailed, () => detector.DetectAsync([twice], CancellationToken.None));
                var after = await detector.DetectAsync([fast], CancellationToken.None);
                Assert.Equal("en", after.Single().Code, "a wrong reply also restarts the process");
            }
            finally
            {
                await detector.StopAsync();
            }
        });

        t.Add("sources: Windows' «disk full» is the page banner, and copying goes on once there is room (review H2)", () =>
        {
            using var w = new World();
            var full = true;
            w.Media.Throw = () => full ? new IOException("There is not enough space on the disk.", unchecked((int)0x80070070)) : null;
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("a.mkv", "a")], null));
            var blocked = w.WaitFor(s => s.BlockingCode == ErrorCodes.SourceDiskFull, "the banner");
            Assert.True(Only(blocked).State == SourceItemState.Waiting, "the file waits, it does not fail");
            var copies = w.Media.Copies;
            Thread.Sleep(120);
            Assert.True(w.Media.Copies <= copies + 1, "no tight loop while the disk is full");
            full = false;
            w.Time.Now += TimeSpan.FromSeconds(1);
            Assert.True(w.WaitAllReady(1).BlockingCode is null, "the banner goes once it works");
        });

        t.Add("sources: one file that keeps failing does not stop the others (review H2, D80 point 4)", () =>
        {
            using var w = new World();
            w.Media.Throw = () => null;
            var bad = Path.Combine(w.Originals, "dañado.mkv");
            File.WriteAllText(bad, "AUDIO bad 600000");
            var calls = 0;
            w.Media.Throw = () => Interlocked.Increment(ref calls) == 1 ? new IOException("read error") : null;
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [bad, w.Original("bueno.mkv", "good")], null));
            var done = w.WaitFor(s => s.Sources.SelectMany(x => x.Items).All(i => i.State is SourceItemState.Ready or SourceItemState.Failed)
                && s.Sources.SelectMany(x => x.Items).Count() == 2, "both settled");
            Assert.True(done.Sources[0].Items[0] is { State: SourceItemState.Failed, ErrorCode: ErrorCodes.SourceCopyFailed }, "the bad one failed");
            Assert.Equal(SourceItemState.Ready, done.Sources[1].Items[0].State, "the good one went on");
        });

        t.Add("sources: an unreadable row does not stop acquisition for good (review M1)", () =>
        {
            using var w = new World();
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("a.mkv", "a")], null));
            w.WaitAllReady(1);
            using (var connection = ProjectStore.OpenForTests(w.ProjectFolder))
                SqliteStore.Execute(connection, "UPDATE source_items SET state = 'FromALaterClipper';");
            Assert.Fails(ErrorCodes.ProjectUnreadable, () => w.Engine.GetSources(w.Project));
            w.Engine.OpenProject(w.Project); // a kick: the worker meets the unreadable row
            Thread.Sleep(300);
            using (var connection = ProjectStore.OpenForTests(w.ProjectFolder))
                SqliteStore.Execute(connection, "UPDATE source_items SET state = 'Ready';");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("b.mkv", "b")], null));
            w.WaitAllReady(2);
        });

        t.Add("sources: a copy inside a watched folder is told once and not added again; nested folders are refused (review M2)", () =>
        {
            using var w = new World();
            var season = Path.Combine(w.Originals, "Temporada 1");
            var first = w.Original(Path.Combine("Temporada 1", "S01E01.mkv"), "ep1");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [season], null));
            w.WaitAllReady(1);
            File.Copy(first, Path.Combine(season, "S01E01 (1).mkv"));
            w.WaitFor(_ => w.Events.Count(e => e.Kind == HostEventKinds.SourcesDuplicate) == 1, "the copy told once");
            var copies = w.Media.Copies;
            // More changes in the folder make it scan again.
            for (var i = 0; i < 3; i++)
            {
                File.WriteAllText(Path.Combine(season, $"notas {i}.txt"), "x");
                Thread.Sleep(250);
            }
            Thread.Sleep(500);
            Assert.Equal(1, w.Events.Count(e => e.Kind == HostEventKinds.SourcesDuplicate), "not told again");
            Assert.Equal(copies, w.Media.Copies, "not hashed or copied again");
            Assert.Equal(1, w.Sources().Sources.Single().Items.Count, "the hidden duplicate is not listed");
            Assert.Fails(ErrorCodes.SourceDuplicate, () => w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [w.Originals], null)));
            Directory.CreateDirectory(Path.Combine(season, "Extras"));
            w.Original(Path.Combine("Temporada 1", "Extras", "x.mkv"), "x");
            Assert.Fails(ErrorCodes.SourceDuplicate, () => w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [Path.Combine(season, "Extras")], null)));
        });

        t.Add("sources: removing the source that had the audio lets its hidden duplicate go on (review M2)", () =>
        {
            using var w = new World();
            var file = w.Original("S01E01.mkv", "ep1");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [file], null));
            w.WaitAllReady(1);
            var season = Path.Combine(w.Originals, "Temporada 1");
            Directory.CreateDirectory(season);
            File.Copy(file, Path.Combine(season, "E01.mkv"));
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [season], null));
            w.WaitFor(s => s.Sources.Count == 2 && s.Sources[1].Items.Count == 0, "the folder's file hidden as a duplicate");
            w.Engine.RemoveSource(w.Project, w.Sources().Sources[0].Id);
            var left = w.WaitFor(s => s.Sources.Count == 1 && s.Sources[0].Items.Count == 1 && s.Sources[0].Items[0].State == SourceItemState.Ready, "the folder's copy acquired");
            Assert.Equal("E01.mkv", left.Sources[0].Items[0].Name, "now the only copy");
        });

        t.Add("sources: a hand language chosen while a file is copied is kept, and no detection runs (review M3)", () =>
        {
            using var w = new World();
            w.Media.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("a.mkv", "a")], null));
            w.Media.Copying.Task.Wait(TimeSpan.FromSeconds(10));
            var source = w.Sources().Sources.Single();
            w.Engine.SetSourceLanguage(w.Project, source.Id, new SourceLanguageRequest("fr", source.Items[0].Id));
            w.Media.Gate.TrySetResult();
            var item = Only(w.WaitAllReady(1));
            Assert.True(item.Language is { Code: "fr", Manual: true }, "the hand choice survived the copy");
            Assert.Equal(0, w.Language.Calls, "nothing was detected over it");
        });

        t.AddWindows("sources: removing a source whose audio is in use changes nothing; a full Recycle Bin deletes the copy (review M4)", () =>
        {
            // L1: Windows refuses to rename or move a file another program holds open; Linux does not.
            if (!OperatingSystem.IsWindows()) return;
            using var w = new World();
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("a.mkv", "a")], null));
            var item = Only(w.WaitAllReady(1));
            var source = w.Sources().Sources.Single();
            using (new FileStream(item.AudioPath!, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Assert.Fails(ErrorCodes.SourceRemoveBlocked, () => w.Engine.RemoveSource(w.Project, source.Id));
                Assert.True(w.Sources().Sources.Count == 1 && File.Exists(item.AudioPath!) && File.Exists(Path.ChangeExtension(item.AudioPath!, ".peaks")), "row and files kept together");
                Assert.True(!Directory.EnumerateDirectories(w.ProjectFolder, ".removed-*").Any(), "no half-moved folder left");
            }
            w.Bin.Capacity = new(false, ErrorCodes.RecycleBinTooLarge, null);
            w.Engine.RemoveSource(w.Project, source.Id);
            Assert.True(w.Sources().Sources.Count == 0 && !File.Exists(item.AudioPath!) && w.Bin.Recycled.Count == 0, "deleted when it does not fit the Recycle Bin");
            Assert.True(!Directory.EnumerateDirectories(w.ProjectFolder, ".removed-*").Any(), "nothing left aside");
        });

        t.Add("sources: a removed source's copy that does not fit the Recycle Bin is deleted (review M4, on every OS, L1)", () =>
        {
            // L1: the half of the M4 test above that does not depend on Windows' open-file rule.
            using var w = new World();
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("a.mkv", "a")], null));
            var item = Only(w.WaitAllReady(1));
            var source = w.Sources().Sources.Single();
            w.Bin.Capacity = new(false, ErrorCodes.RecycleBinTooLarge, null);
            w.Engine.RemoveSource(w.Project, source.Id);
            Assert.True(w.Sources().Sources.Count == 0 && !File.Exists(item.AudioPath!) && w.Bin.Recycled.Count == 0, "deleted when it does not fit the Recycle Bin");
            Assert.True(!Directory.EnumerateDirectories(w.ProjectFolder, ".removed-*").Any(), "nothing left aside");
        });

        t.Add("sources: files of a watched folder that is not there wait for it instead of failing (review L2)", () =>
        {
            using var w = new World(open: false);
            var season = Path.Combine(w.Originals, "Temporada 1");
            w.Original(Path.Combine("Temporada 1", "E1.mkv"), "e1");
            w.Original(Path.Combine("Temporada 1", "E2.mkv"), "e2");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [season], null));
            Directory.Move(season, season + " fuera");
            w.Engine.OpenProject(w.Project);
            var waiting = w.WaitFor(s => s.Sources.Single().OriginUnavailable, "the folder unavailable");
            Thread.Sleep(300);
            Assert.True(w.Sources().Sources.Single().Items.All(i => i.State == SourceItemState.Waiting), "they wait, none failed");
            Directory.Move(season + " fuera", season);
            w.WaitAllReady(2);
        });

        t.Add("sources: «Reintentar» copies again a file whose copy was deleted outside Clipper (review L13)", () =>
        {
            using var w = new World();
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("a.mkv", "a")], null));
            var item = Only(w.WaitAllReady(1));
            File.Delete(item.AudioPath!);
            w.Engine.RetrySource(w.Project, w.Sources().Sources.Single().Id);
            w.WaitFor(s => Only(s) is { State: SourceItemState.Ready, AudioPath: { } path } && File.Exists(path), "copied again");
            Assert.Equal(2, w.Media.Copies, "copied twice in all");
        });

        t.Add("sources: opening another project during a copy puts it back to wait and acquires the other one", () =>
        {
            using var w = new World();
            var other = w.Engine.CreateProject("Escape from Tarkov", "squire-boy").Id;
            w.Media.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("a.mkv", "a")], null));
            w.Media.Copying.Task.Wait(TimeSpan.FromSeconds(10));
            w.Engine.AddSources(other, new SourceAddRequest(SourceKind.File, [w.Original("b.mkv", "b")], null));
            w.Media.Gate = null;
            w.Engine.OpenProject(other);
            w.WaitFor(s => Only(s).State == SourceItemState.Waiting, "the first project's file waits");
            var until = DateTime.UtcNow.AddSeconds(10);
            while (w.Engine.GetSources(other).Sources.Single().Items.Single().State != SourceItemState.Ready && DateTime.UtcNow < until) Thread.Sleep(25);
            Assert.Equal(SourceItemState.Ready, w.Engine.GetSources(other).Sources.Single().Items.Single().State, "the open project's file is acquired");
            w.Engine.OpenProject(w.Project);
            w.WaitAllReady(1);
        });

        t.Add("sources: yt-dlp's update refuses another key's signature and a file that does not match (review)", async () =>
        {
            using var temp = new TempDir();
            var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "yt-dlp-2026.10.26");
            var sums = File.ReadAllBytes(Path.Combine(fixtures, "SHA2-256SUMS"));
            var signature = File.ReadAllBytes(Path.Combine(fixtures, "SHA2-256SUMS.sig"));
            var exe = temp.Sub("yt-dlp.exe");
            File.WriteAllText(exe, "the installed one");
            var http = new StaticHttp();
            var updater = new YtDlpUpdater(new HttpClient(http), () => exe);

            // Another key's valid signature.
            var foreign = SignWithAnotherKey(sums);
            Assert.True(!OpenPgp.Verify(YtDlpUpdater.Key, sums, foreign), "another key's signature does not verify");
            http.Files[YtDlpUpdater.ReleaseBase + "SHA2-256SUMS"] = sums;
            http.Files[YtDlpUpdater.ReleaseBase + "SHA2-256SUMS.sig"] = foreign;
            http.Files[YtDlpUpdater.ReleaseBase + YtDlpUpdater.Asset] = [1, 2, 3];
            await Assert.FailsAsyncCore(ErrorCodes.LinkDownloadFailed, () => updater.UpdateAsync(CancellationToken.None));
            Assert.Equal("the installed one", File.ReadAllText(exe), "untouched after a foreign signature");

            // The real signature, but a file that does not match its signed line.
            http.Files[YtDlpUpdater.ReleaseBase + "SHA2-256SUMS.sig"] = signature;
            await Assert.FailsAsyncCore(ErrorCodes.LinkDownloadFailed, () => updater.UpdateAsync(CancellationToken.None));
            Assert.Equal("the installed one", File.ReadAllText(exe), "untouched after a wrong file");
            Assert.True(!File.Exists(exe + ".part"), "nothing half-written");

            // No signature at all.
            http.Files.Remove(YtDlpUpdater.ReleaseBase + "SHA2-256SUMS.sig");
            var failed = false;
            try { await updater.UpdateAsync(CancellationToken.None); }
            catch (HttpRequestException) { failed = true; }
            Assert.True(failed && File.ReadAllText(exe) == "the installed one", "a missing signature updates nothing");
        });
    }
}
