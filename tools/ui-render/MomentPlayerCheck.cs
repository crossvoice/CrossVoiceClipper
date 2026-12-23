using System.Diagnostics;
using System.IO;
using CrossVoiceClipper.Desktop.Services;

namespace CrossVoiceClipper.UiRender;

/// <summary>«--moment-player folder»: the player of a moment's video (<see cref="MomentPlayer"/>) with the silent cuts of a folder. Each one opens; opened one after another without
/// waiting, the last always opens and none is told as refused; a cut Windows refuses at first is opened again and goes on where it was asked to play; one it always
/// refuses is told once, with its reason in the diagnostics, and the next cut opens. It renders nothing.</summary>
static class MomentPlayerCheck
{
    public static async Task<int> RunAsync(string folder)
    {
        var late = Path.Combine(folder, "late.mp4");
        File.Delete(late);
        var files = Directory.GetFiles(folder, "*.mp4").Order().ToArray();
        var problems = new List<string>();
        var recorded = new List<Exception>();
        PcmPlayer.FailureRecorder = recorded.Add;
        var player = new MomentPlayer();
        int opened = 0, failed = 0;
        player.Opened += () => opened++;
        player.Failed += () => failed++;

        async Task<bool> UntilAsync(Func<bool> done, int ms = 5000)
        {
            for (var watch = Stopwatch.StartNew(); watch.ElapsedMilliseconds < ms; await Task.Delay(10)) if (done()) return true;
            return done();
        }

        foreach (var file in files)
        {
            (opened, failed) = (0, 0);
            player.Open(file);
            if (!await UntilAsync(() => opened > 0) || failed > 0) problems.Add($"{Path.GetFileName(file)} did not open ({failed} refused)");
        }

        // Cards passed quickly: each opened while the one before still opens, some while it plays.
        var random = new Random(11);
        var bursts = 0;
        for (var watch = Stopwatch.StartNew(); watch.Elapsed.TotalSeconds < 25; bursts++)
        {
            (opened, failed) = (0, 0);
            for (var i = random.Next(2, 6); i > 0; i--)
            {
                player.Open(files[random.Next(files.Length)]);
                if (random.Next(2) == 0) player.Play();
                await Task.Delay(random.Next(0, 60));
            }
            opened = 0;
            player.Open(files[random.Next(files.Length)]);
            if (!await UntilAsync(() => opened > 0) || failed > 0) problems.Add($"burst {bursts}: opened {opened}, refused {failed}");
        }
        var reopened = player.Reopened;

        // Refused at first: the file is not there yet, and it was asked to play from its second 2.
        (opened, failed) = (0, 0);
        player.Open(late);
        player.Position = TimeSpan.FromSeconds(2);
        player.Play();
        await UntilAsync(() => player.Reopened > reopened);
        File.Copy(files[0], late);
        if (!await UntilAsync(() => opened > 0) || failed > 0 || player.Reopened == reopened) problems.Add($"a cut refused at first: opened {opened}, refused {failed}, tried again {player.Reopened - reopened}");
        else if (!await UntilAsync(() => player.Position.TotalSeconds is > 2.2 and < 5, 3000)) problems.Add($"a cut refused at first plays at {player.Position.TotalSeconds:0.00} s, not from its second 2");

        // Always refused: told once, and the next one opens.
        (opened, failed) = (0, 0);
        player.Open(Path.Combine(folder, "missing.mp4"));
        if (!await UntilAsync(() => failed > 0)) problems.Add("a cut that is not there was not told as refused");
        await Task.Delay(1000);
        if (failed != 1 || recorded.Count != 1) problems.Add($"a cut that is not there: told {failed} times, in the diagnostics {recorded.Count}");
        (opened, failed) = (0, 0);
        player.Open(files[^1]);
        if (!await UntilAsync(() => opened > 0) || failed > 0) problems.Add("the cut after a refused one did not open");
        player.Close();
        File.Delete(late);

        Console.WriteLine($"moment player: {files.Length} cuts, {bursts} bursts, {reopened} opened again in them; in the diagnostics: {recorded.FirstOrDefault()?.Message}");
        foreach (var problem in problems) Console.Error.WriteLine("moment player: " + problem);
        return problems.Count == 0 ? 0 : 1;
    }
}
