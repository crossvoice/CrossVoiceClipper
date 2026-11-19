using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

/// <summary>Detects the language of audio pieces (D18). The real one asks the inference process;
/// tests use a fake.</summary>
internal interface ILanguageDetector
{
    /// <summary>The engine and the transcription model are installed and checked.</summary>
    bool Ready { get; }
    Task<IReadOnlyList<LanguagePiece>> DetectAsync(IReadOnlyList<string> pieces, CancellationToken cancellation);
    Task StopAsync();
}

/// <summary>Where the inference process comes from: the store's Python, the shipped script, the
/// models root and the log file.</summary>
internal sealed record InferencePaths(string Python, string Script, string Models, string Log);

/// <summary>Language detection in the inference process (D63). The process starts on the first
/// request and stays while it is used; after <see cref="IdleRelease"/> without requests it stops,
/// so the transcription model does not keep GPU memory. Each request carries an id that its reply
/// must echo, and a request that is cancelled, times out or fails stops the process: its late
/// reply could otherwise be read as the answer to the next file. Its supervision across all
/// processing operations comes in S4.</summary>
internal sealed class InferenceLanguageDetector(Func<bool> ready, Func<InferencePaths> paths) : ILanguageDetector
{
    public static readonly TimeSpan IdleRelease = TimeSpan.FromMinutes(3);
    internal static TimeSpan RequestTimeout { get; set; } = TimeSpan.FromMinutes(3);

    readonly SemaphoreSlim _gate = new(1, 1);
    InferenceProcess? _process;
    CancellationTokenSource? _idle;

    public bool Ready => ready();

    public async Task<IReadOnlyList<LanguagePiece>> DetectAsync(IReadOnlyList<string> pieces, CancellationToken cancellation)
    {
        await _gate.WaitAsync(cancellation).ConfigureAwait(false);
        try
        {
            _idle?.Cancel();
            if (_process is null || _process.HasExited)
            {
                _process?.Kill();
                _process = null;
                var where = paths();
                try
                {
                    _process = await InferenceProcess.StartAsync(where.Python, where.Script, where.Models, where.Log, cancellation).ConfigureAwait(false);
                }
                catch (ClipperException ex) when (ex.Code == ErrorCodes.ModelsEngineCheckFailed)
                {
                    throw new ClipperException(ErrorCodes.SourceLanguageFailed, ex.Detail, inner: ex);
                }
            }
            var request = new JsonObject
            {
                ["op"] = "detect_language", ["id"] = Guid.NewGuid().ToString("N"),
                ["pieces"] = new JsonArray([.. pieces.Select(p => (JsonNode)p)]),
            };
            try
            {
                var reply = await _process.RequestAsync(request, ErrorCodes.SourceLanguageFailed, RequestTimeout, cancellation).ConfigureAwait(false);
                var result = new List<LanguagePiece>();
                foreach (var piece in reply["pieces"]?.AsArray() ?? [])
                    result.Add(new LanguagePiece((string?)piece?["language"], (double?)piece?["probability"] ?? 0));
                if (result.Count != pieces.Count)
                    throw new ClipperException(ErrorCodes.SourceLanguageFailed, $"{result.Count} answers for {pieces.Count} pieces");
                ScheduleRelease();
                return result;
            }
            catch
            {
                _process?.Kill();
                _process = null;
                throw;
            }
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
