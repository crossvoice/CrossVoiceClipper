using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

public sealed class AssistantOptions
{
    /// <summary>How long a model loaded only for a question stays in memory after the last one; it also goes when the panel closes.</summary>
    public TimeSpan IdleRelease { get; init; } = TimeSpan.FromMinutes(10);
    /// <summary>The language model's side of the assistant (tests use a fake).</summary>
    internal IAssistantModel? Model { get; init; }
    /// <summary>What the active model may do, in place of what was measured of it (tests).</summary>
    internal string? Ability { get; init; }
    /// <summary>Whether the active model converses, in place of what was measured of it (tests).</summary>
    internal bool? Converses { get; init; }
    /// <summary>M6.2: the wikis Clipper may read, in place of the ones it ships with (tests: a fake wiki on this PC).</summary>
    internal IReadOnlyList<WikiSite>? Wikis { get; init; }
    /// <summary>M6.2, tests only: the fake wiki on this PC may be read, over http.</summary>
    internal bool WikiLoopback { get; init; }
    /// <summary>M6.2, tests only: a shorter wait for a wiki than 10 s.</summary>
    internal TimeSpan? WikiTimeout { get; init; }
    /// <summary>D283, tests only: any other wiki by its host may be read with a test's own list too (the list that ships always may).</summary>
    internal bool AnyWiki { get; init; }
    /// <summary>D283: Wikidata's API, Steam's store and Steam's Community (tests: the fake server on this PC).</summary>
    internal string WikidataApi { get; init; } = "https://www.wikidata.org/w/api.php";
    /// <summary>D292, tests only: whether the active model reads images (<see cref="AssistantImageStates"/>), in place of its catalog and its image reader on disk.</summary>
    internal string? Images { get; init; }
    internal string SteamStore { get; init; } = "https://store.steampowered.com";
    internal string SteamCommunity { get; init; } = "https://steamcommunity.com";
    /// <summary>M9.2: GitHub's API; a test's own on this PC.</summary>
    internal string GitHubApi { get; init; } = "https://api.github.com";
}

/// <summary>M8 with M7.2, the assistant (D255, D256; Technical Architecture §36): one conversation per client, kept in memory until «+» or
/// until Clipper closes. A question goes to the language model with Clipper's own summary of where I am (<see cref="BuildFacts"/>) and comes back
/// as a topic, commands or a reason it cannot (<see cref="AssistantLanguage"/>). A command becomes an action Clipper checks, words and does
/// (ClipperEngine.AssistantActions); anything else is answered by a second request, in the model's own words (M7.1, ClipperEngine.AssistantTalk).</summary>
public sealed partial class ClipperEngine
{
    /// <summary>What a language model was measured to be able to do (reports/M8-MEASUREMENT-20261221.md).</summary>
    internal static class AssistantAbility
    {
        /// <summary>It misses the bars for actions, so it only answers.</summary>
        public const string Answers = "answers";
        /// <summary>Not measured (an imported model): every action waits on its card.</summary>
        public const string Asks = "asks";
        /// <summary>It meets every bar, so what «Deshacer» takes back can go by itself.</summary>
        public const string Alone = "alone";
    }

    const string AssistantModeKey = "assistant_mode";
    /// <summary>Conversations kept at once: one per window or tab, with room for tabs that went away.</summary>
    const int AssistantConversations = 12;
    /// <summary>The questions a conversation keeps, on the screen and for the ones after them (D297); what the model is given of them depends on its context
    /// (<see cref="AssistantMemory"/>).</summary>
    const int AssistantTurns = 200;
    /// <summary>Earlier exchanges the first request is given, as it was measured (M8, I4); the answer itself is written with the whole conversation (D297).</summary>
    internal static int AssistantEarlier { get; set; } = 3;

    IAssistantModel _assistant = null!;
    AssistantOptions _assistantOptions = new();
    /// <summary>The turn in front of the language model, for its every use.</summary>
    readonly LlmTurn _llmTurn = new();
    /// <summary>The request running is a question's: a load it causes is the assistant's.</summary>
    readonly AsyncLocal<bool> _question = new();
    /// <summary>Whether this work counts as a person's before the language model, for a test.</summary>
    internal bool AsksForAPerson => _question.Value || _userLlm.Value;
    /// <summary>The loaded model was loaded for a question and nothing else has used it since.</summary>
    volatile bool _questionLoadedLlm;
    long _questionUsed;
    int _questions;
    bool AssistantAnswering => Volatile.Read(ref _questions) > 0;

    /// <summary>Guards the conversations; never held while the Engine's lock is taken.</summary>
    readonly object _assistantSync = new();
    readonly Dictionary<Guid, AssistantTalk> _talks = [];
    /// <summary>The windows and tabs with the assistant's panel open.</summary>
    readonly HashSet<string> _assistantOpen = new(StringComparer.Ordinal);
    readonly CancellationTokenSource _assistantStop = new();
    int _assistantFollowing;
    long _assistantRaised;
    bool _assistantRaiseLater;

    sealed class AssistantTalk(Guid id)
    {
        public readonly Guid Id = id;
        public readonly List<AssistantAsked> Turns = [];
        public CancellationTokenSource? Answering;
        /// <summary>The language I asked to be answered in, if I did; otherwise each question is answered in its own.</summary>
        public string? Language;
        public long Used = Environment.TickCount64;
    }

