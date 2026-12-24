using System.Net;
using System.Net.Http.Headers;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.Tests;

/// <summary>N2 (163 A): «Vídeo del momento» in the Voices tab, with the tests' fake FFmpeg: the window 3 s before and after a phrase,
/// cut from the original once and kept for the next play, the newest cuts kept, and the typed errors of a file without picture, a
/// link and an original that is gone; the Host's routes, the MP4 served with ranges for the web client's player. The real cut runs in
/// <c>--live-moment</c> (<see cref="LiveMoment"/>).</summary>
static class MomentTests
{
    static Guid CopiedItem(VoiceTests.World w, Guid sourceId)
    {
        w.WaitFor(s => s.Sources.First(x => x.Id == sourceId).Items is { Count: > 0 } items && items.All(i => i.DurationMs is not null), "the copy");
        return w.Item(sourceId).Id;
    }

    static Guid AddOriginal(VoiceTests.World w, string fileName, string id, long durationMs = 600_000)
    {
        var path = Path.Combine(w.Originals, fileName);
        File.WriteAllText(path, AcquisitionTests.FakeMedia.Content(id, durationMs));
        return w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [path], null)).Added.Single();
    }

    public static void Register(TestRunner t)
    {
        t.Add("moments: the window's edges move out to whole phrases, with a little quiet that never reaches another phrase", () =>
        {
            // My Morty case: the window 0:40.1–0:47.0 began inside «…Abadongo cluster.» (0:38.3–0:41.0) and ended inside «I just found out…».
            var phrases = new List<(long, long)> { (30_000, 37_900), (38_300, 41_000), (41_200, 43_000), (43_100, 44_000), (46_000, 49_500), (49_600, 52_000) };
            var (start, end) = ClipperEngine.MomentWindow(600_000, 43_100, 44_000, phrases);
            Assert.Equal((38_150L, 49_600L), (start, end), "from «…cluster» whole to the end of «I just found out…», margin kept off the neighbours");
            var (s2, e2) = ClipperEngine.MomentWindow(600_000, 43_100, 44_000, [(41_200, 43_000), (43_100, 44_000)]);
            Assert.Equal((40_100L, 47_000L), (s2, e2), "edges in quiet stay where they are");
            var (s3, _) = ClipperEngine.MomentWindow(600_000, 43_100, 44_000, [(10_000, 45_000)]);
            Assert.Equal(40_100L - MomentRules.MaxSnapMs, s3, "an edge moves at most MaxSnapMs");
            var (s4, e4) = ClipperEngine.MomentWindow(46_000, 43_100, 44_000, [(46_500, 50_000)]);
            Assert.Equal((40_100L, 46_000L), (s4, e4), "never past the file's end");
            Assert.Equal((40_100L, 47_000L), ClipperEngine.MomentWindow(600_000, 43_100, 44_000), "without phrases, 3 s each side as before");
            return Task.CompletedTask;
        });

        t.Add("moments: a cut already made is given at once while another one is under way (D306)", async () =>
        {
            using var w = new VoiceTests.World();
            var item = CopiedItem(w, AddOriginal(w, "S01E01.mkv", "ep1"));
            var made = await w.Engine.GetMomentVideoAsync(w.Project, item, 10_000, 12_400);
            var gate = w.Media.CutGate = new TaskCompletionSource();
            var ahead = w.Engine.GetMomentVideoAsync(w.Project, item, 20_000, 21_000);
            var folder = Path.Combine(w.Data, "work", "moments");
            for (var watch = System.Diagnostics.Stopwatch.StartNew(); Directory.GetFiles(folder).Length < 2 && watch.Elapsed < TimeSpan.FromSeconds(10);) await Task.Delay(10);
            var again = await w.Engine.GetMomentVideoAsync(w.Project, item, 10_000, 12_400).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(made.VideoPath, again.VideoPath, "the same cut");
            Assert.True(!ahead.IsCompleted, "the other one still under way");
            gate.SetResult();
            Assert.True(File.Exists((await ahead).VideoPath), "and it ends");
        });
        t.Add("moments: a cut given up halfway leaves nothing and holds up nobody: the same moment is cut again at once (D306)", async () =>
        {
            using var w = new VoiceTests.World();
            var item = CopiedItem(w, AddOriginal(w, "S01E01.mkv", "ep1"));
            w.Media.CutGate = new TaskCompletionSource();
            using var stop = new CancellationTokenSource();
            var ahead = w.Engine.GetMomentVideoAsync(w.Project, item, 10_000, 12_400, stop.Token);
            var folder = Path.Combine(w.Data, "work", "moments");
            for (var watch = System.Diagnostics.Stopwatch.StartNew(); !(Directory.Exists(folder) && Directory.GetFiles(folder).Length > 0) && watch.Elapsed < TimeSpan.FromSeconds(10);) await Task.Delay(10);
            var half = Directory.GetFiles(folder).Single();
            // Its FFmpeg is still closing: the file is held.
            using (new FileStream(half, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                stop.Cancel();
                var given = false;
                try { await ahead; } catch (OperationCanceledException) { given = true; }
                Assert.True(given, "given up");
                w.Media.CutGate = null;
                var moment = await w.Engine.GetMomentVideoAsync(w.Project, item, 10_000, 12_400).WaitAsync(TimeSpan.FromSeconds(10));
                Assert.Equal("MP4 ep1 7000 8400", File.ReadAllText(moment.VideoPath), "cut whole");
            }
            var next = await w.Engine.GetMomentVideoAsync(w.Project, item, 20_000, 21_000);
            Assert.True(!File.Exists(half) && File.Exists(next.VideoPath) && Directory.GetFiles(folder).Length == 2, "the half goes with the next cut");
        });

        t.Add("moments: 3 s before and after the phrase, cut from the original once, within the file, the newest kept (163 A)", async () =>
        {
            using var w = new VoiceTests.World();
            var item = CopiedItem(w, AddOriginal(w, "S01E01.mkv", "ep1"));
            var moment = await w.Engine.GetMomentVideoAsync(w.Project, item, 10_000, 12_400);
            Assert.Equal((7_000L, 15_400L, 10_000L, 12_400L), (moment.WindowStartMs, moment.WindowEndMs, moment.PhraseStartMs, moment.PhraseEndMs), "the window");
            Assert.Equal(Path.Combine(w.Originals, "S01E01.mkv"), moment.OriginalPath, "the original, for «Abrir en mi reproductor»");
            Assert.Equal("MP4 ep1 7000 8400", File.ReadAllText(moment.VideoPath), "cut from the original's window");
            Assert.True(!moment.VideoPath.StartsWith(w.ProjectFolder, StringComparison.OrdinalIgnoreCase), "nothing of it in the project");
            var again = await w.Engine.GetMomentVideoAsync(w.Project, item, 10_000, 12_400);
            Assert.Equal(moment.VideoPath, again.VideoPath, "the same moment");
            Assert.Equal(1, w.Media.Cuts.Count, "played again, it is not cut again");

            var first = await w.Engine.GetMomentVideoAsync(w.Project, item, 1_000, 2_000);
            Assert.Equal((0L, 5_000L), (first.WindowStartMs, first.WindowEndMs), "never before the file's start");
            var last = await w.Engine.GetMomentVideoAsync(w.Project, item, 598_500, 599_400);
            Assert.Equal((595_500L, 600_000L), (last.WindowStartMs, last.WindowEndMs), "never past its end");

            for (var i = 0; i < ClipperEngine.MomentsKept + 3; i++) await w.Engine.GetMomentVideoAsync(w.Project, item, 20_000 + i * 1000, 21_000 + i * 1000);
            var kept = Directory.GetFiles(Path.GetDirectoryName(moment.VideoPath)!, "*.mp4");
            Assert.Equal(ClipperEngine.MomentsKept, kept.Length, "only the newest cuts stay");
            Assert.True(!File.Exists(moment.VideoPath) && File.Exists(kept.OrderByDescending(File.GetLastWriteTimeUtc).First()), "the oldest went first");

            await Assert.FailsAsyncCore(ErrorCodes.InvalidRequest, () => w.Engine.GetMomentVideoAsync(w.Project, item, 5_000, 5_000));
            await Assert.FailsAsyncCore(ErrorCodes.InvalidRequest, () => w.Engine.GetMomentVideoAsync(w.Project, item, 0, MomentRules.MaxPhraseMs + 1));
            await Assert.FailsAsyncCore(ErrorCodes.SourceNotFound, () => w.Engine.GetMomentVideoAsync(w.Project, Guid.NewGuid(), 0, 1_000));
        });

        t.Add("moments: an audio file has no picture, a link keeps only its audio, a moved original is missing; each says so (163 A)", async () =>
        {
            using var w = new VoiceTests.World();
            var audio = CopiedItem(w, AddOriginal(w, "Entrevista.wav", "interview"));
            var none = await Assert.FailsAsyncCore(ErrorCodes.VoiceVideoNone, () => w.Engine.GetMomentVideoAsync(w.Project, audio, 10_000, 11_000));
            Assert.Equal("Entrevista.wav", none.Args["name"], "the file named");
            Assert.True(Directory.GetFiles(Path.Combine(w.Data, "work", "moments")).Length == 0, "and nothing left behind");

            var linkSource = w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Link, null, "https://youtu.be/Qx7b")).Added.Single();
            var link = CopiedItem(w, linkSource);
            var cuts = w.Media.Cuts.Count;
            await Assert.FailsAsyncCore(ErrorCodes.VoiceVideoLink, () => w.Engine.GetMomentVideoAsync(w.Project, link, 10_000, 11_000));
            Assert.Fails(ErrorCodes.VoiceVideoLink, () => w.Engine.OpenOriginal(w.Project, link));
            Assert.Equal(cuts, w.Media.Cuts.Count, "a link is never cut");

            var moved = CopiedItem(w, AddOriginal(w, "S01E02.mkv", "ep2"));
            File.Move(Path.Combine(w.Originals, "S01E02.mkv"), Path.Combine(w.Temp.Path, "S01E02.mkv"));
            await Assert.FailsAsyncCore(ErrorCodes.VoiceVideoMissing, () => w.Engine.GetMomentVideoAsync(w.Project, moved, 10_000, 11_000));
            Assert.Fails(ErrorCodes.VoiceVideoMissing, () => w.Engine.OpenOriginal(w.Project, moved));
        });

        t.Add("moments: «Otras frases de este momento» lists every phrase in the window in time order, and answering one labels it (164 A)", async () =>
        {
            using var w = new VoiceTests.World();
            // A phrase every 2 s, two voices taking turns: a sample's window of 3 s each side holds its neighbours.
            var lines = Enumerable.Range(0, 30).Select(i => new VoiceTests.Line(5 + i * 2.0, 6.5 + i * 2.0, $"line {i} by {(i % 2 == 0 ? "mando" : "cara")}", i % 2 == 0 ? "mando" : "cara")).ToList();
            var item = w.Item(w.AddFile("ep1", lines)).Id;
            w.WaitPrepared(1);
            var sample = w.Voices(200).Pool.First(p => p.StartMs > 20_000);
            var moment = w.Engine.GetMomentPhrases(w.Project, item, sample.StartMs, sample.EndMs);
            Assert.True(moment.WindowStartMs <= sample.StartMs - 3000 && moment.WindowEndMs >= sample.EndMs + 3000, "the moment's window: 3 s each side at least");
            Assert.True(moment.Phrases.All(p => p.StartMs >= moment.WindowStartMs && p.EndMs <= moment.WindowEndMs), "and every phrase of it whole");
            var video = await w.Engine.GetMomentVideoAsync(w.Project, item, sample.StartMs, sample.EndMs);
            Assert.Equal((moment.WindowStartMs, moment.WindowEndMs), (video.WindowStartMs, video.WindowEndMs), "the video plays the same seconds the list shows");
            Assert.True(moment.Phrases.Any(p => p.Id == sample.Id), "the sample's own phrase is in it");
            Assert.True(moment.Phrases.Count >= 3, $"its neighbours too ({moment.Phrases.Count})");
            Assert.True(moment.Phrases.All(p => p.EndMs > moment.WindowStartMs && p.StartMs < moment.WindowEndMs && p.ItemId == item), "only phrases that overlap the window");
            Assert.True(moment.Phrases.Zip(moment.Phrases.Skip(1)).All(x => x.First.StartMs <= x.Second.StartMs), "in time order");
            var all = w.Engine.GetMomentPhrases(w.Project, item, 1, 59_000);
            Assert.Equal(moment.Phrases.Count, all.Phrases.Count(p => p.EndMs > moment.WindowStartMs && p.StartMs < moment.WindowEndMs), "none of the window left out");

            // A neighbour that is not a sample, answered as a sample is: it becomes the character's reference.
            var pool = w.Voices(200).Pool.Select(p => p.Id).ToHashSet();
            var neighbour = moment.Phrases.FirstOrDefault(p => p.Id != sample.Id && !pool.Contains(p.Id)) ?? moment.Phrases.First(p => p.Id != sample.Id);
            w.Engine.SetPhraseLabel(w.Project, neighbour.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, null, "Mando"));
            var mando = w.Voices().Voices.Single(v => v.Name == "Mando");
            Assert.Equal(1, mando.References, "the neighbour is Mando's reference");
            var again = w.Engine.GetMomentPhrases(w.Project, item, sample.StartMs, sample.EndMs).Phrases.Single(p => p.Id == neighbour.Id);
            Assert.Equal((PhraseLabelKind?)PhraseLabelKind.Voice, again.Label, "and shows its answer");
            Assert.Equal((Guid?)mando.Id, again.VoiceId, "with its character");
            w.Engine.SetPhraseLabel(w.Project, neighbour.Id, new PhraseLabelRequest(null, null, null));
            Assert.Equal(null, w.Engine.GetMomentPhrases(w.Project, item, sample.StartMs, sample.EndMs).Phrases.Single(p => p.Id == neighbour.Id).Label, "cleared like a sample's");
            await Task.CompletedTask;
        });

        t.Add("moments: the Host's routes: the moment for the desktop app, its MP4 with ranges for the browser, the typed errors (163 A)", async () =>
        {
            using var temp = new TempDir();
            var media = new AcquisitionTests.FakeMedia();
            await using var app = HostApp.Build(new ClipperHostOptions
            {
                Loopback = true,
                Engine = new EngineOptions
                {
                    DataDirectory = temp.Sub("data"), RecycleBin = new FakeRecycleBin(temp.Sub("bin")),
                    Models = new ModelsOptions { ResumeOnStart = false },
                    Sources = new SourcesOptions { Media = media, Language = new AcquisitionTests.FakeLanguage(), Links = new AcquisitionTests.FakeLinks() },
                },
            });
            await app.StartAsync();
            var endpoint = LoopbackGate.Endpoint(app)!;
            var engine = (ClipperEngine)app.Services.GetService(typeof(ClipperEngine))!;
            engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, temp.Sub("Biblioteca")));
            var project = engine.CreateProject("Mandalorian", "game-communication").Id;
            engine.OpenProject(project);
            Directory.CreateDirectory(temp.Sub("Originales"));
            File.WriteAllText(temp.Sub("Originales/S01E01.mkv"), AcquisitionTests.FakeMedia.Content("ep1"));
            File.WriteAllText(temp.Sub("Originales/Entrevista.mp3"), AcquisitionTests.FakeMedia.Content("interview"));
            engine.AddSources(project, new SourceAddRequest(SourceKind.File, [temp.Sub("Originales/S01E01.mkv"), temp.Sub("Originales/Entrevista.mp3")], null));
            var until = DateTime.UtcNow.AddSeconds(15);
            while (engine.GetSources(project).Sources.SelectMany(s => s.Items).Any(i => i.DurationMs is null))
            {
                if (DateTime.UtcNow > until) throw new TimeoutException("the copies");
                await Task.Delay(25);
            }
            var items = engine.GetSources(project).Sources.SelectMany(s => s.Items).ToList();
            var video = items.Single(i => i.Name == "S01E01.mkv").Id;
            var audio = items.Single(i => i.Name == "Entrevista.mp3").Id;

            using var client = new HostClient(endpoint.Address, endpoint.Key);
            var moment = await client.MomentVideoAsync(project, video, 30_000, 31_500);
            Assert.Equal((27_000L, 34_500L), (moment.WindowStartMs, moment.WindowEndMs), "the window, through the API");
            Assert.True(File.Exists(moment.VideoPath), "the MP4 the desktop app plays");
            await Assert.FailsAsync(ErrorCodes.VoiceVideoNone, () => client.MomentVideoAsync(project, audio, 30_000, 31_500));
            var phrases = await client.MomentPhrasesAsync(project, video, 30_000, 31_500);
            Assert.True(phrases.WindowStartMs == 27_000 && phrases.Phrases.Count == 0, "a file not prepared has no phrases in its moment");

            using var browser = new HttpClient(new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false, UseProxy = false }) { BaseAddress = endpoint.Address };
            browser.DefaultRequestHeaders.Add("Cookie", ApiInfo.LoopbackCookie(endpoint.Address.Port) + "=" + endpoint.Key);
            var route = $"api/projects/{project:D}/sources/items/{video:D}/moment/video?start=30000&end=31500";
            using (var whole = await browser.GetAsync(route))
            {
                Assert.Equal(HttpStatusCode.OK, whole.StatusCode, "the MP4");
                Assert.Equal("video/mp4", whole.Content.Headers.ContentType?.MediaType, "as video/mp4");
                Assert.Equal("MP4 ep1 27000 7500", await whole.Content.ReadAsStringAsync(), "the moment cut");
            }
            using (var request = new HttpRequestMessage(HttpMethod.Get, route))
            {
                request.Headers.Range = new RangeHeaderValue(0, 2);
                using var part = await browser.SendAsync(request);
                Assert.Equal(HttpStatusCode.PartialContent, part.StatusCode, "a range, as a video element asks");
                Assert.Equal("MP4", await part.Content.ReadAsStringAsync(), "its bytes");
            }
            Assert.Equal(1, media.Cuts.Count(c => c.Input.EndsWith("S01E01.mkv", StringComparison.Ordinal)), "cut once for every request");
            using (var refused = await browser.GetAsync($"api/projects/{project:D}/sources/items/{audio:D}/moment/video?start=30000&end=31500"))
                Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode, "no picture, no video");
        });
    }
}
