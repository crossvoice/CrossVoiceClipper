using System.Diagnostics;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.UiRender;

/// <summary>«--player»: drives the Desktop's exact player (my S4 check: pieces decoded by the Host
/// instead of WPF's MediaPlayer) on the WPF dispatcher with silent pieces, so nothing is heard: the
/// pieces it asks for, its position while it plays, Stop, the end of a file, a failed piece and quick
/// toggles. It needs a sound output device; it says nothing about what is heard.</summary>
static class PlayerCheck
{
    static readonly List<string> Problems = [];

    public static async Task<int> RunAsync()
    {
        await Pieces();
        await PositionAndStop();
        await EndOfFile();
        await Empty();
        await Failure();
        await Toggles();
        await Phrases();
        foreach (var problem in Problems) Console.Error.WriteLine("problem: " + problem);
        Console.WriteLine(Problems.Count == 0 ? "player: all checks passed" : $"player: {Problems.Count} problems");
        return Problems.Count == 0 ? 0 : 1;
    }

    static void Check(bool condition, string what)
    {
        Console.WriteLine((condition ? "ok   " : "FAIL ") + what);
        if (!condition) Problems.Add(what);
    }

    static Task<byte[]> Silence(long lengthMs) => Task.FromResult(new byte[lengthMs * 48 * 2]);

    static async Task<bool> Until(Func<bool> done, int ms)
    {
        var clock = Stopwatch.StartNew();
        while (!done())
        {
            if (clock.ElapsedMilliseconds > ms) return false;
            await Task.Delay(20);
        }
        return true;
    }

    static async Task Pieces()
    {
        using var player = new PcmPlayer();
        var asked = new List<(long, long)>();
        var ended = 0;
        player.Ended += () => ended++;
        var clock = Stopwatch.StartNew();
        player.Play((start, length, _) => { lock (asked) asked.Add((start, length)); return Silence(length); }, 1_000, 7_000);
        Check(player.Playing, "playing at once");
        var done = await Until(() => ended > 0, 12_000);
        Check(done && clock.ElapsedMilliseconds is > 5_500 and < 9_000, $"6 s play for about 6 s ({clock.ElapsedMilliseconds} ms)");
        Check(asked.SequenceEqual([(1_000L, 4_000L), (5_000L, 2_000L)]), "a short first piece, then the rest: " + string.Join(", ", asked));
        Check(!player.Playing && player.PositionMs == 7_000 && ended == 1, $"ended once at the end ({player.PositionMs})");
    }

    static async Task PositionAndStop()
    {
        using var player = new PcmPlayer();
        var ended = 0;
        player.Ended += () => ended++;
        player.Play((_, length, _) => Silence(length), 10_000, 40_000);
        await Task.Delay(2_000);
        var at = player.PositionMs;
        Check(at is > 11_300 and < 12_300, $"position follows the sound ({at})");
        player.Stop();
        var stopped = player.PositionMs;
        Check(!player.Playing && Math.Abs(stopped - at) < 300, $"Stop keeps the position ({stopped})");
        await Task.Delay(600);
        Check(ended == 0 && player.PositionMs == stopped, "nothing after Stop");
        player.Play((_, length, _) => Silence(length), 20_000, 40_000);
        await Task.Delay(1_000);
        Check(player.PositionMs is > 20_500 and < 21_400, $"played again from another place ({player.PositionMs})");
    }

    static async Task EndOfFile()
    {
        using var player = new PcmPlayer();
        var ended = 0;
        player.Ended += () => ended++;
        var clock = Stopwatch.StartNew();
        // The file ends at 3 s: the first piece is short and the next is empty.
        player.Play((start, length, _) => Silence(Math.Max(0, Math.Min(length, 3_000 - start))), 0, 60_000);
        var done = await Until(() => ended > 0, 8_000);
        Check(done && clock.ElapsedMilliseconds < 5_000, $"ends where the file ends ({clock.ElapsedMilliseconds} ms)");
    }

    static async Task Empty()
    {
        using var player = new PcmPlayer();
        var ended = 0;
        player.Ended += () => ended++;
        player.Play((_, length, _) => Silence(length), 5_000, 5_000);
        var done = await Until(() => ended > 0, 2_000);
        Check(done && !player.Playing && player.PositionMs == 5_000, "an empty stretch ends at once (review 2)");
    }

    static async Task Failure()
    {
        using var player = new PcmPlayer();
        Exception? failed = null;
        player.Failed += ex => failed = ex;
        player.Play((_, _, _) => Task.FromException<byte[]>(new InvalidOperationException("no audio")), 0, 5_000);
        var done = await Until(() => failed is not null, 3_000);
        Check(done && !player.Playing, "a failed piece is reported and stops");
    }

    static async Task Toggles()
    {
        using var player = new PcmPlayer();
        var failed = 0;
        player.Failed += _ => failed++;
        for (var i = 0; i < 25; i++)
        {
            player.Play((_, length, _) => Silence(length), i * 1_000, i * 1_000 + 5_000);
            if (i % 3 == 0) await Task.Delay(30);
            player.Stop();
        }
        await Task.Delay(500);
        player.Play((_, length, _) => Silence(length), 0, 1_000);
        var ended = false;
        player.Ended += () => ended = true;
        Check(await Until(() => ended, 4_000) && failed == 0, "quick toggles leave the device usable");
    }

    static async Task Phrases()
    {
        var asked = new List<(Guid, long, long)>();
        var player = new PhrasePlayer((item, start, length, _) => { lock (asked) asked.Add((item, start, length)); return Silence(length); });
        var failed = new List<string>();
        player.Failed += id => failed.Add(id);
        var item = Guid.NewGuid();
        var phrase = new PhraseDto("p1", item, "e1", Guid.NewGuid(), "Mandalorian", 3_533_350, 3_537_790, "Intelligence…", "x.flac", null, null,
            PlayStartMs: 3_533_250, PlayEndMs: 3_538_040);
        player.Toggle(phrase);
        Check(player.PlayingId == "p1", "a sample plays");
        var done = await Until(() => player.PlayingId is null, 8_000);
        Check(done && failed.Count == 0, "and stops at its end");
        Check(asked.Count == 2 && asked[0] == (item, 3_533_250L, 4_000L) && asked[1] == (item, 3_537_250L, 790L), "its play window, a little before and after (D94): " + string.Join(", ", asked));
        player.Toggle(phrase);
        player.Toggle(phrase);
        Check(player.PlayingId is null, "a second click stops it");
        player.Toggle(phrase with { Id = "p2", AudioPath = null });
        Check(failed.SequenceEqual(["p2"]) && player.PlayingId is null, "a file without its copy says it cannot play");
        player.Close();
    }
}
