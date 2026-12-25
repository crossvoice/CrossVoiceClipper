using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Reports;
using CrossVoiceClipper.Host;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace CrossVoiceClipper.Tests;

/// <summary>Error reports (S10, D138; S11.4b, D197, D199): the diagnostics gathered with names and paths replaced and the text
/// «Informar en GitHub» copies; and the version notice (D136). Nothing reaches the network.</summary>
static class ReportTests
{
    internal static readonly IReadOnlyDictionary<string, string> Words = ReportCatalog.TokenKinds.ToDictionary(k => k, k => k switch
    {
        "project" => "proyecto", "source" => "fuente", "file" => "archivo", "folder" => "carpeta", "character" => "personaje",
        "library" => "biblioteca", "user" => "usuario", "computer" => "equipo", "removed" => "texto de una herramienta, quitado", _ => k,
    });

    /// <summary>An HTTP answer inside the test process (the version notice's reads): it answers with <see cref="Answer"/> and keeps every
    /// request it got.</summary>
    sealed class FakeService : HttpMessageHandler
    {
        public readonly List<(HttpRequestMessage Request, byte[] Body)> Requests = [];
        public Func<int, HttpResponseMessage> Answer { get; set; } = _ => new HttpResponseMessage(HttpStatusCode.NotFound);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? [] : await request.Content.ReadAsByteArrayAsync(cancellationToken);
            Requests.Add((request, body));
            return Answer(Requests.Count);
        }
    }

    sealed class Card : IGpuProbe
    {
        public GpuDto Probe() => new("NVIDIA GeForce RTX 5090", 32L << 30, "591.44", "12.0", GpuStatus.Compatible, "GPU-only");
    }

    sealed class World : IDisposable
    {
        public readonly TempDir Temp = new();
        public readonly ManualTime Time = new(DateTimeOffset.UtcNow);
        public readonly ClipperEngine Engine;

        public World()
        {
            Engine = new ClipperEngine(new EngineOptions
            {
                DataDirectory = Temp.Sub("data"), RecycleBin = new FakeRecycleBin(Temp.Sub("bin")), Time = Time,
                Models = TestPc.Models(new Card()),
                Reports = new ReportsOptions { OperatingSystem = "Windows 11 Pro 24H2 (26100)" },
            });
            Engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, Temp.Sub("Biblioteca")));
        }

        public string Library => Temp.Sub("Biblioteca");

        public void Dispose()
        {
            Engine.ShutdownAsync().Wait(TimeSpan.FromSeconds(10));
            Temp.Dispose();
        }
    }

    public static void Register(TestRunner t)
    {
        t.Add("reports: names and paths are replaced, the same value with the same word (D138 point 4)", () =>
        {
            var user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var redactor = new ReportRedactor(Words, [(@"D:\Clipper\Biblioteca", "library"), (user, "%USERPROFILE%")],
                [("Mandalorian", "project"), ("Temporada 2", "source"), ("S01E03.mkv", "file"), ("Din Djarin", "character")], "ana", "PC-DE-ANA");
            var args = redactor.Args("source.origin_lost", new Dictionary<string, string>
            {
                ["name"] = "Temporada 2", ["path"] = user + @"\Vídeos\Temporada 2", ["project"] = "Mandalorian", ["reason"] = "missing",
            });
            Assert.Equal("‹fuente 1›", args["name"], "the source's name");
            Assert.Equal(@"%USERPROFILE%\Vídeos\‹fuente 1›", args["path"], "a path under the user's folder, its source part as the source");
            Assert.Equal("‹proyecto 1›", args["project"], "the project");
            Assert.Equal("missing", args["reason"], "a reason stays");
            var other = redactor.Args("voice.renamed", new Dictionary<string, string> { ["from"] = "Din Djarin", ["to"] = "Mando" });
            Assert.Equal("‹personaje 1›", other["from"], "a known character");
            Assert.Equal("‹personaje 2›", other["to"], "a new character gets the next number");
            var detail = redactor.Detail("project.rename_blocked",
                @"IOException: D:\Clipper\Biblioteca\Mandalorian\clips\0f3c9a6e5b7d4c21.wav is used by PC-DE-ANA\ana", new Dictionary<string, string>(), out var removed);
            Assert.True(!removed && detail is not null, "Clipper's own detail stays");
            Assert.Equal(@"IOException: ‹biblioteca›\‹proyecto 1›\clips\0f3c9a6e5b7d4c21.wav is used by ‹equipo›\‹usuario›", detail!, "the detail");
            var id = Guid.NewGuid().ToString("D");
            var lost = redactor.Args("source.origin_lost", new Dictionary<string, string> { ["name"] = "Episodios", ["path"] = @"F:\Series\Episodios", ["project"] = id });
            Assert.Equal(@"F:\‹carpeta 1›\‹fuente 2›", lost["path"], "a folder already named in the event keeps its word");
            Assert.Equal(id, lost["project"], "an identity stays");
            var unknown = redactor.Path(@"E:\Grabaciones\Mis cosas\sesion.wav");
            Assert.Equal(@"E:\‹carpeta 2›\‹carpeta 3›\‹archivo 1›", unknown, "an unknown path keeps only its drive, numbered after the folders before it");
            Assert.True(!redactor.Text("Mandalorianos y Mandalorian").Contains("Mandalorian y", StringComparison.Ordinal)
                && redactor.Text("Mandalorianos y Mandalorian") == "Mandalorianos y ‹proyecto 1›", "a name is replaced only as a whole word");
        });

        t.Add("reports: a detail a tool wrote never goes, so no transcript does (D33)", () =>
        {
            var redactor = new ReportRedactor(Words, [], [], null, null);
            var transcript = "llama-server answered 500: {\"error\":\"I can bring you in warm, or I can bring you cold\"}";
            Assert.True(redactor.Detail("extraction.failed", transcript, new Dictionary<string, string>(), out var removed) is null && removed, "the local model's answer");
            Assert.True(redactor.Detail("unexpected", "System.Exception: llama-server said «I can bring you in warm»", new Dictionary<string, string>(), out removed) is null && removed,
                "any detail that names the local model");
            Assert.True(redactor.Detail("extraction.translation_failed", "any text", new Dictionary<string, string>(), out removed) is null && removed, "a translation's");
            Assert.True(redactor.Detail("link.download_failed", "ERROR: [youtube] Video title here", new Dictionary<string, string>(), out removed) is null && removed, "yt-dlp's output");
            Assert.True(redactor.Detail("storage.failed", "SQLite Error 5: 'database is locked'.", new Dictionary<string, string>(), out removed) is not null && !removed, "Clipper's own detail stays");
            // Texts that name no tool but carry the inference process's reply, wrapped in an «unexpected» (review of S10).
            Assert.True(redactor.Detail("unexpected", "System.IO.InvalidDataException: unreadable reply to «transcribe»: {\"segments\":[{\"start\":1.2,\"text\":\"I can bring you in warm\"}]}",
                new Dictionary<string, string>(), out removed) is null && removed, "the inference process's reply");
            Assert.True(redactor.Detail("unexpected", "a reply that belongs to another request: {\"id\":7,\"text\":\"or I can bring you cold\"}",
                new Dictionary<string, string>(), out removed) is null && removed, "another request's reply");
            Assert.True(redactor.Detail("source.disk_full", "No space left on device while writing", new Dictionary<string, string>(), out removed) is null && removed, "FFmpeg's text without its name");
        });

        t.Add("reports: a path with spaces inside a detail is replaced whole (review of S10)", () =>
        {
            var user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var redactor = new ReportRedactor(Words, [(user, "%USERPROFILE%")], [("Star Wars The Mandalorian Season 2", "source")], null, null);
            var quoted = redactor.Detail("unexpected", @"System.UnauthorizedAccessException: Access to the path 'E:\Series\Star Wars The Mandalorian Season 2\Extras' is denied.",
                new Dictionary<string, string> { ["source"] = Guid.NewGuid().ToString("D") }, out var removed)!;
            Assert.Equal(@"System.UnauthorizedAccessException: Access to the path 'E:\‹carpeta 1›\‹fuente 1›\‹carpeta 2›' is denied.", quoted, "a quoted path, whole");
            var file = redactor.Detail("unexpected", "Could not find " + user + @"\Videos\The Child Returns.mkv while copying", new Dictionary<string, string>(), out removed)!;
            Assert.Equal(@"Could not find %USERPROFILE%\Videos\‹archivo 1› while copying", file, "an unquoted file with spaces, up to its extension");
            var folder = redactor.Detail("unexpected", @"D:\Grabaciones\Mis sesiones de voz is not reachable", new Dictionary<string, string>(), out removed)!;
            Assert.True(!folder.Contains("sesiones", StringComparison.Ordinal) && !folder.Contains("Grabaciones", StringComparison.Ordinal), "an unquoted folder never half-named: " + folder);
        });

        t.Add("reports: the preview gathers the last 7 days' errors and warnings, newest first", () =>
        {
            using var w = new World();
            var now = w.Time.Now;
            w.Time.Now = now.AddDays(-8);
            w.Engine.Log(DiagnosticLevels.Error, ErrorCodes.StorageFailed, null, "too old");
            w.Time.Now = now.AddMinutes(-10);
            w.Engine.Log(DiagnosticLevels.Info, EventCodes.ProjectCreated, ClipperException.Arg("name", "Mandalorian"));
            w.Engine.Log(DiagnosticLevels.Warning, EventCodes.SourceOriginLost, ClipperException.Arg("name", "Temporada 2"));
            w.Time.Now = now.AddMinutes(-5);
            w.Engine.Log(DiagnosticLevels.Error, ErrorCodes.ExtractionFailed, ClipperException.Arg("reason", "llm"), "llama-server answered 500: «I can bring you in warm»");
            w.Time.Now = now;
            var preview = w.Engine.PreviewReport(new ReportPreviewRequest(Languages.Spanish, Words));
            Assert.Equal(2, preview.Events.Count, "errors and warnings of the last 7 days, no information");
            Assert.True(preview.Events[0].Code == ErrorCodes.ExtractionFailed && preview.Events[1].Code == EventCodes.SourceOriginLost, "newest first");
            Assert.True(preview.Events[0].Detail is null && preview.Events[0].DetailRemoved, "the local model's text left out");
            Assert.True(preview.Events[1].Args["name"].StartsWith("‹", StringComparison.Ordinal), "the source's name replaced");
            Assert.True(preview.Errors == 1 && preview.Warnings == 1, "the counts");
            Assert.True(preview.System is { GpuName: "NVIDIA GeForce RTX 5090", GpuDriver: "591.44", OperatingSystem: "Windows 11 Pro 24H2 (26100)", Language: "es" }, "the PC facts");
            Assert.True(!JsonSerializer.Serialize(preview).Contains("warm", StringComparison.Ordinal), "nothing of the transcript anywhere in the preview");
        });

        t.Add("reports: the copied text is the diagnostics in one code block, in English, as 121 B shows it (D199)", () =>
        {
            var preview = new ReportPreviewDto(new ReportSystemDto("0.24.0", "es", "Windows 11 Pro 24H2 (26100)", "NVIDIA GeForce RTX 5090", 32L << 30, "591.44"),
            [
                new ReportEventDto(new DateTimeOffset(2026, 12, 7, 10, 42, 13, TimeSpan.Zero), DiagnosticLevels.Error, ErrorCodes.ExtractionFailed,
                    new Dictionary<string, string> { ["name"] = "‹file 3›", ["reason"] = "llm" }, null, true),
                new ReportEventDto(new DateTimeOffset(2026, 12, 7, 9, 5, 40, TimeSpan.Zero), DiagnosticLevels.Warning, EventCodes.SourceOriginLost,
                    new Dictionary<string, string> { ["path"] = @"%USERPROFILE%\‹folder 1›" }, "first line\r\nsecond line", false),
            ], 1, 1);
            var text = ReportIssue.Text(preview, e => "Title of " + e.Code);
            const string Expected = "### Diagnostics\n\nCopied by CrossVoice Clipper's «Report on GitHub». The names and paths of the PC are replaced.\n\n"
                + "```text\n"
                + "Clipper  0.24.0 · Spanish\n"
                + "OS       Windows 11 Pro 24H2 (26100)\n"
                + "GPU      NVIDIA GeForce RTX 5090 · 32 GB · driver 591.44\n"
                + "Events   2 in the last 7 days (1 error, 1 warning)\n"
                + "\n2026-12-07 10:42:13 UTC · error · extraction.failed\n"
                + "  Title of extraction.failed\n"
                + "  Data: name = ‹file 3› · reason = llm\n"
                + "  Detail: ‹a tool's text, left out›\n"
                + "\n2026-12-07 09:05:40 UTC · warning · source.origin_lost\n"
                + "  Title of source.origin_lost\n"
                + @"  Data: path = %USERPROFILE%\‹folder 1›" + "\n"
                + "  Detail: first line\n"
                + "          second line\n"
                + "```\n";
            Assert.Equal(Expected, text, "the exact text (the web client's issueText writes the same)");
            var none = ReportIssue.Text(preview with { System = preview.System with { GpuName = null, GpuMemoryBytes = null, GpuDriver = null }, Events = [], Errors = 0, Warnings = 0 }, _ => "");
            Assert.True(none.Contains("GPU      no NVIDIA card was found\n", StringComparison.Ordinal) && none.Contains("Events   0 in the last 7 days (0 errors, 0 warnings)\n", StringComparison.Ordinal),
                "no card and no events");
        });

        t.Add("reports: the copied text keeps within GitHub's limit with the newest events, and nothing breaks out of its block", () =>
        {
            var events = Enumerable.Range(0, 300).Select(i => new ReportEventDto(new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero).AddSeconds(-i), DiagnosticLevels.Error,
                ErrorCodes.StorageFailed, new Dictionary<string, string> { ["n"] = i.ToString(System.Globalization.CultureInfo.InvariantCulture) }, new string('x', 400), false)).ToList();
            var preview = new ReportPreviewDto(new ReportSystemDto("0.24.0", "en", "Linux", null, null, null), events, 340, 0);
            var text = ReportIssue.Text(preview, e => "Title");
            Assert.True(text.Length <= ReportCatalog.MaxIssueText, $"within the limit ({text.Length})");
            var kept = Regex.Matches(text, "UTC · error").Count;
            Assert.True(kept is > 0 and < 300 && text.Contains($"· the newest {kept} go", StringComparison.Ordinal), $"says how many go ({kept})");
            Assert.True(text.Contains("  Data: n = 0\n", StringComparison.Ordinal) && !text.Contains("  Data: n = 299\n", StringComparison.Ordinal), "the newest ones");

            var tricky = new ReportPreviewDto(new ReportSystemDto("0.24.0", "en", "Windows", null, null, null),
            [
                new ReportEventDto(DateTimeOffset.UnixEpoch, DiagnosticLevels.Error, ErrorCodes.Unexpected, new Dictionary<string, string> { ["v"] = "a\nb" },
                    "```\n@someone ```` \u202Eevil\u0007", false),
            ], 1, 0);
            var safe = ReportIssue.Text(tricky, _ => "Title\nwith a line");
            Assert.True(safe.Contains("\n`````text\n", StringComparison.Ordinal) && safe.EndsWith("\n`````\n", StringComparison.Ordinal), "the fence is longer than any run in the text");
            Assert.True(safe.Contains("  Title with a line\n", StringComparison.Ordinal) && safe.Contains("  Data: v = a b\n", StringComparison.Ordinal), "a title and data stay on one line");
            Assert.True(!safe.Contains('\u202E') && !safe.Contains('\u0007'), "direction marks and control characters are left out");
        });

        t.Add("host: the diagnostics to copy and the count of new errors over the named pipe; no route sends a report (S11.4b)", async () =>
        {
            using var temp = new TempDir();
            var app = TestHost.Build(new EngineOptions
            {
                DataDirectory = temp.Sub("data"), RecycleBin = new FakeRecycleBin(temp.Sub("bin")),
                Models = TestPc.Models(new Card()),
                Reports = new ReportsOptions { OperatingSystem = "Windows 11" },
            });
            await app.StartAsync();
            using var client = TestHost.Client(app);
            try
            {
                var before = DateTimeOffset.UtcNow.AddSeconds(-1);
                await client.ReportAsync([new DiagnosticEventDto(DateTimeOffset.UtcNow, DiagnosticLevels.Error, ErrorCodes.Unexpected, new Dictionary<string, string>(), "boom", "desktop")]);
                Assert.Equal(1, await client.DiagnosticErrorsAsync(before), "one new error");
                Assert.Equal(0, await client.DiagnosticErrorsAsync(DateTimeOffset.UtcNow.AddSeconds(5)), "none after it");
                var preview = await client.PreviewReportAsync(new ReportPreviewRequest(Languages.Spanish, Words));
                Assert.True(preview.Events.Any(e => e.Code == ErrorCodes.Unexpected), "the Desktop's error is in the preview");
                var routes = app.Services.GetServices<Microsoft.AspNetCore.Routing.EndpointDataSource>().SelectMany(d => d.Endpoints)
                    .OfType<Microsoft.AspNetCore.Routing.RouteEndpoint>().Select(e => e.RoutePattern.RawText ?? "").ToList();
                Assert.True(routes.Contains("/api/reports/preview") && !routes.Any(r => r.Contains("reports/send", StringComparison.Ordinal) || r.Contains("reports/sent", StringComparison.Ordinal)),
                    "only the preview route is left");
            }
            finally
            {
                await app.StopAsync();
                await app.DisposeAsync();
            }
        });

        t.Add("reports: a cut never splits a character, and half a character never stays", () =>
        {
            Assert.Equal("ab…", ReportRedactor.Cut("ab\U0001F600cd", 4), "an emoji at the limit is left out whole");
            Assert.Equal("ab\U0001F600…", ReportRedactor.Cut("ab\U0001F600cd", 5), "an emoji before the limit stays whole");
            Assert.Equal("a…", ReportRedactor.Cut("aéio", 3), "an accented letter is one character");
            Assert.Equal("short", ReportRedactor.Cut("short", 5), "a text within the limit is not cut");
            Assert.Equal("xyz\U0001F600", ReportRedactor.Sanitize("x\uD83Dy\uDE00z\U0001F600"), "half characters go, whole ones stay");

            using var w = new World();
            // A detail with half a character and an emoji at its 1500-character limit.
            w.Engine.Log(DiagnosticLevels.Error, ErrorCodes.StorageFailed, null, "\uDE00" + new string('x', 1498) + "\U0001F600 tail");
            var preview = w.Engine.PreviewReport(new ReportPreviewRequest(Languages.Spanish, Words));
            Assert.True(preview.Events.Count == 1 && preview.Events[0].Detail is { } shown && shown.Length <= 1500 && shown.EndsWith('…')
                && !shown.Contains('\uDE00'), "the detail shown is cut before the emoji and without the half character");
        });

        t.Add("update check: versions, drafts and pre-releases, files and failures (D136)", async () =>
        {
            Assert.True(UpdateCheck.IsNewer("v0.11.0", "0.10.0") && !UpdateCheck.IsNewer("0.10.0", "0.10.0") && !UpdateCheck.IsNewer("0.9.9", "0.10.0"), "the comparison");
            Assert.True(UpdateCheck.IsNewer("v1.2.0", "1.2.0-rc.1"), "the release is newer than its own trial versions");
            Assert.True(!UpdateCheck.IsNewer("1.1.0", "1.2.0-rc.1") && !UpdateCheck.IsNewer("1.2.0", "1.2.0+a-b") && !UpdateCheck.IsNewer("1.2.0-rc.2", "1.2.0"),
                "a trial version is newer than the release before it, a build's mark is not a trial version, and a trial version is never newer than its release");
            Assert.True(UpdateCheck.Parse("0.11.0-beta.1") == (0, 11, 0) && UpdateCheck.Parse("latest") is null, "the parse");
            byte[] Release(string tag, bool draft = false, bool pre = false, string url = "https://github.com/crossvoice/clipper/releases/tag/v0.11.0") =>
                JsonSerializer.SerializeToUtf8Bytes(new { tag_name = tag, html_url = url, draft, prerelease = pre });
            var newer = UpdateCheck.Read(Release("v0.11.0"), "0.10.0");
            Assert.True(newer.Newer && newer.Latest == "0.11.0" && newer.Page?.Host == "github.com", "a newer release with its page");
            Assert.Equal("Current", UpdateCheck.Read(Release("v0.10.0"), "0.10.0").Outcome, "the same version");
            Assert.Equal("Newer", UpdateCheck.Read(Release("v0.10.0"), "0.10.0-rc.1").Outcome, "the release of the trial version in use");
            Assert.Equal("NotRelease", UpdateCheck.Read(Release("v0.12.0", pre: true), "0.10.0").Outcome, "a pre-release is never offered");
            Assert.Equal("NotRelease", UpdateCheck.Read(Release("v0.12.0", draft: true), "0.10.0").Outcome, "nor a draft");
            Assert.True(UpdateCheck.Read(Release("v0.11.0", url: "http://example.com/x"), "0.10.0").Page is null, "only an https page opens");
            Assert.Equal("Malformed", UpdateCheck.Read(Encoding.UTF8.GetBytes("<html>"), "0.10.0").Outcome, "an unreadable answer");
            using var temp = new TempDir();
            var file = temp.Sub("latest.json");
            File.WriteAllBytes(file, Release("v0.11.0"));
            Assert.True(UpdateCheck.Source(file)?.IsFile == true, "a test file as the source");
            Assert.True((await UpdateCheck.CheckAsync("0.10.0", UpdateCheck.Source(file)!)).Newer, "read from a file");
            Assert.True(UpdateCheck.Source("ftp://example.com/x") is null && UpdateCheck.Source("C:\\no\\such\\file.json") is null, "no other source");
            var service = new FakeService { Answer = _ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Release("v0.11.0")) } };
            var http = await UpdateCheck.CheckAsync("0.10.0", new Uri("https://api.github.com/repos/x/y/releases/latest"), service);
            Assert.True(http.Newer, "read over https");
            var request = service.Requests[0].Request;
            Assert.True(request.Headers.UserAgent.ToString() == "CrossVoiceClipper-UpdateCheck/1" && request.Headers.Authorization is null && request.Content is null,
                "anonymous: a fixed user agent, no credentials, no body");
            service.Answer = _ => throw new HttpRequestException("offline");
            Assert.Equal("Unavailable", (await UpdateCheck.CheckAsync("0.10.0", new Uri("https://api.github.com/x"), service)).Outcome, "offline is silent");
            Assert.Equal("https://api.github.com/repos/CrossVoice/CrossVoiceClipper/releases/latest", UpdateCheck.RepositoryLatest?.AbsoluteUri,
                "the public repository's latest release (D190)");
            Assert.True(UpdateCheck.Source("") == UpdateCheck.RepositoryLatest, "read when no test source is set");
        });
    }
}
