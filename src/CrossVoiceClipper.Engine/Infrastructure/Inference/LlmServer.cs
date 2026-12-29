using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

internal interface ILlmServer : IAsyncDisposable
{
    int ProcessId { get; }
    Uri BaseAddress { get; }
    string ApiKey { get; }
    bool HasExited { get; }
}

/// <summary>The card chosen on a PC with more than one (S4): its name, and its place among the cards
/// that share that name.</summary>
internal sealed record ChosenCard(string Name, int SameNameIndex);

internal interface ILlmServerLauncher
{
    /// <summary>Starts llama-server. M1: <paramref name="fitMarginBytes"/> null puts the whole model on the card («-ngl 99»); a
    /// margin lets llama.cpp's fit keep that much of the card free and put the rest of the model (a MoE model's experts first) in
    /// system memory. D295: <paramref name="projectorPath"/> loads the model's image reader beside it, only once a question has images.</summary>
    Task<ILlmServer> StartAsync(string serverExe, string modelPath, int contextSize, long? fitMarginBytes, string logPath, CancellationToken cancellation, string? projectorPath = null);
}

/// <summary>llama.cpp's llama-server as a long-lived child of the Host (D63), on a free
/// loopback port with a random API key, so other local programs cannot use it. It belongs to
/// the Host's job object.</summary>
/// <param name="extraMemoryMib">M1 (D259): the system memory for the prompts already read; null uses <see cref="LlmExtraMemory.DefaultMib"/>.</param>
internal sealed class LlamaServerLauncher(Func<ChosenCard?>? chosen = null, Func<int>? extraMemoryMib = null) : ILlmServerLauncher
{
    public static readonly TimeSpan LoadTimeout = TimeSpan.FromMinutes(3);

    /// <summary>Measurements only: more llama-server arguments after Clipper's own (for example «--cpu-moe»).</summary>
    internal IReadOnlyList<string> ExtraArguments { get; init; } = [];

