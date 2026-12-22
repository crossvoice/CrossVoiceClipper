using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

/// <summary>Where the inference process comes from: the store's Python, the shipped script, the
/// models root and the log file, and the graphics card it runs on (S4: an NVIDIA card's UUID, or null
/// for the driver's default).</summary>
internal sealed record InferencePaths(string Python, string Script, string Models, string Log, string? Gpu = null);

/// <summary>The supervisor of the one inference process (D63, S4): language detection and preparation
/// share it, one request at a time. It starts the process on the first request and starts it again
/// after it died; after <see cref="IdleRelease"/> without requests it stops it, so no model keeps GPU
/// memory. Each request gets an id its reply must echo, and a request that is cancelled, times out or
/// fails stops the process: its late reply could otherwise be read as the answer to the next one. A
/// change of graphics card starts a new process on the next request.</summary>
internal sealed class InferenceHost(Func<InferencePaths> paths)
{
    internal static TimeSpan IdleRelease { get; set; } = TimeSpan.FromMinutes(3);

    readonly SemaphoreSlim _gate = new(1, 1);
    InferenceProcess? _process;
    string? _processGpu;
    CancellationTokenSource? _idle;

    /// <summary>How many times a process was started (tests and diagnostics).</summary>
    public int Starts { get; private set; }

    /// <summary>M1: the running process's id, read without waiting for a request in progress, so the language model's load can
    /// count the card memory it holds; null when none runs.</summary>
    public int? ProcessId => _process is { HasExited: false } running ? running.ProcessId : null;

    public async Task<JsonObject> RequestAsync(JsonObject request, string failureCode, TimeSpan timeout, CancellationToken cancellation,
        Action<double>? progress = null)
    {
        await _gate.WaitAsync(cancellation).ConfigureAwait(false);
        try
        {
            return await HeldRequestAsync(request, failureCode, timeout, cancellation, progress).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>The request only when no other request holds the process; null otherwise. For work ahead of time (the Library's
    /// cleaning made ready), which must not wait behind a transcription nor take the process from it.</summary>
    public async Task<JsonObject?> RequestIfIdleAsync(JsonObject request, string failureCode, TimeSpan timeout, CancellationToken cancellation)
    {
        if (!await _gate.WaitAsync(0, cancellation).ConfigureAwait(false)) return null;
        try
        {
            return await HeldRequestAsync(request, failureCode, timeout, cancellation, null).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>One request, with the gate held: the process is started when none runs (or the card changed), and stopped when the
    /// request fails, so a late reply is never taken for the next one.</summary>
    async Task<JsonObject> HeldRequestAsync(JsonObject request, string failureCode, TimeSpan timeout, CancellationToken cancellation, Action<double>? progress)
    {
        _idle?.Cancel();
        var where = paths();
        if (_process is not null && (_process.HasExited || _processGpu != where.Gpu))
        {
            if (_process.HasExited) _process.Kill();
            else await _process.DisposeAsync().ConfigureAwait(false);
            _process = null;
        }
        if (_process is null)
        {
            try
            {
                _process = await InferenceProcess.StartAsync(where.Python, where.Script, where.Models, where.Log, cancellation, where.Gpu).ConfigureAwait(false);
                _processGpu = where.Gpu;
                Starts++;
            }
            catch (ClipperException ex) when (ex.Code == ErrorCodes.ModelsEngineCheckFailed && failureCode != ErrorCodes.ModelsEngineCheckFailed)
            {
                throw new ClipperException(failureCode, ex.Detail, ClipperException.Arg("reason", "start"), ex);
            }
        }
        request["id"] = Guid.NewGuid().ToString("N");
        try
        {
            var reply = await _process.RequestAsync(request, failureCode, timeout, cancellation, progress).ConfigureAwait(false);
            ScheduleRelease();
            return reply;
        }
        catch
        {
            _process?.Kill();
            _process = null;
            throw;
        }
    }

    /// <summary>Stops the process now: its last answer cannot be trusted (an answer that does not fit
    /// its request).</summary>
    public async Task DiscardAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            _idle?.Cancel();
            _process?.Kill();
            _process = null;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Stops the process when no request is running; a running one keeps it, and the next
    /// request decides (a change of card starts a new process).</summary>
    public async Task ReleaseIfIdleAsync()
    {
        if (!await _gate.WaitAsync(0).ConfigureAwait(false)) return;
        try
        {
            _idle?.Cancel();
            if (_process is not null) await _process.DisposeAsync().ConfigureAwait(false);
            _process = null;
        }
        finally
        {
            _gate.Release();
        }
    }

    void ScheduleRelease()
    {
        var idle = new CancellationTokenSource();
        _idle = idle;
        _ = Task.Delay(IdleRelease, idle.Token).ContinueWith(async t =>
        {
            if (t.IsCanceled) return;
            await _gate.WaitAsync().ConfigureAwait(false);
            try
            {
                if (idle.IsCancellationRequested || _process is null) return;
                await _process.DisposeAsync().ConfigureAwait(false);
                _process = null;
            }
            finally
            {
                _gate.Release();
            }
        }, TaskScheduler.Default);
    }

    public async Task StopAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            _idle?.Cancel();
            if (_process is not null) await _process.DisposeAsync().ConfigureAwait(false);
            _process = null;
        }
        finally
        {
            _gate.Release();
        }
    }
}