    /// <summary>A question of a conversation. <see cref="Blocks"/> holds what is shown, in order; a card inside it changes as it is used.</summary>
    sealed class AssistantAsked(Guid? project, string? projectName, string question, string? pasted, string language, DateTimeOffset utc, IReadOnlyList<KeptImage>? images = null)
    {
        public readonly string Language = language;
        /// <summary>The language Clipper's own texts of the answer are in (cards, buttons, notes, figures and the guide's sections): the answer's, or the screen's when Qwen 3.5 4B
        /// answers in English a message in another language (D296).</summary>
        public string Shown { get; init; } = language;
        /// <summary>The language the message is written in; for one that does not tell («ok»), the earlier message's, or the screen's (D296).</summary>
        public string WrittenIn { get; init; } = language;
        /// <summary>I4: the line that says that the active model does not answer in the language the message asked for or was written in (D288, D296); null when it does,
        /// or when the turn before already said so.</summary>
        public AssistantTextDto? NotYet;
        /// <summary>I4: the language the message asked for or was written in, before the assistant's own (<see cref="Language"/>).</summary>
        public string? Wanted;
        /// <summary>The images asked with it, in order (D292); none for most questions.</summary>
        public readonly IReadOnlyList<KeptImage> Images = images ?? [];
        /// <summary>The model's zooms on them, for the diagnostics.</summary>
        public int Zooms;
        /// <summary>The longer text that goes with the question (M6.1), or null.</summary>
        public readonly string? Pasted = pasted;
        public readonly int PastedLines = LinesOf(pasted);
        /// <summary>The question as the model reads it.</summary>
        public readonly string Asked = AskedWith(question, pasted);
        public readonly Guid Id = Guid.NewGuid();
        public readonly Guid? Project = project;
        public readonly string? ProjectName = projectName;
        public readonly string Question = question;
        public readonly DateTimeOffset Utc = utc;
        public AssistantTurnState State = AssistantTurnState.Answering;
        /// <summary>The model is on this question now: what is left is the answer.</summary>
        public volatile bool Mine;
        public List<AssistantPiece> Blocks = [];
        public string? ErrorReason;
        public AssistantPlaceDto? Go;
        /// <summary>What was answered, as the model is told of it in the next question; a card's steps are told as they are then.</summary>
        public string Told = "";
        /// <summary>D297: how the search on the internet made for it ended (the template, the answer with its pages, nothing, or what it asked me), as a later search is told; null without
        /// one.</summary>
        public string? Searched;
        /// <summary>D297: the first request was told of something said with another project open, so nothing goes by itself because of this message.</summary>
        public bool Elsewhere;
        /// <summary>M7.1: what the guide's search found for it, shown while the model loads or waits (199) until there is an answer.</summary>
        public AssistantGuideDto? Found;
        public bool FoundShown;
        /// <summary>How many times its answer has grown; above 0 it is being written.</summary>
        public volatile int Written;
        /// <summary>M6.1: a list is being read into categories.</summary>
        public volatile bool Listing;
        /// <summary>M7.4: it was about repeated files, so «exclúyelos» after it means them.</summary>
        public bool AboutRepeats;
        /// <summary>D298: the rules about files' names it asked or ordered about, so «exclúyelo» after it means the files Clipper finds with them; null when it was about none.</summary>
        public IReadOnlyList<FileRule>? Files;
        /// <summary>D298: Clipper's own look at those files, which goes with the question to the model that answers it; empty for the rest.</summary>
        public string FilesTold = "";
        /// <summary>D298, for the measurement: what its requests about an order wrote.</summary>
        public string? Decided, FilesAgain;
        /// <summary>M7.4: what is added to the answer before it is shown whole, so it never shows without it (Clipper's card of repeated files).</summary>
        public Func<List<AssistantPiece>, List<AssistantPiece>>? Finishing;
        /// <summary>M9.3: the looks its answer took, kept to go on from where they were; null for an answer that took none.</summary>
        public LookWork? Look;
        /// <summary>D292: the same of an answer with images, whose looks do not wait: the model's words before and after what Clipper takes out; for the measurement.</summary>
        public string? LookDraft, LookShown;
        /// <summary>Each tool it called for it.</summary>
        public IReadOnlyList<string>? LookCalls;
    }

    static List<AssistantPiece> Finishing(AssistantAsked turn, List<AssistantPiece> blocks) => turn.Finishing?.Invoke(blocks) ?? blocks;

    /// <summary>An earlier question as a later answer is told of it: with the start of the text pasted with it; one with images says how many, which are not shown again.</summary>
    static string AskedLater(AssistantAsked turn) => turn.Images.Count > 0 ? WithImages(turn) : turn.Asked;

    /// <summary>D297: the same for a search on the internet, which reads what I wrote and never a text I pasted.</summary>
    static string WrittenLater(AssistantAsked turn) => turn.Images.Count > 0 ? WithImages(turn)
        : turn.Pasted is null ? turn.Question : $"{(turn.Question.Length > 0 ? turn.Question + " " : "")}[with a pasted text of {turn.PastedLines} lines, not shown to you]";

    static string WithImages(AssistantAsked turn) =>
        $"{(turn.Question.Length > 0 ? turn.Question + " " : "")}[with {turn.Images.Count} image{(turn.Images.Count == 1 ? "" : "s")}, not shown again]";

    /// <summary>D297: the project an earlier question was asked in when it is not the one of this question («» for none); null when it is the same.</summary>
    static string? ElsewhereOf(AssistantAsked then, AssistantAsked now) => then.Project == now.Project ? null : then.ProjectName ?? "";

    static int LinesOf(string? pasted) => pasted?.Split('\n').Count(l => l.Trim().Length > 0) ?? 0;

    /// <summary>A question with the start of the text pasted with it (M6.1), within what a question can be: what it is for is decided with that much, and the first request's instructions
    /// and room stay as they were measured.</summary>
    internal static string AskedWith(string question, string? pasted)
    {
        if (pasted is null) return question;
        var head = (question.Length > 0 ? question + "\n\n" : "") + $"[They pasted a text with it, {LinesOf(pasted)} lines:]\n";
        var room = AssistantLanguage.QuestionMaxChars - head.Length;
        return room < 40 ? question : head + (pasted.Length <= room ? pasted : pasted[..(room - 1)].TrimEnd() + "…");
    }

    /// <summary>A block, or the card, the draft or the wiki requests in its place. A draft is shown as it is now, and only in the last answer that has it.</summary>
    sealed record AssistantPiece(AssistantBlockDto? Block, AssistantCard? Card = null, Guid? Draft = null, Guid? Web = null);

    void InitializeAssistant(EngineOptions options)
    {
        _assistantOptions = options.Assistant;
        _assistant = options.Assistant.Model ?? new LlmAssistant(LlmEndpointAsync, _llmTurn, () => _llmContext);
        InitializeWeb(options.Assistant);
        ReadDraft();
    }

    // ------------------------------------------------------------------ the permission (198)

    /// <summary>What the active model may do: Qwen4 IQ2_M met every bar of the measurement, also as a file imported by hand; the 4B missed the
    /// ones for actions; any other was not measured.</summary>
    string AssistantAbilityNow()
    {
        if (_assistantOptions.Ability is { } fixedAbility) return fixedAbility;
        var id = ActiveLlmId();
        if (id == PreviousRecommendedLlm) return AssistantAbility.Answers;
        if (id == "qwen4-35b-a3b-ud-iq2_m") return AssistantAbility.Alone;
        return _app.ListImportedLlms().FirstOrDefault(l => l.Id == id) is { } imported && imported.FileName.StartsWith("Qwen4-35B-A3B-UD-IQ2_M", StringComparison.OrdinalIgnoreCase)
            ? AssistantAbility.Alone : AssistantAbility.Asks;
    }

    /// <summary>M7.1: whether the active model writes its own answers. The 4B says too many things that are not so (reports/M7.1-MEASUREMENT-20261221.md): with it, Clipper shows the
    /// guide's sections and its own figures, over M8's short words.</summary>
    bool AssistantConverses() => _assistantOptions.Converses ?? ActiveLlmId() != PreviousRecommendedLlm;

