using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>D298 (Technical Architecture §50): the assistant takes single files out of the project, or excludes and includes them, by name or by a rule about their names. Each file
/// is on the card with its mark, its clips and, when it is taken out, the copy of it that stays (M7.4's comparison).</summary>
public sealed partial class ClipperEngine
{
    /// <summary>Several lines of the same order about files are one: «quita el 3 y el 7» is one card with both.</summary>
    static IReadOnlyList<AssistantCommand> Together(IReadOnlyList<AssistantCommand> commands)
    {
        static string? Order(AssistantCommand c) => c.Verb is AssistantVerbs.FilesRemove or AssistantVerbs.FilesExclude ? $"{c.Verb} {c["leave"]}" : null;
        var together = new List<AssistantCommand>();
        foreach (var command in commands)
        {
            var at = Order(command) is { } order ? together.FindIndex(c => Order(c) == order) : -1;
            if (at < 0) together.Add(command);
            else together[at] = together[at] with { Also = [.. together[at].Also, command] };
        }
        return together;
    }

    /// <summary>M9.6 (D303): whether an order about files is told apart by what only the project knows, so it is looked for there instead of going to a card as it was understood: its line, which is
    /// in English whatever language I write in, speaks of a length, a size, a language, a date or having no clips; its rule finds no file, or has words that I did not say; or it takes files out of the
    /// folder I named. («Remove everything from the Interviews folder that is in English» was a card with the twelve files of both folders whose name does not have «Nora».)</summary>
    static bool NeedsLook(AssistantFacts facts, IReadOnlyList<AssistantCommand> commands, string asked, AssistantAsked turn, IReadOnlyList<AssistantAsked> before)
    {
        var mine = commands.Where(OnFiles).ToList();
        if (facts.ProjectId is null || mine.Count == 0) return false;
        var line = QuotedText().Replace(asked, " ");
        if (Measured().IsMatch(line) || Languages.Roster.Any(l => line.Contains(l.EnglishName.Split(' ')[0], StringComparison.OrdinalIgnoreCase))) return true;
        var files = Listed(facts.Sources);
        var rules = mine.SelectMany(AssistantFileWords.Rules).ToList();
        if (rules.Any(r => AssistantFileRules.Of([(r.Which, r.Words)], files) is { Files.Count: 0, Found: [AssistantFileRules.Outcome.Nothing] })) return true;
        // The question before counts too: «those», after asking which ones end with something.
        var said = $"{turn.Question}\n{(before.Count > 0 ? before[0].Question : "")}";
        if (rules.Any(r => r.Which != AssistantFileRules.Named && !AssistantFileWords.Said(said, r.Words))) return true;
        if (before.Count == 0 && rules.Any(r => r.Which == AssistantFileRules.Named && !AssistantFileWords.Said(said, AssistantFileRules.Stem(r.Words)))) return true;
        if (AssistantFileWords.Keeps(asked)) return false;
        var words = " " + AssistantLanguage.Key(turn.Question) + " ";
        List<Guid> folders = [.. facts.Sources.Sources.Where(s => s.Kind == SourceKind.Folder && AssistantLanguage.Key(s.Name) is { Length: > 0 } key && words.Contains(" " + key + " ", StringComparison.Ordinal)).Select(s => s.Id)];
        return folders.Count > 0 && Taken(facts, mine) is var taken && files.Any(f => taken.Contains(f.File.Id) && !folders.Contains(f.File.SourceId));
    }

