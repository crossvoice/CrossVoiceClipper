using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>M8, the assistant's cards (196 B, 203 A, 204; Technical Architecture §36.4): what was asked becomes checked actions, on a plan with a mark
/// for each step; a deletion always on a card of its own. A card works once; each action looks again at what it is about before it does anything,
/// and «Deshacer» puts back the earlier value only while what it left is still there.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>What «Deshacer» of a step does, and whether what the step left is still as it left it.</summary>
    sealed record AssistantUndo(Func<bool> Still, Func<Task> Back);

    /// <summary>What an action did: how to take it back, and its own words when they depend on how it went.</summary>
    sealed record AssistantResult(AssistantUndo? Undo = null, AssistantTextDto? Done = null, AssistantLinkDto? Link = null, AssistantTextDto? Note = null);

    /// <summary>What a running step is waiting on: what it shows, and whether it ended. <paramref name="Cancelled"/>: it was cut short, so the
    /// steps after it do not go on. <paramref name="Then"/> (M9.5): what comes of it goes on a card of its own.</summary>
    sealed record AssistantFollow(AssistantTextDto? Progress, int? Percent, bool Ended, bool CanStop, AssistantTextDto? Done = null, string? Error = null, bool Cancelled = false,
        AssistantLinkDto? Link = null, AssistantAction? Then = null);

    /// <summary>An action Clipper checked and worded, ready to be confirmed.</summary>
    sealed class AssistantAction
    {
        public required string Verb { get; init; }
        /// <summary>The command as the model wrote it, for the next question's context.</summary>
        public string Written { get; set; } = "";
        public required AssistantTextDto Title { get; init; }
        public List<AssistantTextDto> Details { get; init; } = [];
        public required AssistantTextDto Button { get; init; }
        public required AssistantTextDto Done { get; init; }
        /// <summary>What the card says it is about, read again when it is pressed: a different answer does nothing.</summary>
        public required Func<string> Look { get; init; }
        public string Seen { get; set; } = "";
        public required Func<IReadOnlySet<string>?, CancellationToken, Task<AssistantResult>> Do { get; init; }
        public IReadOnlyList<AssistantClipDto>? Clips { get; init; }
        /// <summary>M7.4: the files it is about, each to leave marked or not; its <see cref="Do"/> gets the ids of the ones left marked, as text.</summary>
        public IReadOnlyList<AssistantFileDto>? Files { get; init; }
        /// <summary>M9.5 (256 C): what a category would be for, to be corrected by hand before it is saved; of which category (<see cref="WordsKey"/>), for a correction asked for in words; and what
        /// was left in its boxes when the card was pressed.</summary>
        public AssistantWordsDto? Words { get; init; }
        public string? WordsOf { get; init; }
        public CategoryTextDto? Typed { get; set; }
        /// <summary>M9.5 (257 A): the Compositor's phrases, each to hear and to leave marked or not.</summary>
        public IReadOnlyList<AssistantPhraseDto>? Phrases { get; init; }
        /// <summary>«Más» (257 A): other phrases like these, on a card of their own under this one.</summary>
        public Func<AssistantAction>? More { get; init; }
        /// <summary>M9.5 (258): what it would do, as rows with their names; and its second button, which does it another way.</summary>
        public IReadOnlyList<AssistantRowDto>? Rows { get; init; }
        public AssistantAction? Other { get; init; }
        /// <summary>Nothing changes by doing it (the Compositor is asked for phrases, which then wait on a card): it needs no press.</summary>
        public bool Harmless { get; init; }
        public AssistantLinkDto? Link { get; init; }
        /// <summary>For an action that goes on by itself after it starts (an extraction, an export): how it is going.</summary>
        public Func<AssistantFollow>? Follow { get; init; }
        /// <summary>«Parar» while it goes on.</summary>
        public Action? Stop { get; init; }
        /// <summary>What it takes is what there is when its turn comes (an export after an extraction), so a longer step before it on the card may change it.</summary>
        public bool TakesWhatThereIs { get; init; }
        /// <summary>This time «Deshacer» would take it back, as its verb usually can: only then «Revisión automática» does it by itself.</summary>
        public bool CanGoAlone { get; init; } = true;
        public bool Deletes => AssistantVerbs.Deletes.Contains(Verb);
    }

    /// <summary>What came of a command: an action, a page to open, or why not.</summary>
    sealed record AssistantProposal(AssistantAction? Action = null, AssistantPlaceDto? Go = null, AssistantTextDto? Refusal = null, AssistantPlaceDto? Place = null);

    sealed class AssistantStep(AssistantAction action)
    {
        public readonly Guid Id = Guid.NewGuid();
        /// <summary>The card's other way takes its place when its button is the one pressed (258).</summary>
        public AssistantAction Action = action;
        public AssistantStepState State = AssistantStepState.Waiting;
        public AssistantTextDto? Done;
        public AssistantUndo? Undo;
        public AssistantTextDto? Note;
        public AssistantLinkDto? Link = action.Link;
        public string? Error;
        public IReadOnlyDictionary<string, string>? ErrorArgs;
        public AssistantFollow? Going;
        public bool Cancelled;
        public long Followed;
    }

    sealed class AssistantCard(Guid? project, bool deletes, IReadOnlyList<AssistantStep> steps)
    {
        public readonly Guid Id = Guid.NewGuid();
        public readonly Guid? Project = project;
        public readonly bool Deletes = deletes;
        public readonly IReadOnlyList<AssistantStep> Steps = steps;
        public bool Open = true;
    }

    // Called inside _assistantSync.
    static AssistantCardDto CardDto(AssistantCard card) => new(card.Id, card.Deletes, card.Open, card.Project, [.. card.Steps.Select(s => new AssistantStepDto(s.Id, s.Action.Verb, s.State,
        s.State is AssistantStepState.Done or AssistantStepState.Undone ? s.Done ?? s.Action.Done : s.Action.Title,
        s.Action.Details, s.Action.Button, card.Open ? s.Action.Clips : null, s.State == AssistantStepState.Done && s.Undo is not null,
        s.State == AssistantStepState.Running && s.Action.Stop is not null && s.Going is { CanStop: true }, s.State == AssistantStepState.Running ? s.Going?.Progress : null,
        s.State == AssistantStepState.Running ? s.Going?.Percent : null, s.Note, s.Error, s.ErrorArgs, s.Link, card.Open ? s.Action.Files : null,
        card.Open ? s.Action.Words : null, card.Open ? s.Action.Phrases : null,
        card.Open ? s.Action.Rows : null, card.Open ? s.Action.Other?.Button : null))]);

    // ------------------------------------------------------------------ from commands to cards

    /// <summary>The commands of an answer, in order: the ones that only open a page open it, the ones Clipper cannot do say why, and the rest become
    /// cards; with «Revisión automática» what «Deshacer» takes back goes by itself.</summary>
    /// <param name="ordered">M9.6: the model ordered them with its tools, after looking: every one waits on its card, whatever the permission.</param>
    async Task ProposeActionsAsync(AssistantAsked turn, AssistantFacts facts, IReadOnlyList<AssistantCommand> commands, AssistantTextDto? unsure = null, bool ordered = false)
    {
        var blocks = new List<AssistantPiece>();
        if (unsure is not null) blocks.Add(Say(unsure));
        var steps = new List<AssistantStep>();
        AssistantPlaceDto? go = null;
        var ability = AssistantAbilityNow();
        var mode = AssistantModeNow(ability);
        // What came in a pasted text is not something I wrote: nothing goes by itself because of it.
        if ((turn.Pasted is not null || ordered) && mode == AssistantModes.Auto) mode = AssistantModes.Ask;
        // D292: nor because of an image, which the request that chose the action did not see.
        if (turn.Images.Count > 0 && mode == AssistantModes.Auto) mode = AssistantModes.Ask;
        // D297: nor when the model was told of something said with another project open: «apruébalos» could mean that one's. The card says what it would do, in this one.
        if (turn.Elsewhere && mode == AssistantModes.Auto) mode = AssistantModes.Ask;
        // D296: in some languages more went by itself without being asked for than in Spanish: there everything waits on its card.
        if (mode == AssistantModes.Auto && ModelLanguages.AsksFirst(turn.WrittenIn)) mode = AssistantModes.Ask;
        var refused = new List<string>();
        foreach (var command in Together(commands))
        {
            AssistantProposal proposal;
            try { proposal = Prepare(facts, command); }
            catch (ClipperException ex)
            {
                // The Engine's own check of what was asked (a name taken, the last category): its sentence.
                proposal = new AssistantProposal(Refusal: ErrorText(ex));
            }
            if (proposal.Go is { } place) { go = place; continue; }
            if (proposal.Refusal is { } why)
            {
                if (!refused.Contains(why.Key + string.Join(',', why.Values?.Values.Select(v => v.Text) ?? [])))
                {
                    refused.Add(why.Key + string.Join(',', why.Values?.Values.Select(v => v.Text) ?? []));
                    blocks.Add(Say(why));
                    if (proposal.Place is { } there) blocks.Add(new(new AssistantBlockDto(Link: GoTo(there))));
                }
                continue;
            }
            var action = proposal.Action!;
            if (action.Written.Length == 0) action.Written = AssistantLanguage.Write(command);
            if (action.Other is { Written.Length: 0 } other) other.Written = InEnglish(other.Title);
            steps.Add(new AssistantStep(action));
        }
        if (steps.Count > 0 && mode == AssistantModes.Off)
        {
            // It only answers: what would be done is said to be done by hand, and where.
            var place = PlaceOfVerb(steps[0].Action.Verb, facts.ProjectId);
            blocks.Add(Say(ability == AssistantAbility.Answers ? Tx("Assistant.Say.OnlyAnswers.Model", ("model", TextOf(ActiveModelOrNull() ?? "")), ("page", PageOf(place.Page)))
                : Tx("Assistant.Say.OnlyAnswers", ("page", PageOf(place.Page)))));
            blocks.Add(new(new AssistantBlockDto(Link: GoTo(place))));
            Finish(turn, blocks, "said the actions are switched off", go);
            return;
        }
        if (go is not null) blocks.Insert(0, new(new AssistantBlockDto(Link: LinkOf(facts, go))));
        var asks = steps.Where(s => !s.Action.Deletes).ToList();
        AssistantCard? alone = null;
        {
            // Only the ones before the first that asks, so an action never overtakes one I asked for earlier.
            var first = asks.TakeWhile(s => s.Action.Harmless || mode == AssistantModes.Auto && AssistantVerbs.Undoable.Contains(s.Action.Verb) && s.Action.CanGoAlone).ToList();
            if (first.Count > 0)
            {
                alone = new AssistantCard(facts.ProjectId, false, first) { Open = false };
                foreach (var step in first) step.State = AssistantStepState.Running;
                blocks.Add(new AssistantPiece(null, alone));
                asks = [.. asks.Skip(first.Count)];
            }
        }
        if (asks.Count > 0)
        {
            if (asks.Count > 1) blocks.Add(Say(Tx("Assistant.Say.Plan")));
            else if (asks[0].Action.Clips is not null) blocks.Add(Say(Tx("Assistant.Say.Clips")));
            blocks.Add(new AssistantPiece(null, new AssistantCard(facts.ProjectId, false, asks)));
        }
        foreach (var step in steps.Where(s => s.Action.Deletes))
        {
            if (step == steps.First(s => s.Action.Deletes)) blocks.Add(Say(Tx(mode == AssistantModes.Auto ? "Assistant.Say.Delete.Auto" : "Assistant.Say.Delete")));
            blocks.Add(new AssistantPiece(null, new AssistantCard(facts.ProjectId, true, [step])));
        }
        if (blocks.Count == 0) blocks.Add(Say(Tx("Assistant.Say.Unknown")));
        Finish(turn, blocks, go is null ? "" : "opened the page they asked for", go);
        // One that goes on by itself (the Compositor) is not waited for: the conversation takes another question meanwhile.
        if (alone is not null && alone.Steps.Any(s => s.Action.Follow is not null)) _ = Task.Run(() => RunStepsAsync(alone, null));
        else if (alone is not null) await RunStepsAsync(alone, null).ConfigureAwait(false);
    }

    /// <summary>What a request that opened a page or filtered the Library leaves in the conversation: a link to it again.</summary>
    static AssistantLinkDto LinkOf(AssistantFacts facts, AssistantPlaceDto place) => place.Page == AssistantPages.Library && (place.State ?? (object?)place.VoiceId ?? place.CategoryId ?? place.Search) is not null
        ? new(Tx("Assistant.See.Clips"), place)
        : place is { Page: AssistantPages.Summary, ProjectId: { } id } && facts.Projects.FirstOrDefault(p => p.Id == id) is { Name: { } name } ? new(Tx("Assistant.See.Project", ("name", TextOf(name))), place)
        : GoTo(place);

    // ------------------------------------------------------------------ the buttons

    (AssistantTalk Talk, AssistantCard Card) CardOf(Guid conversation, Guid card)
    {
        // Called inside _assistantSync.
        if (_talks.TryGetValue(conversation, out var talk)
            && talk.Turns.SelectMany(t => t.Blocks).Select(b => b.Card).FirstOrDefault(c => c?.Id == card) is { } found) return (talk, found);
        throw new ClipperException(ErrorCodes.AssistantGone, card.ToString("D"));
    }

    AssistantStep StepOf(Guid conversation, Guid step)
    {
        if (_talks.TryGetValue(conversation, out var talk)
            && talk.Turns.SelectMany(t => t.Blocks).SelectMany(b => b.Card?.Steps ?? []).FirstOrDefault(s => s.Id == step) is { } found) return found;
        throw new ClipperException(ErrorCodes.AssistantGone, step.ToString("D"));
    }

    /// <summary>A card's button: the steps left marked are done in order, and the card is used up.</summary>
    public AssistantConversationDto RunAssistantCard(Guid conversation, Guid cardId, AssistantRunRequest request)
    {
        AssistantCard card;
        var clips = new Dictionary<Guid, IReadOnlySet<string>>();
        foreach (var mark in request.Steps ?? [])
            if (mark.Clips is { } left) clips[mark.Step] = left.ToHashSet(StringComparer.Ordinal);
            else if (mark.Files is { } files) clips[mark.Step] = files.Select(f => f.ToString("D")).ToHashSet(StringComparer.Ordinal);
        lock (_assistantSync)
        {
            (_, card) = CardOf(conversation, cardId);
            if (!card.Open) throw new ClipperException(ErrorCodes.AssistantGone, "the card was already used");
            if (AssistantModeNow(AssistantAbilityNow()) == AssistantModes.Off) throw new ClipperException(ErrorCodes.AssistantGone, "the actions are switched off");
            var marked = card.Steps.Where(s => request.Steps is null || request.Steps.Any(m => m.Step == s.Id)).ToList();
            if (marked.Count == 0) throw new ClipperException(ErrorCodes.InvalidRequest, "no step marked");
            // 256 C: a category's text left with nothing of what goes in it is not one.
            if ((request.Steps ?? []).Any(m => m.Text is { } left && string.IsNullOrWhiteSpace(left.Definition))) throw new ClipperException(ErrorCodes.InvalidRequest, "the text says nothing");
            if (request.Other)
            {
                if (card.Steps is not [{ Action.Other: { } other } only]) throw new ClipperException(ErrorCodes.InvalidRequest, "the card has no other way");
                (only.Action, only.Link) = (other, other.Link);
            }
            card.Open = false;
            foreach (var step in card.Steps) step.State = marked.Contains(step) ? AssistantStepState.Running : AssistantStepState.Skipped;
            foreach (var mark in request.Steps ?? [])
                if (mark.Text is { } typed && marked.FirstOrDefault(s => s.Id == mark.Step) is { Action: { Words: not null } writing }) writing.Typed = typed;
            foreach (var step in marked)
                if (clips.TryGetValue(step.Id, out var left) && left.Count < (step.Action.Clips?.Count ?? step.Action.Files?.Count ?? step.Action.Phrases?.Count ?? 0))
                    step.Action.Written += $", but only {left.Count} of them, the ones they left marked";
        }
        _ = Task.Run(() => RunStepsAsync(card, clips));
        RaiseAssistant(conversation);
        return GetAssistantConversation(conversation);
    }

    /// <summary>«Más» on a card of the Compositor's phrases (257 A): it is asked for others, which come on a card of their own; this one stays as it is.</summary>
    public AssistantConversationDto MoreOfAssistantCard(Guid conversation, Guid cardId)
    {
        AssistantCard card;
        lock (_assistantSync)
        {
            (_, card) = CardOf(conversation, cardId);
            if (!card.Open || card.Steps is not [{ Action.More: not null }]) throw new ClipperException(ErrorCodes.AssistantGone, "the card has no more to ask for");
            if (AssistantModeNow(AssistantAbilityNow()) == AssistantModes.Off) throw new ClipperException(ErrorCodes.AssistantGone, "the actions are switched off");
        }
        AssistantCard? next = null;
        AssistantTextDto? refused = null;
        // Checked outside the conversation's lock: it reads the project under the Engine's.
        try
        {
            var action = card.Steps[0].Action.More!();
            action.Written = InEnglish(action.Title);
            action.Seen = action.Look();
            next = new AssistantCard(card.Project, false, [new AssistantStep(action) { State = AssistantStepState.Running }]) { Open = false };
        }
        catch (AssistantRefusal refusal) { refused = refusal.Text; }
        lock (_assistantSync)
            _talks.GetValueOrDefault(conversation)?.Turns.FirstOrDefault(t => t.Blocks.Any(b => b.Card == card))?.Blocks.Add(next is null ? Say(refused!) : new AssistantPiece(null, next));
        if (next is not null) _ = Task.Run(() => RunStepsAsync(next, null));
        RaiseAssistant(conversation);
        return GetAssistantConversation(conversation);
    }

    /// <summary>«Cancelar» on a card: nothing is done and it cannot be used later.</summary>
    public AssistantConversationDto DismissAssistantCard(Guid conversation, Guid cardId)
    {
        lock (_assistantSync)
        {
            var (_, card) = CardOf(conversation, cardId);
            if (card.Open)
            {
                card.Open = false;
                foreach (var step in card.Steps) step.State = AssistantStepState.Skipped;
            }
        }
        RaiseAssistant(conversation);
        return GetAssistantConversation(conversation);
    }

    /// <summary>The marked steps in order. One that fails, is cut short, or whose project changed since the card was made, stops the ones after it:
    /// they may count on it. A step after one that goes on by itself (an extraction) waits for it to end.</summary>
    async Task RunStepsAsync(AssistantCard card, IReadOnlyDictionary<Guid, IReadOnlySet<string>>? clips)
    {
        var steps = card.Steps.Where(s => s.State == AssistantStepState.Running).ToList();
        Interlocked.Increment(ref _assistantFollowing);
        try
        {
            // Every step is looked at before the first one does anything: from here on, what the card's own steps change is not a surprise.
            var as_ = new HashSet<Guid>();
            foreach (var step in steps)
                try { if (step.Action.Look() == step.Action.Seen) as_.Add(step.Id); }
                catch (ClipperException) { }
            void LookAgain(int done, bool longer)
            {
                foreach (var later in steps.Skip(done + 1).Where(s => as_.Contains(s.Id) && (!longer || s.Action.TakesWhatThereIs)))
                    try { later.Action.Seen = later.Action.Look(); }
                    catch (ClipperException) { }
            }
            for (var i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                var outcome = "done";
                try
                {
                    // Looked at first, so a thing that is gone says so with its own error.
                    if (step.Action.Look() != step.Action.Seen || !as_.Contains(step.Id))
                    {
                        outcome = "changed";
                        lock (_assistantSync) step.State = AssistantStepState.Changed;
                    }
                    else
                    {
                        var result = await step.Action.Do(clips?.GetValueOrDefault(step.Id), _assistantStop.Token).ConfigureAwait(false);
                        lock (_assistantSync)
                        {
                            (step.Undo, step.Done, step.Link, step.Note) = (result.Undo, result.Done, result.Link ?? step.Link, result.Note);
                            if (step.Action.Follow is null) step.State = AssistantStepState.Done;
                            else step.Followed = 0;
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    outcome = "cancelled";
                    lock (_assistantSync) step.State = AssistantStepState.Skipped;
                }
                catch (Exception ex)
                {
                    var typed = ex as ClipperException;
                    outcome = typed?.Code ?? ErrorCodes.Unexpected;
                    SafeLog(DiagnosticLevels.Warning, outcome, typed?.Args, typed?.Detail ?? ex.ToString());
                    lock (_assistantSync)
                    {
                        (step.State, step.Error, step.ErrorArgs) = (typed?.Code is ErrorCodes.ProjectNotFound or ErrorCodes.CategoryNotFound or ErrorCodes.SourceNotFound or ErrorCodes.VoiceNotFound
                            or ErrorCodes.TemplateNotFound or ErrorCodes.ClipNotFound or ErrorCodes.ModelsLlmNotFound or ErrorCodes.ProjectTemplateMissing ? AssistantStepState.Changed : AssistantStepState.Failed,
                            outcome, typed?.Args);
                        if (step.State == AssistantStepState.Changed) (step.Error, step.ErrorArgs) = (null, null);
                    }
                }
                Log(DiagnosticLevels.Info, EventCodes.AssistantActed, new Dictionary<string, string> { ["action"] = step.Action.Verb, ["outcome"] = outcome });
                RaiseAssistant(null);
                if (outcome == "done" && step.Action.Follow is not null) await FollowToEndAsync(step).ConfigureAwait(false);
                AssistantStepState ended;
                bool cut;
                lock (_assistantSync) (ended, cut) = (step.State, step.Cancelled);
                if (ended == AssistantStepState.Done && !cut)
                {
                    LookAgain(i, longer: step.Action.Follow is not null);
                    continue;
                }
                lock (_assistantSync) foreach (var later in steps.Skip(i + 1)) later.State = AssistantStepState.Skipped;
                break;
            }
        }
        catch (Exception ex) { SafeLog(DiagnosticLevels.Error, ErrorCodes.Unexpected, null, ex.ToString()); }
        finally
        {
            Interlocked.Decrement(ref _assistantFollowing);
            RaiseAssistant(null);
        }
    }

    // ------------------------------------------------------------------ a step that goes on by itself

    async Task FollowToEndAsync(AssistantStep step)
    {
        while (!_assistantStop.IsCancellationRequested)
        {
            Follow(step, TimeSpan.Zero);
            lock (_assistantSync) if (step.State != AssistantStepState.Running) return;
            try { await Task.Delay(1000, _assistantStop.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) { return; }
        }
    }

    /// <summary>The running steps of a conversation, brought up to date before it is read.</summary>
    void FollowSteps(Guid conversation)
    {
        if (Volatile.Read(ref _assistantFollowing) == 0) return;
        List<AssistantStep> running;
        lock (_assistantSync)
            running = _talks.TryGetValue(conversation, out var talk)
                ? [.. talk.Turns.SelectMany(t => t.Blocks).SelectMany(b => b.Card?.Steps ?? []).Where(s => s.State == AssistantStepState.Running && s.Action.Follow is not null)] : [];
        foreach (var step in running) Follow(step, TimeSpan.FromMilliseconds(900));
    }

    void Follow(AssistantStep step, TimeSpan atMost)
    {
        lock (_assistantSync)
        {
            if (step.Followed == 0 && atMost > TimeSpan.Zero || step.State != AssistantStepState.Running) return;
            if (Environment.TickCount64 - step.Followed < (long)atMost.TotalMilliseconds) return;
            step.Followed = Environment.TickCount64;
        }
        AssistantFollow going;
        try { going = step.Action.Follow!(); }
        catch (ClipperException) { going = new AssistantFollow(null, null, true, false); }
        // Looked at before the conversation's lock is taken: it reads the project under the Engine's.
        if (going.Then is { } next)
            try
            {
                next.Seen = next.Look();
                if (next.Written.Length == 0) next.Written = InEnglish(next.Title);
            }
            catch (ClipperException) { going = going with { Then = null }; }
        lock (_assistantSync)
        {
            if (step.State != AssistantStepState.Running) return;
            step.Going = going;
            if (!going.Ended) return;
            step.State = going.Error is null ? AssistantStepState.Done : AssistantStepState.Failed;
            (step.Done, step.Error, step.Cancelled) = (going.Done ?? step.Done, going.Error, going.Cancelled);
            step.Link = going.Link ?? step.Link;
            // What came of it, on a card of its own under this one.
            if (going.Then is { } then && _talks.Values.SelectMany(t => t.Turns).FirstOrDefault(t => t.Blocks.Any(b => b.Card?.Steps.Contains(step) == true)) is { } turn)
            {
                turn.Blocks.Add(new AssistantPiece(null, new AssistantCard(turn.Blocks.First(b => b.Card?.Steps.Contains(step) == true).Card!.Project, false, [new AssistantStep(then)])));
            }
        }
    }

    /// <summary>«Parar» on a step that goes on by itself.</summary>
    public AssistantConversationDto StopAssistantStep(Guid conversation, Guid stepId)
    {
        AssistantStep step;
        lock (_assistantSync)
        {
            step = StepOf(conversation, stepId);
            if (step.State != AssistantStepState.Running || step.Action.Stop is null) throw new ClipperException(ErrorCodes.AssistantGone, "the step is not running");
        }
        step.Action.Stop();
        Follow(step, TimeSpan.Zero);
        RaiseAssistant(conversation);
        return GetAssistantConversation(conversation);
    }

    /// <summary>«Deshacer»: the earlier value comes back only if what the step left is still there; otherwise it says so and touches nothing.</summary>
    public async Task<AssistantConversationDto> UndoAssistantStepAsync(Guid conversation, Guid stepId)
    {
        AssistantStep step;
        AssistantUndo undo;
        lock (_assistantSync)
        {
            step = StepOf(conversation, stepId);
            undo = step.State == AssistantStepState.Done && step.Undo is { } known ? known : throw new ClipperException(ErrorCodes.AssistantGone, "nothing to undo");
            step.Undo = null;
        }
        var outcome = "undone";
        try
        {
            if (!undo.Still()) outcome = "undo_changed";
            else await undo.Back().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            outcome = "undo_changed";
            SafeLog(DiagnosticLevels.Warning, (ex as ClipperException)?.Code ?? ErrorCodes.Unexpected, (ex as ClipperException)?.Args, (ex as ClipperException)?.Detail ?? ex.ToString());
        }
        lock (_assistantSync)
        {
            if (outcome == "undone") step.State = AssistantStepState.Undone;
            else step.Note = Tx("Assistant.Note.CannotUndo");
        }
        Log(DiagnosticLevels.Info, EventCodes.AssistantActed, new Dictionary<string, string> { ["action"] = step.Action.Verb, ["outcome"] = outcome });
        RaiseAssistant(conversation);
        return GetAssistantConversation(conversation);
    }

    /// <summary>Where a thing the assistant does is done by hand, for when it only answers.</summary>
    static AssistantPlaceDto PlaceOfVerb(string verb, Guid? project) => verb switch
    {
        _ when verb.StartsWith("projects.", StringComparison.Ordinal) => new(AssistantPages.Projects),
        _ when verb.StartsWith("templates.", StringComparison.Ordinal) => new(AssistantPages.Categories),
        _ when verb.StartsWith("profiles.", StringComparison.Ordinal) => new(AssistantPages.ExportProfiles),
        _ when verb.StartsWith("composer.", StringComparison.Ordinal) && project is not null => new(AssistantPages.Composer, project),
        _ when verb.StartsWith("models.", StringComparison.Ordinal) => new(AssistantPages.Models),
        _ when verb.StartsWith("settings.", StringComparison.Ordinal) || project is null => new(AssistantPages.Settings),
        _ when verb.StartsWith("clips.", StringComparison.Ordinal) => new(AssistantPages.Library, project),
        _ when verb.StartsWith("voices.", StringComparison.Ordinal) => new(AssistantPages.Voices, project),
        _ when verb.StartsWith("sources.", StringComparison.Ordinal) => new(AssistantPages.Sources, project),
        AssistantVerbs.Export => new(AssistantPages.Export, project),
        AssistantVerbs.CategorySwitch or AssistantVerbs.CategoriesAllOn or AssistantVerbs.Noise or AssistantVerbs.Level or AssistantVerbs.Compose or AssistantVerbs.UseTemplate =>
            new(AssistantPages.ProjectSettings, project),
        _ => new(AssistantPages.Extraction, project),
    };

    static string Invariant(object value) => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
}
