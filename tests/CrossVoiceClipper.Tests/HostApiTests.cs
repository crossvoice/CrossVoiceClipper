using System.Text;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;
using Microsoft.AspNetCore.Builder;

namespace CrossVoiceClipper.Tests;

/// <summary>The Host's API end to end: a real Kestrel server on a unique current-user named
/// pipe, a temporary data folder and library, and the same client the Desktop uses.</summary>
static class HostApiTests
{
    sealed class Server : IAsyncDisposable
    {
        public readonly FakeRecycleBin Bin;
        public readonly WebApplication App;
        public readonly HostClient Client;
        public readonly string Library;

        Server(WebApplication app, HostClient client, FakeRecycleBin bin, string library)
        {
            App = app;
            Client = client;
            Bin = bin;
            Library = library;
        }

        public static async Task<Server> StartAsync()
        {
            var temp = new TempDir();
            var bin = new FakeRecycleBin(temp.Sub("bin"));
            var app = TestHost.Build(new EngineOptions { DataDirectory = temp.Sub("data"), RecycleBin = bin });
            await app.StartAsync();
            var server = new Server(app, TestHost.Client(app), bin, temp.Sub("Biblioteca"));
            server._temp = temp;
            return server;
        }

        TempDir? _temp;

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.StopAsync();
            await App.DisposeAsync();
            _temp?.Dispose();
        }
    }

    public static void Register(TestRunner t)
    {
        t.Add("host: export profiles and the export folder over the named pipe (S8)", async () =>
        {
            await using var s = await Server.StartAsync();
            var profiles = await s.Client.ExportProfilesAsync();
            Assert.True(profiles.Count == 4 && profiles.All(p => p.BuiltIn), "the built-in profiles");
            var created = await s.Client.CreateExportProfileAsync(new ExportProfileRequest("MP3", ExportTarget.AudioFolder, ExportFormats.Mp3, 192, 44100));
            var updated = await s.Client.UpdateExportProfileAsync(created.Id, new ExportProfileRequest("MP3 128", created.Target, created.Format, 128, created.SampleRate));
            Assert.True(updated.BitrateKbps == 128 && updated.Name == "MP3 128" && updated.SampleRate == 44100, "edited");
            await Assert.FailsAsync(ErrorCodes.ExportProfileReadOnly, () => s.Client.DeleteExportProfileAsync("overlay"));
            await Assert.FailsAsync(ErrorCodes.ExportProfileInvalid, () => s.Client.CreateExportProfileAsync(new ExportProfileRequest("X", ExportTarget.AudioFolder, ExportFormats.Mp3, 5, 48000)));
            await s.Client.DeleteExportProfileAsync(created.Id);
            Assert.Equal(4, (await s.Client.ExportProfilesAsync()).Count, "deleted");
            var folder = await s.Client.SetExportFolderAsync(Path.Combine(s.Library, "..", "Exportaciones"));
            Assert.True(!folder.IsDefault && Directory.Exists(folder.Folder) && (await s.Client.ExportFolderAsync()).Folder == folder.Folder, "set and read back");
        });

        t.Add("host: status, first start and the project basics over the named pipe", async () =>
        {
            await using var s = await Server.StartAsync();
            var status = await s.Client.StatusAsync();
            Assert.Equal(ApiInfo.Version, status.ApiVersion, "API version");
            Assert.Equal(false, (await s.Client.SettingsAsync()).FirstStartCompleted, "first start pending");
            await Assert.FailsAsync(ErrorCodes.LibraryNotConfigured, () => s.Client.ProjectsAsync());
            await s.Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, s.Library));
            var created = await s.Client.CreateProjectAsync("Mandalorian");
            await s.Client.OpenProjectAsync(created.Id);
            var renamed = await s.Client.RenameProjectAsync(created.Id, "The Mandalorian");
            Assert.Equal("The Mandalorian", renamed.Name, "renamed");
            Assert.Equal(1, (await s.Client.ProjectsAsync()).Count, "listed");
            Assert.Equal(1, (await s.Client.LibraryAsync()).ProjectCount, "library count");
            await s.Client.DeleteProjectAsync(created.Id, permanent: false);
            Assert.Equal(1, s.Bin.Recycled.Count, "recycled through the API");
            await Assert.FailsAsync(ErrorCodes.ProjectNotFound, () => s.Client.ProjectAsync(created.Id));
        });

        t.Add("host: typed errors reach the client with their code", async () =>
        {
            await using var s = await Server.StartAsync();
            await s.Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.English, s.Library));
            await s.Client.CreateProjectAsync("Mandalorian");
            var taken = await Assert.FailsAsync(ErrorCodes.ProjectNameTaken, () => s.Client.CreateProjectAsync("mandalorian"));
            Assert.Equal("mandalorian", taken.Error.Args["name"], "error argument");
            await Assert.FailsAsync(ErrorCodes.LanguageUnsupported, () => s.Client.SetLanguageAsync("xx"));
            using var raw = TestHost.Raw(s.App);
            var response = await raw.PostAsync("api/projects", new StringContent("{ not json", Encoding.UTF8, "application/json"));
            Assert.Equal(400, (int)response.StatusCode, "malformed request status");
            Assert.True((await response.Content.ReadAsStringAsync()).Contains(ErrorCodes.InvalidRequest), "typed request.invalid body");
        });

        t.Add("host: «Volver a extraer toda la Biblioteca» takes a character, which keeps what was reviewed (D226)", async () =>
        {
            await using var s = await Server.StartAsync();
            await s.Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.English, s.Library));
            var project = await s.Client.CreateProjectAsync("Futurama");
            await s.Client.OpenProjectAsync(project.Id);
            // Both answers come before the language model loads, so they show the voice reached the Engine.
            await Assert.FailsAsync(ErrorCodes.VoiceNotFound, () => s.Client.ReextractLibraryAsync(project.Id, keepReviewed: true, voiceId: Guid.NewGuid()));
            await Assert.FailsAsync(ErrorCodes.InvalidRequest, () => s.Client.ReextractLibraryAsync(project.Id, keepReviewed: false, voiceId: Guid.NewGuid()));
            // D322: cutting again asks no language model, so without one it answers.
            Assert.Equal(0, (await s.Client.ReextractLibraryAsync(project.Id, keepReviewed: true, onlyCut: true)).Clips.Count, "cut again without a model");
        });

        t.Add("host: the Compositor's live progress is read over the named pipe, not running without a request (D229)", async () =>
        {
            await using var s = await Server.StartAsync();
            await s.Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.English, s.Library));
            var project = await s.Client.CreateProjectAsync("Futurama");
            await s.Client.OpenProjectAsync(project.Id);
            var progress = await s.Client.ComposerProgressAsync(project.Id);
            Assert.True(progress is { Running: false, Round: 0, RoundLog: null } && progress.ProjectId == project.Id, "no request runs");
        });

        t.Add("host: the event stream reports project changes", async () =>
        {
            await using var s = await Server.StartAsync();
            await s.Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, s.Library));
            using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var received = new TaskCompletionSource<HostEventDto>();
            var listening = Task.Run(async () =>
            {
                await foreach (var item in s.Client.EventsAsync(cancel.Token))
                    if (item.Kind == HostEventKinds.ProjectsChanged) { received.TrySetResult(item); return; }
            });
            await Task.Delay(300);
            await s.Client.CreateProjectAsync("Escape from Tarkov");
            var first = await Task.WhenAny(received.Task, Task.Delay(TimeSpan.FromSeconds(8)));
            Assert.True(first == received.Task, "projects.changed received");
            cancel.Cancel();
            try { await listening; } catch (OperationCanceledException) { }
        });

        t.Add("host: diagnostics hold host and desktop events", async () =>
        {
            await using var s = await Server.StartAsync();
            await s.Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, s.Library));
            await Assert.FailsAsync(ErrorCodes.ProjectNameEmpty, () => s.Client.CreateProjectAsync("  "));
            await s.Client.ReportAsync([new DiagnosticEventDto(DateTimeOffset.UtcNow, DiagnosticLevels.Warning, EventCodes.HostRestarted, new Dictionary<string, string>(), null, "desktop")]);
            var items = await s.Client.DiagnosticsAsync();
            Assert.True(items.Any(i => i.Code == EventCodes.HostStarted), "host.started");
            Assert.True(items.Any(i => i.Code == ErrorCodes.ProjectNameEmpty), "typed error recorded");
            Assert.True(items.Any(i => i.Code == EventCodes.HostRestarted && i.Source == "desktop"), "desktop event recorded");
            Assert.True(Directory.Exists(await s.Client.DiagnosticsFolderAsync()), "diagnostics folder");
        });

        t.Add("host: an application database from a newer Clipper stops the start with a typed error", () =>
        {
            using var temp = new TempDir();
            var data = temp.Sub("data");
            var store = new CrossVoiceClipper.Engine.Infrastructure.Storage.AppStore(data);
            store.Initialize();
            using (var connection = store.OpenForTests())
                CrossVoiceClipper.Engine.Infrastructure.Storage.SqliteStore.Execute(connection, "INSERT INTO schema_migrations (version, applied_utc) VALUES (99, 'x');");
            Assert.Fails(ErrorCodes.StorageNewerVersion, () => TestHost.Build(new EngineOptions { DataDirectory = data }));
        });

        t.Add("host: an unreachable host is a typed error", async () =>
        {
            using var client = TestHost.Unreachable();
            await Assert.FailsAsync(ErrorCodes.HostUnreachable, () => client.StatusAsync());
        });
    }
}
