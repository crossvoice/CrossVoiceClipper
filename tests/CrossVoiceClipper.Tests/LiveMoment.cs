using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Tests;

/// <summary>Live check of N2's «Vídeo del momento» (163 A) with the real FFmpeg of a model store, never part of the normal run. It works on
/// copies in its own work folder: a synthetic video made by FFmpeg (a test picture and a tone), or a copy of the original given, and a
/// synthetic audio file. The moment is cut, probed (H.264 and AAC, at most 640 px wide, the window's length), asked again (found, not cut
/// again), and the audio file refused with <c>voice.video_none</c>.
/// usage: --live-moment store work evidence-file [original [phrase-start-ms phrase-end-ms]]</summary>
static class LiveMoment
{
    public static async Task<int> RunAsync(string store, string work, string evidence, string? original, long phraseStart, long phraseEnd)
    {
        var ffmpeg = Path.Combine(store, "tools", "ffmpeg", OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg");
        var ffprobe = Path.Combine(store, "tools", "ffmpeg", OperatingSystem.IsWindows() ? "ffprobe.exe" : "ffprobe");
        if (!File.Exists(ffmpeg) || !File.Exists(ffprobe))
        {
            Console.WriteLine($"no FFmpeg in {store}");
            return 2;
        }
        Directory.CreateDirectory(work);
        var originals = Path.Combine(work, "originals");
        Directory.CreateDirectory(originals);
        var video = Path.Combine(originals, original is null ? "synthetic.mkv" : Path.GetFileName(original));
        if (original is null)
            Run(ffmpeg, "-v", "error", "-f", "lavfi", "-i", "testsrc2=size=1280x720:rate=25:duration=40", "-f", "lavfi", "-i", "sine=frequency=440:duration=40",
                "-c:v", "libx264", "-preset", "ultrafast", "-c:a", "aac", "-shortest", "-y", video);
        else File.Copy(original, video, overwrite: true);
        var audio = Path.Combine(originals, "synthetic.wav");
        Run(ffmpeg, "-v", "error", "-f", "lavfi", "-i", "sine=frequency=330:duration=20", "-y", audio);

        var result = new Dictionary<string, object?> { ["original"] = original is null ? "synthetic 1280x720 40 s" : Path.GetFileName(original) };
        var ok = true;
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = Path.Combine(work, "data"),
            RecycleBin = new FakeRecycleBin(Path.Combine(work, "bin")),
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false },
            // The real FFmpeg copies; the language and the voices are not this check's business.
            Sources = new SourcesOptions { Language = new AcquisitionTests.FakeLanguage(), Links = new AcquisitionTests.FakeLinks() },
            Voices = new VoicesOptions { Preparer = new VoiceTests.FakePreparer { Ready = false } },
        });
        try
        {
            engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, Path.Combine(work, "Biblioteca")));
            var project = engine.CreateProject("Momentos", "game-communication").Id;
            engine.OpenProject(project);
            engine.AddSources(project, new SourceAddRequest(SourceKind.File, [video, audio], null));
            var until = DateTime.UtcNow.AddMinutes(10);
            List<SourceItemDto> items;
            while (true)
            {
                items = engine.GetSources(project).Sources.SelectMany(s => s.Items).ToList();
                if (items.Count == 2 && items.All(i => i.DurationMs is not null || i.State == SourceItemState.Failed)) break;
                if (DateTime.UtcNow > until) throw new TimeoutException("the copies");
                await Task.Delay(200);
            }
            var videoItem = items.Single(i => i.Name == Path.GetFileName(video));
            var audioItem = items.Single(i => i.Name == "synthetic.wav");
            if (original is null) (phraseStart, phraseEnd) = (12_000, 14_500);

            var watch = Stopwatch.StartNew();
            var moment = await engine.GetMomentVideoAsync(project, videoItem.Id, phraseStart, phraseEnd);
            var cutMs = watch.ElapsedMilliseconds;
            watch.Restart();
            var again = await engine.GetMomentVideoAsync(project, videoItem.Id, phraseStart, phraseEnd);
            var againMs = watch.ElapsedMilliseconds;
            var probe = Run(ffprobe, "-v", "error", "-show_entries", "stream=codec_type,codec_name,width,height:format=duration", "-of", "json", moment.VideoPath);
            var json = JsonDocument.Parse(probe).RootElement;
            var streams = json.GetProperty("streams").EnumerateArray().ToList();
            var v = streams.FirstOrDefault(s => s.GetProperty("codec_type").GetString() == "video");
            var a = streams.FirstOrDefault(s => s.GetProperty("codec_type").GetString() == "audio");
            var seconds = double.Parse(json.GetProperty("format").GetProperty("duration").GetString()!, CultureInfo.InvariantCulture);
            var expected = (moment.WindowEndMs - moment.WindowStartMs) / 1000.0;
            var width = v.ValueKind == JsonValueKind.Object ? v.GetProperty("width").GetInt32() : 0;
            var checks = new Dictionary<string, bool>
            {
                ["h264"] = v.ValueKind == JsonValueKind.Object && v.GetProperty("codec_name").GetString() == "h264",
                ["aac"] = a.ValueKind == JsonValueKind.Object && a.GetProperty("codec_name").GetString() == "aac",
                ["width<=640"] = width is > 0 and <= 640,
                ["length"] = Math.Abs(seconds - expected) < 0.25,
                ["found again"] = again.VideoPath == moment.VideoPath && againMs < 200,
            };
            string? noneCode = null;
            try { await engine.GetMomentVideoAsync(project, audioItem.Id, 5_000, 6_000); }
            catch (ClipperException ex) { noneCode = ex.Code; }
            checks["audio file refused"] = noneCode == ErrorCodes.VoiceVideoNone;
            ok = checks.Values.All(c => c);
            result["moment"] = new
            {
                moment.WindowStartMs, moment.WindowEndMs, moment.PhraseStartMs, moment.PhraseEndMs, cutMs, againMs, width,
                height = v.ValueKind == JsonValueKind.Object ? v.GetProperty("height").GetInt32() : 0, seconds, expected,
                bytes = new FileInfo(moment.VideoPath).Length,
            };
            result["checks"] = checks;
            result["audio_code"] = noneCode;
        }
        catch (Exception ex)
        {
            result["error"] = ex.ToString();
            ok = false;
        }
        finally
        {
            await engine.ShutdownAsync();
        }
        result["ok"] = ok;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(evidence))!);
        File.WriteAllText(evidence, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(File.ReadAllText(evidence));
        return ok ? 0 : 1;
    }

    static string Run(string exe, params string[] arguments)
    {
        var start = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) throw new Exception($"{Path.GetFileName(exe)} exited with {process.ExitCode}: {errors}");
        return output.Result;
    }
}
