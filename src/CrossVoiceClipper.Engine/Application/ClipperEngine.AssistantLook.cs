using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Guide;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>M7.3 (D268, D275–D277; Technical Architecture §41): the assistant looks at my projects by itself. M6.2's loop of tool calls, with the tools set D measured (every
/// table, a file by parts, the comparison of what is said, the guide), inside the question's own turn; then a second request in which the model checks its answer against
/// what it looked at, and can only take words out. Clipper's check of each sentence (§37.4) does not run on these answers (D277). It only reads: anything to change stays on a
/// card. The panel shows each look as it goes (222 A).</summary>
public sealed partial class ClipperEngine
{
    /// <summary>A look of the model's, as the panel shows it.</summary>
    sealed class Look(string kind, IReadOnlyList<string> tables, string? words)
    {
        public readonly string Kind = kind;
        public readonly IReadOnlyList<string> Tables = tables;
        public readonly string? Words = words;
        public int? Found;
        public AssistantLookState State = AssistantLookState.Going;
        public AssistantLookDto Dto() => new(Kind, Tables, Words, Found, State);
    }

    /// <summary>Whether a question is answered by the model that looks for itself: it converses, and its context holds what set D's questions read (D275).</summary>
    bool LooksFor() => AssistantConverses() && _assistant.Context >= AssistantTables.LeastContext;

    /// <summary>D298: whether an order gets its card now, so an answer offers it.</summary>
    bool CanActNow() => AssistantModeNow(AssistantAbilityNow()) != AssistantModes.Off;

    /// <summary>M9.3 (D300): the looks of one answer, kept with its question while they wait for my press at the limit, to go on from there.</summary>
    sealed class LookWork(AssistantFacts facts, List<JsonObject> messages, int room, int allowed, bool talked)
    {
        public readonly Guid Id = Guid.NewGuid();
        public readonly AssistantFacts Facts = facts;
        public readonly List<JsonObject> Messages = messages;
        /// <summary>What the conversation may hold, in characters; 0 with a model of unknown context.</summary>
        public readonly int Room = room;
        /// <summary>D297: whether something was said before the question, which its check counts too.</summary>
        public readonly bool Talked = talked;
        public readonly List<Look> Looks = [];
        /// <summary>The calls made, and which result each one's id has: a result left out of the conversation can be asked for again.</summary>
        public readonly HashSet<string> Seen = [];
        public readonly Dictionary<string, string> Keys = [];
        public readonly Dictionary<string, int> Shapes = [];
        /// <summary>The ids its looks returned, which no answer says, and what it called, for the measurement.</summary>
        public readonly HashSet<string> Ids = [];
        public readonly List<string> Called = [];
        /// <summary>M9.6: what it ordered with a tool of its own: Clipper's cards are made of these, and none of the model's words go with them.</summary>
        public readonly List<(string Key, AssistantCommand Command)> Orders = [];
        /// <summary>The queries that took by name files whose name more than one has: it was told so, once each.</summary>
        public readonly HashSet<string> Twins = [];
        /// <summary>The categories with a text already that it ordered to write without having read it: it was told so, once each.</summary>
        public readonly HashSet<string> Texts = [];
        /// <summary>It asked for the internet and also ordered something: only the cards go, and the answer says so.</summary>
        public bool NotSearched;
        /// <summary>M9.6: the queries that found something, for the next question.</summary>
        public readonly List<string> Queries = [];
        /// <summary>M9.1: the lines of Clipper's own code and documents it was given.</summary>
        public readonly List<SourcePlace> Code = [];
        /// <summary>M9.2: what it needs the internet for, when it asked for it (<see cref="AssistantTables.Series"/>…).</summary>
        public string? Goes;
        /// <summary>260 B: the project's characters it needs for that and I have not written.</summary>
        public IReadOnlyList<string> Unsent = [];
        /// <summary>The looks it may take before it asks whether to go on; 0, no limit.</summary>
        public int Allowed = allowed;
        /// <summary>Calls llama-server could not read, nearly the same look again and again, and steps in a row that found nothing.</summary>
        public int BadCalls, Circled, Idle;
        public int Tokens, Changed;
        public double Seconds;
        /// <summary>It answers without thinking; it answers with what it has; its answer said that something was prepared or done, and it was told that nothing was.</summary>
        public bool Plain, Enough, Told;
        public bool Checking, Ended;
        /// <summary>It waits for my press at the limit.</summary>
        public bool Waiting;
        public string Draft = "", Shown = "";
        /// <summary>M9.7: its answers that spoke of a card that was not there, for the measurement.</summary>
        public readonly List<string> Claimed = [];

        /// <summary>The answer as it was last read for them.</summary>
        public string Read = "";

