using System.Net;
using System.Net.Http.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.Tests;

/// <summary>L3.2: what the web client adds to S3's sources. The tabs that show a project (D156): the tab that opens a project takes
/// the work, closing a tab stops nothing, and a tab that goes back to Projects lets its project stop only when no other tab shows it,
/// handing the work to the project another tab took most recently. And a file dropped in the browser (D157): uploaded into the
/// project's «uploads» folder, added from there, read under the project's current folder, and deleted once its copy is made, when
/// it is removed, or after a day if no source names it.</summary>
static partial class AcquisitionTests
{
    static Guid? OpenNow(World w) => w.Engine.GetOpenProject().ProjectId;

    static void RegisterWeb(TestRunner t)
    {
        t.Add("web sources: the tab that opens a project takes the work; going back lets it stop only when no other tab shows it (L3.2, D156)", () =>
        {
            using var w = new World(open: false);
            var tarkov = w.Engine.CreateProject("Escape from Tarkov", "game-communication").Id;
            var events = () => { lock (w.Events) return w.Events.Count(e => e.Kind == HostEventKinds.ProjectOpenChanged); };
            Assert.Equal(null, OpenNow(w), "nothing open at first");

            w.Engine.OpenProjectInTab(w.Project, "tab-a");
            Assert.Equal(w.Project, OpenNow(w), "tab A opened Mandalorian");
            Assert.Equal("Mandalorian", w.Engine.GetOpenProject().Name, "with its name");
            Assert.Equal(1, events(), "the tabs are told");
            w.Engine.OpenProjectInTab(tarkov, "tab-b");
            Assert.Equal(tarkov, OpenNow(w), "141 A: the tab that opens a project takes the work");
            Assert.Equal(2, events(), "told again");

            // A second tab on the same project, then that tab goes back: the project goes on, tab B still shows it.
            w.Engine.ShowProjectInTab(tarkov, "tab-c");
            w.Engine.CloseProjectInTab(tarkov, "tab-c");
            Assert.Equal(tarkov, OpenNow(w), "another tab still shows Escape from Tarkov");

            // Tab A, whose project is waiting, goes back: nothing changes.
            w.Engine.CloseProjectInTab(w.Project, "tab-a");
            Assert.Equal(tarkov, OpenNow(w), "a waiting project's tab leaving changes nothing");

            // Tab A opens Mandalorian again, tab B takes the work back with «Trabajar aquí», then tab B goes back to Projects:
            // Mandalorian, which tab A shows, goes on.
            w.Engine.OpenProjectInTab(w.Project, "tab-a");
            w.Engine.OpenProjectInTab(tarkov, "tab-b");
            Assert.Equal(tarkov, OpenNow(w), "«Trabajar aquí»");
            w.Engine.CloseProjectInTab(tarkov, "tab-b");
            Assert.Equal(w.Project, OpenNow(w), "the project another tab shows takes the work");

            // D144: a tab that closes (its stream ends) stops nothing.
            w.Engine.ForgetTab("tab-a");
            Assert.Equal(w.Project, OpenNow(w), "closing a tab stops nothing");
            // The last tab that showed it is gone, so a tab leaving another project does not hand the work back to it.
            w.Engine.OpenProjectInTab(tarkov, "tab-d");
            w.Engine.CloseProjectInTab(tarkov, "tab-d");
            Assert.Equal(null, OpenNow(w), "no tab shows a project: nothing is open");

            // A reconnecting tab opens its new stream before its old one ends: it is forgotten only when its last stream ends.
            w.Engine.TabStreamOpened("tab-f");
            w.Engine.OpenProjectInTab(w.Project, "tab-f");
            w.Engine.TabStreamOpened("tab-f");
            w.Engine.ForgetTab("tab-f");
            w.Engine.OpenProjectInTab(tarkov, "tab-g");
            w.Engine.CloseProjectInTab(tarkov, "tab-g");
            Assert.Equal(w.Project, OpenNow(w), "tab F, still on its new stream, keeps showing Mandalorian");
            w.Engine.ForgetTab("tab-f");

            // A project another tab shows that can no longer be opened (deleted) does not take the work: the project just stops.
            var gone = w.Engine.CreateProject("Thomas Sowell", "game-communication").Id;
            w.Engine.ShowProjectInTab(gone, "tab-h");
            w.Engine.DeleteProject(gone, permanent: true);
            w.Engine.OpenProjectInTab(tarkov, "tab-i");
            w.Engine.CloseProjectInTab(tarkov, "tab-i");
            Assert.Equal(null, OpenNow(w), "nothing open");
            w.Engine.ForgetTab("tab-h");

            // The desktop's calls without a tab are as before.
            w.Engine.OpenProject(w.Project);
            Assert.Equal(w.Project, OpenNow(w), "the desktop opens");
            w.Engine.CloseProject(w.Project);
            Assert.Equal(null, OpenNow(w), "and closes");
            Assert.Fails(ErrorCodes.ProjectNotFound, () => w.Engine.ShowProjectInTab(Guid.NewGuid(), "tab-e"));
        });

        t.Add("web sources: a project another tab took stops acquiring, and the tab that takes it back goes on (L3.2, D156)", () =>
        {
            using var w = new World(open: false);
            var tarkov = w.Engine.CreateProject("Escape from Tarkov", "game-communication").Id;
            w.Media.Gate = new TaskCompletionSource();
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("ep1.mkv", "ep1")], null));
            w.Engine.OpenProjectInTab(w.Project, "tab-a");
            w.Media.Copying.Task.Wait(TimeSpan.FromSeconds(10));
            w.Engine.OpenProjectInTab(tarkov, "tab-b");
            // The copy in flight is cancelled: the file goes back to waiting (review of L3.2: «not ready yet» proved nothing).
            w.WaitFor(s => Only(s).State == SourceItemState.Waiting, "the copy cancelled with its project's work");
            var copies = w.Media.Copies;
            w.Media.Gate.SetResult();
            Thread.Sleep(300);
            Assert.True(Only(w.Sources()).State == SourceItemState.Waiting && w.Media.Copies == copies, "nothing is copied while another project works");
            w.Engine.OpenProjectInTab(w.Project, "tab-a");
            w.WaitAllReady(1);
        });

        t.Add("web sources: a dropped file is uploaded, added as a file source, and its upload goes once copied (L3.2, D157)", async () =>
        {
            using var w = new World();
            using var content = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(FakeMedia.Content("dropped")));
            var upload = await w.Engine.ReceiveUploadAsync(w.Project, "Soltado.mkv", content);
            Assert.Equal("Soltado.mkv", upload.Name, "its name");
            Assert.True(File.Exists(upload.Path) && upload.Path.StartsWith(Path.Combine(w.ProjectFolder, "uploads"), StringComparison.OrdinalIgnoreCase),
                "kept in the project's uploads folder: " + upload.Path);
            var added = w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [upload.Path], null));
            Assert.True(added.Sources.Sources.Single().Uploaded, "its source says it was uploaded (no original folder to open)");
            Assert.Equal("Soltado", added.Sources.Sources.Single().Name, "named after the file");
            w.WaitAllReady(1);
            for (var i = 0; i < 100 && Directory.Exists(Path.GetDirectoryName(upload.Path)); i++) Thread.Sleep(20);
            Assert.True(!Directory.Exists(Path.GetDirectoryName(upload.Path)), "the upload goes once its copy is made (D76)");

            // The same audio dropped again is a duplicate: its upload goes too.
            using var again = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(FakeMedia.Content("dropped")));
            var twin = await w.Engine.ReceiveUploadAsync(w.Project, "Otra vez.mkv", again);
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [twin.Path], null));
            w.WaitFor(s => s.Sources.Count == 1, "the duplicate dropped");
            for (var i = 0; i < 100 && Directory.Exists(Path.GetDirectoryName(twin.Path)); i++) Thread.Sleep(20);
            Assert.True(!Directory.Exists(Path.GetDirectoryName(twin.Path)), "a duplicate's upload goes");

            // Only video and audio, and only a plain name.
            await Assert.FailsAsyncCore(ErrorCodes.SourceFileUnsupported, () => w.Engine.ReceiveUploadAsync(w.Project, "nota.txt", new MemoryStream([1])));
            await Assert.FailsAsyncCore(ErrorCodes.SourcePathInvalid, () => w.Engine.ReceiveUploadAsync(w.Project, "", new MemoryStream([1])));
            await Assert.FailsAsyncCore(ErrorCodes.SourcePathInvalid, () => w.Engine.ReceiveUploadAsync(w.Project, "CON.mkv", new MemoryStream([1])));
            var nested = await w.Engine.ReceiveUploadAsync(w.Project, "..\\..\\fuera.mkv", new MemoryStream(System.Text.Encoding.UTF8.GetBytes(FakeMedia.Content("x"))));
            Assert.Equal("fuera.mkv", nested.Name, "a path in the name keeps only the file name");
            Assert.True(nested.Path.StartsWith(Path.Combine(w.ProjectFolder, "uploads"), StringComparison.OrdinalIgnoreCase), "and stays inside uploads");
        });

        t.Add("web sources: an upload is read under the project's current folder after a rename, goes with its source, and an unclaimed one after a day (L3.2, D157)", async () =>
        {
            using var w = new World(open: false);
            using var content = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(FakeMedia.Content("renamed")));
            var upload = await w.Engine.ReceiveUploadAsync(w.Project, "Antes.mkv", content);
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [upload.Path], null));
            // One uploaded before the rename and added after it (the track step left open meanwhile) is found too.
            using var late = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(FakeMedia.Content("late")));
            var lateUpload = await w.Engine.ReceiveUploadAsync(w.Project, "Tarde.mkv", late);
            w.Engine.RenameProject(w.Project, "Mando");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [lateUpload.Path], null));
            Assert.True(!File.Exists(upload.Path), "the recorded path is the old folder's");
            w.Engine.OpenProject(w.Project);
            w.WaitAllReady(2);
            Assert.True(!Directory.Exists(Path.Combine(w.ProjectFolder, "uploads")), "copied from the current folder, and the upload gone");

            // An upload whose source is removed before its copy goes with it.
            w.Media.Gate = new TaskCompletionSource();
            using var second = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(FakeMedia.Content("removed")));
            var pending = await w.Engine.ReceiveUploadAsync(w.Project, "Quitado.mkv", second);
            var added = w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [pending.Path], null));
            w.Engine.RemoveSource(w.Project, added.Added.Single());
            w.Media.Gate.SetResult();
            Assert.True(!Directory.Exists(Path.GetDirectoryName(pending.Path)), "a removed source's upload goes");

            // An upload no source names (the track step left open, a tab closed) is kept a day, then swept at the project's open.
            using var third = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(FakeMedia.Content("orphan")));
            var orphan = await w.Engine.ReceiveUploadAsync(w.Project, "Huérfano.mkv", third);
            w.Engine.OpenProject(w.Project);
            Assert.True(File.Exists(orphan.Path), "kept while it may still be added");
            Directory.SetCreationTimeUtc(Path.GetDirectoryName(orphan.Path)!, DateTime.UtcNow.AddDays(-2));
            w.Time.Now += TimeSpan.FromDays(2);
            w.Engine.OpenProject(w.Project);
            Assert.True(!Directory.Exists(Path.GetDirectoryName(orphan.Path)), "swept once a day old");
        });

        t.Add("web sources: the Host's tab calls, the open project, the upload of any size, and a tab's stream that ends (L3.2)", async () =>
        {
            using var temp = new TempDir();
            var media = new FakeMedia();
            await using var app = HostApp.Build(new ClipperHostOptions
            {
                Loopback = true,
                Engine = new EngineOptions
                {
                    DataDirectory = temp.Sub("data"), RecycleBin = new FakeRecycleBin(temp.Sub("bin")), Models = new ModelsOptions { ResumeOnStart = false },
                    Sources = new SourcesOptions { Media = media, Language = new FakeLanguage(), Links = new FakeLinks() },
                },
            });
            await app.StartAsync();
            var endpoint = LoopbackGate.Endpoint(app)!;
            var engine = (ClipperEngine)app.Services.GetService(typeof(ClipperEngine))!;
            engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, temp.Sub("Biblioteca")));
            var mando = engine.CreateProject("Mandalorian", "game-communication").Id;
            var tarkov = engine.CreateProject("Escape from Tarkov", "game-communication").Id;
            using var http = new HttpClient(new SocketsHttpHandler { UseCookies = false, UseProxy = false }) { BaseAddress = endpoint.Address };
            http.DefaultRequestHeaders.Add("Cookie", ApiInfo.LoopbackCookie(endpoint.Address.Port) + "=" + endpoint.Key);
            async Task<HttpResponseMessage> Post(string path, string? tab, HttpContent? body = null)
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = body ?? JsonContent.Create(new { }) };
                if (tab is not null) request.Headers.Add(HostApp.TabHeader, tab);
                return await http.SendAsync(request);
            }
            async Task<Guid?> Open() => (await http.GetFromJsonAsync<OpenProjectDto>("api/projects/open", HostClient.Json))!.ProjectId;

            (await Post($"api/projects/{mando}/open", "tab-1")).EnsureSuccessStatusCode();
            (await Post($"api/projects/{tarkov}/open", "tab-2")).EnsureSuccessStatusCode();
            Assert.Equal(tarkov, await Open(), "tab 2 took the work");
            (await Post($"api/projects/{tarkov}/close", "tab-2")).EnsureSuccessStatusCode();
            Assert.Equal(mando, await Open(), "tab 2 went back: tab 1's project goes on");
            Assert.Equal(HttpStatusCode.BadRequest, (await Post($"api/projects/{mando}/view", null)).StatusCode, "a view needs a tab");
            Assert.Equal(HttpStatusCode.BadRequest, (await Post($"api/projects/{mando}/view", "bad tab!")).StatusCode, "and a tab id of letters, digits and dashes");
            (await Post($"api/projects/{mando}/close", null)).EnsureSuccessStatusCode();
            Assert.Equal(null, await Open(), "the desktop's close without a tab, as before");

            // An upload larger than Kestrel's default 30 MB body limit.
            var big = new byte[40 * 1024 * 1024];
            System.Text.Encoding.UTF8.GetBytes(FakeMedia.Content("big")).CopyTo(big, 0);
            var response = await Post($"api/projects/{mando}/uploads?name={Uri.EscapeDataString("Grande.mkv")}", "tab-1", new ByteArrayContent(big));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode, "a 40 MB upload: " + await response.Content.ReadAsStringAsync());
            var upload = (await response.Content.ReadFromJsonAsync<UploadDto>(HostClient.Json))!;
            Assert.Equal(big.Length, new FileInfo(upload.Path).Length, "every byte kept");
            var refused = await Post($"api/projects/{mando}/uploads?name=nota.txt", "tab-1", new ByteArrayContent([1, 2]));
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode, "a text file is refused");

            // A tab's stream that ends forgets the tab: tab 1 no longer shows Mandalorian, so tab 3 leaving its project stops it.
            (await Post($"api/projects/{mando}/open", "tab-1")).EnsureSuccessStatusCode();
            using (var socket = new System.Net.WebSockets.ClientWebSocket())
            {
                socket.Options.SetRequestHeader("Origin", $"http://127.0.0.1:{endpoint.Address.Port}");
                socket.Options.SetRequestHeader("Cookie", ApiInfo.LoopbackCookie(endpoint.Address.Port) + "=" + endpoint.Key);
                await socket.ConnectAsync(new Uri($"ws://127.0.0.1:{endpoint.Address.Port}/api/events/socket?tab=tab-1"), CancellationToken.None);
                await socket.CloseAsync(System.Net.WebSockets.WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
            }
            await Task.Delay(300);
            Assert.Equal(mando, await Open(), "a closed tab stops nothing (D144)");
            (await Post($"api/projects/{tarkov}/open", "tab-3")).EnsureSuccessStatusCode();
            (await Post($"api/projects/{tarkov}/close", "tab-3")).EnsureSuccessStatusCode();
            Assert.Equal(null, await Open(), "no tab shows Mandalorian any more, so nothing takes the work");
        });
    }
}