    /// <summary>The Vulkan device of the chosen card (S4), from «llama-server --list-devices»: the card
    /// with the chosen card's name, the n-th one when several share it (Vulkan and nvidia-smi list the
    /// same cards in the same order). Null when no card was chosen or none matches, so llama-server
    /// keeps its own choice.</summary>
    static async Task<string?> DeviceAsync(string serverExe, ChosenCard card, CancellationToken cancellation)
    {
        VcRuntime.PlaceNextTo(serverExe);
        var start = new ProcessStartInfo(serverExe)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            WorkingDirectory = Path.GetDirectoryName(serverExe)!,
        };
        start.ArgumentList.Add("--list-devices");
        // L1: llama-server's libraries next to it, on Linux.
        if (!OperatingSystem.IsWindows()) start.Environment["LD_LIBRARY_PATH"] = Path.GetDirectoryName(serverExe)!;
        using var process = ChildProcessJob.Start(start);
        if (process is null) return null;
        var output = process.StandardOutput.ReadToEndAsync(cancellation);
        var errors = process.StandardError.ReadToEndAsync(cancellation);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(TimeSpan.FromSeconds(20));
        try { await process.WaitForExitAsync(limit.Token).ConfigureAwait(false); }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            if (cancellation.IsCancellationRequested) throw;
            return null;
        }
        return MatchDevice((await output.ConfigureAwait(false)) + "\n" + (await errors.ConfigureAwait(false)), card);
    }

    /// <summary>Why llama-server exited before it was ready, from the end of its log: «memory» when the model did not
    /// fit, «unsupported» when this llama.cpp cannot read the model (s8.1: Qwen4's tokenizer in b12503), else «start».</summary>
    internal static string FailureReason(string log)
    {
        if (log.Contains("unknown pre-tokenizer type", StringComparison.OrdinalIgnoreCase)
            || log.Contains("unknown model architecture", StringComparison.OrdinalIgnoreCase)) return "unsupported";
        if (log.Contains("out of memory", StringComparison.OrdinalIgnoreCase)
            || log.Contains("failed to allocate", StringComparison.OrdinalIgnoreCase)
            || log.Contains("ErrorOutOfDeviceMemory", StringComparison.OrdinalIgnoreCase)
            || log.Contains("OUT_OF_DEVICE_MEMORY", StringComparison.OrdinalIgnoreCase)) return "memory";
        return "start";
    }

    /// <summary>The device name («Vulkan1») of the card among «--list-devices» lines such as
    /// «  Vulkan1: NVIDIA GeForce RTX 3070 (8192 MiB, 7000 MiB free)».</summary>
    internal static string? MatchDevice(string listing, ChosenCard card)
    {
        var same = listing.Split('\n').Select(l => l.Trim())
            .Where(l => l.StartsWith("Vulkan", StringComparison.Ordinal) && l.Contains(':'))
            .Select(l => (Device: l[..l.IndexOf(':')], Name: l[(l.IndexOf(':') + 1)..].Trim()))
            // The name up to « (», exactly: «RTX 3070» is not «RTX 3070 Ti» (review 7).
            .Where(d => string.Equals(d.Name.Split(" (")[0].Trim(), card.Name, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return card.SameNameIndex < same.Count ? same[card.SameNameIndex].Device : null;
    }

    public async Task<ILlmServer> StartAsync(string serverExe, string modelPath, int contextSize, long? fitMarginBytes, string logPath, CancellationToken cancellation,
        string? projectorPath = null)
    {
        VcRuntime.PlaceNextTo(serverExe);
        var port = FreePort();
        var key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        var start = new ProcessStartInfo(serverExe)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            WorkingDirectory = Path.GetDirectoryName(serverExe)!,
        };
        foreach (var a in Arguments(modelPath, contextSize, port, fitMarginBytes, extraMemoryMib?.Invoke() ?? LlmExtraMemory.DefaultMib, projectorPath)) start.ArgumentList.Add(a);
        foreach (var a in ExtraArguments) start.ArgumentList.Add(a);
        if (OperatingSystem.IsWindows())
        {
            start.ArgumentList.Add("--api-key");
            start.ArgumentList.Add(key);
        }
        else
        {
            // Review of L1: on Linux every user can read a process's command line (/proc/<pid>/cmdline), but only its owner its
            // environment, so the key goes in LLAMA_API_KEY, which llama-server reads as --api-key. Its libraries next to it
            // are found through the library path as well as through the build's own search path.
            start.Environment["LLAMA_API_KEY"] = key;
            var folder = Path.GetDirectoryName(serverExe)!;
            start.Environment["LD_LIBRARY_PATH"] = start.Environment.TryGetValue("LD_LIBRARY_PATH", out var libraries) && !string.IsNullOrEmpty(libraries)
                ? folder + ":" + libraries : folder;
        }
        // S4: the card the user chose on a PC with more than one (D87 point 10).
        if (chosen?.Invoke() is { } card && await DeviceAsync(serverExe, card, cancellation).ConfigureAwait(false) is { } device)
        {
            start.ArgumentList.Add("--device");
            start.ArgumentList.Add(device);
        }
        var log = ChildEnvironment.OpenLog(logPath, append: false);
        var tail = new Queue<string>();
        void Record(string? line)
        {
            if (line is null) return;
            lock (log)
            {
                log.WriteLine(line);
                tail.Enqueue(line);
                if (tail.Count > 40) tail.Dequeue();
            }
        }
        Process process;
        try
        {
            process = ChildProcessJob.Start(start) ?? throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, "llama-server did not start",
                ClipperException.Arg("reason", "start"));
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            // For example, security software blocking the executable.
            lock (log) log.Dispose();
            throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, ex.Message, ClipperException.Arg("reason", "start"), ex);
        }
        process.OutputDataReceived += (_, e) => Record(e.Data);
        process.ErrorDataReceived += (_, e) => Record(e.Data);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        var server = new LlamaServer(process, new Uri($"http://127.0.0.1:{port}/"), key, log);
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var deadline = DateTime.UtcNow + LoadTimeout;
        while (true)
        {
            if (process.HasExited)
            {
                string reason;
                lock (log) reason = string.Join("\n", tail);
                await server.DisposeAsync().ConfigureAwait(false);
                throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, reason, ClipperException.Arg("reason", FailureReason(reason)));
            }
            try
            {
                using var response = await http.GetAsync(server.BaseAddress + "health", cancellation).ConfigureAwait(false);
                if (response.IsSuccessStatusCode) return server;
            }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) when (!cancellation.IsCancellationRequested) { }
            catch (OperationCanceledException)
            {
                await server.DisposeAsync().ConfigureAwait(false);
                throw;
            }
            if (DateTime.UtcNow > deadline)
            {
                await server.DisposeAsync().ConfigureAwait(false);
                throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, $"llama-server did not become ready in {LoadTimeout.TotalSeconds:0} s",
                    ClipperException.Arg("reason", "timeout"));
            }
            try { await Task.Delay(250, cancellation).ConfigureAwait(false); }
            catch (OperationCanceledException)
            {
                await server.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }
    }

    /// <summary>llama-server's arguments. M1: with a fit margin «-ngl» is left out, since llama.cpp's fit refuses to adjust a model
    /// whose layer count was given («n_gpu_layers already set by user»), and «--fit-target» is the margin in MiB. «--cache-ram» is always
    /// given (D259): llama-server's own 8,192 MiB fill up, mostly with checks that save next to nothing, and on a 32 GB PC they compete with
    /// the part of the model in system memory (measured on 2026-12-21, EXPERIMENT_LOG). D295: with the image reader, «--mmproj» and an image's tokens at most,
    /// as measured; the reader goes on the card, and llama.cpp's fit counts it (reports/ASSISTANT-IMAGES-MEASUREMENT-20261223.md §5).</summary>
    internal static IReadOnlyList<string> Arguments(string modelPath, int contextSize, int port, long? fitMarginBytes, int extraMemoryMib, string? projectorPath = null)
    {
        var list = new List<string> { "-m", modelPath };
        if (fitMarginBytes is long margin)
            list.AddRange(["--fit", "on", "--fit-target", Math.Max(1, margin / (1024 * 1024)).ToString(System.Globalization.CultureInfo.InvariantCulture)]);
        else
            list.AddRange(["-ngl", "99"]);
        // One slot per classification answered at the same time. They share one context («--kv-unified»), so a request that goes alone, as the
        // Compositor's and the assistant's do, still has all of it, and it takes no more memory than one slot.
        var together = LlmContext.Together(contextSize, fitMarginBytes);
        list.AddRange(["-c", contextSize.ToString(System.Globalization.CultureInfo.InvariantCulture), "--host", "127.0.0.1",
            "--port", port.ToString(System.Globalization.CultureInfo.InvariantCulture), "-np", together.ToString(System.Globalization.CultureInfo.InvariantCulture), "--no-webui",
            "--cache-ram", extraMemoryMib.ToString(System.Globalization.CultureInfo.InvariantCulture)]);
        if (together > 1) list.Add("--kv-unified");
        if (projectorPath is not null)
            list.AddRange(["--mmproj", projectorPath, "--image-max-tokens", AssistantImages.Tokens.ToString(System.Globalization.CultureInfo.InvariantCulture)]);
        return list;
    }

    static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    sealed class LlamaServer(Process process, Uri baseAddress, string apiKey, StreamWriter log) : ILlmServer
    {
        public int ProcessId => process.Id;
        public Uri BaseAddress => baseAddress;
        public string ApiKey => apiKey;
        public bool HasExited => process.HasExited;

        public async ValueTask DisposeAsync()
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    using var wait = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                    await process.WaitForExitAsync(wait.Token).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or OperationCanceledException or System.ComponentModel.Win32Exception) { }
            process.Dispose();
            lock (log) log.Dispose();
        }
    }
}