    [GeneratedRegex(@"\b(?:minutes?|mins?|seconds?|secs?|hours?|hrs?|long(?:er|est)?|short(?:er|est)?|lasts|lasting|durations?|lengths?|sizes?|megabytes?|gigabytes?|mb|gb|big(?:ger|gest)?|large[rst]*|small(?:er|est)?|heav(?:y|ier|iest)|languages?|spoken|"
        + @"(?:no|without|without any|have|with) clips?|added|dates?|yesterday|today|week|month|failed|extracted|transcribed|phrases|nobody|empty)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Measured();
    [GeneratedRegex("[\"«“][^\"»”]*[\"»”]")]
    private static partial Regex QuotedText();

    static bool OnFiles(AssistantCommand command) => command.Verb is AssistantVerbs.FilesRemove or AssistantVerbs.FilesExclude;

    /// <summary>What a message orders or asks about files (§50.2), from what the first request understood of it: an order that it then took for a question, or whose files it wrote one by one, is
    /// read again; «exclúyelo» is about the files Clipper found for the question before; and a question about files with some name is given Clipper's own look at them.</summary>
    /// <param name="before">The last questions asked with this project open, the newest first.</param>
    /// <returns>The reply to go on with, and what is said when it is not sure which files are to stay.</returns>
    async Task<(AssistantReply Reply, AssistantTextDto? Unsure)> OnFilesAsync(AssistantAsked turn, AssistantFacts facts, AssistantReply reply, string asked, IReadOnlyList<AssistantAsked> before, CancellationToken token)
    {
        if (facts.ProjectId is null || turn.Pasted is not null) return (reply, null);
        List<string> names = [.. Listed(facts.Sources).Select(f => f.Name)];
        asked = AssistantFileWords.OfNames(asked, Foldered(facts));
        var commands = reply.Commands;
        var keeps = AssistantFileWords.Keeps(asked);
        var found = before is [{ Files: { Count: > 0 } last }, ..] ? last : null;
        // With images, what they show may be what says which files: the line does not know of it, and an order that was not taken for one is answered with them.
        var pictured = turn.Images.Count > 0;
        if (reply.Kind == AssistantReplyKind.Do)
        {
            var taking = commands.Where(c => OnFiles(c) || c.Verb == AssistantVerbs.SourceDelete).ToList();
            bool Leaves(IReadOnlyList<AssistantCommand> ordered) => LeavesThem(facts, ordered, asked, turn, before);
            // «Keep only these and delete the rest» is one order with a rule turned round, and no source that holds one of those that stay.
            if (keeps && taking.Count > 0 && !Leaves(taking))
            {
                var ordered = await FilesOrderedAsync(turn, facts, asked, before, names, reads: true, token).ConfigureAwait(false);
                // A rule does not know of folders: with one that stays whole, what was written one by one, when it takes nothing of it.
                var whole = TurnedRound(facts, ordered) is { Folder: true } stay && !Taken(facts, taking).Overlaps(stay.Files) && !Takes(facts, taking, AssistantFileWords.Stays(asked, Foldered(facts), found));
                if (!whole && !Leaves(ordered)) return (reply with { Commands = [.. commands.Where(c => !taking.Contains(c))] }, Tx("Assistant.Refuse.Files.Keep"));
                if (!whole) commands = [.. ordered, .. commands.Where(c => !taking.Contains(c))];
            }
            else if (keeps || pictured) { }
            // The line says a rule, or names a file the message has, and what follows does not: «remove source «Temporada 1»» for one that is not there.
            else if (taking.Count > 0 && AssistantFileWords.Read(asked, turn.Question, names) is { } read
                && AssistantFileWords.Corrects(read, [.. taking.SelectMany(c => OnFiles(c) ? AssistantFileWords.Rules(c) : [new FileRule(AssistantFileRules.Named, c["source"] ?? "")])], turn.Question, names))
                commands = [read, .. commands.Where(c => !taking.Contains(c))];
            else commands = ThoseFiles(commands, asked, turn.Question, before);
            reply = reply with { Commands = commands };
        }
        else if (!pictured && reply is { Kind: AssistantReplyKind.Cannot, Reason: AssistantReasons.HowTo or AssistantReasons.ByHand or AssistantReasons.Other } && AssistantFileWords.Order(asked, names, found) is { } order
            && !AssistantRepeatWords.AsksAbout(turn.Question))
        {
            // The words that tell a question from an order are known in Spanish and English: in another language the request for the files alone tells it.
            var known = AssistantTongue.Of(turn.Question, turn.Shown) is Languages.Spanish or Languages.English;
            var ordered = known && found is not null && !keeps && !AssistantFileWords.SaysRule(turn.Question) && AssistantFileWords.Points(asked, found)
                ? [AssistantFileWords.Command(order, found)] : await FilesOrderedAsync(turn, facts, asked, before, names, reads: known && AssistantFileWords.OfFiles(asked), token).ConfigureAwait(false);
            if (!keeps) ordered = ThoseFiles(ordered, asked, turn.Question, before);
            if (ordered.Count > 0)
            {
                commands = ordered;
                if (keeps && !LeavesThem(facts, ordered, asked, turn, before)) return (reply with { Kind = AssistantReplyKind.Do, Reason = null, Page = null }, Tx("Assistant.Refuse.Files.Keep"));
                reply = reply with { Kind = AssistantReplyKind.Do, Commands = ordered, Reason = null, Page = null };
            }
        }
        if (reply.Kind == AssistantReplyKind.Do) turn.Files = Together(commands).Where(OnFiles).ToList() is [var only] ? AssistantFileWords.Rules(only) : null;
        else if (!pictured && AssistantFileWords.Asked(asked, turn.Question, names) is { } rule)
        {
            turn.Files = [rule];
            var those = AssistantFileRules.Of([(rule.Which, rule.Words)], Listed(facts.Sources)).Files;
            turn.FilesTold = AssistantFileWords.Told(rule, [.. those.Select(Called(facts.Sources, those))]);
        }
        return (reply, null);
    }

    /// <summary>The files of an order: from the line the first request understood it by when Clipper can read them there, else from a request for them alone.</summary>
    /// <param name="reads">Whether that line is sure to be an order about files; if not, only that request tells it.</param>
    async Task<IReadOnlyList<AssistantCommand>> FilesOrderedAsync(AssistantAsked turn, AssistantFacts facts, string asked, IReadOnlyList<AssistantAsked> before, IReadOnlyList<string> names, bool reads, CancellationToken token)
    {
        if (reads && AssistantFileWords.Read(asked, turn.Question, names) is { } read) return [read];
        // «Delete the others», «keep those and delete the rest»: the rule of the question before it, turned round.
        if (before is [{ Files: [var found] }, ..] && found.Which != AssistantFileRules.Named && !AssistantFileRules.Turned(found.Which) && AssistantFileWords.Keeps(asked) && !AssistantFileWords.SaysRule(turn.Question)
            && AssistantFileWords.Points(asked, [found]) && AssistantFileWords.Order(asked, names, [found]) is { } order) return [AssistantFileWords.Command(order, AssistantFileWords.Turn(found))];
        var last = before.Count > 0 ? before[0].Question : null;
        var files = Foldered(facts);
        AssistantAnswer answer;
        try { answer = await _assistant.FillAsync(AssistantFileWords.Form(turn.Question, asked, last, files), token).ConfigureAwait(false); }
        // It did not answer: what the first request said stays as it was.
        catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed) { return []; }
        turn.FilesAgain = answer.Content;
        return answer.Whole ? AssistantFileWords.Written(answer.Content, $"{turn.Question}\n{last}", files) : [];
    }

    /// <summary>The project's files, in Fuentes' order, each with its folder, or null for one added on its own.</summary>
    static List<(string Name, string? Folder)> Foldered(AssistantFacts facts) =>
        [.. Listed(facts.Sources).Select(f => (f.Name, facts.Sources.Sources.First(s => s.Id == f.File.SourceId) is { Kind: SourceKind.Folder } folder ? folder.Name : null))];

    /// <summary>Whether an order would take a file that its line says that stays, or one out of the folder it takes them from.</summary>
    static bool Takes(AssistantFacts facts, IReadOnlyList<AssistantCommand> ordered, AssistantFileWords.Stay stays)
    {
        var (files, taken) = (Listed(facts.Sources), Taken(facts, Together(ordered)));
        return stays.Files.Any(i => taken.Contains(files[i].File.Id)) || stays.Within is { } within && taken.Except(within.Select(i => files[i].File.Id)).Any();
    }

    /// <summary>Whether an order that leaves some files can be shown: it does one thing, takes none of the files that stay, and is sure of which they are: it takes just all the others, or some that
    /// it says («Faro 01 and 02 but not 03»), or has a rule turned round with my words.</summary>
    static bool LeavesThem(AssistantFacts facts, IReadOnlyList<AssistantCommand> ordered, string asked, AssistantAsked turn, IReadOnlyList<AssistantAsked> before)
    {
        var stays = AssistantFileWords.Stays(asked, Foldered(facts), before is [{ Files: { Count: > 0 } found }, ..] ? found : null);
        if (ordered.DistinctBy(c => (c.Verb == AssistantVerbs.SourceDelete ? AssistantVerbs.FilesRemove : c.Verb, c["leave"])).Count() != 1 || Takes(facts, ordered, stays)) return false;
        var rules = ordered.Where(OnFiles).SelectMany(AssistantFileWords.Rules).ToList();
        var turned = rules.Where(r => AssistantFileRules.Turned(r.Which)).ToList();
        if (!stays.Unsure && (stays.Some ? stays.Within is not null || turned.Count < rules.Count || rules.Count == 0 : Taken(facts, Together(ordered)).Count == Listed(facts.Sources).Count - stays.Files.Count)) return true;
        var said = $"{turn.Question}\n{asked}\n{(before.Count > 0 ? before[0].Question : "")}";
        return !stays.Some && ordered.All(OnFiles) && TurnedRound(facts, ordered) is { Folder: false } stay && !Taken(facts, Together(ordered)).Overlaps(stay.Files)
            && turned.All(r => AssistantFileWords.Said(said, r.Words)) && (!stays.Unsure || turned.Count >= stays.Parts);
    }

    /// <summary>The files that stay by the rules turned round of an order, and whether they are a folder's; null when it has none, so it does not say which.</summary>
    static (HashSet<Guid> Files, bool Folder)? TurnedRound(AssistantFacts facts, IReadOnlyList<AssistantCommand> ordered)
    {
        var rules = ordered.SelectMany(AssistantFileWords.Rules).Where(r => AssistantFileRules.Turned(r.Which)).ToList();
        if (rules.Count == 0) return null;
        var folders = facts.Sources.Sources.Where(s => s.Kind == SourceKind.Folder && rules.Any(r => AssistantLanguage.Key(s.Name) == AssistantLanguage.Key(r.Words))).Select(s => s.Id).ToHashSet();
        var files = Listed(facts.Sources);
        return ([.. files.Where(f => folders.Contains(f.File.SourceId)).Select(f => f.File.Id),
            .. rules.SelectMany(r => AssistantFileRules.Of([(AssistantFileRules.Plain(r.Which), r.Words)], files).Files).Select(f => f.Id)], folders.Count > 0);
    }

    /// <summary>The files some orders would take out or exclude, a whole source's too.</summary>
    static HashSet<Guid> Taken(AssistantFacts facts, IReadOnlyList<AssistantCommand> commands)
    {
        var files = Listed(facts.Sources);
        var sources = commands.Where(c => c.Verb == AssistantVerbs.SourceDelete).Select(c => AssistantLanguage.Resolve(c["source"] ?? "", [.. facts.Sources.Sources.Select(s => s.Name)])).ToHashSet();
        var whole = facts.Sources.Sources.Where(s => sources.Contains(s.Name)).Select(s => s.Id).ToHashSet();
        return [.. files.Where(f => whole.Contains(f.File.SourceId)).Select(f => f.File.Id),
            .. commands.Where(OnFiles).SelectMany(c => AssistantFileRules.Of([.. AssistantFileWords.Rules(c).Select(r => (r.Which, r.Words))], files).Files).Select(f => f.Id)];
    }

    /// <summary>«Exclúyelo», «delete those»: an order that names no file by itself is about the ones Clipper found for the question before it, by that question's rule, whatever the model
    /// wrote from the answer it had given. One of them («the second») stays as it was written; and of an earlier question, only its same words with another rule are put right.</summary>
    static IReadOnlyList<AssistantCommand> ThoseFiles(IReadOnlyList<AssistantCommand> commands, string asked, string question, IReadOnlyList<AssistantAsked> before)
    {
        var mine = commands.Where(OnFiles).ToList();
        if (mine.Count == 0 || AssistantFileWords.Picks(asked) || AssistantFileWords.Keeps(asked) || mine.DistinctBy(c => (c.Verb, c["leave"])).Count() > 1 || AssistantFileWords.SaysRule(question)) return commands;
        var written = mine.SelectMany(AssistantFileWords.Rules).ToList();
        var itself = written.Any(r => AssistantFileWords.Has(question, r.Words));
        // The same words with another rule: «containing [OLD]», for the ones that end with it.
        bool Alike(IReadOnlyList<FileRule>? f) => f is { Count: 1 } && f[0].Which != AssistantFileRules.Named
            && written.All(r => r.Which != AssistantFileRules.Named && AssistantLanguage.Key(r.Words) == AssistantLanguage.Key(f[0].Words));
        var meant = before is [{ Files: { Count: > 0 } found }, ..]
            // Another file, named in words that are not in its name («the sound test too»), is that file.
            ? AssistantFileWords.Points(asked, found) && (!itself || AssistantFileWords.Those(asked)) || !itself && Alike(found) ? found : null
            : itself ? null : before.Select(t => t.Files).FirstOrDefault(Alike);
        if (meant is null) return commands;
        var one = AssistantFileWords.Command((mine[0].Verb, mine[0]["leave"]), meant);
        return [.. commands.Select(c => c == mine[0] ? one : c).Where(c => !mine.Contains(c))];
    }

    /// <summary>The project's sources as they are now: the question's were read before the model answered, and a copy may have been taken out or excluded since.</summary>
    ProjectSources SourcesNow(AssistantFacts facts)
    {
        lock (_sync) return ProjectStore.ReadSources(ProjectFolder(facts.ProjectId!.Value));
    }

    static List<(string Name, SourceItemRecord File)> Listed(ProjectSources sources) =>
        [.. sources.Sources.OrderBy(s => s.Position).SelectMany(s => Shown(sources, s.Id)).Select(i => (i.Name, i))];

    /// <summary>The files an order names, in Fuentes' order, and its rules in words: the ones that took something, and the ones that found nothing.</summary>
    static (List<SourceItemRecord> Files, List<AssistantTextDto> Rules) FilesOf(AssistantFacts facts, ProjectSources sources, AssistantCommand command)
    {
        var orders = command.Also.Prepend(command).ToList();
        // M9.6 (D303): the ones a query found, whatever it looked at (their length, their size, their language…): the card lists each one.
        var ids = orders.Where(c => c.Ids is not null).SelectMany(c => c.Ids!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (orders.All(c => c.Ids is not null))
        {
            List<SourceItemRecord> those = [.. Listed(sources).Select(f => f.File).Where(f => ids.Contains(f.Id.ToString("D")))];
            return those.Count > 0 ? (those, []) : throw new AssistantRefusal(Tx("Assistant.Refuse.Which.File"), new AssistantPlaceDto(AssistantPages.Sources, facts.ProjectId));
        }
        List<(string Rule, string Words)> asked = [.. orders.Where(c => c.Ids is null).Select(c => (c["which"] ?? AssistantFileRules.Named, c["text"] ?? ""))];
        var (files, found) = AssistantFileRules.Of(asked, Listed(sources));
        AssistantTextDto? Said(int i)
        {
            var (rule, words) = asked[i];
            return found[i] switch
            {
                AssistantFileRules.Outcome.Several => Tx("Assistant.Refuse.Several", ("name", TextOf(words))),
                AssistantFileRules.Outcome.Every => Tx("Assistant.Refuse.Files.All", ("text", TextOf(words))),
                AssistantFileRules.Outcome.Nothing => RuleKey(AssistantFileRules.Plain(rule)) is { } key ? Tx("Assistant.Refuse.Files." + key, ("text", TextOf(words))) : Tx("Assistant.Refuse.NotFound.File", ("name", TextOf(words))),
                _ => RuleKey(rule) is { } key ? Tx("Assistant.Files." + key, ("text", TextOf(words))) : null,
            };
        }
        if (files.Count == 0)
        {
            var why = Enumerable.Range(0, asked.Count).Where(i => found[i] != AssistantFileRules.Outcome.Taken).OrderBy(i => found[i] != AssistantFileRules.Outcome.Several).Select(Said).FirstOrDefault();
            throw new AssistantRefusal(why ?? Tx("Assistant.Refuse.Which.File"), new AssistantPlaceDto(AssistantPages.Sources, facts.ProjectId));
        }
        var all = files.Select(f => f.Id).ToHashSet();
        return ([.. Listed(sources).Select(f => f.File).Where(f => all.Contains(f.Id) || ids.Contains(f.Id.ToString("D")))], [.. Enumerable.Range(0, asked.Count).Select(Said).OfType<AssistantTextDto>()]);
    }

    /// <summary>How a card names a file: with its folder when another one has the same name, or when the card's files come from several folders.</summary>
    static Func<SourceItemRecord, string> Called(ProjectSources sources, IReadOnlyCollection<SourceItemRecord> files)
    {
        var shown = Listed(sources).Select(f => f.File).ToList();
        SourceRecord Of(SourceItemRecord file) => sources.Sources.First(s => s.Id == file.SourceId);
        var several = files.Select(Of).Where(s => s.Kind == SourceKind.Folder).DistinctBy(s => s.Id).Count() > 1;
        return file =>
        {
            var source = Of(file);
            var alike = shown.Where(o => o.Id != file.Id && string.Equals(o.Name, file.Name, StringComparison.OrdinalIgnoreCase)).ToList();
            if (source.Kind != SourceKind.Folder || !several && alike.Count == 0) return file.Name;
            var below = alike.Any(o => o.SourceId == file.SourceId) ? Path.GetDirectoryName(file.RelativePath) : null;
            return $"{file.Name} · {source.Name}{(string.IsNullOrEmpty(below) ? "" : "/" + below.Replace('\\', '/'))}";
        };
    }

    static string? RuleKey(string rule) => rule switch
    {
        AssistantFileRules.Starts => "Starts",
        AssistantFileRules.Ends => "Ends",
        AssistantFileRules.Holds => "Holds",
        AssistantFileRules.NotStarts => "NotStarts",
        AssistantFileRules.NotEnds => "NotEnds",
        AssistantFileRules.NotHolds => "NotHolds",
        _ => null,
    };

    static string NamesOf(IReadOnlyCollection<SourceItemRecord> files, Func<SourceItemRecord, string> called) => string.Join(", ", files.Take(6).Select(called)) + (files.Count > 6 ? ", …" : "");

    /// <summary>«Exclude» or «include again» the files an order names. «Deshacer» puts back the ones it changed.</summary>
    AssistantAction ExcludeTheFiles(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var exclude = command["leave"] != "include";
        var sources = SourcesNow(facts);
        var (named, rules) = FilesOf(facts, sources, command);
        var files = named.Where(f => f.Excluded != exclude).ToList();
        if (files.Count == 0) throw Refuse(exclude ? "Files.Excluded" : "Files.Included");
        var called = Called(sources, files);
        IReadOnlyDictionary<Guid, (int Clips, int Published)> clips;
        lock (_sync) clips = ProjectStore.CountClipsOf(ProjectFolder(project), [.. files.Select(f => f.Id)]);
        AssistantTextDto Done(IReadOnlyCollection<SourceItemRecord> done) => Tn(exclude ? "Assistant.Do.ExcludeRepeats.Done" : "Assistant.Do.FilesInclude.Done", done.Count, ("names", TextOf(NamesOf(done, called))));
        return new AssistantAction
        {
            Verb = AssistantVerbs.FilesExclude, Title = Tn(exclude ? "Assistant.Do.ExcludeRepeats.Title" : "Assistant.Do.FilesInclude.Title", files.Count),
            Details = [.. rules, Tx(exclude ? "Assistant.Do.Exclude.Detail" : "Assistant.Do.FilesInclude.Detail"), CanUndo],
            Button = Button(exclude ? "Exclude" : "Include"), Done = Done(files),
            Files = [.. files.Select(f => new AssistantFileDto(f.Id, called(f), Tx("Assistant.Files.Clips", ("clips", CountOf("Assistant.Unit.Clips", clips.GetValueOrDefault(f.Id).Clips)),
                ("published", CountOf("Assistant.Unit.Published", clips.GetValueOrDefault(f.Id).Published))), f.DurationMs))],
            Look = () => FilesNow(project, files),
            Link = GoTo(new AssistantPlaceDto(AssistantPages.Sources, project)),
            Do = (marked, _) =>
            {
                List<SourceItemRecord> chosen = [.. files.Where(f => marked is null || marked.Contains(f.Id.ToString("D")))];
                if (chosen.Count == 0) throw new ClipperException(ErrorCodes.InvalidRequest, "no file marked");
                SetFilesExcluded(project, chosen, exclude);
                return Did(Undo(() =>
                {
                    lock (_sync)
                    {
                        var now = ProjectStore.ReadSources(ProjectFolder(project)).Items.ToDictionary(i => i.Id);
                        return chosen.All(f => now.TryGetValue(f.Id, out var i) && i.Excluded == exclude);
                    }
                }, () => SetFilesExcluded(project, chosen, !exclude)), Done(chosen));
            },
        };
    }

    /// <summary>What a card about files looks at again when it is pressed: a file excluded, included or gone meanwhile means it does nothing.</summary>
    string FilesNow(Guid project, IEnumerable<SourceItemRecord> files)
    {
        lock (_sync)
        {
            var now = ProjectStore.ReadSources(ProjectFolder(project)).Items.ToDictionary(i => i.Id);
            return string.Join('|', files.Select(f => now.TryGetValue(f.Id, out var i) ? i.Excluded ? "x" : "o" : "gone"));
        }
    }

    /// <summary>Excludes or includes files, source by source; when one fails, the ones already changed go back, so nothing is left half done without «Deshacer».</summary>
    void SetFilesExcluded(Guid project, IEnumerable<SourceItemRecord> files, bool to)
    {
        var done = new List<IGrouping<Guid, Guid>>();
        try
        {
            foreach (var source in files.GroupBy(f => f.SourceId, f => f.Id))
            {
                SetItemsExcluded(project, source.Key, new SourceItemsExcludeRequest([.. source], to));
                done.Add(source);
            }
        }
        catch
        {
            foreach (var source in done)
                try { SetItemsExcluded(project, source.Key, new SourceItemsExcludeRequest([.. source], !to)); }
                catch (ClipperException) { }
            throw;
        }
    }

    /// <summary>«Remove source «ep 3.mkv»» when no source has that name but a file of a folder does: the order about that file, or null.</summary>
    static AssistantCommand? FileSaidAsSource(AssistantFacts facts, AssistantCommand command)
    {
        if (command["source"] is not { } name) return null;
        var files = Listed(facts.Sources);
        // A source of just that name is the source; then a file of just that name; then a source that can be meant, and a file.
        List<string> sources = [.. facts.Sources.Sources.Select(s => s.Name)];
        if (sources.Any(s => AssistantLanguage.Key(s) == AssistantLanguage.Key(name))) return null;
        if (!files.Any(f => AssistantFileRules.Is(f.Name, name)) && AssistantLanguage.Resolve(name, sources) is not null) return null;
        return AssistantFileRules.Of([(AssistantFileRules.Named, name)], files).Files.Count == 0 ? null
            : new AssistantCommand(AssistantVerbs.FilesRemove, new Dictionary<string, string> { ["which"] = AssistantFileRules.Named, ["text"] = name }, new HashSet<string>());
    }

    /// <summary>What stays in the project of a file taken out: a copy, or a longer file that holds it.</summary>
    enum CopyState { None, Same, Inside, Excluded, Leaves, Unknown }

    /// <summary>«Remove» the files an order names, on a deletion card: what goes with them, and of each one its clips and whether what it says stays in another file (M7.4). A file that
    /// could not be compared is told as not known, never as the only one.</summary>
    AssistantAction RemoveTheFiles(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        // «Quita la carpeta «Temporada 1»»: a whole source is told as a source.
        if (command.Also.Count == 0 && command["which"] is AssistantFileRules.Named && command["text"] is { } name
            && facts.Sources.Sources.Where(s => AssistantLanguage.Key(s.Name) == AssistantLanguage.Key(name)).ToList() is [{ Kind: SourceKind.Folder } folder])
            return DeleteTheSource(facts, new AssistantCommand(AssistantVerbs.SourceDelete, new Dictionary<string, string> { ["source"] = AssistantLanguage.Shown(folder.Name) }, new HashSet<string>()));
        var sources = SourcesNow(facts);
        var (files, rules) = FilesOf(facts, sources, command);
        var called = Called(sources, files);
        var leaving = files.Select(f => f.Id).ToHashSet();
        var copies = files.ToDictionary(f => f.Id, f => CopyOf(facts, sources, f, leaving));
        // The files whose staying the card tells: if one of them goes or is excluded meanwhile, the card is no longer so.
        List<SourceItemRecord> told = [.. files, .. copies.Values.Select(c => c.Other).OfType<SourceItemRecord>().DistinctBy(i => i.Id).Where(i => !leaving.Contains(i.Id))];
        // A file of a folder takes the composed phrases with pieces of it; a source of its own leaves them, since they have their own audio (D235).
        List<Guid> inFolders = [.. files.Where(f => sources.Sources.First(s => s.Id == f.SourceId).Kind == SourceKind.Folder).Select(f => f.Id)];
        (ItemsImpact All, int Composed, IReadOnlyDictionary<Guid, ItemsImpact> Each) Now()
        {
            lock (_sync)
            {
                var at = ProjectFolder(project);
                return (ProjectStore.ReadItemsImpact(at, [.. leaving]), inFolders.Count == 0 ? 0 : ProjectStore.ReadItemsImpact(at, inFolders).Composed, ProjectStore.ReadImpactOfEach(at, [.. leaving]));
            }
        }
        var (impact, composed, each) = Now();
        AssistantTextDto Note(SourceItemRecord file)
        {
            var (state, other, percent) = copies[file.Id];
            return Tx("Assistant.Do.FilesRemove." + state, ("clips", CountOf("Assistant.Unit.Clips", each[file.Id].Clips)),
                ("published", CountOf("Assistant.Unit.Published", each[file.Id].Published)), ("name", TextOf(other is null ? "" : called(other))), ("percent", NumberOf(percent)));
        }
        var details = new List<AssistantTextDto>(rules)
        {
            Tx("Assistant.Do.SourceDelete.Holds", ("files", CountOf("Assistant.Unit.Files", files.Count)), ("phrases", CountOf("Assistant.Unit.Phrases", impact.Phrases)),
                ("clips", CountOf("Assistant.Unit.Clips", impact.Clips)), ("published", CountOf("Assistant.Unit.Published", impact.Published))),
        };
        if (impact.Samples > 0) details.Add(Tn("Assistant.Do.FilesRemove.Samples", impact.Samples));
        if (composed > 0) details.Add(Tx("Assistant.Do.FilesRemove.Composed", ("count", NumberOf(composed))));
        if (copies.Values.Count(c => c.State is CopyState.None or CopyState.Leaves) is > 0 and var alone) details.Add(Tn("Assistant.Do.FilesRemove.Alone", alone));
        if (copies.Values.Count(c => c.State == CopyState.Unknown) is > 0 and var unknown) details.Add(Tn("Assistant.Do.FilesRemove.NotKnown", unknown));
        details.Add(Tx("Assistant.Do.SourceDelete.Lost"));
        details.Add(CannotUndo);
        AssistantTextDto Done(IReadOnlyCollection<SourceItemRecord> done) => Tn("Assistant.Do.FilesRemove.Done", done.Count, ("names", TextOf(NamesOf(done, called))));
        return new AssistantAction
        {
            Verb = AssistantVerbs.FilesRemove, Title = Tn("Assistant.Do.FilesRemove.Title", files.Count), Details = details, Button = Button("Remove"), Done = Done(files),
            Files = [.. files.Select(f => new AssistantFileDto(f.Id, called(f), Note(f), f.DurationMs, new AssistantTakesDto(each[f.Id].Phrases, each[f.Id].Clips, each[f.Id].Published, each[f.Id].Samples)))],
            Look = () =>
            {
                var now = Now();
                return $"{FilesNow(project, told)} {now.All} {now.Composed} {string.Join('|', files.Select(f => now.Each.GetValueOrDefault(f.Id)))}";
            },
            Link = GoTo(new AssistantPlaceDto(AssistantPages.Sources, project)),
            Do = (marked, _) =>
            {
                List<SourceItemRecord> chosen = [.. files.Where(f => marked is null || marked.Contains(f.Id.ToString("D")))];
                if (chosen.Count == 0) throw new ClipperException(ErrorCodes.InvalidRequest, "no file marked");
                var gone = new List<SourceItemRecord>();
                foreach (var source in chosen.GroupBy(f => f.SourceId))
                    try
                    {
                        // A video or a link added on its own is its whole source.
                        if (sources.Sources.First(s => s.Id == source.Key).Kind == SourceKind.Folder) RemoveItems(project, source.Key, new SourceItemsRequest([.. source.Select(f => f.Id)]));
                        else RemoveSource(project, source.Key);
                        gone.AddRange(source);
                    }
                    // What was already taken out is told, with why the rest was not.
                    catch (ClipperException ex) when (gone.Count > 0) { return Task.FromResult(new AssistantResult(null, Done(gone), Note: ErrorText(ex))); }
                return Did(done: Done(gone));
            },
        };
    }

    /// <summary>Where what a file says stays when it goes: a file that says the same, or a longer one that holds it, best one not excluded; one that goes too does not count. With none, it is
    /// only said that there is none when every file that stays could be looked at.</summary>
    static (CopyState State, SourceItemRecord? Other, int Percent) CopyOf(AssistantFacts facts, ProjectSources sources, SourceItemRecord file, IReadOnlySet<Guid> leaving)
    {
        // The very same audio, hidden as a duplicate of this one: it goes on in its place, if its original is still there to be copied.
        if (sources.Items.FirstOrDefault(i => i.State == SourceItemState.Duplicate && !i.Excluded && i.ErrorArgs?.GetValueOrDefault("twin") == file.Id.ToString("D")
            && sources.Sources.First(s => s.Id == i.SourceId) is var source && File.Exists(source.Kind == SourceKind.Folder ? Path.Combine(source.Origin, i.RelativePath ?? i.Name) : source.Origin)) is { } twin)
            return (CopyState.Same, twin, 100);
        if (facts.Repeats is not { } repeats || !repeats.Compared.Contains(file.Id)) return (CopyState.Unknown, null, 0);
        var items = sources.Items.ToDictionary(i => i.Id);
        var copies = repeats.Pairs.Where(p => p.Kind == TextRepeats.Kind.Same && (p.Shorter == file.Id || p.Longer == file.Id) || p.Kind == TextRepeats.Kind.Inside && p.Shorter == file.Id)
            .Select(p => (Other: items.GetValueOrDefault(p.Shorter == file.Id ? p.Longer : p.Shorter), p.Kind, p.Percent)).Where(c => c.Other is not null)
            .OrderBy(c => leaving.Contains(c.Other!.Id)).ThenBy(c => c.Other!.Excluded).ThenBy(c => c.Kind).ThenByDescending(c => c.Percent).ToList();
        if (copies.Count == 0) return (repeats.Untold.Any(id => id != file.Id && !leaving.Contains(id)) ? CopyState.Unknown : CopyState.None, null, 0);
        var best = copies[0];
        return (leaving.Contains(best.Other!.Id) ? CopyState.Leaves : best.Other.Excluded ? CopyState.Excluded : best.Kind == TextRepeats.Kind.Inside ? CopyState.Inside : CopyState.Same, best.Other, best.Percent);
    }
}
