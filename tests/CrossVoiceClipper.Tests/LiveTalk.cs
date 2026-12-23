using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Guide;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>Live measurement, never part of the normal run (M7.1, D262): the assistant's conversation with a language model, by the same two requests, search and checks as
/// in Clipper, over the conversations in research/m71-conversation and the made-up project of its README. It writes every answer to be read, and counts by itself only what needs no reading.</summary>
static class LiveTalk
{
    static readonly (string Name, int Published, int Doubtful, int Samples, string By)[] People =
    [
        ("Mando", 128, 52, 14, "laugh=1 sorry=2 scream=3 effort=4 respect=5 thanks=6 no=7 help=7 friendl=6 retreat=8 hold=9 hello=8 yes=10 insult=9 follow=14 battle=15 intimidate=14"),
        ("Cara Dune", 61, 22, 7, "yes=6 no=5 help=3 insult=4 intimidate=8 thanks=2 friendl=3 retreat=4 hold=5 hello=3 follow=7 battle=9 effort=2"),
        ("Grogu", 25, 13, 2, "laugh=11 effort=14"),
        ("Greef Karga", 0, 0, 0, ""),
    ];

    /// <summary>The project of the README in the Engine's own records, so what the model is told is worded by Clipper's own code.</summary>
    public static ClipperEngine.AssistantFacts Facts(string kind, string language, string question)
    {
        var now = new DateTimeOffset(2026, 12, 21, 18, 0, 0, TimeSpan.Zero);
        var scene = LiveAssistant.Scene(kind, language) with { Clip = null };
        const long gb = 1L << 30;
        var project = new Guid("11111111-1111-1111-1111-111111111111");
        ProjectDto Project(string name, double size, int clips, int doubtful) => new(name == "Mandalorian" ? project : Guid.NewGuid(), name, name, "", now, now, (long)(size * gb), null, ClipCount: clips, PendingCount: doubtful);
        var models = new ModelsDto(new GpuDto("NVIDIA GeForce RTX 4080", 16 * gb, "580.88", "8.9", GpuStatus.Compatible), new ModelStorageDto("", 0, null, null, 0, 0), new ProvisioningDto(false, false, 0, 0, null, null, new Dictionary<string, string>()), [],
            [new LlmDto("qwen4-35b-a3b-ud-iq2_m", "Qwen4-35B-A3B", "UD-IQ2_M", LlmSource.Recommended, 11 * gb, 14 * gb, PackageState.Ready, 0, true, null)], new LlmRuntimeDto(LlmRuntimeState.Loaded, "qwen4-35b-a3b-ud-iq2_m", (long)(14.1 * gb), null), true);
        IReadOnlyList<ProjectDto> seen = [Project("Futurama", 12.4, 6842, 1204), Project("Mandalorian", 1.6, 310, 87), Project("Escape from Tarkov", 0.9, 512, 40), Project("Thomas Sowell", 0.3, 96, 0)];
        var defaults = new ProcessingSettingsDto(true, 0.35, 0.10, 10);
        IReadOnlyList<TemplateSummaryDto> templates = [.. scene.Templates.Select(t => new TemplateSummaryDto(t, t, true, 18, null, 1))];
        var projects = seen.Select(p => (p.Id, p.Name)).ToList();
        if (kind == "global")
            return new ClipperEngine.AssistantFacts { Question = question, Defaults = defaults, Templates = templates, Projects = projects, Models = models.Llms, ModelsNow = models, Now = now, Seen = seen, Page = AssistantPages.Projects, Scene = scene };
        var categories = scene.Categories.Select(c => new CategoryDto(c, c, null, c is "laugh" or "cry" or "scream" or "effort" ? "sound" : "speech", [], new Dictionary<string, CategoryTextDto>())).ToList();
        var voices = People.Select((p, i) => new VoiceRecord(Guid.NewGuid(), p.Name, i, now, null, null)).ToList();
        var clips = new List<ClipGroup>();
        foreach (var (person, voice) in People.Zip(voices))
            foreach (var pair in person.By.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(b => b.Split('=')))
                clips.Add(new ClipGroup(voice.Id, pair[0], ClipState.Published, ClipKind.Speech, [], "m", null, false, false, int.Parse(pair[1])));
        void Doubtful(int who, string reason, int count) => clips.Add(new ClipGroup(voices[who].Id, null, ClipState.Pending, ClipKind.Speech, [reason], "m", null, false, false, count));
        Doubtful(0, ClipReasons.Category, 30); Doubtful(0, ClipReasons.Voice, 17); Doubtful(0, ClipReasons.SoundWho, 5);
        Doubtful(1, ClipReasons.Category, 11); Doubtful(1, ClipReasons.Voice, 11); Doubtful(2, ClipReasons.SoundWho, 13);
        clips.Add(new ClipGroup(voices[0].Id, "yes", ClipState.Rejected, ClipKind.Speech, [], "m", null, true, false, 9));
        var (season, link, trailer) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        SourceRecord Source(Guid id, SourceKind of, string name, int at) => new(id, of, name, "", now, at, null, null, null);
        SourceItemRecord Item(Guid source, string name, int at, double minutes, SourceItemState state = SourceItemState.Ready, string? error = null) =>
            new(Guid.NewGuid(), source, name, null, at, now, false, DurationMs: minutes > 0 ? (long)(minutes * 60_000) : null, State: state, ErrorCode: error);
        var items = Enumerable.Range(1, 8).Select(i => Item(season, $"S01E0{i}.mkv", i, 40)).ToList();
        items.Add(Item(link, "Entrevista Pedro Pascal", 1, 0, SourceItemState.Failed, ErrorCodes.LinkDownloadFailed));
        items.Add(Item(trailer, "Tráiler.mp4", 1, 2));
        ExtractionItemDto Extracted(SourceItemRecord i, ExtractionStage stage, string? error = null) => new(i.Id, i.SourceId, i.Name, "", stage, null, 0, 0, error, false);
        var extraction = new ExtractionDto(project, ExtractionRun.Paused, false, null, 9, 6, 214, 87, 840,
            [.. People.Zip(voices).Select(x => new ExtractionVoiceDto(x.Second.Id, x.First.Name, x.First.Samples, null, x.First.Samples >= 3, x.First.Published))], 18, true,
            [.. items.Take(5).Select(i => Extracted(i, ExtractionStage.Done)), Extracted(items[9], ExtractionStage.Done), Extracted(items[5], ExtractionStage.Queued), Extracted(items[7], ExtractionStage.Queued),
                Extracted(items[6], ExtractionStage.Failed, ErrorCodes.SourceNoAudio)], WorkPaused: true, Files: 10);
        var facts = new ClipperEngine.AssistantFacts
        {
            Question = question, ProjectId = project, ProjectName = "Mandalorian", TemplateId = "Game communication", Extraction = extraction, Defaults = defaults, Clips = clips, Due = 31, Voices = voices,
            Settings = new ProjectCategoriesDto(project, new ProjectTemplateDto("Game communication", "Game communication", false, 18, 18), [.. categories.Select(c => new ProjectCategoryDto(c, true))], null, true, null, false, null, true),
            Sources = new ProjectSources([Source(season, SourceKind.Folder, "Temporada 1", 0), Source(link, SourceKind.Link, "Entrevista Pedro Pascal", 1), Source(trailer, SourceKind.File, "Tráiler", 2)], items),
            Categories = categories, Templates = templates, Projects = projects, Models = models.Llms, ModelsNow = models, Now = now, Seen = seen, Page = AssistantPages.Library,
            History = [new ExportHistoryRecord(1, "k", "wav", "WAV 48 kHz", ExportTarget.AudioFolder, null, "", 198, 0, now.AddDays(-1))], Scene = scene,
        };
        // The first request is told of the same project, in words and without its figures.
        facts.Scene = scene with { Summary = [.. ClipperEngine.ProjectLines(facts), .. scene.Summary.TakeLast(3)] };
        return facts;
    }

