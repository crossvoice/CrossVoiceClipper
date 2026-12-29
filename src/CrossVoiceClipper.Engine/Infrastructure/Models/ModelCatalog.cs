using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossVoiceClipper.Engine.Infrastructure.Models;

/// <summary>One pinned file: where it comes from, where it goes in the model store, and how to
/// verify it.</summary>
internal sealed record CatalogFile(string Url, string Path, long Size, string Sha256);

/// <param name="Os">L1: «windows» or «linux» for a package built for one OS (the interpreter, the wheels, llama-server and
/// the tools); null for a package every OS shares (the audio models, the LLMs). It is not part of the fingerprint, so the
/// Windows packages keep the fingerprints they had before Linux was added.</param>
/// <param name="Optional">D318: a model only an option uses: it is downloaded when the option is turned on, and nothing waits for it.</param>
internal sealed record CatalogPackage(string Id, string Group, IReadOnlyList<CatalogFile> Files, long DownloadBytes, IReadOnlyList<string>? Lock, string? Os = null,
    bool Optional = false)
{
    /// <summary>Changes when any pinned file changes, so an installed package from an older
    /// catalog is not taken as current.</summary>
    public string Fingerprint => Hash(string.Join("\n", Files.Select(f => f.Sha256)) + "\n" + string.Join("\n", Lock ?? []));

    static string Hash(string text) => Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));
}

/// <param name="MinSystemMemoryBytes">M1 (D246): the system memory under which the model is not suggested («Necesita 32 GB»); null
/// for a model with no such need. A PC sold with 32 GB reports less (31 GiB here), so the figure is 30 GiB.</param>
/// <param name="Projector">D295: the model's image reader («mmproj», F16) at the model's own revision; null for a model that reads no images in Clipper (the 4B,
/// by the measurement). It is part of the model's package (250 A): downloaded, counted and removed with it. It is not in <see cref="Files"/>, so the model is used without it
/// and a PC that already has the model keeps using it while the reader downloads.</param>
internal sealed record CatalogLlm(string Id, string Name, string? Quantization, long GpuMemoryBytes, int ContextSize, bool Recommended, IReadOnlyList<CatalogFile> Files,
    long? MinSystemMemoryBytes = null, CatalogFile? Projector = null)
{
    /// <summary>Every file of the model's package: the model's and its image reader.</summary>
    public IReadOnlyList<CatalogFile> Package => Projector is null ? Files : [.. Files, Projector];
}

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
    public const string EchoPackage = "audio.echo";

    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { NumberHandling = JsonNumberHandling.Strict };

    /// <summary>L1: the OS this Clipper runs on, as the catalog names it.</summary>
    public static string CurrentOs => OperatingSystem.IsWindows() ? "windows" : "linux";

    /// <summary>The embedded catalog as this OS sees it.</summary>
    public static ModelCatalog LoadEmbedded() => LoadEmbeddedAll().ForOs(CurrentOs);

    /// <summary>The embedded catalog with every OS's packages.</summary>
    public static ModelCatalog LoadEmbeddedAll()
    {
        using var stream = typeof(ModelCatalog).Assembly.GetManifestResourceStream("CrossVoiceClipper.Engine.model-catalog.json")
            ?? throw new InvalidOperationException("The embedded model catalog is missing.");
        return Parse(stream);
    }

    /// <summary>L1: the packages one OS installs: those built for it and those every OS shares, in the catalog's order.</summary>
    public ModelCatalog ForOs(string os) => this with { Packages = [.. Packages.Where(p => p.Os is null || p.Os == os)] };

    public static ModelCatalog Parse(Stream stream)
    {
        var catalog = JsonSerializer.Deserialize<ModelCatalog>(stream, Json) ?? throw new InvalidDataException("Empty model catalog.");
        if (catalog.Schema != 1) throw new InvalidDataException($"Unsupported model catalog schema {catalog.Schema}.");
        return catalog;
    }

    public CatalogPackage Package(string id) => Packages.First(p => p.Id == id);

    public CatalogLlm RecommendedLlm => Llms.First(l => l.Recommended);
}
