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
    /// extraction never leaves a half-written engine in place.</summary>
    static void Install(string target, Func<string, string> extract)
    {
        var staging = target + ".staging";
        try
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
            Directory.CreateDirectory(staging);
            var ready = extract(staging);
            if (Directory.Exists(target)) Directory.Delete(target, recursive: true);
            Directory.Move(ready, target);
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
