using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Services;

/// <summary>Starts the Host next to the Desktop, connects to it over a named pipe unique to
/// this Desktop process, follows its event stream, and restarts it once if it stops. Events
/// the Desktop records itself (for example the Host stopping) are sent to the Host's
/// diagnostics when it is reachable, and kept here until then.</summary>
public sealed class HostConnection : IDisposable
{
    readonly object _sync = new();
    readonly List<DiagnosticEventDto> _pending = [];
    readonly CancellationTokenSource _life = new();
    readonly SemaphoreSlim _starting = new(1, 1);
    Process? _process;
    int _following;
    bool _restartedOnce;

    public HostConnection(string dataDirectory)
    {
        DataDirectory = dataDirectory;
        PipeName = $"CrossVoiceClipper.Host.{Environment.ProcessId}.{Guid.NewGuid():N}";
        Client = new HostClient(PipeName);
    }

    public string DataDirectory { get; }
    public string PipeName { get; }
    public HostClient Client { get; }
    public bool Available { get; private set; }

    /// <summary>Why the last start failed, when the Host could say it (for example a database
    /// from a newer Clipper). Null when it simply did not answer.</summary>
    public ApiErrorDto? LastError { get; private set; }

    /// <summary>Raised on a background thread for every Host event.</summary>
    public event Action<HostEventDto>? EventReceived;
    /// <summary>Raised on a background thread when the Host becomes reachable or unreachable.</summary>
    public event Action<bool>? AvailabilityChanged;

    public IReadOnlyList<DiagnosticEventDto> PendingDiagnostics
    {
        get { lock (_sync) return _pending.ToList(); }
    }

    public static string HostPath => Path.Combine(AppContext.BaseDirectory, "CrossVoiceClipper.Host.exe");

    string StartupErrorPath => Path.Combine(DataDirectory, "diagnostics", HostExitCodes.StartupErrorFile);

    /// <summary>Connects to the Host, starting it if needed. One start runs at a time, and a
    /// Host that still answers is reused rather than killed (it may be moving a library).</summary>
    public async Task<bool> StartAsync()
    {
        await _starting.WaitAsync();
        try
        {
            if (_process is { HasExited: false } && await AnswersAsync())
            {
                Connected();
                return true;
            }
            return await LaunchAsync();
        }
        finally
        {
            _starting.Release();
        }
    }

    async Task<bool> LaunchAsync()
    {
        LastError = null;
        var started = DateTime.UtcNow;
        try
        {
            StopProcess();
            var info = new ProcessStartInfo(HostPath)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = AppContext.BaseDirectory,
            };
            info.ArgumentList.Add("--pipe"); info.ArgumentList.Add(PipeName);
            info.ArgumentList.Add("--data"); info.ArgumentList.Add(DataDirectory);
            info.ArgumentList.Add("--parent-pid"); info.ArgumentList.Add(Environment.ProcessId.ToString());
            _process = Process.Start(info);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
        {
            return Failed(ErrorCodes.HostUnreachable, $"{HostPath}: {ex.Message}");
        }

        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline && !_life.IsCancellationRequested)
        {
            if (_process is { HasExited: true } exited)
            {
                var error = ReadStartupError(started);
                if (error is not null)
                {
                    LastError = error;
                    return Failed(error.Code, error.Detail, error.Args);
                }
                return Failed(ErrorCodes.HostUnreachable, $"The Host exited with code {exited.ExitCode} while starting.");
            }
            try
            {
                var status = await Client.StatusAsync(_life.Token);
                if (status.ApiVersion != ApiInfo.Version)
                {
                    LastError = new ApiErrorDto(ErrorCodes.HostIncompatible, new Dictionary<string, string>(), $"API {status.ApiVersion}, expected {ApiInfo.Version}");
                    return Failed(LastError.Code, LastError.Detail);
                }
                Connected();
                await FlushAsync();
                return true;
            }
            catch (HostApiException)
            {
                await Task.Delay(150);
            }
        }
        return Failed(ErrorCodes.HostUnreachable, "The Host did not answer within 20 seconds.");
    }

    async Task<bool> AnswersAsync()
    {
        try { return (await Client.StatusAsync(_life.Token)).ApiVersion == ApiInfo.Version; }
        catch (HostApiException) { return false; }
    }

    void Connected()
    {
        SetAvailable(true);
        if (Interlocked.Exchange(ref _following, 1) == 0) _ = Task.Run(FollowEventsAsync);
    }

    bool Failed(string code, string? detail, IReadOnlyDictionary<string, string>? args = null)
    {
        Record(DiagnosticLevels.Error, code, detail, args);
        SetAvailable(false);
        return false;
    }

    ApiErrorDto? ReadStartupError(DateTime since)
    {
        try
        {
            var file = new FileInfo(StartupErrorPath);
            if (!file.Exists || file.LastWriteTimeUtc < since.AddSeconds(-1)) return null;
            return JsonSerializer.Deserialize<ApiErrorDto>(File.ReadAllText(file.FullName), HostClient.Json);
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    async Task FollowEventsAsync()
    {
        try
        {
            await foreach (var item in Client.EventsAsync(_life.Token)) EventReceived?.Invoke(item);
        }
        catch (Exception ex) when (ex is HostApiException or HttpRequestException or IOException) { }
        catch (OperationCanceledException) { return; }
        finally
        {
            Interlocked.Exchange(ref _following, 0);
        }
        if (_life.IsCancellationRequested) return;

        // The stream ended. If the Host still answers, only the stream dropped: follow again.
        if (await AnswersAsync())
        {
            Connected();
            return;
        }
        // The Host stopped. Restart it once on our own; after that the banner offers Retry.
        Record(DiagnosticLevels.Warning, EventCodes.HostRestarted, _process is { HasExited: true } p ? $"exit code {p.ExitCode}" : "event stream closed");
        SetAvailable(false);
        if (_restartedOnce) return;
        _restartedOnce = true;
        await StartAsync();
    }

    /// <summary>Records a Desktop-side event in diagnostics (sent when the Host is reachable).</summary>
    public void Record(string level, string code, string? detail = null, IReadOnlyDictionary<string, string>? args = null)
    {
        lock (_sync) _pending.Add(new DiagnosticEventDto(DateTimeOffset.UtcNow, level, code, args ?? new Dictionary<string, string>(), detail, "desktop"));
        if (Available) _ = FlushAsync();
    }

    async Task FlushAsync()
    {
        List<DiagnosticEventDto> batch;
        lock (_sync)
        {
            if (_pending.Count == 0) return;
            batch = _pending.ToList();
        }
        try
        {
            await Client.ReportAsync(batch, _life.Token);
            lock (_sync) _pending.RemoveAll(batch.Contains);
        }
        catch (HostApiException) { }
        catch (OperationCanceledException) { }
    }

    void SetAvailable(bool available)
    {
        Available = available;
        AvailabilityChanged?.Invoke(available);
    }

    void StopProcess()
    {
        try
        {
            if (_process is { HasExited: false }) _process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException) { }
        _process?.Dispose();
        _process = null;
    }

    public void Dispose()
    {
        _life.Cancel();
        StopProcess();
        Client.Dispose();
    }
}