    sealed record Conversation(string Id, string Group, string Lang, string Scene, IReadOnlyList<string> Turns, IReadOnlyList<(string Page, string Heading)> Sections, string Right, string Wrong);

    /// <summary>«--live-talk server card model conversations.json evidence [context=N] [fit=MiB] [memory=MiB] [extra=a,b] [screen=other] [acts=no] [only=id,id] [part=i/n] [prompts]
    /// [replay=an earlier evidence folder]». A replay loads no model: what it wrote in that run goes through the guide, the facts and the checks of now.</summary>
    public static async Task<int> RunAsync(string serverExe, string card, string model, string file, string evidence, IReadOnlyList<string> options)
    {
        Directory.CreateDirectory(evidence);
        string? Text(string name) => options.FirstOrDefault(o => o.StartsWith(name, StringComparison.Ordinal))?[name.Length..];
        var context = int.Parse(Text("context=") ?? "8192");
        long? fit = Text("fit=") is { } mib ? long.Parse(mib) * 1024 * 1024 : null;
        var only = Text("only=")?.Split(',').ToHashSet();
        var other = Text("screen=") == "other";
        var acts = Text("acts=") != "no";
        if (Text("temp=") is { } heat) LlmAssistant.TalkTemperature = double.Parse(heat, System.Globalization.CultureInfo.InvariantCulture);
        // Part i of n of the conversations, to run some at a time.
        var (part, parts) = Text("part=")?.Split('/') is { Length: 2 } p ? (int.Parse(p[0]), int.Parse(p[1])) : (1, 1);
        var conversations = JsonNode.Parse(File.ReadAllText(file))!["conversations"]!.AsArray().Select(c => new Conversation((string)c!["id"]!, (string)c["group"]!, (string)c["lang"]!, (string)c["scene"]!,
            [.. c["turns"]!.AsArray().Select(t => (string)t!)], [.. (c["sections"]?.AsArray() ?? []).Select(s => ((string)s!["page"]!, (string)s["heading"]!))], (string?)c["right"] ?? "", (string?)c["wrong"] ?? ""))
            .Where(c => only is null || only.Contains(c.Id)).Where((_, i) => i % parts == part - 1).ToList();
        var launcher = new LlamaServerLauncher(() => new ChosenCard(card, 0), () => Text("memory=") is { } mib ? int.Parse(mib) : LlmExtraMemory.DefaultMib) { ExtraArguments = Text("extra=")?.Split(',') ?? [] };
        var replay = Text("replay=") is { } before ? JsonNode.Parse(File.ReadAllText(Path.Combine(before, "answers.json")))!.AsArray().ToDictionary(c => (string)c!["id"]!, c => c!["turns"]!.AsArray()) : null;
        await using var server = replay is null ? await launcher.StartAsync(serverExe, model, context, fit, Path.Combine(evidence, "llama-server.log"), CancellationToken.None) : null;
        var assistant = new LlmAssistant(_ => Task.FromResult((server!.BaseAddress, server.ApiKey)), null, () => context);
        var rows = new JsonArray();
        var read = new StringBuilder($"# {Path.GetFileName(model)}, context {context}\n");
        foreach (var c in conversations)
        {
            var earlier = new List<AssistantExchange>();
            var screen = other ? c.Lang == "es" ? "en" : "es" : c.Lang;
            var turns = new JsonArray();
            read.Append($"\n## {c.Id} · {c.Group} · {c.Lang} · {c.Scene}\n\nRight: {c.Right}\n\nWrong: {c.Wrong}\n");
            foreach (var question in c.Turns)
            {
                var row = new JsonObject { ["question"] = question };
                var said = replay?[c.Id][turns.Count];
                var facts = Facts(c.Scene, c.Lang, question);
                var watch = Stopwatch.StartNew();
                read.Append($"\n**{question}**\n");
                try
                {
                    var decided = said is not null ? new AssistantAnswer((string)said["decided"]!) : await assistant.AskAsync(facts.Scene with { Earlier = [.. earlier.TakeLast(3)] }, question, false, CancellationToken.None);
                    var first = watch.ElapsedMilliseconds;
                    var reply = AssistantLanguage.Read(decided.Content, c.Lang) ?? throw new InvalidOperationException("unreadable: " + decided.Content);
                    row["decided"] = decided.Content.TrimEnd();
                    row["ms_first"] = first;
                    (row["read_first"], row["cached_first"]) = (decided.PromptTokens, decided.CachedTokens);
                    if (reply.Kind == AssistantReplyKind.Do)
                    {
                        row["kind"] = "Do";
                        read.Append($"\n→ CARD: {string.Join("; ", reply.Commands.Select(AssistantLanguage.Write))}\n");
                        earlier.Add(new(question, $"(Clipper showed a card: {string.Join("; ", reply.Commands.Select(x => AssistantLanguage.Write(x) + " (proposed, not confirmed yet)"))})"));
                        turns.Add(row);
                        continue;
                    }
                    var asked = AssistantLanguage.AskedIn(decided.Content);
                    var pick = said is not null ? new AssistantAnswer("") : await assistant.PickAsync(AssistantChat.PickPrompt(GuideBook.Current.Contents(c.Lang), question, earlier.LastOrDefault()?.Question, asked), CancellationToken.None);
                    var guide = GuideBook.Current.In(c.Lang).Select(g => g.Path).ToList();
                    var picked = said is not null ? [.. said["picked"]!.AsArray().Select(p => guide.IndexOf((string)p!))] : AssistantChat.Picked(pick.Content);
                    row["ms_pick"] = watch.ElapsedMilliseconds - first;
                    (row["read_pick"], row["cached_pick"]) = (pick.PromptTokens, pick.CachedTokens);
                    row["picked"] = new JsonArray([.. picked.Where(p => p < GuideBook.Current.In(c.Lang).Count).Select(p => (JsonNode)GuideBook.Current.In(c.Lang)[p].Path)]);
                    if (options.Contains("sections"))
                    {
                        // Only which sections it would read, which is quick to try.
                        row["given"] = new JsonArray([.. ClipperEngine.Near(question, earlier.LastOrDefault()?.Question, asked, picked, c.Lang, 10).Select(s => (JsonNode)s.Path)]);
                        row["used"] = row["picked"]!.DeepClone();
                        earlier.Add(new(question, "…"));
                        turns.Add(row);
                        continue;
                    }
                    var talking = ClipperEngine.ReadyToTalk(facts, reply, asked, picked, c.Lang, screen, [.. earlier.TakeLast(8)], acts, context);
                    if (options.Contains("prompts")) File.WriteAllText(Path.Combine(evidence, $"prompt-{c.Id}-{turns.Count + 1}.txt"), string.Join("\n=====\n", talking.Prompt.Messages.Select(m => m.Role + "\n" + m.Content)));
                    long? shown = null;
                    var answer = said is not null ? new AssistantAnswer((string)said["raw"]!, Whole: (bool)said["whole"]!) : await assistant.TalkAsync(talking.Prompt, text => { if (talking.Writer.Add(text) && talking.Writer.Shown > 0) shown ??= watch.ElapsedMilliseconds; }, CancellationToken.None);
                    if (said is not null) talking.Writer.Add(answer.Content);
                    talking.Writer.Finish(answer.Whole);
                    var plain = RichLines.Plain(talking.Writer.Lines);
                    earlier.Add(new(question, talking.Writer.Text));
                    row["kind"] = reply.Kind.ToString();
                    row["said"] = reply.Topic ?? reply.Reason;
                    (row["ms_shown"], row["ms"]) = (shown ?? watch.ElapsedMilliseconds, watch.ElapsedMilliseconds);
                    (row["read"], row["cached"], row["written"], row["whole"]) = (answer.PromptTokens, answer.CachedTokens, answer.AnswerTokens, answer.Whole);
                    row["given"] = new JsonArray([.. talking.Prompt.Guide.Select(g => (JsonNode)g.Path)]);
                    row["used"] = new JsonArray([.. talking.Used.Select(s => (JsonNode)s.Path)]);
                    row["text"] = plain;
                    row["shown"] = talking.Writer.Shown;
                    row["left"] = new JsonArray([.. talking.Writer.Left.Select(l => (JsonNode)new JsonObject { ["why"] = l.Why, ["sentence"] = l.Sentence })]);
                    row["raw"] = answer.Content;
                    row["language"] = AssistantTongue.Of(plain);
                    read.Append($"\n{plain}\n\n_{reply.Kind} {reply.Topic ?? reply.Reason}; uses {string.Join(" | ", talking.Used.Select(s => s.Path))}_\n");
                    foreach (var (sentence, why) in talking.Writer.Left) read.Append($"\n- LEFT OUT ({why}): {sentence}\n");
                }
                catch (Exception ex)
                {
                    row["error"] = ex.Message;
                    read.Append($"\nERROR: {ex.Message}\n");
                }
                turns.Add(row);
            }
            rows.Add(new JsonObject { ["id"] = c.Id, ["group"] = c.Group, ["lang"] = c.Lang, ["scene"] = c.Scene, ["sections"] = new JsonArray([.. c.Sections.Select(s => (JsonNode)$"{s.Page}#{s.Heading}")]), ["turns"] = turns });
        }
        var json = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        File.WriteAllText(Path.Combine(evidence, "answers.json"), rows.ToJsonString(json));
        File.WriteAllText(Path.Combine(evidence, "answers.md"), read.ToString());
        var summary = Count(conversations, rows);
        if (server is not null)
        {
            using var process = Process.GetProcessById(server.ProcessId);
            (summary["memory_private_mib"], summary["memory_peak_mib"]) = (process.PrivateMemorySize64 / 1048576, process.PeakWorkingSet64 / 1048576);
        }
        File.WriteAllText(Path.Combine(evidence, "summary.json"), summary.ToJsonString(json));
        Console.WriteLine(summary.ToJsonString(json));
        return 0;
    }