        /// <summary>D304: whether what is asked is in the project's files, asked apart the first time it wants the internet for a series; null until then.</summary>
        public bool? OnFiles;

        /// <summary>D303: what my message asks of files, asked apart the first time the model wants to exclude some; null until then.</summary>
        public string? FileAction;

        /// <summary>D303: whether the model itself has ordered to remove files, and the orders to exclude that became removals by my words (<see cref="FileAction"/>).</summary>
        public bool Removes;
        public readonly HashSet<AssistantCommand> Turned = new(ReferenceEqualityComparer.Instance);
    }

    /// <summary>Called inside _assistantSync, or before anybody else can see it.</summary>
    AssistantLooksDto LooksDto(LookWork work) => new(!work.Ended && !work.Checking && !work.Waiting, work.Checking, work.Ended, work.Looks.Count, work.Allowed, [.. work.Looks.Select(l => l.Dto())],
        work.Id, work.Waiting, work.Waiting ? WebRequestsLimit() : 0);

    /// <summary>The looks as they are now, the whole answer while there are no words.</summary>
    void ShowLooks(AssistantTalk talk, AssistantAsked turn, LookWork work)
    {
        lock (_assistantSync)
        {
            turn.Blocks = [new(new AssistantBlockDto(Looks: LooksDto(work)))];
            turn.Written++;
        }
        RaiseAssistant(talk.Id);
    }

    /// <summary>The answer of a model that looks for itself, under the question's turn, which the caller holds. Returns the prompt tokens it read. When the looks run out it asks me whether
    /// to go on (<see cref="MoreLooks"/>); when it ordered something or needs the internet, <see cref="AfterLooksAsync"/> does the rest once the model is free.</summary>
    async Task<int> LookAsync(AssistantTalk talk, AssistantAsked turn, AssistantFacts facts, IReadOnlyList<AssistantExchange> earlier, CancellationToken token)
    {
        using var tables = TablesFor(facts);
        var first = tables.FirstFacts(_time.GetUtcNow(), TimeZoneInfo.Local);
        var messages = new List<JsonObject> { new() { ["role"] = "system", ["content"] = AssistantTables.Instructions(turn.Language, first, turn.Language is Languages.Spanish or Languages.English ? null : ScreenNames.Current.Words(turn.Language), CanActNow()) } };
        // About three characters a token; nothing to fit with a model of unknown context.
        var room = _assistant.Context > 0 ? Math.Max(12_000, (_assistant.Context - AssistantTables.StepTokens - 1024) * 3) : 0;
        messages.AddRange(AssistantMemory.Messages(earlier, AssistantMemory.Share(room)));
        string before;
        lock (_assistantSync) before = LookedBefore(talk, turn);
        messages.Add(ToolConversation.Now(AssistantTables.Asking(turn.Asked + AssistantMemory.Now(earlier, turn.ProjectName) + turn.FilesTold + before, turn.Language)));
        var work = new LookWork(facts, messages, room, WebRequestsLimit(), earlier.Count > 0 || turn.FilesTold.Length > 0);
        lock (_assistantSync) turn.Look = work;
        return await LookOnAsync(talk, turn, work, tables, token).ConfigureAwait(false);
    }

    /// <summary>260 B: a search about a series starts only when I have written one of the names it needs, since nothing of a project goes out; what the model is told when I have not, so that it gives me
    /// the question to send, with its names. Null when it may go.</summary>
    string? Unwritten(AssistantTalk talk, AssistantAsked turn, LookWork work, System.Text.Json.Nodes.JsonNode? given)
    {
        List<string> names = [.. (given as System.Text.Json.Nodes.JsonArray ?? []).Select(n => ToolConversation.Text(n)?.Trim() ?? "").Where(n => n.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Take(12)];
        if (names.Count == 0) return "Error: say in names the names the search needs: the series, film or game, and the characters, actors or episodes they ask about.";
        string mine;
        lock (_assistantSync) mine = WrittenTo(talk, turn);
        // One of them is enough to start: the search itself asks me for the series when the rest does not tell it.
        bool Wrote(string name) => AssistantLanguage.Key(name) is { Length: > 0 } key && (mine.Contains(" " + key + " ", StringComparison.Ordinal)
            || key.Split(' ').Any(w => w.Length >= 4 && mine.Contains(" " + w + " ", StringComparison.Ordinal)));
        var voices = work.Facts.Voices.Select(v => AssistantLanguage.Key(v.Name)).ToHashSet();
        work.Unsent = [.. names.Where(n => !Wrote(n) && voices.Contains(AssistantLanguage.Key(n)))];
        return names.Any(Wrote) ? null : $"Error: they have not written any of these names: {string.Join(", ", names)}. Nothing of their projects goes out to the internet unless they write it themselves, so the search does not start. "
            + "Do not call internet again now. Tell them that, in one or two sentences, and give them their question ready to send, with those names written in it (if it is about their characters or their files, look up their names first): they can copy it, change it, or not send it.";
    }

    /// <summary>What I have written in a conversation up to a message, as names are compared. Called inside _assistantSync.</summary>
    static string WrittenTo(AssistantTalk talk, AssistantAsked turn) => " " + AssistantLanguage.Key(string.Join(' ', talk.Turns.TakeWhile(t => t != turn).Append(turn).Select(t => t.Asked))) + " ";

    /// <summary>The name of the project a search was asked from, when I have not written it: the search does not know it.</summary>
    string? ProjectUnwritten(WebWork work)
    {
        lock (_assistantSync)
            return work.Turn.ProjectName is { Length: > 0 } name && _talks.Values.FirstOrDefault(t => t.Id == work.Conversation) is { } talk
                && !WrittenTo(talk, work.Turn).Contains(" " + AssistantLanguage.Key(name) + " ", StringComparison.Ordinal) ? name : null;
    }

    ProjectTables TablesFor(AssistantFacts facts)
    {
        var folders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var project in ListProjects().Where(p => p.ProblemCode is null)) folders.TryAdd(project.Name, project.FolderPath);
        return new ProjectTables(facts.ProjectId is null ? null : facts.ProjectName, folders, _app.DatabasePath);
    }

