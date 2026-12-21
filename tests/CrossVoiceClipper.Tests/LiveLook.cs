using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>Live measurement for M7.3's trial (D268), never part of the normal run: files made from my episodes' audio (encoded again, cut, a compilation) transcribed by
/// Clipper's own preparation, to compare what is said in them with the originals (research/m73-lookups).</summary>
static partial class LiveLook
{
    /// <summary>The repository, wherever this build is.</summary>
    static string Root()
    {
        var at = new DirectoryInfo(AppContext.BaseDirectory);
        while (at is not null && !File.Exists(Path.Combine(at.FullName, "CrossVoiceClipper.slnx"))) at = at.Parent;
        return at?.FullName ?? throw new InvalidOperationException("the repository is not above " + AppContext.BaseDirectory);
    }

    /// <summary>«--live-transcribe store work out.json file…»: the files through Clipper's own preparation, on a project of their own, and their phrases written out, to
    /// compare their texts with others'.</summary>
    public static async Task<int> TranscribeAsync(string store, string work, string output, IReadOnlyList<string> files)
    {
        var watch = Stopwatch.StartNew();
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = Path.Combine(work, "data"),
            Models = new ModelsOptions
            {
                StoreFolder = store, ResumeOnStart = false,
                InferenceScript = Path.Combine(Root(), "src", "inference", "clipper_inference.py"),
            },
        });
        try
        {
            engine.CompleteFirstStart(new FirstStartRequest(Languages.English, Path.Combine(work, "Library")));
            var models = engine.GetModels(refreshGpu: true);
            Console.WriteLine($"models ready {models.Ready}, card {models.Gpu.Name}; not ready: " + string.Join(", ", models.Packages.Where(p => p.State != PackageState.Ready).Select(p => $"{p.Id} {p.State} {p.ErrorCode}"))
                + "; models: " + string.Join(", ", models.Llms.Select(l => $"{l.Id} {l.State} {(l.Active ? "active" : "")}")));
            if (models.Packages.Any(p => p.State != PackageState.Ready)) return 2;
            var project = engine.CreateProject("Made repeats", "game-communication");
            engine.OpenProject(project.Id);
            engine.AddSources(project.Id, new SourceAddRequest(SourceKind.File, files, null));
            var deadline = DateTime.UtcNow.AddMinutes(30);
            ProjectSourcesDto sources;
            while (true)
            {
                sources = engine.GetSources(project.Id);
                var items = sources.Sources.SelectMany(s => s.Items).ToList();
                if (items.Count == files.Count && items.All(i => i.Preparation is PreparationState.Prepared or PreparationState.Failed)) break;
                if (DateTime.UtcNow > deadline) throw new TimeoutException("preparation did not finish");
                await Task.Delay(1000);
            }
            var folder = engine.GetProject(project.Id).FolderPath;
            var data = ProjectStore.ReadVoices(folder);
            var out_ = sources.Sources.SelectMany(s => s.Items).Select(i => new
            {
                i.Name, i.DurationMs, i.Preparation,
                Phrases = data.Phrases.Where(p => p.ItemId == i.Id).OrderBy(p => p.StartMs).Select(p => new { p.StartMs, p.EndMs, p.Text }).ToList(),
            }).ToList();
            File.WriteAllText(output, JsonSerializer.Serialize(out_, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"{watch.Elapsed:mm\\:ss} prepared: " + string.Join(", ", out_.Select(o => $"{o.Name} {o.Preparation} {o.Phrases.Count} phrases")));
            return 0;
        }
        finally { await engine.ShutdownAsync(); }
    }
}

