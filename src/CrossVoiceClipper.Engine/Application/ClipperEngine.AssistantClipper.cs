using System.Globalization;
using System.Text;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Guide;
using CrossVoiceClipper.Engine.Infrastructure.Licenses;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>M9.1 (D301; Technical Architecture §51): Clipper itself, for the assistant. A sheet Clipper writes from what it already knows of itself: the licences' list, which also
/// fills «Licencias» and THIRD-PARTY-NOTICES.txt, and the page Modelos (what is installed, the model in use by the name it is shown with, the graphics card); and the installed
/// version's own code and documents (<see cref="SourceBook"/>).</summary>
public sealed partial class ClipperEngine
{
    /// <summary>Where Clipper is published.</summary>
    internal const string Repository = "https://github.com/CrossVoice/CrossVoiceClipper";

    /// <summary>Everything the assistant is told of Clipper itself, in English, each part with its name, version, licence, what Clipper uses it for and whether it is installed.</summary>
    internal string ClipperSheet(AssistantFacts facts)
    {
        var (licenses, models) = (Licenses(), GetModels());
        var parts = Infrastructure.Licenses.Licenses.Parts;
        var s = new StringBuilder();
        s.Append($"CrossVoice Clipper {licenses.Version}, free and open source, license {licenses.License}. {licenses.Notice.Split('\n').FirstOrDefault(l => l.StartsWith("Copyright", StringComparison.Ordinal)) ?? ""}\n");
        s.Append($"This copy runs on {RunsOn}; they are using {(facts.Browser ? "it in the browser" : $"its {RunsOn} application")}. There is a Windows application, and a version for the browser, on Windows and Linux.\n");
        s.Append($"Its code, its releases and the problems people report are at {Repository} (releases: {Repository}/releases; to report a problem or propose something: {Repository}/issues). ");
        s.Append("Its code and documents for this very version can be searched here with search_code.\n");
        // Told only of the parts, the model says that llama.cpp or the whole of Clipper runs in Python.
        s.Append("How it is written: in C# with .NET, the engine that does the work (src/CrossVoiceClipper.Engine), the Windows application (src/CrossVoiceClipper.Desktop, WPF) and the browser version's server "
            + "(src/CrossVoiceClipper.Host, ASP.NET Core); in TypeScript with React, the browser version's pages (src/CrossVoiceClipper.Web); in Python, only the scripts that run the audio models (src/inference), with faster-whisper, "
            + "SpeechBrain, Transformers and PyTorch, which are Python libraries. llama.cpp, FFmpeg, yt-dlp and Deno are programs of their own that the engine starts.\n\n");
        s.Append("Language models (Modelos; one is in use, for classifying, translating, composing and this assistant):\n");
        foreach (var llm in models.Llms)
            s.Append($"- {Quoted(llm.Name)}{(llm.Quantization is { } q ? $", {q}" : "")}: {(llm.Active ? "IN USE; " : "")}{StateWords(llm.State)}"
                + (llm.Source == LlmSource.Imported ? "; imported by the user" : llm.Recommended ? "; the recommended one" : "")
                + (llm.GpuMemoryBytes is { } need ? $"; needs {Gigabytes(need)} of the graphics card" : "") + "\n");
        s.Append(ModelLine(models)).Append(". It runs with llama.cpp on this PC.\n");
        s.Append($"Graphics card: {(models.Gpu.Name is { } gpu ? gpu + (models.Gpu.MemoryBytes is { } card ? $", {Gigabytes(card)}" : "") + (models.Gpu.DriverVersion is { } driver ? $", driver {driver}" : "") : "none found")}"
            + (models.Gpu.Status switch
            {
                GpuStatus.Compatible => "",
                GpuStatus.BelowFloor => "; below what Clipper asks for, so it works with a warning",
                GpuStatus.DriverTooOld => "; its driver is too old",
                GpuStatus.Unsupported => "; Clipper's engine cannot run on it",
                _ => "",
            }) + (models.SystemMemoryBytes is { } memory ? $". System memory: {Gigabytes(memory)}" : "") + ".\n");
        s.Append($"The models are in {models.Storage.Folder}.\n\n");
        // What goes out, whole: told of one part alone, the model says that it is all.
        s.Append("What uses the internet, and nothing else does: downloading its engine and models the first time, or another language model; the YouTube and Twitch links they add; checking on GitHub whether there is a new version; "
            + "and this assistant's searches, with their permission, which carry only words of what they write here, never anything of their projects. Everything else works without a connection. Videos, audio, clips, transcriptions "
            + "and voices never leave this PC, no report is sent, and no artificial intelligence of a company is used.\n\n");
        void Parts(string title, IEnumerable<ClipperPart> of)
        {
            s.Append(title).Append(" (name, version: what Clipper uses it for; license):\n");
            foreach (var part in of)
                s.Append($"- {part.Name}{(part.Version is { } v ? " " + v : "")}: {part.Does}; {part.License}"
                    + (part.Package is { } id && models.Packages.FirstOrDefault(p => p.Id == id) is { } package && package.State != PackageState.Ready ? $"; {StateWords(package.State)}" : "") + "\n");
        }
        Parts("What it is made of, inside the installation", parts.Where(p => p.Included));
        s.Append('\n');
        Parts("What it downloads to this PC the first time, and runs here", parts.Where(p => !p.Included));
        return s.ToString().TrimEnd();
    }