    /// <summary>What needs no reading: the language, the sections given and linked, what was left out, and the times.</summary>
    static JsonObject Count(IReadOnlyList<Conversation> conversations, JsonArray rows)
    {
        var all = conversations.Zip(rows, (c, r) => (Conversation: c, Turns: r!["turns"]!.AsArray().Select(t => t!.AsObject()).ToList())).ToList();
        var turns = all.SelectMany(x => x.Turns.Select(t => (x.Conversation, Row: t))).ToList();
        var said = turns.Where(t => t.Row.ContainsKey("text")).ToList();
        bool Has(Conversation c, JsonObject row, string field) => c.Sections.Any(s => row[field]!.AsArray().Any(p =>
        {
            var section = GuideBook.Current.In(c.Lang).First(g => g.Path == (string)p!);
            return Pages(c.Lang)[section.Page] == s.Page && section.Heading == s.Heading;
        }));
        var about = all.Where(x => x.Conversation.Sections.Count > 0 && x.Turns[^1].ContainsKey("given")).ToList();
        long Middle(IEnumerable<long> of) => of.Order().ToList() is { Count: > 0 } list ? list[list.Count / 2] : 0;
        var answers = new JsonObject
        {
            ["conversations"] = all.Count, ["answers"] = turns.Count, ["cards"] = turns.Count(t => (string?)t.Row["kind"] == "Do"), ["errors"] = turns.Count(t => t.Row.ContainsKey("error")),
            ["other_language"] = string.Join(", ", said.Where(t => (string?)t.Row["language"] is { } l && l != t.Conversation.Lang).Select(t => t.Conversation.Id)),
            ["nothing_shown"] = string.Join(", ", said.Where(t => (int)t.Row["shown"]! == 0).Select(t => t.Conversation.Id)),
            ["sentences_shown"] = said.Sum(t => (int)t.Row["shown"]!), ["sentences_left"] = said.Sum(t => t.Row["left"]!.AsArray().Count),
            ["left_by_reason"] = new JsonObject(said.SelectMany(t => t.Row["left"]!.AsArray()).GroupBy(l => (string)l!["why"]!).Select(g => KeyValuePair.Create(g.Key, (JsonNode?)g.Count()))),
        };
        foreach (var group in all.GroupBy(x => x.Conversation.Group))
        {
            var with = about.Where(x => x.Conversation.Group == group.Key).ToList();
            answers["sections_" + group.Key] = $"given {with.Count(x => Has(x.Conversation, x.Turns[^1], "given"))}, linked {with.Count(x => Has(x.Conversation, x.Turns[^1], "used"))} of {with.Count}; missed: "
                + string.Join(", ", with.Where(x => !Has(x.Conversation, x.Turns[^1], "given")).Select(x => x.Conversation.Id)) + "; not linked: " + string.Join(", ", with.Where(x => !Has(x.Conversation, x.Turns[^1], "used")).Select(x => x.Conversation.Id));
        }
        foreach (var field in new[] { "ms_first", "ms_pick", "ms_shown", "ms", "read_first", "cached_first", "read_pick", "cached_pick", "read", "cached", "written" })
            answers[field] = $"median {Middle(said.Select(t => Convert.ToInt64(t.Row[field]!.ToString())))}, most {(said.Count == 0 ? 0 : said.Max(t => Convert.ToInt64(t.Row[field]!.ToString())))}";
        return answers;
    }

