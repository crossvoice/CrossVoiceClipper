using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

/// <summary>The Python inference process (D63): one long-lived child of the Host that speaks
/// JSON lines over stdin/stdout, one request at a time. Its stderr goes to a log file in the
/// diagnostics folder. It runs isolated from the user's Python settings and belongs to the
/// Host's job object, so it never outlives the Host.</summary>
internal sealed class InferenceProcess : IAsyncDisposable
{
    static readonly TimeSpan HelloTimeout = TimeSpan.FromSeconds(60);

    readonly Process _process;
    readonly SemaphoreSlim _gate = new(1, 1);
    readonly StreamWriter _log;

    InferenceProcess(Process process, StreamWriter log, JsonObject hello)
    {
        _process = process;
        _log = log;
        Hello = hello;
    }

    public JsonObject Hello { get; }
    public bool HasExited => _process.HasExited;
    public int ProcessId => _process.Id;

    public static async Task<InferenceProcess> StartAsync(string pythonExe, string script, string modelsRoot, string logPath, CancellationToken cancellation,
        string? gpu = null)
    {
        cancellation.ThrowIfCancellationRequested();
        VcRuntime.PlaceNextTo(pythonExe);
        var start = new ProcessStartInfo(pythonExe)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardInputEncoding = new UTF8Encoding(false),
        };
        // -I: isolated mode (no user site, no PYTHON* variables, no script folder on the path).
        foreach (var a in new[] { "-I", "-u", "-X", "utf8", script }) start.ArgumentList.Add(a);
        ChildEnvironment.IsolatePython(start);
        ChildEnvironment.AddCudaLibraries(start, pythonExe);
        start.Environment["CLIPPER_MODELS"] = modelsRoot;
        start.Environment["HF_HUB_OFFLINE"] = "1";
        start.Environment["TRANSFORMERS_OFFLINE"] = "1";
        // S4: the graphics card the user chose, by its UUID, on a PC with more than one (D87 point 10).
        if (gpu is not null) start.Environment["CUDA_VISIBLE_DEVICES"] = gpu;
        var log = ChildEnvironment.OpenLog(logPath, append: true);
        Process? process = null;
        try
        {
            process = ChildProcessJob.Start(start) ?? throw new ClipperException(ErrorCodes.ModelsEngineCheckFailed, "the inference process did not start");
            process.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (log) log.WriteLine(e.Data); };
            process.BeginErrorReadLine();
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            limit.CancelAfter(HelloTimeout);
            string? line;
            try { line = await process.StandardOutput.ReadLineAsync(limit.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
            {
                throw new ClipperException(ErrorCodes.ModelsEngineCheckFailed, $"the inference process did not answer in {HelloTimeout.TotalSeconds:0} s");
            }
            JsonObject? hello = null;
            try { hello = line is null ? null : JsonNode.Parse(line) as JsonObject; }
            catch (JsonException) { }
            if (hello?["ready"]?.GetValue<bool>() != true)
                throw new ClipperException(ErrorCodes.ModelsEngineCheckFailed, $"the inference process did not report ready: {line}");
            return new InferenceProcess(process, log, hello);
        }
        catch (Exception ex) when (ex is ClipperException or OperationCanceledException or System.ComponentModel.Win32Exception or IOException)
        {
            if (process is not null)
            {
                try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
                process.Dispose();
            }
            lock (log) log.Dispose();
            if (ex is System.ComponentModel.Win32Exception or IOException)
                throw new ClipperException(ErrorCodes.ModelsEngineCheckFailed, ex.Message, inner: ex);
            throw;
        }
    }

    /// <summary>Sends one request and waits for its reply. A failure reply becomes
    /// <paramref name="failureCode"/> with the process's message as detail. While a long request
    /// runs (S4), the process may send progress lines with the request's id and no «ok»; they go
    /// to <paramref name="progress"/>.</summary>
    public async Task<JsonObject> RequestAsync(JsonObject request, string failureCode, TimeSpan timeout, CancellationToken cancellation,
        Action<double>? progress = null)
    {
        await _gate.WaitAsync(cancellation).ConfigureAwait(false);
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            limit.CancelAfter(timeout);
            await _process.StandardInput.WriteLineAsync(request.ToJsonString().AsMemory(), limit.Token).ConfigureAwait(false);
            await _process.StandardInput.FlushAsync(limit.Token).ConfigureAwait(false);
            JsonObject reply;
            while (true)
            {
                var line = await _process.StandardOutput.ReadLineAsync(limit.Token).ConfigureAwait(false)
                    ?? throw new ClipperException(failureCode, $"the inference process exited during «{request["op"]}»",
                        ClipperException.Arg("reason", "exited"));
                try { reply = JsonNode.Parse(line)!.AsObject(); }
                catch (Exception ex) when (ex is JsonException or InvalidOperationException)
                {
                    throw new ClipperException(failureCode, $"unreadable reply to «{request["op"]}»: {line}", inner: ex);
                }
                if (reply["ok"] is null && reply["progress"] is JsonNode fraction && request["id"] is JsonNode own && (string?)reply["id"] == (string?)own)
                {
                    progress?.Invoke(Math.Clamp((double?)fraction ?? 0, 0, 1));
                    continue;
                }
                break;
            }
            // A request with an id must get its own reply (S3): anything else is a late answer to an
            // abandoned request, and the caller stops the process.
            if (request["id"] is JsonNode id && (string?)reply["id"] != (string?)id)
                throw new ClipperException(failureCode, $"the reply to «{request["op"]}» belongs to another request: {reply.ToJsonString()}");
            if (reply["ok"]?.GetValue<bool>() != true)
                throw new ClipperException(failureCode, (string?)reply["error"] ?? reply.ToJsonString());
            return reply;
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            throw new ClipperException(failureCode, $"«{request["op"]}» took longer than {timeout.TotalSeconds:0} s");
        }
        catch (IOException ex)
        {
            throw new ClipperException(failureCode, $"the inference process stopped during «{request["op"]}»: {ex.Message}", inner: ex);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Stops the process at once, whatever it is doing: after a cancelled or failed request
    /// its next output can no longer be trusted.</summary>
    public void Kill()
    {
        try { if (!_process.HasExited) _process.Kill(entireProcessTree: true); }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        _process.Dispose();
        lock (_log) _log.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!_process.HasExited)
            {
                await _process.StandardInput.WriteLineAsync("{\"op\":\"quit\"}").ConfigureAwait(false);
                await _process.StandardInput.FlushAsync().ConfigureAwait(false);
                using var wait = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                try { await _process.WaitForExitAsync(wait.Token).ConfigureAwait(false); }
                catch (OperationCanceledException) { _process.Kill(entireProcessTree: true); }
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException) { }
        _process.Dispose();
        lock (_log) _log.Dispose();
        _gate.Dispose();
    }
}
