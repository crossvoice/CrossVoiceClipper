using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Guide;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>M9.6 (D303; Technical Architecture §51.5): what the model that looks for itself orders with a tool. The order becomes a command like the first request's; Clipper checks it there and then, so a
/// wrong one goes back to the model with why, and after the model is done the commands become cards (<see cref="ProposeActionsAsync"/>), which always wait for my press. The files and
/// the clips of a card are the ones a query of the model's finds, read by Clipper: whatever a query can tell apart can be ordered.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>An order of a tool: Clipper's answer to the model, and whether a card comes of it.</summary>
    async Task<(string Text, bool Ready)> OrderAsync(string tool, string arguments, ProjectTables tables, LookWork work, AssistantAsked turn, CancellationToken token)
    {
        if (ToolConversation.Arguments(arguments) is not { } args) return ("Error: the arguments are not JSON", false);
        string? Said(string name) => ToolConversation.Text(args[name])?.Trim() is { Length: > 0 } text ? text : null;
        if (tool == AssistantTables.Order && string.Equals(Said("text")?.Trim('"', '.', ' '), AssistantTables.Withdraw, StringComparison.OrdinalIgnoreCase))
        {
            work.Orders.Clear();
            work.Seen.RemoveWhere(k => AssistantTables.Orders.Contains(k[..k.IndexOf('\n')]));
            return ("Taken back: nothing is ordered now, and there is no card.", false);
        }
        var action = Said("action");
        if (tool == AssistantTables.Files && action == AssistantFileWords.Remove)
        {
            // The model tells the two apart by itself: what it had ordered to exclude is excluded, and only what it orders to remove is removed.
            work.Removes = true;
            for (var i = 0; i < work.Orders.Count; i++) if (work.Turned.Remove(work.Orders[i].Command)) work.Orders[i] = Excluded(work.Orders[i].Command);
        }
        var turned = tool == AssistantTables.Files && action == AssistantFileWords.Exclude && !work.Removes && await RemovesAsync(turn, work, token).ConfigureAwait(false);
        if (turned) action = AssistantFileWords.Remove;
        // What fails may be the correction of the one before, which was wrong: that one does not reach a card by itself.
        string Dropped()
        {
            var of = tool is AssistantTables.Files or AssistantTables.Clips ? $"{tool} {action}" : null;
            return of is not null && work.Orders.RemoveAll(o => o.Key == of) > 0 ? $" (The «{Said("action")}» you ordered before this one is taken back too: order again what they want.)" : "";
        }
        try
        {
            var (key, commands) = tool switch
            {
                AssistantTables.Files => FilesOrdered(action ?? "", Said("sql") ?? "", tables, work, token),
                AssistantTables.Clips => ClipsOrdered(Said("action") ?? "", Said("sql") ?? "", Said("to_character"), Said("to_category"), tables, work.Facts, token),
                AssistantTables.Order => await OrderedInWordsAsync(Said("text") ?? "", work.Facts, turn, token).ConfigureAwait(false),
                _ => await MoreOrderedAsync(tool, args, work, turn, token).ConfigureAwait(false),
            };
            var ready = new List<string>();
            foreach (var command in commands)
            {
                // Clipper's own check, now: a name that is not there, or a thing already so, is told to the model while it can still put it right.
                var proposal = Prepare(work.Facts, command);
                if (proposal.Refusal is { } why) return ("Error: " + InEnglish(why) + Dropped(), false);
                ready.Add(proposal.Action is { } made ? InEnglish(made.Title) + (made.Files is { } files ? $" ({AssistantLanguageNames([.. files.Select(f => f.Name)])})"
                    : made.Clips is { } clips ? $" ({AssistantLanguageNames([.. clips.Select(c => $"«{AssistantChat.Cut(c.Text, 50)}»")])})" : "") : "it opens the page");
            }
            // The same order again puts the one before it right: it does not add to it.
            var again = work.Orders.RemoveAll(o => o.Key == key || Against(o.Command, commands)) > 0;
            work.Orders.AddRange(commands.Select(c => (key, c)));
            if (turned) work.Turned.UnionWith(commands);
            return ($"{string.Join("; ", ready)}.{(again ? " (It takes the place of the one you ordered before.)" : "")}\n{AssistantTables.Ready}", true);
        }
        catch (AssistantRefusal why) { return ("Error: " + InEnglish(why.Text) + Dropped(), false); }
        catch (ClipperException ex) when (ex.Code != ErrorCodes.AssistantFailed) { return ("Error: " + InEnglish(ErrorText(ex)) + Dropped(), false); }
        catch (OrderError ex) { return ("Error: " + ex.Message + Dropped(), false); }
    }

    /// <summary>Whether an order says something else about files or clips that a new one is about too: removing a file and excluding it, or rejecting a clip and approving it, cannot both be meant.</summary>
    static bool Against(AssistantCommand before, IReadOnlyList<AssistantCommand> now) => before.Ids is { } those && before.Verb != AssistantVerbs.Change
        && now.Any(c => c.Ids is { } these && c.Verb != AssistantVerbs.Change && OnFiles(c) == OnFiles(before) && those.Overlaps(these));

    /// <summary>An order to remove that the model had written as one to exclude, as it wrote it.</summary>
    static (string Key, AssistantCommand Command) Excluded(AssistantCommand removal) => ("files " + AssistantFileWords.Exclude, removal with
    {
        Verb = AssistantVerbs.FilesExclude, Values = new Dictionary<string, string> { ["leave"] = AssistantFileWords.Exclude }, Said = AssistantFileWords.Exclude + removal.Said?[AssistantFileWords.Remove.Length..],
    });

    /// <summary>What is wrong with an order, said to the model.</summary>
    sealed class OrderError(string message) : Exception(message);

    static string AssistantLanguageNames(IReadOnlyList<string> names) => string.Join(", ", names.Take(20)) + (names.Count > 20 ? $", and {names.Count - 20} more" : "");

    /// <summary>A text of Clipper's in English with its values, for the model.</summary>
    static string InEnglish(AssistantTextDto text)
    {
        string Of(string key) => ScreenNames.Current.Text(Languages.English, key);
        var said = text.Count is { } n ? Of(text.Key + (n == 1 ? ".One" : ".Other")).Replace("{count}", n.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal) : Of(text.Key);
        foreach (var (name, value) in text.Values ?? new Dictionary<string, AssistantValueDto>())
            said = said.Replace("{" + name + "}", value.Kind == AssistantValueKinds.Key ? Of(value.Text) : value.Text, StringComparison.Ordinal);
        return said;
    }

    static (string Key, IReadOnlyList<AssistantCommand> Commands) FilesOrdered(string action, string sql, ProjectTables tables, LookWork work, CancellationToken token)
    {
        var facts = work.Facts;
        if (action is not ("remove" or "exclude" or "include")) throw new OrderError("action is remove, exclude or include");
        if (facts.ProjectId is null) throw new OrderError("no project is open: they have to open it first");
        var ids = Found(sql, tables, token);
        // A source's id would be every file of it, the ones the query left out too.
        if (facts.Sources.Sources.Any(s => ids.Contains(s.Id.ToString("D")))) throw new OrderError("the first column has ids of sources, not of files: select source_items.id, with the same condition");
        var files = Listed(facts.Sources).Select(f => f.File).Where(f => ids.Contains(f.Id.ToString("D"))).ToList();
        if (files.Count == 0) throw new OrderError("the first column has no id of a file of the project: select source_items.id");
        var chosen = files.Select(f => f.Id.ToString("D")).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var called = Called(facts.Sources, files);
        // «The first two», taken by their names, were three: two files of different folders can have the same one.
        if (ByName().IsMatch(sql) && work.Twins.Add(action + sql)
            && files.GroupBy(f => f.Name, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).SelectMany(g => g).Select(called).ToList() is { Count: > 0 } twins)
            throw new OrderError($"you took them by name, and different files have the same one: {AssistantLanguageNames(twins)}. If they mean only some of them, order those by source_items.id, or with the condition, order and limit you found them with. If they mean all, order just the same again.");
        var said = $"{action} {(files.Count == 1 ? "the file" : $"{files.Count} files:")} {AssistantLanguageNames([.. files.Select(called)])}";
        return ("files " + action, [new AssistantCommand(action == "remove" ? AssistantVerbs.FilesRemove : AssistantVerbs.FilesExclude,
            action == "remove" ? new Dictionary<string, string>() : new Dictionary<string, string> { ["leave"] = action }, new HashSet<string>()) { Ids = chosen, Said = said }]);
    }

    /// <summary>A query that takes files by their whole name.</summary>
    [GeneratedRegex(@"\b(?:name|relative_path)\b\s*\)?\s*(?:=|in\b)", RegexOptions.IgnoreCase)]
    private static partial Regex ByName();

    static (string Key, IReadOnlyList<AssistantCommand> Commands) ClipsOrdered(string action, string sql, string? character, string? category, ProjectTables tables, AssistantFacts facts, CancellationToken token)
    {
        var verb = action switch
        {
            "delete" => AssistantVerbs.ClipsDelete,
            "reject" => AssistantVerbs.Reject,
            "approve" => AssistantVerbs.Approve,
            "recover" => AssistantVerbs.Recover,
            "change" => AssistantVerbs.Change,
            _ => throw new OrderError("action is delete, reject, approve, recover or change"),
        };
        if (facts.ProjectId is null) throw new OrderError("no project is open: they have to open it first");
        if (action == "change" && character is null && category is null) throw new OrderError("say to_character or to_category");
        var ids = Found(sql, tables, token);
        var values = new Dictionary<string, string>();
        if (character is not null && action == "change") values["newvoice"] = character;
        if (category is not null && action == "change") values["newcategory"] = category;
        return ("clips " + action, [new AssistantCommand(verb, values, new HashSet<string>())
        {
            Ids = ids, Said = Counted(action, ids.Count) + (action == "change" ? $" to{(character is null ? "" : $" character \"{character}\"")}{(category is null ? "" : $" category \"{category}\"")}" : ""),
        }]);
    }

    static IReadOnlySet<string> Found(string sql, ProjectTables tables, CancellationToken token)
    {
        var (ids, error) = tables.Ids(sql, token);
        return error is not null ? throw new OrderError(error) : ids.Count == 0 ? throw new OrderError("the query finds nothing, so there is no card: look again, or tell them that there is none") : ids;
    }

    /// <summary>An order in words, for everything the first request's table has: that same request reads it, by itself, with the project's names, so it can only become one of Clipper's own commands.</summary>
    async Task<(string Key, IReadOnlyList<AssistantCommand> Commands)> OrderedInWordsAsync(string text, AssistantFacts facts, AssistantAsked turn, CancellationToken token)
    {
        if (text.Length == 0) throw new OrderError("write the order in one sentence");
        var decided = await _assistant.AskAsync(facts.Scene with { Earlier = [] }, text, false, token).ConfigureAwait(false);
        if (AssistantLanguage.Read(decided.Content, facts.Scene.Language) is not { Kind: AssistantReplyKind.Do, Commands: { Count: > 0 } commands })
            throw new OrderError("Clipper does not know that order. Write it another way, use another tool, or tell them that it is done by hand and how.");
        // Some files are told apart by a query, one order for all of them; by their names they would be one order each, and none could take 182.
        if (commands.Any(c => c.Verb is AssistantVerbs.FilesRemove or AssistantVerbs.FilesExclude)) throw new OrderError($"use the tool {AssistantTables.Files} for that, with a query that finds those files");
        // What was said with several voices' names or a link has to be theirs, as in the first request.
        turn.Decided = $"{turn.Decided}\n[order] {text}\n{decided.Content}";
        commands = Deleting(commands, AssistantLanguage.AskedIn(decided.Content));
        return ("order " + string.Join("; ", commands.Select(AssistantLanguage.Write)), await WithTextsAsync(facts, commands, turn, token).ConfigureAwait(false));
    }

    /// <summary>M9.5: the first request's table has no order to delete clips, whose nearest is rejecting them: the line it writes before, in English whatever I write in, keeps which of the two it was.</summary>
    static IReadOnlyList<AssistantCommand> Deleting(IReadOnlyList<AssistantCommand> commands, string asked) => !commands.Any(c => c.Verb == AssistantVerbs.Reject) || !DeleteWords().IsMatch(QuotedText().Replace(asked, " "))
        ? commands : [.. commands.Select(c => c.Verb == AssistantVerbs.Reject ? c with { Verb = AssistantVerbs.ClipsDelete, Said = "delete" + AssistantLanguage.Write(c)["reject".Length..] } : c)];

    [GeneratedRegex(@"\b(?:delet(?:e|es|ed|ing)|eras(?:e|es|ed|ing)|get(?:ting)? rid of|wipe|destroy)\b", RegexOptions.IgnoreCase)]
    private static partial Regex DeleteWords();

    /// <summary>What the last answer looked for, when a question goes on from it: «delete those» is about the ones its query found, by the same condition (M9.6). Called inside _assistantSync.</summary>
    static string LookedBefore(AssistantTalk talk, AssistantAsked turn)
    {
        var before = talk.Turns.TakeWhile(t => t != turn).LastOrDefault(t => t.State is AssistantTurnState.Done or AssistantTurnState.Cancelled);
        if (before is not { Look: { Queries.Count: > 0 } work } || before.Project != turn.Project) return "";
        return "\n\n(What you looked up for your answer before this one. If they go on about the same ones, take them with the same condition, order and limit, not by their names, which can repeat:\n" + string.Join('\n', work.Queries.TakeLast(3)) + ")";
    }

    /// <summary>What an answer that looked goes on with, once it has let go of the model: the cards of what it ordered, or the internet.</summary>
    async Task AfterLooksAsync(AssistantTalk talk, AssistantAsked turn, CancellationToken token)
    {
        LookWork? work;
        lock (_assistantSync) work = turn is { Look: { Waiting: false } there, State: AssistantTurnState.Answering } ? there : null;
        if (work is null) return;
        token.ThrowIfCancellationRequested();
        if (work.Orders.Count > 0)
        {
            // Its cards end the turn: what it also wanted to look for on the internet is not done, and is said.
            if (work.NotSearched || work.Goes is not null)
            {
                var after = turn.Finishing;
                lock (_assistantSync) turn.Finishing = blocks => [.. after?.Invoke(blocks) ?? blocks, Say(Tx("Assistant.Say.NotSearched"))];
            }
            await ProposeActionsAsync(turn, work.Facts, [.. work.Orders.Select(o => o.Command)], ordered: true).ConfigureAwait(false);
        }
        else if (work.Goes is { } about) await WebAsync(talk, turn, about, token, work.Unsent).ConfigureAwait(false);
    }

    // ------------------------------------------------------------------ an answer that speaks of a card that is not there (M9.7)

    /// <summary>The sentences of an answer that speak of a card, a button or something done, when there is none. The caller holds the model's turn. A model that does not answer this takes nothing out: the
    /// answer is shown as it is.</summary>
    async Task<IReadOnlyList<int>> ClaimsAsync(AssistantAsked turn, string listed, int sentences, CancellationToken token)
    {
        if (sentences == 0) return [];
        List<string> there;
        lock (_assistantSync) there = _talks.Values.FirstOrDefault(t => t.Turns.Contains(turn)) is { } talk ? [.. talk.Turns.TakeWhile(t => t != turn).TakeLast(6).SelectMany(t => ActedNow(t))] : [];
        try
        {
            var said = await _assistant.FillAsync(AssistantClaims.Form(turn.Question.Length > 0 ? turn.Question : turn.Asked, listed, sentences, there), token).ConfigureAwait(false);
            return AssistantClaims.Read(said.Content, sentences);
        }
        catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed)
        {
            SafeLog(DiagnosticLevels.Warning, ex.Code, ex.Args, ex.Detail);
            return [];
        }
    }

    /// <summary>D304: whether what they ask is in the project's own files, so no search is asked for. The caller holds the model's turn. A model that does not answer this lets it go.</summary>
    async Task<bool> OnFilesAsync(AssistantAsked turn, LookWork work, CancellationToken token)
    {
        if (work.Facts.ProjectId is null || work.Facts.Sources.Sources.Count == 0) return false;
        return await AskedApartAsync(turn, WebFacts.WhereForm, token).ConfigureAwait(false) == WebFacts.InFiles;
    }

    /// <summary>D303: whether files the model wants to exclude are to be removed, by what I wrote. One that asks for both, or whose words do not say, is left as the model ordered it.</summary>
    async Task<bool> RemovesAsync(AssistantAsked turn, LookWork work, CancellationToken token) =>
        (work.FileAction ??= await AskedApartAsync(turn, AssistantFileWords.ActionForm, token).ConfigureAwait(false) ?? "") == AssistantFileWords.Remove;

    /// <summary>One word about my message, with the one before it, in a request of its own; null when the model does not answer it.</summary>
    async Task<string?> AskedApartAsync(AssistantAsked turn, Func<string, string, AssistantForm> form, CancellationToken token)
    {
        string before;
        lock (_assistantSync) before = _talks.Values.FirstOrDefault(t => t.Turns.Contains(turn))?.Turns.TakeWhile(t => t != turn).LastOrDefault()?.Question ?? "";
        try { return (await _assistant.FillAsync(form(turn.Question.Length > 0 ? turn.Question : turn.Asked, before), token).ConfigureAwait(false)).Content.Trim(); }
        catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed)
        {
            SafeLog(DiagnosticLevels.Warning, ex.Code, ex.Args, ex.Detail);
            return null;
        }
    }

    /// <summary>An answer without those sentences, read again when some went: what is left may have leaned on them.</summary>
    async Task<string> WithoutClaimsAsync(AssistantAsked turn, string answer, CancellationToken token)
    {
        for (var pass = 0; pass < 2; pass++)
        {
            var pieces = AssistantTables.Pieces(answer);
            var (listed, where) = AssistantTables.Numbered(pieces);
            var flagged = await ClaimsAsync(turn, listed, where.Count, token).ConfigureAwait(false);
            if (flagged.Count == 0) break;
            answer = AssistantTables.Without(pieces, where, flagged.ToDictionary(n => n, _ => (string?)null));
        }
        return answer;
    }
}