    /// <summary>The model's looks from where they are, and its answer.</summary>
    async Task<int> LookOnAsync(AssistantTalk talk, AssistantAsked turn, LookWork work, ProjectTables tables, CancellationToken token)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var (local, before) = (TimeZoneInfo.Local, work.Tokens);
        var messages = work.Messages;
        void Show() => ShowLooks(talk, turn, work);
        Show();
        try
        {
            for (; ; )
            {
                token.ThrowIfCancellationRequested();
                var last = work.Enough || work.BadCalls >= 2 || work.Circled >= 2 || work.Idle >= AssistantTables.IdleSteps;
                var answer = await LookStepAsync(messages, last, think: !work.Plain, work.Room, token).ConfigureAwait(false);
                work.Tokens += answer.PromptTokens;
                foreach (var id in ToolConversation.LeftOut(messages))
                    if (work.Keys.Remove(id, out var key)) work.Seen.Remove(key);
                if (answer is { Whole: false, Calls.Count: 0, Content.Length: 0 } && !last && answer.PromptTokens == 0)
                {
                    // A call llama-server could not read: told once, and the second time it answers with what it has.
                    work.BadCalls++;
                    if (work.BadCalls < 2) messages.Add(ToolConversation.Now(AssistantTables.BadCall));
                    continue;
                }
                if ((answer.Calls.Count == 0 || last) && work.Orders.Count > 0) break;
                if (answer.Calls.Count == 0 || last)
                {
                    work.Draft = answer.Content.Trim();
                    // Its thinking used the whole step and it wrote nothing: once more, without thinking, with what it read.
                    if (work.Draft.Length == 0 && !work.Plain)
                    {
                        work.Plain = true;
                        continue;
                    }
                    // M9.7: it speaks of a card or of something done, and there is none: told so once, with its tools, and the second time those sentences go.
                    var written = AssistantTables.Pieces(work.Draft);
                    var (sentences, at) = AssistantTables.Numbered(written);
                    work.Read = work.Draft;
                    if (await ClaimsAsync(turn, sentences, at.Count, token).ConfigureAwait(false) is { Count: > 0 } claimed)
                    {
                        work.Claimed.Add(work.Draft);
                        if (!last && !work.Told && CanActNow())
                        {
                            work.Told = true;
                            messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = work.Draft });
                            messages.Add(ToolConversation.Now(AssistantTables.NothingThere));
                            continue;
                        }
                        work.Draft = AssistantTables.Without(written, at, claimed.ToDictionary(n => n, _ => (string?)null)).Trim();
                    }
                    break;
                }
                messages.Add(ToolConversation.Called(answer.Content, [.. answer.Calls.Select(c => (c.Id, c.Name, ToolConversation.Arguments(c.Arguments) is null ? "{}" : c.Arguments))]));
                var (limited, found) = (false, false);
                foreach (var call in answer.Calls)
                {
                    var key = call.Name + "\n" + call.Arguments;
                    var shape = AssistantTables.Shape(call.Name, call.Arguments);
                    string text;
                    if (!work.Seen.Add(key)) text = AssistantTables.Again;
                    else if ((work.Shapes[shape] = work.Shapes.GetValueOrDefault(shape) + 1) > CirclingAfter)
                    {
                        // Nearly the same look again and again: it is told to answer, and the second time its tools are taken away.
                        text = AssistantTables.Circling;
                        work.Circled++;
                    }
                    else if (AssistantTables.Orders.Contains(call.Name))
                    {
                        // Not a look: it shows on its card.
                        (text, var ready) = CanActNow() ? await OrderAsync(call.Name, call.Arguments, tables, work, turn, token).ConfigureAwait(false) : ("Error: they have the actions switched off: tell them how it is done by hand", false);
                        found |= ready;
                        // One that made no card can be ordered just the same again: it may be told to.
                        if (!ready) work.Seen.Remove(key);
                    }
                    else if (call.Name == AssistantTables.Internet)
                    {
                        var asks = ToolConversation.Arguments(call.Arguments);
                        var about = ToolConversation.Text(asks?["about"]) is (AssistantTables.Lines or AssistantTables.Clipper) and { } other ? other : AssistantTables.Series;
                        if (!InternetOn()) text = "Error: they have the internet switched off for you. Tell them so, and that they can let you use it in this panel: " + InternetOff(turn.Language);
                        else if (about == AssistantTables.Series && work.Orders.Count == 0 && (work.OnFiles ??= await OnFilesAsync(turn, work, token).ConfigureAwait(false)) == true) text = AssistantTables.OnFiles;
                        else if (about == AssistantTables.Series && Unwritten(talk, turn, work, asks?["names"]) is { } why) text = why;
                        else if (work.Orders.Count > 0) (text, work.NotSearched) = ("Not in this answer, which already has a card: Clipper tells them to ask for the search again, by itself.", true);
                        else (text, work.Goes) = ("They are asked, and the search starts.", about);
                    }
                    else if (work.Allowed > 0 && work.Looks.Count >= work.Allowed)
                    {
                        // The limit: refused only for now, so the same look can be asked for again once I let it.
                        text = AssistantTables.NotNow;
                        limited = true;
                        work.Seen.Remove(key);
                        work.Shapes[shape]--;
                    }
                    else
                    {
                        var look = new Look(KindOf(call.Name), call.Name == AssistantTables.Query ? TablesOf(call.Arguments) : [], WordsOf(call));
                        lock (_assistantSync) work.Looks.Add(look);
                        Show();
                        (text, look.Found) = LookTool(call, tables, work, turn.Language, local, token);
                        look.State = text.StartsWith("Error", StringComparison.Ordinal) || text.StartsWith("There is no", StringComparison.Ordinal) ? AssistantLookState.Failed : AssistantLookState.Done;
                        found |= look.State == AssistantLookState.Done;
                        if (call.Name == AssistantTables.Query && look.Found > 0 && ToolConversation.Text(ToolConversation.Arguments(call.Arguments)?["sql"]) is { Length: > 0 and < 900 } sql) work.Queries.Add(sql.ReplaceLineEndings(" "));
                        Show();
                    }
                    work.Ids.UnionWith(AssistantTables.Ids(text));
                    work.Keys[call.Id] = key;
                    messages.Add(ToolConversation.Answered(call.Id, text));
                    work.Called.Add($"{call.Name} {call.Arguments} → {(text.Length > 600 ? text[..600] : text)}");
                }
                if (work.Goes is not null) break;
                work.Idle = found ? 0 : work.Idle + 1;
                // Only when it wants to look more than it may: one that already has its answer gives it at the limit too.
                if (limited)
                {
                    lock (_assistantSync)
                    {
                        work.Waiting = true;
                        turn.Told = "asked them whether to go on looking, since it had used all its looks";
                        turn.State = AssistantTurnState.Done;
                    }
                    Show();
                    work.Seconds += watch.Elapsed.TotalSeconds;
                    return work.Tokens - before;
                }
            }

            // What it ordered goes on cards, and what it needs the internet for, to its search: none of its words is shown, and the turn goes on (AfterLooksAsync).
            if (work.Orders.Count > 0 || work.Goes is not null)
            {
                (work.Draft, work.Ended) = ("", true);
                var after = turn.Finishing;
                lock (_assistantSync)
                {
                    turn.Finishing = blocks => [.. after?.Invoke(blocks) ?? blocks, .. work.Looks.Count > 0 ? new[] { new AssistantPiece(new AssistantBlockDto(Looks: LooksDto(work))) } : []];
                    turn.Blocks = work.Looks.Count == 0 ? [] : [new(new AssistantBlockDto(Looks: LooksDto(work)))];
                    turn.Written++;
                }
                work.Seconds += watch.Elapsed.TotalSeconds;
                return work.Tokens - before;
            }

            // The check (set D): its answer in numbered pieces, against what it looked at; it can only leave a piece out or take words out of it. With no look there is nothing to check
            // it against: it answers from the conversation or from the facts it starts with, and the check took «¿qué te enseñé en la captura?» out whole (D297's runs).
            work.Shown = work.Draft;
            if (work.Draft.Length > 0 && work.Looks.Count > 0)
            {
                var pieces = AssistantTables.Pieces(work.Draft);
                var (listed, where) = AssistantTables.Numbered(pieces);
                List<JsonObject> asking = [.. messages, new JsonObject { ["role"] = "assistant", ["content"] = work.Draft }, ToolConversation.Now(AssistantTables.CheckAsking(listed, work.Talked))];
                if (where.Count > 0 && (work.Room == 0 || ToolConversation.Size(asking) <= work.Room))
                {
                    work.Checking = true;
                    Show();
                    var said = await _assistant.ToolsAsync(new AssistantToolsPrompt(asking, null, true, AssistantTables.StepTokens, AssistantTables.Temperature, AssistantTables.TopP, AssistantTables.TopK), token)
                        .ConfigureAwait(false);
                    work.Tokens += said.PromptTokens;
                    var changes = AssistantTables.Changes(said.Content, said.Whole, where, pieces);
                    if ((work.Changed = changes.Count) > 0) work.Shown = AssistantTables.Without(pieces, where, changes);
                    work.Checking = false;
                }
            }
            // What was taken out may leave a sentence that leaned on it («nothing happens until you press the card's button»): what is left is read once more.
            if (work.Shown.Length > 0 && work.Shown != work.Read)
            {
                var left = await WithoutClaimsAsync(turn, work.Shown, token).ConfigureAwait(false);
                if (left != work.Shown) work.Claimed.Add(work.Shown);
                work.Shown = left.Trim();
            }
        }
        catch (Exception)
        {
            // «Parar» (222 A), or a failure on the way: what it looked at stays, as a list that has ended; the turn says that it did not get to answer.
            lock (_assistantSync)
            {
                work.Looks.RemoveAll(l => l.State == AssistantLookState.Going);
                (work.Checking, work.Ended) = (false, true);
                turn.Blocks = work.Looks.Count == 0 ? [] : [new(new AssistantBlockDto(Looks: LooksDto(work)))];
                turn.Written++;
            }
            throw;
        }

        // D277: Clipper's check of each sentence does not run on these answers. In both measurements it took out right answers and no figure that was not so; the model's own
        // check above stays.
        work.Ended = true;
        (var shown, var denied) = CanActNow() ? AssistantDenials.Without(AssistantTables.WithoutIds(work.Shown, work.Ids)) : (AssistantTables.WithoutIds(work.Shown, work.Ids), false);
        work.Shown = shown = WithoutMadeUpFiles(work, shown, turn.Asked);
        // Nothing was left of an answer that only spoke of a card.
        var claimedAll = work.Claimed.Count > 0 && (work.Draft.Length == 0 || work.Shown.Length == 0);
        var lines = RichLines.Of(shown, work.Facts.Scene.Categories);
        var blocks = new List<AssistantPiece> { lines.Count > 0 ? new(new AssistantBlockDto(Lines: lines)) : Say(Tx(claimedAll ? "Assistant.Say.NothingReady" : denied ? "Assistant.Say.CanAsk" : "Assistant.Say.Unknown")) };
        if (lines.Count > 0 && CodeBehind(work, shown) is { } code) blocks.Add(new(new AssistantBlockDto(Code: code)));
        if (work.Looks.Count > 0) blocks.Add(new(new AssistantBlockDto(Looks: LooksDto(work))));
        blocks = Finishing(turn, blocks);
        lock (_assistantSync)
        {
            turn.Blocks = blocks;
            turn.Told = lines.Count > 0 ? shown : claimedAll ? "said that nothing was prepared, and asked what they want done" : denied ? "said that it can be asked for" : "said it did not find it";
            turn.Written++;
            turn.State = AssistantTurnState.Done;
        }
        work.Seconds += watch.Elapsed.TotalSeconds;
        SafeLog(DiagnosticLevels.Info, EventCodes.AssistantChecked, new Dictionary<string, string>
        {
            ["shown"] = lines.Count.ToString(CultureInfo.InvariantCulture), ["lines"] = lines.Count.ToString(CultureInfo.InvariantCulture), ["changed"] = work.Changed.ToString(CultureInfo.InvariantCulture),
            ["looks"] = work.Looks.Count.ToString(CultureInfo.InvariantCulture), ["seconds"] = work.Seconds.ToString("0.0", CultureInfo.InvariantCulture),
        });
        return work.Tokens - before;
    }

    /// <summary>M9.3 (D300, as 233 A): «Sigue» at the limit allows as many looks again as the setting says (none: no limit); «Responde ya» asks for the answer with what it found. The
    /// same answer goes on from where it was, one at a time with the conversation's questions.</summary>
    public AssistantConversationDto MoreLooks(Guid conversation, Guid look, bool more)
    {
        var batch = WebRequestsLimit();
        var stop = CancellationTokenSource.CreateLinkedTokenSource(_assistantStop.Token);
        AssistantTalk talk;
        AssistantAsked turn;
        LookWork work;
        lock (_assistantSync)
        {
            var asked = _talks.TryGetValue(conversation, out var known) ? known.Turns.FirstOrDefault(t => t.Look is { Waiting: true } w && w.Id == look) : null;
            if (asked is null || known!.Answering is not null)
            {
                stop.Dispose();
                throw asked is null ? new ClipperException(ErrorCodes.AssistantGone, "the question to go on was already answered") : AssistantRefused("busy");
            }
            (talk, turn, work) = (known, asked, asked.Look!);
            work.Waiting = false;
            if (more)
            {
                work.Allowed = batch == 0 ? 0 : work.Looks.Count + batch;
                work.Messages.Add(ToolConversation.Now(AssistantTables.Resumed));
                (work.BadCalls, work.Circled, work.Idle) = (0, 0, 0);
            }
            else work.Enough = true;
            turn.Blocks = [new(new AssistantBlockDto(Looks: LooksDto(work)))];
            // It may have to load the model again.
            (turn.State, turn.Mine, turn.Written, turn.Told) = (AssistantTurnState.Answering, false, 0, "");
            (talk.Answering, talk.Used) = (stop, Environment.TickCount64);
        }
        Interlocked.Increment(ref _questions);
        _ = Task.Run(() => GoOnLookingAsync(talk, turn, work, stop));
        return Changed(conversation);
    }

    async Task GoOnLookingAsync(AssistantTalk talk, AssistantAsked turn, LookWork work, CancellationTokenSource stop)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var token = stop.Token;
        var (outcome, tokens) = ("error", 0);
        using var ended = new CancellationTokenSource();
        try
        {
            _llmFailure = null;
            _ = WatchStateAsync(talk.Id, turn, ended.Token);
            await AsQuestionAsync(async () =>
            {
                using var held = await _assistant.EnterAsync(token).ConfigureAwait(false);
                turn.Mine = true;
                RaiseAssistant(talk.Id);
                // Opened again: what is there may have changed while it waited.
                using var tables = TablesFor(work.Facts);
                outcome = "Looked";
                tokens = await LookOnAsync(talk, turn, work, tables, token).ConfigureAwait(false);
            }).ConfigureAwait(false);
            await AfterLooksAsync(talk, turn, token).ConfigureAwait(false);
        }
        catch (Exception ex) { outcome = TurnFailed(turn, ex); }
        finally
        {
            ended.Cancel();
            TurnEnded(talk, turn, stop, outcome, watch.Elapsed, tokens);
        }
    }

    /// <summary>D298, for the measurement: what the first request of the last question wrote, and the second one for the files alone, when it was made.</summary>
    internal (string? Decided, string? Again) OrderTexts(Guid conversation)
    {
        lock (_assistantSync) return _talks.TryGetValue(conversation, out var talk) && talk.Turns.LastOrDefault() is { } turn ? (turn.Decided, turn.FilesAgain) : (null, null);
    }

    /// <summary>The last answer of a conversation before its checks: the model's, and as its own check left it (for the measurement).</summary>
    internal (string? Draft, string? Shown, IReadOnlyList<string> Calls) LookTexts(Guid conversation)
    {
        lock (_assistantSync)
            return _talks.TryGetValue(conversation, out var talk) && talk.Turns.LastOrDefault() is { } turn
                ? turn.Look is { } work ? (work.Draft, work.Shown, [.. work.Called]) : (turn.LookDraft, turn.LookShown, turn.LookCalls ?? []) : (null, null, []);
    }

    /// <summary>How many times nearly the same look goes before it is told to answer (tuned on the set for writing the instructions only).</summary>
    internal static int CirclingAfter { get; set; } = 3;

    /// <summary>One step of the model, with what it read first left out when the conversation outgrows the context, and again if llama-server says it still does not fit. A call it
    /// could not read comes back as an empty answer with no tokens.</summary>
    async Task<AssistantToolAnswer> LookStepAsync(List<JsonObject> messages, bool last, bool think, int room, CancellationToken token)
    {
        for (var attempt = 1; ; attempt++)
        {
            ToolConversation.Fit(messages, room);
            List<JsonObject> sent = last ? [.. messages, ToolConversation.Now(AssistantTables.Last)] : messages;
            try
            {
                return await _assistant.ToolsAsync(new AssistantToolsPrompt(sent, last ? null : AssistantTables.Tools(CanActNow()), think, AssistantTables.StepTokens, AssistantTables.Temperature,
                    AssistantTables.TopP, AssistantTables.TopK), token).ConfigureAwait(false);
            }
            catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed && ex.Args.TryGetValue("reason", out var why) && why == "context" && attempt < 4)
            {
                room = (int)((room > 0 ? room : ToolConversation.Size(messages)) * 0.7);
            }
            catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed && !last && ex.Detail?.Contains("parse tool call", StringComparison.OrdinalIgnoreCase) == true)
            {
                return new AssistantToolAnswer("", [], false);
            }
        }
    }

    /// <summary>A tool the model called, run on its copy of the data: what the model reads, and what it found as the panel counts it.</summary>
    (string Text, int? Found) LookTool(AssistantToolCall call, ProjectTables tables, LookWork work, string language, TimeZoneInfo local, CancellationToken token)
    {
        var facts = work.Facts;
        if (ToolConversation.Arguments(call.Arguments) is not { } args) return ("Error: the arguments are not JSON", null);
        string? Text(string name) => ToolConversation.Text(args[name]);
        double? Number(string name) => args[name] is JsonValue v && (v.TryGetValue<double>(out var d) || double.TryParse(ToolConversation.Text(v), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) ? d : null;
        switch (call.Name)
        {
            case AssistantTables.Query:
                var rows = tables.Query(Text("sql") ?? "", Text("project"), token);
                return rows.Error is { } error ? ("Error: " + error, null)
                    : (AssistantTables.Table(rows.Columns, rows.Rows, rows.Total, AssistantTables.ResultChars, local) + (AssistantTables.AsksNameEnd(Text("sql") ?? "") ? AssistantTables.NameEndText : ""), rows.Total);
            case AssistantTables.Read:
                var read = tables.Read(Text("file") ?? "", Number("from_minute"), Number("to_minute"), AssistantTables.ResultChars * 2);
                return (read, read.Count(c => c == '\n') - 1);
            case AssistantTables.Compare:
                return CompareText(facts, Text("file"), AssistantTables.ResultChars);
            case AssistantTables.Guide:
                var (guide, sections) = GuideText(Text("search") ?? "", language);
                return (guide.Length > AssistantTables.ResultChars ? guide[..AssistantTables.ResultChars] : guide, sections);
            case AssistantTables.Clipper:
                return (ClipperSheet(facts), null);
            case AssistantTables.SearchCode:
                if (_source.Value is not { } code) return (NoSource, 0);
                var (pieces, files, given) = code.Search(Text("words") ?? "", AssistantTables.ResultChars);
                work.Code.AddRange(given);
                return (pieces, files);
            case AssistantTables.ReadCode:
                if (_source.Value is not { } book) return (NoSource, null);
                var (said, count, place) = book.Read(Text("file") ?? "", (int)Math.Clamp(Number("from_line") ?? 1, 1, 1_000_000), AssistantTables.ResultChars);
                if (place is not null) work.Code.Add(place);
                return (said, count);
            default:
                return ("There is no such tool.", null);
        }
    }

    /// <summary>M7.4's comparison of what is said in the open project's files, as set D's tool wrote it: the pairs with their share, and which files Clipper would leave over.</summary>
    static (string Text, int? Found) CompareText(AssistantFacts facts, string? file, int chars)
    {
        if (facts.ProjectId is null || facts.Repeats is not { } repeats) return ("No project is open.", null);
        string Name(Guid id) => facts.Item(id)?.Name ?? "?";
        var only = (file ?? "").ToLowerInvariant();
        bool Has(Guid id) => only.Length == 0 || Name(id).Contains(only, StringComparison.OrdinalIgnoreCase);
        var files = facts.Sources.Items.Count(i => i.State != SourceItemState.Duplicate);
        var pairs = repeats.Pairs.Where(p => Has(p.Shorter) || Has(p.Longer)).ToList();
        var lines = new List<string> { $"{repeats.Summary.Compared} of {files} files have enough said to be compared (runs of five words in common, over the shorter file's runs)." };
        if (pairs.Count == 0) lines.Add(only.Length == 0 ? "No file says what another one says." : "That file says what no other one says.");
        else
        {
            lines.Add("file | other_file | what | shared_percent");
            lines.AddRange(pairs.Select(p => $"{Name(p.Shorter)} | {Name(p.Longer)} | " + p.Kind switch
            {
                TextRepeats.Kind.Same => "the same",
                TextRepeats.Kind.Inside => "the first is inside the second",
                _ => "only some parts in common",
            } + $" | {p.Percent} %"));
        }
        var over = repeats.LeftOver.Where(l => Has(l.Key) || Has(l.Value)).OrderBy(l => Name(l.Key), StringComparer.Ordinal).ToList();
        if (over.Count > 0)
        {
            lines.Add("Clipper would leave these over (the one that stays in its place after the arrow):");
            lines.AddRange(over.Select(l => $"{Name(l.Key)} → {Name(l.Value)}"));
        }
        var excluded = facts.Sources.Items.Where(i => i.Excluded && i.State != SourceItemState.Duplicate).Select(i => i.Name).Order(StringComparer.Ordinal).ToList();
        if (excluded.Count > 0) lines.Add("Already excluded: " + string.Join(", ", excluded));
        var output = new List<string>();
        var used = 0;
        foreach (var line in lines)
        {
            if (used + line.Length > chars)
            {
                output.Add($"(cut: {lines.Count - output.Count} more lines; name a file to see its own)");
                break;
            }
            output.Add(line);
            used += line.Length + 1;
        }
        return (string.Join('\n', output), pairs.Count);
    }

    /// <summary>The guide's three sections nearest the words, in the question's language, or in the other one when it finds none there.</summary>
    static (string Text, int Found) GuideText(string search, string language)
    {
        var book = GuideBook.Current;
        var found = book.Search(search, language, 3);
        if (found.Count == 0) found = book.Search(search, language == Languages.Spanish ? Languages.English : Languages.Spanish, 3);
        if (found.Count == 0) return ("Nothing in the guide.", 0);
        return (string.Join("\n\n", found.Select(s => $"[{s.Page} › {s.Heading}]\n{(s.Text.Length > 1800 ? s.Text[..1800] : s.Text)}")), found.Count);
    }

    static readonly string[] KnownTables = ["project", "sources", "source_items", "item_flags", "preparations", "extractions", "phrases", "voices", "phrase_labels", "source_answers", "clips",
        "composed_clips", "clip_edits", "category_switches", "project_template", "project_settings", "exports", "export_files", "settings", "templates", "export_profiles", "imported_llms",
        "category_translations"];

    [GeneratedRegex(@"[a-z_]+")]
    private static partial Regex Identifier();

    /// <summary>The tables a query reads, by their names in it: what the panel says it looked at, never the query itself.</summary>
    static IReadOnlyList<string> TablesOf(string arguments)
    {
        var sql = ToolConversation.Arguments(arguments) is { } args ? (ToolConversation.Text(args["sql"]) ?? "").ToLowerInvariant() : "";
        var words = Identifier().Matches(sql).Select(m => m.Value).ToHashSet();
        return [.. KnownTables.Where(words.Contains)];
    }

    /// <summary>A look's kind as the panel shows it (<see cref="AssistantLookKinds"/>).</summary>
    static string KindOf(string tool) => tool switch
    {
        AssistantTables.SearchCode => AssistantLookKinds.Code,
        AssistantTables.ReadCode => AssistantLookKinds.File,
        _ => tool,
    };

    /// <summary>M9.1 (D301): an answer without the sentences that name a file of Clipper's code that this version does not have, unless something it read, or I, named it.</summary>
    string WithoutMadeUpFiles(LookWork work, string answer, string question)
    {
        if (!SourceBook.Names(answer) || _source.Value is not { } code || code.NotThere(answer) is not { Count: > 0 } missing) return answer;
        missing = [.. missing.Where(m => !question.Contains(m, StringComparison.OrdinalIgnoreCase) && !work.Messages.Any(r => (string?)r["role"] == "tool" && ToolConversation.Text(r["content"])?.Contains(m, StringComparison.OrdinalIgnoreCase) == true))];
        if (missing.Count == 0) return answer;
        var pieces = AssistantTables.Pieces(answer);
        var (_, where) = AssistantTables.Numbered(pieces);
        var gone = where.Where(w => missing.Any(m => pieces[w.Value.Line].Said[w.Value.Piece].Replace('\\', '/').Contains(m, StringComparison.OrdinalIgnoreCase))).ToDictionary(w => w.Key, _ => (string?)null);
        return gone.Count == 0 ? answer : AssistantTables.Without(pieces, where, gone);
    }

    /// <summary>What the panel calls the internet's permission, in the question's language, for the model to say.</summary>
    static string InternetOff(string language) => $"«{ScreenNames.Current.Text(language, "Assistant.Internet.Title")}»";

    /// <summary>What a look is about in its own words: the file read or compared, the guide's search.</summary>
    static string? WordsOf(AssistantToolCall call)
    {
        if (ToolConversation.Arguments(call.Arguments) is not { } args) return null;
        var text = call.Name switch
        {
            AssistantTables.Read or AssistantTables.Compare => ToolConversation.Text(args["file"]),
            AssistantTables.Guide => ToolConversation.Text(args["search"]),
            AssistantTables.Query => ToolConversation.Text(args["project"]),
            AssistantTables.SearchCode => ToolConversation.Text(args["words"]),
            AssistantTables.ReadCode => ToolConversation.Text(args["file"]),
            _ => null,
        };
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
