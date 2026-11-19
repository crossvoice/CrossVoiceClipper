using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Media;

namespace CrossVoiceClipper.Tests;

/// <summary>Live qualification of S3's real chain, never part of the normal run: the pinned tools
/// downloaded into a model store that already holds S1's engine, the signed yt-dlp update, real
/// FFmpeg copies of local files and a folder, a real link, and the language from the real model.
/// usage: --live-sources store-folder work-folder fixtures-folder evidence-file [link]</summary>
static class LiveSources
{
    public static async Task<int> RunAsync(string store, string work, string fixtures, string evidence, string link)
    {
        var watch = Stopwatch.StartNew();
        var data = Path.Combine(work, "data");
        var library = Path.Combine(work, "Biblioteca Raúl ñ");
        var log = new List<object>();
        void Note(string what, object? detail = null)
        {
            Console.WriteLine($"{watch.Elapsed:mm\\:ss} {what} {(detail is null ? "" : JsonSerializer.Serialize(detail))}");
            log.Add(new { seconds = Math.Round(watch.Elapsed.TotalSeconds, 1), what, detail });
        }

        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "inference", "clipper_inference.py") },
        });
        try
        {
            engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, library));
            var models = engine.GetModels(refreshGpu: true);
            Note("models before", models.Packages.Select(p => new { p.Id, p.State }));
            engine.StartModels();
            while (true)
            {
                models = engine.GetModels();
                if (!models.Provisioning.Running) break;
                await Task.Delay(500);
            }
            Note("models after", new { models.Ready, models.Provisioning.ErrorCode, packages = models.Packages.Select(p => new { p.Id, p.State, p.ErrorCode }) });
            if (!models.Ready) return 2;

            // D77: the signed update, forced once.
            var updater = new YtDlpUpdater(new HttpClient { DefaultRequestHeaders = { { "User-Agent", "CrossVoiceClipper/1.0" } } }, () => Path.Combine(store, "tools", "yt-dlp", "yt-dlp.exe"));
            var changed = await updater.UpdateAsync(CancellationToken.None);
            Note("yt-dlp signed update", new { changed, version = Version(Path.Combine(store, "tools", "yt-dlp", "yt-dlp.exe")) });

            var project = engine.CreateProject("Prueba S3", "squire-boy");
            engine.OpenProject(project.Id);
            var file = Path.Combine(fixtures, "excerpts", "tarkov-scav.wav");
            var folder = Path.Combine(work, "Temporada de prueba");
            Directory.CreateDirectory(folder);
            File.Copy(Path.Combine(fixtures, "excerpts", "futurama-s01e01.wav"), Path.Combine(folder, "E01 futurama.wav"), overwrite: true);
            File.Copy(Path.Combine(fixtures, "excerpts", "neenoh-stream.wav"), Path.Combine(folder, "E02 stream.wav"), overwrite: true);
            engine.AddSources(project.Id, new SourceAddRequest(SourceKind.File, [file], null));
            engine.AddSources(project.Id, new SourceAddRequest(SourceKind.Folder, [folder], null));
            var check = await engine.CheckLinkAsync(link);
            Note("link check", check);
            if (check.Accepted) engine.AddSources(project.Id, new SourceAddRequest(SourceKind.Link, null, link));
            var playlist = await engine.CheckLinkAsync("https://www.youtube.com/playlist?list=PLbpi6ZahtOH6Blw3RGYpWkSByi_T7Rygb");
            Note("playlist check", new { playlist.Accepted, playlist.RefusalCode });

            ProjectSourcesDto sources;
            var until = DateTime.UtcNow.AddMinutes(10);
            while (true)
            {
                sources = engine.GetSources(project.Id);
                var items = sources.Sources.SelectMany(s => s.Items).ToList();
                if (items.All(i => i.State is SourceItemState.Ready or SourceItemState.Failed)) break;
                if (DateTime.UtcNow > until) { Note("timed out"); break; }
                await Task.Delay(500);
            }
            // A file appears in the watched folder (D78).
            File.Copy(Path.Combine(fixtures, "excerpts", "rickmorty-s01e01.wav"), Path.Combine(folder, "E03 rick.wav"), overwrite: true);
            until = DateTime.UtcNow.AddMinutes(3);
            while (true)
            {
                sources = engine.GetSources(project.Id);
                var items = sources.Sources.SelectMany(s => s.Items).ToList();
                if (items.Count >= 5 && items.All(i => i.State is SourceItemState.Ready or SourceItemState.Failed)) break;
                if (DateTime.UtcNow > until) { Note("watch timed out"); break; }
                await Task.Delay(500);
            }
            var result = sources.Sources.Select(s => new
            {
                s.Kind, s.Name, s.Language, s.LanguageMixed,
                items = s.Items.Select(i => new
                {
                    i.Name, i.State, i.ErrorCode, i.DurationMs, i.AudioBytes, i.Language, i.AddedByWatch,
                    flac = i.AudioPath is null ? null : Path.GetFileName(i.AudioPath),
                }),
            }).ToList();
            Note("sources", result);
            if (sources.Sources.SelectMany(s => s.Items).FirstOrDefault(i => i.AudioPath is not null) is { } first)
            {
                var wave = engine.GetWaveform(project.Id, first.Id, 200);
                Note("waveform", new { wave.DurationMs, bins = wave.Peaks.Count, max = wave.Peaks.Max(), mean = Math.Round(wave.Peaks.Average(), 3) });
            }
            var ok = sources.Sources.SelectMany(s => s.Items).All(i => i.State == SourceItemState.Ready);
            File.WriteAllText(evidence, JsonSerializer.Serialize(new { utc = DateTimeOffset.UtcNow, ok, log }, new JsonSerializerOptions { WriteIndented = true }));
            return ok ? 0 : 1;
        }
        finally
        {
            await engine.ShutdownAsync();
        }
    }

    static string Version(string exe)
    {
        var start = new ProcessStartInfo(exe, "--version") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
        using var process = Process.Start(start)!;
        var text = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        return text;
    }
}
