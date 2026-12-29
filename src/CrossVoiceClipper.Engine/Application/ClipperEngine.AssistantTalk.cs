using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Guide;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>M7.1 (D262; Technical Architecture §37): the guide in the assistant and its free answer. The search finds the sections that fit a question, with or without a
/// language model. The second request writes the answer from them and from the project with its figures; each sentence is checked before it is
/// shown, and under it go the sections it used.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>The sections shown before the model answers, and the most an answer says it used (199, 206).</summary>
    const int GuideShown = 3;

    // ------------------------------------------------------------------ the guide

    /// <summary>A section of the guide, unfolded in the conversation (205 B): in the answer's language, its buttons as they are on the screen.</summary>
    public AssistantGuideSectionDto GetGuideSection(string id, string? language)
    {
        var screen = ScreenLanguageNow();
        var spoken = Languages.IsSupported(language) ? language! : screen;
        var section = GuideBook.Current.Find(id, spoken, screen) ?? throw new ClipperException(ErrorCodes.InvalidRequest, "guide section " + id);
        return new AssistantGuideSectionDto(section.Id, section.Page, section.Heading, RichLines.Of(section.Text));
    }

    static AssistantGuideDto? GuideLinks(bool found, IEnumerable<GuideSection> sections) =>
        sections.Take(GuideShown).Select(s => new AssistantGuideLinkDto(s.Id, s.Page, s.Heading)).ToList() is { Count: > 0 } links ? new AssistantGuideDto(found, links) : null;

    /// <summary>What the search finds for a question by itself: shown while the model loads or waits, and all there is without one.</summary>
    static AssistantGuideDto? FoundInGuide(string question, string? before, string language) => GuideLinks(true, GuideBook.Current.Search(question, language, GuideShown, before));

    // ------------------------------------------------------------------ the answer

    /// <summary>The sections for a question: the ones the model picked, then the ones the search finds; only the search's best when it picked none, since then the question is hardly
    /// about using Clipper.</summary>
    internal static IReadOnlyList<GuideSection> Near(string question, string? before, string asked, IReadOnlyList<int> picked, string language, int most)
    {
        var book = GuideBook.Current;
        var all = book.In(language);
        var chosen = picked.Where(p => p < all.Count).Select(p => all[p]).ToList();
        return [.. chosen.Concat(book.Search(question, language, chosen.Count > 0 ? most : GuideShown, before, asked)).DistinctBy(s => s.Id).Take(most)];
    }

    async Task<IReadOnlyList<int>> PickSectionsAsync(string question, string? before, string asked, string language, CancellationToken token) =>
        AssistantChat.Picked((await _assistant.PickAsync(AssistantChat.PickPrompt(GuideBook.Current.Contents(language), question, before, asked), token).ConfigureAwait(false)).Content);

    /// <summary>The second request ready to go: what the model is told, who checks what it writes, and the sections it was given.</summary>
    internal sealed record AssistantTalking(AssistantChatPrompt Prompt, AssistantWriter Writer, IReadOnlyList<GuideSection> Near)
    {
        /// <summary>The sections the answer says it used.</summary>
        public IReadOnlyList<GuideSection> Used => [.. Writer.Sections.Where(n => n >= 1 && n <= Prompt.Guide.Count).Select(n => Near.First(s => s.Id == Prompt.Guide[n - 1].Id))];
    }

    /// <param name="asked">What the first request understood, in English.</param>
    /// <param name="screen">The interface's language, whose names the guide's buttons take.</param>
    /// <param name="picked">The sections the model picked from the guide's table of contents, the best first.</param>
    internal static AssistantTalking ReadyToTalk(AssistantFacts facts, AssistantReply reply, string asked, IReadOnlyList<int> picked, string language, string screen, IReadOnlyList<AssistantExchange> earlier, bool canAct, int context, string files = "")
    {
        var room = AssistantChat.For(context);
        var book = GuideBook.Current;
        var before = AssistantMemory.Before(earlier);
        var near = Near(facts.Question, before, asked, picked, language, room.Sections).Select(s => book.OnScreen(s, language, screen)).ToList();
        var prompt = AssistantChat.Prompt(new AssistantChatScene(language, facts.Question, [.. near.Select(s => (s.Id, s.Path, s.Text))], files.Length > 0 ? [files.Trim(), .. ToldFacts(facts, reply.Topic, language, screen, before)] : ToldFacts(facts, reply.Topic, language, screen, before), earlier, canAct, reply.Reason, facts.ProjectName), room);
        // I4: a name on a screen in another language than Spanish and English, or in an answer in one, is known by that language's catalog too.
        var names = ScreenNames.Current;
        Func<string, bool> known = screen is Languages.Spanish or Languages.English && language is Languages.Spanish or Languages.English ? names.Knows
            : n => names.Knows(n) || names.Knows(n, screen) || names.Knows(n, language);
        var told = prompt.Earlier ?? [];
        // D297: what was said of another project is known as that project's; what the model was not told of the conversation is known of nobody.
        var check = new AssistantCheck(prompt.Given, SceneNames(facts.Scene), facts.Question, string.Join('\n', told.Where(e => string.IsNullOrEmpty(e.Elsewhere)).Select(e => e.Answer)), language, known,
            facts.Scene.Voices, [.. told.Where(e => !string.IsNullOrEmpty(e.Elsewhere)).Select(e => (e.Elsewhere!, e.Answer))]) { Acts = canAct };
        return new AssistantTalking(prompt, new AssistantWriter(check, facts.Scene.Categories), near);
    }

    /// <summary>The second request of a question, under the same turn as the first: writes the answer and shows it as it comes.</summary>
    async Task<AssistantAnswer> TalkAsync(AssistantAsked turn, AssistantFacts facts, AssistantReply reply, string asked, IReadOnlyList<AssistantExchange> earlier, CancellationToken token)
    {
        var picked = await PickSectionsAsync(turn.Asked, AssistantMemory.Before(earlier), asked, turn.Language, token).ConfigureAwait(false);
        var talking = ReadyToTalk(facts, reply, asked, picked, turn.Language, ScreenLanguageNow(), earlier, AssistantModeNow(AssistantAbilityNow()) != AssistantModes.Off, _assistant.Context, turn.FilesTold);
        var writer = talking.Writer;
        void Show()
        {
            var lines = writer.Lines;
            if (lines.Count == 0) return;
            lock (_assistantSync)
            {
                turn.Blocks = [new(new AssistantBlockDto(Lines: lines))];
                turn.Told = writer.Text;
                turn.Written++;
            }
        }
        void End(bool whole, bool stopped = false)
        {
            writer.Finish(whole);
            Show();
            var blocks = Answered(turn, facts, reply, talking);
            if (!stopped) blocks = Finishing(turn, blocks);
            lock (_assistantSync)
            {
                turn.Blocks = blocks;
                // Nothing left of the words: the next question still knows what this one was about.
                if (turn.Told.Length == 0) turn.Told = reply.Kind == AssistantReplyKind.About ? $"showed the figures about {reply.Topic}" : "said it cannot do that";
            }
        }
        AssistantAnswer answer;
        try { answer = await _assistant.TalkAsync(talking.Prompt, text => { if (writer.Add(text)) Show(); }, token).ConfigureAwait(false); }
        catch (Exception) when (writer.Shown > 0)
        {
            // Stopped, or failed on the way: what was shown stays, with the sections it named.
            End(whole: false, stopped: true);
            throw;
        }
        End(answer.Whole);
        // M9.7: this answer comes with no card: what it says of one goes.
        if (writer.Lines.Count > 0 && writer.Text is { Length: > 0 } text && await WithoutClaimsAsync(turn, text, token).ConfigureAwait(false) is var left && left != text)
        {
            var kept = RichLines.Of(left, facts.Scene.Categories);
            lock (_assistantSync)
            {
                var at = turn.Blocks.FindIndex(b => b.Block?.Lines is not null);
                turn.Blocks = [.. turn.Blocks.Take(at), kept.Count > 0 ? new AssistantPiece(new AssistantBlockDto(Lines: kept)) : Say(Tx("Assistant.Say.NothingReady")), .. turn.Blocks.Skip(at + 1)];
                turn.Told = kept.Count > 0 ? left : "said that nothing was prepared, and asked what they want done";
                turn.Written++;
            }
        }
        SafeLog(DiagnosticLevels.Info, EventCodes.AssistantChecked, new Dictionary<string, string>
        {
            ["shown"] = writer.Shown.ToString(CultureInfo.InvariantCulture), ["left"] = string.Join(',', writer.Left.Select(l => l.Why)), ["sections"] = string.Join(',', talking.Used.Select(s => s.Id)),
        });
        lock (_assistantSync) turn.State = AssistantTurnState.Done;
        return answer;
    }

    /// <summary>The answer with a model that does not converse: M8's words over Clipper's figures, or why it cannot, and the guide's sections for what is asked about using Clipper.</summary>
    async Task ShowGuidedAsync(AssistantAsked turn, AssistantFacts facts, AssistantReply reply, string asked, string? before, CancellationToken token)
    {
        var blocks = new List<AssistantPiece>();
        var told = reply.Text;
        if (reply.Kind == AssistantReplyKind.About)
        {
            if (reply.Text.Length > 0) blocks.Add(new(new AssistantBlockDto(Lines: RichLines.Of(reply.Text, facts.Scene.Categories))));
            if (Figures(facts, reply.Topic!, reply.Voice, turn.Asked) is { } figures) blocks.Add(new(new AssistantBlockDto(Figures: figures)));
            if (blocks.Count == 0) blocks.Add(Say(Tx("Assistant.Say.Unknown")));
            if (told.Length == 0) told = $"showed the figures about {reply.Topic}";
        }
        else
        {
            var found = reply.Reason is AssistantReasons.HowTo or AssistantReasons.ByHand
                ? GuideLinks(true, Near(turn.Asked, before, asked, await PickSectionsAsync(turn.Asked, before, asked, turn.Shown, token).ConfigureAwait(false), turn.Shown, GuideShown)) : null;
            var (text, place) = Cannot(facts, reply);
            blocks.Add(Say(found is not null && reply.Reason == AssistantReasons.HowTo ? Tx("Assistant.Say.InGuide") : text));
            if (place is not null) blocks.Add(new(new AssistantBlockDto(Link: GoTo(place))));
            if (found is not null) blocks.Add(new(new AssistantBlockDto(Guide: found)));
            told = "said it cannot do that";
        }
        Finish(turn, blocks, told);
    }

    static IReadOnlyCollection<string> SceneNames(AssistantScene scene) =>
        [.. new[] { scene.Voices, scene.Categories, scene.Templates, scene.Projects, scene.Sources, scene.Files, scene.Models, scene.Profiles }.SelectMany(n => n)];

    /// <summary>The whole answer as it stays: the model's words, a note when something was left out, Clipper's figures, the page to go to and the sections it used. With
    /// nothing left of the words, Clipper says why in its own.</summary>
    List<AssistantPiece> Answered(AssistantAsked turn, AssistantFacts facts, AssistantReply reply, AssistantTalking talking)
    {
        var writer = talking.Writer;
        var used = talking.Used;
        var blocks = new List<AssistantPiece>();
        var lines = writer.Lines;
        var left = writer.Left.Count(l => l.Why is AssistantWrong.Number or AssistantWrong.Name);
        var figures = reply.Kind == AssistantReplyKind.About ? Figures(facts, reply.Topic!, reply.Voice, turn.Asked) : null;
        var (text, place) = reply.Kind == AssistantReplyKind.Cannot ? Cannot(facts, reply) : (Tx("Assistant.Say.Unknown"), null);
        if (lines.Count > 0)
        {
            blocks.Add(new(new AssistantBlockDto(Lines: lines)));
            if (left > 0) blocks.Add(new(new AssistantBlockDto(Note: Tn("Assistant.Note.Left", left))));
        }
        else if (writer.Left.Count > 0 && figures is null)
        {
            blocks.Add(Say(Tx(talking.Near.Count > 0 ? "Assistant.Say.Unchecked" : "Assistant.Say.Unknown")));
            used = talking.Near;
        }
        else if (figures is null) blocks.Add(Say(text));
        if (figures is not null) blocks.Add(new(new AssistantBlockDto(Figures: figures)));
        if (place is not null) blocks.Add(new(new AssistantBlockDto(Link: GoTo(place))));
        if (GuideLinks(false, used) is { } guide) blocks.Add(new(new AssistantBlockDto(Guide: guide)));
        return blocks;
    }

    // ------------------------------------------------------------------ the facts, with their figures

    /// <summary>What the second request is told of the project and of Clipper: the figures of the tables, in a line each, the ones the question is about first. Written in
    /// English with the numbers as the answer's language writes them, so they are copied as they are, and the pages as they are on the screen.</summary>
    internal static IReadOnlyList<string> ToldFacts(AssistantFacts facts, string? topic, string language, string screen, string? before = null)
    {
        // I4: Spanish's and English's cultures as before; another language's own, on the Gregorian calendar.
        var culture = language is Languages.Spanish or Languages.English || Languages.Find(language) is null
            ? CultureInfo.GetCultureInfo(language == Languages.Spanish ? "es-ES" : "en-US") : Languages.Culture(language);
        string N(long value) => value.ToString("N0", culture);
        string Size(long bytes)
        {
            string[] units = ["B", "KB", "MB", "GB", "TB"];
            double amount = bytes;
            var unit = 0;
            while (amount >= 1024 && unit < units.Length - 1) { amount /= 1024; unit++; }
            return amount.ToString(unit == 0 || amount >= 100 ? "N0" : "#,##0.#", culture) + " " + units[unit];
        }
        static string Time(double seconds) => seconds < 60 ? $"{Math.Round(seconds)} s" : Math.Round(seconds / 60) is var minutes && minutes < 60 ? $"{minutes} min" : $"{Math.Floor(minutes / 60)} h {minutes % 60} min";
        string Page(string page) => ScreenNames.Current.Text(screen, PageKey(page));
        var lines = new List<(string About, string Line)>();
        void Add(string about, string line) => lines.Add((about, line));

        Add("", (facts.ProjectId is null ? "No project is open" : $"Open project: {Quoted(facts.ProjectName!)}") + (facts.Page is { } at ? $". They are on the page {Page(at)}" : "")
            + (facts.Browser ? $". They use Clipper in the browser, on {RunsOn}" : $". They use Clipper's {RunsOn} application, not the browser version"));
        Add("", $"Pages of Clipper, in the side menu: {string.Join(", ", new[] { AssistantPages.Categories, AssistantPages.Projects, AssistantPages.Models, AssistantPages.ExportProfiles, AssistantPages.Settings, AssistantPages.Issues }.Select(Page))}. "
            + $"Tabs of a project: {string.Join(", ", new[] { AssistantPages.Summary, AssistantPages.Sources, AssistantPages.Voices, AssistantPages.Extraction, AssistantPages.Library, AssistantPages.Composer, AssistantPages.Export, AssistantPages.ProjectSettings }.Select(Page))}");
        if (facts.Draft is { } draft) Add("", draft);
        if (facts.ProjectId is not null) ToldProject(facts, before, N, Time, Add);
        if (facts.Repeats is { } repeats) ToldRepeats(facts, repeats, N, Page, screen, Add);
        Add(AssistantTopics.Settings, $"Settings of every project: noise reduction {OnOff(facts.Defaults.NoiseReduction)}; even volume {OnOff(facts.Defaults.LevelVolume)}; even tone {OnOff(facts.Defaults.EvenTone)}; room echo removal {OnOff(facts.Defaults.RemoveEcho)}; automatic composition {OnOff(facts.Defaults.Composition)}; longest clip {facts.Defaults.ClipMaxSeconds} s");
        var projects = facts.Seen.Where(p => p.ProblemCode is null).OrderByDescending(p => p.SizeBytes).ToList();
        if (projects.Count > 0)
            Add(AssistantTopics.Projects, $"Projects: {N(projects.Count)}, together {Size(projects.Sum(p => p.SizeBytes))} and {N(projects.Sum(p => p.ClipCount))} clips; largest on the disk first: " + string.Join("; ", projects.Take(12).Select(p => $"{Quoted(p.Name)} {Size(p.SizeBytes)}, {N(p.ClipCount)} clips, {N(p.PendingCount)} doubtful")));
        else if (facts.ProjectId is null) Add(AssistantTopics.Projects, "Projects: none yet");
        var models = facts.ModelsNow;
        Add(AssistantTopics.Models, ModelLine(models) + (models.Runtime is { State: LlmRuntimeState.Loaded, GpuMemoryBytes: { } used } ? $", using {Size(used)} of the card" : "")
            + $"; extra memory {(models.ExtraMemoryMib == 0 ? "none" : Size(models.ExtraMemoryMib * 1024L * 1024))}" + (models.Gpu.Name is { } gpu ? $"; graphics card {gpu}" : "")
            + (models.Gpu.MemoryBytes is { } card ? $" with {Math.Round(card / 1073741824.0)} GB" : ""));
        // M9.1: what Clipper is made of, in a line: this model has no tool to look it up.
        Add("clipper", ClipperInShort());
        IEnumerable<string> told = lines.OrderBy(l => l.About == "" ? 0 : l.About == topic ? 1 : 2).Select(l => l.Line);
        // In another language than the screen's, the pages keep the names they have on it (D262).
        static bool Written(string code) => code is Languages.Spanish or Languages.English;
        if (language != screen && Written(language) && Written(screen))
            told = told.Prepend(language == Languages.Spanish
                ? "Clipper's words in Spanish: doubtful = dudoso, published = publicado, rejected = rechazado, source = fuente, character = personaje, voice sample = muestra de voz, template = plantilla. Their screen is in English: call pages, tabs and buttons by their English names, as below"
                : "Their screen is in Spanish: call pages, tabs and buttons by their Spanish names, as below");
        // I4: with another language, the answer's words come from its catalog, and the screen's names from the screen's.
        else if (language != screen)
            told = told.Prepend((language == Languages.Spanish ? AssistantLanguage.SpanishWords + ". " : Written(language) ? "" : ScreenNames.Current.Words(language) is { } words ? words + ". " : "")
                + $"Their screen is in {Languages.EnglishName(screen)}: call pages, tabs and buttons by their {Languages.EnglishName(screen)} names, as below");
        else if (language == Languages.Spanish) told = told.Prepend(AssistantLanguage.SpanishWords);
        else if (!Written(language) && ScreenNames.Current.Words(language) is { } words) told = told.Prepend(words);
        return [.. told];
    }

    static void ToldProject(AssistantFacts facts, string? before, Func<long, string> N, Func<double, string> Time, Action<string, string> Add)
    {
        var settings = facts.Settings!;
        var e = facts.Extraction!;
        var (left, failed) = (Left(e), FailedItems(e));
        var broken = facts.Sources.Items.Where(i => i.State == SourceItemState.Failed && !i.Excluded).ToList();
        var (published, doubtful, rejected) = (facts.In(ClipState.Published), facts.In(ClipState.Pending), facts.In(ClipState.Rejected));
        Add(AssistantTopics.Progress, $"Files: {N(facts.Sources.Sources.Sum(s => Visible(facts.Sources, s.Id).Count()))} in the project; {N(e.Extracted)} extracted, {N(left.Count)} left to extract"
            + (left.Count > 0 && e.SecondsLeft is { } seconds ? $" (Clipper needs about {Time(seconds)} more to extract them)" : "") + $", {N(failed.Count + broken.Count)} failed. Extraction: " + RunWords(e, left.Count));
        if (failed.Count + broken.Count > 0)
            Add(AssistantTopics.Failures, "Failed files: " + string.Join("; ", failed.Select(f => (f.Name, f.Error)).Concat(broken.Select(b => (b.Name, Error: b.ErrorCode))).Take(8).Select(f => $"{Quoted(f.Name)}: {FailureWords(f.Error)}")));
        Add(AssistantTopics.Doubtful, $"Clips: {N(published + doubtful + rejected)} in all; {N(published)} published, {N(doubtful)} doubtful (they wait for the person to review them), {N(rejected)} rejected"
            + (facts.Due > 0 ? $". {N(facts.Due)} of the doubtful ones can be classified again, because the language model or a category's text changed" : ""));
        var reasons = DoubtfulReasons(facts, null);
        if (doubtful > 0) Add(AssistantTopics.Doubtful, "Why clips are doubtful" + (reasons.Sum(r => r.Count) > doubtful ? " (some have several reasons)" : "") + ": " + string.Join("; ", reasons.Take(8).Select(r => $"{ReasonWords(r.Reason)}: {N(r.Count)}")));
        var states = e.Voices.ToDictionary(v => v.Id);
        // «¿Y de qué va más justo?» is about who the question before named.
        static bool In(string? text, string name) => (" " + AssistantLanguage.Key(text ?? "") + " ").Contains(" " + AssistantLanguage.Key(name) + " ", StringComparison.Ordinal);
        var asked = facts.Voices.Any(v => In(facts.Question, v.Name)) ? facts.Question : before;
        bool Named(string name) => In(asked, name);
        static string Sound(CategoryDto category) => category.Kind == CategoryKinds.Sound ? " (sound)" : "";
        string Each(IEnumerable<(CategoryDto Category, int Count)> of) => string.Join(", ", of.Select(x => $"{Quoted(x.Category.Name)} {N(x.Count)}{Sound(x.Category)}"));
        // The ones the question names first, with all their categories; of the rest, what stands out.
        foreach (var voice in facts.Voices.OrderByDescending(v => Named(v.Name)).ThenByDescending(v => facts.Published(v.Id)).Take(10))
        {
            var by = Fewest(facts, voice.Id);
            var state = states.GetValueOrDefault(voice.Id);
            var count = facts.Published(voice.Id);
            var none = by.Where(x => x.Count == 0).Select(x => Quoted(x.Category.Name) + Sound(x.Category)).ToList();
            var has = by.Where(x => x.Count > 0).ToList();
            var most = has.AsEnumerable().Reverse().ToList();
            var samples = state?.References ?? 0;
            Add(AssistantTopics.Coverage, $"Character {Quoted(voice.Name)}: {N(count)} published, {N(facts.Doubtful(voice.Id))} doubtful; {(samples == 0 ? "no" : N(samples))} voice samples, "
                + (state is { Recognized: true } ? "so its voice is recognized" : samples < VoiceRules.MinReferences ? $"so its voice is not recognized yet, whatever clips it has: {N(VoiceRules.MinReferences - samples)} more needed (at least {VoiceRules.MinReferences}), and until then its phrases are not extracted" : "its voice is not recognized yet")
                + (count == 0 ? "" : (none.Count == 0 ? "; it has clips of every category" : $"; it has clips in {N(has.Count)} categories and none in {N(none.Count)} categories: " + string.Join(", ", none))
                    + (Named(voice.Name) || has.Count <= 8 ? "; published by category: " + Each(most) : $"; the fewest: {Each(has.Take(4))}; the most: {Each(most.Take(4))}")));
        }
        Add(AssistantTopics.Voices, facts.Voices.Count == 0 ? "Characters: none yet" : $"Characters: {N(facts.Voices.Count)}; by their published clips, fewest first: " + string.Join(", ", facts.Voices.OrderBy(v => facts.Published(v.Id)).Take(20).Select(v => $"{Quoted(v.Name)} {N(facts.Published(v.Id))}")));
        // Only when it is not about somebody: next to a character's own, the model takes these for its.
        if (published > 0 && !facts.Voices.Any(v => Named(v.Name))) Add(AssistantTopics.Coverage, $"Published clips by category, {AssistantCheck.OfAll}, fewest first: " + Each(Fewest(facts, null)));
        Add(AssistantTopics.Settings, settings.Template is not { } template ? "Template: none chosen yet" : template.TemplateDeleted ? "Template: it was deleted, another one has to be chosen"
            : $"Template: {Quoted(template.Name)}, {N(template.EnabledCount)} of its {N(template.CategoryCount)} categories on" + (template.EnabledCount == template.CategoryCount ? "" : ", off: "
                + string.Join(", ", settings.Categories.Where(c => !c.Enabled).Select(c => Quoted(c.Category.Name)).Take(20))));
        static string Own(bool? own, bool other) => own is { } on ? OnOff(on) + " (this project's own)" : OnOff(other) + " (as in the settings of every project)";
        Add(AssistantTopics.Settings, $"This project's settings: noise reduction {Own(settings.NoiseReductionOverride, settings.NoiseReductionDefault)}; even volume {Own(settings.LevelVolumeOverride, settings.LevelVolumeDefault)}; "
            + $"automatic composition {Own(settings.CompositionOverride, settings.CompositionDefault)}");
        // Added up here: the model must not.
        var whole = facts.Sources.Sources.SelectMany(s => Visible(facts.Sources, s.Id)).Sum(i => i.DurationMs ?? 0);
        Add(AssistantTopics.Sources, facts.Sources.Sources.Count == 0 ? "Sources: none yet" : $"Sources: {N(facts.Sources.Sources.Count)}" + (whole > 0 ? $", {Time(whole / 1000.0)} in all" : "") + ": " + string.Join("; ", facts.Sources.Sources.Take(12).Select(s =>
        {
            var items = Visible(facts.Sources, s.Id).ToList();
            return $"{Quoted(s.Name)}, {N(items.Count)} {(items.Count == 1 ? "file" : "files")}" + (items.Sum(i => i.DurationMs ?? 0) is > 0 and var ms ? ", " + Time(ms / 1000.0) : "");
        })));
        Add(AssistantTopics.Exports, facts.History.Count == 0 ? "Exports: nothing exported yet" : "Exports, latest first: "
            + string.Join("; ", facts.History.Take(4).Select(h => $"{Quoted(h.ProfileName)}, {(h.VoiceName is { } v ? Quoted(v) : "every character")}, {When(facts.Now, h.Utc)}, {N(h.Files)} files"))
            + (When(facts.Now, facts.History[0].Utc) == "today" ? "" : ". Nothing has been exported today"));
        if (facts.Scene.Clip is { Count: > 0 } clip) Add(AssistantTopics.Clip, "The clip open now: " + string.Join("; ", clip));
    }

    /// <summary>M7.4 (D270): Clipper's comparison of what is said in the files, with its figures, for a question about repeated files. Which files repeat and which copy
    /// stays is Clipper's: the model only tells it.</summary>
    static void ToldRepeats(AssistantFacts facts, RepeatsView repeats, Func<long, string> N, Func<string, string> Page, string screen, Action<string, string> Add)
    {
        string Name(Guid id) => Quoted(facts.Item(id)?.Name ?? "");
        var s = repeats.Summary;
        Add(AssistantTopics.Repeats, $"Repeated files: Clipper compares what is said in each file (runs of five words), never by its name or its audio; {N(s.Compared)} files compared"
            + (s.NotTranscribed > 0 ? $", {N(s.NotTranscribed)} not transcribed yet, so not compared" : "") + (s.LittleSaid > 0 ? $", {N(s.LittleSaid)} with too little said to compare (music, a short clip)" : "")
            + ". Another dubbing of an episode is never found, since its words are other" + (s.Languages.Count > 1 ? $"; this project has files in {N(s.Languages.Count)} languages" : ""));
        var pairs = repeats.Pairs.Where(p => p.Kind != TextRepeats.Kind.Parts).ToList();
        string Left(Guid file, Guid other) => repeats.LeftOver.TryGetValue(file, out var kept) && kept == other ? $", Clipper would leave out {Name(file)} and keep {Name(other)}" : "";
        Add(AssistantTopics.Repeats, pairs.Count == 0 ? "No file says the same as another." : $"{N(s.Repeated)} files repeat another, and Clipper would leave out {N(s.LeftOver)}: " + string.Join("; ", pairs.Take(12).Select(p =>
            p.Kind == TextRepeats.Kind.Same
                ? $"{Name(p.Shorter)} is the same episode as {Name(p.Longer)} ({N(p.Percent)} % of what one says, the other says too){Left(p.Shorter, p.Longer)}{Left(p.Longer, p.Shorter)}"
                : $"{Name(p.Shorter)} is inside {Name(p.Longer)} ({N(p.Percent)} % of it){Left(p.Shorter, p.Longer)}")) + (pairs.Count > 12 ? $"; and {N(pairs.Count - 12)} more pairs" : ""));
        var parts = repeats.Pairs.Where(p => p.Kind == TextRepeats.Kind.Parts).ToList();
        if (parts.Count > 0)
            Add(AssistantTopics.Repeats, "Files that only share some parts, such as a recap, a clip show or a trailer; they are never left over: "
                + string.Join("; ", parts.Take(6).Select(p => $"{Name(p.Shorter)} with {Name(p.Longer)} ({N(p.Percent)} %)")) + (parts.Count > 6 ? $"; and {N(parts.Count - 6)} more" : ""));
        var excluded = facts.Sources.Items.Where(i => i.Excluded && i.State != SourceItemState.Duplicate).ToList();
        if (excluded.Count > 0) Add(AssistantTopics.Repeats, $"Excluded from the project already: {N(excluded.Count)}: " + string.Join(", ", excluded.Take(8).Select(i => Quoted(i.Name))));
        Add(AssistantTopics.Repeats, $"Excluding a file is undone by including it again. It keeps its phrases and its clips: the clips it already gave stay in {Page(AssistantPages.Library)} and are exported as before; "
            + $"«{ScreenNames.Current.Text(screen, "Sources.Bulk.Remove")}» in {Page(AssistantPages.Sources)} is what removes them");
    }

    static string RunsOn => OperatingSystem.IsWindows() ? "Windows" : "Linux";

    static string RunWords(ExtractionDto e, int left) => (e.Run switch
    {
        ExtractionRun.Paused => "paused by the person" + (left > 0 ? ", with files left" : ""),
        ExtractionRun.Running when left > 0 => "running now",
        ExtractionRun.Running => "finished, nothing left",
        _ when e.Extracted > 0 => left > 0 ? "stopped, with files left" : "finished, nothing left",
        _ => "not started",
    }) + (e.WorkPaused && e.Run != ExtractionRun.Paused ? "; the preparation of the files is paused by the person" : e.SourcesBusy ? "; some files are still being prepared" : "")
        + (e.Blocked is { } blocked ? "; it cannot run: " + BlockedWords(blocked) : "");
}