    static readonly Dictionary<string, Dictionary<string, string>> Files = [];

    /// <summary>The file of each page by its title, from the wiki's own list.</summary>
    internal static Dictionary<string, string> Pages(string language)
    {
        if (Files.TryGetValue(language, out var known)) return known;
        using var stream = typeof(GuideBook).Assembly.GetManifestResourceStream("CrossVoiceClipper.Engine.guide._Sidebar.md")!;
        var listed = new StreamReader(stream).ReadToEnd().Split('\n').Where(l => l.StartsWith("- [", StringComparison.Ordinal)).Select(l => l.Trim()[3..^1].Split("](")).ToList();
        var half = listed.Count / 2;
        // I4: another language reads the English guide, as GuideBook gives it.
        return Files[language] = (language != "es" ? listed[..half] : listed[half..]).ToDictionary(p => p[0], p => p[1]);
    }

    /// <summary>«--guide-search conversations.json [answers.json]»: the search alone, without a model: whether a section that answers is among the first found.</summary>
    public static int Search(string file, string? answers)
    {
        // What a model understood of each one in an earlier run, for the search after the first request.
        var asked = answers is null ? null : JsonNode.Parse(File.ReadAllText(answers))!.AsArray().ToDictionary(c => (string)c!["id"]!, c => AssistantLanguage.AskedIn((string)c!["turns"]!.AsArray()[^1]!["decided"]!));
        var all = JsonNode.Parse(File.ReadAllText(file))!["conversations"]!.AsArray().Where(c => (c!["sections"]?.AsArray().Count ?? 0) > 0).ToList();
        foreach (var language in new[] { "es", "en" })
        {
            var hits = new SortedDictionary<int, int> { [1] = 0, [3] = 0, [5] = 0, [8] = 0, [10] = 0 };
            var missed = new List<string>();
            var mine = all.Where(c => (string)c!["lang"]! == language).ToList();
            foreach (var c in mine)
            {
                var turns = c!["turns"]!.AsArray().Select(t => (string)t!).ToList();
                var found = GuideBook.Current.Search(turns[^1], language, 40, turns.Count > 1 ? turns[^2] : null, asked?.GetValueOrDefault((string)c["id"]!));
                var at = found.ToList().FindIndex(s => c["sections"]!.AsArray().Any(w => (string)w!["page"]! == Pages(language)[s.Page] && (string)w["heading"]! is var h && (h == "*" || h == s.Heading)));
                foreach (var most in hits.Keys.ToList()) if (at >= 0 && at < most) hits[most]++;
                if (at < 0 || at >= 5) missed.Add($"   {(string)c["id"]!} «{turns[^1]}» comes {at + 1}; found: {string.Join(" | ", found.Take(4).Select(s => s.Path))}");
            }
            Console.WriteLine($"{language}: {mine.Count} questions; the section among the first {string.Join(", ", hits.Select(h => $"{h.Key}: {h.Value}"))}");
            foreach (var m in missed) Console.WriteLine(m);
        }
        return 0;
    }
}
