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

internal interface ILlmServerLauncher
{
    Task<ILlmServer> StartAsync(string serverExe, string modelPath, int contextSize, string logPath, CancellationToken cancellation);
}

/// <summary>llama.cpp's llama-server as a long-lived child of the Host (D63), on a free
/// loopback port with a random API key, so other local programs cannot use it. It belongs to
/// the Host's job object.</summary>
internal sealed class LlamaServerLauncher : ILlmServerLauncher
{
    public static readonly TimeSpan LoadTimeout = TimeSpan.FromMinutes(3);

    public async Task<ILlmServer> StartAsync(string serverExe, string modelPath, int contextSize, string logPath, CancellationToken cancellation)
    {
        var port = FreePort();
        var key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        var start = new ProcessStartInfo(serverExe)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            WorkingDirectory = Path.GetDirectoryName(serverExe)!,
        };
        foreach (var a in new[] { "-m", modelPath, "-ngl", "99", "-c", contextSize.ToString(), "--host", "127.0.0.1",
                     "--port", port.ToString(), "-np", "1", "--no-webui", "--api-key", key })
            start.ArgumentList.Add(a);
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
            process = Process.Start(start) ?? throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, "llama-server did not start",
                ClipperException.Arg("reason", "start"));
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            // For example, security software blocking the executable.
            lock (log) log.Dispose();
            throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, ex.Message, ClipperException.Arg("reason", "start"), ex);
        }
        ChildProcessJob.Assign(process);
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
                var memory = reason.Contains("out of memory", StringComparison.OrdinalIgnoreCase)
                    || reason.Contains("failed to allocate", StringComparison.OrdinalIgnoreCase)
                    || reason.Contains("ErrorOutOfDeviceMemory", StringComparison.OrdinalIgnoreCase)
                    || reason.Contains("OUT_OF_DEVICE_MEMORY", StringComparison.OrdinalIgnoreCase);
                throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, reason, ClipperException.Arg("reason", memory ? "memory" : "start"));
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