    /// <summary>In which languages the active model answers (D296), by what was measured of it: the recommended one in the message's, the 4B in Spanish and English, and one that
    /// was not measured as before the measurement.</summary>
    AssistantSpeech AssistantSpeechNow() => AssistantAbilityNow() switch
    {
        AssistantAbility.Alone => AssistantSpeech.Every,
        AssistantAbility.Answers => AssistantSpeech.Two,
        _ => AssistantSpeech.Asked,
    };

    static IReadOnlyList<string> ModesFor(string ability) => ability switch
    {
        AssistantAbility.Answers => [AssistantModes.Off],
        AssistantAbility.Alone => [AssistantModes.Off, AssistantModes.Ask, AssistantModes.Auto],
        _ => [AssistantModes.Off, AssistantModes.Ask],
    };

    /// <summary>The permission in force: the one chosen, or the nearest one the active model can have.</summary>
    string AssistantModeNow(string ability)
    {
        var chosen = _app.Get(AssistantModeKey) ?? AssistantModes.Ask;
        var modes = ModesFor(ability);
        return modes.Contains(chosen) ? chosen : modes[^1];
    }

    public AssistantDto GetAssistant()
    {
        var ability = AssistantAbilityNow();
        return new AssistantDto(AssistantModeNow(ability), ModesFor(ability), ActiveModelOrNull(), AssistantBlocked(), AssistantLanguage.QuestionMaxChars, DraftRules.SourceMaxChars,
            AssistantInternetNow(ability), InternetModesFor(ability), ImagesNow());
    }

    string? AssistantBlocked()
    {
        if (_assistant is LlmAssistant && ListLlms().FirstOrDefault(l => l.Active)?.State != PackageState.Ready) return "noModels";
        return LlmFailureReason is { } reason ? reason switch { "unsupported" => "llmUnsupported", "memory" => "llmMemory", _ => "llmFailed" } : null;
    }

    public AssistantDto SetAssistantMode(string mode)
    {
        if (!ModesFor(AssistantAbilityNow()).Contains(mode)) throw new ClipperException(ErrorCodes.InvalidRequest, "assistant mode " + mode);
        _app.Set((AssistantModeKey, mode));
        RaiseAssistant(null);
        return GetAssistant();
    }

    // ------------------------------------------------------------------ the panel

    /// <summary>A window or a tab opened the panel; the model a question loads stays while one is open, up to the idle time.</summary>
    public void OpenAssistant(string holder)
    {
        lock (_assistantSync) _assistantOpen.Add(holder);
    }

    /// <summary>The panel closed: with none open, a model loaded only for questions leaves the memory at once.</summary>
    public void CloseAssistant(string holder)
    {
        lock (_assistantSync) if (!_assistantOpen.Remove(holder) || _assistantOpen.Count > 0) return;
        _ = Task.Run(() => ReleaseQuestionLlmAsync(closed: true));
    }

    /// <summary>Releases the model a question loaded, once nobody uses it: at once when the panel is closed, otherwise after the idle time.</summary>
    async Task ReleaseQuestionLlmAsync(bool closed)
    {
        try
        {
            if (!_questionLoadedLlm || Volatile.Read(ref _userLlmRequests) > 0 || _llmTurn.Busy) return;
            if (closed)
            {
                lock (_assistantSync) if (_assistantOpen.Count > 0) return;
            }
            else if (Environment.TickCount64 - Interlocked.Read(ref _questionUsed) < (long)_assistantOptions.IdleRelease.TotalMilliseconds - 50) return;
            await ReleaseLlmCoreAsync().ConfigureAwait(false);
        }
        catch (Exception ex) { SafeLog(DiagnosticLevels.Warning, ErrorCodes.Unexpected, null, ex.ToString()); }
    }

    /// <summary>Runs a question's request as mine, not the queue's: the queue does not release the model meanwhile, and a load it causes is
    /// released some time after the last question.</summary>
    async Task AsQuestionAsync(Func<Task> body)
    {
        Interlocked.Increment(ref _userLlmRequests);
        (_userLlm.Value, _question.Value) = (true, true);
        try { await body().ConfigureAwait(false); }
        finally
        {
            (_userLlm.Value, _question.Value) = (false, false);
            Interlocked.Decrement(ref _userLlmRequests);
            Interlocked.Exchange(ref _questionUsed, Environment.TickCount64);
        }
    }

    /// <summary>What the real model does before it asks, for a test whose model is a fake: its endpoint, loaded for a question.</summary>
    internal Task LoadLlmForQuestionTests(CancellationToken cancellation) => LlmEndpointAsync(cancellation);

