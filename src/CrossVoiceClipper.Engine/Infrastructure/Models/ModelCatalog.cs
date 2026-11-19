using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossVoiceClipper.Engine.Infrastructure.Models;

/// <summary>One pinned file: where it comes from, where it goes in the model store, and how to
/// verify it.</summary>
internal sealed record CatalogFile(string Url, string Path, long Size, string Sha256);

internal sealed record CatalogPackage(string Id, string Group, IReadOnlyList<CatalogFile> Files, long DownloadBytes, IReadOnlyList<string>? Lock)
{
    /// <summary>Changes when any pinned file changes, so an installed package from an older
    /// catalog is not taken as current.</summary>
    public string Fingerprint => Hash(string.Join("\n", Files.Select(f => f.Sha256)) + "\n" + string.Join("\n", Lock ?? []));

    static string Hash(string text) => Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));
}

internal sealed record CatalogLlm(string Id, string Name, string? Quantization, long GpuMemoryBytes, int ContextSize, bool Recommended, IReadOnlyList<CatalogFile> Files);

/// <summary>The model catalog (D38, D44, D63): versioned data built by
/// tools/models/build_catalog.py and embedded in the Engine.</summary>
internal sealed record ModelCatalog(int Schema, string CatalogVersion, IReadOnlyList<CatalogPackage> Packages, IReadOnlyList<CatalogLlm> Llms)
{
    public const string PythonPackage = "engine.python";
    public const string WheelsPackage = "engine.packages";
    public const string LlamaPackage = "engine.llama";
    public const string FfmpegPackage = "tools.ffmpeg";
    public const string DenoPackage = "tools.deno";
    public const string YtDlpPackage = "tools.ytdlp";

    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { NumberHandling = JsonNumberHandling.Strict };

    public static ModelCatalog LoadEmbedded()
    {
        using var stream = typeof(ModelCatalog).Assembly.GetManifestResourceStream("CrossVoiceClipper.Engine.model-catalog.json")
            ?? throw new InvalidOperationException("The embedded model catalog is missing.");
        return Parse(stream);
    }

    public static ModelCatalog Parse(Stream stream)
    {
        var catalog = JsonSerializer.Deserialize<ModelCatalog>(stream, Json) ?? throw new InvalidDataException("Empty model catalog.");
        if (catalog.Schema != 1) throw new InvalidDataException($"Unsupported model catalog schema {catalog.Schema}.");
        return catalog;
    }

    public CatalogPackage Package(string id) => Packages.First(p => p.Id == id);

    public CatalogLlm RecommendedLlm => Llms.First(l => l.Recommended);
}
