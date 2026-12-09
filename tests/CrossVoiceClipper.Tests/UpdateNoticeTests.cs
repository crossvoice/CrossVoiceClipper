using System.Net.Http.Json;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.Tests;

/// <summary>L3.7 (D170, D136): the version notice of the browser version, read by the Host once per start with the Desktop's rules
/// (<see cref="UpdateCheck"/>), and its outcome recorded as information.</summary>
static class UpdateNoticeTests
{
    public static void Register(TestRunner t)
    {
        t.Add("host: the browser version's notice reads the latest release once per start (L3.7, D170)", async () =>
        {
            using var temp = new TempDir();
            var newer = temp.Sub("newer.json");
            var current = temp.Sub("current.json");
            File.WriteAllText(newer, JsonSerializer.Serialize(new { tag_name = "v99.0.0", html_url = "https://releases.test/clipper/v99.0.0", draft = false, prerelease = false }));
            File.WriteAllText(current, JsonSerializer.Serialize(new { tag_name = "v" + ClipperEngine.ClipperVersion, html_url = "https://releases.test/clipper/now" }));

            var reads = 0;
            var (version, page, events) = await AskAsync(temp.Sub("a"), () => { Interlocked.Increment(ref reads); return new Uri(newer); }, times: 3);
            Assert.True(version == "99.0.0" && page == "https://releases.test/clipper/v99.0.0", $"a newer release with its page ({version}, {page})");
            Assert.Equal(1, reads, "read once for every tab of this start");
            Assert.True(events.Count(e => e.Code == EventCodes.UpdateAvailable && e.Level == DiagnosticLevels.Info && e.Args["version"] == "99.0.0") == 1,
                "recorded once as information, as the Desktop does");

            (version, page, events) = await AskAsync(temp.Sub("b"), () => new Uri(current));
            Assert.True(version is null && page is null, "the current version shows no notice");
            Assert.True(events.Any(e => e.Code == EventCodes.UpdateCurrent), "update.current");

            (version, _, events) = await AskAsync(temp.Sub("c"), () => new Uri(temp.Sub("missing.json")));
            Assert.True(version is null && events.Any(e => e.Code == EventCodes.UpdateCheckFailed && e.Args["reason"] == "Unavailable"), "a failed read shows nothing and is recorded");

            (version, _, events) = await AskAsync(temp.Sub("d"), () => null);
            Assert.True(version is null && !events.Any(e => e.Code.StartsWith("update.", StringComparison.Ordinal)), "nothing to read until S11 creates the repository");
        });
    }

    static async Task<(string? Version, string? Page, IReadOnlyList<DiagnosticEventDto> Events)> AskAsync(string folder, Func<Uri?> source, int times = 1)
    {
        await using var app = HostApp.Build(new ClipperHostOptions
        {
            Loopback = true,
            Engine = new EngineOptions { DataDirectory = Path.Combine(folder, "data"), RecycleBin = new FakeRecycleBin(Path.Combine(folder, "bin")) },
            UpdateSource = source,
        });
        await app.StartAsync();
        try
        {
            using var http = TestHost.Raw(app);
            var answers = await Task.WhenAll(Enumerable.Range(0, times).Select(_ => http.GetFromJsonAsync<UpdateNoticeDto>("/api/update", HostClient.Json)));
            Assert.True(answers.All(a => a is not null && a.Version == answers[0]!.Version && a.Page == answers[0]!.Page), "every tab gets the same answer");
            using var client = TestHost.Client(app);
            return (answers[0]!.Version, answers[0]!.Page, await client.DiagnosticsAsync());
        }
        finally
        {
            await app.StopAsync();
        }
    }
}
