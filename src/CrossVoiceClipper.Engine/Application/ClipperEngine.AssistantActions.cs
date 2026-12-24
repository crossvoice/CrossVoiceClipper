using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>M8, what the assistant can do (sheet 200; the audit, reports/M8-AUDIT-20261221.md): each command checked against Clipper as it is now and
/// made into an action with its words, what it looked at, what it does through the same calls the pages use, and how to take it back.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>The most clips on one card: more are filtered in the Library instead.</summary>
    const int AssistantClipsMax = 60;

    /// <summary>Why a command becomes no action, in Clipper's words, and where to go for it.</summary>
    sealed class AssistantRefusal(AssistantTextDto text, AssistantPlaceDto? place = null) : Exception(text.Key)
    {
        public AssistantTextDto Text { get; } = text;
        public AssistantPlaceDto? Place { get; } = place;
    }

    AssistantProposal Prepare(AssistantFacts facts, AssistantCommand command)
    {
        try
        {
            if (AssistantVerbs.Opens.Contains(command.Verb)) return new AssistantProposal(Go: Opens(facts, command));
            var action = Act(facts, command);
            action.Seen = action.Look();
            return new AssistantProposal(action);
        }
        catch (AssistantRefusal why) { return new AssistantProposal(Refusal: why.Text, Place: why.Place); }
    }

    static AssistantRefusal Refuse(string key, params (string Name, AssistantValueDto Value)[] values) => new(Tx("Assistant.Refuse." + key, values));

    /// <summary>The thing a slot names: the one with that name, or the only one it can mean.</summary>
    static T One<T>(AssistantCommand command, string slot, string kind, IEnumerable<(string Name, T Item)> items)
    {
        var name = command[slot] ?? throw Refuse("Which." + kind);
        var all = items.ToList();
        var same = all.Where(i => AssistantLanguage.Shown(i.Name) == name).ToList();
        if (same.Count == 0 && AssistantLanguage.Resolve(name, [.. all.Select(i => i.Name)]) is { } near) same = all.Where(i => i.Name == near).ToList();
        return same.Count switch
        {
            1 => same[0].Item,
            0 => throw Refuse("NotFound." + kind, ("name", TextOf(name))),
            _ => throw Refuse("Several", ("name", TextOf(name))),
        };
    }

    static CategoryDto CategoryIn(AssistantFacts facts, AssistantCommand command, string slot = "category") =>
        One(command, slot, "Category", facts.Categories.Select(c => (c.Name, c)));
    static VoiceRecord VoiceIn(AssistantFacts facts, AssistantCommand command, string slot = "voice") => One(command, slot, "Voice", facts.Voices.Select(v => (v.Name, v)));
    static TemplateSummaryDto TemplateIn(AssistantFacts facts, AssistantCommand command) => One(command, "template", "Template", facts.Templates.Select(t => (t.Name, t)));
    static SourceRecord SourceIn(AssistantFacts facts, AssistantCommand command) => One(command, "source", "Source", facts.Sources.Sources.Select(s => (s.Name, s)));
    static SourceItemRecord FileIn(AssistantFacts facts, AssistantCommand command) =>
        One(command, "file", "File", facts.Sources.Sources.SelectMany(s => Visible(facts.Sources, s.Id)).Select(i => (i.Name, i)));
    static LlmDto ModelIn(AssistantFacts facts, AssistantCommand command) => One(command, "model", "Model", facts.Models.Select(m => (m.Name, m)));
    static Guid ProjectIn(AssistantFacts facts, AssistantCommand command) => One(command, "project", "Project", facts.Projects.Select(p => (p.Name, p.Id)));

    static AssistantTextDto Button(string key) => Tx("Assistant.Button." + key);
    static AssistantTextDto InProject(AssistantFacts facts) => Tx("Assistant.In", ("project", TextOf(facts.ProjectName!)));
    static AssistantTextDto CanUndo => Tx("Assistant.Can.Undo");
    static AssistantTextDto CannotUndo => Tx("Assistant.Can.Not");
    static AssistantTextDto CanStop => Tx("Assistant.Can.Stop");
    static AssistantUndo Undo(Func<bool> still, Action back) => new(still, () => { back(); return Task.CompletedTask; });
    static Task<AssistantResult> Did(AssistantUndo? undo = null, AssistantTextDto? done = null, AssistantLinkDto? link = null) => Task.FromResult(new AssistantResult(undo, done, link));

    /// <summary>Work only goes on in the project the Engine has open; another tab may have taken it (D156).</summary>
    void RequireOpenHere(Guid project)
    {
        bool here;
        lock (_acquisitionSync) here = _openProject == project;
        if (!here) throw Refuse("OtherTab");
    }

    // ------------------------------------------------------------------ opening and filtering

    AssistantPlaceDto Opens(AssistantFacts facts, AssistantCommand command)
    {
        switch (command.Verb)
        {
            case AssistantVerbs.ProjectOpen:
                return new AssistantPlaceDto(AssistantPages.Summary, ProjectIn(facts, command));
            case AssistantVerbs.AddFiles:
                return new AssistantPlaceDto(AssistantPages.Sources, facts.ProjectId, AddSource: true);
            case AssistantVerbs.ShowClips:
            {
                var set = command["set"];
                if (set == AssistantLanguage.ClipSets[0]) return new AssistantPlaceDto(AssistantPages.Library, facts.ProjectId);
                return new AssistantPlaceDto(AssistantPages.Library, facts.ProjectId, StateOf(set), command["voice"] is null ? null : VoiceIn(facts, command).Id,
                    command["category"] is null ? null : CategoryIn(facts, command).Id, command["saying"]);
            }
            default:
                return PlaceOf(command["page"], facts.ProjectId) ?? throw Refuse("Which.Page");
        }
    }

    static ClipState? StateOf(string? set) => set switch
    {
        "the doubtful clips" => ClipState.Pending,
        "the published clips" => ClipState.Published,
        "the rejected clips" => ClipState.Rejected,
        _ => null,
    };

    // ------------------------------------------------------------------ the actions

    AssistantAction Act(AssistantFacts facts, AssistantCommand command) => command.Verb switch
    {
        AssistantVerbs.CategorySwitch => SwitchCategory(facts, command),
        AssistantVerbs.CategoriesAllOn => AllCategories(facts),
        AssistantVerbs.Noise => ProjectSetting(facts, command, "Noise", folder => ProjectStore.ReadNoiseReduction(folder), () => ReadProcessing().NoiseReduction, v => SetProjectAudio(facts.ProjectId!.Value, v)),
        AssistantVerbs.Level => ProjectSetting(facts, command, "Level", LevelOverride, () => ReadProcessing().LevelVolume, v => SetProjectLevel(facts.ProjectId!.Value, v)),
        AssistantVerbs.Compose => ProjectSetting(facts, command, "Compose", CompositionOverride, () => ReadProcessing().Composition, v => SetProjectComposition(facts.ProjectId!.Value, v)),
        AssistantVerbs.UseTemplate => UseTemplate(facts, command),
        AssistantVerbs.Pause => PauseAll(facts),
        AssistantVerbs.Resume => ResumeAll(facts),
        AssistantVerbs.Extract => Extract(facts),
        AssistantVerbs.CancelExtraction => CancelTheExtraction(facts),
        AssistantVerbs.RetryFailed => RetryFailed(facts),
        AssistantVerbs.ReextractFile => ReextractFile(facts, command),
        AssistantVerbs.Reclassify => Reclassify(facts),
        AssistantVerbs.Approve => DecideClips(facts, command, "Approve", ClipState.Pending),
        AssistantVerbs.Change => DecideClips(facts, command, "Change", null),
        AssistantVerbs.Reject => DecideClips(facts, command, "Reject", null),
        AssistantVerbs.Recover => DecideClips(facts, command, "Recover", ClipState.Rejected),
        AssistantVerbs.ClipsDelete => DeleteTheClips(facts, command),
        AssistantVerbs.ProjectCopy => DuplicateTheProject(facts, command),
        AssistantVerbs.CategoryDefine => DefineTheCategory(facts, command),
        AssistantVerbs.ProfileCreate => CreateTheProfile(command),
        AssistantVerbs.ProfileChange => ChangeTheProfile(command),
        AssistantVerbs.ProfileDelete => DeleteTheProfile(command),
        AssistantVerbs.LibraryFolder => ChangeTheLibrary(facts, command),
        AssistantVerbs.PhraseCompose => ComposeThePhrases(facts, command),
        AssistantVerbs.Speaker => Speaker(facts, command),
        AssistantVerbs.FileSpeaker => FileSpeaker(facts, command),
        AssistantVerbs.Export => ExportClips(facts, command),
        AssistantVerbs.AddLink => AddLink(facts, command),
        AssistantVerbs.RetrySource => RetryTheSource(facts, command),
        AssistantVerbs.SourceLanguage => LanguageOfSource(facts, command),
        AssistantVerbs.ExcludeRepeats => ExcludeTheRepeats(facts),
        AssistantVerbs.FilesExclude => ExcludeTheFiles(facts, command),
        AssistantVerbs.VoiceAdd => AddTheVoice(facts, command),
        AssistantVerbs.VoiceRename => RenameTheVoice(facts, command),
        AssistantVerbs.VoiceStrictness => StrictnessOfVoice(facts, command),
        AssistantVerbs.ProjectCreate => CreateTheProject(facts, command),
        AssistantVerbs.ProjectRename => RenameTheProject(facts, command),
        AssistantVerbs.TemplateCreate => CreateTheTemplate(facts, command),
        AssistantVerbs.TemplateRename => RenameTheTemplate(facts, command),
        AssistantVerbs.TemplateAddCategory => AddTheCategory(facts, command),
        AssistantVerbs.DefaultNoise => DefaultSetting(command, "Noise", p => p.NoiseReduction, (p, on) => p with { NoiseReduction = on }),
        AssistantVerbs.DefaultLevel => DefaultSetting(command, "Level", p => p.LevelVolume, (p, on) => p with { LevelVolume = on }),
        AssistantVerbs.DefaultCompose => DefaultSetting(command, "Compose", p => p.Composition, (p, on) => p with { Composition = on }),
        AssistantVerbs.ClipLimit => ClipLimit(command),
        AssistantVerbs.ModelUse => UseModel(facts, command),
        AssistantVerbs.ModelRelease => FreeModel(),
        AssistantVerbs.ModelMemory => ExtraMemory(command),
        AssistantVerbs.Language => InterfaceLanguage(command),
        AssistantVerbs.ProjectDelete => DeleteTheProject(facts, command),
        AssistantVerbs.SourceDelete => FileSaidAsSource(facts, command) is { } file ? RemoveTheFiles(facts, file) : DeleteTheSource(facts, command),
        AssistantVerbs.FilesRemove => RemoveTheFiles(facts, command),
        AssistantVerbs.VoiceDelete => DeleteTheVoice(facts, command),
        AssistantVerbs.TemplateDelete => DeleteTheTemplate(facts, command),
        AssistantVerbs.TemplateRemoveCategory => RemoveTheCategory(facts, command),
        AssistantVerbs.ModelDelete => DeleteTheModel(facts, command),
        AssistantVerbs.RedoLibrary => RedoTheLibrary(facts, command),
        AssistantVerbs.RedoComposed => RedoComposed(facts, command),
        _ => throw Refuse("Which.Action"),
    };

    // ------------------------------------------------------------------ this project's settings

    bool CategoryOn(Guid project, string category) => GetProjectCategories(project).Categories.FirstOrDefault(c => c.Category.Id == category)?.Enabled
        ?? throw new ClipperException(ErrorCodes.CategoryNotFound, category);

    AssistantAction SwitchCategory(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var category = CategoryIn(facts, command);
        var on = command["onoff"] == "on";
        var name = ("name", CodeOf(category.Name));
        if (CategoryOn(project, category.Id) == on) throw Refuse(on ? "Already.CategoryOn" : "Already.CategoryOff", name);
        if (!on && facts.Active.Count == 1) throw new ClipperException(ErrorCodes.ProjectLastCategory, category.Id, ClipperException.Arg("name", facts.ProjectName!));
        var clips = facts.Published(null, category.Id);
        return new AssistantAction
        {
            Verb = AssistantVerbs.CategorySwitch,
            Title = Tx(on ? "Assistant.Do.CategoryOn.Title" : "Assistant.Do.CategoryOff.Title", name),
            Details = [on ? Tx("Assistant.Do.CategoryOn.Detail") : clips > 0 ? Tn("Assistant.Do.CategoryOff.Clips", clips) : Tx("Assistant.Do.CategoryOff.Detail"), CanUndo],
            Button = Button(on ? "On" : "Off"),
            Done = Tx(on ? "Assistant.Do.CategoryOn.Done" : "Assistant.Do.CategoryOff.Done", name),
            Look = () => OnOff(CategoryOn(project, category.Id)),
            Do = (_, _) =>
            {
                SetCategoryEnabled(project, category.Id, on);
                return Did(Undo(() => CategoryOn(project, category.Id) == on, () => SetCategoryEnabled(project, category.Id, !on)));
            },
        };
    }

    AssistantAction AllCategories(AssistantFacts facts)
    {
        var project = facts.ProjectId!.Value;
        var off = facts.Categories.Count - facts.Active.Count;
        if (facts.Categories.Count == 0) throw Refuse("NoTemplate");
        if (off == 0) throw Refuse("Already.AllOn");
        IReadOnlyDictionary<string, bool> Switches()
        {
            lock (_sync) return Readable(Find(RequireRoot(), project)).Record!.Template?.Switches ?? new Dictionary<string, bool>();
        }
        static string Written(IReadOnlyDictionary<string, bool> switches) => string.Join(',', switches.Where(s => !s.Value).Select(s => s.Key).Order(StringComparer.Ordinal));
        var before = Switches();
        return new AssistantAction
        {
            Verb = AssistantVerbs.CategoriesAllOn,
            Title = Tx("Assistant.Do.AllOn.Title"), Details = [Tn("Assistant.Do.AllOn.Detail", off), CanUndo], Button = Button("On"), Done = Tx("Assistant.Do.AllOn.Done"),
            Look = () => Written(Switches()),
            Do = (_, _) =>
            {
                EnableAllCategories(project);
                return Did(Undo(() => Written(Switches()).Length == 0, () =>
                {
                    lock (_sync)
                    {
                        ProjectStore.SetSwitches(ProjectFolder(project), before, startOver: true);
                        Raise(HostEventKinds.ProjectsChanged);
                    }
                }));
            },
        };
    }

    /// <summary>One of the project's settings that can follow Ajustes: noise reduction, one loudness and automatic composition.</summary>
    AssistantAction ProjectSetting(AssistantFacts facts, AssistantCommand command, string what, Func<string, bool?> read, Func<bool> other, Action<bool?> write)
    {
        var project = facts.ProjectId!.Value;
        bool? want = command["onoffdefault"] switch { "on" => true, "off" => false, _ => null };
        bool? Own() { lock (_sync) return read(ProjectFolder(project)); }
        bool Now() { lock (_sync) return read(ProjectFolder(project)) ?? other(); }
        var before = Own();
        var setting = ("setting", KeyOf("Assistant.Setting." + what));
        if (want is null ? before is null : Now() == want) throw Refuse(want is null ? "Already.Default" : want.Value ? "Already.On" : "Already.Off", setting);
        var key = want is null ? "Assistant.Do.SettingDefault" : want.Value ? "Assistant.Do.SettingOn" : "Assistant.Do.SettingOff";
        var details = new List<AssistantTextDto> { InProject(facts) };
        if (want is null) details.Add(Tx("Assistant.Do.SettingDefault.Detail", ("value", KeyOf(other() ? "Assistant.On" : "Assistant.Off"))));
        else if (what == "Compose") details.Add(Tx(want.Value ? "Assistant.Do.ComposeOn.Detail" : "Assistant.Do.ComposeOff.Detail"));
        else if (what == "Noise") details.Add(Tx("Assistant.Do.Noise.Detail"));
        else details.Add(Tx("Assistant.Do.Level.Detail"));
        details.Add(CanUndo);
        return new AssistantAction
        {
            Verb = command.Verb, Title = Tx(key + ".Title", setting), Details = details, Button = Button(want is null ? "Change" : want.Value ? "On" : "Off"), Done = Tx(key + ".Done", setting),
            Look = () => Invariant(Own()?.ToString() ?? "none"),
            Do = (_, _) =>
            {
                write(want);
                return Did(Undo(() => Own() == want, () => write(before)));
            },
        };
    }

    AssistantAction UseTemplate(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var template = TemplateIn(facts, command);
        if (facts.TemplateId == template.Id) throw Refuse("Already.Template", ("name", TextOf(template.Name)));
        ProjectTemplateLink? Now() { lock (_sync) return Readable(Find(RequireRoot(), project)).Record!.Template; }
        // Without a template before, or with one that is gone, there is nothing to go back to.
        var before = Now() is { } link_ && _app.GetTemplate(link_.TemplateId) is not null ? Now() : null;
        var name = ("name", TextOf(template.Name));
        return new AssistantAction
        {
            Verb = AssistantVerbs.UseTemplate, CanGoAlone = before is not null,
            Title = Tx("Assistant.Do.UseTemplate.Title", name),
            Details = [Tx("Assistant.Do.UseTemplate.Detail", ("project", TextOf(facts.ProjectName!)), ("categories", CountOf("Assistant.Unit.Categories", template.CategoryCount))), before is null ? CannotUndo : CanUndo],
            Button = Button("Change"), Done = Tx("Assistant.Do.UseTemplate.Done", name),
            Look = () => Now() is { } link ? link.TemplateId + string.Join(',', link.Switches.OrderBy(s => s.Key, StringComparer.Ordinal).Select(s => s.Key + s.Value)) : "none",
            Do = (_, _) =>
            {
                SetProjectTemplate(project, template.Id);
                return Did(before is null ? null : Undo(() => Now() is { } link && link.TemplateId == template.Id && link.Switches.Count == 0 && _app.GetTemplate(before.TemplateId) is not null, () =>
                {
                    lock (_sync)
                    {
                        ProjectStore.SetTemplate(ProjectFolder(project), before, _time.GetUtcNow());
                        Raise(HostEventKinds.ProjectsChanged);
                        Raise(HostEventKinds.TemplatesChanged);
                    }
                }));
            },
        };
    }

    // ------------------------------------------------------------------ the work

    (bool Working, bool Paused) WorkNow(Guid project)
    {
        var e = GetExtraction(project);
        return (!e.WorkPaused && (e.SourcesBusy || e.Run == ExtractionRun.Running && Left(e).Count > 0), e.WorkPaused || e.Run == ExtractionRun.Paused);
    }

    /// <summary>The two pauses a project keeps: its work's (M2), and the extraction's own.</summary>
    (bool Work, ExtractionRun Run) Pauses(Guid project)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(project);
            return (WorkPaused(folder), ReadRun(folder));
        }
    }

    /// <summary>Everything the project has to extract goes on, whatever holds it now.</summary>
    void GetGoing(Guid project)
    {
        if (Pauses(project) is { Work: true } or { Run: ExtractionRun.Paused }) ResumeWork(project);
        if (Pauses(project).Run != ExtractionRun.Running) StartExtraction(project);
    }

    AssistantAction PauseAll(AssistantFacts facts)
    {
        var project = facts.ProjectId!.Value;
        RequireOpenHere(project);
        var (working, paused) = WorkNow(project);
        if (!working) throw Refuse(paused ? "Already.Paused" : "NothingRunning");
        return new AssistantAction
        {
            Verb = AssistantVerbs.Pause,
            Title = Tx("Assistant.Do.Pause.Title"), Details = [Tx("Assistant.Do.Pause.Detail"), CanUndo], Button = Button("Pause"), Done = Tx("Assistant.Do.Pause.Done"),
            Look = () => Pauses(project).ToString(),
            Do = (_, _) =>
            {
                var before = Pauses(project);
                PauseWork(project);
                var after = Pauses(project);
                // An extraction I had paused before stays paused.
                return Did(Undo(() => Pauses(project) == after, () => ResumeWork(project, extraction: before.Run == ExtractionRun.Running)));
            },
        };
    }

    AssistantAction ResumeAll(AssistantFacts facts)
    {
        var project = facts.ProjectId!.Value;
        RequireOpenHere(project);
        if (!WorkNow(project).Paused) throw Refuse("NotPaused");
        return new AssistantAction
        {
            Verb = AssistantVerbs.Resume,
            Title = Tx("Assistant.Do.Resume.Title"), Details = [Tx("Assistant.Do.Resume.Detail"), CanUndo], Button = Button("Resume"), Done = Tx("Assistant.Do.Resume.Done"),
            Look = () => Pauses(project).ToString(),
            Do = (_, _) =>
            {
                var before = Pauses(project);
                ResumeWork(project);
                var after = Pauses(project);
                return Did(Undo(() => Pauses(project) == after, () => { if (before.Work) PauseWork(project); else PauseExtraction(project); }));
            },
        };
    }

    /// <summary>An extraction that goes on after its button, as the project's banner counts it.</summary>
    Func<AssistantFollow> FollowExtraction(Guid project, int files) => () =>
    {
        var e = GetExtraction(project);
        if (e.Run == ExtractionRun.Stopped) return new AssistantFollow(null, null, true, false, Tx("Assistant.Progress.Cancelled"), Cancelled: true);
        var left = Left(e);
        var going = left.FirstOrDefault(i => i.Stage is ExtractionStage.Classifying or ExtractionStage.Cleaning or ExtractionStage.Publishing) ?? left.FirstOrDefault(i => i.Percent is not null);
        if (left.Count == 0)
        {
            var failed = FailedItems(e).Count;
            return new AssistantFollow(null, 100, true, false, failed == 0 ? Tx("Assistant.Do.Extract.Done") : Tn("Assistant.Do.Extract.DoneFailed", failed));
        }
        var total = Math.Max(files, left.Count);
        var done = total - left.Count;
        var percent = (int)Math.Round((done + (going?.Percent ?? 0) / 100.0) * 100 / total);
        if (e.Run == ExtractionRun.Paused || e.WorkPaused) return new AssistantFollow(Tx("Assistant.Progress.Paused", ("done", NumberOf(done)), ("total", NumberOf(total))), percent, false, false);
        var text = going is null ? Tx("Assistant.Progress.Waiting", ("done", NumberOf(done)), ("total", NumberOf(total)))
            : e.SecondsLeft is { } seconds ? Tx("Assistant.Progress.Extracting", ("file", TextOf(going.Name)), ("at", NumberOf(done + 1)), ("total", NumberOf(total)), ("time", SecondsOf(seconds)))
            : Tx("Assistant.Progress.ExtractingFile", ("file", TextOf(going.Name)), ("at", NumberOf(done + 1)), ("total", NumberOf(total)));
        return new AssistantFollow(text, percent, false, true);
    };

    static void RequireStart(ExtractionDto e)
    {
        if (e.CanStart) return;
        throw new AssistantRefusal(Tx("Assistant.Refuse.Blocked." + e.Blocked switch { "noPrepared" => "NoPrepared", "noVoices" => "NoVoices", "noGpu" => "NoGpu", _ => "NoModels" }),
            e.Blocked switch
            {
                "noPrepared" => new AssistantPlaceDto(AssistantPages.Sources, e.ProjectId),
                "noVoices" => new AssistantPlaceDto(AssistantPages.Voices, e.ProjectId),
                _ => new AssistantPlaceDto(AssistantPages.Models),
            });
    }

    AssistantAction Extract(AssistantFacts facts)
    {
        var project = facts.ProjectId!.Value;
        RequireOpenHere(project);
        var e = facts.Extraction!;
        var left = Left(e);
        RequireStart(e);
        if (left.Count == 0) throw Refuse(FailedItems(e).Count > 0 ? "NothingLeft.Failed" : "NothingLeft");
        if (e.Run == ExtractionRun.Running && !e.WorkPaused) throw Refuse("Already.Extracting");
        return new AssistantAction
        {
            Verb = AssistantVerbs.Extract,
            Title = Tx("Assistant.Do.Extract.Title"),
            Details = [e.SecondsLeft is { } seconds ? Tn("Assistant.Do.Extract.Time", left.Count, ("time", SecondsOf(seconds))) : Tn("Assistant.Do.Extract.Files", left.Count), CanStop],
            Button = Button("Extract"), Done = Tx("Assistant.Do.Extract.Done"),
            // What it takes is every file left when it starts; only being able to start is looked at again.
            Look = () => GetExtraction(project).CanStart ? "can" : "cannot",
            Do = (_, _) =>
            {
                GetGoing(project);
                return Did();
            },
            Follow = FollowExtraction(project, left.Count),
            Stop = () => PauseWork(project),
        };
    }

    AssistantAction CancelTheExtraction(AssistantFacts facts)
    {
        var project = facts.ProjectId!.Value;
        if (facts.Extraction!.Run == ExtractionRun.Stopped) throw Refuse("NothingRunning");
        return new AssistantAction
        {
            Verb = AssistantVerbs.CancelExtraction,
            Title = Tx("Assistant.Do.Cancel.Title"), Details = [Tx("Assistant.Do.Cancel.Detail")], Button = Button("Cancel"), Done = Tx("Assistant.Do.Cancel.Done"),
            Look = () => GetExtraction(project).Run == ExtractionRun.Stopped ? "stopped" : "started",
            Do = (_, _) => { CancelExtraction(project); return Did(); },
        };
    }

    /// <summary>The files that wait while the extraction is stopped or paused: setting it going for one takes them too, so the card says how many.</summary>
    static int Others(ExtractionDto e, Guid? except = null) => e.Run == ExtractionRun.Running && !e.WorkPaused ? 0 : Left(e).Count(i => i.ItemId != except);

    AssistantAction RetryFailed(AssistantFacts facts)
    {
        var project = facts.ProjectId!.Value;
        RequireOpenHere(project);
        var failed = FailedItems(facts.Extraction!).Count;
        if (failed == 0) throw Refuse("NothingFailed");
        var others = Others(facts.Extraction!);
        return new AssistantAction
        {
            Verb = AssistantVerbs.RetryFailed,
            Title = Tn("Assistant.Do.Retry.Title", failed), Details = [others == 0 ? Tx("Assistant.Do.Retry.Detail") : Tn("Assistant.Do.Retry.Others", others), CanStop], Button = Button("Retry"),
            Done = Tx("Assistant.Do.Retry.Done"),
            Look = () => GetExtraction(project) is var now ? $"{FailedItems(now).Count} {Others(now)}" : "",
            Do = (_, _) =>
            {
                RetryFailedExtraction(project);
                // «Reintentar» only queues them again: the queue has to be going.
                if (GetExtraction(project).CanStart) GetGoing(project);
                return Did();
            },
            Follow = FollowExtraction(project, failed + others),
            Stop = () => PauseWork(project),
        };
    }

    AssistantAction ReextractFile(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        RequireOpenHere(project);
        var file = FileIn(facts, command);
        RequireStart(facts.Extraction!);
        var item = facts.Extraction!.Items.FirstOrDefault(i => i.ItemId == file.Id);
        if (item is not { Stage: ExtractionStage.Done or ExtractionStage.Failed }) throw Refuse("NotExtracted", ("name", TextOf(file.Name)));
        var others = Others(facts.Extraction!, file.Id);
        return new AssistantAction
        {
            Verb = AssistantVerbs.ReextractFile,
            Title = Tx("Assistant.Do.Reextract.Title", ("name", TextOf(file.Name))),
            Details = [Tn("Assistant.Do.Reextract.Detail", item.Pending), .. others == 0 ? Array.Empty<AssistantTextDto>() : [Tn("Assistant.Do.Retry.Others", others)], CannotUndo], Button = Button("Extract"), Done = Tx("Assistant.Do.Reextract.Done", ("name", TextOf(file.Name))),
            Look = () => GetExtraction(project) is var e && e.Items.FirstOrDefault(i => i.ItemId == file.Id) is { } now ? $"{now.Stage} {now.Pending} {Others(e, file.Id)}" : "gone",
            Do = (_, _) =>
            {
                Reextract(project, file.Id);
                if (GetExtraction(project).CanStart) GetGoing(project);
                return Did();
            },
            Follow = FollowExtraction(project, 1 + others),
            Stop = () => PauseWork(project),
        };
    }

    AssistantAction Reclassify(AssistantFacts facts)
    {
        var project = facts.ProjectId!.Value;
        RequireOpenHere(project);
        if (facts.Due == 0) throw Refuse("NothingDue");
        if (facts.Extraction!.Run == ExtractionRun.Paused) throw Refuse("PausedFirst");
        var due = facts.Due;
        int Due() => GetClips(project).Due;
        return new AssistantAction
        {
            Verb = AssistantVerbs.Reclassify,
            Title = Tn("Assistant.Do.Reclassify.Title", due), Details = [Tx("Assistant.Do.Reclassify.Detail"), CannotUndo], Button = Button("Reclassify"), Done = Tx("Assistant.Do.Reclassify.Done"),
            Look = () => Invariant(Due()),
            Do = (_, _) => { RequestReclassify(project); return Did(); },
            Follow = () =>
            {
                (Guid ProjectId, int Done, int Total)? running;
                lock (_extractSync) running = _reclassify;
                bool asked;
                lock (_sync) asked = ProjectStore.ReadSetting(ProjectFolder(project), ReclassifyKey) == ReclassifyRequested;
                if (running is not { } r || r.ProjectId != project) return asked ? new AssistantFollow(Tx("Assistant.Progress.Queue"), null, false, false) : new AssistantFollow(null, 100, true, false);
                return new AssistantFollow(Tx("Assistant.Progress.Clips", ("done", NumberOf(r.Done)), ("total", NumberOf(r.Total))), r.Total == 0 ? null : r.Done * 100 / r.Total, false, false);
            },
        };
    }

    // ------------------------------------------------------------------ clips (203 A)

    sealed record PickedClip(string Id, ClipRecord? Real, ComposedRecord? Composed)
    {
        public Guid? VoiceId => Real is null ? Composed!.VoiceId : Real.VoiceId;
        public string? CategoryId => Real is null ? Composed!.CategoryId : Real.CategoryId;
        public ClipState State => Real is null ? Composed!.State : Real.State;
        public ClipKind Kind => Real?.Kind ?? ClipKind.Speech;
        public string Text => Real is null ? Composed!.Text : Real.Text;
        public string Look => $"{Id}:{State}:{VoiceId}:{CategoryId}";
    }

    PickedClip? PickClip(string folder, string id) => Composition.IsComposedId(id)
        ? ProjectStore.ReadComposedClip(folder, id) is { } composed ? new PickedClip(id, null, composed) : null
        : ProjectStore.ReadClip(folder, id) is { } real ? new PickedClip(id, real, null) : null;

    /// <summary>The clips a selection means: the one open, or a state with its filters.</summary>
    List<PickedClip> PickClips(AssistantFacts facts, AssistantCommand command)
    {
        var set = command["set"];
        lock (_sync)
        {
            var folder = ProjectFolder(facts.ProjectId!.Value);
            // M9.6: the ones a query found.
            if (command.Ids is { } ids)
                return [.. ProjectStore.ReadClips(folder).Select(c => new PickedClip(c.Id, c, null)).Concat(ProjectStore.ReadComposed(folder).Select(c => new PickedClip(c.Id, null, c))).Where(c => ids.Contains(c.Id))];
            if (set == AssistantLanguage.ClipSets[0])
                return [facts.ClipId is { } open && PickClip(folder, open) is { } clip ? clip : throw Refuse("NoClipOpen")];
            Guid? voice = command["voice"] is null ? null : VoiceIn(facts, command).Id;
            var category = command["category"] is null ? null : CategoryIn(facts, command).Id;
            var saying = command["saying"] is { } words ? AssistantLanguage.Key(words) : null;
            var state = StateOf(set);
            return [.. ProjectStore.ReadClips(folder).Select(c => new PickedClip(c.Id, c, null)).Concat(ProjectStore.ReadComposed(folder).Select(c => new PickedClip(c.Id, null, c)))
                .Where(c => (state is null || c.State == state) && (voice is null || c.VoiceId == voice) && (category is null || c.CategoryId == category)
                    && (saying is null || AssistantLanguage.Key(c.Text).Contains(saying, StringComparison.Ordinal)))];
        }
    }

    /// <summary>«Aprobar», «Rechazar», «Recuperar» or a change of character or category, for the clips on the card: each through the Library's own
    /// save, so the same rules hold and each can be taken back alone.</summary>
    /// <param name="before">M9.5 (252 C): it is said first why the clips go this way, for some that were asked to be deleted and are not rejected yet.</param>
    AssistantAction DecideClips(AssistantFacts facts, AssistantCommand command, string what, ClipState? needs, AssistantTextDto? before = null)
    {
        var project = facts.ProjectId!.Value;
        var picked = PickClips(facts, command);
        var single = command.Ids is null ? command["set"] == AssistantLanguage.ClipSets[0] : picked.Count == 1;
        var place = PlaceOfClips(facts, command);
        if (single && picked[0].State is var state && (needs is { } wanted ? state != wanted : what == "Reject" ? state == ClipState.Rejected : what == "Change" && state == ClipState.Rejected))
            throw Refuse(state switch { ClipState.Published => "Already.Published", ClipState.Rejected => "Already.Rejected", _ => "NotRejected" });
        picked = [.. picked.Where(c => needs is { } n ? c.State == n : c.State != ClipState.Rejected)];
        var newVoice = command["newvoice"] is null ? null : VoiceIn(facts, command, "newvoice");
        var newCategory = command["newcategory"] is null ? null : CategoryIn(facts, command, "newcategory");
        if (what == "Change" && newVoice is null && newCategory is null) throw Refuse("Which.Change");
        if (newCategory is not null && facts.Active.All(c => c.Id != newCategory.Id)) throw Refuse("CategoryIsOff", ("name", CodeOf(newCategory.Name)));
        var active = facts.Active.ToDictionary(c => c.Id);
        var voices = facts.Voices.ToDictionary(v => v.Id);
        Guid? VoiceAfter(PickedClip c) => newVoice?.Id ?? c.VoiceId;
        string? CategoryAfter(PickedClip c) => newCategory?.Id ?? c.CategoryId;
        var without = 0;
        if (what is "Approve" or "Change")
        {
            // A saved clip needs a character and an active category that fits it, as in the editor.
            var ready = picked.Where(c => VoiceAfter(c) is { } v && voices.ContainsKey(v) && CategoryAfter(c) is { } k && active.TryGetValue(k, out var category) && Fits(category.Kind, c.Kind)).ToList();
            without = picked.Count - ready.Count;
            picked = ready;
        }
        if (picked.Count == 0) throw new AssistantRefusal(without > 0 ? Tx(single ? "Assistant.Refuse.ClipIncomplete" : "Assistant.Refuse.ClipsIncomplete") : Tx("Assistant.Refuse.NoClips"), without > 0 ? place : null);
        // M9.6: a card of clips that a query found holds more, when nothing has to be written again for each.
        var most = command.Ids is not null && what is ("Reject" or "Recover") ? AssistantManyClipsMax : AssistantClipsMax;
        if (picked.Count > most) throw TooMany(facts, picked, most, place);
        var rows = RowsOf(facts, picked);
        var details = new List<AssistantTextDto>();
        if (before is not null) details.Add(before);
        if (newVoice is not null) details.Add(Tx("Assistant.Do.Clips.ToVoice", ("name", TextOf(newVoice.Name))));
        if (newCategory is not null) details.Add(Tx("Assistant.Do.Clips.ToCategory", ("name", CodeOf(newCategory.Name))));
        if (what == "Change") details.Add(Tx("Assistant.Do.Clips.Approves"));
        if (what == "Reject") details.Add(Tx("Assistant.Do.Clips.RejectDetail"));
        if (without > 0) details.Add(Tn("Assistant.Do.Clips.Without", without));
        if (rows.Count > 1) details.Add(Tx("Assistant.Do.Clips.Listen"));
        details.Add(CanUndo);
        return new AssistantAction
        {
            // What it is really about, when it is not what was ordered: a deletion that rejects first, or only some of the clips found.
            Verb = command.Verb, Written = before is not null || command.Ids is not null && what != "Change" ? Counted(what.ToLowerInvariant(), picked.Count) : "",
            Title = Tn($"Assistant.Do.{what}.Title", picked.Count), Details = details, Button = Button(what), Done = Tn($"Assistant.Do.{what}.Done", picked.Count), Clips = rows,
            Look = () => { lock (_sync) { var folder = ProjectFolder(project); return string.Join('|', picked.Select(c => PickClip(folder, c.Id)?.Look ?? "gone")); } },
            Do = async (marked, cancellation) =>
            {
                var chosen = picked.Where(c => marked is null || marked.Contains(c.Id)).ToList();
                if (chosen.Count == 0) throw new ClipperException(ErrorCodes.InvalidRequest, "no clip marked");
                var saved = new List<PickedClip>();
                ClipperException? failure = null;
                async Task Save(PickedClip clip)
                {
                    try
                    {
                        if (what == "Reject") RejectClip(project, clip.Id);
                        else if (what == "Recover") RecoverClip(project, clip.Id);
                        else await SaveClipAsync(project, clip.Id, new ClipSaveRequest(clip.Real?.StartMs ?? 0, clip.Real?.EndMs ?? 0, null, [new ClipFragmentRequest(VoiceAfter(clip), CategoryAfter(clip))], null), cancellation).ConfigureAwait(false);
                        saved.Add(clip);
                    }
                    catch (ClipperException ex) { failure ??= ex; }
                }
                await TogetherAsync(project, chosen, async () => { foreach (var clip in chosen) await Save(clip).ConfigureAwait(false); }).ConfigureAwait(false);
                if (saved.Count == 0) throw failure!;
                List<(string Id, long? Edit, ComposedRecord? Before, string After)> done = LeftAs();
                // Each clip as it is now, with the decision that made it so.
                List<(string Id, long? Edit, ComposedRecord? Before, string After)> LeftAs()
                {
                    lock (_sync)
                    {
                        var folder = ProjectFolder(project);
                        var edits = LastEdits(folder);
                        return [.. saved.Select(c => (c.Id, c.Real is null ? (long?)null : edits.GetValueOrDefault(c.Id), c.Composed, PickClip(folder, c.Id)?.Look ?? ""))];
                    }
                }
                var undo = new AssistantUndo(() => LeftAs().Select(d => (d.Id, d.Edit, d.After)).SequenceEqual(done.Select(d => (d.Id, d.Edit, d.After))), () => TogetherAsync(project, saved, () =>
                {
                    foreach (var d in Enumerable.Reverse(done))
                        if (d.Before is null) UndoClip(project, d.Id);
                        else lock (_sync) ProjectStore.SaveComposed(ProjectFolder(project), d.Before);
                    return Task.CompletedTask;
                }));
                return new AssistantResult(undo, saved.Count == chosen.Count ? Tn($"Assistant.Do.{what}.Done", saved.Count)
                    : Tx("Assistant.Do.Clips.Partly", ("done", NumberOf(saved.Count)), ("total", NumberOf(chosen.Count))));
            },
        };
    }

    /// <summary>The latest decision that made each clip what it is.</summary>
    static Dictionary<string, long> LastEdits(string folder)
    {
        var last = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var edit in ProjectStore.ReadEdits(folder)) foreach (var clip in edit.After) last[clip] = edit.Id;
        return last;
    }

    /// <summary>Several clips rejected as a card does it, for the live measurement.</summary>
    internal void RejectTogetherForMeasure(Guid project, IReadOnlyList<string> clips)
    {
        List<PickedClip> picked;
        lock (_sync) picked = [.. clips.Select(c => PickClip(ProjectFolder(project), c)!)];
        TogetherAsync(project, picked, () => { foreach (var clip in clips) RejectClip(project, clip); return Task.CompletedTask; }).GetAwaiter().GetResult();
    }

    /// <summary>Decides several clips and tells the clients once, also when it stops half way.</summary>
    async Task TogetherAsync(Guid project, IReadOnlyList<PickedClip> clips, Func<Task> decide)
    {
        var together = _together.Value = new ClipsTogether(project);
        // The composed ones that go back are written without a notice of their own.
        together.Keeps(project, ClipSelection.Of(clips.Select(c => c.Id)));
        try { await decide().ConfigureAwait(false); }
        finally
        {
            _together.Value = null;
            RaiseClips(project, together.End());
        }
    }

    // ------------------------------------------------------------------ voices

    AssistantAction Speaker(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var words = AssistantLanguage.Key(command["text"] ?? "");
        if (words.Length == 0) throw Refuse("Which.Phrase");
        LabelRecord? Now(string phrase) { lock (_sync) return RecognitionFor(project, ProjectFolder(project)).Data.Labels.FirstOrDefault(l => l.PhraseId == phrase); }
        // A large project has hundreds of thousands of phrases: they are gone through once, and nothing waits meanwhile.
        IReadOnlyList<PhraseRecord> phrases;
        lock (_sync) phrases = RecognitionFor(project, ProjectFolder(project)).Data.Phrases;
        List<PhraseRecord> found = [], holding = [];
        foreach (var p in phrases)
        {
            var said = AssistantLanguage.Key(p.Text);
            if (said == words) found.Add(p);
            else if (said.Contains(words, StringComparison.Ordinal)) holding.Add(p);
        }
        if (found.Count == 0) found = holding;
        var there = new AssistantPlaceDto(AssistantPages.Voices, project);
        if (found.Count == 0) throw Refuse("NotFound.Phrase", ("name", TextOf(command["text"]!)));
        if (found.Count > 1) throw new AssistantRefusal(Tn("Assistant.Refuse.SeveralPhrases", found.Count), there);
        var phrase = found[0];
        var file = facts.Sources.Items.FirstOrDefault(i => i.Id == phrase.ItemId)?.Name ?? "";
        var speaker = command["speaker"];
        var none = !command.Unknown.Contains("speaker") && speaker == "nobody";
        var several = !command.Unknown.Contains("speaker") && speaker == "several voices";
        var voice = none || several ? null : VoiceIn(facts, command, "speaker");
        var before = Now(phrase.Id);
        var kind = none ? PhraseLabelKind.Other : several ? PhraseLabelKind.Mixed : PhraseLabelKind.Voice;
        if (before?.Kind == kind && before.VoiceId == voice?.Id) throw Refuse("Already.Speaker");
        var key = none ? "Assistant.Do.SpeakerNone" : several ? "Assistant.Do.SpeakerSeveral" : "Assistant.Do.Speaker";
        var values = new (string, AssistantValueDto)[] { ("name", TextOf(voice?.Name ?? "")), ("phrase", TextOf(phrase.Text.Trim())) };
        string Look() => Now(phrase.Id) is { } label ? $"{label.Kind} {label.VoiceId}" : "none";
        return new AssistantAction
        {
            Verb = AssistantVerbs.Speaker, Title = Tx(key + ".Title", values),
            Details = [Tx("Assistant.Do.Speaker.Phrase", ("phrase", TextOf(phrase.Text.Trim())), ("file", TextOf(file))), Tx(key + ".Detail"), CanUndo], Button = Button("Save"), Done = Tx(key + ".Done", values),
            Look = Look, Link = GoTo(there),
            Do = (_, _) =>
            {
                SetPhraseLabel(project, phrase.Id, new PhraseLabelRequest(kind, voice?.Id, null));
                var after = Look();
                return Did(Undo(() => Look() == after, () =>
                {
                    lock (_sync)
                    {
                        ProjectStore.SetLabel(ProjectFolder(project), phrase.Id, before);
                        VoicesChanged(project);
                    }
                }));
            },
        };
    }

    AssistantAction FileSpeaker(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var file = FileIn(facts, command);
        var voice = VoiceIn(facts, command);
        AnswerRecord? Now() { lock (_sync) return ProjectStore.ReadVoices(ProjectFolder(project), withVectors: false, withPhrases: false).Answers.FirstOrDefault(a => a.ItemId == file.Id); }
        var before = Now();
        if (before?.VoiceId == voice.Id) throw Refuse("Already.Speaker");
        var values = new (string, AssistantValueDto)[] { ("file", TextOf(file.Name)), ("name", TextOf(voice.Name)) };
        return new AssistantAction
        {
            Verb = AssistantVerbs.FileSpeaker, Title = Tx("Assistant.Do.FileSpeaker.Title", values), Details = [Tx("Assistant.Do.FileSpeaker.Detail"), CanUndo], Button = Button("Save"),
            Done = Tx("Assistant.Do.FileSpeaker.Done", values), Look = () => Invariant(Now()?.VoiceId.ToString() ?? "none"),
            Do = (_, _) =>
            {
                AnswerSource(project, file.Id, new SourceAnswerRequest(voice.Id, null));
                return Did(Undo(() => Now()?.VoiceId == voice.Id, () =>
                {
                    lock (_sync)
                    {
                        ProjectStore.SetAnswer(ProjectFolder(project), file.Id, before);
                        VoicesChanged(project);
                    }
                }));
            },
        };
    }

    VoiceRecord? VoiceNow(Guid project, Guid voice)
    {
        lock (_sync) return ProjectStore.ReadVoiceList(ProjectFolder(project)).FirstOrDefault(v => v.Id == voice);
    }

    AssistantAction AddTheVoice(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var name = CheckVoiceName(command["name"], facts.Voices);
        var value = ("name", TextOf(name));
        return new AssistantAction
        {
            Verb = AssistantVerbs.VoiceAdd, Title = Tx("Assistant.Do.VoiceAdd.Title", value), Details = [Tx("Assistant.Do.VoiceAdd.Detail"), CanUndo], Button = Button("Add"),
            Done = Tx("Assistant.Do.VoiceAdd.Done", value), Look = () => { lock (_sync) return OnOff(ProjectStore.ReadVoiceList(ProjectFolder(project)).Any(v => string.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase))); },
            Do = (_, _) =>
            {
                var added = AddVoice(project, new VoiceCreateRequest(name)).Id;
                // Taken back only while nothing hangs from it.
                return Did(Undo(() =>
                {
                    lock (_sync)
                    {
                        var folder = ProjectFolder(project);
                        var data = ProjectStore.ReadVoices(folder, withVectors: false, withPhrases: false);
                        return data.Voices.Any(v => v.Id == added && v.Name == name) && data.Labels.All(l => l.VoiceId != added) && data.Answers.All(a => a.VoiceId != added)
                            && ProjectStore.CountClipGroups(folder).All(g => g.VoiceId != added);
                    }
                }, () => RemoveVoice(project, added)), link: GoTo(new AssistantPlaceDto(AssistantPages.Voices, project)));
            },
        };
    }

    AssistantAction RenameTheVoice(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var voice = VoiceIn(facts, command);
        var name = CheckVoiceName(command["name"], facts.Voices, voice.Id);
        var values = new (string, AssistantValueDto)[] { ("from", TextOf(voice.Name)), ("to", TextOf(name)) };
        return new AssistantAction
        {
            Verb = AssistantVerbs.VoiceRename, Title = Tx("Assistant.Do.Rename.Title", values), Details = [Tx("Assistant.Do.VoiceRename.Detail"), CanUndo], Button = Button("Rename"),
            Done = Tx("Assistant.Do.Rename.Done", values), Look = () => VoiceNow(project, voice.Id)?.Name ?? "",
            Do = (_, _) =>
            {
                RenameVoice(project, voice.Id, new VoiceNameRequest(name));
                return Did(Undo(() => VoiceNow(project, voice.Id)?.Name == name, () => RenameVoice(project, voice.Id, new VoiceNameRequest(voice.Name))));
            },
        };
    }

    AssistantAction StrictnessOfVoice(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var voice = VoiceIn(facts, command);
        var key = command["strict"] switch { "very lenient" => "veryLenient", "lenient" => "lenient", "normal" => "normal", "strict" => "strict", "very strict" => "veryStrict", _ => null };
        var step = key is null ? null : VoiceStrictness.Steps.First(s => s.Key == key);
        (double? Min, double? Margin) Now() => VoiceNow(project, voice.Id) is { } v ? (v.MinSimilarity, v.Margin) : throw new ClipperException(ErrorCodes.VoiceNotFound, voice.Id.ToString("D"));
        var before = Now();
        var label = KeyOf("Assistant.Strict." + (key is null ? "Automatic" : char.ToUpperInvariant(key[0]) + key[1..]));
        (double? Min, double? Margin) after = (step?.MinSimilarity, step?.Margin);
        if (before == after) throw Refuse("Already.Strictness", ("name", TextOf(voice.Name)), ("value", label));
        var values = new (string, AssistantValueDto)[] { ("name", TextOf(voice.Name)), ("value", label) };
        return new AssistantAction
        {
            Verb = AssistantVerbs.VoiceStrictness, Title = Tx("Assistant.Do.Strictness.Title", values), Details = [Tx("Assistant.Do.Strictness.Detail"), CanUndo], Button = Button("Change"),
            Done = Tx("Assistant.Do.Strictness.Done", values), Look = () => Invariant(Now().Min?.ToString("0.00") + "/" + Now().Margin?.ToString("0.00")),
            Do = (_, _) =>
            {
                SetVoiceStrictness(project, voice.Id, new VoiceStrictnessRequest(after.Min, after.Margin));
                return Did(Undo(() => Now() == after, () => SetVoiceStrictness(project, voice.Id, new VoiceStrictnessRequest(before.Min, before.Margin))));
            },
        };
    }

    // ------------------------------------------------------------------ export and sources

    AssistantAction ExportClips(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var profile = One(command, "profile", "Profile", facts.Profiles.Select(p => (p.Name, p)));
        var voice = command["voice"] is null ? null : VoiceIn(facts, command);
        var place = new AssistantPlaceDto(AssistantPages.Export, project);
        // A .cvo holds one character: the only one with clips is the one meant.
        if (voice is null && profile.Target == ExportTarget.Cvo)
        {
            var with = facts.Voices.Where(v => facts.Published(v.Id) > 0).ToList();
            voice = with.Count == 1 ? with[0] : throw new AssistantRefusal(Tx("Assistant.Refuse.Which.ExportVoice"), place);
        }
        var request = new ExportRequest(profile.Id, voice?.Id);
        var preview = PreviewExport(project, request);
        if (preview.Blocked is { } blocked) throw new AssistantRefusal(Tx(blocked == "exporting" ? "Assistant.Refuse.Exporting" : "Assistant.Refuse.NothingToExport"), place);
        var details = new List<AssistantTextDto> { Tx("Assistant.Do.Export.Detail", ("files", CountOf("Assistant.Unit.PublishedClips", preview.Files)), ("folder", TextOf(preview.Destination))) };
        if (preview.Sync is { } sync && preview.PreviousUtc is not null)
            details.Add(Tx("Assistant.Do.Export.Sync", ("added", NumberOf(sync.Added)), ("changed", NumberOf(sync.Changed)), ("removed", NumberOf(sync.Removed))));
        if (preview.Pending > 0) details.Add(Tn("Assistant.Do.Export.Pending", preview.Pending));
        details.Add(CanStop);
        var values = new (string, AssistantValueDto)[] { ("profile", TextOf(profile.Name)), ("name", TextOf(voice?.Name ?? "")) };
        var key = voice is null ? "Assistant.Do.ExportAll" : "Assistant.Do.Export";
        string Look() => PreviewExport(project, request) is var now ? $"{now.Files} {now.Destination} {now.Sync}" : "";
        return new AssistantAction
        {
            Verb = AssistantVerbs.Export, Title = Tx(key + ".Title", values), Details = details, Button = Button("Export"), Done = Tx(key + ".Done", values), Look = Look, Link = GoTo(place), TakesWhatThereIs = true,
            Do = (_, _) => { StartExport(project, request); return Did(); },
            Follow = () =>
            {
                ExportRunDto? run;
                lock (_exportSync) run = _exportRunning is { } going && going.ProjectId == project ? going : _exportLast.GetValueOrDefault(project);
                return run switch
                {
                    null => new AssistantFollow(null, null, true, false),
                    { Outcome: ExportOutcome.Running } => new AssistantFollow(Tx("Assistant.Progress.Files", ("done", NumberOf(run.Done)), ("total", NumberOf(run.Total))), run.Total == 0 ? null : run.Done * 100 / run.Total, false, true),
                    { Outcome: ExportOutcome.Failed } => new AssistantFollow(null, null, true, false, Error: run.Error ?? ErrorCodes.ExportFailed),
                    { Outcome: ExportOutcome.Cancelled } => new AssistantFollow(null, null, true, false, Tx("Assistant.Progress.ExportCancelled"), Cancelled: true),
                    _ => new AssistantFollow(null, 100, true, false),
                };
            },
            Stop = () => CancelExport(project),
        };
    }

    AssistantAction AddLink(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var typed = command["link"] ?? throw Refuse("Which.Link");
        // Only an address I wrote: never one the model made up or read in the project's texts.
        if (!facts.Question.Contains(typed, StringComparison.OrdinalIgnoreCase)) throw Refuse("Which.Link");
        var (url, _) = LinkRules.Parse(typed);
        if (facts.Sources.Sources.FirstOrDefault(s => s.Kind == SourceKind.Link && s.Origin == url) is { } same)
            throw new ClipperException(ErrorCodes.SourceDuplicate, url, new Dictionary<string, string> { ["name"] = same.Name, ["source"] = same.Name });
        return new AssistantAction
        {
            Verb = AssistantVerbs.AddLink, Title = Tx("Assistant.Do.AddLink.Title"), Details = [Tx("Assistant.Do.AddLink.Address", ("url", TextOf(url))), Tx("Assistant.Do.AddLink.Detail")],
            Button = Button("AddSource"), Done = Tx("Assistant.Do.AddLink.Done"), Link = GoTo(new AssistantPlaceDto(AssistantPages.Sources, project)),
            Look = () => { lock (_sync) return OnOff(ProjectStore.ReadSources(ProjectFolder(project)).Sources.Any(s => s.Origin == url)); },
            Do = (_, _) => { AddSources(project, new SourceAddRequest(SourceKind.Link, null, url)); return Did(); },
        };
    }

    AssistantAction RetryTheSource(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var source = SourceIn(facts, command);
        int Failed()
        {
            var dto = GetSources(project).Sources.FirstOrDefault(s => s.Id == source.Id) ?? throw new ClipperException(ErrorCodes.SourceNotFound, source.Id.ToString("D"));
            return dto.Items.Count(i => i.State == SourceItemState.Failed || i.Preparation == PreparationState.Failed);
        }
        var failed = Failed();
        if (failed == 0) throw Refuse("SourceNotFailed", ("name", TextOf(source.Name)));
        var value = ("name", TextOf(source.Name));
        return new AssistantAction
        {
            Verb = AssistantVerbs.RetrySource, Title = Tx("Assistant.Do.RetrySource.Title", value), Details = [Tn("Assistant.Do.RetrySource.Detail", failed)], Button = Button("Retry"),
            Done = Tx("Assistant.Do.RetrySource.Done", value), Look = () => Invariant(Failed()), Link = GoTo(new AssistantPlaceDto(AssistantPages.Sources, project)),
            Do = (_, _) => { RetrySource(project, source.Id); return Did(); },
        };
    }

    AssistantAction LanguageOfSource(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var source = SourceIn(facts, command);
        var code = command["spoken"] is { } spoken && SourceLanguages.IsSupported(spoken) ? spoken : null;
        string? Now()
        {
            lock (_sync)
                return (ProjectStore.ReadSources(ProjectFolder(project)).Sources.FirstOrDefault(s => s.Id == source.Id) ?? throw new ClipperException(ErrorCodes.SourceNotFound, source.Id.ToString("D"))).ManualLanguage;
        }
        var before = Now();
        if (before == code) throw Refuse("Already.Language", ("name", TextOf(source.Name)));
        var values = new (string, AssistantValueDto)[] { ("name", TextOf(source.Name)), ("language", KeyOf(code is null ? "Assistant.Language.Detected" : "Lang." + code)) };
        return new AssistantAction
        {
            Verb = AssistantVerbs.SourceLanguage, Title = Tx("Assistant.Do.SourceLanguage.Title", values), Details = [Tx("Assistant.Do.SourceLanguage.Detail"), CanUndo], Button = Button("Change"),
            Done = Tx("Assistant.Do.SourceLanguage.Done", values), Look = () => Now() ?? "detected",
            Do = (_, _) =>
            {
                SetSourceLanguage(project, source.Id, new SourceLanguageRequest(code, null));
                return Did(Undo(() => Now() == code, () => SetSourceLanguage(project, source.Id, new SourceLanguageRequest(before, null))));
            },
        };
    }

    // ------------------------------------------------------------------ projects and templates

    ProjectDto? ProjectNow(Guid id)
    {
        try { return GetProject(id); }
        catch (ClipperException ex) when (ex.Code == ErrorCodes.ProjectNotFound) { return null; }
    }

    AssistantAction CreateTheProject(AssistantFacts facts, AssistantCommand command)
    {
        var name = ProjectName.Validate(command["name"]);
        lock (_sync) EnsureUnique(Scan(RequireRoot()), name, ProjectName.ToFolderName(name), except: null);
        var suggested = SuggestedTemplateId();
        var template = command["template"] is null ? facts.Templates.First(t => t.Id == suggested) : TemplateIn(facts, command);
        if (template.CategoryCount == 0) throw new ClipperException(ErrorCodes.TemplateEmpty, template.Id, ClipperException.Arg("name", template.Name));
        var value = ("name", TextOf(name));
        return new AssistantAction
        {
            Verb = AssistantVerbs.ProjectCreate, Title = Tx("Assistant.Do.ProjectCreate.Title", value), Details = [Tx("Assistant.Do.ProjectCreate.Detail", ("template", TextOf(template.Name))), CanUndo],
            Button = Button("Create"), Done = Tx("Assistant.Do.ProjectCreate.Done", value), Look = () => { lock (_sync) return OnOff(Scan(RequireRoot()).Any(p => p.Record?.Name == name)); },
            Do = (_, _) =>
            {
                var made = CreateProject(name, template.Id).Id;
                // Only a project nobody has touched since: no source, character, cover or setting of its own.
                string? Now()
                {
                    if (ProjectNow(made) is not { SourceCount: 0, VoiceCount: 0, ClipCount: 0 } now) return null;
                    var settings = GetProjectCategories(made);
                    return string.Join('|', now.Name, now.Cover, settings.Template?.TemplateId, string.Join(',', settings.Categories.Where(c => c.Enabled).Select(c => c.Category.Id)),
                        settings.NoiseReductionOverride, settings.LevelVolumeOverride, settings.CompositionOverride);
                }
                var fresh = Now();
                return Did(Undo(() => fresh is not null && Now() == fresh, () => DeleteProject(made, permanent: false)),
                    link: new AssistantLinkDto(Tx("Assistant.See.Project", value), new AssistantPlaceDto(AssistantPages.Summary, made)));
            },
        };
    }

    AssistantAction RenameTheProject(AssistantFacts facts, AssistantCommand command)
    {
        var id = ProjectIn(facts, command);
        var old = facts.Projects.First(p => p.Id == id).Name;
        var name = ProjectName.Validate(command["name"]);
        lock (_sync) EnsureUnique(Scan(RequireRoot()), name, ProjectName.ToFolderName(name), except: id);
        var values = new (string, AssistantValueDto)[] { ("from", TextOf(old)), ("to", TextOf(name)) };
        return new AssistantAction
        {
            Verb = AssistantVerbs.ProjectRename, Title = Tx("Assistant.Do.Rename.Title", values), Details = [Tx("Assistant.Do.ProjectRename.Detail"), CanUndo], Button = Button("Rename"),
            Done = Tx("Assistant.Do.Rename.Done", values), Look = () => ProjectNow(id)?.Name ?? "",
            Do = (_, _) =>
            {
                RenameProject(id, name);
                return Did(Undo(() => ProjectNow(id)?.Name == name, () => RenameProject(id, old)));
            },
        };
    }

    TemplateRow? TemplateNow(string id) => _app.GetTemplate(id);

    int ProjectsWith(string template) { lock (_sync) return FreshUsage().GetValueOrDefault(template); }

    static AssistantTextDto Reaches(int projects) => projects == 0 ? Tx("Assistant.Do.Template.NoProjects") : Tn("Assistant.Do.Template.Projects", projects);

    AssistantAction CreateTheTemplate(AssistantFacts facts, AssistantCommand command)
    {
        var name = CategoryNames.ValidateTemplate(command["name"]);
        lock (_sync) EnsureTemplateNameFree(name, except: null);
        var from = command["template"] is null ? null : TemplateIn(facts, command);
        var value = ("name", TextOf(name));
        return new AssistantAction
        {
            Verb = AssistantVerbs.TemplateCreate, Title = Tx("Assistant.Do.TemplateCreate.Title", value),
            Details = [from is null ? Tx("Assistant.Do.TemplateCreate.Empty") : Tx("Assistant.Do.TemplateCreate.Copy", ("template", TextOf(from.Name)), ("categories", CountOf("Assistant.Unit.Categories", from.CategoryCount))), CanUndo],
            Button = Button("Create"), Done = Tx("Assistant.Do.TemplateCreate.Done", value), Look = () => OnOff(_app.ListTemplates().Any(t => CategoryNames.Same(t.Name, name))),
            Do = (_, _) =>
            {
                var made = CreateTemplate(new TemplateCreateRequest(name, from?.Id)).Summary.Id;
                var content = ContentJson.Write(TemplateNow(made)!.Categories);
                return Did(Undo(() => TemplateNow(made) is { } now && now.Name == name && ContentJson.Write(now.Categories) == content && ProjectsWith(made) == 0, () => DeleteTemplate(made)),
                    link: GoTo(new AssistantPlaceDto(AssistantPages.Categories)));
            },
        };
    }

    AssistantAction RenameTheTemplate(AssistantFacts facts, AssistantCommand command)
    {
        var template = TemplateIn(facts, command);
        NotBuiltIn(TemplateNow(template.Id)!);
        var name = CategoryNames.ValidateTemplate(command["name"]);
        lock (_sync) EnsureTemplateNameFree(name, except: template.Id);
        var values = new (string, AssistantValueDto)[] { ("from", TextOf(template.Name)), ("to", TextOf(name)) };
        return new AssistantAction
        {
            Verb = AssistantVerbs.TemplateRename, Title = Tx("Assistant.Do.Rename.Title", values), Details = [Tx("Assistant.Do.TemplateRename.Detail"), CanUndo], Button = Button("Rename"),
            Done = Tx("Assistant.Do.Rename.Done", values), Look = () => TemplateNow(template.Id)?.Name ?? "",
            Do = (_, _) =>
            {
                RenameTemplate(template.Id, name);
                return Did(Undo(() => TemplateNow(template.Id)?.Name == name, () => RenameTemplate(template.Id, template.Name)));
            },
        };
    }

    bool CategoryHasClips(string template, string category)
    {
        lock (_sync)
            return Scan(RequireRoot()).Any(p => p.Record?.Template?.TemplateId == template && ProjectStore.CountClipGroups(p.Folder).Any(g => g.CategoryId == category));
    }

    AssistantAction AddTheCategory(AssistantFacts facts, AssistantCommand command)
    {
        var template = TemplateIn(facts, command);
        var asked = command["name"] ?? throw Refuse("Which.Category");
        // One of Clipper's own suggestions brings its texts (D73).
        var suggestion = SuggestionNamed(asked);
        var name = suggestion?.Name ?? CategoryNames.ValidateCategory(asked);
        var row = TemplateNow(template.Id)!;
        if (row.Categories.Any(c => CategoryNames.Same(c.Name, name))) throw new ClipperException(ErrorCodes.CategoryNameTaken, name, ClipperException.Arg("name", name));
        var values = new (string, AssistantValueDto)[] { ("name", CodeOf(name)), ("template", TextOf(template.Name)) };
        // M9.5: with no suggestion that fits, the texts written for it.
        var made = suggestion is null ? command.Made?.Category : null;
        var language = ScreenLanguageNow();
        AssistantAction? action = null;
        return action = new AssistantAction
        {
            Verb = AssistantVerbs.TemplateAddCategory, Title = Tx("Assistant.Do.CategoryAdd.Title", values),
            Details = [Tx(suggestion is not null ? "Assistant.Do.CategoryAdd.Suggestion" : made is null ? "Assistant.Do.CategoryAdd.Empty" : "Assistant.Do.CategoryAdd.Written"), Reaches(ProjectsWith(template.Id)), CanUndo],
            // A text the model wrote is read before it is saved.
            Words = made is null ? null : new AssistantWordsDto(ShownText(made)!), WordsOf = WordsKey(template.Id, name), CanGoAlone = made is null, Button = Button("Add"),
            Done = Tx("Assistant.Do.CategoryAdd.Done", values), Link = GoTo(new AssistantPlaceDto(AssistantPages.Categories)),
            Look = () => OnOff(TemplateNow(template.Id)?.Categories.Any(c => CategoryNames.Same(c.Name, name)) ?? throw new ClipperException(ErrorCodes.TemplateNotFound, template.Id)),
            Do = (_, _) =>
            {
                var id = AddCategory(template.Id, new CategoryAddRequest(name, null)).CategoryId;
                if (suggestion is not null) ApplySuggestion(template.Id, id, suggestion.Id);
                else if (made is not null) ReplaceCategory(template.Id, id, c => c with { Kind = made.Kind, SoundGroups = made.SoundGroups, Texts = Corrected(made, action!.Typed, language) });
                string? Now() => TemplateNow(template.Id)?.Categories.FirstOrDefault(c => c.Id == id) is { } category ? ContentJson.Write([category]) : null;
                var after = Now();
                // Taken back, it would leave every project of the template: not once a clip has it.
                return Did(Undo(() => after is not null && Now() == after && !CategoryHasClips(template.Id, id), () => RemoveCategory(template.Id, id)));
            },
        };
    }

    // ------------------------------------------------------------------ settings and models

    AssistantAction DefaultSetting(AssistantCommand command, string what, Func<ProcessingSettingsDto, bool> read, Func<ProcessingSettingsDto, bool, ProcessingSettingsDto> with)
    {
        var on = command["onoff"] == "on";
        var setting = ("setting", KeyOf("Assistant.Setting." + what));
        bool Now() => read(GetProcessingSettings());
        if (Now() == on) throw Refuse(on ? "Already.On" : "Already.Off", setting);
        var key = on ? "Assistant.Do.SettingOn" : "Assistant.Do.SettingOff";
        return new AssistantAction
        {
            Verb = command.Verb, Title = Tx(key + ".Title", setting), Details = [Tx("Assistant.Do.Default.Detail"), CanUndo], Button = Button(on ? "On" : "Off"), Done = Tx(key + ".Done", setting),
            Look = () => OnOff(Now()),
            Do = (_, _) =>
            {
                SetProcessingSettings(with(GetProcessingSettings(), on));
                return Did(Undo(() => Now() == on, () => SetProcessingSettings(with(GetProcessingSettings(), !on))));
            },
        };
    }

    AssistantAction ClipLimit(AssistantCommand command)
    {
        var seconds = int.Parse(command["seconds"]!, System.Globalization.CultureInfo.InvariantCulture);
        int Now() => GetProcessingSettings().ClipMaxSeconds;
        var before = Now();
        if (before == seconds) throw Refuse("Already.ClipLimit", ("time", SecondsOf(seconds)));
        var values = new (string, AssistantValueDto)[] { ("time", SecondsOf(seconds)), ("before", SecondsOf(before)) };
        return new AssistantAction
        {
            Verb = AssistantVerbs.ClipLimit, Title = Tx("Assistant.Do.ClipLimit.Title", values), Details = [Tx("Assistant.Do.ClipLimit.Detail", values), CanUndo], Button = Button("Change"),
            Done = Tx("Assistant.Do.ClipLimit.Done", values), Look = () => Invariant(Now()),
            Do = (_, _) =>
            {
                SetProcessingSettings(GetProcessingSettings() with { ClipMaxSeconds = seconds });
                return Did(Undo(() => Now() == seconds, () => SetProcessingSettings(GetProcessingSettings() with { ClipMaxSeconds = before })));
            },
        };
    }

    AssistantAction UseModel(AssistantFacts facts, AssistantCommand command)
    {
        var model = ModelIn(facts, command);
        if (model.Active) throw Refuse("Already.Model", ("name", TextOf(model.Name)));
        var before = facts.Models.FirstOrDefault(m => m.Active);
        LlmDto? Now(string id) => GetModels().Llms.FirstOrDefault(m => m.Id == id);
        var value = ("name", TextOf(model.Name));
        var details = new List<AssistantTextDto>();
        if (model.State != PackageState.Ready) details.Add(Tx("Assistant.Do.ModelUse.Download", ("size", BytesOf(model.SizeBytes - model.DoneBytes))));
        if (model.SlowerOnThisCard) details.Add(Tx("Assistant.Do.ModelUse.Slower"));
        details.Add(Tx("Assistant.Do.ModelUse.Detail"));
        if (before is { State: PackageState.Ready }) details.Add(CanUndo);
        return new AssistantAction
        {
            Verb = AssistantVerbs.ModelUse, Title = Tx("Assistant.Do.ModelUse.Title", value), Details = details, Button = Button("Use"),
            Done = Tx(model.State == PackageState.Ready ? "Assistant.Do.ModelUse.Done" : "Assistant.Do.ModelUse.Downloading", value), Link = GoTo(new AssistantPlaceDto(AssistantPages.Models)),
            Look = () => ActiveLlmId() + " " + Now(model.Id)?.State,
            Do = (_, _) =>
            {
                ActivateLlm(model.Id);
                return Did(before is { State: PackageState.Ready } ? Undo(() => ActiveLlmId() == model.Id && Now(before.Id)?.State == PackageState.Ready, () => ActivateLlm(before.Id)) : null);
            },
        };
    }

    AssistantAction FreeModel()
    {
        LlmRuntimeState Now() { lock (_modelsSync) return _llmState; }
        // The question itself needs the model, so it is loaded now unless it could not be.
        if (Now() is not (LlmRuntimeState.Loaded or LlmRuntimeState.Loading)) throw Refuse("ModelNotLoaded");
        return new AssistantAction
        {
            Verb = AssistantVerbs.ModelRelease, Title = Tx("Assistant.Do.ModelFree.Title"), Details = [Tx("Assistant.Do.ModelFree.Detail")], Button = Button("Free"), Done = Tx("Assistant.Do.ModelFree.Done"),
            Look = () => Now() is LlmRuntimeState.Loaded or LlmRuntimeState.Loading ? "loaded" : "free",
            Do = async (_, _) => { await ReleaseLlmAsync().ConfigureAwait(false); return new AssistantResult(); },
        };
    }

    AssistantAction ExtraMemory(AssistantCommand command)
    {
        var mib = int.Parse(command["gigabytes"]!, System.Globalization.CultureInfo.InvariantCulture) * 1024;
        var before = ExtraMemoryMib();
        static AssistantValueDto Size(int value) => value == 0 ? KeyOf("Assistant.Figure.NoExtraMemory") : BytesOf(value * 1024L * 1024);
        if (before == mib) throw Refuse("Already.ExtraMemory", ("size", Size(mib)));
        var values = new (string, AssistantValueDto)[] { ("size", Size(mib)), ("before", Size(before)) };
        return new AssistantAction
        {
            Verb = AssistantVerbs.ModelMemory, Title = Tx("Assistant.Do.ExtraMemory.Title", values), Details = [Tx("Assistant.Do.ExtraMemory.Detail", values), CanUndo], Button = Button("Change"),
            Done = Tx("Assistant.Do.ExtraMemory.Done", values), Look = () => Invariant(ExtraMemoryMib()),
            Do = (_, _) =>
            {
                SetLlmExtraMemory(mib);
                return Did(Undo(() => ExtraMemoryMib() == mib, () => SetLlmExtraMemory(before)));
            },
        };
    }

    AssistantAction InterfaceLanguage(AssistantCommand command)
    {
        // I4: any language Clipper ships, by its English name as the grammar writes it.
        var code = command["interface"] == "Spanish" ? Languages.Spanish
            : Languages.Roster.FirstOrDefault(l => l.EnglishName == command["interface"] && Languages.IsSupported(l.Code))?.Code ?? Languages.English;
        string? Now() => _app.Get(AppStore.KeyLanguage);
        var before = Now() ?? Languages.English;
        var value = ("language", KeyOf(code is Languages.Spanish or Languages.English ? "Lang." + code : "Settings.Language.Name." + code));
        if (before == code) throw Refuse("Already.Interface", value);
        return new AssistantAction
        {
            Verb = AssistantVerbs.Language, Title = Tx("Assistant.Do.Language.Title", value), Details = [Tx("Assistant.Do.Language.Detail"), CanUndo], Button = Button("Change"),
            Done = Tx("Assistant.Do.Language.Done", value), Look = () => Now() ?? "",
            Do = (_, _) =>
            {
                SetLanguage(code);
                return Did(Undo(() => Now() == code, () => SetLanguage(before)));
            },
        };
    }

    // ------------------------------------------------------------------ deleting: always a card of its own

    AssistantAction DeleteTheProject(AssistantFacts facts, AssistantCommand command)
    {
        var id = ProjectIn(facts, command);
        var dto = GetProject(id);
        var check = CheckDelete(id);
        int published;
        lock (_sync) published = ProjectStore.CountClipGroups(dto.FolderPath).Where(g => g.State == ClipState.Published).Sum(g => g.Count);
        var value = ("name", TextOf(dto.Name));
        string Look() => ProjectNow(id) is { } now ? $"{now.Name} {now.SourceCount} {now.VoiceCount} {now.ClipCount} {CheckDelete(id).FitsRecycleBin}" : throw new ClipperException(ErrorCodes.ProjectNotFound, id.ToString("D"));
        return new AssistantAction
        {
            Verb = AssistantVerbs.ProjectDelete, Title = Tx("Assistant.Do.ProjectDelete.Title", value),
            Details =
            [
                Tx("Assistant.Do.ProjectDelete.Holds", ("sources", CountOf("Assistant.Unit.Sources", dto.SourceCount)), ("voices", CountOf("Assistant.Unit.Voices", dto.VoiceCount)),
                    ("clips", CountOf("Assistant.Unit.Clips", dto.ClipCount)), ("published", CountOf("Assistant.Unit.Published", published))),
                Tx(check.FitsRecycleBin ? "Assistant.Do.ProjectDelete.Recycled" : "Assistant.Do.ProjectDelete.Forever", ("size", BytesOf(check.SizeBytes))), Tx("Assistant.Do.Delete.Originals"),
            ],
            Button = Button("DeleteProject"), Done = Tx(check.FitsRecycleBin ? "Assistant.Do.ProjectDelete.DoneRecycled" : "Assistant.Do.ProjectDelete.Done", value), Look = Look,
            Do = (_, _) => { DeleteProject(id, permanent: !check.FitsRecycleBin); return Did(); },
        };
    }

    AssistantAction DeleteTheSource(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var source = SourceIn(facts, command);
        (int Files, ItemsImpact Impact) Now()
        {
            lock (_sync)
            {
                var folder = ProjectFolder(project);
                var data = ProjectStore.ReadSources(folder);
                if (data.Sources.All(s => s.Id != source.Id)) throw new ClipperException(ErrorCodes.SourceNotFound, source.Id.ToString("D"));
                return (Shown(data, source.Id).Count(), ProjectStore.ReadItemsImpact(folder, [.. data.ItemsOf(source.Id).Select(i => i.Id)]));
            }
        }
        var (files, impact) = Now();
        var value = ("name", TextOf(source.Name));
        return new AssistantAction
        {
            Verb = AssistantVerbs.SourceDelete, Title = Tx("Assistant.Do.SourceDelete.Title", value),
            Details =
            [
                Tx("Assistant.Do.SourceDelete.Holds", ("files", CountOf("Assistant.Unit.Files", files)), ("phrases", CountOf("Assistant.Unit.Phrases", impact.Phrases)),
                    ("clips", CountOf("Assistant.Unit.Clips", impact.Clips)), ("published", CountOf("Assistant.Unit.Published", impact.Published))),
                .. impact.Samples > 0 ? new[] { Tn("Assistant.Do.FilesRemove.Samples", impact.Samples) } : [],
                Tx("Assistant.Do.SourceDelete.Lost"),
            ],
            Button = Button("DeleteSource"), Done = Tx("Assistant.Do.SourceDelete.Done", value), Look = () => Now() is var now ? $"{now.Files} {now.Impact}" : "",
            Do = (_, _) => { RemoveSource(project, source.Id); return Did(); },
        };
    }

    AssistantAction DeleteTheVoice(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var voice = VoiceIn(facts, command);
        (int Samples, int Files, int Clips) Now()
        {
            lock (_sync)
            {
                var folder = ProjectFolder(project);
                var data = ProjectStore.ReadVoices(folder, withVectors: false, withPhrases: false);
                if (data.Voices.All(v => v.Id != voice.Id)) throw new ClipperException(ErrorCodes.VoiceNotFound, voice.Id.ToString("D"));
                return (data.Labels.Count(l => l.VoiceId == voice.Id && l.Kind == PhraseLabelKind.Voice), data.Answers.Count(a => a.VoiceId == voice.Id),
                    ProjectStore.CountClipGroups(folder).Where(g => g.VoiceId == voice.Id && g.State != ClipState.Rejected).Sum(g => g.Count));
            }
        }
        var (samples, answered, clips) = Now();
        var value = ("name", TextOf(voice.Name));
        var details = new List<AssistantTextDto>();
        if (samples > 0) details.Add(Tx("Assistant.Do.VoiceDelete.Holds", ("samples", CountOf("Assistant.Unit.Samples", samples))));
        if (answered > 0) details.Add(Tn("Assistant.Do.VoiceDelete.Files", answered));
        if (clips > 0) details.Add(Tn("Assistant.Do.VoiceDelete.Clips", clips));
        details.Add(CannotUndo);
        return new AssistantAction
        {
            Verb = AssistantVerbs.VoiceDelete, Title = Tx("Assistant.Do.VoiceDelete.Title", value), Details = details, Button = Button("DeleteVoice"), Done = Tx("Assistant.Do.VoiceDelete.Done", value),
            Look = () => Now().ToString(),
            Do = (_, _) => { RemoveVoice(project, voice.Id); return Did(); },
        };
    }

    AssistantAction DeleteTheTemplate(AssistantFacts facts, AssistantCommand command)
    {
        var template = TemplateIn(facts, command);
        NotBuiltIn(TemplateNow(template.Id)!);
        var projects = ProjectsWith(template.Id);
        var value = ("name", TextOf(template.Name));
        return new AssistantAction
        {
            Verb = AssistantVerbs.TemplateDelete, Title = Tx("Assistant.Do.TemplateDelete.Title", value),
            Details = [Tn("Assistant.Do.TemplateDelete.Holds", template.CategoryCount), projects == 0 ? Tx("Assistant.Do.Template.NoProjects") : Tn("Assistant.Do.TemplateDelete.Projects", projects), CannotUndo],
            Button = Button("DeleteTemplate"), Done = Tx("Assistant.Do.TemplateDelete.Done", value),
            Look = () => TemplateNow(template.Id) is { } now ? $"{now.Name} {now.Categories.Count} {ProjectsWith(template.Id)}" : throw new ClipperException(ErrorCodes.TemplateNotFound, template.Id),
            Do = (_, _) => { DeleteTemplate(template.Id); return Did(); },
        };
    }

    AssistantAction RemoveTheCategory(AssistantFacts facts, AssistantCommand command)
    {
        var template = TemplateIn(facts, command);
        var row = TemplateNow(template.Id)!;
        var category = One(command, "category", "CategoryIn", row.Categories.Select(c => (c.Name, c)));
        var projects = ProjectsWith(template.Id);
        if (row.Categories.Count == 1 && projects > 0) throw new ClipperException(ErrorCodes.TemplateLastCategory, template.Id, ClipperException.Arg("name", template.Name));
        var values = new (string, AssistantValueDto)[] { ("name", CodeOf(category.Name)), ("template", TextOf(template.Name)) };
        return new AssistantAction
        {
            Verb = AssistantVerbs.TemplateRemoveCategory, Title = Tx("Assistant.Do.CategoryDelete.Title", values), Details = [Reaches(projects), Tx("Assistant.Do.CategoryDelete.Lost"), CannotUndo],
            Button = Button("DeleteCategory"), Done = Tx("Assistant.Do.CategoryDelete.Done", values),
            Look = () => TemplateNow(template.Id)?.Categories.FirstOrDefault(c => c.Id == category.Id) is { } now ? $"{now.Name} {ProjectsWith(template.Id)}" : throw new ClipperException(ErrorCodes.CategoryNotFound, category.Id),
            Do = (_, _) => { RemoveCategory(template.Id, category.Id); return Did(); },
        };
    }

    AssistantAction DeleteTheModel(AssistantFacts facts, AssistantCommand command)
    {
        var model = ModelIn(facts, command);
        if (model.Active) throw new ClipperException(ErrorCodes.ModelsLlmInUse, model.Id, ClipperException.Arg("name", model.Name));
        if (model.DoneBytes == 0) throw Refuse("ModelNotHere", ("name", TextOf(model.Name)));
        LlmDto Now() => GetModels().Llms.FirstOrDefault(m => m.Id == model.Id) ?? throw new ClipperException(ErrorCodes.ModelsLlmNotFound, model.Id);
        var value = ("name", TextOf(model.Name));
        return new AssistantAction
        {
            Verb = AssistantVerbs.ModelDelete, Title = Tx("Assistant.Do.ModelDelete.Title", value),
            Details = [Tx(model.Source == LlmSource.Imported ? "Assistant.Do.ModelDelete.Imported" : "Assistant.Do.ModelDelete.Catalog", ("size", BytesOf(model.DoneBytes)))],
            Button = Button("DeleteModel"), Done = Tx("Assistant.Do.ModelDelete.Done", value), Look = () => Now() is var now ? $"{now.Active} {now.DoneBytes}" : "",
            Do = (_, _) => { RemoveLlm(model.Id); return Did(); },
        };
    }

    AssistantAction RedoTheLibrary(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        RequireOpenHere(project);
        RequireStart(facts.Extraction!);
        var voice = command["voice"] is null ? null : VoiceIn(facts, command);
        // One character's part always keeps what was reviewed (D226).
        var keep = voice is not null || command["keep"] != "deleting everything";
        (int Gone, int Kept) Now()
        {
            lock (_sync)
            {
                var real = ProjectStore.CountClipGroups(ProjectFolder(project)).Where(g => !g.Composed && (voice is null || g.VoiceId == voice.Id)).ToList();
                return (real.Where(g => !keep || !g.Reviewed).Sum(g => g.Count), keep ? real.Where(g => g.Reviewed).Sum(g => g.Count) : 0);
            }
        }
        var (gone, kept) = Now();
        if (gone + kept == 0 && facts.Extraction!.Extracted == 0) throw Refuse("NothingExtracted");
        var details = new List<AssistantTextDto> { Tn("Assistant.Do.Redo.Gone", gone) };
        if (keep) details.Add(kept > 0 ? Tn("Assistant.Do.Redo.Kept", kept) : Tx("Assistant.Do.Redo.NoneReviewed"));
        else details.Add(Tx("Assistant.Do.Redo.Everything"));
        details.Add(Tn("Assistant.Do.Redo.Files", facts.Extraction!.Extracted));
        details.Add(CannotUndo);
        var value = ("name", TextOf(voice?.Name ?? ""));
        return new AssistantAction
        {
            Verb = AssistantVerbs.RedoLibrary, Title = Tx(voice is null ? "Assistant.Do.Redo.Title" : "Assistant.Do.RedoVoice.Title", value), Details = details, Button = Button("Redo"),
            Done = Tx("Assistant.Do.Extract.Done"), Look = () => Now().ToString(),
            Do = (_, _) => { ReextractLibrary(project, new LibraryReextractRequest(keep, voice?.Id)); return Did(); },
            Follow = FollowExtraction(project, Math.Max(1, facts.Extraction.Extracted)),
            Stop = () => PauseWork(project),
        };
    }

    AssistantAction RedoComposed(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var voice = command["voice"] is null ? null : VoiceIn(facts, command);
        int Now()
        {
            lock (_sync)
                return ProjectStore.ReadComposed(ProjectFolder(project)).Count(c => c.Origin == ComposedOrigin.Pass && c.State == ClipState.Pending && (voice is null || c.VoiceId == voice.Id));
        }
        var gone = Now();
        if (facts.Extraction!.Composition is not { Enabled: true }) throw new AssistantRefusal(Tx("Assistant.Refuse.ComposeOff"), new AssistantPlaceDto(AssistantPages.ProjectSettings, project));
        var value = ("name", TextOf(voice?.Name ?? ""));
        return new AssistantAction
        {
            Verb = AssistantVerbs.RedoComposed, Title = Tx(voice is null ? "Assistant.Do.RedoComposed.Title" : "Assistant.Do.RedoComposedVoice.Title", value),
            Details = [Tn("Assistant.Do.RedoComposed.Gone", gone), Tx("Assistant.Do.RedoComposed.Kept"), CannotUndo], Button = Button("Redo"), Done = Tx("Assistant.Do.RedoComposed.Done"),
            Look = () => Invariant(Now()),
            Do = (_, _) => { Recompose(project, voice?.Id); return Did(); },
        };
    }
}
