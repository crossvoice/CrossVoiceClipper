using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Engine.Infrastructure.Models;

/// <summary>Installs the engine parts once their files are downloaded and verified, and checks
/// the installed engine end to end.</summary>
internal interface IEngineInstaller
{
    void InstallPython(ModelStore store, string archive);
    void InstallLlama(ModelStore store, string archive);
    void InstallPackages(ModelStore store, CatalogPackage wheels, string wheelFolder, string logPath, CancellationToken cancellation);
    /// <summary>Installs an acquisition tool (D77) from its verified download.</summary>
    void InstallTool(ModelStore store, CatalogPackage package, string download);
    /// <summary>Starts the inference process and loads every audio model once on the GPU.</summary>
    Task<string> CheckAsync(ModelStore store, string logPath, CancellationToken cancellation);
}

internal sealed class EngineInstaller(string inferenceScript) : IEngineInstaller
{
    public static readonly TimeSpan PipTimeout = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan CheckTimeout = TimeSpan.FromMinutes(10);

    /// <summary>python-build-standalone's install-only archive holds one «python» folder.</summary>
    public void InstallPython(ModelStore store, string archive) => Install(store.PythonFolder, staging =>
    {
        using (var file = File.OpenRead(archive))
        using (var gzip = new GZipStream(file, CompressionMode.Decompress))
            TarFile.ExtractToDirectory(gzip, staging, overwriteFiles: true);
        var inner = Path.Combine(staging, "python");
        if (!File.Exists(Path.Combine(inner, "python.exe")))
            throw new ClipperException(ErrorCodes.ModelsInstallFailed, "python.exe is missing from the Python archive");
        return inner;
    });

    public void InstallLlama(ModelStore store, string archive) => Install(store.LlamaFolder, staging =>
    {
        ZipFile.ExtractToDirectory(archive, staging, overwriteFiles: true);
        if (!File.Exists(Path.Combine(staging, "llama-server.exe")))
            throw new ClipperException(ErrorCodes.ModelsInstallFailed, "llama-server.exe is missing from the llama.cpp archive");
        return staging;
    });

    /// <summary>FFmpeg's archive gives only ffmpeg.exe, ffprobe.exe and its license; Deno's, deno.exe;
    /// yt-dlp is the program itself, copied where it can later replace itself with a signed release.</summary>
    public void InstallTool(ModelStore store, CatalogPackage package, string download)
    {
        switch (package.Id)
        {
            case ModelCatalog.FfmpegPackage:
                Install(store.FfmpegFolder, staging =>
                {
                    using var zip = ZipFile.OpenRead(download);
                    foreach (var (name, required) in new[] { ("ffmpeg.exe", true), ("ffprobe.exe", true), ("LICENSE", false) })
                    {
                        var entry = zip.Entries.FirstOrDefault(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)
                            && (name == "LICENSE" || e.FullName.Replace('\\', '/').Contains("/bin/", StringComparison.OrdinalIgnoreCase)));
                        if (entry is null)
                        {
                            if (required) throw new ClipperException(ErrorCodes.ModelsInstallFailed, $"{name} is missing from the FFmpeg archive");
                            continue;
                        }
                        entry.ExtractToFile(Path.Combine(staging, name), overwrite: true);
                    }
                    return staging;
                });
                break;
            case ModelCatalog.DenoPackage:
                Install(store.DenoFolder, staging =>
                {
                    ZipFile.ExtractToDirectory(download, staging, overwriteFiles: true);
                    if (!File.Exists(Path.Combine(staging, "deno.exe")))
                        throw new ClipperException(ErrorCodes.ModelsInstallFailed, "deno.exe is missing from the Deno archive");
                    return staging;
                });
                break;
            case ModelCatalog.YtDlpPackage:
                Install(store.YtDlpFolder, staging =>
                {
                    File.Copy(download, Path.Combine(staging, "yt-dlp.exe"), overwrite: true);
                    return staging;
                });
                break;
            default:
                throw new ClipperException(ErrorCodes.ModelsInstallFailed, $"unknown tool {package.Id}");
        }
    }

    /// <summary>Installs the pinned wheels offline: pip may use only the verified files in
    /// <paramref name="wheelFolder"/>, and every one must match its hash in the lock.</summary>
    public void InstallPackages(ModelStore store, CatalogPackage wheels, string wheelFolder, string logPath, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        File.WriteAllLines(store.LockFile, wheels.Lock ?? []);
        var start = new ProcessStartInfo(store.PythonExe)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
        };
        // -I and --isolated: neither the user's Python variables nor their pip settings apply.
        foreach (var a in new[] { "-I", "-m", "pip", "install", "--isolated", "--no-index", "--find-links", wheelFolder, "--require-hashes",
                     "--no-warn-script-location", "--disable-pip-version-check", "--no-cache-dir", "-r", store.LockFile })
            start.ArgumentList.Add(a);
        ChildEnvironment.IsolatePython(start);
        using var log = ChildEnvironment.OpenLog(logPath, append: false);
        using var process = Process.Start(start) ?? throw new ClipperException(ErrorCodes.ModelsInstallFailed, "pip did not start");
        ChildProcessJob.Assign(process);
        process.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (log) log.WriteLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (log) log.WriteLine(e.Data); };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        // A pause stops pip; the next start installs again from the verified wheels.
        using var stopOnPause = cancellation.Register(() =>
        {
            try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
        });
        if (!process.WaitForExit(PipTimeout))
        {
            process.Kill(entireProcessTree: true);
            throw new ClipperException(ErrorCodes.ModelsInstallFailed, $"pip did not finish in {PipTimeout.TotalMinutes:0} minutes; see {logPath}");
        }
        process.WaitForExit();
        cancellation.ThrowIfCancellationRequested();
        if (process.ExitCode != 0)
            throw new ClipperException(ErrorCodes.ModelsInstallFailed, $"pip exited with {process.ExitCode}; see {logPath}");
    }

    public async Task<string> CheckAsync(ModelStore store, string logPath, CancellationToken cancellation)
    {
        await using var inference = await InferenceProcess.StartAsync(store.PythonExe, inferenceScript, store.Root, logPath, cancellation).ConfigureAwait(false);
        var reply = await inference.RequestAsync(new JsonObject { ["op"] = "verify" }, ErrorCodes.ModelsEngineCheckFailed, CheckTimeout, cancellation).ConfigureAwait(false);
        return reply.ToJsonString();
    }

    /// <summary>Extracts into a staging folder next to the target, then swaps it in, so a failed
    /// extraction never leaves a half-written engine in place. The old folder is moved aside as a
    /// whole first: if a program inside it is running (a tool in use), the move fails and the old
    /// folder stays complete.</summary>
    static void Install(string target, Func<string, string> extract)
    {
        var staging = target + ".staging";
        try
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
            Directory.CreateDirectory(staging);
            var ready = extract(staging);
            string? old = null;
            if (Directory.Exists(target))
            {
                old = target + ".old-" + Guid.NewGuid().ToString("N")[..8];
                Directory.Move(target, old);
            }
            try { Directory.Move(ready, target); }
            catch
            {
                if (old is not null) Directory.Move(old, target);
                throw;
            }
            if (old is not null)
            {
                try { Directory.Delete(old, recursive: true); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            throw new ClipperException(ErrorCodes.ModelsInstallFailed, $"{target}: {ex.Message}", inner: ex);
        }
        finally
        {
            try { if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true); }
            catch (IOException) { }
        }
    }
}
