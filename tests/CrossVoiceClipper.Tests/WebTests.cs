using System.Net;
using System.Net.Http.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Host;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace CrossVoiceClipper.Tests;

/// <summary>L2: what the Host adds for the web client (D141, D144, D147, D148): one Clipper per data folder with its note, the
/// launcher's one-time addresses, the web Host's own stop, the web client served from its origin, and the folder browser.</summary>
static class WebTests
{
    static HttpClient Browser(LoopbackEndpoint endpoint, bool cookie = true)
    {
        var http = new HttpClient(new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false, UseProxy = false }) { BaseAddress = endpoint.Address };
        if (cookie) http.DefaultRequestHeaders.Add("Cookie", ApiInfo.LoopbackCookie(endpoint.Address.Port) + "=" + endpoint.Key);
        return http;
    }

    public static void Register(TestRunner t)
    {
        t.Add("web: one Clipper per data folder: a second Host is refused with host.data_in_use, and the note says who (L2)", async () =>
        {
            using var temp = new TempDir();
            var data = temp.Sub("data");
            var first = HostApp.Build(new ClipperHostOptions { Loopback = true, Engine = new EngineOptions { DataDirectory = data } });
            await first.StartAsync();
            var endpoint = LoopbackGate.Endpoint(first)!;
            var note = ClipperInstance.ReadNote(data)!;
            Assert.True(note is not null, "the note is written once the Host listens");
            Assert.Equal(InstanceClients.Web, note!.Client, "a web Host");
            Assert.Equal(Environment.ProcessId, note.ProcessId, "its process");
            Assert.Equal(endpoint.Address.AbsoluteUri, note.Address, "its address");
            Assert.Equal(endpoint.Launcher, note.Launcher, "its launcher secret");
            Assert.True(note.Launcher != endpoint.Key, "the launcher secret is not the cookie's key");
            if (!OperatingSystem.IsWindows())
                Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(ClipperInstance.NotePath(data)), "readable only by the user");
            var refused = Assert.Fails(ErrorCodes.HostDataInUse, () => HostApp.Build(new ClipperHostOptions { Loopback = true, Engine = new EngineOptions { DataDirectory = data } }));
            Assert.Equal(InstanceClients.Web, refused.Args.GetValueOrDefault("client"), "the refusal says which client has it");
            await first.StopAsync();
            await first.DisposeAsync();
            Assert.True(!File.Exists(ClipperInstance.NotePath(data)), "the note goes with its Host");
            await using var second = HostApp.Build(new ClipperHostOptions { Loopback = true, Engine = new EngineOptions { DataDirectory = data } });
            await second.StartAsync();
            Assert.Equal(InstanceClients.Web, ClipperInstance.ReadNote(data)?.Client, "a new Host takes the freed folder");
            if (OperatingSystem.IsWindows())
            {
                // The desktop's Host on its pipe writes a note without an address.
                var desktopData = temp.Sub("desktop");
                await using var desktop = HostApp.Build(new ClipperHostOptions { PipeName = "CrossVoiceClipper.Tests." + Guid.NewGuid().ToString("N"), Engine = new EngineOptions { DataDirectory = desktopData } });
                await desktop.StartAsync();
                var desk = ClipperInstance.ReadNote(desktopData)!;
                Assert.True(desk.Client == InstanceClients.Desktop && desk.Address is null && desk.Launcher is null, "the desktop's note");
                Assert.Equal(desk.Client, (await ClipperInstance.FindAsync(desktopData))?.Client, "a desktop Host that runs is found");
                var web = Assert.Fails(ErrorCodes.HostDataInUse, () => HostApp.Build(new ClipperHostOptions { Loopback = true, Engine = new EngineOptions { DataDirectory = desktopData } }));
                Assert.Equal(InstanceClients.Desktop, web.Args.GetValueOrDefault("client"), "a web Host is refused where the desktop is open");
            }
        });

        t.Add("web: a launcher finds the running web Host and gets one-time launch addresses; a browser cannot (L2)", async () =>
        {
            using var temp = new TempDir();
            var data = temp.Sub("data");
            var app = HostApp.Build(new ClipperHostOptions { Loopback = true, Engine = new EngineOptions { DataDirectory = data } });
            await app.StartAsync();
            var endpoint = LoopbackGate.Endpoint(app)!;
            var note = await ClipperInstance.FindAsync(data);
            Assert.Equal(InstanceClients.Web, note?.Client, "the running web Host is found");
            var launch = await ClipperInstance.RequestLaunchAsync(note!);
            Assert.True(launch.Port == endpoint.Address.Port && launch.AbsolutePath == "/launch" && launch.Query.StartsWith("?code=", StringComparison.Ordinal), "a launch address: " + launch);
            using (var browser = Browser(endpoint, cookie: false))
            {
                var opened = await browser.GetAsync(launch.PathAndQuery);
                Assert.Equal(HttpStatusCode.SeeOther, opened.StatusCode, "it opens the browser's session");
                Assert.True(string.Join(";", opened.Headers.GetValues("Set-Cookie")).Contains(endpoint.Key, StringComparison.Ordinal), "with the key's cookie");
                Assert.Equal(HttpStatusCode.Forbidden, (await browser.GetAsync(launch.PathAndQuery)).StatusCode, "once");
                async Task<HttpStatusCode> Control(string path, HttpMethod method, string? secret, params (string, string)[] extra)
                {
                    using var request = new HttpRequestMessage(method, path);
                    if (secret is not null) request.Headers.Add(ClipperInstance.LauncherHeader, secret);
                    foreach (var (name, value) in extra) request.Headers.Add(name, value);
                    using var response = await browser.SendAsync(request);
                    return response.StatusCode;
                }
                Assert.Equal(HttpStatusCode.NoContent, await Control("control/status", HttpMethod.Get, endpoint.Launcher), "the launcher's status");
                Assert.Equal(HttpStatusCode.Forbidden, await Control("control/launch", HttpMethod.Post, null), "no secret");
                Assert.Equal(HttpStatusCode.Forbidden, await Control("control/launch", HttpMethod.Post, endpoint.Key), "the cookie's key is not the secret");
                Assert.Equal(HttpStatusCode.Forbidden, await Control("control/launch", HttpMethod.Post, endpoint.Launcher, ("Origin", endpoint.Address.GetLeftPart(UriPartial.Authority))),
                    "a browser's request, even from the Host's own origin");
                Assert.Equal(HttpStatusCode.Forbidden, await Control("control/launch", HttpMethod.Post, endpoint.Launcher, ("Sec-Fetch-Mode", "cors")), "a request a browser made");
                Assert.Equal(HttpStatusCode.Forbidden, await Control("control/launch", HttpMethod.Post, endpoint.Launcher, ("Cookie", ApiInfo.LoopbackCookie(endpoint.Address.Port) + "=" + endpoint.Key), ("Sec-Fetch-Site", "same-origin")),
                    "nor with the browser's cookie");
            }
            await app.StopAsync();
            await app.DisposeAsync();
            Assert.Equal(null, await ClipperInstance.FindAsync(data), "nothing once it stopped");
            // A note left behind (a crash) is not a running Clipper.
            File.WriteAllText(ClipperInstance.NotePath(data), System.Text.Json.JsonSerializer.Serialize(
                new InstanceNoteDto(InstanceClients.Web, 1, DateTimeOffset.UtcNow, endpoint.Address.AbsoluteUri, "stale"), HostClient.Json));
            Assert.Equal(null, await ClipperInstance.FindAsync(data), "a web note nobody answers");
            File.WriteAllText(ClipperInstance.NotePath(data), System.Text.Json.JsonSerializer.Serialize(
                new InstanceNoteDto(InstanceClients.Desktop, Environment.ProcessId, DateTimeOffset.UtcNow.AddDays(-3), null, null), HostClient.Json));
            Assert.Equal(null, await ClipperInstance.FindAsync(data), "a desktop note whose process number another process now has");
        });

        t.Add("web: a web Host stops by itself after its idle time with no tab and no launch waiting, never while a tab follows it (L2)", async () =>
        {
            using var temp = new TempDir();
            var clock = new ManualTime(DateTimeOffset.UtcNow);
            await using var app = HostApp.Build(new ClipperHostOptions
            {
                Loopback = true,
                Engine = new EngineOptions { DataDirectory = temp.Sub("data"), Time = clock },
                IdleStop = TimeSpan.FromMilliseconds(1200),
            });
            await app.StartAsync();
            var endpoint = LoopbackGate.Endpoint(app)!;
            var engine = (ClipperEngine)app.Services.GetService(typeof(ClipperEngine))!;
            var hub = (EventHub)app.Services.GetService(typeof(EventHub))!;
            var gate = (LoopbackGate)app.Services.GetService(typeof(LoopbackGate))!;
            Assert.True(!engine.IsWorking, "nothing runs at rest");
            using var client = new HostClient(endpoint.Address, endpoint.Key);
            using (var tab = new CancellationTokenSource())
            {
                var following = Task.Run(async () =>
                {
                    try { await foreach (var _ in client.EventsAsync(tab.Token)) { } }
                    catch (OperationCanceledException) { }
                    catch (HostApiException) { }
                });
                // Review of L2: wait until the tab follows the stream, not a fixed time.
                for (var i = 0; i < 100 && hub.Count == 0; i++) await Task.Delay(50);
                Assert.Equal(1, hub.Count, "the tab follows the stream");
                await Task.Delay(3000);
                Assert.True(!app.Lifetime.ApplicationStopping.IsCancellationRequested, "an open tab keeps it running past its idle time");
                Assert.Equal(ApiInfo.Version, (await client.StatusAsync()).ApiVersion, "and it answers");
                // A launcher asks for a new tab just before the last one closes: the browser may take seconds to start.
                gate.NewLaunch(endpoint.Address);
                tab.Cancel();
                await following;
            }
            for (var i = 0; i < 100 && hub.Count > 0; i++) await Task.Delay(50);
            Assert.Equal(0, hub.Count, "the closed tab no longer counts");
            await Task.Delay(3000);
            Assert.True(!app.Lifetime.ApplicationStopping.IsCancellationRequested, "a launch address waiting for its browser keeps it running");
            var stopped = new TaskCompletionSource();
            app.Lifetime.ApplicationStopping.Register(() => stopped.TrySetResult());
            clock.Now += LoopbackGate.LaunchLife + TimeSpan.FromSeconds(1);
            Assert.True(await Task.WhenAny(stopped.Task, Task.Delay(TimeSpan.FromSeconds(10))) == stopped.Task, "without tab and launch it stops by itself");
            var events = Directory.GetFiles(Path.Combine(temp.Sub("data"), "diagnostics"), "*.jsonl").SelectMany(File.ReadAllLines);
            Assert.True(events.Any(l => l.Contains(EventCodes.HostIdleStopped, StringComparison.Ordinal)), "and records why");
        });

        t.Add("web: with no tab open, the web Host hands its data folder over to the desktop app; with a tab, it keeps it (S11.2, D182)", async () =>
        {
            using var temp = new TempDir();
            var data = temp.Sub("data");
            await using var app = HostApp.Build(new ClipperHostOptions { Loopback = true, Engine = new EngineOptions { DataDirectory = data } });
            await app.StartAsync();
            var endpoint = LoopbackGate.Endpoint(app)!;
            var hub = (EventHub)app.Services.GetService(typeof(EventHub))!;
            var gate = (LoopbackGate)app.Services.GetService(typeof(LoopbackGate))!;
            var note = (await ClipperInstance.FindAsync(data))!;
            using var launcher = new HttpClient(new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false, UseProxy = false }) { BaseAddress = endpoint.Address };
            async Task<HttpStatusCode> HandOver(string? secret, params (string, string)[] extra)
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "control/handover");
                if (secret is not null) request.Headers.Add(ClipperInstance.LauncherHeader, secret);
                foreach (var (name, value) in extra) request.Headers.Add(name, value);
                using var response = await launcher.SendAsync(request);
                return response.StatusCode;
            }
            Assert.Equal(HttpStatusCode.Forbidden, await HandOver(null), "no secret");
            Assert.Equal(HttpStatusCode.Forbidden, await HandOver(endpoint.Launcher, ("Origin", endpoint.Address.GetLeftPart(UriPartial.Authority))), "never a browser");
            using var client = new HostClient(endpoint.Address, endpoint.Key);
            using (var tab = new CancellationTokenSource())
            {
                var following = Task.Run(async () =>
                {
                    try { await foreach (var _ in client.EventsAsync(tab.Token)) { } }
                    catch (OperationCanceledException) { }
                    catch (HostApiException) { }
                });
                for (var i = 0; i < 100 && hub.Count == 0; i++) await Task.Delay(50);
                Assert.Equal(1, hub.Count, "a tab follows the stream");
                Assert.True(!await ClipperInstance.HandOverAsync(note, TimeSpan.FromSeconds(5)), "a tab open keeps Clipper in the browser (122 A)");
                Assert.True(!app.Lifetime.ApplicationStopping.IsCancellationRequested, "and it goes on");
                tab.Cancel();
                await following;
            }
            for (var i = 0; i < 100 && hub.Count > 0; i++) await Task.Delay(50);
            gate.NewLaunch(endpoint.Address);
            Assert.Equal(HttpStatusCode.Conflict, await HandOver(endpoint.Launcher), "a launch address not yet used (a browser starting) keeps it too");
            Assert.True(!app.Lifetime.ApplicationStopping.IsCancellationRequested, "still running");
        });

        t.Add("web: a web Host without a tab stops when the desktop app asks for its data folder, and records why (S11.2, D182)", async () =>
        {
            using var temp = new TempDir();
            var data = temp.Sub("data");
            var output = new LineWriter();
            // No idle stop of its own within the check: only the hand-over can end it.
            var running = HostProgram.RunAsync(["--web", "--data", data, "--web-root", temp.Sub("no-web")], output, TextWriter.Null, TimeSpan.FromMinutes(10));
            var line = await output.FirstLineAsync(TimeSpan.FromSeconds(20));
            var note = ClipperInstance.ReadNote(data)!;
            // The browser took its launch address and its tab closed since: only then is nothing waiting for a tab.
            using (var json = System.Text.Json.JsonDocument.Parse(line))
            using (var browser = new HttpClient(new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false, UseProxy = false }))
                Assert.Equal(HttpStatusCode.SeeOther, (await browser.GetAsync(json.RootElement.GetProperty("launch").GetString())).StatusCode, "the launch address opens");
            using (var launcher = new HttpClient(new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false, UseProxy = false }) { BaseAddress = new Uri(note.Address!) })
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "control/handover");
                request.Headers.Add(ClipperInstance.LauncherHeader, note.Launcher);
                using var response = await launcher.SendAsync(request);
                Assert.Equal(HttpStatusCode.Accepted, response.StatusCode, "no tab: it agrees");
            }
            Assert.True(await Task.WhenAny(running, Task.Delay(TimeSpan.FromSeconds(30))) == running, "and stops");
            Assert.Equal(0, await running, "normally");
            Assert.True(!File.Exists(ClipperInstance.NotePath(data)), "its note goes with it, so the desktop's Host can take the folder");
            var events = Directory.GetFiles(Path.Combine(data, "diagnostics"), "*.jsonl").SelectMany(File.ReadAllLines);
            Assert.True(events.Any(l => l.Contains(EventCodes.HostHandedOver, StringComparison.Ordinal)), "it records the hand-over");
        });

        t.Add("web: the launcher's Host gives one launch address, so once its tab has closed nothing waits and the desktop can take over (S11.2, D182)", async () =>
        {
            using var temp = new TempDir();
            var data = temp.Sub("data");
            var output = new LineWriter();
            var previous = Environment.GetEnvironmentVariable("CROSSVOICE_CLIPPER_NO_BROWSER");
            // No browser opens in the check: the launch address it would have opened is the printed one, which the check opens instead.
            Environment.SetEnvironmentVariable("CROSSVOICE_CLIPPER_NO_BROWSER", "1");
            Task<int> running;
            try
            {
                running = HostProgram.RunAsync(["--web", "--open", "--data", data, "--web-root", temp.Sub("no-web")], output, TextWriter.Null, TimeSpan.FromMinutes(10));
                var line = await output.FirstLineAsync(TimeSpan.FromSeconds(20));
                using var json = System.Text.Json.JsonDocument.Parse(line);
                using var browser = new HttpClient(new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false, UseProxy = false });
                Assert.Equal(HttpStatusCode.SeeOther, (await browser.GetAsync(json.RootElement.GetProperty("launch").GetString())).StatusCode, "the launch address opens");
            }
            finally
            {
                Environment.SetEnvironmentVariable("CROSSVOICE_CLIPPER_NO_BROWSER", previous);
            }
            var note = ClipperInstance.ReadNote(data)!;
            using (var launcher = new HttpClient(new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false, UseProxy = false }) { BaseAddress = new Uri(note.Address!) })
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "control/handover");
                request.Headers.Add(ClipperInstance.LauncherHeader, note.Launcher);
                using var response = await launcher.SendAsync(request);
                Assert.Equal(HttpStatusCode.Accepted, response.StatusCode, "no second launch address left waiting: it hands over at once");
            }
            Assert.True(await Task.WhenAny(running, Task.Delay(TimeSpan.FromSeconds(30))) == running, "and stops");
        });

        t.Add("web: the Host's command line: a web Host prints its launch line, stops by itself, and frees its folder and note (L2)", async () =>
        {
            using var temp = new TempDir();
            var data = temp.Sub("data");
            var output = new LineWriter();
            var running = HostProgram.RunAsync(["--web", "--data", data, "--web-root", temp.Sub("no-web")], output, TextWriter.Null, TimeSpan.FromMilliseconds(1500));
            var line = await output.FirstLineAsync(TimeSpan.FromSeconds(20));
            using var json = System.Text.Json.JsonDocument.Parse(line);
            var launch = json.RootElement.GetProperty("launch").GetString()!;
            Assert.True(launch.Contains("/launch?code=", StringComparison.Ordinal), "a one-time launch address: " + launch);
            Assert.Equal(InstanceClients.Web, ClipperInstance.ReadNote(data)?.Client, "its note while it runs");
            // A browser takes the launch address; until then the Host waits for it (review of L2).
            using (var browser = new HttpClient(new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false, UseProxy = false }))
                Assert.Equal(HttpStatusCode.SeeOther, (await browser.GetAsync(launch)).StatusCode, "the launch address opens");
            Assert.True(await Task.WhenAny(running, Task.Delay(TimeSpan.FromSeconds(20))) == running, "with no tab it stops by itself");
            Assert.Equal(0, await running, "and ends normally");
            Assert.True(!File.Exists(ClipperInstance.NotePath(data)), "its note goes with it (review of L2)");
            await using var next = HostApp.Build(new ClipperHostOptions { Loopback = true, Engine = new EngineOptions { DataDirectory = data } });
            Assert.True(next is not null, "its folder is free");
        });

        t.Add("web: the launcher (--open) opens a tab of the running web Host without a second Host, and stops where the desktop is open (L2)", async () =>
        {
            using var temp = new TempDir();
            var data = temp.Sub("data");
            var previous = Environment.GetEnvironmentVariable("CROSSVOICE_CLIPPER_NO_BROWSER");
            Environment.SetEnvironmentVariable("CROSSVOICE_CLIPPER_NO_BROWSER", "1");
            try
            {
                await using var app = HostApp.Build(new ClipperHostOptions { Loopback = true, Engine = new EngineOptions { DataDirectory = data } });
                await app.StartAsync();
                var endpoint = LoopbackGate.Endpoint(app)!;
                var output = new LineWriter();
                Assert.Equal(0, await HostProgram.RunAsync(["--web", "--open", "--data", data], output, TextWriter.Null), "it opens a tab and exits");
                using var json = System.Text.Json.JsonDocument.Parse(await output.FirstLineAsync(TimeSpan.FromSeconds(5)));
                var launch = new Uri(json.RootElement.GetProperty("launch").GetString()!);
                Assert.Equal(endpoint.Address.Port, launch.Port, "a launch address of the running Host");
                using var browser = Browser(endpoint, cookie: false);
                Assert.Equal(HttpStatusCode.SeeOther, (await browser.GetAsync(launch.PathAndQuery)).StatusCode, "which the running Host accepts");

                // The desktop's note, of a process that runs (this one): the launcher says so with code 4 and takes nothing.
                var desktopData = temp.Sub("desktop");
                Directory.CreateDirectory(desktopData);
                var started = new DateTimeOffset(System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime());
                File.WriteAllText(ClipperInstance.NotePath(desktopData), System.Text.Json.JsonSerializer.Serialize(
                    new InstanceNoteDto(InstanceClients.Desktop, Environment.ProcessId, started, null, null), HostClient.Json));
                Assert.Equal(HostExitCodes.DataInUse, await HostProgram.RunAsync(["--web", "--open", "--data", desktopData], TextWriter.Null, TextWriter.Null), "code 4");
                Assert.True(!File.Exists(Path.Combine(desktopData, ClipperInstance.LockFile)), "no Host was started there");
            }
            finally
            {
                Environment.SetEnvironmentVariable("CROSSVOICE_CLIPPER_NO_BROWSER", previous);
            }
        });

        t.Add("web: a long call answers at once and ends with its result or its typed error; the desktop's calls answer as before (L2)", async () =>
        {
            using var temp = new TempDir();
            await using var app = HostApp.Build(new ClipperHostOptions { Loopback = true, Engine = new EngineOptions { DataDirectory = temp.Sub("data") } });
            await app.StartAsync();
            var engine = (ClipperEngine)app.Services.GetService(typeof(ClipperEngine))!;
            engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, temp.Sub("Biblioteca")));
            using var http = Browser(LoopbackGate.Endpoint(app)!);
            async Task<(HttpStatusCode Status, string Body)> Change(string path, bool longCall)
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "api/library/change") { Content = JsonContent.Create(new LibraryChangeRequest(path, LibraryChangeMode.Switch), options: HostClient.Json) };
                if (longCall) request.Headers.Add(HostApp.LongHeader, "1");
                using var response = await http.SendAsync(request);
                return (response.StatusCode, (await response.Content.ReadAsStringAsync()).Trim());
            }
            var done = await Change(temp.Sub("Otra"), longCall: true);
            Assert.Equal(HttpStatusCode.OK, done.Status, "a long call starts as 200");
            using (var result = System.Text.Json.JsonDocument.Parse(done.Body))
                Assert.True(result.RootElement.GetProperty("result").GetProperty("root").GetString()!.EndsWith("Otra", StringComparison.Ordinal), "its result: " + done.Body);
            var failed = await Change("relative/path", longCall: true);
            Assert.Equal(HttpStatusCode.OK, failed.Status, "a failed long call is still a 200");
            using (var error = System.Text.Json.JsonDocument.Parse(failed.Body))
                Assert.Equal(ErrorCodes.LibraryPathInvalid, error.RootElement.GetProperty("error").GetProperty("code").GetString(), "with its typed error");
            var plain = await Change("relative/path", longCall: false);
            Assert.Equal(HttpStatusCode.BadRequest, plain.Status, "without the header, the typed error as before");
        });

        t.Add("web: the web client's events come on a WebSocket, behind the same checks (L2)", async () =>
        {
            using var temp = new TempDir();
            await using var app = HostApp.Build(new ClipperHostOptions
            {
                Loopback = true,
                Engine = new EngineOptions { DataDirectory = temp.Sub("data"), RecycleBin = new FakeRecycleBin(temp.Sub("bin")) },
            });
            await app.StartAsync();
            var endpoint = LoopbackGate.Endpoint(app)!;
            var engine = (ClipperEngine)app.Services.GetService(typeof(ClipperEngine))!;
            engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, temp.Sub("Biblioteca")));
            var socketAddress = new Uri($"ws://127.0.0.1:{endpoint.Address.Port}/api/events/socket");
            var origin = $"http://127.0.0.1:{endpoint.Address.Port}";
            using (var stranger = new System.Net.WebSockets.ClientWebSocket())
            {
                stranger.Options.SetRequestHeader("Origin", origin);
                var refused = false;
                try { await stranger.ConnectAsync(socketAddress, CancellationToken.None); }
                catch (System.Net.WebSockets.WebSocketException) { refused = true; }
                Assert.True(refused, "no cookie, no socket");
            }
            using var socket = new System.Net.WebSockets.ClientWebSocket();
            socket.Options.SetRequestHeader("Origin", origin);
            socket.Options.SetRequestHeader("Cookie", ApiInfo.LoopbackCookie(endpoint.Address.Port) + "=" + endpoint.Key);
            await socket.ConnectAsync(socketAddress, CancellationToken.None);
            var hub = (EventHub)app.Services.GetService(typeof(EventHub))!;
            for (var i = 0; i < 100 && hub.Count == 0; i++) await Task.Delay(50);
            Assert.Equal(1, hub.Count, "the socket counts as a tab");
            engine.CreateProject("Mandalorian");
            var buffer = new byte[4096];
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var seen = false;
            while (!seen)
            {
                var received = await socket.ReceiveAsync(buffer, limit.Token);
                seen = System.Text.Encoding.UTF8.GetString(buffer, 0, received.Count).Contains(HostEventKinds.ProjectsChanged, StringComparison.Ordinal);
            }
            Assert.True(seen, "an event on the socket");
            await socket.CloseAsync(System.Net.WebSockets.WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
            for (var i = 0; i < 100 && hub.Count > 0; i++) await Task.Delay(50);
            Assert.Equal(0, hub.Count, "a closed socket no longer counts");
        });

        t.Add("web: a launcher opens only a launch address of the Host its note names, and only a Host that answers as Clipper (L2)", async () =>
        {
            using var temp = new TempDir();
            // Something else on the note's port: a server that answers 200 and a launch address of its own choosing.
            var builder = WebApplication.CreateSlimBuilder();
            builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
            await using var other = builder.Build();
            var status = HttpStatusCode.NoContent;
            other.MapGet("/control/status", () => Results.StatusCode((int)status));
            other.MapPost("/control/launch", () => Results.Json(new { launch = "file:///home/ana/x.desktop" }));
            await other.StartAsync();
            var address = other.Urls.First().TrimEnd('/') + "/";
            var started = new DateTimeOffset(System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime());
            var note = new InstanceNoteDto(InstanceClients.Web, Environment.ProcessId, started, address, "secret");
            Directory.CreateDirectory(temp.Sub("data"));
            File.WriteAllText(ClipperInstance.NotePath(temp.Sub("data")), System.Text.Json.JsonSerializer.Serialize(note, HostClient.Json));
            var found = await ClipperInstance.FindAsync(temp.Sub("data"));
            Assert.True(found is not null, "it answers as the note says");
            await Assert.FailsAsync(ErrorCodes.HostUnreachable, () => ClipperInstance.RequestLaunchAsync(found!));
            status = HttpStatusCode.OK;
            Assert.Equal(null, await ClipperInstance.FindAsync(temp.Sub("data")), "a 200 is not Clipper's answer");
        });

        t.Add("web: a Host that stops ends every event stream at once, so a tab says so without waiting (L2)", async () =>
        {
            using var temp = new TempDir();
            await using var app = HostApp.Build(new ClipperHostOptions { Loopback = true, Engine = new EngineOptions { DataDirectory = temp.Sub("data") } });
            await app.StartAsync();
            var endpoint = LoopbackGate.Endpoint(app)!;
            using var client = new HostClient(endpoint.Address, endpoint.Key);
            var ended = new TaskCompletionSource();
            var following = Task.Run(async () =>
            {
                try { await foreach (var _ in client.EventsAsync()) { } }
                catch (Exception) { }
                ended.TrySetResult();
            });
            await Task.Delay(500);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            await app.StopAsync();
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"the stop does not wait for the open stream ({watch.Elapsed.TotalSeconds:0.0} s)");
            Assert.True(await Task.WhenAny(ended.Task, Task.Delay(TimeSpan.FromSeconds(5))) == ended.Task, "the stream ended");
        });

        t.Add("web: the Host serves the web client from its origin with a content security policy, and the page for any other path (L2)", async () =>
        {
            using var temp = new TempDir();
            var root = temp.Sub("web");
            Directory.CreateDirectory(Path.Combine(root, "assets"));
            File.WriteAllText(Path.Combine(root, "index.html"), "<!doctype html><title>Clipper</title>");
            File.WriteAllText(Path.Combine(root, "assets", "app-3f9a.js"), "console.log(1)");
            await using var app = HostApp.Build(new ClipperHostOptions { Loopback = true, Engine = new EngineOptions { DataDirectory = temp.Sub("data") }, WebRoot = root });
            await app.StartAsync();
            var endpoint = LoopbackGate.Endpoint(app)!;
            using var http = Browser(endpoint);
            using var stranger = Browser(endpoint, cookie: false);
            Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.GetAsync("/")).StatusCode, "no cookie, no page");
            Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.GetAsync("/assets/app-3f9a.js")).StatusCode, "nor its files");
            var page = await http.GetAsync("/");
            Assert.Equal(HttpStatusCode.OK, page.StatusCode, "the page");
            Assert.Equal("text/html", page.Content.Headers.ContentType?.MediaType, "as HTML");
            var policy = page.Headers.TryGetValues("Content-Security-Policy", out var csp) ? csp.Single() : "";
            Assert.True(policy.Contains("default-src 'self'", StringComparison.Ordinal) && policy.Contains("script-src 'self'", StringComparison.Ordinal)
                && policy.Contains("frame-ancestors 'none'", StringComparison.Ordinal) && !policy.Contains("unsafe-eval", StringComparison.Ordinal), "this origin only: " + policy);
            Assert.Equal("no-store", page.Headers.CacheControl?.ToString(), "never kept");
            var script = await http.GetAsync("/assets/app-3f9a.js");
            Assert.True(script.StatusCode == HttpStatusCode.OK && script.Headers.CacheControl?.ToString().Contains("immutable", StringComparison.Ordinal) == true, "a built file, kept");
            var deep = await http.GetAsync("/projects/whatever");
            Assert.True(deep.StatusCode == HttpStatusCode.OK && (await deep.Content.ReadAsStringAsync()).Contains("<title>Clipper</title>", StringComparison.Ordinal), "any page path is the page");
            Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/api/nothing-here")).StatusCode, "an unknown API path is not the page");
            Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/status")).StatusCode, "the API itself");
            await using var bare = HostApp.Build(new ClipperHostOptions { Loopback = true, Engine = new EngineOptions { DataDirectory = temp.Sub("data2") } });
            await bare.StartAsync();
            using var bareHttp = Browser(LoopbackGate.Endpoint(bare)!);
            Assert.Equal(HttpStatusCode.NotFound, (await bareHttp.GetAsync("/")).StatusCode, "a Host without the web client serves only the API");
        });

        t.Add("web: the folder browser lists folders and chosen files without hidden ones, creates folders by Windows' rules, and says what it cannot open (L2)", async () =>
        {
            using var temp = new TempDir();
            var folder = temp.Sub("Modelos");
            Directory.CreateDirectory(Path.Combine(folder, "Alpha", "uno"));
            Directory.CreateDirectory(Path.Combine(folder, "Alpha", "dos"));
            Directory.CreateDirectory(Path.Combine(folder, "beta"));
            File.WriteAllText(Path.Combine(folder, "model.gguf"), "x");
            File.WriteAllText(Path.Combine(folder, "MODEL2.GGUF"), "xy");
            File.WriteAllText(Path.Combine(folder, "notes.txt"), "z");
            var hidden = Path.Combine(folder, OperatingSystem.IsWindows() ? "Oculta" : ".oculta");
            Directory.CreateDirectory(hidden);
            if (OperatingSystem.IsWindows()) File.SetAttributes(hidden, File.GetAttributes(hidden) | FileAttributes.Hidden);
            var engine = new ClipperEngine(new EngineOptions { DataDirectory = temp.Sub("data") });

            var list = engine.ListFolder(new FolderListRequest(folder, ["gguf"]));
            Assert.Equal("Alpha|beta|model.gguf|MODEL2.GGUF", string.Join("|", list.Entries.Select(e => e.Name)), "folders first, then the chosen files, without hidden ones");
            var alpha = list.Entries[0];
            Assert.True(alpha.IsFolder && alpha.Folders == 2 && alpha.Empty == false && alpha.Readable, "a folder's folders are counted");
            Assert.True(list.Entries[1].Empty == true, "an empty folder");
            Assert.Equal(2L, list.Entries[3].SizeBytes, "a file's size");
            Assert.Equal("Alpha|beta", string.Join("|", engine.ListFolder(new FolderListRequest(folder)).Entries.Select(e => e.Name)), "folders only, without extensions");
            Assert.Equal(folder, list.Parts[^1].Path, "the last part is the folder");
            Assert.Equal(Path.GetPathRoot(folder)!, list.Parts[0].Path, "the first is the root");
            Assert.Equal(temp.Path, list.Parent, "its parent");
            Assert.Fails(ErrorCodes.FilesNotFound, () => engine.ListFolder(new FolderListRequest(Path.Combine(folder, "missing"))));
            Assert.Fails(ErrorCodes.FilesNotFound, () => engine.ListFolder(new FolderListRequest(Path.Combine(folder, "notes.txt"))));
            Assert.Fails(ErrorCodes.FilesNotFound, () => engine.ListFolder(new FolderListRequest("relative/path")));

            var created = engine.CreateFolder(new FolderCreateRequest(folder, "  Biblioteca  "));
            Assert.True(created.Name == "Biblioteca" && Directory.Exists(Path.Combine(folder, "Biblioteca")), "a new folder, its name trimmed");
            Assert.Fails(ErrorCodes.FilesExists, () => engine.CreateFolder(new FolderCreateRequest(folder, "biblioteca")));
            foreach (var bad in new[] { "", "Mando: S1", "CON", "nul.txt", "fin.", "..", new string('a', 256) })
                Assert.Fails(ErrorCodes.FilesNameInvalid, () => engine.CreateFolder(new FolderCreateRequest(folder, bad)));
            Assert.Fails(ErrorCodes.FilesNotFound, () => engine.CreateFolder(new FolderCreateRequest(Path.Combine(folder, "missing"), "x")));

            var places = engine.GetPlaces();
            Assert.Equal(Path.DirectorySeparatorChar.ToString(), places.Separator, "the system's separator");
            Assert.True(places.Places.Any(p => p.Kind == PlaceKinds.Home && Directory.Exists(p.Path)), "the home folder");
            Assert.True(places.Drives.Count > 0 && places.Drives.All(d => Directory.Exists(d.Path)), "the drives or mounts");
            if (!OperatingSystem.IsWindows()) Assert.Equal("/", places.Drives[0].Path, "the root first on Linux");

            // Through the Host, as the web client calls it.
            await using var app = TestHost.Build(new EngineOptions { DataDirectory = temp.Sub("hostdata") });
            await app.StartAsync();
            using var raw = TestHost.Raw(app);
            var listed = await raw.PostAsJsonAsync("api/files/list", new FolderListRequest(folder, ["gguf"]), HostClient.Json);
            Assert.Equal(HttpStatusCode.OK, listed.StatusCode, "the list over the API");
            Assert.Equal(5, (await listed.Content.ReadFromJsonAsync<FolderListDto>(HostClient.Json))!.Entries.Count, "its entries, with the new folder");
            var missing = await raw.PostAsJsonAsync("api/files/list", new FolderListRequest(Path.Combine(folder, "missing")), HostClient.Json);
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode, "a missing folder");
            Assert.Equal(ErrorCodes.FilesNotFound, (await missing.Content.ReadFromJsonAsync<ApiErrorDto>(HostClient.Json))!.Code, "with its code");
            var badName = await raw.PostAsJsonAsync("api/files/folder", new FolderCreateRequest(folder, "a/b"), HostClient.Json);
            Assert.Equal(HttpStatusCode.BadRequest, badName.StatusCode, "a name Windows refuses");
            Assert.Equal(HttpStatusCode.OK, (await raw.GetAsync("api/files/places")).StatusCode, "the places");
            var reveal = await raw.PostAsJsonAsync("api/files/reveal", new RevealRequest(Path.Combine(folder, "missing")), HostClient.Json);
            Assert.Equal(HttpStatusCode.NotFound, reveal.StatusCode, "a folder that does not exist is not opened");
        });

        t.AddLinux("web: the folder browser says a folder cannot be opened when the system does not let Clipper read it (L2, Linux)", () =>
        {
            if (OperatingSystem.IsWindows()) return;
            using var temp = new TempDir();
            var locked = temp.Sub("cerrada");
            Directory.CreateDirectory(Path.Combine(locked, "dentro"));
            var engine = new ClipperEngine(new EngineOptions { DataDirectory = temp.Sub("data") });
            File.SetUnixFileMode(locked, UnixFileMode.None);
            try
            {
                Assert.Fails(ErrorCodes.FilesAccessDenied, () => engine.ListFolder(new FolderListRequest(locked)));
                var parent = engine.ListFolder(new FolderListRequest(temp.Path));
                var entry = parent.Entries.Single(e => e.Name == "cerrada");
                Assert.True(!entry.Readable && entry.Folders is null, "its parent lists it as one that cannot be opened");
            }
            finally
            {
                File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
        });

        t.Add("web: the Linux user folders come from user-dirs.dirs, and the user's mounts from mountinfo (L2)", () =>
        {
            var dirs = "XDG_DESKTOP_DIR=\"$HOME/Escritorio\"\nXDG_DOWNLOAD_DIR=\"$HOME/Descargas\"\nXDG_VIDEOS_DIR=\"$HOME/Vídeos\"\nXDG_MUSIC_DIR=\"$HOME/\"\n";
            Assert.Equal("/home/ana/Escritorio", Engine.Infrastructure.Platform.LinuxSystem.UserFolderFromUserDirs(dirs, "/home/ana", "DESKTOP"), "the desktop");
            Assert.Equal("/home/ana/Vídeos", Engine.Infrastructure.Platform.LinuxSystem.UserFolderFromUserDirs(dirs, "/home/ana", "VIDEOS"), "the videos");
            Assert.Equal(null, Engine.Infrastructure.Platform.LinuxSystem.UserFolderFromUserDirs(dirs, "/home/ana", "MUSIC"), "the home itself means none");
            Assert.Equal(null, Engine.Infrastructure.Platform.LinuxSystem.UserFolderFromUserDirs(dirs, "/home/ana", "PICTURES"), "a folder it does not name");
            var mountinfo = string.Join("\n",
                "22 1 259:2 / / rw,relatime shared:1 - ext4 /dev/nvme0n1p2 rw",
                "25 22 0:5 / /proc rw - proc proc rw",
                "61 22 7:3 / /snap/firefox/123 ro - squashfs /dev/loop3 ro",
                "90 22 8:17 / /media/ana/Datos\\040USB rw,nosuid shared:50 - exfat /dev/sdb1 rw",
                "91 22 8:33 / /mnt/backup rw shared:51 - btrfs /dev/sdc1 rw",
                "92 22 0:60 / /run/media/ana/tmp rw - tmpfs tmpfs rw",
                "93 22 0:61 / /home/ana/.cache/doc rw - fuse.portal portal rw");
            Assert.Equal("/|/media/ana/Datos USB|/mnt/backup", string.Join("|", Engine.Infrastructure.Platform.LinuxSystem.UserMountsOf(mountinfo)),
                "the root and the real file systems a user mounts");
        });
    }
}

/// <summary>Collects what a Host writes on its output, and gives its first line.</summary>
sealed class LineWriter : StringWriter
{
    readonly TaskCompletionSource<string> _first = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public override void WriteLine(string? value)
    {
        base.WriteLine(value);
        _first.TrySetResult(value ?? "");
    }

    public async Task<string> FirstLineAsync(TimeSpan limit) =>
        await Task.WhenAny(_first.Task, Task.Delay(limit)) == _first.Task ? await _first.Task : throw new TimeoutException("no line from the Host");
}