    void StopAssistant()
    {
        try { _assistantStop.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    // ------------------------------------------------------------------ conversations

    AssistantTalk TalkOf(Guid id)
    {
        // Called inside _assistantSync.
        if (!_talks.TryGetValue(id, out var talk))
        {
            foreach (var old in _talks.Values.Where(t => t.Answering is null && !t.Turns.Any(Following)).OrderBy(t => t.Used)
                         .Take(Math.Max(0, _talks.Count + 1 - AssistantConversations)).ToList())
                _talks.Remove(old.Id);
            _talks[id] = talk = new AssistantTalk(id);
        }
        talk.Used = Environment.TickCount64;
        return talk;
    }

    static bool Following(AssistantAsked turn) => turn.Blocks.Any(b => b.Card is { } card && card.Steps.Any(s => s.State == AssistantStepState.Running));

    public AssistantConversationDto GetAssistantConversation(Guid id)
    {
        FollowSteps(id);
        lock (_assistantSync) return WithDraft(id, _talks.GetValueOrDefault(id)) is { } talk ? ConversationDto(talk) : new AssistantConversationDto(id, []);
    }

    /// <summary>«+»: the conversation is forgotten; a question being answered leaves the line, and what an action started goes on.</summary>
    public void ForgetAssistantConversation(Guid id)
    {
        CancellationTokenSource? answering = null;
        lock (_assistantSync)
        {
            if (_talks.Remove(id, out var talk)) answering = talk.Answering;
            _pendingImages.Remove(id);
        }
        Cancel(answering);
        ForgetWebs(id);
        RaiseAssistant(id);
    }

    static void Cancel(CancellationTokenSource? source)
    {
        try { source?.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    /// <summary>The text pasted with a question («Ver»).</summary>
    public AssistantPastedDto GetAssistantPasted(Guid id, Guid turnId)
    {
        lock (_assistantSync)
            return PastedIn(id, turnId) is { } text ? new AssistantPastedDto(text) : throw new ClipperException(ErrorCodes.AssistantGone, "no pasted text " + turnId.ToString("D"));
    }

    // Called inside _assistantSync.
    string? PastedIn(Guid id, Guid turnId) => _talks.GetValueOrDefault(id)?.Turns.FirstOrDefault(t => t.Id == turnId)?.Pasted;

    AssistantConversationDto ConversationDto(AssistantTalk talk)
    {
        var drafted = talk.Turns.LastOrDefault(Shows);
        return new(talk.Id, [.. talk.Turns.Select(t => TurnDto(t, t == drafted ? _draft : null))]);
    }

    // Called inside _assistantSync.
    AssistantTurnDto TurnDto(AssistantAsked turn, TemplateDraft? draft)
    {
        var state = StateNow(turn);
        // The guide's sections go first while the model loads or waits, and stay until there is an answer: also when there is none.
        turn.FoundShown |= state is AssistantTurnState.Loading or AssistantTurnState.Waiting or AssistantTurnState.Failed;
        var blocks = turn.Blocks.Where(b => (b.Draft is not { } id || draft?.Id == id) && (b.Web is not { } web || _webs.ContainsKey(web)))
            .Select(b => b.Card is { } card ? new AssistantBlockDto(Card: CardDto(card)) : b.Draft is not null ? new AssistantBlockDto(Draft: DraftDto(draft!))
                : b.Web is { } web ? new AssistantBlockDto(Web: WebDto(_webs[web])) : b.Block!);
        if (turn.Blocks.Count == 0 && turn is { FoundShown: true, Found: { } found } && state != AssistantTurnState.Listing) blocks = [new AssistantBlockDto(Guide: found)];
        // I4: a language the model does not answer in is said first.
        if (turn.NotYet is { } notYet && blocks.Any()) blocks = blocks.Prepend(new AssistantBlockDto(Text: notYet));
        return new(turn.Id, turn.Project, turn.ProjectName, turn.Question, state, turn.Utc, [.. blocks], turn.ErrorReason, turn.Go, turn.Shown, turn.PastedLines,
            turn.Images.Count == 0 ? null : [.. turn.Images.Select(i => i.Dto())]);
    }

    /// <summary>What a question not answered yet waits for: the model's load, the extraction's request going on, or its own answer.</summary>
    AssistantTurnState StateNow(AssistantAsked turn)
    {
        if (turn.State != AssistantTurnState.Answering) return turn.State;
        if (turn.Written > 0) return AssistantTurnState.Writing;
        if (turn.Listing) return AssistantTurnState.Listing;
        LlmRuntimeState runtime;
        lock (_modelsSync) runtime = _llmState;
        if (runtime == LlmRuntimeState.Loading) return AssistantTurnState.Loading;
        return !turn.Mine && _llmTurn.QueueWorking ? AssistantTurnState.Waiting : AssistantTurnState.Answering;
    }

    void RaiseAssistant(Guid? conversation) => Raise(HostEventKinds.AssistantChanged, ClipperException.Arg("conversation", conversation?.ToString("D") ?? ""));

    /// <summary>While a step of a card runs, what moves it (the extraction, an export, the clips) moves the conversation too, once a second.</summary>
    void FollowEvents(string kind)
    {
        if (Volatile.Read(ref _assistantFollowing) == 0 || kind is not (HostEventKinds.ExtractionChanged or HostEventKinds.ExtractionProgress or HostEventKinds.ClipsChanged
            or HostEventKinds.ExportProgress or HostEventKinds.ExportsChanged)) return;
        lock (_assistantSync)
        {
            if (_assistantRaiseLater) return;
            _assistantRaiseLater = true;
        }
        var wait = Math.Max(30, 1000 - (Environment.TickCount64 - Interlocked.Read(ref _assistantRaised)));
        _ = Task.Delay(TimeSpan.FromMilliseconds(wait)).ContinueWith(_ =>
        {
            lock (_assistantSync) _assistantRaiseLater = false;
            Interlocked.Exchange(ref _assistantRaised, Environment.TickCount64);
            RaiseAssistant(null);
        }, TaskScheduler.Default);
    }

    // ------------------------------------------------------------------ a question

    /// <summary>Asks: the question joins the conversation at once, and its answer arrives with events. One at a time in each conversation.</summary>
    public AssistantConversationDto AskAssistant(Guid id, AssistantAskRequest request)
    {
        var question = (request.Question ?? "").Trim();
        var pasted = request.Pasted?.Replace("\r\n", "\n").Trim();
        if (request.PastedOf is { } earlier) lock (_assistantSync) pasted ??= PastedIn(id, earlier);
        if (string.IsNullOrEmpty(pasted)) pasted = null;
        var imageIds = request.Images ?? [];
        if (question.Length == 0 && pasted is null && imageIds.Count == 0) throw AssistantRefused("empty");
        CheckImages(imageIds.Count, pasted);
        if (question.Length > AssistantLanguage.QuestionMaxChars) throw AssistantRefused("long");
        if (pasted?.Length > DraftRules.SourceMaxChars) throw AssistantRefused("pasted");
        string? name = null;
        if (request.ProjectId is { } project)
            lock (_sync) name = Readable(Find(RequireRoot(), project)).Record!.Name;
        var stop = CancellationTokenSource.CreateLinkedTokenSource(_assistantStop.Token);
        AssistantTalk talk;
        AssistantAsked turn;
        WebWork? asked;
        lock (_assistantSync)
        {
            talk = TalkOf(id);
            if (talk.Answering is not null)
            {
                stop.Dispose();
                throw AssistantRefused("busy");
            }
            List<KeptImage> images;
            try { images = TakeImages(id, imageIds); }
            catch (ClipperException)
            {
                stop.Dispose();
                throw;
            }
            // Its own language (D262); one that does not tell («ok») follows the conversation, and the first one the interface. I4: among the 30, answered in
            // it as far as the active model does (D296); in English with a line that says so otherwise.
            var screen = ScreenLanguageNow();
            var last = talk.Turns.LastOrDefault();
            talk.Language = AssistantTongue.Asked(question, out _, screen) ?? talk.Language;
            var told = AssistantTongue.Of(question, screen);
            var speech = AssistantSpeechNow();
            // One asked for earlier that this model does not answer in (D296) waits for one that does: meanwhile each message goes by its own.
            var kept = talk.Language is { } before && (AssistantTongue.Asked(question, out _, screen) is not null || AssistantTongue.Answerable(before, speech, screen, asked: true) == before)
                ? before : null;
            var wanted = kept ?? told ?? last?.Wanted ?? screen;
            var spoken = AssistantTongue.Answerable(wanted, speech, screen, asked: kept is not null);
            turn = new AssistantAsked(request.ProjectId, name, question, pasted, spoken, _time.GetUtcNow(), images)
            {
                Wanted = wanted,
                WrittenIn = told ?? last?.WrittenIn ?? screen,
                Shown = spoken != wanted && speech == AssistantSpeech.Two ? screen : spoken,
                NotYet = spoken != wanted && !(last?.Wanted == wanted && last.Language != wanted) ? NotYetText(wanted) : null,
            };
            turn.Found = FoundInGuide(question, last?.Question, turn.Shown);
            talk.Turns.Add(turn);
            if (talk.Turns.Count > AssistantTurns) talk.Turns.RemoveAt(0);
            talk.Answering = stop;
            asked = AskingIn(talk);
        }
        Interlocked.Increment(ref _questions);
        if (turn.Images.Count > 0) _ = Task.Run(() => ShrinkEarlierImages(id, turn));
        _ = Task.Run(() => AnswerAsync(talk, turn, request, asked, stop));
        // M6.2: what wiki requests a conversation left behind, or a turn too old, go.
        PruneWebs();
        RaiseAssistant(id);
        return GetAssistantConversation(id);
    }

    static ClipperException AssistantRefused(string reason) => new(ErrorCodes.AssistantNotReady, reason, ClipperException.Arg("reason", reason));

    /// <summary>«Cancelar»: a question that waits leaves the line, and one being answered stops. «Parar» of one
    /// being written keeps what it had written.</summary>
    public AssistantConversationDto CancelAssistant(Guid id)
    {
        CancellationTokenSource? answering = null;
        lock (_assistantSync) if (_talks.TryGetValue(id, out var talk)) answering = talk.Answering;
        Cancel(answering);
        return GetAssistantConversation(id);
    }

    /// <summary>The search of this conversation that asked me something and waits for my message; of two, the one of the later message. Called inside _assistantSync.</summary>
    WebWork? AskingIn(AssistantTalk talk) =>
        _webs.Values.Where(w => w.Conversation == talk.Id && w is { Waiting: WebWork.Reply, Ended: false }).MaxBy(w => talk.Turns.IndexOf(w.Turn));

    /// <summary><paramref name="asked"/> is the search that had asked me something when I wrote this: only then does a message about something else end it.</summary>
    async Task AnswerAsync(AssistantTalk talk, AssistantAsked turn, AssistantAskRequest request, WebWork? asked, CancellationTokenSource stop)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var token = stop.Token;
        var outcome = "error";
        var tokens = 0;
        // D297: a search of this conversation that asked me something («¿De qué juego?») and waits for this message.
        WebWork? asking = null;
        using var ended = new CancellationTokenSource();
        try
        {
            // Asking again after a load that failed tries it again, as «Extraer» does (s8.1).
            _llmFailure = null;
            var withImages = turn.Images.Count > 0;
            if (turn.Pasted is null && !withImages && AssistantTongue.Asked(turn.Question, out var only, ScreenLanguageNow()) is { } tongue && only)
            {
                AnswerTongue(turn, turn.Language);
                outcome = "Language";
                return;
            }
            if (AssistantBlocked() == "noModels")
            {
                // Without a model there is still the guide (199).
                List<AssistantPiece> without = [new(new AssistantBlockDto(NoModel: true))];
                if (turn.Found is { } guide) without.Insert(0, new(new AssistantBlockDto(Guide: guide)));
                Finish(turn, without);
                outcome = "noModels";
                return;
            }
            _ = WatchStateAsync(talk.Id, turn, ended.Token);
            List<AssistantExchange> earlier = [], talked = [];
            List<AssistantAsked> here = [];
            AssistantAsked? last = null;
            // What was said before, as it is now: while this one waits for the model, a search made for an earlier message can end, or ask me something.
            void Remember()
            {
                lock (_assistantSync)
                {
                    // D297: the whole conversation, whatever project each question was about; the model is told which when it is another one.
                    var before = talk.Turns.Where(t => t != turn && t.Asked.Length + t.Images.Count > 0).ToList();
                    last = before.LastOrDefault(t => t.State == AssistantTurnState.Done);
                    // The first request reads questions in words, as measured: one of images alone is not told to it. One stopped while it was being written counts for what it had written.
                    earlier = [.. before.Where(t => t.Question.Length > 0 && (t.State == AssistantTurnState.Done || t.State == AssistantTurnState.Cancelled && t.Told.Length > 0))
                        .Select(t => new AssistantExchange(t.Question, ToldNow(t), ElsewhereOf(t, turn))).Where(t => t.Answer.Length > 0).TakeLast(AssistantEarlier)];
                    talked = [.. before.Select(t => new AssistantExchange(AskedLater(t), TalkedNow(t), ElsewhereOf(t, turn), t.Images.Count > 0 ? WithImages(t) : t.Question, t.State == AssistantTurnState.Done))
                        .Where(t => t.Answer.Length > 0)];
                    turn.Elsewhere = earlier.Any(e => e.Elsewhere is not null);
                    // D298: the last questions, as far as the first request is told of them, while they were about this project.
                    here = [.. before.Where(t => t.State == AssistantTurnState.Done).TakeLast(AssistantEarlier).Reverse().TakeWhile(t => t.Project == turn.Project)];
                }
            }
            WebWork? Asking()
            {
                lock (_assistantSync) return AskingIn(talk);
            }
            Remember();
            asking = asked;
            // «Exclúyelos» is about the files listed just before, in this project.
            var afterRepeats = last is { AboutRepeats: true } && last.Project == turn.Project;
            var facts = BuildFacts(turn.Project, request.Page, request.ClipId, turn.Asked, turn.Language, request.Browser);
            // M7.4 (D270): repeated files are told by the message's words, not by the model. An order to exclude them is Clipper's card at once, without the model.
            var repeats = turn.Pasted is null && !withImages && turn.Project is not null ? AssistantRepeatWords.Of(turn.Question, afterRepeats, AssistantTongue.Of(turn.Question, turn.Shown)) : AssistantRepeatWords.Ask.None;
            if (repeats == AssistantRepeatWords.Ask.Order)
            {
                outcome = "Repeats";
                turn.AboutRepeats = true;
                await ProposeActionsAsync(turn, facts, [new AssistantCommand(AssistantVerbs.ExcludeRepeats, new Dictionary<string, string>(), new HashSet<string>())]).ConfigureAwait(false);
                return;
            }
            AssistantReply? reply = null;
            AssistantTextDto? unsure = null;
            await AsQuestionAsync(async () =>
            {
                // D295: the model's load, or its start again, brings the image reader.
                _vision.Value = withImages;
                // Both requests under one turn, so the extraction does not get in between.
                using var held = await _assistant.EnterAsync(token).ConfigureAwait(false);
                turn.Mine = true;
                RaiseAssistant(talk.Id);
                Remember();
                // D292: an image alone is a question, never an action, and never a draft's change.
                if (withImages && turn.Question.Length == 0)
                {
                    outcome = "Images";
                    tokens += await ImagesAsync(talk, turn, facts, talked, false, token).ConfigureAwait(false);
                    return;
                }
                // D297: «Mordhau», after its «¿De qué juego?»: the same search goes on, with what I let it do.
                var replies = !withImages && turn.Pasted is null;
                var waiting = Asking();
                if (replies && waiting is not null && await GoesOnAsync(waiting.Turn, turn, token).ConfigureAwait(false) && ReplyWeb(turn, waiting))
                {
                    outcome = "Web";
                    return;
                }
                if (!withImages && await ChangeInWordsAsync(talk, turn, token).ConfigureAwait(false))
                {
                    outcome = "Draft";
                    return;
                }
                var converses = AssistantConverses();
                var decided = await _assistant.AskAsync(facts.Scene with { Earlier = earlier }, turn.Asked, !converses, token).ConfigureAwait(false);
                tokens = decided.PromptTokens;
                turn.Decided = decided.Content;
                reply = AssistantLanguage.Read(decided.Content, facts.Scene.Language)
                    ?? throw new ClipperException(ErrorCodes.AssistantFailed, "unreadable answer", ClipperException.Arg("reason", "unreadable"));
                // A question about repeated files is answered from Clipper's comparison, whatever topic the first request chose, and also when it said it cannot:
                // M8's table knows nothing of repeated files. An action it proposes is left as it is.
                if (repeats == AssistantRepeatWords.Ask.Question && reply.Kind != AssistantReplyKind.Do)
                {
                    reply = reply with { Kind = AssistantReplyKind.About, Topic = AssistantTopics.Repeats, Reason = null, Page = null };
                    turn.AboutRepeats = true;
                    // M7.4 (215 A): the answer comes with Clipper's card to exclude what is left over.
                    turn.Finishing = blocks => WithRepeats(blocks, facts);
                }
                var asked = AssistantLanguage.AskedIn(decided.Content);
                // D298: an order about files that it understood and then wrote wrong, and «exclúyelo» about the ones just found.
                if (repeats == AssistantRepeatWords.Ask.None) (reply, unsure) = await OnFilesAsync(turn, facts, reply, asked, here, token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                outcome = reply.Kind.ToString();
                // M9.6 (D303): an order about files told apart by something their names do not say (how long they are, their language…) is looked for in the project, and so is one whose rule finds none.
                var measured = reply.Kind == AssistantReplyKind.Do && !withImages && turn.Pasted is null && converses && LooksFor() && NeedsLook(facts, reply.Commands, asked, turn, here);
                if (reply.Kind == AssistantReplyKind.Do && !measured)
                {
                    // M9.5: a category added without a suggestion of Clipper's that fits it gets its texts now, while the model is here.
                    var commands = Deleting(reply.Commands, asked);
                    if (AssistantModeNow(AssistantAbilityNow()) != AssistantModes.Off) commands = await WithTextsAsync(facts, commands, turn, token).ConfigureAwait(false);
                    reply = reply with { Commands = commands };
                    return;
                }
                // D292: anything else is answered with the images; what the words would search in the wikis is answered with them too, and says that searches go
                // without images.
                if (withImages)
                {
                    outcome = "Images";
                    var web = reply.Kind == AssistantReplyKind.Cannot && AssistantWebWords.Of(turn.Question, reply.Reason, AssistantTongue.Of(turn.Question, turn.Shown));
                    tokens += await ImagesAsync(talk, turn, facts, talked, web, token).ConfigureAwait(false);
                    return;
                }
                // M6.2 (D272): a template's lines from a wiki, told by the message's words; the weather or a download keep their answer.
                var webbed = turn.Pasted is null && reply.Kind == AssistantReplyKind.Cannot && AssistantWebWords.Of(turn.Question, reply.Reason, AssistantTongue.Of(turn.Question, turn.Shown));
                // D297: what the first request cannot place may go on with the search before it: «¿y las del herrero?», or «de Mordhau», written while the search was still about to ask
                // which game (it asks once it has let go of the model, which this message was waiting for).
                var onward = false;
                if (replies && waiting is null && last?.Searched is not null && (reply.Kind == AssistantReplyKind.Cannot || reply.Topic == AssistantTopics.Other)
                    && (!webbed || Asking() is not null))
                {
                    onward = await GoesOnAsync(last, turn, token).ConfigureAwait(false);
                    if (onward && Asking() is { } late && ReplyWeb(turn, late))
                    {
                        outcome = "Web";
                        return;
                    }
                }
                if (webbed || onward)
                {
                    outcome = "Web";
                    // M9.2: what goes on with a search goes on with what it was about; a question about a series is answered fact by fact, with the page of each.
                    var purpose = webbed ? null : PurposeOf(last!);
                    purpose ??= LooksFor() ? WebFacts.PurposeOf((await _assistant.FillAsync(WebFacts.PurposeForm(turn.Question), token).ConfigureAwait(false)).Content) : WebPurposes.Lines;
                    await WebAsync(talk, turn, purpose, token).ConfigureAwait(false);
                    return;
                }
                // One category asked for in a line is for the template they have, not a template of its own: the model that looks orders it.
                if (reply.Reason == AssistantReasons.PastedList && !(converses && LooksFor() && await OnlyOneAsync(turn, facts, token).ConfigureAwait(false)))
                {
                    outcome = "List";
                    await ListAsync(turn, token).ConfigureAwait(false);
                    return;
                }
                // M7.3 (D276): a model that converses, with the context set D's questions needed, looks at the project by itself.
                if (converses && LooksFor())
                {
                    outcome = "Looked";
                    tokens += await LookAsync(talk, turn, facts, talked, token).ConfigureAwait(false);
                }
                else if (converses) tokens += (await TalkAsync(turn, facts, reply, asked, talked, token).ConfigureAwait(false)).PromptTokens;
                else await ShowGuidedAsync(turn, facts, reply, asked, AssistantMemory.Before(talked), token).ConfigureAwait(false);
            }).ConfigureAwait(false);
            if (reply?.Kind == AssistantReplyKind.Do && turn.Look is null) await ProposeActionsAsync(turn, facts, reply.Commands, unsure).ConfigureAwait(false);
            else await AfterLooksAsync(talk, turn, token).ConfigureAwait(false);
        }
        catch (Exception ex) { outcome = TurnFailed(turn, ex); }
        finally
        {
            ended.Cancel();
            // The conversation takes the next message whatever happens to the search that waited.
            try { if (asking is not null) LeaveUnanswered(asking, turn); }
            catch (Exception ex) { SafeLog(DiagnosticLevels.Error, (ex as ClipperException)?.Code ?? ErrorCodes.Unexpected, null, ex.ToString()); }
            TurnEnded(talk, turn, stop, outcome, watch.Elapsed, tokens);
        }
    }

    /// <summary>A question stopped or that failed, with why; what the log says of it.</summary>
    string TurnFailed(AssistantAsked turn, Exception ex)
    {
        if (ex is OperationCanceledException)
        {
            lock (_assistantSync) turn.State = AssistantTurnState.Cancelled;
            return "cancelled";
        }
        var typed = ex as ClipperException;
        if (typed?.Code is ErrorCodes.AssistantFailed or ErrorCodes.ModelsLlmLoadFailed) SafeLog(DiagnosticLevels.Warning, typed.Code, typed.Args, typed.Detail);
        else SafeLog(DiagnosticLevels.Error, typed?.Code ?? ErrorCodes.Unexpected, typed?.Args, ex.ToString());
        lock (_assistantSync)
        {
            turn.State = AssistantTurnState.Failed;
            turn.ErrorReason = typed?.Code switch
            {
                ErrorCodes.ModelsLlmLoadFailed => "load",
                ErrorCodes.AssistantFailed => typed.Args.GetValueOrDefault("reason") ?? "llm",
                ErrorCodes.ProjectNotFound => "project",
                _ => "other",
            };
        }
        return "error";
    }

    /// <summary>A question's work ended, however it went: the conversation takes the next one, and the model it loaded can go.</summary>
    void TurnEnded(AssistantTalk talk, AssistantAsked turn, CancellationTokenSource stop, string outcome, TimeSpan took, int tokens)
    {
        lock (_assistantSync) talk.Answering = null;
        stop.Dispose();
        Interlocked.Decrement(ref _questions);
        var answered = new Dictionary<string, string>
        {
            ["kind"] = outcome, ["seconds"] = took.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture),
            ["tokens"] = tokens.ToString(CultureInfo.InvariantCulture),
        };
        // D292: that it had images, their size in pixels and the zooms; never what they show.
        if (turn.Images.Count > 0)
        {
            answered["images"] = turn.Images.Count.ToString(CultureInfo.InvariantCulture);
            answered["pixels"] = string.Join(',', turn.Images.Select(i => FormattableString.Invariant($"{i.Width}x{i.Height}")));
            answered["zooms"] = turn.Zooms.ToString(CultureInfo.InvariantCulture);
        }
        SafeLog(DiagnosticLevels.Info, EventCodes.AssistantAnswered, answered);
        RaiseAssistant(talk.Id);
        LetQuestionLlmGo();
    }

    /// <summary>A question, or the writing of a draft, ended: the model it loaded goes some time later, or now with the panel closed.</summary>
    void LetQuestionLlmGo()
    {
        bool open;
        lock (_assistantSync) open = _assistantOpen.Count > 0;
        // The queue may have ended while this held its model: it lets it go now.
        bool queues;
        lock (_extractSync) queues = _extractLoadedLlm;
        if (queues) KickExtraction();
        // With the panel closed meanwhile, the model does not wait for the idle time.
        if (!open) _ = ReleaseQuestionLlmAsync(closed: true);
        _ = Task.Delay(_assistantOptions.IdleRelease).ContinueWith(_ => ReleaseQuestionLlmAsync(closed: false), TaskScheduler.Default);
    }

    /// <summary>Tells the clients when what a question waits for changes (the model's load, the extraction's request), and as its answer grows.</summary>
    async Task WatchStateAsync(Guid conversation, AssistantAsked turn, CancellationToken ended)
    {
        (AssistantTurnState, int)? shown = null;
        try
        {
            while (!ended.IsCancellationRequested)
            {
                var now = (StateNow(turn), turn.Written);
                if (now != shown) RaiseAssistant(conversation);
                shown = now;
                await Task.Delay(turn.Mine ? 100 : 300, ended).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) { }
    }

    void Finish(AssistantAsked turn, List<AssistantPiece> blocks, string told = "", AssistantPlaceDto? go = null)
    {
        blocks = Finishing(turn, blocks);
        lock (_assistantSync)
        {
            turn.Blocks = blocks;
            turn.Told = told;
            turn.Go = go;
            turn.State = AssistantTurnState.Done;
        }
    }

    /// <summary>What the model is told of an earlier question: the answer, and each action with how it ended.</summary>
    static string ToldNow(AssistantAsked turn) => string.Join("; ", ActedNow(turn).Prepend(turn.Told).Where(t => t.Length > 0));

    /// <summary>The same for the second request, where the earlier answers are its own words: a card is told as what Clipper did, not as something it said. A search's keeps what it found
    /// (D297), and one with no answer says why.</summary>
    static string TalkedNow(AssistantAsked turn) => ActedNow(turn, gone: true).ToList() is { Count: > 0 } acted
        ? (turn.Searched is { } found ? $"(Searched the internet and {found})\n" : "") + $"(Clipper showed a card: {string.Join("; ", acted)})"
        : turn.Searched is { } searched ? $"(Searched the internet and {searched})" : turn.Told.Length > 0 ? turn.Told : turn.State switch
        {
            AssistantTurnState.Cancelled => "(They stopped it before an answer.)",
            AssistantTurnState.Failed => "(It was not answered: something failed.)",
            _ => "",
        };

    /// <param name="gone">D298: whether it also says what goes with a removed file: asked about it, the model said that the clips stay in the Library. Not to the first request, which stays as
    /// it was measured.</param>
    static IEnumerable<string> ActedNow(AssistantAsked turn, bool gone = false) => turn.Blocks.Where(b => b.Card is not null).SelectMany(b => b.Card!.Steps)
        .Select(s => s.Action.Written + (gone && s.Action.Verb == AssistantVerbs.FilesRemove ? ", with all their phrases and clips, published ones too: none of them stays in the Library" : "") + (s.State switch
        {
            AssistantStepState.Done when s.Cancelled => " (stopped before it ended)",
            AssistantStepState.Done or AssistantStepState.Running => " (done)",
            AssistantStepState.Undone => " (done, then undone)",
            AssistantStepState.Waiting => " (proposed, not confirmed yet)",
            _ => " (not done)",
        }));

    static AssistantPiece Say(AssistantTextDto text) => new(new AssistantBlockDto(Text: text));

    /// <summary>I4: the language the screen is in, any Clipper ships (the pages' and buttons' names the assistant says come from it).</summary>
    string ScreenLanguageNow() => _app.Get(AppStore.KeyLanguage) is { } saved && Languages.IsSupported(saved) ? saved : Languages.English;

    /// <summary>D296: with Qwen 3.5 4B, «German: with Qwen 3.5 4B I answer in English. Qwen4 35B A3B does answer in that language.», in the screen's language; with an imported
    /// model, I4's «German: I answer in that language when you ask me to, or when it is Clipper's language. For now, in English.», in the answer's.</summary>
    AssistantTextDto NotYetText(string language)
    {
        var name = ("language", KeyOf("Settings.Language.Name." + language));
        return AssistantSpeechNow() == AssistantSpeech.Two
            ? Tx("Assistant.Say.LanguageModel", name, ("model", TextOf(ActiveModelOrNull() ?? "")), ("recommended", TextOf(_catalog.RecommendedLlm.Name))) : Tx("Assistant.Say.LanguageNotYet", name);
    }

    /// <summary>«¿Me hablas en español?»: Clipper says so by itself, and where the interface's own language is when it is another one.</summary>
    void AnswerTongue(AssistantAsked turn, string language)
    {
        // I4: a language it does not answer in yet is said so, and the answer stays in English.
        if (turn.Wanted is { } wanted && wanted != language)
        {
            turn.NotYet = null;
            Finish(turn, [Say(NotYetText(wanted))], "said it does not answer in that language yet");
            return;
        }
        // I4: a language Clipper has no catalog for is answered in, while its buttons and cards stay in Clipper's language.
        if (!Languages.IsSupported(language))
        {
            Finish(turn, [Say(Tx("Assistant.Say.LanguageOther", ("language", KeyOf("Settings.Language.Name." + language))))], "said the answers are in that language from now on");
            return;
        }
        var blocks = new List<AssistantPiece> { Say(Tx("Assistant.Say.Language")) };
        if (ScreenLanguageNow() != language)
        {
            var settings = GoTo(new AssistantPlaceDto(AssistantPages.Settings));
            blocks.Add(Say(Tx("Assistant.Say.Language.Interface", ("page", PageOf(AssistantPages.Settings)))));
            blocks.Add(new(new AssistantBlockDto(Link: settings)));
        }
        Finish(turn, blocks, "said the answers are in that language from now on");
    }

    static (AssistantTextDto Text, AssistantPlaceDto? Place) Cannot(AssistantFacts facts, AssistantReply reply) => reply.Reason switch
    {
        AssistantReasons.HowTo => (Tx("Assistant.Cannot.HowTo"), null),
        AssistantReasons.Internet => (Tx("Assistant.Cannot.Internet"), null),
        AssistantReasons.Project => (Tx("Assistant.Cannot.Project"), new AssistantPlaceDto(AssistantPages.Projects)),
        AssistantReasons.ByHand when PlaceOf(reply.Page, facts.ProjectId) is { } place => (Tx("Assistant.Cannot.ByHand", ("page", PageOf(place.Page))), place),
        _ => (Tx("Assistant.Cannot.Other"), null),
    };

    // ------------------------------------------------------------------ texts

    static AssistantTextDto Tx(string key, params (string Name, AssistantValueDto Value)[] values) =>
        new(key, values.Length == 0 ? null : values.ToDictionary(v => v.Name, v => v.Value));

    /// <summary>A counted sentence: «key.One» or «key.Other», with {count}.</summary>
    static AssistantTextDto Tn(string key, int count, params (string Name, AssistantValueDto Value)[] values) =>
        new(key, values.Length == 0 ? null : values.ToDictionary(v => v.Name, v => v.Value), count);

    static AssistantValueDto TextOf(string text) => new(AssistantValueKinds.Text, text);
    static AssistantValueDto CodeOf(string text) => new(AssistantValueKinds.Code, text);
    static AssistantValueDto KeyOf(string key) => new(AssistantValueKinds.Key, key);
    /// <summary>A page by the name it has on the screen, whatever the language of the answer.</summary>
    static AssistantValueDto PageOf(string page) => new(AssistantValueKinds.Page, PageKey(page));
    static AssistantValueDto NumberOf(long value) => new(AssistantValueKinds.Number, value.ToString(CultureInfo.InvariantCulture));
    static AssistantValueDto CountOf(string unit, int value) => new(AssistantValueKinds.Count, value.ToString(CultureInfo.InvariantCulture), unit);
    static AssistantValueDto BytesOf(long value) => new(AssistantValueKinds.Bytes, value.ToString(CultureInfo.InvariantCulture));
    static AssistantValueDto SecondsOf(double value) => new(AssistantValueKinds.Seconds, Math.Round(value).ToString(CultureInfo.InvariantCulture));
    static AssistantValueDto DateOf(DateTimeOffset value) => new(AssistantValueKinds.Date, value.ToString("O", CultureInfo.InvariantCulture));

    /// <summary>A typed error of the Engine as one of the assistant's sentences: its own title in the catalogs.</summary>
    static AssistantTextDto ErrorText(ClipperException error) => new($"Error.{error.Code}.Title", error.Args.ToDictionary(a => a.Key, a => TextOf(a.Value)));

    /// <summary>The catalogs' name of a page.</summary>
    static string PageKey(string page) => page switch
    {
        AssistantPages.Projects => "Nav.Projects",
        AssistantPages.Categories => "Nav.Categories",
        AssistantPages.Models => "Nav.Models",
        AssistantPages.ExportProfiles => "Nav.Exports",
        AssistantPages.Settings => "Nav.Settings",
        AssistantPages.Issues => "Nav.Issues",
        AssistantPages.Summary => "Project.Tab.Summary",
        AssistantPages.Sources => "Project.Tab.Sources",
        AssistantPages.Voices => "Project.Tab.Voices",
        AssistantPages.Extraction => "Project.Tab.Extraction",
        AssistantPages.Library => "Project.Tab.Library",
        AssistantPages.Composer => "Project.Tab.Composer",
        AssistantPages.Export => "Project.Tab.Export",
        _ => "Project.Tab.Settings",
    };

    /// <summary>The page the model named, in the project it is about.</summary>
    static AssistantPlaceDto? PlaceOf(string? page, Guid? project) => page switch
    {
        "projects" => new(AssistantPages.Projects),
        "categories" => new(AssistantPages.Categories),
        "models" => new(AssistantPages.Models),
        "export profiles" => new(AssistantPages.ExportProfiles),
        "settings" => new(AssistantPages.Settings),
        "problems" => new(AssistantPages.Issues),
        _ when project is null => null,
        "summary" => new(AssistantPages.Summary, project),
        "sources" => new(AssistantPages.Sources, project),
        "voices" => new(AssistantPages.Voices, project),
        "extraction" => new(AssistantPages.Extraction, project),
        "library" => new(AssistantPages.Library, project),
        "compositor" => new(AssistantPages.Composer, project),
        "export" => new(AssistantPages.Export, project),
        "project settings" => new(AssistantPages.ProjectSettings, project),
        _ => null,
    };

    static AssistantLinkDto GoTo(AssistantPlaceDto place) => new(Tx("Assistant.Go", ("page", PageOf(place.Page))), place);
}
