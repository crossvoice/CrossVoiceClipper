using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>M7.2, what the assistant knows (Technical Architecture §36.3): the open project read once for a question, told to the model without a
/// single figure («many», «few», from most to fewest), and the tables with the figures, which only Clipper writes.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>The most names of files and sources the grammar offers; the ones the question mentions come first.</summary>
    const int AssistantNames = 200;

    /// <summary>Where a question is asked and what it can name, each name with what it stands for.</summary>
    internal sealed class AssistantFacts
    {
        public required AssistantScene Scene { get; set; }
        /// <summary>The question itself: a link is only taken from it.</summary>
        public required string Question { get; init; }
        public Guid? ProjectId { get; init; }
        public string? ProjectName { get; init; }
        public string? ClipId { get; init; }
        public string? TemplateId { get; init; }
        public ExtractionDto? Extraction { get; init; }
        public ProjectCategoriesDto? Settings { get; init; }
        public required ProcessingSettingsDto Defaults { get; init; }
        public IReadOnlyList<ClipGroup> Clips { get; init; } = [];
        public int Due { get; init; }
        public IReadOnlyList<VoiceRecord> Voices { get; init; } = [];
        public ProjectSources Sources { get; init; } = new([], []);
        public IReadOnlyList<CategoryDto> Categories { get; init; } = [];
        public required IReadOnlyList<TemplateSummaryDto> Templates { get; init; }
        public required IReadOnlyList<(Guid Id, string Name)> Projects { get; init; }
        public required IReadOnlyList<LlmDto> Models { get; init; }
        public IReadOnlyList<ExportProfileDto> Profiles { get; init; } = [];
        /// <summary>The page I am on (<see cref="AssistantPages"/>).</summary>
        public string? Page { get; init; }
        /// <summary>It is asked from the browser version.</summary>
        public bool Browser { get; init; }
        /// <summary>The template's draft that waits in the panel, in a line, or null.</summary>
        public string? Draft { get; init; }
        public IReadOnlyList<ExportHistoryRecord> History { get; init; } = [];
        /// <summary>The projects as the list of projects has them, with their sizes and clips.</summary>
        public IReadOnlyList<ProjectDto> Seen { get; init; } = [];
        public required ModelsDto ModelsNow { get; init; }
        public required DateTimeOffset Now { get; init; }
        /// <summary>M7.4 (D270): the comparison of what is said in the project's files, as Fuentes tells it; null without files.</summary>
        public RepeatsView? Repeats { get; set; }

        /// <summary>A file of the project by its id, excluded ones included.</summary>
        public SourceItemRecord? Item(Guid id) => Sources.Items.FirstOrDefault(i => i.Id == id);

        /// <summary>The active categories, which are the ones a clip can have and an export takes.</summary>
        public IReadOnlyList<CategoryDto> Active => Settings?.Categories.Where(c => c.Enabled).Select(c => c.Category).ToList() ?? [];

        /// <summary>A character's published clips by category as «Publicados por categoría» counts them (D254); null for every character.</summary>
        public int Published(Guid? voice, string? category = null)
        {
            var active = Active.Select(c => c.Id).ToHashSet();
            return Clips.Where(c => c.State == ClipState.Published && c.VoiceId is not null && (voice is null || c.VoiceId == voice)
                && c.CategoryId is { } k && active.Contains(k) && (category is null || k == category)).Sum(c => c.Count);
        }

        public int Doubtful(Guid? voice) => Clips.Where(c => c.State == ClipState.Pending && (voice is null || c.VoiceId == voice)).Sum(c => c.Count);
        public int In(ClipState state) => Clips.Where(c => c.State == state).Sum(c => c.Count);
    }

    /// <summary>The sizes and counts of the last list of projects read, so a question inside a project can say which one is the largest without
    /// measuring every folder.</summary>
    IReadOnlyList<ProjectDto> _projectsSeen = [];

    internal AssistantFacts BuildFacts(Guid? projectId, string? page, string? clipId, string question, string language, bool browser = false)
    {
        var (facts, compared) = ReadFacts(projectId, page, clipId, question, language, browser);
        if (compared is not { } c) return facts;
        // M7.4: the comparison of what is said in the files, worked out outside the Engine's lock when Fuentes has not done it yet. A failure leaves it unknown and
        // the answer goes on without it.
        RepeatsFound? found = null;
        try { found = c.Files.Count == 0 ? null : RepeatsFoundNow(facts.ProjectId!.Value, c.Files); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            SafeLog(DiagnosticLevels.Error, ErrorCodes.Unexpected, ClipperException.Arg("operation", "source repeats"), ex.ToString());
        }
        lock (_sync)
        {
            facts.Repeats = ViewRepeats(c.Folder, facts.Sources, c.Recognition, found, false);
            facts.Scene = facts.Scene with { Summary = [.. ProjectLines(facts), .. c.Common] };
        }
        return facts;
    }

    (AssistantFacts Facts, (string Folder, Recognition Recognition, List<FileVoices> Files, List<string> Common)? Compared) ReadFacts(Guid? projectId, string? page, string? clipId,
        string question, string language, bool browser)
    {
        // Outside the Engine's lock: it can ask nvidia-smi.
        var models = GetModels();
        // Without a project the list itself is what a question is about, as on the Projects page.
        if (projectId is null && ConfiguredRoot() is { } configured && Directory.Exists(configured))
            try { ListProjects(); }
            catch (ClipperException) { }
        lock (_sync)
        {
            var defaults = ReadProcessing();
            var templates = ListTemplates();
            var root = ConfiguredRoot();
            var scanned = root is not null && Directory.Exists(root) ? Scan(root).Where(p => p.Record is not null).ToList() : [];
            var projects = scanned.Select(p => (p.Id, p.Record!.Name)).ToList();
            IReadOnlyList<string> Few(IEnumerable<string> names) => AssistantLanguage.Nearest([.. names.Distinct(StringComparer.Ordinal)], question, AssistantNames);
            var model = ModelLine(models);
            var largest = _projectsSeen.Where(p => p.ProblemCode is null).OrderByDescending(p => p.SizeBytes).Select(p => Quoted(p.Name)).Take(8).ToList();
            var common = new List<string>
            {
                $"Settings for every project: noise reduction {OnOff(defaults.NoiseReduction)}; even volume {OnOff(defaults.LevelVolume)}; even tone {OnOff(defaults.EvenTone)}; room echo removal {OnOff(defaults.RemoveEcho)}; automatic composition {OnOff(defaults.Composition)}",
                model,
            };
            if (largest.Count > 1) common.Add("Projects by the disk they take, largest first: " + string.Join(", ", largest));
            if (projectId is not { } id)
            {
                var lines = _projectsSeen.Where(p => p.ProblemCode is null).Take(20)
                    .Select(p => $"Project {Quoted(p.Name)}: template {Quoted(p.Template?.Name ?? "none")}, {(p.PendingCount > 0 ? "doubtful clips waiting" : "no doubtful clips")}").ToList();
                return (new AssistantFacts
                {
                    Question = question, Defaults = defaults, Templates = templates, Projects = projects, Models = models.Llms, Page = page, Browser = browser, Draft = ToldDraft(), Seen = _projectsSeen, ModelsNow = models, Now = _time.GetUtcNow(),
                    Scene = new AssistantScene(language, null, PageName(page), [.. lines, .. common], [], [], [.. templates.Select(t => t.Name)],
                        Few(projects.Select(p => p.Name)), [], [], [.. models.Llms.Select(l => l.Name)], [], Words: SceneWords(language)),
                }, null);
            }
            var project = Readable(Find(scanned, id));
            var folder = project.Folder;
            var data = ProjectStore.ReadSources(folder);
            var extraction = GetExtraction(id);
            var settings = Categories(project);
            var groups = ProjectStore.CountClipGroups(folder);
            var voices = ProjectStore.ReadVoiceList(folder).OrderBy(v => v.Position).ToList();
            var (_, speech) = ActiveCategories(project);
            var hashes = CategoryHashes(speech);
            var active = ActiveModelOrNull();
            var due = groups.Where(g => !g.Composed && g.Kind == ClipKind.Speech && g.State == ClipState.Pending && !g.Reviewed
                && (active is not null && g.Model != active || g.CategoryId is { } k && g.CategoryHash is { } stored && hashes.TryGetValue(k, out var now) && now != stored)).Sum(g => g.Count);
            var profiles = _app.ListExportProfiles().Select(ToDto).ToList();
            var categories = settings.Categories.Select(c => c.Category).ToList();
            // M7.4: excluded files are named too, so one can be included again.
            var files = data.Sources.SelectMany(s => Shown(data, s.Id)).ToList();
            var clip = clipId is null ? null : ClipLines(folder, clipId, voices, categories);
            var facts = new AssistantFacts
            {
                Question = question, ProjectId = id, ProjectName = project.Record!.Name, ClipId = clip is null ? null : clipId, TemplateId = settings.Template is { TemplateDeleted: false } t ? t.TemplateId : null,
                Extraction = extraction, Settings = settings, Defaults = defaults, Clips = groups, Due = due, Voices = voices, Sources = data, Categories = categories,
                Templates = templates, Projects = projects, Models = models.Llms, Profiles = profiles, Page = page, Browser = browser, Draft = ToldDraft(), Seen = _projectsSeen, ModelsNow = models, Now = _time.GetUtcNow(),
                History = ProjectStore.ReadExportHistory(folder),
                Scene = new AssistantScene(language, project.Record.Name, PageName(page), [], [.. voices.Select(v => v.Name)], [.. categories.Select(c => c.Name)],
                    [.. templates.Select(x => x.Name)], Few(projects.Select(p => p.Name)), Few(data.Sources.Select(s => s.Name)), Few(files.Select(f => f.Name)),
                    [.. models.Llms.Select(l => l.Name)], [.. profiles.Select(p => p.Name)], clip, Words: SceneWords(language)),
            };
            facts.Scene = facts.Scene with { Summary = [.. ProjectLines(facts), .. common] };
            var recognition = RecognitionFor(id, folder, data);
            return (facts, (folder, recognition, Comparable(recognition), common));
        }
    }

    // ------------------------------------------------------------------ the summary the model reads

    static string OnOff(bool on) => on ? "on" : "off";
    static string Quoted(string name) => "\"" + AssistantLanguage.Shown(name) + "\"";

    /// <summary>A quantity as the model is told it: enough to say what stands out, never a figure (M8's measurement: given the figures and kept
    /// from writing them, it wrote them in other scripts or left holes).</summary>
    internal static string Amount(int count) => count switch { 0 => "no", 1 => "one", <= 5 => "a few", <= 29 => "some", <= 299 => "many", _ => "very many" };

    static string? PageName(string? page) => page switch
    {
        AssistantPages.Projects or AssistantPages.Categories or AssistantPages.Models or AssistantPages.Settings or AssistantPages.Summary or AssistantPages.Sources
            or AssistantPages.Voices or AssistantPages.Extraction or AssistantPages.Library or AssistantPages.Export => page,
        AssistantPages.ExportProfiles => "export profiles",
        AssistantPages.Issues => "problems",
        AssistantPages.Composer => "compositor",
        AssistantPages.ProjectSettings => "project settings",
        _ => null,
    };

    static string ModelLine(ModelsDto models)
    {
        var active = models.Llms.FirstOrDefault(l => l.Active);
        if (active is null) return "Language model: none";
        var where = models.Runtime.State switch
        {
            LlmRuntimeState.Loaded => models.Runtime.PartlyInSystemMemory ? "loaded, partly in system memory because it does not fit on the graphics card, so it is slower" : "loaded, whole on the graphics card",
            LlmRuntimeState.Loading => "being loaded",
            LlmRuntimeState.Failed => "it could not be loaded",
            _ => active.SlowerOnThisCard ? "not loaded; it does not fit whole on the graphics card" : "not loaded; it fits whole on the graphics card",
        };
        return $"Language model in use: {Quoted(active.Name)}, {where}";
    }

    static string ReasonWords(string reason) => reason switch
    {
        ClipReasons.Voice => "the voice is not sure",
        ClipReasons.Category => "the category is not clear",
        ClipReasons.Uncategorized => "it could not be classified",
        ClipReasons.Edges => "a word of another phrase is too close to its edge",
        ClipReasons.Transcription => "its words are not sure",
        ClipReasons.Background => "music or noise behind it",
        ClipReasons.TooLong => "it is longer than the limit",
        ClipReasons.SoundWho => "a special sound whose character is only proposed",
        ClipReasons.SoundGroup => "a special sound of a kind that never publishes by itself",
        ClipReasons.Composed => "a composed phrase that waits to be listened to",
        _ => reason,
    };

    static string FailureWords(string? code) => code switch
    {
        ErrorCodes.SourceNoAudio => "the file has no audio",
        ErrorCodes.LinkDownloadFailed => "the link could not be downloaded",
        ErrorCodes.LinkUnavailable => "the video is not available",
        ErrorCodes.SourceOriginUnavailable => "the original file cannot be reached",
        ErrorCodes.SourceDiskFull or ErrorCodes.ClipDiskFull => "the disk is full",
        ErrorCodes.PreparationFailed => "its preparation failed",
        ErrorCodes.ExtractionFailed => "its extraction failed",
        null => "unknown reason",
        _ => code.Replace('.', ' ').Replace('_', ' '),
    };

    static string BlockedWords(string blocked) => blocked switch
    {
        "noPrepared" => "no file is prepared yet",
        "noVoices" => "no character is recognized yet: some phrases have to be confirmed in Voices",
        "noModels" => "the models are not downloaded",
        "noGpu" => "there is no compatible graphics card",
        _ => "the language model could not be loaded",
    };

    static List<ExtractionItemDto> Left(ExtractionDto e) => [.. e.Items.Where(i => i.Stage is not (ExtractionStage.Done or ExtractionStage.Failed))];
    static List<ExtractionItemDto> FailedItems(ExtractionDto e) => [.. e.Items.Where(i => i.Stage == ExtractionStage.Failed)];

    /// <summary>The project's reasons for doubtful clips, most first.</summary>
    static List<(string Reason, int Count)> DoubtfulReasons(AssistantFacts facts, Guid? voice) =>
        [.. facts.Clips.Where(c => c.State == ClipState.Pending && (voice is null || c.VoiceId == voice)).SelectMany(c => c.Reasons.Select(r => (Reason: r, c.Count)))
            .GroupBy(x => x.Reason).Select(g => (g.Key, g.Sum(x => x.Count))).OrderByDescending(x => x.Item2)];

    /// <summary>The categories with the fewest published clips of a character (null for all), fewest first, in the template's order.</summary>
    static List<(CategoryDto Category, int Count)> Fewest(AssistantFacts facts, Guid? voice) =>
        [.. facts.Active.Select(c => (c, facts.Published(voice, c.Id))).OrderBy(x => x.Item2)];

    internal static IEnumerable<string> ProjectLines(AssistantFacts facts)
    {
        var settings = facts.Settings!;
        var e = facts.Extraction!;
        yield return settings.Template is not { } template ? "Template: none chosen yet"
            : template.TemplateDeleted ? "Template: it was deleted; another one has to be chosen"
            : $"Template: {Quoted(template.Name)}, " + (template.EnabledCount == template.CategoryCount ? "every category on"
                : "categories switched off: " + string.Join(", ", settings.Categories.Where(c => !c.Enabled).Select(c => Quoted(c.Category.Name)).Take(20)));
        static string Own(bool? own, bool other) => own is { } on ? OnOff(on) + " (this project's own)" : OnOff(other) + " (as in Settings)";
        yield return $"This project: noise reduction {Own(settings.NoiseReductionOverride, settings.NoiseReductionDefault)}; "
            + $"even volume {Own(settings.LevelVolumeOverride, settings.LevelVolumeDefault)}; automatic composition {Own(settings.CompositionOverride, settings.CompositionDefault)}";
        if (facts.Sources.Sources.Count == 0) yield return "Sources: none yet";
        var left = Left(e);
        var failed = FailedItems(e);
        var broken = facts.Sources.Items.Where(i => i.State == SourceItemState.Failed && !i.Excluded).ToList();
        if (facts.Sources.Sources.Count > 0)
            yield return "Files: " + (e.Extracted == 0 ? "none extracted yet" : left.Count == 0 && failed.Count + broken.Count == 0 ? "all extracted" : "some extracted")
                + (left.Count > 0 ? ", some waiting to be extracted" : "") + (failed.Count + broken.Count > 0 ? ", some failed" : "");
        yield return "Extraction: " + (e.Run switch
        {
            ExtractionRun.Paused => "paused by the user" + (left.Count > 0 ? ", with files left" : ""),
            ExtractionRun.Running when left.Count > 0 => "running now",
            ExtractionRun.Running => "finished, nothing left",
            _ when e.Extracted > 0 => left.Count > 0 ? "stopped, with files left" : "finished, nothing left",
            _ => "not started",
        }) + (e.WorkPaused && e.Run != ExtractionRun.Paused ? "; the preparation of the files is paused by the user" : e.SourcesBusy ? "; some files are still being prepared" : "")
            + (e.Blocked is { } blocked ? "; it cannot run: " + BlockedWords(blocked) : "");
        var (published, doubtful, rejected) = (facts.In(ClipState.Published), facts.In(ClipState.Pending), facts.In(ClipState.Rejected));
        yield return $"Clips: {Amount(published)} published, {Amount(doubtful)} doubtful, {Amount(rejected)} rejected" + (facts.Due > 0
            ? "; some doubtful ones can be classified again (the model or a category's text changed)" : "");
        if (doubtful > 0) yield return "Why clips are doubtful, most first: " + string.Join("; ", DoubtfulReasons(facts, null).Take(5).Select(r => ReasonWords(r.Reason)));
        if (facts.Voices.Count == 0) yield return "Characters: none yet";
        else
        {
            var states = e.Voices.ToDictionary(v => v.Id);
            var ordered = facts.Voices.OrderByDescending(v => facts.Published(v.Id)).ToList();
            yield return "Characters by their published clips, most first: " + string.Join(", ", ordered.Take(12).Select(v => Quoted(v.Name)));
            foreach (var voice in ordered.Take(8))
            {
                var count = facts.Published(voice.Id);
                var by = Fewest(facts, voice.Id);
                var none = by.Where(x => x.Count == 0).Select(x => Quoted(x.Category.Name)).ToList();
                var few = by.Where(x => x.Count is > 0 and <= 3).Select(x => Quoted(x.Category.Name)).Take(6).ToList();
                var state = states.GetValueOrDefault(voice.Id);
                yield return $"{Quoted(voice.Name)}: {Amount(count)} published, {Amount(facts.Doubtful(voice.Id))} doubtful"
                    + (count == 0 ? "" : none.Count == 0 ? "; clips of every category" : none.Count > by.Count / 2 && by.Count > 4
                        ? "; clips only of " + string.Join(", ", by.Where(x => x.Count > 0).Select(x => Quoted(x.Category.Name))) : "; no clips of " + string.Join(", ", none))
                    + (count > 0 && few.Count > 0 && none.Count <= by.Count / 2 ? "; few of " + string.Join(", ", few) : "")
                    + "; " + (state is null || state.References == 0 && !state.Recognized ? "no voice samples yet, not recognized" : state.Recognized ? "recognized" : "needs more voice samples to be recognized");
            }
            if (published > 0) yield return "Categories by their published clips, fewest first: " + string.Join(", ", Fewest(facts, null).Take(6).Select(x => Quoted(x.Category.Name)));
        }
        if (failed.Count + broken.Count > 0)
            yield return "Failed: " + string.Join("; ", failed.Select(f => (f.Name, f.Error)).Concat(broken.Select(b => (b.Name, Error: b.ErrorCode))).Take(6).Select(f => $"{Quoted(f.Name)} ({FailureWords(f.Error)})"));
        if (facts.Repeats is { } repeats)
        {
            string Name(Guid id) => Quoted(facts.Item(id)?.Name ?? "");
            var pairs = repeats.Pairs.Where(p => p.Kind != TextRepeats.Kind.Parts).ToList();
            if (pairs.Count > 0)
                // A few, so a large project's summary keeps its other lines: the whole list is told under the topic of repeats.
                yield return "Repeated files, by what is said in them: " + string.Join("; ", pairs.Take(3).Select(p => p.Kind == TextRepeats.Kind.Same
                        ? $"{Name(p.Shorter)} is the same episode as {Name(p.Longer)}" : $"{Name(p.Shorter)} is inside {Name(p.Longer)}"))
                    + (pairs.Count > 3 ? "; and more" : "") + (repeats.LeftOver.Count > 0 ? "; Clipper would leave out " + string.Join(", ", repeats.LeftOver.Keys.Take(4).Select(Name))
                        + (repeats.LeftOver.Count > 4 ? ", and more" : "") : "");
            else if (repeats.Summary.Compared > 0)
                yield return "Repeated files: none, by what is said in them" + (repeats.Summary.NotTranscribed > 0 ? "; some files are not transcribed yet, so they are not compared" : "");
            else if (repeats.Summary.NotTranscribed > 0) yield return "Repeated files: not known yet, no file is transcribed";
        }
        var excluded = facts.Sources.Items.Where(i => i.Excluded && i.State != SourceItemState.Duplicate).Select(i => Quoted(i.Name)).ToList();
        if (excluded.Count > 0) yield return "Excluded from the project: " + string.Join(", ", excluded.Take(5)) + (excluded.Count > 5 ? ", and more" : "");
        var history = facts.History;
        yield return history.Count == 0 ? "Exports: none yet" : "Exports, latest first: " + string.Join("; ", history.Take(3).Select(h => $"{Quoted(h.ProfileName)}, {(h.VoiceName is { } v ? Quoted(v) : "every character")}, {When(facts.Now, h.Utc)}"));
    }

    static string When(DateTimeOffset now, DateTimeOffset utc)
    {
        var days = (now.ToLocalTime().Date - utc.ToLocalTime().Date).Days;
        return days switch { <= 0 => "today", 1 => "yesterday", <= 7 => "this week", <= 31 => "this month", _ => "more than a month ago" };
    }

    /// <summary>The clip open in the Library, as data for the model; null when it is gone.</summary>
    static IReadOnlyList<string>? ClipLines(string folder, string clipId, IReadOnlyList<VoiceRecord> voices, IReadOnlyList<CategoryDto> categories)
    {
        string text;
        Guid? voice;
        string? category, modelReason = null, checkReason = null;
        ClipState state;
        IReadOnlyList<string> reasons;
        if (Composition.IsComposedId(clipId))
        {
            if (ProjectStore.ReadComposedClip(folder, clipId) is not { } composed) return null;
            (text, voice, category, state, reasons) = (composed.Text, composed.VoiceId, composed.CategoryId, composed.State, [ClipReasons.Composed]);
        }
        else
        {
            if (ProjectStore.ReadClip(folder, clipId) is not { } clip) return null;
            (text, voice, category, state, reasons, modelReason, checkReason) = (clip.Text, clip.VoiceId, clip.CategoryId, clip.State, clip.Reasons, clip.ModelReason, clip.CheckReason);
        }
        static string Short(string value) => AssistantLanguage.Shown(value.Length > 240 ? value[..240] + "…" : value);
        var lines = new List<string>
        {
            text.Length == 0 ? "a sound without words" : $"says: \"{Short(text)}\"",
            $"character {(voices.FirstOrDefault(v => v.Id == voice) is { } who ? Quoted(who.Name) : "none")}, category {(categories.FirstOrDefault(c => c.Id == category) is { } k ? Quoted(k.Name) : "none")}, "
                + state switch { ClipState.Published => "published", ClipState.Rejected => "rejected", _ => "doubtful" },
        };
        if (state == ClipState.Pending && reasons.Count > 0) lines.Add("why: " + string.Join("; ", reasons.Select(ReasonWords)));
        if (modelReason is not null) lines.Add($"the model's reason for the category: \"{Short(modelReason)}\"" + (checkReason is null ? "" : $"; the check's: \"{Short(checkReason)}\""));
        return lines;
    }

    // ------------------------------------------------------------------ the figures, only Clipper's

    static AssistantFigureDto Row(AssistantTextDto name, AssistantTextDto value, bool empty = false) => new(name, value, empty);
    static AssistantTextDto Plain(AssistantValueDto value) => Tx("Assistant.Value", ("value", value));
    static AssistantLinkDto Link(AssistantTextDto text, AssistantPlaceDto place) => new(text, place);

    /// <summary>The figures for a topic, as they are now; null when there is nothing to count.</summary>
    AssistantFiguresDto? Figures(AssistantFacts facts, string topic, string? voiceName, string question)
    {
        if (facts.ProjectId is not { } id) return GlobalFigures(facts, topic);
        // The character: the one the model named, or the only one the question names.
        var asked = AssistantLanguage.Key(question);
        bool Named(string name) => (" " + asked + " ").Contains(" " + AssistantLanguage.Key(name) + " ", StringComparison.Ordinal);
        var named = facts.Voices.Where(v => Named(v.Name)).ToList();
        var voice = facts.Voices.FirstOrDefault(v => AssistantLanguage.Shown(v.Name) == voiceName) ?? (named.Count == 1 ? named[0] : null);
        var e = facts.Extraction!;
        AssistantPlaceDto At(string page) => new(page, id);
        switch (topic)
        {
            case AssistantTopics.Progress:
            {
                var left = Left(e);
                var failed = FailedItems(e).Count;
                var rows = new List<AssistantFigureDto> { Row(Tx("Assistant.Figure.Extracted"), Tx("Assistant.Figure.Of", ("done", NumberOf(e.Extracted)), ("total", NumberOf(e.Items.Count)))) };
                if (left.Count > 0) rows.Add(Row(Tx("Assistant.Figure.Left"), Plain(CountOf("Assistant.Unit.Files", left.Count))));
                if (left.Count > 0 && e.SecondsLeft is { } seconds) rows.Add(Row(Tx("Assistant.Figure.TimeLeft"), Tx("Assistant.Figure.About", ("time", SecondsOf(seconds)))));
                if (failed > 0) rows.Add(Row(Tx("Assistant.Figure.Failed"), Plain(CountOf("Assistant.Unit.Files", failed))));
                rows.Add(Row(Tx("Assistant.Figure.Published"), Plain(NumberOf(facts.In(ClipState.Published)))));
                rows.Add(Row(Tx("Assistant.Figure.Doubtful"), Plain(NumberOf(facts.In(ClipState.Pending)))));
                return new AssistantFiguresDto(RunText(e, left.Count), [], rows, [GoTo(At(AssistantPages.Extraction))]);
            }
            case AssistantTopics.Coverage when facts.Voices.Count > 0 && facts.Active.Count > 0:
            {
                // The categories the question names come first, then the ones with the fewest clips.
                var by = Fewest(facts, voice?.Id);
                var shown = by.Where(x => Named(x.Category.Name)).Concat(by).DistinctBy(x => x.Category.Id).Take(6).ToList();
                var cells = shown.Select(x => Row(Plain(CodeOf(x.Category.Name)), Plain(NumberOf(x.Count)), x.Count == 0)).ToList();
                var total = facts.Published(voice?.Id);
                var covered = by.Count(x => x.Count > 0);
                var rows = voice is not null ? [] : facts.Voices.OrderByDescending(v => facts.Published(v.Id)).Take(6)
                    .Select(v => Row(Plain(TextOf(v.Name)), Tx("Assistant.Figure.VoiceClips", ("published", CountOf("Assistant.Unit.Published", facts.Published(v.Id))),
                        ("doubtful", CountOf("Assistant.Unit.Doubtful", facts.Doubtful(v.Id)))))).ToList();
                var links = new List<AssistantLinkDto>();
                var doubtful = facts.Doubtful(voice?.Id);
                if (doubtful > 0) links.Add(DoubtfulLink(id, voice, doubtful));
                links.Add(Link(Tx("Clips.View.Coverage"), new AssistantPlaceDto(AssistantPages.Library, id, Coverage: true)));
                return new AssistantFiguresDto(voice is null
                    ? Tx("Assistant.Figure.CoverageAll", ("clips", CountOf("Assistant.Unit.PublishedClips", total)), ("covered", NumberOf(covered)), ("categories", NumberOf(by.Count)))
                    : Tx("Assistant.Figure.Coverage", ("name", TextOf(voice.Name)), ("clips", CountOf("Assistant.Unit.PublishedClips", total)), ("covered", NumberOf(covered)),
                        ("categories", NumberOf(by.Count))), cells, rows, links);
            }
            case AssistantTopics.Doubtful:
            {
                var count = facts.Doubtful(voice?.Id);
                var rows = DoubtfulReasons(facts, voice?.Id).Take(6).Select(r => Row(Tx(ReasonKey(r.Reason)), Plain(NumberOf(r.Count)))).ToList();
                if (voice is null && facts.Due > 0) rows.Add(Row(Tx("Assistant.Figure.Due"), Plain(NumberOf(facts.Due))));
                return new AssistantFiguresDto(voice is null ? Tn("Assistant.Figure.DoubtfulAll", count) : Tn("Assistant.Figure.DoubtfulOf", count, ("name", TextOf(voice.Name))),
                    [], rows, count == 0 ? [] : [DoubtfulLink(id, voice, count)]);
            }
            case AssistantTopics.Voices when facts.Voices.Count > 0:
            {
                var rows = e.Voices.Take(8).Select(v => Row(Plain(TextOf(v.Name)), Tx(v.Recognized ? "Assistant.Figure.VoiceKnown" : v.References == 0 ? "Assistant.Figure.VoiceNone" : "Assistant.Figure.VoiceMore",
                    ("samples", CountOf("Assistant.Unit.Samples", v.References))), v.References == 0 && !v.Recognized)).ToList();
                return new AssistantFiguresDto(Tn("Assistant.Figure.Voices", facts.Voices.Count), [], rows, [GoTo(At(AssistantPages.Voices))]);
            }
            case AssistantTopics.Failures:
            {
                var failed = FailedItems(e).Select(i => (i.Name, i.Error)).ToList();
                var broken = facts.Sources.Items.Where(i => i.State == SourceItemState.Failed && !i.Excluded).Select(i => (i.Name, Error: i.ErrorCode)).ToList();
                var rows = failed.Concat(broken).Take(6).Select(f => Row(Plain(TextOf(f.Name)), Tx($"Error.{f.Error ?? ErrorCodes.Unexpected}.Title", ("name", TextOf(f.Name))))).ToList();
                var links = new List<AssistantLinkDto>();
                if (failed.Count > 0) links.Add(GoTo(At(AssistantPages.Extraction)));
                if (broken.Count > 0) links.Add(GoTo(At(AssistantPages.Sources)));
                return new AssistantFiguresDto(Tn("Assistant.Figure.Failures", failed.Count + broken.Count), [], rows, links);
            }
            case AssistantTopics.Sources:
            {
                var files = facts.Sources.Sources.Select(s => (Source: s, Items: Visible(facts.Sources, s.Id).ToList())).ToList();
                var rows = files.Take(8).Select(f => Row(Plain(TextOf(f.Source.Name)), Tx("Assistant.Figure.Source", ("files", CountOf("Assistant.Unit.Files", f.Items.Count)),
                    ("time", SecondsOf(f.Items.Sum(i => i.DurationMs ?? 0) / 1000.0))))).ToList();
                return new AssistantFiguresDto(Tx("Assistant.Figure.Sources", ("sources", CountOf("Assistant.Unit.Sources", files.Count)), ("files", CountOf("Assistant.Unit.Files", files.Sum(f => f.Items.Count))),
                    ("time", SecondsOf(files.Sum(f => f.Items.Sum(i => i.DurationMs ?? 0)) / 1000.0))), [], rows, [GoTo(At(AssistantPages.Sources))]);
            }
            case AssistantTopics.Repeats when facts.Repeats is { } repeats:
                return RepeatsFigures(facts, repeats, At(AssistantPages.Sources));
            case AssistantTopics.Settings:
            {
                var settings = facts.Settings!;
                var rows = new List<AssistantFigureDto>
                {
                    Row(Tx("Assistant.Figure.Template"), settings.Template is { TemplateDeleted: false } t ? Plain(TextOf(t.Name)) : Tx("Assistant.Figure.NoTemplate")),
                };
                if (settings.Template is { TemplateDeleted: false } live)
                    rows.Add(Row(Tx("Assistant.Figure.CategoriesOn"), Tx("Assistant.Figure.Of", ("done", NumberOf(live.EnabledCount)), ("total", NumberOf(live.CategoryCount)))));
                rows.Add(Row(Tx("Assistant.Setting.Noise"), OverrideText(settings.NoiseReductionOverride, settings.NoiseReductionDefault)));
                rows.Add(Row(Tx("Assistant.Setting.Level"), OverrideText(settings.LevelVolumeOverride, settings.LevelVolumeDefault)));
                rows.Add(Row(Tx("Assistant.Setting.Compose"), OverrideText(settings.CompositionOverride, settings.CompositionDefault)));
                return new AssistantFiguresDto(null, [], rows, [GoTo(At(AssistantPages.ProjectSettings))]);
            }
            case AssistantTopics.Exports:
            {
                var history = GetExportState(id).History;
                var rows = history.Take(5).Select(h => Row(Plain(TextOf(h.VoiceName is null ? h.ProfileName : $"{h.ProfileName} · {h.VoiceName}")),
                    Tx("Assistant.Figure.Export", ("files", CountOf("Assistant.Unit.Files", h.Files)), ("date", DateOf(h.Utc))))).ToList();
                return new AssistantFiguresDto(Tn("Assistant.Figure.Exports", history.Count), [], rows, [GoTo(At(AssistantPages.Export))]);
            }
            case AssistantTopics.Clip:
                return null;
            default:
                return GlobalFigures(facts, topic);
        }
    }

    static AssistantLinkDto DoubtfulLink(Guid project, VoiceRecord? voice, int count) => Link(voice is null
        ? Tx("Assistant.See.Doubtful", ("count", NumberOf(count))) : Tx("Assistant.See.DoubtfulOf", ("name", TextOf(voice.Name)), ("count", NumberOf(count))),
        new AssistantPlaceDto(AssistantPages.Library, project, ClipState.Pending, voice?.Id));

    static AssistantTextDto OnText(bool on) => Tx(on ? "Assistant.On" : "Assistant.Off");
    static AssistantTextDto OverrideText(bool? own, bool other) => own is { } on ? OnText(on) : Tx(other ? "Assistant.On.Settings" : "Assistant.Off.Settings");

    static string ReasonKey(string reason) => ClipReasons.All.Contains(reason) ? "Clips.Reason." + char.ToUpperInvariant(reason[0]) + reason[1..] : "Clips.Reason.Other";

    static AssistantTextDto RunText(ExtractionDto e, int left) => Tx(e.Run switch
    {
        ExtractionRun.Paused => "Assistant.Run.Paused",
        ExtractionRun.Running when left > 0 => "Assistant.Run.Running",
        _ when left == 0 && e.Extracted > 0 => "Assistant.Run.Finished",
        _ when e.Extracted > 0 => "Assistant.Run.Stopped",
        _ => "Assistant.Run.NotStarted",
    });

    /// <summary>The figures that need no project: the projects, the settings of every project and the language model.</summary>
    AssistantFiguresDto? GlobalFigures(AssistantFacts facts, string topic)
    {
        switch (topic)
        {
            case AssistantTopics.Projects:
            {
                IReadOnlyList<ProjectDto> projects;
                try { projects = ListProjects(); }
                catch (ClipperException) { return null; }
                var rows = projects.OrderByDescending(p => p.SizeBytes).Take(8).Select(p => Row(Plain(TextOf(p.Name)),
                    Tx("Assistant.Figure.Project", ("size", BytesOf(p.SizeBytes)), ("clips", CountOf("Assistant.Unit.Clips", p.ClipCount))))).ToList();
                return new AssistantFiguresDto(Tn("Assistant.Figure.Projects", projects.Count, ("size", BytesOf(projects.Sum(p => p.SizeBytes)))), [], rows, [GoTo(new AssistantPlaceDto(AssistantPages.Projects))]);
            }
            case AssistantTopics.Settings:
                return new AssistantFiguresDto(null, [],
                [
                    Row(Tx("Assistant.Setting.Noise"), OnText(facts.Defaults.NoiseReduction)),
                    Row(Tx("Assistant.Setting.Level"), OnText(facts.Defaults.LevelVolume)),
                    Row(Tx("Settings.Tone.Title"), OnText(facts.Defaults.EvenTone)),
                    Row(Tx("Settings.Echo.Title"), OnText(facts.Defaults.RemoveEcho)),
                    Row(Tx("Assistant.Setting.Compose"), OnText(facts.Defaults.Composition)),
                    Row(Tx("Assistant.Setting.ClipLimit"), Plain(SecondsOf(facts.Defaults.ClipMaxSeconds))),
                ], [GoTo(new AssistantPlaceDto(AssistantPages.Settings))]);
            case AssistantTopics.Models:
            {
                var models = GetModels();
                var rows = new List<AssistantFigureDto>();
                if (models.Llms.FirstOrDefault(l => l.Active) is { } active)
                {
                    rows.Add(Row(Plain(TextOf(active.Name)), Tx(models.Runtime.State == LlmRuntimeState.Loaded ? "Assistant.Figure.ModelLoaded" : "Assistant.Figure.ModelNotLoaded")));
                    if (models.Runtime is { State: LlmRuntimeState.Loaded, GpuMemoryBytes: { } used }) rows.Add(Row(Tx("Assistant.Figure.ModelMemory"), Plain(BytesOf(used))));
                }
                rows.Add(Row(Tx("Assistant.Setting.ExtraMemory"), models.ExtraMemoryMib == 0 ? Tx("Assistant.Figure.NoExtraMemory") : Plain(BytesOf(models.ExtraMemoryMib * 1024L * 1024))));
                if (models.Gpu.Name is { } gpu) rows.Add(Row(Tx("Assistant.Figure.Card"), Plain(TextOf(gpu))));
                return new AssistantFiguresDto(null, [], rows, [GoTo(new AssistantPlaceDto(AssistantPages.Models))]);
            }
            default:
                return null;
        }
    }

    /// <summary>I4: Clipper's words in the answer's language for the first request, from its catalog; none for Spanish and English, which keep M8's bytes.</summary>
    static string? SceneWords(string language) =>
        language is Languages.Spanish or Languages.English ? null : Infrastructure.Guide.ScreenNames.Current.Words(language);
}
