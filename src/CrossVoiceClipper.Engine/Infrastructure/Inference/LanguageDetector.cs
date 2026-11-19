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

/// <summary>Language detection in the inference process (D63), through its supervisor (S4), which
/// starts the process on the first request, stops it after a while without requests, and stops it
/// after any request that is cancelled, times out or fails. A reply with another number of pieces
/// than asked also stops it.</summary>
internal sealed class InferenceLanguageDetector(Func<bool> ready, InferenceHost host) : ILanguageDetector
{
    internal static TimeSpan RequestTimeout { get; set; } = TimeSpan.FromMinutes(3);

    /// <summary>A detector with a supervisor of its own (S3 tests).</summary>
    public InferenceLanguageDetector(Func<bool> ready, Func<InferencePaths> paths) : this(ready, new InferenceHost(paths)) { }

    public bool Ready => ready();

    public async Task<IReadOnlyList<LanguagePiece>> DetectAsync(IReadOnlyList<string> pieces, CancellationToken cancellation)
    {
        var request = new JsonObject
        {
            ["op"] = "detect_language", ["pieces"] = new JsonArray([.. pieces.Select(p => (JsonNode)p)]),
        };
        var reply = await host.RequestAsync(request, ErrorCodes.SourceLanguageFailed, RequestTimeout, cancellation).ConfigureAwait(false);
        var result = new List<LanguagePiece>();
        foreach (var piece in reply["pieces"]?.AsArray() ?? [])
            result.Add(new LanguagePiece((string?)piece?["language"], (double?)piece?["probability"] ?? 0));
        if (result.Count != pieces.Count)
        {
            await host.DiscardAsync().ConfigureAwait(false);
            throw new ClipperException(ErrorCodes.SourceLanguageFailed, $"{result.Count} answers for {pieces.Count} pieces");
        }
        return result;
    }

    public Task StopAsync() => host.StopAsync();
}
