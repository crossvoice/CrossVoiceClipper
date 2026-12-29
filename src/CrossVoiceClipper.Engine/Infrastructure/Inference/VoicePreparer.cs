using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

/// <summary>The model calls of a file's preparation (S4): its transcript, and a voice fingerprint per
/// span. The real one asks the inference process; tests use a fake.</summary>
internal interface IVoicePreparer
{
    /// <summary>The engine and the audio models are installed and checked.</summary>
    bool Ready { get; }
    /// <summary>The words of a 16 kHz mono WAV and their times, in seconds from its start.</summary>
    Task<Transcript> TranscribeAsync(string wav, string? language, double seconds, Action<double> progress, CancellationToken cancellation);
    /// <summary>D312: the words of the stretches given, transcribed without the voice detector (<see cref="SecondPass"/>). A preparer
    /// that has no second pass finds none.</summary>
    Task<Transcript> TranscribeWindowsAsync(string wav, string? language, double seconds, IReadOnlyList<(double Start, double End)> windows,
        Action<double> progress, CancellationToken cancellation) => Task.FromResult(new Transcript(language, seconds, []));
    /// <summary>One L2-normalised fingerprint per span of the WAV (seconds), or null for a span too short.</summary>
    Task<IReadOnlyList<float[]?>> EmbedAsync(string wav, IReadOnlyList<(double Start, double End)> spans, Action<double> progress, CancellationToken cancellation);
}

/// <summary>Preparation's calls to the inference process, through its supervisor (S4). The time a
/// request may take grows with the audio, so a slow card at the floor (D62) is not cut short.</summary>
internal sealed class InferenceVoicePreparer(Func<bool> ready, InferenceHost host) : IVoicePreparer
{
    public bool Ready => ready();

    public Task<Transcript> TranscribeAsync(string wav, string? language, double seconds, Action<double> progress, CancellationToken cancellation) =>
        TranscribeAsync(new JsonObject { ["op"] = "transcribe", ["wav"] = wav, ["language"] = language }, seconds, progress, cancellation);

    public Task<Transcript> TranscribeWindowsAsync(string wav, string? language, double seconds, IReadOnlyList<(double Start, double End)> windows,
        Action<double> progress, CancellationToken cancellation) =>
        TranscribeAsync(new JsonObject
        {
            ["op"] = "transcribe", ["wav"] = wav, ["language"] = language,
            ["windows"] = new JsonArray([.. windows.Select(w => (JsonNode)new JsonArray(Math.Round(w.Start, 3), Math.Round(w.End, 3)))]),
        }, seconds, progress, cancellation);

    async Task<Transcript> TranscribeAsync(JsonObject request, double seconds, Action<double> progress, CancellationToken cancellation)
    {
        var timeout = TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(seconds * 1.5);
        var reply = await host.RequestAsync(request, ErrorCodes.PreparationFailed, timeout, cancellation, progress).ConfigureAwait(false);
        var segments = new List<TranscriptSegment>();
        foreach (var node in reply["segments"]?.AsArray() ?? [])
        {
            if (node is not JsonObject segment) continue;
            var words = new List<TranscriptWord>();
            foreach (var w in segment["words"]?.AsArray() ?? [])
                if (w is JsonObject word)
                    words.Add(new TranscriptWord((double?)word["start"] ?? 0, (double?)word["end"] ?? 0, (string?)word["word"] ?? "", (double?)word["probability"] ?? 0));
            segments.Add(new TranscriptSegment((double?)segment["start"] ?? 0, (double?)segment["end"] ?? 0, (string?)segment["text"] ?? "",
                (double?)segment["avg_logprob"] ?? 0, words));
        }
        return new Transcript((string?)reply["language"], (double?)reply["duration"] ?? seconds, segments);
    }

    public async Task<IReadOnlyList<float[]?>> EmbedAsync(string wav, IReadOnlyList<(double Start, double End)> spans, Action<double> progress, CancellationToken cancellation)
    {
        if (spans.Count == 0) return [];
        var request = new JsonObject
        {
            ["op"] = "embed", ["wav"] = wav,
            ["spans"] = new JsonArray([.. spans.Select(s => (JsonNode)new JsonArray(Math.Round(s.Start, 3), Math.Round(s.End, 3)))]),
        };
        var timeout = TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(spans.Count * 0.5);
        var reply = await host.RequestAsync(request, ErrorCodes.PreparationFailed, timeout, cancellation, progress).ConfigureAwait(false);
        var values = reply["embeddings"]?.AsArray() ?? [];
        if (values.Count != spans.Count)
        {
            await host.DiscardAsync().ConfigureAwait(false);
            throw new ClipperException(ErrorCodes.PreparationFailed, $"{values.Count} fingerprints for {spans.Count} spans");
        }
        return values.Select(v => v is null ? null : VoiceMath.FromBytes(Convert.FromBase64String((string)v!))).ToList();
    }
}
