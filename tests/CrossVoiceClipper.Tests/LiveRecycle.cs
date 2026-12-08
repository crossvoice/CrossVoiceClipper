using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;

namespace CrossVoiceClipper.Tests;

/// <summary>Live check of S9's Recycle Bin, never part of the normal run (it uses the real Windows Recycle Bin): a small folder
/// in the temporary folder goes to the Recycle Bin with no window, and one reached through the administrative share
/// «\\localhost\c$», where Windows keeps no Recycle Bin and would delete it permanently, is refused before anything is touched,
/// instead of Windows' own «delete permanently?» prompt. The refused folder is then deleted by the check itself.</summary>
static class LiveRecycle
{
    public static int Run(string evidence)
    {
        if (!OperatingSystem.IsWindows())
        {
            Console.WriteLine("--live-recycle checks Windows' Recycle Bin; it runs only on Windows.");
            return 2;
        }
        Directory.CreateDirectory(evidence);
        var bin = new WindowsRecycleBin();
        var result = new Dictionary<string, object?>();
        var ok = true;

        var local = Path.Combine(Path.GetTempPath(), "Clipper S9 recycle check " + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(local);
        File.WriteAllText(Path.Combine(local, "check.txt"), "CrossVoice Clipper S9: a folder sent to the Recycle Bin by the live check.");
        try
        {
            bin.Recycle(local);
            result["local"] = new { path = local, recycled = !Directory.Exists(local) };
            ok &= !Directory.Exists(local);
        }
        catch (Exception ex)
        {
            result["local"] = new { path = local, error = ex.ToString() };
            ok = false;
        }

        var temp = Path.GetTempPath();
        var share = @"\\localhost\" + char.ToLowerInvariant(temp[0]) + "$" + temp[2..];
        var remote = Path.Combine(share, "Clipper S9 permanent check " + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            Directory.CreateDirectory(remote);
            File.WriteAllText(Path.Combine(remote, "check.txt"), "CrossVoice Clipper S9: Windows would delete this permanently, so Clipper refuses.");
            string? code = null;
            try { bin.Recycle(remote); }
            catch (ClipperException ex) { code = ex.Code; result["remote_detail"] = ex.Detail; }
            var kept = Directory.Exists(remote) && File.Exists(Path.Combine(remote, "check.txt"));
            result["remote"] = new { path = remote, code, kept };
            ok &= code == ErrorCodes.RecycleBinUnavailable && kept;
        }
        catch (Exception ex)
        {
            result["remote"] = new { path = remote, error = ex.ToString() };
            ok = false;
        }
        finally
        {
            Folders.TryDelete(remote);
        }

        result["ok"] = ok;
        var json = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(Path.Combine(evidence, "live-recycle.json"), json);
        Console.WriteLine(json);
        return ok ? 0 : 1;
    }
}
