using System.Globalization;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Guide;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>M9.5 (D302; Technical Architecture §51.4): what the assistant could not order until now and is done by hand all the same: duplicating a project, writing what a category is for, the
/// export profiles, the Library's folder, phrases of the Compositor's and deleting clips. Each goes through the same call as the page's own button, and waits on its card.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>The most clips a card deletes, rejects or recovers: each has its row, to hear it and take it off.</summary>
    const int AssistantManyClipsMax = 500;

    // ------------------------------------------------------------------ from a tool's arguments to a command

    async Task<(string Key, IReadOnlyList<AssistantCommand> Commands)> MoreOrderedAsync(string tool, JsonObject args, LookWork work, AssistantAsked turn, CancellationToken token)
    {
        var facts = work.Facts;
        string? Said(string name) => ToolConversation.Written(args[name])?.Trim() is { Length: > 0 } text ? text : null;
        bool? Yes(string name) => Said(name)?.ToLowerInvariant() switch { "true" or "yes" or "1" => true, "false" or "no" or "0" => false, _ => null };
        AssistantCommand Command(string verb, string said, params (string Slot, string? Value)[] values) =>
            new(verb, values.Where(v => v.Value is not null).ToDictionary(v => v.Slot, v => v.Value!), new HashSet<string>()) { Said = said };
        switch (tool)
        {
            case AssistantTables.CopyProject:
            {
                var project = Said("project") ?? facts.ProjectName ?? throw new OrderError("no project is open: say which one with project");
                var clips = Yes("with_clips") ?? true;
                return (tool, [Command(AssistantVerbs.ProjectCopy, $"duplicate project \"{project}\"{(clips ? "" : " without its clips")}{(Said("name") is { } called ? $" as \"{called}\"" : "")}",
                    ("project", AssistantLanguage.Shown(project)), ("name", Said("name")), ("clips", clips ? "yes" : "no"))]);
            }
            case AssistantTables.Define:
            {
                var category = Said("category") ?? throw new OrderError("say the category");
                var template = Said("template") ?? OpenTemplate(facts) ?? throw new OrderError("no project is open: say the template");
                var added = Yes("new") == true;
                var command = Command(added ? AssistantVerbs.TemplateAddCategory : AssistantVerbs.CategoryDefine, $"{(added ? "add category" : "write the definition of category")} \"{category}\" in template \"{template}\"",
                    (added ? "name" : "category", category), ("template", AssistantLanguage.Shown(template)), ("about", Said("about")));
                if (!added && HasText(work, turn, command) is { } has) throw new OrderError(has);
                return ($"{tool} {template} {category}", await WithTextsAsync(facts, [command], turn, token).ConfigureAwait(false));
            }
            case AssistantTables.Profile:
            {
                var name = Said("name") ?? throw new OrderError("say the profile's name");
                var action = Said("action");
                var verb = action switch
                {
                    "create" => AssistantVerbs.ProfileCreate,
                    "change" => AssistantVerbs.ProfileChange,
                    "delete" => AssistantVerbs.ProfileDelete,
                    _ => throw new OrderError("action is create, change or delete"),
                };
                return ($"{tool} {name}", [Command(verb, $"{action} export profile \"{name}\"", ("profile", name), ("name", Said("new_name")), ("target", Said("target")), ("format", Said("format")),
                    ("bitrate", Said("bitrate_kbps")), ("rate", Said("sample_rate")))]);
            }
            case AssistantTables.Folder:
            {
                var path = Said("path") ?? throw new OrderError("say the folder's whole path");
                var how = Said("how") ?? "move";
                return (tool, [Command(AssistantVerbs.LibraryFolder, $"{(how == "use" ? "use another folder for the Library" : "move the Library")}: {path}", ("path", path), ("how", how))]);
            }
            case AssistantTables.Compose:
            {
                var voice = Said("character") ?? throw new OrderError("say the character");
                var what = Said("what") ?? throw new OrderError("say what the phrase should say or be about");
                return ($"{tool} {voice}", [Command(AssistantVerbs.PhraseCompose, $"compose phrases of \"{voice}\": {what}", ("voice", AssistantLanguage.Shown(voice)), ("what", what))]);
            }
            default: throw new OrderError("there is no such tool");
        }
    }

    /// <summary>What a category says already, when it is ordered to write it without having read that: asked for a definition for the categories that have none, the model ordered one for each. Told once;
    /// ordered again just the same, it goes on.</summary>
    string? HasText(LookWork work, AssistantAsked turn, AssistantCommand command)
    {
        try
        {
            var row = TemplateNow(TemplateIn(work.Facts, command).Id)!;
            var known = CategoryOf(row, command);
            // One on a card that still waits is being put right, and it was told of it.
            if (Written(known) is not { Definition: { Length: > 0 } now } text || WaitingText(turn, WordsKey(row.Id, known.Name)) is not null || !work.Texts.Add(WordsKey(row.Id, known.Name))
                || work.Messages.Any(m => ToolConversation.Text(m["content"])?.Contains(AssistantChat.Cut(now, 60).TrimEnd('…'), StringComparison.OrdinalIgnoreCase) == true)) return null;
            return $"nothing is ordered yet, since «{known.Name}» has a text already: {now}{(text.Examples.Count > 0 ? " Examples: " + string.Join(" / ", text.Examples) : "")}{(text.Exclude.Length > 0 ? " It leaves out: " + text.Exclude : "")}\n"
                + "If they want that one changed, order it again just the same. If they asked only for the categories that have none, leave this one as it is.";
        }
        catch (AssistantRefusal) { return null; }
    }

    /// <summary>The open project's template, by its name.</summary>
    string? OpenTemplate(AssistantFacts facts) => facts.ProjectId is { } id && GetProjectCategories(id).Template is { TemplateId: { } used } ? facts.Templates.FirstOrDefault(t => t.Id == used)?.Name : null;

    // ------------------------------------------------------------------ a category's texts

    /// <summary>The commands with the texts of the categories they write (M9.5): the ones a definition was asked for, and the ones added that no suggestion of Clipper's fits. The caller holds the
    /// model's turn. A category the model does not manage to write goes on without them, and its card says so.</summary>
    async Task<IReadOnlyList<AssistantCommand>> WithTextsAsync(AssistantFacts facts, IReadOnlyList<AssistantCommand> commands, AssistantAsked turn, CancellationToken token)
    {
        if (!commands.Any(c => c.Made is null && c.Verb is AssistantVerbs.CategoryDefine or AssistantVerbs.TemplateAddCategory)) return commands;
        var list = new List<AssistantCommand>();
        foreach (var command in commands)
        {
            if (command.Made is not null || command.Verb is not (AssistantVerbs.CategoryDefine or AssistantVerbs.TemplateAddCategory)) { list.Add(command); continue; }
            TemplateRow row;
            CategoryDto? known = null;
            string name;
            try
            {
                row = TemplateNow(TemplateIn(facts, command).Id)!;
                if (command.Verb == AssistantVerbs.CategoryDefine) name = (known = CategoryOf(row, command)).Name;
                else
                {
                    name = command["name"] ?? "";
                    // Clipper's own suggestion brings its texts, and a name that is already there has nothing to write: the card, or its refusal, says so.
                    if (name.Length == 0 || SuggestionNamed(name) is not null || row.Categories.Any(c => CategoryNames.Same(c.Name, name))) { list.Add(command); continue; }
                }
            }
            catch (AssistantRefusal) { list.Add(command); continue; }
            var about = command["about"] ?? (turn.Question.Length > 0 ? turn.Question : name);
            // 256 C: it is also put right in words: from the text on the card that still waits, or from the one it has. What they ask goes last and wins: asked to take the goodbyes in, the model
            // left them out, because the text it had did.
            if ((WaitingText(turn, WordsKey(row.Id, name)) ?? (known is null ? null : Written(known))) is { Definition.Length: > 0 } now)
                about = "It has a text already: " + now.Definition + (now.Examples.Count > 0 ? " Examples: " + string.Join(" / ", now.Examples) : "") + (now.Exclude.Length > 0 ? " It leaves out: " + now.Exclude : "")
                    + "\nThey now ask to change it: " + about + (turn.Question.Length > 0 && !about.Contains(turn.Question, StringComparison.OrdinalIgnoreCase) ? $"\nTheir own words: {turn.Question}" : "")
                    + "\nWrite it with that change made. It wins over the text it has: what they want in it goes in definition and in one of the examples, and never in exclude, even if it was left out until now or "
                    + "another category is about it; what they want out goes in exclude. What they do not speak of stays as it is.";
            list.Add(command with { Made = await TextsOfAsync(row, name, known, about, token).ConfigureAwait(false) });
        }
        return list;
    }

    /// <summary>The category of a template a command names: by its name, its label in the interface or a suggestion's.</summary>
    static CategoryDto CategoryOf(TemplateRow template, AssistantCommand command)
    {
        var said = command["category"] ?? throw Refuse("Which.Category");
        return template.Categories.FirstOrDefault(c => CategoryNames.Same(c.Name, said)) ?? template.Categories.FirstOrDefault(c => AssistantLanguage.Key(c.Name) == AssistantLanguage.Key(said))
            ?? (SuggestionNamed(said) is { } suggestion ? template.Categories.FirstOrDefault(c => CategoryNames.Same(c.Name, suggestion.Name)) : null)
            ?? (AssistantLanguage.Resolve(said, [.. template.Categories.Select(c => c.Name)]) is { } near ? template.Categories.First(c => c.Name == near) : null)
            ?? throw Refuse("NotFound.Category", ("name", TextOf(said)));
    }

    /// <summary>What a category is for, written as a template's draft writes it (M6.1): in English, which is what classifies, then in Spanish and in the interface's language. Null when the model gives
    /// nothing readable. The caller holds the model's turn.</summary>
    async Task<DraftCategory?> TextsOfAsync(TemplateRow template, string name, CategoryDto? known, string about, CancellationToken token)
    {
        static string English(CategoryDto c) => (c.Texts.GetValueOrDefault(Languages.English) ?? c.Texts.Values.FirstOrDefault())?.Definition ?? "";
        var others = template.Categories.Where(c => c.Id != known?.Id).Select(c => new DraftCategory(c, English(c), DraftState.Ready)).ToList();
        var category = new DraftCategory(known ?? new CategoryDto(Guid.NewGuid().ToString("N"), name, null, CategoryKinds.Speech, [], new Dictionary<string, CategoryTextDto>()), about, DraftState.Writing);
        var english = await FillAsync(TemplateWriter.TextsForm(category, [.. others, category]), TemplateWriter.ReadTexts,
            a => TemplateWriter.WrongTexts(a, "", [.. others.Where(c => c.Category.Texts.ContainsKey(Languages.English)).Select(c => (c.Name, c.Category.Texts[Languages.English]))]),
            a => TemplateWriter.Kept(a, ""), token, held: true).ConfigureAwait(false);
        if (english is null) return null;
        var texts = new Dictionary<string, CategoryTextDto> { [Languages.English] = english.Text };
        if (await FillAsync(TemplateWriter.SpanishForm(english.Text), TemplateWriter.ReadSpanish, t => TemplateWriter.WrongSpanish(t, ""), t => TemplateWriter.Kept(t, ""), token, held: true).ConfigureAwait(false) is { } spanish)
            texts[Languages.Spanish] = spanish;
        var language = ScreenLanguageNow();
        if (language is not (Languages.Spanish or Languages.English) && TemplateWriter.WritesIn(language)
            && await FillAsync(TemplateWriter.InterfaceForm(english.Text, language), TemplateWriter.ReadSpanish, t => TemplateWriter.WrongIn(t, language, ""), t => TemplateWriter.Kept(t, "", language), token, held: true)
                .ConfigureAwait(false) is { } own)
            texts[language] = own;
        // What it already is stays: only what it is for is written.
        return category with { Category = category.Category with { Kind = known?.Kind ?? english.Kind, SoundGroups = known?.SoundGroups ?? english.Sounds, Texts = texts }, State = DraftState.Ready };
    }

    /// <summary>A category's text as the card shows it: in the interface's language when it is written in it.</summary>
    CategoryTextDto? ShownText(CategoryDto category)
    {
        var language = ScreenLanguageNow();
        return category.Texts.GetValueOrDefault(CategoryTexts.Own) ?? category.Texts.GetValueOrDefault(language) ?? category.Texts.GetValueOrDefault(Languages.English) ?? category.Texts.Values.FirstOrDefault();
    }

    /// <summary>The same in English, when it is written in it: what a category's texts are written from.</summary>
    static CategoryTextDto? Written(CategoryDto category) => category.Texts.GetValueOrDefault(CategoryTexts.Own) ?? category.Texts.GetValueOrDefault(Languages.English) ?? category.Texts.Values.FirstOrDefault();

    static string WordsKey(string template, string category) => template + "\n" + AssistantLanguage.Key(category);

    /// <summary>The text of a category on a card of this conversation that still waits, the last one.</summary>
    CategoryTextDto? WaitingText(AssistantAsked turn, string of)
    {
        lock (_assistantSync)
            return _talks.Values.FirstOrDefault(t => t.Turns.Contains(turn))?.Turns.SelectMany(t => t.Blocks).Where(b => b.Card is { Open: true }).SelectMany(b => b.Card!.Steps)
                .LastOrDefault(s => s.State == AssistantStepState.Waiting && s.Action.WordsOf == of && s.Action.Words is not null)?.Action.Words!.Text;
    }

    /// <summary>A category's texts as they are saved: the ones written, or, once a box was changed by hand, that text alone, as in Categorías (D70).</summary>
    static IReadOnlyDictionary<string, CategoryTextDto> Corrected(CategoryDto made, CategoryTextDto? typed, string language) => typed is null ? made.Texts
        : TemplateContent.Update([made], made.Id, new CategoryUpdateRequest(Definition: typed.Definition, Examples: [.. typed.Examples.Where(e => e.Trim().Length > 0)], Exclude: typed.Exclude, Language: language))[0].Texts;

    AssistantAction DefineTheCategory(AssistantFacts facts, AssistantCommand command)
    {
        var template = TemplateIn(facts, command);
        var before = CategoryOf(TemplateNow(template.Id)!, command);
        var made = command.Made?.Category ?? throw Refuse("NotWritten", ("name", CodeOf(before.Name)));
        var values = new (string, AssistantValueDto)[] { ("name", CodeOf(before.Name)), ("template", TextOf(template.Name)) };
        CategoryDto? Now() => TemplateNow(template.Id)?.Categories.FirstOrDefault(c => c.Id == before.Id);
        var old = ShownText(before) is { Definition.Length: > 0 } text ? text : null;
        var language = ScreenLanguageNow();
        AssistantAction? action = null;
        return action = new AssistantAction
        {
            Verb = AssistantVerbs.CategoryDefine, Title = Tx(old is null ? "Assistant.Do.Define.New" : "Assistant.Do.Define.Title", values),
            Details = [Tx("Assistant.Do.Define.Template", values), Reaches(ProjectsWith(template.Id)), Tx("Assistant.Do.Define.Clips"), CanUndo],
            Words = new AssistantWordsDto(ShownText(made)!, old), WordsOf = WordsKey(template.Id, before.Name),
            Button = Button("Save"), Done = Tx("Assistant.Do.Define.Done", values), Link = GoTo(new AssistantPlaceDto(AssistantPages.Categories, TemplateId: template.Id)),
            Look = () => ContentJson.Write([Now() ?? throw new ClipperException(ErrorCodes.CategoryNotFound, before.Id)]),
            Do = (_, _) =>
            {
                ReplaceCategory(template.Id, before.Id, c => c with { Texts = Corrected(made, action!.Typed, language) });
                var after = Now() is { } now ? ContentJson.Write([now]) : null;
                return Did(Undo(() => after is not null && Now() is { } still && ContentJson.Write([still]) == after, () => ReplaceCategory(template.Id, before.Id, c => c with { Texts = before.Texts })));
            },
        };
    }

    /// <summary>A category of a template with something of it changed, as <see cref="UpdateCategory"/> stores it.</summary>
    void ReplaceCategory(string templateId, string categoryId, Func<CategoryDto, CategoryDto> change)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            if (template.Categories.All(c => c.Id != categoryId)) throw new ClipperException(ErrorCodes.CategoryNotFound, categoryId);
            Save(template, [.. template.Categories.Select(c => c.Id == categoryId ? change(c) : c)]);
        }
    }

    // ------------------------------------------------------------------ duplicating a project

    AssistantAction DuplicateTheProject(AssistantFacts facts, AssistantCommand command)
    {
        var id = ProjectIn(facts, command);
        var info = GetDuplicateInfo(id);
        // Rejected and composed ones are copied as well, though the summary does not count them.
        var clips = command["clips"] != "no";
        string name;
        lock (_sync)
        {
            var scanned = Scan(RequireRoot());
            if (command["name"] is { } given)
            {
                name = ProjectName.Validate(given);
                EnsureUnique(scanned, name, ProjectName.ToFolderName(name), except: null);
            }
            else name = CopyNameOf(info.Name, scanned);
        }
        var bytes = info.DataBytes + (info.AudioShared ? 0 : info.AudioBytes) + (clips ? info.ClipBytes : 0);
        if (info.FreeBytes is { } free && free < bytes) throw NoSpace(RequireRoot(), bytes);
        var values = new (string, AssistantValueDto)[] { ("name", TextOf(info.Name)), ("copy", TextOf(name)) };
        var going = new Going(this);
        return new AssistantAction
        {
            Verb = AssistantVerbs.ProjectCopy, Title = Tx("Assistant.Do.ProjectCopy.Title", values),
            Rows =
            [
                Row("Called", Plain(TextOf(name))),
                Row("Copies", Tx(clips && info.Clips > 0 ? "Assistant.Do.ProjectCopy.HoldsClips" : "Assistant.Do.ProjectCopy.Holds", ("sources", CountOf("Assistant.Unit.Sources", info.Sources)), ("voices", CountOf("Assistant.Unit.Voices", info.Voices)),
                    ("clips", CountOf("Assistant.Unit.Clips", info.Clips)))),
                Row("Leaves", Tx(clips ? "Assistant.Do.ProjectCopy.NoExports" : "Assistant.Do.ProjectCopy.NoClips")),
                Row("Takes", info.FreeBytes is { } room ? Tx("Assistant.Do.ProjectCopy.Size", ("size", BytesOf(bytes)), ("free", BytesOf(room))) : Plain(BytesOf(bytes))),
            ],
            Details = [Tx("Assistant.Do.ProjectCopy.Same")],
            Button = Button("Duplicate"), Done = Tx("Assistant.Do.ProjectCopy.Done", values),
            Look = () => { lock (_sync) return $"{Readable(Find(RequireRoot(), id)).Record!.Name} {Scan(RequireRoot()).Any(p => p.Record?.Name == name)}"; },
            Do = (_, _) =>
            {
                going.Run(() =>
                {
                    var made = DuplicateProject(id, new ProjectDuplicateRequest(name, true, true, true, clips, null));
                    going.Link = new AssistantLinkDto(Tx("Assistant.See.Project", ("name", TextOf(made.Name))), new AssistantPlaceDto(AssistantPages.Summary, made.Id));
                    return Task.CompletedTask;
                }, ErrorCodes.ProjectCopyCancelled);
                return Did();
            },
            Follow = () =>
            {
                var progress = _copyProgress;
                return going.Now(progress is { TotalBytes: > 0 } p && p.Project == id ? Tx("Assistant.Progress.Bytes", ("done", BytesOf(p.DoneBytes)), ("total", BytesOf(p.TotalBytes))) : Tx("Assistant.Progress.Starting"),
                    progress is { TotalBytes: > 0 } q && q.Project == id ? (int)Math.Min(99, q.DoneBytes * 100 / q.TotalBytes) : null, canStop: true);
            },
            Stop = () => CancelDuplicate(id),
        };
    }

    /// <summary>«Name (copy)», in the interface's language and numbered while it is taken, as the page proposes it. Called inside the Engine's lock.</summary>
    string CopyNameOf(string name, IReadOnlyList<ScannedProject> scanned)
    {
        for (var n = 1; ; n++)
        {
            var end = ScreenNames.Current.Text(ScreenLanguageNow(), n == 1 ? "Duplicate.CopyName" : "Duplicate.CopyNameNumbered").Replace("{n}", n.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
            var room = ProjectName.MaxLength - (end.Length - "{name}".Length);
            var called = end.Replace("{name}", name.Length > room ? name[..room].TrimEnd() : name, StringComparison.Ordinal);
            var folder = ProjectName.ToFolderName(called);
            if (!scanned.Any(p => string.Equals(p.Record?.Name, called, StringComparison.OrdinalIgnoreCase) || string.Equals(p.FolderName, folder, StringComparison.OrdinalIgnoreCase))) return called;
        }
    }

    /// <summary>A step that goes on in a call of the Engine's that lasts: how it is, for the card.</summary>
    sealed class Going(ClipperEngine engine)
    {
        readonly Lock _gate = new();
        bool _ended, _cancelled;
        string? _error;
        public AssistantLinkDto? Link { get; set; }
        public AssistantTextDto? Done { get; set; }
        public AssistantAction? Then { get; set; }

        public void Run(Func<Task> work, string? cancelled = null) => _ = Task.Run(async () =>
        {
            string? error = null;
            var stopped = false;
            try { await work().ConfigureAwait(false); }
            catch (OperationCanceledException) { stopped = true; }
            catch (ClipperException ex) when (ex.Code == cancelled) { stopped = true; }
            catch (Exception ex)
            {
                error = (ex as ClipperException)?.Code ?? ErrorCodes.Unexpected;
                engine.SafeLog(DiagnosticLevels.Error, error, (ex as ClipperException)?.Args, ex.ToString());
            }
            lock (_gate) (_ended, _cancelled, _error) = (true, _cancelled || stopped, error);
        });

        public void Cancel() { lock (_gate) _cancelled = true; }

        public AssistantFollow Now(AssistantTextDto? progress, int? percent, bool canStop)
        {
            lock (_gate)
                return _ended ? new AssistantFollow(null, _error is null && !_cancelled ? 100 : null, true, false, _cancelled ? Tx("Assistant.Progress.Stopped") : Done, _error, _cancelled, Link, _cancelled ? null : Then)
                    : new AssistantFollow(progress, percent, false, canStop);
        }
    }

    // ------------------------------------------------------------------ export profiles

    ExportProfileDto ProfileNamed(AssistantCommand command) => One(command, "profile", "Profile", ListExportProfiles().Select(p => (p.Name, p)));

    /// <summary>What a profile asks for: what was said over what it has, and over the page's own first values (MP3 at 192 kbps, 48 kHz).</summary>
    static ExportProfileRequest ProfileAsked(AssistantCommand command, string name, ExportProfileDto? now)
    {
        var overlay = command["target"] is { } target ? target.Contains("overlay", StringComparison.OrdinalIgnoreCase) : now?.Target == ExportTarget.Cvo;
        if (overlay) return new ExportProfileRequest(name, ExportTarget.Cvo, ExportFormats.Opus, ExportFormats.OverlayOpusKbps, 48000);
        var format = command["format"]?.ToLowerInvariant() switch { null => now is { Target: ExportTarget.AudioFolder } ? now.Format : ExportFormats.Mp3, "ogg" => ExportFormats.Vorbis, "m4a" => ExportFormats.Aac, var said => said };
        int? Number(string slot) => double.TryParse(command[slot], NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? (int)Math.Round(n) : null;
        var rate = Number("rate") is { } hertz ? hertz is 44 or 48 ? hertz == 44 ? 44100 : 48000 : hertz : now?.SampleRate is > 0 and var had ? had : 48000;
        int? kbps = ExportFormats.IsLossless(format) ? null
            : Number("bitrate") ?? (now?.Format == format ? now.BitrateKbps : null) ?? (format == ExportFormats.Opus ? 96 : 192);
        return new ExportProfileRequest(name, ExportTarget.AudioFolder, format, kbps, format == ExportFormats.Opus ? 48000 : rate);
    }

    static string FormatName(string format) => format switch
    {
        ExportFormats.Opus => "Opus",
        ExportFormats.Vorbis => "Ogg Vorbis",
        _ => format.ToUpperInvariant(),
    };

    /// <summary>A row of a card (258), by the name its text has in the catalogs.</summary>
    static AssistantRowDto Row(string name, params AssistantTextDto[] values) => new(Tx("Assistant.Row." + name), values);

    /// <summary>What a profile writes: where, and for a folder in which format.</summary>
    static IReadOnlyList<AssistantRowDto> WhatItWrites(ExportProfileRequest request) => request.Target == ExportTarget.Cvo ? [Row("Target", Tx("Assistant.Do.Profile.Overlay"))]
        : [Row("Target", Tx("Assistant.Do.Profile.Folder")), Row("Format", request.BitrateKbps is { } kbps
            ? Tx("Assistant.Do.Profile.Lossy", ("format", TextOf(FormatName(request.Format))), ("kbps", TextOf(kbps.ToString(CultureInfo.InvariantCulture))), ("khz", TextOf(Khz(request.SampleRate))))
            : Tx("Assistant.Do.Profile.Lossless", ("format", TextOf(FormatName(request.Format))), ("khz", TextOf(Khz(request.SampleRate)))))];

    static string Khz(int rate) => rate % 1000 == 0 ? (rate / 1000).ToString(CultureInfo.InvariantCulture) : (rate / 1000.0).ToString("0.0", CultureInfo.InvariantCulture);

    AssistantAction CreateTheProfile(AssistantCommand command)
    {
        var request = ProfileAsked(command, command["name"] ?? command["profile"] ?? throw Refuse("Which.Profile"), null);
        lock (_sync) request = request with { Name = ValidProfile(request, _app.ListExportProfiles(), null).Name };
        var value = ("name", TextOf(request.Name));
        ExportProfileDto? Now(string id) => ListExportProfiles().FirstOrDefault(p => p.Id == id);
        return new AssistantAction
        {
            Verb = AssistantVerbs.ProfileCreate, Title = Tx("Assistant.Do.ProfileCreate.Title", value), Rows = WhatItWrites(request), Details = [CanUndo], Button = Button("Create"),
            Done = Tx("Assistant.Do.ProfileCreate.Done", value), Link = GoTo(new AssistantPlaceDto(AssistantPages.ExportProfiles)),
            Look = () => OnOff(ListExportProfiles().Any(p => string.Equals(p.Name, request.Name, StringComparison.OrdinalIgnoreCase))),
            Do = (_, _) =>
            {
                var made = CreateExportProfile(request);
                return Did(Undo(() => Now(made.Id) == made, () => DeleteExportProfile(made.Id)));
            },
        };
    }

    AssistantAction ChangeTheProfile(AssistantCommand command)
    {
        var before = ProfileNamed(command);
        if (before.BuiltIn) throw new ClipperException(ErrorCodes.ExportProfileReadOnly, before.Id, ClipperException.Arg("name", before.Name));
        var request = ProfileAsked(command, command["name"] ?? before.Name, before);
        lock (_sync) request = request with { Name = ValidProfile(request, _app.ListExportProfiles(), before.Id).Name };
        var old = new ExportProfileRequest(before.Name, before.Target, before.Format, before.BitrateKbps, before.SampleRate);
        var values = new (string, AssistantValueDto)[] { ("name", TextOf(before.Name)), ("to", TextOf(request.Name)) };
        if (request == old) throw Refuse("Already.Profile", values);
        ExportProfileDto Now() => ListExportProfiles().FirstOrDefault(p => p.Id == before.Id) ?? throw new ClipperException(ErrorCodes.ExportProfileNotFound, before.Id);
        var rows = new List<AssistantRowDto>();
        if (request.Name != before.Name) rows.Add(Row("Called", Plain(TextOf(request.Name))));
        if (request with { Name = old.Name } != old) rows.AddRange(WhatItWrites(request));
        return new AssistantAction
        {
            Verb = AssistantVerbs.ProfileChange, Title = Tx("Assistant.Do.ProfileChange.Title", values), Rows = rows, Details = [CanUndo], Button = Button("Change"), Done = Tx("Assistant.Do.ProfileChange.Done", values),
            Link = GoTo(new AssistantPlaceDto(AssistantPages.ExportProfiles)), Look = () => (Now() with { LastUsedUtc = null }).ToString(),
            Do = (_, _) =>
            {
                var made = UpdateExportProfile(before.Id, request) with { LastUsedUtc = null };
                return Did(Undo(() => Now() with { LastUsedUtc = null } == made, () => UpdateExportProfile(before.Id, old)));
            },
        };
    }

    AssistantAction DeleteTheProfile(AssistantCommand command)
    {
        var profile = ProfileNamed(command);
        if (profile.BuiltIn) throw new ClipperException(ErrorCodes.ExportProfileReadOnly, profile.Id, ClipperException.Arg("name", profile.Name));
        var value = ("name", TextOf(profile.Name));
        return new AssistantAction
        {
            Verb = AssistantVerbs.ProfileDelete, Title = Tx("Assistant.Do.ProfileDelete.Title", value),
            Rows = WhatItWrites(new ExportProfileRequest(profile.Name, profile.Target, profile.Format, profile.BitrateKbps, profile.SampleRate)), Details = [Tx("Assistant.Do.ProfileDelete.Detail"), CannotUndo],
            Button = Button("DeleteProfile"), Done = Tx("Assistant.Do.ProfileDelete.Done", value),
            Look = () => (ListExportProfiles().FirstOrDefault(p => p.Id == profile.Id) ?? throw new ClipperException(ErrorCodes.ExportProfileNotFound, profile.Id)).ToString(),
            Do = (_, _) => { DeleteExportProfile(profile.Id); return Did(); },
        };
    }

    // ------------------------------------------------------------------ the Library's folder

    AssistantAction ChangeTheLibrary(AssistantFacts facts, AssistantCommand command)
    {
        var path = command["path"] ?? throw Refuse("Which.Folder");
        if (!Path.IsPathFullyQualified(path)) throw Refuse("Which.Folder");
        var check = CheckLibrary(path);
        if (check.SameAsCurrent) throw Refuse("Already.Library");
        if (check.ProblemCode is { } problem) throw new ClipperException(problem, check.Path, ClipperException.Arg("path", check.Path));
        string from;
        lock (_sync) from = ConfiguredRoot() ?? throw new ClipperException(ErrorCodes.FirstStartRequired);
        var move = command["how"] != "use" && facts.Projects.Count > 0;
        if (move && check.MoveConflicts.Count > 0)
            throw new ClipperException(ErrorCodes.LibraryMoveConflict, string.Join(", ", check.MoveConflicts), ClipperException.Arg("names", string.Join(", ", check.MoveConflicts)));
        // As ChangeLibrary decides it: on one volume, and with the same root, the folders move without being copied.
        var copies = _forceCopy || !Folders.SameVolume(from, check.Path) || !string.Equals(Path.GetPathRoot(from), Path.GetPathRoot(check.Path), StringComparison.OrdinalIgnoreCase);
        if (move && copies && check.FreeBytes is { } left && left < check.MoveBytes) throw new ClipperException(ErrorCodes.LibraryNotEnoughSpace, check.Path, ClipperException.Arg("path", check.Path));
        var values = new (string, AssistantValueDto)[] { ("from", TextOf(from)), ("to", TextOf(check.Path)) };
        var rows = new List<AssistantRowDto> { Row("From", Plain(TextOf(from))), Row("To", Plain(TextOf(check.Path))) };
        var looked = new List<AssistantTextDto>();
        if (check.FreeBytes is { } room) looked.Add(Tx("Assistant.Do.Library.Free", ("free", BytesOf(room))));
        looked.Add(Tx("Assistant.Do.Library.CanWrite"));
        AssistantAction? other = null;
        if (move)
        {
            rows.Add(Row("Moves", Tx("Assistant.Do.Library.Moves", ("projects", CountOf("Assistant.Unit.Projects", facts.Projects.Count)), ("size", BytesOf(check.MoveBytes)))));
            looked.Add(Tx("Assistant.Do.Library.NoClash"));
            // 258: «Solo cambiar de carpeta», which leaves the projects where they are.
            other = ChangeTheLibrary(facts, command with { Values = new Dictionary<string, string>(command.Values) { ["how"] = "use" } });
            other.Seen = other.Look();
        }
        else rows.Add(Row("There", Plain(CountOf("Assistant.Unit.Projects", check.ProjectsFound))));
        rows.Add(Row("Checked", [.. looked]) with { Checked = true });
        return new AssistantAction
        {
            Verb = AssistantVerbs.LibraryFolder, Title = Tx(move ? "Assistant.Do.Library.Move" : "Assistant.Do.Library.Use"), Rows = rows, Other = other,
            Details = [Tx(!move ? "Assistant.Do.Library.Stay" : copies ? "Assistant.Do.Library.How" : "Assistant.Do.Library.HowHere")], Button = Button(move ? "Move" : command["how"] == "use" && facts.Projects.Count > 0 ? "JustChange" : "Change"),
            Done = Tx(move ? "Assistant.Do.Library.Moved" : "Assistant.Do.Library.Used", values), Link = GoTo(new AssistantPlaceDto(AssistantPages.Projects)),
            Look = () =>
            {
                var now = CheckLibrary(path);
                return $"{GetLibrary().Root} {now.ProblemCode} {now.ProjectsFound} {string.Join('|', now.MoveConflicts)}";
            },
            Do = async (_, _) =>
            {
                await Task.Run(() => ChangeLibrary(new LibraryChangeRequest(check.Path, move ? LibraryChangeMode.Move : LibraryChangeMode.Switch))).ConfigureAwait(false);
                return new AssistantResult();
            },
        };
    }

    // ------------------------------------------------------------------ phrases of the Compositor's

    /// <summary>«Compón frases de…» (257 A): the request goes to the Compositor by itself, since nothing is kept by it; when it ends, a card of its own holds the phrases, to hear and send to the
    /// Library.</summary>
    AssistantAction ComposeThePhrases(AssistantFacts facts, AssistantCommand command) =>
        ComposeThePhrases(facts.ProjectId ?? throw Refuse("NoProject"), VoiceIn(facts, command), command["what"] ?? throw Refuse("Which.Phrase"), null);

    /// <param name="known">The phrases already shown, which are not proposed again.</param>
    AssistantAction ComposeThePhrases(Guid project, VoiceRecord voice, string what, IReadOnlyList<string>? known)
    {
        RequireOpenHere(project);
        if (LiveFor(project) is not null) throw Refuse("Composing");
        lock (_sync)
        {
            var (_, inventory, _) = Character(project, voice.Id);
            if (inventory.Runs.Count == 0) throw Refuse("NoWords", ("name", TextOf(voice.Name)));
        }
        var value = ("name", TextOf(voice.Name));
        var going = new Going(this);
        return new AssistantAction
        {
            Verb = AssistantVerbs.PhraseCompose, Title = Tx("Assistant.Do.Compose.Title", value), Details = [Tx("Assistant.Do.Compose.Detail")], Button = Button("Compose"),
            Done = Tx("Assistant.Do.Compose.Done", value), Harmless = true, Link = GoTo(new AssistantPlaceDto(AssistantPages.Composer, project)),
            Look = () => VoiceThere(project, voice.Id),
            Do = (_, cancellation) =>
            {
                going.Run(async () =>
                {
                    var got = await ProposeAsync(project, new ComposerProposeRequest(voice.Id, what, known), cancellation).ConfigureAwait(false);
                    if (got.Cancelled) going.Cancel();
                    else if (got.Proposals.Count == 0) going.Done = Tx(known is null ? "Assistant.Do.Compose.None" : "Assistant.Do.Compose.NoMore", value);
                    else going.Then = SaveThePhrases(project, voice, got, () => ComposeThePhrases(project, voice, what, [.. known ?? [], .. got.Proposals.Select(p => p.Text)]));
                });
                return Did();
            },
            Follow = () =>
            {
                var now = GetComposerProgress(project);
                return going.Now(now is { Running: true, Rounds: > 0 } ? Tx("Assistant.Progress.Composing", ("round", NumberOf(Math.Max(1, now.Round))), ("rounds", NumberOf(now.Rounds)), ("good", NumberOf(now.Good)))
                    : Tx("Assistant.Progress.Starting"), null, canStop: now.Running);
            },
            Stop = () => CancelComposer(project),
        };
    }

    string VoiceThere(Guid project, Guid voice)
    {
        lock (_sync) return ProjectStore.ReadVoiceList(ProjectFolder(project)).Any(v => v.Id == voice) ? "there" : throw new ClipperException(ErrorCodes.VoiceNotFound, voice.ToString("D"));
    }

    static IReadOnlyList<ComposedPieceRef> PiecesOf(ComposedLineDto line) => [.. line.Pieces.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs, p.Key))];

    AssistantAction SaveThePhrases(Guid project, VoiceRecord voice, ComposerProposalsDto got, Func<AssistantAction> more)
    {
        var lines = got.Proposals.Select((line, i) => (Id: i.ToString(CultureInfo.InvariantCulture), Line: line)).ToList();
        var value = ("name", TextOf(voice.Name));
        var details = new List<AssistantTextDto>();
        if (lines.All(l => l.Line.LowScore)) details.Add(Tx(lines.Count == 1 ? "Assistant.Do.Phrases.LowOne" : "Assistant.Do.Phrases.Low"));
        details.Add(Tx(lines.Count == 1 ? "Assistant.Do.Phrases.ListenOne" : "Assistant.Do.Phrases.Listen"));
        details.Add(Tx(lines.Count == 1 ? "Assistant.Do.Phrases.WhereOne" : "Assistant.Do.Phrases.Where"));
        details.Add(CanUndo);
        return new AssistantAction
        {
            Verb = AssistantVerbs.PhrasesSave, Title = Tn("Assistant.Do.Phrases.Title", lines.Count, value), Details = details, Button = Button("ToLibrary"), Done = Tn("Assistant.Do.Phrases.Done", lines.Count, value),
            Phrases = [.. lines.Select(l => new AssistantPhraseDto(l.Id, voice.Id, l.Line.Text, PiecesOf(l.Line), l.Line.Score, l.Line.Review, l.Line.LowScore))],
            More = more,
            Link = GoTo(new AssistantPlaceDto(AssistantPages.Library, project, ClipState.Pending, voice.Id)), Look = () => VoiceThere(project, voice.Id),
            Do = async (marked, cancellation) =>
            {
                var chosen = lines.Where(l => marked is null || marked.Contains(l.Id)).ToList();
                if (chosen.Count == 0) throw new ClipperException(ErrorCodes.InvalidRequest, "no phrase marked");
                var saved = new List<string>();
                ClipperException? failure = null;
                foreach (var (_, line) in chosen)
                    try { saved.AddRange((await SaveComposedAsync(project, new ComposerMontageRequest(voice.Id, PiecesOf(line), ComposedOrigin.Request, got.Model), cancellation).ConfigureAwait(false)).Produced); }
                    catch (ClipperException ex) { failure ??= ex; }
                if (saved.Count == 0) throw failure!;
                string State()
                {
                    lock (_sync)
                    {
                        var folder = ProjectFolder(project);
                        return string.Join('|', saved.Select(id => ProjectStore.ReadComposedClip(folder, id) is { } c ? $"{c.Id} {c.State} {c.VoiceId} {c.CategoryId} {c.Reviewed}" : "gone"));
                    }
                }
                var left = State();
                return new AssistantResult(Undo(() => State() == left, () =>
                {
                    lock (_sync)
                    {
                        var folder = ProjectFolder(project);
                        foreach (var id in saved)
                        {
                            var clip = ProjectStore.ReadComposedClip(folder, id);
                            ProjectStore.DeleteComposed(folder, id);
                            if (clip is not null) TryDelete(Path.Combine(folder, clip.MasterFile.Replace('/', Path.DirectorySeparatorChar)));
                        }
                    }
                    RaiseClips(project, ClipSelection.Of(saved));
                }), Tn("Assistant.Do.Phrases.Done", saved.Count, value), Note: failure is null ? null : ErrorText(failure));
            },
        };
    }

    // ------------------------------------------------------------------ deleting clips: a red card of its own

    /// <summary>«Borra…» about clips (252 C): only rejected ones are deleted, as in the Library. Of the ones asked for, the rejected go on the red card and the rest are told; with none rejected, the
    /// card is the one that rejects them, which is the step before and can be taken back.</summary>
    AssistantAction DeleteTheClips(AssistantFacts facts, AssistantCommand command)
    {
        var project = facts.ProjectId!.Value;
        var asked = PickClips(facts, command);
        if (asked.Count == 0) throw Refuse("NoClips");
        List<PickedClip> picked = [.. asked.Where(c => c.State == ClipState.Rejected)];
        if (picked.Count == 0) return DecideClips(facts, command with { Verb = AssistantVerbs.Reject }, "Reject", null, Tx("Assistant.Do.ClipsDelete.RejectFirst"));
        if (picked.Count > AssistantManyClipsMax) throw TooMany(facts, picked, AssistantManyClipsMax, PlaceOfClips(facts, command));
        var ids = new ClipIdsRequest([.. picked.Select(c => c.Id)]);
        var check = CheckDeleteClips(project, ids);
        var details = new List<AssistantTextDto>();
        if (asked.Count > picked.Count) details.Add(Tn("Assistant.Do.ClipsDelete.NotRejected", asked.Count - picked.Count));
        if (check.Exported > 0) details.Add(Tn("Assistant.Do.ClipsDelete.Exported", check.Exported));
        details.Add(Tx(check.FitsRecycleBin ? "Assistant.Do.ClipsDelete.Recycled" : "Assistant.Do.ClipsDelete.Forever", ("size", BytesOf(check.SizeBytes))));
        details.Add(Tx("Assistant.Do.ClipsDelete.NotBack"));
        if (picked.Count > 1) details.Add(Tx("Assistant.Do.Clips.Listen"));
        details.Add(CannotUndo);
        return new AssistantAction
        {
            Verb = AssistantVerbs.ClipsDelete, Written = Counted("delete", picked.Count), Title = Tn("Assistant.Do.ClipsDelete.Title", picked.Count), Details = details, Button = Button("DeleteClips"), Done = Tn("Assistant.Do.ClipsDelete.Done", picked.Count),
            Clips = RowsOf(facts, picked, deletes: true),
            Look = () => { lock (_sync) { var folder = ProjectFolder(project); return string.Join('|', picked.Select(c => PickClip(folder, c.Id)?.Look ?? "gone")); } },
            Do = (marked, _) =>
            {
                var chosen = picked.Where(c => marked is null || marked.Contains(c.Id)).Select(c => c.Id).ToList();
                if (chosen.Count == 0) throw new ClipperException(ErrorCodes.InvalidRequest, "no clip marked");
                DeleteClips(project, new ClipIdsRequest(chosen));
                return Did(done: Tn("Assistant.Do.ClipsDelete.Done", chosen.Count));
            },
        };
    }

    /// <summary>More clips than a card holds: how many they are and whose, so that I can say which.</summary>
    static AssistantRefusal TooMany(AssistantFacts facts, IReadOnlyList<PickedClip> picked, int most, AssistantPlaceDto? place)
    {
        var names = facts.Voices.ToDictionary(v => v.Id, v => v.Name);
        var whose = picked.Where(c => c.VoiceId is { } v && names.ContainsKey(v)).GroupBy(c => names[c.VoiceId!.Value]).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).ToList();
        var said = string.Join(", ", whose.Take(6).Select(g => $"{g.Key} ({g.Count()})")) + (whose.Count > 6 ? "…" : "");
        return new AssistantRefusal(whose.Count == 0 ? Tx("Assistant.Refuse.TooManyClips", ("count", NumberOf(picked.Count)), ("max", NumberOf(most)))
            : Tx("Assistant.Refuse.TooManyClips.Whose", ("count", NumberOf(picked.Count)), ("max", NumberOf(most)), ("names", TextOf(said))), place);
    }

    static string Counted(string done, int clips) => $"{done} {clips} {(clips == 1 ? "clip" : "clips")}";

    /// <summary>Clips as a card lists them.</summary>
    /// <param name="deletes">On the card that deletes them each one says its state, and what goes with it, for the card to follow the ones left marked; the others say what it means (203 A).</param>
    IReadOnlyList<AssistantClipDto> RowsOf(AssistantFacts facts, IReadOnlyList<PickedClip> picked, bool deletes = false)
    {
        string? folder = null;
        IReadOnlySet<string> exported = new HashSet<string>();
        if (deletes)
            lock (_sync)
            {
                folder = ProjectFolder(facts.ProjectId!.Value);
                exported = ProjectStore.ReadExportedIds(folder);
            }
        // I4: a clip's translation is in the interface's language, whichever it is (D32).
        var language = ScreenLanguageNow();
        var voices = facts.Voices.ToDictionary(v => v.Id, v => v.Name);
        var categories = facts.Categories.ToDictionary(c => c.Id, c => c.Name);
        return [.. picked.Select(c => new AssistantClipDto(c.Id, c.Text, c.Real is { } r ? r.TranslationLanguage == language ? r.Translation : null : c.Composed!.TranslationLanguage == language ? c.Composed.Translation : null,
            c.Real?.DurationMs ?? c.Composed!.DurationMs, c.VoiceId is { } v ? voices.GetValueOrDefault(v) : null, c.CategoryId is { } k ? categories.GetValueOrDefault(k) : null,
            deletes ? c.State : null, folder is null ? null : FileLength(Path.Combine(folder, MasterOf(c).Replace('/', Path.DirectorySeparatorChar))), exported.Contains(c.Id)))];
    }

    /// <summary>The Library with the filters a command about clips named; with a query's clips, the Library.</summary>
    static AssistantPlaceDto PlaceOfClips(AssistantFacts facts, AssistantCommand command) => command.Ids is not null ? new AssistantPlaceDto(AssistantPages.Library, facts.ProjectId)
        : new AssistantPlaceDto(AssistantPages.Library, facts.ProjectId, StateOf(command["set"]), command["voice"] is null ? null : VoiceIn(facts, command).Id,
            command["category"] is null ? null : CategoryIn(facts, command).Id, command["saying"]);
}
