using System.Diagnostics;
using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>M7.4 (D270; Technical Architecture §39): the files of a project that say what another one says. The comparison takes the phrases that the voices'
/// recognition already keeps for each prepared file (<see cref="FileVoices"/>), so nothing is read again; it runs outside the Engine's lock, after preparation,
/// and is kept for the files it compared. Fuentes reads the last one at once and is told when a newer one is ready. Which files repeat and which copy stays
/// is <see cref="TextRepeats"/>' rule: the model never decides it.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>A project's comparison: the files it compared (by their preparations), the pairs found, each file's runs, and how long it took.</summary>
    internal sealed record RepeatsFound(string Signature, IReadOnlyList<TextRepeats.Pair> Pairs, IReadOnlyDictionary<Guid, int> Runs, TimeSpan Took, bool Failed = false)
    {
        public int Repeating => Pairs.Count(p => p.Kind != TextRepeats.Kind.Parts);
    }

    /// <summary>What Fuentes and the assistant are told of a project's comparison: its summary, each file's repeats, the files left over with the one that stays
    /// in their place, and the comparison it comes from.</summary>
    internal sealed record RepeatsView(SourceRepeatsDto Summary, IReadOnlyDictionary<Guid, IReadOnlyList<SourceRepeatDto>> Of, IReadOnlyDictionary<Guid, Guid> LeftOver,
        IReadOnlyList<TextRepeats.Pair> Pairs);

    readonly object _repeatsSync = new();
    readonly Dictionary<Guid, RepeatsFound> _repeatsFound = [];
    /// <summary>The comparison under way, and the next one asked for meanwhile for each project (only its latest).</summary>
    (Guid Project, string Signature)? _repeatsRunning;
    readonly Dictionary<Guid, (string Signature, IReadOnlyList<FileVoices> Files)> _repeatsNext = [];

    /// <summary>The files a comparison takes: the prepared ones, excluded ones included, with what their transcription said.</summary>
    static List<FileVoices> Comparable(Recognition recognition) =>
        [.. recognition.Files.Where(f => recognition.Preparation(f.Item)?.State == PreparationState.Prepared)];

    static string RepeatsSignature(IReadOnlyList<FileVoices> files)
    {
        var text = new System.Text.StringBuilder(files.Count * 80);
        foreach (var file in files) text.Append(file.Item.ToString("N")).Append(file.Stamp).Append('|');
        return Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text.ToString())));
    }

    /// <summary>The comparison of these files, worked out now: their runs (each file's once) and the pairs.</summary>
    static RepeatsFound CompareFiles(string signature, IReadOnlyList<FileVoices> files, CancellationToken cancellation = default)
    {
        var watch = Stopwatch.StartNew();
        var runs = files.Select(f => (f.Item, f.Runs)).ToList();
        var pairs = TextRepeats.Compare(runs, cancellation);
        return new RepeatsFound(signature, pairs, runs.ToDictionary(r => r.Item, r => r.Runs.Length), watch.Elapsed);
    }

    /// <summary>The last comparison of a project, and whether a newer one is being worked out for the files as they are now; asks for it when it is not.</summary>
    (RepeatsFound? Found, bool Comparing) RepeatsNow(Guid projectId, IReadOnlyList<FileVoices> files)
    {
        var signature = RepeatsSignature(files);
        lock (_repeatsSync)
        {
            var found = _repeatsFound.GetValueOrDefault(projectId);
            if (found?.Signature == signature) return (found, false);
            if (_repeatsRunning is { } running)
            {
                if (running.Project != projectId || running.Signature != signature) _repeatsNext[projectId] = (signature, files);
            }
            else StartComparing(projectId, signature, files);
            return (found, true);
        }
    }

    /// <summary>Works out a comparison outside the Engine's lock and tells Fuentes. A failure is kept for those files, so it is not tried again until they change.
    /// Called inside <see cref="_repeatsSync"/>.</summary>
    void StartComparing(Guid projectId, string signature, IReadOnlyList<FileVoices> files)
    {
        _repeatsRunning = (projectId, signature);
        _ = Task.Run(() =>
        {
            RepeatsFound found;
            try { found = CompareFiles(signature, files); }
            catch (Exception ex)
            {
                SafeLog(DiagnosticLevels.Error, ErrorCodes.Unexpected, ClipperException.Arg("operation", "source repeats"), ex.ToString());
                found = new RepeatsFound(signature, [], new Dictionary<Guid, int>(), TimeSpan.Zero, Failed: true);
            }
            RepeatsFound? before;
            lock (_repeatsSync)
            {
                before = _repeatsFound.GetValueOrDefault(projectId);
                _repeatsFound[projectId] = found;
                _repeatsRunning = null;
                if (_repeatsNext.Count > 0)
                {
                    var (next, asked) = _repeatsNext.First();
                    _repeatsNext.Remove(next);
                    StartComparing(next, asked.Signature, asked.Files);
                }
            }
            if (!found.Failed && (before is null || before.Repeating != found.Repeating))
                SafeLog(DiagnosticLevels.Info, EventCodes.SourceRepeatsCompared, new Dictionary<string, string>
                {
                    ["files"] = found.Runs.Count.ToString(CultureInfo.InvariantCulture), ["pairs"] = found.Repeating.ToString(CultureInfo.InvariantCulture),
                    ["seconds"] = found.Took.TotalSeconds.ToString("0.00", CultureInfo.InvariantCulture),
                });
            RaiseSources(projectId);
        });
    }

    /// <summary>The comparison for the files as they are now, worked out here when it is not kept yet: for the assistant, which answers from it, and the tests.</summary>
    RepeatsFound RepeatsFoundNow(Guid projectId, IReadOnlyList<FileVoices> files)
    {
        var signature = RepeatsSignature(files);
        lock (_repeatsSync)
            if (_repeatsFound.GetValueOrDefault(projectId) is { } kept && kept.Signature == signature) return kept;
        var found = CompareFiles(signature, files);
        lock (_repeatsSync) _repeatsFound[projectId] = found;
        return found;
    }

    /// <summary>What a comparison says of the files as they are now: the pairs whose files are still listed, Clipper's choice of what is left over (with the
    /// clips of each copy, read here), and what could not be compared. Null for a project without files. Called inside the Engine's lock.</summary>
    static RepeatsView? ViewRepeats(string folder, ProjectSources data, Recognition recognition, RepeatsFound? found, bool comparing)
    {
        var order = new Dictionary<Guid, int>();
        foreach (var source in data.Sources.OrderBy(s => s.Position))
            foreach (var item in data.ItemsOf(source.Id).Where(i => i.State != SourceItemState.Duplicate))
                order[item.Id] = order.Count;
        if (order.Count == 0) return null;
        var items = data.Items.Where(i => order.ContainsKey(i.Id)).ToDictionary(i => i.Id);
        var runs = found?.Runs ?? new Dictionary<Guid, int>();
        var compared = runs.Where(r => items.ContainsKey(r.Key) && r.Value >= TextRepeats.FewestRuns).Select(r => r.Key).ToHashSet();
        var littleSaid = runs.Count(r => items.TryGetValue(r.Key, out var i) && !i.Excluded && r.Value < TextRepeats.FewestRuns);
        var notTranscribed = items.Values.Count(i => !i.Excluded && recognition.Preparation(i.Id)?.State != PreparationState.Prepared);
        var pairs = (found?.Pairs ?? []).Where(p => compared.Contains(p.Shorter) && compared.Contains(p.Longer)).ToList();

        // The clips of each copy decide which one stays; they are read only for the files that have a copy or are inside another.
        var weighed = pairs.Where(p => p.Kind != TextRepeats.Kind.Parts).SelectMany(p => new[] { p.Shorter, p.Longer }).ToHashSet();
        var clips = weighed.Count == 0 ? new Dictionary<Guid, (int Clips, int Published)>() : ProjectStore.CountClipsOf(folder, weighed);
        var standings = weighed.ToDictionary(id => id, id => new TextRepeats.Standing(items[id].Excluded, clips.GetValueOrDefault(id).Published,
            clips.GetValueOrDefault(id).Clips, runs[id], order[id]));
        var decision = TextRepeats.Decide(pairs, standings);

        var of = new Dictionary<Guid, List<SourceRepeatDto>>();
        void Add(Guid file, Guid other, SourceRepeatKind kind, int percent)
        {
            if (!of.TryGetValue(file, out var list)) of[file] = list = [];
            list.Add(new SourceRepeatDto(other, items[other].SourceId, items[other].Name, kind, percent));
        }
        foreach (var pair in pairs)
        {
            var (shorter, longer) = pair.Kind switch
            {
                TextRepeats.Kind.Same => (SourceRepeatKind.Same, SourceRepeatKind.Same),
                TextRepeats.Kind.Inside => (SourceRepeatKind.Inside, SourceRepeatKind.Holds),
                _ => (SourceRepeatKind.Parts, SourceRepeatKind.Parts),
            };
            Add(pair.Shorter, pair.Longer, shorter, pair.Percent);
            Add(pair.Longer, pair.Shorter, longer, pair.Percent);
        }
        var sorted = of.ToDictionary(e => e.Key, e => (IReadOnlyList<SourceRepeatDto>)[.. e.Value.OrderBy(r => r.Kind).ThenByDescending(r => r.Percent).ThenBy(r => order[r.ItemId])]);

        // The languages of the compared files, when there are several: another dubbing says other words.
        var languages = compared.Where(id => !items[id].Excluded).Select(id => items[id].ManualLanguage ?? data.Sources.First(s => s.Id == items[id].SourceId).ManualLanguage
            ?? items[id].DetectedLanguage ?? recognition.Preparation(id)?.Language).OfType<string>().Distinct().Order(StringComparer.Ordinal).ToList();
        var repeated = sorted.Count(e => e.Value.Any(r => r.Kind != SourceRepeatKind.Parts));
        var summary = new SourceRepeatsDto(comparing, compared.Count, notTranscribed, littleSaid, repeated, decision.LeftOver.Count, languages.Count > 1 ? languages : []);
        return new RepeatsView(summary, sorted, decision.LeftOver, pairs);
    }

    /// <summary>The project's comparison for Fuentes, as the files are now; one being worked out is told as <see cref="SourceRepeatsDto.Comparing"/>. Called inside
    /// the Engine's lock.</summary>
    RepeatsView? RepeatsFor(Guid projectId, string folder, ProjectSources data, Recognition recognition)
    {
        var files = Comparable(recognition);
        var (found, comparing) = files.Count == 0 ? (null, false) : RepeatsNow(projectId, files);
        return ViewRepeats(folder, data, recognition, found, comparing);
    }

    // ------------------------------------------------------------------ the assistant (D270)

    /// <summary>The figures under an answer about repeated files: Clipper's pairs, the copies first, then the files inside another, then the parts in common, and what
    /// could not be compared.</summary>
    static AssistantFiguresDto RepeatsFigures(AssistantFacts facts, RepeatsView repeats, AssistantPlaceDto sources)
    {
        var s = repeats.Summary;
        AssistantValueDto Name(Guid id) => TextOf(facts.Item(id)?.Name ?? "");
        var rows = repeats.Pairs.OrderBy(p => p.Kind).ThenByDescending(p => p.Share).Take(6).Select(p => Row(
            Tx(p.Kind == TextRepeats.Kind.Inside ? "Assistant.Figure.Repeat.In" : "Assistant.Figure.Repeat.Pair", ("a", Name(p.Shorter)), ("b", Name(p.Longer))),
            Tx("Assistant.Figure.Repeat." + p.Kind, ("percent", NumberOf(p.Percent))))).ToList();
        if (s.NotTranscribed > 0) rows.Add(Row(Tx("Assistant.Figure.NotCompared"), Plain(CountOf("Assistant.Unit.Files", s.NotTranscribed)), true));
        var heading = s.Repeated > 0 ? Tx("Assistant.Figure.Repeats", ("files", CountOf("Assistant.Unit.Files", s.Repeated)), ("left", NumberOf(s.LeftOver)))
            : Tx("Assistant.Figure.Repeats.None", ("files", CountOf("Assistant.Unit.Files", s.Compared)));
        return new AssistantFiguresDto(heading, [], rows, [Link(Tx("Assistant.See.Repeats"), sources)]);
    }

    /// <summary>«Exclude the repeated files» (215 A): the files Clipper's rule leaves over, on one card, each with its mark and what it repeats. It changes only the files it
    /// lists, and «Deshacer» includes again the ones it excluded.</summary>
    AssistantAction ExcludeTheRepeats(AssistantFacts facts)
    {
        var project = facts.ProjectId!.Value;
        var repeats = facts.Repeats;
        if (repeats is not { LeftOver.Count: > 0 }) throw Refuse(repeats is { Summary.Compared: > 0 } ? "NoRepeats" : "NotCompared");
        var order = facts.Sources.Sources.OrderBy(s => s.Position).SelectMany(s => facts.Sources.ItemsOf(s.Id)).Select((i, n) => (i.Id, n)).ToDictionary(x => x.Id, x => x.n);
        var left = repeats.LeftOver.OrderBy(l => order.GetValueOrDefault(l.Key, int.MaxValue)).ToList();
        // What each file repeats: the file that stays when they share enough, or else the copy or the longer file that made it left over (three copies, or a copy of
        // a file that is itself inside another, may share less with the one that stays).
        AssistantTextDto Why(Guid file, Guid kept)
        {
            bool Repeats(TextRepeats.Pair p) => p.Kind == TextRepeats.Kind.Same && (p.Shorter == file || p.Longer == file) || p.Kind == TextRepeats.Kind.Inside && p.Shorter == file;
            var pair = repeats.Pairs.Where(Repeats).OrderByDescending(p => p.Shorter == kept || p.Longer == kept).ThenBy(p => p.Kind).ThenByDescending(p => p.Share).FirstOrDefault();
            var other = pair is null ? kept : pair.Shorter == file ? pair.Longer : pair.Shorter;
            return Tx(pair?.Kind == TextRepeats.Kind.Inside ? "Assistant.Do.ExcludeRepeats.Inside" : "Assistant.Do.ExcludeRepeats.Same",
                ("name", TextOf(facts.Item(other)?.Name ?? "")), ("percent", NumberOf(pair?.Percent ?? 0)));
        }
        var files = left.Select(l => new AssistantFileDto(l.Key, facts.Item(l.Key)?.Name ?? "", Why(l.Key, l.Value))).ToList();
        var sourceOf = left.ToDictionary(l => l.Key, l => facts.Item(l.Key)!.SourceId);
        Dictionary<Guid, SourceItemRecord> Items()
        {
            lock (_sync) return ProjectStore.ReadSources(ProjectFolder(project)).Items.ToDictionary(i => i.Id);
        }
        // Source by source; when one fails, the ones already changed go back, so nothing is left half done without «Deshacer».
        void Set(IReadOnlyCollection<Guid> ids, bool to)
        {
            var done = new List<IGrouping<Guid, Guid>>();
            try
            {
                foreach (var source in ids.GroupBy(id => sourceOf[id]))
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
        AssistantTextDto Done(IReadOnlyCollection<Guid> ids) => Tn("Assistant.Do.ExcludeRepeats.Done", ids.Count,
            ("names", TextOf(string.Join(", ", ids.Take(6).Select(id => facts.Item(id)?.Name ?? "")) + (ids.Count > 6 ? ", …" : ""))));
        return new AssistantAction
        {
            Verb = AssistantVerbs.ExcludeRepeats, Title = Tn("Assistant.Do.ExcludeRepeats.Title", left.Count),
            Details = [Tx("Assistant.Do.ExcludeRepeats.Detail"), Tx("Assistant.Do.Exclude.Detail"), CanUndo],
            Button = Button("Exclude"), Done = Done([.. left.Select(l => l.Key)]), Files = files,
            // What it is about is the files it lists, as they are: one excluded, included or gone meanwhile means the card does nothing.
            Look = () =>
            {
                var items = Items();
                return string.Join('|', left.Select(l => items.TryGetValue(l.Key, out var i) ? i.Excluded ? "x" : "o" : "gone"));
            },
            Link = GoTo(new AssistantPlaceDto(AssistantPages.Sources, project)),
            Do = (marked, _) =>
            {
                List<Guid> chosen = [.. left.Select(l => l.Key).Where(id => marked is null || marked.Contains(id.ToString("D")))];
                if (chosen.Count == 0) throw new ClipperException(ErrorCodes.InvalidRequest, "no file marked");
                Set(chosen, true);
                return Did(Undo(() => { var items = Items(); return chosen.All(id => items.TryGetValue(id, out var i) && i.Excluded); }, () => Set(chosen, false)), Done(chosen));
            },
        };
    }

    /// <summary>A question about repeated files (215 A): under the answer, the card that proposes excluding what Clipper's rule leaves over, which always waits for my
    /// press, whatever the permission: I only asked. With it, the note of what could not be compared takes the figures' place, since the card lists the files. It is
    /// added before the answer shows whole (<see cref="AssistantAsked.Finishing"/>); without a card the answer keeps its figures.</summary>
    List<AssistantPiece> WithRepeats(List<AssistantPiece> answer, AssistantFacts facts)
    {
        if (AssistantModeNow(AssistantAbilityNow()) == AssistantModes.Off || facts.Repeats is not { LeftOver.Count: > 0 } repeats) return answer;
        AssistantAction action;
        try
        {
            if (Prepare(facts, new AssistantCommand(AssistantVerbs.ExcludeRepeats, new Dictionary<string, string>(), new HashSet<string>())).Action is not { } prepared) return answer;
            action = prepared;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            SafeLog(DiagnosticLevels.Error, ErrorCodes.Unexpected, ClipperException.Arg("operation", "source repeats card"), ex.ToString());
            return answer;
        }
        action.Written = "exclude the repeated files";
        var card = new AssistantPiece(null, new AssistantCard(facts.ProjectId, false, [new AssistantStep(action)]));
        var s = repeats.Summary;
        var note = new AssistantPiece(new AssistantBlockDto(Note: s.NotTranscribed > 0 ? Tn("Assistant.Repeats.NotCompared", s.NotTranscribed) : Tx("Assistant.Repeats.Dubbing")));
        var blocks = answer.Where(b => b.Block?.Figures is null).ToList();
        // After the words, before the page to go to and the guide's sections.
        var at = blocks.FindIndex(b => b.Block?.Link is not null || b.Block?.Guide is not null);
        blocks.InsertRange(at < 0 ? blocks.Count : at, [card, note]);
        return blocks;
    }

    /// <summary>The measurement's: forgets the comparisons kept, so the next one is worked out again from the phrases (and runs) kept.</summary>
    internal void ForgetRepeatsForTests()
    {
        lock (_repeatsSync) _repeatsFound.Clear();
    }

    /// <summary>The measurement's: what the comparison adds to a read of Fuentes, inside the Engine's lock, with the comparison kept.</summary>
    internal TimeSpan TimeRepeatsReadForTests(Guid projectId)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            var recognition = RecognitionFor(projectId, folder, data);
            var watch = Stopwatch.StartNew();
            _ = RepeatsFor(projectId, folder, data, recognition);
            return watch.Elapsed;
        }
    }

    /// <summary>The tests' and the measurement's way to the comparison: worked out now if it is not kept, then told as Fuentes tells it.</summary>
    internal (ProjectSourcesDto Sources, RepeatsView? View, TimeSpan Took) CompareSourcesNow(Guid projectId)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            var recognition = RecognitionFor(projectId, folder, data);
            var files = Comparable(recognition);
            var found = files.Count == 0 ? null : RepeatsFoundNow(projectId, files);
            return (SourcesDto(projectId, folder, data), ViewRepeats(folder, data, recognition, found, false), found?.Took ?? TimeSpan.Zero);
        }
    }
}
