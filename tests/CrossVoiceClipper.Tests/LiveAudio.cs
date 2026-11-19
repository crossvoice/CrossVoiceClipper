using System.Text.Json;
using CrossVoiceClipper.Engine.Infrastructure.Media;

namespace CrossVoiceClipper.Tests;

/// <summary>Live check of the exact audio pieces (my S4 check), never part of the normal run: the
/// real FFmpeg decodes pieces of a project's audio copy with the Engine's own call, and writes them as
/// raw 48 kHz mono 16-bit files for a separate transcription; it also checks that consecutive pieces
/// equal one decode of the same stretch, sample for sample.
/// usage: --live-audio ffmpeg flac out start:length [start:length ...] (milliseconds)</summary>
static class LiveAudio
{
    public static async Task<int> RunAsync(string ffmpeg, string flac, string output, IReadOnlyList<string> pieces)
    {
        Directory.CreateDirectory(output);
        var media = new FfmpegMediaTools(() => ffmpeg, () => Path.Combine(Path.GetDirectoryName(ffmpeg)!, "ffprobe.exe"));
        var results = new List<object>();
        var problems = 0;
        for (var n = 0; n < pieces.Count; n++)
        {
            var parts = pieces[n].Split(':');
            var (start, length) = (long.Parse(parts[0]), long.Parse(parts[1]));
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var pcm = await media.DecodeAsync(flac, start, length, default);
            var ms = watch.ElapsedMilliseconds;
            File.WriteAllBytes(Path.Combine(output, $"piece-{n}.raw"), pcm);
            var expected = length * 48 * 2;
            if (pcm.Length != expected) problems++;
            results.Add(new { piece = n, start, length, bytes = pcm.Length, expected, decodeMs = ms });
            Console.WriteLine($"piece {n}: {start} + {length} ms -> {pcm.Length} bytes (expected {expected}) in {ms} ms");

            // Two pieces back to back must be the same samples as one decode of both.
            var whole = await media.DecodeAsync(flac, start, length * 2, default);
            var next = await media.DecodeAsync(flac, start + length, length, default);
            var joined = pcm.Concat(next).ToArray();
            var same = joined.Length == whole.Length && joined.AsSpan().SequenceEqual(whole);
            var differing = 0;
            for (var i = 0; i + 1 < Math.Min(joined.Length, whole.Length); i += 2)
                if (joined[i] != whole[i] || joined[i + 1] != whole[i + 1]) differing++;
            if (!same) problems++;
            results.Add(new { piece = n, join = same, joinedBytes = joined.Length, wholeBytes = whole.Length, differingSamples = differing });
            Console.WriteLine($"  join with the next piece: {(same ? "identical to one decode" : $"{differing} samples differ, {joined.Length} vs {whole.Length} bytes")}");
        }
        File.WriteAllText(Path.Combine(output, "live-audio.json"), JsonSerializer.Serialize(new { flac, results, problems }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(problems == 0 ? "live audio: all pieces exact" : $"live audio: {problems} problems");
        return problems == 0 ? 0 : 1;
    }
}
