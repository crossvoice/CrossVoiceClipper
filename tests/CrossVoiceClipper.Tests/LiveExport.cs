using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.Tests;

/// <summary>Live check of S8's exports on a copy of a real project (research/s7-library-editing/copy_owner_project.py),
/// never part of the normal run: through the Host's pipe, as the Desktop calls it, every built-in profile and a user MP3
/// profile export the project with the store's real FFmpeg into a folder of the evidence, then export again to show
/// what a second export writes (D118). The project is never opened, so nothing is prepared or extracted. With a PNG as the
/// last argument the copy takes it as its cover, and only its .cvo is exported, once (D254).</summary>
static class LiveExport
{
    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, string? cover = null)
    {
        (store, data, evidence) = (Path.GetFullPath(store), Path.GetFullPath(data), Path.GetFullPath(evidence));
        Directory.CreateDirectory(evidence);
        var exports = Path.Combine(evidence, "exports");
        var app = TestHost.Build(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
            Exports = new ExportOptions { DefaultFolder = exports },
        });
        await app.StartAsync();
        var result = new Dictionary<string, object>();
        var code = 0;
        try
        {
            using var client = TestHost.Client(app);
            var project = (await client.ProjectsAsync()).Single(p => p.Name == projectName);
            await client.SetExportFolderAsync(exports);
            // A run again on the same copy finds its profiles from the last run.
            var existing = await client.ExportProfilesAsync();
            async Task<ExportProfileDto> Profile(ExportProfileRequest request) =>
                existing.FirstOrDefault(p => p.Name == request.Name) ?? await client.CreateExportProfileAsync(request);
            var mp3 = await Profile(new ExportProfileRequest("MP3 192", ExportTarget.AudioFolder, ExportFormats.Mp3, 192, 44100));
            var vorbis = await Profile(new ExportProfileRequest("Vorbis 128", ExportTarget.AudioFolder, ExportFormats.Vorbis, 128, 48000));
            var aac = await Profile(new ExportProfileRequest("AAC 160", ExportTarget.AudioFolder, ExportFormats.Aac, 160, 48000));
            var first = await client.PreviewExportAsync(project.Id, new ExportRequest("wav-48", null));
            var character = first.Characters.OrderByDescending(c => c.Published).First();
            result["project"] = new { project.Name, characters = first.Characters, files = first.Files, first.Pending, first.OtherCategories };
            if (cover is not null) result["cover"] = (await client.SetProjectCoverAsync(project.Id, await File.ReadAllBytesAsync(cover))).Cover!;
            (string, Guid?)[] profiles = cover is not null ? [("overlay", character.Id)]
                : [("overlay", character.Id), ("wav-48", null), ("flac", null), ("opus-ogg", null), (mp3.Id, null), (vorbis.Id, null), (aac.Id, null)];
            var runs = new List<object>();
            foreach (var (profile, voice) in profiles)
            {
                for (var pass = 1; pass <= (cover is null ? 2 : 1); pass++)
                {
                    var preview = await client.PreviewExportAsync(project.Id, new ExportRequest(profile, voice));
                    var watch = Stopwatch.StartNew();
                    await client.StartExportAsync(project.Id, new ExportRequest(profile, voice));
                    ExportRunDto run;
                    while (true)
                    {
                        run = (await client.ExportStateAsync(project.Id)).Run!;
                        if (run.Outcome != ExportOutcome.Running) break;
                        await Task.Delay(50);
                    }
                    runs.Add(new
                    {
                        profile = run.ProfileName, pass, outcome = run.Outcome.ToString(), run.Error, seconds = Math.Round(watch.Elapsed.TotalSeconds, 2),
                        files = preview.Files, written = run.Total, run.Bytes, preview.Sync, voicelines = preview.Voicelines.Count,
                        emptyVoicelines = preview.Voicelines.Count(v => v.Variants == 0), preview.LongClips, run.Path,
                    });
                    if (run.Outcome != ExportOutcome.Done) code = 1;
                }
            }
            result["runs"] = runs;
            result["history"] = (await client.ExportStateAsync(project.Id)).History.Count;
        }
        catch (Exception ex)
        {
            result["error"] = ex.ToString();
            code = 1;
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
        var json = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(Path.Combine(evidence, "live-export.json"), json);
        Console.WriteLine(json);
        return code;
    }
}