    /// <summary>The same in one line, for a model with a smaller context: what does the work, and where Clipper is.</summary>
    static string ClipperInShort()
    {
        return $"Clipper itself: version {Infrastructure.Licenses.Licenses.Version}, free and open source ({Repository}; problems and ideas: {Repository}/issues). What it runs on this PC: "
            + string.Join("; ", Infrastructure.Licenses.Licenses.Parts.Where(p => p is { Included: false, Package: not (null or "engine.packages" or "tools.deno") } || p.Name is "faster-whisper" or "PyTorch and torchaudio")
                .Select(p => p.Name + (p.Version is { } v ? " " + v : "") + ", " + p.Does));
    }

    static string StateWords(PackageState state) => state switch
    {
        PackageState.Ready => "installed",
        PackageState.Missing => "not downloaded",
        PackageState.Failed => "its download failed",
        PackageState.Paused => "its download is paused",
        _ => "being downloaded",
    };

    static string Gigabytes(long bytes) => (bytes / 1073741824.0).ToString("0.#", CultureInfo.InvariantCulture) + " GB";

    /// <summary>This installation's own code; null for a build without it.</summary>
    readonly Lazy<SourceBook?> _source = new(SourceBook.Open);

    /// <summary>259 A: the files of this version an answer comes from, each opening on GitHub at its lines, in the commit that has them so.</summary>
    AssistantCodeDto? CodeBehind(LookWork work, string answer)
    {
        if (work.Code.Count == 0 || _source.Value is not { } book) return null;
        var files = book.Behind(answer, work.Code).Select(p =>
        {
            var at = p.Path.LastIndexOf('/');
            // A document is shown by its text, so that its lines can be pointed at.
            var plain = p.Path.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ? "?plain=1" : "";
            return new AssistantCodeFileDto(p.Path[(at + 1)..], at < 0 ? "" : p.Path[..at], p.From, p.To, p.Commit.Length == 0 ? null
                : $"{Repository}/blob/{p.Commit}/{string.Join('/', p.Path.Split('/').Select(Uri.EscapeDataString))}{plain}#L{p.From.ToString(CultureInfo.InvariantCulture)}-L{p.To.ToString(CultureInfo.InvariantCulture)}");
        }).ToList();
        return files.Count == 0 ? null : new AssistantCodeDto(ClipperVersion, files);
    }

    static readonly string NoSource = $"This copy of Clipper does not carry its code. It is at {Repository}: say so, without telling how it works inside.";
}
