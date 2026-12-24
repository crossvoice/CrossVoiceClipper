using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>Live measurement for M7.3's trial (D268), never part of the normal run: files made from my episodes' audio (encoded again, cut, a compilation) transcribed by
/// Clipper's own preparation, to compare what is said in them with the originals (research/m73-lookups).</summary>
static partial class LiveLook
{
    /// <summary>The repository, wherever this build is.</summary>
    internal static string Root()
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


static partial class LiveLook
{
    /// <summary>«--live-look data store questions.json evidence [only=id,id]» (M7.3, D276): each question through the whole Engine on a test copy, with the real model: the first
    /// request, the model looking for itself, its check, and Clipper's check of each sentence, as a person would see the answer. It writes what was shown, the answer before each
    /// check, what it looked at and the times. D293: a question's «images» (PNG files of «images=folder», in order) go with its first turn, and «big» (a number) sends
    /// that many captures as large as the panel takes in place of files.</summary>
    public static async Task<int> RunAsync(string data, string store, string file, string evidence, IReadOnlyList<string> options)
    {
        Directory.CreateDirectory(evidence);
        var only = options.FirstOrDefault(o => o.StartsWith("only=", StringComparison.Ordinal))?[5..].Split(',').ToHashSet();
        var folder = options.FirstOrDefault(o => o.StartsWith("images=", StringComparison.Ordinal))?[7..] ?? "";
        // As large as a client sends one: noise does not compress, so each is some 10 MB, larger than any real screen.
        static byte[] Large(int seed)
        {
            var (random, rgba) = (new Random(seed), new byte[1900 * 1500 * 4]);
            random.NextBytes(rgba);
            for (var i = 3; i < rgba.Length; i += 4) rgba[i] = 255;
            return Engine.Infrastructure.Media.CoverPng.Write(rgba, 1900, 1500, System.IO.Compression.CompressionLevel.Fastest);
        }
        var questions = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file))!["questions"]!.AsArray().Where(q => only is null || only.Contains((string)q!["id"]!)).ToList();
        var json = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        return await LiveAssistant.OnCopyAsync(data, store, async engine =>
        {
            // An empty data folder, for questions about no project.
            if (!Directory.Exists(Path.Combine(data, "..", "Library")) && !questions.Any(q => q!["project"] is not null))
                engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, Path.GetFullPath(Path.Combine(data, "..", "Library"))));
            var info = engine.GetAssistant();
            Console.WriteLine($"model {info.Model}, blocked {info.Blocked ?? "no"}, images {info.Images}");
            // «dry»: everything but the model, to know that a run would go.
            if (options.Contains("dry"))
            {
                File.WriteAllText(Path.Combine(evidence, "asked.json"), new System.Text.Json.Nodes.JsonObject
                {
                    ["system"] = AssistantImages.Instructions(true), ["tools"] = AssistantImages.Tools(), ["user"] = AssistantImages.Asking("¿Qué es?", ["data:1", "data:2"], Languages.Spanish),
                }.ToJsonString(json));
                var large = Large(1);
                var kept = await engine.AddAssistantImageAsync(Guid.NewGuid(), new MemoryStream(large));
                Console.WriteLine($"a large one: {large.Length / 1e6:0.0} MB, taken at {kept.Width} × {kept.Height}");
                return info.Blocked is null && info.Images?.State == AssistantImageStates.Ready ? 0 : 2;
            }
            var projects = engine.ListProjects().ToDictionary(p => p.Name, p => p.Id);
            // The panel is open while I ask, so the model stays loaded between questions, as in Clipper.
            engine.OpenAssistant("live-look");
            var rows = new System.Text.Json.Nodes.JsonArray();
            var md = new System.Text.StringBuilder("# M7.3 through the Engine, with the model\n");
            foreach (var q in questions)
            {
                var (id, lang, project) = ((string)q!["id"]!, (string)q["lang"]!, (string?)q["project"]);
                var conversation = Guid.NewGuid();
                var turns = new System.Text.Json.Nodes.JsonArray();
                md.Append($"\n## {id} · {q["group"]} · {lang} · {project}\n");
                var pngs = (int?)q["big"] is { } big ? Enumerable.Range(0, big).Select(Large).ToList()
                    : (q["images"]?.AsArray() ?? []).Select(f => File.ReadAllBytes(Path.Combine(folder, (string)f!))).ToList();
                foreach (var text in q["turns"]!.AsArray().Select(t => (string)t!))
                {
                    var images = new List<Guid>();
                    foreach (var png in turns.Count == 0 ? pngs : []) images.Add((await engine.AddAssistantImageAsync(conversation, new MemoryStream(png))).Id);
                    var watch = Stopwatch.StartNew();
                    long? first = null;
                    engine.AskAssistant(conversation, new AssistantAskRequest(text, project is null ? null : projects[project], AssistantPages.Library, Images: images.Count == 0 ? null : images));
                    AssistantTurnDto turn;
                    var limits = 0;
                    while (true)
                    {
                        turn = engine.GetAssistantConversation(conversation).Turns[^1];
                        if (first is null && turn.Blocks.Any(b => b.Lines is { Count: > 0 })) first = watch.ElapsedMilliseconds;
                        // At the limit it asks (255 A): «Responde con lo visto» is pressed, and the row says so.
                        if (turn.State == AssistantTurnState.Done && limits == 0 && turn.Blocks.Select(b => b.Looks).LastOrDefault(l => l is not null) is { More: true, Id: { } waiting })
                        {
                            limits++;
                            engine.MoreLooks(conversation, waiting, false);
                            continue;
                        }
                        if (turn.State is AssistantTurnState.Done or AssistantTurnState.Failed or AssistantTurnState.Cancelled && turn.Blocks.All(b => b.Card is null || b.Card.Steps.Count > 0)) break;
                        if (watch.Elapsed > TimeSpan.FromMinutes(15)) break;
                        await Task.Delay(50);
                    }
                    var said = string.Join("\n", turn.Blocks.Where(b => b.Lines is not null).Select(b => RichLines.Plain(b.Lines!)));
                    var looks = turn.Blocks.LastOrDefault(b => b.Looks is not null)?.Looks?.Looks ?? [];
                    var (draft, shown, calls) = engine.LookTexts(conversation);
                    string Words(AssistantTextDto? t) => t is null ? "" : t.Key + (t.Count is { } n ? $"({n})" : "") + (t.Values is { Count: > 0 } v ? " " + string.Join(" ", v.Select(x => x.Value.Text)) : "");
                    var row = new System.Text.Json.Nodes.JsonObject
                    {
                        ["question"] = text, ["images"] = images.Count, ["image_bytes"] = images.Count == 0 ? 0 : pngs.Sum(p => (long)p.Length), ["state"] = turn.State.ToString(), ["asked_at_limit"] = limits > 0, ["error"] = turn.ErrorReason, ["ms"] = watch.ElapsedMilliseconds, ["ms_first"] = first,
                        ["said"] = said, ["draft"] = draft, ["checked"] = shown,
                        ["calls"] = new System.Text.Json.Nodes.JsonArray([.. calls.Select(c => (System.Text.Json.Nodes.JsonNode)c)]),
                        ["looks"] = new System.Text.Json.Nodes.JsonArray([.. looks.Select(l => (System.Text.Json.Nodes.JsonNode)$"{l.Kind} [{string.Join(",", l.Tables)}] {l.Words} → {l.State} {l.Found}")]),
                        ["notes"] = new System.Text.Json.Nodes.JsonArray([.. turn.Blocks.Where(b => b.Note is not null || b.Text is not null).Select(b => (System.Text.Json.Nodes.JsonNode)Words(b.Note ?? b.Text))]),
                        ["cards"] = new System.Text.Json.Nodes.JsonArray([.. turn.Blocks.Where(b => b.Card is not null).SelectMany(b => b.Card!.Steps).Select(s => (System.Text.Json.Nodes.JsonNode)Words(s.Title))]),
                    };
                    turns.Add(row);
                    md.Append($"\n**{text}**\n\n_Looked ({looks.Count}):_ {string.Join("; ", looks.Select(l => $"{l.Kind} {string.Join(",", l.Tables)} {l.Words} → {l.Found}"))}\n\n{said}\n");
                    foreach (var note in row["notes"]!.AsArray()) md.Append($"\n- NOTE: {note}\n");
                    foreach (var card in row["cards"]!.AsArray()) md.Append($"\n- CARD: {card}\n");
                    md.Append($"\n_{turn.State}, first word {first} ms, {watch.ElapsedMilliseconds} ms_\n");
                }
                if ((string?)q["truth"] is { } truth) md.Append($"\n> TRUTH: {truth}\n");
                rows.Add(new System.Text.Json.Nodes.JsonObject { ["id"] = id, ["group"] = (string)q["group"]!, ["lang"] = lang, ["project"] = project, ["turns"] = turns });
                Console.WriteLine($"{id} {turns.Count} turns, {(long)turns[^1]!["ms"]!} ms, {(string)turns[^1]!["state"]!}");
                File.WriteAllText(Path.Combine(evidence, "answers.json"), rows.ToJsonString(json));
                File.WriteAllText(Path.Combine(evidence, "answers.md"), md.ToString());
            }
            return 0;
        });
    }
}
