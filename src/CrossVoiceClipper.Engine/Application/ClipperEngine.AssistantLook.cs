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

    /// <summary>The answer of a model that looks for itself, under the question's turn, which the caller holds. Returns the prompt tokens it read.</summary>
    async Task<int> LookAsync(AssistantTalk talk, AssistantAsked turn, AssistantFacts facts, IReadOnlyList<AssistantExchange> earlier, CancellationToken token)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var folders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var project in ListProjects().Where(p => p.ProblemCode is null)) folders.TryAdd(project.Name, project.FolderPath);
        using var tables = new ProjectTables(facts.ProjectId is null ? null : facts.ProjectName, folders, _app.DatabasePath);
        var local = TimeZoneInfo.Local;
        var first = tables.FirstFacts(_time.GetUtcNow(), local);
        var messages = new List<JsonObject> { new() { ["role"] = "system", ["content"] = AssistantTables.Instructions(turn.Language, first, turn.Language is Languages.Spanish or Languages.English ? null : ScreenNames.Current.Words(turn.Language), CanActNow()) } };
        // About three characters a token; nothing to fit with a model of unknown context.
        var room = _assistant.Context > 0 ? Math.Max(12_000, (_assistant.Context - AssistantTables.StepTokens - 1024) * 3) : 0;
        messages.AddRange(AssistantMemory.Messages(earlier, AssistantMemory.Share(room)));
        messages.Add(ToolConversation.Now(AssistantTables.Asking(turn.Asked + AssistantMemory.Now(earlier, turn.ProjectName) + turn.FilesTold, turn.Language)));

        var looks = new List<Look>();
        var (checking, ended) = (false, false);
        void Show()
        {
            lock (_assistantSync)
            {
                turn.Blocks = [new(new AssistantBlockDto(Looks: new AssistantLooksDto(!ended && !checking, checking, ended, looks.Count, AssistantTables.MostSteps, [.. looks.Select(l => l.Dto())])))];
                turn.Written++;
            }
            RaiseAssistant(talk.Id);
        }
        Show();

        // The calls made, and which result each one's id has: a result left out of the conversation can be asked for again.
        var seen = new HashSet<string>();
        var keys = new Dictionary<string, string>();
        var shapes = new Dictionary<string, int>();
        var (badCalls, circled, plain, tokens, changed) = (0, 0, false, 0, 0);
        var draft = "";
        var shown = "";
        var called = new List<string>();
        var ids = new HashSet<string>();
        try
        {
            for (var step = 0; ; step++)
            {
                token.ThrowIfCancellationRequested();
                var last = step >= AssistantTables.MostSteps || badCalls >= 2 || circled >= 2;
                var answer = await LookStepAsync(messages, last, think: !plain, room, token).ConfigureAwait(false);
                tokens += answer.PromptTokens;
                foreach (var id in ToolConversation.LeftOut(messages))
                    if (keys.Remove(id, out var key)) seen.Remove(key);
                if (answer is { Whole: false, Calls.Count: 0, Content.Length: 0 } && !last && answer.PromptTokens == 0)
                {
                    // A call llama-server could not read: told once, and the second time it answers with what it has.
                    badCalls++;
                    if (badCalls < 2) messages.Add(ToolConversation.Now(AssistantTables.BadCall));
                    continue;
                }
                if (answer.Calls.Count == 0 || last)
                {
                    draft = answer.Content.Trim();
                    // Its thinking used the whole step and it wrote nothing: once more, without thinking, with what it read.
                    if (draft.Length == 0 && !plain)
                    {
                        plain = true;
                        continue;
                    }
                    break;
                }
                messages.Add(ToolConversation.Called(answer.Content, [.. answer.Calls.Select(c => (c.Id, c.Name, ToolConversation.Arguments(c.Arguments) is null ? "{}" : c.Arguments))]));
                foreach (var call in answer.Calls)
                {
                    var key = call.Name + "\n" + call.Arguments;
                    var shape = AssistantTables.Shape(call.Name, call.Arguments);
                    string text;
                    if (!seen.Add(key)) text = AssistantTables.Again;
                    else if ((shapes[shape] = shapes.GetValueOrDefault(shape) + 1) > CirclingAfter)
                    {
                        // Nearly the same look again and again: it is told to answer, and the second time its tools are taken away.
                        text = AssistantTables.Circling;
                        circled++;
                    }
                    else
                    {
                        var look = new Look(call.Name, call.Name == AssistantTables.Query ? TablesOf(call.Arguments) : [], WordsOf(call));
                        looks.Add(look);
                        Show();
                        (text, look.Found) = LookTool(call, tables, facts, turn.Language, local, token);
                        look.State = text.StartsWith("Error", StringComparison.Ordinal) || text.StartsWith("There is no", StringComparison.Ordinal) ? AssistantLookState.Failed : AssistantLookState.Done;
                        Show();
                    }
                    ids.UnionWith(AssistantTables.Ids(text));
                    keys[call.Id] = key;
                    messages.Add(ToolConversation.Answered(call.Id, text));
                    called.Add($"{call.Name} {call.Arguments} → {(text.Length > 600 ? text[..600] : text)}");
                }
            }

            // The check (set D): its answer in numbered pieces, against what it looked at; it can only leave a piece out or take words out of it. With no look there is nothing to check
            // it against: it answers from the conversation or from the facts it starts with, and the check took «¿qué te enseñé en la captura?» out whole (D297's runs).
            shown = draft;
            if (draft.Length > 0 && looks.Count > 0)
            {
                var pieces = AssistantTables.Pieces(draft);
                var (listed, where) = AssistantTables.Numbered(pieces);
                List<JsonObject> asking = [.. messages, new JsonObject { ["role"] = "assistant", ["content"] = draft }, ToolConversation.Now(AssistantTables.CheckAsking(listed, earlier.Count > 0 || turn.FilesTold.Length > 0))];
                if (where.Count > 0 && (room == 0 || ToolConversation.Size(asking) <= room))
                {
                    checking = true;
                    Show();
                    var said = await _assistant.ToolsAsync(new AssistantToolsPrompt(asking, null, true, AssistantTables.StepTokens, AssistantTables.Temperature, AssistantTables.TopP, AssistantTables.TopK), token)
                        .ConfigureAwait(false);
                    tokens += said.PromptTokens;
                    var changes = AssistantTables.Changes(said.Content, said.Whole, where, pieces);
                    if ((changed = changes.Count) > 0) shown = AssistantTables.Without(pieces, where, changes);
                    checking = false;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // «Parar» (222 A): what it looked at stays, as a list that has ended; the turn says that it did not get to answer.
            lock (_assistantSync)
            {
                looks.RemoveAll(l => l.State == AssistantLookState.Going);
                turn.Blocks = looks.Count == 0 ? [] : [new(new AssistantBlockDto(Looks: new AssistantLooksDto(false, false, true, looks.Count, AssistantTables.MostSteps, [.. looks.Select(l => l.Dto())])))];
                turn.Written++;
            }
            throw;
        }

        // D277: Clipper's check of each sentence does not run on these answers. In both measurements it took out right answers and no figure that was not so; the model's own
        // check above stays.
        ended = true;
        (shown, var denied) = CanActNow() ? AssistantDenials.Without(AssistantTables.WithoutIds(shown, ids)) : (AssistantTables.WithoutIds(shown, ids), false);
        var lines = RichLines.Of(shown, facts.Scene.Categories);
        var blocks = new List<AssistantPiece> { lines.Count > 0 ? new(new AssistantBlockDto(Lines: lines)) : Say(Tx(denied ? "Assistant.Say.CanAsk" : "Assistant.Say.Unknown")) };
        if (looks.Count > 0) blocks.Add(new(new AssistantBlockDto(Looks: new AssistantLooksDto(false, false, true, looks.Count, AssistantTables.MostSteps, [.. looks.Select(l => l.Dto())]))));
        blocks = Finishing(turn, blocks);
        lock (_assistantSync)
        {
            turn.Blocks = blocks;
            turn.Told = lines.Count > 0 ? shown : denied ? "said that it can be asked for" : "said it did not find it";
            turn.LookDraft = draft;
            turn.LookShown = shown;
            turn.LookCalls = called;
            turn.Written++;
            turn.State = AssistantTurnState.Done;
        }
        SafeLog(DiagnosticLevels.Info, EventCodes.AssistantChecked, new Dictionary<string, string>
        {
            ["lines"] = lines.Count.ToString(CultureInfo.InvariantCulture), ["changed"] = changed.ToString(CultureInfo.InvariantCulture),
            ["looks"] = looks.Count.ToString(CultureInfo.InvariantCulture), ["seconds"] = watch.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture),
        });
        return tokens;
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
                ? (turn.LookDraft, turn.LookShown, turn.LookCalls ?? []) : (null, null, []);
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
                return await _assistant.ToolsAsync(new AssistantToolsPrompt(sent, last ? null : AssistantTables.Tools(), think, AssistantTables.StepTokens, AssistantTables.Temperature,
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
    (string Text, int? Found) LookTool(AssistantToolCall call, ProjectTables tables, AssistantFacts facts, string language, TimeZoneInfo local, CancellationToken token)
    {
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

    /// <summary>What a look is about in its own words: the file read or compared, the guide's search.</summary>
    static string? WordsOf(AssistantToolCall call)
    {
        if (ToolConversation.Arguments(call.Arguments) is not { } args) return null;
        var text = call.Name switch
        {
            AssistantTables.Read or AssistantTables.Compare => ToolConversation.Text(args["file"]),
            AssistantTables.Guide => ToolConversation.Text(args["search"]),
            AssistantTables.Query => ToolConversation.Text(args["project"]),
            _ => null,
        };
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
